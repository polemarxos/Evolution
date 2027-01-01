using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>
    /// Flying cars over the towns of the near future on: rounded pods with a glass canopy and glowing strips, keeping to
    /// circular lanes at three heights round the town centre, banking into the turn, lights brighter at night.
    /// </summary>
    public class Skycars : MonoBehaviour
    {
        class Pod { public Transform t; public float r, h, phase, speed; }
        readonly List<Pod> pods = new List<Pod>();
        public static int Flying;
        public static Transform First;

        public void Build(int count, float maxR, int seed)
        {
            var rnd = new System.Random(seed);
            var body = MakeMat(new Color(0.9f, 0.92f, 0.95f), 0.85f, 0.3f);
            var dark = MakeMat(new Color(0.05f, 0.07f, 0.1f), 0.95f, 0.2f);
            Color[] paint = { new Color(0.9f, 0.92f, 0.95f), new Color(0.15f, 0.2f, 0.3f), new Color(0.75f, 0.1f, 0.12f), new Color(0.95f, 0.7f, 0.15f), new Color(0.2f, 0.55f, 0.6f) };
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Skycar"); go.transform.SetParent(transform, false);
                var shell = i % 3 == 0 ? body : MakeMat(paint[rnd.Next(paint.Length)], 0.8f, 0.35f);
                Part(go.transform, PrimitiveType.Sphere, shell, new Vector3(0f, 0f, 0f), new Vector3(1.9f, 0.9f, 4.2f));
                Part(go.transform, PrimitiveType.Sphere, dark, new Vector3(0f, 0.38f, 0.35f), new Vector3(1.5f, 0.75f, 2.2f));
                var glow = CityView.Glow(i % 2 == 0 ? new Color(0.4f, 0.85f, 1f) * 2.2f : new Color(1f, 0.55f, 0.85f) * 2f);
                Part(go.transform, PrimitiveType.Cube, glow, new Vector3(0f, -0.42f, 0f), new Vector3(1.3f, 0.05f, 3.2f), false);
                foreach (float sx in new[] { -1f, 1f })
                    Part(go.transform, PrimitiveType.Cylinder, dark, new Vector3(sx * 1.15f, -0.1f, -1.2f), new Vector3(0.7f, 0.1f, 0.7f));
                int lane = i % 3;
                pods.Add(new Pod
                {
                    t = go.transform, r = Mathf.Lerp(maxR * 0.25f, maxR * 0.75f, (float)rnd.NextDouble()) + lane * 20f, h = 45f + lane * 18f,
                    phase = (float)rnd.NextDouble() * Mathf.PI * 2f, speed = (lane % 2 == 0 ? 1f : -1f) * (16f + (float)rnd.NextDouble() * 10f)
                });
                if (First == null) First = go.transform;
            }
            Flying += count;
        }

        static Material MakeMat(Color c, float gloss, float metal)
        {
            var m = new Material(Shader.Find("Standard")) { color = c, enableInstancing = true };
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            return m;
        }

        static void Part(Transform p, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, bool shadows = true)
        {
            var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f);
            Vector3 c = transform.position;
            foreach (var p in pods)
            {
                if (p.t == null) continue;
                p.phase += p.speed / p.r * dt;
                var pos = c + new Vector3(Mathf.Cos(p.phase) * p.r, p.h + Mathf.Sin(p.phase * 3f) * 1.5f, Mathf.Sin(p.phase) * p.r);
                var tangent = new Vector3(-Mathf.Sin(p.phase), 0f, Mathf.Cos(p.phase)) * Mathf.Sign(p.speed);
                float bank = Mathf.Sign(p.speed) * 14f;
                p.t.SetPositionAndRotation(pos, Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, bank));
            }
        }
    }

    /// <summary>
    /// A wedding on a Saturday late morning (11:00–13:00): the bride in white, the groom in a dark suit, arm in arm at the
    /// front, guests walking behind in their best clothes, along the town's longest street and back.
    /// </summary>
    public class WeddingParty : MonoBehaviour
    {
        public Vector3 a, b;
        public static bool TestOn;
        public static Transform Bride;
        readonly List<(Transform t, Vector2 slot)> walkers = new List<(Transform, Vector2)>();
        GameObject party; float u, dir = 1f, check;

        public void Build(CreatureView cv, int era, int seed)
        {
            party = new GameObject("Wedding party"); party.transform.SetParent(transform, false);
            // the couple: find seeds that give a woman and a man
            GameObject bride = null, groom = null;
            for (int s = 0; s < 40 && (bride == null || groom == null); s++)
            {
                var go = cv.MakeExtra(seed + s * 7, era, party.transform);
                if (go == null) continue;
                bool female = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.IndexOf("Female", System.StringComparison.OrdinalIgnoreCase) >= 0) female = true;
                if (female && bride == null) bride = go; else if (!female && groom == null) groom = go; else Destroy(go);
            }
            var blk = new MaterialPropertyBlock();
            void Paint(GameObject go, Color c, Color legs)
            {
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!r.name.StartsWith("Outfit") || r.name == "OutfitShoes") continue;
                    blk.Clear(); blk.SetColor("_Color", r.name == "OutfitLegs" ? legs : c); blk.SetFloat("_Glossiness", 0.3f); r.SetPropertyBlock(blk);
                }
            }
            if (bride != null) { Paint(bride, new Color(0.97f, 0.96f, 0.93f), new Color(0.97f, 0.96f, 0.93f)); walkers.Add((bride.transform, new Vector2(-0.35f, 0f))); Bride = bride.transform; }
            if (groom != null) { Paint(groom, new Color(0.08f, 0.08f, 0.1f), new Color(0.08f, 0.08f, 0.1f)); walkers.Add((groom.transform, new Vector2(0.35f, 0f))); }
            var rnd = new System.Random(seed);
            for (int i = 0; i < 10; i++)
            {
                var go = i % 4 == 3 ? cv.MakeChildExtra(seed + 300 + i, era, party.transform) : cv.MakeExtra(seed + 300 + i, era, party.transform);
                if (go == null) continue;
                walkers.Add((go.transform, new Vector2(((i % 3) - 1) * 0.9f + (float)rnd.NextDouble() * 0.2f, -1.6f - (i / 3) * 1.1f)));
            }
            foreach (var (t, _) in walkers) cv.PlayExtra(t.gameObject, "Walk_Loop", (float)rnd.NextDouble(), 0.85f);
            party.SetActive(false);
        }

        void Update()
        {
            check -= Time.unscaledDeltaTime;
            if (check <= 0f)
            {
                check = 2f;
                var w = EvolutionGame.Instance != null && EvolutionGame.Instance.Sim != null ? EvolutionGame.Instance.Sim.world : null;
                bool on = TestOn || w != null && w.Day % 7 == 5 && CityView.HourNow >= 11f && CityView.HourNow < 13f && !CityView.RainingNow;
                if (party != null && party.activeSelf != on) party.SetActive(on);
            }
            if (party == null || !party.activeSelf) return;
            float len = Vector3.Distance(a, b);
            if (len < 1f) return;
            u += dir * 0.95f * Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f) / len;
            if (u > 1f) { u = 1f; dir = -1f; } else if (u < 0f) { u = 0f; dir = 1f; }
            Vector3 fwd = (b - a).normalized * dir, side = Vector3.Cross(Vector3.up, fwd);
            Vector3 lead = Vector3.Lerp(a, b, u);
            var g = EvolutionGame.Instance;
            foreach (var (t, slot) in walkers)
            {
                if (t == null) continue;
                var p = lead + side * slot.x + fwd * slot.y;
                if (g != null && g.Sim != null) p.y = g.Sim.world.HeightAt(new Vec2(p.x, p.z)) + 0.16f;
                t.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));
            }
        }
    }
}

