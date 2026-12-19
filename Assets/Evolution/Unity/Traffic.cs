using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>
    /// Town traffic on the street grid. Cars, buses and lorries of the age drive on the right, turn at the junctions,
    /// keep their distance and stop behind each other, take turns across a junction, and stop for anyone walking in
    /// the road. How many are out follows the hour (rush hours morning and evening, nearly empty at night); the
    /// rest stand parked at the kerb. Wheels turn with the distance driven; lamps come on after dark.
    /// </summary>
    public class TrafficNet : MonoBehaviour
    {
        // ---------------------------------------------------------------- the street graph
        readonly Dictionary<(int, int), int> nodeIndex = new Dictionary<(int, int), int>();
        readonly List<Vector3> nodePos = new List<Vector3>();
        readonly List<List<int>> links = new List<List<int>>();
        World world;
        float laneW, kerbW;
        int tribe;
        Vector3 centre; float radius;

        class Veh
        {
            public GameObject go; public Transform[] wheels; public Renderer[] lamps;
            public int a, b, next = -1; public float s, len, speed, maxSpeed, length, wheelR, spin, waited;
            public bool parked; public float parkS; public Vector3 vis; public Quaternion rot; public bool placed;
            public CreatureView.Steed horse; public float stride;      // a horse in the shafts
        }
        readonly List<Veh> vehicles = new List<Veh>();
        readonly Dictionary<int, (Veh who, float t)> reserved = new Dictionary<int, (Veh, float)>();
        System.Random rnd;

        public static int Moving, Parked, Stops;       // for the visual test
        public static TrafficNet Any;
        static readonly Dictionary<int, TrafficNet> byTribe = new Dictionary<int, TrafficNet>();
        /// <summary>The traffic of a tribe's town (null if it has none).</summary>
        public static TrafficNet For(int tribe) => byTribe.TryGetValue(tribe, out var n) && n != null ? n : null;

        /// <summary>The street segments of the town grid: corners (x, y) and edges along x (dir 0) or y (dir 1).</summary>
        public void Init(World w, int tribeId, Vec2 gridCentre, float cell, float roadWidth, IEnumerable<(int x, int y, int dir)> edges, int seed)
        {
            world = w; tribe = tribeId; laneW = roadWidth * 0.25f; kerbW = roadWidth * 0.5f - 1.05f;
            rnd = new System.Random(seed);
            int Node(int x, int y)
            {
                if (nodeIndex.TryGetValue((x, y), out int i)) return i;
                i = nodePos.Count; nodeIndex[(x, y)] = i;
                var p = gridCentre + new Vec2((x - 0.5f) * cell, (y - 0.5f) * cell);
                nodePos.Add(new Vector3(p.x, w.HeightAt(p), p.y)); links.Add(new List<int>());
                return i;
            }
            foreach (var (x, y, dir) in edges)
            {
                int a = Node(x, y), b = dir == 0 ? Node(x + 1, y) : Node(x, y + 1);
                if (!links[a].Contains(b)) links[a].Add(b);
                if (!links[b].Contains(a)) links[b].Add(a);
            }
            Vector3 sum = Vector3.zero; foreach (var p in nodePos) sum += p;
            centre = nodePos.Count > 0 ? sum / nodePos.Count : Vector3.zero;
            foreach (var p in nodePos) radius = Mathf.Max(radius, (p - centre).magnitude);
            Any = this; byTribe[tribeId] = this;
        }

        public int NodeCount => nodePos.Count;
        public float Reach => radius; public Vector3 Middle => centre;

        /// <summary>Puts a vehicle on a random street, driving or parked.</summary>
        public void Add(GameObject go, Transform[] wheels, Renderer[] lamps, float maxSpeed, float length, float wheelR, CreatureView.Steed horse = null, float stride = 1.4f)
        {
            if (nodePos.Count < 2) { Destroy(go); return; }
            int a, guard = 0;
            do a = rnd.Next(nodePos.Count); while (links[a].Count == 0 && ++guard < 50);
            if (links[a].Count == 0) { Destroy(go); return; }
            int b = links[a][rnd.Next(links[a].Count)];
            var v = new Veh { go = go, wheels = wheels, lamps = lamps, a = a, b = b, maxSpeed = maxSpeed, length = length, wheelR = wheelR, horse = horse, stride = stride };
            v.len = Vector3.Distance(nodePos[a], nodePos[b]);
            v.s = (float)rnd.NextDouble() * v.len; v.parkS = v.s;
            go.transform.SetParent(transform, true);
            vehicles.Add(v);
        }

        // ---------------------------------------------------------------- the hour

        /// <summary>The share of the town's vehicles out on the road at this hour.</summary>
        static float Busy(float h)
        {
            if (h < 5f) return 0.12f;
            if (h < 7f) return Mathf.Lerp(0.12f, 0.6f, (h - 5f) / 2f);
            if (h < 9.5f) return 1f;                          // the morning rush
            if (h < 16f) return 0.62f;
            if (h < 19f) return 1f;                           // and the evening one
            if (h < 23f) return Mathf.Lerp(0.6f, 0.2f, (h - 19f) / 4f);
            return 0.15f;
        }
        public static float BusyNow(World w) => Busy(w.HourOfDay);
        public static bool TestRush, TestHold;

        // ---------------------------------------------------------------- driving

        readonly List<Vector3> walkers = new List<Vector3>();
        float walkerScan;

        void Update()
        {
            if (world == null || vehicles.Count == 0) return;
            float dt = TestHold ? 0f : Mathf.Min(Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f), 0.5f);
            var cam = Camera.main;
            bool near = cam != null && (cam.transform.position - centre).sqrMagnitude < (radius + 600f) * (radius + 600f);
            if (!near) return;                                  // nobody watching this town: leave it as it is
            float busy = TestRush ? 1f : Busy(world.HourOfDay);
            int driving = Mathf.Clamp(Mathf.RoundToInt(vehicles.Count * busy), 1, vehicles.Count);
            bool lit = CityView.NightNow > 0.3f;
            // people on foot in this town (not the ones at the wheel): the cars stop for them
            walkerScan -= dt;
            if (walkerScan <= 0f && EvolutionGame.Instance != null && EvolutionGame.Instance.Sim != null)
            {
                walkerScan = 0.4f; walkers.Clear();
                foreach (var p in EvolutionGame.Instance.Sim.AliveNow)
                {
                    if (p.driving) continue;
                    var wp = new Vector3(p.pos.x, 0f, p.pos.y);
                    if ((wp - new Vector3(centre.x, 0f, centre.z)).sqrMagnitude < (radius + 30f) * (radius + 30f)) walkers.Add(wp);
                }
            }
            Moving = 0; Parked = 0;
            float now = Time.time;
            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                if (v.go == null) continue;
                bool shouldDrive = i < driving;
                if (!shouldDrive)
                {
                    if (!v.parked) { v.parked = true; v.parkS = v.s; v.speed = 0f; Release(v); }
                    Place(v, dt, true);
                    Parked++;
                    SetLamps(v, false, false);
                    v.horse?.Play("Idle", 1f);
                    continue;
                }
                if (v.parked) { v.parked = false; v.s = v.parkS; }
                Drive(v, dt, now);
                Place(v, dt, false);
                Moving++;
                SetLamps(v, lit, v.speed < 0.5f);
                if (v.horse != null) { if (v.speed < 0.25f) v.horse.Play("Idle", 1f); else v.horse.Play("Walk", Mathf.Clamp(v.speed / Mathf.Max(0.3f, v.stride), 0.3f, 2.4f)); }
            }
        }

        void Drive(Veh v, float dt, float now)
        {
            Vector3 A = nodePos[v.a], B = nodePos[v.b];
            v.len = Mathf.Max(0.5f, Vector3.Distance(A, B));
            float remaining = v.len - v.s;
            if (v.next < 0 && remaining < 14f)
            {
                var opts = links[v.b];
                if (opts.Count <= 1) v.next = v.a;              // a dead end: turn round
                else { do v.next = opts[rnd.Next(opts.Count)]; while (v.next == v.a); }
            }
            float target = v.maxSpeed;
            bool turning = v.next >= 0 && v.next != v.a && Vector3.Angle(B - A, nodePos[v.next] - B) > 30f;
            if (remaining < 12f && (turning || v.next == v.a)) target = Mathf.Min(target, 4.5f);       // slow for the corner
            // the one ahead on this street, or just round the corner
            float gap = float.MaxValue, leadSpeed = 0f;
            foreach (var o in vehicles)
            {
                if (o == v || o.parked || o.go == null) continue;
                if (o.a == v.a && o.b == v.b && o.s > v.s) { float g = o.s - v.s - (o.length + v.length) * 0.5f; if (g < gap) { gap = g; leadSpeed = o.speed; } }
                else if (v.next >= 0 && o.a == v.b && o.b == v.next) { float g = remaining + o.s - (o.length + v.length) * 0.5f; if (g < gap) { gap = g; leadSpeed = o.speed; } }
            }
            if (gap < 2.5f) target = 0f;
            else if (gap < 9f + v.speed) target = Mathf.Min(target, leadSpeed * 0.9f, (gap - 2.5f) * 0.8f);
            // one at a time across a junction; nobody holds it for ever
            if (remaining < 7f)
            {
                if (reserved.TryGetValue(v.b, out var r) && r.who != v && r.who != null && !r.who.parked && now - r.t < 6f && v.waited < 5f)
                { target = Mathf.Min(target, Mathf.Max(0f, (remaining - 4.5f) * 0.8f)); v.waited += dt; Stops++; }
                else { reserved[v.b] = (v, now); v.waited = 0f; }
            }
            // someone walking in the road ahead
            if (walkers.Count > 0)
            {
                Vector3 dir = (B - A) / v.len, right = Vector3.Cross(Vector3.up, dir);
                Vector3 here = A + dir * v.s + right * laneW; here.y = 0f;
                foreach (var w in walkers)
                {
                    Vector3 d = w - here; d.y = 0f;
                    float ahead = Vector3.Dot(d, new Vector3(dir.x, 0f, dir.z)), side = Mathf.Abs(Vector3.Dot(d, right));
                    if (ahead > 0f && ahead < 11f && side < 2.2f) { target = Mathf.Min(target, Mathf.Max(0f, (ahead - 3.5f) * 0.7f)); Stops++; }
                }
            }
            v.speed = target > v.speed ? Mathf.Min(target, v.speed + 2.8f * dt) : Mathf.Max(target, v.speed - 7f * dt);
            v.s += v.speed * dt;
            if (v.s >= v.len && v.next >= 0)
            {
                v.s -= v.len; int old = v.a; v.a = v.b; v.b = v.next; v.next = -1;
                v.len = Mathf.Max(0.5f, Vector3.Distance(nodePos[v.a], nodePos[v.b]));
                if (v.s > v.len) v.s = v.len * 0.5f;
            }
            else if (v.s >= v.len) v.s = v.len;
            // let go of the junction behind once clear of it
            if (v.s > 6f && reserved.TryGetValue(v.a, out var rr) && rr.who == v) reserved.Remove(v.a);
        }

        void Release(Veh v)
        {
            if (reserved.TryGetValue(v.a, out var r) && r.who == v) reserved.Remove(v.a);
            if (reserved.TryGetValue(v.b, out var r2) && r2.who == v) reserved.Remove(v.b);
        }

        /// <summary>Where the body goes: in the right-hand lane (or at the kerb when parked), on the ground, eased
        /// round the corners; wheels turned by the distance covered.</summary>
        void Place(Veh v, float dt, bool parked)
        {
            Vector3 A = nodePos[v.a], B = nodePos[v.b];
            float len = Mathf.Max(0.5f, Vector3.Distance(A, B));
            Vector3 dir = (B - A) / len, right = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0f, dir.z)).normalized;
            float s = parked ? Mathf.Clamp(v.parkS, 6f, len - 6f) : v.s;
            Vector3 p = A + dir * s + right * (parked ? kerbW : laneW);
            p.y = world.HeightAt(new Vec2(p.x, p.z)) + 0.02f;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            var want = Quaternion.LookRotation(flat.sqrMagnitude > 1e-4f ? flat : Vector3.forward);
            // the slope under the car: nose up a hill, down a dip
            float hf = world.HeightAt(new Vec2(p.x + flat.x * 1.5f, p.z + flat.z * 1.5f)) - world.HeightAt(new Vec2(p.x - flat.x * 1.5f, p.z - flat.z * 1.5f));
            want = want * Quaternion.Euler(-Mathf.Atan2(hf, 3f) * Mathf.Rad2Deg, 0f, 0f);
            if (!v.placed) { v.vis = p; v.rot = want; v.placed = true; }
            float k = 1f - Mathf.Exp(-dt * 7f);
            Vector3 before = v.vis;
            v.vis = Vector3.Lerp(v.vis, p, k);
            v.vis.y = Mathf.Max(v.vis.y, world.HeightAt(new Vec2(v.vis.x, v.vis.z)) + 0.02f);
            v.rot = Quaternion.Slerp(v.rot, want, 1f - Mathf.Exp(-dt * 5f));
            v.go.transform.SetPositionAndRotation(v.vis, v.rot);
            if (v.wheels != null && v.wheelR > 0f)
            {
                float moved = Vector3.Dot(v.vis - before, v.rot * Vector3.forward);
                v.spin = (v.spin + moved / v.wheelR * Mathf.Rad2Deg) % 360f;
                foreach (var w in v.wheels) if (w != null) w.localRotation = Quaternion.Euler(v.spin, 0f, 0f);
            }
        }

        static void SetLamps(Veh v, bool lit, bool braking)
        {
            if (v.lamps == null) return;
            foreach (var r in v.lamps)
            {
                if (r == null) continue;
                bool tail = r.name == "Tail";
                bool on = lit || (tail && braking && lit);
                if (r.enabled != on) r.enabled = on;
            }
        }

        /// <summary>For the visual test: the nearest vehicle on the move to a point, and where it is.</summary>
        public bool NearestMoving(Vector3 to, out Vector3 at, out Vector3 fwd) => NearestMoving(to, out at, out fwd, out _);
        public bool NearestMoving(Vector3 to, out Vector3 at, out Vector3 fwd, out GameObject go)
        {
            at = default; fwd = Vector3.forward; go = null; float best = float.MaxValue;
            foreach (var v in vehicles)
            {
                if (v.go == null || v.parked) continue;
                float d = (v.vis - to).sqrMagnitude;
                if (d < best) { best = d; at = v.vis; fwd = v.rot * Vector3.forward; go = v.go; }
            }
            return best < float.MaxValue;
        }

        /// <summary>For the visual test: the middle of a street near a point, and the way it runs.</summary>
        public bool StreetPoint(Vector3 near, out Vector3 at, out Vector3 dir)
        {
            at = default; dir = Vector3.forward; float best = float.MaxValue;
            for (int a = 0; a < nodePos.Count; a++)
                foreach (int b in links[a])
                {
                    var m = (nodePos[a] + nodePos[b]) * 0.5f;
                    float d = (m - near).sqrMagnitude;
                    if (d < best) { best = d; at = m; dir = (nodePos[b] - nodePos[a]).normalized; }
                }
            return best < float.MaxValue;
        }
    }

    /// <summary>Vehicles of each age, put together from simple shapes: the open motor car of the first years, the
    /// family saloon, the rounded hatchback, the low electric pod; buses and lorries. Wheels are separate so they
    /// can turn; the lamps are separate so they can be switched on.</summary>
    public static class VehicleMaker
    {
        public enum Kind { Vintage, Saloon, Hatch, Pod, Bus, Lorry, Wagon, Carriage }
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material M(string name, Color c, float gloss, float metal = 0f)
        {
            string key = $"{name}|{c}|{gloss}|{metal}";
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Standard")) { name = name, color = c, enableInstancing = true };
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            mats[key] = m;
            return m;
        }
        static Material head, tail;
        static Material Head => head != null ? head : head = CityView.Glow(new Color(1f, 0.93f, 0.78f) * 2.6f);
        static Material Tail => tail != null ? tail : tail = CityView.Glow(new Color(1f, 0.08f, 0.04f) * 1.8f);

        static GameObject P(Transform parent, PrimitiveType t, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadow = true)
        {
            var go = GameObject.CreatePrimitive(t); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static Kind KindFor(Era era, int i)
        {
            if (i % 11 == 5 && era >= Era.EnginesAndWires) return Kind.Bus;
            if (i % 7 == 3) return Kind.Lorry;
            // a mix of old and new on the road: the first open motor cars among the saloons, older saloons among the
            // hatchbacks, a few hatchbacks left among the pods
            if (era >= Era.SpaceAge) return i % 5 == 2 ? Kind.Hatch : Kind.Pod;
            if (era >= Era.Information) return i % 4 == 1 ? Kind.Saloon : Kind.Hatch;
            if (era >= Era.Modern) return i % 3 == 0 ? Kind.Vintage : Kind.Saloon;
            return Kind.Vintage;
        }

        static Color PaintFor(Kind k, Era era, int seed)
        {
            var r = new System.Random(seed * 31 + 7);
            Color[] pal = k == Kind.Vintage ? new[] { new Color(0.06f, 0.06f, 0.07f), new Color(0.1f, 0.18f, 0.12f), new Color(0.25f, 0.08f, 0.07f), new Color(0.12f, 0.13f, 0.2f) }
                : k == Kind.Pod ? new[] { new Color(0.9f, 0.91f, 0.93f), new Color(0.6f, 0.63f, 0.68f), new Color(0.15f, 0.16f, 0.2f), new Color(0.55f, 0.72f, 0.8f) }
                : k == Kind.Bus ? new[] { era >= Era.Information ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.62f, 0.07f, 0.06f), new Color(0.9f, 0.7f, 0.1f) }
                : new[] { new Color(0.6f, 0.05f, 0.05f), new Color(0.08f, 0.08f, 0.1f), new Color(0.85f, 0.85f, 0.85f), new Color(0.1f, 0.2f, 0.45f), new Color(0.45f, 0.45f, 0.47f), new Color(0.15f, 0.3f, 0.18f), new Color(0.75f, 0.68f, 0.5f), new Color(0.2f, 0.5f, 0.6f) };
            return pal[r.Next(pal.Length)];
        }

        /// <summary>A vehicle with its nose along +z and wheels on y = 0. Returns its length.</summary>
        public static GameObject Make(Kind kind, Era era, int seed, out Transform[] wheels, out Renderer[] lamps, out float length, out float wheelR, out float maxSpeed)
        {
            var root = new GameObject(kind.ToString());
            var paint = M("Paint", PaintFor(kind, era, seed), kind == Kind.Vintage ? 0.55f : 0.8f, kind == Kind.Pod ? 0.3f : 0.15f);
            var glass = M("Glass", new Color(0.08f, 0.1f, 0.12f), 0.95f);
            var chrome = M("Chrome", new Color(0.75f, 0.76f, 0.78f), 0.9f, 0.9f);
            var tyre = M("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.15f);
            var hub = M("Hub", new Color(0.55f, 0.56f, 0.58f), 0.6f, 0.6f);
            var black = M("Black", new Color(0.04f, 0.04f, 0.04f), 0.3f);
            var seat = M("Seat", new Color(0.3f, 0.18f, 0.1f), 0.3f);
            var t = root.transform;
            var ws = new List<Transform>(); var ls = new List<Renderer>();
            float W, L, r;
            void Wheel(float x, float z, float rad, float width, bool spokes)
            {
                var pivot = new GameObject("Wheel").transform; pivot.SetParent(t, false); pivot.localPosition = new Vector3(x, rad, z);
                P(pivot, PrimitiveType.Cylinder, tyre, Vector3.zero, new Vector3(rad * 2f, width * 0.5f, rad * 2f), new Vector3(0, 0, 90));
                float side = Mathf.Sign(x) * (width * 0.5f + 0.005f);
                P(pivot, PrimitiveType.Cylinder, hub, new Vector3(side, 0, 0), new Vector3(rad * (spokes ? 0.35f : 1.25f), 0.01f, rad * (spokes ? 0.35f : 1.25f)), new Vector3(0, 0, 90), false);
                // spokes or a bar across the hub, so the turning shows
                int n = spokes ? 6 : 2;
                for (int k = 0; k < n; k++)
                    P(pivot, PrimitiveType.Cube, spokes ? hub : black, new Vector3(side, 0, 0), new Vector3(0.012f, rad * (spokes ? 1.7f : 0.9f), spokes ? 0.025f : 0.06f), new Vector3(k * 180f / n, 0, 0), false);
                ws.Add(pivot);
            }
            void Lamp(Vector3 pos, Vector3 size, bool front)
            {
                var g = P(t, PrimitiveType.Cube, front ? Head : Tail, pos, size, default, false);
                g.name = front ? "Head" : "Tail";
                ls.Add(g.GetComponent<MeshRenderer>());
                // the unlit lens by day
                P(t, PrimitiveType.Cube, front ? chrome : M("TailLens", new Color(0.45f, 0.05f, 0.04f), 0.8f), pos, size * 0.98f, default, false);
            }
            switch (kind)
            {
                case Kind.Vintage:
                    W = 1.55f; L = 3.5f; r = 0.38f; maxSpeed = 7f;
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 0.45f, 0), new Vector3(1.1f, 0.18f, L));                       // chassis
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 0.8f, 1.05f), new Vector3(0.95f, 0.62f, 1.05f));                // bonnet
                    P(t, PrimitiveType.Cube, chrome, new Vector3(0, 0.82f, 1.6f), new Vector3(0.9f, 0.62f, 0.06f));                 // radiator
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 0.85f, -0.45f), new Vector3(1.35f, 0.62f, 1.9f));               // open body
                    P(t, PrimitiveType.Cube, seat, new Vector3(0, 1.05f, -0.2f), new Vector3(1.2f, 0.5f, 0.35f));                   // seat back
                    P(t, PrimitiveType.Cube, glass, new Vector3(0, 1.45f, 0.5f), new Vector3(1.1f, 0.5f, 0.03f), new Vector3(-8f, 0, 0), false);   // upright windscreen
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 1.25f, -1.25f), new Vector3(1.3f, 0.25f, 0.5f), new Vector3(20f, 0, 0));        // folded hood
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        P(t, PrimitiveType.Cube, black, new Vector3(sgn * 0.72f, 0.82f, 1.25f), new Vector3(0.3f, 0.05f, 0.9f), new Vector3(12f, 0, 0));    // front mudguard
                        P(t, PrimitiveType.Cube, black, new Vector3(sgn * 0.72f, 0.82f, -1.25f), new Vector3(0.3f, 0.05f, 0.9f), new Vector3(-12f, 0, 0));
                        P(t, PrimitiveType.Cube, black, new Vector3(sgn * 0.72f, 0.5f, 0f), new Vector3(0.3f, 0.04f, 1.6f));        // running board
                        Lamp(new Vector3(sgn * 0.38f, 1.05f, 1.68f), new Vector3(0.18f, 0.18f, 0.06f), true);
                    }
                    Lamp(new Vector3(0, 0.75f, -L * 0.5f - 0.02f), new Vector3(0.16f, 0.1f, 0.04f), false);
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.68f, 1.15f, r, 0.1f, true); Wheel(sgn * 0.68f, -1.15f, r, 0.1f, true); }
                    break;
                case Kind.Saloon:
                    W = 1.8f; L = 4.7f; r = 0.33f; maxSpeed = 12f;
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 0.62f, 0), new Vector3(W, 0.6f, L));
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 1.12f, -0.25f), new Vector3(W * 0.9f, 0.45f, 2.3f));         // the cabin
                    P(t, PrimitiveType.Cube, glass, new Vector3(0, 1.12f, 0.95f), new Vector3(W * 0.86f, 0.42f, 0.03f), new Vector3(-35f, 0, 0), false);
                    P(t, PrimitiveType.Cube, glass, new Vector3(0, 1.12f, -1.45f), new Vector3(W * 0.86f, 0.4f, 0.03f), new Vector3(35f, 0, 0), false);
                    for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, glass, new Vector3(sgn * W * 0.451f, 1.14f, -0.25f), new Vector3(0.02f, 0.34f, 2.0f), default, false);
                    P(t, PrimitiveType.Cube, chrome, new Vector3(0, 0.45f, L * 0.5f + 0.04f), new Vector3(W * 0.98f, 0.12f, 0.08f));
                    P(t, PrimitiveType.Cube, chrome, new Vector3(0, 0.45f, -L * 0.5f - 0.04f), new Vector3(W * 0.98f, 0.12f, 0.08f));
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.62f, 0.68f, L * 0.5f + 0.01f), new Vector3(0.28f, 0.16f, 0.04f), true); Lamp(new Vector3(sgn * 0.68f, 0.72f, -L * 0.5f - 0.01f), new Vector3(0.24f, 0.14f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.78f, 1.45f, r, 0.2f, false); Wheel(sgn * 0.78f, -1.45f, r, 0.2f, false); }
                    break;
                case Kind.Hatch:
                    W = 1.78f; L = 4.15f; r = 0.32f; maxSpeed = 12.5f;
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 0.6f, 0), new Vector3(W, 0.55f, L));
                    P(t, PrimitiveType.Sphere, paint, new Vector3(0, 1.0f, -0.2f), new Vector3(W * 0.94f, 0.8f, 3.1f));       // a rounded roof
                    P(t, PrimitiveType.Sphere, glass, new Vector3(0, 1.03f, -0.15f), new Vector3(W * 0.95f, 0.62f, 2.7f), default, false);
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 0.38f, 0), new Vector3(W + 0.02f, 0.12f, L + 0.04f));     // dark sills and bumpers
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.6f, 0.72f, L * 0.5f + 0.01f), new Vector3(0.36f, 0.1f, 0.04f), true); Lamp(new Vector3(sgn * 0.66f, 0.85f, -L * 0.5f - 0.01f), new Vector3(0.28f, 0.12f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.78f, 1.3f, r, 0.22f, false); Wheel(sgn * 0.78f, -1.3f, r, 0.22f, false); }
                    break;
                case Kind.Pod:
                    W = 1.85f; L = 4.4f; r = 0.3f; maxSpeed = 13f;
                    P(t, PrimitiveType.Sphere, paint, new Vector3(0, 0.72f, 0), new Vector3(W, 0.9f, L));                       // a smooth low shell
                    P(t, PrimitiveType.Sphere, glass, new Vector3(0, 0.98f, -0.1f), new Vector3(W * 0.82f, 0.62f, 2.6f), default, false);
                    var strip = P(t, PrimitiveType.Cube, Head, new Vector3(0, 0.72f, L * 0.49f), new Vector3(W * 0.8f, 0.05f, 0.05f), default, false); strip.name = "Head"; ls.Add(strip.GetComponent<MeshRenderer>());
                    var strip2 = P(t, PrimitiveType.Cube, Tail, new Vector3(0, 0.8f, -L * 0.49f), new Vector3(W * 0.85f, 0.05f, 0.05f), default, false); strip2.name = "Tail"; ls.Add(strip2.GetComponent<MeshRenderer>());
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.76f, 1.35f, r, 0.2f, false); Wheel(sgn * 0.76f, -1.35f, r, 0.2f, false); }
                    break;
                case Kind.Bus:
                    W = 2.5f; L = 11f; r = 0.5f; maxSpeed = 9f;
                    P(t, PrimitiveType.Cube, paint, new Vector3(0, 1.75f, 0), new Vector3(W, 2.6f, L));
                    for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, glass, new Vector3(sgn * W * 0.501f, 2.15f, 0.3f), new Vector3(0.02f, 0.95f, L * 0.86f), default, false);
                    P(t, PrimitiveType.Cube, glass, new Vector3(0, 2.0f, L * 0.501f), new Vector3(W * 0.9f, 1.3f, 0.02f), default, false);
                    P(t, PrimitiveType.Cube, M("Sign", new Color(0.1f, 0.1f, 0.1f), 0.5f), new Vector3(0, 2.85f, L * 0.502f), new Vector3(W * 0.7f, 0.3f, 0.02f), default, false);
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.95f, 0.75f, L * 0.5f + 0.01f), new Vector3(0.3f, 0.18f, 0.04f), true); Lamp(new Vector3(sgn * 1.0f, 0.9f, -L * 0.5f - 0.01f), new Vector3(0.22f, 0.3f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 1.05f, 3.6f, r, 0.3f, false); Wheel(sgn * 1.05f, -3.4f, r, 0.3f, false); }
                    break;
                case Kind.Wagon:
                case Kind.Carriage:
                    {
                        bool coach = kind == Kind.Carriage;
                        W = 1.7f; L = coach ? 3.2f : 3.6f; r = 0.62f; maxSpeed = coach ? 3.2f : 2.2f;
                        var wood = M("WagonWood", new Color(0.42f, 0.3f, 0.18f), 0.2f);
                        var body = coach ? paint : wood;
                        P(t, PrimitiveType.Cube, wood, new Vector3(0, 0.75f, 0), new Vector3(1.2f, 0.12f, L));                    // the bed
                        if (coach)
                        {
                            P(t, PrimitiveType.Cube, body, new Vector3(0, 1.45f, -0.25f), new Vector3(1.5f, 1.3f, 2.0f));          // the closed cab
                            for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, glass, new Vector3(sgn * 0.755f, 1.6f, -0.25f), new Vector3(0.02f, 0.5f, 0.8f), default, false);
                            P(t, PrimitiveType.Cube, black, new Vector3(0, 2.13f, -0.25f), new Vector3(1.6f, 0.06f, 2.1f));       // roof
                            P(t, PrimitiveType.Cube, wood, new Vector3(0, 1.35f, 1.1f), new Vector3(1.1f, 0.1f, 0.5f));           // the driver's box
                            for (int sgn = -1; sgn <= 1; sgn += 2) Lamp(new Vector3(sgn * 0.8f, 1.8f, 0.8f), new Vector3(0.12f, 0.18f, 0.12f), true);
                        }
                        else
                        {
                            for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, wood, new Vector3(sgn * 0.62f, 1.05f, 0), new Vector3(0.06f, 0.5f, L));      // sides
                            P(t, PrimitiveType.Cube, wood, new Vector3(0, 1.05f, -L * 0.5f), new Vector3(1.24f, 0.5f, 0.06f));
                            P(t, PrimitiveType.Cube, wood, new Vector3(0, 1.05f, L * 0.5f - 0.3f), new Vector3(1.1f, 0.1f, 0.4f));      // the seat
                            // a load: sacks or barrels
                            for (int k = 0; k < 3; k++) P(t, PrimitiveType.Cylinder, M("Barrel", new Color(0.5f, 0.36f, 0.2f), 0.2f), new Vector3((k - 1) * 0.36f, 1.15f, -0.6f), new Vector3(0.34f, 0.25f, 0.34f));
                            Lamp(new Vector3(0, 0.95f, -L * 0.5f - 0.04f), new Vector3(0.1f, 0.12f, 0.06f), false);
                        }
                        // shafts out to the horse
                        for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, wood, new Vector3(sgn * 0.45f, 0.85f, L * 0.5f + 1.1f), new Vector3(0.06f, 0.06f, 2.3f), new Vector3(-6f, 0, 0));
                        for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.72f, L * 0.5f - 0.6f, 0.45f, 0.08f, true); Wheel(sgn * 0.72f, -L * 0.5f + 0.6f, r, 0.08f, true); }
                    }
                    break;
                default:      // Lorry
                    W = 2.4f; L = 8.5f; r = 0.48f; maxSpeed = 9f;
                    var cabPaint = paint;
                    P(t, PrimitiveType.Cube, cabPaint, new Vector3(0, 1.55f, L * 0.5f - 1.1f), new Vector3(W, 2.1f, 2.1f));
                    P(t, PrimitiveType.Cube, glass, new Vector3(0, 2.05f, L * 0.5f - 0.04f), new Vector3(W * 0.86f, 0.8f, 0.02f), default, false);
                    P(t, PrimitiveType.Cube, M("Box", era >= Era.Information ? new Color(0.88f, 0.88f, 0.86f) : new Color(0.42f, 0.36f, 0.26f), 0.3f), new Vector3(0, 1.85f, -1.2f), new Vector3(W, 2.7f, 5.9f));
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 0.6f, 0), new Vector3(1.2f, 0.3f, L - 0.4f));
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.9f, 0.85f, L * 0.5f + 0.01f), new Vector3(0.3f, 0.2f, 0.04f), true); Lamp(new Vector3(sgn * 1.0f, 0.75f, -L * 0.5f + 0.02f - 0.4f), new Vector3(0.22f, 0.25f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 1.0f, L * 0.5f - 1.3f, r, 0.3f, false); Wheel(sgn * 1.0f, -2.2f, r, 0.3f, false); Wheel(sgn * 1.0f, -3.3f, r, 0.3f, false); }
                    break;
            }
            wheels = ws.ToArray(); lamps = ls.ToArray(); length = L; wheelR = r;
            foreach (var l in lamps) l.enabled = false;
            return root;
        }
    }
}
