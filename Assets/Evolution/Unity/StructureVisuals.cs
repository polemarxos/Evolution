using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Turns a sail or wheel.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 40f;
        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f), Space.Self);
    }

    /// <summary>Makes a fire or forge light flicker.</summary>
    public class Flicker : MonoBehaviour
    {
        public float baseIntensity = 2f;
        Light l;
        void Awake() => l = GetComponent<Light>();
        void Update() { if (l != null) l.intensity = baseIntensity * (0.8f + Mathf.PerlinNoise(Time.time * 5f, transform.position.x) * 0.4f); }
    }

    /// <summary>
    /// Buildings made from photo-textured parts: thatch, daub, timber, dry stone, brick, tiles and iron.
    /// Each era's homes and workshops look the way their real counterparts did.
    /// </summary>
    public static class StructureVisuals
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Shader tri;

        public static Material Mat(string tex, float metresPerTile, Color tint, float gloss = 0.08f, string folder = "Building", float desat = 0f)
        {
            string key = tex + metresPerTile + tint.ToString("F4") + gloss + "/" + desat;
            if (mats.TryGetValue(key, out var m)) return m;
            tri ??= Shader.Find("Evolution/Triplanar") ?? Shader.Find("Standard");
            m = new Material(tri) { enableInstancing = true, name = "Tri_" + tex };
            var d = ArtLibrary.Tex($"Art/{folder}/{tex}_diff");
            var n = ArtLibrary.Tex($"Art/{folder}/{tex}_nor");
            if (d != null) m.SetTexture("_MainTex", d);
            if (n != null) m.SetTexture("_BumpMap", n);
            m.SetFloat("_Scale", metresPerTile);
            m.SetColor("_Color", tint);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Desat", desat);
            mats[key] = m;
            recipes[m] = (tex, folder);
            // the weathered versions, made with the surface
            if (!makingAged)
            {
                makingAged = true;
                for (int st = 1; st <= 4; st++) aged[(m, st)] = Mat(tex, metresPerTile, AgedTint(tint, st), gloss, folder, desat);
                makingAged = false;
            }
            return m;
        }

        static bool makingAged;
        static readonly Dictionary<(Material, int), Material> aged = new Dictionary<(Material, int), Material>();
        /// <summary>The same surface after years of weather: darker, and greened by moss and damp (stage 1..4).</summary>
        public static Color AgedTint(Color c, int stage)
        {
            float wear = stage / 4f;
            var moss = new Color(0.62f, 0.72f, 0.48f);
            // Gently: the tint is a gamma colour, and Unity squares it (roughly) into linear light, so the old
            // "85 % moss, 25 % darker" came out three times darker on screen: weathered huts looked black.
            var a = Color.Lerp(c, new Color(c.r * moss.r, c.g * moss.g, c.b * moss.b, c.a), wear * 0.35f) * Mathf.Lerp(1f, 0.88f, wear);
            a.a = c.a;
            return a;
        }
        /// <summary>The weathered version of a building surface made by <see cref="Mat"/>, or null for other materials.</summary>
        public static Material Aged(Material m, int stage) => m != null && aged.TryGetValue((m, Mathf.Clamp(stage, 1, 4)), out var a) ? a : null;

        static readonly Dictionary<Material, (string tex, string folder)> recipes = new Dictionary<Material, (string, string)>();
        /// <summary>The same surface with another tint, made the same way as the original (a copied material drew black).</summary>
        public static Material Retint(Material m, Color tint)
        {
            if (m == null || !recipes.TryGetValue(m, out var r)) return null;
            return Mat(r.tex, m.GetFloat("_Scale"), tint, m.GetFloat("_Glossiness"), r.folder, m.HasProperty("_Desat") ? m.GetFloat("_Desat") : 0f);
        }

        static Material Thatch => Mat("thatch_roof_angled", 2.2f, new Color(0.95f, 0.9f, 0.8f));
        static Material Daub => Mat("clay_plaster", 2.5f, new Color(0.9f, 0.82f, 0.7f));
        static Material Timber => Mat("rough_wood", 1.5f, new Color(0.8f, 0.68f, 0.55f));
        static Material Logs => Mat("wood_trunk_wall", 2.5f, Color.white);
        static Material Planks => Mat("weathered_planks", 2f, new Color(0.85f, 0.75f, 0.65f));
        // the photo's stones are red-brown; island limestone and granite are grey
        static Material DryStone => Mat("stacked_stone_wall", 2.5f, new Color(1.25f, 1.22f, 1.15f), 0.08f, "Building", 0.8f);
        static Material Brick => Mat("red_brick", 2.2f, Color.white);
        static Material Tiles => Mat("clay_roof_tiles", 2.5f, Color.white);
        static Material Iron => Mat("rusty_metal_02", 2f, new Color(0.7f, 0.7f, 0.7f), 0.3f);
        static Material Dirt => Mat("dirt", 3f, Color.white, 0.05f, "Ground");
        static Material Dark => ArtLibrary.ColorMat(new Color(0.02f, 0.015f, 0.01f), 0f);

        // ------------------------------------------------------------ parts

        static GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static GameObject MeshPart(Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static Mesh roof, cone, mound;

        /// <summary>A gabled roof one unit wide (x), one long (z), one high, with closed gable ends.</summary>
        static Mesh Roof()
        {
            if (roof != null) return roof;
            var v = new List<Vector3>(); var t = new List<int>();
            void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            void T(Vector3 a, Vector3 b, Vector3 c) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.AddRange(new[] { i, i + 1, i + 2 }); }
            Vector3 lf = new Vector3(-0.5f, 0, -0.5f), lb = new Vector3(-0.5f, 0, 0.5f), rf = new Vector3(0.5f, 0, -0.5f), rb = new Vector3(0.5f, 0, 0.5f);
            Vector3 tf = new Vector3(0, 1, -0.5f), tb = new Vector3(0, 1, 0.5f);
            Q(lf, tf, tb, lb);          // left slope
            Q(rb, tb, tf, rf);          // right slope
            T(lf, rf, tf);              // front gable
            T(rb, lb, tb);              // back gable
            Q(lb, rb, rf, lf);          // underside
            roof = new Mesh { name = "Roof" };
            roof.SetVertices(v); roof.SetTriangles(t, 0); roof.RecalculateNormals(); roof.RecalculateBounds();
            return roof;
        }

        static Mesh Cone()
        {
            if (cone != null) return cone;
            var b = new MeshBuilder(5);
            b.Cylinder(Vector3.zero, Vector3.up, 1f, 0f, 18, Color.white, false);
            return cone = b.Build("Cone");
        }

        static Mesh Mound()
        {
            if (mound != null) return mound;
            var b = new MeshBuilder(9);
            b.Blob(Vector3.zero, new Vector3(1f, 0.45f, 1.6f), Color.white, 0.08f, 6, 12, 0f);
            return mound = b.Build("Mound");
        }

        public static void Smoke(Transform parent, Vector3 pos, float size, Color col, float rate)
        {
            var smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(parent, false);
            smoke.transform.localPosition = pos;
            smoke.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var sm = smoke.main;
            sm.startLifetime = 9f; sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f); sm.startSize = new ParticleSystem.MinMaxCurve(size, size * 2f);
            sm.startColor = col; sm.simulationSpace = ParticleSystemSimulationSpace.World; sm.maxParticles = 300;
            var em = smoke.emission; em.rateOverTime = rate;
            var sh = smoke.shape; sh.angle = 6; sh.radius = 0.2f;
            var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.6f); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(0.2f);
            var sz = smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 3f));
            var c = smoke.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0, 1) });
            c.color = g;
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
        }

        static void Glow(Transform parent, Vector3 pos, float range, float intensity)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.2f); l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            go.AddComponent<Flicker>().baseIntensity = intensity;
        }

        // ------------------------------------------------------------ buildings

        public static void Build(GameObject root, Structure s, int era)
        {
            var t = root.transform;
            switch (s.kind)
            {
                case StructureKind.Hut: Hut(t, s.id); break;
                case StructureKind.Kiln: Kiln(t); break;
                case StructureKind.Longhouse: if (era >= 5) TownHouse(t, era, s.id); else Longhouse(t); break;
                case StructureKind.StoneHouse: if (era >= 5) TownHouse(t, era, s.id); else StoneHouse(t, era >= 3); break;
                case StructureKind.Granary: Granary(t); break;
                case StructureKind.Forge: Forge(t); break;
                case StructureKind.Mill: Mill(t); break;
                case StructureKind.Factory: Factory(t); break;
                case StructureKind.Grave: Grave(t, s.id); break;
                case StructureKind.Shelter: Shelter(t, s.id); break;
            }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>Poles and lashed cross-bars round a building that is still going up.</summary>
        public static GameObject Scaffold(Transform t, float radius, float height)
        {
            var g = new GameObject("Scaffold"); g.transform.SetParent(t, false);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f;
                var p = new Vector3(Mathf.Cos(a) * radius, height * 0.5f, Mathf.Sin(a) * radius);
                Part(g.transform, PrimitiveType.Cylinder, Timber, p, new Vector3(0.09f, height * 0.5f, 0.09f), new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                float b = a + Mathf.PI * 0.5f;
                var q = new Vector3(Mathf.Cos(b) * radius, 0, Mathf.Sin(b) * radius);
                for (int k = 1; k <= 2; k++)
                {
                    var mid = (p + q) * 0.5f; mid.y = height * k / 3f;
                    var bar = Part(g.transform, PrimitiveType.Cylinder, Timber, mid, new Vector3(0.06f, (q - p).magnitude * 0.5f, 0.06f), Vector3.zero);
                    bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(q.x - p.x, 0, q.z - p.z).normalized);
                }
            }
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return g;
        }

        /// <summary>A round hut: a cone of thatch over bent poles, the pole tips sticking out at the top.</summary>
        static void Hut(Transform t, int seed)
        {
            var rnd = new System.Random(seed);
            float r = 2.2f + (float)rnd.NextDouble() * 0.4f;
            RoofPart(MeshPart(t, Cone(), Thatch, new Vector3(0, 0.15f, 0), new Vector3(r, 3.2f, r)));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f;
                Part(t, PrimitiveType.Cylinder, Timber, new Vector3(Mathf.Cos(a) * 0.15f, 3.35f, Mathf.Sin(a) * 0.15f), new Vector3(0.07f, 0.35f, 0.07f), new Vector3(Mathf.Cos(a) * 18f, 0, Mathf.Sin(a) * 18f));
            }
            // Doorway: a dark opening framed by two posts.
            Part(t, PrimitiveType.Cube, Dark, new Vector3(0, 0.75f, r * 0.62f), new Vector3(0.9f, 1.5f, 0.6f), new Vector3(-20, 0, 0));
            Part(t, PrimitiveType.Cylinder, Timber, new Vector3(-0.55f, 0.8f, r * 0.7f), new Vector3(0.1f, 0.85f, 0.1f), new Vector3(-22, 0, 0));
            Part(t, PrimitiveType.Cylinder, Timber, new Vector3(0.55f, 0.8f, r * 0.7f), new Vector3(0.1f, 0.85f, 0.1f), new Vector3(-22, 0, 0));
            Part(t, PrimitiveType.Cylinder, Dirt, new Vector3(0, 0.02f, 0), new Vector3(r * 2.1f, 0.03f, r * 2.1f));
            // the hearth inside: smoke seeping out through the thatch at the top
            Smoke(t, new Vector3(0, 3.3f, 0), 0.35f, new Color(0.5f, 0.5f, 0.5f, 0.18f), 1.2f);
        }

        static void Kiln(Transform t)
        {
            var clay = Mat("clay_plaster", 1.5f, new Color(0.85f, 0.55f, 0.4f));
            Part(t, PrimitiveType.Sphere, clay, new Vector3(0, 0.6f, 0), new Vector3(2.4f, 2f, 2.4f));
            Part(t, PrimitiveType.Cylinder, clay, new Vector3(0, 1.9f, 0), new Vector3(0.6f, 0.5f, 0.6f));
            Part(t, PrimitiveType.Cube, Dark, new Vector3(0, 0.4f, 1.05f), new Vector3(0.6f, 0.5f, 0.4f));
            Glow(t, new Vector3(0, 0.5f, 1.4f), 6f, 1.2f);
            Smoke(t, new Vector3(0, 2.4f, 0), 0.6f, new Color(0.4f, 0.4f, 0.4f, 0.35f), 3f);
        }

        /// <summary>A Neolithic longhouse: daub walls on timber posts under a long thatched roof.</summary>
        static void Longhouse(Transform t)
        {
            const float L = 13f, W = 5.5f, H = 1.9f;
            Part(t, PrimitiveType.Cube, Daub, new Vector3(-W / 2, H / 2, 0), new Vector3(0.3f, H, L));
            Part(t, PrimitiveType.Cube, Daub, new Vector3(W / 2, H / 2, 0), new Vector3(0.3f, H, L));
            Part(t, PrimitiveType.Cube, Daub, new Vector3(0, H / 2, -L / 2), new Vector3(W, H, 0.3f));
            Part(t, PrimitiveType.Cube, Daub, new Vector3(-1.6f, H / 2, L / 2), new Vector3(2.3f, H, 0.3f));
            Part(t, PrimitiveType.Cube, Daub, new Vector3(1.6f, H / 2, L / 2), new Vector3(2.3f, H, 0.3f));
            Part(t, PrimitiveType.Cube, Dark, new Vector3(0, 0.85f, L / 2 - 0.05f), new Vector3(0.95f, 1.7f, 0.2f));
            for (int i = 0; i <= 4; i++)
            {
                float z = -L / 2 + i * L / 4;
                Part(t, PrimitiveType.Cylinder, Timber, new Vector3(-W / 2 - 0.05f, H / 2, z), new Vector3(0.22f, H / 2 + 0.05f, 0.22f));
                Part(t, PrimitiveType.Cylinder, Timber, new Vector3(W / 2 + 0.05f, H / 2, z), new Vector3(0.22f, H / 2 + 0.05f, 0.22f));
            }
            RoofPart(MeshPart(t, Roof(), Thatch, new Vector3(0, H - 0.1f, 0), new Vector3(W + 1.6f, 3.4f, L + 1.2f)));
            RoofPart(Part(t, PrimitiveType.Cylinder, Timber, new Vector3(0, H + 3.3f, 0), new Vector3(0.18f, L / 2 + 0.6f, 0.18f), new Vector3(90, 0, 0)));
            Furnish(t, 1, W - 0.6f, L - 0.6f, 0f, 3);
            Cutaway(t, 8f);
            Smoke(t, new Vector3(0, H + 3.4f, 1.5f), 0.5f, new Color(0.45f, 0.45f, 0.45f, 0.25f), 2f);
        }

        /// <summary>A dry-stone house; later ones get a fired clay tile roof, earlier ones thatch.</summary>
        static void StoneHouse(Transform t, bool tiles)
        {
            const float L = 7.5f, W = 5f, H = 2.5f;
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(-W / 2, H / 2, 0), new Vector3(0.6f, H, L));
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(W / 2, H / 2, 0), new Vector3(0.6f, H, L));
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(0, H / 2, -L / 2), new Vector3(W + 0.6f, H, 0.6f));
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(-1.7f, H / 2, L / 2), new Vector3(2.2f, H, 0.6f));
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(1.7f, H / 2, L / 2), new Vector3(2.2f, H, 0.6f));
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(0, H - 0.3f, L / 2), new Vector3(1.3f, 0.6f, 0.6f));
            Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 1.0f, L / 2 + 0.1f), new Vector3(1.2f, 2f, 0.12f));
            Part(t, PrimitiveType.Cube, Dark, new Vector3(-W / 2 - 0.02f, 1.5f, 1.2f), new Vector3(0.62f, 0.6f, 0.7f));
            Part(t, PrimitiveType.Cube, Dark, new Vector3(W / 2 + 0.02f, 1.5f, -1.2f), new Vector3(0.62f, 0.6f, 0.7f));
            // gable walls under the roof
            RoofPart(MeshPart(t, Roof(), DryStone, new Vector3(0, H, 0), new Vector3(W + 0.6f, 2.3f, L + 0.6f)));
            RoofPart(MeshPart(t, Roof(), tiles ? Tiles : Thatch, new Vector3(0, H + 0.05f, 0), new Vector3(W + 1.4f, 2.45f, L + 1.3f)));
            RoofPart(Part(t, PrimitiveType.Cube, DryStone, new Vector3(W / 2 - 0.8f, H + 2f, -L / 2 + 1.2f), new Vector3(0.7f, 1.8f, 0.7f)));
            Furnish(t, tiles ? 3 : 2, W - 1.2f, L - 1.2f, 0f, 2);
            Cutaway(t, 5f);
            Smoke(t, new Vector3(W / 2 - 0.8f, H + 3f, -L / 2 + 1.2f), 0.45f, new Color(0.45f, 0.45f, 0.45f, 0.3f), 2.5f);
        }

        /// <summary>The family home in the later ages: a brick house with a slate roof and chimney after steam, a
        /// white-rendered flat-roofed house with wide windows in the modern age, glass and solar tiles in the future.</summary>
        static void TownHouse(Transform t, int era, int seed)
        {
            var rnd = new System.Random(seed);
            const float L = 9f, W = 6.5f;
            if (era <= 6)
            {
                float H = 5.8f;
                // hollow brick walls round two floors, so the rooms show when the roof is lifted away
                Part(t, PrimitiveType.Cube, Brick, new Vector3(W / 2 - 0.15f, H / 2, 0), new Vector3(0.3f, H, L));
                Part(t, PrimitiveType.Cube, Brick, new Vector3(-W / 2 + 0.15f, H / 2, 0), new Vector3(0.3f, H, L));
                Part(t, PrimitiveType.Cube, Brick, new Vector3(0, H / 2, L / 2 - 0.15f), new Vector3(W, H, 0.3f));
                Part(t, PrimitiveType.Cube, Brick, new Vector3(0, H / 2, -L / 2 + 0.15f), new Vector3(W, H, 0.3f));
                Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 0), new Vector3(W - 0.5f, 0.1f, L - 0.5f));
                RoofPart(Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 2.85f, 0.8f), new Vector3(W - 0.5f, 0.12f, L - 2.1f)));
                Furnish(t, era, W - 0.8f, L - 0.8f, 0.1f, 2);
                Furnish(t, era, W - 0.8f, L - 0.8f, 2.92f, -2);
                for (int fl = 0; fl < 2; fl++)
                    for (int k = -1; k <= 1; k++)
                    {
                        Part(t, PrimitiveType.Cube, Dark, new Vector3(W / 2 + 0.02f, 1.6f + fl * 2.8f, k * 2.6f), new Vector3(0.06f, 1.4f, 0.9f));
                        Part(t, PrimitiveType.Cube, Daub, new Vector3(W / 2 + 0.06f, 0.85f + fl * 2.8f, k * 2.6f), new Vector3(0.1f, 0.12f, 1.1f));
                    }
                Part(t, PrimitiveType.Cube, Planks, new Vector3(-W / 2 - 0.03f, 1.1f, 0), new Vector3(0.08f, 2.2f, 1.1f));
                RoofPart(MeshPart(t, Roof(), Mat("clay_roof_tiles", 2.5f, new Color(0.62f, 0.64f, 0.7f)), new Vector3(0, H, 0), new Vector3(W + 0.8f, 2.6f, L + 0.6f)));
                RoofPart(Part(t, PrimitiveType.Cube, Brick, new Vector3(0, H + 2.3f, -L / 2 + 0.8f), new Vector3(0.9f, 2.2f, 0.9f)));
                Cutaway(t, 6f);
                Smoke(t, new Vector3(0, H + 3.5f, -L / 2 + 0.8f), 0.45f, new Color(0.35f, 0.35f, 0.35f, 0.35f), 2f);
            }
            else
            {
                bool future = era >= 9;
                float H = 6.4f;
                var render = Mat("clay_plaster", 3f, future ? new Color(0.97f, 0.97f, 0.98f) : new Color(0.93f, 0.92f, 0.88f));
                var glass = ArtLibrary.ColorMat(new Color(0.12f, 0.17f, 0.2f), 0.9f);
                // ground floor: thin walls round open rooms; the upper floor comes off with the roof when looked into
                Part(t, PrimitiveType.Cube, render, new Vector3(W / 2 - 0.1f, H / 4, 0), new Vector3(0.2f, H / 2, L));
                Part(t, PrimitiveType.Cube, render, new Vector3(-W / 2 + 0.1f, H / 4, 0), new Vector3(0.2f, H / 2, L));
                Part(t, PrimitiveType.Cube, render, new Vector3(0, H / 4, L / 2 - 0.1f), new Vector3(W, H / 2, 0.2f));
                Part(t, PrimitiveType.Cube, render, new Vector3(0, H / 4, -L / 2 + 0.1f), new Vector3(W, H / 2, 0.2f));
                Part(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.55f, 0.45f, 0.35f), 0.3f), new Vector3(0, 0.04f, 0), new Vector3(W - 0.3f, 0.08f, L - 0.3f));
                RoofPart(Part(t, PrimitiveType.Cube, render, new Vector3(0, H / 2 - 0.1f, 0), new Vector3(W, 0.2f, L)));
                RoofPart(Part(t, PrimitiveType.Cube, render, new Vector3(-0.8f, H * 0.75f, -0.8f), new Vector3(W - 1.6f, H / 2, L - 1.6f)));
                Furnish(t, era, W - 0.6f, L - 0.6f, 0.08f, 2);
                Cutaway(t, 6f);
                // wide windows on both floors
                Part(t, PrimitiveType.Cube, glass, new Vector3(W / 2 + 0.02f, H / 4, 0), new Vector3(0.05f, 1.9f, L * 0.7f));
                RoofPart(Part(t, PrimitiveType.Cube, glass, new Vector3(W / 2 - 1.58f, H * 0.75f, -0.8f), new Vector3(0.05f, 1.8f, (L - 1.6f) * 0.6f)));
                Part(t, PrimitiveType.Cube, glass, new Vector3(0, H / 4, L / 2 + 0.02f), new Vector3(W * 0.6f, 1.9f, 0.05f));
                if (future)
                {
                    // solar tiles on the roof, a garden on the terrace
                    RoofPart(Part(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.05f, 0.08f, 0.16f), 0.9f), new Vector3(-0.8f, H + 0.06f, -0.8f), new Vector3(W - 1.8f, 0.1f, L - 1.8f)));
                    Part(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.2f, 0.4f, 0.15f), 0.1f), new Vector3(W / 2 - 0.8f, H / 2 + 0.08f, L / 2 - 0.8f), new Vector3(1.5f, 0.15f, 1.5f));
                }
                else RoofPart(Part(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.25f, 0.25f, 0.27f), 0.1f), new Vector3(-0.8f, H + 0.05f, -0.8f), new Vector3(W - 1.4f, 0.12f, L - 1.4f)));
                // a car outside the door once there are cars
                if (rnd.NextDouble() < 0.7)
                {
                    var paint = ArtLibrary.ColorMat(new[] { new Color(0.6f, 0.05f, 0.05f), new Color(0.1f, 0.2f, 0.45f), new Color(0.85f, 0.85f, 0.85f) }[rnd.Next(3)], 0.8f);
                    Part(t, PrimitiveType.Cube, paint, new Vector3(W / 2 + 3f, 0.75f, -2f), new Vector3(1.8f, 0.7f, 4.4f));
                    Part(t, PrimitiveType.Cube, glass, new Vector3(W / 2 + 3f, 1.35f, -2.2f), new Vector3(1.6f, 0.55f, 2.2f));
                }
            }
        }

        static GameObject RoofPart(GameObject g) { g.name = "Roof"; return g; }

        static void Cutaway(Transform t, float radius) => t.gameObject.AddComponent<RoofCutaway>().radius = radius;

        /// <summary>The rooms of a home: a hearth or stove, a table with stools, beds along the wall and, from the
        /// modern age, a sofa facing a screen. <paramref name="beds"/> below zero furnishes an upper floor (beds only).</summary>
        static void Furnish(Transform t, int era, float W, float L, float y, int beds)
        {
            var g = new GameObject("Rooms"); g.transform.SetParent(t, false);
            g.SetActive(false); // shown only when the roof is lifted away (RoofCutaway)
            var f = g.transform;
            var wood = era >= 7 ? ArtLibrary.ColorMat(new Color(0.55f, 0.4f, 0.28f), 0.4f) : Planks;
            var cloth = ArtLibrary.ColorMat(era >= 7 ? new Color(0.35f, 0.45f, 0.6f) : new Color(0.55f, 0.45f, 0.32f), 0f);
            bool upper = beds < 0; beds = Mathf.Abs(beds);
            var occ = t.GetComponent<Occupants>() ?? t.gameObject.AddComponent<Occupants>(); occ.era = era;
            if (upper) g.name = "RoomsUpper";
            // a floor under the rooms, deep enough to cover the slope inside (WorldView lifts the rooms to the highest ground)
            if (!upper) Part(f, PrimitiveType.Cube, era >= 5 ? Planks : Dirt, new Vector3(0, y - 0.75f, 0), new Vector3(W, 1.6f, L));
            if (!upper) y += 0.06f;
            // beds against the back wall: a frame (or a pile of skins and straw early on) and a blanket
            for (int i = 0; i < beds; i++)
            {
                float x = -W / 2 + 1.1f + i * Mathf.Min(1.9f, (W - 2.2f) / Mathf.Max(1, beds - 1));
                if (x > W / 2 - 0.9f) break;
                var pos = new Vector3(x, y, -L / 2 + 1.15f);
                if (era <= 2) Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.45f, 0.36f, 0.24f), 0f), pos + new Vector3(0, 0.12f, 0), new Vector3(0.9f, 0.24f, 1.9f));
                else
                {
                    Part(f, PrimitiveType.Cube, wood, pos + new Vector3(0, 0.25f, 0), new Vector3(0.95f, 0.18f, 2f));
                    Part(f, PrimitiveType.Cube, wood, pos + new Vector3(0, 0.5f, -0.98f), new Vector3(0.95f, 0.6f, 0.06f));
                }
                Part(f, PrimitiveType.Cube, cloth, pos + new Vector3(0, era <= 2 ? 0.27f : 0.38f, 0.2f), new Vector3(0.88f, 0.08f, 1.4f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.9f, 0.88f, 0.82f), 0f), pos + new Vector3(0, era <= 2 ? 0.29f : 0.41f, -0.7f), new Vector3(0.55f, 0.1f, 0.3f));
                // asleep at night, head on the pillow (a child in every other bed upstairs)
                occ.Add(pos + new Vector3(0f, era <= 2 ? 0.27f : 0.4f, 0.1f), 180f, "LayToIdle", upper && i % 2 == 1, Occupants.When.Night, 0f);
            }
            if (upper) return;
            // fire: an open hearth ringed with stones, later a black iron stove, later still a kitchen counter
            var fire = new Vector3(W / 2 - 1.1f, y, -L / 2 + 1.3f);
            if (era <= 3)
            {
                for (int k = 0; k < 7; k++) { float a = k * Mathf.PI * 2f / 7f; Part(f, PrimitiveType.Sphere, DryStone, fire + new Vector3(Mathf.Cos(a) * 0.45f, 0.08f, Mathf.Sin(a) * 0.45f), new Vector3(0.25f, 0.16f, 0.25f)); }
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(1f, 0.45f, 0.1f), 0f), fire + new Vector3(0, 0.05f, 0), new Vector3(0.5f, 0.03f, 0.5f));
                Glow(f, fire + new Vector3(0, 0.5f, 0), 5f, 0.9f);
            }
            else if (era <= 6)
            {
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.08f, 0.08f, 0.08f), 0.5f), fire + new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.6f));
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.08f, 0.08f, 0.08f), 0.5f), fire + new Vector3(0, 1.6f, -0.15f), new Vector3(0.15f, 0.7f, 0.15f));
                Glow(f, fire + new Vector3(0, 0.5f, 0.4f), 4f, 0.5f);
            }
            else
            {
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.9f, 0.9f, 0.88f), 0.5f), fire + new Vector3(0, 0.45f, 0.3f), new Vector3(1.2f, 0.9f, 2.2f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.15f, 0.15f, 0.15f), 0.8f), fire + new Vector3(0, 0.91f, 0.3f), new Vector3(1.2f, 0.03f, 2.2f));
            }
            // the table in the middle of the room with a stool or chair at each side
            var tab = new Vector3(0, y, 0.3f);
            if (era >= 2)
            {
                Part(f, PrimitiveType.Cube, wood, tab + new Vector3(0, 0.75f, 0), new Vector3(1.6f, 0.06f, 0.9f));
                for (int k = 0; k < 4; k++) Part(f, PrimitiveType.Cube, wood, tab + new Vector3((k % 2 == 0 ? -1 : 1) * 0.7f, 0.37f, (k < 2 ? -1 : 1) * 0.35f), new Vector3(0.06f, 0.74f, 0.06f));
                for (int k = 0; k < 4; k++)
                {
                    var sp = tab + new Vector3(k < 2 ? (k == 0 ? -1.1f : 1.1f) : 0f, 0f, k >= 2 ? (k == 2 ? -0.8f : 0.8f) : 0f);
                    Part(f, PrimitiveType.Cylinder, wood, sp + new Vector3(0, 0.22f, 0), new Vector3(0.35f, 0.22f, 0.35f));
                }
                // a jug and bowls
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.7f, 0.42f, 0.28f), 0.2f), tab + new Vector3(0.3f, 0.88f, 0), new Vector3(0.14f, 0.1f, 0.14f));
                Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.85f, 0.8f, 0.7f), 0.3f), tab + new Vector3(-0.35f, 0.8f, 0.1f), new Vector3(0.2f, 0.06f, 0.2f));
                // the family at their meals: the grown-ups at the ends, the children at the sides
                occ.Add(tab + new Vector3(-1.1f, 0f, 0f), 90f, "Sitting_Talking_Loop", false, Occupants.When.Meal);
                occ.Add(tab + new Vector3(1.1f, 0f, 0f), -90f, "Sitting_Idle_Loop", false, Occupants.When.Meal);
                occ.Add(tab + new Vector3(0f, 0f, -0.8f), 0f, "Sitting_Idle_Loop", true, Occupants.When.Meal);
                occ.Add(tab + new Vector3(0f, 0f, 0.8f), 180f, "Sitting_Talking_Loop", true, Occupants.When.Meal);
                // after school: a child at the table over a book
                if (era >= 5)
                {
                    Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.85f, 0.83f, 0.78f), 0.1f), tab + new Vector3(0f, 0.79f, -0.22f), new Vector3(0.34f, 0.02f, 0.24f));
                    occ.Add(tab + new Vector3(0f, 0f, -0.8f), 0f, "Sitting_Idle_Loop", true, Occupants.When.Afternoon);
                }
                // the evening by the fire or the stove, on stools, talking
                if (era < 7)
                {
                    foreach (var (o, yaw) in new[] { (new Vector3(-1.4f, 0f, 1.2f), 130f), (new Vector3(-0.35f, 0f, 1.3f), 164f) })
                    {
                        Part(f, PrimitiveType.Cylinder, wood, fire + o + new Vector3(0, 0.22f, 0), new Vector3(0.35f, 0.22f, 0.35f));
                        occ.Add(fire + o, yaw, "Sitting_Talking_Loop", false, Occupants.When.Evening);
                    }
                }
            }
            else
            {
                // early homes: a skin on the floor and a few pots
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.5f, 0.38f, 0.25f), 0f), tab + new Vector3(0, 0.01f, 0), new Vector3(1.6f, 0.01f, 1.1f));
                for (int k = 0; k < 3; k++) Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.6f, 0.4f, 0.28f), 0.1f), new Vector3(-W / 2 + 0.6f, y + 0.2f, L / 2 - 1.5f - k * 0.55f), new Vector3(0.4f, 0.45f, 0.4f));
            }
            AgeDetails(f, era, W, L, y, fire, tab, wood);
            // modern age: a sofa facing a television on a low cabinet
            if (era >= 7)
            {
                var so = new Vector3(-W / 2 + 0.7f, y, L / 2 - 2.4f);
                Part(f, PrimitiveType.Cube, cloth, so + new Vector3(0, 0.25f, 0), new Vector3(0.9f, 0.45f, 2.2f));
                Part(f, PrimitiveType.Cube, cloth, so + new Vector3(-0.35f, 0.6f, 0), new Vector3(0.2f, 0.5f, 2.2f));
                var tv = new Vector3(W / 2 - 0.4f, y, L / 2 - 2.4f);
                Part(f, PrimitiveType.Cube, wood, tv + new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.5f, 1.8f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.02f, 0.02f, 0.03f), 0.9f), tv + new Vector3(0, 0.95f, 0), new Vector3(0.06f, 0.75f, 1.3f));
                var scr = Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.3f, 0.5f, 0.75f), 0.9f), tv + new Vector3(-0.035f, 0.95f, 0), new Vector3(0.01f, 0.65f, 1.2f));
                scr.name = "Screen";
                // the far future: a small home robot going round the rooms, tidying
                if (era >= 9)
                {
                    var bot = new GameObject("Home robot"); bot.transform.SetParent(f, false);
                    Part(bot.transform, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.93f, 0.94f, 0.96f), 0.7f), new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.3f, 0.42f));
                    Part(bot.transform, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.93f, 0.94f, 0.96f), 0.8f), new Vector3(0f, 0.78f, 0f), new Vector3(0.36f, 0.3f, 0.36f));
                    Part(bot.transform, PrimitiveType.Cube, CityView.Glow(new Color(0.35f, 0.85f, 1f) * 2f), new Vector3(0f, 0.8f, 0.165f), new Vector3(0.22f, 0.05f, 0.03f));
                    foreach (float sx in new[] { -1f, 1f }) Part(bot.transform, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.6f, 0.62f, 0.66f), 0.6f), new Vector3(sx * 0.25f, 0.45f, 0.05f), new Vector3(0.06f, 0.16f, 0.06f), new Vector3(30f, 0f, sx * 20f));
                    var rb = bot.AddComponent<RoomBot>();
                    rb.stops = new[] { tab + new Vector3(0.6f, 0f, -1.2f), so + new Vector3(0.9f, 0f, 0f), fire + new Vector3(-1.0f, 0f, 1.0f), new Vector3(-W / 2 + 1.4f, y, -L / 2 + 2.6f) };
                    bot.transform.localPosition = rb.stops[0];
                }
                // the evening on the sofa in front of it
                occ.Add(so + new Vector3(0.05f, 0f, -0.5f), 90f, "Sitting_Idle_Loop", false, Occupants.When.Evening);
                occ.Add(so + new Vector3(0.05f, 0f, 0.5f), 90f, "Sitting_Talking_Loop", false, Occupants.When.Evening);
            }
        }

        /// <summary>Round nine: the things of each age in a home (herbs and bone tools, a loom and jars, a shelf of books and a
        /// clock, a dresser of plates and a gas lamp, a radio, a fridge and a computer, a glowing wall later) and, in about
        /// half the homes, the family's cat by the fire or the dog by the door.</summary>
        static void AgeDetails(Transform f, int era, float W, float L, float y, Vector3 fire, Vector3 tab, Material wood)
        {
            var side = new Vector3(-W / 2 + 0.35f, y, 0.4f);      // along the left wall
            var front = new Vector3(W / 2 - 1.2f, y, L / 2 - 0.45f);      // by the door wall
            int seed = Mathf.Abs((int)(f.position.x * 7.3f + f.position.z * 3.1f));
            if (era <= 1)
            {
                for (int k = 0; k < 3; k++) Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.45f, 0.5f, 0.28f), 0f), side + new Vector3(0.1f, 1.6f, -0.5f + k * 0.5f), new Vector3(0.12f, 0.2f, 0.12f));      // herbs drying
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.85f, 0.82f, 0.72f), 0.1f), side + new Vector3(0.25f, 0.05f, 1.2f), new Vector3(0.3f, 0.06f, 0.1f), new Vector3(0, 30f, 0));      // bone tools
            }
            else if (era <= 3)
            {
                // the loom against the wall with its threads, and a row of storage jars
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.1f, 0.9f, -0.6f), new Vector3(0.08f, 1.8f, 0.08f));
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.1f, 0.9f, 0.6f), new Vector3(0.08f, 1.8f, 0.08f));
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.1f, 1.75f, 0f), new Vector3(0.08f, 0.08f, 1.3f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.75f, 0.35f, 0.25f), 0f), side + new Vector3(0.12f, 1.1f, 0f), new Vector3(0.02f, 1.2f, 1.1f));
                for (int k = 0; k < 3; k++) Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.72f, 0.45f, 0.3f), 0.15f), front + new Vector3(-k * 0.5f, 0.35f, 0f), new Vector3(0.38f, 0.7f, 0.38f));
                Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.7f, 0.5f, 0.3f), 0.2f), tab + new Vector3(0.55f, 0.81f, -0.2f), new Vector3(0.12f, 0.06f, 0.08f));      // the oil lamp
                Glow(f, tab + new Vector3(0.55f, 1.0f, -0.2f), 3.5f, 0.35f);
            }
            else if (era == 4)
            {
                // a shelf of books, a clock on the wall, a chest
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.12f, 1.4f, 0f), new Vector3(0.25f, 0.04f, 1.2f));
                for (int k = 0; k < 8; k++) Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.3f + (k % 3) * 0.2f, 0.2f + (k % 2) * 0.1f, 0.15f), 0.1f), side + new Vector3(0.12f, 1.55f, -0.5f + k * 0.14f), new Vector3(0.18f, 0.26f, 0.1f));
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.92f, 0.9f, 0.82f), 0.3f), side + new Vector3(0.05f, 2.0f, 0.9f), new Vector3(0.3f, 0.02f, 0.3f), new Vector3(0, 0, 90f));
                Part(f, PrimitiveType.Cube, wood, front + new Vector3(-0.4f, 0.3f, 0f), new Vector3(1f, 0.6f, 0.5f));
            }
            else if (era <= 6)
            {
                // a dresser of plates, a framed picture, the gas lamp; a radio once there is one
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.2f, 0.5f, 0f), new Vector3(0.45f, 1f, 1.3f));
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.05f, 1.45f, 0f), new Vector3(0.15f, 0.9f, 1.3f));
                for (int k = 0; k < 4; k++) Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.92f, 0.92f, 0.95f), 0.5f), side + new Vector3(0.14f, 1.45f, -0.45f + k * 0.3f), new Vector3(0.24f, 0.01f, 0.24f), new Vector3(0, 0, 80f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.6f, 0.45f, 0.25f), 0.3f), new Vector3(0f, y + 1.7f, L / 2 - 0.08f), new Vector3(0.6f, 0.45f, 0.03f));
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.45f, 0.55f, 0.45f), 0.1f), new Vector3(0f, y + 1.7f, L / 2 - 0.1f), new Vector3(0.5f, 0.35f, 0.02f));
                Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(1f, 0.85f, 0.55f), 0.6f), side + new Vector3(0.1f, 2.1f, 0.9f), new Vector3(0.14f, 0.18f, 0.14f));
                Glow(f, side + new Vector3(0.3f, 2.0f, 0.9f), 4.5f, 0.45f);
                if (era == 6) Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.45f, 0.3f, 0.18f), 0.4f), side + new Vector3(0.2f, 1.12f, 0.4f), new Vector3(0.3f, 0.25f, 0.4f));      // the wireless
            }
            else if (era <= 8)
            {
                // the fridge by the kitchen, a bookcase, a lamp; a desk with a computer later
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.93f, 0.93f, 0.92f), 0.6f), fire + new Vector3(0.2f, 0.9f, 1.9f), new Vector3(0.7f, 1.8f, 0.7f));
                Part(f, PrimitiveType.Cube, wood, side + new Vector3(0.15f, 0.9f, -0.2f), new Vector3(0.3f, 1.8f, 0.9f));
                for (int sh = 0; sh < 4; sh++) for (int k = 0; k < 5; k++) Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.2f + ((k + sh) % 4) * 0.18f, 0.25f + (k % 2) * 0.2f, 0.4f - (sh % 2) * 0.15f), 0.1f), side + new Vector3(0.15f, 0.35f + sh * 0.42f, -0.55f + k * 0.17f), new Vector3(0.22f, 0.3f, 0.12f));
                if (era == 8)
                {
                    Part(f, PrimitiveType.Cube, wood, front + new Vector3(-0.3f, 0.72f, -0.2f), new Vector3(1.1f, 0.05f, 0.55f));
                    Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.05f, 0.05f, 0.06f), 0.8f), front + new Vector3(-0.3f, 1.0f, 0f), new Vector3(0.55f, 0.35f, 0.03f));
                    Part(f, PrimitiveType.Cube, CityView.Glow(new Color(0.45f, 0.65f, 0.9f) * 1.4f), front + new Vector3(-0.3f, 1.0f, -0.02f), new Vector3(0.5f, 0.3f, 0.01f));
                }
            }
            else
            {
                // the far future: a glowing wall screen and indoor plants under a grow light
                Part(f, PrimitiveType.Cube, CityView.Glow(new Color(0.4f, 0.8f, 1f) * 1.2f), side + new Vector3(0.02f, 1.4f, 0f), new Vector3(0.02f, 1.1f, 1.8f));
                for (int k = 0; k < 3; k++) { Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.9f, 0.9f, 0.92f), 0.5f), front + new Vector3(-k * 0.55f, 0.2f, 0f), new Vector3(0.35f, 0.2f, 0.35f)); Part(f, PrimitiveType.Sphere, ArtLibrary.ColorMat(new Color(0.3f, 0.6f, 0.3f), 0.1f), front + new Vector3(-k * 0.55f, 0.6f, 0f), new Vector3(0.45f, 0.5f, 0.45f)); }
            }
            // the family's animal: a cat curled by the fire, or a dog lying by the door (about half the homes)
            if (era >= 2 && seed % 2 == 0)
            {
                bool cat = seed % 4 == 0;
                var coat = ArtLibrary.ColorMat(seed % 3 == 0 ? new Color(0.12f, 0.11f, 0.1f) : seed % 3 == 1 ? new Color(0.75f, 0.5f, 0.25f) : new Color(0.55f, 0.52f, 0.5f), 0f);
                var at = cat ? fire + new Vector3(-0.8f, 0f, 0.7f) : front + new Vector3(-1.6f, 0f, -0.3f);
                var pet = new GameObject(cat ? "Cat" : "Dog").transform; pet.SetParent(f, false); pet.localPosition = at;
                float s = cat ? 1f : 1.7f;
                Part(pet, PrimitiveType.Sphere, coat, new Vector3(0, 0.09f, 0) * s, new Vector3(0.3f, 0.16f, 0.42f) * s);
                Part(pet, PrimitiveType.Sphere, coat, new Vector3(0.05f, 0.12f, 0.22f) * s, new Vector3(0.15f, 0.13f, 0.14f) * s);
                if (cat) { Part(pet, PrimitiveType.Cube, coat, new Vector3(0.02f, 0.2f, 0.25f), new Vector3(0.03f, 0.05f, 0.02f), new Vector3(0, 0, 20f)); Part(pet, PrimitiveType.Cube, coat, new Vector3(0.09f, 0.2f, 0.25f), new Vector3(0.03f, 0.05f, 0.02f), new Vector3(0, 0, -20f)); }
                Part(pet, PrimitiveType.Cylinder, coat, new Vector3(-0.12f, 0.06f, -0.18f) * s, new Vector3(0.05f, 0.16f, 0.05f) * s, new Vector3(90f, -40f, 0));      // the tail curled round
            }
        }

        /// <summary>The machines inside a works: line shafts turning overhead with belts down to lathes and looms,
        /// benches with vices, crates of finished goods; a later works has assembly tables and robot arms.</summary>
        static void WorkFloor(Transform t, float W, float L, int era)
        {
            var g = new GameObject("Rooms"); g.transform.SetParent(t, false); g.SetActive(false);
            var f = g.transform;
            Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.32f, 0.31f, 0.3f), 0.2f), new Vector3(0, -0.7f, 0), new Vector3(W, 1.6f, L));
            var steel = ArtLibrary.ColorMat(new Color(0.28f, 0.3f, 0.3f), 0.6f);
            var green = ArtLibrary.ColorMat(new Color(0.18f, 0.3f, 0.22f), 0.4f);
            int rows = Mathf.Max(2, Mathf.FloorToInt(L / 3f) - 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * W * 0.27f;
                if (era < 7)
                {
                    var shaft = new GameObject("Shaft"); shaft.transform.SetParent(f, false); shaft.transform.localPosition = new Vector3(x, 5.2f, 0);
                    Part(shaft.transform, PrimitiveType.Cylinder, steel, Vector3.zero, new Vector3(0.12f, L * 0.45f, 0.12f), new Vector3(90, 0, 0));
                    var sp = shaft.AddComponent<Spinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 220f;     // turning about its own length (it lies along z)
                }
                for (int i = 0; i < rows; i++)
                {
                    float z = -L / 2 + 2f + i * (L - 4f) / Mathf.Max(1, rows - 1);
                    var at = new Vector3(x, 0, z);
                    if (era < 7)
                    {
                        Part(f, PrimitiveType.Cube, green, at + new Vector3(0, 0.55f, 0), new Vector3(0.7f, 1.1f, 1.8f));
                        Part(f, PrimitiveType.Cube, steel, at + new Vector3(0, 1.15f, 0.2f), new Vector3(0.3f, 0.2f, 1.2f));
                        // the belt from the shaft overhead down to the machine's pulley
                        Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.15f, 0.1f, 0.07f), 0.2f), at + new Vector3(0, 3.2f, -0.6f), new Vector3(0.12f, 4f, 0.03f));
                        var pul = new GameObject("Pulley"); pul.transform.SetParent(f, false); pul.transform.localPosition = at + new Vector3(0, 1.25f, -0.6f);
                        Part(pul.transform, PrimitiveType.Cylinder, steel, Vector3.zero, new Vector3(0.4f, 0.06f, 0.4f), new Vector3(0, 0, 90));
                        var ps = pul.AddComponent<Spinner>(); ps.axis = Vector3.right; ps.degreesPerSecond = 300f;
                    }
                    else
                    {
                        Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.85f, 0.86f, 0.88f), 0.5f), at + new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 2f));
                        var arm = new GameObject("RobotArm"); arm.transform.SetParent(f, false); arm.transform.localPosition = at + new Vector3(side * -0.9f, 0.9f, 0);
                        Part(arm.transform, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.95f, 0.55f, 0.1f), 0.5f), new Vector3(0, 0.6f, 0), new Vector3(0.18f, 0.6f, 0.18f));
                        Part(arm.transform, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.95f, 0.55f, 0.1f), 0.5f), new Vector3(0.45f, 1.2f, 0), new Vector3(0.9f, 0.14f, 0.14f));
                        var rs = arm.AddComponent<Spinner>(); rs.axis = Vector3.up; rs.degreesPerSecond = 45f + i * 7f;
                    }
                }
            }
            // a gangway down the middle with crates of goods and a foreman's desk
            for (int i = 0; i < 4; i++) Part(f, PrimitiveType.Cube, Planks, new Vector3(((i * 37) % 5 - 2) * 0.3f, 0.4f, L / 2 - 1.2f - (i % 2) * 0.9f), new Vector3(0.8f, 0.8f, 0.8f), new Vector3(0, i * 23f, 0));
            Part(f, PrimitiveType.Cube, Timber, new Vector3(0, 0.45f, -L / 2 + 1.2f), new Vector3(1.6f, 0.9f, 0.7f));
        }

        /// <summary>A worker beside each other machine of <see cref="WorkFloor"/>, facing it.</summary>
        static void WorkersAt(Occupants occ, float W, float L)
        {
            int rows = Mathf.Max(2, Mathf.FloorToInt(L / 3f) - 1);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < rows; i++)
                {
                    if ((i + (side > 0 ? 1 : 0)) % 2 != 0) continue;
                    float z = -L / 2 + 2f + i * (L - 4f) / Mathf.Max(1, rows - 1);
                    float x = side * W * 0.27f - side * 0.9f;
                    occ.Add(new Vector3(x, 0f, z), side > 0 ? 90f : -90f, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", false, Occupants.When.WorkDay);
                }
        }

        public enum CivicKind { School, Clinic, Works, Market, Temple }

        /// <summary>The town's temple: a tall stone hall with a steep roof and a bell tower at the door; inside, rows of
        /// benches facing a raised altar with candles, filled on the morning of the day of rest.</summary>
        static GameObject Temple(Transform parent, int era, Vector3 pos, float plinth)
        {
            var go = new GameObject("Temple"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var t = go.transform;
            const float W = 11f, L = 20f, H = 7.5f;
            var wall = era <= 7 ? DryStone : Mat("clay_plaster", 3f, new Color(0.95f, 0.94f, 0.9f));
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, -plinth / 2f, 0), new Vector3(W, plinth, L));
            Part(t, PrimitiveType.Cube, wall, new Vector3(W / 2 - 0.3f, H / 2, 0), new Vector3(0.6f, H, L));
            Part(t, PrimitiveType.Cube, wall, new Vector3(-W / 2 + 0.3f, H / 2, 0), new Vector3(0.6f, H, L));
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, H / 2, -L / 2 + 0.3f), new Vector3(W, H, 0.6f));
            Part(t, PrimitiveType.Cube, wall, new Vector3(-3.4f, H / 2, L / 2 - 0.3f), new Vector3(4.2f, H, 0.6f));
            Part(t, PrimitiveType.Cube, wall, new Vector3(3.4f, H / 2, L / 2 - 0.3f), new Vector3(4.2f, H, 0.6f));
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, H - 1.4f, L / 2 - 0.3f), new Vector3(2.6f, 2.8f, 0.6f));
            Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 2.2f, L / 2 - 0.05f), new Vector3(2.4f, 4.4f, 0.1f));
            // tall narrow windows of coloured glass
            var glassCol = ArtLibrary.ColorMat(new Color(0.25f, 0.3f, 0.5f), 0.6f);
            for (int i = 0; i < 4; i++)
                for (int side = -1; side <= 1; side += 2)
                    Part(t, PrimitiveType.Cube, glassCol, new Vector3(side * (W / 2 + 0.01f), 4.2f, -L / 2 + 3.5f + i * 4.3f), new Vector3(0.05f, 3.6f, 1.1f));
            RoofPart(MeshPart(t, Roof(), Mat("clay_roof_tiles", 2.5f, new Color(0.62f, 0.64f, 0.7f)), new Vector3(0, H, 0), new Vector3(W + 0.8f, 5.5f, L + 0.6f)));
            // the bell tower over the door, with its pointed cap
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, H + 4f, L / 2 - 1.6f), new Vector3(3.2f, 8f, 3.2f));
            Part(t, PrimitiveType.Cube, Dark, new Vector3(0, H + 6.5f, L / 2 - 0.0f), new Vector3(1.2f, 1.8f, 0.05f));
            MeshPart(t, Cone(), Mat("clay_roof_tiles", 2.5f, new Color(0.62f, 0.64f, 0.7f)), new Vector3(0, H + 8f, L / 2 - 1.6f), new Vector3(1.9f, 4.5f, 1.9f));
            var bell = new GameObject("Bell"); bell.transform.SetParent(t, false); bell.transform.localPosition = new Vector3(0, H + 6.5f, L / 2 - 1.6f);
            bell.AddComponent<Bells>();
            var g = new GameObject("Rooms"); g.transform.SetParent(t, false); g.SetActive(false);
            var f = g.transform;
            Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.5f, 0.48f, 0.45f), 0.15f), new Vector3(0, -0.74f, 0), new Vector3(W - 1f, 1.6f, L - 1f));
            Part(f, PrimitiveType.Cube, DryStone, new Vector3(0, 0.25f, -L / 2 + 2.2f), new Vector3(W - 2f, 0.5f, 3f));            // the raised end
            Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.85f, 0.83f, 0.78f), 0.1f), new Vector3(0, 1.0f, -L / 2 + 1.6f), new Vector3(2.4f, 1f, 1f));   // the altar
            for (int k = -1; k <= 1; k += 2) Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.95f, 0.92f, 0.8f), 0.1f), new Vector3(k * 0.9f, 1.75f, -L / 2 + 1.6f), new Vector3(0.08f, 0.25f, 0.08f));
            var occ = go.AddComponent<Occupants>(); occ.era = era;
            occ.Add(new Vector3(0f, 0.5f, -L / 2 + 2.8f), 0f, "Idle_Talking_Loop", false, Occupants.When.Service);
            var wood = Planks;
            for (int r = 0; r < 7; r++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var bp = new Vector3(side * 2.4f, 0, -L / 2 + 5.5f + r * 1.7f);
                    Part(f, PrimitiveType.Cube, wood, bp + new Vector3(0, 0.45f, 0), new Vector3(3.4f, 0.08f, 0.45f));
                    Part(f, PrimitiveType.Cube, wood, bp + new Vector3(0, 0.75f, 0.24f), new Vector3(3.4f, 0.6f, 0.06f));
                    for (int s = 0; s < 3; s++)
                        if ((r * 3 + s + side) % 4 != 0)
                            occ.Add(bp + new Vector3(-1.1f + s * 1.1f, 0.1f, 0.05f), 180f, "Sitting_Idle_Loop", r % 3 == 2 && s == 1, Occupants.When.Service);
                }
            Cutaway(t, 10f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>The market square: stalls under striped awnings round an open square, crates of produce, and on
        /// market-day mornings the stallholders and their customers.</summary>
        static GameObject Market(Transform parent, int era, Vector3 pos, float plinth)
        {
            var go = new GameObject("Market"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var t = go.transform;
            Part(t, PrimitiveType.Cube, Mat("stacked_stone_wall", 1.2f, new Color(1.1f, 1.08f, 1.02f), 0.05f, "Building", 0.9f), new Vector3(0, -plinth / 2f + 0.05f, 0), new Vector3(20f, plinth, 20f));
            var stripes = new[] { new Color(0.7f, 0.12f, 0.1f), new Color(0.1f, 0.3f, 0.55f), new Color(0.15f, 0.45f, 0.2f), new Color(0.85f, 0.7f, 0.2f) };
            var produce = new[] { new Color(0.75f, 0.2f, 0.1f), new Color(0.9f, 0.6f, 0.1f), new Color(0.3f, 0.55f, 0.15f), new Color(0.65f, 0.5f, 0.3f) };
            var occ = go.AddComponent<Occupants>(); occ.era = era;
            for (int i = 0; i < 10; i++)
            {
                // five stalls along each of two sides, facing the middle
                int side = i < 5 ? -1 : 1; float x = -7.2f + (i % 5) * 3.6f;
                var s = new GameObject("Stall"); s.transform.SetParent(t, false);
                s.transform.localPosition = new Vector3(x, 0, side * 6.5f); s.transform.localRotation = Quaternion.Euler(0, side > 0 ? 180f : 0f, 0);
                var st = s.transform;
                Part(st, PrimitiveType.Cube, Planks, new Vector3(0, 0.85f, 0), new Vector3(2.8f, 0.08f, 1.1f));
                Part(st, PrimitiveType.Cube, Planks, new Vector3(0, 0.42f, -0.5f), new Vector3(2.8f, 0.84f, 0.06f));
                for (int k = 0; k < 4; k++) Part(st, PrimitiveType.Cube, Timber, new Vector3((k % 2 == 0 ? -1.35f : 1.35f), 1.15f, (k < 2 ? -0.5f : 0.5f)), new Vector3(0.07f, 2.3f, 0.07f));
                Part(st, PrimitiveType.Cube, ArtLibrary.ColorMat(stripes[i % 4], 0.05f), new Vector3(0, 2.35f, 0.15f), new Vector3(3f, 0.05f, 1.6f), new Vector3(-12f, 0, 0));
                for (int k = 0; k < 4; k++) Part(st, PrimitiveType.Cube, ArtLibrary.ColorMat(produce[(i + k) % 4], 0.1f), new Vector3(-1f + k * 0.65f, 1f, 0.1f), new Vector3(0.5f, 0.22f, 0.45f));
                occ.Add(new Vector3(x, 0f, side * 7.6f), side > 0 ? 180f : 0f, "Idle_Talking_Loop", false, Occupants.When.Market);
                if (i % 2 == 0) occ.Add(new Vector3(x + 0.4f, 0f, side * 4.6f), side > 0 ? 0f : 180f, "Idle_Loop", false, Occupants.When.Market);
            }
            // a few more strolling in the middle
            for (int k = 0; k < 4; k++) occ.Add(new Vector3(-4f + k * 2.7f, 0f, (k % 2 == 0 ? -1f : 1.2f)), k * 80f, "Idle_Talking_Loop", false, Occupants.When.Market);
            occ.SetOpen(true);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>A town's school, clinic or works on its own city block: one wide storey with tall windows, and inside
        /// the rooms where the children learn, the sick are nursed and the smiths and fitters work.</summary>
        public static GameObject Civic(Transform parent, CivicKind kind, int era, Vector3 pos, float plinth = 3f)
        {
            if (kind == CivicKind.Market) return Market(parent, era, pos, plinth);
            if (kind == CivicKind.Temple) return Temple(parent, era, pos, plinth);
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var t = go.transform;
            const float W = 15f, L = 19f;
            float H = kind == CivicKind.Works ? 7f : 4.6f;
            bool old = era <= 6;
            var wall = old ? Brick : Mat("clay_plaster", 3f, kind == CivicKind.Clinic ? new Color(0.97f, 0.97f, 0.97f) : new Color(0.93f, 0.9f, 0.84f));
            var glass = ArtLibrary.ColorMat(new Color(0.12f, 0.16f, 0.2f), 0.9f);
            Part(t, PrimitiveType.Cube, wall, new Vector3(W / 2 - 0.15f, H / 2, 0), new Vector3(0.3f, H, L));
            Part(t, PrimitiveType.Cube, wall, new Vector3(-W / 2 + 0.15f, H / 2, 0), new Vector3(0.3f, H, L));
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, H / 2, L / 2 - 0.15f), new Vector3(W, H, 0.3f));
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, H / 2, -L / 2 + 0.15f), new Vector3(W, H, 0.3f));
            // a deep plinth under it so it never floats on the slope
            Part(t, PrimitiveType.Cube, wall, new Vector3(0, -plinth / 2f, 0), new Vector3(W, plinth, L));
            for (int i = 0; i < 4; i++)
                for (int side = -1; side <= 1; side += 2)
                    Part(t, PrimitiveType.Cube, glass, new Vector3(side * (W / 2 + 0.02f), H * 0.55f, -L / 2 + 3f + i * 4.3f), new Vector3(0.05f, H * 0.5f, 2.2f));
            Part(t, PrimitiveType.Cube, old ? Planks : glass, new Vector3(0, 1.2f, L / 2 + 0.02f), new Vector3(2.4f, 2.4f, 0.06f));
            if (old) RoofPart(MeshPart(t, Roof(), Mat("clay_roof_tiles", 2.5f, new Color(0.62f, 0.64f, 0.7f)), new Vector3(0, H, 0), new Vector3(W + 0.8f, 3.2f, L + 0.6f)));
            else RoofPart(Part(t, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.3f, 0.3f, 0.32f), 0.1f), new Vector3(0, H + 0.1f, 0), new Vector3(W + 0.4f, 0.25f, L + 0.4f)));
            var occ = go.AddComponent<Occupants>(); occ.era = era;
            if (kind == CivicKind.Works) { WorkFloor(t, W - 1f, L - 1f, era); WorkersAt(occ, W - 1f, L - 1f); }
            else
            {
                var g = new GameObject("Rooms"); g.transform.SetParent(t, false); g.SetActive(false);
                var f = g.transform;
                var floor = ArtLibrary.ColorMat(kind == CivicKind.Clinic ? new Color(0.4f, 0.45f, 0.43f) : new Color(0.55f, 0.42f, 0.3f), 0.2f);
                Part(f, PrimitiveType.Cube, floor, new Vector3(0, -0.74f, 0), new Vector3(W - 0.4f, 1.6f, L - 0.4f));
                var wood = era >= 7 ? ArtLibrary.ColorMat(new Color(0.62f, 0.5f, 0.36f), 0.3f) : Planks;
                if (kind == CivicKind.School)
                {
                    // two classrooms: rows of desks facing a blackboard, a teacher's desk, a partition between
                    Part(f, PrimitiveType.Cube, wall, new Vector3(0, H / 2, 0), new Vector3(W - 0.4f, H, 0.15f));
                    for (int room = -1; room <= 1; room += 2)
                    {
                        var board = room < 0 ? new Vector3(0, 1.6f, -L / 2 + 0.33f) : new Vector3(0, 1.6f, 0.12f);
                        Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(era >= 8 ? new Color(0.05f, 0.06f, 0.08f) : new Color(0.1f, 0.2f, 0.15f), 0.3f), board, new Vector3(3.6f, 1.2f, 0.05f));
                        const float face = -1f;                   // each room's board is on its south wall, the desks face it
                        float boardZ = room < 0 ? -L / 2 + 0.3f : 0.1f;
                        Part(f, PrimitiveType.Cube, wood, new Vector3(-2.5f, 0.4f, boardZ - face * 1.3f), new Vector3(1.4f, 0.8f, 0.7f));
                        occ.Add(new Vector3(-1.2f, 0f, boardZ - face * 1.2f), 0f, "Idle_Talking_Loop", false, Occupants.When.School);
                        for (int r = 0; r < 3; r++)
                            for (int c = 0; c < 4; c++)
                            {
                                var d = new Vector3(-4.5f + c * 3f, 0, boardZ - face * (3f + r * 1.6f));
                                if ((r * 4 + c + (room > 0 ? 1 : 0)) % 3 != 2)
                                    occ.Add(d + new Vector3(0, 0.12f, -face * 0.5f), 180f, (r + c) % 3 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", true, Occupants.When.School);
                                Part(f, PrimitiveType.Cube, wood, d + new Vector3(0, 0.7f, 0), new Vector3(1.2f, 0.05f, 0.5f));
                                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.3f, 0.3f, 0.32f), 0.4f), d + new Vector3(0, 0.35f, 0), new Vector3(1.1f, 0.7f, 0.06f));
                                Part(f, PrimitiveType.Cube, wood, d + new Vector3(0, 0.42f, -face * 0.55f), new Vector3(0.9f, 0.05f, 0.4f));
                            }
                    }
                }
                else
                {
                    // a ward of beds along both walls with curtains between, a nurses' table and cupboards
                    var sheet = ArtLibrary.ColorMat(new Color(0.8f, 0.81f, 0.82f), 0.05f);
                    var frame = ArtLibrary.ColorMat(new Color(0.75f, 0.77f, 0.8f), 0.6f);
                    var curtain = ArtLibrary.ColorMat(new Color(0.6f, 0.75f, 0.78f), 0f);
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 5; i++)
                        {
                            var b = new Vector3(side * (W / 2 - 1.5f), 0, -L / 2 + 2.2f + i * 3.4f);
                            Part(f, PrimitiveType.Cube, frame, b + new Vector3(0, 0.45f, 0), new Vector3(2f, 0.1f, 0.95f));
                            Part(f, PrimitiveType.Cube, sheet, b + new Vector3(-side * 0.1f, 0.58f, 0), new Vector3(1.8f, 0.16f, 0.9f));
                            Part(f, PrimitiveType.Cube, sheet, b + new Vector3(side * 0.75f, 0.7f, 0), new Vector3(0.35f, 0.1f, 0.6f));
                            Part(f, PrimitiveType.Cube, curtain, b + new Vector3(0, 1f, 1.7f), new Vector3(2.2f, 2f, 0.03f));
                            if ((i + (side > 0 ? 1 : 0)) % 2 == 0) occ.Add(b + new Vector3(0, 0.62f, 0), side > 0 ? 90f : -90f, "LayToIdle", false, Occupants.When.Always, 0f);
                        }
                    Part(f, PrimitiveType.Cube, wood, new Vector3(0, 0.45f, 0), new Vector3(1.4f, 0.9f, 3f));
                    occ.Add(new Vector3(0.9f, 0f, 0.6f), -90f, "Idle_Talking_Loop", false, Occupants.When.Always);
                    occ.Add(new Vector3(-1.5f, 0f, -3.4f), 90f, "Idle_Loop", false, Occupants.When.WorkDay);
                    Part(f, PrimitiveType.Cube, sheet, new Vector3(0, 1f, -L / 2 + 0.6f), new Vector3(4f, 2f, 0.6f));
                }
            }
            Cutaway(t, 11f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>A raised store: the floor on posts keeps mice and damp from the grain.</summary>
        static void Granary(Transform t)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                Part(t, PrimitiveType.Cylinder, Timber, new Vector3(Mathf.Cos(a) * 1.2f, 0.5f, Mathf.Sin(a) * 1.2f), new Vector3(0.22f, 0.5f, 0.22f));
                Part(t, PrimitiveType.Sphere, DryStone, new Vector3(Mathf.Cos(a) * 1.2f, 1.05f, Mathf.Sin(a) * 1.2f), new Vector3(0.5f, 0.18f, 0.5f));
            }
            Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 1.15f, 0), new Vector3(3f, 0.15f, 3f));
            Part(t, PrimitiveType.Cylinder, Daub, new Vector3(0, 2.1f, 0), new Vector3(2.5f, 0.9f, 2.5f));
            MeshPart(t, Cone(), Thatch, new Vector3(0, 2.9f, 0), new Vector3(1.75f, 1.9f, 1.75f));
            Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 2.1f, 1.24f), new Vector3(0.7f, 0.9f, 0.08f));
        }

        /// <summary>A smithy: stone hearth with a glowing fire, a chimney, an anvil under a timber lean-to.</summary>
        static void Forge(Transform t)
        {
            Part(t, PrimitiveType.Cube, DryStone, new Vector3(0, 0.5f, -1f), new Vector3(2.4f, 1f, 1.8f));
            var ember = Part(t, PrimitiveType.Cube, DryStone, new Vector3(0, 1.02f, -1f), new Vector3(1.2f, 0.06f, 0.9f));
            var em = new Material(Mat("rough_wood", 1f, new Color(0.2f, 0.05f, 0.02f))); em.SetColor("_Emission", new Color(2.5f, 0.7f, 0.12f));
            ember.GetComponent<MeshRenderer>().sharedMaterial = em;
            Part(t, PrimitiveType.Cylinder, DryStone, new Vector3(0, 2.8f, -1.6f), new Vector3(0.9f, 1.8f, 0.9f));
            Part(t, PrimitiveType.Cube, Iron, new Vector3(1.4f, 0.55f, 0.6f), new Vector3(0.35f, 0.25f, 0.7f));
            Part(t, PrimitiveType.Cylinder, Timber, new Vector3(1.4f, 0.22f, 0.6f), new Vector3(0.45f, 0.22f, 0.45f));
            for (int i = 0; i < 4; i++)
                Part(t, PrimitiveType.Cylinder, Timber, new Vector3(i < 2 ? -2f : 2.2f, 1.2f, i % 2 == 0 ? -2.2f : 2f), new Vector3(0.18f, 1.2f, 0.18f));
            RoofPart(MeshPart(t, Roof(), Thatch, new Vector3(0, 2.3f, 0), new Vector3(5f, 1.4f, 5f)));
            {
                // under the roof: bellows by the hearth, a quenching tub, tongs and hammers on a rack
                var g = new GameObject("Rooms"); g.transform.SetParent(t, false); g.SetActive(false);
                var f = g.transform;
                Part(f, PrimitiveType.Cube, ArtLibrary.ColorMat(new Color(0.35f, 0.25f, 0.16f), 0.2f), new Vector3(-1.5f, 0.6f, -1.1f), new Vector3(0.7f, 0.35f, 1.1f), new Vector3(0, 0, 12));
                Part(f, PrimitiveType.Cylinder, Timber, new Vector3(-1.4f, 0.35f, 1.3f), new Vector3(0.8f, 0.35f, 0.8f));
                Part(f, PrimitiveType.Cylinder, ArtLibrary.ColorMat(new Color(0.12f, 0.16f, 0.18f), 0.9f), new Vector3(-1.4f, 0.66f, 1.3f), new Vector3(0.7f, 0.02f, 0.7f));
                Part(f, PrimitiveType.Cube, Timber, new Vector3(1.9f, 1.2f, -1.9f), new Vector3(1.4f, 0.08f, 0.08f));
                for (int k = 0; k < 4; k++) Part(f, PrimitiveType.Cube, Iron, new Vector3(1.4f + k * 0.32f, 0.85f, -1.88f), new Vector3(0.05f, 0.7f, 0.05f));
            }
            Cutaway(t, 3.5f);
            Glow(t, new Vector3(0, 1.6f, -0.4f), 9f, 2.5f);
            Smoke(t, new Vector3(0, 4.7f, -1.6f), 0.5f, new Color(0.3f, 0.3f, 0.3f, 0.4f), 4f);
            t.gameObject.AddComponent<SmithWork>();      // the smith at the anvil by day
        }

        /// <summary>A windmill: round stone tower, thatched cap and four turning sails.</summary>
        /// <summary>A stone tower mill: the cap and sails turn in the wind; inside, the shaft drives the millstones,
        /// with sacks of grain and flour about (the cap lifts off to look in).</summary>
        static void Mill(Transform t)
        {
            // the tower as a ring of stone, so it can be seen into
            const int SEG = 14; const float R = 2.1f, H = 7f;
            for (int k = 0; k < SEG; k++)
            {
                float a = k * Mathf.PI * 2f / SEG;
                if (k == 3) continue;                                     // the doorway
                Part(t, PrimitiveType.Cube, DryStone, new Vector3(Mathf.Cos(a) * R, H / 2, Mathf.Sin(a) * R), new Vector3(0.55f, H, 2f * Mathf.PI * R / SEG + 0.08f), new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            {
                float a = 3 * Mathf.PI * 2f / SEG;
                Part(t, PrimitiveType.Cube, DryStone, new Vector3(Mathf.Cos(a) * R, H - 1.2f, Mathf.Sin(a) * R), new Vector3(0.55f, 2.4f, 2f * Mathf.PI * R / SEG + 0.08f), new Vector3(0, -a * Mathf.Rad2Deg, 0));
                Part(t, PrimitiveType.Cube, Planks, new Vector3(Mathf.Cos(a) * (R + 0.2f), 1.1f, Mathf.Sin(a) * (R + 0.2f)), new Vector3(0.1f, 2.2f, 0.9f), new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            RoofPart(MeshPart(t, Cone(), Thatch, new Vector3(0, H, 0), new Vector3(2.4f, 2.2f, 2.4f)));
            var hub = new GameObject("Sails");
            hub.transform.SetParent(t, false);
            hub.transform.localPosition = new Vector3(0, 7.2f, 2.3f);
            Part(hub.transform, PrimitiveType.Cylinder, Timber, Vector3.zero, new Vector3(0.35f, 0.4f, 0.35f), new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                var arm = new GameObject("Arm");
                arm.transform.SetParent(hub.transform, false);
                arm.transform.localRotation = Quaternion.Euler(0, 0, i * 90f);
                Part(arm.transform, PrimitiveType.Cube, Timber, new Vector3(0, 3.2f, 0.25f), new Vector3(0.15f, 6.4f, 0.15f));
                Part(arm.transform, PrimitiveType.Cube, Mat("clay_plaster", 1f, new Color(1f, 0.95f, 0.85f)), new Vector3(0.6f, 3.8f, 0.3f), new Vector3(1.1f, 4.8f, 0.03f));
            }
            var sp = hub.AddComponent<Spinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 35f;
            // inside: the upright shaft turning the runner stone on the bed stone, a hopper above, sacks round the wall
            var g = new GameObject("Rooms"); g.transform.SetParent(t, false); g.SetActive(false);
            var f = g.transform;
            Part(f, PrimitiveType.Cylinder, Planks, new Vector3(0, -0.7f, 0), new Vector3(R * 2f, 0.75f, R * 2f));
            Part(f, PrimitiveType.Cylinder, Mat("stacked_stone_wall", 1f, new Color(1.1f, 1.08f, 1.02f), 0.05f, "Building", 1f), new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.2f, 1.6f));
            var runner = new GameObject("Runner"); runner.transform.SetParent(f, false); runner.transform.localPosition = new Vector3(0, 0.75f, 0);
            Part(runner.transform, PrimitiveType.Cylinder, Mat("stacked_stone_wall", 1f, new Color(1.05f, 1.03f, 0.98f), 0.05f, "Building", 1f), Vector3.zero, new Vector3(1.55f, 0.15f, 1.55f));
            Part(runner.transform, PrimitiveType.Cylinder, Timber, new Vector3(0, 3f, 0), new Vector3(0.18f, 3f, 0.18f));
            var rs = runner.AddComponent<Spinner>(); rs.axis = Vector3.up; rs.degreesPerSecond = 40f;
            MeshPart(f, Cone(), Planks, new Vector3(0, 1.9f, 0), new Vector3(0.6f, -0.8f, 0.6f));
            var sack = ArtLibrary.ColorMat(new Color(0.78f, 0.7f, 0.55f), 0.05f);
            for (int k = 0; k < 6; k++)
            {
                float a = 0.4f + k * 0.55f;
                Part(f, PrimitiveType.Capsule, sack, new Vector3(Mathf.Cos(a) * 1.45f, 0.35f, Mathf.Sin(a) * 1.45f), new Vector3(0.45f, 0.35f, 0.45f));
            }
            Cutaway(t, 3f);
        }
        static void Factory(Transform t)
        {
            const float L = 18f, W = 10f, H = 7f;
            Part(t, PrimitiveType.Cube, Brick, new Vector3(W / 2 - 0.2f, H / 2, 0), new Vector3(0.4f, H, L));
            Part(t, PrimitiveType.Cube, Brick, new Vector3(-W / 2 + 0.2f, H / 2, 0), new Vector3(0.4f, H, L));
            Part(t, PrimitiveType.Cube, Brick, new Vector3(0, H / 2, L / 2 - 0.2f), new Vector3(W, H, 0.4f));
            Part(t, PrimitiveType.Cube, Brick, new Vector3(0, H / 2, -L / 2 + 0.2f), new Vector3(W, H, 0.4f));
            RoofPart(MeshPart(t, Roof(), Iron, new Vector3(0, H, 0), new Vector3(W + 0.8f, 2.6f, L + 0.6f)));
            RoofPart(Part(t, PrimitiveType.Cube, Planks, new Vector3(0, H - 0.1f, 0), new Vector3(W, 0.2f, L)));
            WorkFloor(t, W - 1f, L - 1f, 0);
            Cutaway(t, 11f);
            var winMat = Mat("rough_wood", 1f, new Color(0.08f, 0.06f, 0.04f), 0.7f);
            var lit = new Material(winMat); lit.SetColor("_Emission", new Color(1.1f, 0.65f, 0.25f));
            for (int i = 0; i < 5; i++)
                for (int side = -1; side <= 1; side += 2)
                    Part(t, PrimitiveType.Cube, lit, new Vector3(side * (W / 2 + 0.02f), 3.6f, -L / 2 + 2.5f + i * 3.2f), new Vector3(0.05f, 2.4f, 1.3f));
            Part(t, PrimitiveType.Cube, Planks, new Vector3(0, 1.8f, L / 2 + 0.03f), new Vector3(3f, 3.6f, 0.1f));
            Part(t, PrimitiveType.Cylinder, Brick, new Vector3(W / 2 - 1.5f, 10f, -L / 2 + 2f), new Vector3(1.8f, 10f, 1.8f));
            Part(t, PrimitiveType.Cylinder, Brick, new Vector3(W / 2 - 1.5f, 20f, -L / 2 + 2f), new Vector3(2.2f, 0.3f, 2.2f));
            Smoke(t, new Vector3(W / 2 - 1.5f, 20.5f, -L / 2 + 2f), 1.4f, new Color(0.18f, 0.18f, 0.18f, 0.55f), 6f);
            // the engine outside the wall: a big flywheel turning and a beam rocking, puffing steam
            var fly = new GameObject("Flywheel"); fly.transform.SetParent(t, false); fly.transform.localPosition = new Vector3(-W / 2 - 1.2f, 2.6f, 2f);
            Part(fly.transform, PrimitiveType.Cylinder, Iron, Vector3.zero, new Vector3(4.2f, 0.12f, 4.2f), new Vector3(0, 0, 90));
            Part(fly.transform, PrimitiveType.Cylinder, Iron, Vector3.zero, new Vector3(0.4f, 0.5f, 0.4f), new Vector3(0, 0, 90));
            for (int k = 0; k < 6; k++) { var sp = new GameObject("Spoke"); sp.transform.SetParent(fly.transform, false); sp.transform.localRotation = Quaternion.Euler(k * 60f, 0, 0); Part(sp.transform, PrimitiveType.Cube, Iron, new Vector3(0, 1f, 0), new Vector3(0.15f, 2f, 0.15f)); }
            var spin = fly.AddComponent<Spinner>(); spin.axis = Vector3.right; spin.degreesPerSecond = 70f;
            Part(t, PrimitiveType.Cube, Brick, new Vector3(-W / 2 - 1.2f, 1.2f, 2f), new Vector3(1.2f, 2.4f, 1.2f));
            Smoke(t, new Vector3(-W / 2 - 0.8f, 1.5f, 4f), 0.5f, new Color(0.9f, 0.9f, 0.9f, 0.35f), 3f);
        }

        /// <summary>A rock overhang in the hillside: a huge slab leaning out over two boulders, dry ground beneath.</summary>
        static void Shelter(Transform t, int seed)
        {
            var big = ArtLibrary.Rock("namaqualand_boulder_02", new Color(0.85f, 0.82f, 0.76f), "_shelter", 300f);
            var block = ArtLibrary.Rock("boulder_01", new Color(0.8f, 0.78f, 0.72f), "_shelter2", 200f);
            var slab = WorldView.AssetObject(big, "Overhang");
            slab.transform.SetParent(t, false);
            slab.transform.localPosition = new Vector3(0, 2.6f, 1.2f);
            slab.transform.localRotation = Quaternion.Euler(-14f, seed % 50, 6f);
            slab.transform.localScale = new Vector3(3.2f, 1.1f, 2.6f);
            foreach (var (x, z, sc) in new[] { (-2.6f, 1.6f, 0.55f), (2.4f, 2.2f, 0.5f), (0.2f, 3.4f, 0.7f) })
            {
                var b = WorldView.AssetObject(block, "Support");
                b.transform.SetParent(t, false);
                b.transform.localPosition = new Vector3(x, 0, z);
                b.transform.localScale = Vector3.one * sc;
                b.transform.localRotation = Quaternion.Euler(0, (seed * 37 + x * 20) % 360, 0);
            }
            Part(t, PrimitiveType.Cylinder, Dirt, new Vector3(0, 0.02f, 1f), new Vector3(5f, 0.03f, 4f));
        }

        /// <summary>An earth mound with a standing stone at its head and a few offered stones.</summary>
        static void Grave(Transform t, int seed)
        {
            MeshPart(t, Mound(), Dirt, new Vector3(0, 0f, 0), new Vector3(0.9f, 0.9f, 1f));
            var stone = ArtLibrary.Rock("stone_01", new Color(0.85f, 0.85f, 0.82f), "_grave", 40f);
            var head = WorldView.AssetObject(stone, "Headstone");
            head.transform.SetParent(t, false);
            head.transform.localPosition = new Vector3(0, 0f, -1.7f);
            head.transform.localRotation = Quaternion.Euler(80, seed % 40, 0);
            head.transform.localScale = new Vector3(2.5f, 2.5f, 4.5f);
            var pebble = ArtLibrary.Rock("rock_07", Color.white, "", 30f);
            for (int i = 0; i < 4; i++)
            {
                var p = WorldView.AssetObject(pebble, "Offering");
                p.transform.SetParent(t, false);
                p.transform.localPosition = new Vector3(-0.6f + i * 0.4f, 0.32f, 0.2f + (i % 2) * 0.3f);
                p.transform.localScale = Vector3.one * 0.5f;
            }
            // a kerb of stones laid round the mound, and flowers and green sprigs left on it
            var kerb = ArtLibrary.Rock("rock_07", new Color(0.8f, 0.78f, 0.74f), "_kerb", 30f);
            var rnd = new System.Random(seed);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var k = WorldView.AssetObject(kerb, "Kerb");
                k.transform.SetParent(t, false);
                k.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.05f, 0.02f, Mathf.Sin(a) * 1.55f);
                k.transform.localRotation = Quaternion.Euler(0f, rnd.Next(360), 0f);
                k.transform.localScale = Vector3.one * (0.75f + (float)rnd.NextDouble() * 0.4f);
            }
            Color[] petals = { new Color(0.95f, 0.92f, 0.85f), new Color(0.85f, 0.75f, 0.2f), new Color(0.55f, 0.35f, 0.7f), new Color(0.8f, 0.25f, 0.2f) };
            var stem = ArtLibrary.ColorMat(new Color(0.22f, 0.42f, 0.16f));
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.9f, 0.3f, ((float)rnd.NextDouble() - 0.3f) * 1.4f);
                float yaw = rnd.Next(360);
                var st = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(st.GetComponent<Collider>());
                st.transform.SetParent(t, false); st.transform.localPosition = at; st.transform.localRotation = Quaternion.Euler(84f, yaw, 0f); st.transform.localScale = new Vector3(0.015f, 0.17f, 0.015f);
                st.GetComponent<MeshRenderer>().sharedMaterial = stem;
                var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(fl.GetComponent<Collider>());
                fl.transform.SetParent(t, false); fl.transform.localPosition = at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.03f, 0.17f); fl.transform.localScale = new Vector3(0.07f, 0.04f, 0.07f);
                fl.GetComponent<MeshRenderer>().sharedMaterial = ArtLibrary.ColorMat(petals[rnd.Next(petals.Length)]);
            }
        }

        // ------------------------------------------------------------ cave paintings

        static readonly Dictionary<string, Texture2D> paintings = new Dictionary<string, Texture2D>();

        /// <summary>A pictograph in red ochre and charcoal on a transparent background, drawn from the subject's name.</summary>
        public static Texture2D Pictograph(string subject, int seed)
        {
            string key = subject + seed;
            if (paintings.TryGetValue(key, out var tex)) return tex;
            const int S = 256;
            var px = new Color32[S * S];
            var rnd = new System.Random(seed * 31 + subject.Length);
            Color ochre = rnd.Next(3) == 0 ? new Color(0.62f, 0.38f, 0.1f) : new Color(0.5f, 0.14f, 0.06f);
            Color coal = new Color(0.06f, 0.05f, 0.05f);

            void Dot(float x, float y, float r, Color c, float a = 0.9f)
            {
                int x0 = Mathf.Max(0, (int)(x - r)), x1 = Mathf.Min(S - 1, (int)(x + r)), y0 = Mathf.Max(0, (int)(y - r)), y1 = Mathf.Min(S - 1, (int)(y + r));
                for (int yy = y0; yy <= y1; yy++)
                    for (int xx = x0; xx <= x1; xx++)
                    {
                        float d = ((xx - x) * (xx - x) + (yy - y) * (yy - y)) / (r * r);
                        if (d > 1) continue;
                        int i = yy * S + xx;
                        float grain = 0.75f + 0.25f * Mathf.PerlinNoise(xx * 0.15f + seed, yy * 0.15f);
                        byte al = (byte)Mathf.Max(px[i].a, a * 255 * grain);
                        px[i] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), al);
                    }
            }
            void Ellipse(float cx, float cy, float rx, float ry, float rot, Color c)
            {
                for (float a = 0; a < Mathf.PI * 2; a += 0.04f)
                    for (float k = 0; k <= 1; k += 0.12f)
                    {
                        float x = Mathf.Cos(a) * rx * k, y = Mathf.Sin(a) * ry * k;
                        Dot(cx + x * Mathf.Cos(rot) - y * Mathf.Sin(rot), cy + x * Mathf.Sin(rot) + y * Mathf.Cos(rot), 3.2f, c);
                    }
            }
            void Line(float x0, float y0, float x1, float y1, float w, Color c)
            {
                int n = (int)(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) / 1.5f) + 1;
                for (int i = 0; i <= n; i++) { float t = i / (float)n; Dot(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), w, c); }
            }
            void Beast(float cx, float cy, float s, bool antlers, bool mane, Color c)
            {
                Ellipse(cx, cy, 40 * s, 17 * s, 0.05f, c);
                Line(cx + 32 * s, cy + 6 * s, cx + 48 * s, cy + 30 * s, 5 * s, c);           // neck
                Ellipse(cx + 54 * s, cy + 32 * s, 11 * s, 6 * s, -0.4f, c);                  // head
                for (int l = 0; l < 4; l++)
                {
                    float lx = cx + (-28 + l * 18) * s;
                    Line(lx, cy - 8 * s, lx + (l % 2 == 0 ? 4 : -3) * s, cy - 44 * s, 3.5f * s, c);
                }
                Line(cx - 40 * s, cy + 4 * s, cx - 50 * s, cy - 6 * s, 2.5f * s, c);        // tail
                if (antlers)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Line(cx + 52 * s, cy + 36 * s, cx + (44 + k * 6) * s, cy + 66 * s, 2.2f * s, coal);
                        Line(cx + (47 + k * 3) * s, cy + 50 * s, cx + (56 + k * 8) * s, cy + 58 * s, 2f * s, coal);
                    }
                if (mane) Line(cx + 34 * s, cy + 14 * s, cx + 52 * s, cy + 38 * s, 4f * s, coal);
            }
            void Person(float x, float y, float s, float arms, Color c, bool spear)
            {
                Dot(x, y + 34 * s, 6 * s, c);
                Line(x, y + 28 * s, x, y + 4 * s, 3 * s, c);
                Line(x, y + 4 * s, x - 9 * s, y - 18 * s, 2.6f * s, c);
                Line(x, y + 4 * s, x + 9 * s, y - 18 * s, 2.6f * s, c);
                Line(x, y + 22 * s, x - 14 * s, y + 22 * s + arms * s, 2.4f * s, c);
                Line(x, y + 22 * s, x + 14 * s, y + 22 * s + arms * s, 2.4f * s, c);
                if (spear) Line(x + 14 * s, y + 4 * s, x + 30 * s, y + 52 * s, 1.8f * s, coal);
            }
            void Hand(float x, float y, float s, Color c)
            {
                // A stencil: paint blown around a hand leaves its outline.
                for (int i = 0; i < 900; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2, r = 18 * s + (float)rnd.NextDouble() * 22 * s;
                    Dot(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r * 1.2f, 2.5f, c, 0.35f);
                }
                Ellipse(x, y, 14 * s, 17 * s, 0, new Color(0, 0, 0, 0));
            }

            switch (subject)
            {
                case "deer": Beast(110, 120, 1.1f, true, false, ochre); break;
                case "horse": Beast(110, 120, 1.1f, false, true, ochre); break;
                case "wolf": Beast(110, 110, 0.9f, false, false, coal); break;
                case "hunt": Beast(140, 140, 0.8f, true, false, ochre); Person(40, 80, 1.1f, 6, coal, true); Person(75, 70, 1f, 8, coal, true); break;
                case "fire":
                    for (int i = 0; i < 7; i++) Line(128 + (i - 3) * 9, 60, 128 + (i - 3) * 4 + rnd.Next(-6, 6), 140 + rnd.Next(0, 50), 6, i % 2 == 0 ? ochre : new Color(0.75f, 0.5f, 0.1f));
                    Line(80, 55, 176, 55, 6, coal); break;
                case "hands": Hand(90, 130, 1f, ochre); Hand(165, 110, 0.9f, ochre); break;
                case "sun":
                    Ellipse(128, 128, 32, 32, 0, ochre);
                    for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Line(128 + Mathf.Cos(a) * 45, 128 + Mathf.Sin(a) * 45, 128 + Mathf.Cos(a) * 80, 128 + Mathf.Sin(a) * 80, 4, ochre); }
                    break;
                case "people dancing": for (int i = 0; i < 5; i++) Person(30 + i * 48, 80 + (i % 2) * 14, 1f, i % 2 == 0 ? 20 : -6, i % 2 == 0 ? ochre : coal, false); break;
                default:
                    for (int i = 0; i < 26; i++) Dot(rnd.Next(20, 236), rnd.Next(20, 236), rnd.Next(3, 7), ochre);
                    break;
            }
            tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Painting_" + subject };
            tex.SetPixels32(px);
            tex.Apply(true);
            paintings[key] = tex;
            return tex;
        }

        public static GameObject Painting(Structure s)
        {
            var go = new GameObject("Painting " + s.label);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(go.transform, false);
            var m = ArtLibrary.CutoutMat(Pictograph(s.label ?? "deer", s.id));
            quad.GetComponent<MeshRenderer>().sharedMaterial = m;
            quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }

    /// <summary>A home robot gliding from one spot in the room to the next, stopping a few seconds at each.</summary>
    public class RoomBot : MonoBehaviour
    {
        public Vector3[] stops;
        int next; float wait;
        void Update()
        {
            if (stops == null || stops.Length == 0) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (wait > 0f) { wait -= dt; return; }
            var p = transform.localPosition; var to = stops[next] - p; to.y = 0f;
            if (to.magnitude < 0.05f) { next = (next + 1) % stops.Length; wait = Random.Range(2f, 5f); return; }
            transform.localPosition = p + to.normalized * Mathf.Min(to.magnitude, 0.6f * dt);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), Mathf.Clamp01(dt * 4f));
        }
    }
}
