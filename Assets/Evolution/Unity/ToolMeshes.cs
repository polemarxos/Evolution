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
            b.Blob(new Vector3(0, 0, 0.02f), new Vector3(0.045f, 0.04f, 0.05f), new Color(0.55f, 0.52f, 0.5f), 0.12f, 3, 6);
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