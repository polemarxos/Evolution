using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-four: Easter and the spring feasts (dyeing the red eggs, the Epitaphios carried through the
    /// streets, the candles and firecrackers at the midnight Resurrection, lambs on spits on Easter Sunday, kites on Clean
    /// Monday); building a house by age (mud bricks drying and the hut going up, the stone house's roof party, the
    /// concrete frame with its mixer, whitewashing before Easter); and animals in town by age (the rag-and-bone
    /// cart, hens and the rooster in the yard, the vet's, the horse at the water trough).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round24Builders()
        {
            yield return RedEggs; yield return Epitaphios; yield return Resurrection; yield return EasterLambs; yield return CleanMonday;
            yield return MudBricks; yield return RoofParty; yield return ConcreteFrame; yield return Whitewashing;
            yield return RagAndBone; yield return HenYard; yield return VetClinic; yield return WaterTrough;
        }

        // the year has 360 days: Easter in mid-April falls on day 103 here, Clean Monday seven weeks before
        const int EasterDay = 103, CleanMondayDay = 54;
        static Material Concrete => StructureVisuals.Mat("clay_plaster", 2f, new Color(0.95f, 0.93f, 0.9f), 0.1f);

        /// <summary>A hen (or the rooster): a plump body, a little head with a red comb, a tail.</summary>
        Transform Hen(Transform parent, Vector3 local, float yaw, int seed, bool rooster = false)
        {
            var h = new GameObject(rooster ? "Rooster" : "Hen").transform; h.SetParent(parent, false); h.localPosition = local; h.localRotation = Quaternion.Euler(0, yaw, 0);
            Color[] coats = { new Color(0.75f, 0.42f, 0.2f), new Color(1.15f, 1.12f, 1.05f), new Color(0.25f, 0.2f, 0.18f), new Color(0.9f, 0.7f, 0.45f) };
            var body = Paint(rooster ? new Color(0.7f, 0.3f, 0.12f) : coats[seed % coats.Length], 0.3f); var red = Paint(new Color(1f, 0.15f, 0.12f), 0.4f);
            P(h, PrimitiveType.Sphere, body, new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.22f, 0.32f), default, false);
            P(h, PrimitiveType.Sphere, body, new Vector3(0, 0.36f, 0.13f), Vector3.one * 0.12f, default, false);
            P(h, PrimitiveType.Cube, red, new Vector3(0, 0.44f, 0.13f), new Vector3(0.02f, rooster ? 0.08f : 0.04f, 0.08f), default, false);
            P(h, PrimitiveType.Cube, Paint(new Color(1.05f, 0.8f, 0.2f), 0.4f), new Vector3(0, 0.35f, 0.2f), new Vector3(0.03f, 0.02f, 0.05f), default, false);
            P(h, PrimitiveType.Cube, rooster ? Paint(new Color(0.1f, 0.25f, 0.2f), 0.6f) : body, new Vector3(0, 0.3f, -0.16f), new Vector3(0.04f, rooster ? 0.3f : 0.14f, 0.12f), new Vector3(-30f, 0, 0), false);
            return h;
        }

        // ------------------------------------------------------------ Easter and the spring feasts

        void RedEggs()
        {
            var v = PlaceRetry("H1 dyeing the red eggs", 3, 10, () => (D >= EasterDay - 3 && D <= EasterDay - 2 && Day) || TestAll, 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // a kitchen table in the yard: the pot of red dye steaming, bowls of eggs, the dyed ones shining on a cloth, the tsoureki plaited
            Table(tr, new Vector3(0, 0, 0.5f), 2f, 1f, Wood, Wood, Cloth(new Color(1.1f, 1.08f, 1f)));
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(-0.5f, 0.95f, 0.5f), new Vector3(0.45f, 0.18f, 0.45f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.06f, 0.06f), 0.6f), new Vector3(-0.5f, 1.12f, 0.5f), new Vector3(0.4f, 0.01f, 0.4f), default, false);
            Smoke(tr, new Vector3(-0.5f, 1.2f, 0.5f), 2f, 0.3f, new Color(1f, 1f, 1f, 0.35f), 2f, 0.3f);
            var red = Paint(new Color(0.85f, 0.08f, 0.08f), 0.85f); var white = Paint(new Color(1.15f, 1.12f, 1.05f), 0.4f);
            for (int e = 0; e < 14; e++) P(tr, PrimitiveType.Sphere, red, new Vector3(0.2f + (e % 5) * 0.14f, 0.8f, 0.2f + (e / 5) * 0.16f), new Vector3(0.09f, 0.12f, 0.09f), default, false);
            for (int e = 0; e < 6; e++) P(tr, PrimitiveType.Sphere, white, new Vector3(-0.2f + (e % 3) * 0.12f, 0.82f, 0.85f + (e / 3) * 0.12f), new Vector3(0.09f, 0.12f, 0.09f), default, false);
            P(tr, PrimitiveType.Capsule, Paint(new Color(1f, 0.7f, 0.3f), 0.5f), new Vector3(0.6f, 0.86f, 0.85f), new Vector3(0.18f, 0.35f, 0.18f), new Vector3(0, 0, 90f), false);      // the tsoureki
            var gran = Person(tr, "Idle_Loop", new Vector3(-0.5f, 0, -0.2f), 0f); if (gran != null) Dress(gran, Cloth(new Color(0.12f, 0.12f, 0.14f)), true);
            Person(tr, "Idle_Loop", new Vector3(0.5f, 0, -0.2f), 0f, true); Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0, 0.4f), 270f, true);
            v.look = L(v, new Vector3(0, 0.9f, 0.5f)); v.view = 6f;
        }

        void Epitaphios()
        {
            var v = V("H2 the Epitaphios carried through the streets", 3, 10, () => (D == EasterDay - 2 && H > 20f && H < 22.5f) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(277); ClearPath(path);
            // the bier covered in flowers under its canopy, carried on four shoulders, the priest and the chanters, the people with candles behind
            var bier = Walker(v, "Walk_Formal_Loop", path, 0.5f, 0.55f);
            if (bier != null)
            {
                var flowers = new Color[] { new Color(1.1f, 0.25f, 0.3f), new Color(1.15f, 1.1f, 1.05f), new Color(1.1f, 0.6f, 0.75f), new Color(1.1f, 0.95f, 0.3f) };
                P(bier.transform, PrimitiveType.Cube, Wood, new Vector3(0, 1.3f, 1.4f), new Vector3(1.1f, 0.2f, 2f), default, false);
                for (int f = 0; f < 24; f++) P(bier.transform, PrimitiveType.Sphere, Paint(flowers[f % 4], 0.3f), new Vector3(-0.45f + (f % 4) * 0.3f, 1.5f, 0.6f + (f / 4) * 0.32f), Vector3.one * 0.22f, default, false);
                for (int c = 0; c < 4; c++) P(bier.transform, PrimitiveType.Cylinder, Wood, new Vector3(c % 2 == 0 ? -0.5f : 0.5f, 2f, c < 2 ? 0.5f : 2.3f), new Vector3(0.05f, 0.7f, 0.05f), default, false);
                P(bier.transform, PrimitiveType.Cube, Paint(new Color(1.1f, 0.85f, 0.35f), 0.6f), new Vector3(0, 2.75f, 1.4f), new Vector3(1.2f, 0.1f, 2.1f), default, false);      // the canopy
            }
            var flame = GlowMat(new Color(1f, 0.75f, 0.35f), 3f); var wax = Paint(new Color(1.1f, 1.08f, 1f), 0.3f);
            for (int i = 0; i < 14; i++)
            {
                var w = Walker(v, i < 3 ? "Walk_Formal_Loop" : "Walk_Loop", path, 0.5f, 0.55f - 0.006f - i * 0.004f, i % 5 == 4);
                if (w == null) continue;
                if (i == 0) Dress(w, Cloth(new Color(0.08f, 0.08f, 0.1f)), true);      // the priest
                P(w.transform, PrimitiveType.Cylinder, wax, new Vector3(0.2f, 1.0f, 0.3f), new Vector3(0.03f, 0.15f, 0.03f), default, false);
                P(w.transform, PrimitiveType.Sphere, flame, new Vector3(0.2f, 1.18f, 0.3f), new Vector3(0.04f, 0.07f, 0.04f), default, false);
            }
            if (bier != null) LookAtWalker(v, bier, 1.5f); v.view = 12f;
        }

        void Resurrection()
        {
            var v = PlaceRetry("H3 Christ is risen at midnight", 3, 10, () => (D == EasterDay - 1 && H > 23.3f) || (D == EasterDay && H < 1f) || TestAll, 6f, 80f, 11f, 11f, 2f); if (v == null) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // the church with its doors open and lit inside, the whole town in the yard with candles, firecrackers going off, the bell ringing
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 3f, 6f), new Vector3(7f, 6f, 8f));
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.75f, 0.45f, 0.3f), 0.4f), new Vector3(0, 6.2f, 6f), new Vector3(3.5f, 2.6f, 3.5f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(3.2f, 5f, 2.5f), new Vector3(1.4f, 10f, 1.4f));      // the bell tower
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.82f, 0.5f), 2f), new Vector3(0, 1.4f, 1.98f), new Vector3(1.6f, 2.6f, 0.02f), default, false);      // the open doors, lit
            var flame = GlowMat(new Color(1f, 0.75f, 0.35f), 3f); var wax = Paint(new Color(1.1f, 1.08f, 1f), 0.3f);
            for (int p = 0; p < 24; p++)
            {
                float a = (p % 8) / 8f * Mathf.PI - Mathf.PI, r = 2.5f + (p / 8) * 1.4f;
                var at = new Vector3(Mathf.Cos(a) * r * 1.5f, 0, 1f + Mathf.Sin(a) * r);
                var w = Person(tr, p % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", at, Yaw(at, new Vector3(0, 0, 2f)), p % 6 == 5);
                if (w == null) continue;
                P(w.transform, PrimitiveType.Cylinder, wax, new Vector3(0.2f, 1.0f, 0.3f), new Vector3(0.03f, 0.15f, 0.03f), default, false);
                P(w.transform, PrimitiveType.Sphere, flame, new Vector3(0.2f, 1.18f, 0.3f), new Vector3(0.04f, 0.07f, 0.04f), default, false);
            }
            // firecrackers: sparks flashing here and there on the ground
            var spark = GlowMat(new Color(1f, 0.9f, 0.6f), 5f); var bangs = new List<Transform>();
            for (int b = 0; b < 5; b++) bangs.Add(P(tr, PrimitiveType.Sphere, spark, Vector3.zero, Vector3.one * 0.35f, default, false).transform);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int b = 0; b < bangs.Count; b++) { float u = Mathf.Repeat(t * 0.8f + b * 0.37f, 1f); bangs[b].localScale = Vector3.one * (u < 0.15f ? 0.2f + u * 4f : 0.001f); bangs[b].localPosition = new Vector3(-5f + ((b * 53 + (int)(t * 0.8f + b * 0.37f) * 17) % 10), 0.3f, -3f + ((b * 31 + (int)(t * 0.8f)) % 5)); }
            };
            v.look = L(v, new Vector3(0, 2f, 2f)); v.view = 16f;
        }

        void EasterLambs()
        {
            var v = PlaceRetry("H4 lambs on the spit on Easter Sunday", 3, 10, () => (D == EasterDay && H > 9f && H < 19f) || TestAll, 8f, 120f, 10f, 10f, 2f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            // three spits turning over long trenches of coals, men taking turns, a table of red eggs being cracked, music and a dance
            var spits = new List<Transform>();
            for (int s = 0; s < 3; s++)
            {
                var c = new Vector3(-4f + s * 4f, 0, 1.5f);
                P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.1f, 0.08f), 0.3f), c + new Vector3(0, 0.1f, 0), new Vector3(1.6f, 0.2f, 0.6f));
                Fire(tr, c + new Vector3(0, 0.2f, 0), 0.5f);
                foreach (float x in new[] { -0.9f, 0.9f }) P(tr, PrimitiveType.Cube, Metal(new Color(0.3f, 0.3f, 0.32f)), c + new Vector3(x, 0.45f, 0), new Vector3(0.06f, 0.9f, 0.06f), default, false);
                var sp = new GameObject("Spit").transform; sp.SetParent(tr, false); sp.localPosition = c + new Vector3(0, 0.85f, 0);
                P(sp, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), Vector3.zero, new Vector3(0.05f, 1.1f, 0.05f), new Vector3(0, 0, 90f), false);
                P(sp, PrimitiveType.Sphere, Paint(new Color(0.75f, 0.45f, 0.24f), 0.6f), Vector3.zero, new Vector3(1.2f, 0.42f, 0.5f));
                spits.Add(sp);
                Person(tr, s == 1 ? "Sitting_Idle_Loop" : "Idle_Loop", c + new Vector3(1.2f, 0, -0.2f), 270f);
            }
            Table(tr, new Vector3(0, 0, -2f), 4f, 1f, Planks, Wood, Cloth(new Color(1.1f, 1.08f, 1f)));
            var red = Paint(new Color(0.85f, 0.08f, 0.08f), 0.85f);
            for (int e = 0; e < 10; e++) P(tr, PrimitiveType.Sphere, red, new Vector3(-1.6f + e * 0.35f, 0.8f, -2f), new Vector3(0.09f, 0.12f, 0.09f), default, false);
            for (int p = 0; p < 6; p++) Person(tr, p % 2 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-1.6f + p * 0.65f, 0, -2.75f), 0f, p == 3);
            var ring = new GameObject("Dancers").transform; ring.SetParent(tr, false); ring.localPosition = new Vector3(5.5f, 0, -2.5f);
            for (int d = 0; d < 6; d++) { float a = d * Mathf.PI / 3f; Person(ring, "Dance_Loop", new Vector3(Mathf.Cos(a) * 1.6f, 0, Mathf.Sin(a) * 1.6f), -a * Mathf.Rad2Deg); }
            v.tick = dt => { foreach (var sp in spits) sp.Rotate(Vector3.right, 45f * dt, Space.Self); ring.Rotate(0, 20f * dt, 0, Space.Self); };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 15f;
        }

        void CleanMonday()
        {
            var v = PlaceRetry("H5 kites on Clean Monday", 3, 10, () => (D == CleanMondayDay && H > 10f && H < 17.5f) || TestAll, 40f, 240f, 12f, 12f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // families on a hillside with blankets, lagana bread, olives and halva, and the sky full of hexagonal kites with long tails
            for (int b = 0; b < 4; b++)
            {
                var c = new Vector3(-6f + b * 4f, 0, -1f + (b % 2) * 2f);
                P(tr, PrimitiveType.Cube, Cloth(Banner[b % Banner.Length]), c + new Vector3(0, 0.02f, 0), new Vector3(2f, 0.02f, 1.5f), default, false);
                P(tr, PrimitiveType.Cube, Paint(new Color(1f, 0.82f, 0.55f), 0.3f), c + new Vector3(0, 0.06f, 0), new Vector3(0.6f, 0.05f, 0.3f), default, false);      // the lagana
                for (int p = 0; p < 2; p++) Person(tr, "Sitting_Idle_Loop", c + new Vector3(p == 0 ? -0.7f : 0.7f, 0, -0.5f), p == 0 ? 60f : -60f);
            }
            var kites = new List<Transform>(); var flyers = new List<Vector3>();
            for (int k = 0; k < 6; k++)
            {
                var hand = new Vector3(-5f + k * 2f, 1.1f, 3f);
                Person(tr, "Idle_Loop", hand + new Vector3(0, -1.1f, 0), 20f, k % 2 == 0);
                var kt = new GameObject("Kite").transform; kt.SetParent(tr, false);
                P(kt, PrimitiveType.Cylinder, Paint(Banner[(k + 2) % Banner.Length] * 1.2f, 0.4f), Vector3.zero, new Vector3(1.2f, 0.01f, 1.2f), new Vector3(80f, 0, 0), false);
                for (int tl = 0; tl < 5; tl++) P(kt, PrimitiveType.Cube, Cloth(Banner[tl % Banner.Length]), new Vector3(0, -0.8f - tl * 0.55f, 0.1f), new Vector3(0.12f, 0.3f, 0.02f), new Vector3(0, 0, tl * 20f), false);
                kites.Add(kt); flyers.Add(hand);
            }
            var lines = new List<Transform>(); var lineM = Paint(new Color(1.1f, 1.1f, 1.05f), 0.2f);
            for (int k = 0; k < kites.Count; k++) lines.Add(P(tr, PrimitiveType.Cube, lineM, Vector3.zero, Vector3.one, default, false).transform);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int k = 0; k < kites.Count; k++)
                {
                    var top = flyers[k] + new Vector3(Mathf.Sin(t * 0.5f + k) * 2f, 12f + k * 1.5f + Mathf.Sin(t * 0.8f + k * 2f) * 1.2f, 10f + k);
                    kites[k].localPosition = top; kites[k].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f + k) * 15f);
                    var mid = (top + flyers[k]) * 0.5f; lines[k].localPosition = mid; lines[k].localRotation = Quaternion.LookRotation(top - flyers[k]); lines[k].localScale = new Vector3(0.01f, 0.01f, (top - flyers[k]).magnitude);
                }
            };
            v.look = L(v, new Vector3(0, 4f, 4f)); v.view = 20f;
        }

        // ------------------------------------------------------------ building a house by age

        void MudBricks()
        {
            var v = PlaceRetry("H6 mud bricks drying and the walls going up", 2, 4, () => (Day && Dry && !Winter) || TestAll, 20f, 160f, 8f, 8f, 2f); if (v == null) return;
            Paved(v, 8f); FaceFront(v); var tr = v.go.transform;
            // a pit of mud and straw trodden by a man, the wooden mould, rows of bricks drying in the sun, the new walls half up
            var mud = StructureVisuals.Mat("clay_plaster", 2f, new Color(0.75f, 0.55f, 0.38f), 0.2f);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.45f, 0.32f, 0.22f), 0.6f), new Vector3(-3.5f, 0.02f, -1f), new Vector3(2.4f, 0.03f, 2.4f), default, false);
            var treader = Person(tr, "Walk_Loop", new Vector3(-3.5f, 0, -1f), 0f);
            for (int r = 0; r < 4; r++) for (int b = 0; b < 8; b++) P(tr, PrimitiveType.Cube, mud, new Vector3(-1f + b * 0.5f, 0.06f, -2.5f + r * 0.5f), new Vector3(0.36f, 0.12f, 0.24f), default, false);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-1.5f, 0.08f, -0.2f), new Vector3(0.45f, 0.14f, 0.32f), default, false);      // the mould
            Person(tr, "Kneeling_Loop", new Vector3(-1.5f, 0, 0.3f), 180f);
            // the walls: courses of bricks, higher on one side, a doorway
            for (int c = 0; c < 8; c++)
                for (int k = 0; k < 10; k++)
                {
                    if (c > 5 && k > 5) continue;
                    if (k >= 4 && k <= 5 && c < 5) continue;      // the doorway
                    P(tr, PrimitiveType.Cube, mud, new Vector3(0.5f + k * 0.42f, 0.1f + c * 0.2f, 2.2f + (c % 2) * 0.02f), new Vector3(0.4f, 0.18f, 0.3f));
                }
            for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Cube, mud, new Vector3(0.5f, 0.1f + k * 0.2f, 1.2f + (k % 3) * 0.3f), new Vector3(0.3f, 0.18f, 0.4f));
            Person(tr, "Walk_Carry_Loop", new Vector3(2.5f, 0, 1.2f), 200f);
            float t = 0f;
            v.tick = dt => { t += dt; if (treader != null) { treader.transform.localPosition = new Vector3(-3.5f + Mathf.Cos(t * 0.6f) * 0.7f, 0, -1f + Mathf.Sin(t * 0.6f) * 0.7f); treader.transform.localRotation = Quaternion.Euler(0, -t * 0.6f * Mathf.Rad2Deg, 0); } };
            v.look = L(v, new Vector3(0, 0.7f, 0.3f)); v.view = 10f;
        }

        void RoofParty()
        {
            var v = PlaceRetry("H7 the roof party on the new house", 3, 7, () => (Day && Dry && Wd == 5) || TestAll, 20f, 160f, 9f, 9f, 2f); if (v == null || !Footprint(v, 5f, 5f)) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            // the new house finished up to its roof timbers, a flag and an olive branch tied to the ridge, the builders below round a table with wine, the owner pouring
            var wall = era <= 3 ? Stone : Brick;
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 1.5f, 2.5f), new Vector3(6f, 3f, 0.35f));
            foreach (float x in new[] { -3f, 3f }) P(tr, PrimitiveType.Cube, wall, new Vector3(x, 1.5f, 4.5f), new Vector3(0.35f, 3f, 4f));
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 1.5f, 6.5f), new Vector3(6f, 3f, 0.35f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.08f, 0.07f, 0.06f), 0.1f), new Vector3(0, 1f, 2.31f), new Vector3(1f, 2f, 0.02f), default, false);      // the door opening
            for (int r = 0; r < 7; r++)
                foreach (float s in new[] { -1f, 1f })
                    P(tr, PrimitiveType.Cube, Wood, new Vector3(s * 1.6f, 4f, 2.5f + r * 0.66f), new Vector3(3.6f, 0.12f, 0.1f), new Vector3(0, 0, -s * 32f), false);      // the rafters
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 4.95f, 4.5f), new Vector3(0.14f, 0.14f, 4.4f), default, false);      // the ridge
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 5.7f, 4.5f), new Vector3(0.04f, 0.7f, 0.04f), default, false);
            var flag = P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.55f, 1.1f), 0.3f), new Vector3(0.35f, 6.15f, 4.5f), new Vector3(0.7f, 0.45f, 0.02f), default, false).transform;
            P(tr, PrimitiveType.Sphere, LeafMat, new Vector3(0, 5.1f, 2.3f), new Vector3(0.6f, 0.4f, 0.3f), default, false);      // the olive branch
            Table(tr, new Vector3(0, 0, -1.2f), 2.4f, 1f, Planks, Wood);
            for (int p = 0; p < 5; p++) Person(tr, p == 2 ? "Idle_Loop" : "Sitting_Talking_Loop", new Vector3(-1f + p * 0.5f, 0, p == 2 ? -0.4f : -2f), p == 2 ? 180f : 0f);
            for (int g = 0; g < 4; g++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.7f, 0.15f, 0.2f), 0.7f), new Vector3(-0.9f + g * 0.6f, 0.82f, -1.2f), new Vector3(0.06f, 0.07f, 0.06f), default, false);
            float t = 0f; v.tick = dt => { t += dt; flag.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3f) * 12f, 0); };
            v.look = L(v, new Vector3(0, 2.2f, 2f)); v.view = 14f;
        }

        void ConcreteFrame()
        {
            var v = PlaceRetry("H8 the concrete frame going up", 6, 10, () => (Day && Wd < 5) || TestAll, 20f, 180f, 11f, 11f, 2f); if (v == null || !Footprint(v, 7f, 6f)) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // two floors of slab on columns with rebar sticking up for the next, a floor being poured (the pump's boom over it), the mixer lorry turning, bricks stacked
            for (int f = 0; f < 2; f++)
            {
                P(tr, PrimitiveType.Cube, Concrete, new Vector3(0, 3f + f * 3f, 3f), new Vector3(10f, 0.25f, 7f));
                for (int c = 0; c < 9; c++) P(tr, PrimitiveType.Cube, Concrete, new Vector3(-4.6f + (c % 3) * 4.6f, 1.5f + f * 3f, -0.2f + (c / 3) * 3.2f), new Vector3(0.35f, 3f, 0.35f));
            }
            var steel = Metal(new Color(0.45f, 0.3f, 0.2f));
            for (int c = 0; c < 9; c++) for (int r = 0; r < 4; r++) P(tr, PrimitiveType.Cube, steel, new Vector3(-4.6f + (c % 3) * 4.6f + (r % 2 - 0.5f) * 0.2f, 6.9f, -0.2f + (c / 3) * 3.2f + (r / 2 - 0.5f) * 0.2f), new Vector3(0.03f, 1.6f, 0.03f), default, false);      // rebar
            for (int w = 0; w < 6; w++) P(tr, PrimitiveType.Cube, Brick, new Vector3(-4f + w * 1.6f, 0.5f, 6.4f), new Vector3(1.4f, 1f, 0.2f));      // the brick infill starting
            // the mixer lorry with its drum turning, the pump's boom reaching up
            var truck = new GameObject("Mixer").transform; truck.SetParent(tr, false); truck.localPosition = new Vector3(8f, 0, 0); truck.localRotation = Quaternion.Euler(0, 90f, 0);
            P(truck, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1f), 0.5f), new Vector3(0, 1.3f, 2.6f), new Vector3(2.4f, 2f, 1.8f));
            P(truck, PrimitiveType.Cube, Metal(new Color(0.25f, 0.25f, 0.27f)), new Vector3(0, 0.6f, 0), new Vector3(2.3f, 0.4f, 7f));
            var drum = new GameObject("Drum").transform; drum.SetParent(truck, false); drum.localPosition = new Vector3(0, 2f, -0.8f); drum.localRotation = Quaternion.Euler(-12f, 0, 0);
            P(drum, PrimitiveType.Capsule, Paint(new Color(1.05f, 0.6f, 0.15f), 0.5f), Vector3.zero, new Vector3(2f, 2.2f, 2f), new Vector3(90f, 0, 0));
            P(drum, PrimitiveType.Cube, Paint(new Color(0.2f, 0.2f, 0.22f), 0.4f), new Vector3(0, 1f, 0), new Vector3(0.15f, 0.08f, 3.5f), default, false);      // the blade stripe that shows it turning
            foreach (float z in new[] { -2.5f, -1.2f, 2.5f }) foreach (float x in new[] { -1.1f, 1.1f }) P(truck, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.3f), new Vector3(x, 0.5f, z), new Vector3(1f, 0.15f, 1f), new Vector3(0, 0, 90f), false);
            var boom = new GameObject("Boom").transform; boom.SetParent(tr, false); boom.localPosition = new Vector3(6.5f, 3f, -2f);
            P(boom, PrimitiveType.Cube, Paint(new Color(1.05f, 0.85f, 0.15f), 0.5f), new Vector3(0, 0, 4f), new Vector3(0.35f, 0.35f, 8f), default, false);
            for (int k = 0; k < 4; k++) Person(tr, k == 0 ? "Fixing_Kneeling" : k == 1 ? "Walk_Carry_Loop" : "Idle_Loop", new Vector3(-3f + k * 1.8f, 6.15f, 2f + (k % 2)), k * 80f);      // on the top slab
            Person(tr, "Idle_FoldArms_Loop", new Vector3(5f, 0, -3f), 300f);
            float t = 0f;
            v.tick = dt => { t += dt; drum.Rotate(0, 0, 60f * dt, Space.Self); boom.localRotation = Quaternion.Euler(-28f + Mathf.Sin(t * 0.3f) * 4f, -90f + Mathf.Sin(t * 0.2f) * 20f, 0); };
            v.look = L(v, new Vector3(0, 3.5f, 2f)); v.view = 20f;
        }

        void Whitewashing()
        {
            var v = PlaceRetry("H9 whitewashing the house before Easter", 2, 8, () => ((D >= EasterDay - 10 && D < EasterDay) && Day && Dry) || TestAll, 8f, 120f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // a little house half old and grey, half fresh white; a man on a ladder with a long brush, a woman doing the yard stones in white lines, a bucket of lime
            var old = StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.78f, 0.74f, 0.68f), 0.1f, "Building", 0.8f);
            P(tr, PrimitiveType.Cube, old, new Vector3(-1.5f, 1.5f, 2f), new Vector3(3f, 3f, 3f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(1.5f, 1.5f, 2f), new Vector3(3f, 3f, 3f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 3.15f, 2f), new Vector3(6.4f, 0.3f, 3.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.4f, 0.85f), 0.5f), new Vector3(1.5f, 1f, 0.49f), new Vector3(0.9f, 2f, 0.03f), default, false);      // the fresh blue door
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.4f, 0.85f), 0.5f), new Vector3(-1.5f, 1.8f, 0.49f), new Vector3(0.8f, 0.8f, 0.03f), default, false);      // a shutter
            // the ladder and the whitewasher with his long brush working along the wet edge
            for (int r = 0; r < 2; r++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-0.3f + r * 0.5f, 1.4f, 0.2f), new Vector3(0.04f, 1.45f, 0.04f), new Vector3(-12f, 0, 0), false);
            for (int k = 0; k < 7; k++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-0.05f, 0.3f + k * 0.38f, 0.2f - k * 0.08f + 0.3f), new Vector3(0.03f, 0.25f, 0.03f), new Vector3(0, 0, 90f), false);
            var man = Person(tr, "Idle_Loop", new Vector3(-0.05f, 1.2f, -0.05f), 0f);
            var brush = new GameObject("Brush").transform; brush.SetParent(tr, false); brush.localPosition = new Vector3(0.2f, 2.6f, 0.35f);
            P(brush, PrimitiveType.Cylinder, Wood, new Vector3(0, -0.5f, -0.1f), new Vector3(0.03f, 0.55f, 0.03f), new Vector3(-20f, 0, 0), false);
            P(brush, PrimitiveType.Cube, Whitewash, Vector3.zero, new Vector3(0.25f, 0.12f, 0.08f), default, false);
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(0.9f, 0.2f, 0f), new Vector3(0.35f, 0.2f, 0.35f));
            P(tr, PrimitiveType.Cylinder, Whitewash, new Vector3(0.9f, 0.41f, 0f), new Vector3(0.3f, 0.01f, 0.3f), default, false);
            // the yard: grey flagstones with their joints being lined in white, pots of geraniums whitewashed too
            for (int f = 0; f < 12; f++) P(tr, PrimitiveType.Cube, Stone, new Vector3(-2.5f + (f % 4) * 1.3f, 0.03f, -1f - (f / 4) * 1f), new Vector3(1.2f, 0.05f, 0.9f), default, false);
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(-1.85f + l * 1.3f, 0.06f, -2f), new Vector3(0.08f, 0.01f, 3f), default, false);
            var wife = Person(tr, "Crouch_Idle_Loop", new Vector3(1.5f, 0, -2.2f), 270f); if (wife != null && era <= 5) Dress(wife, Cloth(new Color(0.15f, 0.15f, 0.2f)), true);
            for (int g = 0; g < 3; g++) { P(tr, PrimitiveType.Cylinder, Whitewash, new Vector3(3.2f, 0.2f, 0.5f - g * 0.8f), new Vector3(0.35f, 0.2f, 0.35f)); P(tr, PrimitiveType.Sphere, Paint(new Color(1.1f, 0.2f, 0.25f), 0.3f), new Vector3(3.2f, 0.5f, 0.5f - g * 0.8f), new Vector3(0.4f, 0.3f, 0.4f), default, false); }
            float t = 0f; v.tick = dt => { t += dt; brush.localPosition = new Vector3(0.2f + Mathf.Sin(t * 2f) * 0.35f, 2.6f + Mathf.Cos(t * 1.1f) * 0.25f, 0.35f); };
            v.look = L(v, new Vector3(0, 1.4f, 1f)); v.view = 10f;
        }

        // ------------------------------------------------------------ animals in town by age

        void RagAndBone()
        {
            var v = V("H10 the rag-and-bone cart", 5, 7, () => (Day && Wd < 6) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(301); ClearPath(path);
            // a cart piled with old things (a bedstead, a stove, sacks, a gramophone horn) pulled by a tired horse, the man walking beside calling out
            var cart = new GameObject("Cart"); cart.transform.SetParent(v.go.transform, false);
            var horse = Horse(cart.transform, new Vector3(0, 0, 2.6f), 0f, 881, "Walk");
            P(cart.transform, PrimitiveType.Cube, Planks, new Vector3(0, 0.9f, 0), new Vector3(1.6f, 0.15f, 2.6f));
            foreach (float s in new[] { -0.85f, 0.85f }) P(cart.transform, PrimitiveType.Cylinder, Wood, new Vector3(s, 0.55f, -0.3f), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90f), false);
            P(cart.transform, PrimitiveType.Cube, Metal(new Color(0.2f, 0.2f, 0.22f)), new Vector3(0, 1.4f, -0.6f), new Vector3(0.6f, 0.8f, 0.6f));      // an old stove
            P(cart.transform, PrimitiveType.Cube, Metal(new Color(0.45f, 0.4f, 0.35f)), new Vector3(0.2f, 1.5f, 0.6f), new Vector3(1.3f, 0.9f, 0.05f), new Vector3(0, 0, 10f), false);      // the bedstead
            for (int s = 0; s < 3; s++) P(cart.transform, PrimitiveType.Sphere, Cloth(new Color(0.75f, 0.65f, 0.5f)), new Vector3(-0.5f + s * 0.4f, 1.25f, 0.2f), new Vector3(0.45f, 0.4f, 0.5f));
            P(cart.transform, PrimitiveType.Cylinder, Metal(new Color(1.05f, 0.82f, 0.4f)), new Vector3(-0.5f, 1.8f, -0.4f), new Vector3(0.3f, 0.2f, 0.3f), new Vector3(40f, 0, 0), false);      // a gramophone horn
            Walk(cart, path, 1.1f, Lane * 0.3f, 0.5f);
            var man = Walker(v, "Walk_Loop", path, 1.1f, 0.5f + 0.002f); if (man != null) { var d = man.GetComponent<Driver>(); if (d != null) d.lane = Lane + 0.6f; P(man.transform, PrimitiveType.Cylinder, Cloth(new Color(0.3f, 0.25f, 0.2f)), new Vector3(0, 1.75f, 0), new Vector3(0.3f, 0.08f, 0.3f), default, false); }
            Beast(v.go.transform, "dog", Vector3.zero, 0f, 0.6f, new Color(0.7f, 0.6f, 0.45f), "Walk");
            LookAtWalker(v, cart, 1.5f); v.view = 12f;
        }

        void HenYard()
        {
            var v = PlaceRetry("H11 hens and the rooster in the yard", 2, 7, () => Day || TestAll, 6f, 90f, 6f, 6f, 2f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // a wire-fenced run with a little wooden henhouse, hens pecking round the woman scattering grain, the rooster up on the wall, a cat watching
            P(tr, PrimitiveType.Cube, Planks, new Vector3(2.5f, 0.6f, 2f), new Vector3(1.6f, 1.2f, 1.2f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(2.5f, 1.3f, 2f), new Vector3(1.9f, 0.1f, 1.5f), new Vector3(0, 0, 10f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(2.1f, 0.35f, 1.35f), new Vector3(0.1f, 0.05f, 0.5f), new Vector3(20f, 0, 0), false);      // the ramp
            var wire = Paint(new Color(0.75f, 0.75f, 0.78f), 0.5f);
            for (int k = 0; k < 14; k++) { float a = k / 14f * Mathf.PI * 2f; P(tr, PrimitiveType.Cylinder, Wood, new Vector3(Mathf.Cos(a) * 4f, 0.5f, Mathf.Sin(a) * 3.2f), new Vector3(0.05f, 0.5f, 0.05f), default, false); }
            P(tr, PrimitiveType.Cube, Stone, new Vector3(-3f, 0.6f, 3.2f), new Vector3(4f, 1.2f, 0.5f));      // the yard wall
            var hens = new List<Transform>();
            for (int h = 0; h < 9; h++) hens.Add(Hen(tr, new Vector3(Mathf.Cos(h * 2.3f) * 1.8f, 0, Mathf.Sin(h * 2.3f) * 1.4f), h * 40f, h + tribe.id));
            var rooster = Hen(tr, new Vector3(-3f, 1.2f, 3.2f), 180f, 0, true);
            var wife = Person(tr, "Idle_Loop", new Vector3(0, 0, 0), 30f); if (wife != null && era <= 5) Dress(wife, Cloth(new Color(0.15f, 0.15f, 0.2f)), true);
            for (int g = 0; g < 20; g++) P(tr, PrimitiveType.Sphere, Paint(new Color(1f, 0.85f, 0.45f), 0.2f), new Vector3(Mathf.Cos(g * 1.7f) * (0.5f + g * 0.06f), 0.02f, Mathf.Sin(g * 1.7f) * (0.5f + g * 0.05f)), Vector3.one * 0.04f, default, false);      // grain
            for (int e = 0; e < 3; e++) P(tr, PrimitiveType.Sphere, Paint(new Color(1.1f, 1f, 0.85f), 0.4f), new Vector3(2.2f + e * 0.15f, 0.05f, 1.2f), new Vector3(0.06f, 0.08f, 0.06f), default, false);      // eggs in the straw
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int h = 0; h < hens.Count; h++)
                {
                    var hd = hens[h].GetChild(1); float peck = Mathf.Max(0f, Mathf.Sin(t * 3f + h * 1.7f));
                    hd.localPosition = new Vector3(0, 0.36f - peck * 0.18f, 0.13f + peck * 0.08f);
                    hens[h].localRotation = Quaternion.Euler(0, h * 40f + Mathf.Sin(t * 0.4f + h) * 50f, 0);
                }
                rooster.localScale = Vector3.one * (1f + Mathf.Max(0f, Mathf.Sin(t * 0.5f)) * 0.08f);
            };
            v.look = L(v, new Vector3(0, 0.6f, 0.5f)); v.view = 8f;
        }

        void VetClinic()
        {
            var v = PlaceRetry("H12 at the vet's", 6, 10, () => (Day && Wd < 6) || TestAll, 8f, 100f, 7f, 7f, 2f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            // a surgery cut open: the vet in green listening to a dog on the steel table, its owner holding it, a waiting room with a cat in a basket, a parrot, a boy with a rabbit
            P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.95f, 0.95f), 0.5f), new Vector3(0, 0.05f, 0), new Vector3(8f, 0.1f, 5f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.9f, 0.88f), 0.3f), new Vector3(0, 1.5f, 2.5f), new Vector3(8f, 3f, 0.2f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.9f, 0.88f), 0.3f), new Vector3(0, 1.5f, 0.5f), new Vector3(0.15f, 3f, 4f));      // the wall between the rooms
            P(tr, PrimitiveType.Cube, Metal(new Color(0.8f, 0.82f, 0.85f)), new Vector3(2f, 0.85f, 1f), new Vector3(1.2f, 0.06f, 0.7f));
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(2f, 0.42f, 1f), new Vector3(0.12f, 0.42f, 0.12f), default, false);
            Beast(tr, "dog", new Vector3(2f, 0.9f, 1f), 90f, 0.7f, new Color(0.85f, 0.65f, 0.4f));
            var vet = Person(tr, "Idle_Loop", new Vector3(2f, 0.1f, 1.7f), 180f); if (vet != null) Dress(vet, Cloth(new Color(0.35f, 0.65f, 0.55f)), false);
            Person(tr, "Idle_Loop", new Vector3(3f, 0.1f, 0.5f), 270f);
            for (int s = 0; s < 3; s++) Person(tr, "Sitting_Idle_Loop", new Vector3(-3.2f + s * 1f, 0.1f, 1.8f), 180f, s == 2);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2.2f, 0.45f, 1.6f), new Vector3(2.8f, 0.08f, 0.5f), default, false);      // the bench
            var basket = P(tr, PrimitiveType.Cube, StructureVisuals.Mat("rough_wood", 2f, new Color(1f, 0.85f, 0.6f)), new Vector3(-3.2f, 0.3f, 1.1f), new Vector3(0.5f, 0.35f, 0.35f)).transform;
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.9f, 0.55f, 0.25f), 0.3f), new Vector3(-3.2f, 0.52f, 1.1f), new Vector3(0.2f, 0.16f, 0.22f), default, false);      // the cat peering out
            var cage = P(tr, PrimitiveType.Cylinder, Metal(new Color(0.85f, 0.75f, 0.35f)), new Vector3(-1.2f, 1.3f, 2.2f), new Vector3(0.4f, 0.35f, 0.4f), default, false);
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.2f, 0.75f, 0.3f), 0.5f), new Vector3(-1.2f, 1.3f, 2.2f), new Vector3(0.12f, 0.2f, 0.12f), default, false);      // the parrot
            P(tr, PrimitiveType.Sphere, Paint(new Color(1.15f, 1.12f, 1.08f), 0.3f), new Vector3(-1.2f, 0.75f, 1.3f), new Vector3(0.2f, 0.18f, 0.28f), default, false);      // the rabbit on the boy's lap
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 9f;
        }

        void WaterTrough()
        {
            var v = PlaceRetry("H13 horses at the water trough", 3, 6, () => Day || TestAll, 6f, 90f, 6f, 6f, 2f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            // a long stone trough fed by a spout from the village fountain, two horses and a mule drinking, a carter waiting, sparrows on the rim
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.4f, 1f), new Vector3(4f, 0.8f, 0.9f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.45f, 0.55f), 0.95f), new Vector3(0, 0.78f, 1f), new Vector3(3.7f, 0.02f, 0.6f), default, false);      // the water
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 1.2f, 1.6f), new Vector3(1.2f, 2.4f, 0.4f));
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.6f, 0.3f)), new Vector3(0, 1.3f, 1.35f), new Vector3(0.06f, 0.15f, 0.06f), new Vector3(90f, 0, 0), false);
            var jet = Smoke(tr, new Vector3(0, 1.25f, 1.25f), 20f, 0.05f, new Color(0.8f, 0.9f, 1f, 0.7f), 0.5f, 0.6f); var jm = jet.main; jm.gravityModifier = 1f;
            Horse(tr, new Vector3(-1.2f, 0, -0.5f), 0f, 901, "Idle"); Horse(tr, new Vector3(0.9f, 0, -0.6f), 10f, 902, "Idle");
            Beast(tr, "horse", new Vector3(2.4f, 0, -0.2f), -20f, 0.7f, new Color(0.35f, 0.3f, 0.26f));
            Person(tr, "Idle_FoldArms_Loop", new Vector3(-3f, 0, -1.2f), 60f);
            for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.55f, 0.42f, 0.3f), 0.3f), new Vector3(-1.6f + b * 0.9f, 0.86f, 1.42f), new Vector3(0.08f, 0.07f, 0.11f), default, false);      // sparrows on the rim
            v.look = L(v, new Vector3(0, 0.9f, 0.5f)); v.view = 9f;
        }
    }
}
