using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Builds faceted, vertex-coloured meshes in code so the game needs no imported art.</summary>
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        readonly System.Random rnd;

        public MeshBuilder(int seed = 1) { rnd = new System.Random(seed); }

        public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        /// <summary>Adds a triangle; if 'from' is given, it is turned to face away from that point.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 d, Color col, Vector3? from = null)
        {
            if (Vector3.Cross(b - a, d - a).sqrMagnitude < 1e-12f) return;     // a zero-area triangle (a cone's tip) only makes a NaN normal
            if (from.HasValue)
            {
                Vector3 n = Vector3.Cross(b - a, d - a);
                Vector3 centroid = (a + b + d) / 3f;
                if (Vector3.Dot(n, centroid - from.Value) < 0) { var tmp = b; b = d; d = tmp; }
            }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            c.Add(col); c.Add(col); c.Add(col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, Vector3? from = null) { Tri(a, b, d, col, from); Tri(a, d, e, col, from); }

        Color Vary(Color col, float amount) => new Color(
            Mathf.Clamp01(col.r * (1 + R(-amount, amount))), Mathf.Clamp01(col.g * (1 + R(-amount, amount))), Mathf.Clamp01(col.b * (1 + R(-amount, amount))), 1);

        /// <summary>A tapered prism (trunks, stalks, limbs).</summary>
        public void Cylinder(Vector3 bottom, Vector3 top, float r0, float r1, int seg, Color col, bool cap = true)
        {
            Vector3 axis = (top - bottom).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 fwd = Vector3.Cross(axis, side);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 d0 = side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0), d1 = side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1);
                Color sc = Vary(col, 0.06f);
                Vector3 mid = (bottom + top) * 0.5f;
                Quad(bottom + d0 * r0, top + d0 * r1, top + d1 * r1, bottom + d1 * r0, sc, mid);
                if (cap && r1 > 0.001f) Tri(top, top + d1 * r1, top + d0 * r1, sc, top - axis);
            }
        }

        public void Cone(Vector3 bottom, Vector3 top, float r, int seg, Color col) => Cylinder(bottom, top, r, 0f, seg, col, false);

        /// <summary>A lumpy low-poly ball (canopies, rocks, bodies).</summary>
        public void Blob(Vector3 center, Vector3 scale, Color col, float lump = 0.15f, int rings = 4, int seg = 7, float colorVary = 0.08f)
        {
            var pts = new Vector3[rings + 1, seg];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < seg; s++)
                {
                    float th = Mathf.PI * 2 * s / seg + (r % 2) * 0.3f;
                    Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float k = 1 + R(-lump, lump);
                    if (r == 0 || r == rings) k = 1;
                    pts[r, s] = center + Vector3.Scale(d * k, scale);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int s1 = (s + 1) % seg;
                    Color fc = Vary(col, colorVary);
                    if (r == 0) Tri(pts[0, 0], pts[1, s1], pts[1, s], fc, center);
                    else if (r == rings - 1) Tri(pts[r, s], pts[r, s1], pts[rings, 0], fc, center);
                    else Quad(pts[r, s], pts[r, s1], pts[r + 1, s1], pts[r + 1, s], fc, center);
                }
        }

        public void Box(Vector3 center, Vector3 size, Color col)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p =
            {
                center + new Vector3(-h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, -h.z), center + new Vector3(h.x, h.y, -h.z), center + new Vector3(-h.x, h.y, -h.z),
                center + new Vector3(-h.x, -h.y, h.z), center + new Vector3(h.x, -h.y, h.z), center + new Vector3(h.x, h.y, h.z), center + new Vector3(-h.x, h.y, h.z)
            };
            Quad(p[0], p[3], p[2], p[1], col, center); Quad(p[4], p[5], p[6], p[7], col, center);
            Quad(p[0], p[1], p[5], p[4], col, center); Quad(p[3], p[7], p[6], p[2], col, center);
            Quad(p[0], p[4], p[7], p[3], col, center); Quad(p[1], p[2], p[6], p[5], col, center);
        }

        /// <summary>A thin double-sided blade of grass or reed.</summary>
        public void Blade(Vector3 root, float height, float width, float lean, Color col)
        {
            float a = R(0, Mathf.PI * 2);
            Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * width;
            Vector3 tip = root + new Vector3(R(-lean, lean), height, R(-lean, lean));
            Tri(root - side, tip, root + side, col);
            Tri(root + side, tip, root - side, col * 0.85f);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            // colours are written as everyone picks them (gamma, as on screen); Evolution/Lit reads vertex colours as
            // linear, so pale colours came out washed out or white (straw, clay, carcass, stooks). Converted here, once.
            var lc = new List<Color>(c.Count);
            foreach (var col in c) lc.Add(col.linear);
            m.SetColors(lc);
            m.SetTriangles(t, 0);
            // planar UVs and tangents too: some shader paths (instancing, shadows on software GL) drew UV-less meshes black
            var uv = new List<Vector2>(v.Count);
            foreach (var p in v) uv.Add(new Vector2(p.x + p.z, p.y));
            m.SetUVs(0, uv);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }

    public static class MeshFactory
    {
        static readonly Color Bark = new Color(0.33f, 0.24f, 0.16f);
        static readonly Color Leaf = new Color(0.22f, 0.42f, 0.16f);
        static readonly Color Pine = new Color(0.12f, 0.3f, 0.17f);

        public static Mesh BroadleafTree(int seed, Color? leafTint = null, bool fruit = false, Color fruitColor = default)
        {
            var b = new MeshBuilder(seed);
            float h = b.R(4.5f, 7f);
            b.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.32f, 0.16f, 6, Bark);
            Color leaf = leafTint ?? Leaf;
            int blobs = 4;
            for (int i = 0; i < blobs; i++)
            {
                Vector3 c = new Vector3(b.R(-1.4f, 1.4f), h + b.R(-0.8f, 1.2f), b.R(-1.4f, 1.4f));
                b.Blob(c, Vector3.one * b.R(1.6f, 2.4f), leaf, 0.2f, 4, 7, 0.12f);
                if (fruit)
                    for (int f = 0; f < 5; f++) b.Blob(c + Random(b) * 2.0f, Vector3.one * 0.18f, fruitColor, 0.05f, 2, 4, 0.05f);
            }
            return b.Build("BroadleafTree");
        }

        public static Mesh PineTree(int seed)
        {
            var b = new MeshBuilder(seed);
            float h = b.R(7f, 11f);
            b.Cylinder(Vector3.zero, new Vector3(0, h * 0.35f, 0), 0.3f, 0.22f, 6, Bark);
            int tiers = 4;
            for (int i = 0; i < tiers; i++)
            {
                float y0 = h * (0.2f + i * 0.18f);
                float r = Mathf.Lerp(2.6f, 0.9f, i / (float)(tiers - 1));
                b.Cone(new Vector3(0, y0, 0), new Vector3(0, y0 + h * 0.35f, 0), r, 8, Pine * b.R(0.9f, 1.1f));
            }
            return b.Build("PineTree");
        }

        public static Mesh Willow(int seed)
        {
            var b = new MeshBuilder(seed);
            b.Cylinder(Vector3.zero, new Vector3(0.3f, 4f, 0), 0.35f, 0.2f, 6, Bark);
            var leaf = new Color(0.4f, 0.55f, 0.25f);
            b.Blob(new Vector3(0.3f, 4.2f, 0), new Vector3(2.8f, 1.6f, 2.8f), leaf, 0.15f, 4, 8, 0.1f);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2;
                Vector3 top = new Vector3(0.3f + Mathf.Cos(a) * 2.4f, 3.6f, Mathf.Sin(a) * 2.4f);
                b.Cylinder(top + Vector3.down * 2.6f, top, 0.25f, 0.4f, 4, leaf * 0.9f, false);
            }
            return b.Build("Willow");
        }

        public static Mesh Bush(int seed, Color berries, bool withBerries)
        {
            var b = new MeshBuilder(seed);
            var leaf = new Color(0.2f, 0.38f, 0.15f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = new Vector3(b.R(-0.5f, 0.5f), b.R(0.5f, 0.8f), b.R(-0.5f, 0.5f));
                b.Blob(c, new Vector3(b.R(0.7f, 1f), b.R(0.55f, 0.75f), b.R(0.7f, 1f)), leaf, 0.2f, 3, 6, 0.12f);
                if (withBerries)
                    for (int k = 0; k < 7; k++) b.Blob(c + Random(b) * 0.85f, Vector3.one * 0.09f, berries, 0f, 2, 4, 0.05f);
            }
            return b.Build("Bush");
        }

        public static Mesh GrassTuft(int seed, Color col, int blades, float height)
        {
            var b = new MeshBuilder(seed);
            for (int i = 0; i < blades; i++)
                b.Blade(new Vector3(b.R(-1.2f, 1.2f), 0, b.R(-1.2f, 1.2f)), height * b.R(0.6f, 1.2f), 0.06f, 0.25f, col * b.R(0.85f, 1.15f));
            return b.Build("Grass");
        }

        public static Mesh GrainPatch(int seed, float size)
        {
            var b = new MeshBuilder(seed);
            var stalk = new Color(0.78f, 0.67f, 0.32f);
            int n = (int)(28 * size * size);
            for (int i = 0; i < n; i++)
            {
                Vector3 r = new Vector3(b.R(-size, size), 0, b.R(-size, size));
                b.Blade(r, b.R(0.7f, 1.1f), 0.03f, 0.1f, stalk);
                b.Blob(r + new Vector3(0, 1.0f, 0), new Vector3(0.05f, 0.14f, 0.05f), stalk * 1.1f, 0f, 2, 4, 0.05f);
            }
            return b.Build("Grain");
        }

        /// <summary>A crop at one stage of its year: young green blades, then tall stalks, green or ripe gold, with ears
        /// once it has headed.</summary>
        public static Mesh GrainCrop(int seed, float size, Color col, float height, bool ears)
        {
            var b = new MeshBuilder(seed);
            int n = (int)(52 * size * size);       // sown thick
            for (int i = 0; i < n; i++)
            {
                Vector3 r = new Vector3(b.R(-size, size), 0, b.R(-size, size));
                float h = height * b.R(0.8f, 1.1f);
                b.Blade(r, h, 0.03f, 0.1f, col * b.R(0.88f, 1.1f));
                if (ears) { b.Blade(r + new Vector3(0, h * 0.88f, 0), 0.17f, 0.045f, 0.06f, col * 0.95f); b.Blade(r + new Vector3(0.01f, h * 0.9f, 0.01f), 0.15f, 0.04f, 0.06f, col * 0.85f); }   // the ear, flat-sided like the stalk so it takes the light the same way
            }
            return b.Build("Crop");
        }

        /// <summary>A reaped field: short pale stubble, and a few stooks of sheaves leaning together to dry.</summary>
        public static Mesh Stubble(int seed, float size, bool stook = true)
        {
            var b = new MeshBuilder(seed);
            var straw = new Color(0.72f, 0.58f, 0.32f);     // vertex colours are read as linear: thin pale gamma straw came out white
            int n = (int)(40 * size * size);
            for (int i = 0; i < n; i++) b.Blade(new Vector3(b.R(-size, size), 0, b.R(-size, size)), b.R(0.08f, 0.16f), 0.02f, 0.05f, straw * b.R(0.85f, 1.1f));
            for (int k = 0; k < (stook ? 1 : 0); k++)
            {
                Vector3 c = Vector3.zero;
                // sheaves leaning together: drawn as straw blades like the stubble, so they take the light the same way
                for (int s = 0; s < 40; s++)
                {
                    float a = b.R(0f, Mathf.PI * 2f);
                    Vector3 foot = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * b.R(0.15f, 0.35f);
                    Vector3 tip = c + Vector3.up * b.R(0.85f, 1.05f) + new Vector3(b.R(-0.05f, 0.05f), 0, b.R(-0.05f, 0.05f));
                    Vector3 side = Vector3.Cross(tip - foot, Vector3.up).normalized * 0.05f;
                    var sc = straw * b.R(0.75f, 1f);
                    b.Tri(foot - side, tip, foot + side, sc); b.Tri(foot + side, tip, foot - side, sc * 0.85f);
                }
            }
            return b.Build("Stubble");
        }

        public static Mesh Rocks(int seed, Color col, int count, float size)
        {
            var b = new MeshBuilder(seed);
            for (int i = 0; i < count; i++)
            {
                Vector3 c = new Vector3(b.R(-1.3f, 1.3f) * size, 0, b.R(-1.3f, 1.3f) * size);
                float s = b.R(0.35f, 0.9f) * size;
                b.Blob(c + Vector3.up * s * 0.3f, new Vector3(s * b.R(0.8f, 1.3f), s * b.R(0.5f, 0.8f), s * b.R(0.8f, 1.3f)), col, 0.25f, 3, 6, 0.1f);
            }
            return b.Build("Rocks");
        }

        public static Mesh Mushrooms(int seed, Color cap)
        {
            var b = new MeshBuilder(seed);
            for (int i = 0; i < 6; i++)
            {
                Vector3 c = new Vector3(b.R(-0.6f, 0.6f), 0, b.R(-0.6f, 0.6f));
                float h = b.R(0.12f, 0.25f);
                b.Cylinder(c, c + Vector3.up * h, 0.03f, 0.03f, 4, new Color(0.9f, 0.88f, 0.8f), false);
                b.Blob(c + Vector3.up * h, new Vector3(0.12f, 0.07f, 0.12f), cap, 0.05f, 2, 6, 0.05f);
            }
            return b.Build("Mushrooms");
        }

        public static Mesh Flat(int seed, Color col, float size)
        {
            var b = new MeshBuilder(seed);
            b.Blob(Vector3.zero, new Vector3(size, 0.15f, size), col, 0.1f, 2, 8, 0.08f);
            return b.Build("Flat");
        }

        public static Mesh Carcass()
        {
            var b = new MeshBuilder(5);
            // linear values: the instanced path adds sky ambient on top, and the gamma brown came out nearly white
            var hide = new Color(0.52f, 0.36f, 0.22f);
            var belly = new Color(0.72f, 0.62f, 0.5f);
            var leg = new Color(0.36f, 0.25f, 0.16f);
            // a deer lying on its side: body, neck and head on the ground, legs out to one side
            b.Blob(new Vector3(0, 0.2f, 0), new Vector3(0.55f, 0.2f, 0.24f), hide, 0.06f, 4, 9);
            b.Blob(new Vector3(0.05f, 0.1f, 0.12f), new Vector3(0.45f, 0.1f, 0.14f), belly, 0.05f, 3, 8);
            b.Cylinder(new Vector3(0.5f, 0.18f, 0f), new Vector3(0.78f, 0.12f, -0.05f), 0.08f, 0.06f, 6, hide);
            b.Blob(new Vector3(0.88f, 0.1f, -0.06f), new Vector3(0.14f, 0.07f, 0.07f), hide, 0.05f, 3, 6);
            foreach (var (x, a) in new[] { (0.35f, 0.15f), (0.25f, -0.1f), (-0.35f, 0.1f), (-0.45f, -0.15f) })
                b.Cylinder(new Vector3(x, 0.08f, 0.16f), new Vector3(x + a, 0.05f, 0.62f), 0.035f, 0.022f, 5, leg);
            return b.Build("Carcass");
        }

        public static Mesh Hut(int seed)
        {
            var b = new MeshBuilder(seed);
            var stick = new Color(0.42f, 0.32f, 0.2f);
            int n = 18;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2;
                if (a > 0.2f && a < 0.75f) continue;   // doorway
                Vector3 baseP = new Vector3(Mathf.Cos(a) * 2.2f, 0, Mathf.Sin(a) * 2.2f);
                b.Cylinder(baseP, new Vector3(Mathf.Cos(a) * 0.15f, 3.2f, Mathf.Sin(a) * 0.15f), 0.09f, 0.06f, 4, stick * b.R(0.8f, 1.15f), false);
            }
            b.Cone(new Vector3(0, 0.4f, 0), new Vector3(0, 3.1f, 0), 2.0f, 9, new Color(0.5f, 0.45f, 0.25f));
            return b.Build("Hut");
        }

        public static Mesh Kiln()
        {
            var b = new MeshBuilder(9);
            var clay = new Color(0.62f, 0.38f, 0.24f);
            b.Blob(new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1.3f, 1.4f), clay, 0.08f, 4, 9);
            b.Cylinder(new Vector3(0, 1.5f, 0), new Vector3(0, 2.4f, 0), 0.35f, 0.28f, 7, clay * 0.9f, false);
            b.Box(new Vector3(0, 0.35f, 1.3f), new Vector3(0.6f, 0.5f, 0.2f), new Color(0.1f, 0.06f, 0.04f));
            return b.Build("Kiln");
        }

        /// <summary>A rocky hill shoulder with a dark opening.</summary>
        public static Mesh Cave()
        {
            var b = new MeshBuilder(77);
            var rock = new Color(0.42f, 0.4f, 0.37f);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-2.1f, 2.1f, i / 8f);
                Vector3 c = new Vector3(Mathf.Sin(a) * 7f, 2f + Mathf.Cos(a) * 3.5f, -Mathf.Cos(a) * 1.5f + 2f);
                b.Blob(c, new Vector3(b.R(3f, 4.5f), b.R(3f, 4.5f), b.R(3f, 4.5f)), rock, 0.2f, 4, 7, 0.1f);
            }
            b.Blob(new Vector3(0, 6.5f, 4f), new Vector3(9f, 5f, 7f), rock * 0.9f, 0.15f, 4, 8, 0.08f);
            b.Blob(new Vector3(0, 1.6f, 1.5f), new Vector3(3.2f, 2.6f, 2.2f), new Color(0.04f, 0.035f, 0.03f), 0.05f, 4, 8, 0.02f);
            return b.Build("Cave");
        }

        public static Mesh LogsAndStones()
        {
            var b = new MeshBuilder(11);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2;
                b.Blob(new Vector3(Mathf.Cos(a) * 0.8f, 0.1f, Mathf.Sin(a) * 0.8f), new Vector3(0.22f, 0.16f, 0.22f), new Color(0.35f, 0.34f, 0.32f), 0.2f, 2, 5);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI + 0.3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.55f;
                b.Cylinder(-d + Vector3.up * 0.12f, d + Vector3.up * 0.25f, 0.07f, 0.05f, 5, new Color(0.25f, 0.15f, 0.08f));
            }
            return b.Build("FirePit");
        }

        public static Mesh Woodpile()
        {
            // Split firewood stacked the way people stack it: a wide bottom row, fewer logs on each row above,
            // every log a little different in thickness, length and colour.
            var b = new MeshBuilder(13);
            int[] rows = { 5, 4, 3, 2 };
            float y = 0f;
            for (int r = 0; r < rows.Length; r++)
            {
                int n = rows[r];
                float rad = 0.075f;
                y += r == 0 ? rad : rad * 1.75f;
                for (int i = 0; i < n; i++)
                {
                    float z = (i - (n - 1) * 0.5f) * rad * 2.05f;
                    float len = b.R(0.45f, 0.6f), jitter = b.R(-0.06f, 0.06f);
                    float rr = rad * b.R(0.8f, 1.1f);
                    var bark = Color.Lerp(new Color(0.27f, 0.2f, 0.14f), new Color(0.42f, 0.33f, 0.24f), b.R(0f, 1f));
                    b.Cylinder(new Vector3(-len + jitter, y, z), new Vector3(len + jitter, y + b.R(-0.02f, 0.02f), z), rr, rr * b.R(0.9f, 1f), 9, bark);
                }
            }
            return b.Build("Woodpile");
        }

        public static Mesh SkyDome()
        {
            var m = new Mesh { name = "SkyDome" };
            var src = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sm = src.GetComponent<MeshFilter>().sharedMesh;
            m.vertices = sm.vertices; m.triangles = sm.triangles; m.normals = sm.normals; m.uv = sm.uv;
            Object.Destroy(src);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            return m;
        }

        /// <summary>A flat n×n grid spanning -5..5 like Unity's plane, with upward normals and UVs.</summary>
        public static Mesh Grid(int n)
        {
            var v = new Vector3[(n + 1) * (n + 1)];
            var uv = new Vector2[v.Length];
            var nr = new Vector3[v.Length];
            for (int y = 0; y <= n; y++)
                for (int x = 0; x <= n; x++)
                {
                    int i = y * (n + 1) + x;
                    v[i] = new Vector3(-5f + 10f * x / n, 0, -5f + 10f * y / n);
                    uv[i] = new Vector2(x / (float)n, y / (float)n);
                    nr[i] = Vector3.up;
                }
            var tri = new int[n * n * 6];
            int k = 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * (n + 1) + x;
                    tri[k++] = i; tri[k++] = i + n + 1; tri[k++] = i + 1;
                    tri[k++] = i + 1; tri[k++] = i + n + 1; tri[k++] = i + n + 2;
                }
            var m = new Mesh { name = "Grid" + n, vertices = v, uv = uv, normals = nr, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        public static Texture2D SoftDot()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                    float a = Mathf.Clamp01(1 - d); a *= a;
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return tex;
        }

        static Vector3 Random(MeshBuilder b) => new Vector3(b.R(-1, 1), b.R(-0.6f, 0.8f), b.R(-1, 1)).normalized;
    }
}