namespace Evolution.Game
{
    /// <summary>
    /// The works' shift: on weekday mornings (06:30–07:45) a stream of workers in overalls walks from the town to the
    /// works gate, and at the end of the day (16:45–18:00) back again, slower. Each walker keeps their own place in the
    /// stream, worked out from the clock, so the stream is right whatever the game speed.
    /// </summary>
    public class ShiftWorkers : MonoBehaviour
    {
        public Vector3 gate, town;
        public static bool TestMorning;
        public static Transform FirstWalker;
        readonly List<(Transform t, float offset, float lane)> walkers = new List<(Transform, float, float)>();

        public void Build(CreatureView cv, int era, int seed)
        {
            var rnd = new System.Random(seed);
            var blk = new MaterialPropertyBlock();
            Color[] overalls = { new Color(0.15f, 0.22f, 0.38f), new Color(0.3f, 0.3f, 0.32f), new Color(0.22f, 0.26f, 0.2f) };
            for (int i = 0; i < 12; i++)
            {
                var go = cv.MakeExtra(seed + i * 11, era, transform);
                if (go == null) continue;
                var c = overalls[rnd.Next(overalls.Length)];
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.name == "OutfitTop" || r.name == "OutfitLegs" || r.name == "OutfitSkirt") { blk.Clear(); blk.SetColor("_Color", c); r.SetPropertyBlock(blk); }
                foreach (var tr in go.GetComponentsInChildren<Transform>(true)) if (tr.name == "Umbrella" || tr.name == "Hat") tr.gameObject.SetActive(false);
                cv.PlayExtra(go, "Walk_Loop", (float)rnd.NextDouble(), 0.95f);
                go.SetActive(false);
                walkers.Add((go.transform, i / 12f * 0.55f + (float)rnd.NextDouble() * 0.05f, ((float)rnd.NextDouble() - 0.5f) * 1.6f));
                if (FirstWalker == null) FirstWalker = go.transform;
            }
        }

