using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round sixteen in the towns: the late ages (drone deliveries, solar roofs, robots helping, the maglev,
    /// rooftop gardens), the stadium on match day, fans with scarves, the cup parade; detectives, the court, a bank
    /// robbery chase and a jailbreak; and weather on every newer scene (snow on its roofs, puddles and umbrellas).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round16Builders()
        {
            yield return DroneDeliveries; yield return SolarRoofs; yield return RobotHelpers; yield return Maglev; yield return RooftopGardens;
            yield return Stadium; yield return FansToTheMatch; yield return CupParade;
            yield return Detectives; yield return CourtTrial; yield return RobberyChase; yield return Jailbreak;
        }

        /// <summary>Weather for the scenes of rounds six on: added to each once the town's scenes are built.</summary>
        void DressForWeather()
        {
            foreach (var v in vigs)
            {
                if (v?.go == null || v.name.Length < 2 || "RSTUVWXYZQPONMLKJIHGF".IndexOf(v.name[0]) < 0 || !char.IsDigit(v.name[1])) continue;
                if (v.go.GetComponent<TownWeather>() == null) v.go.AddComponent<TownWeather>().Init(world, Roof, era);
            }
        }

        /// <summary>Indoor and paved scenes: no grass growing through the floor.</summary>
        void Paved(Vig v, float r) { GetComponent<WorldView>()?.ClearGroundCover(new Vec2(v.at.x, v.at.z), r); GrassField.Pave(v.at.x, v.at.z, r); }      // round nineteen: the grass blades too (they came up through floors)

        static Material TeamCloth(int id) => Cloth(Banner[(id + 3) % Banner.Length]);

        // ------------------------------------------------------------ the late ages

        void DroneDeliveries()
        {
            var v = PlaceGood("P1 drones delivering parcels", 8, 11, () => Day || TestAll, 8f, 70f, 9f, 9f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var white = Paint(new Color(0.95f, 0.96f, 0.98f), 0.5f);
            for (int h = 0; h < 3; h++) { P(tr, PrimitiveType.Cube, white, new Vector3(-6f + h * 6f, 2f, 3f - (h % 2) * 2f), new Vector3(4.5f, 4f, 4.5f)); P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.32f, 0.35f), 0.4f), new Vector3(-6f + h * 6f, 4.05f, 3f - (h % 2) * 2f), new Vector3(4.6f, 0.1f, 4.6f)); }
            P(tr, PrimitiveType.Cylinder, GlowMat(new Color(0.4f, 0.9f, 1f), 1.4f), new Vector3(0, 4.12f, 1f), new Vector3(1.6f, 0.02f, 1.6f), default, false);      // the landing ring on a roof
            var drones = new List<Transform>();
            for (int d = 0; d < 4; d++)
            {
                var dr = new GameObject("Drone").transform; dr.SetParent(tr, false);
                P(dr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.17f), 0.7f), Vector3.zero, new Vector3(0.5f, 0.12f, 0.5f));
                for (int r = 0; r < 4; r++) P(dr, PrimitiveType.Cylinder, GlowMat(new Color(0.8f, 0.9f, 1f), 0.6f), new Vector3(r % 2 == 0 ? -0.35f : 0.35f, 0.08f, r < 2 ? -0.35f : 0.35f), new Vector3(0.32f, 0.005f, 0.32f), default, false);
                P(dr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.6f, 0.4f), 0.2f), new Vector3(0, -0.3f, 0), new Vector3(0.35f, 0.3f, 0.35f));      // the parcel
                drones.Add(dr);
            }
            Person(tr, "Idle_Loop", new Vector3(2f, 0, -2f), 30f); Person(tr, "Idle_Talking_Loop", new Vector3(-3f, 0, -2.5f), 0f, true);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int d = 0; d < drones.Count; d++)
                {
                    float a = t * 0.25f + d * 1.57f;
                    drones[d].localPosition = new Vector3(Mathf.Sin(a) * 7f, 6.5f + Mathf.Sin(a * 2f + d) * 1.2f, 1f + Mathf.Cos(a * 0.7f) * 4f);
                    drones[d].localRotation = Quaternion.Euler(Mathf.Sin(a) * 8f, a * 30f, 0);
                }
            };
            v.look = L(v, new Vector3(0, 4.5f, 1f)); v.view = 18f;
        }

        void SolarRoofs()
        {
            var v = PlaceGood("P2 solar roofs", 8, 11, () => Day || TestAll, 8f, 70f, 9f, 9f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var panel = Paint(new Color(0.08f, 0.14f, 0.3f), 0.97f); var frame = Metal(new Color(0.8f, 0.82f, 0.85f));
            for (int h = 0; h < 4; h++)
            {
                float x = -6f + h * 4f;
                P(tr, PrimitiveType.Cube, h % 2 == 0 ? Whitewash : Paint(new Color(0.85f, 0.75f, 0.6f), 0.3f), new Vector3(x, 1.6f, 1.5f), new Vector3(3.8f, 3.2f, 3.5f));
                P(tr, PrimitiveType.Cube, Roof, new Vector3(x, 3.6f, 0.6f), new Vector3(3.9f, 0.15f, 2.4f), new Vector3(-28f, 0, 0));
                P(tr, PrimitiveType.Cube, Roof, new Vector3(x, 3.6f, 2.4f), new Vector3(3.9f, 0.15f, 2.4f), new Vector3(28f, 0, 0));
                for (int c = 0; c < 3; c++) for (int r = 0; r < 2; r++)
                {
                    P(tr, PrimitiveType.Cube, panel, new Vector3(x - 1.2f + c * 1.2f, 3.4f + r * 0.5f, 0.75f - r * 0.95f + 0.6f), new Vector3(1.1f, 0.04f, 0.9f), new Vector3(-28f, 0, 0), false);
                    P(tr, PrimitiveType.Cube, frame, new Vector3(x - 1.2f + c * 1.2f, 3.39f + r * 0.5f, 0.75f - r * 0.95f + 0.6f), new Vector3(1.15f, 0.03f, 0.95f), new Vector3(-28f, 0, 0), false);
                }
                P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.92f), 0.5f), new Vector3(x + 1.6f, 0.6f, -0.35f), new Vector3(0.6f, 1.1f, 0.25f));      // the home battery
                P(tr, PrimitiveType.Cube, GlowMat(new Color(0.3f, 1f, 0.5f), 1.6f), new Vector3(x + 1.6f, 0.95f, -0.49f), new Vector3(0.1f, 0.1f, 0.01f), default, false);
            }
            // a small wind turbine at the end of the row
            P(tr, PrimitiveType.Cylinder, frame, new Vector3(9f, 4f, 1.5f), new Vector3(0.2f, 4f, 0.2f));
            var rotor = new GameObject("Rotor").transform; rotor.SetParent(tr, false); rotor.localPosition = new Vector3(9f, 8f, 1.2f);
            for (int b = 0; b < 3; b++) P(rotor, PrimitiveType.Cube, Paint(new Color(1f, 1f, 1f), 0.5f), Quaternion.Euler(0, 0, b * 120f) * new Vector3(0, 1.2f, 0), new Vector3(0.18f, 2.4f, 0.05f), new Vector3(0, 0, b * 120f));
            Person(tr, "Walk_Loop", new Vector3(-4f, 0, -1.8f), 90f); Person(tr, "Idle_Loop", new Vector3(3f, 0, -1.4f), 200f);
            float t = 0f;
            v.tick = dt => { t += dt; rotor.localRotation = Quaternion.Euler(0, 0, -t * 90f); };
            v.look = L(v, new Vector3(0, 2.6f, 0.5f)); v.view = 18f;
        }

        GameObject Robot(Transform tr, Vector3 at, float yaw)
        {
            var r = new GameObject("Robot"); r.transform.SetParent(tr, false); r.transform.localPosition = at; r.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var shell = Paint(new Color(0.95f, 0.96f, 0.98f), 0.85f); var dark = Paint(new Color(0.12f, 0.12f, 0.14f), 0.7f);
            P(r.transform, PrimitiveType.Capsule, shell, new Vector3(0, 0.75f, 0), new Vector3(0.45f, 0.5f, 0.35f));
            P(r.transform, PrimitiveType.Sphere, shell, new Vector3(0, 1.45f, 0), new Vector3(0.36f, 0.3f, 0.32f));
            P(r.transform, PrimitiveType.Cube, dark, new Vector3(0, 1.46f, 0.14f), new Vector3(0.26f, 0.1f, 0.06f), default, false);
            P(r.transform, PrimitiveType.Cube, GlowMat(new Color(0.35f, 0.85f, 1f), 2.5f), new Vector3(0, 1.46f, 0.17f), new Vector3(0.2f, 0.03f, 0.01f), default, false);      // the eye strip
            for (int a = 0; a < 2; a++) P(r.transform, PrimitiveType.Capsule, shell, new Vector3(a == 0 ? -0.3f : 0.3f, 0.85f, 0.05f), new Vector3(0.1f, 0.28f, 0.1f), new Vector3(-20f, 0, 0));
            P(r.transform, PrimitiveType.Cylinder, dark, new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.12f, 0.4f));      // it rolls on a base
            return r;
        }

        void RobotHelpers()
        {
            var v = V("P3 robots helping in the street", 9, 11, () => Day || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(107); ClearPath(path);
            var first = Robot(v.go.transform, Vector3.zero, 0f);
            P(first.transform, PrimitiveType.Cube, Paint(Banner[2], 0.4f), new Vector3(0.32f, 0.7f, 0.2f), new Vector3(0.1f, 0.35f, 0.3f), default, false);      // carrying the shopping
            Walk(first, path, 0.9f, Lane + 0.6f, 0.4f);
            Walker(v, "Walk_Formal_Loop", path, 0.9f, 0.4005f);      // walking with an old lady
            var two = Robot(v.go.transform, Vector3.zero, 0f);
            P(two.transform, PrimitiveType.Cylinder, Paint(new Color(0.2f, 0.5f, 0.3f), 0.5f), new Vector3(0.3f, 0.5f, 0.35f), new Vector3(0.05f, 0.5f, 0.05f), new Vector3(30f, 0, 0), false);      // a broom
            Walk(two, Reverse(path), 0.4f, Lane + 2.2f, 0.2f);
            for (int i = 0; i < 4; i++) Walker(v, "Walk_Loop", i % 2 == 0 ? path : Reverse(path), 1.1f, 0.2f + i * 0.13f, i == 3);
            LookAtWalker(v, first, 1.2f); v.view = 9f;
        }

        void Maglev()
        {
            var v = PlaceGood("P4 the maglev gliding by", 9, 11, () => Day || TestAll, 25f, 180f, 10f, 10f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var concrete = PaleStone; var white = Paint(new Color(0.97f, 0.97f, 1f), 0.9f);
            P(tr, PrimitiveType.Cube, concrete, new Vector3(0, 5f, 0), new Vector3(60f, 0.6f, 1.6f));      // the guideway
            for (int p = 0; p < 6; p++) P(tr, PrimitiveType.Cylinder, concrete, new Vector3(-25f + p * 10f, 2.4f, 0), new Vector3(0.9f, 2.4f, 0.9f));
            var train = new GameObject("Maglev").transform; train.SetParent(tr, false);
            P(train, PrimitiveType.Capsule, white, new Vector3(0, 6.3f, 0), new Vector3(2.4f, 7f, 2.2f), new Vector3(0, 0, 90f));
            P(train, PrimitiveType.Cube, Paint(new Color(0.15f, 0.25f, 0.4f), 0.97f), new Vector3(0, 6.6f, 0), new Vector3(12f, 0.6f, 2.25f), default, false);      // the window band
            P(train, PrimitiveType.Cube, GlowMat(new Color(0.4f, 0.8f, 1f), 1.5f), new Vector3(0, 5.65f, 0), new Vector3(12f, 0.08f, 2.2f), default, false);
            for (int i = 0; i < 3; i++) Person(tr, "Idle_Loop", new Vector3(-6f + i * 5f, 0, -4f), 0f, i == 1);
            float t = 0f;
            v.tick = dt => { t += dt; float ph = (t * 0.06f) % 2f; float x = ph < 1f ? Mathf.Lerp(-45f, 45f, ph) : Mathf.Lerp(45f, -45f, ph - 1f); train.localPosition = new Vector3(x, 0, 0); };
            v.look = L(v, new Vector3(0, 5f, 0)); v.view = 26f;
        }

        void RooftopGardens()
        {
            var v = PlaceGood("P5 gardens on the rooftops", 8, 11, () => Day || TestAll, 8f, 70f, 8f, 8f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.82f, 0.84f, 0.87f), 0.6f), new Vector3(0, 4f, 1f), new Vector3(12f, 8f, 8f));      // a block of flats
            for (int f = 0; f < 3; f++) for (int w = 0; w < 5; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(-4.4f + w * 2.2f, 1.6f + f * 2.4f, -3.02f), new Vector3(1.4f, 1.4f, 0.04f), default, false);
            var soil = StructureVisuals.Mat("dirt", 2f, new Color(0.55f, 0.42f, 0.32f));
            for (int b = 0; b < 4; b++)
            {
                var c = new Vector3(-4f + (b % 2) * 8f, 8.2f, -1f + (b / 2) * 4f);
                P(tr, PrimitiveType.Cube, Wood, c, new Vector3(3f, 0.4f, 2f));
                P(tr, PrimitiveType.Cube, soil, c + new Vector3(0, 0.21f, 0), new Vector3(2.8f, 0.02f, 1.8f), default, false);
                for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Sphere, k % 3 == 0 ? Paint(new Color(0.9f, 0.25f, 0.2f), 0.5f) : LeafMat, c + new Vector3(-1f + (k % 3) * 1f, 0.45f, -0.5f + (k / 3) * 1f), Vector3.one * (k % 3 == 0 ? 0.2f : 0.45f), default, false);      // tomatoes and greens
            }
            Canopy(tr, new Vector3(0, 10f, 3.5f), 1.4f);
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 8.8f, 3.5f), new Vector3(0.25f, 0.8f, 0.25f));
            Person(tr, "Kneeling_Loop", new Vector3(-4f, 8f, -2.4f), 0f);
            Person(tr, "Idle_Talking_Loop", new Vector3(2f, 8f, 1f), 200f);
            Person(tr, "Walk_Carry_Loop", new Vector3(4f, 8f, -2.6f), 270f, true);
            v.look = L(v, new Vector3(0, 8.6f, 0.5f)); v.view = 16f;
        }

        // ------------------------------------------------------------ sport

        void Stadium()
        {
            var v = PlaceGood("P6 the stadium on match day", 6, 10, () => (tribe.league >= 2 && sim.MatchDay(tribe)) || TestAll, 40f, 220f, 22f, 20f, 5f); if (v == null || !Footprint(v, 22f, 16f)) return;
            Paved(v, 24f); FaceFront(v); var tr = v.go.transform;
            var grass = Paint(new Color(0.25f, 0.55f, 0.22f), 0.2f); var line = Paint(new Color(1.15f, 1.15f, 1.15f), 0.2f);
            P(tr, PrimitiveType.Cube, grass, new Vector3(0, 0.03f, 0), new Vector3(30f, 0.06f, 20f), default, false);
            P(tr, PrimitiveType.Cube, line, new Vector3(0, 0.07f, 0), new Vector3(0.12f, 0.01f, 20f), default, false);
            P(tr, PrimitiveType.Cylinder, line, new Vector3(0, 0.065f, 0), new Vector3(5f, 0.005f, 5f), default, false);
            P(tr, PrimitiveType.Cylinder, grass, new Vector3(0, 0.07f, 0), new Vector3(4.7f, 0.006f, 4.7f), default, false);
            for (int s = 0; s < 2; s++) { P(tr, PrimitiveType.Cube, line, new Vector3(s == 0 ? -14.8f : 14.8f, 1.2f, 0), new Vector3(0.12f, 2.4f, 0.12f), default, false); P(tr, PrimitiveType.Cube, line, new Vector3(s == 0 ? -14.8f : 14.8f, 2.4f, 0), new Vector3(0.12f, 0.12f, 7.3f), default, false); }      // the goals
            // the stands: three tiers on the long sides and one end, full of colour
            var stand = PaleStone; var teamA = Banner[tribe.id % Banner.Length]; var teamB = Banner[(tribe.id + 3) % Banner.Length];
            for (int side = 0; side < 3; side++)
                for (int tier = 0; tier < 4; tier++)
                {
                    Vector3 c; Vector3 sc;
                    if (side < 2) { c = new Vector3(0, 0.6f + tier * 1.1f, (side == 0 ? 1 : -1) * (12f + tier * 1.4f)); sc = new Vector3(32f, 1.1f, 1.4f); }
                    else { c = new Vector3(17f + tier * 1.4f, 0.6f + tier * 1.1f, 0); sc = new Vector3(1.4f, 1.1f, 22f); }
                    if (side == 1 && tier == 0) continue;      // leave the near side low so the camera sees in
                    P(tr, PrimitiveType.Cube, stand, c, sc);
                    // the crowd: small coloured blocks along each tier, the home end in team colours
                    int n = side < 2 ? 26 : 18;
                    for (int k = 0; k < n; k++)
                    {
                        var pos = side < 2 ? new Vector3(-15f + k * 30f / n, c.y + 0.75f, c.z) : new Vector3(c.x, c.y + 0.75f, -10f + k * 20f / n);
                        var col = (k + tier) % 3 == 0 ? (side == 2 ? teamB : teamA) : new Color(0.3f + (k * 37 % 10) * 0.05f, 0.25f + (k * 13 % 7) * 0.05f, 0.25f);
                        P(tr, PrimitiveType.Cube, Cloth(col), pos, new Vector3(0.6f, 0.5f, 0.4f), default, false);
                    }
                }
            for (int f = 0; f < 4; f++)      // floodlights at the corners
            {
                var c = new Vector3(f % 2 == 0 ? -18f : 18f, 0, f < 2 ? -16f : 16f);
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.62f, 0.65f)), c + new Vector3(0, 8f, 0), new Vector3(0.4f, 8f, 0.4f));
                P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.98f, 0.9f), 3f), c + new Vector3(0, 16.3f, 0), new Vector3(2.4f, 1.2f, 0.3f), new Vector3(0, f % 2 == 0 ? 45f : -45f, 0), false);
            }
            // the players: two teams in their shirts, and a ball
            var players = new List<Transform>();
            for (int i = 0; i < 14; i++)
            {
                var p = Person(tr, i % 3 == 0 ? "Jog_Fwd_Loop" : "Idle_Loop", new Vector3(-10f + (i % 7) * 3.3f, 0.06f, (i < 7 ? -1 : 1) * (2f + (i % 3) * 2.2f)), i < 7 ? 90f : 270f);
                if (p == null) continue;
                P(p.transform, PrimitiveType.Cylinder, Cloth(i < 7 ? teamA : teamB), new Vector3(0, 1.2f, 0), new Vector3(0.48f, 0.28f, 0.36f), default, false);
                players.Add(p.transform);
            }
            var ball = P(tr, PrimitiveType.Sphere, line, new Vector3(0, 0.15f, 0), Vector3.one * 0.25f).transform;
            float t = 0f;
            v.tick = dt => { t += dt; ball.localPosition = new Vector3(Mathf.Sin(t * 0.4f) * 8f, 0.15f + Mathf.Abs(Mathf.Sin(t * 2f)) * 0.6f, Mathf.Sin(t * 0.7f) * 5f); };
            v.look = L(v, new Vector3(0, 2f, 0)); v.view = 40f;
        }

        void FansToTheMatch()
        {
            var v = V("P7 fans walking to the match", 5, 10, () => (tribe.league >= 1 && sim.MatchDay(tribe)) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(109); ClearPath(path);
            var scarf = TeamCloth(tribe.id); GameObject first = null;
            for (int i = 0; i < 16; i++)
            {
                var w = Walker(v, i % 4 == 0 ? "Walk_Formal_Loop" : "Walk_Loop", path, 1f, 0.3f + (i % 5) * 0.006f + (i / 5) * 0.01f, i % 6 == 2);
                if (w == null) continue; first ??= w;
                P(w.transform, PrimitiveType.Cylinder, scarf, new Vector3(0, 1.48f, 0), new Vector3(0.32f, 0.05f, 0.3f), default, false);      // the scarf
                P(w.transform, PrimitiveType.Cube, scarf, new Vector3(0.08f, 1.25f, 0.13f), new Vector3(0.08f, 0.35f, 0.02f), default, false);
                if (i % 5 == 0) { P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.7f, 0.1f), new Vector3(0.02f, 0.5f, 0.02f), default, false); P(w.transform, PrimitiveType.Cube, scarf, new Vector3(0.5f, 2.05f, 0.1f), new Vector3(0.5f, 0.35f, 0.02f), default, false); }      // a flag
            }
            LookAtWalker(v, first, 1.4f); v.view = 12f;
        }

        void CupParade()
        {
            var v = V("P8 the cup parade", 6, 10, () => sim.CupParade(tribe) && Day || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(113); ClearPath(path);
            var bus = new GameObject("Bus"); bus.transform.SetParent(v.go.transform, false); var bt = bus.transform;
            var team = TeamCloth(tribe.id);
            P(bt, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.6f), new Vector3(0, 1.5f, 0), new Vector3(2.5f, 2.4f, 10f));
            P(bt, PrimitiveType.Cube, Paint(new Color(0.35f, 0.45f, 0.55f), 0.95f), new Vector3(0, 1.7f, 0), new Vector3(2.52f, 0.9f, 9f), default, false);
            P(bt, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.6f), new Vector3(0, 2.8f, 0), new Vector3(2.5f, 0.2f, 10f));      // the open top deck
            for (int i = 0; i < 8; i++)
            {
                var p = Person(bt, i == 3 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(i % 2 == 0 ? -0.6f : 0.6f, 2.9f, -3.5f + i), i % 2 == 0 ? 270f : 90f);
                if (p != null) P(p.transform, PrimitiveType.Cylinder, team, new Vector3(0, 1.2f, 0), new Vector3(0.48f, 0.28f, 0.36f), default, false);
            }
            var gold = Metal(new Color(1.2f, 0.9f, 0.35f));      // the cup held high
            P(bt, PrimitiveType.Cylinder, gold, new Vector3(0, 5.1f, 0), new Vector3(0.35f, 0.3f, 0.35f));
            P(bt, PrimitiveType.Cylinder, gold, new Vector3(0, 4.6f, 0), new Vector3(0.12f, 0.25f, 0.12f));
            for (int h = 0; h < 2; h++) P(bt, PrimitiveType.Cube, gold, new Vector3(h == 0 ? -0.25f : 0.25f, 5.15f, 0), new Vector3(0.08f, 0.25f, 0.18f), default, false);
            Walk(bus, path, 0.8f, Lane, 0.35f);
            for (int i = 0; i < 12; i++)
            {
                var w = Walker(v, i % 3 == 0 ? "Jog_Fwd_Loop" : "Walk_Loop", path, 0.8f, 0.33f + (i % 6) * 0.004f, i % 4 == 1);
                if (w != null) P(w.transform, PrimitiveType.Cylinder, team, new Vector3(0, 1.48f, 0), new Vector3(0.32f, 0.05f, 0.3f), default, false);
            }
            LookAtWalker(v, bus, 3f); v.view = 16f;
        }

        // ------------------------------------------------------------ crime and the law

        void Detectives()
        {
            var v = PlaceGood("P9 detectives at the scene", 5, 10, () => tribe.watch >= 3 && sim.RobberyNow(tribe) || TestAll, 6f, 60f, 6f, 6f); if (v == null) return;
            Paved(v, 7f); FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 2f, 2f), new Vector3(8f, 4f, 1f));      // the shop that was robbed
            P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.12f), 0.9f), new Vector3(0, 1.4f, 1.48f), new Vector3(3f, 1.8f, 0.04f), default, false);      // the smashed window
            for (int g = 0; g < 10; g++) P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.85f, 0.9f), 0.95f), new Vector3(-1.2f + g * 0.27f, 0.02f, 0.9f - (g % 3) * 0.25f), new Vector3(0.15f, 0.01f, 0.1f), new Vector3(0, g * 33f, 0), false);      // glass on the pavement
            // the tape round it
            var tape = Paint(new Color(1.1f, 0.9f, 0.1f), 0.5f);
            var posts = new[] { new Vector3(-3.5f, 0, 1.2f), new Vector3(-3.5f, 0, -1.6f), new Vector3(3.5f, 0, -1.6f), new Vector3(3.5f, 0, 1.2f) };
            foreach (var p in posts) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.95f, 0.95f), 0.4f), p + new Vector3(0, 0.5f, 0), new Vector3(0.08f, 0.5f, 0.08f));
            for (int k = 0; k < 3; k++) { var a = posts[k]; var b = posts[k + 1]; var mid = (a + b) * 0.5f + new Vector3(0, 0.9f, 0); P(tr, PrimitiveType.Cube, tape, mid, new Vector3(Mathf.Abs(b.x - a.x) + 0.05f, 0.08f, Mathf.Abs(b.z - a.z) + 0.05f), default, false); }
            var det = Person(tr, "Idle_Loop", new Vector3(-0.8f, 0, 0.2f), 20f);      // the detective in his long coat and hat
            if (det != null) { P(det.transform, PrimitiveType.Cylinder, Cloth(new Color(0.55f, 0.48f, 0.38f)), new Vector3(0, 0.85f, 0), new Vector3(0.5f, 0.55f, 0.45f), default, false); P(det.transform, PrimitiveType.Cylinder, Cloth(new Color(0.25f, 0.22f, 0.2f)), new Vector3(0, 1.85f, 0), new Vector3(0.4f, 0.02f, 0.4f), default, false); P(det.transform, PrimitiveType.Cube, Paint(new Color(1.1f, 1.05f, 0.95f), 0.2f), new Vector3(0.25f, 1.15f, 0.3f), new Vector3(0.12f, 0.16f, 0.02f), default, false); }
            Person(tr, "Crouch_Idle_Loop", new Vector3(0.8f, 0, 0.6f), 180f);      // looking at the glass
            var cam = Person(tr, "Idle_Loop", new Vector3(2f, 0, -0.4f), 300f);
            var flash = P(tr, PrimitiveType.Sphere, GlowMat(Color.white, 6f), new Vector3(1.8f, 1.5f, -0.1f), Vector3.one * 0.15f, default, false);
            for (int i = 0; i < 5; i++) Person(tr, "Idle_FoldArms_Loop", new Vector3(-3f + i * 1.5f, 0, -3.2f), 0f, i == 2);      // the curious, behind the tape
            float t = 0f;
            v.tick = dt => { t += dt; flash.SetActive(Mathf.Repeat(t, 2.6f) < 0.12f); };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 10f;
        }

        void CourtTrial()
        {
            var v = PlaceGood("P10 a trial in the courtroom", 4, 10, () => (Day && Wd != 6) || TestAll, 10f, 80f, 7f, 7f, 3f); if (v == null) return;
            Paved(v, 8f); FaceFront(v); var tr = v.go.transform;
            var panel = Wood; var dark = StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.45f, 0.32f, 0.22f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2.5f, 4f), new Vector3(10f, 5f, 0.3f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(s == 0 ? -5f : 5f, 2.5f, 1f), new Vector3(0.3f, 5f, 6f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, -0.1f, 1f), new Vector3(10f, 0.24f, 6f), default, false);
            P(tr, PrimitiveType.Cube, dark, new Vector3(0, 0.8f, 3.2f), new Vector3(4f, 1.6f, 1f));      // the bench, raised
            P(tr, PrimitiveType.Cube, dark, new Vector3(0, 1.25f, 3.7f), new Vector3(1.2f, 0.1f, 0.6f));
            Person(tr, "Sitting_Idle_Loop", new Vector3(0, 1.3f, 3.65f), 180f);      // the judge
            P(tr, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.85f, 0.4f)), new Vector3(0, 3.6f, 3.84f), new Vector3(0.9f, 0.04f, 0.9f), new Vector3(90f, 0, 0), false);      // the seal on the wall
            // the dock with the accused, and a guard
            P(tr, PrimitiveType.Cube, dark, new Vector3(3.4f, 0.5f, 1.2f), new Vector3(1.4f, 1f, 1.4f));
            Person(tr, "Idle_Loop", new Vector3(3.4f, 0.05f, 1.2f), 270f);
            Person(tr, "Idle_FoldArms_Loop", new Vector3(4.4f, 0, 0.4f), 270f);
            // the jury on two benches
            for (int r = 0; r < 2; r++) { P(tr, PrimitiveType.Cube, dark, new Vector3(-3.6f, 0.42f + r * 0.5f, 1.6f - r * 0.1f), new Vector3(1f, 0.08f, 3f)); for (int j = 0; j < 4; j++) Person(tr, "Sitting_Idle_Loop", new Vector3(-3.6f - r * 0.6f, 0.05f + r * 0.5f, 0.4f + j * 0.75f), 90f); }
            // the lawyer speaking, the public in rows
            Person(tr, "Idle_Talking_Loop", new Vector3(0.6f, 0, 1.4f), 160f);
            P(tr, PrimitiveType.Cube, dark, new Vector3(0.8f, 0.4f, 0.6f), new Vector3(2.4f, 0.8f, 0.6f));      // the lawyers' table
            for (int r = 0; r < 2; r++) { P(tr, PrimitiveType.Cube, dark, new Vector3(0.6f, 0.42f, -1f - r * 1.1f), new Vector3(5f, 0.08f, 0.45f)); for (int k = 0; k < 5; k++) Person(tr, "Sitting_Idle_Loop", new Vector3(-1.4f + k, 0.05f, -1f - r * 1.1f), 0f, (r + k) % 7 == 3); }
            v.look = L(v, new Vector3(0, 1.2f, 1.6f)); v.view = 11f;
        }

        void RobberyChase()
        {
            var v = V("P11 the bank robbers' getaway", 6, 10, () => sim.RobberyNow(tribe) && Day || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(127); ClearPath(path);
            GameObject Car(Color body, bool police)
            {
                var car = new GameObject(police ? "Police" : "Getaway"); car.transform.SetParent(v.go.transform, false); var ct = car.transform;
                P(ct, PrimitiveType.Cube, Paint(body, 0.7f), new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.7f, 4.2f));
                P(ct, PrimitiveType.Cube, Paint(police ? new Color(1.05f, 1.05f, 1.05f) : body * 0.8f, 0.7f), new Vector3(0, 1.15f, -0.2f), new Vector3(1.6f, 0.5f, 2.2f));
                P(ct, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(0, 1.15f, 0.92f), new Vector3(1.5f, 0.4f, 0.02f), default, false);
                for (int w = 0; w < 4; w++) P(ct, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f), new Vector3(w % 2 == 0 ? -0.9f : 0.9f, 0.33f, w < 2 ? -1.3f : 1.3f), new Vector3(0.65f, 0.12f, 0.65f), new Vector3(0, 0, 90f), false);
                return car;
            }
            var robbers = Car(new Color(0.12f, 0.12f, 0.14f), false);
            for (int s = 0; s < 2; s++) P(robbers.transform, PrimitiveType.Cube, Paint(new Color(0.65f, 0.6f, 0.45f), 0.2f), new Vector3(s == 0 ? -0.5f : 0.4f, 1.55f, -1.5f + s * 0.3f), new Vector3(0.45f, 0.4f, 0.4f), default, false);      // money bags in the back
            Walk(robbers, path, 7f, Lane, 0.42f);
            var police = Car(new Color(0.12f, 0.2f, 0.5f), true);
            var red = P(police.transform, PrimitiveType.Cube, GlowMat(new Color(1f, 0.1f, 0.1f), 4f), new Vector3(-0.3f, 1.48f, -0.2f), new Vector3(0.45f, 0.15f, 0.25f), default, false);
            var blue = P(police.transform, PrimitiveType.Cube, GlowMat(new Color(0.2f, 0.4f, 1f), 4f), new Vector3(0.3f, 1.48f, -0.2f), new Vector3(0.45f, 0.15f, 0.25f), default, false);
            Walk(police, path, 7f, Lane, 0.415f);
            for (int i = 0; i < 4; i++) Person(v.go.transform, "Idle_FoldArms_Loop", path[Mathf.Min(path.Count - 1, 3 + i * 2)] - v.go.transform.position + new Vector3(Lane + 3f, 0, 0), 270f, i == 2);      // people on the pavement watching
            float t = 0f;
            v.tick = dt => { t += dt; bool on = Mathf.Repeat(t * 3f, 1f) < 0.5f; red.SetActive(on); blue.SetActive(!on); };
            LookAtWalker(v, police, 1.5f); v.view = 16f;
        }

        void Jailbreak()
        {
            var v = PlaceGood("P12 the jailbreak", 4, 9, () => sim.JailbreakNow(tribe) || TestAll, 15f, 120f, 7f, 7f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 3.5f, 2f), new Vector3(14f, 7f, 1f));      // the prison wall
            for (int k = 0; k < 14; k++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.35f, 0.35f, 0.37f)), new Vector3(-6.5f + k, 7.3f, 2f), new Vector3(0.05f, 0.3f, 0.05f), default, false);      // spikes along the top
            P(tr, PrimitiveType.Cube, Stone, new Vector3(6f, 5f, 2f), new Vector3(2.4f, 10f, 2.4f));      // the watchtower
            P(tr, PrimitiveType.Cube, Roof, new Vector3(6f, 10.2f, 2f), new Vector3(2.8f, 0.3f, 2.8f));
            // the rope of knotted sheets over the wall
            var sheet = Paint(new Color(1.1f, 1.08f, 1.02f), 0.2f);
            for (int s = 0; s < 9; s++) P(tr, PrimitiveType.Cube, sheet, new Vector3(-2f + Mathf.Sin(s * 0.7f) * 0.05f, 6.9f - s * 0.75f, 1.42f), new Vector3(0.22f, 0.72f, 0.05f), new Vector3(0, 0, Mathf.Sin(s) * 4f), false);
            var climber = Person(tr, "Crouch_Idle_Loop", new Vector3(-2f, 3.2f, 1.2f), 180f);
            if (climber != null) P(climber.transform, PrimitiveType.Cylinder, Cloth(new Color(0.85f, 0.55f, 0.2f)), new Vector3(0, 1f, 0), new Vector3(0.5f, 0.5f, 0.45f), default, false);      // prison overalls
            // the searchlight from the tower, sweeping
            var beam = new GameObject("Searchlight").transform; beam.SetParent(tr, false); beam.localPosition = new Vector3(6f, 9.6f, 1.2f);
            var l = beam.gameObject.AddComponent<Light>(); l.type = LightType.Spot; l.range = 30f; l.spotAngle = 22f; l.intensity = 5f; l.color = new Color(1f, 0.97f, 0.85f);
            P(tr, PrimitiveType.Cylinder, GlowMat(new Color(1f, 0.97f, 0.85f), 4f), new Vector3(6f, 9.6f, 0.9f), new Vector3(0.5f, 0.15f, 0.5f), new Vector3(90f, 0, 0), false);
            Person(tr, "Jog_Fwd_Loop", new Vector3(3f, 0, 0.3f), 270f);      // a guard running
            float t = 0f;
            v.tick = dt => { t += dt; beam.localRotation = Quaternion.Euler(35f, 180f + Mathf.Sin(t * 0.5f) * 40f, 0); };
            v.look = L(v, new Vector3(-1f, 3.5f, 0)); v.view = 16f;
        }
    }

    /// <summary>Weather on a town scene: snow on its roofs when snow lies on the ground, and in the rain a few puddles and
    /// umbrellas over the people standing about. Built once, the first time it's needed, then switched on and off.</summary>
    public class TownWeather : MonoBehaviour
    {
        World world; Material roof; GameObject snow, rain, night, leaves, blossom, summer; float check; int era;
        public static bool ForceAutumn, ForceSpring, ForceSummer; public static int Leafed, Blossomed, Summered;
        public static int Lit;
        static Material snowMat, puddleMat;
        public static int Snowed, Rained;
        public void Init(World w, Material roofMat, int age) { world = w; roof = roofMat; era = age; }

        void Update()
        {
            check -= Time.unscaledDeltaTime; if (check > 0f || world == null) return; check = 2f;
            bool wantSnow = world.snow > 0.3f, wantRain = world.raining && !wantSnow;
            if (wantSnow && snow == null) BuildSnow();
            if (wantRain && rain == null) BuildRain();
            if (snow != null) snow.SetActive(wantSnow);
            if (rain != null) rain.SetActive(wantRain);
            // round eighteen: the season on the scene (fallen leaves in autumn, blossom in spring)
            int doy = world.DayOfYear;
            bool autumn = doy >= 255 && doy <= 330 && !wantSnow, spring = doy >= 80 && doy <= 140;
            if ((autumn || ForceAutumn) && leaves == null) BuildLeaves();
            if ((spring || ForceSpring) && blossom == null) BuildBlossom();
            if (leaves != null) leaves.SetActive(autumn || ForceAutumn);
            if (blossom != null) blossom.SetActive(spring || ForceSpring);
            // round nineteen: a hot summer afternoon (a parasol, people resting in its shade, the ice-cream cart, sun hats)
            float hr = world.HourOfDay;
            bool hot = doy >= 160 && doy <= 250 && hr > 11f && hr < 18.5f && !world.raining && world.TemperatureAt(new Vec2(transform.position.x, transform.position.z)) >= 26f;
            if ((hot || ForceSummer) && summer == null) BuildSummer();
            if (summer != null) summer.SetActive(hot || ForceSummer);
            // round seventeen: after dark the scene gets its lamps (a torch, a lantern, gas or electric by the age)
            bool dark = world.HourOfDay < 5.8f || world.HourOfDay > 19.6f || ForceNight;
            if (dark && night == null) BuildNight();
            if (night != null) night.SetActive(dark);
            // round twenty: windows light up from inside after dark
            if (night != null && dark != windowsLit) LightWindows(dark);
        }
        /// <summary>For the visual test: the night lamps on whatever the hour.</summary>
        public static bool ForceNight;

        Bounds SceneBounds()
        {
            var b = new Bounds(transform.position, Vector3.one);
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.bounds.size.magnitude < 60f) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Autumn: drifts of fallen leaves in orange, red and brown round the scene.</summary>
        void BuildLeaves()
        {
            leaves = new GameObject("Leaves"); leaves.transform.SetParent(transform, false);
            var b = SceneBounds(); float hx = Mathf.Clamp(b.extents.x + 2f, 3f, 16f), hz = Mathf.Clamp(b.extents.z + 2f, 3f, 16f);
            Color[] cols = { new Color(1.1f, 0.55f, 0.12f), new Color(1f, 0.3f, 0.1f), new Color(0.8f, 0.5f, 0.2f), new Color(1.15f, 0.85f, 0.2f) };
            var mats = new Material[cols.Length]; for (int i = 0; i < cols.Length; i++) mats[i] = StructureVisuals.Mat("clay_plaster", 2f, cols[i]);
            var rnd = new System.Random(GetInstanceID());
            for (int k = 0; k < 240; k++)
            {
                var at = b.center + new Vector3(((float)rnd.NextDouble() * 2f - 1f) * hx, 0, ((float)rnd.NextDouble() * 2f - 1f) * hz);
                at.y = world.HeightAt(new Vec2(at.x, at.z)) + 0.02f;
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(l.GetComponent<Collider>());
                l.transform.SetParent(leaves.transform, true); l.transform.position = at; l.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                l.transform.localScale = new Vector3(0.32f, 0.012f, 0.24f);
                var r = l.GetComponent<Renderer>(); r.sharedMaterial = mats[k % mats.Length]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // and a few raked heaps
            for (int h = 0; h < 4; h++)
            {
                var at = b.center + new Vector3((h % 2 == 0 ? -1 : 1) * hx * 0.8f, 0, (h < 2 ? -1 : 1) * hz * 0.8f);
                at.y = world.HeightAt(new Vec2(at.x, at.z));
                var heap = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(heap.GetComponent<Collider>());
                heap.transform.SetParent(leaves.transform, true); heap.transform.position = at; heap.transform.localScale = new Vector3(1.4f, 0.5f, 1.1f);
                heap.GetComponent<Renderer>().sharedMaterial = mats[h % mats.Length];
            }
            Leafed++;
        }

        /// <summary>Spring: pink and white blossom over the scene's leafy crowns and bushes, and petals on the ground.</summary>
        void BuildBlossom()
        {
            blossom = new GameObject("Blossom"); blossom.transform.SetParent(transform, false);
            var pink = StructureVisuals.Mat("clay_plaster", 2f, new Color(1.35f, 0.78f, 1.3f)); var white = StructureVisuals.Mat("clay_plaster", 2f, new Color(1.35f, 1.3f, 1.3f));
            var rnd = new System.Random(GetInstanceID() + 7); int n = 0;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (n > 300 || r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Leaf") || r.transform.IsChildOf(blossom.transform)) continue;
                var bb = r.bounds;
                for (int k = 0; k < 6; k++)
                {
                    var at = bb.center + new Vector3(((float)rnd.NextDouble() - 0.5f) * bb.size.x, bb.extents.y * 0.6f, ((float)rnd.NextDouble() - 0.5f) * bb.size.z);
                    var f = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(f.GetComponent<Collider>());
                    f.transform.SetParent(blossom.transform, true); f.transform.position = at; f.transform.localScale = Vector3.one * 0.28f;
                    var fr = f.GetComponent<Renderer>(); fr.sharedMaterial = k % 2 == 0 ? pink : white; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; n++;
                }
            }
            // two small trees in flower at the back corners of the scene
            var sb = SceneBounds(); float hx = Mathf.Clamp(sb.extents.x, 2f, 14f), hz = Mathf.Clamp(sb.extents.z, 2f, 14f);
            var bark = StructureVisuals.Mat("rough_wood", 1f, new Color(0.45f, 0.35f, 0.28f));
            for (int c = 0; c < 2; c++)
            {
                var at = sb.center + new Vector3((c == 0 ? -1 : 1) * (hx + 2f), 0, hz + 1.5f); at.y = world.HeightAt(new Vec2(at.x, at.z));      // round twenty-six: further back (they filled the camera)
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(blossom.transform, true); trunk.transform.position = at + Vector3.up * 1.2f; trunk.transform.localScale = new Vector3(0.22f, 1.2f, 0.22f);
                trunk.GetComponent<Renderer>().sharedMaterial = bark;
                // round twenty-six: the crown as many small clumps of flowers on a few branches, not five big balls
                for (int b = 0; b < 4; b++)
                {
                    var br = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(br.GetComponent<Collider>());
                    br.transform.SetParent(blossom.transform, true); float ba = b * 1.57f + c;
                    br.transform.position = at + new Vector3(Mathf.Cos(ba) * 0.45f, 2.6f, Mathf.Sin(ba) * 0.45f); br.transform.localScale = new Vector3(0.08f, 0.55f, 0.08f);
                    br.transform.rotation = Quaternion.AngleAxis(40f, new Vector3(-Mathf.Sin(ba), 0f, Mathf.Cos(ba)));
                    br.GetComponent<Renderer>().sharedMaterial = bark;
                }
                for (int k = 0; k < 28; k++)
                {
                    var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(crown.GetComponent<Collider>());
                    crown.transform.SetParent(blossom.transform, true);
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, rad = 0.3f + (float)rnd.NextDouble() * 1.1f;
                    crown.transform.position = at + new Vector3(Mathf.Cos(a) * rad, 2.7f + (float)rnd.NextDouble() * 1.2f - rad * 0.3f, Mathf.Sin(a) * rad);
                    float sc = 0.32f + (float)rnd.NextDouble() * 0.3f;
                    crown.transform.localScale = new Vector3(sc, sc * 0.8f, sc);
                    var cr = crown.GetComponent<Renderer>(); cr.sharedMaterial = k % 4 == 3 ? white : pink; cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                for (int k = 0; k < 18; k++)
                {
                    var pt = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(pt.GetComponent<Collider>());
                    pt.transform.SetParent(blossom.transform, true);
                    var q = at + new Vector3(((float)rnd.NextDouble() - 0.5f) * 3f, 0, ((float)rnd.NextDouble() - 0.5f) * 3f); q.y = world.HeightAt(new Vec2(q.x, q.z)) + 0.02f;
                    pt.transform.position = q; pt.transform.localScale = new Vector3(0.12f, 0.01f, 0.1f); pt.GetComponent<Renderer>().sharedMaterial = pink;      // petals on the ground
                }
            }
            Blossomed++;
        }

        /// <summary>A hot summer afternoon: a big striped parasol with two people resting in its shade, the ice-cream cart
        /// from the factory age, and sun hats on the people standing about.</summary>
        void BuildSummer()
        {
            summer = new GameObject("Summer"); summer.transform.SetParent(transform, false);
            var sb = SceneBounds(); float hx = Mathf.Clamp(sb.extents.x, 2f, 7f), hz = Mathf.Clamp(sb.extents.z, 2f, 7f);
            Material M(Color c) => StructureVisuals.Mat("clay_plaster", 2f, c);
            GameObject Prim(PrimitiveType t, Material m, Vector3 pos, Vector3 scale)
            {
                var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(summer.transform, true); g.transform.position = pos; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m; return g;
            }
            // the parasol at one front corner, with a bench under it
            var at = sb.center + new Vector3(-hx - 1.8f, 0, -hz * 0.3f); at.y = world.HeightAt(new Vec2(at.x, at.z));
            Prim(PrimitiveType.Cylinder, M(new Color(0.9f, 0.9f, 0.9f)), at + Vector3.up * 1.2f, new Vector3(0.06f, 1.2f, 0.06f));
            Prim(PrimitiveType.Sphere, M(new Color(1.1f, 0.3f, 0.25f)), at + Vector3.up * 2.4f, new Vector3(3f, 0.45f, 3f));
            Prim(PrimitiveType.Sphere, M(new Color(1.15f, 1.12f, 1.05f)), at + Vector3.up * 2.5f, new Vector3(2.2f, 0.42f, 2.2f));
            Prim(PrimitiveType.Cube, StructureVisuals.Mat("rough_wood", 1f, new Color(0.7f, 0.55f, 0.4f)), at + new Vector3(0, 0.45f, 0.5f), new Vector3(1.8f, 0.08f, 0.45f));
            var al = AgeLife.Instance;
            if (al != null)
            {
                al.MakePerson(summer.transform, "Sitting_Idle_Loop", summer.transform.InverseTransformPoint(at + new Vector3(-0.4f, 0.05f, 0.5f)), 180f);
                al.MakePerson(summer.transform, "Sitting_Idle_Loop", summer.transform.InverseTransformPoint(at + new Vector3(0.4f, 0.05f, 0.5f)), 180f, true);
            }
            // the ice-cream cart at the other corner
            if (era >= 5)
            {
                var ct = sb.center + new Vector3(hx + 1.8f, 0, -hz * 0.3f); ct.y = world.HeightAt(new Vec2(ct.x, ct.z));
                Prim(PrimitiveType.Cube, M(new Color(1.15f, 1.12f, 1.05f)), ct + Vector3.up * 0.8f, new Vector3(1.6f, 0.9f, 0.9f));
                Prim(PrimitiveType.Cube, M(new Color(0.5f, 0.75f, 1.1f)), ct + Vector3.up * 2.1f, new Vector3(1.9f, 0.08f, 1.2f));      // the canopy
                for (int l = 0; l < 2; l++) Prim(PrimitiveType.Cylinder, M(new Color(0.8f, 0.8f, 0.85f)), ct + new Vector3(l == 0 ? -0.8f : 0.8f, 1.65f, 0), new Vector3(0.04f, 0.45f, 0.04f));
                for (int w = 0; w < 2; w++) { var wh = Prim(PrimitiveType.Cylinder, M(new Color(0.2f, 0.2f, 0.2f)), ct + new Vector3(w == 0 ? -0.6f : 0.6f, 0.3f, 0.5f), new Vector3(0.5f, 0.04f, 0.5f)); wh.transform.rotation = Quaternion.Euler(90f, 0, 0); }
                if (al != null)
                {
                    al.MakePerson(summer.transform, "Idle_Talking_Loop", summer.transform.InverseTransformPoint(ct + new Vector3(0, 0, 0.9f)), 180f);      // the vendor
                    for (int k = 0; k < 3; k++)
                    {
                        var kid = al.MakePerson(summer.transform, "Idle_Loop", summer.transform.InverseTransformPoint(ct + new Vector3(-0.6f + k * 0.6f, 0, -1f)), 0f, true);
                        if (kid != null)
                        {
                            var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(cone.GetComponent<Collider>()); cone.transform.SetParent(kid.transform, false);
                            cone.transform.localPosition = new Vector3(0.22f, 1.0f, 0.2f); cone.transform.localScale = new Vector3(0.07f, 0.08f, 0.07f); cone.GetComponent<Renderer>().sharedMaterial = M(new Color(0.85f, 0.6f, 0.3f));
                            var scoop = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(scoop.GetComponent<Collider>()); scoop.transform.SetParent(kid.transform, false);
                            scoop.transform.localPosition = new Vector3(0.22f, 1.12f, 0.2f); scoop.transform.localScale = Vector3.one * 0.11f; scoop.GetComponent<Renderer>().sharedMaterial = M(k == 0 ? new Color(1.15f, 0.7f, 0.8f) : k == 1 ? new Color(1.15f, 1.1f, 0.95f) : new Color(0.55f, 0.35f, 0.2f));
                        }
                    }
                }
            }
            // straw or cotton sun hats on up to five people standing about
            int n = 0; var straw = M(new Color(1.1f, 0.95f, 0.6f));
            foreach (var ec in GetComponentsInChildren<ExtraClip>(true))
            {
                if (n >= 5 || ec.child || ec.transform.IsChildOf(summer.transform) || ec.clip.StartsWith("Sitting")) continue;
                var h = new GameObject("Sun hat"); h.transform.SetParent(ec.transform, false); h.transform.localPosition = new Vector3(0, 1.78f, 0);
                var brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(brim.GetComponent<Collider>()); brim.transform.SetParent(h.transform, false); brim.transform.localScale = new Vector3(0.55f, 0.012f, 0.55f); brim.GetComponent<Renderer>().sharedMaterial = straw;
                var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(top.GetComponent<Collider>()); top.transform.SetParent(h.transform, false); top.transform.localPosition = new Vector3(0, 0.06f, 0); top.transform.localScale = new Vector3(0.26f, 0.06f, 0.26f); top.GetComponent<Renderer>().sharedMaterial = straw;
                n++;
            }
            Summered++;
        }

        static Material poolMat;
        static Material PoolMat(Color c) { if (poolMat == null) { poolMat = new Material(Shader.Find("Evolution/Glow")) { name = "NightPool" }; poolMat.SetColor("_Color", c * 0.7f); poolMat.SetFloat("_Intensity", 0.8f); } return poolMat; }

        void BuildNight()
        {
            night = new GameObject("Night"); night.transform.SetParent(transform, false);
            Color warm = era <= 3 ? new Color(1f, 0.6f, 0.25f) : era <= 5 ? new Color(1f, 0.78f, 0.45f) : new Color(1f, 0.92f, 0.78f);
            var b = new Bounds(transform.position, Vector3.one);
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.bounds.size.magnitude < 60f) b.Encapsulate(r.bounds);
            float hx = Mathf.Clamp(b.extents.x, 2f, 14f), hz = Mathf.Clamp(b.extents.z, 2f, 14f);
            var corners = new[] { new Vector3(-hx - 0.8f, 0, -hz - 0.8f), new Vector3(hx + 0.8f, 0, -hz - 0.8f) };
            var pole = StructureVisuals.Mat(era <= 3 ? "rough_wood" : "rusty_metal_02", 1f, era <= 3 ? new Color(0.6f, 0.5f, 0.4f) : new Color(0.2f, 0.22f, 0.2f), 0.3f);
            var glowM = new Material(Shader.Find("Evolution/Glow")) { name = "NightLamp" }; glowM.SetColor("_Color", warm); glowM.SetFloat("_Intensity", 3f);
            foreach (var c in corners)
            {
                var at = b.center + c; at.y = world.HeightAt(new Vec2(at.x, at.z));
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(night.transform, true); p.transform.position = at + Vector3.up * 1.6f; p.transform.localScale = new Vector3(0.1f, 1.6f, 0.1f);
                p.GetComponent<Renderer>().sharedMaterial = pole;
                var bulb = GameObject.CreatePrimitive(era <= 3 ? PrimitiveType.Sphere : PrimitiveType.Cube); Destroy(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(night.transform, true); bulb.transform.position = at + Vector3.up * 3.3f; bulb.transform.localScale = era <= 3 ? Vector3.one * 0.35f : new Vector3(0.3f, 0.4f, 0.3f);
                bulb.GetComponent<Renderer>().sharedMaterial = glowM;
                // no real light: a town at night has a hundred and more of these, and that many point lights stalled the
                // frame (the test machines took a quarter of an hour a shot). A faint pool of light on the ground instead.
                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pool.GetComponent<Collider>());
                pool.transform.SetParent(night.transform, true); pool.transform.position = at + Vector3.up * 0.03f; pool.transform.localScale = new Vector3(6f, 0.005f, 6f);
                var pr = pool.GetComponent<Renderer>(); pr.sharedMaterial = PoolMat(warm); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // round twenty: cut-open rooms get warm lights hanging inside and a glow on the floor
            if (IsInterior(name)) BuildInsideLights(b);
            Lit++;
        }

        static readonly string[] interiorWords = { "classroom", "lesson", "ward", "floor", "hall", "tea dance", "exchange", "factory", "clerks", "screens", "concert", "disco", "trial", "weavers", "newborns", "museum", "workshop", "rocket works", "café", "laboratory", "cinema", "library" };
        static bool IsInterior(string n) { n = n.ToLowerInvariant(); foreach (var w in interiorWords) if (n.Contains(w)) return true; return false; }
        public static int InsideLit, WindowsLit;
        void BuildInsideLights(Bounds b)
        {
            var warm = new Material(Shader.Find("Evolution/Glow")) { name = "InsideLamp" }; warm.SetColor("_Color", new Color(1f, 0.85f, 0.6f)); warm.SetFloat("_Intensity", 3.5f);
            float hx = Mathf.Clamp(b.extents.x * 0.6f, 1f, 6f);
            for (int k = -1; k <= 1; k++)
            {
                var at = b.center + new Vector3(k * hx, 0, 0); float floor = world.HeightAt(new Vec2(at.x, at.z));
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(night.transform, true); bulb.transform.position = new Vector3(at.x, floor + 2.9f, at.z); bulb.transform.localScale = Vector3.one * 0.28f;
                bulb.GetComponent<Renderer>().sharedMaterial = warm;
                var cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(cord.GetComponent<Collider>());
                cord.transform.SetParent(night.transform, true); cord.transform.position = new Vector3(at.x, floor + 3.4f, at.z); cord.transform.localScale = new Vector3(0.02f, 0.4f, 0.02f);
                cord.GetComponent<Renderer>().sharedMaterial = warm;
                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pool.GetComponent<Collider>());
                pool.transform.SetParent(night.transform, true); pool.transform.position = new Vector3(at.x, floor + 0.1f, at.z); pool.transform.localScale = new Vector3(2.2f, 0.004f, 2.2f);
                var pr = pool.GetComponent<Renderer>(); pr.sharedMaterial = PoolMat(new Color(1f, 0.85f, 0.6f)); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // one soft real light for the room (only rooms get one, so a town at night has a handful, not hundreds)
            var lg = new GameObject("Room light"); lg.transform.SetParent(night.transform, false);
            lg.transform.position = new Vector3(b.center.x, world.HeightAt(new Vec2(b.center.x, b.center.z)) + 2.6f, b.center.z);
            var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1f, 0.82f, 0.55f); li.range = Mathf.Clamp(b.extents.magnitude * 1.2f, 6f, 14f); li.intensity = 2.2f; li.shadows = LightShadows.None;
            InsideLit++;
        }

        bool windowsLit; List<(Renderer r, Material day)> windows;
        static Material windowGlow;
        /// <summary>Glass (glossy, cool grey-blue) glows a warm yellow after dark, and goes back to glass by day.</summary>
        void LightWindows(bool on)
        {
            windowsLit = on;
            if (windows == null)
            {
                windows = new List<(Renderer, Material)>();
                foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.sharedMaterial; if (m == null || !m.HasProperty("_Color") || !m.HasProperty("_Glossiness")) continue;
                    var c = m.GetColor("_Color");
                    if (m.GetFloat("_Glossiness") >= 0.9f && c.b > c.r + 0.05f && c.b < 0.95f && c.r < 0.6f) windows.Add((r, m));
                }
                if (windows.Count > 0) WindowsLit++;
            }
            if (windowGlow == null) { windowGlow = new Material(Shader.Find("Evolution/Glow")) { name = "WindowGlow" }; windowGlow.SetColor("_Color", new Color(1f, 0.82f, 0.5f)); windowGlow.SetFloat("_Intensity", 1.6f); }
            foreach (var (r, day) in windows) if (r != null) r.sharedMaterial = on ? windowGlow : day;
        }

        void BuildSnow()
        {
            snowMat ??= StructureVisuals.Mat("clay_plaster", 3f, new Color(1.25f, 1.27f, 1.3f), 0.15f);
            snow = new GameObject("Snow"); snow.transform.SetParent(transform, false);
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != roof || r.transform.IsChildOf(snow.transform)) continue;
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(r.transform, false); s.transform.localPosition = new Vector3(0, 0.55f, 0); s.transform.localScale = new Vector3(1.02f, 0.5f, 1.02f);
                s.GetComponent<Renderer>().sharedMaterial = snowMat; s.transform.SetParent(snow.transform, true);
            }
            Snowed++;
        }

        void BuildRain()
        {
            puddleMat ??= StructureVisuals.Mat("clay_plaster", 3f, new Color(0.5f, 0.56f, 0.62f), 0.97f);
            rain = new GameObject("Rain"); rain.transform.SetParent(transform, false);
            for (int k = 0; k < 4; k++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(rain.transform, false); p.transform.localPosition = new Vector3(Mathf.Cos(k * 2.1f) * (2f + k), 0.03f, Mathf.Sin(k * 2.1f) * (2f + k) - 2f);
                p.transform.localScale = new Vector3(1.2f + k * 0.3f, 0.005f, 0.8f + k * 0.2f); p.GetComponent<Renderer>().sharedMaterial = puddleMat;
            }
            Color[] cols = { new Color(0.15f, 0.15f, 0.2f), new Color(0.7f, 0.15f, 0.15f), new Color(0.2f, 0.3f, 0.6f), new Color(0.15f, 0.4f, 0.25f) };
            int n = 0;
            foreach (var ec in GetComponentsInChildren<ExtraClip>(true))
            {
                if (n >= 4 || ec.clip.StartsWith("Sitting") || ec.clip.StartsWith("Kneeling")) continue;
                var u = new GameObject("Umbrella"); u.transform.SetParent(ec.transform, false); u.transform.localPosition = new Vector3(0.15f, 2.15f, 0.05f);
                var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(canopy.GetComponent<Collider>());
                canopy.transform.SetParent(u.transform, false); canopy.transform.localScale = new Vector3(1.1f, 0.3f, 1.1f);
                canopy.GetComponent<Renderer>().sharedMaterial = StructureVisuals.Mat("clay_plaster", 2f, cols[n % cols.Length]);
                var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(stick.GetComponent<Collider>());
                stick.transform.SetParent(u.transform, false); stick.transform.localPosition = new Vector3(0, -0.45f, 0); stick.transform.localScale = new Vector3(0.025f, 0.45f, 0.025f);
                u.transform.SetParent(rain.transform, true);
                // keep it over the walker's head
                u.AddComponent<FollowHead>().target = ec.transform;
                n++;
            }
            Rained++;
        }
    }

    /// <summary>Keeps an umbrella over a walking person's head.</summary>
    public class FollowHead : MonoBehaviour
    {
        public Transform target;
        void LateUpdate() { if (target != null) transform.position = target.position + target.right * 0.15f + Vector3.up * 2.15f; }
    }
}
