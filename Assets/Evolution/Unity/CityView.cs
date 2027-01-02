using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// The town around each band, from the first brick terraces of the steam age to glass towers, launch pads and a
    /// thread to the stars. Its size follows the townsfolk the simulation counts, its look follows the age, its chimneys
    /// follow how much of its power still comes from burning. Machines move at their real speeds (a car 13 m/s, a
    /// rocket accelerating at about one and a half g), and never faster than real time.
    /// </summary>
    public class CityView : MonoBehaviour
    {
        Simulation sim; World world;
        readonly Dictionary<int, (string key, GameObject go)> cities = new Dictionary<int, (string, GameObject)>();
        readonly Dictionary<int, Vec2> centres = new Dictionary<int, Vec2>();
        float nextCheck;
        public static CityView Instance { get; private set; }
        /// <summary>Smoke over the town nearest the camera (0-1), for the fog.</summary>
        public static float Smog;
        /// <summary>Round twenty-six: the tops of the chimney pots of each town (by tribe id), for the winter smoke.</summary>
        public static readonly Dictionary<int, List<Vector3>> Chimneys = new Dictionary<int, List<Vector3>>();
        /// <summary>0 by day, 1 by night (lamps, windows, car lights).</summary>
        public static float NightNow;
        /// <summary>Where each town's middle is (for cameras and tests).</summary>
        public bool TryCentre(int tribe, out Vector3 at) { at = default; if (!centres.TryGetValue(tribe, out var c)) return false; at = Ground(c); return true; }

        /// <summary>Each town's streets for the street life (AgeLife): the centre, its radius, the street lines and the road width.</summary>
        public static readonly Dictionary<int, (Vec2 centre, float maxR, List<List<Vector3>> lines, float rw)> Layout = new Dictionary<int, (Vec2, float, List<List<Vector3>>, float)>();
        /// <summary>The street lamps turn cool-white LED once any town reaches the information age.</summary>
        public static bool LedLamps;
        public static bool HasCity(int tribe) => Instance != null && Instance.cities.ContainsKey(tribe);

        public void Init(Simulation s)
        {
            sim = s; world = s.world; Instance = this; LedLamps = false; Layout.Clear();
            sim.OnFirst += BigMoment;
            sim.OnDisaster += Disaster;
        }
        void OnDestroy() { if (sim != null) { sim.OnFirst -= BigMoment; sim.OnDisaster -= Disaster; } }

        /// <summary>An explosion in the works: a column of black smoke and fire over the town for a while.</summary>
        void Disaster(string kind, Tribe t)
        {
            if (kind != "accident" || !centres.TryGetValue(t.id, out var c)) return;
            var at = Ground(c + new Vec2(Random.Range(-80f, 80f), Random.Range(-80f, 80f)), 4f);
            var go = new GameObject("Works fire"); go.transform.position = at;
            var smoke = VillageView.Puff(go.transform, Vector3.zero, 14f, new Color(0.12f, 0.11f, 0.1f, 0.7f), 14f);
            var m = smoke.main; m.startLifetime = 50f; m.maxParticles = 900; m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
            var l = new GameObject("Fire light").AddComponent<Light>(); l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.15f); l.range = 120f; l.intensity = 4f;
            l.gameObject.AddComponent<Flicker>().baseIntensity = 4f;
            Destroy(go, 240f);
        }

        Vector3 Ground(Vec2 p, float lift = 0f) => new Vector3(p.x, world.HeightAt(p) + lift, p.y);

        public void ForceUpdate() { nextCheck = 0f; Update(); }

        bool unloadSoon;
        void Update()
        {
            if (sim == null) return;
            if (unloadSoon && Time.unscaledTime >= nextCheck - 4.5f) { unloadSoon = false; Resources.UnloadUnusedAssets(); }
            UpdateSkyGlobals();
            UpdateSmog();
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 5f;
            foreach (var t in sim.tribes)
            {
                if (t.extinct || t.townsfolk < 300f || t.era < Era.Industry)
                {
                    if (cities.TryGetValue(t.id, out var old)) { Destroy(old.go); cities.Remove(t.id); }
                    continue;
                }
                int size = Mathf.RoundToInt(Mathf.Log(t.townsfolk, 1.5f));      // rebuilt in coarser steps as the town grows: each rebuild is a stall
                string flags = string.Concat(new[] { Idea.Cars, Idea.Flight, Idea.NuclearFission, Idea.SolarPower, Idea.WindPower, Idea.Rocketry, Idea.ReusableRockets, Idea.FusionPower,
                                                     Idea.SpaceElevator, Idea.Robotics, Idea.Transcendence, Idea.Superconductors }.Select(i => sim.TribeHas(t.id, i) ? "1" : "0"));
                string key = $"{(int)t.era}|{size}|{Mathf.RoundToInt(t.dirtyPower * 4)}|{flags}";
                if (cities.TryGetValue(t.id, out var c) && c.key == key) continue;
                if (c.go != null) { Destroy(c.go); unloadSoon = true; }      // the old town's meshes and the passers-by's clothes are freed after
                var go = BuildCity(t);
                cities[t.id] = (key, go);
                lastNight = -1f;            // new materials start dark: set their glow again
            }
        }

        // ------------------------------------------------------------------ materials

        enum Style { Brick, Concrete, Glass, Future }
        static readonly Dictionary<Style, Material> facades = new Dictionary<Style, Material>();
        static readonly Dictionary<Style, Color> nightGlow = new Dictionary<Style, Color>();
        static Material roofMat, roadOld, roadNew, carMat, glowMat, panelMat, whiteMat, darkMetal;
        static readonly List<Material> nightMaterials = new List<Material>();

        static Style StyleFor(Era e, System.Random r) => e switch
        {
            Era.Industry or Era.EnginesAndWires => Style.Brick,
            Era.Modern => r.NextDouble() < 0.8 ? Style.Concrete : Style.Brick,
            Era.Information => r.NextDouble() < 0.55 ? Style.Glass : Style.Concrete,
            Era.NearFuture => r.NextDouble() < 0.75 ? Style.Glass : Style.Concrete,
            _ => r.NextDouble() < 0.6 ? Style.Future : Style.Glass
        };

        /// <summary>A facade sheet: 8 x 8 window bays (one bay is 3.2 m wide and one storey high), with an emission map of
        /// the windows that are lit at night.</summary>
        static Material Facade(Style s)
        {
            if (facades.TryGetValue(s, out var m)) return m;
            const int N = 512, C = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Facade" + s, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var em = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "FacadeLit" + s, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var px = new Color[N * N]; var ex = new Color[N * N]; var hgt = new float[N * N];
            var rnd = new System.Random((int)s * 77 + 5);
            Color wall = s switch { Style.Brick => new Color(0.5f, 0.26f, 0.19f), Style.Concrete => new Color(0.68f, 0.66f, 0.62f), Style.Glass => new Color(0.5f, 0.53f, 0.55f), _ => new Color(0.9f, 0.91f, 0.92f) };
            Color pane = s switch { Style.Brick => new Color(0.1f, 0.11f, 0.13f), Style.Concrete => new Color(0.13f, 0.16f, 0.19f), Style.Glass => new Color(0.18f, 0.27f, 0.33f), _ => new Color(0.12f, 0.2f, 0.25f) };
            Color lit = s switch { Style.Brick => new Color(1f, 0.72f, 0.4f), Style.Concrete => new Color(1f, 0.86f, 0.62f), Style.Glass => new Color(0.92f, 0.95f, 1f), _ => new Color(0.75f, 0.95f, 1f) };
            float litShare = s switch { Style.Brick => 0.35f, Style.Concrete => 0.42f, Style.Glass => 0.5f, _ => 0.6f };
            // window opening inside a cell, as fractions
            (float x0, float x1, float y0, float y1) win = s switch
            {
                Style.Brick => (0.3f, 0.7f, 0.25f, 0.8f), Style.Concrete => (0.12f, 0.88f, 0.3f, 0.78f),
                Style.Glass => (0.03f, 0.97f, 0.06f, 0.96f), _ => (0.08f, 0.92f, 0.22f, 0.7f)
            };
            for (int cy = 0; cy < 8; cy++)
                for (int cx = 0; cx < 8; cx++)
                {
                    bool on = rnd.NextDouble() < litShare;
                    float warm = 0.75f + (float)rnd.NextDouble() * 0.35f;
                    float blind = (float)rnd.NextDouble();
                    // someone at home: a figure against the lit room (standing on the floor, head at about 0.56 of the storey)
                    bool person = on && rnd.NextDouble() < 0.45;
                    float pxC = win.x0 + (win.x1 - win.x0) * (0.25f + 0.5f * (float)rnd.NextDouble());
                    float lampX = (float)rnd.NextDouble();
                    for (int y = 0; y < C; y++)
                        for (int x = 0; x < C; x++)
                        {
                            float fx = x / (float)C, fy = y / (float)C;
                            int i = (cy * C + y) * N + cx * C + x;
                            bool inWin = fx > win.x0 && fx < win.x1 && fy > win.y0 && fy < win.y1;
                            float n = (float)rnd.NextDouble() * 0.06f - 0.03f;
                            Color c = wall + new Color(n, n, n);
                            if (s == Style.Brick && !inWin) { bool mortar = y % 8 == 0 || (x + (y / 8 % 2) * 8) % 16 == 0; if (mortar) c = new Color(0.62f, 0.58f, 0.52f); }
                            if (s == Style.Glass && !inWin) c = new Color(0.62f, 0.64f, 0.66f);
                            Color e = Color.black;
                            if (inWin)
                            {
                                c = pane + new Color(n, n, n) + new Color(0.05f, 0.06f, 0.07f) * fy;       // sky reflected in the upper pane
                                if (blind < 0.25f && fy > win.y1 - (win.y1 - win.y0) * 0.4f) c = new Color(0.75f, 0.72f, 0.65f);
                                if (on)
                                {
                                    e = lit * warm * (fy > win.y1 - (win.y1 - win.y0) * 0.4f && blind < 0.25f ? 0.5f : 1f);
                                    // the room: brighter round a lamp, dimmer low down; curtains drawn back at the sides
                                    float wx = (fx - win.x0) / (win.x1 - win.x0);
                                    e *= 0.75f + 0.4f * Mathf.Exp(-((wx - lampX) * (wx - lampX)) * 8f) * Mathf.Clamp01((fy - win.y0) / (win.y1 - win.y0) + 0.3f);
                                    if (s != Style.Glass && (wx < 0.12f || wx > 0.88f)) e *= 0.55f;
                                    if (person)
                                    {
                                        float dx = fx - pxC, hy = 0.56f, hr = 0.045f;
                                        bool head = dx * dx + (fy - hy) * (fy - hy) < hr * hr;
                                        bool torso = fy < hy - hr * 0.8f && Mathf.Abs(dx) < 0.06f + (hy - fy) * 0.12f;
                                        if (head || torso) e *= 0.1f;
                                    }
                                }
                            }
                            px[i] = c; ex[i] = e;
                            // depth: windows set back in the wall, a sill below each, brick courses in relief
                            float hv = inWin ? -1f : 0f;
                            if (!inWin && fx > win.x0 - 0.04f && fx < win.x1 + 0.04f && fy < win.y0 && fy > win.y0 - 0.06f) hv = 0.5f;
                            if (s == Style.Brick && !inWin && (y % 8 == 0 || (x + (y / 8 % 2) * 8) % 16 == 0)) hv -= 0.25f;
                            if (inWin && s != Style.Glass && (Mathf.Abs(fx - (win.x0 + win.x1) * 0.5f) < 0.012f || Mathf.Abs(fy - (win.y0 + win.y1) * 0.5f) < 0.012f)) hv = -0.4f;   // glazing bars
                            hgt[i] = hv;
                        }
                }
            tex.SetPixels(px); tex.Apply(true);
            em.SetPixels(ex); em.Apply(true);
            m = new Material(Shader.Find("Standard")) { name = "Facade" + s, mainTexture = tex, enableInstancing = true };
            m.SetTexture("_EmissionMap", em);
            // a normal map from the depths: recesses catch the light on one edge and shade on the other
            {
                var nm = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "FacadeNormal" + s, wrapMode = TextureWrapMode.Repeat };
                var np = new Color[N * N];
                float k = s == Style.Glass ? 1.2f : 3f;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (hgt[y * N + (x + 1) % N] - hgt[y * N + (x + N - 1) % N]) * k;
                        float dy = (hgt[((y + 1) % N) * N + x] - hgt[((y + N - 1) % N) * N + x]) * k;
                        var nv = new Vector3(-dx, -dy, 1f).normalized;
                        np[y * N + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
                    }
                nm.SetPixels(np); nm.Apply(true);
                m.SetTexture("_BumpMap", nm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
            }
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_Glossiness", s == Style.Glass ? 0.85f : s == Style.Future ? 0.6f : 0.15f);
            m.SetFloat("_Metallic", s == Style.Glass ? 0.3f : 0f);
            facades[s] = m; nightMaterials.Add(m); nightGlow[s] = Color.white * 1.3f;
            return m;
        }

        static Material shopGlassMat;
        public static Vector3 CafeAt, ParkAt, PlaygroundAt; public static Transform SkyIslandAt;
        /// <summary>Shop windows: dark reflective glass by day, warmly lit at night (on the night-glow list).</summary>
        static Material ShopGlass()
        {
            if (shopGlassMat != null) return shopGlassMat;
            var m = new Material(Shader.Find("Standard")) { name = "ShopGlass", color = new Color(0.08f, 0.1f, 0.11f), enableInstancing = true };
            m.SetFloat("_Glossiness", 0.9f); m.SetFloat("_Metallic", 0.2f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            shopGlassMat = m; nightMaterials.Add(m);
            return m;
        }

        static readonly Dictionary<string, Material> plainCache = new Dictionary<string, Material>();
        /// <summary>A plain coloured surface, shared by everything of the same colour (sixty cars each with their own
        /// paint and glass materials could not be drawn together).</summary>
        static Material Plain(string name, Color c, float gloss = 0.1f, float metal = 0f)
        {
            string key = $"{name}|{c}|{gloss}|{metal}";
            if (plainCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var m = new Material(Shader.Find("Standard")) { name = name, color = c, enableInstancing = true };
            plainCache[key] = m;
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            return m;
        }

        /// <summary>A small thing giving off light (unlit, HDR): bulbs, rings, beams.</summary>
        public static Material Glow(Color c)
        {
            var sh = Shader.Find("Evolution/Glow");
            if (sh == null)
            {
                var std = new Material(Shader.Find("Standard")) { name = "CityGlow", color = Color.black };
                std.EnableKeyword("_EMISSION"); std.SetColor("_EmissionColor", c);
                return std;
            }
            var m = new Material(sh) { name = "CityGlow", enableInstancing = true };
            m.SetColor("_Color", new Color(c.r, c.g, c.b, 1f)); m.SetFloat("_Intensity", 1f);
            return m;
        }

        static void EnsureMaterials()
        {
            if (roofMat != null) return;
            roofMat = Plain("CityRoof", new Color(0.3f, 0.3f, 0.31f), 0.08f);
            roadOld = Plain("Cobbles", new Color(0.34f, 0.31f, 0.28f), 0.15f);
            roadNew = Plain("Asphalt", new Color(0.36f, 0.34f, 0.31f), 0.05f);      // weathered asphalt: dark grey, not black
            carMat = Plain("CarPaint", Color.white, 0.75f, 0.4f);
            panelMat = Plain("SolarPanel", new Color(0.06f, 0.09f, 0.18f), 0.9f, 0.5f);
            whiteMat = Plain("WhitePaint", new Color(0.92f, 0.92f, 0.9f), 0.5f);
            darkMetal = Plain("DarkMetal", new Color(0.18f, 0.18f, 0.2f), 0.5f, 0.6f);
            glowMat = Glow(new Color(0.9f, 0.88f, 0.8f));      // a pale glass shade by day, alight at night (LateUpdate)
            glowMat.name = "StreetLamp";
        }

        /// <summary>Windows and lamps glow from dusk to dawn.</summary>
        void LateUpdate()
        {
            if (sim == null) return;
            float h = world.HourOfDay;
            bool quiet = false, dark = false;
            foreach (var t in sim.tribes) { if (world.minute < t.quietUntil) quiet = true; if (world.minute < t.blackoutUntil) dark = true; }
            // people out on foot by the hour: few in the small hours, the most at midday, a pandemic empties the streets
            float onFoot = quiet ? (h > 8f && h < 19f ? 0.14f : 0.02f) : h < 5f ? 0.06f : h < 7f ? Mathf.Lerp(0.06f, 0.6f, (h - 5f) / 2f) : h < 18f ? (h > 11f && h < 15f ? 1f : 0.8f) : h < 23f ? Mathf.Lerp(0.8f, 0.2f, (h - 18f) / 5f) : 0.1f;
            crowds.RemoveAll(c => c == null);
            foreach (var c in crowds)
            {
                if (!c.activeSelf) c.SetActive(true);
                int n = c.transform.childCount, want = Mathf.RoundToInt(n * onFoot);
                for (int i = 0; i < n; i++)
                {
                    var ch = c.transform.GetChild(i).gameObject; bool on = i < want; if (ch.activeSelf != on) ch.SetActive(on);
                    if (on) { var mh = ch.GetComponent<MaskHolder>(); var mk = mh != null && mh.mask != null ? mh.mask.transform : null; if (mk != null && mk.gameObject.activeSelf != quiet) mk.gameObject.SetActive(quiet); if (mk != null && quiet) FirstMasked = mk; }
                }
                Masked = quiet ? want : 0;
            }
            float night = Mathf.Clamp01(Mathf.Max(Mathf.InverseLerp(18.3f, 20f, h), Mathf.InverseLerp(6.5f, 5f, h)));
            if (dark) night *= 0.03f;
            NightLights(night);
            NightNow = night;                                    // a blackout: the windows and street lamps go out
            HourNow = h; DayNow = world.DayOfYear; RainingNow = world.raining;
            // rain: the streets darken and shine, more so the wetter they are
            {
                float wet = sim != null && sim.world != null ? Mathf.Clamp01(sim.world.wet * (sim.world.raining ? 1.2f : 1f)) : 0f;
                if (roadNew != null && Mathf.Abs(wet - lastWet) > 0.03f)
                {
                    lastWet = wet;
                    roadNew.SetFloat("_Glossiness", Mathf.Lerp(0.05f, 0.78f, wet)); roadOld.SetFloat("_Glossiness", Mathf.Lerp(0.15f, 0.7f, wet));
                    if (Shader.GetGlobalFloat("_EvoSnow") < 0.05f)
                    {
                        roadNew.color = Color.Lerp(new Color(0.36f, 0.34f, 0.31f), new Color(0.2f, 0.19f, 0.18f), wet);
                        roadOld.color = Color.Lerp(new Color(0.34f, 0.31f, 0.28f), new Color(0.2f, 0.18f, 0.16f), wet);
                    }
                }
            }
            // winter: snow settles on the roofs and, trodden and ploughed, greys the streets
            float snow = Shader.GetGlobalFloat("_EvoSnow");
            if (roofMat != null && Mathf.Abs(snow - lastSnow) > 0.02f)
            {
                lastSnow = snow;
                roofMat.color = Color.Lerp(new Color(0.3f, 0.3f, 0.31f), new Color(0.86f, 0.88f, 0.92f), snow * 0.9f);
                foreach (var (nm, col, gl) in new[] { ("ClayRoof", new Color(0.4f, 0.22f, 0.17f), 0.08f), ("FeltRoof", new Color(0.22f, 0.21f, 0.2f), 0.05f) })
                    Plain(nm, col, gl).color = Color.Lerp(col, new Color(0.86f, 0.88f, 0.92f), snow * 0.9f);
                roadOld.color = Color.Lerp(new Color(0.34f, 0.31f, 0.28f), new Color(0.62f, 0.62f, 0.64f), snow * 0.6f);
                roadNew.color = Color.Lerp(new Color(0.36f, 0.34f, 0.31f), new Color(0.5f, 0.51f, 0.53f), snow * 0.45f);
            }
            // the festive lights strung over the streets in the darkest weeks of the year
            bool festive = night > 0.1f && !dark && (world.DayOfYear >= World.DaysPerYear - 20 || world.DayOfYear < 6);
            festiveLights.RemoveAll(f => f == null);
            foreach (var f in festiveLights) if (f.activeSelf != festive) f.SetActive(festive);
            if (Mathf.Abs(night - lastNight) < 0.01f) return;
            lastNight = night;
            townGlows.RemoveAll(g => g.light == null);
            foreach (var g in townGlows) { g.light.intensity = g.strength * night; g.light.enabled = night > 0.02f; }
            Shader.SetGlobalFloat("_EvoCityGlow", night * Mathf.Clamp01(cities.Count * 0.6f));
            foreach (var m in nightMaterials)
                if (m != null) m.SetColor("_EmissionColor", m == shopGlassMat ? new Color(1f, 0.74f, 0.45f) * 0.3f * night : Color.white * 1.2f * night);
            if (glowMat != null) glowMat.SetColor("_Color", Color.Lerp(new Color(0.75f, 0.74f, 0.7f), (LedLamps ? new Color(0.86f, 0.92f, 1f) : new Color(1f, 0.85f, 0.6f)) * 3f, night));      // sodium-warm, then cool-white LEDs from the information age
        }
        float lastNight = -1f, lastSnow = -1f, lastWet = -1f;
        public static int LampPools, Beacons;
        static Material poolMat, beaconMat;
        static Material PoolMat
        {
            get
            {
                if (poolMat != null) return poolMat;
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f; float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(a, a, a, a));
                }
                tex.Apply();
                poolMat = new Material(Shader.Find("Evolution/Particle")) { name = "LampPool", mainTexture = tex };
                poolMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                poolMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                poolMat.SetColor("_Color", Color.black);
                poolMat.renderQueue = 2990;
                return poolMat;
            }
        }
        static Material BeaconMat => beaconMat != null ? beaconMat : beaconMat = Glow(new Color(1f, 0.05f, 0.02f) * 3f);
        /// <summary>The light pools, blinking tower lights and how few stars show over the town.</summary>
        void NightLights(float night)
        {
            if (poolMat != null) poolMat.SetColor("_Color", (LedLamps ? new Color(0.5f, 0.55f, 0.62f) : new Color(0.62f, 0.45f, 0.22f)) * night * (RainingNow ? 1.4f : 1f));
            if (beaconMat != null)
            {
                bool on = night > 0.2f && (Time.time % 1.6f) < 0.35f;
                beaconMat.SetColor("_Color", on ? new Color(1f, 0.05f, 0.02f) * 4f : new Color(0.25f, 0.02f, 0.01f));
            }
            // light pollution: the bigger and nearer the town, the fewer stars
            float dim = 0f; var cam = Camera.main;
            if (cam != null)
                foreach (var t in sim.tribes)
                {
                    if (t.extinct || t.townsfolk < 2000f || !Layout.TryGetValue(t.id, out var l)) continue;
                    float d = Vector2.Distance(new Vector2(cam.transform.position.x, cam.transform.position.z), new Vector2(l.centre.x, l.centre.y));
                    float size = Mathf.Clamp01((Mathf.Log10(t.townsfolk) - 3.3f) / 2.5f);
                    dim = Mathf.Max(dim, size * Mathf.Clamp01(1f - (d - l.maxR) / 2500f));
                }
            Shader.SetGlobalFloat("_EvoStarsDim", dim * 0.9f);
        }
        /// <summary>The hour, day and rain for the town's clocks (markets, fireworks).</summary>
        public static float HourNow; public static int DayNow; public static bool RainingNow;
        public static Vector3 MarketAt, ChristmasTreeAt, BeachAt, BeachDir, LeavesAt;
        readonly List<Vec2> leafSpots = new List<Vec2>();

        /// <summary>The town beach on summer days: towels laid out on the sand with people sunbathing, parasols, and
        /// swimmers out in the water. From the steam towns on, where the coast is near.</summary>
        void BuildBeach(Transform root, Tribe t, Era era, Vec2 centre)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv == null) return;
            Vec2 edge = default, dir = default; float bd = float.MaxValue;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f; Vec2 d = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                for (float r = 40f; r < 900f && r < bd; r += 8f)
                {
                    Vec2 q = centre + d * r;
                    if (world.IsWaterAt(q)) break;
                    if (world.BiomeAt(q) != Biome.Beach) continue;
                    // water a little further out, deep enough to swim in
                    for (float s2 = 4f; s2 < 60f; s2 += 2f)
                        if (world.IsWaterAt(q + d * s2))
                        {
                            if (world.HeightAt(q + d * (s2 + 10f)) < World.SeaLevel - 1.4f && r < bd) { bd = r; edge = q + d * s2; dir = d; }
                            break;
                        }
                    break;
                }
            }
            if (bd == float.MaxValue) return;
            var beach = new GameObject("Beach life"); beach.transform.SetParent(root, false);
            var people = new GameObject("Bathers"); people.transform.SetParent(beach.transform, false);
            var rnd = new System.Random(t.id * 41 + 9);
            Vec2 side = new Vec2(-dir.y, dir.x);
            var face = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            Color[] towels = { new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.8f), new Color(0.95f, 0.8f, 0.2f), new Color(0.9f, 0.9f, 0.88f), new Color(0.3f, 0.65f, 0.4f) };
            int made = 0;
            for (int i = 0; i < 9; i++)
            {
                Vec2 q = edge - dir * (6f + (i % 3) * 2.2f) + side * ((i - 4) * 2.6f);
                if (world.IsWaterAt(q) || world.HeightAt(q) < World.SeaLevel + 0.15f) continue;
                var gp = Ground(q, 0.02f);
                Part(beach.transform, PrimitiveType.Cube, Plain("Towel" + (i % towels.Length), towels[i % towels.Length], 0.05f), gp, new Vector3(0.9f, 0.02f, 1.9f), face.eulerAngles);
                if (i % 3 == 1)
                {
                    // a parasol beside the towel
                    var pp = Ground(q + side * 1.0f);
                    Part(beach.transform, PrimitiveType.Cylinder, darkMetal, pp + new Vector3(0, 1.1f, 0), new Vector3(0.05f, 1.1f, 0.05f));
                    Part(beach.transform, PrimitiveType.Cylinder, Plain("Parasol" + (i % 3), i % 2 == 0 ? new Color(0.9f, 0.4f, 0.15f) : new Color(0.2f, 0.5f, 0.6f), 0.1f), pp + new Vector3(0, 2.2f, 0), new Vector3(2.3f, 0.06f, 2.3f));
                }
                var who = cv.MakeBather(t.id * 97 + i, (int)era, people.transform);
                if (who == null) continue;
                who.transform.SetPositionAndRotation(gp + Vector3.up * 0.02f, face * Quaternion.Euler(0f, rnd.NextDouble() < 0.5 ? 0f : 180f, 0f));
                cv.HoldExtra(who, "LayToIdle");      // lying down
                made++;
            }
            // swimmers: heads and shoulders out of the water, going slowly round
            for (int i = 0; i < 5; i++)
            {
                Vec2 q = edge + dir * (8f + (i % 3) * 5f) + side * ((i - 2) * 6f);
                if (world.HeightAt(q) > World.SeaLevel - 1.4f) continue;
                var sw = cv.MakeBather(t.id * 89 + i, (int)era, people.transform);
                if (sw == null) continue;
                var st = sw.AddComponent<Stroller>(); st.centre = new Vector3(q.x, 0f, q.y); st.radius = 2.5f + i * 0.5f; st.speed = (i % 2 == 0 ? 1f : -1f) * 0.7f; st.phase = i * 1.3f;
                st.fixedY = World.SeaLevel - 1.3f;
                cv.PlayExtra(sw, "Swim_Fwd_Loop", (float)rnd.NextDouble(), 0.7f);
                made++;
            }
            beach.AddComponent<BeachHours>().people = people;
            if (BeachAt == Vector3.zero && made > 0) { BeachAt = Ground(edge - dir * 4f); BeachDir = new Vector3(dir.x, 0f, dir.y); }
        }
        public readonly List<Fireworks> fireworks = new List<Fireworks>();

        /// <summary>A market square in a park: six stalls with striped awnings in two rows facing the fountain, goods on the
        /// counters, a stallholder behind each, shoppers in front; lanterns strung over the aisle for the summer night market.</summary>
        void BuildMarket(Transform pg, Era era, int pi, CreatureView pcv, System.Random rnd)
        {
            var mk = new GameObject("Market stalls").transform; mk.SetParent(pg, false);
            var hours = mk.gameObject.AddComponent<MarketHours>();
            var folk = new GameObject("Market people"); folk.transform.SetParent(mk, false);
            var lanterns = new GameObject("Lanterns"); lanterns.transform.SetParent(mk, false);
            var wood = Plain("StallWood", new Color(0.4f, 0.28f, 0.17f), 0.15f);
            var white = Plain("AwningWhite", new Color(0.9f, 0.88f, 0.82f), 0.1f);
            Color[] canv = { new Color(0.6f, 0.12f, 0.1f), new Color(0.15f, 0.35f, 0.2f), new Color(0.15f, 0.25f, 0.5f), new Color(0.85f, 0.6f, 0.15f) };
            Color[] goods = { new Color(0.75f, 0.1f, 0.08f), new Color(0.95f, 0.55f, 0.1f), new Color(0.35f, 0.6f, 0.2f), new Color(0.9f, 0.8f, 0.3f), new Color(0.45f, 0.2f, 0.45f), new Color(0.55f, 0.36f, 0.18f), new Color(0.85f, 0.85f, 0.8f) };
            int st = 0;
            foreach (float sx in new[] { -5.4f, 5.4f })
                for (int r = 0; r < 3; r++)
                {
                    var stall = new GameObject("Stall").transform; stall.SetParent(mk, false);
                    stall.localPosition = new Vector3(sx, 0f, (r - 1) * 3.4f); stall.localRotation = Quaternion.Euler(0f, sx > 0f ? -90f : 90f, 0f);
                    foreach (float px in new[] { -1.05f, 1.05f }) foreach (float pz in new[] { -0.55f, 0.55f })
                            Part(stall, PrimitiveType.Cylinder, wood, new Vector3(px, 1.1f, pz), new Vector3(0.06f, 1.1f, 0.06f));
                    Part(stall, PrimitiveType.Cube, wood, new Vector3(0f, 0.45f, 0.3f), new Vector3(2.2f, 0.9f, 0.8f));
                    for (int k = 0; k < 3; k++)
                        Part(stall, PrimitiveType.Cube, Plain("Goods" + ((st * 3 + k) % goods.Length), goods[(st * 3 + k) % goods.Length], 0.3f), new Vector3((k - 1) * 0.68f, 0.96f, 0.32f), new Vector3(0.58f, 0.13f, 0.55f));
                    var cm = Plain("Awning" + (st % canv.Length), canv[st % canv.Length], 0.1f);
                    for (int sp = 0; sp < 4; sp++)
                        Part(stall, PrimitiveType.Cube, sp % 2 == 0 ? cm : white, new Vector3(-0.9f + sp * 0.6f, 2.28f, 0.1f), new Vector3(0.6f, 0.04f, 1.7f), new Vector3(-12f, 0f, 0f));
                    var seller = pcv.MakeExtra(pi * 53 + st, (int)era, folk.transform);
                    if (seller != null)
                    {
                        seller.transform.SetPositionAndRotation(stall.TransformPoint(0f, 0f, -0.55f), stall.rotation);
                        pcv.PlayExtra(seller, rnd.NextDouble() < 0.5 ? "Idle_Talking_Loop" : "Idle_Loop", (float)rnd.NextDouble());
                    }
                    int shoppers = rnd.Next(1, 3);
                    for (int k = 0; k < shoppers; k++)
                    {
                        var shopper = (k == 1 && rnd.NextDouble() < 0.4) ? pcv.MakeChildExtra(pi * 59 + st * 3 + k, (int)era, folk.transform) : pcv.MakeExtra(pi * 59 + st * 3 + k, (int)era, folk.transform);
                        if (shopper == null) continue;
                        shopper.transform.SetPositionAndRotation(stall.TransformPoint((k == 0 ? -0.5f : 0.55f) + (float)rnd.NextDouble() * 0.2f, 0f, 1.25f + (float)rnd.NextDouble() * 0.3f), stall.rotation * Quaternion.Euler(0f, 180f + (k == 0 ? 15f : -20f), 0f));
                        pcv.PlayExtra(shopper, rnd.NextDouble() < 0.6 ? "Idle_Talking_Loop" : "Idle_Loop", (float)rnd.NextDouble());
                    }
                    st++;
                }
            // lanterns: paper lanterns strung across the aisle, sagging between the awnings
            var lamp = Glow(new Color(1f, 0.62f, 0.3f) * 1.8f);
            for (int r = 0; r < 3; r++)
            {
                float z = (r - 1) * 3.4f;
                for (int k = 0; k <= 10; k++)
                {
                    float u = k / 10f;
                    var p = new Vector3(Mathf.Lerp(-4.3f, 4.3f, u), 2.75f - Mathf.Sin(u * Mathf.PI) * 0.45f, z);
                    var l = Part(lanterns.transform, PrimitiveType.Sphere, lamp, p, new Vector3(0.24f, 0.3f, 0.24f));
                    l.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            var ll = new GameObject("Lantern light").AddComponent<Light>(); ll.transform.SetParent(lanterns.transform, false); ll.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            ll.type = LightType.Point; ll.range = 12f; ll.intensity = 1.6f; ll.color = new Color(1f, 0.7f, 0.4f); ll.shadows = LightShadows.None;
            lanterns.SetActive(false);
            hours.people = folk; hours.lanterns = lanterns;
            // midwinter: a tall fir hung with coloured lights and a star, at the end of the market aisle
            {
                var xt = new GameObject("Christmas tree").transform; xt.SetParent(mk, false); xt.localPosition = new Vector3(0f, 0f, -5.6f);
                var mb = new MeshBuilder(pi * 13 + 5);
                mb.Cylinder(Vector3.zero, new Vector3(0f, 0.8f, 0f), 0.16f, 0.14f, 8, new Color(0.35f, 0.24f, 0.15f));
                for (int tier = 0; tier < 5; tier++)
                {
                    float y0 = 0.6f + tier * 0.95f, r = 1.8f - tier * 0.33f;
                    mb.Cone(new Vector3(0f, y0, 0f), new Vector3(0f, y0 + 1.5f, 0f), r, 14, new Color(0.1f, 0.26f, 0.14f));
                }
                var tr = new GameObject("Fir"); tr.transform.SetParent(xt, false);
                tr.AddComponent<MeshFilter>().sharedMesh = mb.Build("ChristmasFir");
                tr.AddComponent<MeshRenderer>().sharedMaterial = WorldView.LitVertexMaterial;
                Color[] bc = { new Color(1f, 0.8f, 0.4f), new Color(1f, 0.2f, 0.15f), new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f) };
                var bulbs = new[] { new Builder(), new Builder(), new Builder(), new Builder() };
                for (int bi = 0; bi < 90; bi++)
                {
                    float u = bi / 90f, hgt = 0.9f + u * 4.6f, rad = Mathf.Lerp(1.7f, 0.25f, u) * 0.92f, ang = bi * 2.4f;
                    var bp = new Vector3(Mathf.Cos(ang) * rad, hgt, Mathf.Sin(ang) * rad);
                    bulbs[bi % 4].Box(bp, 0.09f, 0.09f, 0.09f, 0f, 3f, null);
                }
                for (int kc = 0; kc < 4; kc++) Holder(xt, "Tree lights", bulbs[kc].Make("TreeLights"), Glow(bc[kc] * 1.8f), false);
                var star = Part(xt, PrimitiveType.Sphere, Glow(new Color(1f, 0.85f, 0.4f) * 2.5f), new Vector3(0f, 6.25f, 0f), new Vector3(0.35f, 0.35f, 0.12f));
                star.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                xt.gameObject.AddComponent<SeasonalShow>().kind = SeasonalShow.Kind.Midwinter;
                if (ChristmasTreeAt == Vector3.zero) ChristmasTreeAt = xt.position;
            }
            if (MarketAt == Vector3.zero) MarketAt = mk.position;
        }
        readonly List<GameObject> festiveLights = new List<GameObject>();
        /// <summary>For the visual test: festive light strings made / lit.</summary>
        public bool FestiveCentre(out Vector3 c)
        {
            c = default;
            foreach (var f in festiveLights)
            {
                if (f == null) continue;
                var r = f.GetComponentInChildren<MeshRenderer>(true); if (r == null) continue;
                var m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null || m.vertexCount == 0) continue;
                c = r.transform.TransformPoint(m.vertices[m.vertexCount / 2]); return true;
            }
            return false;
        }
        public string FestiveInfo => $"festive {festiveLights.Count(f => f != null)} made, {festiveLights.Count(f => f != null && f.activeSelf)} lit, day {world.DayOfYear}";
        readonly List<(Light light, float strength)> townGlows = new List<(Light, float)>();

        // ------------------------------------------------------------------ building the town

        /// <summary>Gathers boxes into one mesh per material.</summary>
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> tri = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count; var nn = Vector3.Cross(d - a, b - a).normalized;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(nn);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                tri.Add(i); tri.Add(i + 3); tri.Add(i + 1); tri.Add(i + 1); tri.Add(i + 3); tri.Add(i + 2);
            }
            /// <summary>A rotated box; the walls get facade UVs (one 8x8 sheet = 8 bays by 8 storeys).</summary>
            public void Box(Vector3 bottomCentre, float w, float d, float h, float yaw, float storey, Builder roof)
            {
                var rot = Quaternion.Euler(0, yaw, 0);
                Vector3 P(float x, float y, float z) => bottomCentre + rot * new Vector3(x, y, z);
                float hw = w * 0.5f, hd = d * 0.5f;
                var c = new[] { P(-hw, 0, -hd), P(hw, 0, -hd), P(hw, 0, hd), P(-hw, 0, hd) };
                var lens = new[] { w, d, w, d };
                float vTop = h / storey / 8f;
                for (int s = 0; s < 4; s++)
                {
                    var a = c[s]; var b = c[(s + 1) % 4];
                    float u1 = lens[s] / 3.2f / 8f;
                    // the lowest 3 m are below ground on slopes: start the facade a storey down
                    Quad(a, b, b + Vector3.up * h, a + Vector3.up * h, new Vector2(0, -3f / storey / 8f), new Vector2(u1, -3f / storey / 8f), new Vector2(u1, vTop), new Vector2(0, vTop));
                    // (the base of each wall starts at y=0 of the box, which the caller puts 3 m below the lowest ground)
                }
                var r = roof ?? this;
                r.Quad(P(-hw, h, -hd), P(hw, h, -hd), P(hw, h, hd), P(-hw, h, hd), Vector2.zero, new Vector2(w / 10f, 0), new Vector2(w / 10f, d / 10f), new Vector2(0, d / 10f));
            }
            public Mesh Make(string name)
            {
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
                m.RecalculateBounds(); m.RecalculateTangents();
                return m;
            }
        }

        GameObject Holder(Transform parent, string name, Mesh mesh, Material mat, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        bool Buildable(Vec2 c, float half, Vec2 home, float maxRise = -1f)
        {
            if (Vec2.Dist(c, home) < 55f) return false;        // the old camp stays as it is
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 9; k++)
            {
                var q = c + new Vec2((k % 3 - 1) * half, (k / 3 - 1) * half);
                if (!world.IsWalkable(q) || world.IsWaterAt(q) || world.InCave(q)) return false;
                float y = world.HeightAt(q); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
            }
            if (hi - lo > (maxRise >= 0f ? maxRise : half * 0.6f)) return false;
            foreach (var s in world.structures) if (Vec2.SqrDist(s.pos, c) < (half + 9f) * (half + 9f)) return false;
            foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Field && Vec2.SqrDist(n.pos, c) < (half + 8f) * (half + 8f)) return false;
            return true;
        }

        /// <summary>Where the town grows: the flattest open land a little way from the old camp.</summary>
        Vec2 ChooseCentre(Tribe t)
        {
            Vec2 best = t.home; float bestScore = float.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                for (float d = 110f; d <= 330f; d += 110f)
                {
                    Vec2 c = t.home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    int ok = 0; float rough = 0f;
                    for (int k = 0; k < 25; k++)
                    {
                        Vec2 q = c + new Vec2((k % 5 - 2) * 40f, (k / 5 - 2) * 40f);
                        if (world.IsWalkable(q) && !world.IsWaterAt(q)) { ok++; rough += Mathf.Abs(world.HeightAt(q) - world.HeightAt(c)); }
                    }
                    float score = (25 - ok) * 50f + rough / Mathf.Max(1, ok) + d * 0.05f;
                    if (score < bestScore) { bestScore = score; best = c; }
                }
            }
            return best;
        }

        /// <summary>For the visual test: where the last civic building went, or why it found no block.</summary>
        public static string CivicLog = "";

        GameObject BuildCity(Tribe t)
        {
            EnsureMaterials();
            var root = new GameObject("City " + t.name); root.transform.SetParent(transform, false);
            var rnd = new System.Random(t.id * 131 + 7);
            var centre = sim.TownCentre(t); centres[t.id] = centre;
            var chim = new List<Vector3>(); Chimneys[t.id] = chim;      // round twenty-six: where the chimney pots are (winter smoke)
            Era era = t.era;
            const float cell = 28f;
            float foot = era <= Era.EnginesAndWires ? 18f : 19f;
            int want = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(t.townsfolk) * 0.9f), 6, 420);
            // cells in a spiral from the middle
            var cells = new List<(int x, int y)>();
            for (int r = 0; r < 40 && cells.Count < want * 3; r++)
                for (int x = -r; x <= r; x++)
                    for (int y = -r; y <= r; y++)
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == r) cells.Add((x, y));
            var used = new HashSet<(int, int)>();
            var lots = new List<Vec2>();
            var builders = new Dictionary<Style, Builder>();
            var roof = new Builder();
            var oldRoofs = new[] { roof, new Builder(), new Builder() };
            // street-level and rooftop detail: shop windows, awnings, parapets, plant rooms
            var shopGlass = new Builder(); var trim = new Builder(); var awnings = new[] { new Builder(), new Builder(), new Builder() };
            var neon = new[] { new Builder(), new Builder(), new Builder() };
            var roofGarden = new Builder(); var solar = new Builder(); var screens = new[] { new Builder(), new Builder(), new Builder() };
            var beacons = new Builder();
            var cafeCv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null; int cafes = 0;
            float maxR = Mathf.Sqrt(want) * cell * 0.6f + cell;
            // the school, the clinic and the works on their own blocks (Simulation.CivicSpot sends people there)
            foreach (Simulation.Civic kind in System.Enum.GetValues(typeof(Simulation.Civic)))
            {
                // the planned block, or failing that the nearest level, open block (the people are told where it went)
                var plan = sim.CivicCell(kind);
                (int x, int y) cc = plan; Vec2 c = default; float lo = 0f, hi = 0f; bool found = false;
                var tries = new List<(int, int)> { plan };
                foreach (var cl in cells) if (Mathf.Max(Mathf.Abs(cl.x), Mathf.Abs(cl.y)) <= 9) tries.Add(cl);
                int notOpen = 0, steep = 0;
                foreach (var tc in tries)
                {
                    if (used.Contains(tc) || (tc.Item1 == 0 && tc.Item2 == 0)) continue;
                    var q = centre + new Vec2(tc.Item1 * cell, tc.Item2 * cell);
                    if (!Buildable(q, kind == Simulation.Civic.Market ? 9f : 11f, t.home, 8f)) { notOpen++; continue; }
                    float l2 = float.MaxValue, h2 = float.MinValue;
                    for (int k = 0; k < 9; k++) { float h = world.HeightAt(q + new Vec2((k % 3 - 1) * 7.5f, (k / 3 - 1) * 9.5f)); l2 = Mathf.Min(l2, h); h2 = Mathf.Max(h2, h); }
                    if (h2 - l2 > 4f) { steep++; continue; }      // a deep plinth takes up a slope of up to 4 m
                    cc = tc; c = q; lo = l2; hi = h2; found = true; break;
                }
                CivicLog = $"{t.name} {kind}: {(found ? $"at {cc}" : "nowhere")} (tried {tries.Count}, not open {notOpen}, steep {steep}, used {used.Count})";
                if (!found) continue;
                used.Add(cc);
                sim.SetCivicSpot(t, kind, c);
                GetComponent<WorldView>()?.ClearPlot(c, 13.5f);
                // the floor at the top of the slope, on a plinth reaching down past the lowest corner
                StructureVisuals.Civic(root.transform, (StructureVisuals.CivicKind)(int)kind, (int)era, new Vector3(c.x, hi, c.y), hi - lo + 2f);
                // the works shift: workers walking in along the street in the morning and home in the evening
                if (kind == Simulation.Civic.Works && era >= Era.Industry && cafeCv != null)
                {
                    float rwS = era >= Era.Modern ? 8f : 6f;
                    Vec2 gate = new Vec2(c.x, c.y + cell * 0.5f - rwS * 0.5f - 1.1f);
                    float sx = c.x > centre.x ? -1f : 1f;
                    var sw = new GameObject("Shift"); sw.transform.SetParent(root.transform, false);
                    var shift = sw.AddComponent<ShiftWorkers>();
                    shift.gate = Ground(gate); shift.town = Ground(gate + new Vec2(sx * 3f * cell, 0f));
                    shift.Build(cafeCv, (int)era, t.id * 97 + 31);
                }
            }
            foreach (var (x, y) in cells)
            {
                if (used.Count >= want) break;
                if (used.Contains((x, y))) continue;
                Vec2 c = centre + new Vec2(x * cell, y * cell);
                if (!Buildable(c, foot * 0.5f + 1f, t.home)) continue;
                used.Add((x, y));
                lots.Add(c);                                               // (cleared below: no trees through floors)
                float dist = Vec2.Dist(c, centre) / maxR;
                var style = StyleFor(era, rnd);
                float storey = 3.3f;
                float floors = era switch
                {
                    Era.Industry => 2 + rnd.Next(0, 3),
                    Era.EnginesAndWires => 3 + rnd.Next(0, 4),
                    Era.Modern => 3 + rnd.Next(0, 7) + (dist < 0.3f && rnd.NextDouble() < 0.4 ? rnd.Next(8, 22) : 0),
                    Era.Information => 4 + rnd.Next(0, 9) + (dist < 0.35f && rnd.NextDouble() < 0.5 ? rnd.Next(12, 40) : 0),
                    Era.NearFuture => 5 + rnd.Next(0, 10) + (dist < 0.4f && rnd.NextDouble() < 0.55 ? rnd.Next(15, 55) : 0),
                    _ => 6 + rnd.Next(0, 12) + (dist < 0.45f && rnd.NextDouble() < 0.6 ? rnd.Next(20, 90) : 0)
                };
                floors = Mathf.Max(1, Mathf.RoundToInt(floors * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(dist))));
                float lo = float.MaxValue;
                for (int k = 0; k < 4; k++) lo = Mathf.Min(lo, world.HeightAt(c + new Vec2((k % 2 - 0.5f) * foot, (k / 2 - 0.5f) * foot)));
                if (!builders.TryGetValue(style, out var b)) { b = new Builder(); builders[style] = b; }
                float w = foot - rnd.Next(0, 4), d = foot - rnd.Next(0, 4);
                // terraces in the older towns: two or three narrow houses side by side
                if (era <= Era.EnginesAndWires)
                {
                    int parts = 2 + rnd.Next(0, 2);
                    for (int k = 0; k < parts; k++)
                    {
                        float pw = w / parts, fl = Mathf.Max(2, floors + rnd.Next(-1, 2));
                        var bc = new Vector3(c.x - w * 0.5f + pw * (k + 0.5f), lo - 3f, c.y);
                        // each house in the terrace has its own roof: slate, old red clay or tarred felt
                        b.Box(bc, pw - 0.2f, d, fl * storey + 3f, 0f, storey, oldRoofs[(int)((c.x * 7f + c.y * 13f + k * 5f) % 3f + 3f) % 3]);
                        // chimney pots
                        roof.Box(bc + new Vector3(pw * 0.25f, fl * storey + 3f, d * 0.3f), 0.8f, 1.6f, 1.6f, 0f, storey, null);
                        chim.Add(bc + new Vector3(pw * 0.25f, fl * storey + 3f + 1.7f, d * 0.3f));
                    }
                }
                else
                {
                    b.Box(new Vector3(c.x, lo - 3f, c.y), w, d, floors * storey + 3f, 0f, storey, roof);
                    float top = lo + floors * storey;
                    // shops on the ground floor: a glazed front set in a dark frame, an awning over the pavement on two sides
                    if (dist < 0.75f && rnd.NextDouble() < 0.7)
                    {
                        shopGlass.Box(new Vector3(c.x, lo - 1f, c.y), w + 0.24f, d + 0.24f, 4.0f, 0f, storey, null);
                        trim.Box(new Vector3(c.x, lo + 3.0f, c.y), w + 0.4f, d + 0.4f, 0.45f, 0f, storey, null);
                        var aw = awnings[rnd.Next(3)];
                        // a lit sign over the shop on each long face (modern towns)
                        if (era >= Era.Modern)
                        {
                            var nb = neon[rnd.Next(3)];
                            float sw = Mathf.Min(w * 0.55f, 7f);
                            nb.Box(new Vector3(c.x, lo + 3.55f, c.y + d * 0.5f + 0.16f), sw, 0.1f, 0.55f, 0f, storey, null);
                            nb.Box(new Vector3(c.x, lo + 3.55f, c.y - d * 0.5f - 0.16f), sw, 0.1f, 0.55f, 0f, storey, null);
                        }
                        // a café: tables out on the pavement, people sitting over a drink
                        if (era >= Era.EnginesAndWires && cafeCv != null && cafes < 8 && dist < 0.55f && rnd.NextDouble() < 0.35)
                        {
                            cafes++;
                            float fz = c.y + d * 0.5f + 2.2f;
                            var cafe = new GameObject("Cafe"); cafe.transform.SetParent(root.transform, false);
                            for (int k = 0; k < 3; k++)
                            {
                                float tx = c.x + (k - 1) * 2.6f;
                                float gy = world.HeightAt(new Vec2(tx, fz));
                                if (gy > lo + 1.5f) continue;
                                var tp = new Vector3(tx, gy, fz);
                                Part(cafe.transform, PrimitiveType.Cylinder, darkMetal, tp + new Vector3(0, 0.37f, 0), new Vector3(0.06f, 0.37f, 0.06f));
                                Part(cafe.transform, PrimitiveType.Cylinder, whiteMat, tp + new Vector3(0, 0.75f, 0), new Vector3(0.7f, 0.02f, 0.7f));
                                if (k != 1) { Part(cafe.transform, PrimitiveType.Cylinder, darkMetal, tp + new Vector3(0, 1.2f, 0), new Vector3(0.04f, 1.2f, 0.04f)); Part(cafe.transform, PrimitiveType.Cylinder, Plain("Parasol" + k, k == 0 ? new Color(0.85f, 0.82f, 0.72f) : new Color(0.55f, 0.12f, 0.1f), 0.1f), tp + new Vector3(0, 2.3f, 0), new Vector3(2.2f, 0.06f, 2.2f)); }
                                for (int sdx = -1; sdx <= 1; sdx += 2)
                                {
                                    var seatAt = tp + new Vector3(sdx * 0.62f, 0, 0);
                                    Part(cafe.transform, PrimitiveType.Cube, darkMetal, seatAt + new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.05f, 0.42f));
                                    if (rnd.NextDouble() < 0.8)
                                    {
                                        var guest = cafeCv.MakeExtra((int)(tx * 13f) + sdx, (int)era, cafe.transform);
                                        if (guest != null)
                                        {
                                            guest.transform.position = seatAt + new Vector3(sdx * 0.06f, 0f, 0f);
                                            guest.transform.rotation = Quaternion.Euler(0, sdx > 0 ? -90f : 90f, 0);
                                            cafeCv.PlayExtra(guest, rnd.NextDouble() < 0.6 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", (float)rnd.NextDouble());
                                        }
                                    }
                                }
                            }
                            if (CafeAt == Vector3.zero) CafeAt = new Vector3(c.x, lo, fz);
                        }
                        if (rnd.NextDouble() < 0.6)
                            foreach (float side in new[] { 1f, -1f })
                            {
                                // over the pavement at that face's own ground level (the lot may slope), never below the shop's top
                                var fp = new Vec2(c.x, c.y + side * (d * 0.5f + 0.8f));
                                float gy = Mathf.Max(world.HeightAt(fp - new Vec2(w * 0.4f, 0f)), world.HeightAt(fp), world.HeightAt(fp + new Vec2(w * 0.4f, 0f)));
                                if (gy + 2.6f > lo + 3.0f) continue;      // the street is higher than the shop front: no room
                                aw.Box(new Vector3(c.x, gy + 2.6f, fp.y), w * 0.85f, 1.4f, 0.12f, 0f, storey, null);
                            }
                    }
                    // a parapet round the flat roof and the plant on it
                    float pw2 = 0.3f;
                    trim.Box(new Vector3(c.x, top, c.y + d * 0.5f - pw2 * 0.5f), w, pw2, 1.0f, 0f, storey, null);
                    trim.Box(new Vector3(c.x, top, c.y - d * 0.5f + pw2 * 0.5f), w, pw2, 1.0f, 0f, storey, null);
                    trim.Box(new Vector3(c.x + w * 0.5f - pw2 * 0.5f, top, c.y), pw2, d, 1.0f, 0f, storey, null);
                    trim.Box(new Vector3(c.x - w * 0.5f + pw2 * 0.5f, top, c.y), pw2, d, 1.0f, 0f, storey, null);
                    // the future roof: gardens and solar panels in place of plant rooms
                    if (era >= Era.NearFuture && floors <= 40)
                    {
                        if (rnd.NextDouble() < 0.5) roofGarden.Box(new Vector3(c.x, top, c.y), w - 1.2f, d - 1.2f, 0.5f, 0f, storey, null);
                        else for (int sp = 0; sp < 4; sp++) solar.Box(new Vector3(c.x - w * 0.3f + sp * w * 0.2f, top + 0.3f, c.y), w * 0.16f, d * 0.7f, 0.12f, 0f, storey, null);
                    }
                    // a big lit screen on the face of the taller towers
                    if (era >= Era.Information && floors > 10 && rnd.NextDouble() < 0.4)
                        screens[rnd.Next(3)].Box(new Vector3(c.x, lo + storey * Mathf.Min(floors * 0.4f, 8f), c.y + d * 0.5f + 0.12f), w * 0.6f, 0.1f, storey * 3f, 0f, storey, null);
                    if (floors <= 25 && era < Era.NearFuture)
                    {
                        int units = 1 + rnd.Next(3);
                        for (int u = 0; u < units; u++)
                            trim.Box(new Vector3(c.x + ((float)rnd.NextDouble() - 0.5f) * w * 0.5f, top, c.y + ((float)rnd.NextDouble() - 0.5f) * d * 0.5f), 1.6f + (float)rnd.NextDouble() * 2.5f, 1.4f + (float)rnd.NextDouble() * 2f, 1.2f + (float)rnd.NextDouble() * 1.8f, 0f, storey, null);
                    }
                    // a slimmer tower stage on the tallest
                    if (floors > 25) b.Box(new Vector3(c.x, lo - 3f + floors * storey + 3f, c.y), w * 0.7f, d * 0.7f, floors * 0.2f * storey, 0f, storey, roof);
                    // red lights on the tall towers for the aeroplanes, blinking at night
                    if (era >= Era.EnginesAndWires && floors > 14)
                    {
                        float roofY = floors > 25 ? lo + floors * storey + floors * 0.2f * storey : top + 1.2f;
                        beacons.Box(new Vector3(c.x, roofY, c.y), 0.45f, 0.45f, 0.45f, 0f, storey, null); Beacons++;
                    }
                }
            }
            GetComponent<WorldView>()?.ClearLots(lots, foot * 0.5f + 1f);
            foreach (var kv in builders) Holder(root.transform, "Buildings " + kv.Key, kv.Value.Make("City" + kv.Key), Facade(kv.Key));
            Holder(root.transform, "Roofs", roof.Make("Roofs"), roofMat);
            var neonCols = new[] { new Color(1f, 0.15f, 0.55f), new Color(0.15f, 0.85f, 1f), new Color(1f, 0.7f, 0.25f) };
            for (int k = 0; k < 3; k++) if (neon[k].v.Count > 0) Holder(root.transform, "Signs", neon[k].Make("Signs" + k), Glow(neonCols[k] * 2.2f));
            if (roofGarden.v.Count > 0) Holder(root.transform, "Roof gardens", roofGarden.Make("RoofGardens"), Plain("RoofGarden", new Color(0.22f, 0.36f, 0.14f), 0.05f));
            if (solar.v.Count > 0) Holder(root.transform, "Solar roofs", solar.Make("SolarRoofs"), Plain("SolarPanel", new Color(0.05f, 0.08f, 0.16f), 0.85f, 0.3f));
            var scr = new List<Material>();
            for (int k = 0; k < 3; k++) if (screens[k].v.Count > 0) { var sm = Glow(neonCols[k] * 1.6f); scr.Add(sm); Holder(root.transform, "Screens", screens[k].Make("Screens" + k), sm); }
            if (scr.Count > 0) root.AddComponent<ScreenCycler>().mats = scr.ToArray();
            if (shopGlass.v.Count > 0) Holder(root.transform, "Shop windows", shopGlass.Make("ShopWindows"), ShopGlass());
            if (beacons.v.Count > 0) { var bg = Holder(root.transform, "Tower beacons", beacons.Make("Beacons"), BeaconMat, false); }
            if (trim.v.Count > 0) Holder(root.transform, "Parapets and plant", trim.Make("Trim"), Plain("Trim", new Color(0.42f, 0.42f, 0.41f), 0.12f));
            var awCols = new[] { new Color(0.55f, 0.12f, 0.1f), new Color(0.12f, 0.3f, 0.22f), new Color(0.2f, 0.25f, 0.45f) };
            for (int k = 0; k < 3; k++) if (awnings[k].v.Count > 0) Holder(root.transform, "Awnings", awnings[k].Make("Awnings" + k), Plain("Awning" + k, awCols[k], 0.1f));
            Holder(root.transform, "Roofs clay", oldRoofs[1].Make("RoofsClay"), Plain("ClayRoof", new Color(0.4f, 0.22f, 0.17f), 0.08f));
            Holder(root.transform, "Roofs felt", oldRoofs[2].Make("RoofsFelt"), Plain("FeltRoof", new Color(0.22f, 0.21f, 0.2f), 0.05f));

            // roads along the edges of the used cells
            var road = new Builder();
            var lampSpots = new List<Vector3>();
            var lines = new List<List<Vector3>>();
            float rw = era >= Era.Modern ? 8f : 6f;
            var edges = new HashSet<(int, int, int)>();       // (x, y, dir) dir 0 = edge along x at y-0.5, 1 = along y at x-0.5
            foreach (var (x, y) in used) { edges.Add((x, y, 0)); edges.Add((x, y + 1, 0)); edges.Add((x, y, 1)); edges.Add((x + 1, y, 1)); }
            foreach (var (x, y, dir) in edges)
            {
                Vec2 a = centre + (dir == 0 ? new Vec2((x - 0.5f) * cell, (y - 0.5f) * cell) : new Vec2((x - 0.5f) * cell, (y - 0.5f) * cell));
                Vec2 bEnd = a + (dir == 0 ? new Vec2(cell, 0) : new Vec2(0, cell));
                RoadStrip(road, a, bEnd, rw);
                if (era >= Era.EnginesAndWires && ((x + y) & 1) == 0) lampSpots.Add(Ground(a + (dir == 0 ? new Vec2(0, rw * 0.5f + 0.6f) : new Vec2(rw * 0.5f + 0.6f, 0))));
            }
            Holder(root.transform, "Roads", road.Make("Roads"), era >= Era.Modern ? roadNew : roadOld, false);
            {
                // nothing grows on a street: fell and clear along every one, pavements included
                var segs = new List<(Vec2, Vec2)>();
                foreach (var (x, y, dir) in edges)
                {
                    Vec2 a = centre + new Vec2((x - 0.5f) * cell, (y - 0.5f) * cell);
                    segs.Add((a, a + (dir == 0 ? new Vec2(cell, 0) : new Vec2(0, cell))));
                }
                GetComponent<WorldView>()?.ClearRoads(segs, rw * 0.5f + 1.5f);
                // pavements with a kerb along both sides of every street, lawns (or cobbled yards in the old towns)
                // on the lots, and from the age of engines a row of street trees
                var pave = new Builder(); var lawn = new Builder();
                float pw = era >= Era.EnginesAndWires ? 2.2f : 1.5f;
                foreach (var (sa, sb) in segs)
                {
                    Vec2 d = (sb - sa) * (1f / Mathf.Max(0.1f, Vec2.Dist(sa, sb))), n = new Vec2(-d.y, d.x);
                    foreach (float sideSign in new[] { -1f, 1f })
                    {
                        Vec2 off = n * (sideSign * (rw * 0.5f + pw * 0.5f));
                        RoadStrip(pave, sa + off, sb + off, pw, 0.16f);
                    }
                }
                foreach (var c in lots) Plate(lawn, c, cell * 0.5f - rw * 0.5f - pw + 0.05f, 0.12f);
                // blocks left between the streets with no building (too steep, or by the old camp) become small parks
                var parks = new List<Vec2>();
                foreach (var (x, y) in cells)
                {
                    if (used.Contains((x, y))) continue;
                    int sides = (edges.Contains((x, y, 0)) ? 1 : 0) + (edges.Contains((x, y + 1, 0)) ? 1 : 0) + (edges.Contains((x, y, 1)) ? 1 : 0) + (edges.Contains((x + 1, y, 1)) ? 1 : 0);
                    if (sides < 2) continue;                    // inside the town: streets on at least two sides
                    Vec2 pc = centre + new Vec2(x * cell, y * cell);
                    if (Vec2.Dist(pc, t.home) < 40f) continue;
                    parks.Add(pc);
                    Plate(lawn, pc, cell * 0.5f - rw * 0.5f - pw + 0.05f, 0.12f);
                    GetComponent<WorldView>()?.ClearGroundCover(pc, cell * 0.5f - rw * 0.5f - pw);
                }
                if (era >= Era.EnginesAndWires)
                {
                    var wvp = GetComponent<WorldView>();
                    int pk = 0;
                    foreach (var pc in parks) for (int k = 0; k < 3; k++) { var tq = pc + new Vec2(Mathf.Cos(k * 2.1f + pk) * 4.5f, Mathf.Sin(k * 2.1f + pk) * 4.5f); wvp?.AddStreetTree(tq, pk++ * 5 + k); leafSpots.Add(tq); }
                    // people in the parks: a fountain, benches with people sitting, others strolling round
                    var pcv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                    for (int pi = 0; pi < parks.Count && pi < 6; pi++)
                    {
                        var pc = parks[pi]; var pg = new GameObject("Park life"); pg.transform.SetParent(root.transform, false);
                        var gp = Ground(pc); pg.transform.position = gp;
                        var stone = Plain("FountainStone", new Color(0.7f, 0.68f, 0.63f), 0.15f);
                        Part(pg.transform, PrimitiveType.Cylinder, stone, new Vector3(0, 0.3f, 0), new Vector3(3.4f, 0.3f, 3.4f));
                        Part(pg.transform, PrimitiveType.Cylinder, Plain("FountainWater", new Color(0.25f, 0.38f, 0.45f), 0.95f), new Vector3(0, 0.55f, 0), new Vector3(3.0f, 0.02f, 3.0f));
                        Part(pg.transform, PrimitiveType.Cylinder, stone, new Vector3(0, 0.9f, 0), new Vector3(0.35f, 0.6f, 0.35f));
                        var jet = VillageView.Puff(pg.transform, new Vector3(0, 1.5f, 0), 0.18f, new Color(0.9f, 0.95f, 1f, 0.7f), 60f);
                        var jm = jet.main; jm.startLifetime = 1.1f; jm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 4f); jm.gravityModifier = 1f; jm.maxParticles = 200;
                        var js = jet.shape; js.angle = 12f;
                        if (pcv == null) continue;
                        // every other park from the steam towns on is the market square: stalls round the fountain
                        if (era >= Era.Industry && pi % 2 == 1) { BuildMarket(pg.transform, era, pi, pcv, rnd); continue; }
                        for (int b = 0; b < 2; b++)
                        {
                            float a = b * Mathf.PI + pi;
                            var bp = new Vector3(Mathf.Cos(a) * 4.6f, 0, Mathf.Sin(a) * 4.6f);
                            var face = Quaternion.LookRotation(-bp.normalized);
                            var bench = new GameObject("Bench").transform; bench.SetParent(pg.transform, false); bench.localPosition = bp; bench.localRotation = face;
                            Part(bench, PrimitiveType.Cube, Plain("BenchWood", new Color(0.42f, 0.28f, 0.16f), 0.2f), new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.06f, 0.45f));
                            Part(bench, PrimitiveType.Cube, Plain("BenchWood", new Color(0.42f, 0.28f, 0.16f), 0.2f), new Vector3(0, 0.75f, -0.22f), new Vector3(1.6f, 0.4f, 0.05f));
                            foreach (float lx in new[] { -0.7f, 0.7f }) Part(bench, PrimitiveType.Cube, darkMetal, new Vector3(lx, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.4f));
                            var sitter = pcv.MakeExtra(pi * 31 + b, (int)era, bench);
                            if (sitter != null) { sitter.transform.localPosition = new Vector3(b == 0 ? -0.35f : 0.3f, 0f, 0.02f); sitter.transform.localRotation = Quaternion.identity; pcv.PlayExtra(sitter, b == 0 ? "Sitting_Idle_Loop" : "Sitting_Talking_Loop", (float)rnd.NextDouble()); }
                        }
                        for (int w = 0; w < 2; w++)
                        {
                            var walker = pcv.MakeExtra(pi * 37 + w + 9, (int)era, pg.transform);
                            if (walker == null) continue;
                            var st = walker.AddComponent<Stroller>(); st.centre = gp; st.radius = 6.2f + w * 0.6f; st.speed = w == 0 ? 1.1f : -1.0f; st.phase = w * 2.5f + pi;
                            pcv.PlayExtra(walker, "Walk_Loop", (float)rnd.NextDouble());
                        }
                        // the playground: a swing frame with children swinging, a slide, and two kicking a ball about
                        if (era >= Era.Industry && pi % 2 == 0)
                        {
                            var play = new GameObject("Playground").transform; play.SetParent(pg.transform, false); play.localPosition = new Vector3(-7.5f, 0f, 3.5f);
                            var steel = Plain("PlaySteel", era >= Era.Modern ? new Color(0.85f, 0.25f, 0.15f) : new Color(0.2f, 0.25f, 0.22f), 0.4f, 0.4f);
                            foreach (float x in new[] { -1.6f, 1.6f }) { Part(play, PrimitiveType.Cylinder, steel, new Vector3(x, 1.1f, -0.5f), new Vector3(0.08f, 1.15f, 0.08f), new Vector3(-22, 0, 0)); Part(play, PrimitiveType.Cylinder, steel, new Vector3(x, 1.1f, 0.5f), new Vector3(0.08f, 1.15f, 0.08f), new Vector3(22, 0, 0)); }
                            Part(play, PrimitiveType.Cylinder, steel, new Vector3(0, 2.15f, 0), new Vector3(0.08f, 1.7f, 0.08f), new Vector3(0, 0, 90));
                            for (int sw = 0; sw < 2; sw++)
                            {
                                var piv = new GameObject("Swing").transform; piv.SetParent(play, false); piv.localPosition = new Vector3(sw == 0 ? -0.7f : 0.7f, 2.15f, 0);
                                Part(piv, PrimitiveType.Cube, darkMetal, new Vector3(-0.22f, -0.8f, 0), new Vector3(0.02f, 1.6f, 0.02f));
                                Part(piv, PrimitiveType.Cube, darkMetal, new Vector3(0.22f, -0.8f, 0), new Vector3(0.02f, 1.6f, 0.02f));
                                Part(piv, PrimitiveType.Cube, Plain("SwingSeat", new Color(0.15f, 0.15f, 0.15f), 0.3f), new Vector3(0, -1.6f, 0), new Vector3(0.5f, 0.05f, 0.22f));
                                var kid = pcv.MakeChildExtra(pi * 41 + sw, (int)era, piv);
                                if (kid != null) { kid.transform.localPosition = new Vector3(0, -1.95f, 0.05f); kid.transform.localRotation = Quaternion.identity; pcv.PlayExtra(kid, "Sitting_Idle_Loop", 0f); }
                                var pen = piv.gameObject.AddComponent<Pendulum>(); pen.amplitude = 28f + sw * 6f; pen.period = 2.6f + sw * 0.2f; pen.phase = sw * 1.3f + pi;
                            }
                            // a slide
                            var slide = new GameObject("Slide").transform; slide.SetParent(play, false); slide.localPosition = new Vector3(4f, 0, 0);
                            Part(slide, PrimitiveType.Cube, steel, new Vector3(0, 0.9f, -1f), new Vector3(0.6f, 0.05f, 0.6f));
                            foreach (float x in new[] { -0.28f, 0.28f }) Part(slide, PrimitiveType.Cylinder, steel, new Vector3(x, 0.45f, -1f), new Vector3(0.05f, 0.45f, 0.05f));
                            Part(slide, PrimitiveType.Cube, Plain("SlideChute", new Color(0.85f, 0.82f, 0.2f), 0.5f), new Vector3(0, 0.48f, 0.25f), new Vector3(0.5f, 0.04f, 2.6f), new Vector3(20f, 0, 0));
                            Part(slide, PrimitiveType.Cube, steel, new Vector3(0, 0.45f, -1.6f), new Vector3(0.45f, 0.05f, 0.9f), new Vector3(-55f, 0, 0));
                            // two children with a ball
                            var ballGame = new GameObject("Ball game").transform; ballGame.SetParent(pg.transform, false); ballGame.localPosition = new Vector3(5.5f, 0f, -5f);
                            var k1 = pcv.MakeChildExtra(pi * 43 + 7, (int)era, ballGame); var k2 = pcv.MakeChildExtra(pi * 43 + 8, (int)era, ballGame);
                            if (k1 != null && k2 != null)
                            {
                                k1.transform.localPosition = new Vector3(-2.2f, 0, 0); k1.transform.localRotation = Quaternion.Euler(0, 90, 0);
                                k2.transform.localPosition = new Vector3(2.2f, 0, 0); k2.transform.localRotation = Quaternion.Euler(0, -90, 0);
                                pcv.PlayExtra(k1, "Idle_Loop", 0f); pcv.PlayExtra(k2, "Idle_Loop", 0.5f);
                                var ball = Part(ballGame, PrimitiveType.Sphere, Plain("Ball", new Color(0.9f, 0.9f, 0.9f), 0.4f), new Vector3(0, 0.12f, 0), Vector3.one * 0.22f);
                                var bg = ball.AddComponent<BallToss>(); bg.a = new Vector3(-1.9f, 0.12f, 0); bg.b = new Vector3(1.9f, 0.12f, 0);
                            }
                            if (PlaygroundAt == Vector3.zero) PlaygroundAt = play.position;
                        }
                        if (ParkAt == Vector3.zero) ParkAt = gp;
                    }
                }
                Holder(root.transform, "Pavements", pave.Make("Pavements"), StructureVisuals.Mat("clay_plaster", 1.6f, era >= Era.Modern ? new Color(0.78f, 0.77f, 0.74f) : new Color(0.66f, 0.63f, 0.58f), 0.05f), false);
                Holder(root.transform, "Lawns", lawn.Make("Lawns"), era >= Era.EnginesAndWires
                    ? StructureVisuals.Mat("grass", 4f, new Color(0.6f, 0.72f, 0.52f), 0.03f, "Ground")
                    : StructureVisuals.Mat("gravel", 2.5f, new Color(0.78f, 0.74f, 0.66f), 0.04f, "Ground"), false);
                if (era >= Era.Industry)
                {
                    var fw = new GameObject("Fireworks"); fw.transform.SetParent(root.transform, false);
                    fw.transform.position = Ground(centre);
                    fireworks.Add(fw.AddComponent<Fireworks>());
                    BuildBeach(root.transform, t, era, centre);
                }
                if (era >= Era.EnginesAndWires)
                {
                    // strings of coloured bulbs across the central streets, sagging between the lamp posts
                    var bulbs = new[] { new Builder(), new Builder(), new Builder(), new Builder() };
                    int nb = 0;
                    foreach (var (sa, sb) in segs)
                    {
                        if (Vec2.Dist((sa + sb) * 0.5f, centre) > maxR * 0.55f || nb > 5000) continue;
                        Vec2 d = (sb - sa) * (1f / Mathf.Max(0.1f, Vec2.Dist(sa, sb))), n = new Vec2(-d.y, d.x);
                        // across the street from kerb to kerb, every 14 m
                        for (float f = 0f; f < 1f; f += 0.5f)
                        {
                            Vec2 mid = sa + (sb - sa) * f;
                            Vec2 l = mid - n * (rw * 0.5f + pw * 0.5f), r = mid + n * (rw * 0.5f + pw * 0.5f);
                            int count = Mathf.CeilToInt(Vec2.Dist(l, r) / 0.9f);
                            for (int kb = 0; kb <= count; kb++)
                            {
                                float u = kb / (float)count;
                                Vec2 q = l + (r - l) * u;
                                float y = 6.2f - Mathf.Sin(u * Mathf.PI) * 1.1f;
                                var p = Ground(q, y);
                                bulbs[(kb + (int)(f * 2)) % 4].Box(p, 0.2f, 0.2f, 0.2f, 0f, 3f, null);
                                nb++;
                            }
                        }
                    }
                    if (nb > 0)
                    {
                        var fl = new GameObject("Festive lights"); fl.transform.SetParent(root.transform, false);
                        var cols = new[] { new Color(1f, 0.78f, 0.45f), new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.35f), new Color(1f, 0.85f, 0.2f) };
                        for (int kc = 0; kc < 4; kc++) Holder(fl.transform, "Bulbs", bulbs[kc].Make("Bulbs"), Glow(cols[kc] * 1.6f), false);
                        fl.SetActive(false);
                        festiveLights.Add(fl);
                    }
                    var wv = GetComponent<WorldView>();
                    int k = 0;
                    foreach (var (sa, sb) in segs)
                    {
                        Vec2 d = (sb - sa) * (1f / Mathf.Max(0.1f, Vec2.Dist(sa, sb))), n = new Vec2(-d.y, d.x);
                        for (float f = 0.25f; f < 1f; f += 0.5f)
                        {
                            k++;
                            if ((k * 7 + t.id) % 3 == 0) continue;
                            float sideSign = (k & 1) == 0 ? 1f : -1f;
                            Vec2 q = sa + (sb - sa) * f + n * (sideSign * (rw * 0.5f + pw * 0.7f));
                            wv?.AddStreetTree(q, k);
                            leafSpots.Add(q);
                        }
                    }
                    // autumn: fallen leaves drifted round the foot of every street and park tree
                    if (leafSpots.Count > 0)
                    {
                        var lb = new MeshBuilder(t.id * 31 + 7);
                        var lr = new System.Random(t.id * 17 + 3);
                        Color[] lc = { new Color(0.78f, 0.45f, 0.12f), new Color(0.6f, 0.25f, 0.08f), new Color(0.85f, 0.68f, 0.2f), new Color(0.45f, 0.28f, 0.12f), new Color(0.7f, 0.18f, 0.08f) };
                        foreach (var sp in leafSpots)
                            for (int li = 0; li < 170; li++)
                            {
                                float a = (float)lr.NextDouble() * Mathf.PI * 2f, rr = Mathf.Sqrt((float)lr.NextDouble()) * 3.8f;
                                var q = sp + new Vec2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
                                var lp = Ground(q, 0.19f);
                                // a leaf: a pointed oval lying any way round, a little curled up at the tip
                                float yaw = (float)lr.NextDouble() * Mathf.PI * 2f, len = 0.06f + (float)lr.NextDouble() * 0.06f, wid = len * 0.55f;
                                Vector3 ax = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)), sx = new Vector3(-ax.z, 0f, ax.x);
                                Vector3 lift = Vector3.up * (float)lr.NextDouble() * 0.008f;
                                var col = lc[lr.Next(lc.Length)] * (0.85f + (float)lr.NextDouble() * 0.3f); col.a = 1f;
                                lb.Quad(lp + lift - ax * len, lp + lift - sx * wid, lp + lift + ax * len + Vector3.up * 0.012f, lp + lift + sx * wid, col, lp - Vector3.up * 2f);
                            }
                        var leaves = new GameObject("Fallen leaves"); leaves.transform.SetParent(root.transform, false);
                        leaves.AddComponent<MeshFilter>().sharedMesh = lb.Build("FallenLeaves");
                        var lmr = leaves.AddComponent<MeshRenderer>(); lmr.sharedMaterial = WorldView.LitVertexMaterial; lmr.shadowCastingMode = ShadowCastingMode.Off;
                        leaves.AddComponent<SeasonalShow>().kind = SeasonalShow.Kind.Autumn;
                        if (LeavesAt == Vector3.zero) LeavesAt = Ground(leafSpots[leafSpots.Count / 2]);
                    }
                    leafSpots.Clear();
                }
            }
            // long straight streets for traffic
            for (int k = -12; k <= 12; k++)
            {
                foreach (int dir in new[] { 0, 1 })
                {
                    var pts = new List<Vector3>();
                    for (int s = -14; s <= 14; s++)
                    {
                        bool has = dir == 0 ? edges.Contains((s, k, 0)) : edges.Contains((k, s, 1));
                        if (!has) { if (pts.Count >= 6) lines.Add(pts); pts = new List<Vector3>(); continue; }
                        Vec2 a = centre + (dir == 0 ? new Vec2((s - 0.5f) * cell, (k - 0.5f) * cell) : new Vec2((k - 0.5f) * cell, (s - 0.5f) * cell));
                        Vec2 step = dir == 0 ? new Vec2(cell, 0) : new Vec2(0, cell);
                        for (float f = 0; f < 1f; f += 0.2f) pts.Add(Ground(a + step * f, 0.12f));
                    }
                    if (pts.Count >= 6) lines.Add(pts);
                }
            }
            // street lamps: emissive heads, no real lights (hundreds of them)
            if (lampSpots.Count > 0)
            {
                var lamps = new Builder(); var heads = new Builder();
                foreach (var p in lampSpots.Take(300))
                {
                    lamps.Box(p - Vector3.up * 0.5f, 0.18f, 0.18f, 6.5f, 0f, 3f, lamps);
                    heads.Box(p + Vector3.up * 5.8f, 0.5f, 0.5f, 0.35f, 0f, 3f, heads);
                }
                Holder(root.transform, "Lamp posts", lamps.Make("LampPosts"), darkMetal);
                Holder(root.transform, "Lamp heads", heads.Make("LampHeads"), glowMat, false);
                // the pool of light each lamp throws on the pavement and the road
                var pools = new Builder();
                foreach (var p in lampSpots.Take(300))
                {
                    float r = 5.5f; var c0 = p + Vector3.up * 0.16f;
                    pools.Quad(c0 + new Vector3(-r, 0, -r), c0 + new Vector3(-r, 0, r), c0 + new Vector3(r, 0, r), c0 + new Vector3(r, 0, -r), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                    LampPools++;
                }
                var pg = Holder(root.transform, "Lamp pools", pools.Make("LampPools"), PoolMat, false);
                if (pg != null) { var pr = pg.GetComponent<MeshRenderer>(); if (pr != null) pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }

            // smoke stacks and power plants
            Vec2 edge = centre + new Vec2(1, 0) * (maxR + 60f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Vec2 q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (maxR + 60f);
                if (Buildable(q, 20f, t.home)) { edge = q; break; }
            }
            Railway.Avoid.Remove(t.id);
            if (t.dirtyPower > 0.05f)
            {
                Railway.Avoid[t.id] = new List<(Vec2, float)> { (edge, 34f) };
                var plant = new GameObject("Power station"); plant.transform.SetParent(root.transform, false); plant.transform.position = Ground(edge, -1f);
                Part(plant.transform, PrimitiveType.Cube, StructureVisuals.Mat("red_brick", 2.2f, Color.white), new Vector3(0, 9f, 0), new Vector3(40f, 20f, 24f));
                int stacks = 1 + Mathf.RoundToInt(t.dirtyPower * 3f);
                float stackH = era >= Era.Modern ? 110f : 55f;
                for (int s = 0; s < stacks; s++)
                {
                    Part(plant.transform, PrimitiveType.Cylinder, StructureVisuals.Mat("red_brick", 2.2f, new Color(0.8f, 0.75f, 0.7f)), new Vector3(-15f + s * 10f, stackH * 0.5f, 16f), new Vector3(4.5f, stackH * 0.5f, 4.5f));
                    var ps = VillageView.Puff(plant.transform, new Vector3(-15f + s * 10f, stackH + 1f, 16f), 9f, new Color(0.2f, 0.19f, 0.18f, 0.55f), 3f + 10f * t.smoke);
                    var m = ps.main; m.startLifetime = 40f; m.maxParticles = 600; m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                    vel.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * 4f); vel.y = new ParticleSystem.MinMaxCurve(0.5f); vel.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * 4f);
                }
            }
            if (sim.TribeHas(t.id, Idea.NuclearFission))
            {
                Vec2 q = edge + new Vec2(0, 120f);
                if (!Buildable(q, 30f, t.home)) q = edge + new Vec2(0, -120f);
                var np = new GameObject("Nuclear plant"); np.transform.SetParent(root.transform, false); np.transform.position = Ground(q, -2f);
                for (int s = -1; s <= 1; s += 2)
                {
                    // the hyperbolic cooling tower, approximated by stacked tapering rings
                    for (int k = 0; k < 8; k++)
                    {
                        float y = k * 12f, f = k / 7f;
                        float r = Mathf.Lerp(28f, 17f, Mathf.Sin(f * Mathf.PI * 0.62f)) * (f > 0.75f ? 1f + (f - 0.75f) * 0.3f : 1f);
                        Part(np.transform, PrimitiveType.Cylinder, StructureVisuals.Mat("clay_plaster", 6f, new Color(0.82f, 0.8f, 0.76f)), new Vector3(s * 40f, y + 6f, 0), new Vector3(r * 2f, 6f, r * 2f));
                    }
                    var st = VillageView.Puff(np.transform, new Vector3(s * 40f, 98f, 0), 22f, new Color(0.95f, 0.95f, 0.95f, 0.5f), 4f);
                    var m = st.main; m.startLifetime = 25f; m.maxParticles = 300;
                }
                Part(np.transform, PrimitiveType.Sphere, whiteMat, new Vector3(0, 10f, 45f), new Vector3(30f, 40f, 30f));
            }
            if (sim.TribeHas(t.id, Idea.FusionPower))
            {
                Vec2 q = edge + new Vec2(-110f, 0);
                var fp = new GameObject("Fusion plant"); fp.transform.SetParent(root.transform, false); fp.transform.position = Ground(q, -2f);
                Part(fp.transform, PrimitiveType.Sphere, whiteMat, new Vector3(0, 0, 0), new Vector3(60f, 44f, 60f));
                var ring = Part(fp.transform, PrimitiveType.Cylinder, Glow(new Color(0.5f, 0.8f, 1.6f)), new Vector3(0, 12f, 0), new Vector3(58f, 0.6f, 58f));
                ring.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (sim.TribeHas(t.id, Idea.SolarPower))
            {
                // a field of panels tilted to the sun (south is -z here: the sun's path)
                var sb = new Builder();
                Vec2 q = edge + new Vec2(0, -140f);
                for (int i = 0; i < 14; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        Vec2 p = q + new Vec2(i * 7f - 45f, j * 6f - 20f);
                        if (!world.IsWalkable(p) || world.IsWaterAt(p)) continue;
                        Vector3 g = Ground(p, 1.2f);
                        var rot = Quaternion.Euler(-30f, 0, 0);
                        Vector3 A = g + rot * new Vector3(-3f, 0, -1.2f), B = g + rot * new Vector3(3f, 0, -1.2f), C = g + rot * new Vector3(3f, 0, 1.2f), D = g + rot * new Vector3(-3f, 0, 1.2f);
                        sb.Quad(A, B, C, D, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                if (sb.v.Count > 0) Holder(root.transform, "Solar farm", sb.Make("Solar"), panelMat);
            }

            // the glow of a lit town at night: light thrown up from the streets onto walls, roofs and low cloud
            {
                var glow = new GameObject("Town glow").AddComponent<Light>();
                glow.transform.SetParent(root.transform, false);
                glow.transform.position = Ground(centre, 60f);
                glow.type = LightType.Point; glow.shadows = LightShadows.None;
                glow.color = era >= Era.Information ? new Color(1f, 0.92f, 0.82f) : new Color(1f, 0.75f, 0.45f);
                glow.range = maxR * 1.6f + 80f; glow.intensity = 0f;
                townGlows.Add((glow, Mathf.Clamp(0.35f + Mathf.Log10(Mathf.Max(10f, t.townsfolk)) * 0.12f, 0.4f, 1.2f)));
            }
            BuildShoreThings(root.transform, t, centre, era);
            BuildTraffic(root.transform, t, era, lines, rnd, edges, centre, cell, rw);
            // flying cars over the towns of the near future on
            if (era >= Era.NearFuture)
            {
                var sky = new GameObject("Skycars"); sky.transform.SetParent(root.transform, false); sky.transform.position = Ground(centre);
                sky.AddComponent<Skycars>().Build(era >= Era.SpaceAge ? 24 : 12, Mathf.Max(120f, maxR), t.id * 13 + 5);
            }
            // a wedding along the longest street on Saturday mornings, from the steam towns on
            if (era >= Era.Industry && lines.Count > 0)
            {
                var wcv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                List<Vector3> best = lines[0]; foreach (var ln in lines) if (ln.Count > best.Count) best = ln;
                if (wcv != null && best.Count >= 6)
                {
                    Vector3 la = best[0], lb = best[Mathf.Min(best.Count - 1, 40)];
                    Vector3 sd = Vector3.Cross(Vector3.up, (lb - la).normalized) * (rw * 0.5f + 1.1f);
                    var wg = new GameObject("Wedding"); wg.transform.SetParent(root.transform, false);
                    var wp = wg.AddComponent<WeddingParty>(); wp.a = la + sd; wp.b = lb + sd;
                    wp.Build(wcv, (int)era, t.id * 211 + 17);
                }
            }
            BuildSkyThings(root.transform, t, centre, maxR, era);
            BuildCrowd(root.transform, t, era, lines, rnd);
            Layout[t.id] = (centre, maxR, lines, rw);
            if (era >= Era.Information) { LedLamps = true; lastNight = -1f; }
            return root;
        }

        /// <summary>A square of ground following the terrain (a lawn or yard on a city lot).</summary>
        void Plate(Builder b, Vec2 c, float half, float lift)
        {
            const int N = 4;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float x0 = -half + 2f * half * i / N, x1 = -half + 2f * half * (i + 1) / N, z0 = -half + 2f * half * j / N, z1 = -half + 2f * half * (j + 1) / N;
                    Vector3 A = Ground(c + new Vec2(x0, z0), lift), B = Ground(c + new Vec2(x1, z0), lift), C = Ground(c + new Vec2(x1, z1), lift), D = Ground(c + new Vec2(x0, z1), lift);
                    b.Quad(A, B, C, D, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);      // facing up (the other order faced down)
                }
        }

        void RoadStrip(Builder b, Vec2 a, Vec2 c, float width, float lift = 0.07f)
        {
            float len = Vec2.Dist(a, c); if (len < 0.1f) return;
            Vec2 dir = (c - a) * (1f / len), side = new Vec2(-dir.y, dir.x) * (width * 0.5f);
            int segs = Mathf.CeilToInt(len / 4f);
            for (int i = 0; i < segs; i++)
            {
                Vec2 p0 = a + dir * (len * i / segs), p1 = a + dir * (len * (i + 1) / segs);
                Vector3 A = Ground(p0 - side, lift), B = Ground(p0 + side, lift), C = Ground(p1 + side, lift), D = Ground(p1 - side, lift);
                b.Quad(A, D, C, B, new Vector2(0, i), new Vector2(0, i + 1), new Vector2(1, i + 1), new Vector2(1, i));
            }
        }

        /// <summary>The sea side of the town: wind turbines offshore, a cargo ship, and the launch pad on the coast.</summary>
        void BuildShoreThings(Transform root, Tribe t, Vec2 centre, Era era)
        {
            Vec2 shore = centre; float best = float.MaxValue; Vec2 sea = new Vec2(1, 0);
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                for (float d = 50f; d < 1800f; d += 15f)
                {
                    Vec2 q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (world.IsWaterAt(q)) { if (d < best) { best = d; shore = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (d - 20f); sea = new Vec2(Mathf.Cos(a), Mathf.Sin(a)); } break; }
                }
            }
            if (best > 1800f) return;
            Vec2 side = new Vec2(-sea.y, sea.x);
            if (sim.TribeHas(t.id, Idea.WindPower))
            {
                // offshore turbines: 90 m towers, 60 m blades turning at ~15 rpm
                for (int i = 0; i < 8; i++)
                {
                    Vec2 q = shore + sea * (350f + (i / 4) * 220f) + side * ((i % 4) * 230f - 345f);
                    if (!world.IsWaterAt(q)) continue;
                    var tw = new GameObject("Wind turbine"); tw.transform.SetParent(root, false);
                    tw.transform.position = new Vector3(q.x, World.SeaLevel - 2f, q.y);
                    tw.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(world.windDir), 0, Mathf.Sin(world.windDir)));
                    Part(tw.transform, PrimitiveType.Cylinder, whiteMat, new Vector3(0, 47f, 0), new Vector3(4f, 47f, 4f));
                    Part(tw.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, 94f, -2f), new Vector3(4f, 4f, 10f));
                    var hub = new GameObject("Rotor"); hub.transform.SetParent(tw.transform, false); hub.transform.localPosition = new Vector3(0, 94f, 3.5f);
                    for (int k = 0; k < 3; k++)
                    {
                        var arm = new GameObject("Blade"); arm.transform.SetParent(hub.transform, false); arm.transform.localRotation = Quaternion.Euler(0, 0, k * 120f);
                        Part(arm.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, 30f, 0), new Vector3(2.2f, 60f, 0.5f));
                    }
                    var sp = hub.AddComponent<Spinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 80f + i * 3f;
                }
            }
            if (era >= Era.Modern)
            {
                // a container ship on a slow loop offshore
                var ship = new GameObject("Cargo ship"); ship.transform.SetParent(root, false);
                var hull = new GameObject("Hull"); hull.transform.SetParent(ship.transform, false);
                Part(hull.transform, PrimitiveType.Cube, Plain("ShipHull", new Color(0.12f, 0.15f, 0.22f), 0.4f), new Vector3(0, 2f, 0), new Vector3(24f, 8f, 150f));
                Part(hull.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, 12f, -60f), new Vector3(20f, 14f, 10f));
                var cols = new[] { new Color(0.7f, 0.15f, 0.1f), new Color(0.1f, 0.3f, 0.6f), new Color(0.15f, 0.5f, 0.3f), new Color(0.8f, 0.6f, 0.15f) };
                for (int k = 0; k < 10; k++) Part(hull.transform, PrimitiveType.Cube, Plain("Box", cols[k % 4], 0.3f), new Vector3(0, 8f, -40f + k * 11f), new Vector3(20f, 5f, 10f));
                Vec2 c = shore + sea * 900f;
                if (world.IsWaterAt(c)) { var loop = ship.AddComponent<Circler>(); loop.centre = new Vector3(c.x, World.SeaLevel - 1.5f, c.y); loop.radius = 500f; loop.speed = 8f; }
                else Destroy(ship);
            }
            if (sim.TribeHas(t.id, Idea.Sail) && era >= Era.Industry) Harbour.Build(root, world, shore, sea, era, t.id * 37 + 1, t.id);
            if (sim.TribeHas(t.id, Idea.Rocketry))
            {
                Vec2 pad = shore + side * 260f - sea * 10f;
                for (int k = 0; k < 10 && (!world.IsWalkable(pad) || world.IsWaterAt(pad)); k++) pad -= sea * 15f;
                var lp = new GameObject("Launch pad"); lp.transform.SetParent(root, false); lp.transform.position = Ground(pad, -0.3f);
                Part(lp.transform, PrimitiveType.Cylinder, Plain("Concrete", new Color(0.6f, 0.6f, 0.58f)), new Vector3(0, 0, 0), new Vector3(40f, 1.5f, 40f));
                // the launch tower: an open steel lattice, red-painted, a little taller than the rocket
                bool bigR = era >= Era.SpaceAge;
                Kit.Lattice(lp.transform, Plain("TowerRed", new Color(0.55f, 0.12f, 0.08f), 0.35f, 0.4f), new Vector3(14f, 0.7f, 0), 7f, bigR ? 125f : 66f, 5f, 0.55f);
                var launcher = lp.AddComponent<Launcher>();
                launcher.reusable = sim.TribeHas(t.id, Idea.ReusableRockets);
                launcher.big = era >= Era.SpaceAge;
                launcher.Build(whiteMat, darkMetal);
                launchers[t.id] = launcher;
            }
        }
        readonly Dictionary<int, Launcher> launchers = new Dictionary<int, Launcher>();

        /// <summary>Cars on the streets, a plane over the town, drones and flying cars in later ages.</summary>
        void BuildTraffic(Transform root, Tribe t, Era era, List<List<Vector3>> lines, System.Random rnd, HashSet<(int, int, int)> edges, Vec2 centre, float cell, float rw)
        {
            bool cars = sim.TribeHas(t.id, Idea.Cars);
            if (cars && edges.Count > 0)
            {
                // motor traffic on the street grid: cars of the age, buses and lorries, turning at the junctions
                var tgo = new GameObject("Traffic"); tgo.transform.SetParent(root, false);
                var net = tgo.AddComponent<TrafficNet>();
                net.Init(world, t.id, centre, cell, rw, edges, t.id * 977 + 13); net.jams = era >= Era.Modern;
                int count = Mathf.Clamp(edges.Count / 3, 8, 70);
                for (int i = 0; i < count; i++)
                {
                    var kind = VehicleMaker.KindFor(era, i);
                    var go = VehicleMaker.Make(kind, era, t.id * 1000 + i, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                    net.Add(go, wheels, lamps, vmax * (0.9f + (float)rnd.NextDouble() * 0.2f), len, wr, null, 1.4f, kind == VehicleMaker.Kind.Bus);
                }
                if (era >= Era.EnginesAndWires) net.AddBusStops(t.id * 17 + 5, (int)era);
                if (era >= Era.Modern) net.Dress(t.id * 23 + 9);
                // flying cars above the streets in the space age
                if (sim.TribeHas(t.id, Idea.Superconductors) && era >= Era.SpaceAge && lines.Count > 0)
                    for (int i = 0; i < 14; i++)
                    {
                        var go = VehicleMaker.Make(VehicleMaker.Kind.Pod, era, t.id * 2000 + i, out _, out var lamps, out _, out _, out _);
                        go.name = "Flying car"; go.transform.SetParent(root, false);
                        foreach (var w in go.GetComponentsInChildren<Transform>()) if (w.name == "Wheel") w.gameObject.SetActive(false);
                        foreach (var l in lamps) l.enabled = true;
                        var dr = go.AddComponent<Driver>();
                        dr.points = lines[i % lines.Count]; dr.lane = i % 2 == 0 ? 1.8f : -1.8f; dr.speed = 28f; dr.offset = (float)rnd.NextDouble(); dr.lift = 35f + (float)rnd.NextDouble() * 40f;
                    }
            }
            if (!cars && era >= Era.Industry && edges.Count > 0)
            {
                // before the motor car: wagons and carriages behind real horses, at a walk, on the same street grid
                var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                var tgo = new GameObject("Traffic"); tgo.transform.SetParent(root, false);
                var net = tgo.AddComponent<TrafficNet>();
                net.Init(world, t.id, centre, cell, rw, edges, t.id * 977 + 29);
                int count = Mathf.Clamp(edges.Count / 6, 4, 26);
                for (int i = 0; i < count; i++)
                {
                    var kind = i % 3 == 0 ? VehicleMaker.Kind.Carriage : VehicleMaker.Kind.Wagon;
                    var go = VehicleMaker.Make(kind, era, t.id * 1000 + i, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                    CreatureView.Steed horse = null; float stride = 1.4f;
                    if (cv != null)
                    {
                        horse = cv.MakeSteed(go.transform, t.id * 31 + i);
                        if (horse != null) { horse.Root.transform.localPosition = new Vector3(0f, 0f, len * 0.5f + 1.45f); stride = cv.SteedStride(horse, "Walk"); }
                        // the driver on the box, reins in hand
                        var drv = cv.MakeExtra(t.id * 5000 + i, (int)era, go.transform);
                        if (drv != null)
                        {
                            drv.transform.localPosition = new Vector3(0f, kind == VehicleMaker.Kind.Carriage ? 0.95f : 0.62f, len * 0.5f - (kind == VehicleMaker.Kind.Carriage ? -1.1f : 0.3f));
                            cv.PlayExtra(drv, "Sitting_Idle_Loop", (float)rnd.NextDouble());
                        }
                    }
                    net.Add(go, wheels, lamps, vmax * (0.85f + (float)rnd.NextDouble() * 0.3f), len + 2.8f, wr, horse, stride);
                }
            }
            // bicycles and trams on whichever street traffic the town has, motor or horse-drawn
            var anyNet = TrafficNet.For(t.id);
            if (anyNet != null && era >= Era.EnginesAndWires)
            {
                // cyclists keeping to the kerb side of the lane, a rider on each
                var cvb = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                int bikes = era >= Era.Modern ? Mathf.Clamp(edges.Count / 8, 3, 16) : Mathf.Clamp(edges.Count / 14, 2, 8);
                for (int i = 0; i < bikes; i++)
                {
                    var go = VehicleMaker.Make(VehicleMaker.Kind.Bicycle, era, t.id * 3000 + i, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                    if (cvb != null)
                    {
                        var rider = cvb.MakeExtra(t.id * 7000 + i, (int)era, go.transform);
                        if (rider != null) { rider.transform.localPosition = new Vector3(0f, 0.42f, -0.22f); cvb.PlayExtra(rider, "Sitting_Idle_Loop", (float)rnd.NextDouble()); }
                    }
                    anyNet.Add(go, wheels, lamps, vmax * (0.8f + (float)rnd.NextDouble() * 0.4f), len + 0.5f, wr, null, 1.4f, false, true);
                }
                // delivery robots trundling along the kerb side
                if (era >= Era.Information)
                    for (int i = 0; i < 10; i++)
                    {
                        var go = VehicleMaker.Make(VehicleMaker.Kind.Robot, era, t.id * 4000 + i, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                        anyNet.Add(go, wheels, lamps, vmax, len + 0.6f, wr, null, 1.4f, false, true);
                    }
                // an elevated maglev line over the main street in the space age
                if (era >= Era.SpaceAge) Skyway.Build(root, world, anyNet.LongestStraight(), t.id * 61 + 4, t.id);
                if (sim.TribeHas(t.id, Idea.Electricity)) Tramway.Build(root, world, anyNet.LongestStraight(), anyNet.LaneOffset, era, t.id * 41 + 2, t.id);

            }
            var tnet = TrafficNet.For(t.id);
            if (tnet != null && era >= Era.Industry)
            {
                Vec2 mid = new Vec2(tnet.Middle.x, tnet.Middle.z);
                // the railway round the edge of town, with its station and a train
                if (sim.TribeHas(t.id, Idea.SteamPower)) Railway.Build(root, world, mid, tnet.Reach + 45f, era, t.id * 131 + 7, t.id);
                // a couple of new buildings going up just beyond the streets
                int sites = era >= Era.Modern ? 2 : 1;
                for (int i = 0, made = 0; i < 30 && made < sites; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    Vec2 at = mid + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (tnet.Reach + 14f);
                    if (world.IsWaterAt(at) || !world.IsWalkable(at) || Railway.NearAny(at, 20f)) continue;
                    var bsite = BuildingSite.Build(root, world, at, era, t.id * 71 + i);
                    if (bsite != null) { bsite.Tribe = t.id; made++; }
                }
            }
            if (era >= Era.Modern && tnet != null && Stadium.Any == null)
                Stadium.Build(root, world, new Vec2(tnet.Middle.x, tnet.Middle.z), tnet.Reach + 40f, (int)era, t.id * 59 + 7);
            Airfield field = null;
            if (sim.TribeHas(t.id, Idea.Flight) && tnet != null)
                field = Airfield.Build(root, world, new Vec2(tnet.Middle.x, tnet.Middle.z), tnet.Reach + (sim.TribeHas(t.id, Idea.SteamPower) ? 70f : 20f), era, t.id * 53 + 3, t.id);
            if (sim.TribeHas(t.id, Idea.Flight) && (field == null || era >= Era.Modern))
            {
                // early aeroplanes circle low over the town; later airliners cross high and fast
                var plane = new GameObject(era >= Era.Modern ? "Airliner" : "Biplane"); plane.transform.SetParent(root, false);
                var body = new GameObject("Body"); body.transform.SetParent(plane.transform, false);
                if (era >= Era.Modern)
                {
                    Part(body.transform, PrimitiveType.Capsule, whiteMat, Vector3.zero, new Vector3(4f, 20f, 4f), new Vector3(90, 0, 0));
                    Part(body.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, -0.5f, 2f), new Vector3(36f, 0.5f, 5f), new Vector3(0, 0, 0));
                    Part(body.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, 3f, -17f), new Vector3(0.5f, 7f, 4f));
                    Part(body.transform, PrimitiveType.Cube, whiteMat, new Vector3(0, 0.5f, -17f), new Vector3(12f, 0.4f, 3f));
                    var fly = plane.AddComponent<Flyover>(); fly.centre = Ground(centres[t.id]) + Vector3.up * 900f; fly.speed = 220f; fly.contrail = era >= Era.Modern; plane.AddComponent<Strobes>();
                }
                else
                {
                    Part(body.transform, PrimitiveType.Capsule, Plain("Canvas", new Color(0.8f, 0.75f, 0.6f), 0.2f), Vector3.zero, new Vector3(0.9f, 3.3f, 0.9f), new Vector3(90, 0, 0));
                    Part(body.transform, PrimitiveType.Cube, Plain("Canvas", new Color(0.8f, 0.75f, 0.6f), 0.2f), new Vector3(0, 0.4f, 0.8f), new Vector3(9f, 0.1f, 1.4f));
                    Part(body.transform, PrimitiveType.Cube, Plain("Canvas", new Color(0.8f, 0.75f, 0.6f), 0.2f), new Vector3(0, 1.6f, 0.8f), new Vector3(9f, 0.1f, 1.4f));
                    plane.AddComponent<Strobes>(); var c = plane.AddComponent<Circler>(); c.centre = Ground(centres[t.id]) + Vector3.up * 180f; c.radius = 420f; c.speed = 38f;
                }
            }
            if (sim.TribeHas(t.id, Idea.Robotics))
            {
                // delivery drones criss-crossing above the streets
                for (int i = 0; i < 14; i++)
                {
                    var d = new GameObject("Drone"); d.transform.SetParent(root, false);
                    Part(d.transform, PrimitiveType.Cube, darkMetal, Vector3.zero, new Vector3(0.8f, 0.2f, 0.8f));
                    for (int k = 0; k < 4; k++) Part(d.transform, PrimitiveType.Cylinder, darkMetal, new Vector3((k % 2 - 0.5f) * 1f, 0.12f, (k / 2 - 0.5f) * 1f), new Vector3(0.6f, 0.02f, 0.6f));
                    var w = d.AddComponent<Wanderer>(); w.centre = Ground(centres[t.id]); w.radius = 250f; w.height = 45f + i * 3f; w.speed = 14f; w.seed = i * 17 + t.id;
                }
            }
        }

        readonly List<GameObject> crowds = new List<GameObject>();
        public static int Masked; public static Transform FirstMasked;
        public static GameObject AddMask(GameObject go, bool child, int i)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            var onFace = cv != null ? cv.MaskOn(go, MaskMaterial(i)) : null;
            if (onFace != null) { go.AddComponent<MaskHolder>().mask = onFace; return onFace; }
            var mask = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(mask.GetComponent<Collider>());
            mask.name = "Mask"; mask.transform.SetParent(go.transform, false);
            mask.transform.localPosition = new Vector3(0f, child ? 1.08f : 1.55f, child ? 0.075f : 0.1f);
            mask.transform.localScale = child ? new Vector3(0.1f, 0.06f, 0.03f) : new Vector3(0.13f, 0.08f, 0.035f);
            mask.GetComponent<Renderer>().sharedMaterial = MaskMaterial(i);
            go.AddComponent<MaskHolder>().mask = mask;
            return mask;
        }
        static Material[] maskMats;
        static Material MaskMaterial(int i)
        {
            if (maskMats == null) maskMats = new[] { ArtLibrary.ColorMat(new Color(0.92f, 0.94f, 0.95f), 0.05f), ArtLibrary.ColorMat(new Color(0.55f, 0.75f, 0.9f), 0.05f), ArtLibrary.ColorMat(new Color(0.15f, 0.15f, 0.17f), 0.05f) };
            return maskMats[i % 3];
        }
        /// <summary>Townspeople on the pavements: real bodies in the clothes of the age, walking at 1.35 m/s.</summary>
        void BuildCrowd(Transform root, Tribe t, Era era, List<List<Vector3>> lines, System.Random rnd)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv == null || lines.Count == 0) return;
            var crowd = new GameObject("Crowd"); crowd.transform.SetParent(root, false);
            int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(t.townsfolk) / 10f), 6, 36);
            for (int i = 0; i < n; i++)
            {
                // one in five on the pavements is a child, on the way to school or home again
                var go = era >= Era.Industry && i % 5 == 2 ? cv.MakeChildExtra(t.id * 1000 + i, (int)era, crowd.transform) : cv.MakeExtra(t.id * 1000 + i, (int)era, crowd.transform);
                if (go == null) break;
                var dr = go.AddComponent<Driver>(); dr.walker = true;
                dr.points = lines[rnd.Next(lines.Count)]; dr.lane = (era >= Era.Modern ? 5.4f : 4.2f) * (rnd.Next(2) == 0 ? 1f : -1f);
                dr.speed = 1.2f + (float)rnd.NextDouble() * 0.3f; dr.offset = (float)rnd.NextDouble();
                // a face mask, worn only while a sickness goes round the towns
                if (era >= Era.Industry) AddMask(go, era >= Era.Industry && i % 5 == 2, i).SetActive(false);
            }
            crowds.Add(crowd);
        }

        /// <summary>The space elevator's thread, and the beam of light at the very end.</summary>
        void BuildSkyThings(Transform root, Tribe t, Vec2 centre, float maxR, Era era)
        {
            if (sim.TribeHas(t.id, Idea.SpaceElevator))
            {
                Vec2 q = centre + new Vec2(0, -(maxR + 80f));
                var se = new GameObject("Space elevator"); se.transform.SetParent(root, false); se.transform.position = Ground(q, -1f);
                Part(se.transform, PrimitiveType.Cylinder, whiteMat, new Vector3(0, 15f, 0), new Vector3(60f, 15f, 60f));
                var tether = Part(se.transform, PrimitiveType.Cylinder, Plain("Tether", new Color(0.7f, 0.72f, 0.75f), 0.8f, 0.6f), new Vector3(0, 6000f, 0), new Vector3(1.2f, 6000f, 1.2f));
                tether.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var climber = new GameObject("Climber"); climber.transform.SetParent(se.transform, false);
                Part(climber.transform, PrimitiveType.Cylinder, whiteMat, Vector3.zero, new Vector3(9f, 4f, 9f));
                climber.AddComponent<Climber>().speed = 55f;
            }
            if (era >= Era.FarBeyond)
            {
                // garden islands floating over the town, with a glow on their undersides
                var rock = Plain("IslandRock", new Color(0.4f, 0.37f, 0.33f), 0.1f);
                var turf = Plain("IslandTurf", new Color(0.3f, 0.45f, 0.18f), 0.05f);
                var under = Glow(new Color(0.5f, 0.8f, 1f) * 2f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.3f + t.id;
                    Vec2 q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (maxR * (0.3f + 0.15f * k));
                    var isl = new GameObject("Sky island"); isl.transform.SetParent(root, false);
                    float size = 22f + k * 7f;
                    var sky = isl.AddComponent<SkyIsland>(); sky.home = Ground(q, 420f + k * 60f);      // above the tallest towers of the age sky.seed = k * 1.9f;
                    isl.transform.position = sky.home;
                    // a rough rock root tapering to a point underneath, as if torn out of the ground
                    Part(isl.transform, PrimitiveType.Sphere, rock, new Vector3(0, -size * 0.08f, 0), new Vector3(size, size * 0.3f, size));
                    Part(isl.transform, PrimitiveType.Sphere, rock, new Vector3(size * 0.05f, -size * 0.3f, -size * 0.04f), new Vector3(size * 0.7f, size * 0.45f, size * 0.68f));
                    Part(isl.transform, PrimitiveType.Sphere, rock, new Vector3(-size * 0.03f, -size * 0.55f, size * 0.02f), new Vector3(size * 0.38f, size * 0.5f, size * 0.36f));
                    Part(isl.transform, PrimitiveType.Cylinder, turf, new Vector3(0, 0.1f, 0), new Vector3(size * 0.98f, 0.3f, size * 0.98f));
                    Part(isl.transform, PrimitiveType.Cylinder, under, new Vector3(0, -size * 0.8f, 0), new Vector3(size * 0.16f, 0.2f, size * 0.16f)).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    for (int tr = 0; tr < 4; tr++)
                    {
                        float ta = tr * 1.6f;
                        var tp = new Vector3(Mathf.Cos(ta) * size * 0.28f, 0.2f, Mathf.Sin(ta) * size * 0.28f);
                        Part(isl.transform, PrimitiveType.Cylinder, Plain("IslandBark", new Color(0.3f, 0.22f, 0.15f), 0.1f), tp + Vector3.up * 2f, new Vector3(0.5f, 2f, 0.5f));
                        Part(isl.transform, PrimitiveType.Sphere, Plain("IslandLeaves", new Color(0.2f, 0.42f, 0.16f), 0.05f), tp + Vector3.up * 5.5f, new Vector3(5f, 4.5f, 5f));
                    }
                    Part(isl.transform, PrimitiveType.Sphere, Plain("Pavilion", new Color(0.95f, 0.95f, 0.97f), 0.6f), new Vector3(0, 0.3f, 0), new Vector3(7f, 5f, 7f));
                    if (k == 0) SkyIslandAt = isl.transform;
                }
            }
            if (sim.TribeHas(t.id, Idea.Transcendence))
            {
                var beam = new GameObject("Transcendence"); beam.transform.SetParent(root, false); beam.transform.position = Ground(centre);
                var col = Part(beam.transform, PrimitiveType.Cylinder, Glow(new Color(1.6f, 1.5f, 1.3f) * 2f), new Vector3(0, 5000f, 0), new Vector3(14f, 5000f, 14f));
                col.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var ps = VillageView.Puff(beam.transform, new Vector3(0, 5f, 0), 6f, new Color(1f, 0.97f, 0.85f, 0.6f), 30f);
                var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(30f, 60f); m.startLifetime = 30f; m.maxParticles = 1500;
                var sh = ps.shape; sh.radius = maxR * 0.6f; sh.angle = 2f;
                var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(beam.transform, false); l.transform.localPosition = Vector3.up * 40f;
                l.type = LightType.Point; l.range = 600f; l.intensity = 1.2f; l.color = new Color(1f, 0.95f, 0.85f);
            }
        }

        // ------------------------------------------------------------------ the sky and the air

        /// <summary>Satellites, a space station, the orbital ring and the Dyson swarm show in the sky shader.</summary>
        void UpdateSkyGlobals()
        {
            bool Any(Idea i) { foreach (var t in sim.tribes) if (!t.extinct && sim.TribeHas(t.id, i)) return true; return false; }
            if (Time.unscaledTime < nextSky) return;
            nextSky = Time.unscaledTime + 3f;
            Shader.SetGlobalFloat("_EvoSats", Any(Idea.Satellites) ? (Any(Idea.MobilePhones) ? 40f : 12f) : 0f);
            Shader.SetGlobalFloat("_EvoStation", Any(Idea.SpaceStations) ? 1f : 0f);
            Shader.SetGlobalFloat("_EvoRing", Any(Idea.OrbitalRing) ? 1f : 0f);
            Shader.SetGlobalFloat("_EvoDyson", Any(Idea.DysonSwarm) ? 1f : 0f);
        }
        float nextSky;

        /// <summary>Coal smoke hangs over a town that burns a lot of it; the nearer the camera, the thicker.</summary>
        void UpdateSmog()
        {
            var cam = Camera.main; if (cam == null) return;
            float s = 0f;
            foreach (var t in sim.tribes)
            {
                if (t.extinct || t.smoke <= 0.01f || !centres.TryGetValue(t.id, out var c)) continue;
                float d = Vector2.Distance(new Vector2(cam.transform.position.x, cam.transform.position.z), new Vector2(c.x, c.y));
                s = Mathf.Max(s, t.smoke * Mathf.Clamp01(1.3f - d / 2500f));
            }
            Smog = Mathf.Lerp(Smog, s, 0.05f);
        }

        /// <summary>A first the world should see: launch the rocket, now.</summary>
        void BigMoment(Idea i, Tribe t)
        {
            ForceUpdate();
            if ((i == Idea.Rocketry || i == Idea.ReusableRockets || i == Idea.SpaceStations || i == Idea.MoonBase || i == Idea.Starships || i == Idea.Interstellar) && launchers.TryGetValue(t.id, out var l) && l != null) l.LaunchSoon();
        }

        public void LaunchNow(int tribe) { if (launchers.TryGetValue(tribe, out var l) && l != null) l.LaunchSoon(0.1f); }
        /// <summary>The town's launch pad and its rocket, if it has one.</summary>
        public bool Launchpad(int tribe, out Vector3 pad, out Transform rocket)
        {
            pad = default; rocket = null;
            if (!launchers.TryGetValue(tribe, out var l) || l == null) return false;
            pad = l.transform.position; rocket = l.Rocket; return true;
        }
    }

    /// <summary>Drives back and forth along a street at a steady speed, keeping to its lane.</summary>
    public class Driver : MonoBehaviour
    {
        public List<Vector3> points; public float speed = 12f, lane = 1.8f, offset, lift;
        /// <summary>A person on the pavement: keeps to the right-hand half going their way, and slows behind someone
        /// slower instead of walking through them.</summary>
        public bool walker;
        float dist, total; int dirSign = 1;
        // walkers grouped by the street they walk (each only looks at the others on its own street: in a big city
        // every walker used to check every other walker every frame)
        static readonly Dictionary<List<Vector3>, List<Driver>> walkersOn = new Dictionary<List<Vector3>, List<Driver>>();
        List<Driver> walkers => walkersOn.TryGetValue(points, out var l) ? l : emptyWalkers;
        static readonly List<Driver> emptyWalkers = new List<Driver>();
        public static int Passing;      // for the visual test: walkers held up behind someone
        void Start()
        {
            for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            dist = offset * total;
            if (walker && points != null) { if (!walkersOn.TryGetValue(points, out var l)) walkersOn[points] = l = new List<Driver>(); l.Add(this); }
        }
        void OnDestroy() { if (points != null && walkersOn.TryGetValue(points, out var l)) { l.Remove(this); if (l.Count == 0) walkersOn.Remove(points); } }
        void Update()
        {
            if (points == null || points.Count < 2 || total <= 0f) return;
            float pace = speed;
            if (walker)
            {
                foreach (var o in walkers)
                {
                    if (o == this || o.points != points || o.dirSign != dirSign || Mathf.Sign(o.lane) != Mathf.Sign(lane) || !o.isActiveAndEnabled) continue;
                    float ahead = (o.dist - dist) * dirSign;
                    if (ahead > 0f && ahead < 1.4f) { pace = Mathf.Min(pace, o.speed * 0.95f * Mathf.Clamp01((ahead - 0.6f) / 0.8f)); Passing++; }
                }
            }
            dist += dirSign * pace * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (dist >= total) { dist = total; dirSign = -1; }
            if (dist <= 0f) { dist = 0f; dirSign = 1; }
            float left = dist; int i = 1;
            while (i < points.Count - 1 && left > Vector3.Distance(points[i - 1], points[i])) { left -= Vector3.Distance(points[i - 1], points[i]); i++; }
            Vector3 a = points[i - 1], b = points[i];
            Vector3 dir = (b - a).normalized * dirSign;
            if (dir.sqrMagnitude < 1e-4f) return;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            // walkers: each direction on its own half of the pavement (the street side for one, the house side for the other)
            float lat = Mathf.Abs(lane) + (walker ? (dirSign > 0 ? -0.45f : 0.45f) * Mathf.Sign(lane) : 0f);
            transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(left / Mathf.Max(0.01f, Vector3.Distance(a, b)))) + side * lat + Vector3.up * lift;
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    /// <summary>An airliner crossing the sky in a straight line at cruising speed, then another a while later.</summary>
    public class Flyover : MonoBehaviour
    {
        public static readonly List<Flyover> All = new List<Flyover>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public Vector3 centre; public float speed = 220f; public bool contrail;
        Vector3 from, to; float t = 1f, wait; ParticleSystem trail; AudioSource roar;
        void Update()
        {
            float dt = Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (roar == null) roar = AudioManager.Spatial(gameObject, SfxSynth.Jet(), 400f, 5000f);
            roar.volume = (t < 1f ? 0.9f : 0f) * AudioManager.Level;
            if (t >= 1f)
            {
                wait -= dt; if (wait > 0f) { transform.position = Vector3.down * 10000f; return; }
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, d) * Random.Range(-600f, 600f);
                from = centre - d * 9000f + side; to = centre + d * 9000f + side; t = 0f; wait = Random.Range(60f, 180f);
                if (contrail && trail == null)
                {
                    trail = VillageView.Puff(transform, new Vector3(0, 0, -20f), 6f, new Color(1f, 1f, 1f, 0.55f), 40f);
                    var m = trail.main; m.startSpeed = 0f; m.startLifetime = 40f; m.maxParticles = 2000;
                }
            }
            t += dt * speed / Vector3.Distance(from, to);
            transform.position = Vector3.Lerp(from, to, t);
            transform.rotation = Quaternion.LookRotation(to - from);
        }
    }

    /// <summary>Flies from point to point inside a circle (delivery drones).</summary>
    public class Wanderer : MonoBehaviour
    {
        public Vector3 centre; public float radius = 200f, height = 50f, speed = 12f; public int seed;
        Vector3 target; System.Random rnd;
        void Start() { rnd = new System.Random(seed); transform.position = Pick(); target = Pick(); }
        Vector3 Pick() { float a = (float)rnd.NextDouble() * 6.283f, r = (float)rnd.NextDouble() * radius; return centre + new Vector3(Mathf.Cos(a) * r, height, Mathf.Sin(a) * r); }
        void Update()
        {
            float dt = Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            Vector3 d = target - transform.position;
            if (d.magnitude < 2f) { target = Pick(); return; }
            transform.position += d.normalized * Mathf.Min(d.magnitude, speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(d.x, 0, d.z)) * Quaternion.Euler(8f, 0, 0), dt * 2f);
        }
    }

    /// <summary>A lift car riding up the space elevator's thread and coming back down.</summary>
    public class Climber : MonoBehaviour
    {
        public float speed = 50f; float y = 30f; int dir = 1;
        void Update()
        {
            y += dir * speed * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (y > 3000f) dir = -1; if (y < 30f) dir = 1;
            transform.localPosition = new Vector3(0, y, 0);
        }
    }

    /// <summary>
    /// A rocket on its pad. It lifts off with a pillar of flame, accelerating at about 1.5 g (so it takes ~40 s to go
    /// out of sight), and with reusable rockets the booster comes back down and lands on the pad on its engine.
    /// </summary>
    public class Launcher : MonoBehaviour
    {
        public bool reusable, big;
        GameObject rocket; ParticleSystem flame, smoke; Light glow;
        float stageFoot;
        Transform booster, upper, arm; bool parted; Vector3 fallV; float fallT; float armOpen;
        public bool Parted => parted;
        public static bool TestHold;
        /// <summary>The rocket on its way up (people in town look up at it).</summary>
        public bool Aloft => (phase == Phase.Ascent || phase == Phase.Countdown) && rocket != null;
        public Vector3 RocketAt => rocket != null ? rocket.transform.position + Vector3.up * 20f : transform.position;
        public static readonly List<Launcher> All = new List<Launcher>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        float state = -1f, timer, v, h, nextLaunch;
        enum Phase { Waiting, Countdown, Ascent, Gone, Landing }
        Phase phase = Phase.Waiting;

        AudioSource roar;
        public void Build(Material white, Material dark)
        {
            rocket = new GameObject("Rocket"); rocket.transform.SetParent(transform, false);
            roar = AudioManager.Spatial(rocket, SfxSynth.Rocket(), 200f, 9000f);
            float H = big ? 110f : 55f, R = big ? 9f : 3.7f;
            stageFoot = H * 0.7f + 2f;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(rocket.transform, false); body.transform.localPosition = new Vector3(0, H * 0.5f + 2f, 0); body.transform.localScale = new Vector3(R, H * 0.5f, R);
            body.GetComponent<MeshRenderer>().sharedMaterial = white;
            var nose = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(nose.GetComponent<Collider>());
            nose.transform.SetParent(rocket.transform, false); nose.transform.localPosition = new Vector3(0, H + 2f, 0); nose.transform.localScale = new Vector3(R, R * 2.2f, R);
            nose.GetComponent<MeshRenderer>().sharedMaterial = big ? white : dark;
            // split into the booster (lower part) and the upper stage, so they can part company on the way up
            booster = new GameObject("Booster").transform; booster.SetParent(rocket.transform, false);
            upper = new GameObject("Upper stage").transform; upper.SetParent(rocket.transform, false);
            body.transform.SetParent(booster, true);
            body.transform.localScale = new Vector3(R, H * 0.35f, R); body.transform.localPosition = new Vector3(0, H * 0.35f + 2f, 0);
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(top.GetComponent<Collider>());
            top.transform.SetParent(upper, false); top.transform.localPosition = new Vector3(0, H * 0.85f + 2f, 0); top.transform.localScale = new Vector3(R, H * 0.15f, R);
            top.GetComponent<MeshRenderer>().sharedMaterial = white;
            nose.transform.SetParent(upper, true);
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(upper, false); band.transform.localPosition = new Vector3(0, H * 0.7f + 2f, 0); band.transform.localScale = new Vector3(R * 1.01f, 0.6f, R * 1.01f);
            band.GetComponent<MeshRenderer>().sharedMaterial = dark;
            // fins and the engine bell at the foot
            for (int k = 0; k < 4; k++)
            {
                var fin = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(fin.GetComponent<Collider>());
                fin.transform.SetParent(booster, false); fin.transform.localRotation = Quaternion.Euler(0, k * 90f + 45f, 0);
                fin.transform.localPosition = fin.transform.localRotation * new Vector3(R * 0.62f, 5f, 0); fin.transform.localScale = new Vector3(R * 0.5f, 7f, 0.35f);
                fin.GetComponent<MeshRenderer>().sharedMaterial = dark;
            }
            var bell = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(bell.GetComponent<Collider>());
            bell.transform.SetParent(booster, false); bell.transform.localPosition = new Vector3(0, 1.2f, 0); bell.transform.localScale = new Vector3(R * 0.7f, 1.2f, R * 0.7f);
            bell.GetComponent<MeshRenderer>().sharedMaterial = dark;
            // the service arm from the tower to the rocket, swung back before lift-off
            arm = new GameObject("Service arm").transform; arm.SetParent(transform, false); arm.localPosition = new Vector3(10.5f, H * 0.78f, 0);
            var armBar = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(armBar.GetComponent<Collider>());
            armBar.transform.SetParent(arm, false); armBar.transform.localPosition = new Vector3(-(10.5f - R * 0.5f) * 0.5f, 0, 0); armBar.transform.localScale = new Vector3(10.5f - R * 0.5f, 1.6f, 2f);
            armBar.GetComponent<MeshRenderer>().sharedMaterial = dark;
            flame = VillageView.Puff(rocket.transform, new Vector3(0, 0, 0), R * 1.4f, new Color(1f, 0.75f, 0.35f, 0.95f), 0f);
            var fm = flame.main; fm.startSpeed = new ParticleSystem.MinMaxCurve(-60f, -40f); fm.startLifetime = 0.4f; fm.maxParticles = 400;
            flame.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            smoke = VillageView.Puff(transform, new Vector3(0, 2f, 0), R * 4f, new Color(0.9f, 0.88f, 0.85f, 0.7f), 0f);
            var sm = smoke.main; sm.startLifetime = 30f; sm.maxParticles = 1500; sm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 12f);
            var shp = smoke.shape; shp.angle = 70f;
            glow = new GameObject("Flame light").AddComponent<Light>(); glow.transform.SetParent(rocket.transform, false); glow.transform.localPosition = new Vector3(0, -5f, 0);
            glow.type = LightType.Point; glow.range = 400f; glow.intensity = 0f; glow.color = new Color(1f, 0.7f, 0.35f);
            nextLaunch = Random.Range(120f, 300f);
        }

        public Transform Rocket => rocket != null ? rocket.transform : null;
        /// <summary>For the visual test: the rocket as it is a given number of seconds after lift-off.</summary>
        public void SnapLaunch(float seconds)
        {
            if (rocket == null) return;
            phase = Phase.Ascent; v = 15f * seconds; h = 7.5f * seconds * seconds;
            rocket.transform.localPosition = new Vector3(0, h, 0);
            var fe = flame.emission; fe.rateOverTime = 400f; glow.intensity = 6f;
            var se = smoke.emission; se.rateOverTime = 60f;
            smoke.Simulate(Mathf.Min(seconds, 20f), true, true); smoke.Play();
            flame.Simulate(0.5f, true, true); flame.Play();
        }
        void Separate()
        {
            parted = true; fallT = 0f;
            // the upper stage's own engine takes over: the flame moves up to its foot
            if (flame != null) flame.transform.localPosition = new Vector3(0, stageFoot, 0);
            if (glow != null) glow.transform.localPosition = new Vector3(0, stageFoot - 5f, 0);
            if (reusable) { booster.gameObject.SetActive(false); return; }
            fallV = rocket.transform.up * v * 0.9f;
            booster.SetParent(transform, true);
        }
        void Restack()
        {
            parted = false;
            if (flame != null) flame.transform.localPosition = Vector3.zero;
            if (glow != null) glow.transform.localPosition = new Vector3(0, -5f, 0);
            booster.SetParent(rocket.transform, false); booster.localPosition = Vector3.zero; booster.localRotation = Quaternion.identity;
            booster.gameObject.SetActive(true); upper.gameObject.SetActive(true);
        }
        /// <summary>For the visual test: the moment the stages part, a given number of seconds after.</summary>
        public void SnapSeparation(float after)
        {
            SnapLaunch(Mathf.Sqrt(1600f / 7.5f) + 0.1f);
            Separate();
            if (!reusable) { booster.position += fallV * after + Vector3.down * 4.9f * after * after; fallV += Vector3.down * 9.81f * after; }
            float t0 = Mathf.Sqrt(1600f / 7.5f) + after; v = 15f * t0; h = 7.5f * t0 * t0;
            rocket.transform.localPosition = new Vector3(0, h, 0);
        }
        public void LaunchSoon(float delay = 8f) { if (phase == Phase.Waiting) { nextLaunch = delay; } }

        void Update()
        {
            if (rocket == null || TestHold) return;
            float dt = Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            var fe = flame.emission; var se = smoke.emission;
            if (roar != null) roar.volume = (phase == Phase.Countdown || phase == Phase.Ascent || (phase == Phase.Landing && glow.intensity > 0f) ? 1f : 0f) * AudioManager.Level;
            // the spent booster tumbling back down to the sea
            if (parted && booster.parent != rocket.transform && booster.gameObject.activeSelf)
            {
                fallT += dt; fallV += Vector3.down * 9.81f * dt;
                booster.position += fallV * dt; booster.Rotate(new Vector3(20f, 5f, 12f) * dt, Space.Self);
                if (fallT > 25f) booster.gameObject.SetActive(false);
            }
            // the service arm swings clear at the countdown and back in when the next rocket stands ready
            armOpen = Mathf.MoveTowards(armOpen, phase == Phase.Waiting ? 0f : 1f, dt * 0.25f);
            if (arm != null) arm.localRotation = Quaternion.Euler(0, armOpen * 75f, 0);
            switch (phase)
            {
                case Phase.Waiting:
                    nextLaunch -= dt;
                    if (nextLaunch <= 0f) { phase = Phase.Countdown; timer = 4f; }
                    break;
                case Phase.Countdown:
                    timer -= dt;
                    se.rateOverTime = 40f; fe.rateOverTime = 300f; glow.intensity = 6f;
                    if (timer <= 0f) { phase = Phase.Ascent; v = 0f; h = 0f; }
                    break;
                case Phase.Ascent:
                    v += 15f * dt; h += v * dt;                    // ~1.5 g of acceleration beyond gravity
                    rocket.transform.localPosition = new Vector3(0, h, 0);
                    rocket.transform.localRotation = Quaternion.Euler(Mathf.Clamp(h / 300f, 0f, 25f), 0, 0);   // pitching over downrange
                    se.rateOverTime = h < 300f ? 60f : 0f; fe.rateOverTime = 400f;
                    if (!parted && h > 1600f) Separate();
                    if (h > 6000f) { phase = Phase.Gone; timer = reusable ? 90f : 30f; fe.rateOverTime = 0f; glow.intensity = 0f; }
                    break;
                case Phase.Gone:
                    timer -= dt; se.rateOverTime = 0f;
                    rocket.transform.localPosition = Vector3.down * 10000f;
                    if (timer <= 0f)
                    {
                        if (reusable)
                        {
                            // only the booster comes home
                            phase = Phase.Landing; h = 2500f; v = -180f; rocket.transform.localRotation = Quaternion.identity;
                            Restack(); upper.gameObject.SetActive(false);
                        }
                        else { rocket.transform.localPosition = Vector3.zero; rocket.transform.localRotation = Quaternion.identity; phase = Phase.Waiting; nextLaunch = Random.Range(600f, 1500f); Restack(); }
                    }
                    break;
                case Phase.Landing:
                    // falling, then the engine relights to stop just at the pad (suicide burn)
                    float need = v * v / (2f * Mathf.Max(1f, h));
                    bool burn = need > 20f || h < 200f;
                    v += (burn ? Mathf.Min(40f, need + 9.81f) - 9.81f : -9.81f) * dt;
                    h += v * dt;
                    fe.rateOverTime = burn ? 300f : 0f; glow.intensity = burn ? 4f : 0f;
                    if (h <= 0f) { h = 0f; phase = Phase.Waiting; nextLaunch = Random.Range(400f, 900f); fe.rateOverTime = 0f; glow.intensity = 0f; se.rateOverTime = 0f; Restack(); }
                    rocket.transform.localPosition = new Vector3(0, h, 0);
                    break;
            }
        }
    }

    /// <summary>Where a passer-by's face mask is (it sits on the head bone, deep in the body).</summary>
    public class MaskHolder : MonoBehaviour { public GameObject mask; }

    /// <summary>The big screens on the towers: their colour drifts slowly through the hues, like changing adverts.</summary>
    public class ScreenCycler : MonoBehaviour
    {
        public Material[] mats;
        void Update()
        {
            if (mats == null) return;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                float hue = Mathf.Repeat(Time.time * 0.02f + i * 0.33f, 1f);
                var c = Color.HSVToRGB(hue, 0.7f, 1f) * 1.8f;
                // switch to the next "advert" in steps rather than a smooth rainbow
                float step = Mathf.Floor(Time.time / 6f + i);
                c *= 0.75f + 0.25f * Mathf.Sin(step * 2.3f);
                mats[i].SetColor("_Color", c);
            }
        }
    }

    /// <summary>Someone taking a turn round the park at a walk, following the ground.</summary>
    public class Stroller : MonoBehaviour
    {
        public Vector3 centre; public float radius = 6f, speed = 1.1f, phase;
        public float fixedY = float.NaN;      // swimmers keep to the water's height
        void Update()
        {
            var g = EvolutionGame.Instance; if (g == null || g.Sim == null) return;
            phase += speed / radius * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            var p = centre + new Vector3(Mathf.Cos(phase), 0, Mathf.Sin(phase)) * radius;
            p.y = float.IsNaN(fixedY) ? g.Sim.world.HeightAt(new Vec2(p.x, p.z)) : fixedY;
            var tangent = new Vector3(-Mathf.Sin(phase), 0, Mathf.Cos(phase)) * Mathf.Sign(speed);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(tangent));
        }
    }

    /// <summary>Far Beyond: islands of garden floating over the town on fields we can't see, drifting and turning slowly.</summary>
    public class SkyIsland : MonoBehaviour
    {
        public Vector3 home; public float seed;
        void Update()
        {
            float t = Time.time * 0.05f + seed;
            transform.position = home + new Vector3(Mathf.Sin(t) * 6f, Mathf.Sin(t * 1.7f) * 2.5f, Mathf.Cos(t * 0.8f) * 6f);
            transform.rotation = Quaternion.Euler(0, Time.time * 0.6f + seed * 40f, 0);
        }
    }

    /// <summary>A swing: to and fro on its chains.</summary>
    public class Pendulum : MonoBehaviour
    {
        public float amplitude = 30f, period = 2.6f, phase;
        void Update() { transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * Mathf.PI * 2f / period + phase) * amplitude, 0, 0); }
    }

    /// <summary>A ball kicked back and forth between two children along the grass, with a little hop now and then.</summary>
    public class BallToss : MonoBehaviour
    {
        public Vector3 a, b; float t;
        void Update()
        {
            t += Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f) * 0.55f;
            float u = Mathf.PingPong(t, 1f);
            float e = Mathf.SmoothStep(0f, 1f, u);
            var p = Vector3.Lerp(a, b, e);
            p.y += Mathf.Sin(u * Mathf.PI) * (Mathf.Floor(t) % 3 == 0 ? 0.9f : 0.12f);
            transform.localPosition = p;
            transform.Rotate(Vector3.forward, -400f * Time.deltaTime, Space.Self);
        }
    }
}
