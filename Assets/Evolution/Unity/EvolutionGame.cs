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

        double accumulator;
        int selectedPersonId = -1;

        public Person Selected
        {
            get => Sim?.Get(selectedPersonId);
            set => selectedPersonId = value?.id ?? -1;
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
            Cam = new GameObject("Observer Camera").AddComponent<ObserverCamera>();
            Cam.transform.SetParent(transform);
            UI = gameObject.AddComponent<ObserverUI>();
            Mind = gameObject.AddComponent<MindService>();
            NewWorld(seed);
        }

        public void NewWorld(int newSeed)
        {
            seed = newSeed;
            PlayerPrefs.SetInt("evo_seed", seed);
            if (WorldView != null) Destroy(WorldView.gameObject);
            if (Creatures != null) Destroy(Creatures.gameObject);

            Sim = new Simulation(seed);
            Sim.OnDayEnded += p => Mind?.OnPersonDayEnded(Sim, p);

            WorldView = new GameObject("World View").AddComponent<WorldView>();
            WorldView.transform.SetParent(transform);
            WorldView.Build(Sim);
            Creatures = new GameObject("Creatures").AddComponent<CreatureView>();
            Creatures.transform.SetParent(transform);
            Creatures.Init(Sim);

            Cam.FocusOn(Sim.world.caveEntrance, Sim.world, true);
            selectedPersonId = -1;
            accumulator = 0;
            started = false;
            OnWorldCreated?.Invoke();
        }

        void Update()
        {
            if (Sim == null) return;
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
        }

        void HandleHotkeys()
        {
            if (UI != null && UI.TypingText) return;
            if (Input.GetKeyDown(KeyCode.Space)) { if (!started) started = true; else speedIndex = speedIndex == 0 ? 3 : 0; }
            for (int i = 0; i < Speeds.Length && i < 8; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { speedIndex = i; started = true; }
        }

        void OnApplicationQuit() { Mind?.Shutdown(); }
    }
}
