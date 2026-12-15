using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Hand-made tools, modelled in code. Each points along +Z, held at the origin.</summary>
    public static class ToolMeshes
    {
        static readonly Color Wood = new Color(0.42f, 0.3f, 0.18f);
        static readonly Color DarkWood = new Color(0.3f, 0.2f, 0.12f);
        static readonly Color Flint = new Color(0.25f, 0.24f, 0.26f);
        static readonly Color Fiber = new Color(0.55f, 0.48f, 0.3f);
        static Mesh spear, axe, flake, hammer, torch, pot, sticks, stick, knife, food;

        public static Mesh Spear()
        {
            if (spear != null) return spear;
            var b = new MeshBuilder(1);
            b.Cylinder(new Vector3(0, 0, -0.05f), new Vector3(0, 0, 1.95f), 0.018f, 0.014f, 6, Wood);
            // Knapped flint head: two flat pyramids
            Vector3 tip = new Vector3(0, 0, 2.25f), baseC = new Vector3(0, 0, 1.97f);
            Vector3 l = new Vector3(-0.035f, 0, 2.05f), r = new Vector3(0.035f, 0, 2.05f), up = new Vector3(0, 0.012f, 2.06f), dn = new Vector3(0, -0.012f, 2.06f);
            b.Tri(tip, l, up, Flint, baseC); b.Tri(tip, up, r, Flint, baseC); b.Tri(tip, r, dn, Flint, baseC); b.Tri(tip, dn, l, Flint, baseC);
            b.Tri(baseC, up, l, Flint * 0.8f, tip); b.Tri(baseC, r, up, Flint * 0.8f, tip); b.Tri(baseC, dn, r, Flint * 0.8f, tip); b.Tri(baseC, l, dn, Flint * 0.8f, tip);
            // Fiber binding
            b.Cylinder(new Vector3(0, 0, 1.9f), new Vector3(0, 0, 2.02f), 0.024f, 0.022f, 6, Fiber);
            return spear = b.Build("Spear");
        }

        public static Mesh Axe()
        {
            if (axe != null) return axe;
            var b = new MeshBuilder(2);
            b.Cylinder(new Vector3(0, 0, -0.1f), new Vector3(0, 0, 0.55f), 0.02f, 0.018f, 6, Wood);
            b.Blob(new Vector3(0, 0.07f, 0.52f), new Vector3(0.035f, 0.11f, 0.05f), Flint, 0.15f, 3, 6);
            b.Cylinder(new Vector3(0, 0, 0.47f), new Vector3(0, 0, 0.57f), 0.026f, 0.026f, 6, Fiber);
            return axe = b.Build("Axe");
        }

        public static Mesh Flake()
        {
            if (flake != null) return flake;
            var b = new MeshBuilder(3);
            b.Blob(new Vector3(0, 0, 0.03f), new Vector3(0.025f, 0.008f, 0.045f), Flint, 0.2f, 2, 5);
            return flake = b.Build("Flake");
        }

        public static Mesh Hammerstone()
        {
            if (hammer != null) return hammer;
            var b = new MeshBuilder(4);
            b.Blob(new Vector3(0, 0, 0.02f), new Vector3(0.045f, 0.04f, 0.05f), new Color(0.5f, 0.46f, 0.42f), 0.12f, 3, 6);
            return hammer = b.Build("Hammerstone");
        }

        public static Mesh Torch()
        {
            if (torch != null) return torch;
            var b = new MeshBuilder(5);
            b.Cylinder(new Vector3(0, 0, -0.1f), new Vector3(0, 0, 0.55f), 0.022f, 0.03f, 6, DarkWood);
            b.Blob(new Vector3(0, 0, 0.58f), new Vector3(0.045f, 0.045f, 0.07f), new Color(0.12f, 0.08f, 0.05f), 0.25f, 3, 6);
            return torch = b.Build("Torch");
        }

        public static Mesh Pot()
        {
            if (pot != null) return pot;
            var b = new MeshBuilder(6);
            var clay = new Color(0.62f, 0.36f, 0.22f);
            b.Blob(new Vector3(0, 0, 0.0f), new Vector3(0.11f, 0.1f, 0.11f), clay, 0.04f, 4, 9);
            b.Cylinder(new Vector3(0, 0.07f, 0), new Vector3(0, 0.12f, 0), 0.07f, 0.075f, 9, clay * 0.9f, false);
            return pot = b.Build("Pot");
        }

        public static Mesh Sticks()
        {
            if (sticks != null) return sticks;
            var b = new MeshBuilder(7);
            for (int i = 0; i < 9; i++)
            {
                float x = (i % 3 - 1) * 0.04f, y = (i / 3 - 1) * 0.04f;
                b.Cylinder(new Vector3(x, y, -0.45f + b.R(-0.05f, 0.05f)), new Vector3(x + b.R(-0.03f, 0.03f), y, 0.45f), 0.016f, 0.012f, 5, Wood * b.R(0.85f, 1.1f));
            }
            b.Cylinder(new Vector3(0, 0, -0.05f), new Vector3(0, 0, 0.05f), 0.08f, 0.08f, 7, Fiber);
            return sticks = b.Build("Sticks");
        }

        /// <summary>A clump of wild flowers (about 0.8 m across): a few leaves at the foot and 5-8 thin stems, each with a
        /// ring of petals round a darker centre, facing up a little tilted. Drawn both sides.</summary>
        public static Mesh FlowerClump(Color petal, Color centre, int seed, int petals = 5, float size = 1f)
        {
            var b = new MeshBuilder(seed);
            var leaf = new Color(0.22f, 0.36f, 0.12f);
            void Two(Vector3 a, Vector3 c, Vector3 d, Color col) { b.Tri(a, c, d, col); b.Tri(a, d, c, col * 0.85f); }
            int n = 8 + seed % 5;
            for (int i = 0; i < n; i++)
            {
                Vector3 root = new Vector3(b.R(-0.35f, 0.35f), 0, b.R(-0.35f, 0.35f));
                for (int k = 0; k < 2; k++) b.Blade(root + new Vector3(b.R(-0.05f, 0.05f), 0, b.R(-0.05f, 0.05f)), b.R(0.08f, 0.16f), 0.025f, 0.08f, leaf * b.R(0.85f, 1.1f));
                float h = b.R(0.3f, 0.55f) * size;
                Vector3 top = root + new Vector3(b.R(-0.05f, 0.05f), h, b.R(-0.05f, 0.05f));
                b.Cylinder(root, top, 0.007f, 0.005f, 4, leaf, false);
                // the head tips towards the light a little
                Vector3 up = (Vector3.up + new Vector3(b.R(-0.35f, 0.35f), 0, b.R(-0.35f, 0.35f))).normalized;
                Vector3 ax = Vector3.Cross(up, Vector3.forward).normalized, ay = Vector3.Cross(up, ax);
                float pr = b.R(0.04f, 0.06f) * size, rot = b.R(0f, 6.28f);
                Color pc = petal * b.R(0.9f, 1.08f);
                for (int k = 0; k < petals; k++)
                {
                    float a0 = rot + k * Mathf.PI * 2f / petals, a1 = a0 + Mathf.PI / petals * 0.9f, am = (a0 + a1) * 0.5f;
                    Vector3 p0 = top + (ax * Mathf.Cos(a0 - 0.25f) + ay * Mathf.Sin(a0 - 0.25f)) * pr * 0.35f;
                    Vector3 p1 = top + (ax * Mathf.Cos(a1 + 0.25f) + ay * Mathf.Sin(a1 + 0.25f)) * pr * 0.35f;
                    Vector3 tip = top + (ax * Mathf.Cos(am) + ay * Mathf.Sin(am)) * pr + up * pr * 0.15f;
                    Two(p0, tip, p1, pc);
                }
                b.Cylinder(top - up * 0.003f, top + up * 0.006f, pr * 0.32f, pr * 0.25f, 5, centre);
            }
            return b.Build("Flowers" + seed);
        }

        /// <summary>A few mushrooms growing together on the forest floor: 0 brown ceps, 1 fly agarics (red caps with white
        /// flecks), 2 a tuft of small pale caps on thin stems.</summary>
        public static Mesh MushroomClump(int kind, int seed)
        {
            var b = new MeshBuilder(seed);
            int n = kind == 2 ? 7 + seed % 5 : 2 + seed % 4;
            Color stem = kind == 1 ? new Color(0.92f, 0.9f, 0.84f) : kind == 0 ? new Color(0.78f, 0.7f, 0.55f) : new Color(0.85f, 0.8f, 0.7f);
            Color cap = kind == 1 ? new Color(0.78f, 0.12f, 0.06f) : kind == 0 ? new Color(0.42f, 0.27f, 0.14f) : new Color(0.75f, 0.62f, 0.45f);
            for (int i = 0; i < n; i++)
            {
                float spread = kind == 2 ? 0.08f : 0.2f;
                Vector3 root = new Vector3(b.R(-spread, spread), 0, b.R(-spread, spread));
                float size = kind == 2 ? b.R(0.35f, 0.6f) : b.R(0.6f, 1.15f);
                float h = (kind == 2 ? 0.07f : kind == 1 ? 0.13f : 0.08f) * size;
                float sr = (kind == 0 ? 0.022f : kind == 1 ? 0.012f : 0.004f) * size;
                Vector3 top = root + new Vector3(b.R(-0.01f, 0.01f), h, b.R(-0.01f, 0.01f));
                b.Cylinder(root - Vector3.up * 0.01f, top, sr * (kind == 0 ? 1.3f : 1.1f), sr, 6, stem);
                float cr = (kind == 0 ? 0.05f : kind == 1 ? 0.055f : 0.016f) * size;
                // the cap: a flattened dome sitting on the stem, the gills' pale underside a disc below it
                b.Blob(top + Vector3.up * cr * 0.15f, new Vector3(cr, cr * (kind == 1 ? 0.45f : 0.55f), cr), cap * b.R(0.9f, 1.08f), 0.04f, 4, 9, 0.05f);
                b.Cylinder(top - Vector3.up * cr * 0.02f, top + Vector3.up * cr * 0.12f, cr * 0.92f, cr * 0.9f, 9, stem * 0.85f);
                if (kind == 1)
                    for (int k = 0; k < 7; k++)
                    {
                        float a = b.R(0f, 6.28f), rr = b.R(0.1f, 0.75f) * cr;
                        Vector3 at = top + Vector3.up * (cr * 0.15f + cr * 0.45f * Mathf.Sqrt(1f - (rr / cr) * (rr / cr)) + 0.001f) + new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                        b.Blob(at, new Vector3(0.005f, 0.002f, 0.005f) * size, new Color(0.95f, 0.94f, 0.9f), 0.1f, 2, 5, 0.02f);
                    }
            }
            return b.Build("Mushrooms" + kind + "_" + seed);
        }

        /// <summary>A drift of bluebells: strap leaves and arching stems hung with little blue bells on one side.</summary>
        public static Mesh Bluebells(int seed)
        {
            var b = new MeshBuilder(seed);
            var leaf = new Color(0.2f, 0.38f, 0.14f);
            Color bell = new Color(0.3f, 0.32f, 0.85f);
            int n = 7 + seed % 5;
            for (int i = 0; i < n; i++)
            {
                Vector3 root = new Vector3(b.R(-0.3f, 0.3f), 0, b.R(-0.3f, 0.3f));
                for (int k = 0; k < 3; k++) b.Blade(root + new Vector3(b.R(-0.03f, 0.03f), 0, b.R(-0.03f, 0.03f)), b.R(0.14f, 0.24f), 0.012f, 0.12f, leaf * b.R(0.85f, 1.1f));
                float h = b.R(0.22f, 0.34f);
                Vector3 lean = new Vector3(b.R(-1f, 1f), 0, b.R(-1f, 1f)).normalized * 0.07f;
                Vector3 mid = root + Vector3.up * h * 0.7f, top = root + Vector3.up * h + lean;
                b.Cylinder(root, mid, 0.004f, 0.003f, 4, leaf, false);
                b.Cylinder(mid, top, 0.003f, 0.002f, 4, leaf, false);
                // bells hanging along the arching top, all on the side it leans to
                for (int k = 0; k < 5; k++)
                {
                    float t = 0.3f + k * 0.16f;
                    Vector3 at = Vector3.Lerp(mid, top, t) + lean.normalized * 0.012f - Vector3.up * 0.012f;
                    b.Cone(at + Vector3.up * 0.012f, at - Vector3.up * 0.006f, 0.007f, 6, bell * b.R(0.9f, 1.1f));
                }
            }
            return b.Build("Bluebells" + seed);
        }

        static Mesh log;
        /// <summary>A length of firewood trunk for the shoulder: 1.5 m, bark on the outside, pale cut ends (centre at the origin).</summary>
        public static Mesh Log()
        {
            if (log != null) return log;
            var b = new MeshBuilder(12);
            b.Cylinder(new Vector3(0, 0, -0.75f), new Vector3(0, 0, 0.75f), 0.085f, 0.075f, 9, DarkWood * 0.9f);
            b.Cylinder(new Vector3(0, 0, -0.752f), new Vector3(0, 0, -0.74f), 0.08f, 0.08f, 9, new Color(0.75f, 0.62f, 0.42f));
            b.Cylinder(new Vector3(0, 0, 0.74f), new Vector3(0, 0, 0.752f), 0.07f, 0.07f, 9, new Color(0.75f, 0.62f, 0.42f));
            b.Cylinder(new Vector3(0.05f, 0, 0.2f), new Vector3(0.16f, 0.05f, 0.32f), 0.02f, 0.012f, 5, DarkWood);      // a lopped branch
            return log = b.Build("Log");
        }

        public static Mesh Stick()
        {
            if (stick != null) return stick;
            var b = new MeshBuilder(8);
            b.Cylinder(new Vector3(0, 0, -0.15f), new Vector3(0, 0, 0.45f), 0.014f, 0.011f, 5, Wood);
            return stick = b.Build("Stick");
        }

        static Mesh cane;
        /// <summary>A walking stick: 0.9 m of worn wood, a knob at the top (the grip is at z = 0, the foot at z = 0.9).</summary>
        public static Mesh Cane()
        {
            if (cane != null) return cane;
            var b = new MeshBuilder(8);
            b.Cylinder(new Vector3(0, 0, -0.04f), new Vector3(0, 0, 0.9f), 0.016f, 0.013f, 6, Wood);
            b.Cylinder(new Vector3(0, 0, -0.07f), new Vector3(0, 0, -0.02f), 0.026f, 0.022f, 6, Wood);
            return cane = b.Build("Cane");
        }

        public static Mesh CopperKnife()
        {
            if (knife != null) return knife;
            var b = new MeshBuilder(9);
            b.Cylinder(new Vector3(0, 0, -0.08f), new Vector3(0, 0, 0.05f), 0.016f, 0.016f, 6, Wood);
            var copper = new Color(0.78f, 0.45f, 0.25f);
            b.Blob(new Vector3(0, 0, 0.13f), new Vector3(0.018f, 0.004f, 0.09f), copper, 0.02f, 2, 6);
            return knife = b.Build("Knife");
        }

        public static Mesh FoodBundle()
        {
            if (food != null) return food;
            var b = new MeshBuilder(10);
            b.Blob(Vector3.zero, new Vector3(0.12f, 0.08f, 0.12f), new Color(0.3f, 0.45f, 0.2f), 0.2f, 3, 7);
            for (int i = 0; i < 6; i++) b.Blob(new Vector3(b.R(-0.08f, 0.08f), 0.06f, b.R(-0.08f, 0.08f)), Vector3.one * 0.025f, new Color(0.2f, 0.22f, 0.55f), 0f, 2, 4);
            return food = b.Build("Food");
        }

        static Mesh canoe;

        /// <summary>A dugout canoe: one log, hollowed out, pointed at both ends. About 4.6 m long, along +Z.</summary>
        public static Mesh Canoe()
        {
            if (canoe != null) return canoe;
            var b = new MeshBuilder(21);
            b.Blob(new Vector3(0, -0.05f, 0), new Vector3(0.42f, 0.3f, 2.3f), Wood, 0.03f, 6, 12, 0.03f);
            b.Blob(new Vector3(0, 0.12f, 0), new Vector3(0.33f, 0.12f, 1.9f), DarkWood * 0.5f, 0.02f, 4, 10, 0.02f);
            b.Cylinder(new Vector3(0.35f, 0.2f, -0.6f), new Vector3(1.2f, -0.25f, -1.4f), 0.025f, 0.025f, 5, Wood);    // paddle
            return canoe = b.Build("Canoe");
        }
    }
}