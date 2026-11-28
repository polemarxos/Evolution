using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// The everyday things that make a camp look lived in and grow with it: tilled plots with wattle fences around the
    /// fields, a pen for the herd, racks of drying fish and meat, a hide stretched on a frame, storage jars by the huts and
    /// dugout canoes pulled up on the nearest shore. Each tribe's camp is rebuilt only when what it knows or how big it is
    /// changes.
    /// </summary>
    public class VillageView : MonoBehaviour
    {
        Simulation sim; World world;
        readonly Dictionary<int, (string key, GameObject go)> camps = new Dictionary<int, (string, GameObject)>();
        readonly Dictionary<int, GameObject> plots = new Dictionary<int, GameObject>();
        float nextCheck;
        static Material vcol;

        public void Init(Simulation s) { sim = s; world = s.world; }

        static Material VertexColour()
        {
            if (vcol != null) return vcol;
            vcol = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "VillageVC" };
            vcol.SetFloat("_UseVertexColor", 1f); vcol.SetColor("_Color", Color.white); vcol.SetFloat("_Glossiness", 0.2f);
            return vcol;
        }
        static Material Wood => StructureVisuals.Mat("rough_wood", 1.5f, new Color(0.72f, 0.6f, 0.47f));
        static Material Withy => StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.62f, 0.5f, 0.34f));
        static Material Soil => StructureVisuals.Mat("dirt", 3f, new Color(0.72f, 0.6f, 0.5f), 0.05f, "Ground");
        static Material Hide => StructureVisuals.Mat("clay_plaster", 1.2f, new Color(0.75f, 0.58f, 0.4f));
        static Material Flesh => StructureVisuals.Mat("clay_plaster", 0.6f, new Color(0.55f, 0.22f, 0.16f));
        static Material FishMat => StructureVisuals.Mat("rusty_metal_02", 0.5f, new Color(0.75f, 0.75f, 0.72f), 0.3f);

        bool TribeKnows(int tribe, Idea idea)
        {
            foreach (var p in sim.Members(tribe)) if (p.alive && p.Knows(idea)) return true;
            return false;
        }

        void Update()
        {
            if (sim == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 4f;
            foreach (var t in sim.tribes)
            {
                if (t.extinct) { if (camps.TryGetValue(t.id, out var old)) { Destroy(old.go); camps.Remove(t.id); } continue; }
                int n = sim.Members(t.id).Count;
                bool herd = TribeKnows(t.id, Idea.Herding) || TribeKnows(t.id, Idea.Taming);
                bool dry = TribeKnows(t.id, Idea.Drying), fish = TribeKnows(t.id, Idea.Fishing), hide = TribeKnows(t.id, Idea.Clothing);
                bool pots = TribeKnows(t.id, Idea.Pottery), boats = TribeKnows(t.id, Idea.Boats);
                int tame = 0; foreach (var a in world.animals) if (a.alive && a.ownerTribe == t.id && a.species != Species.Dog) tame++;
                string key = $"{(int)t.home.x},{(int)t.home.y}|{n / 6}|{(herd && tame > 0 ? 1 : 0)}{(dry ? 1 : 0)}{(fish ? 1 : 0)}{(hide ? 1 : 0)}{(pots ? 1 : 0)}{(boats ? 1 : 0)}";
                if (camps.TryGetValue(t.id, out var c) && c.key == key) continue;
                if (c.go != null) Destroy(c.go);
                camps[t.id] = (key, BuildCamp(t, n, herd && tame > 0, dry, fish, hide, pots, boats));
            }
            // tilled plots and fences under every field
            var alive = new HashSet<int>();
            foreach (var node in world.nodes)
            {
                if (!node.alive || node.kind != NodeKind.Field) continue;
                alive.Add(node.id);
                if (!plots.ContainsKey(node.id)) plots[node.id] = BuildPlot(node);
            }
            var gone = new List<int>();
            foreach (var kv in plots) if (!alive.Contains(kv.Key)) { Destroy(kv.Value); gone.Add(kv.Key); }
            foreach (var id in gone) plots.Remove(id);
        }

        Vector3 Ground(Vec2 p, float lift = 0f) => new Vector3(p.x, world.HeightAt(p) + lift, p.y);

        GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 worldPos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(worldPos, rot);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>A pole between two points on the ground, at a height above it.</summary>
        void Rail(Transform parent, Vec2 a, Vec2 b, float h, float thick, Material m)
        {
            Vector3 pa = Ground(a, h), pb = Ground(b, h);
            Vector3 mid = (pa + pb) * 0.5f, d = pb - pa;
            if (d.sqrMagnitude < 0.01f) return;
            Part(parent, PrimitiveType.Cylinder, m, mid, new Vector3(thick, d.magnitude * 0.5f, thick), Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        /// <summary>A wattle fence along a closed loop of points, posts every couple of metres, a gap for the gate.</summary>
        void Fence(Transform parent, List<Vec2> loop, int gateAt)
        {
            for (int i = 0; i < loop.Count; i++)
            {
                Vec2 a = loop[i], b = loop[(i + 1) % loop.Count];
                Part(parent, PrimitiveType.Cylinder, Wood, Ground(a, 0.55f), new Vector3(0.09f, 0.6f, 0.09f), Quaternion.Euler(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                if (i == gateAt) continue;
                for (int k = 0; k < 3; k++) Rail(parent, a, b, 0.3f + k * 0.28f, 0.045f, Withy);
            }
        }

        GameObject BuildPlot(ResourceNode field)
        {
            var go = new GameObject("Plot " + field.id);
            go.transform.SetParent(transform, false);
            float yaw = -((field.id * 137.5f) % 360f) * Mathf.Deg2Rad;     // lined up with the grain drawn by WorldView
            Vec2 ax = new Vec2(Mathf.Cos(yaw), Mathf.Sin(yaw)), ay = new Vec2(-ax.y, ax.x);
            const float hx = 5.6f, hy = 5f;
            // furrowed soil that follows the ground
            var v = new List<Vector3>(); var t = new List<int>();
            int nx = 20, ny = 18;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = -hx + 2 * hx * i / nx, w = -hy + 2 * hy * j / ny;
                    Vec2 p = field.pos + ax * u + ay * w;
                    float ridge = (i % 2 == 0) ? 0.13f : 0.02f;
                    v.Add(Ground(p, ridge));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "Plot" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            if (m.normals[0].y < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Soil; mr.shadowCastingMode = ShadowCastingMode.Off;
            // a fence to keep the deer and the goats out, once the tribe has animals or the field is an old one
            var loop = new List<Vec2>();
            float fx = hx + 0.8f, fy = hy + 0.8f;
            var corners = new[] { new Vector2(-fx, -fy), new Vector2(fx, -fy), new Vector2(fx, fy), new Vector2(-fx, fy) };
            for (int e = 0; e < 4; e++)
            {
                Vec2 c0 = field.pos + ax * corners[e].x + ay * corners[e].y, c1 = field.pos + ax * corners[(e + 1) % 4].x + ay * corners[(e + 1) % 4].y;
                int seg = Mathf.CeilToInt(Vec2.Dist(c0, c1) / 2.2f);
                for (int k = 0; k < seg; k++) loop.Add(c0 + (c1 - c0) * (k / (float)seg));
            }
            Fence(go.transform, loop, 2);
            return go;
        }

        GameObject BuildCamp(Tribe t, int n, bool pen, bool dry, bool fish, bool hide, bool pots, bool boats)
        {
            var go = new GameObject("Camp " + t.name);
            go.transform.SetParent(transform, false);
            Vec2 home = t.home;
            var rnd = new System.Random(t.id * 7 + 3);
            Vec2 Spot(float dist, float ang) { var q = home + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist; return world.IsWalkable(q) && !world.InCave(q) ? q : home + new Vec2(Mathf.Cos(ang + 1f), Mathf.Sin(ang + 1f)) * (dist + 4f); }

            if (pen)
            {
                // the tame herd grazes around home + (40, 25): a round pen with a gate towards the huts
                Vec2 c = home + new Vec2(40, 25);
                float r = 12f + Mathf.Min(14f, n * 0.4f);
                var loop = new List<Vec2>();
                int seg = Mathf.CeilToInt(2 * Mathf.PI * r / 2.4f);
                for (int i = 0; i < seg; i++) { float a = i * 2 * Mathf.PI / seg; loop.Add(c + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
                int gate = Mathf.RoundToInt((Mathf.Atan2(home.y - c.y, home.x - c.x) + 2 * Mathf.PI) % (2 * Mathf.PI) / (2 * Mathf.PI) * seg) % seg;
                Fence(go.transform, loop, gate);
            }
            if (dry || fish)
            {
                // A-frame racks hung with strips of meat or split fish, drying in the wind and smoke
                int racks = 1 + Mathf.Min(3, n / 8);
                for (int i = 0; i < racks; i++)
                {
                    Vec2 p = Spot(9f + i * 3.2f, 2.2f + i * 0.35f);
                    Vec2 dir = new Vec2(Mathf.Cos(1.3f + i), Mathf.Sin(1.3f + i)), side = new Vec2(-dir.y, dir.x);
                    Vec2 a = p - side * 1.4f, b = p + side * 1.4f;
                    foreach (var end in new[] { a, b })
                    {
                        Rail(go.transform, end - dir * 0.45f, end, 0.75f, 0.05f, Wood);
                        Rail(go.transform, end + dir * 0.45f, end, 0.75f, 0.05f, Wood);
                    }
                    Rail(go.transform, a, b, 1.45f, 0.04f, Wood);
                    for (int k = 0; k < 7; k++)
                    {
                        Vec2 q = a + (b - a) * ((k + 0.5f) / 7f);
                        bool isFish = fish && (k + i) % 2 == 0;
                        Part(go.transform, PrimitiveType.Cube, isFish ? FishMat : Flesh, Ground(q, 1.2f), isFish ? new Vector3(0.12f, 0.45f, 0.03f) : new Vector3(0.09f, 0.5f, 0.02f),
                             Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(0, 0, rnd.Next(-8, 8)));
                    }
                }
            }
            if (hide)
            {
                // a hide stretched on a square frame to dry, propped against two poles
                Vec2 p = Spot(7.5f, 4.1f);
                var frame = new GameObject("HideFrame"); frame.transform.SetParent(go.transform, false);
                frame.transform.SetPositionAndRotation(Ground(p, 0.9f), Quaternion.Euler(-18f, rnd.Next(0, 360), 0));
                var f = frame.transform;
                for (int k = 0; k < 4; k++)
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(f, false);
                    bar.transform.localPosition = k < 2 ? new Vector3(k == 0 ? -0.8f : 0.8f, 0, 0) : new Vector3(0, k == 2 ? -0.8f : 0.8f, 0);
                    bar.transform.localRotation = k < 2 ? Quaternion.identity : Quaternion.Euler(0, 0, 90);
                    bar.transform.localScale = new Vector3(0.06f, 0.9f, 0.06f);
                    bar.GetComponent<MeshRenderer>().sharedMaterial = Wood;
                }
                var skin = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(skin.GetComponent<Collider>());
                skin.transform.SetParent(f, false); skin.transform.localScale = new Vector3(1.35f, 1.3f, 0.02f);
                skin.GetComponent<MeshRenderer>().sharedMaterial = Hide;
            }
            if (pots)
            {
                // storage jars by the huts and the fire, more as the camp grows
                int jars = 3 + Mathf.Min(12, n / 3);
                var pm = ToolMeshes.Pot();
                for (int i = 0; i < jars; i++)
                {
                    Vec2 p = Spot(5f + (i % 4) * 1.1f + rnd.Next(0, 3), 5.2f + i * 0.21f);
                    var j = new GameObject("Jar"); j.transform.SetParent(go.transform, false);
                    j.transform.SetPositionAndRotation(Ground(p, 0.18f * (2.2f + (i % 3) * 0.6f) * 0.5f), Quaternion.Euler(0, rnd.Next(0, 360), 0));
                    j.transform.localScale = Vector3.one * (2.2f + (i % 3) * 0.6f);
                    j.AddComponent<MeshFilter>().sharedMesh = pm;
                    var r = j.AddComponent<MeshRenderer>(); r.sharedMaterial = VertexColour();
                }
            }
            if (boats)
            {
                // dugouts pulled up on the nearest beach, bows towards the water
                Vec2 shore = home; bool found = false; float best = float.MaxValue; Vec2 sea = home;
                for (int i = 0; i < 64 && !found; i++)
                {
                    float a = i / 64f * Mathf.PI * 2f;
                    for (float d = 30f; d < 700f; d += 10f)
                    {
                        Vec2 q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                        if (world.IsWaterAt(q)) { if (d < best) { best = d; shore = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (d - 6f); sea = q; } break; }
                    }
                }
                if (best < 700f)
                {
                    Vec2 toSea = (sea - shore).Normalized, side = new Vec2(-toSea.y, toSea.x);
                    int count = 1 + Mathf.Min(4, n / 8);
                    var cm = ToolMeshes.Canoe();
                    for (int i = 0; i < count; i++)
                    {
                        Vec2 p = shore + side * ((i - (count - 1) * 0.5f) * 1.6f) - toSea * (i % 2) * 1.2f;
                        var b = new GameObject("Dugout"); b.transform.SetParent(go.transform, false);
                        b.transform.SetPositionAndRotation(Ground(p, 0.32f), Quaternion.LookRotation(new Vector3(toSea.x, 0, toSea.y)) * Quaternion.Euler(0, rnd.Next(-12, 12), rnd.Next(-6, 6)));
                        b.AddComponent<MeshFilter>().sharedMesh = cm;
                        b.AddComponent<MeshRenderer>().sharedMaterial = StructureVisuals.Mat("rough_wood", 1.2f, new Color(0.75f, 0.6f, 0.45f));
                    }
                }
            }
            return go;
        }
    }
}
