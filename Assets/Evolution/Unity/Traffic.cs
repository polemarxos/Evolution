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
            public bool bus, bike; public float dwell; public (int, int) lastStop = (-1, -1);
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

        // ---------------------------------------------------------------- bus stops
        readonly Dictionary<(int, int), float> busStops = new Dictionary<(int, int), float>();
        public static int BusesAtStops; public static Vector3 FirstBusStop;
        /// <summary>Bus stops on some of the longer streets: a shelter on the kerb with a bench, a sign and people waiting.</summary>
        public void AddBusStops(int seed, int era)
        {
            var r = new System.Random(seed);
            var frame = Kit.Mat("ShelterFrame", new Color(0.2f, 0.22f, 0.24f), 0.4f, 0.6f);
            var pane = Kit.Mat("ShelterGlass", new Color(0.55f, 0.62f, 0.66f), 0.9f, 0.1f);
            var sign = Kit.Mat("StopSign", new Color(0.85f, 0.7f, 0.1f), 0.3f);
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            int made = 0;
            for (int a = 0; a < nodePos.Count && made < 10; a++)
                foreach (int b in links[a])
                {
                    if (made >= 10 || r.NextDouble() > 0.25) continue;
                    float len = Vector3.Distance(nodePos[a], nodePos[b]); if (len < 18f) continue;
                    float sp = len * 0.5f; busStops[(a, b)] = sp;
                    Vector3 dir = (nodePos[b] - nodePos[a]) / len; Vector3 right = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0, dir.z)).normalized;
                    Vector3 at = nodePos[a] + dir * sp + right * (kerbW + 1.6f); at.y = world.HeightAt(new Vec2(at.x, at.z));
                    var sh = new GameObject("Bus stop").transform; sh.SetParent(transform, true);
                    sh.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)));      // x to the road's far side is -right... local -x faces the road
                    if (made == 0) { FirstBusStop = at; MyStop = at; }
                    foreach (float z in new[] { -1.6f, 1.6f }) Kit.Part(sh, PrimitiveType.Cube, frame, new Vector3(0.6f, 1.2f, z), new Vector3(0.08f, 2.4f, 0.08f));
                    Kit.Part(sh, PrimitiveType.Cube, frame, new Vector3(0.1f, 2.45f, 0), new Vector3(1.6f, 0.08f, 3.5f));
                    Kit.Part(sh, PrimitiveType.Cube, pane, new Vector3(0.62f, 1.3f, 0), new Vector3(0.03f, 1.9f, 3.2f));
                    Kit.Part(sh, PrimitiveType.Cube, frame, new Vector3(0.35f, 0.45f, 0), new Vector3(0.4f, 0.06f, 2.4f));
                    Kit.Part(sh, PrimitiveType.Cylinder, frame, new Vector3(-0.9f, 1.3f, 2.2f), new Vector3(0.07f, 1.3f, 0.07f));
                    Kit.Part(sh, PrimitiveType.Cube, sign, new Vector3(-0.9f, 2.6f, 2.2f), new Vector3(0.06f, 0.45f, 0.45f));
                    if (cv != null)
                        for (int k = 0; k < 2; k++)
                        {
                            var man = cv.MakeExtra(seed * 3 + made * 7 + k, era, sh);
                            if (man == null) continue;
                            man.transform.localPosition = k == 0 ? new Vector3(0.35f, 0.18f, -0.6f) : new Vector3(-0.3f, 0f, 0.8f);
                            man.transform.localRotation = Quaternion.Euler(0, -90f, 0);       // looking out at the road
                            cv.PlayExtra(man, k == 0 ? "Sitting_Idle_Loop" : "Idle_Loop", (float)r.NextDouble());
                        }
                    made++;
                }
        }

        // ---------------------------------------------------------------- lights and paint
        readonly Dictionary<int, float> signalOffset = new Dictionary<int, float>();
        readonly List<(int node, Renderer[] heads, bool xAxis)> signalHeads = new List<(int, Renderer[], bool)>();
        float signalClock;
        static Material redOn, amberOn, greenOn, lampOff;
        public static int SignalStops; public static Vector3 FirstSignal; public static bool HasSignals;
        public Vector3 MySignal, MyStop; public float LaneOffset => laneW;

        /// <summary>The longest run of streets in one straight line through the grid (for a tram line).</summary>
        public List<Vector3> LongestStraight()
        {
            List<Vector3> best = new List<Vector3>();
            for (int a = 0; a < nodePos.Count; a++)
                foreach (int b0 in links[a])
                {
                    Vector3 d = (nodePos[b0] - nodePos[a]); d.y = 0f; d.Normalize();
                    // only start at the end of a line
                    bool hasPrev = false; foreach (int p in links[a]) { var dp = nodePos[a] - nodePos[p]; dp.y = 0f; if (Vector3.Dot(dp.normalized, d) > 0.98f) hasPrev = true; }
                    if (hasPrev) continue;
                    var run = new List<Vector3> { nodePos[a] }; int cur = a, nxt = b0;
                    while (nxt >= 0 && run.Count < 60)
                    {
                        run.Add(nodePos[nxt]);
                        int found = -1;
                        foreach (int q in links[nxt]) { var dq = nodePos[q] - nodePos[nxt]; dq.y = 0f; if (q != cur && Vector3.Dot(dq.normalized, d) > 0.98f) found = q; }
                        cur = nxt; nxt = found;
                    }
                    if (run.Count > best.Count) best = run;
                }
            return best;
        }

        /// <summary>0 green, 1 amber, 2 red for traffic running along x (or along z) into a signalled junction.</summary>
        int SignalFor(int node, bool xAxis)
        {
            if (!signalOffset.TryGetValue(node, out float off)) return 0;
            float t = Mathf.Repeat(signalClock + off, 30f);
            if (!xAxis) t = Mathf.Repeat(t + 15f, 30f);
            return t < 12f ? 0 : t < 15f ? 1 : 2;
        }

        /// <summary>The modern street: a dashed centre line, stop lines and zebra crossings at the busy junctions, and
        /// traffic lights there that the cars obey.</summary>
        public void Dress(int seed)
        {
            var r = new System.Random(seed);
            // the junctions nearest the middle with three or four ways get lights
            var cand = new List<int>();
            for (int i = 0; i < nodePos.Count; i++) if (links[i].Count >= 3) cand.Add(i);
            cand.Sort((a, b) => (nodePos[a] - centre).sqrMagnitude.CompareTo((nodePos[b] - centre).sqrMagnitude));
            for (int k = 0; k < cand.Count && k < 20; k++) signalOffset[cand[k]] = (float)r.NextDouble() * 30f;
            HasSignals = signalOffset.Count > 0;

            var paintV = new List<Vector3>(); var paintT = new List<int>();
            void Flat(Vector3 c, Vector3 along, float len, float wid)
            {
                var side = Vector3.Cross(Vector3.up, along).normalized * wid * 0.5f; var f = along.normalized * len * 0.5f;
                int b = paintV.Count;
                foreach (var q in new[] { c - f - side, c - f + side, c + f + side, c + f - side })
                { var qq = q; qq.y = world.HeightAt(new Vec2(qq.x, qq.z)) + 0.045f; paintV.Add(qq - transform.position); }
                paintT.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var done = new HashSet<(int, int)>();
            for (int a = 0; a < nodePos.Count; a++)
                foreach (int b in links[a])
                {
                    if (done.Contains((b, a))) continue; done.Add((a, b));
                    Vector3 A = nodePos[a], B = nodePos[b]; float len = Vector3.Distance(A, B); if (len < 16f) continue;
                    Vector3 dir = (B - A) / len; dir.y = 0f; dir.Normalize();
                    for (float d = 8f; d < len - 8f; d += 6f) Flat(A + dir * (d + 1.5f), dir, 3f, 0.14f);
                    // at a signalled end: a stop line across the incoming lane and a zebra across the whole road
                    foreach (var (node, from, sign) in new[] { (b, B, -1f), (a, A, 1f) })
                    {
                        if (!signalOffset.ContainsKey(node)) continue;
                        Vector3 inward = dir * sign;      // from the junction back along this street
                        Vector3 rightIn = Vector3.Cross(Vector3.up, -inward).normalized;      // the incoming lane is on the right of traffic heading for the node
                        Flat(from + inward * 7.2f + rightIn * laneW, rightIn, laneW * 2f, 0.35f);
                        for (float x = -kerbW; x <= kerbW; x += 0.9f) Flat(from + inward * 5f + rightIn * x, inward, 2.6f, 0.45f);
                    }
                }
            if (paintV.Count > 0)
            {
                var pm = new Mesh { name = "Road paint", indexFormat = IndexFormat.UInt32 };
                var nrm = new List<Vector3>(); for (int i = 0; i < paintV.Count; i++) nrm.Add(Vector3.up);
                pm.SetVertices(paintV); pm.SetNormals(nrm); pm.SetTriangles(paintT, 0); pm.RecalculateBounds();
                var go = new GameObject("Road paint"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = pm;
                var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off;
                var mat = new Material(Shader.Find("Standard")) { name = "RoadPaint", color = new Color(0.86f, 0.86f, 0.82f) };
                mat.SetFloat("_Glossiness", 0.1f); mr.sharedMaterial = mat;
            }
            // the lights: a post on the near-side corner of each arm, a head of three lamps facing the oncoming cars
            redOn = CityView.Glow(new Color(1f, 0.08f, 0.04f) * 3f); amberOn = CityView.Glow(new Color(1f, 0.55f, 0.05f) * 3f);
            greenOn = CityView.Glow(new Color(0.1f, 1f, 0.45f) * 3f);
            lampOff = Kit.Mat("LampOff", new Color(0.06f, 0.06f, 0.06f), 0.7f);
            var postM = Kit.Mat("SignalPost", new Color(0.14f, 0.15f, 0.15f), 0.4f, 0.5f);
            foreach (var kv in signalOffset)
            {
                int node = kv.Key; var np = nodePos[node];
                if (FirstSignal == Vector3.zero) FirstSignal = np;
                if (MySignal == Vector3.zero) MySignal = np;
                foreach (int o in links[node])
                {
                    Vector3 toward = nodePos[o] - np; toward.y = 0f; toward.Normalize();          // out along this arm
                    Vector3 incomingDir = -toward;                                             // cars on this arm drive towards the node
                    Vector3 theirRight = Vector3.Cross(Vector3.up, incomingDir).normalized;
                    Vector3 at = np + toward * 6.5f + theirRight * (kerbW + 0.6f);
                    at.y = world.HeightAt(new Vec2(at.x, at.z));
                    var post = new GameObject("Traffic light").transform; post.SetParent(transform, true);
                    post.SetPositionAndRotation(at, Quaternion.LookRotation(-incomingDir));        // the lamps face the cars coming in
                    Kit.Part(post, PrimitiveType.Cylinder, postM, new Vector3(0, 1.6f, 0), new Vector3(0.12f, 1.6f, 0.12f));
                    Kit.Part(post, PrimitiveType.Cube, postM, new Vector3(0, 3.55f, 0), new Vector3(0.32f, 0.95f, 0.26f));
                    var heads = new Renderer[3];
                    for (int k = 0; k < 3; k++)
                    {
                        var l = Kit.Part(post, PrimitiveType.Sphere, lampOff, new Vector3(0, 3.85f - k * 0.3f, 0.14f), new Vector3(0.2f, 0.2f, 0.06f), default, false);
                        heads[k] = l.GetComponent<MeshRenderer>();
                    }
                    signalHeads.Add((node, heads, Mathf.Abs(incomingDir.x) > Mathf.Abs(incomingDir.z)));
                }
            }
        }

        void UpdateSignals(float dt)
        {
            if (signalHeads.Count == 0) return;
            signalClock += dt;
            foreach (var (node, heads, xAxis) in signalHeads)
            {
                int st = SignalFor(node, xAxis);
                var want0 = st == 2 ? redOn : lampOff; var want1 = st == 1 ? amberOn : lampOff; var want2 = st == 0 ? greenOn : lampOff;
                if (heads[0].sharedMaterial != want0) heads[0].sharedMaterial = want0;
                if (heads[1].sharedMaterial != want1) heads[1].sharedMaterial = want1;
                if (heads[2].sharedMaterial != want2) heads[2].sharedMaterial = want2;
            }
        }
        public float Reach => radius; public Vector3 Middle => centre;

        /// <summary>Puts a vehicle on a random street, driving or parked.</summary>
        public void Add(GameObject go, Transform[] wheels, Renderer[] lamps, float maxSpeed, float length, float wheelR, CreatureView.Steed horse = null, float stride = 1.4f, bool bus = false, bool bike = false)
        {
            if (nodePos.Count < 2) { Destroy(go); return; }
            int a, guard = 0;
            do a = rnd.Next(nodePos.Count); while (links[a].Count == 0 && ++guard < 50);
            if (links[a].Count == 0) { Destroy(go); return; }
            int b = links[a][rnd.Next(links[a].Count)];
            var v = new Veh { go = go, wheels = wheels, lamps = lamps, a = a, b = b, maxSpeed = maxSpeed, length = length, wheelR = wheelR, horse = horse, stride = stride, bus = bus, bike = bike };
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
        /// <summary>From the modern age on, the rush hours jam: everyone crawls nose to tail.</summary>
        public bool jams;
        public static bool TestRush, TestHold, TestPloughs; public static int Ploughs;
        float ploughCheck; bool ploughsOut, lastTestPloughs;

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
            UpdateSignals(dt);
            // in snow the lorries come out as ploughs
            if (TestPloughs != lastTestPloughs) { lastTestPloughs = TestPloughs; ploughCheck = 0f; }
            ploughCheck -= Time.unscaledDeltaTime;
            if (ploughCheck <= 0f)
            {
                ploughCheck = 2f;
                bool snowy = Shader.GetGlobalFloat("_EvoSnow") > 0.3f || TestPloughs;
                if (snowy != ploughsOut)
                {
                    ploughsOut = snowy; Ploughs = 0;
                    foreach (var v in vehicles) if (v.go != null) foreach (Transform c in v.go.transform) if (c.name == "Plough") { c.gameObject.SetActive(snowy); if (snowy) Ploughs++; }
                }
            }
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
            if (jams && (TestRush || Busy(world.HourOfDay) >= 0.99f)) target = Mathf.Min(target, v.maxSpeed * 0.32f);      // the rush-hour jam
            if (gap < 2.5f) target = 0f;
            else if (gap < 9f + v.speed) target = Mathf.Min(target, leadSpeed * 0.9f, (gap - 2.5f) * 0.8f);
            // a bus pulls up at its stops and waits while people get on and off
            if (v.bus)
            {
                if (v.dwell > 0f) { v.dwell -= dt; target = 0f; }
                else if (busStops.TryGetValue((v.a, v.b), out float sp) && v.lastStop != (v.a, v.b) && v.s < sp && sp - v.s < 16f)
                {
                    target = Mathf.Min(target, Mathf.Max(0.4f, (sp - v.s) * 0.7f));
                    if (sp - v.s < 0.8f) { v.dwell = 12f; v.lastStop = (v.a, v.b); BusesAtStops++; }
                }
            }
            // red (or amber with room to stop) at a signalled junction: wait at the stop line
            if (signalOffset.ContainsKey(v.b) && remaining > 4f && remaining < 22f)
            {
                Vector3 dd = B - A;
                int st = SignalFor(v.b, Mathf.Abs(dd.x) > Mathf.Abs(dd.z));
                if (st == 2 || (st == 1 && remaining > 11f)) { target = Mathf.Min(target, Mathf.Max(0f, (remaining - 7.8f) * 0.8f)); if (v.speed < 0.3f) SignalStops++; }
            }
            // one at a time across a junction; nobody holds it for ever
            else if (remaining < 7f)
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
            Vector3 p = A + dir * s + right * (parked ? kerbW : v.bike ? Mathf.Max(laneW, kerbW - 0.5f) : laneW);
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

        public bool NearestBike(Vector3 to, out Vector3 at, out Vector3 fwd)
        {
            at = default; fwd = Vector3.forward; float best = float.MaxValue;
            foreach (var v in vehicles)
            {
                if (v.go == null || !v.bike) continue;
                float d = (v.vis - to).sqrMagnitude;
                if (d < best) { best = d; at = v.vis; fwd = v.rot * Vector3.forward; }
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
        public enum Kind { Vintage, Saloon, Hatch, Pod, Bus, Lorry, Wagon, Carriage, Bicycle, Robot }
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

        static readonly Dictionary<string, Mesh> shells = new Dictionary<string, Mesh>();
        /// <summary>A body panel: a side outline (z along the car, y up; convex, anticlockwise seen from the right)
        /// pushed out across the car's width, the upper edge drawn in (tumblehome) and the edges rounded off a little.</summary>
        static GameObject Shell(Transform parent, Material m, string key, Vector2[] outline, float width, float tuck, bool shadow = true)
        {
            if (!shells.TryGetValue(key, out var mesh))
            {
                int n = outline.Length;
                float ylo = float.MaxValue, yhi = float.MinValue;
                foreach (var q in outline) { ylo = Mathf.Min(ylo, q.y); yhi = Mathf.Max(yhi, q.y); }
                // five rings across: the outer face on each side, a rounded shoulder, and the middle
                float[] xs = { -1f, -0.97f, -0.88f, 0.88f, 0.97f, 1f };
                float[] inset = { 0.06f, 0.015f, 0f, 0f, 0.015f, 0.06f };
                var v = new List<Vector3>(); var tri = new List<int>();
                for (int r = 0; r < xs.Length; r++)
                    for (int i = 0; i < n; i++)
                    {
                        var q = outline[i];
                        float up = Mathf.InverseLerp(ylo, yhi, q.y);
                        float half = width * 0.5f * (1f - tuck * up);
                        // pull the outer rings in towards the outline's middle so the edges round over
                        Vector2 mid = Vector2.zero; foreach (var o in outline) mid += o; mid /= n;
                        var qq = Vector2.Lerp(q, mid, inset[r] * 0.6f);
                        v.Add(new Vector3(xs[r] * half, qq.y, qq.x));
                    }
                for (int r = 0; r < xs.Length - 1; r++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = r * n + i, b = r * n + (i + 1) % n, c = (r + 1) * n + i, d = (r + 1) * n + (i + 1) % n;
                        tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(b); tri.Add(c); tri.Add(d);
                    }
                // caps: fans from the middle of each side outline
                foreach (int r in new[] { 0, xs.Length - 1 })
                {
                    Vector3 cen = Vector3.zero; for (int i = 0; i < n; i++) cen += v[r * n + i]; cen /= n;
                    int ci = v.Count; v.Add(cen);
                    for (int i = 0; i < n; i++)
                    {
                        int a = r * n + i, b = r * n + (i + 1) % n;
                        if (r == 0) { tri.Add(ci); tri.Add(a); tri.Add(b); } else { tri.Add(ci); tri.Add(b); tri.Add(a); }
                    }
                }
                // make sure the faces point outwards (Unity draws clockwise faces): test the top of the outline
                {
                    int top = 0; for (int i = 1; i < n; i++) if (outline[i].y > outline[top].y) top = i;
                    int a0 = 2 * n + top, b0 = 2 * n + (top + 1) % n, c0 = 3 * n + top;
                    var fn = Vector3.Cross(v[c0] - v[a0], v[b0] - v[a0]);
                    if (fn.y < 0f) for (int i = 0; i < tri.Count; i += 3) { int tmp = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = tmp; }
                }
                mesh = new Mesh { name = "Shell " + key };
                mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                shells[key] = mesh;
            }
            var go = new GameObject(key); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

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
                    // a three-box saloon: long bonnet, glasshouse, boot; wheel arches cut dark
                    Shell(t, paint, "SaloonBody", new[] { new Vector2(-2.3f, 0.3f), new Vector2(2.3f, 0.3f), new Vector2(2.36f, 0.5f), new Vector2(2.3f, 0.74f), new Vector2(2.0f, 0.82f), new Vector2(0.95f, 0.9f), new Vector2(-1.55f, 0.92f), new Vector2(-2.28f, 0.86f), new Vector2(-2.36f, 0.6f) }, W, 0.1f);
                    Shell(t, glass, "SaloonCabin", new[] { new Vector2(-1.55f, 0.9f), new Vector2(0.95f, 0.88f), new Vector2(0.2f, 1.36f), new Vector2(-0.98f, 1.38f) }, W * 0.9f, 0.2f, false);
                    Shell(t, paint, "SaloonRoof", new[] { new Vector2(-0.98f, 1.35f), new Vector2(0.2f, 1.33f), new Vector2(0.16f, 1.4f), new Vector2(-0.96f, 1.42f) }, W * 0.82f, 0f);
                    for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, paint, new Vector3(sgn * W * 0.41f, 1.13f, -0.38f), new Vector3(0.06f, 0.48f, 0.09f), new Vector3(0, 0, sgn * -9f));     // B-pillars
                    for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, black, new Vector3(sgn * W * 0.48f, 1.0f, 0.95f), new Vector3(0.18f, 0.1f, 0.12f), default, false);     // mirrors
                    for (int sgn = -1; sgn <= 1; sgn += 2) foreach (float az in new[] { 1.45f, -1.45f }) P(t, PrimitiveType.Cylinder, black, new Vector3(sgn * (W * 0.5f - 0.04f), 0.33f, az), new Vector3(0.82f, 0.05f, 0.82f), new Vector3(0, 0, 90), false);   // arch shadow
                    P(t, PrimitiveType.Cube, chrome, new Vector3(0, 0.45f, L * 0.5f + 0.04f), new Vector3(W * 0.98f, 0.12f, 0.08f));
                    P(t, PrimitiveType.Cube, chrome, new Vector3(0, 0.45f, -L * 0.5f - 0.04f), new Vector3(W * 0.98f, 0.12f, 0.08f));
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.62f, 0.68f, L * 0.5f + 0.01f), new Vector3(0.28f, 0.16f, 0.04f), true); Lamp(new Vector3(sgn * 0.68f, 0.72f, -L * 0.5f - 0.01f), new Vector3(0.24f, 0.14f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.78f, 1.45f, r, 0.2f, false); Wheel(sgn * 0.78f, -1.45f, r, 0.2f, false); }
                    break;
                case Kind.Hatch:
                    W = 1.78f; L = 4.15f; r = 0.32f; maxSpeed = 12.5f;
                    // a two-box hatchback: short sloping bonnet, long glasshouse, upright tail
                    Shell(t, paint, "HatchBody", new[] { new Vector2(-2.05f, 0.3f), new Vector2(2.05f, 0.3f), new Vector2(2.1f, 0.55f), new Vector2(1.95f, 0.78f), new Vector2(0.95f, 0.92f), new Vector2(-1.95f, 0.98f), new Vector2(-2.08f, 0.62f) }, W, 0.1f);
                    Shell(t, glass, "HatchCabin", new[] { new Vector2(-1.95f, 0.96f), new Vector2(0.95f, 0.9f), new Vector2(0.15f, 1.42f), new Vector2(-1.7f, 1.45f) }, W * 0.9f, 0.18f, false);
                    Shell(t, paint, "HatchRoof", new[] { new Vector2(-1.72f, 1.42f), new Vector2(0.13f, 1.4f), new Vector2(0.08f, 1.48f), new Vector2(-1.68f, 1.5f) }, W * 0.84f, 0f);
                    for (int sgn = -1; sgn <= 1; sgn += 2) P(t, PrimitiveType.Cube, black, new Vector3(sgn * W * 0.48f, 1.02f, 0.9f), new Vector3(0.16f, 0.1f, 0.12f), default, false);
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 0.38f, 0), new Vector3(W + 0.02f, 0.12f, L + 0.04f));     // dark sills and bumpers
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Lamp(new Vector3(sgn * 0.6f, 0.72f, L * 0.5f + 0.01f), new Vector3(0.36f, 0.1f, 0.04f), true); Lamp(new Vector3(sgn * 0.66f, 0.85f, -L * 0.5f - 0.01f), new Vector3(0.28f, 0.12f, 0.04f), false); }
                    for (int sgn = -1; sgn <= 1; sgn += 2) { Wheel(sgn * 0.78f, 1.3f, r, 0.22f, false); Wheel(sgn * 0.78f, -1.3f, r, 0.22f, false); }
                    break;
                case Kind.Pod:
                    W = 1.85f; L = 4.4f; r = 0.3f; maxSpeed = 13f;
                    // one smooth teardrop of a body under a single sweep of glass
                    Shell(t, paint, "PodBody", new[] { new Vector2(-2.15f, 0.32f), new Vector2(2.0f, 0.32f), new Vector2(2.2f, 0.5f), new Vector2(2.1f, 0.68f), new Vector2(1.2f, 0.86f), new Vector2(-1.6f, 0.95f), new Vector2(-2.2f, 0.8f), new Vector2(-2.25f, 0.55f) }, W, 0.12f);
                    Shell(t, glass, "PodCanopy", new[] { new Vector2(-1.7f, 0.93f), new Vector2(1.2f, 0.84f), new Vector2(0.5f, 1.22f), new Vector2(-0.4f, 1.34f), new Vector2(-1.3f, 1.2f) }, W * 0.86f, 0.3f, false);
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
                case Kind.Robot:
                {
                    // a six-wheeled delivery robot: a rounded white box with a lid and a little orange flag
                    W = 0.6f; L = 0.75f; r = 0.1f; maxSpeed = 1.6f;
                    var shell = M("RobotShell", new Color(0.92f, 0.92f, 0.9f), 0.55f);
                    P(t, PrimitiveType.Cube, shell, new Vector3(0, 0.42f, 0), new Vector3(0.56f, 0.46f, 0.72f));
                    P(t, PrimitiveType.Cube, black, new Vector3(0, 0.66f, 0), new Vector3(0.5f, 0.03f, 0.66f));
                    P(t, PrimitiveType.Cylinder, black, new Vector3(0.2f, 1.0f, -0.28f), new Vector3(0.015f, 0.35f, 0.015f), default, false);
                    P(t, PrimitiveType.Cube, M("RobotFlag", new Color(1f, 0.45f, 0.05f), 0.3f), new Vector3(0.2f, 1.28f, -0.22f), new Vector3(0.01f, 0.1f, 0.12f), default, false);
                    foreach (float wz in new[] { -0.26f, 0f, 0.26f })
                        foreach (float wx in new[] { -0.3f, 0.3f })
                        {
                            var pivot = new GameObject("Wheel").transform; pivot.SetParent(t, false); pivot.localPosition = new Vector3(wx, r, wz);
                            P(pivot, PrimitiveType.Cylinder, tyre, Vector3.zero, new Vector3(r * 2f, 0.03f, r * 2f), new Vector3(0, 0, 90), false);
                            ws.Add(pivot);
                        }
                    Lamp(new Vector3(0, 0.5f, 0.37f), new Vector3(0.3f, 0.03f, 0.02f), true);
                    Lamp(new Vector3(0, 0.5f, -0.37f), new Vector3(0.3f, 0.03f, 0.02f), false);
                    break;
                }
                case Kind.Bicycle:
                {
                    W = 0.6f; L = 1.75f; r = 0.34f; maxSpeed = 5f;
                    var frameM = M("BikeFrame", PaintFor(kind, era, seed), 0.6f, 0.4f);
                    Vector3 rear = new Vector3(0, r, -0.52f), front = new Vector3(0, r, 0.52f), crank = new Vector3(0, 0.32f, -0.05f), seatTop = new Vector3(0, 0.88f, -0.2f), headTop = new Vector3(0, 0.95f, 0.38f);
                    void Bar(Vector3 a, Vector3 b, float th, Material m) { var g = P(t, PrimitiveType.Cube, m, (a + b) * 0.5f, new Vector3(th, th, (b - a).magnitude), default, false); g.transform.localRotation = Quaternion.LookRotation(b - a); }
                    Bar(rear, crank, 0.03f, frameM); Bar(rear, seatTop, 0.03f, frameM); Bar(crank, seatTop, 0.035f, frameM); Bar(crank, headTop, 0.04f, frameM); Bar(seatTop, headTop, 0.035f, frameM); Bar(headTop, front, 0.035f, frameM);
                    P(t, PrimitiveType.Cube, black, seatTop + new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.05f, 0.24f));
                    P(t, PrimitiveType.Cube, black, headTop + new Vector3(0, 0.08f, -0.02f), new Vector3(0.55f, 0.03f, 0.03f));
                    foreach (var wz in new[] { -0.52f, 0.52f })
                    {
                        var pivot = new GameObject("Wheel").transform; pivot.SetParent(t, false); pivot.localPosition = new Vector3(0, r, wz);
                        P(pivot, PrimitiveType.Cylinder, tyre, Vector3.zero, new Vector3(r * 2f, 0.015f, r * 2f), new Vector3(0, 0, 90), false);
                        P(pivot, PrimitiveType.Cylinder, M("BikeRim", new Color(0.7f, 0.7f, 0.72f), 0.8f, 0.8f), new Vector3(0.012f, 0, 0), new Vector3(r * 1.8f, 0.004f, r * 1.8f), new Vector3(0, 0, 90), false);
                        for (int k = 0; k < 4; k++) P(pivot, PrimitiveType.Cube, black, new Vector3(0.016f, 0, 0), new Vector3(0.006f, r * 1.75f, 0.008f), new Vector3(k * 45f, 0, 0), false);
                        ws.Add(pivot);
                    }
                    Lamp(headTop + new Vector3(0, -0.1f, 0.06f), new Vector3(0.06f, 0.06f, 0.04f), true);
                    Lamp(new Vector3(0, 0.7f, -0.62f), new Vector3(0.05f, 0.05f, 0.03f), false);
                    break;
                }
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
                    // a snow plough blade and an orange beacon, fitted when the snow lies
                    if (era >= Era.EnginesAndWires)
                    {
                        var plough = new GameObject("Plough"); plough.transform.SetParent(t, false);
                        var blade = P(plough.transform, PrimitiveType.Cube, M("PloughBlade", new Color(0.9f, 0.55f, 0.08f), 0.4f), new Vector3(0, 0.55f, L * 0.5f + 0.7f), new Vector3(W + 0.9f, 0.9f, 0.12f), new Vector3(0, 28f, 0));
                        P(plough.transform, PrimitiveType.Sphere, CityView.Glow(new Color(1f, 0.55f, 0.05f) * 2.5f), new Vector3(0, 2.75f, L * 0.5f - 1.1f), Vector3.one * 0.25f, default, false);
                        plough.SetActive(false);
                    }
                    break;
            }
            wheels = ws.ToArray(); lamps = ls.ToArray(); length = L; wheelR = r;
            foreach (var l in lamps) l.enabled = false;
            return root;
        }
    }
}
