using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>
    /// Fireworks over a town at the turn of the year (from half past eleven on the last night to the small hours) and on
    /// midsummer night: shells climb on a spark trail, burst into a sphere, a ring or a falling golden willow, light the
    /// streets for a moment and bang a little later.
    /// </summary>
    public class Fireworks : MonoBehaviour
    {
        public static bool TestShow;
        public static int Bursts;
        public static Vector3 LastBurst; public static float LastBurstTime = -100f;
        public float spread = 40f;

        class Shell { public Vector3 p, v; public float t, fuse; public Color c; public int kind; }
        readonly List<Shell> shells = new List<Shell>();
        ParticleSystem trail, stars;
        Light flash; float flashT, next;
        static readonly Color[] colours =
        {
            new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(0.35f, 0.55f, 1f), new Color(1f, 0.85f, 0.35f),
            new Color(1f, 0.4f, 0.9f), new Color(0.95f, 0.95f, 1f), new Color(0.3f, 0.95f, 1f)
        };

        public static bool ShowTime(int day, float h) =>
            (day >= World.DaysPerYear - 1 && h >= 23.4f) || (day == 0 && h < 0.7f) || (day == 172 && h >= 21.6f && h < 22.6f);

        ParticleSystem MakePS(string name, float gravity, float drag)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 8000; m.gravityModifier = gravity; m.startSpeed = 0f; m.startLifetime = 2f;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));
            if (drag > 0f) { var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.drag = drag; lv.multiplyDragByParticleSize = false; lv.multiplyDragByParticleVelocity = false; }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.FireParticleMaterial;
            if (drag > 0f)
            {
                // each star draws a short fading streak behind it, as burning stars do on the eye
                var tr = ps.trails; tr.enabled = true; tr.ratio = 1f; tr.lifetime = 0.22f; tr.minVertexDistance = 0.6f;
                tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 0f));
                tr.inheritParticleColor = true; tr.dieWithParticles = true;
                r.trailMaterial = WorldView.FireParticleMaterial;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        void Start()
        {
            trail = MakePS("Firework trails", 0.05f, 0f);
            stars = MakePS("Firework stars", 0.22f, 1.1f);
            var lg = new GameObject("Firework flash"); lg.transform.SetParent(transform, false);
            flash = lg.AddComponent<Light>(); flash.type = LightType.Point; flash.range = 320f; flash.intensity = 0f; flash.enabled = false; flash.shadows = LightShadows.None;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            bool on = TestShow || ShowTime(CityView.DayNow, CityView.HourNow) && !CityView.RainingNow;
            next -= dt;
            if (on && next <= 0f)
            {
                int n = Random.Range(1, 4);
                for (int i = 0; i < n; i++) Launch();
                next = Random.Range(0.7f, 2f);
            }
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                var s = shells[i];
                s.t += dt; s.v.y -= 9.8f * dt; s.p += s.v * dt;
                var ep = new ParticleSystem.EmitParams { position = s.p, velocity = Random.insideUnitSphere * 0.6f - s.v * 0.05f, startColor = new Color(1f, 0.75f, 0.4f), startSize = 0.7f, startLifetime = Random.Range(0.4f, 0.8f) };
                trail.Emit(ep, 2);
                if (s.t >= s.fuse) { Burst(s); shells.RemoveAt(i); }
            }
            if (flash != null && flash.enabled)
            {
                flashT -= dt;
                flash.intensity = Mathf.Max(0f, flashT) * 9f;
                if (flashT <= 0f) flash.enabled = false;
            }
        }

        public void Launch()
        {
            var o = transform.position + new Vector3(Random.Range(-spread, spread) * 0.3f, 1f, Random.Range(-spread, spread) * 0.3f);
            shells.Add(new Shell
            {
                p = o, v = new Vector3(Random.Range(-4f, 4f), Random.Range(44f, 56f), Random.Range(-4f, 4f)), fuse = Random.Range(2.4f, 3.4f),
                c = colours[Random.Range(0, colours.Length)], kind = Random.Range(0, 3)
            });
        }

        /// <summary>Bursts a shell where it is now (the visual test calls this to freeze a burst in a still).</summary>
        void Burst(Shell s)
        {
            Bursts++; LastBurst = s.p; LastBurstTime = Time.unscaledTime;
            int count = s.kind == 2 ? 170 : 240;
            Vector3 ringN = Random.onUnitSphere;
            for (int k = 0; k < count; k++)
            {
                Vector3 d = Random.onUnitSphere;
                if (s.kind == 1) d = Vector3.ProjectOnPlane(d, ringN).normalized;
                float speed = s.kind == 2 ? Random.Range(10f, 14f) : Random.Range(20f, 26f);
                Color c = s.kind == 2 ? new Color(1f, 0.72f, 0.3f) : Color.Lerp(s.c, Color.white, Random.Range(0f, 0.25f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = s.p, velocity = d * speed + s.v * 0.3f, startColor = c,
                    startSize = s.kind == 2 ? 1.8f : 2.4f, startLifetime = s.kind == 2 ? Random.Range(2.8f, 3.6f) : Random.Range(1.6f, 2.3f)
                };
                stars.Emit(ep, 1);
            }
            if (flash != null) { flash.transform.position = s.p; flash.color = s.kind == 2 ? new Color(1f, 0.75f, 0.4f) : s.c; flash.enabled = true; flashT = 0.45f; }
            AudioManager.Instance?.PlaySynthAt(SfxSynth.Firework(Random.Range(0, 3)), s.p, 0.9f, Random.Range(0.85f, 1.15f), 1200f);
        }

        /// <summary>For the visual test: a burst at once, a given height over the centre.</summary>
        public void TestBurst(Vector3 offset, int kind)
        {
            Burst(new Shell { p = transform.position + offset, v = Vector3.zero, c = colours[kind * 2 % colours.Length], kind = kind });
        }
        /// <summary>For the visual test: lets the bursts open out (a CI frame is too short a moment to tell).</summary>
        public void TestAdvance(float seconds) { if (stars != null) { stars.Simulate(seconds, true, false, false); stars.Play(); } }
    }

    /// <summary>
    /// A market: its people (stallholders, shoppers) are out on market mornings (07:00–14:00) and, on summer evenings
    /// (days 120–240, 19:00–23:00), for the night market under strings of lanterns. The stalls stand all the time.
    /// </summary>
    public class MarketHours : MonoBehaviour
    {
        public GameObject people, lanterns;
        public static bool TestOpen, TestNight;
        float check;

        public static bool Morning(float h) => h >= 7f && h < 14f;
        public static bool NightMarket(int day, float h) => day >= 120 && day <= 240 && h >= 19f && h < 23f;

        void Update()
        {
            check -= Time.unscaledDeltaTime;
            if (check > 0f) return;
            check = 1f;
            float h = CityView.HourNow; int day = CityView.DayNow;
            bool night = TestNight || NightMarket(day, h) && !CityView.RainingNow;
            bool open = TestOpen || night || Morning(h) && !CityView.RainingNow;
            if (people != null && people.activeSelf != open) people.SetActive(open);
            if (lanterns != null && lanterns.activeSelf != night) lanterns.SetActive(night);
        }
    }

    /// <summary>Shows its object only in its season: autumn leaves on the pavements (not under snow), the decorated
    /// tree from the last weeks of the year to the first days of the next.</summary>
    public class SeasonalShow : MonoBehaviour
    {
        public enum Kind { Autumn, Midwinter }
        public Kind kind;
        public static bool TestAutumn, TestMidwinter;
        float check;
        void Start() { Apply(); }
        void Update() { check -= Time.unscaledDeltaTime; if (check > 0f) return; check = 2f; Apply(); }
        void Apply()
        {
            int d = CityView.DayNow;
            bool on = kind == Kind.Autumn
                ? TestAutumn || d >= 200 && d <= 275 && Shader.GetGlobalFloat("_EvoSnow") < 0.2f
                : TestMidwinter || d >= World.DaysPerYear - 24 || d < 6;
            foreach (Transform c in transform) if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
            var r = GetComponent<MeshRenderer>(); if (r != null && r.enabled != on) r.enabled = on;
        }
    }

    /// <summary>The beach is busy on warm summer days (days 140–240, 10:00–18:00, warmer than 17 °C, no rain).</summary>
    public class BeachHours : MonoBehaviour
    {
        public GameObject people;
        public static bool TestOpen;
        float check;
        void Update()
        {
            check -= Time.unscaledDeltaTime;
            if (check > 0f) return;
            check = 2f;
            var g = EvolutionGame.Instance;
            float temp = g != null && g.Sim != null ? g.Sim.world.TemperatureAt(new Vec2(transform.position.x, transform.position.z)) : 20f;
            int d = CityView.DayNow; float h = CityView.HourNow;
            bool open = TestOpen || d >= 140 && d <= 240 && h >= 10f && h < 18f && temp > 17f && !CityView.RainingNow;
            if (people != null && people.activeSelf != open) people.SetActive(open);
        }
    }
}
