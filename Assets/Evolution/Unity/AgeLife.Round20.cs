using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty in the towns: doctors and hospitals by age (the apothecary and his herb garden, the doctor on
    /// his rounds, the hospital ward, the window of the newborns' room); holidays at the seaside (bathing machines, the
    /// deckchairs and the puppet show, the pier with its fair, children building sandcastles); and the old folk (the card
    /// game at the café, the old people's home garden, grandmothers on the doorstep, the afternoon tea dance).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round20Builders()
        {
            yield return Apothecary; yield return DoctorRounds; yield return HospitalWard; yield return NewbornWindow;
            yield return BathingMachines; yield return DeckchairsAndPuppets; yield return PierFair; yield return Sandcastles;
            yield return CafeCards; yield return OldFolksHome; yield return DoorstepGrannies; yield return TeaDance;
        }

        static Material Nurse => Cloth(new Color(1.12f, 1.12f, 1.12f));

        // ------------------------------------------------------------ doctors and hospitals

        void Apothecary()
        {
            var v = PlaceGood("L1 the apothecary and his herb garden", 3, 5, () => (Day && Wd < 6) || Simulation.TestShow20 || TestAll, 6f, 70f, 7f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, era <= 3 ? Whitewash : Brick, new Vector3(0, 2f, 2.6f), new Vector3(6f, 4f, 2.2f));      // the shop
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.25f, 2.6f), new Vector3(6.4f, 0.5f, 2.6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.35f, 0.2f), 0.6f), new Vector3(0, 1.1f, 1.48f), new Vector3(1f, 2.2f, 0.06f), default, false);      // the green door
            for (int j = 0; j < 6; j++) P(tr, PrimitiveType.Cylinder, Paint(Banner[j % Banner.Length] * 0.8f + new Color(0.2f, 0.2f, 0.2f), 0.9f), new Vector3(-2.2f + (j % 3) * 0.35f, 1.3f + (j / 3) * 0.45f, 1.46f), new Vector3(0.22f, 0.18f, 0.22f), default, false);      // jars in the window
            P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(-1.85f, 1.6f, 1.49f), new Vector3(1.4f, 1.2f, 0.03f), default, false);
            // the herb beds in front, the apothecary bending over them, a woman waiting with her basket
            var herb = new[] { new Color(0.35f, 0.6f, 0.3f), new Color(0.5f, 0.45f, 0.7f), new Color(0.75f, 0.7f, 0.3f) };
            for (int b = 0; b < 3; b++)
            {
                P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.25f, 0.18f), 0.1f), new Vector3(-2.5f + b * 2.5f, 0.1f, -1f), new Vector3(1.8f, 0.2f, 2.4f), default, false);
                for (int k = 0; k < 8; k++) P(tr, PrimitiveType.Sphere, Paint(herb[b], 0.2f), new Vector3(-3.1f + b * 2.5f + (k % 4) * 0.4f, 0.32f, -1.8f + (k / 4) * 1.4f), new Vector3(0.35f, 0.3f, 0.35f), default, false);
            }
            Person(tr, "Crouch_Idle_Loop", new Vector3(0, 0, -2.5f), 0f);
            var mortar = P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(2.6f, 0.75f, 0.9f), new Vector3(0.3f, 0.12f, 0.3f)); P(tr, PrimitiveType.Cube, Wood, new Vector3(2.6f, 0.4f, 0.9f), new Vector3(0.8f, 0.8f, 0.6f));      // the mortar on a bench by the door
            Person(tr, "Idle_Talking_Loop", new Vector3(2.4f, 0, 0.2f), 200f);
            Person(tr, "Idle_Loop", new Vector3(3.4f, 0, -0.4f), 240f);
            v.look = L(v, new Vector3(0, 1.2f, 0.4f)); v.view = 10f;
        }

        void DoctorRounds()
        {
            var v = V("L2 the doctor on his rounds", 4, 7, () => sim.DoctorRounds(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(191); ClearPath(path);
            // the doctor in a dark coat with his black bag, on foot or (from the engines age) on a bicycle
            var doc = Walker(v, "Walk_Formal_Loop", path, 1.2f, 0.55f); Dress(doc, Paint(new Color(0.12f, 0.12f, 0.15f), 0.4f), false);
            if (doc != null) { P(doc.transform, PrimitiveType.Cube, Paint(new Color(0.06f, 0.05f, 0.05f), 0.7f), new Vector3(0.3f, 0.75f, 0.05f), new Vector3(0.18f, 0.22f, 0.38f), default, false); P(doc.transform, PrimitiveType.Cylinder, Paint(new Color(0.06f, 0.06f, 0.06f), 0.6f), new Vector3(0, 1.84f, 0), new Vector3(0.32f, 0.12f, 0.32f), default, false); }      // the bag, the hat
            // a mother at her door waving him in, a child in bed seen through the window
            var door = path[Mathf.Min(path.Count - 1, Mathf.Max(1, (int)(path.Count * 0.62f)))] - v.go.transform.position;
            P(v.go.transform, PrimitiveType.Cube, era <= 5 ? Brick : Whitewash, door + new Vector3(Lane + 5f, 2f, 0), new Vector3(0.4f, 4f, 6f));
            P(v.go.transform, PrimitiveType.Cube, Paint(Banner[(tribe.id + 2) % Banner.Length], 0.6f), door + new Vector3(Lane + 4.78f, 1.1f, 0), new Vector3(0.06f, 2.2f, 1f), default, false);
            Person(v.go.transform, "Idle_Talking_Loop", door + new Vector3(Lane + 4.2f, 0, -0.9f), 270f);
            for (int i = 0; i < 3; i++) Walker(v, "Walk_Loop", path, 1.1f, 0.5f - i * 0.03f, i == 1);
            if (doc != null) LookAtWalker(v, doc, 1.4f); v.view = 12f;
        }

        void HospitalWard()
        {
            var v = PlaceGood("L3 the hospital ward", 5, 10, () => sim.WardOpen(tribe) || TestAll, 15f, 120f, 9f, 9f); if (v == null || !Footprint(v, 7f, 5f)) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            var wall = Paint(era >= 8 ? new Color(0.85f, 0.92f, 0.95f) : new Color(0.88f, 0.9f, 0.82f), 0.3f);
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 1.8f, 3.8f), new Vector3(13f, 3.6f, 0.25f));      // the ward, cut open at the front
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(s == 0 ? -6.5f : 6.5f, 1.8f, 0.8f), new Vector3(0.25f, 3.6f, 6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.6f, 0.62f, 0.6f), 0.5f), new Vector3(0, 0.02f, 0.8f), new Vector3(13f, 0.04f, 6f), default, false);
            for (int w = 0; w < 4; w++) P(tr, PrimitiveType.Cube, GlowMat(new Color(0.85f, 0.92f, 1f), 0.9f), new Vector3(-4.5f + w * 3f, 2.3f, 3.66f), new Vector3(1.4f, 1.3f, 0.03f), default, false);      // tall windows
            var sheet = Cloth(new Color(1.1f, 1.1f, 1.08f));
            for (int b = 0; b < 8; b++)
            {
                var c = new Vector3(-5f + (b % 4) * 3.3f, 0, b < 4 ? 2.6f : -0.6f); float yaw = b < 4 ? 180f : 0f;
                P(tr, PrimitiveType.Cube, Metal(new Color(0.75f, 0.76f, 0.78f)), c + new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.1f, 2f));
                P(tr, PrimitiveType.Cube, sheet, c + new Vector3(0, 0.6f, 0), new Vector3(0.95f, 0.18f, 2f));
                P(tr, PrimitiveType.Cube, sheet, c + new Vector3(0, 0.72f, b < 4 ? 0.75f : -0.75f), new Vector3(0.6f, 0.12f, 0.35f), default, false);      // pillows
                var pat = Person(tr, "Sitting_Idle_Loop", c + new Vector3(0, 0.3f, b < 4 ? 0.4f : -0.4f), yaw, b == 5);
                if (era >= 8 && b % 2 == 0) P(tr, PrimitiveType.Cube, GlowMat(new Color(0.3f, 1f, 0.5f), 1.5f), c + new Vector3(0.7f, 1.3f, b < 4 ? 0.9f : -0.9f), new Vector3(0.35f, 0.25f, 0.05f), default, false);      // monitors
            }
            // nurses in white on their rounds, the doctor with the chart
            for (int n = 0; n < 3; n++) { var q = Person(tr, n == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-4f + n * 3.5f, 0, 1f), 90f + n * 40f); Dress(q, Nurse, true); if (q != null) P(q.transform, PrimitiveType.Cube, Nurse, new Vector3(0, 1.92f, 0), new Vector3(0.22f, 0.1f, 0.18f), default, false); }
            var d = Person(tr, "Idle_Talking_Loop", new Vector3(3.6f, 0, 1.2f), 200f); Dress(d, Nurse, false);
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 13f;
        }

        void NewbornWindow()
        {
            var v = PlaceGood("L4 fathers at the newborns' window", 6, 10, () => tribe.hospitalBirth || Simulation.TestShow20 || TestAll, 15f, 120f, 6f, 6f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.92f, 0.9f), 0.3f), new Vector3(0, 1.6f, 2.2f), new Vector3(7f, 3.2f, 0.25f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.7f, 0.8f), 0.98f), new Vector3(0, 1.6f, 2.06f), new Vector3(4.6f, 1.6f, 0.03f), default, false);      // the big window
            // behind it: rows of little cots, a nurse holding one up
            for (int c = 0; c < 6; c++) { P(tr, PrimitiveType.Cube, Cloth(c % 2 == 0 ? new Color(0.7f, 0.85f, 1.1f) : new Color(1.1f, 0.8f, 0.9f)), new Vector3(-1.8f + c * 0.72f, 1.1f, 2.7f), new Vector3(0.55f, 0.3f, 0.4f)); P(tr, PrimitiveType.Sphere, Paint(new Color(1f, 0.82f, 0.72f), 0.4f), new Vector3(-1.8f + c * 0.72f, 1.32f, 2.6f), Vector3.one * 0.14f, default, false); }
            var nurse = Person(tr, "Idle_Loop", new Vector3(0.5f, 0, 3.4f), 180f); Dress(nurse, Nurse, true);
            for (int i = 0; i < 6; i++) { var f = Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-2.2f + i * 0.9f, 0, 1.1f - (i % 2) * 0.5f), 0f); if (f != null && i % 2 == 0) P(f.transform, PrimitiveType.Cylinder, Paint(new Color(0.6f, 0.4f, 0.25f), 0.3f), new Vector3(0.25f, 1.45f, 0.18f), new Vector3(0.03f, 0.07f, 0.03f), new Vector3(90f, 0, 0), false); }      // proud fathers, a cigar or two
            v.look = L(v, new Vector3(0, 1.3f, 1.6f)); v.view = 8f;
        }

        // ------------------------------------------------------------ holidays at the seaside

        void BathingMachines()
        {
            if (!In(4, 5) || !CoastSpot(220f, out var shore, out var dir)) return;
            var v = V("L5 bathing machines at the water's edge", 4, 5, () => sim.SeasideDay(tribe) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 28f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            // little wooden huts on big wheels, striped, pulled into the shallows; bathers in long costumes on the steps
            var huts = new List<Transform>();
            for (int k = 0; k < 4; k++)
            {
                var h = new GameObject("Bathing machine").transform; h.SetParent(tr, false); h.localPosition = new Vector3(-6f + k * 4f, 0, 1f + (k % 2) * 2f);
                P(h, PrimitiveType.Cube, Paint(k % 2 == 0 ? new Color(1.1f, 1.08f, 1.02f) : new Color(0.3f, 0.45f, 0.75f), 0.5f), new Vector3(0, 1.6f, 0), new Vector3(1.8f, 1.8f, 2.2f));
                P(h, PrimitiveType.Cube, Cloth(Banner[k % Banner.Length]), new Vector3(0, 2.6f, 0), new Vector3(2f, 0.2f, 2.4f));
                for (int w = 0; w < 4; w++) P(h, PrimitiveType.Cylinder, Wood, new Vector3(w % 2 == 0 ? -1f : 1f, 0.55f, w < 2 ? -0.8f : 0.8f), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90f), false);
                P(h, PrimitiveType.Cube, Wood, new Vector3(0, 0.45f, 1.35f), new Vector3(0.8f, 0.1f, 0.5f), default, false);      // the steps down to the sea
                huts.Add(h);
            }
            var suit = Cloth(new Color(0.15f, 0.2f, 0.4f));
            for (int i = 0; i < 6; i++) { var b = Person(tr, i % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(-6f + i * 2.2f, 0, 4.5f + (i % 3)), 180f, i == 3); Dress(b, suit, i % 2 == 0); }
            Horse(tr, new Vector3(6f, 0, -1.5f), 270f, 440, "Idle");      // the horse that pulls them out
            for (int i = 0; i < 5; i++) { var w = Person(tr, "Idle_Loop", new Vector3(-5f + i * 2f, 0, -4f), 0f); if (w != null && i % 2 == 0) P(w.transform, PrimitiveType.Sphere, Cloth(new Color(1.1f, 1.05f, 1f)), new Vector3(0.2f, 2.1f, 0), new Vector3(0.8f, 0.2f, 0.8f), default, false); }      // ladies with parasols on the sand
            v.look = v.at + tr.forward * 2f + Vector3.up * 1.2f; v.view = 15f;
        }

        void DeckchairsAndPuppets()
        {
            if (!In(5, 10) || !CoastSpot(-230f, out var shore, out var dir)) return;
            var v = V("L6 deckchairs and the puppet show on the sand", 5, 10, () => sim.SeasideDay(tribe) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 28f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            // rows of striped deckchairs facing the sea, beach huts behind
            for (int k = 0; k < 10; k++)
            {
                var c = new Vector3(-6f + (k % 5) * 3f, 0, -1f + (k / 5) * 2.2f);
                var stripe = Cloth(Banner[k % Banner.Length]);
                P(tr, PrimitiveType.Cube, stripe, c + new Vector3(0, 0.45f, -0.1f), new Vector3(0.6f, 0.04f, 0.9f), new Vector3(-35f, 0, 0));
                for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Wood, c + new Vector3(l == 0 ? -0.32f : 0.32f, 0.35f, 0), new Vector3(0.04f, 0.04f, 1f), new Vector3(-35f, 0, 0), false);
                if (k % 3 != 2) Person(tr, "Sitting_Idle_Loop", c + new Vector3(0, 0.05f, -0.2f), 0f, k == 4);
            }
            for (int h = 0; h < 6; h++) { P(tr, PrimitiveType.Cube, Paint(Banner[(h + 2) % Banner.Length] * 0.6f + new Color(0.45f, 0.45f, 0.45f), 0.5f), new Vector3(-7.5f + h * 3f, 1.2f, -6f), new Vector3(2.2f, 2.4f, 2f)); P(tr, PrimitiveType.Cube, Roof, new Vector3(-7.5f + h * 3f, 2.55f, -6f), new Vector3(2.4f, 0.3f, 2.2f)); }      // beach huts
            // the puppet booth to one side, children sitting cross-legged in front of it
            var booth = new Vector3(8.5f, 0, 1f);
            P(tr, PrimitiveType.Cube, Cloth(new Color(1f, 0.2f, 0.15f)), booth + new Vector3(0, 1.1f, 0), new Vector3(1.6f, 2.2f, 1.2f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(1.1f, 1.05f, 0.9f)), booth + new Vector3(0, 2.6f, 0), new Vector3(1.7f, 0.8f, 1.25f));
            var pup1 = P(tr, PrimitiveType.Capsule, Paint(new Color(0.9f, 0.3f, 0.2f), 0.5f), booth + new Vector3(-0.35f, 2.4f, -0.65f), new Vector3(0.25f, 0.3f, 0.25f), default, false).transform;
            var pup2 = P(tr, PrimitiveType.Capsule, Paint(new Color(0.3f, 0.4f, 0.9f), 0.5f), booth + new Vector3(0.35f, 2.4f, -0.65f), new Vector3(0.25f, 0.3f, 0.25f), default, false).transform;
            for (int i = 0; i < 7; i++) Person(tr, "Sitting_Idle_Loop", booth + new Vector3(-1.5f + (i % 4) * 1f, 0.02f, -2f - (i / 4) * 0.9f), 0f, true);
            float t = 0f;
            v.tick = dt => { t += dt; pup1.localPosition = booth + new Vector3(-0.35f + Mathf.Sin(t * 2f) * 0.15f, 2.4f + Mathf.Abs(Mathf.Sin(t * 5f)) * 0.15f, -0.65f); pup2.localPosition = booth + new Vector3(0.35f - Mathf.Sin(t * 2f) * 0.15f, 2.4f + Mathf.Abs(Mathf.Sin(t * 5f + 1.5f)) * 0.15f, -0.65f); };
            v.look = v.at + tr.right * 2f + Vector3.up * 1f; v.view = 16f;
        }

        void PierFair()
        {
            if (!In(5, 10) || !CoastSpot(290f, out var shore, out var dir)) return;
            var v = V("L7 the pier and its fair", 5, 10, () => sim.PierOpen(tribe) || TestAll, G(shore), 700f); if (v == null || Crowded(v, 12f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float deck = Sea + 3f - v.at.y;
            // the pier on its iron legs running out over the water
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, deck, 22f), new Vector3(7f, 0.3f, 46f));
            for (int k = 0; k < 12; k++) for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.35f, 0.3f, 0.28f)), new Vector3(s == 0 ? -3.2f : 3.2f, deck * 0.5f - 1f, 2f + k * 4f), new Vector3(0.25f, deck * 0.5f + 1.2f, 0.25f), default, false);
            for (int k = 0; k < 10; k++) for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(s == 0 ? -3.4f : 3.4f, deck + 0.6f, 2f + k * 4.6f), new Vector3(0.06f, 0.6f, 0.06f), default, false);
            // the big wheel turning at the far end, stalls along the deck
            var wheel = new GameObject("Big wheel").transform; wheel.SetParent(tr, false); wheel.localPosition = new Vector3(0, deck + 9f, 40f);
            for (int s = 0; s < 12; s++) { float a = s * Mathf.PI / 6f; P(wheel, PrimitiveType.Cube, Metal(new Color(0.9f, 0.9f, 0.92f)), new Vector3(Mathf.Cos(a) * 3.8f, Mathf.Sin(a) * 3.8f, 0), new Vector3(0.12f, 7.6f, 0.12f), new Vector3(0, 0, a * Mathf.Rad2Deg + 90f), false); P(wheel, PrimitiveType.Cube, Paint(Banner[s % Banner.Length], 0.5f), new Vector3(Mathf.Cos(a) * 7.6f, Mathf.Sin(a) * 7.6f, 0), new Vector3(1f, 0.9f, 0.8f)); }
            for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Metal(new Color(0.9f, 0.9f, 0.92f)), new Vector3(l == 0 ? -2f : 2f, deck + 4.5f, 40f), new Vector3(0.25f, 9f, 0.25f), new Vector3(0, 0, l == 0 ? -12f : 12f));
            for (int s = 0; s < 4; s++) { var c = new Vector3(s % 2 == 0 ? -2.4f : 2.4f, deck, 10f + s * 6f); P(tr, PrimitiveType.Cube, Paint(Banner[(s + 1) % Banner.Length], 0.5f), c + new Vector3(0, 1.2f, 0), new Vector3(1.6f, 2.2f, 2f)); P(tr, PrimitiveType.Cube, Cloth(new Color(1.1f, 1.08f, 1f)), c + new Vector3(0, 2.45f, 0), new Vector3(1.9f, 0.2f, 2.3f)); }
            for (int i = 0; i < 12; i++) Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-1.5f + (i % 3) * 1.5f, deck + 0.15f, 4f + i * 2.6f), i % 2 == 0 ? 0f : 180f, i % 4 == 1);
            for (int b = 0; b < 8; b++) P(tr, PrimitiveType.Sphere, GlowMat(Banner[b % Banner.Length] * 0.6f + new Color(0.5f, 0.5f, 0.4f), 1.6f), new Vector3(b % 2 == 0 ? -3.4f : 3.4f, deck + 1.3f, 2f + b * 5.5f), Vector3.one * 0.25f, default, false);      // strings of bulbs
            float t = 0f;
            v.tick = dt => { t += dt; wheel.localRotation = Quaternion.Euler(0, 0, t * 6f); for (int c = 0; c < wheel.childCount; c++) if (c % 2 == 1) wheel.GetChild(c).rotation = Quaternion.LookRotation(tr.forward); };
            v.look = v.at + tr.forward * 18f + Vector3.up * (deck + 3f); v.view = 34f; v.low = true;
        }

        void Sandcastles()
        {
            if (!In(4, 10) || !CoastSpot(-420f, out var shore, out var dir)) return;
            var v = V("L8 children building sandcastles", 4, 10, () => sim.SeasideDay(tribe) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 28f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            var sand = Paint(new Color(0.92f, 0.8f, 0.58f), 0.1f);
            // a castle of buckets-full with a moat, towers and a little flag
            P(tr, PrimitiveType.Cylinder, sand, new Vector3(0, 0.15f, 1f), new Vector3(1.4f, 0.15f, 1.4f));
            for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, sand, new Vector3(Mathf.Cos(k * 1.57f) * 0.55f, 0.45f, 1f + Mathf.Sin(k * 1.57f) * 0.55f), new Vector3(0.35f, 0.15f, 0.35f));
            P(tr, PrimitiveType.Cylinder, sand, new Vector3(0, 0.5f, 1f), new Vector3(0.45f, 0.22f, 0.45f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.4f, 0.55f, 0.65f), 0.95f), new Vector3(0, 0.02f, 1f), new Vector3(2.3f, 0.01f, 2.3f), default, false);      // the moat
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.95f, 1f), new Vector3(0.015f, 0.25f, 0.015f), default, false); P(tr, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0.08f, 1.12f, 1f), new Vector3(0.15f, 0.1f, 0.01f), default, false);
            Color[] pails = { new Color(1f, 0.25f, 0.2f), new Color(0.25f, 0.45f, 1f), new Color(1f, 0.85f, 0.2f) };
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cylinder, Paint(pails[b], 0.6f), new Vector3(-1.6f + b * 1.5f, 0.15f, -0.4f), new Vector3(0.25f, 0.15f, 0.25f), default, false);      // buckets
            for (int i = 0; i < 5; i++) { float a = i * 1.25f; Person(tr, i % 2 == 0 ? "Kneeling_Loop" : "Crouch_Idle_Loop", new Vector3(Mathf.Cos(a) * 1.6f, 0, 1f + Mathf.Sin(a) * 1.6f), 270f - a * Mathf.Rad2Deg, true); }
            Person(tr, "Sitting_Idle_Loop", new Vector3(-3.5f, 0.02f, -2f), 40f);      // a parent watching from a towel
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.3f, 0.6f, 0.95f)), new Vector3(-3.5f, 0.02f, -2f), new Vector3(1f, 0.02f, 1.9f), default, false);
            v.look = v.at + tr.forward * 1f + Vector3.up * 0.5f; v.view = 9f;
        }

        // ------------------------------------------------------------ the old folk

        void CafeCards()
        {
            var v = PlaceGood("L9 old men playing cards at the café", 4, 10, () => sim.CardGame(tribe) || TestAll, 4f, 50f, 6f, 6f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 2.6f), new Vector3(7f, 3.6f, 0.3f));      // the café's front
            P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.45f, 0.7f), 0.6f), new Vector3(0, 1.1f, 2.43f), new Vector3(1.1f, 2.2f, 0.05f), default, false);      // blue door
            P(tr, PrimitiveType.Cube, Cloth(new Color(1.05f, 1.05f, 1f)), new Vector3(0, 3.3f, 1.8f), new Vector3(7f, 0.06f, 1.6f), new Vector3(-12f, 0, 0));      // the awning
            for (int tb = 0; tb < 3; tb++)
            {
                var c = new Vector3(-2.4f + tb * 2.4f, 0, 0.2f);
                P(tr, PrimitiveType.Cylinder, Paint(new Color(0.85f, 0.8f, 0.7f), 0.4f), c + new Vector3(0, 0.72f, 0), new Vector3(0.9f, 0.03f, 0.9f));
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), c + new Vector3(0, 0.36f, 0), new Vector3(0.06f, 0.36f, 0.06f), default, false);
                if (tb == 1) { P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.77f, 0), new Vector3(0.6f, 0.05f, 0.4f), default, false); for (int pc = 0; pc < 6; pc++) P(tr, PrimitiveType.Cylinder, Paint(pc % 2 == 0 ? new Color(1.05f, 1.05f, 1f) : new Color(0.1f, 0.1f, 0.1f), 0.6f), c + new Vector3(-0.22f + pc * 0.09f, 0.81f, 0.1f), new Vector3(0.06f, 0.01f, 0.06f), default, false); }      // a backgammon board
                else for (int cd = 0; cd < 5; cd++) P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1f), 0.3f), c + new Vector3(-0.2f + cd * 0.1f, 0.75f, (cd % 2) * 0.1f), new Vector3(0.07f, 0.005f, 0.1f), new Vector3(0, cd * 17f, 0), false);      // cards
                P(tr, PrimitiveType.Cylinder, GlowMat(new Color(0.9f, 0.7f, 0.4f), 0.3f), c + new Vector3(0.3f, 0.8f, -0.25f), new Vector3(0.07f, 0.06f, 0.07f), default, false);      // a little coffee cup
                for (int s = 0; s < 2; s++) { Person(tr, "Sitting_Idle_Loop", c + new Vector3(s == 0 ? -0.6f : 0.6f, 0.02f, 0), s == 0 ? 90f : 270f); P(tr, PrimitiveType.Cube, Wood, c + new Vector3(s == 0 ? -0.62f : 0.62f, 0.42f, 0), new Vector3(0.45f, 0.06f, 0.45f), default, false); }
            }
            for (int i = 0; i < 3; i++) Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_FoldArms_Loop", new Vector3(-0.6f + i * 0.6f, 0, -0.9f), 0f);      // the ones watching and telling them how to play
            v.look = L(v, new Vector3(0, 0.9f, 0.2f)); v.view = 8f;
        }

        void OldFolksHome()
        {
            var v = PlaceGood("L10 the garden of the old people's home", 6, 10, () => (Day && Dry) || Simulation.TestShow20 || TestAll, 20f, 150f, 9f, 9f); if (v == null || !Footprint(v, 7f, 5f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.9f, 0.8f), 0.3f), new Vector3(0, 3f, 5f), new Vector3(14f, 6f, 3f));      // the home
            for (int w = 0; w < 10; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(-5.6f + (w % 5) * 2.8f, 1.6f + (w / 5) * 2.4f, 3.48f), new Vector3(1.2f, 1.3f, 0.04f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.4f, 0.3f), 0.3f), new Vector3(0, 0.03f, 0), new Vector3(1.2f, 0.06f, 7f), default, false);      // the path
            // benches, a wheelchair pushed along the path, someone with a walking frame, a nurse
            for (int b = 0; b < 3; b++) { var c = new Vector3(-4.5f + b * 4.5f, 0, 1.5f); P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.08f, 0.5f)); P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.75f, 0.25f), new Vector3(1.8f, 0.5f, 0.06f)); if (b != 1) { Person(tr, "Sitting_Idle_Loop", c + new Vector3(-0.4f, 0.05f, 0), 180f); Person(tr, b == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(0.4f, 0.05f, 0), 180f); } }
            var chair = new GameObject("Wheelchair").transform; chair.SetParent(tr, false);
            P(chair, PrimitiveType.Cube, Metal(new Color(0.6f, 0.62f, 0.65f)), new Vector3(0, 0.5f, 0), new Vector3(0.6f, 0.06f, 0.6f));
            for (int w = 0; w < 2; w++) P(chair, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(w == 0 ? -0.35f : 0.35f, 0.32f, 0), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(0, 0, 90f), false);
            Person(chair, "Sitting_Idle_Loop", new Vector3(0, 0.15f, 0), 0f);
            var pusher = Person(chair, "Walk_Loop", new Vector3(0, 0, -0.8f), 0f); Dress(pusher, Nurse, true);
            var walker = Person(tr, "Walk_Loop", new Vector3(2.2f, 0, -1.5f), 0f);
            if (walker != null) { for (int l = 0; l < 4; l++) P(walker.transform, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.75f, 0.78f)), new Vector3(l % 2 == 0 ? -0.25f : 0.25f, 0.45f, 0.35f + (l < 2 ? 0f : 0.3f)), new Vector3(0.03f, 0.45f, 0.03f), default, false); P(walker.transform, PrimitiveType.Cube, Metal(new Color(0.75f, 0.75f, 0.78f)), new Vector3(0, 0.9f, 0.5f), new Vector3(0.55f, 0.04f, 0.35f), default, false); }      // the walking frame
            for (int f = 0; f < 6; f++) P(tr, PrimitiveType.Sphere, Paint(Banner[f % Banner.Length] * 0.5f + new Color(0.5f, 0.45f, 0.45f), 0.3f), new Vector3(-6f + f * 2.4f, 0.3f, 3f), new Vector3(1f, 0.6f, 0.7f), default, false);      // flower beds by the wall
            float t = 0f;
            v.tick = dt => { t += dt; float z = -3f + Mathf.PingPong(t * 0.35f, 5f); chair.localPosition = new Vector3(0, 0, z); chair.localRotation = Quaternion.identity; if (walker != null) walker.transform.localPosition = new Vector3(2.2f, 0, -1.5f + Mathf.PingPong(t * 0.12f, 2f)); };
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 13f;
        }

        void DoorstepGrannies()
        {
            var v = PlaceGood("L11 grandmothers on the doorstep", 3, 8, () => (H > 16f && H < 20.5f && Dry) || Simulation.TestShow20 || TestAll, 4f, 60f, 5f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, era <= 4 ? Whitewash : Brick, new Vector3(0, 2f, 1.6f), new Vector3(6f, 4f, 0.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.25f, 0.2f), 0.5f), new Vector3(0, 1.1f, 1.38f), new Vector3(1f, 2.2f, 0.05f), default, false);
            for (int pot = 0; pot < 4; pot++) { P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.4f, 0.25f), 0.2f), new Vector3(-2.6f + pot * 0.4f + (pot > 1 ? 3.4f : 0), 0.18f, 1.1f), new Vector3(0.3f, 0.18f, 0.3f)); P(tr, PrimitiveType.Sphere, Paint(pot % 2 == 0 ? new Color(1f, 0.2f, 0.3f) : new Color(0.3f, 0.65f, 0.3f), 0.2f), new Vector3(-2.6f + pot * 0.4f + (pot > 1 ? 3.4f : 0), 0.5f, 1.1f), Vector3.one * 0.32f, default, false); }      // geraniums and basil in pots
            var black = Cloth(new Color(0.08f, 0.08f, 0.09f));
            for (int g = 0; g < 3; g++)
            {
                var c = new Vector3(-1.4f + g * 1.4f, 0, 0.4f);
                P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.22f, 0), new Vector3(0.4f, 0.44f, 0.4f));      // low chairs
                var gran = Person(tr, g == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(0, -0.1f, 0), 180f); Dress(gran, black, true);
                if (gran != null) P(gran.transform, PrimitiveType.Sphere, black, new Vector3(0, 1.62f, -0.03f), new Vector3(0.26f, 0.26f, 0.28f), default, false);      // the headscarf
                if (g == 0) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.8f, 0.7f, 0.5f), 0.2f), c + new Vector3(0, 0.55f, -0.35f), new Vector3(0.35f, 0.08f, 0.35f), default, false);      // a bowl of beans to shell
                if (g == 2) P(tr, PrimitiveType.Sphere, Cloth(new Color(0.8f, 0.2f, 0.2f)), c + new Vector3(0.15f, 0.6f, -0.3f), Vector3.one * 0.12f, default, false);      // knitting
            }
            Person(tr, "Idle_Loop", new Vector3(2.4f, 0, -0.8f), 200f, true);      // a grandchild
            if (cv != null) Beast(tr, "dog", new Vector3(-2.5f, 0, -0.6f), 120f, 0.6f, new Color(0.7f, 0.55f, 0.35f));
            v.look = L(v, new Vector3(0, 0.8f, 0.4f)); v.view = 7f;
        }

        void TeaDance()
        {
            var v = PlaceGood("L12 the afternoon tea dance", 6, 10, () => sim.TeaDance(tribe) || TestAll, 10f, 100f, 9f, 9f); if (v == null || !Footprint(v, 7f, 5f)) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.75f, 0.6f), 0.3f), new Vector3(0, 2.2f, 4f), new Vector3(13f, 4.4f, 0.25f));      // the hall, cut open
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.75f, 0.6f), 0.3f), new Vector3(s == 0 ? -6.5f : 6.5f, 2.2f, 1f), new Vector3(0.25f, 4.4f, 6f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.03f, 1f), new Vector3(13f, 0.06f, 6f), default, false);
            for (int b = 0; b < 10; b++) P(tr, PrimitiveType.Cube, Cloth(Banner[b % Banner.Length]), new Vector3(-5.4f + b * 1.2f, 4f, 3.8f), new Vector3(0.5f, 0.5f, 0.02f), new Vector3(0, 0, 45f), false);      // bunting
            // a little band on a dais, tables of teacups along the wall, couples turning slowly on the floor
            P(tr, PrimitiveType.Cube, Wood, new Vector3(4.5f, 0.2f, 2.8f), new Vector3(3f, 0.4f, 2f));
            for (int m = 0; m < 3; m++) Person(tr, m == 1 ? "Sitting_Idle_Loop" : "Idle_Loop", new Vector3(3.6f + m * 0.9f, 0.4f, 3f), 180f);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(3.6f, 0.9f, 3.2f), new Vector3(1.4f, 1f, 0.5f));      // the piano
            for (int tb = 0; tb < 3; tb++) { P(tr, PrimitiveType.Cube, Cloth(new Color(1.1f, 1.1f, 1.05f)), new Vector3(-5f + tb * 1.6f, 0.75f, 3f), new Vector3(1.2f, 0.05f, 0.8f)); for (int cp = 0; cp < 3; cp++) P(tr, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.08f, 1f), 0.8f), new Vector3(-5.35f + tb * 1.6f + cp * 0.35f, 0.82f, 3f), new Vector3(0.09f, 0.04f, 0.09f), default, false); Person(tr, "Sitting_Idle_Loop", new Vector3(-5f + tb * 1.6f, 0.02f, 2.2f), 0f); }
            var couples = new List<Transform>();
            for (int c = 0; c < 4; c++)
            {
                var pair = new GameObject("Couple").transform; pair.SetParent(tr, false);
                Person(pair, "Dance_Loop", new Vector3(-0.3f, 0, 0), 90f); Person(pair, "Dance_Loop", new Vector3(0.3f, 0, 0), 270f);
                couples.Add(pair);
            }
            float t = 0f;
            v.tick = dt => { t += dt; for (int c = 0; c < couples.Count; c++) { float a = t * 0.25f + c * Mathf.PI * 0.5f; couples[c].localPosition = new Vector3(-0.8f + Mathf.Cos(a) * 2.4f, 0.06f, 0.6f + Mathf.Sin(a) * 1.4f); couples[c].localRotation = Quaternion.Euler(0, t * 40f + c * 90f, 0); } };
            v.look = L(v, new Vector3(0, 1.2f, 1.2f)); v.view = 13f;
        }
    }
}