namespace Evolution.Game
{
    /// <summary>
    /// The first home: a rock shelter worn into the hillside. A thick, lumpy shell of rock arches over a flat floor
    /// about 8 m wide, 8 m deep and 3.6 m high, open towards the valley. Local +z points into the hill; the mouth is at z = 0.
    /// </summary>
    public static class CaveShelter
    {
        public const float CentreZ = 3.5f, RadiusX = 4.2f, RadiusZ = 4.5f, Height = 3.6f, Thickness = 2.4f;
        public const float MouthHalfAngle = 0.62f * Mathf.PI;   // the shell covers ±112° around the back; the front is open

        static float Noise(Vector3 p, int seed)
        {
            float s = seed * 13.17f;
            float a = Mathf.PerlinNoise(p.x * 0.45f + s, p.z * 0.45f + p.y * 0.3f);
            float b = Mathf.PerlinNoise(p.y * 0.9f + s * 0.5f, p.x * 0.9f - p.z * 0.4f);
            float c = Mathf.PerlinNoise(p.z * 2.1f + p.y * 1.3f, p.x * 2.1f + s);
            return (a - 0.5f) * 1.0f + (b - 0.5f) * 0.5f + (c - 0.5f) * 0.22f;
        }

        static Vector3 Dir(float phi, float psi) => new Vector3(Mathf.Sin(phi) * Mathf.Cos(psi), Mathf.Sin(psi), Mathf.Cos(phi) * Mathf.Cos(psi));

