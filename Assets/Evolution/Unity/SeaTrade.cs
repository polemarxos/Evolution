using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Ships on the trade roads between coastal towns: sailing traders before steam, steamers with a smoking funnel
    /// after it, container ships in the modern age. They follow the coast round the island at real speeds
    /// (about 3, 7 and 10 m/s), one each way on every road.
    /// </summary>
    public class SeaTrade : MonoBehaviour
    {
        Simulation sim; World world;
        float nextCheck;
        readonly Dictionary<(int, int), (string key, List<GameObject> ships)> routes = new Dictionary<(int, int), (string, List<GameObject>)>();
        float[] ring;                                   // how far out from the island's middle the open sea starts, per 5 degrees
        static Material wood, sailcloth, black, white, red, rust, glass;
        static Material[] boxes;

        public static SeaTrade Instance { get; private set; }
        public void Init(Simulation s) { sim = s; world = s.world; Instance = this; }
        public void ForceUpdate() { nextCheck = 0f; Update(); }

        void Update()
        {
            if (sim == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 6f;
            var want = new HashSet<(int, int)>();
            foreach (var (a, b) in sim.TradeRoutes)
            {
                if (a >= sim.tribes.Count || b >= sim.tribes.Count) continue;
                var ta = sim.tribes[a]; var tb = sim.tribes[b];
                if (ta.extinct || tb.extinct) continue;
                if (!(sim.TribeHas(a, Idea.Sail) || sim.TribeHas(b, Idea.Sail))) continue;
                var key = (Mathf.Min(a, b), Mathf.Max(a, b));
                want.Add(key);
                Era era = (Era)Mathf.Max((int)ta.era, (int)tb.era);
                string kind = era >= Era.Modern ? "box" : era >= Era.Industry ? "steam" : "sail";
                if (routes.TryGetValue(key, out var r) && r.key == kind) continue;
                if (r.ships != null) foreach (var go in r.ships) if (go != null) Destroy(go);
                routes[key] = (kind, MakeRoute(ta, tb, kind));
            }
            var gone = new List<(int, int)>();
            foreach (var kv in routes) if (!want.Contains(kv.Key)) { foreach (var go in kv.Value.ships) if (go != null) Destroy(go); gone.Add(kv.Key); }
            foreach (var k in gone) routes.Remove(k);
            float y = World.SeaLevel + world.seaRise;
            foreach (var kv in routes) foreach (var go in kv.Value.ships) if (go != null) { var p = go.transform.position; if (Mathf.Abs(p.y - y) > 0.05f) go.transform.position = new Vector3(p.x, y, p.z); }
        }

        // ------------------------------------------------------------------ the way by sea

        Vec2 Middle => new Vec2(World.Size * 0.5f, World.Size * 0.5f);

        void EnsureRing()
        {
            if (ring != null) return;
            ring = new float[72];
            for (int i = 0; i < 72; i++)
            {
                float a = i * 5f * Mathf.Deg2Rad; var dir = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                float lastLand = 0f;
                for (float d = 0f; d < World.Size * 0.9f; d += 20f) if (!world.IsWaterAt(Middle + dir * d)) lastLand = d;
                ring[i] = lastLand + 220f;                 // clear of the outermost land, islets included
            }
            // smooth it, so the course does not zig-zag round every headland
            var sm = new float[72];
            for (int i = 0; i < 72; i++) sm[i] = Mathf.Max(ring[i], Mathf.Max(ring[(i + 71) % 72], ring[(i + 1) % 72]) - 60f);
            ring = sm;
        }

        Vec2 Harbour(Tribe t, out float angle)
        {
            Vec2 c = sim.InTown(t) ? sim.TownCentre(t) : t.home;
            Vec2 best = c; float bestD = float.MaxValue; angle = 0f;
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10f * Mathf.Deg2Rad; var dir = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                for (float d = 40f; d < 2000f; d += 20f)
                {
                    var q = c + dir * d;
                    if (world.BiomeAt(q) == Biome.Sea || world.BiomeAt(q) == Biome.DeepSea)
                    {
                        if (d < bestD) { bestD = d; best = q + dir * 40f; }
                        break;
                    }
                }
            }
            var off = best - Middle; angle = Mathf.Atan2(off.y, off.x);
            return best;
        }

        List<Vector3> Course(Tribe from, Tribe to)
        {
            EnsureRing();
            var pa = Harbour(from, out float aa); var pb = Harbour(to, out float ab);
            var pts = new List<Vector3> { V(pa) };
            // out to the open sea, round the island the short way, and in again
            float da = Mathf.DeltaAngle(aa * Mathf.Rad2Deg, ab * Mathf.Rad2Deg);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(da) / 5f));
            for (int k = 0; k <= steps; k++)
            {
                float ang = aa * Mathf.Rad2Deg + da * k / steps;
                int idx = ((Mathf.RoundToInt(ang / 5f) % 72) + 72) % 72;
                var dir = new Vec2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                float r = Mathf.Max(ring[idx], Vec2.Dist(k == 0 ? pa : pb, Middle) * 0f);
                pts.Add(V(Middle + dir * r));
            }
            pts.Add(V(pb));
            return pts;
        }

        static Vector3 V(Vec2 p) => new Vector3(p.x, World.SeaLevel, p.y);

        List<GameObject> MakeRoute(Tribe a, Tribe b, string kind)
        {
            EnsureMaterials();
            var list = new List<GameObject>();
            var there = Course(a, b);
            var back = new List<Vector3>(there); back.Reverse();
            float speed = kind == "box" ? 10f : kind == "steam" ? 7f : 3f;
            for (int i = 0; i < 2; i++)
            {
                var ship = kind == "box" ? Boxship() : kind == "steam" ? Steamer() : Trader();
                ship.transform.SetParent(transform, false);
                var v = ship.AddComponent<Voyage>();
                v.path = i == 0 ? there : back; v.speed = speed; v.offset = i * 0.45f;
                foreach (var r in ship.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                if (kind != "sail") ship.AddComponent<Horn>();
                list.Add(ship);
            }
            return list;
        }

        // ------------------------------------------------------------------ the ships

        static void EnsureMaterials()
        {
            if (wood != null) return;
            wood = StructureVisuals.Mat("weathered_planks", 2f, new Color(0.62f, 0.5f, 0.38f));
            sailcloth = ArtLibrary.ColorMat(new Color(0.88f, 0.84f, 0.74f), 0.05f);
            black = ArtLibrary.ColorMat(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            white = ArtLibrary.ColorMat(new Color(0.9f, 0.9f, 0.88f), 0.2f);
            red = ArtLibrary.ColorMat(new Color(0.6f, 0.08f, 0.06f), 0.15f);
            rust = ArtLibrary.ColorMat(new Color(0.42f, 0.16f, 0.1f), 0.15f);
            glass = ArtLibrary.ColorMat(new Color(0.1f, 0.14f, 0.18f), 0.6f);
            boxes = new[] { new Color(0.65f, 0.15f, 0.1f), new Color(0.1f, 0.3f, 0.55f), new Color(0.15f, 0.45f, 0.25f), new Color(0.8f, 0.6f, 0.15f), new Color(0.55f, 0.55f, 0.55f) }
                .Select(c => ArtLibrary.ColorMat(c, 0.15f)).ToArray();
        }

        static GameObject P(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A two-masted trading ship, about 22 m, square sails.</summary>
        static GameObject Trader()
        {
            var g = new GameObject("Trading ship"); var t = g.transform;
            P(t, PrimitiveType.Cube, wood, new Vector3(0, 0.6f, 0), new Vector3(5.5f, 2.6f, 18f));
            P(t, PrimitiveType.Cube, wood, new Vector3(0, 0.9f, 9.6f), new Vector3(3.6f, 2.2f, 3f), new Vector3(0, 45f, 0));
            P(t, PrimitiveType.Cube, wood, new Vector3(0, 2.6f, -7.5f), new Vector3(5f, 1.6f, 3.5f));
            foreach (float z in new[] { 3.5f, -3f })
            {
                P(t, PrimitiveType.Cylinder, wood, new Vector3(0, 9f, z), new Vector3(0.35f, 8f, 0.35f));
                P(t, PrimitiveType.Cube, sailcloth, new Vector3(0, 10f, z + 0.3f), new Vector3(8f, 7f, 0.08f));
                P(t, PrimitiveType.Cylinder, wood, new Vector3(0, 13.5f, z + 0.2f), new Vector3(0.15f, 4.3f, 0.15f), new Vector3(0, 0, 90));
            }
            return g;
        }

        /// <summary>A coastal steamer, about 55 m: black hull, white deckhouse, a red funnel smoking.</summary>
        static GameObject Steamer()
        {
            var g = new GameObject("Steamer"); var t = g.transform;
            P(t, PrimitiveType.Cube, black, new Vector3(0, 1f, 0), new Vector3(9f, 5f, 52f));
            P(t, PrimitiveType.Cube, rust, new Vector3(0, -1.2f, 0), new Vector3(9.05f, 0.8f, 52.05f));
            P(t, PrimitiveType.Cube, white, new Vector3(0, 5f, -4f), new Vector3(7f, 3f, 16f));
            P(t, PrimitiveType.Cube, glass, new Vector3(0, 5.4f, 4.05f), new Vector3(6.5f, 0.8f, 0.1f));
            P(t, PrimitiveType.Cylinder, red, new Vector3(0, 9.5f, -5f), new Vector3(2.4f, 3.5f, 2.4f));
            P(t, PrimitiveType.Cylinder, black, new Vector3(0, 13f, -5f), new Vector3(2.45f, 0.4f, 2.45f));
            foreach (float z in new[] { 18f, -20f }) P(t, PrimitiveType.Cylinder, black, new Vector3(0, 10f, z), new Vector3(0.4f, 7f, 0.4f));
            StructureVisuals.Smoke(t, new Vector3(0, 13.5f, -5f), 1.2f, new Color(0.2f, 0.2f, 0.2f, 0.45f), 4f);
            return g;
        }

        /// <summary>A container ship, about 160 m, stacked with boxes.</summary>
        static GameObject Boxship()
        {
            var g = new GameObject("Container ship"); var t = g.transform;
            P(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.12f, 0.15f, 0.22f), 0.3f), new Vector3(0, 2f, 0), new Vector3(26f, 9f, 160f));
            P(t, PrimitiveType.Cube, red, new Vector3(0, -2.2f, 0), new Vector3(26.05f, 1f, 160.05f));
            P(t, PrimitiveType.Cube, white, new Vector3(0, 14f, -66f), new Vector3(22f, 16f, 12f));
            P(t, PrimitiveType.Cube, glass, new Vector3(0, 19f, -59.9f), new Vector3(21f, 2f, 0.2f));
            var rnd = new System.Random(5);
            for (int bay = 0; bay < 10; bay++)
                for (int row = -2; row <= 2; row++)
                {
                    int tiers = 1 + rnd.Next(4);
                    for (int k = 0; k < tiers; k++)
                        P(t, PrimitiveType.Cube, boxes[rnd.Next(boxes.Length)], new Vector3(row * 4.9f, 7.8f + k * 2.6f, -50f + bay * 12.6f), new Vector3(4.7f, 2.55f, 12.1f));
                }
            return g;
        }
    }

    /// <summary>A steamer or container ship sounds its horn now and then, heard a long way over the water.</summary>
    public class Horn : MonoBehaviour
    {
        AudioSource src; float next;
        void Start() { src = AudioManager.Spatial(gameObject, SfxSynth.ShipHorn(), 60f, 2500f); if (src != null) { src.loop = false; src.Stop(); } next = Time.unscaledTime + Random.Range(20f, 120f); }
        void Update()
        {
            if (src == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + Random.Range(90f, 240f);
            src.volume = AudioManager.Level;
            src.PlayOneShot(src.clip);
        }
    }

    /// <summary>Sails a ship along its course and back again, turning gently, at a steady speed.</summary>
    public class Voyage : MonoBehaviour
    {
        public List<Vector3> path; public float speed = 3f, offset;
        float[] cum; float total, dist;

        void Start()
        {
            cum = new float[path.Count];
            for (int i = 1; i < path.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            total = Mathf.Max(1f, cum[cum.Length - 1]);
            dist = offset * total * 2f;
            Place(0f);
        }

        void Update()
        {
            float dt = Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            dist = (dist + speed * dt) % (total * 2f);
            Place(dt);
        }

        void Place(float dt)
        {
            // out along the course, then back (a round trip), pausing at neither end
            float d = dist <= total ? dist : total * 2f - dist;
            bool back = dist > total;
            int i = 1; while (i < cum.Length - 1 && cum[i] < d) i++;
            float f = Mathf.InverseLerp(cum[i - 1], cum[i], d);
            var p = Vector3.Lerp(path[i - 1], path[i], f);
            var dir = path[i] - path[i - 1]; if (back) dir = -dir; dir.y = 0f;
            transform.position = new Vector3(p.x, transform.position.y == 0f ? World.SeaLevel : transform.position.y, p.z);
            if (dir.sqrMagnitude > 0.01f)
            {
                var want = Quaternion.LookRotation(dir);
                transform.rotation = dt <= 0f ? want : Quaternion.RotateTowards(transform.rotation, want, 6f * dt);     // a big ship turns slowly
            }
        }
    }
}
