using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Dense meadow grass around the camera: clumps of three crossed cards showing photo-scanned grass tufts
    /// (Poly Haven grass_medium_01), thick on grassland, thinner on hills and under trees, swaying in the wind
    /// and drying with the seasons through the foliage shader.
    /// </summary>
    public class GrassField
    {
        // Tuft rectangles in the atlas (u0, u1, v0, v1) and their width/height ratio.
        static readonly Vector4[] Tufts =
        {
            new Vector4(0.000f, 0.2495f, 0.003f, 0.591f), new Vector4(0.2515f, 0.4355f, 0.078f, 0.526f),
            new Vector4(0.5063f, 0.7031f, 0.003f, 0.435f), new Vector4(0.7612f, 0.9385f, 0.003f, 0.518f)
        };
        static readonly float[] Aspect = { 2.26f, 2.19f, 2.43f, 1.83f };

        const float Spacing = 0.8f;
        const float Radius = 55f;

        readonly World world;
        readonly Mesh[] clumps = new Mesh[4];
        readonly List<Matrix4x4>[] near = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        Material mat;
        readonly List<Vector3> clear = new List<Vector3>();
        Vector3 builtAt = new Vector3(-9999, 0, -9999);
        public float density = 1f;
        /// <summary>Ground that is paved or built on (streets, building lots), in 3 m cells: no grass grows there.</summary>
        public static readonly HashSet<(int, int)> Paved = new HashSet<(int, int)>();
        public static int PavedVersion;
        /// <summary>Small spots kept free of grass blades (a bird's nest); bump PavedVersion when they change.</summary>
        public static System.Func<float, float, bool> Hole;
        /// <summary>Set by WorldView: where pond or river water covers the ground (no blades there).</summary>
        public static System.Func<float, float, bool> UnderWater;
        public const float PaveCell = 3f;
        public static void Pave(float x, float z, float radius)
        {
            int r = Mathf.CeilToInt(radius / PaveCell);
            int cx = Mathf.FloorToInt(x / PaveCell), cz = Mathf.FloorToInt(z / PaveCell);
            for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++)
                if ((i * i + j * j) * PaveCell * PaveCell <= (radius + PaveCell * 0.5f) * (radius + PaveCell * 0.5f)) Paved.Add((cx + i, cz + j));
            PavedVersion++;
        }
        int builtPaved = -1;
        public int Count { get; private set; }
        int builtStructures = -1, builtNodes = -1;

        public GrassField(World w)
        {
            world = w;
            for (int i = 0; i < 4; i++) clumps[i] = BuildClump(i);
        }

        /// <summary>Three cards crossed at 60 degrees, one metre wide, rooted at the origin; vertex colour red = how much it sways.</summary>
        static Mesh BuildClump(int t)
        {
            var r = Tufts[t];
            float w = 1f, h = w / Aspect[t] * 1.35f;      // a little taller than the photo for a lusher meadow
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var n = new List<Vector3>(); var tri = new List<int>();
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f + t * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (w * 0.5f);
                int b = v.Count;
                v.Add(-d); v.Add(d); v.Add(d + Vector3.up * h); v.Add(-d + Vector3.up * h);
                uv.Add(new Vector2(r.x, r.z)); uv.Add(new Vector2(r.y, r.z)); uv.Add(new Vector2(r.y, r.w)); uv.Add(new Vector2(r.x, r.w));
                c.Add(new Color(0, 0, 0, 1)); c.Add(new Color(0, 0, 0, 1)); c.Add(new Color(1, 0, 0, 1)); c.Add(new Color(1, 0, 0, 1));
                for (int q = 0; q < 4; q++) n.Add(Vector3.up);          // lit like the ground it grows from: no dark sides
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var m = new Mesh { name = "GrassClump" + t };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetNormals(n); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        Material Mat()
        {
            if (mat != null) return mat;
            ArtLibrary.Init();
            mat = ArtLibrary.FoliageMat("Art/Textures/grass_tufts", new Color(0.95f, 1f, 0.92f), 1.2f, 1.6f, 0.35f, false, true);
            return mat;
        }

        static float Hash(int x, int y, int s)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(s * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        float DensityAt(Vec2 p)
        {
            switch (world.BiomeAt(p))
            {
                case Biome.Grassland: return 0.9f;
                case Biome.Hills: return 0.55f;
                case Biome.Forest: return 0.22f;
                case Biome.Mountain: return world.HeightAt(p) < 250f ? 0.12f : 0f;
                default: return 0f;
            }
        }

        void Rebuild(Vector3 cam)
        {
            foreach (var l in near) l.Clear();
            Count = 0;
            if (density <= 0.01f) { builtAt = cam; return; }
            // No grass through cave floors and hut floors.
            clear.Clear();
            foreach (var st in world.structures)
            {
                float rr = st.kind == StructureKind.Cave ? 15f : st.kind == StructureKind.Factory ? 14f : st.kind == StructureKind.Grave ? 1.2f : st.kind == StructureKind.Painting ? 0f : 6f;
                if (rr <= 0f) continue;
                float sx = st.pos.x - cam.x, sz = st.pos.y - cam.z;
                if (sx * sx + sz * sz < (Radius + rr) * (Radius + rr)) clear.Add(new Vector3(st.pos.x, st.pos.y, rr * rr));
            }
            // tilled fields: no wild grass growing through the crop
            foreach (var n in world.NodesNear(new Vec2(cam.x, cam.z), Radius + 8f))
                if (n.kind == NodeKind.Field) clear.Add(new Vector3(n.pos.x, n.pos.y, 6.2f * 6.2f));
            int r = (int)(Radius / Spacing);
            int ox = Mathf.FloorToInt(cam.x / Spacing), oy = Mathf.FloorToInt(cam.z / Spacing);
            for (int x = ox - r; x <= ox + r; x++)
                for (int y = oy - r; y <= oy + r; y++)
                {
                    float px = (x + Hash(x, y, 1)) * Spacing, pz = (y + Hash(x, y, 2)) * Spacing;
                    float dx = px - cam.x, dz = pz - cam.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > Radius * Radius) continue;
                    Vec2 p = new Vec2(px, pz);
                    // big soft patches: meadows are not uniform
                    float patch = Mathf.PerlinNoise(px * 0.035f, pz * 0.035f);
                    float dens = DensityAt(p) * density * Mathf.Lerp(0.35f, 1.25f, patch);
                    // thin out smoothly towards the edge so there is no visible ring
                    float d = Mathf.Sqrt(d2);
                    dens *= Mathf.Clamp01((Radius - d) / 18f) * (d > 30f ? 0.6f : 1f);
                    if (Hash(x, y, 3) > dens) continue;
                    bool blocked = false;
                    foreach (var c in clear) { float cx = c.x - px, cz = c.y - pz; if (cx * cx + cz * cz < c.z) { blocked = true; break; } }
                    if (blocked) continue;
                    if (Paved.Count > 0 && Paved.Contains((Mathf.FloorToInt(px / PaveCell), Mathf.FloorToInt(pz / PaveCell)))) continue;
                    if (Hole != null && Hole(px, pz)) continue;
                    if (UnderWater != null && UnderWater(px, pz)) continue;
                    float h = world.HeightAt(p);
                    if (h < World.SeaLevel + 0.6f) continue;
                    float s = 0.65f + Hash(x, y, 4) * 0.75f;
                    int t = (int)(Hash(x, y, 5) * 4) & 3;
                    near[t].Add(Matrix4x4.TRS(new Vector3(px, h - 0.04f, pz), Quaternion.Euler(0, Hash(x, y, 6) * 360f, 0), new Vector3(s, s * (0.8f + Hash(x, y, 7) * 0.5f), s)));
                    Count++;
                }
            builtAt = cam;
        }

        static readonly Bounds bounds = new Bounds(new Vector3(2048, 150, 2048), new Vector3(9000, 1200, 9000));
        static MaterialPropertyBlock props;

        public void Draw(Vector3 cam, bool shadows)
        {
            if ((cam - builtAt).sqrMagnitude > 7f * 7f || world.structures.Count != builtStructures || world.nodes.Count != builtNodes || builtPaved != PavedVersion) { builtPaved = PavedVersion; builtStructures = world.structures.Count; builtNodes = world.nodes.Count; Rebuild(cam); }
            if (Count == 0) return;
            props ??= new MaterialPropertyBlock();
            props.SetFloat("_InstAmbient", 1f);
            var rp = new RenderParams(Mat())
            {
                shadowCastingMode = ShadowCastingMode.Off,      // thousands of clumps: shadows would cost too much for little gain
                receiveShadows = shadows,
                worldBounds = bounds,
                lightProbeUsage = LightProbeUsage.Off,
                matProps = props
            };
            for (int t = 0; t < 4; t++)
            {
                var list = near[t];
                for (int i = 0; i < list.Count; i += 1023)
                    Graphics.RenderMeshInstanced(rp, clumps[t], 0, list, Mathf.Min(1023, list.Count - i), i);
            }
        }
    }
}
