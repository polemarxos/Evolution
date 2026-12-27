using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round seven in the towns: plague doctors and the death cart, a ship held in quarantine, the hospital, the
    /// vaccination queue, the inventor's workshop of each age; orchards, vineyards and treading the grapes, the harvest
    /// festival, beehives, tractors, combine harvesters and greenhouses; children in the fountain in a heatwave.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round7Builders()
        {
            yield return PlagueDoctors; yield return QuarantineShip; yield return Hospital; yield return VaccineQueue; yield return Workshop;
            yield return Orchard; yield return Vineyard; yield return HarvestFestival; yield return Beehives; yield return Tractor;
            yield return Combine; yield return Greenhouses; yield return HeatFountain;
        }

        bool PlagueNow => sim.Plague(tribe);
        bool HeatNow => world.minute < world.heatUntil;

        // ------------------------------------------------------------ plague and medicine

        void PlagueDoctors()
        {
            var v = V("S20 plague doctors and the cart", 2, 5, () => PlagueNow && Day, G(centre), 400f); if (v == null) return;
            var path = Street(3);
            var black = Cloth(new Color(0.12f, 0.11f, 0.1f)); var beak = Paint(new Color(0.85f, 0.8f, 0.68f), 0.3f);
            for (int i = 0; i < 2; i++)
            {
                var d = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f);
                if (d == null) continue;
                d.transform.SetParent(v.go.transform, true);
                // the long black coat, the wide hat and the beaked mask
                P(d.transform, PrimitiveType.Cylinder, black, new Vector3(0, 0.75f, 0), new Vector3(0.62f, 0.75f, 0.62f), default, false);
                P(d.transform, PrimitiveType.Cylinder, black, new Vector3(0, 1.86f, 0), new Vector3(0.55f, 0.015f, 0.55f), default, false);
                P(d.transform, PrimitiveType.Cylinder, black, new Vector3(0, 1.95f, 0), new Vector3(0.24f, 0.09f, 0.24f), default, false);
                var b = P(d.transform, PrimitiveType.Cylinder, beak, new Vector3(0, 1.6f, 0.2f), new Vector3(0.07f, 0.12f, 0.07f), new Vector3(70f, 0, 0), false);
                Walk(d, path, 0.8f, Lane, 0.3f + i * 0.02f);
            }
            // the cart with its covered load, a man leading the donkey
            var cart = new GameObject("Cart"); cart.transform.SetParent(v.go.transform, false);
            P(cart.transform, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0), new Vector3(1.2f, 0.1f, 2.2f));
            P(cart.transform, PrimitiveType.Cube, Cloth(new Color(0.75f, 0.72f, 0.66f)), new Vector3(0, 0.95f, -0.1f), new Vector3(1f, 0.3f, 1.8f));
            for (int w = 0; w < 2; w++) P(cart.transform, PrimitiveType.Cylinder, Wood, new Vector3(w == 0 ? -0.68f : 0.68f, 0.45f, -0.2f), new Vector3(0.9f, 0.04f, 0.9f), new Vector3(0, 0, 90f));
            Walk(cart, path, 0.8f, Lane, 0.27f);
            var carter = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f);
            if (carter != null) { carter.transform.SetParent(v.go.transform, true); Walk(carter, path, 0.8f, Lane, 0.28f); }
            v.look = path.Count > 0 ? path[path.Count / 3] + Vector3.up : v.at; v.view = 10f;
        }

        void QuarantineShip()
        {
            // the open sea off the town (not a river: the ship floats on the sea's own level)
            Vec2 at = default, dir = default; bool found = false;
            for (float r = 80f; r < 1400f && !found; r += 40f)
                for (int k = 0; k < 24 && !found; k++)
                {
                    var d = new Vec2(Mathf.Cos(k * 0.2618f), Mathf.Sin(k * 0.2618f));
                    var q = centre + d * r;
                    var b = world.BiomeAt(q);
                    if ((b == Biome.Sea || b == Biome.DeepSea) && world.HeightAt(q) < Sea - 2f) { at = q; dir = d; found = true; }
                }
            if (!found) return;
            if (world.IsWaterAt(at + dir * 60f)) at += dir * 60f;      // well out, at anchor
            var v = V("S21 ship in quarantine", 3, 6, () => PlagueNow || tribe.quarantined && world.minute < tribe.quarantineUntil, new Vector3(at.x, Sea, at.y), 600f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.y, 0, -dir.x));
            var hull = StructureVisuals.Mat("rough_wood", 1f, new Color(0.45f, 0.32f, 0.22f));
            P(tr, PrimitiveType.Cube, hull, new Vector3(0, 0.4f, 0), new Vector3(4f, 1.6f, 14f));
            P(tr, PrimitiveType.Cube, hull, new Vector3(0, 1.4f, -5.5f), new Vector3(3.6f, 1f, 3f));
            for (int m = 0; m < 2; m++)
            {
                P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 6f, -2f + m * 6f), new Vector3(0.25f, 6f, 0.25f));
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.92f, 0.88f, 0.78f)), new Vector3(0, 6.5f, -2f + m * 6f), new Vector3(5f, 0.05f, 0.05f));      // sails furled on the yards
            }
            // the yellow flag of quarantine at the masthead
            var flag = P(tr, PrimitiveType.Cube, Paint(new Color(1f, 0.85f, 0.1f), 0.2f), new Vector3(0.6f, 11.6f, 4f), new Vector3(1.2f, 0.8f, 0.03f), default, false).transform;
            // a small boat rowing out from the shore with food
            var boat = P(tr, PrimitiveType.Cube, hull, new Vector3(8f, 0.25f, 2f), new Vector3(1.2f, 0.5f, 3f));
            float t = 0f;
            v.tick = dt => { t += dt; flag.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3f) * 12f, 0); boat.transform.localPosition = new Vector3(8f + Mathf.Sin(t * 0.2f) * 6f, 0.25f, 2f); tr.position = new Vector3(tr.position.x, Sea + Mathf.Sin(t * 0.8f) * 0.15f, tr.position.z); };
            v.look = v.at + Vector3.up * 4f; v.view = 30f;
        }

        void Hospital()
        {
            var v = Place("S22 hospital", 3, 9, () => tribe.hospital || era >= 7, 10f, 50f, 8f); if (v == null) return;
            var tr = v.go.transform;
            if (era <= 6)
            {
                // a long hall with an arcade, beds inside, healers between them
                P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 2.6f, -2.5f), new Vector3(16f, 5.2f, 6f));
                P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f), new Vector3(0, 5.6f, -2.5f), new Vector3(16.6f, 0.8f, 6.8f));
                for (int c = 0; c < 7; c++) P(tr, PrimitiveType.Cylinder, Pale, new Vector3(-6.6f + c * 2.2f, 1.6f, 1f), new Vector3(0.4f, 1.6f, 0.4f));
                P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 3.3f, 1f), new Vector3(16f, 0.4f, 1.2f));
                for (int b = 0; b < 6; b++)
                {
                    P(tr, PrimitiveType.Cube, Planks, new Vector3(-5.5f + b * 2.2f, 0.4f, -0.6f), new Vector3(0.9f, 0.15f, 1.9f));
                    P(tr, PrimitiveType.Cube, Cloth(new Color(0.92f, 0.9f, 0.84f)), new Vector3(-5.5f + b * 2.2f, 0.52f, -0.6f), new Vector3(0.85f, 0.1f, 1.8f), default, false);
                }
                Person(tr, "Idle_Loop", new Vector3(-3.3f, 0, 0.2f), 180f);
                Person(tr, "Fixing_Kneeling", new Vector3(1.1f, 0, 0.4f), 180f);
                Person(tr, "Walk_Carry_Loop", new Vector3(4f, 0, 2.5f), -90f);
            }
            else
            {
                // a modern hospital: white blocks of windows, the blue sign with the H, an ambulance at the door
                P(tr, PrimitiveType.Cube, Paint(new Color(0.92f, 0.93f, 0.95f), 0.4f), new Vector3(0, 9f, -6f), new Vector3(22f, 18f, 12f));
                for (int f = 0; f < 5; f++) P(tr, PrimitiveType.Cube, Paint(new Color(0.45f, 0.6f, 0.75f), 0.85f), new Vector3(0, 2.5f + f * 3.0f, 0.02f), new Vector3(20f, 1.4f, 0.05f), default, false);
                P(tr, PrimitiveType.Cube, Glow(new Color(0.15f, 0.4f, 1f) * 1.6f), new Vector3(0, 16.2f, 0.1f), new Vector3(3f, 3f, 0.1f), default, false);
                P(tr, PrimitiveType.Cube, Paint(Color.white, 0.2f), new Vector3(-0.8f, 16.2f, 0.18f), new Vector3(0.35f, 2.2f, 0.05f), default, false);
                P(tr, PrimitiveType.Cube, Paint(Color.white, 0.2f), new Vector3(0.8f, 16.2f, 0.18f), new Vector3(0.35f, 2.2f, 0.05f), default, false);
                P(tr, PrimitiveType.Cube, Paint(Color.white, 0.2f), new Vector3(0, 16.2f, 0.18f), new Vector3(1.6f, 0.35f, 0.05f), default, false);
                var amb = new GameObject("Ambulance"); amb.transform.SetParent(tr, false); amb.transform.localPosition = new Vector3(4f, 0, 4f);
                P(amb.transform, PrimitiveType.Cube, Paint(new Color(0.95f, 0.95f, 0.92f), 0.7f), new Vector3(0, 1.3f, 0), new Vector3(2.1f, 2.1f, 5.2f));
                P(amb.transform, PrimitiveType.Cube, Paint(new Color(0.95f, 0.75f, 0.1f), 0.5f), new Vector3(0, 1.1f, 0), new Vector3(2.12f, 0.3f, 5.22f), default, false);
                P(amb.transform, PrimitiveType.Cube, Glow(new Color(0.2f, 0.4f, 1f) * 3f), new Vector3(0, 2.45f, 1.8f), new Vector3(1.2f, 0.15f, 0.3f), default, false);
                Person(tr, "Walk_Loop", new Vector3(-2f, 0, 3f), 0f);
                Person(tr, "Idle_Talking_Loop", new Vector3(1.5f, 0, 2.2f), 200f);
            }
            v.look = v.at + Vector3.up * (era <= 6 ? 2f : 9f); v.view = era <= 6 ? 16f : 44f;
        }

        void VaccineQueue()
        {
            var v = Place("S23 vaccination queue", 5, 7, () => Day && Has(Idea.Vaccines), 4f, 24f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0), new Vector3(1.6f, 0.06f, 0.8f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.95f, 0.93f)), new Vector3(0, 0.79f, 0), new Vector3(1.6f, 0.02f, 0.8f), default, false);
            for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.85f, 0.9f), 0.9f), new Vector3(-0.6f + k * 0.12f, 0.85f, -0.2f), new Vector3(0.05f, 0.06f, 0.05f), default, false);      // the little bottles
            Person(tr, "Sitting_Talking_Loop", new Vector3(0, 0, -0.7f), 0f);
            for (int i = 0; i < 7; i++)
            {
                bool child = i % 2 == 0;
                Person(tr, child ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(0.2f + (child ? 0.5f : 0f), 0, 0.9f + (i / 2) * 1.1f), 180f, child);
            }
            v.look = v.at + Vector3.up * 0.9f; v.view = 7f;
        }

        void Workshop()
        {
            var v = Place("S24 inventor's workshop", 4, 9, () => Day, 6f, 30f, 4f); if (v == null) return;
            var tr = v.go.transform;
            // a work bench under an open shed, and what the age is working on
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 1.3f, i < 2 ? -1.8f : 1.8f), new Vector3(0.1f, 1.3f, 0.1f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 2.65f, -1.6f), new Vector3(5.6f, 0.08f, 1.4f), new Vector3(12f, 0, 0));      // a narrow lean-to roof over the bench
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.85f, -1.2f), new Vector3(3.2f, 0.08f, 0.9f));
            var brass = StructureVisuals.Mat("rusty_metal_02", 0.5f, new Color(1.2f, 0.9f, 0.45f), 0.7f, "Building", 0.9f);
            var steel = Metal(new Color(0.55f, 0.56f, 0.58f));
            var spin = new List<Transform>();
            if (era <= 4)
            {
                // gears and a clock movement
                for (int g = 0; g < 3; g++) spin.Add(P(tr, PrimitiveType.Cylinder, brass, new Vector3(-0.8f + g * 0.55f, 1.15f, -1.25f), new Vector3(0.45f - g * 0.1f, 0.02f, 0.45f - g * 0.1f), new Vector3(90f, 0, 0)).transform);
                P(tr, PrimitiveType.Cube, Planks, new Vector3(0.9f, 1.3f, -1.4f), new Vector3(0.4f, 0.9f, 0.3f));
            }
            else if (era <= 6)
            {
                // a model steam engine and a flywheel; a dynamo
                P(tr, PrimitiveType.Cylinder, steel, new Vector3(-0.7f, 1.1f, -1.2f), new Vector3(0.35f, 0.25f, 0.35f), new Vector3(0, 0, 90f));
                spin.Add(P(tr, PrimitiveType.Cylinder, steel, new Vector3(0.1f, 1.25f, -1.2f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(90f, 0, 0)).transform);
                P(tr, PrimitiveType.Cube, brass, new Vector3(0.9f, 1.05f, -1.2f), new Vector3(0.4f, 0.3f, 0.3f));
            }
            else
            {
                // a computer, a soldering iron and a small robot arm
                P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.12f), 0.6f), new Vector3(-0.6f, 1.15f, -1.4f), new Vector3(0.8f, 0.5f, 0.05f));
                P(tr, PrimitiveType.Cube, Glow(new Color(0.4f, 0.7f, 1f) * 1.2f), new Vector3(-0.6f, 1.15f, -1.37f), new Vector3(0.72f, 0.42f, 0.02f), default, false);
                var arm = P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.5f, 0.1f), 0.5f), new Vector3(0.7f, 1.2f, -1.2f), new Vector3(0.08f, 0.6f, 0.08f)).transform;
                spin.Add(arm);
            }
            Person(tr, "Fixing_Kneeling", new Vector3(0, 0, -0.4f), 180f);
            Person(tr, "Idle_FoldArms_Loop", new Vector3(1.7f, 0, 0.4f), -120f);
            v.tick = dt => { for (int i = 0; i < spin.Count; i++) if (spin[i] != null) spin[i].Rotate(0, (i % 2 == 0 ? 60f : -90f) * dt, 0, Space.Self); };
            v.look = v.at + Vector3.up * 1.2f; v.view = 6f;
        }

        // ------------------------------------------------------------ farms

        void Orchard()
        {
            var v = Place("S25 orchard at picking time", 2, 9, () => Day && (Autumn || TestAll), 30f, 120f, 9f); if (v == null) return;
            var tr = v.go.transform;
            var bark = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.45f, 0.36f, 0.28f));
            var leaf = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.62f, 0.9f, 0.42f), 0.1f, "Building", 0.55f);
            var apple = Paint(new Color(0.85f, 0.15f, 0.1f), 0.4f);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    var at = new Vector3(-6f + c * 4f, 0, -4f + r * 4f);
                    P(tr, PrimitiveType.Cylinder, bark, at + new Vector3(0, 0.9f, 0), new Vector3(0.22f, 0.9f, 0.22f));
                    P(tr, PrimitiveType.Sphere, leaf, at + new Vector3(0, 2.4f, 0), new Vector3(2.6f, 2f, 2.6f));
                    for (int a = 0; a < 7; a++) P(tr, PrimitiveType.Sphere, apple, at + new Vector3(Mathf.Sin(a * 2.3f) * 1.25f, 2.1f + Mathf.Cos(a * 1.7f) * 0.6f, Mathf.Cos(a * 2.3f) * 1.25f), Vector3.one * 0.12f, default, false);
                }
            // a ladder in one tree, baskets on the grass, pickers
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2f, 1.2f, 0.9f), new Vector3(0.5f, 2.6f, 0.06f), new Vector3(-15f, 0, 0));
            for (int b = 0; b < 3; b++)
            {
                P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("rough_wood", 0.4f, new Color(0.75f, 0.6f, 0.4f)), new Vector3(b * 1.2f, 0.2f, 1.6f), new Vector3(0.45f, 0.2f, 0.45f));
                for (int a = 0; a < 5; a++) P(tr, PrimitiveType.Sphere, apple, new Vector3(b * 1.2f + Mathf.Sin(a) * 0.12f, 0.42f, 1.6f + Mathf.Cos(a) * 0.12f), Vector3.one * 0.12f, default, false);
            }
            Person(tr, "Farm_Harvest", new Vector3(2f, 0, -2.6f), 0f);
            Person(tr, "Farm_Harvest", new Vector3(-6f, 0, 1.2f), 180f);
            Person(tr, "Walk_Carry_Loop", new Vector3(0.6f, 0, 2.4f), 90f, true);
            v.look = v.at + Vector3.up * 1.6f; v.view = 16f;
        }

        void Vineyard()
        {
            var v = Place("S26 vineyard and treading the grapes", 2, 6, () => Day && (Autumn || TestAll), 30f, 130f, 9f); if (v == null) return;
            var tr = v.go.transform;
            var vine = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.4f, 0.55f, 0.22f), 0.1f, "Building", 0.4f);
            var grape = Paint(new Color(0.3f, 0.12f, 0.35f), 0.5f);
            for (int row = 0; row < 5; row++)
            {
                for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-6f + k * 2.4f, 0.6f, -4f + row * 1.8f), new Vector3(0.06f, 0.6f, 0.06f));
                P(tr, PrimitiveType.Cube, vine, new Vector3(0, 0.95f, -4f + row * 1.8f), new Vector3(12.4f, 0.6f, 0.5f));
                for (int g = 0; g < 10; g++) P(tr, PrimitiveType.Sphere, grape, new Vector3(-5.5f + g * 1.2f, 0.7f, -3.72f + row * 1.8f), new Vector3(0.14f, 0.2f, 0.14f), default, false);
            }
            // the treading vat: a big round tub, two people stamping in it, a jar for the juice
            var vat = new GameObject("Vat"); vat.transform.SetParent(tr, false); vat.transform.localPosition = new Vector3(0, 0, 6f);
            P(vat.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.4f, 2.4f));
            P(vat.transform, PrimitiveType.Cylinder, grape, new Vector3(0, 0.75f, 0), new Vector3(2.2f, 0.04f, 2.2f), default, false);
            var t1 = Person(vat.transform, "Jog_Fwd_Loop", new Vector3(-0.5f, 0.45f, 0), 0f);
            var t2 = Person(vat.transform, "Jog_Fwd_Loop", new Vector3(0.5f, 0.45f, 0), 180f);
            P(vat.transform, PrimitiveType.Sphere, Clay, new Vector3(1.8f, 0.5f, 0.3f), new Vector3(0.6f, 0.9f, 0.6f));
            Person(tr, "Farm_Harvest", new Vector3(-3f, 0, -3.1f), 0f);
            Person(tr, "Farm_Harvest", new Vector3(2.4f, 0, -1.3f), 0f);
            float t = 0f;
            v.tick = dt => { t += dt; if (t1 != null) t1.transform.localRotation = Quaternion.Euler(0, t * 40f, 0); if (t2 != null) t2.transform.localRotation = Quaternion.Euler(0, 180f + t * 40f, 0); };
            v.look = v.at + new Vector3(0, 1f, 2f); v.view = 16f;
        }

        void HarvestFestival()
        {
            var v = Place("S27 harvest festival", 2, 8, () => (D >= 238 && D <= 252 && (H > 16f && H < 23f)) || TestAll, 10f, 50f, 8f); if (v == null) return;
            var tr = v.go.transform;
            // a long table under garlands, sheaves of wheat, lanterns, dancers in a ring
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, -3f), new Vector3(8f, 0.08f, 1.2f));
            for (int i = 0; i < 8; i++) Person(tr, "Sitting_Talking_Loop", new Vector3(-3.5f + i, 0, -2.2f - (i % 2) * 1.6f), i % 2 == 0 ? 180f : 0f);
            var food = new[] { Paint(new Color(0.85f, 0.6f, 0.25f), 0.3f), Paint(new Color(0.8f, 0.15f, 0.1f), 0.4f), Paint(new Color(0.95f, 0.85f, 0.5f), 0.2f) };
            for (int k = 0; k < 10; k++) P(tr, PrimitiveType.Sphere, food[k % 3], new Vector3(-3.6f + k * 0.8f, 0.86f, -3f), new Vector3(0.3f, 0.15f, 0.3f), default, false);
            var straw = StructureVisuals.Mat("rough_wood", 0.4f, new Color(0.95f, 0.8f, 0.45f));
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Cylinder, straw, new Vector3(-5f + s * 3.3f, 0.6f, -5f), new Vector3(0.5f, 0.6f, 0.5f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 4.6f, 1.6f, -3f), new Vector3(0.1f, 1.6f, 0.1f));
            for (int k = 0; k < 9; k++)
            {
                float x = -4.4f + k * 1.1f;
                P(tr, PrimitiveType.Sphere, k % 2 == 0 ? Glow(new Color(1f, 0.6f, 0.25f) * 1.6f) : Cloth(new Color(0.85f, 0.25f, 0.2f)), new Vector3(x, 3.0f - Mathf.Sin(k / 8f * Mathf.PI) * 0.5f, -3f), Vector3.one * 0.22f, default, false);
            }
            Lamp(tr, new Vector3(0, 3f, -3f), new Color(1f, 0.7f, 0.4f), 12f, world.IsDark ? 1.6f : 0.4f);
            var dancers = new List<Transform>();
            for (int i = 0; i < 6; i++) { var d = Person(tr, "Dance_Loop", Vector3.zero, 0f); if (d != null) dancers.Add(d.transform); }
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < dancers.Count; i++) if (dancers[i] != null) { float a = t * 0.6f + i * Mathf.PI * 2f / dancers.Count; dancers[i].localPosition = new Vector3(Mathf.Cos(a) * 2.4f, 0, 2.5f + Mathf.Sin(a) * 2.4f); dancers[i].localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); } };
            v.look = v.at + new Vector3(0, 1f, 0f); v.view = 13f;
        }

        void Beehives()
        {
            var v = Place("S31 beehives", 2, 7, () => Day && !Winter, 25f, 100f, 5f); if (v == null) return;
            var tr = v.go.transform;
            var skep = StructureVisuals.Mat("rough_wood", 0.3f, new Color(0.95f, 0.78f, 0.45f));
            var boxes = Paint(new Color(0.95f, 0.93f, 0.85f), 0.3f);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-3f + i * 1.5f, 0, 0);
                if (era <= 4) P(tr, PrimitiveType.Sphere, skep, at + new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.8f, 0.7f));       // straw skeps
                else { P(tr, PrimitiveType.Cube, boxes, at + new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.7f, 0.5f)); P(tr, PrimitiveType.Cube, Paint(new Color(0.6f, 0.62f, 0.6f), 0.5f), at + new Vector3(0, 0.83f, 0), new Vector3(0.66f, 0.06f, 0.56f)); }
            }
            Person(tr, "Fixing_Kneeling", new Vector3(0.2f, 0, 1f), 180f);
            var bees = new List<Transform>();
            var bee = Paint(new Color(0.2f, 0.15f, 0.05f), 0.2f);
            for (int b = 0; b < 30; b++) bees.Add(P(tr, PrimitiveType.Sphere, bee, Vector3.zero, Vector3.one * 0.03f, default, false).transform);
            float t = 0f;
            v.tick = dt => { t += dt; for (int b = 0; b < bees.Count; b++) { float a = t * (1.5f + b % 5 * 0.3f) + b; bees[b].localPosition = new Vector3(-3f + (b % 5) * 1.5f + Mathf.Cos(a) * 0.6f, 0.9f + Mathf.Sin(a * 1.7f) * 0.3f, Mathf.Sin(a) * 0.6f); } };
            v.look = v.at + Vector3.up * 0.7f; v.view = 6f;
        }

        void Tractor()
        {
            var v = Place("S28 tractor ploughing", 7, 9, () => Day && (Spring || Autumn || TestAll), 40f, 160f, 14f); if (v == null) return;
            var tr = v.go.transform;
            // the field: brown furrows behind, stubble ahead
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.72f, 0.78f, 0.66f), 0.05f, "Ground", 0.45f), new Vector3(0, 0.03f, 0), new Vector3(30f, 0.06f, 24f), default, false);
            var tractor = new GameObject("Tractor"); tractor.transform.SetParent(tr, false);
            var red = Paint(new Color(0.75f, 0.12f, 0.08f), 0.6f); var tyre = Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f);
            P(tractor.transform, PrimitiveType.Cube, red, new Vector3(0, 1.1f, 0.6f), new Vector3(1.1f, 0.9f, 2.2f));
            P(tractor.transform, PrimitiveType.Cube, red, new Vector3(0, 1.9f, -0.6f), new Vector3(1.3f, 1.2f, 1.2f));
            P(tractor.transform, PrimitiveType.Cube, Paint(new Color(0.2f, 0.3f, 0.35f), 0.9f), new Vector3(0, 2.1f, -0.6f), new Vector3(1.32f, 0.6f, 1.22f), default, false);
            for (int w = 0; w < 2; w++) { P(tractor.transform, PrimitiveType.Cylinder, tyre, new Vector3(w == 0 ? -0.85f : 0.85f, 0.75f, -0.7f), new Vector3(1.5f, 0.25f, 1.5f), new Vector3(0, 0, 90f)); P(tractor.transform, PrimitiveType.Cylinder, tyre, new Vector3(w == 0 ? -0.7f : 0.7f, 0.45f, 1.3f), new Vector3(0.9f, 0.18f, 0.9f), new Vector3(0, 0, 90f)); }
            P(tractor.transform, PrimitiveType.Cube, Metal(new Color(0.4f, 0.4f, 0.42f)), new Vector3(0, 0.4f, -2.4f), new Vector3(2.4f, 0.3f, 1f));      // the plough behind
            var driver = Person(tractor.transform, "Sitting_Idle_Loop", new Vector3(0, 1.1f, -0.7f), 0f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                float lap = (t * 2.2f) % 52f; int dirn = ((int)((t * 2.2f) / 52f)) % 2;
                float z = lap < 26f ? -11f + lap * (22f / 26f) : 11f;
                float x = -10f + ((int)((t * 2.2f) / 52f) % 8) * 2.6f;
                tractor.transform.localPosition = new Vector3(x, 0, dirn == 0 ? z : -z);
                tractor.transform.localRotation = Quaternion.Euler(0, dirn == 0 ? 0f : 180f, 0);
                v.look = tractor.transform.position + Vector3.up * 1.5f;
            };
            v.look = v.at + Vector3.up * 1.5f; v.view = 22f;
        }

        void Combine()
        {
            var v = Place("S29 combine harvester", 8, 10, () => Day && (Summer || TestAll), 50f, 180f, 16f); if (v == null) return;
            var tr = v.go.transform;
            var wheat = StructureVisuals.Mat("rough_wood", 0.3f, new Color(1f, 0.85f, 0.45f));
            P(tr, PrimitiveType.Cube, wheat, new Vector3(0, 0.45f, 4f), new Vector3(30f, 0.9f, 16f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.95f, 0.92f, 0.7f), 0.05f, "Ground", 0.5f), new Vector3(0, 0.03f, -8f), new Vector3(30f, 0.06f, 8f), default, false);
            var comb = new GameObject("Combine"); comb.transform.SetParent(tr, false);
            var green = Paint(new Color(0.15f, 0.45f, 0.18f), 0.6f);
            P(comb.transform, PrimitiveType.Cube, green, new Vector3(0, 2f, 0), new Vector3(3f, 2.6f, 6f));
            P(comb.transform, PrimitiveType.Cube, Paint(new Color(0.2f, 0.3f, 0.35f), 0.9f), new Vector3(0, 3.7f, 2f), new Vector3(1.8f, 1f, 1.6f), default, false);
            P(comb.transform, PrimitiveType.Cube, Metal(new Color(0.85f, 0.7f, 0.15f)), new Vector3(0, 0.8f, 3.8f), new Vector3(7f, 0.8f, 1.2f));      // the header
            var reel = P(comb.transform, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.2f, 0.1f)), new Vector3(0, 1.4f, 4.2f), new Vector3(0.9f, 3.4f, 0.9f), new Vector3(0, 0, 90f)).transform;
            P(comb.transform, PrimitiveType.Cylinder, green, new Vector3(1.8f, 3f, -1f), new Vector3(0.3f, 2f, 0.3f), new Vector3(0, 0, 70f));       // the unloading arm
            float t = 0f;
            var dust = Smoke(comb.transform, new Vector3(0, 1f, -3f), 6f, 1.4f, new Color(0.85f, 0.75f, 0.55f, 0.4f), 4f, 0.5f);
            v.tick = dt => { t += dt; comb.transform.localPosition = new Vector3(-12f + (t * 1.6f) % 24f, 0, -2f); comb.transform.localRotation = Quaternion.Euler(0, 90f, 0); v.look = comb.transform.position + Vector3.up * 2f; reel.Rotate(0, 200f * dt, 0, Space.Self); };
            v.look = v.at + Vector3.up * 2f; v.view = 26f;
        }

        void Greenhouses()
        {
            var v = Place("S30 greenhouses", 7, 10, () => Day, 40f, 150f, 12f); if (v == null) return;
            var tr = v.go.transform;
            var glass = Paint(new Color(0.75f, 0.85f, 0.88f), 0.95f);
            var frame = Metal(new Color(0.85f, 0.86f, 0.88f));
            var crop = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.35f, 0.6f, 0.25f), 0.1f, "Building", 0.4f);
            for (int g = 0; g < 4; g++)
            {
                float x = -9f + g * 6f;
                P(tr, PrimitiveType.Cube, glass, new Vector3(x, 1.4f, 0), new Vector3(5f, 2.8f, 18f));
                P(tr, PrimitiveType.Cube, glass, new Vector3(x - 1.25f, 3.2f, 0), new Vector3(2.9f, 0.05f, 18f), new Vector3(0, 0, 30f));
                P(tr, PrimitiveType.Cube, glass, new Vector3(x + 1.25f, 3.2f, 0), new Vector3(2.9f, 0.05f, 18f), new Vector3(0, 0, -30f));
                for (int k = 0; k < 7; k++) P(tr, PrimitiveType.Cube, frame, new Vector3(x, 1.42f, -9f + k * 3f), new Vector3(5.05f, 2.84f, 0.08f), default, false);
                for (int r = 0; r < 3; r++) P(tr, PrimitiveType.Cube, crop, new Vector3(x - 1.5f + r * 1.5f, 0.5f, 0), new Vector3(0.6f, 0.9f, 16f), default, false);
            }
            Person(tr, "Walk_Carry_Loop", new Vector3(-6f, 0, 10f), 90f);
            v.look = v.at + Vector3.up * 2f; v.view = 26f;
        }

        void HeatFountain()
        {
            var v = Place("S32 children in the fountain in the heat", 5, 9, () => HeatNow && Day, 4f, 30f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Pale, new Vector3(0, 0.3f, 0), new Vector3(5f, 0.3f, 5f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.35f, 0.55f, 0.65f), 0.95f), new Vector3(0, 0.55f, 0), new Vector3(4.6f, 0.02f, 4.6f), default, false);
            P(tr, PrimitiveType.Cylinder, Pale, new Vector3(0, 1f, 0), new Vector3(0.5f, 1f, 0.5f));
            var jet = Smoke(tr, new Vector3(0, 2f, 0), 30f, 0.25f, new Color(0.85f, 0.92f, 1f, 0.6f), 1.2f, 3.5f);
            var main = jet.main; main.gravityModifier = 0.8f;
            for (int i = 0; i < 5; i++) Person(tr, i % 2 == 0 ? "Jump_toIdle" : "Jog_Fwd_Loop", new Vector3(Mathf.Cos(i * 1.25f) * 1.6f, 0.4f, Mathf.Sin(i * 1.25f) * 1.6f), i * 70f, true);
            Person(tr, "Sitting_Idle_Loop", new Vector3(3f, 0.3f, 0), -90f);
            v.look = v.at + Vector3.up * 1f; v.view = 9f;
        }
    }
}
