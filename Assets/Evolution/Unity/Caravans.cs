using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The trade roads, seen: a track worn between two peoples that becomes a cobbled road and then an
    /// asphalt one, and on it the traffic of the age — porters with packs, a man leading pack horses, a wagon, a lorry.</summary>
    public class Caravans : MonoBehaviour
    {
        Simulation sim; World world;
        float nextCheck;
        class Route { public string key; public GameObject road, caravan; public List<Vector3> path; public float total, dist, speed, dir = 1f; public CreatureView.Steed[] steeds; public GameObject[] walkers; public Transform[] wheels; public float wheelR; }
        readonly Dictionary<(int, int), Route> routes = new Dictionary<(int, int), Route>();
        public static int Shown, Roads; public static Vector3 FirstCaravan; public static bool FirstHooves;
        public static Caravans Instance { get; private set; }

        public void Init(Simulation s) { sim = s; world = s.world; Instance = this; }
        public void ForceUpdate() { nextCheck = 0f; Update(); }

        static int Stage(Era e) => e <= Era.NewStoneAge ? 0 : e <= Era.IronAge ? 1 : e <= Era.EnginesAndWires ? 2 : 3;

        void Update()
        {
            if (sim == null) return;
            if (Time.unscaledTime >= nextCheck) { nextCheck = Time.unscaledTime + 5f; Refresh(); }
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f);
            Shown = 0;
            foreach (var r in routes.Values) { if (r.caravan != null) { Move(r, dt); Shown++; } }
        }

        void Refresh()
        {
            var cam = Camera.main; if (cam == null) return;
            var cp = cam.transform.position;
            var want = new HashSet<(int, int)>();
            foreach (var (a, b) in sim.TradeRoutes)
            {
                if (a >= sim.tribes.Count || b >= sim.tribes.Count) continue;
                var ta = sim.tribes[a]; var tb = sim.tribes[b];
                if (ta.extinct || tb.extinct || !sim.OnSameLand(ta.home, tb.home)) continue;
                // near the camera: the closest point on the line within 1.6 km
                var c = new Vec2(cp.x, cp.z);
                var ab = tb.home - ta.home; float l2 = ab.x * ab.x + ab.y * ab.y; if (l2 < 1f) continue;
                float u = Mathf.Clamp01(((c.x - ta.home.x) * ab.x + (c.y - ta.home.y) * ab.y) / l2);
                var q = ta.home + ab * u;
                if (Vec2.SqrDist(q, c) > 1600f * 1600f) continue;
                want.Add((a, b));
                Era era = ta.era < tb.era ? ta.era : tb.era;
                string key = Stage(era) + "|" + (int)ta.home.x + "," + (int)ta.home.y + "|" + (int)tb.home.x + "," + (int)tb.home.y;
                if (routes.TryGetValue((a, b), out var r) && r.key == key) continue;
                if (r != null) Drop(r);
                routes[(a, b)] = Build(ta, tb, era, key, a * 131 + b);
            }
            var gone = new List<(int, int)>();
            foreach (var kv in routes) if (!want.Contains(kv.Key) && kv.Key.Item1 >= 0) gone.Add(kv.Key);
            foreach (var k in gone) { Drop(routes[k]); routes.Remove(k); }
            Roads = routes.Count;
        }

        void Drop(Route r) { if (r.road != null) Destroy(r.road); if (r.caravan != null) Destroy(r.caravan); }

        Route Build(Tribe ta, Tribe tb, Era era, string key, int seed)
        {
            var r = new Route { key = key, path = new List<Vector3>() };
            // the road leaves each camp from its edge (not through the huts or the town)
            float ra = ta.townsfolk > 50f ? 140f : 30f, rb = tb.townsfolk > 50f ? 140f : 30f;
            float len = Vec2.Dist(ta.home, tb.home);
            if (len < ra + rb + 40f) return r;
            var dir = (tb.home - ta.home) * (1f / len);
            for (float d = ra; d <= len - rb; d += 8f)
            {
                var p = ta.home + dir * d;
                if (world.IsWaterAt(p)) { r.path.Clear(); break; }      // a ford or a sea in between: the land road stops here
                r.path.Add(new Vector3(p.x, world.HeightAt(p), p.y));
            }
            if (r.path.Count < 4) return r;
            for (int i = 1; i < r.path.Count; i++) r.total += Vector3.Distance(r.path[i - 1], r.path[i]);
            int stage = Stage(era);
            r.road = BuildRoad(r.path, stage);
            r.caravan = BuildCaravan(r, stage, era, seed);
            r.dist = (seed % 100) / 100f * r.total;
            return r;
        }

        GameObject BuildRoad(List<Vector3> path, int stage)
        {
            float half = stage <= 1 ? 1.4f : stage == 2 ? 2.2f : 3.2f;
            Material m = stage <= 1 ? StructureVisuals.Mat("clay_plaster", 3f, new Color(0.66f, 0.56f, 0.43f), 0.03f)
                       : stage == 2 ? StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(0.9f, 0.87f, 0.82f), 0.1f, "Building", 0.6f)
                       : StructureVisuals.Mat("clay_plaster", 4f, new Color(0.3f, 0.29f, 0.28f), 0.12f);
            var go = new GameObject("Trade road"); go.transform.SetParent(transform, false);
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            // finer than the path, so the strip follows the ground
            float along = 0f;
            for (int i = 0; i < path.Count - 1; i++)
            {
                var a = path[i]; var b = path[i + 1];
                var f = (b - a); f.y = 0; f.Normalize();
                var side = new Vector3(-f.z, 0f, f.x);
                for (int s = 0; s < 4; s++)
                {
                    var c = Vector3.Lerp(a, b, s / 4f);
                    float yl = world.HeightAt(new Vec2(c.x - side.x * half, c.z - side.z * half)), yr = world.HeightAt(new Vec2(c.x + side.x * half, c.z + side.z * half));
                    v.Add(new Vector3(c.x - side.x * half, yl + 0.12f, c.z - side.z * half)); v.Add(new Vector3(c.x + side.x * half, yr + 0.12f, c.z + side.z * half));
                    uv.Add(new Vector2(0f, along)); uv.Add(new Vector2(1f, along));
                    along += Vector3.Distance(a, b) / 4f / (half * 2f);
                }
            }
            for (int i = 0; i + 3 < v.Count; i += 2) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); }      // facing up
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.SetUVs(0, uv); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        GameObject BuildCaravan(Route r, int stage, Era era, int seed)
        {
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            var go = new GameObject("Caravan"); go.transform.SetParent(transform, false);
            var pack = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.55f, 0.42f, 0.28f), 0.05f);
            var hide = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.5f, 0.36f, 0.22f), 0.05f);
            GameObject Box(Transform p, Material m, Vector3 at, Vector3 sc) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localScale = sc; g.GetComponent<Renderer>().sharedMaterial = m; return g; }
            if (stage == 0 && cv != null)
            {
                // three porters in a line, bundles on their backs
                r.walkers = new GameObject[3]; r.speed = 1.25f;
                for (int i = 0; i < 3; i++)
                {
                    var p = cv.MakeExtra(seed * 7 + i, (int)era, go.transform); if (p == null) continue;
                    p.transform.localPosition = new Vector3((i % 2) * 0.4f, 0, -i * 2.2f);
                    cv.PlayExtra(p, "Walk_Loop", i * 0.3f);
                    Box(p.transform, hide, new Vector3(0, 1.25f, -0.25f), new Vector3(0.45f, 0.55f, 0.3f));
                    r.walkers[i] = p;
                }
            }
            else if (stage == 1 && cv != null)
            {
                // a trader leading two pack horses
                r.speed = 1.35f;
                var lead = cv.MakeExtra(seed * 7, (int)era, go.transform);
                if (lead != null) { lead.transform.localPosition = new Vector3(0, 0, 2.2f); cv.PlayExtra(lead, "Walk_Loop", 0f); r.walkers = new[] { lead }; }
                r.steeds = new CreatureView.Steed[2];
                for (int i = 0; i < 2; i++)
                {
                    var h = new GameObject("Pack horse").transform; h.SetParent(go.transform, false); h.localPosition = new Vector3(0, 0, -i * 3.2f);
                    var st = cv.MakeSteed(h, seed + i); if (st == null) continue;
                    st.Play("Walk", 0.75f); r.steeds[i] = st;
                    for (int s = -1; s <= 1; s += 2) Box(h, pack, new Vector3(s * 0.42f, 1.25f, 0f), new Vector3(0.28f, 0.45f, 0.7f));
                }
            }
            else if (stage == 2)
            {
                // a wagon behind a horse, the driver on the box
                var w = VehicleMaker.Make(VehicleMaker.Kind.Wagon, era, seed, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                w.transform.SetParent(go.transform, false); r.wheels = wheels; r.wheelR = wr; r.speed = 2.2f;
                if (cv != null)
                {
                    var horse = cv.MakeSteed(w.transform, seed);
                    if (horse != null) { horse.Root.transform.localPosition = new Vector3(0f, 0f, len * 0.5f + 1.45f); horse.Play("Walk", 1f); r.steeds = new[] { horse }; }
                    var drv = cv.MakeExtra(seed * 11, (int)era, w.transform);
                    if (drv != null) { drv.transform.localPosition = new Vector3(0f, 0.62f, len * 0.5f - 0.3f); cv.PlayExtra(drv, "Sitting_Idle_Loop", 0f); }
                }
            }
            else
            {
                var w = VehicleMaker.Make(VehicleMaker.Kind.Lorry, era, seed, out var wheels, out var lamps, out float len, out float wr, out float vmax);
                w.transform.SetParent(go.transform, false); r.wheels = wheels; r.wheelR = wr; r.speed = 15f;
            }
            return go;
        }

        void Move(Route r, float dt)
        {
            if (r.path == null || r.path.Count < 2 || r.total <= 0f) return;
            r.dist += r.dir * r.speed * dt;
            if (r.dist >= r.total) { r.dist = r.total; r.dir = -1f; }
            if (r.dist <= 0f) { r.dist = 0f; r.dir = 1f; }
            float left = r.dist; int i = 1;
            while (i < r.path.Count - 1 && left > Vector3.Distance(r.path[i - 1], r.path[i])) { left -= Vector3.Distance(r.path[i - 1], r.path[i]); i++; }
            var a = r.path[i - 1]; var b = r.path[i];
            var pos = Vector3.Lerp(a, b, Mathf.Clamp01(left / Mathf.Max(0.01f, Vector3.Distance(a, b))));
            var f = (b - a) * r.dir; f.y = 0f; if (f.sqrMagnitude < 1e-4f) return;
            var side = new Vector3(f.z, 0f, -f.x).normalized;
            pos += side * (r.speed > 5f ? 1.6f : 0.6f);      // keep to the right
            pos.y = world.HeightAt(new Vec2(pos.x, pos.z)) + 0.06f;
            r.caravan.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(f.normalized));
            // walkers and horses behind follow the ground
            foreach (Transform ch in r.caravan.transform)
            {
                var w = ch.position; float g = world.HeightAt(new Vec2(w.x, w.z)) + 0.06f;
                ch.position = new Vector3(w.x, g, w.z);
            }
            if (r.wheels != null && r.wheelR > 0.01f) foreach (var wh in r.wheels) if (wh != null) wh.Rotate(Vector3.right, r.speed * dt / r.wheelR * Mathf.Rad2Deg, Space.Self);
            if (FirstCaravan == Vector3.zero || Shown == 0) { FirstCaravan = pos; FirstHooves = r.steeds != null; }
        }

        /// <summary>For the visual test: a road and its caravan between two points, of a given age (stage 0-3), or none.</summary>
        public Vector3 TestCaravan(Vec2 a, Vec2 b, Era era, int stage)
        {
            if (routes.TryGetValue((-1, stage), out var old)) { Drop(old); routes.Remove((-1, stage)); }
            var ta = new Tribe { home = a, era = era }; var tb = new Tribe { home = b, era = era };
            GetComponent<WorldView>()?.ClearRoads(new List<(Vec2, Vec2)> { (a, b) }, 3.5f);      // a real road is cleared of trees as it is worn
            var r = Build(ta, tb, era, "test" + stage, 77 + stage);
            routes[(-1, stage)] = r;
            if (r.path.Count < 2) return Vector3.zero;
            r.dist = r.total * 0.5f; Move(r, 0f);
            return r.caravan != null ? r.caravan.transform.position : Vector3.zero;
        }
        public void TestClear() { foreach (var k in new List<(int, int)>(routes.Keys)) if (k.Item1 < 0) { Drop(routes[k]); routes.Remove(k); } }
    }
}