        void Update()
        {
            var g = EvolutionGame.Instance; if (g == null || g.Sim == null) return;
            var w = g.Sim.world;
            float h = CityView.HourNow; bool weekday = w.Day % 7 < 5;
            // 0..1 through the window; walkers set off one after another and take 45% of the window each
            float morning = TestMorning ? 0.3f : weekday ? Mathf.InverseLerp(6.5f, 7.75f, h) : -1f;
            float evening = !TestMorning && weekday ? Mathf.InverseLerp(16.75f, 18f, h) : -1f;
            bool toWork = morning > 0f && morning < 1f, home = evening > 0f && evening < 1f;
            Vector3 fwd = (gate - town); fwd.y = 0f; float len = fwd.magnitude; if (len < 1f) return; fwd /= len;
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            foreach (var (t, offset, lane) in walkers)
            {
                if (t == null) continue;
                float k = toWork ? (morning - offset) / 0.45f : home ? (evening - offset) / 0.45f : -1f;
                bool on = k > 0f && k < 1f;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 p = toWork ? Vector3.Lerp(town, gate, k) : Vector3.Lerp(gate, town, k);
                p += side * lane;
                p.y = w.HeightAt(new Vec2(p.x, p.z)) + 0.16f;
                t.SetPositionAndRotation(p, Quaternion.LookRotation(toWork ? fwd : -fwd));
            }
        }
    }

    /// <summary>
    /// A football ground on the edge of a modern town: the pitch with its lines and goals, stands on all four sides that
    /// fill with a crowd on match days (Sunday 15:00–17:00, Wednesday evening 19:30–21:30 under the floodlights), and
    /// two teams of eleven chasing the ball.
    /// </summary>
    public class Stadium : MonoBehaviour
    {
        public static Stadium Any;
        public static bool TestMatch;
        GameObject crowd, players, lights; Transform ball;
        readonly List<(Transform t, Vector3 home, int team)> team = new List<(Transform, Vector3, int)>();
        Vector3 ballTarget; float ballTimer, check;
        const float PL = 100f, PW = 64f;

        public static Stadium Build(Transform root, World world, Vec2 centre, float reach, int era, int seed)
        {
            // a level, dry rectangle just outside the town
            float best = float.MaxValue; Vec2 bc = default; float byaw = 0f;
            for (int ai = 0; ai < 24; ai++)
            {
                float a = ai / 24f * Mathf.PI * 2f; var outw = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                for (float r = reach + 80f; r < reach + 700f; r += 30f)
                {
                    var c = centre + outw * r; var along = new Vec2(-outw.y, outw.x);
                    float lo = float.MaxValue, hi = float.MinValue; bool ok = true;
                    for (int i = -3; i <= 3 && ok; i++)
                        for (int j = -2; j <= 2; j++)
                        {
                            var q = c + along * (i * 23f) + outw * (j * 21f);
                            if (world.IsWaterAt(q) || Vec2.Dist(q, centre) < reach + 30f || Railway.NearAny(q, 16f)) { ok = false; break; }
                            float hgt = world.HeightAt(q); lo = Mathf.Min(lo, hgt); hi = Mathf.Max(hi, hgt);
                        }
                    if (ok && hi - lo < best) { best = hi - lo; bc = c; byaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg; }
                }
            }
            if (best > 10f) return null;
            var go = new GameObject("Stadium"); go.transform.SetParent(root, false);
            float y = float.MinValue;
            for (int i = -3; i <= 3; i++) for (int j = -2; j <= 2; j++) y = Mathf.Max(y, world.HeightAt(bc + new Vec2(i * 23f, j * 21f)));      // level at the highest corner, on a plinth
            go.transform.SetPositionAndRotation(new Vector3(bc.x, y, bc.y), Quaternion.Euler(0f, byaw, 0f));
            var st = go.AddComponent<Stadium>();
            st.Lay(era, seed);
            EvolutionGame.Instance?.WorldView?.ClearPlot(bc, 85f);      // no trees or ferns growing through the pitch and stands (felled in the world too)
            Any = st;
            return st;
        }

        static Material M(Color c, float gloss = 0.1f) { var m = new Material(Shader.Find("Standard")) { color = c, enableInstancing = true }; m.SetFloat("_Glossiness", gloss); return m; }
        static GameObject P(Transform p, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, float pitch = 0f)
        {
            var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static Texture2D crowdTex;
        static Material CrowdMat()
        {
            if (crowdTex == null)
            {
                const int N = 256; crowdTex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var r = new System.Random(3); var px = new Color[N * N];
                Color[] shirts = { new Color(0.8f, 0.1f, 0.1f), new Color(0.1f, 0.2f, 0.6f), new Color(0.9f, 0.9f, 0.9f), new Color(0.15f, 0.15f, 0.15f), new Color(0.9f, 0.75f, 0.2f), new Color(0.3f, 0.5f, 0.3f) };
                for (int yy = 0; yy < N; yy++)
                    for (int x = 0; x < N; x++)
                    {
                        // rows of heads over shirts: every 8 px a row, every 4 px a person
                        int row = yy % 8, seat = x / 4;
                        var rr = new System.Random(seat * 131 + (yy / 8) * 977);
                        Color shirt = shirts[rr.Next(shirts.Length)], skin = new[] { new Color(0.85f, 0.65f, 0.5f), new Color(0.55f, 0.38f, 0.26f), new Color(0.3f, 0.2f, 0.14f) }[rr.Next(3)];
                        px[yy * N + x] = row < 3 ? new Color(0.35f, 0.35f, 0.37f) : row < 5 ? shirt : row < 7 && x % 4 > 0 && x % 4 < 3 ? skin : shirt * 0.8f;
                    }
                crowdTex.SetPixels(px); crowdTex.Apply(true);
            }
            var m = new Material(Shader.Find("Standard")) { mainTexture = crowdTex, mainTextureScale = new Vector2(12f, 3f) };
            m.SetFloat("_Glossiness", 0.05f);
            return m;
        }

        /// <summary>A striped texture along v: n bands alternating a and b with a little grain, for mown grass and seat rows.</summary>
        static Texture2D Bands(int n, Color a, Color b, float grain, int seed)
        {
            const int W = 32, H = 256; var tx = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var r = new System.Random(seed); var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int band = y * n / H; Color c = band % 2 == 0 ? a : b;
                    px[y * W + x] = c * (1f - grain + (float)r.NextDouble() * grain * 2f);
                }
            tx.SetPixels(px); tx.Apply(true); return tx;
        }

        void Lay(int era, int seed)
        {
            var t = transform;
            // mown in stripes across the pitch, the deep matte green of a kept lawn (not a flat bright green)
            var grass = M(Color.white, 0.04f);
            grass.mainTexture = Bands(2, new Color(0.17f, 0.33f, 0.12f), new Color(0.22f, 0.4f, 0.15f), 0.06f, seed);
            grass.mainTextureScale = new Vector2(1f, 9f);
            var line = M(new Color(0.88f, 0.88f, 0.86f), 0.05f);
            var concrete = M(new Color(0.42f, 0.41f, 0.39f), 0.04f);
            var paving = M(new Color(0.24f, 0.235f, 0.23f), 0.04f);
            var roofSheet = M(new Color(0.26f, 0.28f, 0.31f), 0.35f);      // profiled steel sheet over the long stands
            // rows of red seats with dark steps between them
            var seats = M(Color.white, 0.2f);
            seats.mainTexture = Bands(2, new Color(0.55f, 0.1f, 0.1f), new Color(0.2f, 0.19f, 0.19f), 0.05f, seed + 1);
            seats.mainTextureScale = new Vector2(1f, 14f);
            P(t, PrimitiveType.Cube, grass, new Vector3(0f, 0.05f, 0f), new Vector3(PW + 10f, 0.2f, PL + 12f));
            P(t, PrimitiveType.Cube, paving, new Vector3(0f, -0.02f, 0f), new Vector3(PW + 46f, 0.1f, PL + 44f));         // concourse paving round the stands
            P(t, PrimitiveType.Cube, M(new Color(0.3f, 0.27f, 0.22f), 0.02f), new Vector3(0f, -5.12f, 0f), new Vector3(PW + 46f, 10f, PL + 44f));      // the ground made level under it: an earth bank
            // lines: touchlines, goal lines, halfway line, centre circle (a thin ring of segments), the boxes
            foreach (float sx in new[] { -1f, 1f }) P(t, PrimitiveType.Cube, line, new Vector3(sx * PW / 2, 0.16f, 0f), new Vector3(0.15f, 0.02f, PL));
            foreach (float sz in new[] { -1f, 1f })
            {
                P(t, PrimitiveType.Cube, line, new Vector3(0f, 0.16f, sz * PL / 2), new Vector3(PW, 0.02f, 0.15f));
                P(t, PrimitiveType.Cube, line, new Vector3(0f, 0.16f, sz * (PL / 2 - 16.5f)), new Vector3(40f, 0.02f, 0.15f));
                foreach (float bx in new[] { -1f, 1f }) P(t, PrimitiveType.Cube, line, new Vector3(bx * 20f, 0.16f, sz * (PL / 2 - 8.25f)), new Vector3(0.15f, 0.02f, 16.5f));
                // the goal: posts and crossbar
                foreach (float gx in new[] { -1f, 1f }) P(t, PrimitiveType.Cylinder, line, new Vector3(gx * 3.66f, 1.22f, sz * PL / 2), new Vector3(0.12f, 1.22f, 0.12f));
                var bar = P(t, PrimitiveType.Cylinder, line, new Vector3(0f, 2.44f, sz * PL / 2), new Vector3(0.12f, 3.66f, 0.12f)); bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            P(t, PrimitiveType.Cube, line, new Vector3(0f, 0.16f, 0f), new Vector3(PW, 0.02f, 0.15f));
            for (int k = 0; k < 32; k++)
            {
                float a = k / 32f * Mathf.PI * 2f;
                var seg = P(t, PrimitiveType.Cube, line, new Vector3(Mathf.Cos(a) * 9.15f, 0.16f, Mathf.Sin(a) * 9.15f), new Vector3(0.15f, 0.02f, 1.85f));
                seg.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            // the stands: four banks of terraces, empty seats or the crowd
            crowd = new GameObject("Crowd"); crowd.transform.SetParent(t, false);
            var cm = CrowdMat();
            for (int s = 0; s < 4; s++)
            {
                bool longSide = s < 2; float sign = s % 2 == 0 ? 1f : -1f;
                float len = longSide ? PL + 10f : PW + 10f, dist = (longSide ? PW / 2 : PL / 2) + 8f;
                var bank = new GameObject("Stand"); bank.transform.SetParent(t, false);
                bank.transform.localRotation = Quaternion.Euler(0f, longSide ? (sign > 0 ? 90f : -90f) : (sign > 0 ? 0f : 180f), 0f);
                bank.transform.localPosition = longSide ? new Vector3(sign * dist, 0f, 0f) : new Vector3(0f, 0f, sign * dist);
                // a sloping bank of seats (local +z points away from the pitch), the roof over the long sides
                P(bank.transform, PrimitiveType.Cube, concrete, new Vector3(0f, 4f, 9f), new Vector3(len, 8f, 2f));
                var slope = P(bank.transform, PrimitiveType.Cube, seats, new Vector3(0f, 4f, 4.5f), new Vector3(len, 0.4f, 11f), -36f);
                var full = P(crowd.transform, PrimitiveType.Quad, cm, Vector3.zero, Vector3.one);
                full.transform.SetParent(bank.transform, false);
                full.transform.localPosition = new Vector3(0f, 4.22f, 4.35f); full.transform.localRotation = Quaternion.Euler(54f, 0f, 0f); full.transform.localScale = new Vector3(len, 10.8f, 1f);
                full.transform.SetParent(crowd.transform, true);
                if (longSide) P(bank.transform, PrimitiveType.Cube, roofSheet, new Vector3(0f, 10.5f, 4f), new Vector3(len, 0.3f, 12f), 8f);
            }
            // floodlight towers at the corners
            lights = new GameObject("Floodlights"); lights.transform.SetParent(t, false);
            var lampGlow = CityView.Glow(new Color(1f, 0.97f, 0.9f) * 3f);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var pos = new Vector3(sx * (PW / 2 + 16f), 0f, sz * (PL / 2 + 14f));
                    P(t, PrimitiveType.Cylinder, concrete, pos + new Vector3(0f, 17f, 0f), new Vector3(0.8f, 17f, 0.8f));
                    P(t, PrimitiveType.Cube, M(new Color(0.2f, 0.2f, 0.22f)), pos + new Vector3(0f, 34.5f, 0f), new Vector3(5f, 3f, 0.6f));
                    var head = P(lights.transform, PrimitiveType.Cube, lampGlow, pos + new Vector3(0f, 34.5f, 0.35f * -Mathf.Sign(sz)), new Vector3(4.6f, 2.6f, 0.1f));
                    head.transform.LookAt(t.TransformPoint(Vector3.zero));
                    var l = new GameObject("Flood").AddComponent<Light>(); l.transform.SetParent(lights.transform, false);
                    l.transform.localPosition = pos + new Vector3(0f, 34f, 0f); l.type = LightType.Spot; l.spotAngle = 80f; l.range = 140f; l.intensity = 2.2f; l.shadows = LightShadows.None;
                    l.transform.LookAt(t.TransformPoint(new Vector3(-sx * 10f, 0f, -sz * 15f)));
                }
            // the players: two teams of eleven in their colours, and the ball
            players = new GameObject("Players"); players.transform.SetParent(t, false);
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            var blk = new MaterialPropertyBlock();
            Color[] kits = { new Color(0.85f, 0.1f, 0.1f), new Color(0.95f, 0.95f, 0.95f) };
            Color[] shorts = { new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.15f, 0.45f) };
            if (cv != null)
                for (int k = 0; k < 22; k++)
                {
                    int side = k % 2; int i = k / 2;
                    var go = cv.MakeExtra(seed + k * 13, era, players.transform);
                    if (go == null) continue;
                    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (r.name == "OutfitTop") { blk.Clear(); blk.SetColor("_Color", i == 0 ? new Color(0.1f, 0.6f, 0.2f) : kits[side]); r.SetPropertyBlock(blk); }
                        if (r.name == "OutfitLegs" || r.name == "OutfitSkirt") { blk.Clear(); blk.SetColor("_Color", shorts[side]); r.SetPropertyBlock(blk); }
                    }
                    foreach (var tr in go.GetComponentsInChildren<Transform>(true)) if (tr.name == "Hat" || tr.name == "Bag" || tr.name == "Umbrella") tr.gameObject.SetActive(false);
                    // a 4-4-2 of sorts: goalkeeper, then rows
                    float z = i == 0 ? PL / 2 - 4f : i <= 4 ? PL / 2 - 20f : i <= 8 ? PL / 2 - 40f : PL / 2 - 52f;
                    float x = i == 0 ? 0f : i <= 4 ? (i - 2.5f) * 12f : i <= 8 ? (i - 6.5f) * 13f : (i - 9.5f) * 14f;
                    var home = new Vector3(x, 0f, side == 0 ? z : -z);
                    go.transform.localPosition = home;
                    cv.PlayExtra(go, "Jog_Fwd_Loop", (float)k / 22f);
                    team.Add((go.transform, home, side));
                }
            ball = P(players.transform, PrimitiveType.Sphere, M(new Color(0.95f, 0.95f, 0.95f), 0.4f), new Vector3(0f, 0.11f, 0f), Vector3.one * 0.22f).transform;
            crowd.SetActive(false); players.SetActive(false); lights.SetActive(false);
        }

        void Update()
        {
            check -= Time.unscaledDeltaTime;
            var g = EvolutionGame.Instance; if (g == null || g.Sim == null) return;
            if (check <= 0f)
            {
                check = 2f;
                var w = g.Sim.world; float h = CityView.HourNow; int d = w.Day % 7;
                bool sunday = d == 6 && h >= 15f && h < 17f, evening = d == 2 && h >= 19.5f && h < 21.5f;
                bool on = TestMatch || (sunday || evening) && !CityView.RainingNow;
                if (crowd.activeSelf != on) crowd.SetActive(on);
                if (players.activeSelf != on) players.SetActive(on);
                bool lit = on && CityView.NightNow > 0.2f;
                if (lights.activeSelf != lit) lights.SetActive(lit);
            }
            if (!players.activeSelf) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f);
            // the ball is passed to a new spot every few seconds; the nearest player of each side chases it, the rest
            // drift with the play, keeping their shape
            ballTimer -= dt;
            if (ballTimer <= 0f) { ballTimer = Random.Range(1.5f, 4f); ballTarget = new Vector3(Random.Range(-PW * 0.42f, PW * 0.42f), 0.11f, Random.Range(-PL * 0.42f, PL * 0.42f)); }
            ball.localPosition = Vector3.MoveTowards(ball.localPosition, ballTarget, 12f * dt);
            Vector3 b = ball.localPosition;
            for (int s = 0; s < 2; s++)
            {
                int chaser = -1; float cd = float.MaxValue;
                for (int i = 0; i < team.Count; i++) if (team[i].team == s && team[i].t != null) { float dd = (team[i].t.localPosition - b).sqrMagnitude; if (dd < cd) { cd = dd; chaser = i; } }
                for (int i = 0; i < team.Count; i++)
                {
                    var (t, home, side) = team[i];
                    if (side != s || t == null) continue;
                    Vector3 aim = i == chaser ? b : home + new Vector3(b.x * 0.35f, 0f, b.z * 0.45f);
                    aim.y = 0f;
                    Vector3 p = t.localPosition; p.y = 0f;
                    Vector3 to = aim - p;
                    float speed = i == chaser ? 6.5f : 3.5f;
                    if (to.sqrMagnitude > 0.5f) { p += to.normalized * Mathf.Min(to.magnitude, speed * dt); t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(to), Mathf.Clamp01(dt * 6f)); }
                    t.localPosition = new Vector3(p.x, 0.15f, p.z);
                }
            }
        }

        public Transform Ball => ball;
    }
}
