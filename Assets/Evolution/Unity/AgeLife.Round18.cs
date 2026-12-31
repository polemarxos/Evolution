using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eighteen in the towns: inventions shown off (the steam carriage, the first car behind its red flag,
    /// the flying machine's hop, the first radio), the science fair; the flood in the streets, the quake's rubble and the
    /// rescue, the rebuilding; the rocket works, children's model rockets, the astronauts' parade and the space museum.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round18Builders()
        {
            yield return SteamCarriage; yield return FirstCar; yield return FlyingMachine; yield return FirstRadio; yield return ScienceFair;
            yield return FloodStreets; yield return QuakeRescue; yield return Rebuilding;
            yield return AstronautParade; yield return RocketWorks; yield return SpaceMuseum; yield return ModelRockets;
        }

        bool Showing(string what) { var d = sim.DemoNow(tribe); return d == "all" || d == what; }

        // ------------------------------------------------------------ inventions

        void SteamCarriage()
        {
            var v = V("N1 the steam carriage in the square", 5, 6, () => Showing("steam carriage") || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(149); ClearPath(path);
            var car = new GameObject("Steam carriage"); car.transform.SetParent(v.go.transform, false); var ct = car.transform;
            var black = Paint(new Color(0.1f, 0.1f, 0.11f), 0.6f); var brass = Metal(new Color(1.1f, 0.85f, 0.4f));
            P(ct, PrimitiveType.Cube, Wood, new Vector3(0, 0.9f, 0), new Vector3(1.6f, 0.15f, 3.2f));
            P(ct, PrimitiveType.Cylinder, black, new Vector3(0, 1.5f, 1f), new Vector3(0.9f, 0.6f, 0.9f));      // the boiler, upright
            P(ct, PrimitiveType.Cylinder, black, new Vector3(0, 2.6f, 1f), new Vector3(0.25f, 0.6f, 0.25f));      // the chimney
            P(ct, PrimitiveType.Cylinder, brass, new Vector3(0, 2.1f, 1f), new Vector3(0.95f, 0.05f, 0.95f), default, false);
            Smoke(ct, new Vector3(0, 3.3f, 1f), 6f, 1.2f, new Color(0.85f, 0.85f, 0.85f, 0.6f), 4f, 1.2f);
            for (int w = 0; w < 4; w++) P(ct, PrimitiveType.Cylinder, Wood, new Vector3(w % 2 == 0 ? -0.85f : 0.85f, 0.55f, w < 2 ? -1.1f : 1.1f), new Vector3(1.1f, 0.06f, 1.1f), new Vector3(0, 0, 90f), false);
            Person(ct, "Sitting_Idle_Loop", new Vector3(0, 0.98f, -0.8f), 0f);      // the engineer at the tiller
            Walk(car, path, 1.3f, Lane, 0.4f);
            for (int i = 0; i < 12; i++) Walker(v, i % 3 == 0 ? "Jog_Fwd_Loop" : "Walk_Loop", path, 1.3f, 0.392f - (i % 4) * 0.004f - (i / 4) * 0.003f, i % 3 == 1);      // the town following it
            LookAtWalker(v, car, 2f); v.view = 13f;
        }

        void FirstCar()
        {
            var v = V("N2 the first car behind its red flag", 6, 7, () => Showing("motor car") || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(151); ClearPath(path);
            var car = new GameObject("Motor car"); car.transform.SetParent(v.go.transform, false); var ct = car.transform;
            var body = Paint(new Color(0.35f, 0.08f, 0.08f), 0.8f); var brass = Metal(new Color(1.1f, 0.85f, 0.4f));
            P(ct, PrimitiveType.Cube, body, new Vector3(0, 0.95f, 0), new Vector3(1.4f, 0.5f, 2.6f));
            P(ct, PrimitiveType.Cube, body, new Vector3(0, 1.25f, -0.5f), new Vector3(1.3f, 0.4f, 0.9f));      // the seat back
            P(ct, PrimitiveType.Cylinder, brass, new Vector3(0, 1.1f, 1.35f), new Vector3(0.4f, 0.05f, 0.4f), new Vector3(90f, 0, 0), false);      // the lamp
            for (int w = 0; w < 4; w++) P(ct, PrimitiveType.Cylinder, Paint(new Color(0.15f, 0.12f, 0.1f), 0.3f), new Vector3(w % 2 == 0 ? -0.75f : 0.75f, 0.45f, w < 2 ? -0.9f : 0.9f), new Vector3(0.9f, 0.05f, 0.9f), new Vector3(0, 0, 90f), false);
            var driver = Person(ct, "Sitting_Idle_Loop", new Vector3(-0.3f, 0.85f, -0.4f), 0f);
            if (driver != null) P(driver.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.8f), new Vector3(0, 1.62f, 0.12f), new Vector3(0.3f, 0.08f, 0.05f), default, false);      // goggles
            Walk(car, path, 1.2f, Lane, 0.4f);
            var flag = Walker(v, "Walk_Formal_Loop", path, 1.2f, 0.406f);      // the man walking in front with the red flag
            if (flag != null) { P(flag.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.6f, 0.15f), new Vector3(0.025f, 0.8f, 0.025f), default, false); P(flag.transform, PrimitiveType.Cube, Cloth(new Color(0.9f, 0.1f, 0.1f)), new Vector3(0.5f, 2.25f, 0.15f), new Vector3(0.5f, 0.35f, 0.02f), default, false); }
            for (int i = 0; i < 8; i++) Person(v.go.transform, i % 2 == 0 ? "Idle_FoldArms_Loop" : "Idle_Talking_Loop", path[Mathf.Min(path.Count - 1, 2 + i)] - v.go.transform.position + new Vector3(Lane + 3f, 0, 0), 270f, i == 3);
            LookAtWalker(v, car, 1.4f); v.view = 10f;
        }

        void FlyingMachine()
        {
            var v = PlaceGood("N3 the flying machine's first hop", 6, 7, () => Showing("flying machine") || TestAll, 60f, 260f, 15f, 15f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var plane = new GameObject("Flyer").transform; plane.SetParent(tr, false);
            var canvas = Cloth(new Color(0.95f, 0.9f, 0.78f));
            for (int w = 0; w < 2; w++) P(plane, PrimitiveType.Cube, canvas, new Vector3(0, 0.6f + w * 1.4f, 0), new Vector3(10f, 0.06f, 1.6f));      // two wings
            for (int s = 0; s < 6; s++) P(plane, PrimitiveType.Cylinder, Wood, new Vector3(-4.5f + s * 1.8f, 1.3f, 0), new Vector3(0.05f, 0.7f, 0.05f), default, false);      // struts
            P(plane, PrimitiveType.Cube, Wood, new Vector3(0, 0.6f, -2.5f), new Vector3(0.1f, 0.1f, 4f));
            P(plane, PrimitiveType.Cube, canvas, new Vector3(0, 1f, -4.4f), new Vector3(2.4f, 0.05f, 0.9f));      // the tail
            var prop = new GameObject("Propeller").transform; prop.SetParent(plane, false); prop.localPosition = new Vector3(0, 1.3f, -0.9f);
            P(prop, PrimitiveType.Cube, Wood, Vector3.zero, new Vector3(0.12f, 2.2f, 0.05f));
            Person(plane, "Sitting_Idle_Loop", new Vector3(0, 0.25f, 0.2f), 180f);      // the pilot lying on the lower wing
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.08f, -4f), new Vector3(0.4f, 0.16f, 22f));      // the launching rail
            for (int i = 0; i < 12; i++) Person(tr, i % 4 == 0 ? "Jog_Fwd_Loop" : "Idle_Loop", new Vector3(-8f + (i % 6) * 1.5f, 0, -8f - (i / 6) * 1.3f), 20f, i % 5 == 2);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float ph = (t * 0.08f) % 1f;      // along the rail, up for a while, down again
                float z = Mathf.Lerp(-12f, 12f, ph), y = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01((ph - 0.3f) / 0.6f) * Mathf.PI)) * 3f;
                plane.localPosition = new Vector3(0, 0.2f + y, z); plane.localRotation = Quaternion.Euler(-y * 2f, 180f, 0);
                prop.localRotation = Quaternion.Euler(0, 0, t * 900f);
            };
            v.look = L(v, new Vector3(0, 1.8f, 0)); v.view = 22f;
        }

        void FirstRadio()
        {
            var v = PlaceGood("N4 the town hearing the first radio", 6, 7, () => Showing("radio") || TestAll, 4f, 40f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 1.6f, 1.2f), new Vector3(0.2f, 1.6f, 0.2f));      // the pole
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.6f, 0.35f)), new Vector3(0, 3.1f, 0.95f), new Vector3(0.8f, 0.5f, 0.8f), new Vector3(70f, 0, 0));      // the horn loudspeaker
            P(tr, PrimitiveType.Cube, Wood, new Vector3(1.2f, 0.45f, 1.2f), new Vector3(0.9f, 0.9f, 0.6f));      // the set on a table
            P(tr, PrimitiveType.Cylinder, GlowMat(new Color(1f, 0.7f, 0.3f), 1.5f), new Vector3(1.2f, 0.8f, 0.89f), new Vector3(0.15f, 0.01f, 0.15f), new Vector3(90f, 0, 0), false);
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(1.2f, 4f, 1.4f), new Vector3(0.04f, 3f, 0.04f), default, false);      // the aerial wire
            Person(tr, "Idle_Talking_Loop", new Vector3(1.2f, 0, 0.6f), 180f);      // the man who brought it
            for (int i = 0; i < 18; i++) { float a = -1.1f + (i % 9) * 0.27f, r = 3f + (i / 9) * 1.4f; Person(tr, i % 5 == 2 ? "Idle_FoldArms_Loop" : "Idle_Loop", new Vector3(Mathf.Sin(a) * r, 0, 1.2f - Mathf.Cos(a) * r), a * Mathf.Rad2Deg, i % 6 == 3); }
            v.look = L(v, new Vector3(0, 1.6f, 0.4f)); v.view = 11f;
        }

        void ScienceFair()
        {
            var v = PlaceGood("N5 the science fair", 5, 10, () => sim.ScienceFair(tribe) || TestAll, 6f, 60f, 7f, 7f); if (v == null) return;
            Paved(v, 8f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2f, 3f), new Vector3(10f, 4f, 0.3f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, -0.1f, 1f), new Vector3(10f, 0.24f, 5f), default, false);
            for (int t = 0; t < 4; t++)
            {
                var c = new Vector3(-3.6f + t * 2.4f, 0, 1.8f);
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.93f, 0.88f)), c + new Vector3(0, 0.75f, 0), new Vector3(2f, 0.05f, 0.9f));
                P(tr, PrimitiveType.Cube, Paint(Banner[t % Banner.Length], 0.3f), c + new Vector3(0, 1.4f, 0.4f), new Vector3(1.4f, 1f, 0.03f), default, false);      // the poster board
                if (t == 0) { P(tr, PrimitiveType.Capsule, Paint(new Color(0.55f, 0.4f, 0.3f), 0.3f), c + new Vector3(0, 1f, 0), new Vector3(0.6f, 0.3f, 0.6f)); Smoke(tr, c + new Vector3(0, 1.3f, 0), 3f, 0.5f, new Color(0.9f, 0.5f, 0.3f, 0.6f), 2f, 0.6f); }      // the volcano
                else if (t == 1) for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Sphere, Paint(Banner[(k + 2) % Banner.Length], 0.6f), c + new Vector3(Mathf.Cos(k * 1.57f) * 0.5f, 1f, Mathf.Sin(k * 1.57f) * 0.3f), Vector3.one * (0.12f + k * 0.04f), default, false);      // the planets
                else if (t == 2) { P(tr, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.7f, 0.72f)), c + new Vector3(-0.3f, 0.95f, 0), new Vector3(0.25f, 0.2f, 0.25f)); P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.95f, 0.7f), 3f), c + new Vector3(0.3f, 1f, 0), Vector3.one * 0.2f, default, false); }      // a battery and a bulb
                else P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 1f, 0), new Vector3(0.6f, 0.4f, 0.4f));      // a model bridge
                Person(tr, "Idle_Talking_Loop", c + new Vector3(0, 0, 0.9f), 180f, true);      // the young scientist explaining
                P(tr, PrimitiveType.Cylinder, t == 1 ? Metal(new Color(1.1f, 0.85f, 0.4f)) : Cloth(new Color(0.2f, 0.35f, 0.8f)), c + new Vector3(0.7f, 1.7f, 0.43f), new Vector3(0.18f, 0.01f, 0.18f), new Vector3(90f, 0, 0), false);      // ribbons
            }
            for (int i = 0; i < 9; i++) Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-4f + i, 0, -0.4f - (i % 2) * 0.9f), (i % 3 - 1) * 25f, i % 4 == 1);
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 11f;
        }

        // ------------------------------------------------------------ disasters

        void FloodStreets()
        {
            var v = V("N6 the flood in the streets", 3, 10, () => sim.FloodNow(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(157); ClearPath(path);
            // muddy water over the street, a hand deep at the sides and waist deep in the middle
            var water = Paint(new Color(0.62f, 0.55f, 0.4f), 0.9f);
            var tr = v.go.transform;
            for (int k = 0; k + 1 < path.Count && k < 14; k++)
            {
                var a = path[k]; var b = path[k + 1]; var mid = (a + b) * 0.5f; float len = Vector3.Distance(a, b);
                var seg = P(tr, PrimitiveType.Cube, water, Vector3.zero, new Vector3(Lane * 2f + 8f, 0.04f, len + 0.5f), default, false).transform;
                seg.position = mid + Vector3.up * 0.6f; seg.rotation = Quaternion.LookRotation(b - a);
            }
            var boat = new GameObject("Boat"); boat.transform.SetParent(tr, false);
            P(boat.transform, PrimitiveType.Capsule, Paint(new Color(0.55f, 0.35f, 0.2f), 0.5f), new Vector3(0, 0.75f, 0), new Vector3(0.9f, 1.3f, 0.35f), new Vector3(90f, 0, 0));
            Person(boat.transform, "Sitting_Idle_Loop", new Vector3(0, 0.6f, -0.3f), 0f);      // rowing
            Person(boat.transform, "Sitting_Talking_Loop", new Vector3(0, 0.6f, 0.6f), 180f);      // an old woman taken out
            Walk(boat, path, 0.7f, Lane - 1f, 0.4f);
            for (int i = 0; i < 6; i++)
            {
                var w = Walker(v, "Walk_Loop", path, 0.4f, 0.37f + i * 0.012f, i == 4);
                if (w != null) w.transform.localPosition += Vector3.down * 0.4f;      // wading
            }
            for (int s = 0; s < 8; s++) { var q = path[Mathf.Min(path.Count - 1, 1 + s)]; var b2 = P(tr, PrimitiveType.Capsule, Sandbag, Vector3.zero, new Vector3(0.45f, 0.45f, 0.3f), new Vector3(0, 0, 90f)).transform; b2.position = q + new Vector3(Lane + 3f, 0.7f, (s % 2) * 0.5f); }      // sandbags at a doorway
            LookAtWalker(v, boat, 1.5f); v.view = 12f;
        }

        void QuakeRescue()
        {
            var v = PlaceGood("N7 digging in the rubble after the quake", 3, 10, () => sim.RubbleNow(tribe) || TestAll, 6f, 60f, 7f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var wall = era <= 4 ? Stone : Brick;
            P(tr, PrimitiveType.Cube, wall, new Vector3(-2.5f, 1.4f, 2f), new Vector3(3f, 2.8f, 0.4f), new Vector3(0, 0, 8f));      // what still stands, leaning
            for (int r = 0; r < 26; r++) P(tr, PrimitiveType.Cube, r % 4 == 0 ? Wood : wall, new Vector3(-1.5f + (r % 7) * 0.7f, 0.2f + (r / 7) * 0.3f, 0.5f + (r % 3) * 0.6f), new Vector3(0.6f + (r % 3) * 0.2f, 0.3f, 0.5f), new Vector3(r * 17f, r * 41f, r * 11f));      // the heap
            P(tr, PrimitiveType.Cube, Roof, new Vector3(1f, 0.9f, 1.2f), new Vector3(3f, 0.15f, 2.4f), new Vector3(25f, 10f, 15f));      // a fallen roof
            Smoke(tr, new Vector3(0, 0.8f, 0.8f), 3f, 2f, new Color(0.7f, 0.65f, 0.6f, 0.45f), 5f, 0.5f);      // dust
            var vest = Paint(new Color(1.1f, 0.5f, 0.05f), 0.4f);
            for (int i = 0; i < 6; i++)
            {
                var p = Person(tr, i % 3 == 0 ? "Crouch_Idle_Loop" : i % 3 == 1 ? "Kneeling_Loop" : "Idle_Loop", new Vector3(-1.8f + i * 0.8f, 0.5f, 0f - (i % 2) * 0.6f), 0f);
                if (p != null && era >= 6) P(p.transform, PrimitiveType.Cube, vest, new Vector3(0, 1.25f, 0), new Vector3(0.46f, 0.5f, 0.3f), default, false);
            }
            // the stretcher carried away, and a dog sniffing in the rubble
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.85f, 0.85f, 0.8f)), new Vector3(3.2f, 0.85f, -1.5f), new Vector3(0.6f, 0.06f, 2f));
            Person(tr, "Walk_Carry_Loop", new Vector3(3.2f, 0, -0.4f), 180f); Person(tr, "Walk_Carry_Loop", new Vector3(3.2f, 0, -2.6f), 180f);
            if (cv != null) Beast(tr, "dog", new Vector3(0.6f, 0.9f, 0.9f), 210f, 0.9f, new Color(0.3f, 0.25f, 0.2f));
            if (era >= 6) { P(tr, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.45f, 0.75f)), new Vector3(-4.5f, 1f, -2.5f), new Vector3(3f, 2f, 3f), new Vector3(0, 30f, 0)); }      // a relief tent
            v.look = L(v, new Vector3(0, 0.8f, 0.5f)); v.view = 11f;
        }

        void Rebuilding()
        {
            var v = PlaceGood("N8 rebuilding after the disaster", 3, 10, () => sim.RebuildNow(tribe) || TestAll, 6f, 60f, 7f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var wall = era <= 4 ? Stone : Brick;
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 0.9f, 1.8f), new Vector3(6f, 1.8f, 0.35f));      // the new walls, half up
            P(tr, PrimitiveType.Cube, wall, new Vector3(-2.8f, 0.6f, 0.5f), new Vector3(0.35f, 1.2f, 2.6f));
            for (int p = 0; p < 4; p++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-2.5f + p * 1.7f, 1.8f, 0.8f), new Vector3(0.1f, 1.8f, 0.1f));      // the new frame
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 3.55f, 0.8f), new Vector3(5.5f, 0.12f, 0.12f));
            for (int s = 0; s < 8; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(2.6f + (s % 2) * 0.5f, 0.2f + (s / 2) * 0.35f, -1.4f), new Vector3(0.45f, 0.3f, 0.3f));      // a pile of salvaged bricks
            P(tr, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0, 3.7f, 0.82f), new Vector3(0.6f, 0.4f, 0.02f), default, false);      // a flag on the ridge pole
            for (int i = 0; i < 6; i++) Person(tr, i % 3 == 0 ? "Walk_Carry_Loop" : i % 3 == 1 ? "Crouch_Idle_Loop" : "Idle_Talking_Loop", new Vector3(-2f + i * 0.9f, 0, -0.6f - (i % 2) * 0.8f), i * 50f, i == 4);
            v.look = L(v, new Vector3(0, 1.4f, 0.5f)); v.view = 11f;
        }

        // ------------------------------------------------------------ the space age at home

        void AstronautParade()
        {
            var v = V("N9 the astronauts' parade", 8, 11, () => sim.AstroParade(tribe) && Day || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(163); ClearPath(path);
            var car = new GameObject("Open car"); car.transform.SetParent(v.go.transform, false); var ct = car.transform;
            P(ct, PrimitiveType.Cube, Paint(new Color(0.08f, 0.08f, 0.1f), 0.8f), new Vector3(0, 0.7f, 0), new Vector3(2f, 0.7f, 5f));
            for (int w = 0; w < 4; w++) P(ct, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f), new Vector3(w % 2 == 0 ? -1f : 1f, 0.35f, w < 2 ? -1.6f : 1.6f), new Vector3(0.7f, 0.1f, 0.7f), new Vector3(0, 0, 90f), false);
            var suit = Paint(new Color(1.1f, 1.1f, 1.1f), 0.4f);
            for (int a = 0; a < 3; a++)
            {
                var p = Person(ct, "Idle_Loop", new Vector3(-0.5f + a * 0.5f, 0.9f, -1f - (a % 2) * 0.5f), (a - 1) * 25f);
                if (p != null) { P(p.transform, PrimitiveType.Cylinder, suit, new Vector3(0, 0.95f, 0), new Vector3(0.56f, 0.7f, 0.52f), default, false); P(p.transform, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0.22f, 1.35f, 0.15f), new Vector3(0.12f, 0.08f, 0.02f), default, false); }      // white suits with the flag on the arm
            }
            Walk(car, path, 0.9f, Lane, 0.4f);
            // paper snowing down on them, crowds both sides with little flags
            var confetti = new List<Transform>();
            for (int c = 0; c < 40; c++) { var q = P(ct, PrimitiveType.Cube, Paint(c % 2 == 0 ? new Color(1.1f, 1.1f, 1.05f) : Banner[c % Banner.Length], 0.2f), new Vector3((c % 8 - 4) * 0.8f, 3f + (c % 5), (c / 8 - 2) * 1.6f), new Vector3(0.12f, 0.01f, 0.09f), new Vector3(c * 37f, c * 13f, 0), false).transform; confetti.Add(q); }
            for (int i = 0; i < 14; i++)
            {
                var p = Person(v.go.transform, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", path[Mathf.Min(path.Count - 1, 2 + i / 2)] - v.go.transform.position + new Vector3((i % 2 == 0 ? 1 : -1) * (Lane + 3f), 0, 0), i % 2 == 0 ? 270f : 90f, i % 5 == 2);
                if (p != null && i % 2 == 0) { P(p.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.7f, 0.15f), new Vector3(0.015f, 0.35f, 0.015f), default, false); P(p.transform, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(0.4f, 1.95f, 0.15f), new Vector3(0.3f, 0.2f, 0.01f), default, false); }
            }
            float t = 0f;
            v.tick = dt => { t += dt; for (int c = 0; c < confetti.Count; c++) { var q = confetti[c]; float y = 6f - Mathf.Repeat(t * 0.8f + c * 0.37f, 6f); q.localPosition = new Vector3(q.localPosition.x + Mathf.Sin(t * 2f + c) * 0.002f, y, q.localPosition.z); q.localRotation = Quaternion.Euler(t * 90f + c * 37f, c * 13f, t * 40f); } };
            LookAtWalker(v, car, 1.8f); v.view = 13f;
        }

        void RocketWorks()
        {
            var v = PlaceGood("N10 the rocket works", 8, 11, () => tribe.space >= 1 || TestAll, 40f, 220f, 16f, 15f, 4f); if (v == null || !Footprint(v, 14f, 9f)) return;
            Paved(v, 18f); FaceFront(v); var tr = v.go.transform;
            var shed = Paint(new Color(0.8f, 0.82f, 0.85f), 0.5f);
            P(tr, PrimitiveType.Cube, shed, new Vector3(0, 6f, 6f), new Vector3(30f, 12f, 0.4f));      // the hangar, open at the front
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, shed, new Vector3(s == 0 ? -15f : 15f, 6f, 1.5f), new Vector3(0.4f, 12f, 9f));
            P(tr, PrimitiveType.Cube, shed, new Vector3(0, 12.1f, 1.5f), new Vector3(30.4f, 0.3f, 9.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.76f, 0.78f), 0.4f), new Vector3(0, -0.1f, 1.5f), new Vector3(30f, 0.24f, 9f), default, false);
            // the rocket lying on its cradles, in stages
            var white = Paint(new Color(1.08f, 1.08f, 1.1f), 0.6f); var black = Paint(new Color(0.1f, 0.1f, 0.12f), 0.5f);
            P(tr, PrimitiveType.Cylinder, white, new Vector3(-3f, 2.2f, 1.5f), new Vector3(3.2f, 9f, 3.2f), new Vector3(0, 0, 90f));
            P(tr, PrimitiveType.Cylinder, black, new Vector3(-6f, 2.2f, 1.5f), new Vector3(3.25f, 0.4f, 3.25f), new Vector3(0, 0, 90f), false);
            P(tr, PrimitiveType.Cylinder, white, new Vector3(8f, 2.2f, 1.5f), new Vector3(2.6f, 2.4f, 2.6f), new Vector3(0, 0, 90f));      // the upper stage, apart
            P(tr, PrimitiveType.Capsule, white, new Vector3(11.4f, 2.2f, 1.5f), new Vector3(2.4f, 1.8f, 2.4f), new Vector3(0, 0, 90f));
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cube, Metal(new Color(0.35f, 0.4f, 0.55f)), new Vector3(-10f + c * 5f, 0.5f, 1.5f), new Vector3(0.4f, 1f, 3.4f));      // cradles
            for (int i = 0; i < 10; i++) { var p = Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-12f + i * 2.6f, 0.02f, -1.5f - (i % 2) * 1.2f), i * 40f); if (p != null) P(p.transform, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.1f, 1.1f), 0.3f), new Vector3(0, 0.95f, 0), new Vector3(0.52f, 0.62f, 0.48f), default, false); }      // engineers in white coats
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 0.8f, 0.1f), 0.5f), new Vector3(0, 11f, 6f), new Vector3(28f, 0.4f, 0.6f));      // the overhead crane beam
            v.look = L(v, new Vector3(0, 3f, 1f)); v.view = 30f;
        }

        void SpaceMuseum()
        {
            var v = PlaceGood("N11 the space museum", 9, 11, () => tribe.space >= 3 || TestAll, 15f, 150f, 12f, 11f, 3f); if (v == null || !Footprint(v, 11f, 8f)) return;
            Paved(v, 14f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.92f, 0.93f, 0.95f), 0.6f), new Vector3(-3f, 4f, 4f), new Vector3(14f, 8f, 8f));      // the museum
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.35f, 0.5f, 0.65f), 0.95f), new Vector3(-3f, 8f, 4f), new Vector3(10f, 5f, 7f));      // the glass dome
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.95f, 0.85f), 1.3f), new Vector3(-3f, 1.6f, -0.02f), new Vector3(4f, 3f, 0.04f), default, false);      // the lit doors
            // the real rocket standing outside, taller than the church
            var white = Paint(new Color(1.08f, 1.08f, 1.1f), 0.6f);
            P(tr, PrimitiveType.Cylinder, white, new Vector3(8f, 16f, 2f), new Vector3(3f, 15f, 3f));
            P(tr, PrimitiveType.Capsule, white, new Vector3(8f, 32f, 2f), new Vector3(2.4f, 3f, 2.4f));
            for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.18f), 0.5f), new Vector3(8f + Mathf.Cos(b * 1.57f) * 1.8f, 2f, 2f + Mathf.Sin(b * 1.57f) * 1.8f), new Vector3(0.2f, 4f, 1.6f), new Vector3(0, -b * 90f, 0));      // fins
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.15f, 0.15f, 0.18f), 0.5f), new Vector3(8f, 24f, 2f), new Vector3(3.05f, 1f, 3.05f), default, false);
            for (int i = 0; i < 12; i++) { var p = Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-6f + i * 1.3f, 0, -2.5f - (i % 2) * 1.2f), i % 2 == 0 ? 0f : 160f, i % 3 == 1); if (p != null && i % 4 == 0) P(p.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.6f), new Vector3(0.12f, 1.25f, 0.2f), new Vector3(0.14f, 0.1f, 0.06f), default, false); }
            v.look = L(v, new Vector3(3f, 5f, -1f)); v.view = 30f; v.low = true;
        }

        void ModelRockets()
        {
            var v = PlaceGood("N12 children launching model rockets", 8, 11, () => (tribe.space >= 1 || TestAll) && Day && Dry, 15f, 120f, 7f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.3f, 1f), new Vector3(1.2f, 0.6f, 0.8f));      // the launch box
            var rockets = new List<Transform>();
            for (int r = 0; r < 3; r++)
            {
                var rk = new GameObject("Rocket").transform; rk.SetParent(tr, false);
                P(rk, PrimitiveType.Cylinder, Paint(Banner[(r + 1) % Banner.Length], 0.6f), new Vector3(0, 0.3f, 0), new Vector3(0.12f, 0.3f, 0.12f));
                P(rk, PrimitiveType.Capsule, Paint(new Color(1.1f, 1.1f, 1.1f), 0.6f), new Vector3(0, 0.62f, 0), new Vector3(0.12f, 0.1f, 0.12f));
                var fl = P(rk, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.6f, 0.2f), 4f), new Vector3(0, -0.05f, 0), new Vector3(0.1f, 0.25f, 0.1f), default, false);
                rockets.Add(rk);
            }
            for (int i = 0; i < 7; i++) Person(tr, i % 3 == 0 ? "Jog_Fwd_Loop" : "Idle_Loop", new Vector3(-3f + i, 0, -1.5f - (i % 2) * 0.8f), (i % 3 - 1) * 25f, i != 3);
            Person(tr, "Idle_FoldArms_Loop", new Vector3(3.5f, 0, -0.5f), 240f);      // a parent
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int r = 0; r < rockets.Count; r++)
                {
                    float ph = Mathf.Repeat(t * 0.12f + r * 0.33f, 1f);
                    float y = ph < 0.5f ? ph * 2f * 30f : 30f - (ph - 0.5f) * 2f * 30f;      // up on the motor, down on a little parachute
                    rockets[r].localPosition = new Vector3(-0.4f + r * 0.4f, 0.6f + y, 1f + ph * 2f);
                    rockets[r].GetChild(2).gameObject.SetActive(ph < 0.35f);
                }
            };
            v.look = L(v, new Vector3(0, 3f, 1f)); v.view = 13f;
        }
    }
}
