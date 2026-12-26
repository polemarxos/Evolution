using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Player tools for long games: a map of the islands (click to fly there), bookmarks that follow a family line
    /// down the generations, a banner (and optional pause) for big moments, and the ending.
    /// </summary>
    public partial class ObserverUI
    {
        Simulation hooked;
        string bigBanner; float bigBannerUntil;
        bool endingShown;
        public static bool PauseOnBig { get => PlayerPrefs.GetInt("evo_pausebig", 1) == 1; set => PlayerPrefs.SetInt("evo_pausebig", value ? 1 : 0); }
        public static bool ShowMap { get => PlayerPrefs.GetInt("evo_map", 1) == 1; set => PlayerPrefs.SetInt("evo_map", value ? 1 : 0); }

        void HookSim()
        {
            if (hooked == Sim) return;
            if (hooked != null) { hooked.OnShowing -= OnShowing; hooked.OnFirst -= OnFirst; hooked.OnAtomicWar -= OnAtomic; hooked.chronicle.OnEntry -= OnEntry; }
            hooked = Sim;
            if (Sim == null) return;
            Sim.OnShowing += OnShowing; Sim.OnFirst += OnFirst; Sim.OnAtomicWar += OnAtomic; Sim.chronicle.OnEntry += OnEntry;
            endingShown = Sim.transcended;       // a loaded game that already ended does not end again
            LoadBookmarks();
        }

        void OnEntry(ChronicleEntry e)
        {
            if (e.kind == EventKind.Milestone && e.text.Contains("enter a new age")) Big(e.text, WorldView.ToWorld(Sim.world, e.where), null);
        }

        /// <summary>Someone shows the others a new thing: in documentary mode the camera goes to watch, with a banner.</summary>
        void OnShowing(Showing s)
        {
            var who = Sim.Get(s.who);
            if (who == null) return;
            string text = string.Format(Loc.T("{0} shows the others something new: {1}"), who.name, Loc.T(Ideas.Name(s.idea)));
            if (Game.Cam.Director) Game.Cam.BigMoment(WorldView.ToWorld(Sim.world, s.at, 1f), null, text);
            if (s.firstEver) { bigBanner = text; bigBannerUntil = Time.unscaledTime + 10f; }
        }

        void OnFirst(Idea i, Tribe t)
        {
            var entry = Sim.chronicle.entries.LastOrDefault(e => e.kind == EventKind.Milestone);
            string text = entry?.text ?? Ideas.Name(i);
            Vector3 at = WorldView.ToWorld(Sim.world, t.home);
            Transform track = null;
            var city = CityView.Instance;
            if (city != null)
            {
                bool launch = i == Idea.Rocketry || i == Idea.ReusableRockets || i == Idea.SpaceStations || i == Idea.MoonBase || i == Idea.Starships || i == Idea.Interstellar;
                if (launch && city.Launchpad(t.id, out var pad, out var rocket)) { at = pad; track = rocket; city.LaunchNow(t.id); }
                else if (city.TryCentre(t.id, out var c)) at = c;
            }
            Big(text, at, track);
        }

        void OnAtomic(Tribe a, Tribe b)
        {
            var entry = Sim.chronicle.entries.LastOrDefault(e => e.kind == EventKind.War);
            Vector3 at = WorldView.ToWorld(Sim.world, b.home);
            if (CityView.Instance != null && CityView.Instance.TryCentre(b.id, out var c)) at = c;
            Big(entry?.text ?? "Atomic war.", at, null);
        }

        /// <summary>A big moment: a banner, the documentary camera cuts to it, and (if wished) time stops so it is not missed.</summary>
        void Big(string text, Vector3 at, Transform track)
        {
            bigBanner = text; bigBannerUntil = Time.unscaledTime + 14f;
            Game.Cam.BigMoment(at, track, text);
            if (PauseOnBig && !Game.Cam.Director && Game.speedIndex > 2)
            {
                Game.speedIndex = 2;        // real time, so a launch or a first flight plays out at its true speed
                if (!Game.Cam.Following) Game.Cam.FocusOn(new Vec2(at.x, at.z), Sim.world, false);      // never pull the camera off someone being followed
            }
        }

        void FutureOverlay(float W, float H)
        {
            HookSim();
            if (Sim == null) return;
            if (ShowMap) Minimap(W, H);
            Bookmarks(W);
            FamilyLine();
            if (bigBanner != null && Time.unscaledTime < bigBannerUntil)
            {
                float bw = Mathf.Min(900f, W - 80f);
                var r = Panel(new Rect(W / 2 - bw / 2, Top + 34, bw, 64));
                GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 28, r.height - 12), Loc.T(bigBanner), new GUIStyle(header) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = 15 });
            }
            if (Sim.transcended && !endingShown) Ending(W, H);
        }

        // ------------------------------------------------------------ the map

        Texture2D mapTex; int mapSeed = -1;
        static readonly List<Rect> mapDots = new List<Rect>();

        void BuildMap()
        {
            const int N = 192;
            var w = Sim.world;
            mapTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vec2((x + 0.5f) / N * World.Size, (y + 0.5f) / N * World.Size);
                    float h = w.HeightAt(p);
                    Color c;
                    if (w.IsWaterAt(p) || h < World.SeaLevel) c = Color.Lerp(new Color(0.05f, 0.12f, 0.22f), new Color(0.12f, 0.3f, 0.42f), Mathf.Clamp01((h - World.SeaLevel + 40f) / 40f));
                    else
                    {
                        var b = w.BiomeAt(p);
                        c = b switch
                        {
                            Biome.Beach => new Color(0.78f, 0.72f, 0.55f), Biome.Forest => new Color(0.16f, 0.32f, 0.14f), Biome.Hills => new Color(0.45f, 0.45f, 0.3f),
                            Biome.Mountain => new Color(0.55f, 0.53f, 0.5f), Biome.Pond => new Color(0.15f, 0.35f, 0.45f), _ => new Color(0.32f, 0.45f, 0.2f)
                        };
                        c *= 0.8f + Mathf.Clamp01(h / 400f) * 0.4f;
                    }
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            mapTex.SetPixels(px); mapTex.Apply();
            mapSeed = Sim.GetHashCode();
        }

        Texture2D fogTex; int fogVersion = -1; float fogCheck; Color32[] fogPx;
        public static float KnownShare;
        void UpdateFog()
        {
            const int N = Simulation.SeenN;
            var w = Sim.world;
            fogCheck -= Time.unscaledDeltaTime;
            if (fogTex != null && (fogVersion == w.seenVersion || fogCheck > 0f)) return;
            fogCheck = 1f; fogVersion = w.seenVersion;
            if (fogTex == null) { fogTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; fogPx = new Color32[N * N]; }
            int known = 0;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // the texture's rows run up the map like the world's y
                    bool s = w.seen[x, y]; if (s) known++;
                    int n = (x * 73856093 ^ y * 19349663) & 15;
                    fogPx[y * N + x] = s ? new Color32(0, 0, 0, 0) : new Color32((byte)(150 + n), (byte)(128 + n), (byte)(92 + n / 2), 238);
                }
            KnownShare = known / (float)(N * N);
            fogTex.SetPixels32(fogPx); fogTex.Apply();
        }

        int animalPick = -1;
        void Minimap(float W, float H)
        {
            if (mapTex == null || mapSeed != Sim.GetHashCode()) BuildMap();
            float size = 210f;
            float right = Game.Selected != null || Game.SelectedAnimal != null ? 406f : 14f;      // left of the person panel
            var r = Panel(new Rect(W - size - right - 8, H - size - 40, size + 8, size + 30));
            var m = new Rect(r.x + 4, r.y + 4, size, size);
            GUI.DrawTexture(m, mapTex);
            Vector2 ToMap(Vec2 p) => new Vector2(m.x + p.x / World.Size * m.width, m.y + (1f - p.y / World.Size) * m.height);
            // trade roads and alliances between towns
            foreach (var (a, b) in Sim.TradeRoutes)
                if (a < Sim.tribes.Count && b < Sim.tribes.Count && !Sim.tribes[a].extinct && !Sim.tribes[b].extinct)
                    Line(ToMap(Sim.tribes[a].home), ToMap(Sim.tribes[b].home), new Color(0.95f, 0.85f, 0.5f, 0.7f), 1.2f);
            foreach (var (a, b) in Sim.Alliances)
                if (a < Sim.tribes.Count && b < Sim.tribes.Count && !Sim.tribes[a].extinct && !Sim.tribes[b].extinct)
                    Line(ToMap(Sim.tribes[a].home), ToMap(Sim.tribes[b].home), new Color(0.5f, 0.9f, 1f, 0.8f), 2f);
            // each nation's land: a ring around its town, wider as it grows, in its own colour
            if (Sim.tribes.Count(t => !t.extinct) > 1)
                foreach (var t in Sim.tribes)
                {
                    if (t.extinct) continue;
                    float rad = Mathf.Clamp(120f + Mathf.Sqrt(t.townsfolk) * 3f, 120f, 900f);
                    var col = Color.HSVToRGB((t.id * 0.23f) % 1f, 0.7f, 1f); col.a = 0.55f;
                    Vector2 prev = default;
                    for (int k = 0; k <= 24; k++)
                    {
                        float ang = k / 24f * Mathf.PI * 2f;
                        var pt = ToMap(t.home + new Vec2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad));
                        if (k > 0) Line(prev, pt, col, 1f);
                        prev = pt;
                    }
                }
            // the land nobody has seen yet: old parchment over it, cleared as people walk and explorers go out
            UpdateFog();
            if (fogTex != null) GUI.DrawTexture(m, fogTex);
            // towns, then people
            foreach (var t in Sim.tribes)
            {
                if (t.extinct || !Sim.Seen(t.home)) continue;
                var c = ToMap(t.home);
                float s = 5f + Mathf.Clamp(Mathf.Log10(Mathf.Max(1f, t.townsfolk)) * 2.5f, 0f, 14f);
                // a camp (no town yet) is only a faint ring, so the people standing in it can be seen
                if (t.townsfolk < 1f) { GUI.color = new Color(1f, 0.92f, 0.6f, 0.6f); float h = s / 2 + 2; GUI.DrawTexture(new Rect(c.x - h, c.y - h, 2 * h, 1), white); GUI.DrawTexture(new Rect(c.x - h, c.y + h, 2 * h, 1), white); GUI.DrawTexture(new Rect(c.x - h, c.y - h, 1, 2 * h), white); GUI.DrawTexture(new Rect(c.x + h, c.y - h, 1, 2 * h + 1), white); }
                else { GUI.color = new Color(1f, 0.92f, 0.6f, 0.85f); GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), white); }
            }
            // wild animals as faint specks (tame herds too), so you can find them
            GUI.color = new Color(0.95f, 0.85f, 0.65f, 0.55f);
            foreach (var a in Sim.world.animals) if (a.alive) { var c = ToMap(a.pos); GUI.DrawTexture(new Rect(c.x - 0.75f, c.y - 0.75f, 1.5f, 1.5f), white); }
            // people: small bright red dots with a dark edge, on top of everything
            foreach (var p in Sim.people)
                if (p.alive)
                {
                    var c = ToMap(p.pos);
                    GUI.color = new Color(0f, 0f, 0f, 0.75f); GUI.DrawTexture(new Rect(c.x - 1.75f, c.y - 1.75f, 3.5f, 3.5f), white);
                    GUI.color = new Color(1f, 0.08f, 0.05f); GUI.DrawTexture(new Rect(c.x - 1f, c.y - 1f, 2f, 2f), white);
                }
            // the camera and where it looks
            var cam = Camera.main;
            if (cam != null)
            {
                var cp = ToMap(new Vec2(cam.transform.position.x, cam.transform.position.z));
                GUI.color = Color.white; GUI.DrawTexture(new Rect(cp.x - 3, cp.y - 3, 6, 6), white);
                Vector3 f = cam.transform.forward; f.y = 0;
                if (f.sqrMagnitude > 0.01f) { f.Normalize(); for (int k = 1; k < 7; k++) GUI.DrawTexture(new Rect(cp.x + f.x * k * 2.5f - 1, cp.y - f.z * k * 2.5f - 1, 2, 2), white); }
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 6, r.y + size + 6, size - 92, 20), Loc.T($"Map (X) · {KnownShare * 100f:0}% known"), small);
            // fly to the next wild animal (each press goes on to another)
            if (GUI.Button(new Rect(r.x + size - 86, r.y + size + 5, 88, 20), Loc.T("Find animals"), new GUIStyle(button) { fontSize = 11 }))
            {
                var wild = Sim.world.animals.Where(a => a.alive && a.ownerTribe < 0).OrderBy(a => a.id).ToList();
                if (wild.Count > 0)
                {
                    animalPick = (animalPick + 1) % wild.Count;
                    Game.Cam.SetDirector(false);
                    Game.Cam.FocusOn(wild[animalPick].pos, Sim.world, false);
                }
            }
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && m.Contains(e.mousePosition))
            {
                var q = new Vec2((e.mousePosition.x - m.x) / m.width * World.Size, (1f - (e.mousePosition.y - m.y) / m.height) * World.Size);
                Game.Cam.SetDirector(false);
                Game.Cam.FocusOn(q, Sim.world, false);
                e.Use();
            }
        }

        // ------------------------------------------------------------ big moments and the family line

        int momentPick = -1; long momentAt;
        public static int MomentJumps, FamilyHandoffs;
        static bool IsBigMoment(ChronicleEntry e) =>
            e.kind == EventKind.War || e.kind == EventKind.Discovery || e.kind == EventKind.Milestone
            || (e.kind == EventKind.Danger && e.text.Length > 40) || (e.kind == EventKind.Nature && (e.text.Contains("wave") || e.text.Contains("mountain") || e.text.Contains("comet")))
            || (e.kind == EventKind.Tribe && (e.text.Contains("rebuilt") || e.text.Contains("found a new town") || e.text.Contains("stone")));

        /// <summary>Flies to the last big moment of the history; pressed again, to the one before it, and so on back.</summary>
        public void NextMoment()
        {
            if (Sim == null) return;
            var list = Sim.chronicle.entries;
            if (list.Count == 0) return;
            // a new entry since the last press starts again from the newest
            if (momentPick < 0 || momentPick >= list.Count || list[list.Count - 1].minute != momentAt) { momentPick = list.Count; momentAt = list[list.Count - 1].minute; }
            for (int i = momentPick - 1; i >= 0; i--)
            {
                var e = list[i];
                if (!IsBigMoment(e) || (e.where.x == 0f && e.where.y == 0f)) continue;
                momentPick = i;
                Game.Cam.SetDirector(false);
                var who = e.personId >= 0 ? Sim.Get(e.personId) : null;
                if (who != null && who.alive) { Game.Selected = who; Game.Cam.Follow(true); }
                else Game.Cam.FocusOn(e.where, Sim.world, false);
                bigBanner = Loc.YD(e.year, e.day) + " · " + Loc.T(e.text); bigBannerUntil = Time.unscaledTime + 10f;
                MomentJumps++;
                return;
            }
            momentPick = -1;
        }

        Person lineDead; float lineDeadAt;
        /// <summary>Following someone who dies: the camera stays a few seconds, then goes on with the family line.</summary>
        void FamilyLine()
        {
            var dead = Game.Cam.DiedWhileFollowed;
            if (dead == null) { lineDead = null; return; }
            if (Game.Cam.Following || Game.Cam.Director || (Game.Selected != null && Game.Selected != dead)) { Game.Cam.DiedWhileFollowed = null; lineDead = null; return; }
            if (lineDead != dead) { lineDead = dead; lineDeadAt = Time.unscaledTime; return; }
            if (Time.unscaledTime - lineDeadAt < 6f) return;
            var heir = Heir(dead.id, out _);
            lineDead = null; Game.Cam.DiedWhileFollowed = null;
            if (heir == null) return;
            Game.Selected = heir; Game.Cam.Follow(true);
            bigBanner = string.Format(Loc.T("{0} has died. The story goes on with {1}."), dead.name, heir.name); bigBannerUntil = Time.unscaledTime + 9f;
            FamilyHandoffs++;
        }

        // ------------------------------------------------------------ family bookmarks

        readonly List<int> bookmarks = new List<int>();
        string BookmarkKey => "evo_marks_" + Game.seed;

        void LoadBookmarks()
        {
            bookmarks.Clear();
            foreach (var s in PlayerPrefs.GetString(BookmarkKey, "").Split(','))
                if (int.TryParse(s, out var id)) bookmarks.Add(id);
        }
        void SaveBookmarks() => PlayerPrefs.SetString(BookmarkKey, string.Join(",", bookmarks));

        public bool IsBookmarked(Person p) => bookmarks.Contains(p.id);
        public void ToggleBookmark(Person p)
        {
            if (!bookmarks.Remove(p.id)) bookmarks.Add(p.id);
            SaveBookmarks();
        }

        /// <summary>A bookmark follows a family line: if the person has died, it points to their eldest living descendant.</summary>
        Person Heir(int id, out bool same)
        {
            same = true;
            var p = Sim.Get(id);
            if (p == null) return null;
            if (p.alive) return p;
            same = false;
            var frontier = new List<int> { id };
            var seen = new HashSet<int> { id };
            for (int gen = 0; gen < 12 && frontier.Count > 0; gen++)
            {
                var kids = Sim.people.Where(c => (frontier.Contains(c.motherId) || frontier.Contains(c.fatherId)) && seen.Add(c.id)).ToList();
                var living = kids.Where(c => c.alive).OrderByDescending(c => c.AgeYears).FirstOrDefault();
                if (living != null) return living;
                frontier = kids.Select(c => c.id).ToList();
            }
            return null;
        }

        void Bookmarks(float W)
        {
            if (bookmarks.Count == 0) return;
            float x = W * 0.36f, y = Top + 4;
            foreach (var id in bookmarks.ToList())
            {
                var start = Sim.Get(id);
                var heir = Heir(id, out bool same);
                string name = start == null ? "?" : start.name;
                string text = heir == null ? Loc.T($"★ {name}'s line has ended") : same ? $"★ {heir.name}" : Loc.T($"★ {name}'s line: {heir.name}");
                float w = button.CalcSize(new GUIContent(text)).x + 14;
                var r = new Rect(x, y, w, 22); uiRects.Add(r);
                if (GUI.Button(r, text, Game.Selected == heir && heir != null ? buttonOn : button))
                {
                    if (Event.current.button == 1) { bookmarks.Remove(id); SaveBookmarks(); }
                    else if (heir != null) { Game.Selected = heir; Game.Cam.Follow(true); }
                }
                x += w + 4;
                if (x > W - 200) break;
            }
        }

        // ------------------------------------------------------------ the end

        void Ending(float W, float H)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.92f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Tex2(new Color(0.02f, 0.02f, 0.03f, 0.85f)));
            GUI.color = Color.white;
            var r = Panel(new Rect(W / 2 - 360, H / 2 - 230, 720, 460));
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 20, r.width - 48, r.height - 40));
            GUILayout.Label(Loc.T("The end of the journey"), new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
            GUILayout.Space(10);
            int lived = Sim.people.Count;
            GUILayout.Label(Loc.T($"In year {Sim.transcendedYear}, the descendants of the couples who woke in a cave with nothing went beyond everything that came before."), new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 15 });
            GUILayout.Space(14);
            GUILayout.Label(Loc.T($"{lived} people we followed lived and died. {Sim.everDiscovered.Count} ideas were understood, from keeping a fire alive to the stars."), new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
            float town = Sim.tribes.Sum(t => t.townsfolk);
            if (town > 0) GUILayout.Label(Loc.T($"At the end, about {town:N0} people lived on the islands and above them."), new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T("Keep watching"), button, GUILayout.Width(180), GUILayout.Height(34))) endingShown = true;
            if (GUILayout.Button(Loc.T("Read their history"), button, GUILayout.Width(180), GUILayout.Height(34))) { endingShown = true; window = Window.History; }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ the world over the centuries

        static string FormatBig(float v) => v >= 1e6f ? $"{v / 1e6f:0.0}M" : v >= 1e4f ? $"{v / 1e3f:0}k" : v >= 1e3f ? $"{v / 1e3f:0.0}k" : $"{v:0}";

        void WorldWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 900, 620, "The world over the centuries");
            var hist = Sim.worldHistory;
            var w = Sim.world;
            GUILayout.BeginArea(new Rect(area.x, area.y, area.width, 110));
            float town = Sim.tribes.Where(t => !t.extinct).Sum(t => t.townsfolk);
            GUILayout.Label(Loc.T($"{Sim.tribes.Count(t => !t.extinct)} towns and bands · about {FormatBig(town + Sim.Population)} people · carbon in the air {280 + w.carbon:0} ppm · {(w.Warming >= 0 ? "+" : "")}{w.Warming:0.00}°C · sea +{w.seaRise * 100f:0} cm"), bold);
            foreach (var t in Sim.tribes.Where(t => !t.extinct).OrderByDescending(t => t.townsfolk).Take(6))
                GUILayout.Label(Loc.T($"{t.name}: {FormatBig(t.townsfolk)} in town · {Ideas.EraNames[(int)t.era]} · power {(1f - t.dirtyPower) * 100f:0}% clean"), small);
            GUILayout.EndArea();
            if (hist.Count < 2) { GUI.Label(new Rect(area.x, area.y + 140, area.width, 30), Loc.T("The graphs start after the first full year."), centered); return; }
            void Graph(Rect r, string title, System.Func<int, float> value, Color col, bool log)
            {
                GUI.DrawTexture(r, Tex2(new Color(0.1f, 0.1f, 0.1f, 0.8f)));
                float max = 0.0001f; for (int i = 0; i < hist.Count; i++) max = Mathf.Max(max, value(i));
                float F(float v) => log ? Mathf.Log10(1f + v) / Mathf.Log10(1f + max) : v / max;
                for (int i = 1; i < hist.Count; i++)
                {
                    float x0 = r.x + r.width * (i - 1) / (hist.Count - 1), x1 = r.x + r.width * i / (hist.Count - 1);
                    Line(new Vector2(x0, r.yMax - r.height * F(value(i - 1))), new Vector2(x1, r.yMax - r.height * F(value(i))), col, 2f);
                }
                GUI.Label(new Rect(r.x + 4, r.y + 2, r.width, 20), Loc.T(title), small);
                GUI.Label(new Rect(r.xMax - 90, r.y + 2, 90, 20), log ? FormatBig(max) : max.ToString("0.00"), small);
            }
            float gx = area.x + 10, gw = area.width - 20, gh = 130f, gy = area.y + 120;
            Graph(new Rect(gx, gy, gw, gh), "People in towns (log scale)", i => hist[i].town, new Color(0.5f, 0.85f, 1f), true);
            Graph(new Rect(gx, gy + gh + 12, gw, gh), "Warming (°C above the old world)", i => Mathf.Max(0f, 3f * Mathf.Log((280f + hist[i].carbon) / 280f, 2f)), new Color(1f, 0.55f, 0.35f), false);
            Graph(new Rect(gx, gy + (gh + 12) * 2, gw, gh), "Sea level rise (m)", i => hist[i].sea, new Color(0.4f, 0.6f, 1f), false);
            GUI.Label(new Rect(gx, gy + (gh + 12) * 3 - 4, 200, 20), Loc.T($"Year {hist[0].year}"), small);
            GUI.Label(new Rect(gx + gw - 90, gy + (gh + 12) * 3 - 4, 90, 20), Loc.T($"Year {hist[hist.Count - 1].year}"), small);
        }
    }
}
