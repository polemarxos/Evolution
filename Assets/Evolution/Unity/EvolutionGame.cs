using System;
using System.Diagnostics;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Starts everything. Works in any scene: if no EvolutionGame exists when a scene loads, one is created.
    /// Runs the simulation on the main thread within a time budget per frame.
    /// </summary>
    public class EvolutionGame : MonoBehaviour
    {
        public static EvolutionGame Instance { get; private set; }

        public Simulation Sim { get; private set; }
        public WorldView WorldView { get; private set; }
        public CreatureView Creatures { get; private set; }
        public ObserverCamera Cam { get; private set; }
        public ObserverUI UI { get; private set; }
        public MindService Mind { get; private set; }

        /// <summary>Game minutes per real second. 0 = paused, -1 = as fast as possible.</summary>
        public static readonly float[] Speeds = { 0f, 1f / 60f, 1f, 10f, 60f, 1440f, 14400f, -1f };
        public static readonly string[] SpeedNames = { "Pause", "Real time", "1 min/s", "10 min/s", "1 hour/s", "1 day/s", "10 days/s", "Max" };
        public int speedIndex = 3;
        public bool started;
        public int seed;

        /// <summary>0-1 progress between the last simulated minute and the next, for smooth motion.</summary>
        public float Interp { get; private set; } = 1f;
        public float LastStepCost { get; private set; }
        public bool FastMode => speedIndex >= 5;
        float measuredSpeed = 60f;
        /// <summary>Game minutes per real second right now (measured in Max mode).</summary>
        public float CurrentSpeed() => Speeds[speedIndex] >= 0 ? Speeds[speedIndex] : measuredSpeed;

        double accumulator;
        int selectedPersonId = -1;

        public Person Selected
        {
            get => Sim?.Get(selectedPersonId);
            set => selectedPersonId = value?.id ?? -1;
        }

        int selectedAnimalId = -1;
        /// <summary>The animal clicked on (its feelings are shown in a small panel).</summary>
        public Animal SelectedAnimal
        {
            get { if (selectedAnimalId < 0 || Sim == null) return null; foreach (var a in Sim.world.animals) if (a.id == selectedAnimalId && a.alive) return a; return null; }
            set => selectedAnimalId = value?.id ?? -1;
        }

        public event Action OnWorldCreated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<EvolutionGame>() != null) return;
            var go = new GameObject("Evolution");
            go.AddComponent<EvolutionGame>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 120;
            QualitySettings.shadowDistance = 350f;

            // Remove default scene lights/cameras; we make our own.
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (cam.gameObject != gameObject) Destroy(cam.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

            seed = PlayerPrefs.GetInt("evo_seed", UnityEngine.Random.Range(1, 99999));
            Cam = new GameObject("Observer Camera").AddComponent<ObserverCamera>(); Cam.gameObject.AddComponent<QuakeShake>();
            Cam.transform.SetParent(transform);
            UI = gameObject.AddComponent<ObserverUI>();
            Mind = gameObject.AddComponent<MindService>();
            AudioManager.Ensure(gameObject);
            Updater.Ensure(gameObject);
            DisplaySettings.Apply();
            NewWorld(seed);
            // After an update the game restarts with -continue and carries on from where it was.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-continue") >= 0)
            {
                string auto = System.IO.Path.Combine(SaveDir, "Autosave.evo");
                if (System.IO.File.Exists(auto) && LoadFrom(auto)) speedIndex = 3;
            }
            VisualTest.TryStart(gameObject);
        }

        public void NewWorld(int newSeed, SimOptions options = null)
        {
            seed = newSeed;
            PlayerPrefs.SetInt("evo_seed", seed);
            UseSimulation(new Simulation(seed, options ?? new SimOptions()));
            started = false;
        }

        void UseSimulation(Simulation sim)
        {
            if (WorldView != null) Destroy(WorldView.gameObject);
            if (Creatures != null) Destroy(Creatures.gameObject);
            Sim = sim;
            seed = sim.world.seed;
            Sim.OnDayEnded += p => Mind?.OnPersonDayEnded(Sim, p);

            WorldView = new GameObject("World View").AddComponent<WorldView>();
            WorldView.transform.SetParent(transform);
            WorldView.Build(Sim);
            Creatures = new GameObject("Creatures").AddComponent<CreatureView>();
            Creatures.transform.SetParent(transform);
            Creatures.Init(Sim);

            Cam.FocusOn(Sim.TribeOf(FirstAlive() ?? Sim.people[0]).home, Sim.world, true);
            selectedPersonId = -1;
            accumulator = 0;
            OnWorldCreated?.Invoke();
        }

        Person FirstAlive() { foreach (var p in Sim.people) if (p.alive) return p; return null; }

        // ------------------------------------------------------------ saves

        string saveDir;
        /// <summary>Saves live in a "Saves" folder next to Evolution.exe (or the user data folder if that is read-only).</summary>
        public string SaveDir
        {
            get
            {
                if (saveDir != null) return saveDir;
                string local = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Saves");
                try
                {
                    System.IO.Directory.CreateDirectory(local);
                    string probe = System.IO.Path.Combine(local, ".write-test");
                    System.IO.File.WriteAllText(probe, "ok"); System.IO.File.Delete(probe);
                    saveDir = local;
                }
                catch
                {
                    saveDir = System.IO.Path.Combine(Application.persistentDataPath, "Saves");
                    System.IO.Directory.CreateDirectory(saveDir);
                }
                return saveDir;
            }
        }

        public string LastSaveMessage { get; private set; }
        float autosaveTimer;
        public float AutosaveMinutes = 10f;

        static string Safe(string name)
        {
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            return string.IsNullOrEmpty(name) ? "Save" : name;
        }

        public bool SaveTo(string name)
        {
            try
            {
                string path = System.IO.Path.Combine(SaveDir, Safe(name) + ".evo");
                // the older autosaves are kept as "Autosave 2", "Autosave 3"... (as many as the settings say)
                if (name == "Autosave" && AutosaveKeep > 1 && System.IO.File.Exists(path))
                {
                    for (int k = AutosaveKeep; k >= 2; k--)
                    {
                        string to = System.IO.Path.Combine(SaveDir, $"Autosave {k}.evo"), from = k == 2 ? path : System.IO.Path.Combine(SaveDir, $"Autosave {k - 1}.evo");
                        if (!System.IO.File.Exists(from)) continue;
                        if (System.IO.File.Exists(to)) System.IO.File.Delete(to);
                        System.IO.File.Copy(from, to);
                        if (System.IO.File.Exists(from + ".jpg")) { if (System.IO.File.Exists(to + ".jpg")) System.IO.File.Delete(to + ".jpg"); System.IO.File.Copy(from + ".jpg", to + ".jpg"); }
                    }
                }
                string tmp = path + ".tmp";
                using (var fs = System.IO.File.Create(tmp)) SaveGame.Save(Sim, fs, name);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                System.IO.File.Move(tmp, path);
                SaveThumbnail(path + ".jpg");
                LastSaveMessage = $"Saved \"{name}\" (Year {Sim.world.Year}).";
                return true;
            }
            catch (Exception e) { LastSaveMessage = "Could not save: " + e.Message; UnityEngine.Debug.LogException(e); return false; }
        }

        /// <summary>How many autosaves to keep (1 = only the newest), from the settings.</summary>
        public int AutosaveKeep { get => PlayerPrefs.GetInt("evo_autosave_keep", 3); set => PlayerPrefs.SetInt("evo_autosave_keep", Mathf.Clamp(value, 1, 5)); }

        /// <summary>A small picture of what the camera sees, next to the save, for the save window.</summary>
        void SaveThumbnail(string file)
        {
            var cam = Camera.main; if (cam == null) return;
            RenderTexture rt = null; Texture2D tex = null; var keep = cam.targetTexture; var active = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(320, 180, 24);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(320, 180, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(file, tex.EncodeToJPG(80));
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("thumbnail: " + e.Message); }
            finally { cam.targetTexture = keep; RenderTexture.active = active; if (rt != null) RenderTexture.ReleaseTemporary(rt); if (tex != null) Destroy(tex); }
        }

        // ------------------------------------------------------------ going back in time

        /// <summary>Where this world's snapshots are kept: one every ten years, so the watcher can go back.</summary>
        public string HistoryDir => System.IO.Path.Combine(SaveDir, "History", Sim != null ? Sim.world.seed.ToString() : "0");
        int lastSnapshotYear = -1;

        void Snapshot()
        {
            int y = Sim.world.Year;
            if (y == lastSnapshotYear || y % 10 != 1 || Sim.Population <= 0) return;
            lastSnapshotYear = y;
            try
            {
                System.IO.Directory.CreateDirectory(HistoryDir);
                string path = System.IO.Path.Combine(HistoryDir, $"Y{y:0000}.evo");
                // (overwrites a snapshot from a future that was abandoned by going back)
                using (var fs = System.IO.File.Create(path)) SaveGame.Save(Sim, fs, $"Year {y}");
                // keep the 60 most recent snapshots of this world
                var files = System.IO.Directory.GetFiles(HistoryDir, "Y*.evo");
                System.Array.Sort(files);
                for (int i = 0; i < files.Length - 60; i++) System.IO.File.Delete(files[i]);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("snapshot: " + e.Message); }
        }

        /// <summary>The years this world can be rewound to, oldest first.</summary>
        public System.Collections.Generic.List<(int year, string path)> Snapshots()
        {
            var list = new System.Collections.Generic.List<(int, string)>();
            try
            {
                if (!System.IO.Directory.Exists(HistoryDir)) return list;
                foreach (var f in System.IO.Directory.GetFiles(HistoryDir, "Y*.evo"))
                    if (int.TryParse(System.IO.Path.GetFileNameWithoutExtension(f).Substring(1), out int y) && y < Sim.world.Year) list.Add((y, f));
            }
            catch { }
            list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return list;
        }

        public bool LoadFrom(string path)
        {
            try
            {
                Simulation loaded;
                using (var fs = System.IO.File.OpenRead(path)) loaded = SaveGame.Load(fs);
                UseSimulation(loaded);
                started = true;
                speedIndex = 0;
                LastSaveMessage = $"Loaded {System.IO.Path.GetFileNameWithoutExtension(path)} (Year {loaded.world.Year}).";
                return true;
            }
            catch (Exception e) { LastSaveMessage = "Could not load: " + e.Message; UnityEngine.Debug.LogException(e); return false; }
        }

        public System.Collections.Generic.List<(string path, SaveGame.Info info)> ListSaves()
        {
            var list = new System.Collections.Generic.List<(string, SaveGame.Info)>();
            foreach (var f in System.IO.Directory.GetFiles(SaveDir, "*.evo"))
            {
                try { using (var fs = System.IO.File.OpenRead(f)) list.Add((f, SaveGame.ReadInfo(fs))); } catch { }
            }
            list.Sort((a, b) => b.Item2.savedAt.CompareTo(a.Item2.savedAt));
            return list;
        }

        void Update()
        {
            if (Sim == null) return;
            if (Updater.Blocking) { Interp = 1f; return; }     // the update popup pauses everything
            HandleHotkeys();
            if (!started) { Interp = 1f; return; }

            float speed = Speeds[speedIndex];
            var sw = Stopwatch.StartNew();
            double budgetMs = speed < 0 ? 28.0 : 14.0;
            int steps = 0;

            if (speed < 0)
            {
                while (sw.Elapsed.TotalMilliseconds < budgetMs && Sim.Population > 0) { Creatures.BeforeStep(); Sim.Step(); steps++; }
                Interp = 1f;
                measuredSpeed = Mathf.Lerp(measuredSpeed, steps / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.1f);
            }
            else if (speed > 0)
            {
                accumulator += speed * Time.unscaledDeltaTime;
                if (accumulator > speed * 0.25 + 2) accumulator = Math.Min(accumulator, speed * 0.25 + 2);   // do not spiral
                while (accumulator >= 1.0 && sw.Elapsed.TotalMilliseconds < budgetMs && Sim.Population > 0)
                {
                    Creatures.BeforeStep();
                    Sim.Step();
                    accumulator -= 1.0;
                    steps++;
                }
                if (accumulator >= 1.0) accumulator = 0.99;   // could not keep up
                Interp = (float)accumulator;
            }
            if (steps > 0) LastStepCost = (float)(sw.Elapsed.TotalMilliseconds / steps);
            Snapshot();
            autosaveTimer += Time.unscaledDeltaTime;
            if (AutosaveMinutes > 0 && autosaveTimer > AutosaveMinutes * 60f && Sim.Population > 0) { autosaveTimer = 0; SaveTo("Autosave"); }
        }

        void HandleHotkeys()
        {
            if (UI != null && UI.TypingText) return;
            if (Input.GetKeyDown(KeyCode.Space)) { if (!started) started = true; else speedIndex = speedIndex == 0 ? 3 : 0; }
            if (Input.GetKeyDown(KeyCode.F5) && started) SaveTo("Quicksave");
            if (Input.GetKeyDown(KeyCode.F9)) { string q = System.IO.Path.Combine(SaveDir, "Quicksave.evo"); if (System.IO.File.Exists(q)) LoadFrom(q); }
            for (int i = 0; i < Speeds.Length && i < 8; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { speedIndex = i; started = true; }
        }

        bool exiting;
        /// <summary>Saves, installs a downloaded update if there is one, and closes the game (restarting it after an update if asked).</summary>
        public void ExitGame(bool restartAfterUpdate = false)
        {
            if (exiting) return;
            exiting = true;
            if (started && Sim != null && Sim.Population > 0) SaveTo("Autosave");
            Updater.Instance?.InstallOnExit(restartAfterUpdate);
            Mind?.Shutdown();
            Application.Quit();
        }

        void OnApplicationQuit()
        {
            if (exiting) return;
            exiting = true;
            if (started && Sim != null && Sim.Population > 0) SaveTo("Autosave");
            Updater.Instance?.InstallOnExit(false);
            Mind?.Shutdown();
        }

        // Autosave also when the window loses focus for a while (alt-tab, power loss risk) - at most every 2 minutes.
        float lastFocusSave;
        void OnApplicationFocus(bool focus)
        {
            if (!focus && started && Sim != null && Sim.Population > 0 && Time.unscaledTime - lastFocusSave > 120f) { lastFocusSave = Time.unscaledTime; SaveTo("Autosave"); }
        }
    }
}
