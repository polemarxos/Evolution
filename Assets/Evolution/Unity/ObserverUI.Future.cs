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
            if (hooked != null) { hooked.OnFirst -= OnFirst; hooked.OnAtomicWar -= OnAtomic; hooked.chronicle.OnEntry -= OnEntry; }
            hooked = Sim;
            if (Sim == null) return;
            Sim.OnFirst += OnFirst; Sim.OnAtomicWar += OnAtomic; Sim.chronicle.OnEntry += OnEntry;
            endingShown = Sim.transcended;       // a loaded game that already ended does not end again
            LoadBookmarks();
        }

        void OnEntry(ChronicleEntry e)
        {
            if (e.kind == EventKind.Milestone && e.text.Contains("enter a new age")) Big(e.text, WorldView.ToWorld(Sim.world, e.where), null);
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

        void Minimap(float W, float H)
        {
            if (mapTex == null || mapSeed != Sim.GetHashCode()) BuildMap();
            float size = 210f;
            float right = Game.Selected != null || Game.SelectedAnimal != null ? 406f : 14f;      // left of the person panel
            var r = Panel(new Rect(W - size - right - 8, H - size - 40, size + 8, size + 30));
            var m = new Rect(r.x + 4, r.y + 4, size, size);
            GUI.DrawTexture(m, mapTex);
            Vector2 ToMap(Vec2 p) => new Vector2(m.x + p.x / World.Size * m.width, m.y + (1f - p.y / World.Size) * m.height);
            // towns, then people
            foreach (var t in Sim.tribes)
            {
                if (t.extinct) continue;
                var c = ToMap(t.home);
                float s = 5f + Mathf.Clamp(Mathf.Log10(Mathf.Max(1f, t.townsfolk)) * 2.5f, 0f, 14f);
                GUI.color = new Color(1f, 0.92f, 0.6f, 0.85f); GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), white);
            }
            GUI.color = new Color(1f, 0.4f, 0.3f);
            foreach (var p in Sim.people) if (p.alive) { var c = ToMap(p.pos); GUI.DrawTexture(new Rect(c.x - 1.5f, c.y - 1.5f, 3, 3), white); }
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
            GUI.Label(new Rect(r.x + 6, r.y + size + 6, size, 20), Loc.T("Map (X) · click to fly there"), small);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && m.Contains(e.mousePosition))
            {
                var q = new Vec2((e.mousePosition.x - m.x) / m.width * World.Size, (1f - (e.mousePosition.y - m.y) / m.height) * World.Size);
                Game.Cam.SetDirector(false);
                Game.Cam.FocusOn(q, Sim.world, false);
                e.Use();
            }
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
    }
}
