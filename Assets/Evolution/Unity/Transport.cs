using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Little shared bits for the town's rails, runway, harbour and building sites.</summary>
    static class Kit
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        public static Material Mat(string name, Color c, float gloss = 0.15f, float metal = 0f)
        {
            string key = $"{name}|{c}|{gloss}|{metal}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Standard")) { name = name, color = c, enableInstancing = true };
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            cache[key] = m; return m;
        }
        public static GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
        /// <summary>A thin bar from a to b (local space): girders, struts, cables.</summary>
        public static GameObject Bar(Transform parent, Material m, Vector3 a, Vector3 b, float thick)
        {
            var go = Part(parent, PrimitiveType.Cube, m, (a + b) * 0.5f, new Vector3(thick, thick, Mathf.Max(0.01f, (b - a).magnitude)));
            if ((b - a).sqrMagnitude > 1e-6f) go.transform.localRotation = Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
            return go;
        }
        /// <summary>A lattice mast (crane towers, launch towers): four corner posts with crossed bracing at each level.</summary>
        public static void Lattice(Transform parent, Material m, Vector3 foot, float width, float height, float bay, float post)
        {
            float w = width * 0.5f;
            var c = new[] { new Vector3(-w, 0, -w), new Vector3(w, 0, -w), new Vector3(w, 0, w), new Vector3(-w, 0, w) };
            for (int k = 0; k < 4; k++) Part(parent, PrimitiveType.Cube, m, foot + c[k] + Vector3.up * height * 0.5f, new Vector3(post, height, post));
            for (float y = 0f; y + bay <= height + 0.01f; y += bay)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 a = foot + c[k] + Vector3.up * y, b = foot + c[(k + 1) % 4] + Vector3.up * (y + bay);
                    Bar(parent, m, a, b, post * 0.45f);
                    Bar(parent, m, foot + c[k] + Vector3.up * (y + bay), foot + c[(k + 1) % 4] + Vector3.up * (y + bay), post * 0.5f);
                }
        }
        public static float Dt => Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
    }

    /// <summary>
    /// The town's railway: a loop of ballast, sleepers and two steel rails laid round the edge of the streets, with a
    /// station, and a train going round it: a puffing steam engine and its carriages in the age of steam, a sleek
    /// electric train under overhead wires from the modern age on. It slows into the station and waits there a while.
    /// </summary>
    public class Railway : MonoBehaviour
    {
        readonly List<Vector3> track = new List<Vector3>();
        readonly List<float> dist = new List<float>();
        float length, s, v, wait, stationAt;
        bool electric;
        readonly List<Transform> cars = new List<Transform>();
        readonly List<float> carLen = new List<float>();
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Transform> rods = new List<Transform>();
        ParticleSystem smoke; AudioSource chuff;
        float maxV, wheelAngle;
        public static Railway Any; public static bool TestHold;
        static readonly Dictionary<int, Railway> byTribe = new Dictionary<int, Railway>();
        public static Railway For(int tribe) => byTribe.TryGetValue(tribe, out var r) && r != null ? r : null;
        public Transform Engine => cars.Count > 0 ? cars[0] : null;

        /// <summary>Big things put up round a town before its railway (the power station): the line keeps clear of them.</summary>
        public static readonly Dictionary<int, List<(Vec2 c, float r)>> Avoid = new Dictionary<int, List<(Vec2, float)>>();
        /// <summary>Other straight lines laid over the ground (the early line from the camp down to the landing).</summary>
        public static readonly List<List<Vector3>> Lines = new List<List<Vector3>>();
        readonly List<bool> under = new List<bool>();
        Vector2 bmin, bmax;
        public int UnderPoints { get { int k = 0; foreach (var b in under) if (b) k++; return k; } }
        public static int Portals, Bumped;

        /// <summary>Is any railway (on the surface) within r of this spot? Scenes, building sites, the stadium and the
        /// airfield use it so nothing is put up across the rails.</summary>
        public static bool NearAny(Vec2 q, float r)
        {
            float rr = r * r;
            foreach (var rw in byTribe.Values)
            {
                if (rw == null || rw.track.Count < 2) continue;
                if (q.x < rw.bmin.x - r || q.x > rw.bmax.x + r || q.y < rw.bmin.y - r || q.y > rw.bmax.y + r) continue;
                for (int i = 1; i < rw.track.Count; i++)
                {
                    if (rw.under.Count >= i && rw.under[i - 1] && rw.under[Mathf.Min(i, rw.under.Count - 1)]) continue;
                    if (SegSqr(q, rw.track[i - 1], rw.track[i]) < rr) return true;
                }
            }
            foreach (var l in Lines) for (int i = 1; i < l.Count; i++) if (SegSqr(q, l[i - 1], l[i]) < rr) return true;
            return false;
        }
        static float SegSqr(Vec2 q, Vector3 a3, Vector3 b3)
        {
            float ax = a3.x, az = a3.z, bx = b3.x - ax, bz = b3.z - az, px = q.x - ax, pz = q.y - az;
            float L = bx * bx + bz * bz; float u = L > 0.0001f ? Mathf.Clamp01((px * bx + pz * bz) / L) : 0f;
            float dx = px - bx * u, dz = pz - bz * u; return dx * dx + dz * dz;
        }

        public static Railway Build(Transform root, World world, Vec2 centre, float radius, Era era, int seed, int tribe = -1)
        {
            int n = Mathf.Max(48, Mathf.CeilToInt(Mathf.PI * 2f * radius / 6f));
            var pts = new List<Vector3>(); int wet = 0;
            var rnd = new System.Random(seed);
            float ph = (float)rnd.NextDouble() * 6f;
            // what the line must not run through: every town's streets and the houses along them, big buildings put up
            // round the town, and the old houses and workshops out in the country
            var streets = new List<Vec2>();
            foreach (var kv in CityView.Layout)
                foreach (var ln in kv.Value.lines)
                    for (int i = 0; i < ln.Count; i++)
                    {
                        streets.Add(new Vec2(ln[i].x, ln[i].z));
                        if (i > 0) { var a = ln[i - 1]; var b = ln[i]; float L = Vector3.Distance(a, b); for (float d = 8f; d < L; d += 8f) { var m = Vector3.Lerp(a, b, d / L); streets.Add(new Vec2(m.x, m.z)); } }
                    }
            var big = new List<(Vec2 c, float r)>();
            foreach (var kv in Avoid) big.AddRange(kv.Value);
            foreach (var st in world.structures)
                if (st.kind != StructureKind.Grave && st.kind != StructureKind.Painting && st.kind != StructureKind.Cave) big.Add((st.pos, st.kind == StructureKind.Factory || st.kind == StructureKind.Longhouse ? 12f : 8f));
            bool Blocked(Vec2 q)
            {
                foreach (var sp in streets) if (Vec2.SqrDist(sp, q) < 19f * 19f) return true;
                foreach (var (c, r) in big) if (Vec2.SqrDist(c, q) < r * r) return true;
                return false;
            }
            bool Wet(Vec2 q, Vec2 dir2) => world.IsWaterAt(q) || world.IsWaterAt(q + dir2 * 8f);
            // round the town, pulled in wherever the sea or a lake comes close (the wobble only ever goes outwards:
            // inwards it once brought the line into the outer houses)
            var rs = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float r = radius * (1.03f + 0.03f * Mathf.Sin(a * 2f + ph));
                var dir2 = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                while (r > radius * 0.55f && Wet(centre + dir2 * r, dir2)) r -= 6f;
                rs[i] = r;
            }
            for (int pass = 0; pass < 6; pass++)
            {
                var nr = new float[n];
                for (int i = 0; i < n; i++) nr[i] = Mathf.Min(rs[i], (rs[(i + n - 1) % n] + rs[i] * 2f + rs[(i + 1) % n]) * 0.25f);
                rs = nr;
            }
            // round anything in the way: the nearest clear radius, in or out, then the neighbours eased towards it
            for (int round = 0; round < 4; round++)
            {
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f; var dir2 = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                    if (!Blocked(centre + dir2 * rs[i])) continue;
                    for (float k = 6f; k <= 150f; k += 6f)
                    {
                        float ro = rs[i] + k, ri = rs[i] - k; bool found = false;
                        foreach (float r2 in new[] { ro, ri })
                        {
                            if (r2 < radius * 0.5f) continue;
                            var q = centre + dir2 * r2;
                            if (Wet(q, dir2) || Blocked(q)) continue;
                            float was = rs[i]; rs[i] = r2;
                            for (int j = 1; j <= 5; j++)
                            {
                                float w = 1f - j / 6f;
                                int a1 = (i + j) % n, a2 = (i - j + n) % n;
                                rs[a1] = Mathf.Lerp(rs[a1], r2, w * (Mathf.Abs(r2 - rs[a1]) > Mathf.Abs(r2 - was) ? 0.9f : 0.5f));
                                rs[a2] = Mathf.Lerp(rs[a2], r2, w * (Mathf.Abs(r2 - rs[a2]) > Mathf.Abs(r2 - was) ? 0.9f : 0.5f));
                            }
                            found = moved = true; Bumped++; break;
                        }
                        if (found) break;
                    }
                }
                if (!moved) break;
            }
            var block = new bool[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var q = centre + new Vec2(Mathf.Cos(a) * rs[i], Mathf.Sin(a) * rs[i]);
                if (world.IsWaterAt(q)) wet++;
                block[i] = Blocked(q);
                pts.Add(new Vector3(q.x, Mathf.Max(world.HeightAt(q), World.SeaLevel + 1.2f), q.y));
            }
            if (wet > n / 20) return null;
            // easy gradients: smooth the levels, then never bury the rails
            var hs = new float[n];
            for (int i = 0; i < n; i++) hs[i] = pts[i].y;
            for (int pass = 0; pass < 12; pass++)
            {
                var nh = new float[n];
                for (int i = 0; i < n; i++) nh[i] = (hs[(i + n - 1) % n] + hs[i] * 2f + hs[(i + 1) % n]) * 0.25f;
                hs = nh;
            }
            // where nothing else worked (the sea on one side, houses on the other) the line goes under ground: a tunnel
            // 8 m down under the houses, eased in and out over about 60 m, with a portal at each end
            var depth = new float[n]; bool anyUnder = false;
            for (int i = 0; i < n; i++) if (block[i]) { anyUnder = true; for (int j = -2; j <= 2; j++) depth[(i + j + n) % n] = 8f; }
            if (anyUnder)
                for (int pass = 0; pass < 10; pass++)
                {
                    var nd = new float[n];
                    for (int i = 0; i < n; i++) nd[i] = Mathf.Max(depth[i], (depth[(i + n - 1) % n] + depth[(i + 1) % n]) * 0.5f - 0.8f);
                    depth = nd;
                }
            for (int i = 0; i < n; i++) { var p = pts[i]; p.y = Mathf.Max(hs[i], p.y) + 0.25f - depth[i]; pts[i] = p; }

            var go = new GameObject("Railway"); go.transform.SetParent(root, false);
            var rw = go.AddComponent<Railway>();
            rw.electric = era >= Era.Modern;
            rw.Lay(pts, world, depth);
            rw.MakeTrain(era, seed);
            Any = rw; if (tribe >= 0) byTribe[tribe] = rw;
            return rw;
        }

        void Lay(List<Vector3> pts, World world, float[] depth)
        {
            track.AddRange(pts); track.Add(pts[0]);
            for (int i = 0; i < pts.Count; i++) under.Add(depth[i] > 3.5f); under.Add(depth[0] > 3.5f);
            bmin = new Vector2(float.MaxValue, float.MaxValue); bmax = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in pts) { bmin = Vector2.Min(bmin, new Vector2(p.x, p.z)); bmax = Vector2.Max(bmax, new Vector2(p.x, p.z)); }
            dist.Add(0f);
            for (int i = 1; i < track.Count; i++) dist.Add(dist[i - 1] + (track[i] - track[i - 1]).magnitude);
            length = dist[dist.Count - 1];
            var wv = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
            if (wv != null) for (float d = 0f; d < length; d += 5f) { var p = At(d, out _); if (!Under(d)) wv.ClearArea(new Vec2(p.x, p.z), 3.2f); }
            // old houses and huts still standing right on the line are hidden (the new ones check before they go up)
            if (wv != null) wv.HideNearRails();
            // tunnel portals: a stone face with a dark mouth where the line goes under, and a bank of earth over the slope
            var portalM = Kit.Mat("Portal", new Color(0.55f, 0.52f, 0.47f), 0.1f);
            var mouthM = Kit.Mat("TunnelMouth", new Color(0.01f, 0.01f, 0.012f), 0f);
            var bankM = Kit.Mat("Bank", new Color(0.3f, 0.36f, 0.2f), 0.05f);
            for (int i = 0; i + 1 < track.Count; i++)
            {
                float d0 = depth[i % depth.Length], d1 = depth[(i + 1) % depth.Length];
                bool inn = d0 <= 0.6f && d1 > 0.6f, outn = d0 > 0.6f && d1 <= 0.6f;
                if (!inn && !outn) continue;
                var a = track[i]; var b = track[i + 1]; var f = (b - a); f.y = 0f; f.Normalize();
                if (outn) f = -f;      // f always points into the tunnel
                var at = inn ? a : b; var g = new Vector3(at.x, world.HeightAt(new Vec2(at.x, at.z)), at.z);
                Portals++;
                var po = new GameObject("Tunnel portal").transform; po.SetParent(transform, false);
                po.SetPositionAndRotation(g, Quaternion.LookRotation(f));
                foreach (float x in new[] { -1f, 1f }) Kit.Part(po, PrimitiveType.Cube, portalM, new Vector3(x * 4.15f, 3.2f, 1.5f), new Vector3(2.7f, 7.6f, 1.2f));
                Kit.Part(po, PrimitiveType.Cube, portalM, new Vector3(0, 6.3f, 1.5f), new Vector3(5.7f, 2.2f, 1.2f));
                Kit.Part(po, PrimitiveType.Cube, portalM, new Vector3(0, 7.4f, 1.3f), new Vector3(12f, 0.5f, 1.6f));
                Kit.Part(po, PrimitiveType.Cube, mouthM, new Vector3(0, 2.2f, 7f), new Vector3(5.6f, 5.6f, 11f), default, false);
                foreach (float x in new[] { -1f, 1f }) Kit.Part(po, PrimitiveType.Cube, portalM, new Vector3(x * 7.5f, 1.6f, -2f), new Vector3(0.9f, 3.2f, 7f), new Vector3(0, x * 18f, 0));
                Kit.Part(po, PrimitiveType.Sphere, bankM, new Vector3(0, 0.3f, 16f), new Vector3(26f, 14f, 32f));
            }

            // one mesh: ballast bed, sleepers every 65 cm, two rails 1.435 m apart
            var vb = new List<Vector3>(); var ib = new List<int>(); var vs = new List<Vector3>(); var isl = new List<int>(); var vr = new List<Vector3>(); var ir = new List<int>();
            void Box(List<Vector3> V, List<int> I, Vector3 c, Vector3 f, Vector3 r, Vector3 u)
            {
                int b = V.Count;
                for (int k = 0; k < 8; k++) V.Add(c + ((k & 1) == 0 ? -r : r) + ((k & 2) == 0 ? -u : u) + ((k & 4) == 0 ? -f : f));
                int[] q = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5 };
                for (int k = 0; k < 6; k++) { I.Add(b + q[k * 4]); I.Add(b + q[k * 4 + 1]); I.Add(b + q[k * 4 + 2]); I.Add(b + q[k * 4]); I.Add(b + q[k * 4 + 2]); I.Add(b + q[k * 4 + 3]); }
            }
            Vector3 o = track[0];
            for (float d = 0f; d < length; d += 0.65f)
            {
                var p = At(d, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                Box(vs, isl, p - o + Vector3.up * 0.06f, f * 0.11f, r * 1.25f, Vector3.up * 0.07f);
            }
            for (float d = 0f; d < length; d += 3f)
            {
                var p = At(d + 1.5f, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                Box(vb, ib, p - o + Vector3.down * 0.25f, f * 1.55f, r * 1.75f, Vector3.up * 0.28f);
                foreach (float side in new[] { -0.7175f, 0.7175f })
                    Box(vr, ir, p - o + r * side + Vector3.up * 0.2f, f * 1.52f, r * 0.035f, Vector3.up * 0.07f);
            }
            Mesh M(List<Vector3> V, List<int> I, string nm)
            {
                var m = new Mesh { name = nm, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(V); m.SetTriangles(I, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
            }
            var line = new GameObject("Track"); line.transform.SetParent(transform, false); line.transform.position = o;
            foreach (var (V, I, nm, mat) in new[] {
                (vb, ib, "Ballast", Kit.Mat("Ballast", new Color(0.36f, 0.34f, 0.31f), 0.05f)),
                (vs, isl, "Sleepers", Kit.Mat("Sleeper", new Color(0.24f, 0.18f, 0.13f), 0.08f)),
                (vr, ir, "Rails", Kit.Mat("Rail", new Color(0.55f, 0.53f, 0.5f), 0.7f, 0.9f)) })
            {
                var part = new GameObject(nm); part.transform.SetParent(line.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = M(V, I, nm);
                var mr = part.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = nm == "Ballast" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }

            // the station: a platform, a canopy on posts, a lamp or two
            stationAt = length * 0.25f;
            {
                float bestBend = float.MaxValue;
                for (float d = 0f; d < length; d += 10f)
                {
                    bool ok = true;
                    for (float e = -45f; e <= 45f && ok; e += 15f) if (Under(d + e)) ok = false;
                    if (!ok) continue;
                    var p0 = At(d, out var f0); var r0 = Vector3.Cross(Vector3.up, f0).normalized;
                    var hq = p0 + r0 * 9f;
                    bool hit = false;
                    foreach (var kv in CityView.Layout) foreach (var ln in kv.Value.lines) foreach (var lp in ln) if ((new Vector2(lp.x - hq.x, lp.z - hq.z)).sqrMagnitude < 16f * 16f) { hit = true; break; }
                    // how far the track strays from the platform's straight line over its length (it must stay clear of it)
                    float bend = 0f;
                    for (float e = -35f; e <= 35f; e += 7f) { var pe = At(d + e, out _); bend = Mathf.Max(bend, Vector3.Dot(pe - p0, r0)); }
                    float score = bend + (hit ? 100f : 0f) + (world.IsWaterAt(new Vec2(hq.x, hq.z)) ? 100f : 0f);
                    if (score < bestBend) { bestBend = score; stationAt = d; }
                }
            }
            {
                var p = At(stationAt, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                var st = new GameObject("Station"); st.transform.SetParent(transform, false);
                st.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f));
                var stone = Kit.Mat("Platform", new Color(0.62f, 0.6f, 0.56f), 0.1f);
                Kit.Part(st.transform, PrimitiveType.Cube, stone, new Vector3(3.6f, 0.2f, 0f), new Vector3(4.2f, 0.9f, 70f));
                var roof = Kit.Mat("Canopy", electric ? new Color(0.3f, 0.33f, 0.36f) : new Color(0.35f, 0.18f, 0.12f), 0.3f, electric ? 0.5f : 0f);
                for (int k = -3; k <= 3; k++) Kit.Part(st.transform, PrimitiveType.Cylinder, Kit.Mat("Post", new Color(0.15f, 0.2f, 0.17f), 0.4f, 0.5f), new Vector3(4.2f, 2.2f, k * 9f), new Vector3(0.18f, 1.6f, 0.18f));
                Kit.Part(st.transform, PrimitiveType.Cube, roof, new Vector3(3.6f, 3.9f, 0f), new Vector3(4.8f, 0.18f, 60f), new Vector3(0f, 0f, -6f));
                Kit.Part(st.transform, PrimitiveType.Cube, Kit.Mat("StationHouse", new Color(0.62f, 0.45f, 0.35f), 0.1f), new Vector3(9f, 2.4f, 0f), new Vector3(6f, 4.8f, 16f));
                Kit.Part(st.transform, PrimitiveType.Cube, Kit.Mat("Slate", new Color(0.22f, 0.24f, 0.27f), 0.2f), new Vector3(9f, 5.2f, 0f), new Vector3(6.6f, 0.6f, 17f));
            }
            // overhead wires on masts for the electric line
            if (electric)
            {
                var mastM = Kit.Mat("Mast", new Color(0.45f, 0.47f, 0.48f), 0.4f, 0.7f);
                var wireM = Kit.Mat("Wire", new Color(0.12f, 0.1f, 0.08f), 0.4f, 0.8f);
                var wires = new GameObject("Overhead"); wires.transform.SetParent(transform, false);
                Vector3 last = default; bool has = false;
                for (float d = 0f; d < length; d += 40f)
                {
                    var p = At(d, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                    if (Under(d) || Under(d + 40f)) { has = false; continue; }
                    var foot = p + r * 2.6f;
                    Kit.Bar(wires.transform, mastM, foot, foot + Vector3.up * 6.4f, 0.22f);
                    Kit.Bar(wires.transform, mastM, foot + Vector3.up * 6.1f, p + Vector3.up * 6.1f, 0.1f);
                    var wp = p + Vector3.up * 5.6f;
                    if (has) Kit.Bar(wires.transform, wireM, last, wp, 0.025f);
                    last = wp; has = true;
                }
                if (has && !Under(0f)) Kit.Bar(wires.transform, wireM, last, At(0f, out _) + Vector3.up * 5.6f, 0.025f);
            }
        }

        /// <summary>Is the track under ground (in the tunnel) this far round it?</summary>
        public bool Under(float d)
        {
            if (under.Count == 0) return false;
            d = Mathf.Repeat(d, length);
            int lo = 0, hi = dist.Count - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (dist[mid] <= d) lo = mid; else hi = mid; }
            return under[lo] && under[Mathf.Min(hi, under.Count - 1)];
        }

        /// <summary>The point of the track a given distance round it, and the way it runs there.</summary>
        public Vector3 At(float d, out Vector3 fwd)
        {
            d = Mathf.Repeat(d, length);
            int lo = 0, hi = dist.Count - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (dist[mid] <= d) lo = mid; else hi = mid; }
            float u = (d - dist[lo]) / Mathf.Max(0.001f, dist[hi] - dist[lo]);
            fwd = (track[hi] - track[lo]).normalized;
            return Vector3.Lerp(track[lo], track[hi], u);
        }

        void MakeTrain(Era era, int seed)
        {
            var rnd = new System.Random(seed);
            var dark = Kit.Mat("LocoBlack", new Color(0.06f, 0.06f, 0.07f), 0.45f, 0.4f);
            var red = Kit.Mat("LocoRed", new Color(0.45f, 0.06f, 0.05f), 0.4f);
            var brass = Kit.Mat("Brass", new Color(0.75f, 0.58f, 0.25f), 0.7f, 0.9f);
            var steel = Kit.Mat("RodSteel", new Color(0.6f, 0.6f, 0.62f), 0.7f, 0.9f);
            var glass = Kit.Mat("TrainGlass", new Color(0.08f, 0.1f, 0.12f), 0.9f);
            Color livery = electric ? new[] { new Color(0.85f, 0.85f, 0.82f), new Color(0.75f, 0.12f, 0.1f), new Color(0.15f, 0.3f, 0.55f) }[rnd.Next(3)]
                                    : new[] { new Color(0.32f, 0.12f, 0.08f), new Color(0.12f, 0.25f, 0.16f) }[rnd.Next(2)];
            var body = Kit.Mat("Carriage", livery, 0.45f);
            var stripe = Kit.Mat("Stripe", electric ? new Color(0.2f, 0.22f, 0.25f) : new Color(0.75f, 0.62f, 0.35f), 0.4f);
            var roofM = Kit.Mat("CarRoof", new Color(0.3f, 0.3f, 0.32f), 0.3f, 0.3f);
            Transform Wheel(Transform car, float z, float x, float r)
            {
                var piv = new GameObject("Wheel").transform; piv.SetParent(car, false); piv.localPosition = new Vector3(x, r, z);
                Kit.Part(piv, PrimitiveType.Cylinder, electric ? steel : red, Vector3.zero, new Vector3(r * 2f, 0.06f, r * 2f), new Vector3(0, 0, 90));
                Kit.Part(piv, PrimitiveType.Cube, steel, Vector3.zero, new Vector3(0.08f, r * 1.8f, 0.08f));
                Kit.Part(piv, PrimitiveType.Cube, steel, Vector3.zero, new Vector3(0.08f, 0.08f, r * 1.8f));
                wheels.Add(piv); return piv;
            }
            if (!electric)
            {
                // the steam engine: boiler, smokebox and chimney, dome, cab, big driving wheels coupled by rods
                var eng = new GameObject("Steam engine").transform; eng.SetParent(transform, false);
                Kit.Part(eng, PrimitiveType.Cylinder, dark, new Vector3(0, 2.15f, 1.2f), new Vector3(1.55f, 2.6f, 1.55f), new Vector3(90, 0, 0));
                Kit.Part(eng, PrimitiveType.Cylinder, dark, new Vector3(0, 2.15f, 3.9f), new Vector3(1.6f, 0.25f, 1.6f), new Vector3(90, 0, 0));
                Kit.Part(eng, PrimitiveType.Cylinder, dark, new Vector3(0, 3.35f, 3.5f), new Vector3(0.45f, 0.5f, 0.45f));
                Kit.Part(eng, PrimitiveType.Sphere, brass, new Vector3(0, 3.0f, 1.4f), new Vector3(0.6f, 0.5f, 0.75f));
                Kit.Part(eng, PrimitiveType.Cube, dark, new Vector3(0, 2.6f, -2.2f), new Vector3(2.4f, 2.6f, 2.2f));
                Kit.Part(eng, PrimitiveType.Cube, glass, new Vector3(0, 3.1f, -1.09f), new Vector3(1.6f, 0.6f, 0.05f));
                Kit.Part(eng, PrimitiveType.Cube, red, new Vector3(0, 4.0f, -2.2f), new Vector3(2.6f, 0.15f, 2.6f));
                Kit.Part(eng, PrimitiveType.Cube, red, new Vector3(0, 0.95f, 0.5f), new Vector3(2.3f, 0.3f, 7.6f));
                Kit.Part(eng, PrimitiveType.Cube, red, new Vector3(0, 0.75f, 4.3f), new Vector3(2.5f, 0.6f, 0.2f));
                foreach (float x in new[] { -0.75f, 0.75f })
                {
                    foreach (float z in new[] { -1.4f, 0.3f, 2.0f }) Wheel(eng, z, x * 1.05f, 0.78f);
                    Wheel(eng, 3.4f, x * 1.05f, 0.45f);
                    // the coupling rod, swung round by the cranks
                    var rod = Kit.Part(eng, PrimitiveType.Cube, steel, new Vector3(x * 1.25f, 0.78f, 0.3f), new Vector3(0.08f, 0.12f, 3.6f)).transform;
                    rods.Add(rod);
                    Kit.Part(eng, PrimitiveType.Cylinder, dark, new Vector3(x * 1.1f, 0.95f, 3.3f), new Vector3(0.6f, 0.45f, 0.6f), new Vector3(90, 0, 0));
                }
                var lampE = Kit.Part(eng, PrimitiveType.Sphere, CityView.Glow(new Color(1f, 0.85f, 0.55f) * 2f), new Vector3(0, 2.9f, 4.05f), Vector3.one * 0.28f, default, false);
                smoke = VillageView.Puff(eng, new Vector3(0, 3.7f, 3.5f), 1.4f, new Color(0.35f, 0.34f, 0.33f, 0.8f), 18f);
                var sm = smoke.main; sm.startLifetime = 7f; sm.maxParticles = 400; sm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
                cars.Add(eng); carLen.Add(9.5f);
                // the tender behind it, piled with coal
                var tender = new GameObject("Tender").transform; tender.SetParent(transform, false);
                Kit.Part(tender, PrimitiveType.Cube, dark, new Vector3(0, 1.9f, 0), new Vector3(2.4f, 1.9f, 4.6f));
                Kit.Part(tender, PrimitiveType.Cube, Kit.Mat("Coal", new Color(0.04f, 0.04f, 0.04f), 0.5f), new Vector3(0, 2.9f, 0.6f), new Vector3(2.1f, 0.35f, 3f));
                foreach (float x in new[] { -0.75f, 0.75f }) foreach (float z in new[] { -1.5f, 0f, 1.5f }) Wheel(tender, z, x * 1.05f, 0.5f);
                cars.Add(tender); carLen.Add(5.2f);
                maxV = 16f;
            }
            else
            {
                // the electric train: a streamlined cab with a sloped nose and a pantograph up to the wire
                var eng = new GameObject("Electric engine").transform; eng.SetParent(transform, false);
                Kit.Part(eng, PrimitiveType.Cube, body, new Vector3(0, 2.2f, -1f), new Vector3(2.9f, 3.2f, 16f));
                Kit.Part(eng, PrimitiveType.Cube, body, new Vector3(0, 1.75f, 7.8f), new Vector3(2.9f, 2.3f, 2.8f));
                Kit.Part(eng, PrimitiveType.Cube, glass, new Vector3(0, 3.0f, 7.2f), new Vector3(2.7f, 1.4f, 2.4f), new Vector3(-38f, 0, 0));
                Kit.Part(eng, PrimitiveType.Cube, stripe, new Vector3(0, 1.3f, 0.5f), new Vector3(2.95f, 0.35f, 18.5f));
                Kit.Part(eng, PrimitiveType.Cube, glass, new Vector3(0, 2.9f, -1f), new Vector3(2.95f, 0.7f, 13f));
                Kit.Part(eng, PrimitiveType.Cube, roofM, new Vector3(0, 3.85f, -1f), new Vector3(2.6f, 0.15f, 15.6f));
                Kit.Bar(eng, steel, new Vector3(0, 3.9f, -5f), new Vector3(0, 5.0f, -3.6f), 0.07f);
                Kit.Bar(eng, steel, new Vector3(0, 5.0f, -3.6f), new Vector3(0, 5.55f, -5.2f), 0.07f);
                Kit.Part(eng, PrimitiveType.Cube, steel, new Vector3(0, 5.58f, -5.2f), new Vector3(1.6f, 0.05f, 0.12f));
                foreach (float x in new[] { -0.72f, 0.72f }) foreach (float z in new[] { -7f, -5.4f, 4.6f, 6.2f }) Wheel(eng, z, x, 0.46f);
                foreach (float x in new[] { -0.9f, 0.9f }) Kit.Part(eng, PrimitiveType.Sphere, CityView.Glow(new Color(1f, 0.95f, 0.85f) * 3f), new Vector3(x, 1.25f, 9.2f), Vector3.one * 0.22f, default, false);
                cars.Add(eng); carLen.Add(19.5f);
                maxV = 30f;
            }
            int carriages = electric ? 5 : 4;
            for (int c = 0; c < carriages; c++)
            {
                var car = new GameObject("Carriage").transform; car.SetParent(transform, false);
                float L = electric ? 18f : 12f;
                Kit.Part(car, PrimitiveType.Cube, body, new Vector3(0, 2.1f, 0), new Vector3(2.8f, 2.8f, L));
                Kit.Part(car, PrimitiveType.Cube, glass, new Vector3(0, 2.6f, 0), new Vector3(2.85f, 0.8f, L - 1.6f));
                Kit.Part(car, PrimitiveType.Cube, stripe, new Vector3(0, 1.35f, 0), new Vector3(2.85f, 0.18f, L));
                Kit.Part(car, PrimitiveType.Cube, roofM, new Vector3(0, 3.6f, 0), new Vector3(electric ? 2.6f : 2.9f, electric ? 0.2f : 0.35f, L));
                foreach (float x in new[] { -0.72f, 0.72f }) foreach (float z in new[] { -L * 0.36f, -L * 0.36f + 1.6f, L * 0.36f - 1.6f, L * 0.36f }) Wheel(car, z, x, 0.42f);
                cars.Add(car); carLen.Add(L + 1f);
            }
            chuff = AudioManager.Spatial(cars[0].gameObject, SfxSynth.Train(), 30f, 500f);
            s = (float)rnd.NextDouble() * length;
            v = maxV;
        }

        /// <summary>For the visual test: put the train just past the station at speed, or standing at the platform.</summary>
        public void Snap(float beyondStation, bool standing)
        {
            s = stationAt + beyondStation; v = standing ? 0f : maxV; wait = standing ? 30f : 0f;
            Place();
            if (smoke != null) { smoke.Simulate(6f, true, true); smoke.Play(); }
        }

        void Update()
        {
            if (cars.Count == 0) return;
            float dt = Kit.Dt;
            if (TestHold) dt = 0f;
            // stop at the station: brake to arrive on the mark, wait, pull away
            float ahead = Mathf.Repeat(stationAt - s, length);
            if (wait > 0f) { wait -= dt; v = 0f; if (wait <= 0f) s += 0.5f; }
            else
            {
                float brake = v * v / (2f * 0.6f);
                if (ahead < brake + 2f && ahead < length * 0.5f) v = Mathf.Max(0.8f, Mathf.Sqrt(2f * 0.6f * Mathf.Max(0f, ahead)));
                else v = Mathf.MoveTowards(v, maxV, 0.5f * dt);
                if (ahead < 0.6f) { wait = 25f; v = 0f; }
            }
            s = Mathf.Repeat(s + v * dt, length);
            Place();
            if (smoke != null) { var e = smoke.emission; e.rateOverTime = Under(s) ? 0f : wait > 0f ? 4f : 8f + v * 2f; }
            if (chuff != null) chuff.volume = Mathf.Clamp01(v / maxV) * 0.25f * AudioManager.Level;
        }

        void Place()
        {
            float d = s;
            for (int i = 0; i < cars.Count; i++)
            {
                float L = carLen[i];
                var front = At(d, out _); var back = At(d - L * 0.8f, out _);
                var mid = (front + back) * 0.5f; var f = (front - back).normalized;
                cars[i].SetPositionAndRotation(mid, Quaternion.LookRotation(f));
                d -= L;
            }
            wheelAngle += v * Kit.Dt / 0.7f * Mathf.Rad2Deg;
            foreach (var w in wheels) if (w != null) w.localRotation = Quaternion.Euler(wheelAngle, 0, 0);
            float a = wheelAngle * Mathf.Deg2Rad;
            foreach (var r in rods) if (r != null) { var p = r.localPosition; p.y = 0.78f + Mathf.Sin(a) * 0.3f; p.z = 0.3f + Mathf.Cos(a) * 0.3f; r.localPosition = p; }
        }
    }

    /// <summary>
    /// An airfield outside the town: a runway, a hangar, a windsock, and a plane of the age that sits on the apron,
    /// rolls down the runway and lifts off, flies a circuit round the field, comes in on a long final and lands.
    /// </summary>
    public class Airfield : MonoBehaviour
    {
        enum Phase { Parked, Roll, Climb, Circuit, Final, Landing, Taxi }
        Phase phase = Phase.Parked;
        Vector3 start, dir, side; float runLen, runY;
        Transform plane, prop; float speed, timer, yaw, pitch, bank, vRot, vCruise, alt;
        int leg; Vector3 pos;
        ParticleSystem exhaust;
        public static Airfield Any;
        static readonly Dictionary<int, Airfield> byTribe = new Dictionary<int, Airfield>();
        public static Airfield For(int tribe) => byTribe.TryGetValue(tribe, out var r) && r != null ? r : null;
        public Transform Plane => plane;
        public bool Flying => phase == Phase.Climb || phase == Phase.Circuit || phase == Phase.Final;

        public static Airfield Build(Transform root, World world, Vec2 centre, float reach, Era era, int seed, int tribe = -1)
        {
            bool jet = era >= Era.Modern;
            Airfield made = null;
            foreach (float L in jet ? new[] { 900f, 650f, 500f } : new[] { 420f, 320f, 250f })
            {
                made = TryBuild(root, world, centre, reach, jet, L, seed);
                if (made != null) break;
            }
            if (made != null) { Any = made; if (tribe >= 0) byTribe[tribe] = made; }
            return made;
        }

        static Airfield TryBuild(Transform root, World world, Vec2 centre, float reach, bool jet, float L, int seed)
        {
            float best = float.MaxValue; Vec2 bs = default, bd = default;
            for (int ai = 0; ai < 24; ai++)
            {
                float a = ai / 24f * Mathf.PI * 2f;
                var outw = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                for (float r = reach + 120f; r < reach + 700f; r += 60f)
                    for (int o = 0; o < 2; o++)
                    {
                        var along = o == 0 ? new Vec2(-outw.y, outw.x) : outw;
                        var s0 = centre + outw * r - along * (L * 0.5f);
                        float lo = float.MaxValue, hi = float.MinValue; bool ok = true;
                        for (float k = 0; k <= L; k += 30f)
                            for (int w = -1; w <= 1; w++)
                            {
                                var q = s0 + along * k + new Vec2(-along.y, along.x) * (w * 20f);
                                if (world.IsWaterAt(q) || Vec2.Dist(q, centre) < reach + 60f || Railway.NearAny(q, 24f)) { ok = false; break; }
                                float h = world.HeightAt(q); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                            }
                        if (ok && hi - lo < best) { best = hi - lo; bs = s0; bd = along; }
                    }
            }
            if (best > 8f) return null;
            var go = new GameObject("Airfield"); go.transform.SetParent(root, false);
            var af = go.AddComponent<Airfield>();
            af.Lay(world, bs, bd, L, jet, seed);
            return af;
        }

        void Lay(World world, Vec2 s0, Vec2 along, float L, bool jet, int seed)
        {
            dir = new Vector3(along.x, 0, along.y).normalized; side = Vector3.Cross(Vector3.up, dir);
            float hi = float.MinValue, lo = float.MaxValue;
            for (float k = 0; k <= L; k += 15f) { float h = world.HeightAt(s0 + along * k); hi = Mathf.Max(hi, h); lo = Mathf.Min(lo, h); }
            runY = (hi + lo) * 0.5f + 0.15f; runLen = L;      // cut and fill: the strip sits at the middle height, the hill banked into it
            start = new Vector3(s0.x, runY, s0.y);
            var wv = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
            if (wv != null) for (float k = -40f; k <= L + 40f; k += 12f) { var p = start + dir * k; wv.ClearArea(new Vec2(p.x, p.z), 30f); }
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(dir));
            float W = jet ? 45f : 30f;
            var asphalt = Kit.Mat(jet ? "Runway" : "Airstrip", jet ? new Color(0.3f, 0.3f, 0.31f) : new Color(0.5f, 0.56f, 0.33f), 0.08f);
            Kit.Part(transform, PrimitiveType.Cube, asphalt, new Vector3(0, -(hi - lo + 2f) * 0.5f, L * 0.5f), new Vector3(W, hi - lo + 2f, L + 30f), default, false);
            var paint = Kit.Mat("RunwayPaint", new Color(0.85f, 0.85f, 0.82f), 0.2f);
            if (jet)
            {
                for (float k = 40f; k < L - 40f; k += 50f) Kit.Part(transform, PrimitiveType.Cube, paint, new Vector3(0, 0.02f, k), new Vector3(0.9f, 0.02f, 25f), default, false);
                for (int k = -3; k <= 3; k++) { Kit.Part(transform, PrimitiveType.Cube, paint, new Vector3(k * 4f, 0.02f, 14f), new Vector3(1.8f, 0.02f, 22f), default, false); Kit.Part(transform, PrimitiveType.Cube, paint, new Vector3(k * 4f, 0.02f, L - 14f), new Vector3(1.8f, 0.02f, 22f), default, false); }
            }
            // hangar and apron beside the start of the runway
            var shed = Kit.Mat("Hangar", jet ? new Color(0.55f, 0.57f, 0.58f) : new Color(0.38f, 0.3f, 0.22f), 0.3f, jet ? 0.5f : 0f);
            float hz = 60f, hx = -(W * 0.5f + 40f);
            Kit.Part(transform, PrimitiveType.Cube, asphalt, new Vector3(hx * 0.6f, -0.5f, hz), new Vector3(-hx * 0.9f, 1.2f, 60f), default, false);
            float hs = jet ? 1.6f : 1f;
            Kit.Part(transform, PrimitiveType.Cube, shed, new Vector3(hx - 14f * hs, 4f * hs, hz), new Vector3(16f * hs, 8f * hs, 30f * hs));
            Kit.Part(transform, PrimitiveType.Cylinder, shed, new Vector3(hx - 14f * hs, 8f * hs, hz), new Vector3(16f * hs, 15f * hs, 8f * hs), new Vector3(90, 0, 0));
            Kit.Part(transform, PrimitiveType.Cube, Kit.Mat("HangarDoor", new Color(0.12f, 0.12f, 0.13f), 0.2f), new Vector3(hx - 5.9f * hs, 4f * hs, hz), new Vector3(0.2f, 7.4f * hs, 24f * hs));
            // a windsock on its pole, pointing downwind
            var sockP = new Vector3(W * 0.5f + 10f, 0, 30f);
            Kit.Part(transform, PrimitiveType.Cylinder, Kit.Mat("Pole", new Color(0.8f, 0.8f, 0.78f), 0.3f), sockP + Vector3.up * 3f, new Vector3(0.12f, 3f, 0.12f));
            var sock = Kit.Part(transform, PrimitiveType.Cylinder, Kit.Mat("Windsock", new Color(0.95f, 0.4f, 0.1f), 0.2f), sockP + new Vector3(0, 5.8f, 1.2f), new Vector3(0.6f, 1.2f, 0.6f), new Vector3(80, 0, 0));
            if (world != null) sock.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(world.windDir), 0, Mathf.Sin(world.windDir))) * Quaternion.Euler(80, 0, 0);

            // the plane
            plane = new GameObject(jet ? "Jet" : "Biplane").transform; plane.SetParent(transform.parent, false);
            if (!jet)
            {
                var canvas = Kit.Mat("Canvas", new Color(0.78f, 0.72f, 0.55f), 0.2f);
                var trim = Kit.Mat("PlaneTrim", new Color(0.55f, 0.12f, 0.1f), 0.3f);
                Kit.Part(plane, PrimitiveType.Capsule, canvas, new Vector3(0, 1.4f, 0), new Vector3(0.95f, 3.4f, 0.95f), new Vector3(90, 0, 0));
                Kit.Part(plane, PrimitiveType.Cube, canvas, new Vector3(0, 1.1f, 1.0f), new Vector3(9.5f, 0.1f, 1.5f));
                Kit.Part(plane, PrimitiveType.Cube, canvas, new Vector3(0, 2.6f, 1.0f), new Vector3(9.5f, 0.1f, 1.5f));
                foreach (float x in new[] { -3.2f, 3.2f, -1f, 1f }) Kit.Bar(plane, trim, new Vector3(x, 1.15f, 1.0f), new Vector3(x, 2.55f, 1.0f), 0.06f);
                Kit.Part(plane, PrimitiveType.Cube, canvas, new Vector3(0, 1.5f, -3.0f), new Vector3(3.2f, 0.08f, 0.9f));
                Kit.Part(plane, PrimitiveType.Cube, trim, new Vector3(0, 2.0f, -3.1f), new Vector3(0.08f, 1.1f, 0.8f));
                foreach (float x in new[] { -0.8f, 0.8f }) { Kit.Bar(plane, trim, new Vector3(x * 0.4f, 1.0f, 1.2f), new Vector3(x, 0.35f, 1.2f), 0.05f); Kit.Part(plane, PrimitiveType.Cylinder, Kit.Mat("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.3f), new Vector3(x, 0.35f, 1.2f), new Vector3(0.7f, 0.06f, 0.7f), new Vector3(0, 0, 90)); }
                prop = new GameObject("Propeller").transform; prop.SetParent(plane, false); prop.localPosition = new Vector3(0, 1.4f, 3.0f);
                Kit.Part(prop, PrimitiveType.Cube, Kit.Mat("Wood", new Color(0.4f, 0.25f, 0.12f), 0.4f), Vector3.zero, new Vector3(2.4f, 0.16f, 0.06f));
                vRot = 24f; vCruise = 38f; alt = 160f;
            }
            else
            {
                var white = Kit.Mat("JetWhite", new Color(0.9f, 0.9f, 0.9f), 0.6f);
                var tail = Kit.Mat("JetTail", new Color(0.12f, 0.25f, 0.55f), 0.5f);
                Kit.Part(plane, PrimitiveType.Capsule, white, new Vector3(0, 3f, 0), new Vector3(3.8f, 19f, 3.8f), new Vector3(90, 0, 0));
                Kit.Part(plane, PrimitiveType.Cube, white, new Vector3(0, 2.2f, 1f), new Vector3(34f, 0.45f, 5.5f), new Vector3(0, 0, 0));
                Kit.Part(plane, PrimitiveType.Cube, tail, new Vector3(0, 6.5f, -16f), new Vector3(0.45f, 7f, 4.5f), new Vector3(-15, 0, 0));
                Kit.Part(plane, PrimitiveType.Cube, white, new Vector3(0, 3.6f, -16.5f), new Vector3(12f, 0.35f, 3f));
                Kit.Part(plane, PrimitiveType.Cube, Kit.Mat("JetWindows", new Color(0.05f, 0.06f, 0.08f), 0.9f), new Vector3(0, 3.6f, 0), new Vector3(3.85f, 0.4f, 28f));
                foreach (float x in new[] { -6.5f, 6.5f }) Kit.Part(plane, PrimitiveType.Cylinder, Kit.Mat("Nacelle", new Color(0.7f, 0.7f, 0.72f), 0.6f, 0.6f), new Vector3(x, 1.2f, 2.5f), new Vector3(2f, 2.2f, 2f), new Vector3(90, 0, 0));
                foreach (var (x, z) in new[] { (-2.5f, 0f), (2.5f, 0f), (0f, 12f) }) Kit.Part(plane, PrimitiveType.Cylinder, Kit.Mat("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.3f), new Vector3(x, 0.55f, z), new Vector3(1.1f, 0.25f, 1.1f), new Vector3(0, 0, 90));
                foreach (float x in new[] { -17f, 17f }) Kit.Part(plane, PrimitiveType.Sphere, CityView.Glow(x < 0 ? new Color(3f, 0.2f, 0.2f) : new Color(0.2f, 3f, 0.4f)), new Vector3(x, 2.3f, 1f), Vector3.one * 0.35f, default, false);
                exhaust = VillageView.Puff(plane, new Vector3(0, 1.2f, -2f), 2.5f, new Color(0.7f, 0.7f, 0.7f, 0.15f), 0f);
                vRot = 72f; vCruise = 110f; alt = 450f;
            }
            Park();
            timer = 20f + (seed % 40);
        }

        Vector3 Stand => start + dir * 60f - side * 18f;
        void Park() { phase = Phase.Parked; pos = Stand; speed = 0f; yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; pitch = 0f; bank = 0f; Pose(); }

        void Pose()
        {
            if (plane == null) return;
            plane.SetPositionAndRotation(pos, Quaternion.Euler(-pitch, yaw, -bank));
            if (prop != null) prop.Rotate(Vector3.forward, (phase == Phase.Parked ? 0f : 1800f) * Kit.Dt, Space.Self);
        }

        /// <summary>For the visual test: the plane partway through its take-off roll, or lifting off, or on short final.</summary>
        public void Snap(string what)
        {
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; bank = 0f;
            if (what == "roll") { phase = Phase.Roll; pos = start + dir * 120f; speed = vRot * 0.7f; pitch = 0f; }
            else if (what == "liftoff") { phase = Phase.Climb; pos = start + dir * (runLen * 0.7f) + Vector3.up * 8f; speed = vRot * 1.1f; pitch = 9f; }
            else if (what == "final") { phase = Phase.Final; pos = start - dir * 160f + Vector3.up * 14f; speed = vRot * 1.15f; pitch = 2f; }
            Pose();
        }

        void Update()
        {
            if (plane == null) return;
            float dt = Kit.Dt;
            if (dt <= 0f) return;
            float runYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            switch (phase)
            {
                case Phase.Parked:
                    timer -= dt;
                    if (timer <= 0f) { phase = Phase.Roll; pos = start + dir * 8f; yaw = runYaw; }
                    break;
                case Phase.Roll:
                    speed += (vRot / (vRot > 50f ? 10f : 14f)) * dt;
                    pos += dir * speed * dt; pos.y = runY;
                    if (speed >= vRot) phase = Phase.Climb;
                    break;
                case Phase.Climb:
                {
                    speed = Mathf.MoveTowards(speed, vCruise, 2f * dt);
                    pitch = Mathf.MoveTowards(pitch, 10f, 6f * dt);
                    var f = Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward;
                    pos += f * speed * dt;
                    if (pos.y - runY > alt * 0.6f) { phase = Phase.Circuit; leg = 0; timer = 0f; }
                    break;
                }
                case Phase.Circuit:
                {
                    // the pattern: upwind, crosswind, downwind past the field, base, then turn onto final
                    float span = Mathf.Max(runLen * 1.3f, 900f), wide = span * 0.45f;
                    Vector3[] corners = { start + dir * (runLen + span * 0.4f), start + dir * (runLen + span * 0.4f) + side * wide, start - dir * span * 0.7f + side * wide, start - dir * span * 0.7f };
                    var target = corners[leg] + Vector3.up * (runY + (leg == 3 ? alt * 0.45f : alt));
                    Steer(target, dt);
                    if (Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(target.x, 0, target.z)) < speed * 4f) { leg++; if (leg > 3) phase = Phase.Final; }
                    break;
                }
                case Phase.Final:
                {
                    // line up and come down a steady glide to the threshold
                    float along = Vector3.Dot(pos - start, dir);
                    float lat = Vector3.Dot(pos - start, side);
                    float glide = runY + Mathf.Max(0f, -along) * 0.06f + 1.0f;
                    speed = Mathf.MoveTowards(speed, vRot * 1.15f, 3f * dt);
                    float wantYaw = runYaw - Mathf.Clamp(lat * 0.15f, -30f, 30f);
                    float dy = Mathf.DeltaAngle(yaw, wantYaw);
                    yaw += Mathf.Clamp(dy, -12f * dt, 12f * dt); bank = Mathf.Lerp(bank, Mathf.Clamp(dy * 1.2f, -25f, 25f), dt);
                    var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    pos += f * speed * dt;
                    pos.y = Mathf.MoveTowards(pos.y, glide, Mathf.Max(3f, speed * 0.1f) * dt);
                    pitch = Mathf.Lerp(pitch, along > -60f ? 6f : 1f, dt);
                    if (along > 20f && pos.y - runY < 1.5f) { phase = Phase.Landing; pos.y = runY; yaw = runYaw; bank = 0f; }
                    if (along > runLen * 0.6f) { phase = Phase.Climb; }      // go round
                    break;
                }
                case Phase.Landing:
                    speed = Mathf.Max(6f, speed - vRot / (vRot > 50f ? 8f : 10f) * dt);
                    pitch = Mathf.MoveTowards(pitch, 0f, 4f * dt);
                    pos += dir * speed * dt; pos.y = runY;
                    if (speed <= 6f || Vector3.Dot(pos - start, dir) > runLen - 30f) phase = Phase.Taxi;
                    break;
                case Phase.Taxi:
                {
                    var to = Stand; var d = to - pos; d.y = 0f;
                    if (d.magnitude < 2f) { Park(); timer = 60f + Random.Range(0f, 120f); break; }
                    float wy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    yaw = Mathf.MoveTowardsAngle(yaw, wy, 40f * dt);
                    pos += Quaternion.Euler(0, yaw, 0) * Vector3.forward * 7f * dt; pos.y = runY;
                    break;
                }
            }
            if (exhaust != null) { var e = exhaust.emission; e.rateOverTime = phase == Phase.Parked ? 0f : 20f; }
            Pose();
        }

        void Steer(Vector3 target, float dt)
        {
            var d = target - pos;
            float wy = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float dy = Mathf.DeltaAngle(yaw, wy);
            float rate = 9f;      // a standard-rate-ish turn
            yaw += Mathf.Clamp(dy, -rate * dt, rate * dt);
            bank = Mathf.Lerp(bank, Mathf.Clamp(dy, -28f, 28f), dt * 0.8f);
            float climb = Mathf.Clamp(d.y * 0.05f, -4f, 6f);
            pitch = Mathf.Lerp(pitch, climb * 1.5f, dt);
            speed = Mathf.MoveTowards(speed, vCruise, 2f * dt);
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            pos += f * speed * dt + Vector3.up * climb * dt;
        }
    }

    /// <summary>
    /// The harbour: a stone quay, a ship moored alongside, and a crane lifting cargo between the two: a slewing jib
    /// crane swinging crates out of a steamer in the age of steam, a gantry crane running containers on and off a
    /// container ship from the modern age on.
    /// </summary>
    public class Harbour : MonoBehaviour
    {
        Transform ship, jib, trolley, hook, cable, load;
        bool gantry; float cycle; float bobPhase; ParticleSystem funnel;
        Vector3 quayLoad, shipLoad; float hookTop, hookLowQuay, hookLowShip;
        public static Harbour Any;
        static readonly Dictionary<int, Harbour> byTribe = new Dictionary<int, Harbour>();
        public static Harbour For(int tribe) => byTribe.TryGetValue(tribe, out var r) && r != null ? r : null;
        public Transform Ship => ship;
        public Vector3 CraneAt => jib != null ? jib.position : transform.position;

        public static Harbour Build(Transform root, World world, Vec2 shore, Vec2 sea, Era era, int seed, int tribe = -1)
        {
            Vec2 side = new Vec2(-sea.y, sea.x);
            Vec2 q = default; bool found = false;
            foreach (float off in new[] { -240f, 240f, -150f, 150f, 0f, -330f, 330f })
            {
                q = shore + side * off;
                // walk to the water's edge
                for (int k = 0; k < 60 && !world.IsWaterAt(q + sea * 8f); k++) q += sea * 6f;
                if (world.IsWaterAt(q + sea * 8f) && !world.IsWaterAt(q) && world.IsWaterAt(q + sea * 30f) && world.IsWaterAt(q + sea * 70f)) { found = true; break; }
            }
            if (!found) return null;
            var go = new GameObject("Harbour"); go.transform.SetParent(root, false);
            float top = Mathf.Max(World.SeaLevel + 2f, world.HeightAt(q) + 0.2f);
            go.transform.SetPositionAndRotation(new Vector3(q.x, top, q.y), Quaternion.LookRotation(new Vector3(sea.x, 0, sea.y)));
            var h = go.AddComponent<Harbour>();
            h.gantry = era >= Era.Modern;
            h.Lay(seed);
            Any = h; if (tribe >= 0) byTribe[tribe] = h;
            return h;
        }

        void Lay(int seed)
        {
            var rnd = new System.Random(seed);
            var stone = Kit.Mat("Quay", gantry ? new Color(0.55f, 0.55f, 0.53f) : new Color(0.5f, 0.46f, 0.4f), 0.1f);
            // the quay runs along the shore (local x), out over the water to local z = 20
            Kit.Part(transform, PrimitiveType.Cube, stone, new Vector3(0, -4f, 8f), new Vector3(140f, 8f, 28f));
            var bollard = Kit.Mat("Bollard", new Color(0.1f, 0.1f, 0.1f), 0.4f, 0.4f);
            for (int k = -5; k <= 5; k++) Kit.Part(transform, PrimitiveType.Cylinder, bollard, new Vector3(k * 12f, 0.4f, 21.2f), new Vector3(0.5f, 0.4f, 0.5f));
            // the ship alongside, bow along +x
            ship = new GameObject(gantry ? "Container ship" : "Steamer").transform; ship.SetParent(transform, false);
            float beam = gantry ? 24f : 12f, len = gantry ? 120f : 60f;
            ship.localPosition = new Vector3(0, 0, 22f + beam * 0.5f + 1f);
            var hullM = Kit.Mat("Hull", gantry ? new Color(0.12f, 0.16f, 0.28f) : new Color(0.08f, 0.08f, 0.08f), 0.35f);
            var redM = Kit.Mat("Antifoul", new Color(0.45f, 0.1f, 0.08f), 0.3f);
            var whiteM = Kit.Mat("ShipWhite", new Color(0.88f, 0.88f, 0.85f), 0.4f);
            Kit.Part(ship, PrimitiveType.Cube, hullM, new Vector3(0, 1.5f, 0), new Vector3(len, 6f, beam));
            Kit.Part(ship, PrimitiveType.Cube, redM, new Vector3(0, -2.5f, 0), new Vector3(len - 2f, 2.2f, beam - 0.5f));
            Kit.Part(ship, PrimitiveType.Cube, hullM, new Vector3(len * 0.5f + 4f, 1.5f, 0), new Vector3(beam * 0.5f, 6f, beam * 0.5f), new Vector3(0, 45, 0));
            if (gantry)
            {
                Kit.Part(ship, PrimitiveType.Cube, whiteM, new Vector3(-len * 0.42f, 10f, 0), new Vector3(10f, 14f, beam - 2f));
                Kit.Part(ship, PrimitiveType.Cube, Kit.Mat("Bridge", new Color(0.05f, 0.06f, 0.08f), 0.9f), new Vector3(-len * 0.42f + 5.05f, 15f, 0), new Vector3(0.1f, 1.4f, beam - 3f));
                var cols = new[] { new Color(0.65f, 0.14f, 0.1f), new Color(0.12f, 0.3f, 0.55f), new Color(0.15f, 0.45f, 0.28f), new Color(0.75f, 0.55f, 0.15f), new Color(0.5f, 0.5f, 0.52f) };
                for (int b = 0; b < 7; b++)
                    for (int t = 0; t < 2 + rnd.Next(2); t++)
                        for (int r = 0; r < 3; r++)
                            Kit.Part(ship, PrimitiveType.Cube, Kit.Mat("Container", cols[rnd.Next(cols.Length)], 0.3f), new Vector3(-len * 0.3f + b * 12.5f, 5.8f + t * 2.6f, (r - 1) * 7.5f), new Vector3(12f, 2.5f, 2.4f * 3f - 0.3f));
                shipLoad = new Vector3(-len * 0.3f + 7 * 12.5f, 5.8f, 0f);
            }
            else
            {
                Kit.Part(ship, PrimitiveType.Cube, whiteM, new Vector3(-6f, 6f, 0), new Vector3(12f, 3f, beam - 2f));
                Kit.Part(ship, PrimitiveType.Cylinder, Kit.Mat("Funnel", new Color(0.6f, 0.15f, 0.1f), 0.3f), new Vector3(-6f, 10f, 0), new Vector3(2.2f, 3f, 2.2f));
                foreach (float x in new[] { -22f, 18f }) Kit.Part(ship, PrimitiveType.Cylinder, Kit.Mat("Mast", new Color(0.35f, 0.25f, 0.15f), 0.3f), new Vector3(x, 12f, 0), new Vector3(0.35f, 8f, 0.35f));
                Kit.Part(ship, PrimitiveType.Cube, Kit.Mat("Hold", new Color(0.05f, 0.04f, 0.03f), 0.1f), new Vector3(14f, 4.52f, 0), new Vector3(9f, 0.05f, 6f));
                funnel = VillageView.Puff(ship, new Vector3(-6f, 13.2f, 0), 1.8f, new Color(0.3f, 0.3f, 0.3f, 0.6f), 6f);
                shipLoad = new Vector3(14f, 4.5f, 0f);
            }
            // crates or containers waiting on the quay
            var crate = Kit.Mat(gantry ? "QuayBox" : "Crate", gantry ? new Color(0.6f, 0.3f, 0.12f) : new Color(0.45f, 0.33f, 0.2f), 0.2f);
            for (int k = 0; k < 6; k++) Kit.Part(transform, PrimitiveType.Cube, crate, gantry ? new Vector3(-40f + k * 13f, 1.3f, 4f) : new Vector3(-20f + (k % 3) * 1.6f, 0.6f + (k / 3) * 1.2f, 10f), gantry ? new Vector3(12f, 2.5f, 2.4f) : new Vector3(1.4f, 1.1f, 1.4f));

            var craneM = Kit.Mat(gantry ? "CraneBlue" : "CraneIron", gantry ? new Color(0.15f, 0.35f, 0.6f) : new Color(0.2f, 0.18f, 0.16f), 0.4f, 0.5f);
            var cableM = Kit.Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0.5f, 0.8f);
            if (gantry)
            {
                // a gantry crane straddling the quay edge, its boom reaching out over the ship
                var cr = new GameObject("Gantry crane").transform; cr.SetParent(transform, false); cr.localPosition = new Vector3(45f, 0, 0);
                foreach (float x in new[] { -9f, 9f }) foreach (float z in new[] { 4f, 20f }) Kit.Part(cr, PrimitiveType.Cube, craneM, new Vector3(x, 17f, z), new Vector3(1.4f, 34f, 1.4f));
                foreach (float x in new[] { -9f, 9f }) Kit.Part(cr, PrimitiveType.Cube, craneM, new Vector3(x, 34f, 12f), new Vector3(1.4f, 1.6f, 18f));
                Kit.Part(cr, PrimitiveType.Cube, craneM, new Vector3(0, 36f, 22f), new Vector3(3f, 2.2f, 70f));
                Kit.Part(cr, PrimitiveType.Cube, Kit.Mat("CraneHouse", new Color(0.85f, 0.85f, 0.82f), 0.3f), new Vector3(0, 38.5f, -6f), new Vector3(8f, 4f, 10f));
                jib = cr;
                trolley = new GameObject("Trolley").transform; trolley.SetParent(cr, false);
                Kit.Part(trolley, PrimitiveType.Cube, Kit.Mat("CraneHouse", new Color(0.85f, 0.85f, 0.82f), 0.3f), new Vector3(0, -1.6f, 0), new Vector3(3.5f, 1.6f, 3.5f));
                hookTop = 34f; hookLowQuay = 2.6f; hookLowShip = 8.4f + ship.localPosition.y;
                quayLoad = new Vector3(0, 0, 8f); shipLoad = new Vector3(0, 0, ship.localPosition.z);
                cable = Kit.Part(trolley, PrimitiveType.Cube, cableM, Vector3.zero, new Vector3(0.12f, 1f, 0.12f)).transform;
                hook = new GameObject("Spreader").transform; hook.SetParent(cr, false);
                Kit.Part(hook, PrimitiveType.Cube, Kit.Mat("Spreader", new Color(0.8f, 0.6f, 0.1f), 0.3f), Vector3.zero, new Vector3(2.8f, 0.5f, 12.4f), new Vector3(0, 90, 0));
                load = Kit.Part(hook, PrimitiveType.Cube, Kit.Mat("Container", new Color(0.65f, 0.14f, 0.1f), 0.3f), new Vector3(0, -1.55f, 0), new Vector3(12f, 2.5f, 2.4f)).transform;
            }
            else
            {
                // a slewing jib crane on the quay edge: a post, a sloping jib, a hook on a chain
                var cr = new GameObject("Jib crane").transform; cr.SetParent(transform, false); cr.localPosition = new Vector3(14f, 0, 17f);
                Kit.Part(cr, PrimitiveType.Cylinder, craneM, new Vector3(0, 4f, 0), new Vector3(1.2f, 4f, 1.2f));
                jib = new GameObject("Jib").transform; jib.SetParent(cr, false); jib.localPosition = new Vector3(0, 8f, 0);
                Kit.Part(jib, PrimitiveType.Cube, Kit.Mat("CraneCab", new Color(0.3f, 0.25f, 0.2f), 0.2f), new Vector3(0, 1.2f, -1.5f), new Vector3(2.6f, 2.4f, 3.2f));
                Kit.Bar(jib, craneM, new Vector3(0, 0, 0), new Vector3(0, 9f, 14f), 0.6f);
                Kit.Bar(jib, craneM, new Vector3(0, 2.4f, -2f), new Vector3(0, 9f, 14f), 0.2f);
                trolley = new GameObject("JibTip").transform; trolley.SetParent(jib, false); trolley.localPosition = new Vector3(0, 9f, 14f);
                cable = Kit.Part(trolley, PrimitiveType.Cube, cableM, Vector3.zero, new Vector3(0.08f, 1f, 0.08f)).transform;
                hook = new GameObject("Hook").transform; hook.SetParent(trolley, false);
                Kit.Part(hook, PrimitiveType.Cube, Kit.Mat("Iron", new Color(0.15f, 0.15f, 0.15f), 0.5f, 0.6f), Vector3.zero, new Vector3(0.3f, 0.5f, 0.3f));
                load = Kit.Part(hook, PrimitiveType.Cube, crate, new Vector3(0, -0.9f, 0), new Vector3(1.4f, 1.1f, 1.4f)).transform;
            }
            // dockers on the quay
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv != null)
                for (int k = 0; k < 3; k++)
                {
                    var man = cv.MakeExtra(seed * 7 + k, gantry ? (int)Era.Modern : (int)Era.Industry, transform);
                    if (man == null) continue;
                    man.transform.localPosition = new Vector3(gantry ? 30f + k * 5f : -18f + k * 3f, 0f, gantry ? 10f : 14f);
                    man.transform.localRotation = Quaternion.Euler(0, 160f + k * 40f, 0);
                    cv.PlayExtra(man, k == 0 ? "Idle_Talking_Loop" : k == 1 ? "Idle_FoldArms_Loop" : "Idle_Loop", k * 0.3f);
                }
            bobPhase = (float)rnd.NextDouble() * 6f;
        }

        /// <summary>For the visual test: the crane at a given point of its lifting cycle (0..1).</summary>
        public void Snap(float at) { cycle = at * 40f; Update(); }

        void Update()
        {
            if (ship == null) return;
            float dt = Kit.Dt;
            bobPhase += dt;
            var sp = ship.localPosition; sp.y = Mathf.Sin(bobPhase * 0.5f) * 0.15f; ship.localPosition = sp;
            ship.localRotation = Quaternion.Euler(Mathf.Sin(bobPhase * 0.37f) * 0.6f, 0, Mathf.Sin(bobPhase * 0.29f) * 0.4f);
            // a 40-second round: out to the ship, down, up with the load, back over the quay, down, let go, up
            cycle = Mathf.Repeat(cycle + dt, 40f);
            float c = cycle;
            float reach, drop; bool carrying;
            float S(float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, c));
            if (c < 10f) { reach = S(0f, 10f); drop = 0f; carrying = false; }
            else if (c < 15f) { reach = 1f; drop = S(10f, 15f); carrying = false; }
            else if (c < 20f) { reach = 1f; drop = 1f - S(15f, 20f); carrying = true; }
            else if (c < 30f) { reach = 1f - S(20f, 30f); drop = 0f; carrying = true; }
            else if (c < 35f) { reach = 0f; drop = S(30f, 35f); carrying = true; }
            else { reach = 0f; drop = 1f - S(35f, 40f); carrying = false; }
            if (load != null) load.gameObject.SetActive(carrying);
            float ropeLen;
            if (gantry)
            {
                float z = Mathf.Lerp(quayLoad.z, shipLoad.z + 2f, reach) - jib.localPosition.z;
                trolley.localPosition = new Vector3(0, 34.8f, z);
                float low = Mathf.Lerp(hookLowQuay, hookLowShip, reach) + 3f;
                float hy = Mathf.Lerp(hookTop - 4f, low, drop);
                hook.localPosition = new Vector3(0, hy, z);
                ropeLen = trolley.localPosition.y - 1.6f - hy;
                cable.localPosition = new Vector3(0, -1.6f - ropeLen * 0.5f, 0); cable.localScale = new Vector3(0.12f, Mathf.Max(0.1f, ropeLen), 0.12f);
            }
            else
            {
                // swing from over the ship's hold (seaward) round to the quay pile
                float yawS = Mathf.Lerp(-150f, 0f, reach);
                jib.localRotation = Quaternion.Euler(0, yawS, 0);
                float tipY = 17f;
                float low = Mathf.Lerp(1.4f, 3.5f, reach);
                ropeLen = Mathf.Lerp(3f, tipY - low, drop);
                hook.localPosition = new Vector3(0, -ropeLen, 0);
                cable.localPosition = new Vector3(0, -ropeLen * 0.5f, 0); cable.localScale = new Vector3(0.08f, Mathf.Max(0.1f, ropeLen), 0.08f);
                hook.rotation = Quaternion.LookRotation(transform.forward);
            }
        }
    }

    /// <summary>
    /// A building going up at the edge of town: the concrete frame of a block rising floor by floor inside scaffolding,
    /// a tower crane slewing round with a bundle of steel on its hook, and builders at work.
    /// </summary>
    public class BuildingSite : MonoBehaviour
    {
        Transform slew, trolley, hook, cable;
        float t; float jibLen, mastH;
        public static readonly List<BuildingSite> All = new List<BuildingSite>();
        public int Tribe = -1;
        public Vector3 Centre => transform.position;

        public static BuildingSite Build(Transform root, World world, Vec2 at, Era era, int seed)
        {
            var go = new GameObject("Building site"); go.transform.SetParent(root, false);
            float lo = float.MaxValue, hi = float.MinValue;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) { float h = world.HeightAt(at + new Vec2(x * 12f, z * 12f)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            if (hi - lo > 3f) { Object.Destroy(go); return null; }
            go.transform.position = new Vector3(at.x, lo, at.y);
            var wv = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
            if (wv != null) wv.ClearArea(at, 22f);
            var b = go.AddComponent<BuildingSite>();
            b.Lay(world, era, seed, hi - lo);
            All.Add(b);
            return b;
        }

        void OnDestroy() => All.Remove(this);

        void Lay(World world, Era era, int seed, float rise)
        {
            var rnd = new System.Random(seed);
            bool modern = era >= Era.Modern;
            var concrete = Kit.Mat("FreshConcrete", new Color(0.66f, 0.65f, 0.62f), 0.1f);
            var brick = Kit.Mat("SiteBrick", new Color(0.55f, 0.28f, 0.2f), 0.1f);
            var dirt = Kit.Mat("SiteDirt", new Color(0.36f, 0.3f, 0.23f), 0.02f);
            var scaff = Kit.Mat("Scaffold", modern ? new Color(0.62f, 0.62f, 0.64f) : new Color(0.45f, 0.36f, 0.24f), 0.4f, modern ? 0.7f : 0f);
            var plank = Kit.Mat("Plank", new Color(0.55f, 0.44f, 0.3f), 0.1f);
            // the levelled lot
            Kit.Part(transform, PrimitiveType.Cube, dirt, new Vector3(0, rise * 0.5f - 0.4f, 0), new Vector3(34f, rise + 1f, 34f), default, false);
            float baseY = rise + 0.1f;
            int floors = 3 + rnd.Next(modern ? 6 : 2);
            float fh = 3.3f, w = 16f, d = 12f;
            for (int f = 0; f < floors; f++)
            {
                float y = baseY + f * fh;
                Kit.Part(transform, PrimitiveType.Cube, modern ? concrete : brick, new Vector3(0, y + 0.15f, 0), new Vector3(w, 0.3f, d));
                for (int cx = 0; cx < 4; cx++) for (int cz = 0; cz < 3; cz++)
                    if (f < floors - 1 || (cx + cz) % 2 == 0)
                        Kit.Part(transform, PrimitiveType.Cube, modern ? concrete : brick, new Vector3(-w * 0.5f + 0.3f + cx * (w - 0.6f) / 3f, y + fh * 0.5f + 0.15f, -d * 0.5f + 0.3f + cz * (d - 0.6f) / 2f), new Vector3(0.45f, fh, 0.45f));
                if (!modern && f < floors - 1) { Kit.Part(transform, PrimitiveType.Cube, brick, new Vector3(0, y + fh * 0.5f, -d * 0.5f + 0.15f), new Vector3(w, fh, 0.3f)); Kit.Part(transform, PrimitiveType.Cube, brick, new Vector3(-w * 0.5f + 0.15f, y + fh * 0.5f, 0), new Vector3(0.3f, fh, d)); }
            }
            // scaffolding on two faces: standards, ledgers and a plank walk at each lift
            float sh = floors * fh + 1f;
            foreach (var (o, along, n) in new[] { (new Vector3(0, 0, d * 0.5f + 1.3f), Vector3.right, w), (new Vector3(w * 0.5f + 1.3f, 0, 0), Vector3.forward, d) })
            {
                for (float u = -n * 0.5f; u <= n * 0.5f + 0.01f; u += 2.5f)
                    foreach (float off in new[] { 0f, 1.2f })
                    {
                        var p = o + along * u + (o.normalized * off);
                        Kit.Part(transform, PrimitiveType.Cylinder, scaff, p + Vector3.up * (baseY + sh * 0.5f), new Vector3(0.07f, sh * 0.5f, 0.07f));
                    }
                for (float y = 2f; y < sh; y += 2f)
                {
                    var c = o + o.normalized * 0.6f + Vector3.up * (baseY + y);
                    Kit.Part(transform, PrimitiveType.Cube, plank, c, along * n + o.normalized * 1.3f + Vector3.up * 0.06f);
                    Kit.Part(transform, PrimitiveType.Cube, scaff, c + o.normalized * 0.6f + Vector3.up * 1f, along * n + new Vector3(0.06f, 0.06f, 0.06f));
                }
            }
            // a tower crane beside the block
            var craneM = Kit.Mat(modern ? "CraneYellow" : "CraneTimber", modern ? new Color(0.85f, 0.65f, 0.08f) : new Color(0.35f, 0.27f, 0.18f), 0.35f, modern ? 0.3f : 0f);
            var foot = new Vector3(-w * 0.5f - 5f, baseY, -d * 0.5f - 4f);
            mastH = modern ? floors * fh + 14f : floors * fh + 6f;
            jibLen = modern ? 34f : 14f;
            if (modern) Kit.Lattice(transform, craneM, foot, 1.8f, mastH, 2.6f, 0.16f);
            else Kit.Part(transform, PrimitiveType.Cube, craneM, foot + Vector3.up * mastH * 0.5f, new Vector3(0.6f, mastH, 0.6f));
            slew = new GameObject("Slewing").transform; slew.SetParent(transform, false); slew.localPosition = foot + Vector3.up * mastH;
            Kit.Part(slew, PrimitiveType.Cube, craneM, new Vector3(0, 0.6f, jibLen * 0.5f), new Vector3(1.2f, 1.2f, jibLen));
            Kit.Part(slew, PrimitiveType.Cube, craneM, new Vector3(0, 0.6f, -6f), new Vector3(1.2f, 1.0f, 12f));
            Kit.Part(slew, PrimitiveType.Cube, concrete, new Vector3(0, 0.2f, -11f), new Vector3(2.6f, 2.2f, 2f));
            Kit.Part(slew, PrimitiveType.Cube, Kit.Mat("CraneCab", new Color(0.9f, 0.9f, 0.88f), 0.4f), new Vector3(1.3f, -0.6f, 1f), new Vector3(1.4f, 2f, 1.8f));
            if (modern)
            {
                Kit.Lattice(slew, craneM, new Vector3(0, 1.2f, 0), 1.2f, 5f, 2.5f, 0.12f);
                Kit.Bar(slew, Kit.Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0.5f, 0.8f), new Vector3(0, 6.2f, 0), new Vector3(0, 1.2f, jibLen * 0.7f), 0.05f);
                Kit.Bar(slew, Kit.Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0.5f, 0.8f), new Vector3(0, 6.2f, 0), new Vector3(0, 1.2f, -11f), 0.05f);
                foreach (float z in new[] { 0f, -11f }) Kit.Part(slew, PrimitiveType.Sphere, CityView.Glow(new Color(3f, 0.2f, 0.15f)), new Vector3(0, 6.4f + z * 0f, z), Vector3.one * 0.3f, default, false);
            }
            trolley = new GameObject("Trolley").transform; trolley.SetParent(slew, false); trolley.localPosition = new Vector3(0, 0f, jibLen * 0.6f);
            Kit.Part(trolley, PrimitiveType.Cube, craneM, new Vector3(0, -0.15f, 0), new Vector3(1.6f, 0.3f, 1.4f));
            cable = Kit.Part(trolley, PrimitiveType.Cube, Kit.Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0.5f, 0.8f), Vector3.zero, new Vector3(0.06f, 1f, 0.06f)).transform;
            hook = new GameObject("Hook").transform; hook.SetParent(trolley, false);
            Kit.Part(hook, PrimitiveType.Cube, Kit.Mat("HookBlock", new Color(0.85f, 0.55f, 0.1f), 0.4f), Vector3.zero, new Vector3(0.5f, 0.7f, 0.35f));
            var steel = Kit.Mat("SteelBundle", new Color(0.35f, 0.2f, 0.12f), 0.5f, 0.6f);
            for (int k = 0; k < 4; k++) Kit.Part(hook, PrimitiveType.Cube, modern ? steel : plank, new Vector3((k % 2) * 0.25f - 0.12f, -1.6f - (k / 2) * 0.22f, 0), new Vector3(0.2f, 0.2f, 6f));
            foreach (float x in new[] { -1f, 1f }) Kit.Bar(hook, Kit.Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0.5f, 0.8f), Vector3.down * 0.3f, new Vector3(0, -1.5f, x * 2.6f), 0.03f);
            // builders: on the top deck and down on the lot
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv != null)
            {
                string[] clips = { "Fixing_Kneeling", "TreeChopping_Loop", "Idle_Talking_Loop", "Fixing_Kneeling", "Idle_FoldArms_Loop" };
                Vector3[] spots = { new Vector3(-3f, baseY + (floors - 1) * fh + 0.3f, 1f), new Vector3(4f, baseY + (floors - 1) * fh + 0.3f, -2f), new Vector3(-8f, baseY, 10f), new Vector3(2f, baseY + (floors - 2) * fh + 0.3f, 3f), new Vector3(-12f, baseY, 8f) };
                for (int k = 0; k < spots.Length; k++)
                {
                    var man = cv.MakeExtra(seed * 13 + k, (int)era, transform);
                    if (man == null) continue;
                    man.transform.localPosition = spots[k];
                    man.transform.localRotation = Quaternion.Euler(0, rnd.Next(360), 0);
                    cv.PlayExtra(man, clips[k], (float)rnd.NextDouble());
                }
            }
            t = (float)rnd.NextDouble() * 60f;
        }

        public void Snap(float at) { t = at * 60f; Update(); }

        void Update()
        {
            if (slew == null) return;
            t = Mathf.Repeat(t + Kit.Dt, 60f);
            // a minute's round: hook up from the lot, slew round to the deck, lower, lift away, slew back
            float S(float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
            float yawA = 150f, yawB = 20f;
            float yawNow = t < 10f ? yawA : t < 25f ? Mathf.Lerp(yawA, yawB, S(10f, 25f)) : t < 40f ? yawB : Mathf.Lerp(yawB, yawA, S(40f, 55f));
            float low = t < 8f ? 1f - S(0f, 8f) : t < 25f ? 0f : t < 33f ? S(25f, 33f) * 0.6f : t < 40f ? 0.6f - S(33f, 40f) * 0.6f : t < 55f ? 0f : S(55f, 60f);
            slew.localRotation = Quaternion.Euler(0, yawNow, 0);
            trolley.localPosition = new Vector3(0, 0f, jibLen * (t > 20f && t < 45f ? 0.7f : 0.85f));
            float rope = Mathf.Lerp(3f, mastH - 2f, low);
            hook.localPosition = new Vector3(0, -rope, 0);
            cable.localPosition = new Vector3(0, -rope * 0.5f, 0); cable.localScale = new Vector3(0.06f, Mathf.Max(0.1f, rope), 0.06f);
            hook.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.3f) * 15f, 0);
        }
    }

    /// <summary>
    /// A tram line down the longest straight street: rails set in the road, a wire overhead on poles, and a two-part
    /// tram running end to end, stopping at the stops along the way and reversing at the ends (it has a cab at each).
    /// </summary>
    public class Tramway : MonoBehaviour
    {
        readonly List<Vector3> line = new List<Vector3>(); readonly List<float> at = new List<float>();
        float length, s, v, dirSign = 1f, wait; readonly List<float> stops = new List<float>();
        Transform carA, carB; readonly List<Transform> wheels = new List<Transform>();
        const float VMax = 8f;
        public static Tramway Any; public Transform Tram => carA;
        static readonly Dictionary<int, Tramway> byTribe = new Dictionary<int, Tramway>();
        public static Tramway For(int tribe) => byTribe.TryGetValue(tribe, out var r) && r != null ? r : null;

        public static Tramway Build(Transform root, World world, List<Vector3> nodes, float lane, Era era, int seed, int tribe)
        {
            if (nodes == null || nodes.Count < 4) return null;
            var go = new GameObject("Tramway"); go.transform.SetParent(root, false);
            var tw = go.AddComponent<Tramway>();
            // along the line, in the right-hand lane of the way out
            Vector3 d = nodes[nodes.Count - 1] - nodes[0]; d.y = 0f; d.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, d);
            for (int i = 0; i < nodes.Count; i++)
            {
                var p = nodes[i] + right * lane; p.y = world.HeightAt(new Vec2(p.x, p.z)) + 0.04f;
                tw.line.Add(p);
            }
            tw.at.Add(0f); for (int i = 1; i < tw.line.Count; i++) tw.at.Add(tw.at[i - 1] + (tw.line[i] - tw.line[i - 1]).magnitude);
            tw.length = tw.at[tw.at.Count - 1];
            for (float x = 60f; x < tw.length - 30f; x += 130f) tw.stops.Add(x);
            tw.Lay(world, era, seed);
            Any = tw; byTribe[tribe] = tw;
            return tw;
        }

        Vector3 Pos(float x, out Vector3 f)
        {
            x = Mathf.Clamp(x, 0f, length);
            int i = 1; while (i < at.Count - 1 && at[i] < x) i++;
            float u = Mathf.InverseLerp(at[i - 1], at[i], x);
            f = (line[i] - line[i - 1]).normalized;
            return Vector3.Lerp(line[i - 1], line[i], u);
        }

        void Lay(World world, Era era, int seed)
        {
            var steel = Kit.Mat("TramRail", new Color(0.5f, 0.49f, 0.47f), 0.7f, 0.9f);
            var dark = Kit.Mat("TramGroove", new Color(0.12f, 0.12f, 0.12f), 0.2f);
            var pole = Kit.Mat("TramPole", new Color(0.18f, 0.22f, 0.2f), 0.4f, 0.5f);
            var wire = Kit.Mat("Wire", new Color(0.12f, 0.1f, 0.08f), 0.4f, 0.8f);
            var rails = new GameObject("Tram rails").transform; rails.SetParent(transform, false);
            Vector3 lastW = default; bool hasW = false;
            for (float x = 0f; x < length; x += 8f)
            {
                var a = Pos(x, out var f); var b = Pos(Mathf.Min(length, x + 8f), out _);
                var r = Vector3.Cross(Vector3.up, f).normalized;
                foreach (float side in new[] { -0.7175f, 0.7175f })
                {
                    Kit.Bar(rails, dark, a + r * side, b + r * side, 0.09f).transform.localScale = new Vector3(0.1f, 0.012f, (b - a).magnitude);
                    Kit.Bar(rails, steel, a + r * (side + 0.03f) + Vector3.up * 0.006f, b + r * (side + 0.03f) + Vector3.up * 0.006f, 0.03f).transform.localScale = new Vector3(0.035f, 0.008f, (b - a).magnitude);
                }
            }
            for (float x = 0f; x <= length; x += 30f)
            {
                var p = Pos(x, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                var foot = p + r * 4.2f; foot.y = world.HeightAt(new Vec2(foot.x, foot.z));
                Kit.Bar(transform, pole, foot, foot + Vector3.up * 6.6f, 0.2f);
                Kit.Bar(transform, pole, foot + Vector3.up * 6.3f, p + Vector3.up * 6.3f - r * 0.4f, 0.07f);
                var wp = p + Vector3.up * 6.0f;
                if (hasW) Kit.Bar(transform, wire, lastW, wp, 0.025f);
                lastW = wp; hasW = true;
            }
            foreach (var x in stops)
            {
                var p = Pos(x, out var f); var r = Vector3.Cross(Vector3.up, f).normalized;
                var sign = Kit.Part(transform, PrimitiveType.Cube, Kit.Mat("TramStop", new Color(0.85f, 0.7f, 0.1f), 0.3f), p + r * 3.6f + Vector3.up * 2.4f, new Vector3(0.06f, 0.4f, 0.5f));
                sign.transform.rotation = Quaternion.LookRotation(f);
                Kit.Bar(transform, pole, p + r * 3.6f, p + r * 3.6f + Vector3.up * 2.2f, 0.07f);
            }
            bool old = era < Era.Modern;
            var bodyM = Kit.Mat(old ? "TramCream" : "TramRed", old ? new Color(0.82f, 0.76f, 0.58f) : new Color(0.7f, 0.1f, 0.08f), 0.5f);
            var lowerM = Kit.Mat(old ? "TramGreen" : "TramWhite", old ? new Color(0.15f, 0.3f, 0.2f) : new Color(0.88f, 0.88f, 0.86f), 0.5f);
            var glass = Kit.Mat("TramGlass", new Color(0.07f, 0.09f, 0.1f), 0.9f);
            Transform Car(string nm, bool cab)
            {
                var c = new GameObject(nm).transform; c.SetParent(transform, false);
                Kit.Part(c, PrimitiveType.Cube, lowerM, new Vector3(0, 0.9f, 0), new Vector3(2.4f, 1.1f, 10f));
                Kit.Part(c, PrimitiveType.Cube, bodyM, new Vector3(0, 2.2f, 0), new Vector3(2.4f, 1.5f, 10f));
                Kit.Part(c, PrimitiveType.Cube, glass, new Vector3(0, 2.3f, 0), new Vector3(2.42f, 0.95f, 9.2f));
                Kit.Part(c, PrimitiveType.Cube, Kit.Mat("TramRoof", new Color(0.3f, 0.3f, 0.32f), 0.3f), new Vector3(0, 3.05f, 0), new Vector3(2.2f, 0.2f, 9.8f));
                if (cab) Kit.Part(c, PrimitiveType.Cube, glass, new Vector3(0, 2.25f, 5.01f), new Vector3(2.1f, 1.1f, 0.05f));
                foreach (float z in new[] { -3.6f, 3.6f })
                    foreach (float x in new[] { -0.72f, 0.72f })
                    {
                        var piv = new GameObject("Wheel").transform; piv.SetParent(c, false); piv.localPosition = new Vector3(x, 0.34f, z);
                        Kit.Part(piv, PrimitiveType.Cylinder, Kit.Mat("TramWheel", new Color(0.15f, 0.15f, 0.15f), 0.5f, 0.6f), Vector3.zero, new Vector3(0.68f, 0.04f, 0.68f), new Vector3(0, 0, 90));
                        Kit.Part(piv, PrimitiveType.Cube, steel, new Vector3(Mathf.Sign(x) * 0.03f, 0, 0), new Vector3(0.02f, 0.6f, 0.05f));
                        wheels.Add(piv);
                    }
                foreach (float x in new[] { -0.8f, 0.8f }) Kit.Part(c, PrimitiveType.Sphere, CityView.Glow(new Color(1f, 0.92f, 0.75f) * 2.5f), new Vector3(x, 1.2f, 5.02f), new Vector3(0.2f, 0.2f, 0.05f), default, false);
                return c;
            }
            carA = Car("Tram", true); carB = Car("Tram rear", true);
            carB.GetChild(carB.childCount - 1).localPosition = new Vector3(0.8f, 1.2f, -5.02f);
            // the pantograph on the front car, up to the wire
            Kit.Bar(carA, steel, new Vector3(0, 3.15f, 1.5f), new Vector3(0, 4.6f, 0.4f), 0.06f);
            Kit.Bar(carA, steel, new Vector3(0, 4.6f, 0.4f), new Vector3(0, 5.95f, 1.2f), 0.06f);
            Kit.Part(carA, PrimitiveType.Cube, steel, new Vector3(0, 5.97f, 1.2f), new Vector3(1.4f, 0.04f, 0.1f));
            s = new System.Random(seed).Next(0, Mathf.Max(1, (int)length));
        }

        /// <summary>For the visual test: the tram waiting at its first stop.</summary>
        public void Snap() { if (stops.Count > 0) { s = stops[0]; v = 0f; wait = 8f; dirSign = 1f; Place(); } }

        void Update()
        {
            if (carA == null) return;
            float dt = Kit.Dt;
            if (wait > 0f) { wait -= dt; v = 0f; }
            else
            {
                // the next stop or the end of the line ahead
                float target = dirSign > 0 ? length - 1f : 11.5f;
                foreach (var x in stops) if ((x - s) * dirSign > 0.5f && Mathf.Abs(x - s) < Mathf.Abs(target - s)) target = x;
                float ahead = Mathf.Abs(target - s);
                float want = Mathf.Min(VMax, Mathf.Sqrt(2f * 0.9f * ahead) + 0.3f);
                v = Mathf.MoveTowards(v, want, 1.1f * dt);
                s += dirSign * v * dt;
                if (Mathf.Abs(target - s) < 0.4f)
                {
                    s = target; v = 0f; wait = 10f;
                    if (target <= 11.51f || target >= length - 1.01f) dirSign = -dirSign;      // drive from the other cab
                }
            }
            Place();
        }

        void Place()
        {
            // the cab car at s, the second car coupled behind it; going back, it simply leads
            var pa = Pos(s, out var f); var pb = Pos(s - 10.4f, out var fb);
            carA.SetPositionAndRotation(pa, Quaternion.LookRotation(f));
            carB.SetPositionAndRotation(pb, Quaternion.LookRotation(fb));
            foreach (var w in wheels) if (w != null) w.Rotate(Vector3.right, v * Kit.Dt / 0.34f * Mathf.Rad2Deg, Space.Self);
        }
    }

    /// <summary>
    /// The space-age maglev: a white beam on slim pylons ten metres over the main street, and a three-car pod train
    /// gliding along it at speed, easing to a stop at each end and setting off back.
    /// </summary>
    public class Skyway : MonoBehaviour
    {
        readonly List<Vector3> line = new List<Vector3>(); readonly List<float> at = new List<float>();
        float length, s, v, dir = 1f, wait; readonly List<Transform> cars = new List<Transform>();
        public static Skyway Any; public Transform Lead => cars.Count > 0 ? cars[0] : null;
        static readonly Dictionary<int, Skyway> byTribe = new Dictionary<int, Skyway>();
        public static Skyway For(int tribe) => byTribe.TryGetValue(tribe, out var r) && r != null ? r : null;

        public static Skyway Build(Transform root, World world, List<Vector3> nodes, int seed, int tribe)
        {
            if (nodes == null || nodes.Count < 4) return null;
            float top = float.MinValue; foreach (var n in nodes) top = Mathf.Max(top, n.y);
            var go = new GameObject("Skyway"); go.transform.SetParent(root, false);
            var sw = go.AddComponent<Skyway>();
            // level-ish: ten metres over the ground, never dipping more than a few metres below the highest street
            foreach (var n in nodes) sw.line.Add(new Vector3(n.x, Mathf.Max(n.y + 10f, top + 4f), n.z));
            for (int pass = 0; pass < 4; pass++) for (int i = 1; i < sw.line.Count - 1; i++) { var p = sw.line[i]; p.y = Mathf.Max(p.y, (sw.line[i - 1].y + sw.line[i + 1].y) * 0.5f); sw.line[i] = p; }
            sw.at.Add(0f); for (int i = 1; i < sw.line.Count; i++) sw.at.Add(sw.at[i - 1] + (sw.line[i] - sw.line[i - 1]).magnitude);
            sw.length = sw.at[sw.at.Count - 1];
            sw.Lay(world);
            Any = sw; byTribe[tribe] = sw;
            return sw;
        }

        Vector3 Pos(float x, out Vector3 f)
        {
            x = Mathf.Clamp(x, 0f, length);
            int i = 1; while (i < at.Count - 1 && at[i] < x) i++;
            f = (line[i] - line[i - 1]).normalized;
            return Vector3.Lerp(line[i - 1], line[i], Mathf.InverseLerp(at[i - 1], at[i], x));
        }

        void Lay(World world)
        {
            var white = Kit.Mat("SkywayWhite", new Color(0.9f, 0.91f, 0.92f), 0.6f, 0.1f);
            var glass = Kit.Mat("PodGlass", new Color(0.06f, 0.09f, 0.12f), 0.95f, 0.2f);
            for (float x = 0f; x < length; x += 6f)
            {
                var a = Pos(x, out _); var b = Pos(Mathf.Min(length, x + 6f), out _);
                Kit.Bar(transform, white, a, b, 1f).transform.localScale = new Vector3(1.6f, 0.9f, (b - a).magnitude + 0.05f);
            }
            for (float x = 0f; x <= length; x += 28f)
            {
                var p = Pos(x, out _); float gy = world.HeightAt(new Vec2(p.x, p.z));
                Kit.Bar(transform, white, new Vector3(p.x, gy, p.z), p - Vector3.up * 0.4f, 0.7f);
            }
            var strip = CityView.Glow(new Color(0.3f, 0.8f, 1f) * 2.5f);
            for (int c = 0; c < 3; c++)
            {
                var car = new GameObject("Pod car").transform; car.SetParent(transform, false);
                Kit.Part(car, PrimitiveType.Capsule, white, new Vector3(0, 1.9f, 0), new Vector3(2.6f, 6f, 2.6f), new Vector3(90, 0, 0));
                Kit.Part(car, PrimitiveType.Cube, glass, new Vector3(0, 2.3f, 0), new Vector3(2.64f, 0.7f, 8.4f));
                Kit.Part(car, PrimitiveType.Cube, strip, new Vector3(0, 1.2f, 0), new Vector3(2.65f, 0.08f, 9f), default, false);
                cars.Add(car);
            }
            s = length * 0.3f;
        }

        public void Snap() { s = length * 0.5f; v = 25f; Place(); }

        void Update()
        {
            if (cars.Count == 0) return;
            float dt = Kit.Dt;
            if (wait > 0f) { wait -= dt; return; }
            float end = dir > 0 ? length - 2f : 26f;
            float ahead = Mathf.Abs(end - s);
            v = Mathf.MoveTowards(v, Mathf.Min(30f, Mathf.Sqrt(2f * 1.2f * ahead) + 0.5f), 1.5f * dt);
            s += dir * v * dt;
            if ((dir > 0 && s >= end) || (dir < 0 && s <= end)) { s = end; v = 0f; wait = 15f; dir = -dir; }
            Place();
        }

        void Place()
        {
            for (int i = 0; i < cars.Count; i++)
            {
                var p = Pos(s - i * 12f, out var f);
                cars[i].SetPositionAndRotation(p, Quaternion.LookRotation(f));
            }
        }
    }
}
