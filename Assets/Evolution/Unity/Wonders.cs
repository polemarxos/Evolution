using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// The living world round the camera that the simulation doesn't track: whales and dolphins offshore, seals on the
    /// shore rocks, shoals in the shallows, gulls following the fishing boats home, butterflies over summer meadows,
    /// swifts screaming over the towns on summer evenings, a kingfisher on the river, woodpeckers drumming, flies at a
    /// carcass, toads crossing at night in spring.
    /// </summary>
    public class Wonders : MonoBehaviour
    {
        World world; Material mat, silver; System.Random rnd;
        public static bool TestSea, TestDay;      // the visual test: everything out whatever the hour and season
        public static int Whales, Dolphins, Seals, Shoals, Gulls, Butterflies, Swifts, Kingfishers, Flies, Toads;
        public static Transform FirstWhale, FirstDolphin, FirstSeal, FirstButterfly, FirstSwift, FirstToad, FirstKing;
        /// <summary>For the visual test: the small things hold still so the camera can find them.</summary>
        public static bool Hold;

        public void Init(World w)
        {
            world = w; rnd = new System.Random(w.seed + 977);
            mat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "Wonders" };
            mat.SetFloat("_UseVertexColor", 1f); mat.SetColor("_Color", Color.white); mat.SetFloat("_Glossiness", 0.3f);
            silver = new Material(mat) { name = "Shoal" }; silver.SetFloat("_Glossiness", 0.85f);
        }

        // ------------------------------------------------------------ meshes

        static Mesh Build(System.Action<List<Vector3>, List<Vector3>, List<Color>, List<int>> fill)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            fill(v, n, c, t);
            // (PondLife.Ellipsoid already stores linear colours)
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
        static void E(List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t, Vector3 at, Vector3 r, Color col, int seg = 10, int rings = 7) =>
            PondLife.Ellipsoid(v, n, c, t, at, r, _ => col, seg, rings);

        static Mesh whaleMesh, flukeMesh, dolphinMesh, sealMesh, birdBody, wingMesh, shoalMesh, toadMesh, flyMesh, kingMesh;
        void Meshes()
        {
            if (whaleMesh != null) return;
            Color dark = new Color(0.16f, 0.17f, 0.19f), grey = new Color(0.42f, 0.45f, 0.5f), pale = new Color(0.75f, 0.77f, 0.8f);
            whaleMesh = Build((v, n, c, t) => { E(v, n, c, t, Vector3.zero, new Vector3(1.6f, 1.1f, 7.5f), dark, 14, 9); E(v, n, c, t, new Vector3(0, 1.0f, -2.8f), new Vector3(0.15f, 0.35f, 0.5f), dark, 6, 4); });
            flukeMesh = Build((v, n, c, t) => { E(v, n, c, t, new Vector3(-1.2f, 0, 0), new Vector3(1.3f, 0.12f, 0.6f), dark, 8, 4); E(v, n, c, t, new Vector3(1.2f, 0, 0), new Vector3(1.3f, 0.12f, 0.6f), dark, 8, 4); });
            dolphinMesh = Build((v, n, c, t) =>
            {
                E(v, n, c, t, Vector3.zero, new Vector3(0.28f, 0.3f, 1.1f), grey, 12, 7);
                E(v, n, c, t, new Vector3(0, -0.12f, 0.1f), new Vector3(0.22f, 0.18f, 0.8f), pale, 10, 5);
                E(v, n, c, t, new Vector3(0, 0.33f, -0.05f), new Vector3(0.04f, 0.2f, 0.18f), grey, 5, 4);       // dorsal fin
                E(v, n, c, t, new Vector3(0, 0, 1.15f), new Vector3(0.06f, 0.06f, 0.18f), grey, 5, 4);           // beak
                E(v, n, c, t, new Vector3(0, 0, -1.15f), new Vector3(0.45f, 0.04f, 0.15f), grey, 6, 3);          // flukes
            });
            sealMesh = Build((v, n, c, t) =>
            {
                Color s = new Color(0.36f, 0.33f, 0.3f), belly = new Color(0.6f, 0.56f, 0.5f);
                E(v, n, c, t, Vector3.zero, new Vector3(0.38f, 0.3f, 0.85f), s, 12, 7);
                E(v, n, c, t, new Vector3(0, -0.1f, 0.05f), new Vector3(0.33f, 0.2f, 0.7f), belly, 10, 5);
                E(v, n, c, t, new Vector3(0, 0.12f, 0.85f), new Vector3(0.2f, 0.19f, 0.24f), s, 10, 6);           // head
                E(v, n, c, t, new Vector3(0, -0.15f, -0.85f), new Vector3(0.25f, 0.05f, 0.2f), s, 6, 3);          // hind flippers
            });
            birdBody = Build((v, n, c, t) => { E(v, n, c, t, Vector3.zero, new Vector3(0.06f, 0.06f, 0.16f), Color.white, 8, 5); E(v, n, c, t, new Vector3(0, 0.03f, 0.13f), new Vector3(0.045f, 0.045f, 0.05f), Color.white, 6, 4); });
            wingMesh = Build((v, n, c, t) =>
            {
                // one wing as a thin flat quad from the body outwards (x), drawn both sides
                v.AddRange(new[] { new Vector3(0, 0, 0.06f), new Vector3(1, 0, 0.02f), new Vector3(1, 0, -0.06f), new Vector3(0, 0, -0.08f) });
                v.AddRange(new[] { new Vector3(0, 0, 0.06f), new Vector3(1, 0, 0.02f), new Vector3(1, 0, -0.06f), new Vector3(0, 0, -0.08f) });
                for (int i = 0; i < 4; i++) n.Add(Vector3.up); for (int i = 0; i < 4; i++) n.Add(Vector3.down);
                for (int i = 0; i < 8; i++) c.Add(Color.white);
                t.AddRange(new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 });
            });
            shoalMesh = Build((v, n, c, t) =>
            {
                var r = new System.Random(5);
                for (int i = 0; i < 46; i++)
                {
                    var at = new Vector3((float)r.NextDouble() * 3f - 1.5f, (float)r.NextDouble() * 0.5f - 0.25f, (float)r.NextDouble() * 3f - 1.5f);
                    E(v, n, c, t, at, new Vector3(0.025f, 0.035f, 0.11f), new Color(0.78f, 0.8f, 0.82f), 5, 3);
                }
            });
            toadMesh = Build((v, n, c, t) => { Color b = new Color(0.36f, 0.29f, 0.17f); E(v, n, c, t, Vector3.zero, new Vector3(0.05f, 0.035f, 0.065f), b, 8, 5); E(v, n, c, t, new Vector3(0, 0.005f, 0.06f), new Vector3(0.04f, 0.028f, 0.03f), b, 6, 4); });
            flyMesh = Build((v, n, c, t) => E(v, n, c, t, Vector3.zero, new Vector3(0.005f, 0.004f, 0.007f), new Color(0.05f, 0.05f, 0.05f), 4, 3));
            kingMesh = Build((v, n, c, t) =>
            {
                E(v, n, c, t, Vector3.zero, new Vector3(0.03f, 0.03f, 0.075f), new Color(0.1f, 0.45f, 0.75f), 8, 5);
                E(v, n, c, t, new Vector3(0, -0.012f, 0.01f), new Vector3(0.026f, 0.02f, 0.06f), new Color(0.85f, 0.45f, 0.12f), 8, 4);
                E(v, n, c, t, new Vector3(0, 0.005f, 0.09f), new Vector3(0.006f, 0.006f, 0.04f), new Color(0.08f, 0.08f, 0.08f), 4, 3);
            });
        }

        GameObject Part(Mesh m, Transform parent, Material mt = null)
        {
            var g = new GameObject(m.name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt ?? mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        float Sea => World.SeaLevel + world.seaRise + WorldView.shownSurge;
        float Depth(Vec2 p) => Sea - world.HeightAt(p);
        readonly Dictionary<Color, Material> tints = new Dictionary<Color, Material>();
        Material TintMat(Material baseMat, Color c) { if (!tints.TryGetValue(c, out var m)) { m = new Material(baseMat); m.SetColor("_Color", c); tints[c] = m; } return m; }

        // ------------------------------------------------------------ update

        float scan;
        void Update()
        {
            var cam = Camera.main; var g = EvolutionGame.Instance;
            if (cam == null || world == null || g == null || g.Sim == null || SpaceView.Active) { HideAll(); return; }
            Meshes();
            Vector3 cp = cam.transform.position; var c2 = new Vec2(cp.x, cp.z);
            float dt = Hold ? 0f : Mathf.Min(Time.deltaTime, 0.25f), h = world.HourOfDay, day = world.DayOfYear, t = Time.time;
            bool daylight = TestDay || TestSea || (h > 6.2f && h < 19.5f);
            float temp = world.TemperatureAt(c2);
            float alt = cp.y - world.HeightAt(c2);
            scan -= Mathf.Min(Time.unscaledDeltaTime, 0.25f);      // looking around goes on while the test holds the animals still
            bool rescan = scan <= 0f; if (rescan) scan = 2f;
            Whale(c2, cp, dt, t, daylight && alt < 300f, rescan);
            DolphinPod(c2, cp, dt, t, daylight && alt < 200f && (TestSea || day > 60 && day < 270), rescan);
            SealRocks(c2, cp, dt, t, alt < 150f, rescan, g);
            Shoal(c2, cp, dt, t, daylight && alt < 60f, rescan);
            GullsOverBoats(cp, dt, t, rescan);
            ButterflyMeadow(c2, cp, dt, t, (TestDay || h > 9f && h < 17.5f && day > 70 && day < 235 && temp > 14f && !world.raining) && alt < 25f, rescan);
            SwiftsOverTown(c2, cp, dt, t, (TestDay || h > 17.5f && h < 21f && day > 100 && day < 215) && alt < 120f, rescan, g);
            Kingfisher(c2, cp, dt, t, daylight && alt < 40f, rescan);
            FliesAtCarcass(c2, cp, dt, t, (TestDay || temp > 10f) && alt < 30f, rescan);
            ToadsCrossing(c2, cp, dt, t, (TestDay || (h > 20.5f || h < 3f) && day > 20 && day < 75 && temp > 5f) && alt < 30f, rescan);
            Woodpecker(c2, cp, t, (TestDay || h > 7f && h < 16f && day > 20 && day < 130) && alt < 40f);
        }

        void HideAll()
        {
            foreach (var go in new[] { whale, pod, seals, shoal, gulls, flutter, swifts, kingfisher, flies, toads }) if (go != null && go.activeSelf) go.SetActive(false);
        }

        // ------------------------------------------------------------ whales

        GameObject whale; Transform whaleBody, fluke; Vector3 whaleAt, whaleDir; float whaleClock; ParticleSystem spout;
        void Whale(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Whales = 0;
            if (!on) { if (whale != null) whale.SetActive(false); return; }
            if (whale == null)
            {
                whale = new GameObject("Whale"); whale.transform.SetParent(transform, false);
                whaleBody = Part(whaleMesh, whale.transform).transform; fluke = Part(flukeMesh, whale.transform).transform;
                spout = MakeSpray(whale.transform, new Color(0.92f, 0.94f, 0.96f, 0.5f));
                whale.SetActive(false);
            }
            if (!whale.activeSelf || (whaleAt - cp).sqrMagnitude > 2600f * 2600f)
            {
                if (!rescan) return;
                for (int k = 0; k < 24; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = TestSea ? 140f + k * 30f : 500f + (float)rnd.NextDouble() * 500f;
                    var q = c2 + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    if (Depth(q) < 12f) continue;
                    whaleAt = new Vector3(q.x, Sea, q.y); float b = a + Mathf.PI * 0.5f;
                    whaleDir = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); whaleClock = TestSea ? 1.5f : 0f;
                    whale.SetActive(true); break;
                }
                if (!whale.activeSelf) return;
            }
            whaleClock += dt;
            var next = whaleAt + whaleDir * 1.6f * dt;
            if (Depth(new Vec2(next.x, next.z)) < 8f) whaleDir = Quaternion.Euler(0, 40f * dt, 0) * whaleDir;
            whaleAt = next;
            // a breath every forty seconds: the back rolls up and over, the spout, and every third time the flukes on the dive
            float cyc = whaleClock % 40f, ph = cyc / 8f;
            float rise = cyc < 8f ? Mathf.Sin(ph * Mathf.PI) : 0f;
            whale.transform.SetPositionAndRotation(whaleAt, Quaternion.LookRotation(whaleDir));
            whaleBody.localPosition = new Vector3(0, -1.8f + rise * 1.9f, 0); whaleBody.localRotation = Quaternion.Euler(Mathf.Lerp(-6f, 10f, ph), 0, 0);
            bool flukeUp = ((int)(whaleClock / 40f) % 3 == 2 || TestSea) && cyc > 6.5f && cyc < 9.5f;
            fluke.gameObject.SetActive(flukeUp);
            if (flukeUp) { float fu = Mathf.Sin((cyc - 6.5f) / 3f * Mathf.PI); fluke.localPosition = new Vector3(0, -0.6f + fu * 2.4f, -6.5f); fluke.localRotation = Quaternion.Euler(70f * fu, 0, 0); }
            if (cyc > 1.0f && cyc - dt <= 1.0f || TestSea && !spout.isPlaying) { spout.transform.localPosition = new Vector3(0, 0.4f, 3.5f); spout.Emit(90); }
            whaleBody.gameObject.SetActive(rise > 0.02f || TestSea);
            Whales = 1; FirstWhale = whaleBody;
        }

        ParticleSystem MakeSpray(Transform parent, Color c)
        {
            var go = new GameObject("Spray"); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.startLifetime = 2.2f; main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f); main.startColor = c; main.gravityModifier = 0.35f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9f; sh.radius = 0.15f; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0f, 1) }); col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.SmokeParticleMaterial;
            return ps;
        }

        // ------------------------------------------------------------ dolphins

        GameObject pod; Transform[] dolphins; Vector3 podAt, podDir; float[] podPhase;
        void DolphinPod(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Dolphins = 0;
            if (!on) { if (pod != null) pod.SetActive(false); return; }
            if (pod == null)
            {
                pod = new GameObject("Dolphins"); pod.transform.SetParent(transform, false);
                dolphins = new Transform[5]; podPhase = new float[5];
                for (int i = 0; i < 5; i++) { dolphins[i] = Part(dolphinMesh, pod.transform).transform; podPhase[i] = (float)rnd.NextDouble() * 3f; }
                pod.SetActive(false);
            }
            if (!pod.activeSelf || (podAt - cp).sqrMagnitude > 900f * 900f)
            {
                if (!rescan) return;
                for (int k = 0; k < 16; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = TestSea ? 40f + k * 8f : 120f + (float)rnd.NextDouble() * 200f;
                    var q = c2 + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    if (Depth(q) < 3f) continue;
                    podAt = new Vector3(q.x, Sea, q.y); float b = a + Mathf.PI * 0.5f; podDir = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    pod.SetActive(true); break;
                }
                if (!pod.activeSelf) return;
            }
            var next = podAt + podDir * 4.5f * dt;
            if (Depth(new Vec2(next.x, next.z)) < 3f) podDir = Quaternion.Euler(0, 70f * dt, 0) * podDir;
            podAt = next;
            var rot = Quaternion.LookRotation(podDir); var side = rot * Vector3.right;
            for (int i = 0; i < dolphins.Length; i++)
            {
                // each leaps every three seconds or so, an arc out of the water and back in
                float period = 3.1f + i * 0.17f, u = ((t + podPhase[i]) % period) / 0.95f;
                var at = podAt + side * ((i - 2) * 2.2f) + podDir * ((i % 2) * 2.5f - Mathf.Abs(i - 2) * 1.5f);
                bool air = u < 1f || TestSea;
                if (TestSea) u = 0.5f + i * 0.08f;
                float y = air ? Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * 1.3f : -0.8f;
                dolphins[i].SetPositionAndRotation(new Vector3(at.x, Sea + y, at.z) + podDir * (Mathf.Clamp01(u) - 0.5f) * 3f, rot * Quaternion.Euler(Mathf.Lerp(-35f, 35f, Mathf.Clamp01(u)), 0, 0));
                dolphins[i].gameObject.SetActive(air);
            }
            Dolphins = dolphins.Length; FirstDolphin = dolphins[2];
        }

        // ------------------------------------------------------------ seals

        GameObject seals; readonly List<(Transform tr, Vector3 rock, Vector3 sea, float away)> sealList = new List<(Transform, Vector3, Vector3, float)>();
        Vec2 sealsFor = new Vec2(-99999, -99999);
        void SealRocks(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan, EvolutionGame g)
        {
            Seals = 0;
            if (!on) { if (seals != null) seals.SetActive(false); return; }
            if (seals == null) { seals = new GameObject("Seals"); seals.transform.SetParent(transform, false); }
            seals.SetActive(true);
            if (rescan && Vec2.Dist(c2, sealsFor) > 150f)
            {
                sealsFor = c2;
                foreach (var s in sealList) Destroy(s.tr.gameObject);
                sealList.Clear();
                for (int k = 0; k < 900 && sealList.Count < 6; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 20f + (float)rnd.NextDouble() * 260f;
                    var q = c2 + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    float hq = world.HeightAt(q);
                    if (hq < Sea + 0.15f || hq > Sea + 1.4f) continue;
                    var b = world.BiomeAt(q); if (b != Biome.Hills && b != Biome.Beach && b != Biome.Mountain) continue;
                    Vec2 seaQ = default; bool found = false;
                    for (int j = 0; j < 8 && !found; j++) { var dq = q + new Vec2(Mathf.Cos(j * 0.785f), Mathf.Sin(j * 0.785f)) * 7f; if (Depth(dq) > 1.2f) { seaQ = dq; found = true; } }
                    if (!found) continue;
                    // a few together on the same rocks
                    for (int m = 0; m < 3 && sealList.Count < 6; m++)
                    {
                        var p = q + new Vec2(m * 1.4f - 1.4f, (m % 2) * 1.1f);
                        if (world.HeightAt(p) < Sea + 0.05f) continue;
                        var tr = Part(sealMesh, seals.transform).transform;
                        var rock = new Vector3(p.x, world.HeightAt(p) + 0.22f, p.y);
                        sealList.Add((tr, rock, new Vector3(seaQ.x, Sea - 0.5f, seaQ.y), -999f));
                    }
                }
            }
            for (int i = 0; i < sealList.Count; i++)
            {
                var s = sealList[i];
                // someone coming close: they hump down into the sea and stay off for a couple of minutes
                bool near = (cp - s.rock).sqrMagnitude < 22f * 22f && !TestSea;
                foreach (var p in g.Sim.AliveNow) if (Vec2.SqrDist(p.pos, new Vec2(s.rock.x, s.rock.z)) < 25f * 25f) { near = true; break; }
                if (near && t - s.away > 150f) { s.away = t; sealList[i] = s; }
                float since = t - s.away, k = since < 3f ? since / 3f : since < 150f ? 1f : Mathf.Clamp01(1f - (since - 150f) / 6f);
                var pos = Vector3.Lerp(s.rock, s.sea, k);
                var look = s.sea - s.rock; look.y = 0;
                s.tr.SetPositionAndRotation(pos, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward) * Quaternion.Euler(0, (i % 2 == 0 ? 25f : -40f) * (1 - k), Mathf.Sin(t * 0.3f + i) * 4f * (1 - k)));
                s.tr.gameObject.SetActive(k < 0.98f);
                if (k < 0.98f) { Seals++; if (FirstSeal == null || i == 0) FirstSeal = s.tr; }
            }
        }

        // ------------------------------------------------------------ shoals

        GameObject shoal; Vector3 shoalAt;
        void Shoal(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Shoals = 0;
            if (!on) { if (shoal != null) shoal.SetActive(false); return; }
            if (shoal == null) { shoal = Part(shoalMesh, transform, silver); shoal.SetActive(false); }
            if (!shoal.activeSelf || (shoalAt - cp).sqrMagnitude > 90f * 90f)
            {
                if (!rescan) return;
                for (int k = 0; k < 20; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 8f + (float)rnd.NextDouble() * 50f;
                    var q = c2 + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    float dq = Depth(q); if (dq < 1f || dq > 5f) continue;
                    shoalAt = new Vector3(q.x, Sea - 0.35f, q.y); shoal.SetActive(true); break;
                }
                if (!shoal.activeSelf) return;
            }
            // the shoal wheels about its spot, turning all at once so the silver flashes
            var drift = new Vector3(Mathf.Sin(t * 0.13f), 0, Mathf.Cos(t * 0.11f)) * 3f;
            shoal.transform.SetPositionAndRotation(shoalAt + drift, Quaternion.Euler(Mathf.Sin(t * 1.3f) * 12f, t * 35f, Mathf.Sin(t * 2.1f) * 18f));
            Shoals = 1;
        }

        // ------------------------------------------------------------ gulls over boats

        GameObject gulls; readonly List<Transform> gullList = new List<Transform>(); FishingBoat[] boats; float boatScan;
        void GullsOverBoats(Vector3 cp, float dt, float t, bool rescan)
        {
            Gulls = 0;
            if (gulls == null) { gulls = new GameObject("Gulls"); gulls.transform.SetParent(transform, false); }
            boatScan -= dt;
            if (boatScan <= 0f) { boatScan = 5f; boats = FindObjectsByType<FishingBoat>(FindObjectsSortMode.None); }
            int used = 0;
            if (boats != null)
                foreach (var b in boats)
                {
                    if (b == null || !b.isActiveAndEnabled || (b.transform.position - cp).sqrMagnitude > 600f * 600f) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        if (used >= gullList.Count) gullList.Add(MakeBird(gulls.transform, new Color(0.93f, 0.93f, 0.9f), 0.55f));
                        var gt = gullList[used++]; gt.gameObject.SetActive(true);
                        float a = t * (0.6f + k * 0.13f) + k * 1.7f, r = 5f + k * 1.6f;
                        var at = b.transform.position + new Vector3(Mathf.Cos(a) * r, 6f + k * 1.5f + Mathf.Sin(t * 0.7f + k) * 1.2f, Mathf.Sin(a) * r);
                        var tan = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                        gt.SetPositionAndRotation(at, Quaternion.LookRotation(tan) * Quaternion.Euler(0, 0, -20f));
                        Flap(gt, t * 3f + k, 25f);
                    }
                }
            for (int i = used; i < gullList.Count; i++) gullList[i].gameObject.SetActive(false);
            Gulls = used;
        }

        Transform MakeBird(Transform parent, Color c, float scale)
        {
            var root = new GameObject("Bird").transform; root.SetParent(parent, false); root.localScale = Vector3.one * scale;
            var m = TintMat(mat, c);
            Part(birdBody, root, m);
            var l = Part(wingMesh, root, m).transform; l.name = "WingL"; l.localScale = new Vector3(-0.42f, 1, 1.6f);
            var r = Part(wingMesh, root, m).transform; r.name = "WingR"; r.localScale = new Vector3(0.42f, 1, 1.6f);
            return root;
        }
        static void Flap(Transform bird, float phase, float amp)
        {
            float a = Mathf.Sin(phase * 2f * Mathf.PI) * amp;
            var l = bird.Find("WingL"); var r = bird.Find("WingR");
            if (l != null) l.localRotation = Quaternion.Euler(0, 0, -a);
            if (r != null) r.localRotation = Quaternion.Euler(0, 0, a);
        }

        // ------------------------------------------------------------ butterflies

        GameObject flutter; readonly List<(Transform tr, Vector3 at, Vector3 vel)> flies2 = new List<(Transform, Vector3, Vector3)>();
        void ButterflyMeadow(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Butterflies = 0;
            bool meadow = on && (world.BiomeAt(c2) == Biome.Grassland || world.BiomeAt(c2) == Biome.Hills || TestDay);
            if (!meadow) { if (flutter != null) flutter.SetActive(false); return; }
            if (flutter == null)
            {
                flutter = new GameObject("Butterflies"); flutter.transform.SetParent(transform, false);
                Color[] cols = { new Color(0.95f, 0.95f, 0.9f), new Color(0.98f, 0.85f, 0.25f), new Color(0.9f, 0.45f, 0.12f), new Color(0.35f, 0.55f, 0.95f), new Color(0.6f, 0.3f, 0.15f) };
                for (int i = 0; i < 10; i++)
                {
                    var b = MakeBird(flutter.transform, cols[i % cols.Length], 0.34f);
                    b.GetChild(0).localScale = new Vector3(0.4f, 0.4f, 0.8f);       // a slim body
                    flies2.Add((b, Vector3.zero, Vector3.zero));
                }
            }
            if (!flutter.activeSelf) { flutter.SetActive(true); for (int i = 0; i < flies2.Count; i++) flies2[i] = (flies2[i].tr, Around(cp, 4f, 18f), Vector3.zero); }
            for (int i = 0; i < flies2.Count; i++)
            {
                var (tr, at, vel) = flies2[i];
                if ((at - cp).sqrMagnitude > 30f * 30f) at = Around(cp, 4f, 18f);
                // the jerky dancing flight: a random wander, kept low over the flowers
                vel += new Vector3((Mathf.PerlinNoise(t * 1.3f, i * 7f) - 0.5f), (Mathf.PerlinNoise(t * 2.1f, i * 3f) - 0.5f) * 0.8f, (Mathf.PerlinNoise(t * 1.1f, i * 11f) - 0.5f)) * dt * 9f;
                vel = Vector3.ClampMagnitude(vel, 1.4f);
                at += vel * dt;
                float ground = world.HeightAt(new Vec2(at.x, at.z));
                at.y = Mathf.Clamp(at.y, ground + 0.6f, ground + 2.0f);
                tr.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z).sqrMagnitude > 0.001f ? new Vector3(vel.x, 0, vel.z) : Vector3.forward));
                Flap(tr, t * 4.5f + i, 70f);
                flies2[i] = (tr, at, vel);
                if (i == 0) FirstButterfly = tr;
            }
            Butterflies = flies2.Count;
        }
        Vector3 Around(Vector3 c, float r0, float r1)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = r0 + (float)rnd.NextDouble() * (r1 - r0);
            var q = new Vec2(c.x + Mathf.Cos(a) * r, c.z + Mathf.Sin(a) * r);
            return new Vector3(q.x, world.HeightAt(q) + 0.6f, q.y);
        }

        // ------------------------------------------------------------ swifts

        GameObject swifts; readonly List<Transform> swiftList = new List<Transform>(); Vector3 townAt; float screamAt;
        void SwiftsOverTown(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan, EvolutionGame g)
        {
            Swifts = 0;
            if (on && rescan)
            {
                on = false; float best = 500f * 500f;
                foreach (var tr in g.Sim.tribes) if (!tr.extinct && (tr.townsfolk > 30f || TestDay && tr.era >= Era.Industry)) { float d = Vec2.SqrDist(tr.home, c2); if (d < best) { best = d; townAt = new Vector3(tr.home.x, world.HeightAt(tr.home), tr.home.y); on = true; } }
                if (!on && swifts != null) swifts.SetActive(false);
                if (!on) return;
            }
            if (!on) { if (swifts != null) swifts.SetActive(false); return; }
            if (swifts == null)
            {
                swifts = new GameObject("Swifts"); swifts.transform.SetParent(transform, false);
                for (int i = 0; i < 16; i++) swiftList.Add(MakeBird(swifts.transform, new Color(0.12f, 0.11f, 0.1f), 0.32f));
            }
            if (townAt == Vector3.zero) return;
            swifts.SetActive(true);
            Vector3 centre = (cp - townAt).sqrMagnitude < 300f * 300f ? new Vector3(cp.x, townAt.y, cp.z) : townAt;
            for (int i = 0; i < swiftList.Count; i++)
            {
                // screaming parties: tight loops round the rooftops, dipping and climbing
                float a = t * (1.6f + (i % 4) * 0.2f) + i * 0.9f, r = 14f + (i % 5) * 6f + Mathf.Sin(t * 0.7f + i) * 5f;
                var at = centre + new Vector3(Mathf.Cos(a) * r, 18f + (i % 3) * 9f + Mathf.Sin(t * 2.3f + i) * 5f, Mathf.Sin(a * 1.3f) * r);
                var tan = new Vector3(-Mathf.Sin(a), Mathf.Cos(t * 2.3f + i) * 0.3f, Mathf.Cos(a * 1.3f) * 1.3f);
                swiftList[i].SetPositionAndRotation(at, Quaternion.LookRotation(tan) * Quaternion.Euler(0, 0, -35f));
                Flap(swiftList[i], t * 6f + i, 30f);
                if (i == 0) FirstSwift = swiftList[i];
            }
            Swifts = swiftList.Count;
            if (t > screamAt && !TestDay) { screamAt = t + 3f + (float)rnd.NextDouble() * 6f; AudioManager.Instance?.PlaySynthAt(SfxSynth.SwiftScream(rnd.Next(3)), swiftList[rnd.Next(swiftList.Count)].position, 0.35f, 1f, 90f); }
        }

        // ------------------------------------------------------------ kingfisher

        GameObject kingfisher; float kfStart = -99f; Vector3 kfA, kfB;
        void Kingfisher(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Kingfishers = 0;
            if (!on || world.rivers.Count == 0) { if (kingfisher != null) kingfisher.SetActive(false); return; }
            if (kingfisher == null) { kingfisher = Part(kingMesh, transform); kingfisher.SetActive(false); }
            if (t - kfStart > (TestDay ? 0.8f : 40f) && rescan)
            {
                // the nearest stretch of river: a dash low over the water from one bank perch to the next
                float best = 70f * 70f; Vec2 a = default, b = default; bool found = false;
                foreach (var rv in world.rivers)
                    for (int i = 0; i + 3 < rv.path.Count; i++)
                    {
                        float d = Vec2.SqrDist(rv.path[i], c2);
                        if (d < best) { best = d; a = rv.path[i]; b = rv.path[i + 3]; found = true; }
                    }
                if (!found) { kingfisher.SetActive(false); return; }
                float lv = world.RiverLevelAt(a); if (float.IsNaN(lv)) lv = world.HeightAt(a);
                kfA = new Vector3(a.x, lv + 0.5f, a.y); kfB = new Vector3(b.x, lv + 0.5f, b.y);
                kfStart = t;
            }
            float u = Mathf.Clamp01((t - kfStart) / 1.8f);
            if (TestDay) u = 0.5f;
            bool flying = u < 1f;
            kingfisher.SetActive(flying);
            if (flying)
            {
                var at = Vector3.Lerp(kfA, kfB, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.4f;
                kingfisher.transform.SetPositionAndRotation(at, Quaternion.LookRotation(kfB - kfA));
                Kingfishers = 1; FirstKing = kingfisher.transform;
            }
        }

        // ------------------------------------------------------------ flies

        GameObject flies; readonly List<Transform> flyList = new List<Transform>(); Vector3 carcassAt; bool carcassNear;
        void FliesAtCarcass(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Flies = 0;
            if (rescan && on)
            {
                carcassNear = false;      // (new carcasses are not in the node index until it is rebuilt: look through the list)
                foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Carcass && Vec2.SqrDist(n.pos, c2) < 30f * 30f) { carcassAt = new Vector3(n.pos.x, world.HeightAt(n.pos) + 0.35f, n.pos.y); carcassNear = true; break; }
            }
            if (!on || !carcassNear) { if (flies != null) flies.SetActive(false); return; }
            if (flies == null) { flies = new GameObject("Flies"); flies.transform.SetParent(transform, false); for (int i = 0; i < 16; i++) flyList.Add(Part(flyMesh, flies.transform).transform); }
            flies.SetActive(true);
            for (int i = 0; i < flyList.Count; i++)
            {
                float a = t * (5f + i % 3) + i * 1.3f;
                var at = carcassAt + new Vector3(Mathf.Sin(a) * (0.3f + 0.2f * Mathf.Sin(t * 3f + i)), Mathf.Sin(t * 7f + i * 2f) * 0.25f + 0.15f, Mathf.Cos(a * 1.4f) * (0.35f + 0.15f * Mathf.Cos(t * 2f + i)));
                flyList[i].position = at;
            }
            Flies = flyList.Count;
        }

        // ------------------------------------------------------------ toads

        GameObject toads; readonly List<(Transform tr, Vector3 at, Vector3 to, float hop)> toadList = new List<(Transform, Vector3, Vector3, float)>();
        void ToadsCrossing(Vec2 c2, Vector3 cp, float dt, float t, bool on, bool rescan)
        {
            Toads = 0;
            if (!on) { if (toads != null) toads.SetActive(false); return; }
            if (toads == null)
            {
                toads = new GameObject("Toads"); toads.transform.SetParent(transform, false);
                for (int i = 0; i < 6; i++) toadList.Add((Part(toadMesh, toads.transform).transform, Vector3.zero, Vector3.zero, 0f));
            }
            if (!toads.activeSelf)
            {
                // all heading the same way, to the water to spawn
                var goal = Around(cp, 30f, 40f);
                for (int i = 0; i < toadList.Count; i++) { var at = Around(cp, 3f, 14f); toadList[i] = (toadList[i].tr, at, goal, (float)rnd.NextDouble() * 2f); }
                toads.SetActive(true);
            }
            for (int i = 0; i < toadList.Count; i++)
            {
                var (tr, at, to, hop) = toadList[i];
                hop += dt;
                var dir = to - at; dir.y = 0;
                if (hop > 1.6f && dir.sqrMagnitude > 1f) { hop = 0f; at += dir.normalized * 0.12f; }
                float k = Mathf.Clamp01(hop / 0.3f), lift = hop < 0.3f ? Mathf.Sin(k * Mathf.PI) * 0.05f : 0f;
                at.y = world.HeightAt(new Vec2(at.x, at.z));
                tr.SetPositionAndRotation(at + Vector3.up * (0.03f + lift), Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.forward));
                toadList[i] = (tr, at, to, hop);
            }
            Toads = toadList.Count; FirstToad = toadList[0].tr;
        }

        // ------------------------------------------------------------ woodpecker

        float drumAt;
        void Woodpecker(Vec2 c2, Vector3 cp, float t, bool on)
        {
            if (!on || t < drumAt || world.BiomeAt(c2) != Biome.Forest) return;
            drumAt = t + 25f + (float)rnd.NextDouble() * 45f;
            var at = Around(cp, 18f, 40f) + Vector3.up * 6f;
            AudioManager.Instance?.PlaySynthAt(SfxSynth.Drumming(rnd.Next(3)), at, 0.5f, 1f, 80f);
        }
    }
}
