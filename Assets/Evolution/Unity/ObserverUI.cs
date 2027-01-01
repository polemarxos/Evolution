using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The observer's screens: time controls, chronicle, person details, family tree, graphs, knowledge map.</summary>
    public partial class ObserverUI : MonoBehaviour
    {
        public static int DayShown;
        enum Window { None, People, FamilyTree, Population, Knowledge, AI, Help, Mind, Tools, Words, Saves, History, Tribes, Beliefs, Timeline, Settings, Photo, Exit, World, Now, Greats, WhosWho, TownMap, OnNow, Calendar }
        Window window = Window.None;

        public bool MouseOverUI { get; private set; }
        public bool TypingText { get; private set; }

        readonly List<Rect> uiRects = new List<Rect>();
        float scale = 1f;
        Vector2 chronicleScroll, personScroll, windowScroll;
        EventKind? chronicleFilter;
        string seedText;
        bool showChronicle = true, showLabels = true;
        public bool HideUI { get; private set; }
        public void SetHidden(bool hidden) => HideUI = hidden;
        const float Top = 72f;
        int lastEntryCount;

        GUIStyle box, title, small, label, bold, button, buttonOn, thought, aiThought, bubble, header, centered;
        Texture2D white, panelTex, bubbleTex;
        bool stylesReady;

        EvolutionGame Game => EvolutionGame.Instance;
        Simulation Sim => Game.Sim;

        void Start() { seedText = Game.seed.ToString(); }

        // ------------------------------------------------------------ styles

        void Styles()
        {
            if (stylesReady) return;
            white = Tex(Color.white);
            panelTex = Tex(new Color(0.06f, 0.06f, 0.07f, 0.86f));
            bubbleTex = Tex(new Color(1f, 0.98f, 0.92f, 0.92f));
            box = new GUIStyle(GUI.skin.box) { normal = { background = panelTex }, padding = new RectOffset(10, 10, 8, 8) };
            title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.9f, 0.7f) } };
            header = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.85f, 0.6f) } };
            label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.9f, 0.9f, 0.88f) } };
            small = new GUIStyle(label) { fontSize = 11, normal = { textColor = new Color(0.7f, 0.7f, 0.68f) } };
            bold = new GUIStyle(label) { fontStyle = FontStyle.Bold };
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { fontSize = 12 };
            buttonOn = new GUIStyle(button) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.4f) } };
            thought = new GUIStyle(label) { fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.85f, 0.85f, 0.8f) } };
            aiThought = new GUIStyle(thought) { normal = { textColor = new Color(0.75f, 0.9f, 1f) } };
            bubble = new GUIStyle(GUI.skin.box) { normal = { background = bubbleTex, textColor = new Color(0.15f, 0.12f, 0.1f) }, fontSize = 12, wordWrap = true, fontStyle = FontStyle.Italic, padding = new RectOffset(8, 8, 6, 6), alignment = TextAnchor.MiddleCenter };
            stylesReady = true;
        }

        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        Rect Panel(Rect r) { GUI.Box(r, GUIContent.none, box); uiRects.Add(r); return r; }

        // ------------------------------------------------------------ main

        void OnGUI()
        {
            if (Game == null || Sim == null) return;
            HookSim();
            GUI.depth = 0;      // always under the update popup (depth -1000)
            Styles();
            scale = Mathf.Max(0.75f, Screen.height / 1080f) * DisplaySettings.UiSize;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float W = Screen.width / scale, H = Screen.height / scale;
            if (Event.current.type == EventType.Layout) uiRects.Clear();

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F12 && !TypingText) { HideUI = !HideUI; Event.current.Use(); }
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F11 && !TypingText) { TakePhoto(); Event.current.Use(); }
            if (HideUI) { if (Game.Cam.Director) { Subtitles(W, H); Narration(W, H); } if (Game.Cam.Tour) TourCaption(W, H); FinishFrame(); return; }

            if (showLabels && !Game.Cam.Director) DrawLabels();

            if (!Game.started) { StartScreen(W, H); FinishFrame(); return; }

            TopBar(W);
            TownWatchOverlay(W, H);
            if (Game.Cam.Tour) TourCaption(W, H);
            if (Game.Cam.Director) { Subtitles(W, H); Narration(W, H); Hotkeys(); FinishFrame(); return; }
            if (showChronicle) Chronicle(H);
            FutureOverlay(W, H);
            var sel = Game.Selected;
            if (sel != null) PersonPanel(sel, W, H);
            else if (Game.SelectedAnimal != null) AnimalPanel(Game.SelectedAnimal, W, H);
            switch (window)
            {
                case Window.People: PeopleWindow(W, H); break;
                case Window.FamilyTree: FamilyTreeWindow(W, H); break;
                case Window.Population: PopulationWindow(W, H); break;
                case Window.Knowledge: KnowledgeWindow(W, H); break;
                case Window.AI: AIWindow(W, H); break;
                case Window.Help: HelpWindow(W, H); break;
                case Window.Mind: MindWindow(W, H); break;
                case Window.Tools: ToolsWindow(W, H); break;
                case Window.Words: WordsWindow(W, H); break;
                case Window.Saves: SavesWindow(W, H); break;
                case Window.History: HistoryWindow(W, H); break;
                case Window.Greats: GreatsWindow(W, H); break;
                case Window.WhosWho: WhosWhoWindow(W, H); break;
                case Window.TownMap: TownMapWindow(W, H); break;
                case Window.OnNow: OnNowWindow(W, H); break;
                case Window.Calendar: CalendarWindow(W, H); break;
                case Window.Tribes: TribesWindow(W, H); break;
                case Window.Beliefs: BeliefsWindow(W, H); break;
                case Window.Timeline: TimelineWindow(W, H); break;
                case Window.Settings: SettingsWindow(W, H); break;
                case Window.Exit: ExitWindow(W, H); break;
                case Window.Photo: PhotoWindow(W, H); break;
                case Window.World: WorldWindow(W, H); break;
                case Window.Now: NowWindow(W, H); break;
            }
            Hotkeys();
            FinishFrame();
        }

        void FinishFrame()
        {
            Vector2 m = Input.mousePosition; m.y = Screen.height - m.y; m /= scale;
            bool over = false;
            foreach (var r in uiRects) if (r.Contains(m)) over = true;
            MouseOverUI = over;
            TypingText = GUIUtility.keyboardControl != 0;
        }

        void Hotkeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || TypingText) return;
            switch (e.keyCode)
            {
                case KeyCode.P: Toggle(Window.People); break;
                case KeyCode.T: Toggle(Window.FamilyTree); break;
                case KeyCode.G: Toggle(Window.Population); break;
                case KeyCode.K: Toggle(Window.Knowledge); break;
                case KeyCode.H: case KeyCode.F1: Toggle(Window.Help); break;
                case KeyCode.M: Toggle(Window.Mind); break;
                case KeyCode.O: Toggle(Window.Tools); break;
                case KeyCode.V: Toggle(Window.Words); break;
                case KeyCode.F2: Toggle(Window.Saves); break;
                case KeyCode.Y: Toggle(Window.History); break;
                case KeyCode.B: Toggle(Window.Tribes); break;
                case KeyCode.U: Toggle(Window.Beliefs); break;
                case KeyCode.R: Toggle(Window.Timeline); break;
                case KeyCode.I: Toggle(Window.Now); break;
                case KeyCode.N: Game.Cam.SetDirector(!Game.Cam.Director); break;
                case KeyCode.L: showLabels = !showLabels; break;
                case KeyCode.X: ShowMap = !ShowMap; break;
                case KeyCode.Comma: NextMoment(); break;
                case KeyCode.Z: if (SpaceView.Instance != null) { Game.Cam.SetDirector(false); SpaceView.Instance.Cycle(); } break;
                case KeyCode.J: showChronicle = !showChronicle; break;
                case KeyCode.Escape: if (window != Window.None) window = Window.None; else if (Game.Selected != null) Game.Selected = null; else window = Window.Exit; break;
                case KeyCode.Tab: CycleSelection(); break;
            }
        }

        /// <summary>For the visual test: opens the world graphs.</summary>
        public void ShowWorld() { window = Window.World; windowScroll = Vector2.zero; }
        public void ShowNow() { window = Window.Now; windowScroll = Vector2.zero; nowRefresh = 0f; }
        public void CloseWindow() { window = Window.None; }
        public void ShowGreats() { window = Window.Greats; }
        public void ShowStats(int tab) { window = Window.Population; statTab = tab; }
        public void ShowTimeline() { window = Window.History; historyAsLine = true; }
        public void ShowFamily() { window = Window.FamilyTree; }
        public void ShowSettings() { window = Window.Settings; }
        public void ShowSaves() { window = Window.Saves; savesCache = null; }

        void Toggle(Window w) { window = window == w ? Window.None : w; windowScroll = Vector2.zero; }

        void CycleSelection()
        {
            var alive = Sim.people.Where(p => p.alive && p.Stage != LifeStage.Baby).ToList();
            if (alive.Count == 0) return;
            int i = Game.Selected == null ? -1 : alive.IndexOf(Game.Selected);
            Game.Selected = alive[(i + 1) % alive.Count];
            Game.Cam.Follow(true);
        }

        // ------------------------------------------------------------ start screen

        SimOptions setup = new SimOptions();
        bool setupDirty;
        static SimOptions Copy(SimOptions o) => new SimOptions { couples = o.couples, climate = o.climate, predators = o.predators, discovery = o.discovery };

        void StartScreen(float W, float H)
        {
            var r = Panel(new Rect(W / 2 - 330, H / 2 - 330, 660, 660));
            GUILayout.BeginArea(new Rect(r.x + 20, r.y + 16, r.width - 40, r.height - 32));
            GUILayout.Label(Loc.T("EVOLUTION"), new GUIStyle(title) { fontSize = 42, alignment = TextAnchor.MiddleCenter });
            GUILayout.Label(Loc.T("Two couples wake in a cave. They know nothing: not fire, not tools, not words, not which berries kill.\nWatch them think, discover, talk, spread across the islands and climb, step by step, towards the age of machines."), centered);
            GUILayout.Space(10);
            GUILayout.Label(Loc.T("The world"), header);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Founders"), bold, GUILayout.Width(110));
            int c = GUILayout.SelectionGrid(setup.couples - 1, Loc.T(new[] { "1 couple", "2 couples", "3 couples", "4 couples", "5 couples" }), 5, button);
            if (c + 1 != setup.couples) { setup.couples = c + 1; setupDirty = true; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Climate"), bold, GUILayout.Width(110));
            int cl = GUILayout.SelectionGrid(setup.climate + 1, Loc.T(new[] { "Mild", "Temperate", "Harsh (ice age)" }), 3, button);
            if (cl - 1 != setup.climate) { setup.climate = cl - 1; setupDirty = true; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Predators"), bold, GUILayout.Width(110));
            int pr = setup.predators <= 0 ? 0 : setup.predators > 1.5f ? 2 : 1;
            int npr = GUILayout.SelectionGrid(pr, Loc.T(new[] { "None", "Some wolves", "Many" }), 3, button);
            if (npr != pr) { setup.predators = npr == 0 ? 0f : npr == 1 ? 1f : 2f; setupDirty = true; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Discovery pace"), bold, GUILayout.Width(110));
            int dp = setup.discovery < 0.8f ? 0 : setup.discovery > 1.5f ? 2 : 1;
            int ndp = GUILayout.SelectionGrid(dp, Loc.T(new[] { "Slow (most realistic)", "Normal", "Fast" }), 3, button);
            if (ndp != dp) { setup.discovery = ndp == 0 ? 0.5f : ndp == 1 ? 1f : 2f; setupDirty = true; }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("World seed"), bold, GUILayout.Width(110));
            seedText = GUILayout.TextField(seedText, 9, GUILayout.Width(110));
            if (GUILayout.Button(Loc.T("Random"), button, GUILayout.Width(Loc.W(Loc.T("Random"), button, 80)))) { seedText = Random.Range(1, 99999).ToString(); setupDirty = true; }
            if (GUILayout.Button(Loc.T(setupDirty ? "Create this world ●" : "Create world"), button, GUILayout.Width(Loc.W(Loc.T(setupDirty ? "Create this world ●" : "Create world"), button, 150))) && int.TryParse(seedText, out int sd)) { Game.NewWorld(sd, Copy(setup)); setupDirty = false; }
            GUILayout.EndHorizontal();
            GUILayout.Label(Loc.T($"Island {World.Size / 1000f:0.#} × {World.Size / 1000f:0.#} km with {Sim.world.islets.Count} small islands offshore · {Sim.world.ponds.Count} fresh-water ponds · {Sim.world.animals.Count} animals · {Sim.options.Describe()}"), small);
            GUILayout.Space(8);
            AIBlock();
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.T("BEGIN"), new GUIStyle(button) { fontSize = 20, fixedHeight = 44 }))
            {
                if (setupDirty && int.TryParse(seedText, out int sd2)) { Game.NewWorld(sd2, Copy(setup)); setupDirty = false; }
                Game.started = true; GUIUtility.keyboardControl = 0;
            }
            if (GUILayout.Button(Loc.T("Watch as a documentary"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, GUILayout.Width(Loc.W(Loc.T("Watch as a documentary"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, 190))))
            {
                if (setupDirty && int.TryParse(seedText, out int sd3)) { Game.NewWorld(sd3, Copy(setup)); setupDirty = false; }
                Game.started = true; Game.speedIndex = 4; Game.Cam.SetDirector(true); GUIUtility.keyboardControl = 0;
            }
            if (GUILayout.Button(Loc.T("Load a saved world"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, GUILayout.Width(Loc.W(Loc.T("Load a saved world"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, 160)))) { Game.started = true; window = Window.Saves; Game.speedIndex = 0; }
            var upd = Updater.Instance;
            if (upd != null && GUILayout.Button(Loc.T("Check for updates"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, GUILayout.Width(Loc.W(Loc.T("Check for updates"), new GUIStyle(button) { fontSize = 14, fixedHeight = 44 }, 160)))) upd.CheckNow();
            GUILayout.EndHorizontal();
            if (upd != null && !string.IsNullOrEmpty(upd.status) && upd.state != Updater.State.Idle) GUILayout.Label(Loc.T(upd.status), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Label(Loc.T("Space = pause · 1-8 = speed · WASD/QE fly · right mouse look · click a person · F follow · N documentary · H help"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            GUILayout.EndArea();
        }

        void AIBlock()
        {
            var mind = Game.Mind;
            GUILayout.Label(Loc.T("AI inner thoughts (optional)"), header);
            GUILayout.Label(Loc.T($"Your graphics card: {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsMemorySize / 1024f:0.#} GB. Chosen model: {mind.model.label}."), small);
            GUILayout.Label(Loc.T(mind.status), label);
            GUILayout.BeginHorizontal();
            if (mind.state == MindService.State.Ready || mind.state == MindService.State.Starting || mind.state == MindService.State.Downloading)
            {
                if (GUILayout.Button(Loc.T("Turn AI off"), button, GUILayout.Width(Loc.W(Loc.T("Turn AI off"), button, 140)))) mind.Disable();
            }
            else
            {
                string text = mind.Installed ? "Turn AI thoughts on" : $"Download & turn on ({mind.DownloadBytes / 1e9f:0.0} GB)";
                if (GUILayout.Button(Loc.T(text), button, GUILayout.Width(Loc.W(Loc.T(text), button, 260)))) mind.Enable();
            }
            GUILayout.EndHorizontal();
            if (mind.state == MindService.State.Downloading)
            {
                var pr = GUILayoutUtility.GetRect(200, 10, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(pr, Tex2(new Color(0.2f, 0.2f, 0.2f)));
                GUI.DrawTexture(new Rect(pr.x, pr.y, pr.width * mind.progress, pr.height), Tex2(new Color(0.4f, 0.75f, 0.4f)));
            }
            GUILayout.Label(Loc.T("Saved in: " + mind.Root), small);
            GUILayout.Label(Loc.T("Without the AI, people still think in their own simple words. The AI runs only on your PC."), small);
        }

        readonly Dictionary<Color, Texture2D> colorTex = new Dictionary<Color, Texture2D>();
        Texture2D Tex2(Color c) { if (!colorTex.TryGetValue(c, out var t)) { t = Tex(c); colorTex[c] = t; } return t; }

        // ------------------------------------------------------------ top bar

        GUIStyle barBold, barLabel, menuBtn, menuBtnOn, chronHeader; bool menuTight;
        void TopBar(float W)
        {
            var w = Sim.world;
            Panel(new Rect(0, 0, W, 66));
            GUILayout.BeginArea(new Rect(8, 5, W - 16, 28));
            GUILayout.BeginHorizontal();
            string hh = ((int)w.HourOfDay).ToString("00") + ":" + ((int)(w.minute % 60)).ToString("00");
            bool snow = w.raining && w.TemperatureAt(w.caveEntrance) < 1f;
            string weather = w.ash > 0.1f ? "ash in the sky" : w.storm ? (snow ? "blizzard" : "storm") : w.raining ? (snow ? "snow" : "rain") : w.IsNight ? "night" : "clear";
            // the speed buttons go on the right; the lines on the left get their natural width (they used to wrap in
            // Greek and spill onto the menu row), and the last of them is dropped when the screen is too narrow
            float speedsW = 0f;
            for (int i = 0; i < EvolutionGame.SpeedNames.Length; i++) { string sn0 = Loc.T(EvolutionGame.SpeedNames[i]); speedsW += Mathf.Max(i == 0 ? 52 : 72, button.CalcSize(new GUIContent(sn0)).x + 10) + 4f; }
            float room = W - 16f - speedsW - 10f;
            barBold ??= new GUIStyle(bold) { wordWrap = false, clipping = TextClipping.Clip };
            barLabel ??= new GUIStyle(label) { wordWrap = false, clipping = TextClipping.Clip, richText = true };
            string status = Loc.T($"Year {w.Year} · {w.Season} · Day {w.DayOfYear % 90 + 1} · {hh} · {weather} · {w.TemperatureAt(w.caveEntrance):0}°C");
            float stW = Mathf.Min(room, barBold.CalcSize(new GUIContent(status)).x + 6f);
            GUILayout.Label(status, barBold, GUILayout.Width(stW)); room -= stW + 4f;
            var t0 = Sim.tribes.FirstOrDefault(t => !t.extinct) ?? Sim.tribes[0];
            var lex = t0.lexicon;
            float iq = 0; int n = 0; foreach (var p in Sim.people) if (p.alive && p.AgeYears >= 6) { iq += p.IQ; n++; }
            int tribes = Sim.tribes.Count(t => !t.extinct);
            string eraLine = Loc.T($"<color=#ffd27a>{Ideas.EraNames[(int)Sim.tribes.Max(t => t.era)]}</color> · People {Sim.Population}{(tribes > 1 ? $" in {tribes} tribes" : "")} · Ideas {Sim.everDiscovered.Count}/{(int)Idea.Count} · Words {lex.words.Count} · IQ {(n > 0 ? iq / n : 0):0}");
            float erW = Mathf.Min(Mathf.Max(0f, room), barLabel.CalcSize(new GUIContent(eraLine)).x + 6f);
            if (erW > 60f) { GUILayout.Label(eraLine, barLabel, GUILayout.Width(erW)); room -= erW + 4f; }
            // the wider world, once there are towns: how many live in them, how warm it has got, how far the sea has risen
            float townAll = 0f; foreach (var tt in Sim.tribes) if (!tt.extinct) townAll += tt.townsfolk;
            if (townAll >= 1f)
            {
                string worldLine = Loc.T($"Towns {FormatBig(townAll)}") + (w.carbon > 2f ? Loc.T($" · warming +{w.Warming:0.0}°C") : "") + (w.seaRise > 0.02f ? Loc.T($" · sea +{w.seaRise * 100f:0} cm") : "");
                var wst = new GUIStyle(barLabel) { normal = { textColor = w.Warming > 1.5f ? new Color(1f, 0.6f, 0.4f) : new Color(0.75f, 0.85f, 1f) } };
                float wlW = wst.CalcSize(new GUIContent(worldLine)).x + 6f;
                if (wlW <= room && GUILayout.Button(worldLine, wst, GUILayout.Width(wlW))) Toggle(Window.World);
            }
            GUILayout.FlexibleSpace();
            for (int i = 0; i < EvolutionGame.SpeedNames.Length; i++)
                { string sn = Loc.T(EvolutionGame.SpeedNames[i]); if (GUILayout.Button(sn, Game.speedIndex == i ? buttonOn : button, GUILayout.Width(Mathf.Max(i == 0 ? 52 : 72, button.CalcSize(new GUIContent(sn)).x + 10)))) Game.speedIndex = i; }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(8, 36, W - 16, 26));
            GUILayout.BeginHorizontal();
            // the menu row: if all the buttons do not fit (Greek words are long, at 1280 wide "Exit" was cut off),
            // they get a smaller font and are squeezed to fit
            string[] menuNames = { "Now", "People", "Family", "Graph", "Knowledge", "Minds", "Tools", "Words", "Tribes", "Beliefs", "History", "Great minds", "Real history", "World", "Big moments (,)", "Documentary (N)", "Photo", "Save", "Settings", "AI", "?", "Exit" };
            float[] menuMin = { 50, 62, 62, 56, 80, 56, 52, 56, 58, 62, 62, 80, 92, 56, 116, 120, 56, 50, 70, 36, 26, 44 };
            float want = 0f; for (int i = 0; i < menuNames.Length; i++) want += Mathf.Max(menuMin[i], button.CalcSize(new GUIContent(Loc.T(menuNames[i]))).x + 10) + 4f;
            want = want * 1.06f + 12f;      // CalcSize comes out a little short for the Greek letters
            float squeeze = Mathf.Min(1f, (W - 16f) / Mathf.Max(1f, want));
            bool tight = squeeze < 0.97f;
            if (menuBtn == null || tight != menuTight)
            {
                menuTight = tight; menuBtn = new GUIStyle(button); menuBtnOn = new GUIStyle(buttonOn);
                if (tight) { int mfs = Mathf.Max(9, (button.fontSize > 0 ? button.fontSize : 12) - 2); menuBtn.fontSize = menuBtnOn.fontSize = mfs; menuBtn.padding = new RectOffset(2, 2, button.padding.top, button.padding.bottom); menuBtnOn.padding = new RectOffset(2, 2, buttonOn.padding.top, buttonOn.padding.bottom); }
            }
            float Wd(string tt, float width) => squeeze >= 0.97f ? Mathf.Max(width, button.CalcSize(new GUIContent(tt)).x + 10) : Mathf.Max(width, button.CalcSize(new GUIContent(tt)).x + 10) * squeeze - 4f * (1f - squeeze);
            void B(string text, Window win, float width) { string tt = Loc.T(text); if (GUILayout.Button(tt, window == win ? menuBtnOn : menuBtn, GUILayout.Width(Wd(tt, width)))) Toggle(win); }
            B("Now", Window.Now, 50); B("People", Window.People, 62); B("Family", Window.FamilyTree, 62); B("Graph", Window.Population, 56); B("Knowledge", Window.Knowledge, 80);
            B("Minds", Window.Mind, 56); B("Tools", Window.Tools, 52); B("Words", Window.Words, 56); B("Tribes", Window.Tribes, 58);
            B("Beliefs", Window.Beliefs, 62); B("History", Window.History, 62); B("Great minds", Window.Greats, 80); B("Who's who", Window.WhosWho, 76); B("Town map", Window.TownMap, 74); B("On now", Window.OnNow, 62); B("Calendar", Window.Calendar, 70); B("Real history", Window.Timeline, 92); B("World", Window.World, 56);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T("Big moments (,)"), menuBtn, GUILayout.Width(Wd(Loc.T("Big moments (,)"), 116)))) NextMoment();
            if (GUILayout.Button(Loc.T("Town tour"), Game.Cam.Tour ? menuBtnOn : menuBtn, GUILayout.Width(Wd(Loc.T("Town tour"), 80)))) Game.Cam.SetTour(!Game.Cam.Tour);
            if (GUILayout.Button(Loc.T("Documentary (N)"), Game.Cam.Director ? menuBtnOn : menuBtn, GUILayout.Width(Wd(Loc.T("Documentary (N)"), 120)))) Game.Cam.SetDirector(!Game.Cam.Director);
            B("Photo", Window.Photo, 56); B("Save", Window.Saves, 50); B("Settings", Window.Settings, 70); B("AI", Window.AI, 36); B("?", Window.Help, 26); B("Exit", Window.Exit, 44);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        GUIStyle subStyle, subShadow;
        GUIStyle tourStyle, tourShadow;
        /// <summary>Round sixteen: the name of the place the town tour is visiting, low on the screen.</summary>
        void TourCaption(float W, float H)
        {
            var text = Game.Cam.TourStop; if (string.IsNullOrEmpty(text)) return;
            tourStyle ??= new GUIStyle(label) { fontSize = 26, alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Italic, wordWrap = true, normal = { textColor = new Color(1f, 0.95f, 0.82f) } };
            tourShadow ??= new GUIStyle(tourStyle) { normal = { textColor = new Color(0, 0, 0, 0.85f) } };
            string town = Game.Cam.TourTown; if (!string.IsNullOrEmpty(town)) text += "\n<size=17>" + Loc.T(town) + "</size>";
            if (AudioManager.LastLine != null && Time.unscaledTime - AudioManager.LastLineAt < 3.5f) text = "<size=19>«" + AudioManager.LastLine + "»</size>\n" + text;      // round twenty: what someone in the scene just said
            tourStyle.richText = tourShadow.richText = true;
            var r = new Rect(W * 0.15f, H - 170f, W * 0.7f, 120f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, tourShadow);
            GUI.Label(r, text, tourStyle);
        }

        void Subtitles(float W, float H)
        {
            if (ObserverCamera.CutFade > 0.01f)
            {
                var gc0 = GUI.color; GUI.color = new Color(0, 0, 0, Mathf.Clamp01(ObserverCamera.CutFade * 1.3f) * 0.95f);
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = gc0;
                if (Event.current.type == EventType.Repaint) ObserverCamera.CutFade = Mathf.Max(0f, ObserverCamera.CutFade - Time.unscaledDeltaTime * 2.5f);
            }
            // cinema bars: the frame becomes wide (2.39:1) in documentary mode
            float barH = Mathf.Max(0f, (H - W / 2.39f) * 0.5f);
            if (barH > 1f)
            {
                var gc = GUI.color; GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, W, barH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, H - barH, W, barH), Texture2D.whiteTexture);
                GUI.color = gc;
            }
            var text = Game.Cam.Subtitle;
            if (string.IsNullOrEmpty(text)) return;
            subStyle ??= new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Italic, wordWrap = true, normal = { textColor = new Color(1f, 0.97f, 0.9f) } };
            subShadow ??= new GUIStyle(subStyle) { normal = { textColor = new Color(0, 0, 0, 0.85f) } };
            float a = Mathf.Clamp01(Game.Cam.SubtitleAge * 2f) * Mathf.Clamp01((11f - Game.Cam.SubtitleAge) / 1.5f);
            var r = new Rect(W * 0.15f, H - Mathf.Max(170f, barH + 120f), W * 0.7f, 130);
            var c = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), Loc.T(text), subShadow);
            GUI.Label(r, Loc.T(text), subStyle);
            GUI.color = c;
            if (!HideUI) GUI.Label(new Rect(0, H - 30, W, 24), Loc.T("Documentary mode: the camera picks its own shots. Move (WASD) or press N to take control. F12 hides everything."), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        // ------------------------------------------------------------ chronicle

        static Color KindColor(EventKind k) => k switch
        {
            EventKind.Birth => new Color(0.6f, 0.9f, 0.6f),
            EventKind.Death => new Color(0.95f, 0.55f, 0.5f),
            EventKind.Discovery => new Color(1f, 0.85f, 0.35f),
            EventKind.Milestone => new Color(1f, 0.7f, 0.3f),
            EventKind.Lost => new Color(0.8f, 0.5f, 0.9f),
            EventKind.Danger => new Color(1f, 0.6f, 0.3f),
            EventKind.Bond => new Color(0.95f, 0.65f, 0.8f),
            EventKind.Learned => new Color(0.6f, 0.8f, 1f),
            EventKind.Tribe => new Color(0.7f, 0.9f, 0.95f),
            EventKind.Language => new Color(0.85f, 0.95f, 0.6f),
            _ => new Color(0.75f, 0.75f, 0.72f)
        };

        void Chronicle(float H)
        {
            var r = Panel(new Rect(8, Top, 404, H - Top - 8));
            GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));
            GUILayout.BeginHorizontal();
            chronHeader ??= new GUIStyle(header) { wordWrap = false };
            GUILayout.Label(Loc.T("Chronicle"), chronHeader, GUILayout.Width(chronHeader.CalcSize(new GUIContent(Loc.T("Chronicle"))).x + 4f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T("All"), chronicleFilter == null ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("All"), chronicleFilter == null ? buttonOn : button, 36)))) chronicleFilter = null;
            if (GUILayout.Button(Loc.T("Ideas"), chronicleFilter == EventKind.Discovery ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("Ideas"), chronicleFilter == EventKind.Discovery ? buttonOn : button, 48)))) chronicleFilter = EventKind.Discovery;
            if (GUILayout.Button(Loc.T("Big"), chronicleFilter == EventKind.Milestone ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("Big"), chronicleFilter == EventKind.Milestone ? buttonOn : button, 36)))) chronicleFilter = EventKind.Milestone;
            if (GUILayout.Button(Loc.T("Life"), chronicleFilter == EventKind.Birth ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("Life"), chronicleFilter == EventKind.Birth ? buttonOn : button, 40)))) chronicleFilter = EventKind.Birth;
            if (GUILayout.Button(Loc.T("Hide"), button, GUILayout.Width(Loc.W(Loc.T("Hide"), button, 42)))) showChronicle = false;
            GUILayout.EndHorizontal();

            var entries = Sim.chronicle.entries;
            if (entries.Count != lastEntryCount) { lastEntryCount = entries.Count; chronicleScroll.y = float.MaxValue; }
            chronicleScroll = GUILayout.BeginScrollView(chronicleScroll);
            int shown = 0;
            for (int i = chronicleFilter == EventKind.Milestone ? 0 : Mathf.Max(0, entries.Count - 400); i < entries.Count; i++)
            {
                var e = entries[i];
                if (chronicleFilter == EventKind.Discovery && e.kind != EventKind.Discovery && e.kind != EventKind.Milestone && e.kind != EventKind.Lost) continue;
                if (chronicleFilter == EventKind.Milestone && e.kind != EventKind.Milestone) continue;      // the big moments only: new ages, firsts, launches
                if (chronicleFilter == EventKind.Birth && e.kind != EventKind.Birth && e.kind != EventKind.Death && e.kind != EventKind.Bond) continue;
                if (chronicleFilter == null && e.kind == EventKind.Learned && entries.Count > 60) continue;   // keep it readable
                var st = new GUIStyle(label) { normal = { textColor = KindColor(e.kind) } };
                if (GUILayout.Button($"<b>{Loc.YD(e.year, e.day)}</b>  {Loc.T(e.text)}", new GUIStyle(st) { richText = true }))
                {
                    var p = Sim.Get(e.personId);
                    if (p != null && p.alive) { Game.Selected = p; Game.Cam.Follow(true); }
                    else Game.Cam.FocusOn(e.where, Sim.world, false);
                }
                shown++;
            }
            if (shown == 0) GUILayout.Label(Loc.T("Nothing yet."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ person

        void Bar(string name, float value01, Color c, string right = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T(name), small, GUILayout.Width(Loc.Greek ? 98 : 80));
            var r = GUILayoutUtility.GetRect(120, 12, GUILayout.ExpandWidth(true));
            r.y += 4; r.height = 9;
            GUI.DrawTexture(r, Tex2(new Color(0.18f, 0.18f, 0.18f)));
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value01), r.height), Tex2(c));
            if (right != null) GUILayout.Label(Loc.T(right), small, GUILayout.Width(44));
            GUILayout.EndHorizontal();
        }

        string NameLink(int id) { var p = Sim.Get(id); return p == null ? "—" : p.name + (p.alive ? "" : " †"); }

        /// <summary>What an animal feels: cold, heat, fear, hunger, the comfort of its herd.</summary>
        void AnimalPanel(Animal a, float W, float H)
        {
            var r = Panel(new Rect(W - 398, Top, 390, 290));
            GUILayout.BeginArea(new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 16));
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T(a.species.ToString()), title);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", button, GUILayout.Width(26))) Game.SelectedAnimal = null;
            GUILayout.EndHorizontal();
            string owner = a.ownerTribe >= 0 && a.ownerTribe < Sim.tribes.Count ? Loc.T($"tame, of {Sim.tribes[a.ownerTribe].name}") : Loc.T("wild");
            GUILayout.Label(Loc.T($"{(int)(a.ageDays / World.DaysPerYear)} years old · {owner} · feels {a.mood ?? "calm"}"), label);
            GUILayout.Space(6);
            Bar("Content", a.calm, new Color(1f, 0.85f, 0.35f));
            Bar("Health", a.health, new Color(0.3f, 0.85f, 0.35f));
            Bar("Cold", a.cold, new Color(0.6f, 0.85f, 1f));
            Bar("Hot", a.heat, new Color(1f, 0.55f, 0.2f));
            Bar("Fear", a.fear, new Color(0.75f, 0.55f, 0.95f));
            if (a.species == Species.Wolf) Bar("Hunger", a.hunger, new Color(1f, 0.6f, 0.2f));
            Bar(a.ownerTribe >= 0 ? "Attached" : "With herd", a.bond, new Color(1f, 0.5f, 0.6f));
            GUILayout.EndArea();
        }

        void PersonPanel(Person p, float W, float H)
        {
            var r = Panel(new Rect(W - 398, Top, 390, H - Top - 8));
            GUILayout.BeginArea(new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 16));
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T(p.name), title);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T(Game.Cam.Following ? "Stop follow" : "Follow (F)"), button, GUILayout.Width(Loc.W(Loc.T(Game.Cam.Following ? "Stop follow" : "Follow (F)"), button, 96)))) Game.Cam.Follow(!Game.Cam.Following);
            if (Game.Cam.Following) { string fv = Loc.T(ObserverCamera.FollowViews[Game.Cam.FollowView]) + " (V)"; if (GUILayout.Button(fv, button, GUILayout.Width(Loc.W(fv, button, 96)))) Game.Cam.FollowView = (Game.Cam.FollowView + 1) % 3; }
            { string bm = Loc.T(IsBookmarked(p) ? "★ Bookmarked" : "☆ Bookmark"); if (GUILayout.Button(bm, IsBookmarked(p) ? buttonOn : button, GUILayout.Width(Loc.W(bm, button, 96)))) ToggleBookmark(p); }
            if (GUILayout.Button(Loc.T("X"), button, GUILayout.Width(Loc.W(Loc.T("X"), button, 26)))) Game.Selected = null;
            GUILayout.EndHorizontal();

            if (p.epithet != null) GUILayout.Label("<i>" + Loc.T(p.name) + " " + Epithet(p) + "</i>", new GUIStyle(bold) { richText = true, normal = { textColor = new Color(1f, 0.82f, 0.45f) } });
            string age = p.AgeYears < 1 ? $"{(int)p.ageDays} days" : $"{(int)p.AgeYears} years";
            string status = p.alive ? $"{p.Stage}, {age}" : $"Died of {p.causeOfDeath}, {age}";
            GUILayout.Label(Loc.T($"{(p.sex == Sex.Female ? "Woman" : "Man")} · {status} · generation {p.generation + 1} · {Sim.TribeOf(p).name}"), label);
            var tribe = Sim.TribeOf(p);
            string roleText = tribe.leaderId == p.id ? "Leader" : p.role.ToString();
            GUILayout.Label(Loc.T($"Role: <b>{roleText}</b> · {Looks(p)}" + (p.onBoat ? " · <color=#9cf>at sea in a canoe</color>" : "")), new GUIStyle(label) { richText = true });
            { var trade = Sim.TownTrade(p); if (trade != null) GUILayout.Label(Loc.T("In town: ") + "<b>" + Loc.T(trade) + "</b>", new GUIStyle(label) { richText = true }); }
            // round twenty: where they have been today, in town
            if (p.dayLog != null && p.dayOf == Sim.world.Day && p.dayLog.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                int from = Mathf.Max(0, p.dayLog.Count - 8);
                for (int i = from; i < p.dayLog.Count; i++) { var (m, w) = p.dayLog[i]; if (sb.Length > 0) sb.Append(" · "); sb.Append($"{m / 60:00}:{m % 60:00} ").Append(Loc.T(w)); }
                GUILayout.Label(Loc.T("Today: ") + sb, new GUIStyle(small) { richText = true, wordWrap = true });
                DayShown = p.dayLog.Count;
            }
            GUILayout.Label(Loc.T("Character: " + Character(p)), small);
            if (!string.IsNullOrEmpty(p.nameMeaning)) GUILayout.Label(Loc.T($"In their tongue, \"{p.name}\" means \"{p.nameMeaning}\"."), small);
            GUILayout.Label(Loc.T($"Mother: {NameLink(p.motherId)} · Father: {NameLink(p.fatherId)} · Mate: {NameLink(p.partnerId)}"), small);
            var kids = Sim.people.Where(o => o.motherId == p.id || o.fatherId == p.id).ToList();
            if (kids.Count > 0) GUILayout.Label(Loc.T("Children: " + string.Join(", ", kids.Select(k => k.name + (k.alive ? "" : " †")))), small);
            GUILayout.Label(Loc.T($"Intelligence {p.IQ:0} (born {55 + p.genes.intelligence * 60:0}, upbringing +{p.nurture:0.0}) · discoveries {p.discoveries} · words invented {p.wordsCoined}"), small);
            if (p.inbreeding > 0.01f) GUILayout.Label(Loc.T($"Parents were close kin (inbreeding {p.inbreeding:0.000})"), new GUIStyle(small) { normal = { textColor = new Color(1f, 0.7f, 0.5f) } });

            personScroll = GUILayout.BeginScrollView(personScroll);
            if (p.alive)
            {
                GUILayout.Label(Loc.T($"Now: {Describe(p)}"), bold);
                if (p.pregnant) GUILayout.Label(Loc.T($"Pregnant (day {Sim.world.Day - p.conceivedDay} of 270)"), small);
                GUILayout.Space(4);
                Bar("Mood", p.mood, Color.Lerp(new Color(0.5f, 0.5f, 0.75f), new Color(1f, 0.85f, 0.35f), p.mood), p.mood > 0.75f ? "happy" : p.mood < 0.3f ? "low" : "");
                if (p.grief > 0.05f) Bar("Grief", p.grief, new Color(0.55f, 0.55f, 0.7f));
                if (p.inspiredUntil > Sim.world.Day) GUILayout.Label(Loc.T($"Inspired: a dream or story about {Ideas.Name(p.inspiredBy).ToLower()} keeps coming back."), new GUIStyle(small) { normal = { textColor = new Color(0.8f, 0.9f, 1f) } });
                Bar("Health", p.health, new Color(0.4f, 0.8f, 0.4f));
                Bar("Hunger", p.hunger, new Color(0.9f, 0.6f, 0.2f));
                Bar("Thirst", p.thirst, new Color(0.3f, 0.6f, 0.95f));
                Bar("Tired", p.fatigue, new Color(0.6f, 0.5f, 0.9f));
                Bar("Cold", p.bodyHeat, new Color(0.6f, 0.85f, 1f), $"{Sim.FeltTemperature(p):0}°C");
                if (p.pain > 0.05f) Bar("Pain", p.pain, new Color(0.95f, 0.3f, 0.25f), p.burn > 0.2f ? "burn" : p.injury > 0.2f ? "wound" : p.sickness > 0.2f ? "sick" : "");
                if (p.fear > 0.05f) Bar("Fear", p.fear, new Color(0.75f, 0.55f, 0.95f));
                if (p.grief > 0.05f) Bar("Grief", p.grief, new Color(0.45f, 0.5f, 0.65f));
                if (p.anger > 0.05f) Bar("Anger", p.anger, new Color(0.9f, 0.45f, 0.15f));
                if (p.joy > 0.05f) Bar("Joy", p.joy, new Color(1f, 0.9f, 0.4f));
                if (p.heat > 0.05f) Bar("Hot", p.heat, new Color(1f, 0.55f, 0.2f));
                if (p.love > 0.05f) Bar("Love", p.love, new Color(1f, 0.45f, 0.55f), p.lovedName);
                if (p.loneliness > 0.2f) Bar("Lonely", p.loneliness, new Color(0.5f, 0.65f, 0.8f));
                if (p.sickness > 0.02f) Bar("Sick", p.sickness, new Color(0.6f, 0.8f, 0.3f));
                if (p.injury > 0.02f) Bar("Wounded", p.injury, new Color(0.9f, 0.3f, 0.3f));
                if (p.fear > 0.05f) Bar("Fear", p.fear, new Color(0.95f, 0.4f, 0.6f));
            }

            GUILayout.Space(6);
            GUILayout.Label(Loc.T("Thoughts"), header);
            for (int i = p.thoughts.Count - 1, n = 0; i >= 0 && n < 12; i--, n++)
            {
                var t = p.thoughts[i];
                long ago = Sim.world.minute - t.minute;
                string when = ago < 60 ? "just now" : ago < 1440 ? $"{ago / 60}h ago" : $"{ago / 1440}d ago";
                GUILayout.Label((t.fromAI ? "✦ " : "") + $"\"{Loc.T(t.text)}\"  <size=10><color=#888>{Loc.T(when)}</color></size>", new GUIStyle(t.fromAI ? aiThought : thought) { richText = true });
            }

            if (p.life.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label(Loc.T("Life story"), header);
                if (p.kills + p.heals + p.taught > 0)
                    GUILayout.Label(Loc.T($"Animals brought down: {p.kills} · sick tended: {p.heals} · lessons given: {p.taught}"), small);
                foreach (var e in p.life)
                    GUILayout.Label($"<color=#9a9>{Loc.T($"Year {e.year}, age {e.age}")}</color>  {Loc.T(e.text)}", new GUIStyle(small) { richText = true, wordWrap = true });
            }
            GUILayout.Space(6);
            GUILayout.Label(Loc.T("Knows"), header);
            if (p.skills.Count == 0) GUILayout.Label(Loc.T("Nothing yet."), small);
            foreach (var kv in p.skills.OrderByDescending(k => k.Value))
            {
                string from = p.learnedFrom.TryGetValue(kv.Key, out var f) ? f : "";
                Bar(Ideas.Name(kv.Key), kv.Value, new Color(1f, 0.8f, 0.35f), (kv.Value * 100).ToString("0") + "%");
                GUILayout.Label(Loc.T("   " + from), small);
            }
            var safe = p.foodBeliefs.Where(k => k.Value == FoodBelief.Safe && Items.Get(k.Key).isFood).Select(k => Items.Name(k.Key)).ToList();
            var bad = p.foodBeliefs.Where(k => k.Value == FoodBelief.Harmful).Select(k => Items.Name(k.Key)).ToList();
            if (safe.Count > 0) GUILayout.Label(Loc.T("Good to eat: " + string.Join(", ", safe)), small);
            if (bad.Count > 0) GUILayout.Label(Loc.T("Never eat: " + string.Join(", ", bad)), new GUIStyle(small) { normal = { textColor = new Color(1f, 0.6f, 0.5f) } });

            if (p.ideaStory.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label(Loc.T("How the ideas formed in this mind"), header);
                foreach (var kv in p.ideaStory)
                {
                    GUILayout.Label(Loc.T((p.Knows(kv.Key) ? "✓ " : "… ") + Ideas.Name(kv.Key)), bold);
                    int start = Mathf.Max(0, kv.Value.Count - 6);
                    for (int i = start; i < kv.Value.Count; i++) GUILayout.Label(Loc.T("   " + kv.Value[i]), small);
                }
            }
            var held = HeldTools(p);
            if (held.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label(Loc.T("Tools"), header);
                foreach (var it in held)
                {
                    var rec = Sim.LastToolBy(p, it);
                    GUILayout.Label(Loc.T(rec != null ? $"{Items.Name(it)}: made by {rec.maker} (Y{rec.year} D{rec.day}) from {rec.materials}; {rec.method}" : Items.Name(it)), small);
                }
            }

            GUILayout.Space(6);
            GUILayout.Label(Loc.T("Inherited traits"), header);
            for (int i = 0; i < 8; i++) Bar(Genome.TraitNames[i], p.genes[i], new Color(0.55f, 0.75f, 0.95f));

            GUILayout.Space(6);
            if (p.inventory.Count > 0 || p.wearsClothes)
                GUILayout.Label(Loc.T("Carrying: " + string.Join(", ", p.inventory.Select(kv => $"{Items.Name(kv.Key)} ×{kv.Value}")) + (p.wearsClothes ? (p.clothesCloth ? " · wears woven cloth" : " · wears hide clothes") : " · naked")), small);
            var friends = p.affinity.OrderByDescending(k => k.Value).Take(4).Select(k => Sim.Get(k.Key)).Where(o => o != null && o.alive).Select(o => o.name);
            if (friends.Any()) GUILayout.Label(Loc.T("Closest to: " + string.Join(", ", friends)), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>The name the band calls someone by, in the right gender for Greek.</summary>
        public static string Epithet(Person p)
        {
            bool f = p.sex == Sex.Female;
            string en = Simulation.EpithetText(p.epithet, f);
            return Loc.T(f && Loc.Greek ? en + "|f" : en);
        }

        /// <summary>A few words on temperament, from the inherited traits.</summary>
        static string Character(Person p)
        {
            var g = p.genes;
            bool fem = p.sex == Sex.Female && Loc.Greek;
            string F(string k) => fem ? k + "|f" : k;
            var w = new List<string>();
            if (g.curiosity > 0.68f) w.Add(F("curious")); else if (g.curiosity < 0.25f) w.Add(F("set in their ways"));
            if (g.caution < 0.3f) w.Add(F("bold")); else if (g.caution > 0.72f) w.Add(F("careful"));
            if (g.sociability > 0.7f) w.Add(F("warm")); else if (g.sociability < 0.3f) w.Add(F("quiet"));
            if (g.strength > 0.75f) w.Add(F("strong"));
            if (g.intelligence > 0.75f) w.Add(F("quick-witted"));
            if (p.anger > 0.5f) w.Add(F("angry"));
            if (w.Count == 0) w.Add(F("easy-going"));
            return string.Join(", ", w.Select(x => Loc.T(x)));
        }

        static string Looks(Person p)
        {
            var g = p.genes;
            string skin = g.skinTone < 0.36f ? "light skin" : g.skinTone < 0.68f ? "olive skin" : "dark skin";
            string hair = p.AgeYears > 55 ? "white hair" : p.AgeYears > 42 ? "greying hair" : g.hairColor < 0.45f ? "black hair" : g.hairColor < 0.8f ? (g.hairColor > 0.65f ? "auburn hair" : "brown hair") : "fair hair";
            bool fem = p.sex == Sex.Female && Loc.Greek;     // Greek adjectives agree with a woman: ψηλή, λιγνή
            string F(string k) => fem ? k + "|f" : k;
            string build = g.height > 0.65f ? F("tall") : g.height < 0.35f ? F("short") : "medium height";
            float e = g.eyeColor;
            string eyes = e < 0.35f ? "dark eyes" : e < 0.55f ? "brown eyes" : e < 0.68f ? "hazel eyes" : e < 0.8f ? "green eyes" : e < 0.9f ? "grey eyes" : "blue eyes";
            string body = g.build > 0.66f ? F("stocky") : g.build < 0.34f ? F("slender") : null;
            string marks = p.scars > 2 ? "many scars" : p.scars > 0 ? "a scar" : null;
            string s = $"{skin}, {hair}, {eyes}, {build}";
            if (body != null) s += ", " + body;
            if (marks != null) s += ", " + marks;
            return s;
        }

        List<Item> HeldTools(Person p)
        {
            var l = new List<Item>();
            foreach (var kv in p.inventory) if (Items.Get(kv.Key).tool) l.Add(kv.Key);
            if (p.wearsClothes) l.Add(Item.HideClothes);
            return l;
        }

        string Describe(Person p)
        {
            var a = p.action;
            string where = a.arrived ? "" : " (on the way)";
            switch (a.kind)
            {
                case ActionKind.Sleep: return Sim.IsAsleep(p) ? "sleeping" : "going to sleep";
                case ActionKind.Drink: return "drinking" + where;
                case ActionKind.Eat: return "eating" + where;
                case ActionKind.Forage: return (a.node != null ? $"gathering {Items.Name(a.node.item)}" : "foraging") + where;
                case ActionKind.Gather: return $"collecting {Items.Name(a.item == Item.None && a.node != null ? a.node.item : a.item)}" + where;
                case ActionKind.Experiment: return "trying something new" + where;
                case ActionKind.Craft: return (Simulation.RecipeFor(a.item)?.doing ?? "making something") + where;
                case ActionKind.Build: return "building" + where;
                case ActionKind.Hunt: return "hunting deer";
                case ActionKind.Fish: return "fishing" + where;
                case ActionKind.FetchFire: return "going to the wild fire";
                case ActionKind.MakeFire: return p.Count(Item.Torch) > 0 ? "carrying fire home" : "making fire";
                case ActionKind.FeedFire: return "feeding the fire";
                case ActionKind.WarmUp: return "warming up" + where;
                case ActionKind.Explore: return "exploring";
                case ActionKind.GoHome: return "walking home";
                case ActionKind.Flee: return "fleeing!";
                case ActionKind.Socialize: return "sitting with the others";
                case ActionKind.Heal: return "treating sickness";
                case ActionKind.Plant: return "sowing seeds" + where;
                case ActionKind.Voyage: return p.onBoat ? "paddling across the sea" : "setting out by boat" + where;
                case ActionKind.Dance: return "dancing by the fire";
                case ActionKind.Cook: return "cooking" + where;
                default: return p.Stage == LifeStage.Baby ? "carried by mother" : "resting";
            }
        }

        // ------------------------------------------------------------ labels over heads

        void DrawLabels()
        {
            var cam = Camera.main;
            if (cam == null || Game.Creatures == null) return;
            var sel = Game.Selected;
            foreach (var p in Sim.people)
            {
                if (!p.alive || p.Stage == LifeStage.Baby) continue;
                if (!Game.Creatures.HeadPosition(p, out var head)) continue;
                Vector3 sp = cam.WorldToScreenPoint(head);
                if (sp.z < 0 || sp.z > 160f) continue;
                Vector2 g = new Vector2(sp.x, Screen.height - sp.y) / scale;
                bool isSel = p == sel;
                var st = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = isSel ? FontStyle.Bold : FontStyle.Normal, normal = { textColor = isSel ? new Color(1f, 0.85f, 0.3f) : Color.white } };
                GUI.Label(new Rect(g.x - 60, g.y - 18, 120, 18), Loc.T(p.name), st);
                if (isSel && p.thoughts.Count > 0 && sp.z < 80f)
                {
                    var t = p.thoughts[p.thoughts.Count - 1];
                    if (Sim.world.minute - t.minute < 300)
                    {
                        var content = new GUIContent(Loc.T(t.text));
                        float h = bubble.CalcHeight(content, 260);
                        GUI.Box(new Rect(g.x - 130, g.y - 26 - h, 260, h), Loc.T(content), bubble);
                    }
                }
            }
        }

        // ------------------------------------------------------------ windows

        Rect CenterWindow(float W, float H, float w, float h, string caption)
        {
            var r = Panel(new Rect((W - w) / 2, Mathf.Max(Top, (H - h) / 2), w, h));
            GUI.Label(new Rect(r.x + 12, r.y + 8, w - 60, 26), Loc.T(caption), header);
            if (GUI.Button(new Rect(r.xMax - 34, r.y + 8, 26, 22), Loc.T("X"), button)) window = Window.None;
            return new Rect(r.x + 12, r.y + 38, w - 24, h - 48);
        }

        void PeopleWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 720, H * 0.75f, $"People ({Sim.Population} alive)");
            GUILayout.BeginArea(area);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            foreach (var p in Sim.people.Where(x => x.alive).OrderByDescending(x => x.ageDays))
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.T(p.name), button, GUILayout.Width(Loc.W(Loc.T(p.name), button, 110)))) { Game.Selected = p; Game.Cam.Follow(true); window = Window.None; }
                GUILayout.Label(Loc.T($"{(p.sex == Sex.Female ? "♀" : "♂")} {(int)p.AgeYears}y · {Describe(p)}"), label, GUILayout.Width(300));
                GUILayout.Label(Loc.T($"knows {p.skills.Count} · {(p.health < 0.5f ? "weak" : "healthy")}" + (p.pregnant ? " · pregnant" : "")), small);
                GUILayout.EndHorizontal();
            }
            var dead = Sim.people.Count(x => !x.alive);
            if (dead > 0) GUILayout.Label(Loc.T($"{dead} people have died. See the family tree for everyone."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void FamilyTreeWindow(float W, float H)
        {
            var area = CenterWindow(W, H, Mathf.Min(W - 40, 1300), H - 100, "Family tree (click a name to select)");
            // after a few generations the whole tree is hundreds wide: by default show the selected person's own family
            var sel = Game.Selected;
            if (GUI.Button(new Rect(area.x, area.y, 260, 24), Loc.T(familyAround && sel != null ? "Showing: the selected person's family" : "Showing: everyone"), button)) familyAround = !familyAround;
            if (sel != null && GUI.Button(new Rect(area.x + 270, area.y, 150, 24), Loc.T("Watch them"), button)) { Game.Cam.Follow(true); window = Window.None; }
            if (sel != null) GUI.Label(new Rect(area.x + 430, area.y + 3, area.width - 430, 22), FamilyHeader(sel), small);
            area = new Rect(area.x, area.y + 30, area.width, area.height - 30);
            IEnumerable<Person> pool = Sim.people;
            if (familyAround && sel != null) pool = FamilyAround(sel);
            var poolList = pool.ToList();
            var gens = poolList.GroupBy(p => p.generation).OrderBy(g => g.Key).ToList();
            if (gens.Count == 0) return;
            float boxW = 92, boxH = 30, gapX = 8, gapY = 52;
            float contentW = Mathf.Max(area.width - 20, gens.Max(g => g.Count()) * (boxW + gapX) + 20);
            float contentH = gens.Count * (boxH + gapY) + 20;
            windowScroll = GUI.BeginScrollView(area, windowScroll, new Rect(0, 0, contentW, contentH));
            var posOf = new Dictionary<int, Vector2>();
            // Order each generation by parents' positions so families sit together.
            float yy = 10;
            foreach (var g in gens)
            {
                var row = g.OrderBy(p => posOf.TryGetValue(p.motherId, out var mp) ? mp.x : posOf.TryGetValue(p.fatherId, out var fp) ? fp.x : p.id * 0.001f).ThenBy(p => p.bornDay).ToList();
                float x = 10;
                foreach (var p in row) { posOf[p.id] = new Vector2(x + boxW / 2, yy); x += boxW + gapX; }
                yy += boxH + gapY;
            }
            foreach (var p in poolList)
            {
                var c = posOf[p.id];
                foreach (int parent in new[] { p.motherId, p.fatherId })
                    if (posOf.TryGetValue(parent, out var pp)) Line(new Vector2(pp.x, pp.y + boxH), new Vector2(c.x, c.y), new Color(0.6f, 0.6f, 0.55f, 0.5f), 1.5f);
            }
            foreach (var p in poolList)
            {
                var c = posOf[p.id];
                var r = new Rect(c.x - boxW / 2, c.y, boxW, boxH);
                Color bg = p.alive ? (p.sex == Sex.Female ? new Color(0.55f, 0.3f, 0.4f) : new Color(0.28f, 0.38f, 0.55f)) : new Color(0.25f, 0.25f, 0.25f);
                if (p == Game.Selected) bg = new Color(0.75f, 0.6f, 0.2f);
                GUI.DrawTexture(r, Tex2(bg));
                string life = p.alive ? $"{(int)p.AgeYears}y" : $"† {(int)p.AgeYears}y";
                if (Sim.greats.Any(g => g.personId == p.id)) life = "* " + life;
                if (Sim.champions.Any(cc => cc.personId == p.id)) life = "° " + life;
                if (GUI.Button(r, Loc.T($"{p.name}\n<size=9>{life}</size>"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } }))
                    Game.Selected = p;
                var partner = Sim.Get(p.partnerId);
                if (partner != null && posOf.TryGetValue(partner.id, out var pp2) && p.id < partner.id && Mathf.Abs(pp2.y - c.y) < 1)
                    Line(new Vector2(c.x + boxW / 2, c.y + boxH / 2), new Vector2(pp2.x - boxW / 2, pp2.y + boxH / 2), new Color(0.95f, 0.65f, 0.8f, 0.7f), 2f);
            }
            GUI.EndScrollView();
        }

        bool familyAround = true;

        /// <summary>A person's family: parents and grandparents (up to great-grandparents), brothers and sisters,
        /// partner, children, grandchildren and great-grandchildren.</summary>
        IEnumerable<Person> FamilyAround(Person sel)
        {
            var set = new HashSet<int> { sel.id };
            var up = new List<Person> { sel };
            for (int g = 0; g < 3; g++)
            {
                var next = new List<Person>();
                foreach (var p in up) foreach (int pid in new[] { p.motherId, p.fatherId }) { var q = Sim.Get(pid); if (q != null && set.Add(q.id)) next.Add(q); }
                up = next;
            }
            foreach (var o in Sim.people)
                if (o != sel && ((o.motherId >= 0 && o.motherId == sel.motherId) || (o.fatherId >= 0 && o.fatherId == sel.fatherId))) set.Add(o.id);
            var partner = Sim.Get(sel.partnerId); if (partner != null) set.Add(partner.id);
            var down = new HashSet<int> { sel.id };
            if (partner != null) down.Add(partner.id);
            for (int g = 0; g < 3; g++)
            {
                var next = new HashSet<int>();
                foreach (var o in Sim.people) if (down.Contains(o.motherId) || down.Contains(o.fatherId)) { if (set.Add(o.id) || true) next.Add(o.id); }
                down = next;
            }
            return Sim.people.Where(p => set.Contains(p.id));
        }

        void PopulationGraph(Rect area)
        {
            var data = Sim.chronicle.census;
            var r = new Rect(area.x + 40, area.y + 10, area.width - 60, area.height - 60);
            GUI.DrawTexture(r, Tex2(new Color(0.1f, 0.1f, 0.1f, 0.8f)));
            if (data.Count < 2) { GUI.Label(r, Loc.T("Not enough history yet."), centered); return; }
            int maxPop = Mathf.Max(4, data.Max(d => d.population));
            int maxIdeas = (int)Idea.Count;
            for (int i = 1; i < data.Count; i++)
            {
                float x0 = r.x + r.width * (i - 1) / (data.Count - 1), x1 = r.x + r.width * i / (data.Count - 1);
                Line(new Vector2(x0, r.yMax - r.height * data[i - 1].population / maxPop), new Vector2(x1, r.yMax - r.height * data[i].population / maxPop), new Color(0.5f, 0.9f, 0.5f), 2.5f);
                Line(new Vector2(x0, r.yMax - r.height * data[i - 1].ideas / maxIdeas), new Vector2(x1, r.yMax - r.height * data[i].ideas / maxIdeas), new Color(1f, 0.8f, 0.35f), 2f);
            }
            GUI.Label(new Rect(area.x, r.y - 4, 40, 20), Loc.T(maxPop.ToString()), small);
            GUI.Label(new Rect(area.x, r.yMax - 14, 40, 20), Loc.T("0"), small);
            GUI.Label(new Rect(r.x, r.yMax + 4, 200, 20), Loc.T($"Year {data[0].year}"), small);
            GUI.Label(new Rect(r.xMax - 80, r.yMax + 4, 80, 20), Loc.T($"Year {data[data.Count - 1].year}"), small);
            GUI.Label(new Rect(r.x, r.yMax + 22, 600, 20), Loc.T($"<color=#80e080>■ People</color> (peak {Sim.peakPopulation})    <color=#ffcc55>■ Ideas known by anyone</color>"), new GUIStyle(label) { richText = true });
        }

        void KnowledgeWindow(float W, float H)
        {
            var area = CenterWindow(W, H, Mathf.Min(W - 40, 1200), H * 0.75f, "Who knows what");
            var ideas = Enumerable.Range(0, (int)Idea.Count).Select(i => (Idea)i).ToList();
            var alive = Sim.people.Where(p => p.alive && p.AgeYears >= 3).OrderByDescending(p => p.skills.Count).ToList();
            float colW = Mathf.Max(44, (area.width - 140) / ideas.Count), rowH = 20;
            windowScroll = GUI.BeginScrollView(area, windowScroll, new Rect(0, 0, 140 + colW * ideas.Count, 80 + rowH * (alive.Count + 2)));
            for (int i = 0; i < ideas.Count; i++)
            {
                bool known = Sim.everDiscovered.Contains(ideas[i]);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-50, new Vector2(140 + colW * i + 10, 72));
                GUI.Label(new Rect(140 + colW * i + 10, 62, 160, 20), Loc.T(Ideas.Name(ideas[i])), new GUIStyle(small) { normal = { textColor = known ? new Color(1f, 0.85f, 0.4f) : new Color(0.45f, 0.45f, 0.45f) } });
                GUI.matrix = matrix;
            }
            for (int r = 0; r < alive.Count; r++)
            {
                var p = alive[r];
                float y = 80 + r * rowH;
                if (GUI.Button(new Rect(0, y, 130, rowH - 2), Loc.T($"{p.name} ({(int)p.AgeYears})"), small)) Game.Selected = p;
                for (int i = 0; i < ideas.Count; i++)
                {
                    float s = p.Skill(ideas[i]);
                    var cell = new Rect(140 + colW * i, y, colW - 3, rowH - 3);
                    GUI.DrawTexture(cell, Tex2(new Color(0.16f, 0.16f, 0.16f)));
                    if (s > 0) GUI.DrawTexture(cell, Tex2(Color.Lerp(new Color(0.35f, 0.3f, 0.1f), new Color(1f, 0.8f, 0.3f), s)));
                }
            }
            GUI.EndScrollView();
        }

        void AIWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 600, 330, "AI inner thoughts");
            GUILayout.BeginArea(area);
            AIBlock();
            GUILayout.Label(Loc.T($"Thoughts written by the AI so far: {Game.Mind.thoughtsWritten} (marked ✦). At high speeds only the selected person and a few others get AI thoughts."), small);
            GUILayout.Space(8);
            GUILayout.Label(Loc.T("Graphics"), header);
            GUILayout.BeginHorizontal();
            Game.WorldView.shadowsOn = GUILayout.Toggle(Game.WorldView.shadowsOn, Loc.T(" Shadows"), GUILayout.Width(100));
            GUILayout.Label(Loc.T($"View distance {Game.WorldView.viewDistance:0} m"), small, GUILayout.Width(140));
            Game.WorldView.viewDistance = GUILayout.HorizontalSlider(Game.WorldView.viewDistance, 400, 3500, GUILayout.Width(200));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T($"Grass and plants {Game.WorldView.grassDensity * 100:0}%"), small, GUILayout.Width(160));
            Game.WorldView.grassDensity = GUILayout.HorizontalSlider(Game.WorldView.grassDensity, 0f, 1f, GUILayout.Width(200));
            GUILayout.EndHorizontal();
            GUILayout.Label(Loc.T($"Simulation cost: {Game.LastStepCost:0.000} ms per game minute"), small);
            GUILayout.EndArea();
        }

        int mindFilter;   // 0 all, 1 ideas, 2 selected person, 3 AI
        void MindWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 760, H * 0.8f, "What they think (newest first)");
            GUILayout.BeginArea(area);
            GUILayout.BeginHorizontal();
            string[] names = { "Everyone", "Ideas only", Game.Selected != null ? Game.Selected.name : "Selected", "AI-written" };
            for (int i = 0; i < names.Length; i++) if (GUILayout.Button(Loc.T(names[i]), mindFilter == i ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T(names[i]), mindFilter == i ? buttonOn : button, 110)))) mindFilter = i;
            GUILayout.EndHorizontal();
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            var feed = Sim.thoughtFeed;
            int shown = 0;
            for (int i = feed.Count - 1; i >= 0 && shown < 250; i--)
            {
                var f = feed[i];
                if (mindFilter == 1 && !f.idea) continue;
                if (mindFilter == 2 && (Game.Selected == null || f.personId != Game.Selected.id)) continue;
                if (mindFilter == 3 && !f.fromAI) continue;
                long day = f.minute / World.MinutesPerDay;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.T(f.name), button, GUILayout.Width(Loc.W(Loc.T(f.name), button, 80)))) { Game.Selected = Sim.Get(f.personId); }
                GUILayout.Label($"<color=#888>{Loc.YD(day / World.DaysPerYear + 1, day % World.DaysPerYear + 1)}</color>  " + (f.fromAI ? "✦ " : "") + $"\"{Loc.T(f.text)}\"", new GUIStyle(f.fromAI ? aiThought : thought) { richText = true });
                GUILayout.EndHorizontal();
                shown++;
            }
            if (shown == 0) GUILayout.Label(Loc.T("No thoughts yet."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void ToolsWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 820, H * 0.75f, "Tools they made: who, when, from what and how");
            GUILayout.BeginArea(area);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            int shown = 0;
            foreach (var t in Sim.tribes)
                for (int i = t.tools.Count - 1; i >= 0 && shown < 300; i--, shown++)
                {
                    var r = t.tools[i];
                    GUILayout.Label(Loc.T($"<b>{Items.Name(r.item)}</b>{(r.firstEver ? " <color=#ffcc55>(first ever)</color>" : "")} — {r.maker}, Y{r.year} D{r.day}\n   from {r.materials}\n   how: {r.method}"), new GUIStyle(label) { richText = true });
                }
            if (shown == 0) GUILayout.Label(Loc.T("No tools yet. Nobody has figured out how to make one."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void WordsWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 640, H * 0.75f, "Their language");
            GUILayout.BeginArea(area);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            foreach (var t in Sim.tribes)
            {
                if (t.extinct) continue;
                var lex = t.lexicon;
                GUILayout.Label(Loc.T($"{t.name}: {Lexicon.StageNames[(int)lex.stage]} · {lex.words.Count} words · teaching ×{lex.TeachBonus:0.00}"), header);
                foreach (var w in lex.words.Values.OrderBy(x => x.coinedDay))
                {
                    var by = Sim.Get(w.coinedBy);
                    GUILayout.Label(Loc.T($"<b>\"{w.sound}\"</b> = {w.concept}   <color=#888>first said by {(by != null ? by.name : "?")}, Y{w.coinedDay / World.DaysPerYear + 1} · used {w.uses}×</color>"), new GUIStyle(label) { richText = true });
                }
                if (lex.words.Count == 0) GUILayout.Label(Loc.T("No words yet: they point, grunt, and imitate."), small);
                GUILayout.Space(8);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        string saveName = "My world";
        Vector2 saveScroll;
        Vector2 rewindScroll;
        System.Collections.Generic.List<(string path, SaveGame.Info info)> savesCache; float savesListed;
        readonly System.Collections.Generic.Dictionary<string, (System.DateTime when, Texture2D tex)> thumbs = new System.Collections.Generic.Dictionary<string, (System.DateTime, Texture2D)>();
        Texture2D Thumb(string path)
        {
            string f = path + ".jpg";
            try
            {
                if (!System.IO.File.Exists(f)) return null;
                var when = System.IO.File.GetLastWriteTimeUtc(f);
                if (thumbs.TryGetValue(path, out var t) && t.when == when && t.tex != null) return t.tex;
                var tex = new Texture2D(2, 2); tex.LoadImage(System.IO.File.ReadAllBytes(f));
                if (thumbs.TryGetValue(path, out var old) && old.tex != null) Destroy(old.tex);
                thumbs[path] = (when, tex); return tex;
            }
            catch { return null; }
        }

        void SavesWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 720, 520, "Save and load");
            GUILayout.BeginArea(area);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Name:"), bold, GUILayout.Width(50));
            saveName = GUILayout.TextField(saveName, 40, GUILayout.Width(300));
            if (GUILayout.Button(Loc.T("Save"), button, GUILayout.Width(Loc.W(Loc.T("Save"), button, 80))) && Sim.Population > 0) { Game.SaveTo(saveName); savesCache = null; }
            GUILayout.EndHorizontal();
            GUILayout.Label(Loc.T("F5 = quick save, F9 = quick load. The game also autosaves and saves when you quit. \"What if…\" replays a save with a different future."), small);
            if (!string.IsNullOrEmpty(Game.LastSaveMessage)) GUILayout.Label(Loc.T(Game.LastSaveMessage), bold);
            // going back: the world is snapshotted every ten years
            var snaps = Game.Snapshots();
            if (snaps.Count > 0)
            {
                GUILayout.Space(4);
                GUILayout.Label(Loc.T("Go back in time (this world is kept every ten years):"), bold);
                rewindScroll = GUILayout.BeginScrollView(rewindScroll, GUILayout.Height(42));
                GUILayout.BeginHorizontal();
                foreach (var (y, p) in snaps)
                    if (GUILayout.Button(Loc.T($"Year {y}"), button, GUILayout.Width(Loc.W(Loc.T($"Year {y}"), button, 70)))) { Game.LoadFrom(p); window = Window.None; }
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            GUILayout.Space(6);
            saveScroll = GUILayout.BeginScrollView(saveScroll);
            if (Time.unscaledTime - savesListed > 2f || savesCache == null) { savesCache = Game.ListSaves(); savesListed = Time.unscaledTime; }
            foreach (var (path, info) in savesCache)
            {
                GUILayout.BeginHorizontal();
                var thumb = Thumb(path);
                var tr = GUILayoutUtility.GetRect(96, 54, GUILayout.Width(96), GUILayout.Height(54));
                if (thumb != null) GUI.DrawTexture(tr, thumb, ScaleMode.ScaleAndCrop); else GUI.Box(tr, GUIContent.none);
                GUILayout.Label(Loc.T($"<b>{info.name}</b>  <color=#999>Year {info.year} · {info.population} people · {info.ideas} ideas · seed {info.seed} · {info.savedAt.ToLocalTime():g}</color>"), new GUIStyle(label) { richText = true }, GUILayout.Width(330));
                if (GUILayout.Button(Loc.T("Load"), button, GUILayout.Width(Loc.W(Loc.T("Load"), button, 60)))) { Game.LoadFrom(path); window = Window.None; }
                if (GUILayout.Button(Loc.T(new GUIContent(Loc.T("What if…"), "Load this world but let the dice fall differently from here: same past, a different future.")), button, GUILayout.Width(Loc.W(Loc.T(new GUIContent(Loc.T("What if…"), "Load this world but let the dice fall differently from here: same past, a different future.")), button, 70))))
                {
                    if (Game.LoadFrom(path)) { Sim.Reseed(Random.Range(1, int.MaxValue)); window = Window.None; Game.speedIndex = 3; }
                }
                if (GUILayout.Button(Loc.T("Delete"), button, GUILayout.Width(Loc.W(Loc.T("Delete"), button, 60)))) { try { System.IO.File.Delete(path); if (System.IO.File.Exists(path + ".jpg")) System.IO.File.Delete(path + ".jpg"); } catch { } savesCache = null; }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label(Loc.T("Saved in: " + Game.SaveDir), small);
            GUILayout.EndArea();
        }

        void HelpWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 680, 560, "How to watch");
            GUILayout.BeginArea(area);
            GUILayout.Label(
                Loc.T("You are only an observer. Nothing you do changes their world.\n\n" +
                "<b>Camera</b>: WASD or arrows to fly, Q/E down/up, hold right mouse to look, mouse wheel = fly speed, Shift = faster. C = fly home.\n" +
                "<b>People</b>: left click a person to see their mind. F = follow them, V = change the follow view. Tab = next person. L = names on/off.\n" +
                "<b>Time</b>: Space = pause, 1-8 = speed (real time up to max).\n" +
                "<b>Windows</b>: P people, T family tree, G graph, K knowledge, M minds (all thoughts), O tools, V words, B tribes, U beliefs, Y history, R real history, J chronicle, F2 save/load, Esc close.\n" +
                "<b>Documentary</b>: N lets the camera pick its own shots with narration. Move to take control again.\n" +
                "<b>Big moments</b>: the comma key flies to the last big moment in the history, then the one before it.\n" +
                "<b>Follow a family</b>: when the one you follow dies, the camera stays a moment, then goes on with their eldest living child or grandchild.\n" +
                "<b>Photos</b>: F12 hides the interface, F11 saves a picture. Time-lapse is in the Photo window.\n" +
                "<b>Map and bookmarks</b>: X shows the island map (click it to fly there). ☆ Bookmark on a person keeps their family line at the top of the screen, passing to their children after they die (right click removes it).\n" +
                "<b>Space</b>: once they live in space, Z takes the camera to the space station, then to the moon base, then home.\n" +
                "<b>Inside</b>: come close above a house and look down, or follow someone home, and the roof comes off. Schools, clinics and works open the same way.\n" +
                "<b>The world</b>: click the town count in the top bar for graphs of towns, warming and the sea over the centuries.\n" +
                "<b>Big moments</b>: new ages, first flights, launches and wars get a banner; the game slows to real time so you can watch (Settings).\n" +
                "<b>Saving</b>: F5 quick save, F9 quick load, autosave. \"What if…\" in the save window replays a world with a different future.\n\n" +
                "<b>How it works</b>: nobody is given recipes. Every material has real properties (hard, sharp, burns, poisonous...). " +
                "Curious, clever people try things and sometimes understand. Others learn by watching and by being taught at the evening fire. " +
                "If everyone who knows something dies before teaching it, the knowledge is lost. Children inherit a mix of their parents' traits."),
                new GUIStyle(label) { richText = true });
            GUILayout.EndArea();
        }

        void Line(Vector2 a, Vector2 b, Color c, float width)
        {
            var m = GUI.matrix;
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float len = (b - a).magnitude;
            // rotate about a in GUI space (RotateAroundPivot puts the pivot in the wrong place when the UI is scaled)
            Vector3 p = m.inverse.MultiplyPoint(GUIUtility.GUIToScreenPoint(a));      // the pivot without clipping offsets, before the UI scale
            GUI.matrix = m * Matrix4x4.Translate(p) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-p);
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2, len, width), white);
            GUI.color = old;
            GUI.matrix = m;
        }
    }
}
