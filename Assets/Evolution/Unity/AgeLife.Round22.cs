using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-two: the grape harvest and the village feasts (pickers and the laden donkey, raisins drying,
    /// the saint's-day feast with the lamb on the spit, the copper still in late autumn); the harbour by age (the boats
    /// coming in at dawn with the gulls, octopus drying by the taverna, the caique on the slip, lamp fishing at night, the
    /// trawler unloading); children's games by age (marbles and knucklebones, bikes in the street, the skate ramp); and
    /// onlookers who stop and turn to watch a parade, a wedding or a funeral go by.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round22Builders()
        {
            yield return GrapePickers; yield return RaisinsDrying; yield return SaintsFeast; yield return CopperStill;
            yield return BoatsAtDawn; yield return OctopusDrying; yield return Boatyard; yield return LampFishing; yield return Trawler;
            yield return Marbles; yield return Bikes; yield return SkateRamp;
        }

        /// <summary>PlaceGood, tried further out and on rougher ground when a big town leaves no room near its streets
        /// (the feast, the skate ramp and the airport lounge were not built in the test's modern town).</summary>
        Vig PlaceRetry(string name, int lo, int hi, Func<bool> when, float r0, float r1, float clear, float r, float rise)
        {
            for (int k = 0; k < 5; k++)
            {
                var v = PlaceGood(name, lo, hi, when, r0 + k * 30f, r1 + k * 50f, clear, r, k < 2 ? rise : rise * 1.8f);
                if (v != null) return v;
                if (era < lo || era > hi) return null;
            }
            return null;
        }
        bool CoastAny(out Vec2 shore, out Vec2 dir, params float[] sides)
        {
            shore = default; dir = default;
            // a low shore only: on a cliff top the boats at sea level were far below, out of sight
            foreach (var sd in sides) if (CoastSpot(sd, out shore, out dir) && world.HeightAt(shore) < Sea + 4f) return true;
            return false;
        }
        /// <summary>Round twenty-six: like CoastAny, but only a stretch of shore no other scene stands on (the ferry and the
        /// jetty found their shore taken in the industry test town and gave up); tries a few more sides too.</summary>
        bool CoastFree(out Vec2 shore, out Vec2 dir, float room, params float[] sides)
        {
            shore = default; dir = default; float rr = room * 0.6f;
            var all = new List<float>(sides); foreach (var sd in sides) { all.Add(sd + 137f); all.Add(-sd * 0.7f); }
            foreach (var sd in all)
            {
                if (!CoastSpot(sd, out shore, out dir) || world.HeightAt(shore) >= Sea + 4f) continue;
                bool taken = false;
                foreach (var o in vigs) if (o != null && (new Vector2(o.at.x - shore.x, o.at.z - shore.y)).sqrMagnitude < rr * rr) { taken = true; break; }
                if (!taken) return true;
            }
            return false;
        }
        /// <summary>Clears the trees off the line from the land to a sea scene, and says to look at it from there.</summary>
        void SeaView(Vig v)
        {
            var f = v.go.transform.forward; f.y = 0f; v.camDir = f.normalized;
            var wv = GetComponent<WorldView>(); if (wv == null) return;
            for (float d = 0f; d < v.view + 10f; d += 4f) { var q = v.look - v.camDir * d; wv.ClearDecor(new Vec2(q.x, q.z), 5f); }
        }

        bool VintageTime => (D >= 240 && D <= 290) || TestAll;
        static Material Copper => StructureVisuals.Mat("rusty_metal_02", 1f, new Color(1.05f, 0.55f, 0.3f), 0.75f);
        static readonly Color[] BoatPaint = { new Color(0.15f, 0.35f, 0.7f), new Color(0.8f, 0.2f, 0.15f), new Color(1.1f, 1.08f, 1f), new Color(0.2f, 0.55f, 0.4f), new Color(1.05f, 0.85f, 0.2f) };

        /// <summary>A small wooden fishing boat of the age: a pointed hull, a painted rail, a mast (a wheelhouse from the
        /// age of industry).</summary>
        Transform Boat(Transform parent, Vector3 local, float yaw, int paint, float len = 6f, bool mast = true)
        {
            var bt = new GameObject("Boat").transform; bt.SetParent(parent, false); bt.localPosition = local; bt.localRotation = Quaternion.Euler(0, yaw, 0);
            var hull = StructureVisuals.Mat("rough_wood", 1f, new Color(1f, 0.95f, 0.85f));
            P(bt, PrimitiveType.Cube, hull, new Vector3(0, 0.35f, 0), new Vector3(len * 0.3f, 0.8f, len * 0.75f));
            P(bt, PrimitiveType.Cube, hull, new Vector3(0, 0.45f, len * 0.42f), new Vector3(len * 0.2f, 0.7f, len * 0.2f), new Vector3(0, 45f, 0));      // the bow
            P(bt, PrimitiveType.Cube, Paint(BoatPaint[paint % BoatPaint.Length], 0.5f), new Vector3(0, 0.78f, 0), new Vector3(len * 0.31f, 0.12f, len * 0.76f), default, false);
            if (mast) P(bt, PrimitiveType.Cylinder, Wood, new Vector3(0, 2.4f, len * 0.15f), new Vector3(0.1f, 2f, 0.1f), default, false);
            if (era >= 5) P(bt, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.35f, -len * 0.2f), new Vector3(len * 0.22f, 1f, len * 0.2f), default, false);
            return bt;
        }

        /// <summary>Gulls wheeling over a spot, wings beating now and then.</summary>
        Action<float> Gulls(Transform tr, Vector3 over, int n, float r, bool swifts = false)
        {
            var white = Paint(swifts ? new Color(0.12f, 0.1f, 0.1f) : new Color(1.15f, 1.15f, 1.12f), 0.3f); var grey = Paint(swifts ? new Color(0.1f, 0.09f, 0.09f) : new Color(0.6f, 0.62f, 0.66f), 0.3f);
            var birds = new List<Transform>(); var wings = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                var b = new GameObject("Gull").transform; b.SetParent(tr, false);
                P(b, PrimitiveType.Sphere, white, Vector3.zero, new Vector3(0.18f, 0.16f, 0.45f), default, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    var w = new GameObject("Wing").transform; w.SetParent(b, false); w.localPosition = new Vector3(s * 0.08f, 0.02f, 0);
                    P(w, PrimitiveType.Cube, grey, new Vector3(s * 0.42f, 0, 0), new Vector3(0.85f, 0.02f, 0.22f), default, false);
                    wings.Add(w);
                }
                birds.Add(b);
            }
            float t = 0f;
            return dt =>
            {
                t += dt;
                for (int i = 0; i < birds.Count; i++)
                {
                    float a = t * (swifts ? 0.9f + (i % 3) * 0.2f : 0.35f + (i % 3) * 0.07f) + i * 2.1f, rr = r * (0.6f + (i % 4) * 0.15f);
                    var p = over + new Vector3(Mathf.Cos(a) * rr, (i % 3) * 1.5f + Mathf.Sin(a * 1.3f) * 0.6f, Mathf.Sin(a) * rr);
                    birds[i].localPosition = p; birds[i].localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 18f);
                    float flap = Mathf.Sin(t * 9f + i) > 0.2f ? Mathf.Sin(t * 14f + i) * 35f : 5f;
                    wings[i * 2].localRotation = Quaternion.Euler(0, 0, flap); wings[i * 2 + 1].localRotation = Quaternion.Euler(0, 0, -flap);
                }
            };
        }

        // ------------------------------------------------------------ the grape harvest and the feasts

        void GrapePickers()
        {
            var v = PlaceRetry("J1 grape pickers and the laden donkey", 2, 6, () => (VintageTime && Day && Dry), 50f, 240f, 10f, 9f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var leaf = LeafMat; var grape = Paint(new Color(0.62f, 0.3f, 0.62f), 0.6f);
            // rows of vines on stakes, heavy with bunches
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 7; k++)
                {
                    var at = new Vector3(-6f + k * 2f, 0, 1.5f + r * 2.2f);
                    P(tr, PrimitiveType.Cylinder, Wood, at + new Vector3(0, 0.6f, 0), new Vector3(0.06f, 0.6f, 0.06f), default, false);
                    P(tr, PrimitiveType.Sphere, leaf, at + new Vector3(0, 1f, 0), new Vector3(1.6f, 1.15f, 1.1f));
                    for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Sphere, grape, at + new Vector3(-0.4f + b * 0.4f, 0.62f, -0.4f), new Vector3(0.16f, 0.24f, 0.16f), default, false);
                }
            // pickers bent with knives and baskets, one carrying a full one to the donkey
            var basket = StructureVisuals.Mat("rough_wood", 2f, new Color(1f, 0.85f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                var p = Person(tr, i == 3 ? "Walk_Carry_Loop" : "Crouch_Idle_Loop", new Vector3(-4.5f + i * 2.6f, 0, 0.6f + (i % 2) * 2.2f), i == 3 ? 200f : 0f, i == 1);
                if (p == null) continue;
                P(i == 3 ? p.transform : tr, PrimitiveType.Cylinder, basket, i == 3 ? new Vector3(0, 1.1f, 0.35f) : new Vector3(-4.5f + i * 2.6f + 0.5f, 0.2f, 0.2f + (i % 2) * 2.2f), new Vector3(0.5f, 0.2f, 0.5f), default, false);
            }
            // the donkey with two panniers of grapes (a little three-wheeled truck in the age of engines)
            if (era <= 5)
            {
                Beast(tr, "horse", new Vector3(4.5f, 0, -2f), 80f, 0.62f, new Color(0.55f, 0.5f, 0.47f));
                foreach (float s in new[] { -0.45f, 0.45f }) { P(tr, PrimitiveType.Cylinder, basket, new Vector3(4.5f, 0.95f, -2f + s), new Vector3(0.5f, 0.3f, 0.5f), default, false); P(tr, PrimitiveType.Sphere, grape, new Vector3(4.5f, 1.2f, -2f + s), new Vector3(0.45f, 0.2f, 0.45f), default, false); }
            }
            else
            {
                P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.45f, 0.7f), 0.5f), new Vector3(4.5f, 0.9f, -1.2f), new Vector3(1.4f, 1.2f, 1.2f));
                P(tr, PrimitiveType.Cube, Wood, new Vector3(4.5f, 0.7f, -3f), new Vector3(1.5f, 0.5f, 2.4f));
                P(tr, PrimitiveType.Sphere, grape, new Vector3(4.5f, 1f, -3f), new Vector3(1.3f, 0.35f, 2.2f), default, false);
            }
            Person(tr, "Idle_Loop", new Vector3(3f, 0, -3f), 40f, true);      // a child eating grapes
            v.look = L(v, new Vector3(0, 0.9f, 0.5f)); v.view = 13f;
        }

        void RaisinsDrying()
        {
            var v = PlaceRetry("J2 raisins and figs drying in the sun", 2, 6, () => (D >= 215 && D <= 270 && Day && Dry) || TestAll, 30f, 200f, 8f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            var mat = StructureVisuals.Mat("rough_wood", 2.5f, new Color(1.05f, 0.9f, 0.6f)); var raisin = Paint(new Color(0.55f, 0.32f, 0.18f), 0.5f); var fig = Paint(new Color(0.75f, 0.58f, 0.38f), 0.3f);
            // long beds of reed matting on the ground, dark with grapes, one with split figs; the reed cover rolled up ready for rain
            for (int m = 0; m < 4; m++)
            {
                var at = new Vector3(-4.5f + m * 3f, 0.05f, 0.5f);
                P(tr, PrimitiveType.Cube, mat, at, new Vector3(2.4f, 0.04f, 6f), default, false);
                // a bumpy carpet of fruit over the mat (single dots read as polka dots), a few loose ones at the edges
                var carpet = StructureVisuals.Mat("stacked_stone_wall", 7f, m == 3 ? new Color(0.78f, 0.62f, 0.42f) : new Color(0.42f, 0.26f, 0.16f), 0.35f);
                P(tr, PrimitiveType.Cube, carpet, at + new Vector3(0, 0.035f, 0), new Vector3(2.1f, 0.03f, 5.6f), default, false);
                var c = m == 3 ? fig : raisin;
                for (int k = 0; k < 8; k++) P(tr, PrimitiveType.Sphere, c, at + new Vector3(k % 2 == 0 ? -1.12f : 1.12f, 0.04f, -2.5f + (k / 2) * 1.5f), new Vector3(0.12f, 0.06f, 0.14f), default, false);
                P(tr, PrimitiveType.Cylinder, mat, at + new Vector3(1.3f, 0.2f, 0), new Vector3(0.35f, 3f, 0.35f), new Vector3(90f, 0, 0), false);      // the rolled cover
            }
            var w = Person(tr, "Crouch_Idle_Loop", new Vector3(-1.5f, 0, -3f), 0f);
            if (w != null) { Dress(w, Cloth(new Color(0.15f, 0.15f, 0.2f)), true); P(w.transform, PrimitiveType.Cylinder, Straw, new Vector3(0, 1.3f, 0), new Vector3(0.6f, 0.03f, 0.6f), default, false); }
            Person(tr, "Walk_Carry_Loop", new Vector3(3f, 0, -3.5f), 250f);
            v.look = L(v, new Vector3(0, 0.4f, 0f)); v.view = 10f;
        }

        void SaintsFeast()
        {
            var v = PlaceRetry("J3 the saint's-day feast", 3, 8, () => (D >= 225 && D <= 229 && (H > 18f || H < 1.5f)) || TestAll, 10f, 140f, 11f, 11f, 2f); if (v == null) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // a little white chapel with a blue dome, a plane tree, long tables in white cloth, the lamb turning on the spit
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2f, 8f), new Vector3(5f, 4f, 4f));
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.2f, 0.4f, 0.85f), 0.5f), new Vector3(0, 4.2f, 8f), new Vector3(2.8f, 2.4f, 2.8f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(2.8f, 3.4f, 7f), new Vector3(1f, 2.6f, 1f));      // the bell frame
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-7f, 2.5f, 4f), new Vector3(0.9f, 2.5f, 0.9f));
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Sphere, LeafMat, new Vector3(-7f + (c % 2 - 0.5f) * 2.2f, 5.6f + (c / 2) * 1.1f, 4f + (c / 2 - 0.5f) * 1.8f), new Vector3(4.2f, 3f, 4.2f));      // the plane tree's crown
            var cloth = Cloth(new Color(1.1f, 1.1f, 1.05f));
            for (int t0 = 0; t0 < 2; t0++)
            {
                float z = 1f + t0 * 2.6f;
                Table(tr, new Vector3(-1f, 0, z), 9f, 1f, Planks, Wood, cloth);
                for (int s = 0; s < 8; s++)
                {
                    float x = -4.8f + s * 1.2f; bool near = s % 2 == 0;
                    Person(tr, s % 3 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(x, 0, z + (near ? -0.75f : 0.75f)), near ? 0f : 180f, s == 5);
                    P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.2f, 0.2f), 0.6f), new Vector3(x, 0.82f, z), new Vector3(0.07f, 0.08f, 0.07f), default, false);      // a glass of wine
                }
            }
            // the spit over the coals, turned by hand
            Fire(tr, new Vector3(6f, 0.15f, -1.5f), 0.6f);
            for (int k = -1; k <= 1; k += 2) P(tr, PrimitiveType.Cube, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(6f + k * 0.9f, 0.5f, -1.5f), new Vector3(0.06f, 1f, 0.06f), default, false);
            var spit = new GameObject("Spit").transform; spit.SetParent(tr, false); spit.localPosition = new Vector3(6f, 0.95f, -1.5f);
            P(spit, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), Vector3.zero, new Vector3(0.05f, 1.1f, 0.05f), new Vector3(0, 0, 90f), false);
            P(spit, PrimitiveType.Sphere, Paint(new Color(0.7f, 0.42f, 0.22f), 0.6f), Vector3.zero, new Vector3(1.2f, 0.42f, 0.5f));
            Person(tr, "Idle_Loop", new Vector3(7.2f, 0, -1.5f), 270f);
            // musicians on chairs and dancers turning in a ring in front of them
            for (int m = 0; m < 3; m++) { var mu = Person(tr, "Sitting_Idle_Loop", new Vector3(-6f + m * 1f, 0, -2.6f), 20f); if (mu != null) P(mu.transform, PrimitiveType.Sphere, Wood, new Vector3(0.1f, 0.75f, 0.3f), new Vector3(0.3f, 0.4f, 0.12f), default, false); }
            var ring = new GameObject("Dancers").transform; ring.SetParent(tr, false); ring.localPosition = new Vector3(0f, 0, -3.5f);
            for (int d = 0; d < 8; d++) { float a = d * Mathf.PI / 4f; Person(ring, "Dance_Loop", new Vector3(Mathf.Cos(a) * 2f, 0, Mathf.Sin(a) * 2f), -a * Mathf.Rad2Deg, d == 3); }
            // lanterns (bulbs from the age of industry) strung from the tree to the chapel
            var lamp = GlowMat(era >= 5 ? new Color(1f, 0.9f, 0.6f) : new Color(1f, 0.7f, 0.35f), 2.2f);
            for (int b = 0; b < 12; b++) { float u = b / 11f; P(tr, PrimitiveType.Sphere, lamp, Vector3.Lerp(new Vector3(-6f, 4.2f, 3f), new Vector3(2f, 3.4f, 6f), u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.6f, Vector3.one * 0.18f, default, false); }
            v.tick = dt => { spit.Rotate(Vector3.right, 40f * dt, Space.Self); ring.Rotate(0, 25f * dt, 0, Space.Self); };
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 17f;
        }

        void CopperStill()
        {
            var v = PlaceRetry("J4 the copper still in late autumn", 3, 7, () => (D >= 285 && D <= 335 && (Day || Dusk)) || TestAll, 20f, 180f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // the big copper pot bricked over its fire, the swan neck to the cooling barrel, the spirit dripping into a jug
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 0.6f, 1f), new Vector3(2f, 1.2f, 2f));
            Fire(tr, new Vector3(0, 0.3f, 0.05f), 0.4f);
            P(tr, PrimitiveType.Sphere, Copper, new Vector3(0, 1.6f, 1f), new Vector3(1.6f, 1.3f, 1.6f));
            P(tr, PrimitiveType.Cylinder, Copper, new Vector3(0, 2.4f, 1f), new Vector3(0.4f, 0.3f, 0.4f));
            P(tr, PrimitiveType.Cylinder, Copper, new Vector3(1.2f, 2.5f, 1f), new Vector3(0.12f, 1.2f, 0.12f), new Vector3(0, 0, 70f), false);      // the swan neck
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(2.5f, 0.6f, 1f), new Vector3(1f, 0.6f, 1f));      // the cooling barrel
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.9f, 0.9f, 0.85f), 0.9f), new Vector3(3.1f, 0.25f, 0.5f), new Vector3(0.25f, 0.25f, 0.25f), default, false);      // the jug
            Smoke(tr, new Vector3(0, 2.6f, 1f), 3f, 0.6f, new Color(0.95f, 0.95f, 0.95f, 0.4f), 3f, 0.5f);
            // men round a low table with little glasses and a plate of chestnuts, one feeding the fire
            Table(tr, new Vector3(-2.5f, 0, -1.5f), 1.4f, 0.9f, Planks, Wood);
            for (int k = 0; k < 4; k++) { float a = k * 1.57f + 0.4f; Person(tr, k == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-2.5f + Mathf.Cos(a) * 1.2f, 0, -1.5f + Mathf.Sin(a) * 1.1f), 270f - a * Mathf.Rad2Deg); }
            for (int c = 0; c < 8; c++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.45f, 0.25f, 0.12f), 0.5f), new Vector3(-2.7f + (c % 4) * 0.12f, 0.8f, -1.6f + (c / 4) * 0.12f), Vector3.one * 0.07f, default, false);
            Person(tr, "Crouch_Idle_Loop", new Vector3(0.2f, 0, -0.6f), 180f);
            for (int l = 0; l < 6; l++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-1.5f + (l % 3) * 0.3f, 0.12f + (l / 3) * 0.2f, 2.6f), new Vector3(0.18f, 0.6f, 0.18f), new Vector3(0, 0, 90f));      // firewood
            v.look = L(v, new Vector3(0, 1f, 0.3f)); v.view = 9f;
        }

        // ------------------------------------------------------------ the harbour by age

        void BoatsAtDawn()
        {
            if (!In(3, 10) || !CoastAny(out var shore, out var dir, 350f, -700f, 820f)) return;
            var v = V("J5 the boats coming in at dawn", 3, 10, () => (H > 5f && H < 8.5f) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 28f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // the boats run in from the open sea to the beach and back out again, gulls over them
            var boats = new List<Transform>();
            for (int b = 0; b < 3; b++) boats.Add(Boat(tr, new Vector3(-6f + b * 6f, sea, 20f), 180f, b + tribe.id, era >= 6 ? 9f : 6f));
            foreach (var bt in boats) Person(bt, "Idle_Loop", new Vector3(0, 0.75f, 0.8f), 180f);
            // crates of fish on the shingle and the women waiting with baskets
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cube, Planks, new Vector3(-3f + c * 1.1f, 0.25f, -2.5f), new Vector3(0.8f, 0.5f, 0.6f));
            for (int w = 0; w < 4; w++) { var p = Person(tr, w % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(-4f + w * 2.5f, 0, -4f), 0f); if (p != null && era <= 6) Dress(p, Cloth(new Color(0.15f, 0.15f, 0.2f)), true); }
            var gulls = Gulls(tr, new Vector3(0, 7f, 8f), 9, 10f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int b = 0; b < boats.Count; b++)
                {
                    float k = Mathf.PingPong(t * 0.04f + b * 0.3f, 1f);      // out at 40 m, in to the shallows
                    var p = boats[b].localPosition; p.z = Mathf.Lerp(3f, 42f, k); p.y = sea + Mathf.Sin(t * 1.1f + b) * 0.12f; boats[b].localPosition = p;
                }
                gulls(dt);
            };
            v.look = L(v, new Vector3(0, 1.5f, 8f)); v.view = 26f; SeaView(v);
        }

        void OctopusDrying()
        {
            if (!In(2, 8) || !CoastAny(out var shore, out var dir, -300f, 560f, -900f)) return;
            var v = V("J6 octopus drying by the taverna", 2, 8, () => (Day && Dry && !Winter) || TestAll, G(shore - dir * 6f), 500f); if (v == null || Crowded(v, 24f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            Paved(v, 8f);
            // blue chairs and tables by the water, a line between two posts with octopus hung over it to dry
            var blue = Paint(new Color(0.25f, 0.45f, 0.85f), 0.5f);
            for (int t0 = 0; t0 < 3; t0++)
            {
                Table(tr, new Vector3(-4f + t0 * 3.5f, 0, 1f), 0.9f, 0.9f, Whitewash, blue);
                for (int c = 0; c < 2; c++) Person(tr, t0 == 1 && c == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-4f + t0 * 3.5f + (c == 0 ? -0.75f : 0.75f), 0, 1f), c == 0 ? 90f : 270f);
            }
            foreach (float x in new[] { -3f, 3f }) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(x, 1.1f, 3.5f), new Vector3(0.08f, 1.1f, 0.08f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.9f, 0.9f, 0.88f), 0.3f), new Vector3(0, 2.1f, 3.5f), new Vector3(0.015f, 3f, 0.015f), new Vector3(0, 0, 90f), false);
            var octo = Paint(new Color(0.85f, 0.55f, 0.6f), 0.5f);
            for (int o = 0; o < 6; o++)
            {
                var c0 = new Vector3(-2.5f + o * 1f, 2.05f, 3.5f);
                P(tr, PrimitiveType.Sphere, octo, c0 + new Vector3(0, 0.12f, 0), new Vector3(0.28f, 0.3f, 0.24f), default, false);
                for (int a = 0; a < 6; a++) P(tr, PrimitiveType.Cylinder, octo, c0 + new Vector3(-0.2f + a * 0.08f, -0.35f, (a % 2) * 0.08f - 0.04f), new Vector3(0.05f, 0.35f, 0.05f), new Vector3(0, 0, -10f + a * 4f), false);
            }
            // the old fisherman beating a fresh one on a flat rock to soften it
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(5f, 0.35f, 3.5f), new Vector3(1.2f, 0.7f, 0.9f));
            var old = Person(tr, "Idle_Loop", new Vector3(5f, 0, 2.6f), 0f);
            var beat = new GameObject("Octopus").transform; beat.SetParent(tr, false);
            P(beat, PrimitiveType.Sphere, octo, Vector3.zero, new Vector3(0.3f, 0.25f, 0.3f), default, false);
            for (int a = 0; a < 5; a++) P(beat, PrimitiveType.Cylinder, octo, new Vector3(-0.15f + a * 0.08f, -0.35f, 0), new Vector3(0.05f, 0.35f, 0.05f), default, false);
            float t = 0f;
            v.tick = dt => { t += dt; float k = Mathf.Abs(Mathf.Sin(t * 2.4f)); beat.localPosition = new Vector3(5f, 0.8f + k * 1.2f, 3.3f); beat.localRotation = Quaternion.Euler(k * 80f, 0, 0); };
            v.look = L(v, new Vector3(0, 1.4f, 2f)); v.view = 13f; SeaView(v);
        }

        void Boatyard()
        {
            if (!In(3, 6) || !CoastAny(out var shore, out var dir, 480f, -620f, 980f)) return;
            var v = V("J7 the caique on the slipway", 3, 6, () => (Day && Wd < 6) || TestAll, G(shore - dir * 4f), 500f); if (v == null || Crowded(v, 26f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            Paved(v, 9f);
            // the slipway down to the water, the new boat on it: keel, ribs like a whale's, planks going on one side
            var timber = StructureVisuals.Mat("rough_wood", 1.2f, new Color(1f, 0.85f, 0.62f));
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.1f, -5f + s * 2f), new Vector3(3.2f, 0.18f, 0.3f), default, false);      // the runners
            var boat = new GameObject("Caique").transform; boat.SetParent(tr, false); boat.localPosition = new Vector3(0, 0.6f, 0f);
            P(boat, PrimitiveType.Cube, timber, new Vector3(0, 0, 0), new Vector3(0.25f, 0.3f, 10f));      // the keel
            P(boat, PrimitiveType.Cube, timber, new Vector3(0, 1.2f, 5.1f), new Vector3(0.22f, 2.6f, 0.25f), new Vector3(-15f, 0, 0));      // the stem
            P(boat, PrimitiveType.Cube, timber, new Vector3(0, 1.1f, -5f), new Vector3(0.22f, 2.3f, 0.25f), new Vector3(12f, 0, 0));      // the sternpost
            for (int r = 0; r < 9; r++)
            {
                float z = -4f + r, w = 1.5f * Mathf.Sin((r + 0.5f) / 9f * Mathf.PI) + 0.3f;
                foreach (float s in new[] { -1f, 1f })
                {
                    P(boat, PrimitiveType.Cube, timber, new Vector3(s * w * 0.5f, 0.5f, z), new Vector3(0.12f, 1.1f, 0.12f), new Vector3(0, 0, -s * 40f), false);
                    P(boat, PrimitiveType.Cube, timber, new Vector3(s * w * 0.95f, 1.45f, z), new Vector3(0.12f, 1.1f, 0.12f), new Vector3(0, 0, -s * 12f), false);
                }
            }
            for (int pl = 0; pl < 4; pl++) P(boat, PrimitiveType.Cube, timber, new Vector3(1.0f + pl * 0.12f, 0.5f + pl * 0.4f, 0), new Vector3(0.05f, 0.38f, 8.5f - pl * 0.5f), new Vector3(0, 0, -40f + pl * 9f));      // the first planks
            // trestles, a steaming box for bending planks, shavings, the shipwright with his adze and his boy
            Smoke(tr, new Vector3(-4.5f, 1.2f, -2f), 2f, 0.5f, new Color(0.95f, 0.95f, 0.95f, 0.4f), 2.5f, 0.4f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-4.5f, 0.7f, -2f), new Vector3(0.7f, 0.6f, 4f));
            for (int sh = 0; sh < 20; sh++) P(tr, PrimitiveType.Sphere, Straw, new Vector3(-2.5f + (sh % 5) * 0.5f, 0.03f, -3.5f + (sh / 5) * 0.6f), new Vector3(0.25f, 0.04f, 0.15f), default, false);
            var wright = Person(tr, "Crouch_Idle_Loop", new Vector3(-1.6f, 0, 0.5f), 90f);
            if (wright != null) P(wright.transform, PrimitiveType.Cube, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(0.3f, 0.7f, 0.45f), new Vector3(0.1f, 0.04f, 0.3f), new Vector3(30f, 0, 0), false);
            Person(tr, "Walk_Carry_Loop", new Vector3(-3.5f, 0, 3f), 120f, true);
            Boat(tr, new Vector3(5f, 0, -2f), 20f, tribe.id + 2, 6f);      // a finished one waiting to be launched
            v.look = L(v, new Vector3(0, 1.3f, 0f)); v.view = 14f; SeaView(v);
        }

        void LampFishing()
        {
            if (!In(3, 7) || !CoastAny(out var shore, out var dir, -520f, 700f, -1050f)) return;
            var v = V("J8 lamp fishing at night", 3, 7, () => (Night && world.wind < 0.45f && !world.raining) || TestAll, G(shore), 800f); if (v == null || Crowded(v, 26f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            // small boats spread out on the dark sea, each with a bright lamp on a pole out over the water and its glow on the sea
            var lampC = era >= 6 ? new Color(1f, 0.97f, 0.9f) : new Color(1f, 0.82f, 0.5f);
            var lamp = GlowMat(lampC, 4f); var pool = GlowMat(lampC * 0.6f, 0.9f);
            var boats = new List<Transform>();
            for (int b = 0; b < 5; b++)
            {
                var at = new Vector3(-24f + b * 12f, Sea - v.at.y, 30f + (b % 2) * 14f + b * 3f);
                var bt = Boat(tr, at, 90f + b * 25f, b + tribe.id, 5f, false);
                P(bt, PrimitiveType.Cylinder, Wood, new Vector3(0.9f, 1.2f, 1.8f), new Vector3(0.05f, 0.9f, 0.05f), new Vector3(0, 0, -30f), false);
                P(bt, PrimitiveType.Sphere, lamp, new Vector3(1.6f, 1.9f, 1.8f), Vector3.one * 0.45f, default, false);
                P(bt, PrimitiveType.Cylinder, pool, new Vector3(1.6f, 0.05f, 1.8f), new Vector3(6f, 0.005f, 6f), default, false);      // its light spread on the water
                Person(bt, "Crouch_Idle_Loop", new Vector3(0.3f, 0.7f, 0.5f), 90f);
                boats.Add(bt);
            }
            float t = 0f;
            float sea0 = Sea - v.at.y;
            v.tick = dt => { t += dt; for (int b = 0; b < boats.Count; b++) { var p = boats[b].localPosition; p.y = sea0 + Mathf.Sin(t * 0.8f + b) * 0.1f; boats[b].localPosition = p; } };
            v.look = L(v, new Vector3(0, 1.5f, 38f)); v.view = 48f; v.low = true; SeaView(v);
        }

        void Trawler()
        {
            if (!In(6, 10) || !CoastAny(out var shore, out var dir, 620f, -460f, 1100f)) return;
            var v = V("J9 the trawler unloading", 6, 10, () => (H > 4f && H < 10f) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 30f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // the concrete quay, the steel trawler alongside: hull, wheelhouse, gantry at the stern, nets heaped
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, -0.5f + 0.3f, -1f), new Vector3(30f, 1.6f, 8f));
            var steel = Metal(new Color(0.18f, 0.32f, 0.5f)); var white = Paint(new Color(1.1f, 1.1f, 1.05f), 0.4f); var rust = Metal(new Color(0.55f, 0.25f, 0.12f));
            var boat = new GameObject("Trawler").transform; boat.SetParent(tr, false); boat.localPosition = new Vector3(0, sea, 6f);
            P(boat, PrimitiveType.Cube, steel, new Vector3(0, 0.6f, 0), new Vector3(20f, 3f, 6f));
            P(boat, PrimitiveType.Cube, rust, new Vector3(0, -0.6f, 0), new Vector3(20.1f, 0.6f, 6.05f), default, false);
            P(boat, PrimitiveType.Cube, white, new Vector3(4f, 3.6f, 0), new Vector3(5f, 3f, 4.5f));
            P(boat, PrimitiveType.Cube, Paint(new Color(0.1f, 0.12f, 0.15f), 0.9f), new Vector3(4f, 4.2f, -2.27f), new Vector3(4.6f, 0.9f, 0.05f), default, false);
            P(boat, PrimitiveType.Cylinder, white, new Vector3(4f, 6.2f, 0), new Vector3(0.2f, 1.2f, 0.2f), default, false);
            foreach (float z in new[] { -2.4f, 2.4f }) P(boat, PrimitiveType.Cube, Metal(new Color(0.9f, 0.55f, 0.1f)), new Vector3(-9f, 4f, z), new Vector3(0.35f, 6f, 0.35f), default, false);
            P(boat, PrimitiveType.Cube, Metal(new Color(0.9f, 0.55f, 0.1f)), new Vector3(-9f, 7f, 0), new Vector3(0.35f, 0.35f, 5.2f), default, false);
            P(boat, PrimitiveType.Sphere, Paint(new Color(0.2f, 0.5f, 0.45f), 0.3f), new Vector3(-6f, 2.3f, 0), new Vector3(4f, 1.2f, 3.5f), default, false);      // the nets
            // a crane on the quay lifting a crate of fish up out of the hold and down on the quay, over and over
            P(tr, PrimitiveType.Cube, Metal(new Color(0.95f, 0.75f, 0.1f)), new Vector3(-3f, 3.5f, 1f), new Vector3(0.6f, 7f, 0.6f));
            var jib = new GameObject("Jib").transform; jib.SetParent(tr, false); jib.localPosition = new Vector3(-3f, 7f, 1f);
            P(jib, PrimitiveType.Cube, Metal(new Color(0.95f, 0.75f, 0.1f)), new Vector3(0, 0, 3f), new Vector3(0.4f, 0.4f, 7f), default, false);
            var hook = new GameObject("Crate").transform; hook.SetParent(jib, false);
            P(hook, PrimitiveType.Cube, Paint(new Color(0.3f, 0.55f, 0.85f), 0.4f), new Vector3(0, -0.5f, 0), new Vector3(1.2f, 0.8f, 1f));
            P(hook, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(0, 1.5f, 0), new Vector3(0.03f, 1.5f, 0.03f), default, false);
            // crates stacked with ice, workers in orange oilskins, a forklift from the modern age
            for (int c = 0; c < 12; c++) P(tr, PrimitiveType.Cube, Paint(c % 2 == 0 ? new Color(0.3f, 0.55f, 0.85f) : new Color(1.1f, 1.1f, 1.1f), 0.4f), new Vector3(3f + (c % 4) * 1.3f, 0.9f + (c / 4) * 0.85f, -2.5f), new Vector3(1.2f, 0.8f, 1f));
            for (int w = 0; w < 4; w++) { var p = Person(tr, w == 0 ? "Walk_Carry_Loop" : w == 2 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-6f + w * 3f, 0.8f, -1.5f), w * 60f); if (p != null) Dress(p, Cloth(new Color(1.1f, 0.5f, 0.1f)), false); }
            if (era >= 7) { P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 0.75f, 0.1f), 0.5f), new Vector3(8f, 1.5f, -3f), new Vector3(1.4f, 1.4f, 2.2f)); P(tr, PrimitiveType.Cube, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(8f, 1.8f, -1.6f), new Vector3(0.1f, 2f, 0.1f), default, false); }
            var gulls = Gulls(tr, new Vector3(-4f, 10f, 5f), 12, 9f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                float cyc = Mathf.Repeat(t / 16f, 1f);
                // swing out over the hold, lower, lift, swing back, lower onto the quay
                float swing = cyc < 0.5f ? Mathf.SmoothStep(0f, 1f, cyc * 2f) : Mathf.SmoothStep(1f, 0f, (cyc - 0.5f) * 2f);
                jib.localRotation = Quaternion.Euler(0, 80f - swing * 80f, 0);
                float drop = Mathf.Abs(Mathf.Sin(cyc * Mathf.PI * 4f));
                hook.localPosition = new Vector3(0, -1.5f - drop * 3.5f, 5.5f);
                var bp = boat.localPosition; bp.y = sea + Mathf.Sin(t * 0.7f) * 0.15f; boat.localPosition = bp;
                gulls(dt);
            };
            v.look = L(v, new Vector3(0, 3f, 3f)); v.view = 30f; SeaView(v);
        }

        // ------------------------------------------------------------ children's games by age

        void Marbles()
        {
            var v = PlaceRetry("J10 marbles and knucklebones in the dust", 3, 6, () => (Day && Dry) || TestAll, 4f, 60f, 5f, 5f, 2.2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("clay_plaster", 2f, new Color(0.92f, 0.86f, 0.74f), 0.05f), new Vector3(1.2f, 0.03f, 0f), new Vector3(8f, 0.03f, 5.5f), default, false);      // the dusty patch
            // a ring scratched in the dust, marbles of coloured glass (clay ones in the old ages), the shooter kneeling to flick
            var line = Paint(new Color(0.35f, 0.3f, 0.25f), 0.1f);
            for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12f; P(tr, PrimitiveType.Cube, line, new Vector3(Mathf.Cos(a) * 1.2f, 0.01f, Mathf.Sin(a) * 1.2f), new Vector3(0.34f, 0.01f, 0.04f), new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0), false); }
            var marbles = new List<Transform>();
            for (int m = 0; m < 9; m++)
            {
                var c = era <= 3 ? new Color(0.75f, 0.55f, 0.4f) : Banner[m % Banner.Length] * 1.2f;
                marbles.Add(P(tr, PrimitiveType.Sphere, Paint(c, era <= 3 ? 0.2f : 0.95f), new Vector3(-0.5f + (m % 3) * 0.4f, 0.04f, -0.3f + (m / 3) * 0.35f), Vector3.one * 0.07f, default, false).transform);
            }
            var shooter = P(tr, PrimitiveType.Sphere, Paint(new Color(0.3f, 0.6f, 1f), 0.95f), new Vector3(0, 0.05f, -1.3f), Vector3.one * 0.09f, default, false).transform;
            Person(tr, "Kneeling_Loop", new Vector3(0, 0, -1.7f), 0f, true);
            for (int k = 0; k < 3; k++) Person(tr, k == 1 ? "Crouch_Idle_Loop" : "Idle_Loop", new Vector3(-1.8f + k * 1.8f, 0, 1.9f), 180f, true);
            // knucklebones: two girls sitting, five little bones, one tossed up and caught
            var bone = Paint(new Color(1.05f, 1f, 0.9f), 0.3f);
            for (int g = 0; g < 2; g++) Person(tr, "Sitting_Idle_Loop", new Vector3(3.2f + g * 1.1f, 0, -0.4f), g == 0 ? 90f : 270f, true);
            for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Cube, bone, new Vector3(3.6f + (b % 2) * 0.15f, 0.03f, -0.5f + b * 0.08f), new Vector3(0.05f, 0.04f, 0.07f), new Vector3(0, b * 40f, 0), false);
            var toss = P(tr, PrimitiveType.Cube, bone, new Vector3(3.75f, 0.5f, -0.4f), new Vector3(0.05f, 0.04f, 0.07f), default, false).transform;
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                float k = Mathf.Repeat(t / 3f, 1f);
                shooter.localPosition = new Vector3(0, 0.05f, Mathf.Lerp(-1.3f, -0.4f, Mathf.Clamp01(k * 2.5f)));
                if (k > 0.4f && k < 0.45f) marbles[(int)(t / 3f) % marbles.Count].localPosition += new Vector3(0.02f, 0, 0.05f);
                if (k > 0.98f) { foreach (var m in marbles) { var p = m.localPosition; p.x = Mathf.Clamp(p.x, -1f, 1f); p.z = Mathf.Clamp(p.z, -1f, 1f); m.localPosition = p; } }
                float tk = Mathf.Repeat(t * 0.9f, 1f); toss.localPosition = new Vector3(3.75f, 0.35f + Mathf.Sin(tk * Mathf.PI) * 0.6f, -0.4f); toss.Rotate(200f * dt, 90f * dt, 0);
            };
            v.look = L(v, new Vector3(1.2f, 0.5f, 0f)); v.view = 7f;
        }

        /// <summary>A bicycle of the age (with a child riding it): two wheels, a frame, handlebars.</summary>
        GameObject Bike(Transform parent, int colour, bool child)
        {
            var b = new GameObject("Bike"); b.transform.SetParent(parent, false);
            var frame = Metal(Banner[colour % Banner.Length] * 1.1f); var tyre = Paint(new Color(0.08f, 0.08f, 0.08f), 0.3f);
            float s = child ? 0.8f : 1f;
            foreach (float z in new[] { -0.5f * s, 0.5f * s }) P(b.transform, PrimitiveType.Cylinder, tyre, new Vector3(0, 0.33f * s, z), new Vector3(0.66f * s, 0.02f, 0.66f * s), new Vector3(0, 0, 90f), false);
            P(b.transform, PrimitiveType.Cube, frame, new Vector3(0, 0.55f * s, 0), new Vector3(0.05f, 0.05f, 0.9f * s), new Vector3(-8f, 0, 0), false);
            P(b.transform, PrimitiveType.Cube, frame, new Vector3(0, 0.5f * s, 0.35f * s), new Vector3(0.05f, 0.55f * s, 0.05f), new Vector3(15f, 0, 0), false);
            P(b.transform, PrimitiveType.Cube, frame, new Vector3(0, 0.82f * s, 0.42f * s), new Vector3(0.5f * s, 0.04f, 0.04f), default, false);      // handlebars
            var rider = Person(b.transform, "Sitting_Idle_Loop", new Vector3(0, 0.38f * s, -0.15f * s), 0f, child);
            return b;
        }

        void Bikes()
        {
            var v = V("J11 children on their bikes", 5, 10, () => (Dry && ((H > 15.2f && H < 19.5f) || (Wd == 6 && Day))) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(211); ClearPath(path);
            GameObject first = null;
            for (int i = 0; i < 6; i++)
            {
                var b = Bike(v.go.transform, i + tribe.id, i != 5);
                b.transform.SetParent(v.go.transform, true);
                Walk(b, path, 3.2f + (i % 3) * 0.5f, Lane - 0.6f, 0.55f - i * 0.008f);
                if (first == null) first = b;
            }
            // one still learning, a parent holding the saddle and running beside
            var learner = Bike(v.go.transform, 3, true); learner.transform.SetParent(v.go.transform, true); Walk(learner, path, 1.6f, Lane - 0.4f, 0.5f);
            var dad = Walker(v, "Jog_Fwd_Loop", path, 1.6f, 0.5f); if (dad != null) { var d = dad.GetComponent<Driver>(); if (d != null) d.lane = Lane + 0.3f; }
            if (first != null) LookAtWalker(v, first, 1f); v.view = 12f;
        }

        void SkateRamp()
        {
            var v = PlaceRetry("J12 the skate ramp, phones out", 7, 10, () => (Day || Dusk) && Dry || TestAll, 8f, 120f, 9f, 9f, 2f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            // a half-pipe of smooth concrete (curved sides built up from tilted slabs), coping along its top edges
            var concrete = Paint(new Color(0.82f, 0.82f, 0.8f), 0.35f); var coping = Metal(new Color(0.7f, 0.7f, 0.72f));
            P(tr, PrimitiveType.Cube, concrete, new Vector3(0, 0.05f, 0), new Vector3(5f, 0.1f, 6f));
            foreach (float s in new[] { -1f, 1f })
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = (k + 0.5f) / 6f * 90f * Mathf.Deg2Rad;
                    float x = 2.5f + Mathf.Sin(a) * 2f, y = 2f - Mathf.Cos(a) * 2f;
                    P(tr, PrimitiveType.Cube, concrete, new Vector3(s * x, y, 0), new Vector3(0.6f, 0.12f, 6f), new Vector3(0, 0, s * (k + 0.5f) * 15f));
                }
                P(tr, PrimitiveType.Cube, concrete, new Vector3(s * 5.6f, 1f, 0), new Vector3(1.2f, 2f, 6f));      // the deck under the top
                P(tr, PrimitiveType.Cylinder, coping, new Vector3(s * 4.55f, 2.05f, 0), new Vector3(0.08f, 3f, 0.08f), new Vector3(90f, 0, 0), false);
            }
            // bright paint on the sides, a speaker on the deck
            for (int g = 0; g < 5; g++) P(tr, PrimitiveType.Cube, Paint(Banner[g % Banner.Length] * 1.2f, 0.5f), new Vector3(-6.21f, 0.6f + (g % 2) * 0.6f, -2.2f + g * 1.1f), new Vector3(0.02f, 0.6f, 0.9f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.5f), new Vector3(5.4f, 2.3f, 2.3f), new Vector3(0.5f, 0.6f, 0.4f));
            // a skater riding up one side and the other
            var board = new GameObject("Skater").transform; board.SetParent(tr, false);
            P(board, PrimitiveType.Cube, Paint(new Color(0.85f, 0.2f, 0.15f), 0.5f), new Vector3(0, 0.08f, 0), new Vector3(0.8f, 0.03f, 0.22f), default, false);
            Person(board, "Idle_Loop", new Vector3(0, 0.1f, 0), 90f);
            // teens sitting along the deck edge with their phones lit, one filming
            var screen = GlowMat(new Color(0.75f, 0.85f, 1f), 1.6f);
            for (int k = 0; k < 5; k++)
            {
                var p = Person(tr, k == 2 ? "Idle_Loop" : "Sitting_Idle_Loop", new Vector3(k < 3 ? 5.4f : -5.4f, 2.05f, -2f + k * 1f), k < 3 ? 270f : 90f);
                if (p != null) P(p.transform, PrimitiveType.Cube, screen, new Vector3(0.05f, k == 2 ? 1.45f : 1.05f, 0.35f), new Vector3(0.08f, 0.15f, 0.01f), new Vector3(-20f, 0, 0), false);
            }
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                float u = Mathf.Sin(t * 1.3f);      // -1 … 1 across the pipe
                float x = u * 4.3f, ax = Mathf.Abs(x);
                float y = ax <= 2.5f ? 0.1f : 2f - Mathf.Sqrt(Mathf.Max(0f, 4f - (ax - 2.5f) * (ax - 2.5f))) + 0.1f;
                board.localPosition = new Vector3(x, y, 0);
                float tilt = ax <= 2.5f ? 0f : Mathf.Asin(Mathf.Clamp((ax - 2.5f) / 2f, -1f, 1f)) * Mathf.Rad2Deg * Mathf.Sign(x);
                board.localRotation = Quaternion.Euler(0, 0, tilt);
            };
            v.look = L(v, new Vector3(0, 1.2f, 0f)); v.view = 14f;
        }

        // ------------------------------------------------------------ onlookers who stop and look

        static readonly string[] Watched = { "46 ", "W5 ", "X4 ", "Y7 ", "Y9 ", "P8 ", "O2 ", "N9 ", "M1 ", "M2 ", "M4 ", "U7 ", "U8 ", "02 ", "24 " };
        public static int Onlookers, Watching;
        /// <summary>For the visual test: the onlookers put by each scene.</summary>
        public static readonly Dictionary<string, List<GameObject>> OnlookersOf = new Dictionary<string, List<GameObject>>();

        /// <summary>After a town's scenes are built: people on the pavement by every parade, procession, wedding, funeral
        /// and fire. They stroll about until it comes near, then stop and turn to watch it, and walk on once it has gone
        /// (from the Information age some hold up their phones).</summary>
        void AddOnlookers()
        {
            foreach (var v in vigs)
            {
                if (v == null || v.go == null) continue;
                bool hit = false; foreach (var w in Watched) if (v.name.StartsWith(w)) { hit = true; break; }
                if (!hit) continue;
                var drv = v.go.GetComponentInChildren<Driver>(true);
                var tr = v.go.transform;
                var crowd = new List<(GameObject go, Vector3 home, Vector3 side, bool watching, float ph)>();
                var screen = era >= 8 ? GlowMat(new Color(0.75f, 0.85f, 1f), 1.6f) : null;
                int n = 6;
                for (int k = 0; k < n; k++)
                {
                    Vector3 at, side;
                    if (drv != null && drv.points != null && drv.points.Count >= 2)
                    {
                        // along the route, on both pavements
                        // spread along the middle of the route by distance (a street of two points once stacked them all up)
                        var pts = drv.points; float total = 0f; for (int i = 1; i < pts.Count; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
                        float want = total * (0.5f + 0.08f * ((k / 2) - (n / 4f))), run = 0f; Vector3 pa = pts[0], pb = pts[1];
                        for (int i = 1; i < pts.Count; i++) { float L = Vector3.Distance(pts[i - 1], pts[i]); if (run + L >= want || i == pts.Count - 1) { pa = Vector3.Lerp(pts[i - 1], pts[i], L > 0.01f ? Mathf.Clamp01((want - run) / L) : 0f); pb = pts[i]; break; } run += L; }
                        var dir = pb - pa; if (dir.sqrMagnitude < 0.01f) dir = pts[pts.Count - 1] - pts[0]; dir.y = 0f; dir.Normalize();
                        side = Vector3.Cross(Vector3.up, dir) * (k % 2 == 0 ? 1f : -1f);
                        at = pa + side * (Lane + 2.4f) + dir * ((k % 2) * 1.3f);
                        at.y = Mathf.Max(pa.y, world.HeightAt(new Vec2(at.x, at.z)));
                    }
                    else
                    {
                        // round the front of a standing scene, a little way back
                        float a = (k - n * 0.5f) * 0.22f; var fwd = -tr.forward; var rgt = tr.right;
                        float rr = Mathf.Max(6f, v.view * 0.55f);
                        at = v.look + (fwd * Mathf.Cos(a) + rgt * Mathf.Sin(a)) * rr; at.y = world.HeightAt(new Vec2(at.x, at.z));
                        side = rgt;
                    }
                    float face = (drv == null ? Yaw(at, v.look) : Yaw(Vector3.zero, Vector3.Cross(side, Vector3.up))) - tr.eulerAngles.y;
                    var p = Person(tr, drv == null ? "Idle_Loop" : "Walk_Loop", tr.InverseTransformPoint(at), face, k % 4 == 3);
                    if (p == null) continue;
                    if (screen != null && k % 3 == 0) P(p.transform, PrimitiveType.Cube, screen, new Vector3(0.05f, 1.5f, 0.35f), new Vector3(0.08f, 0.15f, 0.01f), new Vector3(-10f, 0, 0), false);
                    crowd.Add((p, at, side, drv == null, k * 0.7f));
                    Onlookers++;
                }
                OnlookersOf[v.name] = crowd.ConvertAll(c => c.go);
                if (crowd.Count == 0) continue;
                var old = v.tick; float t = 0f;
                v.tick = dt =>
                {
                    old?.Invoke(dt); t += dt;
                    Vector3 focus = drv != null ? drv.transform.position : v.look;
                    for (int c = 0; c < crowd.Count; c++)
                    {
                        var (go, home, side, watching, ph) = crowd[c]; if (go == null) continue;
                        float d = (focus - go.transform.position).magnitude;
                        bool near = drv == null || d < 20f;
                        if (near != watching)
                        {
                            watching = near; if (near) Watching++;
                            if (cv != null) cv.PlayExtra(go, near ? (c % 3 == 1 ? "Idle_Talking_Loop" : "Idle_Loop") : "Walk_Loop", ph);
                            var ec = go.GetComponent<ExtraClip>(); if (ec != null) ec.clip = near ? "Idle_Loop" : "Walk_Loop";
                            crowd[c] = (go, home, side, watching, ph);
                            if (near) { var lk = focus - go.transform.position; lk.y = 0f; if (lk.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(lk); }      // they turn at once
                        }
                        Vector3 look;
                        if (watching) look = focus - go.transform.position;
                        else
                        {
                            // strolling a few metres up and down the pavement
                            var along = Vector3.Cross(side, Vector3.up).normalized;
                            float u = Mathf.Sin(t * 0.25f + ph);
                            go.transform.position = home + along * u * 4f;
                            look = along * Mathf.Sign(Mathf.Cos(t * 0.25f + ph));
                        }
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.LookRotation(look), Mathf.Clamp01(dt * 4f));
                    }
                };
            }
        }
    }
}
