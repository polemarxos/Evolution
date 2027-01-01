using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>History, tribes, beliefs, the real-history comparison, settings and the photo tools.</summary>
    public partial class ObserverUI
    {
        // ------------------------------------------------------------ history

        string historyMessage;

        string HistoryDir
        {
            get
            {
                string d = Path.Combine(Directory.GetParent(Game.SaveDir).FullName, "History");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        void HistoryWindow(float W, float H)
        {
            var area = CenterWindow(W, H, historyAsLine ? Mathf.Min(W - 40, 1100) : 760, H * 0.8f, historyAsLine ? "The timeline of the world" : "The story so far (newest year first)");
            {
                string a1 = Loc.T("Timeline"), a2 = Loc.T("Year by year");
                float w1 = Mathf.Max(90, button.CalcSize(new GUIContent(a1)).x + 14), w2 = Mathf.Max(110, button.CalcSize(new GUIContent(a2)).x + 14);
                if (GUI.Button(new Rect(area.x, area.y, w1, 24), a1, historyAsLine ? buttonOn : button)) historyAsLine = true;
                if (GUI.Button(new Rect(area.x + w1 + 6, area.y, w2, 24), a2, historyAsLine ? button : buttonOn)) historyAsLine = false;
                area = new Rect(area.x, area.y + 30, area.width, area.height - 30);
            }
            if (historyAsLine) { TimelineLine(area); return; }
            GUILayout.BeginArea(area);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.T("Write the history book"), button, GUILayout.Width(Loc.W(Loc.T("Write the history book"), button, 190))))
            {
                try
                {
                    string title = $"The History of {Sim.tribes[0].name}";
                    string path = Path.Combine(HistoryDir, $"History_seed{Sim.world.seed}_year{Sim.world.Year}.html");
                    File.WriteAllText(path, Sim.HistoryBookHtml(title));
                    historyMessage = "Written to " + path;
                    Application.OpenURL("file:///" + path.Replace('\\', '/'));
                }
                catch (System.Exception e) { historyMessage = "Could not write the book: " + e.Message; }
            }
            GUILayout.Label(Loc.T("A full illustrated book in your browser: every year, discovery, war, myth, word and life."), small);
            GUILayout.EndHorizontal();
            if (historyMessage != null) GUILayout.Label(Loc.T(historyMessage), small);
            GUILayout.Space(6);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            var ys = Sim.yearSummaries;
            if (ys.Count == 0) GUILayout.Label(Loc.T("The first year is not over yet."), small);
            for (int i = ys.Count - 1; i >= 0 && i >= ys.Count - 300; i--)
            {
                GUILayout.Label(Loc.T(ys[i]), label);
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ tribes

        static string AttitudeWord(float a) => a > 0.55f ? "<color=#8f8>allies</color>" : a > 0.15f ? "<color=#cfc>friendly</color>" : a > -0.2f ? "<color=#ddd>wary</color>" : a > -0.55f ? "<color=#fb8>hostile</color>" : "<color=#f66>at war</color>";

        void TribesWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 820, H * 0.8f, "Tribes, their lands and how they feel about each other");
            GUILayout.BeginArea(area);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            foreach (var t in Sim.tribes)
            {
                var members = Sim.people.Where(p => p.alive && p.tribe == t.id).ToList();
                var leader = Sim.Get(t.leaderId);
                GUILayout.BeginHorizontal();
                GUILayout.Label(Loc.T($"{t.name}{(t.extinct ? " (gone)" : "")}"), header, GUILayout.Width(320));
                if (!t.extinct && GUILayout.Button(Loc.T("Go there"), button, GUILayout.Width(Loc.W(Loc.T("Go there"), button, 80)))) { Game.Cam.FocusOn(t.home, Sim.world, false); window = Window.None; }
                GUILayout.EndHorizontal();
                if (t.extinct) { GUILayout.Space(6); continue; }
                string home = t.homeStructure != null ? (t.homeStructure.kind == StructureKind.Cave ? "a cave" : "a " + Simulation.StructureName(t.homeStructure.kind)) : "an open camp";
                int ideas = System.Enum.GetValues(typeof(Idea)).Cast<Idea>().Count(i => i != Idea.Count && members.Any(p => p.Knows(i)));
                GUILayout.Label(Loc.T($"{members.Count} people · {Ideas.EraNames[(int)t.era]} · lives in {home} · led by {(leader != null && leader.alive ? leader.name : "nobody")} · {ideas} ideas · {t.lexicon.words.Count} words ({Lexicon.StageNames[(int)t.lexicon.stage]})"), label);
                int herd = Sim.world.animals.Count(a => a.alive && a.ownerTribe == t.id);
                var buildings = Sim.world.structures.Where(s => s.tribe == t.id && s.kind != StructureKind.Painting && s.kind != StructureKind.Grave).GroupBy(s => s.kind).Select(g => $"{g.Count()} {Simulation.StructureName(g.Key)}{(g.Count() > 1 ? "s" : "")}");
                GUILayout.Label(Loc.T($"Buildings: {string.Join(", ", buildings.DefaultIfEmpty("none"))} · tame animals: {herd} · fire: {(t.HasFire ? "burning" : "none")} · written knowledge: {t.written.Count} ideas"), small);
                if (t.visitedIslets.Count > 0) GUILayout.Label(Loc.T($"Has sailed to {t.visitedIslets.Count} of the small islands."), small);
                foreach (var o in Sim.tribes)
                {
                    if (o == t || o.extinct) continue;
                    GUILayout.Label(Loc.T($"   towards {o.name}: {AttitudeWord(Sim.Attitude(t.id, o.id))}"), new GUIStyle(small) { richText = true });
                }
                GUILayout.Space(10);
            }
            if (Sim.tribes.Count(t => !t.extinct) == 1) GUILayout.Label(Loc.T("There is only one tribe. When a band grows too big, a group will leave to found its own."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ beliefs

        void BeliefsWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 760, H * 0.8f, "Beliefs, stories, graves and art");
            GUILayout.BeginArea(area);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            bool any = false;
            foreach (var t in Sim.tribes)
            {
                if (t.myths.Count == 0) continue;
                any = true;
                GUILayout.Label(Loc.T($"Stories of {t.name}"), header);
                foreach (var m in t.myths)
                {
                    var teller = Sim.Get(m.tellerId);
                    GUILayout.Label(Loc.T($"<b>{m.title}</b>  <color=#888>first told by {(teller != null ? teller.name : "?")}, year {m.year}</color>") + "\n" + Loc.T(m.text), new GUIStyle(label) { richText = true });
                    GUILayout.Space(4);
                }
            }
            var paintings = Sim.world.structures.Where(s => s.kind == StructureKind.Painting).ToList();
            if (paintings.Count > 0)
            {
                any = true;
                GUILayout.Label(Loc.T("Paintings"), header);
                foreach (var s in paintings)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Loc.T($"A {s.label}, painted in year {s.year}"), label, GUILayout.Width(400));
                    if (GUILayout.Button(Loc.T("Look"), button, GUILayout.Width(Loc.W(Loc.T("Look"), button, 60)))) { Game.Cam.FocusOn(s.pos, Sim.world, false); window = Window.None; }
                    GUILayout.EndHorizontal();
                }
            }
            var graves = Sim.world.structures.Where(s => s.kind == StructureKind.Grave).ToList();
            if (graves.Count > 0)
            {
                any = true;
                GUILayout.Label(Loc.T($"Graves ({graves.Count})"), header);
                foreach (var s in graves.Skip(Mathf.Max(0, graves.Count - 60)))
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Loc.T($"{s.label}, buried in year {s.year}"), label, GUILayout.Width(400));
                    if (GUILayout.Button(Loc.T("Visit"), button, GUILayout.Width(Loc.W(Loc.T("Visit"), button, 60)))) { Game.Cam.FocusOn(s.pos, Sim.world, false); window = Window.None; }
                    GUILayout.EndHorizontal();
                }
            }
            if (!any) GUILayout.Label(Loc.T("No beliefs yet. Stories need words, and graves need someone to feel that the dead still matter."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ their history vs ours

        readonly Dictionary<Idea, int> parsedYears = new Dictionary<Idea, int>();
        int parsedCount = -1;

        int YearOf(Idea i)
        {
            if (Sim.firstYear.TryGetValue(i, out var y)) return y;
            if (parsedCount != Sim.chronicle.entries.Count)
            {
                parsedCount = Sim.chronicle.entries.Count;
                parsedYears.Clear();
                foreach (var e in Sim.chronicle.entries)
                {
                    if (e.kind != EventKind.Discovery || !e.text.EndsWith(" discovered)")) continue;
                    int open = e.text.LastIndexOf('(');
                    if (open < 0) continue;
                    string name = e.text.Substring(open + 1, e.text.Length - open - 1 - " discovered)".Length);
                    for (int k = 0; k < (int)Idea.Count; k++) if (Ideas.Name((Idea)k) == name && !parsedYears.ContainsKey((Idea)k)) parsedYears[(Idea)k] = e.year;
                }
            }
            return parsedYears.TryGetValue(i, out y) ? y : -1;
        }

        static readonly string[] EraRealStart = { "≈3,300,000 years ago", "≈12,000 years ago", "≈7,000 years ago", "≈3,200 years ago", "≈2,300 years ago",
            "the 1770s", "the 1850s", "the 1900s", "the 1970s", "the 2020s and after", "the future", "the far future" };

        void TimelineWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 900, H * 0.82f, "Their history and ours: when each idea appeared");
            GUILayout.BeginArea(area);
            GUILayout.Label(Loc.T("Real humans needed about 300,000 years to go from the first fires to steam engines, then about 250 years to reach computers and the edge of space. Here is how your people are doing, era by era."), small);
            // a bar for each age: when they reached it, against when we did
            int reachedAny = 0;
            for (int era = 0; era < Ideas.EraNames.Length; era++)
            {
                int first = -1;
                foreach (var kv in Sim.firstYear) if (Ideas.Get(kv.Key).era == era && (first < 0 || kv.Value < first)) first = kv.Value;
                if (first < 0 && era > 0) continue;
                reachedAny++;
                GUILayout.BeginHorizontal();
                GUILayout.Label(Loc.T(Ideas.EraNames[era]), bold, GUILayout.Width(200));
                GUILayout.Label(Loc.T(first >= 0 ? $"their year {first}" : "from the start"), new GUIStyle(label) { normal = { textColor = new Color(1f, 0.85f, 0.4f) } }, GUILayout.Width(140));
                GUILayout.Label(Loc.T($"we got there: {EraRealStart[era]}"), small);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            for (int era = 0; era < Ideas.EraNames.Length; era++)
            {
                var ideas = Enumerable.Range(0, (int)Idea.Count).Select(k => Ideas.Get((Idea)k)).Where(d => (int)d.era == era).ToList();
                if (ideas.Count == 0) continue;
                int known = ideas.Count(d => Sim.everDiscovered.Contains(d.id));
                GUILayout.Label(Loc.T($"{Ideas.EraNames[era]}  <color=#999>({known}/{ideas.Count})</color>"), new GUIStyle(header) { richText = true });
                foreach (var d in ideas.OrderBy(d => YearOf(d.id) < 0 ? 99999 : YearOf(d.id)))
                {
                    int y = YearOf(d.id);
                    bool has = Sim.everDiscovered.Contains(d.id);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Loc.T(has ? "✓" : "·"), bold, GUILayout.Width(16));
                    GUILayout.Label(Loc.T(d.name), has ? bold : small, GUILayout.Width(220));
                    GUILayout.Label(Loc.T(has ? (y > 0 ? $"their year {y}" : "discovered") : "not yet"), has ? new GUIStyle(label) { normal = { textColor = new Color(1f, 0.85f, 0.4f) } } : small, GUILayout.Width(120));
                    GUILayout.Label(Loc.T($"real world: {d.realWorld}"), small, GUILayout.Width(200));
                    GUILayout.Label(Loc.T(d.effect), small);
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(8);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ settings

        void SettingsWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 680, 760, "Settings");
            GUILayout.BeginArea(area);
            settingsScroll = GUILayout.BeginScrollView(settingsScroll);
            var wv = Game.WorldView;
            var fx = PostEffects.Instance;
            var au = AudioManager.Instance;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Γλώσσα / Language", small, GUILayout.Width(150));
            int li = System.Array.IndexOf(Loc.Languages, Loc.Lang);
            int nli = GUILayout.SelectionGrid(li, Loc.LanguageNames, 2, button, GUILayout.Width(300));
            if (nli != li && nli >= 0) Loc.Lang = Loc.Languages[nli];
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.Label(Loc.T("Screen"), header);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Resolution"), small, GUILayout.Width(150));
            int rc = DisplaySettings.Choice;
            int nrc = GUILayout.SelectionGrid(rc, Loc.T(DisplaySettings.Names), 3, button, GUILayout.Width(470));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Space(154);
            bool fs = GUILayout.Toggle(DisplaySettings.Fullscreen, Loc.T(" Full screen"), GUILayout.Width(130));
            GUILayout.Label(Loc.T($"now {Screen.width}×{Screen.height}"), small);
            GUILayout.EndHorizontal();
            if (nrc != rc || fs != DisplaySettings.Fullscreen) { DisplaySettings.Choice = nrc; DisplaySettings.Fullscreen = fs; DisplaySettings.Apply(); }
            GUILayout.BeginHorizontal();
            GUILayout.Space(154);
            ShowMap = GUILayout.Toggle(ShowMap, Loc.T(" Island map (X)"), GUILayout.Width(200));
            PauseOnBig = GUILayout.Toggle(PauseOnBig, Loc.T(" Slow down to real time for big moments"));
            GUILayout.EndHorizontal();
            float ui = DisplaySettings.UiSize;
            Slider("Interface size", ref ui, 0.6f, 1.8f, $"{ui * 100:0}%");
            if (Mathf.Abs(ui - DisplaySettings.UiSize) > 0.001f) DisplaySettings.UiSize = ui;
            GUILayout.Space(8);
            GUILayout.Label(Loc.T("Graphics"), header);
            // one click for everything below: for a slower PC, a normal one, a fast one, the fastest
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Graphics preset"), small, GUILayout.Width(150));
            string[] presets = { "Low", "Medium", "High", "Ultra" };
            int pick = GUILayout.SelectionGrid(-1, Loc.T(presets), 4, button, GUILayout.Width(360));
            GUILayout.EndHorizontal();
            if (pick >= 0) ApplyPreset(pick);
            GUILayout.BeginHorizontal();
            wv.shadowsOn = GUILayout.Toggle(wv.shadowsOn, Loc.T(" Shadows"), GUILayout.Width(110));
            if (fx != null) fx.on = GUILayout.Toggle(fx.on, Loc.T(" Film look (fog, light shafts, bloom, colour)"), GUILayout.Width(330));
            GUILayout.EndHorizontal();
            Slider("View distance", ref wv.viewDistance, 400, 3500, $"{wv.viewDistance:0} m");
            Slider("Grass and plants", ref wv.grassDensity, 0, 1, $"{wv.grassDensity * 100:0}%");
            if (fx != null)
            {
                Slider("Bloom", ref fx.bloom, 0, 1.5f, $"{fx.bloom:0.00}");
                Slider("Light shafts", ref fx.shafts, 0, 2, $"{fx.shafts:0.00}");
                Slider("Film grain", ref fx.grain, 0, 0.04f, $"{fx.grain * 100:0.0}");
                Slider("Vignette", ref fx.vignette, 0, 1.2f, $"{fx.vignette:0.00}");
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Quality preset"), small, GUILayout.Width(150));
            var names = QualitySettings.names;
            int q = QualitySettings.GetQualityLevel();
            int nq = GUILayout.SelectionGrid(q, Loc.T(names), Mathf.Min(names.Length, 6), button);
            if (nq != q) QualitySettings.SetQualityLevel(nq, true);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            if (au != null)
            {
                GUILayout.Label(Loc.T("Sound"), header);
                Slider("Master", ref au.master, 0, 1, $"{au.master * 100:0}%");
                Slider("Music", ref au.musicVolume, 0, 1, $"{au.musicVolume * 100:0}%");
                Slider("Nature", ref au.ambienceVolume, 0, 1, $"{au.ambienceVolume * 100:0}%");
                Slider("Voices", ref au.voiceVolume, 0, 1, $"{au.voiceVolume * 100:0}%");
                if (GUI.changed) au.SaveSettings();
            }
            GUILayout.Space(8);
            GUILayout.Label(Loc.T("Game"), header);
            Slider("Autosave every", ref Game.AutosaveMinutes, 0, 60, Game.AutosaveMinutes < 0.5f ? "off" : $"{Game.AutosaveMinutes:0} min");
            float keepF = Game.AutosaveKeep;
            Slider("Autosaves kept", ref keepF, 1, 5, $"{Mathf.RoundToInt(keepF)}");
            if (Mathf.RoundToInt(keepF) != Game.AutosaveKeep) Game.AutosaveKeep = Mathf.RoundToInt(keepF);
            GUILayout.Label(Loc.T($"Saves also when you exit, when you switch away from the game, and with F5 (quick save)."), small);
            GUILayout.Label(Loc.T($"Simulation cost: {Game.LastStepCost:0.000} ms per game minute · {Sim.Population} people · {Sim.world.animals.Count} animals"), small);
            GUILayout.Space(8);
            GUILayout.Label(Loc.T($"Updates (this is version {Application.version})"), header);
            var up = Updater.Instance;
            bool auto = GUILayout.Toggle(Updater.AutoUpdate, Loc.T(" Update automatically (downloads in the background, installs when you exit)"));
            if (auto != Updater.AutoUpdate) Updater.AutoUpdate = auto;
            if (up != null) GUILayout.Label(Loc.T(up.status), small);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Access token"), small, GUILayout.Width(150));
            string tok = GUILayout.PasswordField(Updater.UserToken, '•', GUILayout.Width(300));
            if (tok != Updater.UserToken) Updater.Token = tok;
            if (up != null && GUILayout.Button(Loc.T("Check now"), button, GUILayout.Width(Loc.W(Loc.T("Check now"), button, 100)))) up.CheckNow();
            GUILayout.EndHorizontal();
            GUILayout.Label(Loc.T("Leave empty to use the access built into the game."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        Vector2 settingsScroll;

        /// <summary>A graphics preset: shadows, view distance, plants, the film look and Unity's own quality level.</summary>
        void ApplyPreset(int k)
        {
            var wv = Game.WorldView; var fx = PostEffects.Instance;
            wv.shadowsOn = k >= 1;
            wv.viewDistance = new[] { 700f, 1400f, 2200f, 3200f }[k];
            wv.grassDensity = new[] { 0.25f, 0.55f, 0.8f, 1f }[k];
            if (fx != null)
            {
                fx.on = k >= 1;
                fx.bloom = new[] { 0.3f, 0.6f, 0.8f, 0.9f }[k];
                fx.shafts = new[] { 0f, 0.6f, 1f, 1.2f }[k];
            }
            int levels = QualitySettings.names.Length;
            if (levels > 0) QualitySettings.SetQualityLevel(Mathf.Clamp(Mathf.RoundToInt(k / 3f * (levels - 1)), 0, levels - 1), true);
            PresetsApplied++;
        }
        public static int PresetsApplied;

        void ExitWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 420, 170, "Exit");
            GUILayout.BeginArea(area);
            bool update = Updater.Instance != null && Updater.Instance.state == Updater.State.Ready;
            GUILayout.Label(Loc.T(update ? "The game will be saved, and the new version installed. Exit now?" : "The game will be saved, so you can continue later. Exit now?"), small);
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.T("Save and exit"), button, GUILayout.Width(Loc.W(Loc.T("Save and exit"), button, 140)), GUILayout.Height(30))) Game.ExitGame(false);
            if (update && GUILayout.Button(Loc.T("Update and restart"), button, GUILayout.Width(Loc.W(Loc.T("Update and restart"), button, 150)), GUILayout.Height(30))) Game.ExitGame(true);
            if (GUILayout.Button(Loc.T("Cancel"), button, GUILayout.Width(Loc.W(Loc.T("Cancel"), button, 90)), GUILayout.Height(30))) window = Window.None;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void Slider(string name, ref float v, float min, float max, string right)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T(name), small, GUILayout.Width(150));
            v = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(280));
            GUILayout.Label(Loc.T(right), small, GUILayout.Width(80));
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------ photos and time-lapse

        string photoMessage;
        bool timelapse;
        float timelapseInterval = 2f, timelapseTimer;
        int timelapseFrames;
        string timelapseDir;
        bool capturing;

        string PhotoDir
        {
            get
            {
                string d = Path.Combine(Directory.GetParent(Game.SaveDir).FullName, "Photos");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        public void TakePhoto()
        {
            string path = Path.Combine(PhotoDir, $"Evolution_Y{Sim.world.Year}_D{Sim.world.DayOfYear + 1}_{System.DateTime.Now:HHmmss}.png");
            StartCoroutine(Capture(path, true));
        }

        IEnumerator Capture(string path, bool announce)
        {
            if (capturing) yield break;
            capturing = true;
            bool was = HideUI;
            HideUI = true;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture(announce ? Mathf.Clamp(photoScale, 1, 2) : 1);
            HideUI = was;
            try
            {
                byte[] data = path.EndsWith(".jpg") ? tex.EncodeToJPG(92) : tex.EncodeToPNG();
                File.WriteAllBytes(path, data);
                if (announce) photoMessage = "Saved " + path;
            }
            catch (System.Exception e) { photoMessage = "Could not save photo: " + e.Message; }
            Destroy(tex);
            capturing = false;
        }

        void Update()
        {
            CalendarSkip();
            TownWatchCamera();
            PhotoFocus();
            if (!timelapse || Game == null || Sim == null) return;
            timelapseTimer += Time.unscaledDeltaTime;
            if (timelapseTimer < timelapseInterval) return;
            timelapseTimer = 0;
            timelapseFrames++;
            StartCoroutine(Capture(Path.Combine(timelapseDir, $"frame_{timelapseFrames:00000}.jpg"), false));
        }

        void PhotoWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 760, 640, "Photo mode and time-lapse");
            GUILayout.BeginArea(area);
            GUILayout.Label(Loc.T("F12 hides everything on screen so you can frame a picture with the camera. F11 takes a photo at any time (the interface is left out)."), label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.T("Hide interface (F12)"), button, GUILayout.Width(Loc.W(Loc.T("Hide interface (F12)"), button, 170)))) { HideUI = true; window = Window.None; }
            if (GUILayout.Button(Loc.T("Take photo (F11)"), button, GUILayout.Width(Loc.W(Loc.T("Take photo (F11)"), button, 150)))) TakePhoto();
            if (GUILayout.Button(Loc.T("Open photos folder"), button, GUILayout.Width(Loc.W(Loc.T("Open photos folder"), button, 160)))) Application.OpenURL("file:///" + PhotoDir.Replace('\\', '/'));
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Filter:"), bold, GUILayout.Width(60));
            for (int i = 0; i < PostEffects.FilterNames.Length; i++)
                if (GUILayout.Button(Loc.T(PostEffects.FilterNames[i]), PostEffects.Filter == i ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T(PostEffects.FilterNames[i]), button, 90)))) PostEffects.Filter = i;
            GUILayout.EndHorizontal();
            PhotoExtras();
            GUILayout.Space(10);
            GUILayout.Label(Loc.T("Time-lapse"), header);
            GUILayout.Label(Loc.T("Saves a picture every few real seconds. Leave the camera still (or use documentary mode) and pick a fast speed to watch seasons, villages and forests change."), small);
            Slider("One picture every", ref timelapseInterval, 0.5f, 30f, $"{timelapseInterval:0.0} s");
            GUILayout.BeginHorizontal();
            if (!timelapse)
            {
                if (GUILayout.Button(Loc.T("Start recording"), button, GUILayout.Width(Loc.W(Loc.T("Start recording"), button, 150))))
                {
                    timelapseDir = Path.Combine(PhotoDir, $"Timelapse_{System.DateTime.Now:yyyyMMdd_HHmmss}");
                    Directory.CreateDirectory(timelapseDir);
                    timelapse = true; timelapseFrames = 0; timelapseTimer = 0;
                }
            }
            else if (GUILayout.Button(Loc.T($"Stop ({timelapseFrames} pictures)"), buttonOn, GUILayout.Width(Loc.W(Loc.T($"Stop ({timelapseFrames} pictures)"), buttonOn, 180)))) { timelapse = false; photoMessage = $"Time-lapse saved in {timelapseDir} ({timelapseFrames} pictures)."; }
            GUILayout.EndHorizontal();
            if (photoMessage != null) GUILayout.Label(Loc.T(photoMessage), small);
            PhotoGallery();
            GUILayout.EndArea();
        }
    }
}