        public static Vector3 Inner(float phi, float psi, int seed)
        {
            var d = Dir(phi, psi);
            var p = new Vector3(0, 0, CentreZ) + new Vector3(RadiusX * d.x, Height * d.y, RadiusZ * d.z);
            return p + d * (Noise(p, seed) * 0.55f);
        }

        public static Vector3 Outer(float phi, float psi, int seed)
        {
            var d = Dir(phi, psi);
            var p = new Vector3(0, 0, CentreZ) + new Vector3((RadiusX + Thickness) * d.x, (Height + Thickness * 0.8f) * d.y, (RadiusZ + Thickness) * d.z);
            return p + d * (Noise(p * 0.8f, seed + 7) * 0.9f);
        }

        public static Mesh Build(int seed)
        {
            const int NA = 36, NB = 14;
            var v = new List<Vector3>(); var tris = new List<int>(); var uv = new List<Vector2>();
            float psi0 = -0.3f, psi1 = Mathf.PI * 0.5f;
            int Grid(bool inner)
            {
                int start = v.Count;
                for (int j = 0; j <= NB; j++)
                    for (int i = 0; i <= NA; i++)
                    {
                        float phi = Mathf.Lerp(-MouthHalfAngle, MouthHalfAngle, i / (float)NA);
                        float psi = Mathf.Lerp(psi0, psi1, j / (float)NB);
                        v.Add(inner ? Inner(phi, psi, seed) : Outer(phi, psi, seed));
                        float r = inner ? RadiusX : RadiusX + Thickness;
                        uv.Add(new Vector2(phi * r / 3.2f, psi * (inner ? Height : Height + Thickness) / 3.2f));
                    }
                for (int j = 0; j < NB; j++)
                    for (int i = 0; i < NA; i++)
                    {
                        int a = start + j * (NA + 1) + i, b = a + 1, c = a + NA + 1, d = c + 1;
                        if (inner) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                        else { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                    }
                return start;
            }
            int si = Grid(true), so = Grid(false);
            // Rock faces at the two sides of the mouth, joining the inside and the outside of the shell.
            for (int side = 0; side < 2; side++)
            {
                int i = side == 0 ? 0 : NA;
                for (int j = 0; j < NB; j++)
                {
                    int a = si + j * (NA + 1) + i, b = si + (j + 1) * (NA + 1) + i, c = so + j * (NA + 1) + i, d = so + (j + 1) * (NA + 1) + i;
                    // both windings: always visible
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var m = new Mesh { name = "CaveShelter", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            // Make sure the inside faces the room and the outside faces the hill (flip if the winding came out backwards).
            var n = m.normals;
            var centre = new Vector3(0, 1.2f, CentreZ);
            int mid = si + (NB / 2) * (NA + 1) + NA / 2;
            if (Vector3.Dot(n[mid], centre - v[mid]) < 0)
            {
                for (int k = 0; k < tris.Count; k += 3) { int t = tris[k + 1]; tris[k + 1] = tris[k + 2]; tris[k + 2] = t; }
                m.SetTriangles(tris, 0); m.RecalculateNormals();
            }
            m.RecalculateTangents();
            // the top of the dome is one point: its triangles have no area, so their normals and tangents come out NaN,
            // which shows as a white blot with a black hole in it. Give them clean values.
            var nn = m.normals; var tt = m.tangents; bool fix = false;
            for (int k = 0; k < nn.Length; k++)
            {
                if (float.IsNaN(nn[k].x) || float.IsNaN(nn[k].y) || float.IsNaN(nn[k].z) || nn[k].sqrMagnitude < 0.5f) { nn[k] = k < so ? Vector3.down : Vector3.up; fix = true; }
                if (float.IsNaN(tt[k].x) || float.IsNaN(tt[k].y) || float.IsNaN(tt[k].z) || float.IsNaN(tt[k].w) || new Vector3(tt[k].x, tt[k].y, tt[k].z).sqrMagnitude < 0.5f) { tt[k] = new Vector4(1, 0, 0, 1); fix = true; }
            }
            if (fix) { m.normals = nn; m.tangents = tt; }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Circles (local x, z, radius) along the walls at floor height, for collisions.</summary>
        public static IEnumerable<Vector3> WallCircles(int seed)
        {
            for (int i = 0; i <= 24; i++)
            {
                float phi = Mathf.Lerp(-MouthHalfAngle, MouthHalfAngle, i / 24f);
                Vector3 a = Inner(phi, 0.15f, seed), b = Outer(phi, 0.15f, seed);
                Vector3 c = (a + b) * 0.5f;
                yield return new Vector3(c.x, c.z, Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z)) * 0.5f);
            }
        }
    }
}
