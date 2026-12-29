using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round fifteen in the towns: work of each age (weavers at the looms, the watermill, the factory floor, the
    /// office, rows of screens), fashion (the dyers' street, the hatter's window, the department store, the fashion show)
    /// and parks (the fountain square, the boating pond, flower beds with the gardener).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round15Builders()
        {
            yield return Weavers; yield return Watermill; yield return FactoryFloor; yield return Office; yield return Screens;
            yield return Dyers; yield return Hatter; yield return DepartmentStore; yield return FashionShow;
            yield return FountainSquare; yield return BoatingPond; yield return FlowerBeds;
        }

        // ------------------------------------------------------------ work

        void Weavers()
        {
            var v = PlaceGood("Q1 weavers at their looms", 2, 4, () => (tribe.jobs >= 1 || TestAll) && Day, 6f, 50f, 5f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.5f, 2.6f), new Vector3(8f, 3f, 0.3f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 3.1f, 1.2f), new Vector3(8.4f, 0.2f, 3.4f), new Vector3(-8f, 0, 0));      // a lean-to roof over the work
            Color[] yarn = { new Color(0.75f, 0.15f, 0.12f), new Color(0.2f, 0.3f, 0.6f), new Color(0.9f, 0.75f, 0.3f), new Color(0.3f, 0.5f, 0.25f) };
            var beaters = new List<Transform>();
            for (int l = 0; l < 3; l++)
            {
                float x = -2.6f + l * 2.6f;
                for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Wood, new Vector3(x + (s == 0 ? -0.8f : 0.8f), 0.8f, 1.2f), new Vector3(0.1f, 1.6f, 0.1f));      // the frame
                P(tr, PrimitiveType.Cube, Wood, new Vector3(x, 1.6f, 1.2f), new Vector3(1.7f, 0.1f, 0.1f));
                P(tr, PrimitiveType.Cube, Cloth(yarn[l]), new Vector3(x, 1.05f, 1.22f), new Vector3(1.5f, 0.9f, 0.02f), default, false);      // the cloth growing on it
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.9f, 0.85f, 0.75f)), new Vector3(x, 1.55f, 1.24f), new Vector3(1.5f, 0.1f, 0.02f), default, false);      // warp threads at the top
                var b = new GameObject("Beater").transform; b.SetParent(tr, false); b.localPosition = new Vector3(x, 0.55f, 1f);
                P(b, PrimitiveType.Cube, Wood, Vector3.zero, new Vector3(1.6f, 0.06f, 0.06f));
                beaters.Add(b);
                Person(tr, "Sitting_Idle_Loop", new Vector3(x, 0.05f, 0.4f), 0f, false);
                P(tr, PrimitiveType.Cube, Planks, new Vector3(x, 0.4f, 0.4f), new Vector3(0.8f, 0.08f, 0.4f));
            }
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Sphere, Cloth(yarn[s % yarn.Length]), new Vector3(3.6f, 0.15f + (s / 3) * 0.25f, -0.5f + (s % 3) * 0.3f), Vector3.one * 0.28f, default, false);      // balls of yarn
            Person(tr, "Idle_Talking_Loop", new Vector3(-3.8f, 0, -1f), 60f);      // a buyer
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < beaters.Count; i++) beaters[i].localPosition = new Vector3(-2.6f + i * 2.6f, 0.55f, 1f + Mathf.Max(0f, Mathf.Sin(t * 3f + i * 2f)) * -0.25f); };
            v.look = L(v, new Vector3(0, 1f, 0.8f)); v.view = 10f;
        }

        void Watermill()
        {
            var v = PlaceGood("Q2 the watermill grinding", 3, 5, () => (tribe.jobs >= 2 || TestAll) && Day, 15f, 120f, 7f, 7f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 2f, 2f), new Vector3(6f, 4f, 4f));      // the mill house
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.3f, 2f), new Vector3(6.4f, 0.4f, 4.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f), new Vector3(-1f, 1f, -0.02f), new Vector3(1.2f, 2f, 0.04f), default, false);      // the open door
            // the leat and the wheel turning in it, on the front corner where it can be seen
            P(tr, PrimitiveType.Cube, PondWater, new Vector3(4.5f, 0.12f, -0.6f), new Vector3(5f, 0.1f, 1.6f), default, false);
            var wheel = new GameObject("Wheel").transform; wheel.SetParent(tr, false); wheel.localPosition = new Vector3(3.9f, 1.7f, -0.6f);
            P(wheel, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.4f, 0.5f, 0.4f), new Vector3(90f, 0, 0));
            for (int k = 0; k < 12; k++)
            {
                float a = k * 30f;
                P(wheel, PrimitiveType.Cube, Planks, Quaternion.Euler(0, 0, a) * new Vector3(0, 1.5f, 0), new Vector3(0.5f, 0.1f, 0.7f), new Vector3(0, 0, a));      // paddles
                P(wheel, PrimitiveType.Cube, Wood, Quaternion.Euler(0, 0, a) * new Vector3(0, 0.75f, 0), new Vector3(0.1f, 1.5f, 0.1f), new Vector3(0, 0, a), false);      // spokes
            }
            for (int k = 0; k < 24; k++) { float a = k * 15f; P(wheel, PrimitiveType.Cube, Wood, Quaternion.Euler(0, 0, a) * new Vector3(0, 1.45f, 0.3f), new Vector3(0.42f, 0.08f, 0.06f), new Vector3(0, 0, a), false); }      // the rim
            // outside: the millstone on show, sacks of flour, a cart waiting
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(-3.6f, 0.6f, -0.5f), new Vector3(1.4f, 0.12f, 1.4f), new Vector3(0, 0, 80f));
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Sphere, Cloth(new Color(1.05f, 1f, 0.92f)), new Vector3(-1.6f + (s % 3) * 0.6f, 0.35f + (s / 3) * 0.5f, -0.8f), new Vector3(0.55f, 0.65f, 0.45f));
            var miller = Person(tr, "Walk_Carry_Loop", new Vector3(0.6f, 0, -1.2f), 270f);
            if (miller != null) P(miller.transform, PrimitiveType.Sphere, Cloth(new Color(1.05f, 1f, 0.92f)), new Vector3(0, 1.75f, -0.1f), new Vector3(0.5f, 0.35f, 0.4f), default, false);      // a sack on his shoulder
            Person(tr, "Idle_Talking_Loop", new Vector3(-2.6f, 0, -2f), 30f);
            float t = 0f;
            v.tick = dt => { t += dt; wheel.localRotation = Quaternion.Euler(0, 0, -t * 25f); };
            v.look = L(v, new Vector3(0.5f, 1.6f, 0)); v.view = 14f;
        }

        void FactoryFloor()
        {
            var v = PlaceGood("Q3 the factory floor", 5, 6, () => tribe.jobs >= 3 || TestAll, 15f, 120f, 10f, 9f, 3.5f); if (v == null || !Footprint(v, 9f, 7f)) return;
            Paved(v, 12f); FaceFront(v); var tr = v.go.transform;
            // a shed cut open at the front: back wall with tall windows, saw-tooth roof
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 3f, 5f), new Vector3(16f, 6f, 0.4f));
            for (int w = 0; w < 5; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.62f, 0.6f), 0.9f), new Vector3(-6f + w * 3f, 3.5f, 4.78f), new Vector3(1.6f, 2.6f, 0.03f), default, false);
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Brick, new Vector3(s == 0 ? -8f : 8f, 3f, 1.5f), new Vector3(0.4f, 6f, 7f));
            for (int r = 0; r < 4; r++) P(tr, PrimitiveType.Cube, Roof, new Vector3(-6f + r * 4f, 6.3f, 1.5f), new Vector3(4f, 0.2f, 7.4f), new Vector3(0, 0, 18f));
            // the line shaft overhead with belts down to each machine
            var iron = Metal(new Color(0.3f, 0.3f, 0.32f));
            var shaft = new GameObject("Shaft").transform; shaft.SetParent(tr, false); shaft.localPosition = new Vector3(0, 5f, 2f);
            P(shaft, PrimitiveType.Cylinder, iron, Vector3.zero, new Vector3(0.15f, 7.5f, 0.15f), new Vector3(0, 0, 90f));
            var wheels = new List<Transform>();
            for (int m = 0; m < 5; m++)
            {
                float x = -6f + m * 3f;
                P(tr, PrimitiveType.Cube, iron, new Vector3(x, 0.7f, 2f), new Vector3(1.6f, 1.4f, 1.2f));      // the machine
                P(tr, PrimitiveType.Cube, Metal(new Color(0.5f, 0.45f, 0.35f)), new Vector3(x, 1.45f, 2f), new Vector3(1.3f, 0.1f, 0.9f));
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.18f, 0.15f)), new Vector3(x + 0.5f, 3.2f, 2f), new Vector3(0.12f, 3.6f, 0.03f), default, false);      // the belt
                var wh = new GameObject("Pulley").transform; wh.SetParent(tr, false); wh.localPosition = new Vector3(x + 0.5f, 1.5f, 2f);
                P(wh, PrimitiveType.Cylinder, iron, Vector3.zero, new Vector3(0.6f, 0.06f, 0.6f), new Vector3(90f, 0, 0));
                P(wh, PrimitiveType.Cube, Metal(new Color(0.8f, 0.75f, 0.6f)), new Vector3(0.22f, 0, 0), new Vector3(0.1f, 0.08f, 0.1f), default, false);
                wheels.Add(wh);
                Person(tr, "Idle_Loop", new Vector3(x, 0, 0.9f), 0f, m == 3 && era == 5);      // a child at the machine in the first age of factories
            }
            Person(tr, "Walk_Loop", new Vector3(-4f, 0, -1f), 90f);      // the foreman
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cube, Wood, new Vector3(6.5f, 0.35f + (c / 2) * 0.7f, -1f + (c % 2) * 0.8f), new Vector3(0.7f, 0.7f, 0.7f));      // crates of goods
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(0, 4.5f, 1f); l.type = LightType.Point; l.range = 14f; l.intensity = 1.2f; l.color = new Color(1f, 0.85f, 0.6f);
            float t = 0f;
            v.tick = dt => { t += dt; shaft.localRotation = Quaternion.Euler(t * 200f, 0, 90f); foreach (var w in wheels) w.localRotation = Quaternion.Euler(90f, 0, t * 300f); };
            v.look = L(v, new Vector3(0, 1.6f, 1.5f)); v.view = 17f;
        }

        void Office()
        {
            var v = PlaceGood("Q4 clerks in the office", 6, 7, () => (tribe.jobs >= 4 || TestAll) && Day && Wd != 6, 10f, 90f, 7f, 7f, 3f); if (v == null) return;
            Paved(v, 8f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.7f, 0.55f), 0.3f), new Vector3(0, 1.75f, 3.5f), new Vector3(10f, 3.5f, 0.3f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.7f, 0.55f), 0.3f), new Vector3(s == 0 ? -5f : 5f, 1.75f, 1f), new Vector3(0.3f, 3.5f, 5f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.02f, 1f), new Vector3(10f, 0.04f, 5f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 1f, 0.9f), 0.3f), new Vector3(0, 2.8f, 3.33f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(90f, 0, 0), false);      // the clock
            for (int c = 0; c < 3; c++) P(tr, PrimitiveType.Cube, Metal(new Color(0.45f, 0.5f, 0.45f)), new Vector3(3.6f + (c % 2) * 0.1f, 0.65f, 3f - c * 0.01f), new Vector3(0.6f, 1.3f, 0.6f));      // filing cabinets
            for (int r = 0; r < 2; r++) for (int d = 0; d < 3; d++)
            {
                var c = new Vector3(-3f + d * 2.4f, 0, 2f - r * 1.8f);
                P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.75f, 0), new Vector3(1.4f, 0.06f, 0.8f));
                for (int k = 0; k < 2; k++) P(tr, PrimitiveType.Cube, Wood, c + new Vector3(k == 0 ? -0.62f : 0.62f, 0.37f, 0), new Vector3(0.08f, 0.74f, 0.7f));
                P(tr, PrimitiveType.Cube, Metal(new Color(0.15f, 0.15f, 0.15f)), c + new Vector3(0, 0.85f, 0.05f), new Vector3(0.45f, 0.14f, 0.35f));      // the typewriter
                P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.08f, 1f), 0.2f), c + new Vector3(0.45f, 0.8f, 0.1f), new Vector3(0.3f, 0.05f, 0.4f), default, false);      // papers
                Person(tr, "Sitting_Idle_Loop", c + new Vector3(0, 0.05f, -0.55f), 0f);
            }
            Person(tr, "Walk_Formal_Loop", new Vector3(3.4f, 0, -1.4f), 270f);      // the manager walking the rows
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 11f;
        }

        void Screens()
        {
            var v = PlaceGood("Q5 rows of screens", 8, 10, () => tribe.jobs >= 5 || TestAll, 10f, 90f, 8f, 8f, 3f); if (v == null) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            var white = Paint(new Color(0.95f, 0.96f, 0.98f), 0.4f);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.87f, 0.9f), 0.5f), new Vector3(0, 0.02f, 1f), new Vector3(12f, 0.04f, 6f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.65f, 0.75f), 0.95f), new Vector3(0, 2f, 4f), new Vector3(12f, 4f, 0.1f));      // a glass wall
            var glow = GlowMat(new Color(0.55f, 0.75f, 1f), 1.8f);
            for (int r = 0; r < 3; r++) for (int d = 0; d < 4; d++)
            {
                var c = new Vector3(-4.2f + d * 2.8f, 0, 2.6f - r * 1.9f);
                P(tr, PrimitiveType.Cube, white, c + new Vector3(0, 0.74f, 0), new Vector3(1.6f, 0.05f, 0.75f));
                P(tr, PrimitiveType.Cube, Metal(new Color(0.6f, 0.6f, 0.62f)), c + new Vector3(0, 0.37f, 0), new Vector3(0.08f, 0.74f, 0.08f));
                P(tr, PrimitiveType.Cube, Paint(new Color(0.08f, 0.08f, 0.09f), 0.6f), c + new Vector3(0, 1.05f, 0.25f), new Vector3(0.65f, 0.42f, 0.03f));
                P(tr, PrimitiveType.Cube, glow, c + new Vector3(0, 1.05f, 0.23f), new Vector3(0.6f, 0.37f, 0.01f), default, false);      // the screen, lit
                var p = Person(tr, "Sitting_Idle_Loop", c + new Vector3(0, 0.05f, -0.45f), 0f);
                if (p != null && (r + d) % 2 == 0) P(p.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.5f), new Vector3(0, 1.72f, 0), new Vector3(0.36f, 0.04f, 0.06f), default, false);      // a headset
            }
            for (int k = 0; k < 3; k++) { P(tr, PrimitiveType.Cylinder, Paint(new Color(0.85f, 0.85f, 0.85f), 0.4f), new Vector3(5.4f, 0.35f, -1f + k * 1.2f), new Vector3(0.5f, 0.35f, 0.5f)); Canopy(tr, new Vector3(5.4f, 1.1f, -1f + k * 1.2f), 0.4f); }      // potted plants
            Person(tr, "Idle_Talking_Loop", new Vector3(-5.4f, 0, -1.6f), 60f);
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(-5.6f, 0.55f, -0.8f), new Vector3(0.4f, 0.55f, 0.4f));      // the water cooler
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 12f;
        }

        // ------------------------------------------------------------ fashion

        void Dyers()
        {
            var v = PlaceGood("Q6 the dyers' street", 3, 5, () => (tribe.fashion >= 1 || TestAll) && Day, 8f, 70f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            Color[] dyes = { new Color(1f, 0.2f, 0.18f), new Color(0.3f, 0.45f, 1f), new Color(1.1f, 0.85f, 0.2f), new Color(0.75f, 0.3f, 0.8f), new Color(0.4f, 0.8f, 0.35f) };
            for (int k = 0; k < 5; k++)
            {
                var c = new Vector3(-4f + k * 2f, 0, 0.8f);
                P(tr, PrimitiveType.Cylinder, Stone, c + new Vector3(0, 0.4f, 0), new Vector3(1.3f, 0.4f, 1.3f));      // the vat
                P(tr, PrimitiveType.Cylinder, Paint(dyes[k] * 0.8f, 0.9f), c + new Vector3(0, 0.81f, 0), new Vector3(1.1f, 0.01f, 1.1f), default, false);
            }
            for (int pz = 0; pz < 2; pz++)
            {
                for (int pole = 0; pole < 2; pole++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(pole == 0 ? -5.2f : 5.2f, 1.3f, 2.6f + pz * 1.4f), new Vector3(0.1f, 1.3f, 0.1f));
                P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 2.55f, 2.6f + pz * 1.4f), new Vector3(0.06f, 5.2f, 0.06f), new Vector3(0, 0, 90f), false);
                for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cube, Paint(dyes[(c + pz * 2) % dyes.Length], 0.3f), new Vector3(-4.4f + c * 1.75f, 1.75f, 2.6f + pz * 1.4f), new Vector3(1.5f, 1.6f, 0.03f), default, false);      // cloth drying
            }
            Person(tr, "Idle_Loop", new Vector3(-3f, 0, -0.2f), 0f);
            var w = Person(tr, "Idle_Loop", new Vector3(1f, 0, -0.2f), 0f);
            if (w != null) P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.1f, 0.5f), new Vector3(0.04f, 0.8f, 0.04f), new Vector3(40f, 0, 0), false);      // the stirring pole
            Person(tr, "Walk_Carry_Loop", new Vector3(4.6f, 0, -1f), 270f);
            v.look = L(v, new Vector3(0, 1.2f, 1.4f)); v.view = 12f;
        }

        void Hatter()
        {
            var v = PlaceGood("Q7 the hatter's window", 4, 6, () => (tribe.fashion >= 2 || TestAll) && Day, 6f, 60f, 5f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.5f, 0.78f, 0.56f), 0.1f), new Vector3(0, 2f, 1.2f), new Vector3(6f, 4f, 2.4f));      // the shop, painted green
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.8f, 0.6f), 0.8f), new Vector3(0.6f, 1.6f, -0.02f), new Vector3(3.4f, 1.8f, 0.04f), default, false);      // the window, lit inside
            P(tr, PrimitiveType.Cube, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(0, 3.4f, -0.05f), new Vector3(4.5f, 0.45f, 0.05f), default, false);      // the gilt sign
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2.2f, 1.1f, -0.03f), new Vector3(0.9f, 2.2f, 0.05f), default, false);      // the door
            Color[] felt = { new Color(0.15f, 0.12f, 0.1f), new Color(0.55f, 0.15f, 0.15f), new Color(0.75f, 0.65f, 0.45f), new Color(0.2f, 0.25f, 0.4f), new Color(0.95f, 0.9f, 0.8f) };
            for (int h = 0; h < 5; h++)
            {
                var c = new Vector3(-0.8f + h * 0.7f, 1.1f + (h % 2) * 0.45f, -0.08f);
                P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(0, -0.2f, 0), new Vector3(0.04f, 0.2f, 0.04f), default, false);
                if (h % 2 == 0) { P(tr, PrimitiveType.Cylinder, Cloth(felt[h]), c + new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.015f, 0.45f), default, false); P(tr, PrimitiveType.Cylinder, Cloth(felt[h]), c + new Vector3(0, 0.15f, 0), new Vector3(0.24f, 0.11f, 0.24f), default, false); }      // brimmed hats
                else { P(tr, PrimitiveType.Sphere, Cloth(felt[h]), c + new Vector3(0, 0.08f, 0), new Vector3(0.3f, 0.18f, 0.3f), default, false); P(tr, PrimitiveType.Sphere, Cloth(Banner[h % Banner.Length]), c + new Vector3(0.12f, 0.15f, 0), new Vector3(0.06f, 0.18f, 0.04f), default, false); }      // ladies' hats with a feather
            }
            for (int i = 0; i < 3; i++)
            {
                var p = Person(tr, i == 1 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-0.2f + i * 0.9f, 0, -1.4f), 180f + (i - 1) * 20f);
                if (p != null) P(p.transform, PrimitiveType.Cylinder, Cloth(felt[(i * 2) % felt.Length]), new Vector3(0, 1.84f, 0), new Vector3(0.36f, 0.02f, 0.36f), default, false);      // they wear hats too
            }
            v.look = L(v, new Vector3(0, 1.4f, -0.3f)); v.view = 8f;
        }

        void DepartmentStore()
        {
            var v = PlaceGood("Q8 the department store", 5, 7, () => (tribe.fashion >= 3 || TestAll) && Day, 15f, 120f, 10f, 9f, 3.5f); if (v == null || !Footprint(v, 9f, 7f)) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = PaleStone;
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 8f, 4f), new Vector3(16f, 16f, 8f));      // five floors
            for (int f = 1; f < 5; f++) for (int w = 0; w < 6; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.4f, 0.48f, 0.55f), 0.9f), new Vector3(-6.2f + w * 2.5f, 1.5f + f * 3.1f, -0.02f), new Vector3(1.4f, 1.9f, 0.04f), default, false);
            var lit = GlowMat(new Color(1f, 0.93f, 0.8f), 1.3f);
            for (int w = 0; w < 3; w++) P(tr, PrimitiveType.Cube, lit, new Vector3(-5.5f + w * 5.5f, 1.7f, -0.03f), new Vector3(4.2f, 2.6f, 0.04f), default, false);      // the big shop windows
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.12f, 0.12f)), new Vector3(0, 3.4f, -0.8f), new Vector3(15f, 0.15f, 1.6f), new Vector3(-12f, 0, 0));      // the awning
            P(tr, PrimitiveType.Cube, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(0, 15f, -0.1f), new Vector3(9f, 1.2f, 0.1f), default, false);      // the name over the top
            Color[] dress = { new Color(0.8f, 0.2f, 0.25f), new Color(0.2f, 0.3f, 0.55f), new Color(0.95f, 0.9f, 0.8f), new Color(0.15f, 0.15f, 0.15f) };
            for (int m = 0; m < 6; m++)
            {
                var c = new Vector3(-6.8f + m * 2.7f + (m / 2) * 0.1f, 0.4f, 0.3f);
                P(tr, PrimitiveType.Capsule, Cloth(dress[m % dress.Length]), c + new Vector3(0, 0.75f, 0), new Vector3(0.45f, 0.7f, 0.35f), default, false);      // mannequins in the windows
                P(tr, PrimitiveType.Sphere, Paint(new Color(0.95f, 0.9f, 0.85f), 0.6f), c + new Vector3(0, 1.6f, 0), Vector3.one * 0.22f, default, false);
            }
            var door = Person(tr, "Idle_Loop", new Vector3(2.6f, 0, -1f), 180f);      // the doorman in his cap
            if (door != null) P(door.transform, PrimitiveType.Cylinder, Cloth(new Color(0.15f, 0.18f, 0.35f)), new Vector3(0, 1.86f, 0), new Vector3(0.26f, 0.06f, 0.26f), default, false);
            for (int i = 0; i < 6; i++)
            {
                var p = Person(tr, i % 2 == 0 ? "Walk_Loop" : "Walk_Carry_Loop", new Vector3(-7f + i * 2.6f, 0, -2.4f - (i % 2) * 0.8f), i % 2 == 0 ? 90f : 270f, i == 4);
                if (p != null && i % 2 == 1) P(p.transform, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.4f), new Vector3(0.32f, 0.7f, 0), new Vector3(0.08f, 0.4f, 0.3f), default, false);      // shopping bags
            }
            v.look = L(v, new Vector3(0, 4f, 0)); v.view = 24f;
        }

        void FashionShow()
        {
            var v = PlaceGood("Q9 the fashion show", 7, 10, () => tribe.fashion >= 4 && (H > 18f || Night) || TestAll, 10f, 100f, 9f, 8f, 3f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            var black = Paint(new Color(0.06f, 0.06f, 0.07f), 0.6f);
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 0.4f, 0), new Vector3(2.2f, 0.8f, 12f));      // the runway
            var edge = GlowMat(new Color(1f, 0.95f, 0.9f), 2.5f);
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, edge, new Vector3(s == 0 ? -1.12f : 1.12f, 0.81f, 0), new Vector3(0.04f, 0.03f, 12f), default, false);      // lit edges
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 2.5f, 6.4f), new Vector3(6f, 5f, 0.4f));      // the backdrop
            P(tr, PrimitiveType.Cube, GlowMat(new Color(0.9f, 0.4f, 0.6f), 1.6f), new Vector3(0, 3.6f, 6.18f), new Vector3(3f, 0.5f, 0.02f), default, false);      // the name in lights
            Color[] looks = { new Color(0.9f, 0.1f, 0.2f), new Color(1.1f, 1.08f, 1.02f), new Color(0.1f, 0.1f, 0.12f) };
            var models = new List<Transform>();
            for (int m = 0; m < 3; m++)
            {
                var p = Person(tr, "Walk_Formal_Loop", new Vector3(0, 0.8f, 5f - m * 4f), 180f);
                if (p == null) continue;
                P(p.transform, PrimitiveType.Cylinder, Cloth(looks[m]), new Vector3(0, 0.75f, 0), new Vector3(0.55f, 0.55f, 0.5f), default, false);      // the gown
                models.Add(p.transform);
            }
            // the audience on both sides and the photographers at the end
            for (int s = 0; s < 2; s++) for (int i = 0; i < 7; i++) Person(tr, "Sitting_Idle_Loop", new Vector3(s == 0 ? -2.4f : 2.4f, 0.05f, -4.5f + i * 1.4f), s == 0 ? 90f : 270f);
            var flashes = new List<GameObject>();
            for (int i = 0; i < 4; i++)
            {
                var ph = Person(tr, "Crouch_Idle_Loop", new Vector3(-1.5f + i, 0, -7f), 0f);
                var f = P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 1f, 1f), 6f), new Vector3(-1.5f + i, 1.1f, -6.6f), Vector3.one * 0.18f, default, false);
                flashes.Add(f);
            }
            for (int k = 0; k < 2; k++) { var l = new GameObject("Spot").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(0, 5f, -2f + k * 5f); l.type = LightType.Point; l.range = 12f; l.intensity = 2f; l.color = new Color(1f, 0.95f, 0.9f); }
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int i = 0; i < models.Count; i++)
                {
                    float ph = (t * 0.09f + i / 3f) % 1f;       // down the runway, a turn, and back
                    float z = ph < 0.5f ? Mathf.Lerp(5.5f, -5.5f, ph * 2f) : Mathf.Lerp(-5.5f, 5.5f, (ph - 0.5f) * 2f);
                    models[i].localPosition = new Vector3(ph < 0.5f ? -0.4f : 0.4f, 0.8f, z);
                    models[i].localRotation = Quaternion.Euler(0, ph < 0.5f ? 180f : 0f, 0);
                }
                for (int i = 0; i < flashes.Count; i++) flashes[i].SetActive(Mathf.Repeat(t * 1.3f + i * 0.37f, 1f) < 0.08f);
            };
            v.look = L(v, new Vector3(0, 1.4f, 0)); v.view = 16f;
        }

        // ------------------------------------------------------------ parks and squares

        /// <summary>Water you can see from the air: a glossy deep-blue surface.</summary>
        static Material PondWater => Paint(new Color(0.18f, 0.32f, 0.38f), 0.97f);

        void FountainSquare()
        {
            var v = PlaceGood("Q10 the fountain square", 4, 10, () => tribe.park >= 1 || TestAll, 4f, 60f, 9f, 13f, 2.5f); if (v == null) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 0.03f, 0), new Vector3(16f, 0.03f, 16f), default, false);      // the paving
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 0.35f, 0), new Vector3(5f, 0.35f, 5f));      // the basin
            P(tr, PrimitiveType.Cylinder, PondWater, new Vector3(0, 0.66f, 0), new Vector3(4.5f, 0.01f, 4.5f), default, false);
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 1.3f, 0), new Vector3(0.5f, 1f, 0.5f));
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 2.2f, 0), new Vector3(1.6f, 0.1f, 1.6f));      // the upper bowl
            // the jets: thin pale columns that rise and fall a little, and the spill from the bowl
            var water = GlowMat(new Color(0.75f, 0.88f, 1f), 0.9f);
            var jets = new List<Transform>();
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * Mathf.Deg2Rad;
                var j = P(tr, PrimitiveType.Cylinder, water, new Vector3(Mathf.Cos(a) * 1.8f, 1.1f, Mathf.Sin(a) * 1.8f), new Vector3(0.07f, 0.45f, 0.07f), new Vector3(Mathf.Sin(a) * 18f, 0, -Mathf.Cos(a) * 18f), false).transform;
                jets.Add(j);
            }
            var top = P(tr, PrimitiveType.Cylinder, water, new Vector3(0, 3f, 0), new Vector3(0.1f, 0.8f, 0.1f), default, false).transform;
            P(tr, PrimitiveType.Cylinder, water, new Vector3(0, 1.5f, 0), new Vector3(1.55f, 0.6f, 1.55f), default, false).GetComponent<Renderer>().sharedMaterial = GlowMat(new Color(0.75f, 0.88f, 1f), 0.35f);      // the veil falling from the bowl
            // benches round it, people sitting, children at the rim
            for (int b = 0; b < 6; b++)
            {
                float a = (b * 60f + 30f) * Mathf.Deg2Rad; var c = new Vector3(Mathf.Cos(a) * 5.6f, 0, Mathf.Sin(a) * 5.6f); float yaw = Mathf.Atan2(-c.x, -c.z) * Mathf.Rad2Deg;
                var bench = new GameObject("Bench").transform; bench.SetParent(tr, false); bench.localPosition = c; bench.localRotation = Quaternion.Euler(0, yaw, 0);
                P(bench, PrimitiveType.Cube, Planks, new Vector3(0, 0.42f, 0), new Vector3(1.8f, 0.08f, 0.45f));
                P(bench, PrimitiveType.Cube, Planks, new Vector3(0, 0.72f, -0.22f), new Vector3(1.8f, 0.4f, 0.06f));
                if (b % 2 == 0) Person(bench, b == 2 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-0.4f, 0.05f, 0), 0f);
                if (b == 0) Person(bench, "Sitting_Talking_Loop", new Vector3(0.4f, 0.05f, 0), 0f);
            }
            for (int k = 0; k < 3; k++) Person(tr, k == 1 ? "Crouch_Idle_Loop" : "Idle_Loop", new Vector3(-2.8f + k * 0.9f, 0, -2.9f), 0f, true);
            for (int k = 0; k < 4; k++) Person(tr, "Walk_Loop", new Vector3(-6.5f + k * 4f, 0, 6.5f - (k % 2) * 13f), k % 2 == 0 ? 90f : 270f, k == 3);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int k = 0; k < jets.Count; k++) jets[k].localScale = new Vector3(0.07f, 0.4f + Mathf.Sin(t * 2.3f + k) * 0.06f, 0.07f);
                top.localScale = new Vector3(0.1f, 0.75f + Mathf.Sin(t * 3.1f) * 0.1f, 0.1f);
            };
            v.look = L(v, new Vector3(0, 1.2f, 0)); v.view = 15f;
        }

        void BoatingPond()
        {
            var v = PlaceGood("Q11 rowing boats on the park pond", 5, 10, () => (tribe.park >= 2 || TestAll) && Day && Dry, 20f, 200f, 12f, 11f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("dirt", 2f, new Color(0.75f, 0.68f, 0.55f)), new Vector3(0, 0.02f, 0), new Vector3(20f, 0.02f, 15f), default, false);      // the gravel walk round it
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.06f, 0), new Vector3(17f, 0.06f, 12f), default, false);      // the stone rim
            P(tr, PrimitiveType.Cylinder, PondWater, new Vector3(0, 0.1f, 0), new Vector3(16.4f, 0.02f, 11.4f), default, false);
            var boats = new List<Transform>();
            Color[] hulls = { new Color(0.8f, 0.2f, 0.15f), new Color(0.2f, 0.35f, 0.6f), new Color(0.95f, 0.9f, 0.8f) };
            for (int b = 0; b < 3; b++)
            {
                var boat = new GameObject("Boat").transform; boat.SetParent(tr, false);
                P(boat, PrimitiveType.Capsule, Paint(hulls[b], 0.6f), new Vector3(0, 0.15f, 0), new Vector3(0.9f, 1.3f, 0.35f), new Vector3(90f, 0, 0));
                P(boat, PrimitiveType.Cube, Planks, new Vector3(0, 0.33f, 0), new Vector3(0.7f, 0.04f, 1.8f), default, false);
                var rower = Person(boat, "Sitting_Idle_Loop", new Vector3(0, 0.2f, -0.2f), 0f);
                if (b != 1) Person(boat, "Sitting_Talking_Loop", new Vector3(0, 0.2f, 0.6f), 180f, b == 2);
                for (int o = 0; o < 2; o++) P(boat, PrimitiveType.Cube, Wood, new Vector3(o == 0 ? -0.9f : 0.9f, 0.3f, -0.1f), new Vector3(1.2f, 0.03f, 0.08f), new Vector3(0, o == 0 ? 15f : -15f, o == 0 ? 10f : -10f), false);      // the oars
                boats.Add(boat);
            }
            // ducks, a jetty with boats to hire, flower beds and benches round the walk
            for (int d = 0; d < 7; d++) { var duck = P(tr, PrimitiveType.Sphere, Paint(d % 3 == 0 ? new Color(0.25f, 0.4f, 0.25f) : new Color(0.55f, 0.45f, 0.35f), 0.4f), new Vector3(-5f + d * 0.6f, 0.17f, -3.5f + (d % 2) * 0.5f), new Vector3(0.2f, 0.15f, 0.3f), new Vector3(0, d * 40f, 0), false); }
            P(tr, PrimitiveType.Cube, Planks, new Vector3(7.5f, 0.25f, 0), new Vector3(3f, 0.1f, 1.4f));
            Person(tr, "Idle_Loop", new Vector3(8.4f, 0.3f, 0.3f), 270f);
            Color[] fl = { new Color(0.9f, 0.15f, 0.2f), new Color(1f, 0.8f, 0.15f), new Color(0.7f, 0.3f, 0.8f), new Color(1.05f, 1.05f, 1f) };
            for (int k = 0; k < 40; k++) { float a = k * 0.157f + 3.3f; if (Mathf.Sin(a) > -0.3f) continue; P(tr, PrimitiveType.Sphere, Paint(fl[k % fl.Length], 0.4f), new Vector3(Mathf.Cos(a) * 9.6f, 0.2f, Mathf.Sin(a) * 7.2f), Vector3.one * 0.35f, default, false); }
            for (int k = 0; k < 3; k++) Person(tr, "Walk_Loop", new Vector3(-4f + k * 4f, 0, -7.6f), 90f, k == 1);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int b = 0; b < boats.Count; b++)
                {
                    float a = t * 0.06f * (b % 2 == 0 ? 1f : -1f) + b * 2.1f;
                    float rx = 4f + b * 1.1f, rz = 2.4f + b * 0.8f;
                    boats[b].localPosition = new Vector3(Mathf.Cos(a) * rx, 0.05f + Mathf.Sin(t * 1.3f + b) * 0.02f, Mathf.Sin(a) * rz);
                    var dir = new Vector3(-Mathf.Sin(a) * rx, 0, Mathf.Cos(a) * rz) * (b % 2 == 0 ? 1f : -1f);
                    boats[b].localRotation = Quaternion.LookRotation(dir);
                }
            };
            v.look = L(v, new Vector3(0, 0.6f, 0)); v.view = 22f;
        }

        void FlowerBeds()
        {
            var v = PlaceGood("Q12 the gardener and the flower beds", 4, 10, () => (tribe.park >= 1 || TestAll) && Day, 6f, 60f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var soil = StructureVisuals.Mat("dirt", 2f, new Color(0.55f, 0.42f, 0.32f));
            Color[] fl = { new Color(0.9f, 0.12f, 0.18f), new Color(1f, 0.75f, 0.1f), new Color(0.65f, 0.3f, 0.85f), new Color(1.05f, 1.05f, 1f), new Color(1f, 0.45f, 0.6f) };
            for (int bed = 0; bed < 3; bed++)
            {
                var c = new Vector3(-3.5f + bed * 3.5f, 0, 0.5f);
                P(tr, PrimitiveType.Cylinder, soil, c + new Vector3(0, 0.08f, 0), new Vector3(2.8f, 0.08f, 2.8f));
                for (int k = 0; k < 30; k++)
                {
                    float a = k * 2.399f, r = 0.2f + (k % 6) * 0.2f;
                    var col = fl[(bed + (r > 0.8f ? 1 : 0) + (k % 7 == 0 ? 2 : 0)) % fl.Length];
                    P(tr, PrimitiveType.Sphere, Paint(col, 0.4f), c + new Vector3(Mathf.Cos(a) * r, 0.25f, Mathf.Sin(a) * r), Vector3.one * 0.2f, default, false);
                    if (k % 3 == 0) P(tr, PrimitiveType.Sphere, LeafMat, c + new Vector3(Mathf.Cos(a + 0.4f) * r, 0.16f, Mathf.Sin(a + 0.4f) * r), new Vector3(0.22f, 0.1f, 0.22f), default, false);
                }
            }
            for (int h = 0; h < 8; h++) P(tr, PrimitiveType.Cube, LeafMat, new Vector3(-5.6f + h * 1.6f, 0.45f, 3f), new Vector3(1.6f, 0.9f, 0.8f));      // the clipped hedge behind
            var g = Person(tr, "Kneeling_Loop", new Vector3(0.6f, 0, -1.2f), 20f);      // the gardener
            if (g != null) P(g.transform, PrimitiveType.Cylinder, Cloth(new Color(0.75f, 0.62f, 0.35f)), new Vector3(0, 1.45f, 0), new Vector3(0.45f, 0.03f, 0.45f), default, false);      // straw hat
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.35f, 0.5f, 0.35f)), new Vector3(1.3f, 0.18f, -1.4f), new Vector3(0.3f, 0.18f, 0.3f));      // the watering can
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2.5f, 0.3f, -1.6f), new Vector3(0.6f, 0.3f, 1.2f));      // the wheelbarrow
            Person(tr, "Walk_Loop", new Vector3(-4.5f, 0, -2.6f), 90f);
            Person(tr, "Idle_Talking_Loop", new Vector3(4.5f, 0, -2f), 230f);
            v.look = L(v, new Vector3(0, 0.6f, 0.5f)); v.view = 10f;
        }
    }
}
