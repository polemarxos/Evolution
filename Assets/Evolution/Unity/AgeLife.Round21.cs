using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-one: the countryside by age (reapers and sheaves, horses round the threshing floor, the steam
    /// thresher, milking time); the places people set off from (the coaching inn's yard, goodbyes on the railway platform,
    /// the bus station, the airport's departure lounge); and crafts up close (the carpenter, the potter at his wheel, the
    /// cooper's barrels, the glassblower).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round21Builders()
        {
            yield return Reapers; yield return Beekeeper; yield return SteamThresher; yield return MilkingTime;
            yield return CoachingInn; yield return PlatformGoodbyes; yield return BusStation; yield return DepartureLounge;
            yield return Carpenter; yield return RopeWalk; yield return Cooper; yield return Glassblower;
        }

        bool HarvestTime => (D >= 175 && D <= 230) || Simulation.TestShow20;
        static Material Straw => StructureVisuals.Mat("clay_plaster", 2f, new Color(1.05f, 0.88f, 0.5f));

        // ------------------------------------------------------------ the countryside

        void Reapers()
        {
            var v = PlaceGood("K1 reapers and sheaves in the wheat", 2, 5, () => (HarvestTime && Day && Dry) || TestAll, 60f, 260f, 10f, 10f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var wheat = StructureVisuals.Mat("clay_plaster", 2f, new Color(1f, 0.85f, 0.45f));
            // standing wheat behind, stubble in front with stooks of sheaves leaning together
            for (int r = 0; r < 6; r++) P(tr, PrimitiveType.Cube, wheat, new Vector3(0, 0.5f, 3f + r * 0.8f), new Vector3(16f, 1f, 0.7f));
            for (int s = 0; s < 8; s++)
            {
                var c = new Vector3(-6f + (s % 4) * 4f, 0, -1f - (s / 4) * 3f);
                for (int k = 0; k < 5; k++) P(tr, PrimitiveType.Cylinder, Straw, c + new Vector3(Mathf.Cos(k * 1.257f) * 0.22f, 0.55f, Mathf.Sin(k * 1.257f) * 0.22f), new Vector3(0.32f, 0.55f, 0.32f), new Vector3(-Mathf.Sin(k * 1.257f) * 10f, 0, Mathf.Cos(k * 1.257f) * 10f));      // sheaves leaning in on each other
            }
            // reapers bent at the edge of the standing wheat, binders behind them, a jug in the shade
            for (int i = 0; i < 4; i++) { var p = Person(tr, "Crouch_Idle_Loop", new Vector3(-5f + i * 3f, 0, 2.2f), 0f); if (p != null) P(p.transform, PrimitiveType.Cube, Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(0.35f, 0.6f, 0.4f), new Vector3(0.04f, 0.02f, 0.5f), new Vector3(0, 40f, 0), false); }      // sickles
            for (int i = 0; i < 3; i++) Person(tr, i == 1 ? "Walk_Carry_Loop" : "Kneeling_Loop", new Vector3(-3f + i * 3f, 0, 0.5f), 180f, i == 2);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.65f, 0.35f, 0.2f), 0.3f), new Vector3(7f, 0.25f, -3f), new Vector3(0.3f, 0.25f, 0.3f));
            v.look = L(v, new Vector3(0, 0.8f, 1f)); v.view = 14f;
        }

        void Beekeeper()
        {
            var v = PlaceGood("K2 the beekeeper at his hives", 2, 8, () => (Day && Dry && D > 100 && D < 280) || TestAll, 40f, 220f, 7f, 7f, 3f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            // a row of hives (straw skeps in the old ages, white boxes later) among flowers, the keeper in his veil with a smoker
            for (int h = 0; h < 6; h++)
            {
                var at = new Vector3(-4f + h * 1.6f, 0, 1.2f + (h % 2) * 0.6f);
                P(tr, PrimitiveType.Cube, Wood, at + new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.5f, 0.7f), default, false);      // the stand
                if (era <= 4) P(tr, PrimitiveType.Sphere, Straw, at + new Vector3(0, 0.8f, 0), new Vector3(0.7f, 0.75f, 0.7f));
                else { P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1.02f), 0.4f), at + new Vector3(0, 0.85f, 0), new Vector3(0.6f, 0.65f, 0.55f)); P(tr, PrimitiveType.Cube, Roof, at + new Vector3(0, 1.22f, 0), new Vector3(0.7f, 0.08f, 0.65f)); }
            }
            for (int f = 0; f < 16; f++) P(tr, PrimitiveType.Sphere, Paint(f % 3 == 0 ? new Color(1.1f, 0.9f, 0.2f) : f % 3 == 1 ? new Color(0.7f, 0.5f, 1f) : new Color(1.1f, 1.1f, 1.05f), 0.2f), new Vector3(-5f + (f % 8) * 1.4f, 0.25f, -0.6f - (f / 8) * 1f), new Vector3(0.5f, 0.3f, 0.5f), default, false);      // flowers
            var keeper = Person(tr, "Idle_Loop", new Vector3(0.6f, 0, 0.1f), 10f);
            if (keeper != null) { P(keeper.transform, PrimitiveType.Cylinder, Cloth(new Color(1.05f, 1.05f, 1f)), new Vector3(0, 1.65f, 0), new Vector3(0.48f, 0.25f, 0.48f), default, false); P(keeper.transform, PrimitiveType.Cylinder, Cloth(new Color(1.05f, 1.05f, 1f)), new Vector3(0, 1.85f, 0), new Vector3(0.7f, 0.02f, 0.7f), default, false); }      // hat and veil
            Smoke(tr, new Vector3(0.9f, 1.1f, 0.6f), 3f, 0.4f, new Color(0.9f, 0.9f, 0.9f, 0.5f), 2f, 0.4f);      // the smoker
            var bees = new List<Transform>();
            var beeMat = Paint(new Color(0.9f, 0.7f, 0.1f), 0.4f);
            for (int b = 0; b < 30; b++) bees.Add(P(tr, PrimitiveType.Sphere, beeMat, Vector3.zero, Vector3.one * 0.05f, default, false).transform);
            Person(tr, "Idle_Loop", new Vector3(-3f, 0, -2.6f), 20f, true);      // a child watching from a safe distance
            float t = 0f;
            v.tick = dt => { t += dt; for (int b = 0; b < bees.Count; b++) { float a = t * (2f + b % 5) + b; bees[b].localPosition = new Vector3(-4f + (b % 6) * 1.6f + Mathf.Cos(a) * 0.6f, 1.1f + Mathf.Sin(a * 1.7f) * 0.3f, 1.4f + Mathf.Sin(a) * 0.6f); } };
            v.look = L(v, new Vector3(0, 0.9f, 0.6f)); v.view = 9f;
        }

        void SteamThresher()
        {
            var v = PlaceGood("K3 the steam threshing machine", 5, 6, () => (HarvestTime && Day) || TestAll, 50f, 240f, 10f, 9f, 2f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var black = Paint(new Color(0.08f, 0.08f, 0.09f), 0.6f); var red = Paint(new Color(0.65f, 0.12f, 0.1f), 0.5f);
            // the traction engine: boiler, tall chimney, big rear wheels, a belt running to the thresher
            P(tr, PrimitiveType.Cylinder, black, new Vector3(-5f, 1.6f, 0), new Vector3(1.2f, 1.6f, 1.2f), new Vector3(90f, 0, 0));
            P(tr, PrimitiveType.Cylinder, black, new Vector3(-5f, 3.4f, 1.4f), new Vector3(0.35f, 1f, 0.35f));
            Smoke(tr, new Vector3(-5f, 4.6f, 1.4f), 6f, 1.2f, new Color(0.5f, 0.5f, 0.5f, 0.6f), 5f, 1.2f);
            for (int w = 0; w < 2; w++) P(tr, PrimitiveType.Cylinder, red, new Vector3(w == 0 ? -5.8f : -4.2f, 1f, -1f), new Vector3(2f, 0.1f, 2f), new Vector3(0, 0, 90f), false);
            var fly = new GameObject("Flywheel").transform; fly.SetParent(tr, false); fly.localPosition = new Vector3(-4.2f, 2.2f, 0.5f);
            P(fly, PrimitiveType.Cylinder, Metal(new Color(0.4f, 0.4f, 0.42f)), Vector3.zero, new Vector3(1.4f, 0.06f, 1.4f), new Vector3(0, 0, 90f), false);
            P(fly, PrimitiveType.Cube, black, Vector3.zero, new Vector3(0.1f, 1.3f, 0.1f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.12f, 0.1f), 0.2f), new Vector3(-0.8f, 2.2f, 0.5f), new Vector3(6.8f, 0.04f, 0.18f), default, false);      // the long belt
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.55f, 0.2f), 0.4f), new Vector3(3f, 1.6f, 0), new Vector3(2.2f, 2f, 5f));      // the threshing drum, painted
            Smoke(tr, new Vector3(3f, 2.4f, -2.6f), 5f, 0.8f, new Color(1f, 0.9f, 0.6f, 0.45f), 2f, 0.5f);      // chaff blowing out
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Capsule, Sandbag, new Vector3(5f + (s % 2) * 0.7f, 0.4f, -1f + (s / 2) * 0.8f), new Vector3(0.6f, 0.45f, 0.6f));
            for (int i = 0; i < 6; i++) Person(tr, i % 3 == 0 ? "Walk_Carry_Loop" : "Idle_Loop", new Vector3(1f + (i % 3) * 1.6f, i < 3 ? 2.6f : 0, i < 3 ? 0.6f : -3.2f), i * 60f);      // men feeding sheaves on top, others below
            float t = 0f;
            v.tick = dt => { t += dt; fly.localRotation = Quaternion.Euler(t * 300f, 0, 0); };
            v.look = L(v, new Vector3(-1f, 1.6f, 0)); v.view = 15f;
        }

        void MilkingTime()
        {
            var v = PlaceGood("K4 milking time in the cowshed", 3, 8, () => (H > 5f && H < 8f || H > 17f && H < 19.5f) || TestAll, 40f, 220f, 7f, 7f, 2f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // the shed cut open: back wall, roof on posts, straw on the floor
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.4f, 2.8f), new Vector3(10f, 2.8f, 0.2f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 3f, 1f), new Vector3(10.4f, 0.15f, 4.2f), new Vector3(-10f, 0, 0));
            for (int p = 0; p < 4; p++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-4.8f + p * 3.2f, 1.4f, -0.9f), new Vector3(0.12f, 1.4f, 0.12f));
            P(tr, PrimitiveType.Cube, Straw, new Vector3(0, 0.03f, 1f), new Vector3(10f, 0.06f, 4f), default, false);
            for (int c = 0; c < 3; c++)
            {
                var at = new Vector3(-3.2f + c * 3.2f, 0, 1.4f);
                Beast(tr, "cow", at, 0f, 1f, null, "Idle");
                if (era <= 6) { Person(tr, "Sitting_Idle_Loop", at + new Vector3(0.9f, 0, -0.2f), 270f); P(tr, PrimitiveType.Cylinder, Wood, at + new Vector3(0.9f, 0.2f, -0.2f), new Vector3(0.35f, 0.2f, 0.35f), default, false); P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.75f, 0.78f)), at + new Vector3(0.55f, 0.2f, 0.1f), new Vector3(0.3f, 0.2f, 0.3f), default, false); }      // a stool and a pail
                else { P(tr, PrimitiveType.Cube, Metal(new Color(0.8f, 0.8f, 0.82f)), at + new Vector3(0.7f, 0.5f, 0.1f), new Vector3(0.35f, 0.4f, 0.3f), default, false); for (int h = 0; h < 2; h++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.5f), at + new Vector3(0.5f, 0.6f, 0.2f + h * 0.15f), new Vector3(0.03f, 0.2f, 0.03f), new Vector3(0, 0, 50f), false); }      // the milking machine
            }
            for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.85f, 0.85f, 0.88f)), new Vector3(4.4f, 0.45f, -0.4f + k * 0.5f), new Vector3(0.38f, 0.45f, 0.38f));      // churns by the door
            Person(tr, "Walk_Carry_Loop", new Vector3(3.6f, 0, -1.6f), 90f);
            if (cv != null) Beast(tr, "dog", new Vector3(-4.5f, 0, -1.6f), 60f, 0.7f, new Color(0.2f, 0.18f, 0.15f));
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 11f;
        }

        // ------------------------------------------------------------ setting off

        void CoachingInn()
        {
            var v = PlaceGood("K5 changing horses at the coaching inn", 4, 5, () => Day || TestAll, 10f, 120f, 10f, 9f); if (v == null || !Footprint(v, 7f, 5f)) return;
            Paved(v, 10f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2.6f, 4f), new Vector3(13f, 5.2f, 2.5f));      // the inn, two floors
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 5.5f, 4f), new Vector3(13.6f, 0.6f, 3f));
            for (int w = 0; w < 10; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(-5f + (w % 5) * 2.5f, 1.4f + (w / 5) * 2.4f, 2.73f), new Vector3(1f, 1.2f, 0.04f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.15f, 0.12f), 0.5f), new Vector3(0, 4.6f, 2.7f), new Vector3(3f, 0.6f, 0.06f), default, false);      // the sign over the door
            // the coach in the yard, fresh horses led out, tired ones led away, trunks on the roof
            var coach = new GameObject("Coach").transform; coach.SetParent(tr, false); coach.localPosition = new Vector3(-1f, 0, 0);
            P(coach, PrimitiveType.Cube, Paint(new Color(0.15f, 0.2f, 0.4f), 0.6f), new Vector3(0, 1.5f, 0), new Vector3(1.8f, 1.6f, 2.6f));
            P(coach, PrimitiveType.Cube, Wood, new Vector3(0, 2.5f, 0), new Vector3(1.6f, 0.4f, 2f));
            for (int k = 0; k < 2; k++) P(coach, PrimitiveType.Cube, Paint(new Color(0.4f, 0.25f, 0.15f), 0.4f), new Vector3(-0.4f + k * 0.8f, 2.95f, 0), new Vector3(0.7f, 0.5f, 0.9f));
            Wheels(coach, 1f, -1f, 0.7f, 4);
            Horse(tr, new Vector3(-1.4f, 0, 3.4f - 2.2f), 0f, 470, "Idle"); Horse(tr, new Vector3(-0.6f, 0, 3.4f - 2.2f), 0f, 471, "Idle");
            Horse(tr, new Vector3(4f, 0, -1f), 90f, 472, "Walk"); Horse(tr, new Vector3(5.5f, 0, 0.5f), 200f, 473, "Walk");
            Person(tr, "Walk_Loop", new Vector3(3.4f, 0, -1.4f), 90f); Person(tr, "Idle_Talking_Loop", new Vector3(5f, 0, 1.4f), 200f);      // ostlers
            for (int i = 0; i < 5; i++) Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-5.5f + i * 0.8f, 0, 1.6f - (i % 2) * 0.7f), 160f, i == 3);      // travellers stretching their legs
            v.look = L(v, new Vector3(0, 1.4f, 0.6f)); v.view = 14f;
        }

        void PlatformGoodbyes()
        {
            var v = PlaceGood("K6 goodbyes on the railway platform", 5, 7, () => Day || TestAll, 20f, 200f, 12f, 12f, 2f); if (v == null || !Footprint(v, 9f, 4f)) return;
            Paved(v, 12f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.45f, -0.5f), new Vector3(20f, 0.9f, 4f));      // the platform
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.2f, -0.5f), new Vector3(20f, 0.12f, 4.4f));      // its canopy
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.3f, 0.25f)), new Vector3(-8f + c * 4f, 2.5f, -1.8f), new Vector3(0.12f, 1.7f, 0.12f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 1.05f, 1f), 0.6f), new Vector3(0, 3.4f, -1.2f), new Vector3(0.7f, 0.05f, 0.7f), new Vector3(90f, 0, 0), false);      // the clock
            for (int r = 0; r < 2; r++) P(tr, PrimitiveType.Cube, Metal(new Color(0.4f, 0.38f, 0.36f)), new Vector3(0, 0.08f, 2.3f + r * 1.4f), new Vector3(22f, 0.12f, 0.12f), default, false);      // the rails
            // the train in, steam drifting along the platform, carriages with faces at the windows
            var black = Paint(new Color(0.08f, 0.08f, 0.09f), 0.6f); var green = Paint(new Color(0.12f, 0.3f, 0.2f), 0.6f);
            P(tr, PrimitiveType.Cylinder, black, new Vector3(8f, 1.8f, 3f), new Vector3(1.8f, 2.5f, 1.8f), new Vector3(0, 0, 90f));      // the engine
            P(tr, PrimitiveType.Cylinder, black, new Vector3(9.5f, 3.3f, 3f), new Vector3(0.45f, 0.5f, 0.45f));
            Smoke(tr, new Vector3(9.5f, 3.9f, 3f), 10f, 1.6f, new Color(0.95f, 0.95f, 0.95f, 0.65f), 5f, 0.6f);
            for (int k = 0; k < 2; k++) { var c = new Vector3(-1f - k * 8f, 0, 3f); P(tr, PrimitiveType.Cube, green, c + new Vector3(0, 1.9f, 0), new Vector3(7.4f, 2.6f, 2.4f)); for (int w = 0; w < 5; w++) { P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), c + new Vector3(-2.8f + w * 1.4f, 2.2f, 1.78f), new Vector3(0.9f, 0.8f, 0.04f), default, false); } }
            // people waving handkerchiefs, a couple embracing, a porter with his barrow of trunks, the guard with his flag
            for (int i = 0; i < 8; i++) { var p = Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-8f + i * 1.9f, 0.9f, 0.6f), 0f, i == 5); if (p != null && i % 2 == 0) P(p.transform, PrimitiveType.Cube, Cloth(new Color(1.1f, 1.1f, 1.08f)), new Vector3(0.35f, 2.05f, 0.1f), new Vector3(0.22f, 0.22f, 0.01f), default, false); }
            Person(tr, "Idle_Loop", new Vector3(3f, 0.9f, 1.2f), 90f); Person(tr, "Idle_Loop", new Vector3(3.4f, 0.9f, 1.2f), 270f);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-3f, 1.2f, -1.5f), new Vector3(0.8f, 0.3f, 1.4f)); for (int k = 0; k < 2; k++) P(tr, PrimitiveType.Cube, Paint(new Color(0.4f, 0.25f, 0.15f), 0.4f), new Vector3(-3f, 1.55f + k * 0.4f, -1.5f), new Vector3(0.7f, 0.38f, 1f));
            Person(tr, "Push_Loop", new Vector3(-3f, 0.9f, -2.5f), 0f);
            var guard = Person(tr, "Idle_Loop", new Vector3(6f, 0.9f, 0.9f), 270f); if (guard != null) P(guard.transform, PrimitiveType.Cube, Cloth(new Color(0.1f, 0.6f, 0.2f)), new Vector3(0.4f, 1.9f, 0.1f), new Vector3(0.3f, 0.2f, 0.01f), default, false);
            v.look = L(v, new Vector3(0, 1.8f, 0.8f)); v.view = 16f;
        }

        void BusStation()
        {
            var v = PlaceGood("K7 queues at the bus station", 6, 9, () => Day || TestAll, 10f, 150f, 11f, 10f, 2f); if (v == null || !Footprint(v, 8f, 5f)) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.4f, 0.4f, 0.42f), 0.2f), new Vector3(0, 0.02f, 0), new Vector3(18f, 0.04f, 10f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.86f, 0.88f), 0.4f), new Vector3(0, 3.2f, 3.8f), new Vector3(16f, 0.2f, 3f));      // the long shelter roof
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.62f, 0.65f)), new Vector3(-7.5f + c * 3f, 1.6f, 2.6f), new Vector3(0.1f, 1.6f, 0.1f), default, false);
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.7f, 0.2f), 1.6f), new Vector3(0, 2.6f, 4.9f), new Vector3(5f, 1f, 0.06f), default, false);      // the departures board
            for (int b = 0; b < 2; b++)
            {
                var c = new Vector3(b == 0 ? -7.2f : 7.2f, 0, 0.5f);      // nose in at each end, so the queues between them stay in view
                var body = Paint(b == 0 ? new Color(0.85f, 0.25f, 0.15f) : new Color(0.2f, 0.45f, 0.8f), 0.6f);
                P(tr, PrimitiveType.Cube, body, c + new Vector3(0, 1.7f, 0), new Vector3(2.5f, 2.8f, 7f));
                P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), c + new Vector3(b == 0 ? 1.27f : -1.27f, 2.3f, 0), new Vector3(0.04f, 1f, 6.6f), default, false);
                for (int w = 0; w < 4; w++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f), c + new Vector3(w % 2 == 0 ? -1.2f : 1.2f, 0.45f, w < 2 ? -2.4f : 2.4f), new Vector3(0.9f, 0.15f, 0.9f), new Vector3(0, 0, 90f), false);
            }
            for (int i = 0; i < 12; i++) { var p = Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4.5f + (i % 6) * 0.7f + (i / 6) * 5f, 0, 1.8f), 180f, i == 4 || i == 9); if (p != null && i % 3 == 0) P(p.transform, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.5f), new Vector3(0.3f, 0.4f, 0), new Vector3(0.25f, 0.4f, 0.5f), default, false); }      // queues with bags
            v.look = L(v, new Vector3(0, 1.5f, 0.5f)); v.view = 14f;
        }

        void DepartureLounge()
        {
            // big towns leave little flat room near their streets: try further out, and on a slope up to 4 m
            Vig v = null;
            for (int k = 0; k < 5 && v == null; k++)
            {
                v = PlaceGood("K8 the airport departure lounge", 7, 10, () => true, 20f + k * 60f, 200f + k * 120f, 11f, 10f, k < 2 ? 2f : 4f);
                if (v != null && !Footprint(v, 8f, 5f)) v = null;
            }
            if (v == null) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            var white = Paint(new Color(0.92f, 0.93f, 0.95f), 0.4f);
            P(tr, PrimitiveType.Cube, white, new Vector3(0, 0.02f, 1f), new Vector3(16f, 0.04f, 8f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.5f, 0.65f, 0.78f), 0.98f), new Vector3(0, 2.4f, 5f), new Vector3(16f, 4.8f, 0.1f));      // the great window
            for (int f = 0; f < 6; f++) P(tr, PrimitiveType.Cube, Metal(new Color(0.75f, 0.76f, 0.78f)), new Vector3(-7.5f + f * 3f, 2.4f, 4.94f), new Vector3(0.12f, 4.8f, 0.12f), default, false);
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, white, new Vector3(s == 0 ? -8f : 8f, 2.4f, 1f), new Vector3(0.25f, 4.8f, 8f));
            // a plane outside the window, rows of seats, the departures screen, people with cases and coffee
            var plane = Paint(new Color(1.05f, 1.05f, 1.08f), 0.6f);
            P(tr, PrimitiveType.Capsule, plane, new Vector3(0, 3f, 14f), new Vector3(3.6f, 14f, 3.6f), new Vector3(0, 0, 90f));
            P(tr, PrimitiveType.Cube, plane, new Vector3(-1f, 2.6f, 14f), new Vector3(6f, 0.3f, 22f), new Vector3(0, 0, 0));
            P(tr, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.5f), new Vector3(12.5f, 5f, 14f), new Vector3(2.4f, 4f, 0.3f));      // the tail fin in the town's colour
            for (int r = 0; r < 3; r++) for (int c = 0; c < 6; c++)
                {
                    var at = new Vector3(-5f + c * 1f + (c >= 3 ? 2f : 0f), 0, 2.6f - r * 1.6f);
                    P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.25f, 0.35f), 0.5f), at + new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.1f, 0.55f), default, false);
                    P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.25f, 0.35f), 0.5f), at + new Vector3(0, 0.75f, 0.25f), new Vector3(0.6f, 0.6f, 0.08f), default, false);
                    if ((r * 6 + c) % 3 != 1) Person(tr, "Sitting_Idle_Loop", at + new Vector3(0, 0.02f, -0.05f), 180f, (r + c) % 5 == 2);
                }
            P(tr, PrimitiveType.Cube, GlowMat(new Color(0.4f, 0.75f, 1f), 1.4f), new Vector3(6f, 2.6f, 0.5f), new Vector3(0.06f, 1.2f, 2.4f), default, false);      // the departures screen
            for (int i = 0; i < 4; i++) { var p = Person(tr, "Walk_Loop", new Vector3(5f, 0, -1.8f + i * 1.1f), 0f); if (p != null) P(p.transform, PrimitiveType.Cube, Paint(Banner[(i + 2) % Banner.Length], 0.5f), new Vector3(0.35f, 0.35f, -0.4f), new Vector3(0.35f, 0.55f, 0.25f), default, false); }      // pulling their cases
            v.look = L(v, new Vector3(0, 1.4f, 1.5f)); v.view = 14f;
        }

        // ------------------------------------------------------------ crafts up close

        void Carpenter()
        {
            var v = PlaceGood("K9 the carpenter's workshop", 3, 7, () => (Day && Wd < 6) || TestAll, 4f, 60f, 6f, 6f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.5f, 2.2f), new Vector3(7f, 3f, 0.2f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Planks, new Vector3(s == 0 ? -3.5f : 3.5f, 1.5f, 0.6f), new Vector3(0.2f, 3f, 3.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.45f, 0.35f), 0.1f), new Vector3(0, 0.02f, 0.6f), new Vector3(7f, 0.04f, 3.4f), default, false);
            for (int k = 0; k < 8; k++) P(tr, PrimitiveType.Cube, Wood, new Vector3(-3f + k * 0.4f, 2.2f, 2.05f), new Vector3(0.05f, 0.5f, 0.05f), new Vector3(0, 0, (k % 3 - 1) * 8f), false);      // tools on the wall
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.85f, 1f), new Vector3(3f, 0.12f, 0.8f));      // the bench
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, new Vector3(l % 2 == 0 ? -1.3f : 1.3f, 0.4f, l < 2 ? 0.7f : 1.3f), new Vector3(0.1f, 0.8f, 0.1f), default, false);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0.3f, 0.95f, 1f), new Vector3(1.8f, 0.06f, 0.3f), default, false);      // a board being planed
            var plane = P(tr, PrimitiveType.Cube, Wood, new Vector3(0.3f, 1.03f, 1f), new Vector3(0.3f, 0.1f, 0.1f), default, false).transform;
            Person(tr, "Idle_Loop", new Vector3(0.3f, 0, 0.3f), 0f);
            for (int sh = 0; sh < 14; sh++) P(tr, PrimitiveType.Sphere, Straw, new Vector3(-0.8f + (sh % 7) * 0.3f, 0.05f, 0.3f + (sh / 7) * 0.4f), new Vector3(0.18f, 0.05f, 0.12f), default, false);      // curls of shavings
            // a half-made chair and a finished one by the door
            var chairAt = new Vector3(2.3f, 0, -0.2f);
            P(tr, PrimitiveType.Cube, Wood, chairAt + new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f)); P(tr, PrimitiveType.Cube, Wood, chairAt + new Vector3(0, 0.8f, 0.2f), new Vector3(0.45f, 0.65f, 0.05f));
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, chairAt + new Vector3(l % 2 == 0 ? -0.2f : 0.2f, 0.22f, l < 2 ? -0.2f : 0.2f), new Vector3(0.05f, 0.45f, 0.05f), default, false);
            Person(tr, "Crouch_Idle_Loop", new Vector3(-2.2f, 0, 0.4f), 60f, true);      // the apprentice
            float t = 0f;
            v.tick = dt => { t += dt; plane.localPosition = new Vector3(0.3f + Mathf.Sin(t * 3f) * 0.6f, 1.03f, 1f); };
            v.look = L(v, new Vector3(0, 1f, 0.8f)); v.view = 8f;
        }

        void RopeWalk()
        {
            var v = PlaceGood("K10 twisting rope on the rope walk", 3, 6, () => (Day && Wd < 6) || TestAll, 20f, 160f, 12f, 12f, 2f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // a long covered walk: roof on posts, the spinning wheel at one end, three strands stretched its whole length
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 2.6f, 0.5f), new Vector3(22f, 0.12f, 3f));
            for (int p = 0; p < 8; p++) for (int s2 = 0; s2 < 2; s2++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-10.5f + p * 3f, 1.3f, s2 == 0 ? -0.8f : 1.8f), new Vector3(0.12f, 1.3f, 0.12f), default, false);
            var wheel = new GameObject("Spinning wheel").transform; wheel.SetParent(tr, false); wheel.localPosition = new Vector3(-10f, 1.2f, 0.5f);
            P(wheel, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(1.6f, 0.06f, 1.6f), new Vector3(0, 0, 90f), false);
            for (int k = 0; k < 4; k++) P(wheel, PrimitiveType.Cube, Wood, Vector3.zero, new Vector3(0.06f, 1.5f, 0.06f), new Vector3(k * 45f, 0, 0), false);
            Person(tr, "Idle_Loop", new Vector3(-10.8f, 0, -0.3f), 90f, true);      // the boy turning the wheel
            var hemp = Straw;
            for (int s3 = 0; s3 < 3; s3++) P(tr, PrimitiveType.Cylinder, hemp, new Vector3(0, 1.1f, 0.2f + s3 * 0.3f), new Vector3(0.05f, 10f, 0.05f), new Vector3(0, 0, 90f), false);      // the strands
            // spinners walking backwards paying out hemp from bundles at their waists
            var spinners = new List<GameObject>();
            for (int i = 0; i < 3; i++) { var sp = Person(tr, "Walk_Loop", new Vector3(4f + i * 1.2f, 0, 0.2f + i * 0.3f), 270f); if (sp != null) { P(sp.transform, PrimitiveType.Sphere, hemp, new Vector3(0, 1f, 0.25f), new Vector3(0.4f, 0.35f, 0.3f), default, false); spinners.Add(sp); } }
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, hemp, new Vector3(8f + c * 0.8f, 0.3f, -1.6f), new Vector3(0.6f, 0.3f, 0.6f));      // coils of finished rope
            float t = 0f;
            v.tick = dt => { t += dt; wheel.localRotation = Quaternion.Euler(t * 200f, 0, 0); for (int i = 0; i < spinners.Count; i++) spinners[i].transform.localPosition = new Vector3(4f + i * 1.2f - Mathf.PingPong(t * 0.4f, 5f), 0, 0.2f + i * 0.3f); };
            v.look = L(v, new Vector3(-2f, 1.2f, 0.5f)); v.view = 16f;
        }

        void Cooper()
        {
            var v = PlaceGood("K11 the cooper hooping barrels", 3, 6, () => (Day && Wd < 6) || TestAll, 4f, 70f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var oak = Paint(new Color(0.6f, 0.42f, 0.25f), 0.3f); var hoop = Metal(new Color(0.3f, 0.3f, 0.32f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.4f, 2.2f), new Vector3(6f, 2.8f, 0.2f));
            // barrels finished and stacked, one being hooped, a fire inside another to bend its staves
            for (int b = 0; b < 6; b++)
            {
                var at = new Vector3(-2.6f + (b % 3) * 0.9f, 0.45f + (b / 3) * 0.85f, 1.6f);
                P(tr, PrimitiveType.Sphere, oak, at, new Vector3(0.75f, 0.9f, 0.75f));
                for (int h = 0; h < 2; h++) P(tr, PrimitiveType.Cylinder, hoop, at + new Vector3(0, -0.22f + h * 0.44f, 0), new Vector3(0.74f, 0.02f, 0.74f), default, false);
            }
            var work = new Vector3(0.6f, 0, 0.4f);
            P(tr, PrimitiveType.Sphere, oak, work + new Vector3(0, 0.45f, 0), new Vector3(0.75f, 0.9f, 0.75f));
            var ring = P(tr, PrimitiveType.Cylinder, hoop, work + new Vector3(0, 0.8f, 0), new Vector3(0.7f, 0.02f, 0.7f), default, false).transform;
            Person(tr, "Idle_Loop", work + new Vector3(0, 0, -0.8f), 0f);
            var fireAt = new Vector3(2.2f, 0, 0.6f);
            P(tr, PrimitiveType.Cylinder, oak, fireAt + new Vector3(0, 0.45f, 0), new Vector3(0.8f, 0.45f, 0.8f));
            Fire(tr, fireAt + new Vector3(0, 0.6f, 0), 0.4f);
            float t = 0f;
            v.tick = dt => { t += dt; float k = Mathf.Repeat(t * 0.6f, 1f); ring.localPosition = work + new Vector3(0, 0.95f - k * 0.45f, 0); };      // hammered down the barrel
            v.look = L(v, new Vector3(0, 0.8f, 0.8f)); v.view = 7f;
        }

        void Glassblower()
        {
            var v = PlaceGood("K12 the glassblower at the furnace", 3, 7, () => (Day && Wd < 6) || TestAll, 4f, 70f, 6f, 6f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 1.6f, 2.2f), new Vector3(7f, 3.2f, 0.3f));
            // the round furnace with its glowing mouth, the bench, the shelf of coloured glass
            P(tr, PrimitiveType.Capsule, Brick, new Vector3(-1.8f, 1.2f, 1.3f), new Vector3(1.8f, 1.3f, 1.8f));
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.55f, 0.15f), 4f), new Vector3(-1.8f, 1.1f, 0.45f), new Vector3(0.5f, 0.4f, 0.1f), default, false);
            Smoke(tr, new Vector3(-1.8f, 2.6f, 1.3f), 2f, 0.6f, new Color(0.5f, 0.5f, 0.5f, 0.4f), 4f, 0.8f);
            for (int g = 0; g < 7; g++) P(tr, PrimitiveType.Sphere, GlowMat(Banner[g % Banner.Length] * 0.6f + new Color(0.3f, 0.3f, 0.35f), 0.6f), new Vector3(1f + g * 0.32f, 1.6f, 2f), new Vector3(0.22f, 0.32f, 0.22f), default, false);      // finished vases catching the light
            P(tr, PrimitiveType.Cube, Wood, new Vector3(1.9f, 1.4f, 2f), new Vector3(2.6f, 0.05f, 0.3f), default, false);
            // the blower with his long pipe and a glowing gather on its end, growing as he blows
            var who = Person(tr, "Idle_Loop", new Vector3(0, 0, -0.2f), 300f);
            var pipe = new GameObject("Pipe").transform; pipe.SetParent(tr, false); pipe.localPosition = new Vector3(-0.2f, 1.35f, 0.1f); pipe.localRotation = Quaternion.Euler(0, -60f, 0);
            P(pipe, PrimitiveType.Cylinder, Metal(new Color(0.4f, 0.4f, 0.42f)), new Vector3(0, 0, 0.7f), new Vector3(0.03f, 0.7f, 0.03f), new Vector3(90f, 0, 0), false);
            var gather = P(pipe, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.6f, 0.2f), 3f), new Vector3(0, 0, 1.45f), Vector3.one * 0.15f, default, false).transform;
            Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0, -0.6f), 220f, true);
            float t = 0f;
            v.tick = dt => { t += dt; float s = 0.12f + Mathf.Repeat(t * 0.04f, 0.2f); gather.localScale = new Vector3(s, s, s * 1.2f); pipe.localRotation = Quaternion.Euler(0, -60f, Mathf.Sin(t * 2f) * 20f); };      // turning the pipe as he blows
            v.look = L(v, new Vector3(-0.6f, 1.2f, 0.6f)); v.view = 7f;
        }
    }
}
