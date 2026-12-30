using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round seventeen in the towns: the wars of the later ages at home (trenches, a tank, the air raid shelter,
    /// the peace signing, the war memorial), visitors (tourists behind a guide, the grand hotel, souvenir stalls, a cruise
    /// ship, the airport) and faith (a wayside shrine, monks in the cloister, the cathedral, pilgrims, a quiet chapel).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round17Builders()
        {
            yield return Trenches; yield return TankRolling; yield return AirRaidShelter; yield return PeaceSigning; yield return WarMemorial;
            yield return Tourists; yield return GrandHotel; yield return SouvenirStalls; yield return CruiseShip; yield return Airport;
            yield return WaysideShrine; yield return Cloister; yield return Cathedral; yield return Pilgrims; yield return QuietChapel;
        }

        static Material Khaki => Cloth(new Color(0.45f, 0.42f, 0.3f));
        static Material Sandbag => StructureVisuals.Mat("clay_plaster", 1f, new Color(0.75f, 0.66f, 0.48f));

        GameObject Soldier(Transform tr, string clip, Vector3 at, float yaw)
        {
            var s = Person(tr, clip, at, yaw); if (s == null) return null;
            P(s.transform, PrimitiveType.Cylinder, Khaki, new Vector3(0, 0.95f, 0), new Vector3(0.52f, 0.6f, 0.5f), default, false);
            P(s.transform, PrimitiveType.Sphere, Metal(new Color(0.35f, 0.38f, 0.3f)), new Vector3(0, 1.8f, 0), new Vector3(0.36f, 0.18f, 0.38f), default, false);      // the helmet
            return s;
        }

        // ------------------------------------------------------------ war

        void Trenches()
        {
            var v = PlaceGood("O1 the trenches", 5, 7, () => sim.AtWarNow(tribe) || TestAll, 60f, 260f, 12f, 12f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var mud = StructureVisuals.Mat("dirt", 2f, new Color(0.45f, 0.36f, 0.27f));
            P(tr, PrimitiveType.Cube, mud, new Vector3(0, 0.02f, 0), new Vector3(24f, 0.04f, 14f), default, false);      // churned ground
            // a zig-zag trench: low parapets of sandbags on both sides, duckboards down the middle
            for (int k = 0; k < 6; k++)
            {
                var c = new Vector3(-10f + k * 4f, 0, (k % 2) * 1.6f);
                float yaw = k % 2 == 0 ? 15f : -15f;
                for (int s = 0; s < 2; s++)
                    for (int b = 0; b < 5; b++) P(tr, PrimitiveType.Capsule, Sandbag, c + Quaternion.Euler(0, yaw, 0) * new Vector3(-1.8f + b * 0.9f, 0.2f + (b % 2) * 0.05f, s == 0 ? -1f : 1f), new Vector3(0.45f, 0.45f, 0.3f), new Vector3(0, yaw, 90f));
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.05f, 0), new Vector3(4f, 0.06f, 0.7f), new Vector3(0, yaw, 0), false);
            }
            // barbed wire on posts in front
            var wire = Metal(new Color(0.4f, 0.38f, 0.35f));
            for (int k = 0; k < 8; k++)
            {
                var p = new Vector3(-11f + k * 3f, 0, -4.5f);
                P(tr, PrimitiveType.Cube, Wood, p + new Vector3(0, 0.55f, 0), new Vector3(0.08f, 1.1f, 0.08f), new Vector3(k * 7f, 0, 8f));
                if (k < 7) for (int w = 0; w < 3; w++) P(tr, PrimitiveType.Cube, wire, p + new Vector3(1.5f, 0.3f + w * 0.3f, 0), new Vector3(3f, 0.02f, 0.02f), new Vector3(0, 0, (w - 1) * 4f), false);
            }
            for (int i = 0; i < 8; i++) Soldier(tr, i % 3 == 0 ? "Crouch_Idle_Loop" : "Idle_Loop", new Vector3(-9f + i * 2.5f, 0, (i % 2) * 1.6f - 0.2f), 180f + (i % 3 - 1) * 15f);
            Smoke(tr, new Vector3(6f, 0.5f, -9f), 3f, 4f, new Color(0.6f, 0.58f, 0.55f, 0.5f), 6f, 1f);      // a shell burst far out
            v.look = L(v, new Vector3(0, 0.8f, -1f)); v.view = 22f;
        }

        void TankRolling()
        {
            var v = V("O2 a tank in the street", 6, 8, () => sim.AtWarNow(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(131); ClearPath(path);
            var tank = new GameObject("Tank"); tank.transform.SetParent(v.go.transform, false); var tt = tank.transform;
            var olive = Paint(new Color(0.3f, 0.34f, 0.22f), 0.3f); var dark = Paint(new Color(0.12f, 0.12f, 0.1f), 0.2f);
            for (int s = 0; s < 2; s++) P(tt, PrimitiveType.Cube, dark, new Vector3(s == 0 ? -1.4f : 1.4f, 0.5f, 0), new Vector3(0.8f, 1f, 6.5f));      // tracks
            P(tt, PrimitiveType.Cube, olive, new Vector3(0, 1.2f, 0), new Vector3(2.8f, 0.9f, 6f));
            P(tt, PrimitiveType.Cylinder, olive, new Vector3(0, 2f, -0.5f), new Vector3(2f, 0.4f, 2f));      // the turret
            P(tt, PrimitiveType.Cylinder, olive, new Vector3(0, 2.05f, 2.4f), new Vector3(0.2f, 2.2f, 0.2f), new Vector3(90f, 0, 0));      // the gun
            Soldier(tt, "Idle_Loop", new Vector3(0.4f, 1.6f, -0.8f), 0f);      // the commander in the hatch
            Walk(tank, path, 1.6f, Lane, 0.35f);
            for (int i = 0; i < 6; i++) Person(v.go.transform, "Idle_FoldArms_Loop", path[Mathf.Min(path.Count - 1, 2 + i * 2)] - v.go.transform.position + new Vector3(Lane + 3.5f, 0, 0), 270f, i == 2);
            LookAtWalker(v, tank, 2f); v.view = 16f;
        }

        void AirRaidShelter()
        {
            var v = PlaceGood("O3 into the air-raid shelter", 6, 8, () => sim.AtWarNow(tribe) || TestAll, 6f, 60f, 7f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Sphere, StructureVisuals.Mat("dirt", 2f, new Color(0.55f, 0.5f, 0.38f)), new Vector3(0, 0, 2.5f), new Vector3(8f, 3f, 6f));      // the earth mound
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 1f, -0.2f), new Vector3(2.6f, 2f, 1.2f));      // the entrance
            P(tr, PrimitiveType.Cube, Paint(new Color(0.05f, 0.05f, 0.05f), 0.2f), new Vector3(0, 0.9f, -0.81f), new Vector3(1.4f, 1.8f, 0.02f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1f), 0.3f), new Vector3(0, 2.2f, -0.82f), new Vector3(1.6f, 0.4f, 0.02f), default, false);      // the S sign
            P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(0, 2.2f, -0.83f), new Vector3(0.2f, 0.3f, 0.01f), default, false);
            for (int i = 0; i < 10; i++) Person(tr, i % 3 == 0 ? "Jog_Fwd_Loop" : "Walk_Loop", new Vector3(-4f + (i % 5) * 1.6f, 0, -2.2f - (i / 5) * 1.8f), Mathf.Atan2(-(-4f + (i % 5) * 1.6f), 2.2f + (i / 5) * 1.8f) * Mathf.Rad2Deg, i % 4 == 1);
            Soldier(tr, "Idle_Talking_Loop", new Vector3(1.8f, 0, -1.2f), 210f);      // the warden waving them in
            // searchlights sweeping the sky
            var beams = new List<Transform>();
            for (int b = 0; b < 2; b++)
            {
                var s = new GameObject("Searchlight").transform; s.SetParent(tr, false); s.localPosition = new Vector3(b == 0 ? -10f : 10f, 0.5f, 6f);
                P(s, PrimitiveType.Cylinder, GlowMat(new Color(1f, 1f, 0.92f), 0.8f), new Vector3(0, 20f, 0), new Vector3(1.2f, 20f, 1.2f), default, false).GetComponent<Renderer>().sharedMaterial = GlowMat(new Color(0.8f, 0.85f, 0.75f), 0.35f);
                beams.Add(s);
            }
            float t = 0f;
            v.tick = dt => { t += dt; for (int b = 0; b < beams.Count; b++) beams[b].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.4f + b * 2f) * 25f, 0, Mathf.Cos(t * 0.3f + b) * 25f); };
            v.look = L(v, new Vector3(0, 1.2f, -1f)); v.view = 13f;
        }

        void PeaceSigning()
        {
            var v = PlaceGood("O4 the peace treaty signed", 5, 10, () => sim.PeaceNow(tribe) && Day || TestAll, 6f, 60f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2.5f, 3f), new Vector3(10f, 5f, 0.3f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.02f, 1f), new Vector3(10f, 0.04f, 5f), default, false);
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.15f, 0.35f, 0.2f)), new Vector3(0, 0.78f, 1.2f), new Vector3(4.5f, 0.06f, 1.2f));      // the green baize table
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, new Vector3(l % 2 == 0 ? -2.1f : 2.1f, 0.38f, l < 2 ? 0.7f : 1.7f), new Vector3(0.08f, 0.76f, 0.08f));
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.08f, 1f), 0.2f), new Vector3(0, 0.82f, 1f), new Vector3(0.5f, 0.01f, 0.7f), default, false);      // the treaty
            // two delegations, two flags
            for (int s = 0; s < 2; s++)
            {
                var flag = Banner[(tribe.id + s * 3) % Banner.Length];
                P(tr, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.9f, 0.5f)), new Vector3(s == 0 ? -3.6f : 3.6f, 1.5f, 2.6f), new Vector3(0.05f, 1.5f, 0.05f));
                P(tr, PrimitiveType.Cube, Cloth(flag), new Vector3(s == 0 ? -3.2f : 4f, 2.6f, 2.6f), new Vector3(0.8f, 0.5f, 0.02f), default, false);
                Person(tr, s == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(s == 0 ? -0.8f : 0.8f, 0.05f, 1.9f), 180f);
                for (int k = 0; k < 2; k++) Person(tr, "Idle_Loop", new Vector3((s == 0 ? -2.4f : 2.4f) + (k - 0.5f) * 0.8f, 0, 2.4f), 180f);
            }
            var flashes = new List<GameObject>();
            for (int i = 0; i < 4; i++) { Person(tr, "Idle_Loop", new Vector3(-2.4f + i * 1.6f, 0, -1.6f), 0f); flashes.Add(P(tr, PrimitiveType.Sphere, GlowMat(Color.white, 6f), new Vector3(-2.4f + i * 1.6f, 1.6f, -1.2f), Vector3.one * 0.14f, default, false)); }
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < flashes.Count; i++) flashes[i].SetActive(Mathf.Repeat(t * 0.9f + i * 0.31f, 1f) < 0.07f); };
            v.look = L(v, new Vector3(0, 1f, 1.2f)); v.view = 10f;
        }

        void WarMemorial()
        {
            var v = PlaceGood("O5 the war memorial", 5, 11, () => tribe.warMemorial || TestAll, 6f, 60f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = PaleStone;
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(0, 0.15f + s * 0.3f, 0), new Vector3(4f - s * 1f, 0.3f, 4f - s * 1f));      // the steps
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 3.4f, 0), new Vector3(0.9f, 5f, 0.9f));      // the column
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 6.05f, 0), new Vector3(1.2f, 0.3f, 1.2f));
            for (int l = 0; l < 6; l++) P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.33f, 0.3f), 0.2f), new Vector3(0, 1.6f + l * 0.25f, -0.46f), new Vector3(0.6f, 0.05f, 0.01f), default, false);      // the names
            for (int w = 0; w < 3; w++)
            {
                var c = new Vector3(-0.8f + w * 0.8f, 1.1f, -1.2f);
                P(tr, PrimitiveType.Cylinder, LeafMat, c, new Vector3(0.55f, 0.06f, 0.55f), new Vector3(70f, 0, 0), false);      // wreaths
                P(tr, PrimitiveType.Sphere, Paint(new Color(0.85f, 0.1f, 0.1f), 0.4f), c + new Vector3(0, -0.15f, -0.05f), Vector3.one * 0.14f, default, false);      // poppies
            }
            for (int i = 0; i < 7; i++) Person(tr, i == 3 ? "Idle_Loop" : "Idle_FoldArms_Loop", new Vector3(-3f + i, 0, -3.2f - (i % 2) * 0.7f), 0f, i == 5);
            v.look = L(v, new Vector3(0, 2.4f, 0)); v.view = 11f;
        }

        // ------------------------------------------------------------ visitors

        void Tourists()
        {
            var v = V("O6 tourists behind their guide", 5, 11, () => (tribe.tourism >= 2 || TestAll) && Day, G(centre), 300f); if (v == null) return;
            var path = Street(137); ClearPath(path);
            var guide = Walker(v, "Walk_Formal_Loop", path, 0.7f, 0.31f);
            if (guide != null) { P(guide.transform, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(0.25f, 1.9f, 0.1f), new Vector3(0.02f, 0.6f, 0.02f), default, false); P(guide.transform, PrimitiveType.Sphere, Cloth(new Color(1f, 0.85f, 0.1f)), new Vector3(0.25f, 2.55f, 0.1f), new Vector3(0.6f, 0.25f, 0.6f), default, false); }      // the raised umbrella
            for (int i = 0; i < 12; i++)
            {
                var w = Walker(v, "Walk_Loop", path, 0.7f, 0.306f - (i / 3) * 0.004f - (i % 3) * 0.0008f, i % 5 == 3);
                if (w == null) continue;
                if (i % 2 == 0) P(w.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.6f), new Vector3(0.12f, 1.25f, 0.2f), new Vector3(0.16f, 0.11f, 0.08f), default, false);      // a camera on its strap
                if (i % 3 == 1) P(w.transform, PrimitiveType.Cylinder, Cloth(new Color(0.95f, 0.92f, 0.8f)), new Vector3(0, 1.84f, 0), new Vector3(0.38f, 0.03f, 0.38f), default, false);      // sun hats
                if (i % 4 == 2) P(w.transform, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.4f), new Vector3(0, 1.15f, -0.2f), new Vector3(0.35f, 0.45f, 0.2f), default, false);      // backpacks
            }
            LookAtWalker(v, guide, 1.4f); v.view = 11f;
        }

        void GrandHotel()
        {
            var v = PlaceGood("O7 the grand hotel", 5, 9, () => (tribe.tourism >= 2 || TestAll), 12f, 120f, 10f, 9f, 3f); if (v == null || !Footprint(v, 9f, 6f)) return;
            FaceFront(v); var tr = v.go.transform;
            var cream = Paint(new Color(1.05f, 0.97f, 0.82f), 0.35f);
            P(tr, PrimitiveType.Cube, cream, new Vector3(0, 7f, 4f), new Vector3(16f, 14f, 7f));
            for (int f = 1; f < 5; f++) for (int w = 0; w < 7; w++)
            {
                P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.42f, 0.5f), 0.92f), new Vector3(-6f + w * 2f, 1.4f + f * 2.8f, 0.48f), new Vector3(1f, 1.7f, 0.04f), default, false);
                if (f > 1) P(tr, PrimitiveType.Cube, Metal(new Color(0.2f, 0.22f, 0.2f)), new Vector3(-6f + w * 2f, 0.7f + f * 2.8f, 0.2f), new Vector3(1.4f, 0.08f, 0.6f), default, false);      // little balconies
            }
            P(tr, PrimitiveType.Cube, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(0, 13.3f, 0.45f), new Vector3(7f, 0.9f, 0.08f), default, false);      // the name in gilt letters
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.1f, 0.12f)), new Vector3(0, 3.2f, -1.2f), new Vector3(3f, 0.1f, 3.4f));      // the canopy over the door
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(s == 0 ? -1.4f : 1.4f, 1.6f, -2.8f), new Vector3(0.06f, 1.6f, 0.06f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.6f, 0.12f, 0.12f)), new Vector3(0, 0.03f, -1.5f), new Vector3(1.6f, 0.02f, 3.6f), default, false);      // the red carpet
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.9f, 0.7f), 1.4f), new Vector3(0, 1.4f, 0.47f), new Vector3(2f, 2.6f, 0.04f), default, false);      // the lit lobby door
            var dm = Person(tr, "Idle_Loop", new Vector3(1.2f, 0, -2.2f), 180f);
            if (dm != null) P(dm.transform, PrimitiveType.Cylinder, Cloth(new Color(0.55f, 0.1f, 0.12f)), new Vector3(0, 1.86f, 0), new Vector3(0.28f, 0.08f, 0.28f), default, false);
            for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cube, Paint(Banner[k % Banner.Length] * 0.7f, 0.4f), new Vector3(-2.2f + k * 0.45f, 0.3f, -3f), new Vector3(0.4f, 0.6f, 0.22f));      // suitcases
            Person(tr, "Idle_Talking_Loop", new Vector3(-1.8f, 0, -3.6f), 40f); Person(tr, "Idle_Loop", new Vector3(-0.8f, 0, -3.8f), 10f, true);
            v.look = L(v, new Vector3(0, 4f, 0)); v.view = 20f;
        }

        void SouvenirStalls()
        {
            var v = PlaceGood("O8 souvenir stalls", 5, 11, () => (tribe.tourism >= 2 || TestAll) && Day, 6f, 60f, 6f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            Color[] awn = { new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.75f), new Color(0.95f, 0.75f, 0.2f) };
            for (int s = 0; s < 3; s++)
            {
                var c = new Vector3(-3.6f + s * 3.6f, 0, 1f);
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.8f, 0), new Vector3(2.6f, 0.1f, 1.1f));
                for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, c + new Vector3(l % 2 == 0 ? -1.2f : 1.2f, 1.2f, l < 2 ? -0.5f : 0.5f), new Vector3(0.06f, 2.4f, 0.06f));
                P(tr, PrimitiveType.Cube, Cloth(awn[s]), c + new Vector3(0, 2.45f, -0.1f), new Vector3(2.8f, 0.05f, 1.5f), new Vector3(-10f, 0, 0));
                for (int k = 0; k < 6; k++)
                {
                    var q = c + new Vector3(-1f + (k % 3) * 1f, 0.95f, -0.25f + (k / 3) * 0.45f);
                    if (s == 0) P(tr, PrimitiveType.Cube, Paint(Banner[k % Banner.Length], 0.3f), q, new Vector3(0.3f, 0.02f, 0.2f), new Vector3(-30f, k * 10f, 0), false);      // postcards
                    else if (s == 1) P(tr, PrimitiveType.Capsule, PaleStone, q + new Vector3(0, 0.12f, 0), new Vector3(0.12f, 0.15f, 0.12f), default, false);      // little statues of the temple
                    else { P(tr, PrimitiveType.Cylinder, Cloth(awn[k % 3]), q + new Vector3(0, 0.03f, 0), new Vector3(0.35f, 0.02f, 0.35f), default, false); P(tr, PrimitiveType.Sphere, Cloth(awn[k % 3]), q + new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.12f, 0.2f), default, false); }      // hats
                }
                Person(tr, "Idle_Loop", c + new Vector3(0, 0, 1f), 180f);
            }
            for (int i = 0; i < 6; i++) { var p = Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4f + i * 1.6f, 0, -0.8f), (i % 3 - 1) * 20f, i == 4); if (p != null && i % 2 == 1) P(p.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f), 0.6f), new Vector3(0.12f, 1.25f, 0.2f), new Vector3(0.16f, 0.11f, 0.08f), default, false); }
            v.look = L(v, new Vector3(0, 1.2f, 0.5f)); v.view = 10f;
        }

        void CruiseShip()
        {
            if (!In(7, 11) || !CoastSpot(110f, out var shore, out var dir)) return;
            var v = V("O9 the cruise ship in port", 7, 11, () => tribe.tourism >= 3 || TestAll, G(shore), 700f); if (v == null || Crowded(v, 14f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            var white = Paint(new Color(1.08f, 1.08f, 1.1f), 0.6f); var hull = Paint(new Color(0.12f, 0.15f, 0.3f), 0.6f);
            var ship = new GameObject("Ship").transform; ship.SetParent(tr, false); ship.localPosition = new Vector3(0, 0, 30f); ship.localRotation = Quaternion.Euler(0, 90f, 0);
            P(ship, PrimitiveType.Cube, hull, new Vector3(0, 2f, 0), new Vector3(70f, 6f, 12f));
            for (int d = 0; d < 5; d++) P(ship, PrimitiveType.Cube, white, new Vector3(-3f, 6f + d * 2.6f, 0), new Vector3(58f - d * 7f, 2.6f, 11f - d * 0.5f));      // decks
            for (int d = 0; d < 5; d++) for (int w = 0; w < 18 - d * 2; w++) P(ship, PrimitiveType.Cube, Paint(new Color(0.25f, 0.35f, 0.45f), 0.95f), new Vector3(-30f + d * 3.5f + w * 3f, 6.3f + d * 2.6f, -5.55f + d * 0.25f), new Vector3(1.6f, 0.9f, 0.04f), default, false);
            P(ship, PrimitiveType.Cylinder, Paint(Banner[(tribe.id + 1) % Banner.Length], 0.5f), new Vector3(-12f, 21f, 0), new Vector3(4f, 3f, 4f));      // the funnel
            P(ship, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.6f, -9f), new Vector3(80f, 1.2f, 4f));      // the quay
            P(ship, PrimitiveType.Cube, Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(8f, 3.2f, -6.5f), new Vector3(1.6f, 0.15f, 6f), new Vector3(-25f, 0, 0));      // the gangway
            for (int i = 0; i < 14; i++) Person(ship, "Walk_Loop", new Vector3(-10f + i * 1.6f, 1.2f, -9.5f - (i % 2) * 0.8f), (i % 2) * 180f + 90f, i % 5 == 2);
            v.look = tr.TransformPoint(new Vector3(0, 8f, 30f)); v.view = 70f;
        }

        void Airport()
        {
            var v = PlaceGood("O10 the airport", 7, 11, () => tribe.tourism >= 4 || TestAll, 150f, 450f, 30f, 30f, 6f); if (v == null || !Footprint(v, 40f, 20f)) return;
            Paved(v, 30f); FaceFront(v); var tr = v.go.transform;
            var tarmac = Paint(new Color(0.22f, 0.22f, 0.24f), 0.2f); var line = Paint(new Color(1.15f, 1.15f, 1.1f), 0.2f);
            P(tr, PrimitiveType.Cube, tarmac, new Vector3(0, 0.05f, 0), new Vector3(110f, 0.6f, 12f), default, false);      // the runway, raised a little over the grass
            for (int k = 0; k < 14; k++) P(tr, PrimitiveType.Cube, line, new Vector3(-50f + k * 7.5f, 0.36f, 0), new Vector3(4f, 0.01f, 0.4f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.88f, 0.9f), 0.6f), new Vector3(0, 4f, 22f), new Vector3(40f, 8f, 10f));      // the terminal
            P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.45f, 0.55f), 0.95f), new Vector3(0, 4.5f, 16.95f), new Vector3(38f, 5f, 0.05f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.9f, 0.9f, 0.92f), 0.5f), new Vector3(26f, 9f, 20f), new Vector3(2.4f, 9f, 2.4f));      // the control tower
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.3f, 0.45f, 0.55f), 0.95f), new Vector3(26f, 19f, 20f), new Vector3(4f, 1.2f, 4f));
            // a plane taking off down the runway, again and again
            var plane = new GameObject("Plane").transform; plane.SetParent(tr, false);
            var body = Paint(new Color(1.05f, 1.05f, 1.08f), 0.7f);
            P(plane, PrimitiveType.Capsule, body, Vector3.zero, new Vector3(3f, 14f, 3f), new Vector3(0, 0, 90f));
            P(plane, PrimitiveType.Cube, body, new Vector3(0, -0.3f, 0), new Vector3(4f, 0.3f, 26f));      // the wings
            P(plane, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.6f), new Vector3(-12f, 2.5f, 0), new Vector3(3f, 4f, 0.3f));      // the tail
            for (int e = 0; e < 2; e++) P(plane, PrimitiveType.Cylinder, Paint(new Color(0.6f, 0.6f, 0.62f), 0.6f), new Vector3(1f, -1.2f, e == 0 ? -6f : 6f), new Vector3(1.2f, 1.5f, 1.2f), new Vector3(0, 0, 90f));
            P(tr, PrimitiveType.Capsule, body, new Vector3(-10f, 2.4f, 12f), new Vector3(3f, 12f, 3f), new Vector3(0, 0, 90f));      // a second plane at the gate
            P(tr, PrimitiveType.Cube, body, new Vector3(-10f, 2.1f, 12f), new Vector3(3.5f, 0.3f, 22f));
            for (int i = 0; i < 8; i++) Person(tr, "Walk_Carry_Loop", new Vector3(-12f + i * 3f, 0.1f, 16f), i % 2 == 0 ? 90f : 270f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float ph = (t * 0.05f) % 1f;
                float x = Mathf.Lerp(-55f, 80f, ph), y = 2.4f + Mathf.Max(0f, x - 10f) * 0.25f;
                plane.localPosition = new Vector3(x, y, 0); plane.localRotation = Quaternion.Euler(0, 0, x > 10f ? 12f : 0f);
            };
            v.look = L(v, new Vector3(0, 5f, 6f)); v.view = 60f;
        }

        // ------------------------------------------------------------ faith

        void WaysideShrine()
        {
            var v = PlaceGood("O11 a wayside shrine", 2, 6, () => tribe.faith >= 1 || TestAll, 20f, 140f, 3f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 0.6f, 0.3f), new Vector3(0.7f, 1.2f, 0.5f));      // the post
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.55f, 0.3f), new Vector3(0.9f, 0.7f, 0.6f));      // the little house
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 2f, 0.3f), new Vector3(1f, 0.12f, 0.7f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.12f, 0.1f), 0.3f), new Vector3(0, 1.55f, 0.01f), new Vector3(0.5f, 0.45f, 0.02f), default, false);      // the niche
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.7f, 0.3f), 3f), new Vector3(0, 1.4f, 0.03f), Vector3.one * 0.08f, default, false);      // the lamp
            for (int f = 0; f < 5; f++) P(tr, PrimitiveType.Sphere, Paint(Banner[f % Banner.Length], 0.3f), new Vector3(-0.3f + f * 0.15f, 0.08f, -0.2f), Vector3.one * 0.12f, default, false);      // flowers at the foot
            Person(tr, "Kneeling_Loop", new Vector3(0.9f, 0, -0.6f), -35f);      // kneeling to one side, so the shrine shows
            Person(tr, "Walk_Loop", new Vector3(2.5f, 0, -2f), 270f, true);
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 5f;
        }

        void Cloister()
        {
            var v = PlaceGood("O12 monks in the cloister", 3, 6, () => (tribe.faith >= 2 || TestAll) && Day, 25f, 180f, 9f, 9f, 3f); if (v == null || !Footprint(v, 8f, 8f)) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = PaleStone;
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.45f, 0.6f, 0.35f)), new Vector3(0, 0.02f, 0), new Vector3(8f, 0.04f, 8f), default, false);      // the garth
            P(tr, PrimitiveType.Cylinder, stone, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.4f, 1.2f));      // the well
            // arcades on three sides
            for (int s = 0; s < 3; s++)
                for (int a = 0; a < 6; a++)
                {
                    Vector3 c = s == 0 ? new Vector3(-5f + a * 2f, 0, 5f) : s == 1 ? new Vector3(-5.5f, 0, -4f + a * 1.8f) : new Vector3(5.5f, 0, -4f + a * 1.8f);
                    P(tr, PrimitiveType.Cylinder, stone, c + new Vector3(0, 1.2f, 0), new Vector3(0.3f, 1.2f, 0.3f));
                }
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 2.6f, 5f), new Vector3(12f, 0.4f, 1.6f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(s == 0 ? -5.5f : 5.5f, 2.6f, 0.5f), new Vector3(1.6f, 0.4f, 10f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 3.1f, 5.4f), new Vector3(12.4f, 0.2f, 2.4f), new Vector3(-15f, 0, 0));
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 4f, 7f), new Vector3(12f, 8f, 1f));      // the church wall behind
            P(tr, PrimitiveType.Cube, stone, new Vector3(3f, 9f, 7f), new Vector3(2f, 10f, 2f));      // the bell tower
            var robe = Cloth(new Color(0.35f, 0.25f, 0.18f));
            for (int i = 0; i < 6; i++)
            {
                var m = Person(tr, i % 3 == 0 ? "Walk_Formal_Loop" : i % 3 == 1 ? "Kneeling_Loop" : "Idle_Loop", new Vector3(-3f + i * 1.2f, 0, (i % 2) * 2f - 1.5f), i * 60f);
                if (m != null) { P(m.transform, PrimitiveType.Cylinder, robe, new Vector3(0, 0.8f, 0), new Vector3(0.55f, 0.8f, 0.5f), default, false); P(m.transform, PrimitiveType.Sphere, robe, new Vector3(0, 1.7f, -0.05f), new Vector3(0.36f, 0.32f, 0.36f), default, false); }      // habits and hoods
            }
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cube, Wood, new Vector3(-3.6f + b * 0.6f, 0.3f, -3.4f), new Vector3(0.45f, 0.6f, 0.45f));      // beehives
            v.look = L(v, new Vector3(0, 1.5f, 0.5f)); v.view = 16f;
        }

        void Cathedral()
        {
            var v = PlaceGood("O13 the cathedral", 4, 8, () => tribe.faith >= 3 || TestAll, 20f, 160f, 14f, 13f, 4f); if (v == null || !Footprint(v, 12f, 14f)) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = StructureVisuals.Mat("stacked_stone_wall", 2f, new Color(1.1f, 1.02f, 0.88f), 0.08f, "Building", 0.6f);
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 8f, 10f), new Vector3(12f, 16f, 22f));      // the nave
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 17f, 10f), new Vector3(12.4f, 2f, 22.4f));
            for (int s = 0; s < 2; s++)      // the twin towers with spires
            {
                P(tr, PrimitiveType.Cube, stone, new Vector3(s == 0 ? -4.5f : 4.5f, 14f, -1f), new Vector3(4f, 28f, 4f));
                P(tr, PrimitiveType.Cylinder, Roof, new Vector3(s == 0 ? -4.5f : 4.5f, 31f, -1f), new Vector3(3f, 3f, 3f));
                P(tr, PrimitiveType.Capsule, Roof, new Vector3(s == 0 ? -4.5f : 4.5f, 35f, -1f), new Vector3(1.4f, 4f, 1.4f));
                for (int w = 0; w < 3; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.2f), 0.6f), new Vector3(s == 0 ? -4.5f : 4.5f, 12f + w * 5f, -3.02f), new Vector3(1f, 2.6f, 0.04f), default, false);
            }
            P(tr, PrimitiveType.Cylinder, GlowMat(new Color(0.7f, 0.35f, 0.9f), 1.3f), new Vector3(0, 11f, -1.02f), new Vector3(3.2f, 0.04f, 3.2f), new Vector3(90f, 0, 0), false);      // the rose window
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.12f, 0.08f), 0.4f), new Vector3(0, 3f, -1.02f), new Vector3(3f, 6f, 0.05f), default, false);      // the great door
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(0, 0.15f + s * 0.3f, -2f - s * 0.6f), new Vector3(10f, 0.3f, 1.2f));      // steps
            for (int i = 0; i < 14; i++) Person(tr, i % 4 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-5f + (i % 7) * 1.6f, 0, -5f - (i / 7) * 1.6f), 0f, i % 5 == 2);
            v.look = L(v, new Vector3(0, 9f, -1f)); v.view = 34f;
        }

        void Pilgrims()
        {
            var v = V("O14 pilgrims on the road", 2, 8, () => (tribe.faith >= 2 || TestAll) && Day, G(centre), 300f); if (v == null) return;
            var path = Street(139); ClearPath(path);
            GameObject first = null;
            var cloak = Cloth(new Color(0.55f, 0.5f, 0.42f));
            for (int i = 0; i < 9; i++)
            {
                var w = Walker(v, "Walk_Formal_Loop", path, 0.6f, 0.3f + i * 0.007f, i == 6);
                if (w == null) continue; first ??= w;
                P(w.transform, PrimitiveType.Cylinder, cloak, new Vector3(0, 0.9f, 0), new Vector3(0.56f, 0.75f, 0.5f), default, false);
                P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1f, 0.2f), new Vector3(0.03f, 1f, 0.03f), default, false);      // the staff
                if (i % 2 == 0) P(w.transform, PrimitiveType.Cylinder, Cloth(new Color(0.4f, 0.32f, 0.2f)), new Vector3(0, 1.85f, 0), new Vector3(0.5f, 0.03f, 0.5f), default, false);      // broad hats
                if (i == 0) { P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(-0.25f, 1.6f, 0.2f), new Vector3(0.03f, 1f, 0.03f), default, false); P(w.transform, PrimitiveType.Cube, Cloth(Banner[tribe.id % Banner.Length]), new Vector3(-0.25f, 2.5f, 0.2f), new Vector3(0.5f, 0.6f, 0.02f), default, false); }      // the banner at the front
            }
            LookAtWalker(v, first, 1.4f); v.view = 11f;
        }

        void QuietChapel()
        {
            var v = PlaceGood("O15 a quiet chapel among the towers", 8, 11, () => tribe.faith >= 4 || TestAll, 8f, 70f, 6f, 6f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var white = Paint(new Color(1.1f, 1.1f, 1.1f), 0.4f);
            P(tr, PrimitiveType.Cube, white, new Vector3(0, 2f, 2f), new Vector3(5f, 4f, 7f));
            P(tr, PrimitiveType.Cube, white, new Vector3(0, 4.6f, 2f), new Vector3(3.6f, 1.2f, 7f), new Vector3(0, 0, 45f));      // the pitched roof
            P(tr, PrimitiveType.Cube, white, new Vector3(0, 6.5f, -1.2f), new Vector3(0.12f, 1.6f, 0.12f));      // a plain cross
            P(tr, PrimitiveType.Cube, white, new Vector3(0, 6.9f, -1.2f), new Vector3(0.8f, 0.12f, 0.12f));
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.85f, 0.6f), 1.2f), new Vector3(0, 1.4f, -1.52f), new Vector3(1.4f, 2.8f, 0.04f), default, false);      // the open door, candlelit inside
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cylinder, GlowMat(new Color(1f, 0.75f, 0.35f), 3f), new Vector3(-0.5f + c * 0.2f, 0.6f, -1.6f), new Vector3(0.04f, 0.08f, 0.04f), default, false);
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.62f, 0.7f), 0.95f), new Vector3(s == 0 ? -9f : 9f, 18f, 6f), new Vector3(8f, 36f, 8f));      // the glass towers either side
            Person(tr, "Sitting_Idle_Loop", new Vector3(-1.8f, 0.05f, -2.4f), 0f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-1.8f, 0.42f, -2.4f), new Vector3(1.4f, 0.08f, 0.45f));
            Person(tr, "Walk_Loop", new Vector3(2.5f, 0, -3.5f), 300f);
            v.look = L(v, new Vector3(0, 3f, 0)); v.view = 16f;
        }
    }
}
