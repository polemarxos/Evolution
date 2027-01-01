using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eight in the towns: food of each age (the bakery, the taverna under the vine, the grill on the corner,
    /// the restaurant terrace, food trucks, the fish market) and sport (wrestling, the foot race, the hippodrome, children's
    /// football, courts, the games with their podium), and families (grandparents on the bench, the long Sunday table).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round8Builders()
        {
            yield return Bakery; yield return Taverna; yield return StreetGrill; yield return Restaurant; yield return FoodTrucks; yield return FishMarket;
            yield return Wrestling; yield return FootRace; yield return Hippodrome; yield return KidsFootball; yield return Courts; yield return GamesPodium;
            yield return GrandBench; yield return SundayTable;
        }

        bool GamesNow => sim.Games(tribe);

        /// <summary>The spot search gives up in a crowded town and hands back a spot anyway: a new scene that lands on top
        /// of another is dropped instead.</summary>
        bool Crowded(Vig v, float r)
        {
            if (v == null) return true;
            float rr = r * 0.6f;
            foreach (var o in vigs) if (o != v && (new Vector2(o.at.x - v.at.x, o.at.z - v.at.z)).sqrMagnitude < rr * rr) { vigs.Remove(v); Destroy(v.go); return true; }
            return false;
        }

        /// <summary>Clears the wild trees and bushes off the whole ground a big scene stands on (a track, a pitch), and
        /// says whether all of it is dry land.</summary>
        bool Footprint(Vig v, float hx, float hz, bool needLand = true)
        {
            var wv = GetComponent<WorldView>();
            // never on any town's blocks (the town of the scene or a neighbour's)
            foreach (var kv in CityView.Layout)
            {
                float rr = kv.Value.maxR + 6f + Mathf.Max(hx, hz);
                if (Vec2.SqrDist(kv.Value.centre, new Vec2(v.at.x, v.at.z)) < rr * rr) { vigs.Remove(v); Destroy(v.go); return false; }
            }
            if (Railway.NearAny(new Vec2(v.at.x, v.at.z), Mathf.Sqrt(hx * hx + hz * hz) + 4f)) { vigs.Remove(v); Destroy(v.go); return false; }
            for (float x = -hx; x <= hx + 0.1f; x += 8f)
                for (float z = -hz; z <= hz + 0.1f; z += 8f)
                {
                    var q = new Vec2(v.at.x + x, v.at.z + z);
                    if (needLand && (!world.IsWalkable(q) || world.HeightAt(q) < Sea + 0.3f)) { vigs.Remove(v); Destroy(v.go); return false; }
                    wv?.ClearDecor(q, 6f);
                }
            return true;
        }
        static readonly Color[] dress = { new Color(0.85f, 0.25f, 0.2f), new Color(0.2f, 0.4f, 0.75f), new Color(0.95f, 0.8f, 0.3f), new Color(0.3f, 0.6f, 0.35f), new Color(0.92f, 0.92f, 0.9f) };

        void Table(Transform tr, Vector3 at, float w, float d, Material top, Material legs, Material cloth = null)
        {
            P(tr, PrimitiveType.Cube, top, at + new Vector3(0, 0.74f, 0), new Vector3(w, 0.05f, d));
            if (cloth != null) P(tr, PrimitiveType.Cube, cloth, at + new Vector3(0, 0.64f, 0), new Vector3(w + 0.06f, 0.22f, d + 0.06f), default, false);
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, legs, at + new Vector3((i % 2 == 0 ? -1 : 1) * (w * 0.5f - 0.06f), 0.36f, (i < 2 ? -1 : 1) * (d * 0.5f - 0.06f)), new Vector3(0.05f, 0.72f, 0.05f), default, false);
        }

        // ------------------------------------------------------------ food

        void Bakery()
        {
            var v = Place("T1 bakery at dawn", 3, 6, () => H > 5.5f && H < 11f && (tribe.bakery || era >= 4), 8f, 60f, 5f); if (v == null || Crowded(v, 8f)) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 1.8f, -1.6f), new Vector3(5f, 3.6f, 3.2f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.7f, 0.35f, 0.22f), 0.1f), new Vector3(0, 3.75f, -1.6f), new Vector3(5.4f, 0.3f, 3.6f));
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.55f, 0.2f) * 1.6f), new Vector3(1.2f, 1.1f, 0.01f), new Vector3(0.9f, 0.7f, 0.04f), default, false);      // the oven mouth inside
            Lamp(tr, new Vector3(1.2f, 1.2f, 0.6f), new Color(1f, 0.6f, 0.3f), 6f, 1.3f);
            Smoke(tr, new Vector3(1.6f, 4.3f, -2.4f), 5f, 1f, new Color(0.6f, 0.58f, 0.55f, 0.5f));
            // the counter of loaves out front
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-1f, 0.5f, 0.6f), new Vector3(2.4f, 1f, 0.8f));
            var bread = M("clay_plaster", new Color(0.85f, 0.58f, 0.3f));
            for (int i = 0; i < 10; i++) P(tr, PrimitiveType.Sphere, bread, new Vector3(-2f + (i % 5) * 0.45f, 1.08f, 0.45f + (i / 5) * 0.32f), new Vector3(0.36f, 0.16f, 0.24f), new Vector3(0, i * 23f, 0), false);
            var baker = Person(tr, "Idle_Talking_Loop", new Vector3(-1f, 0, -0.1f), 0f);
            if (baker != null) P(baker.transform, PrimitiveType.Cylinder, Cloth(new Color(0.95f, 0.95f, 0.92f)), new Vector3(0, 1.85f, 0), new Vector3(0.24f, 0.1f, 0.24f), default, false);      // the white cap
            for (int i = 0; i < 3; i++) Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1.2f + i * 0.2f, 0, 1.5f + i * 0.85f), 180f, i == 2);
            v.look = v.at + new Vector3(0, 1.4f, 0.5f); v.view = 12f;
        }

        void Taverna()
        {
            var v = Place("T2 taverna under the vine", 3, 7, () => H > 17f && H < 23.8f && (tribe.tavern || era >= 4), 6f, 50f, 6f); if (v == null || Crowded(v, 9f)) return;
            if (!Footprint(v, 6f, 4f)) return;
            var tr = v.go.transform;
            var post = Wood; var leaf = StructureVisuals.Mat("clay_plaster", 1.6f, new Color(0.5f, 0.78f, 0.35f), 0.1f, "Building", 0.5f);
            for (int i = 0; i < 6; i++) P(tr, PrimitiveType.Cylinder, post, new Vector3(-4f + (i % 3) * 4f, 1.25f, i < 3 ? -2.5f : 2.5f), new Vector3(0.14f, 1.25f, 0.14f));
            for (int k = 0; k < 7; k++) P(tr, PrimitiveType.Cube, post, new Vector3(-4.2f + k * 1.4f, 2.55f, 0), new Vector3(0.08f, 0.08f, 5.6f));      // the trellis slats
            for (int k = 0; k < 22; k++) P(tr, PrimitiveType.Sphere, leaf, new Vector3(-4f + (k % 11) * 0.8f, 2.68f, k < 11 ? -1.6f + (k % 3) * 0.4f : 1.2f - (k % 3) * 0.4f), new Vector3(1.1f, 0.35f, 0.9f), new Vector3(0, k * 37f, 0), false);      // the vine leaves in clumps
            for (int i = 0; i < 9; i++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.35f, 0.15f, 0.35f), 0.6f), new Vector3(-3.6f + i * 0.9f, 2.32f, (i % 2 == 0 ? -1f : 1.2f)), new Vector3(0.18f, 0.3f, 0.18f), default, false);      // grapes hanging
            var top = Paint(new Color(0.92f, 0.92f, 0.9f), 0.2f); var chk = Cloth(new Color(0.3f, 0.45f, 0.75f));
            int seat = 0;
            for (int t = 0; t < 3; t++)
            {
                var c = new Vector3(-3f + t * 3f, 0, 0.2f);
                Table(tr, c, 1.2f, 0.8f, top, Wood, chk);
                P(tr, PrimitiveType.Cylinder, Clay, c + new Vector3(0.2f, 0.88f, 0), new Vector3(0.14f, 0.12f, 0.14f), default, false);      // the wine jug
                for (int s = 0; s < 3; s++)
                {
                    var at = c + new Vector3(s == 2 ? 0.95f : -0.25f + s * 0.5f, 0, s == 2 ? 0 : -0.8f);
                    Person(tr, (seat++ % 2 == 0) ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", at, s == 2 ? -90f : 0f);
                }
            }
            // the musician by the barrel, and lamps strung along the trellis
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(4.2f, 0.5f, -1.6f), new Vector3(0.7f, 0.5f, 0.7f));
            Person(tr, "Sitting_Talking_Loop", new Vector3(3.6f, 0, 1.6f), -120f);
            for (int i = 0; i < 4; i++) { P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.8f, 0.45f) * 2f), new Vector3(-3.5f + i * 2.4f, 2.35f, 0), new Vector3(0.18f, 0.18f, 0.18f), default, false); if (i % 2 == 0) Lamp(tr, new Vector3(-3.5f + i * 2.4f, 2.2f, 0), new Color(1f, 0.75f, 0.4f), 6f, 1.1f); }
            v.look = v.at + Vector3.up * 1.1f; v.view = 14f;
        }

        void StreetGrill()
        {
            var v = Place("T3 grill on the corner", 4, 9, () => H > 11f && H < 23f && (tribe.streetFood || era >= 5), 4f, 40f, 4f); if (v == null || Crowded(v, 5f)) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Metal(new Color(0.55f, 0.55f, 0.58f)), new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1f, 0.8f));
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.35f, 0.08f) * 1.8f), new Vector3(0, 1.02f, 0), new Vector3(1.6f, 0.03f, 0.6f), default, false);      // the coals
            for (int i = 0; i < 6; i++) P(tr, PrimitiveType.Cube, M("clay_plaster", new Color(0.55f, 0.3f, 0.18f)), new Vector3(-0.6f + i * 0.24f, 1.08f, 0), new Vector3(0.08f, 0.06f, 0.55f), default, false);      // skewers
            Smoke(tr, new Vector3(0, 1.2f, 0), 14f, 0.9f, new Color(0.75f, 0.73f, 0.7f, 0.45f), 4f, 0.8f);
            Lamp(tr, new Vector3(0, 1.4f, 0.4f), new Color(1f, 0.5f, 0.2f), 4f, 1f);
            // the awning, the seller, and the queue
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.85f, 0.2f, 0.15f)), new Vector3(0, 2.3f, -0.1f), new Vector3(2.4f, 0.05f, 1.6f), new Vector3(10f, 0, 0));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.4f, 0.4f, 0.42f)), new Vector3(s * 1.1f, 1.15f, -0.7f), new Vector3(0.05f, 1.15f, 0.05f), default, false);
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0, -0.75f), 0f);
            for (int i = 0; i < 4; i++) Person(tr, i % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(0.3f + (i % 2) * 0.3f, 0, 1.2f + i * 0.8f), 180f, i == 3);
            v.look = v.at + Vector3.up * 1.1f; v.view = 9f;
        }

        void Restaurant()
        {
            var v = Place("T4 restaurant terrace", 5, 10, () => ((H > 12f && H < 15f) || (H > 19f && H < 23.5f)) && (tribe.restaurant || era >= 6), 6f, 50f, 6f); if (v == null || Crowded(v, 8f)) return;
            var tr = v.go.transform;
            var top = Paint(new Color(0.95f, 0.95f, 0.93f), 0.2f); var cloth = Cloth(new Color(0.97f, 0.97f, 0.95f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(1.2f, 1.15f, 1.1f), 0.1f, "Building", 0.9f), new Vector3(0, 0.03f, 0), new Vector3(9f, 0.06f, 6f), default, false);
            int seat = 0;
            for (int t = 0; t < 4; t++)
            {
                var c = new Vector3(t < 2 ? -2f : 2f, 0, t % 2 == 0 ? -1.2f : 1.4f);
                Table(tr, c, 0.9f, 0.9f, top, Metal(new Color(0.25f, 0.25f, 0.27f)), cloth);
                P(tr, PrimitiveType.Cylinder, Glow(new Color(1f, 0.85f, 0.55f) * 2f), c + new Vector3(0, 0.84f, 0), new Vector3(0.05f, 0.06f, 0.05f), default, false);      // a candle
                for (int s = 0; s < 2; s++) Person(tr, (seat++ % 2 == 0) ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(0, 0, s == 0 ? -0.7f : 0.7f), s == 0 ? 0f : 180f);
            }
            // a waiter in black going between the tables
            var w = Person(v.go.transform, "Walk_Formal_Loop", Vector3.zero, 0f);
            if (w != null) { w.transform.SetParent(v.go.transform, true); var a = v.at + new Vector3(-4f, 0, 0.1f); var b = v.at + new Vector3(4f, 0, 0.1f); Walk(w, new List<Vector3> { a, b, a }, 1.1f, 0f, 0f); }
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.15f, 0.3f, 0.2f)), new Vector3(0, 2.7f, -3f), new Vector3(9f, 0.06f, 2f), new Vector3(-12f, 0, 0));      // the awning
            v.look = v.at + Vector3.up * 1f; v.view = 13f;
        }

        void FoodTrucks()
        {
            var v = Place("T5 food trucks", 7, 10, () => Day || Dusk, 10f, 60f, 7f); if (v == null || Crowded(v, 10f)) return;
            if (!Footprint(v, 7f, 7f)) return;
            var tr = v.go.transform;
            Color[] body = { new Color(0.95f, 0.75f, 0.2f), new Color(0.3f, 0.6f, 0.85f) };
            for (int k = 0; k < 2; k++)
            {
                var x = -3f + k * 6f;
                P(tr, PrimitiveType.Cube, Paint(body[k], 0.6f), new Vector3(x, 1.5f, 0), new Vector3(2.2f, 2.3f, 5f));
                P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.15f), 0.3f), new Vector3(x + 1.11f, 1.7f, 0), new Vector3(0.02f, 0.9f, 2.6f), default, false);      // the serving hatch
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.95f, 0.92f)), new Vector3(x + 1.5f, 2.35f, 0), new Vector3(0.9f, 0.04f, 2.8f), new Vector3(0, 0, -15f));
                for (int w = 0; w < 4; w++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.2f), new Vector3(x + (w % 2 == 0 ? -1.1f : 1.1f), 0.38f, w < 2 ? -1.6f : 1.6f), new Vector3(0.75f, 0.12f, 0.75f), new Vector3(0, 0, 90f));
                for (int q = 0; q < 3; q++) Person(tr, q % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(x + 2.1f + q * 0.7f, 0, -0.5f + q * 0.4f), -90f, q == 2);
            }
            for (int t = 0; t < 2; t++)
            {
                var c = new Vector3(-1f + t * 4f, 0, 5f);
                Table(tr, c, 1.8f, 0.8f, Planks, Wood);
                for (int s = 0; s < 2; s++) Person(tr, "Sitting_Talking_Loop", c + new Vector3(-0.4f + s * 0.8f, 0, -0.75f), 0f);
            }
            v.look = v.at + new Vector3(1f, 1.2f, 2f); v.view = 16f;
        }

        void FishMarket()
        {
            if (!In(2, 7) || !Waterside(out var bank, out var water)) return;
            var land = bank + (bank - water).Normalized * 6f;
            var v = V("T6 fish market by the water", 2, 7, () => H > 5f && H < 12f, G(land)); if (v == null) return;
            Footprint(v, 7f, 5f, false);
            var tr = v.go.transform; tr.rotation = Quaternion.Euler(0, Yaw(v.at, G(water)), 0);
            var fish = Paint(new Color(0.72f, 0.75f, 0.78f), 0.85f); var red = Paint(new Color(0.8f, 0.35f, 0.25f), 0.7f);
            for (int t = 0; t < 3; t++)
            {
                var c = new Vector3(-3f + t * 3f, 0, 0);
                Table(tr, c, 2f, 0.9f, Planks, Wood);
                for (int f = 0; f < 10; f++) P(tr, PrimitiveType.Sphere, f % 4 == 0 ? red : fish, c + new Vector3(-0.8f + (f % 5) * 0.4f, 0.8f, -0.25f + (f / 5) * 0.4f), new Vector3(0.1f, 0.06f, 0.36f), new Vector3(0, f * 17f, 0), false);
                Person(tr, t == 1 ? "Idle_Talking_Loop" : "Idle_Loop", c + new Vector3(0, 0, -0.9f), 0f);
                Person(tr, "Idle_Loop", c + new Vector3(0.3f, 0, 1.1f), 180f, t == 2);
            }
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cube, Planks, new Vector3(-4.5f + b * 0.6f, 0.25f, -2f), new Vector3(0.5f, 0.5f, 0.4f));      // the baskets
            v.look = v.at + Vector3.up * 1f; v.view = 11f;
        }

        // ------------------------------------------------------------ sport

        void Wrestling()
        {
            var v = Place("T10 wrestling in the sand", 1, 4, () => (Day || Dusk) && Dry, 6f, 40f, 5f); if (v == null || Crowded(v, 5f)) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("dirt", 2f, new Color(1f, 0.95f, 0.8f), 0.05f, "Ground", 0.6f), new Vector3(0, 0.02f, 0), new Vector3(5f, 0.02f, 5f), default, false);
            Person(tr, "Push_Loop", new Vector3(0, 0, -0.42f), 0f);
            Person(tr, "Push_Loop", new Vector3(0, 0, 0.42f), 180f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + 0.3f;
                Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : i % 3 == 1 ? "Idle_Loop" : "Idle_FoldArms_Loop", new Vector3(Mathf.Cos(a) * 3.2f, 0, Mathf.Sin(a) * 3.2f), -a * Mathf.Rad2Deg - 90f, i % 4 == 0);
            }
            v.look = v.at + Vector3.up * 0.9f; v.view = 9f;
        }

        void FootRace()
        {
            var v = Place("T11 foot race on the track", 2, 4, () => Day && Dry && (GamesNow || Wd == 6 || TestAll), 30f, 120f, 10f); if (v == null || Crowded(v, 12f)) return;
            if (!Footprint(v, 6f, 32f)) return;
            var tr = v.go.transform;
            var track = StructureVisuals.Mat("dirt", 2f, new Color(1f, 0.9f, 0.72f), 0.05f, "Ground", 0.5f);
            P(tr, PrimitiveType.Cube, track, new Vector3(0, 0.03f, 0), new Vector3(4f, 0.05f, 60f), default, false);
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.2f, s * 29f), new Vector3(4.2f, 0.4f, 0.3f));      // start and finish stones
            var path = new List<Vector3> { v.at + new Vector3(0, 0, -28f), v.at + new Vector3(0, 0, 28f) };
            for (int i = 0; i < 5; i++)
            {
                var r = Person(v.go.transform, "Sprint_Loop", Vector3.zero, 0f);
                if (r == null) continue;
                r.transform.SetParent(v.go.transform, true);
                var lanePath = new List<Vector3> { path[0] + new Vector3(-1.6f + i * 0.8f, 0, 0), path[1] + new Vector3(-1.6f + i * 0.8f, 0, 0) };
                Walk(r, lanePath, 6.2f + i * 0.15f, 0f, 0f);
            }
            // the crowd on the bank
            for (int i = 0; i < 14; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4.5f - (i % 2) * 0.9f, 0, -15f + i * 2.2f), 90f, i % 5 == 0);
            v.look = v.at + Vector3.up * 1f; v.view = 26f;
        }

        void Hippodrome()
        {
            var v = Place("T12 races at the hippodrome", 3, 5, () => Day && Dry && (GamesNow || Wd == 0 || TestAll), 40f, 160f, 16f); if (v == null || cv == null || Crowded(v, 24f)) return;
            if (!Footprint(v, 22f, 15f)) return;
            var tr = v.go.transform;
            var track = StructureVisuals.Mat("dirt", 2f, new Color(0.95f, 0.85f, 0.65f), 0.05f, "Ground", 0.5f);
            for (int k = 0; k < 24; k++) { float a = k / 24f * Mathf.PI * 2f; P(tr, PrimitiveType.Cube, track, new Vector3(Mathf.Cos(a) * 18f, 0.03f, Mathf.Sin(a) * 11f), new Vector3(5.5f, 0.05f, 5.5f), new Vector3(0, -a * Mathf.Rad2Deg, 0), false); }
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.5f, 0), new Vector3(20f, 1f, 1.2f));      // the spina down the middle
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Pale, new Vector3(s * 10f, 2f, 0), new Vector3(0.6f, 2f, 0.6f));
            var loop = new List<Vector3>();
            for (int k = 0; k <= 24; k++) { float a = k / 24f * Mathf.PI * 2f; loop.Add(v.at + new Vector3(Mathf.Cos(a) * 18f, 0, Mathf.Sin(a) * 11f)); }
            for (int r = 0; r < 3; r++)
            {
                var team = new GameObject("Racer"); team.transform.SetParent(v.go.transform, false);
                var st = cv.MakeSteed(team.transform, 50 + r); if (st != null) st.Keep("Gallop", 1f);
                if (era <= 3)
                {
                    var car = new GameObject("Chariot").transform; car.SetParent(team.transform, false); car.localPosition = new Vector3(0, 0, -2.2f);
                    P(car, PrimitiveType.Cube, Paint(dress[r], 0.5f), new Vector3(0, 0.75f, 0), new Vector3(1f, 0.6f, 0.7f));
                    for (int w = -1; w <= 1; w += 2) P(car, PrimitiveType.Cylinder, Wood, new Vector3(w * 0.6f, 0.45f, 0), new Vector3(0.9f, 0.04f, 0.9f), new Vector3(0, 0, 90f));
                    Person(car, "Idle_Loop", new Vector3(0, 0.45f, 0), 0f);
                }
                else Person(team.transform, "Sitting_Idle_Loop", new Vector3(0, 1.05f, -0.15f), 0f);      // the jockey
                Walk(team, loop, 11f + r * 0.4f, 0f, r * 0.04f);
            }
            for (int i = 0; i < 16; i++) { float a = 1.2f + i * 0.09f; Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(a) * 24f, 0, Mathf.Sin(a) * 16f), -a * Mathf.Rad2Deg - 90f, i % 5 == 0); }
            v.look = v.at + Vector3.up * 1.5f; v.view = 34f;
        }

        void KidsFootball()
        {
            var v = Place("T13 children's football", 4, 10, () => Day && Dry && !Winter, 10f, 70f, 9f); if (v == null || Crowded(v, 12f)) return;
            if (!Footprint(v, 6f, 12f)) return;
            var tr = v.go.transform;
            var white = Paint(new Color(0.95f, 0.95f, 0.95f), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int p = -1; p <= 1; p += 2) P(tr, PrimitiveType.Cylinder, white, new Vector3(p * 1.5f, 0.6f, s * 11f), new Vector3(0.08f, 0.6f, 0.08f), default, false);
                P(tr, PrimitiveType.Cylinder, white, new Vector3(0, 1.2f, s * 11f), new Vector3(0.08f, 1.5f, 0.08f), new Vector3(0, 0, 90f), false);
            }
            var ball = P(tr, PrimitiveType.Sphere, white, new Vector3(0, 0.11f, 0), new Vector3(0.22f, 0.22f, 0.22f)).transform;
            var kids = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                var k = Person(tr, "Jog_Fwd_Loop", Vector3.zero, 0f, true);
                if (k != null) kids.Add(k.transform);
            }
            float t = (float)rnd.NextDouble() * 10f;
            v.tick = dt =>
            {
                t += dt;
                var b = new Vector3(Mathf.Sin(t * 0.37f) * 3.5f, 0.11f, Mathf.Sin(t * 0.23f) * 8f);
                ball.localPosition = b;
                for (int i = 0; i < kids.Count; i++)
                {
                    float a = i * 0.785f + t * 0.6f;
                    var want = b + new Vector3(Mathf.Cos(a) * (1.2f + i * 0.35f), -0.11f, Mathf.Sin(a) * (1.2f + i * 0.35f));
                    var cur = kids[i].localPosition; var step = want - cur; step.y = 0f;
                    if (step.sqrMagnitude > 0.01f) { kids[i].localRotation = Quaternion.Slerp(kids[i].localRotation, Quaternion.LookRotation(step), dt * 6f); kids[i].localPosition = cur + Vector3.ClampMagnitude(step, dt * 3.2f); }
                }
            };
            v.look = v.at + Vector3.up * 0.8f; v.view = 18f;
        }

        void Courts()
        {
            var v = Place("T14 basketball and tennis courts", 7, 10, () => Day || (Dusk && era >= 8), 10f, 70f, 10f); if (v == null || Crowded(v, 14f)) return;
            if (!Footprint(v, 11f, 9f)) return;
            var tr = v.go.transform;
            var court = Paint(new Color(0.75f, 0.35f, 0.25f), 0.2f); var green = Paint(new Color(0.25f, 0.5f, 0.35f), 0.2f); var white = Paint(Color.white, 0.2f);
            P(tr, PrimitiveType.Cube, court, new Vector3(-6f, 0.03f, 0), new Vector3(9f, 0.05f, 15f), default, false);
            P(tr, PrimitiveType.Cube, green, new Vector3(6f, 0.03f, 0), new Vector3(8f, 0.05f, 16f), default, false);
            P(tr, PrimitiveType.Cube, white, new Vector3(6f, 0.06f, 0), new Vector3(8f, 0.01f, 0.08f), default, false);
            P(tr, PrimitiveType.Cube, Metal(new Color(0.2f, 0.2f, 0.2f)), new Vector3(6f, 0.5f, 0), new Vector3(8.4f, 0.9f, 0.03f), default, false);      // the net
            for (int s = -1; s <= 1; s += 2)
            {
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(-6f, 1.6f, s * 7.2f), new Vector3(0.12f, 1.6f, 0.12f));
                P(tr, PrimitiveType.Cube, white, new Vector3(-6f, 3.2f, s * 7f), new Vector3(1.6f, 1f, 0.05f));
                P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.4f, 0.1f), 0.5f), new Vector3(-6f, 3.05f, s * 6.65f), new Vector3(0.45f, 0.02f, 0.45f), default, false);
            }
            var players = new List<Transform>();
            for (int i = 0; i < 6; i++) { var k = Person(tr, i < 4 ? "Jog_Fwd_Loop" : "Idle_Loop", Vector3.zero, 0f, i % 3 == 2); if (k != null) players.Add(k.transform); }
            float t = (float)rnd.NextDouble() * 10f;
            v.tick = dt =>
            {
                t += dt;
                for (int i = 0; i < players.Count; i++)
                {
                    Vector3 p = i < 4 ? new Vector3(-6f + Mathf.Sin(t * 0.5f + i * 1.7f) * 3f, 0, Mathf.Sin(t * 0.31f + i) * 5.5f) : new Vector3(6f + Mathf.Sin(t * 0.9f + i) * 2.5f, 0, i == 4 ? -6.5f : 6.5f);
                    var d = p - players[i].localPosition; d.y = 0f;
                    if (d.sqrMagnitude > 0.0004f) players[i].localRotation = Quaternion.LookRotation(i < 4 ? d : new Vector3(0, 0, i == 4 ? 1f : -1f));
                    players[i].localPosition = p;
                }
            };
            v.look = v.at + Vector3.up * 1.2f; v.view = 22f;
        }

        void GamesPodium()
        {
            var v = Place("T15 the games: the podium", 2, 10, () => GamesNow && Day, 10f, 80f, 7f); if (v == null || Crowded(v, 9f)) return;
            if (!Footprint(v, 7f, 6f)) return;
            var tr = v.go.transform;
            float[] hgt = { 0.9f, 0.6f, 0.4f }; float[] xs = { 0f, -1.2f, 1.2f };
            for (int i = 0; i < 3; i++)
            {
                P(tr, PrimitiveType.Cube, Pale, new Vector3(xs[i], hgt[i] * 0.5f, 0), new Vector3(1.1f, hgt[i], 1f));
                var a = Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(xs[i], hgt[i], 0), 180f);
                if (a != null && i == 0)
                {
                    if (era <= 4) P(a.transform, PrimitiveType.Cylinder, Paint(new Color(0.35f, 0.55f, 0.25f), 0.4f), new Vector3(0, 1.72f, 0), new Vector3(0.24f, 0.03f, 0.24f), default, false);      // the olive crown
                    else P(a.transform, PrimitiveType.Cylinder, Metal(new Color(1f, 0.8f, 0.3f)), new Vector3(0, 1.25f, 0.13f), new Vector3(0.1f, 0.01f, 0.1f), new Vector3(90f, 0, 0), false);      // the gold medal
                }
            }
            // flags and the flame
            for (int f = 0; f < 5; f++)
            {
                var x = -4f + f * 2f;
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(x, 2.5f, -2.5f), new Vector3(0.06f, 2.5f, 0.06f), default, false);
                P(tr, PrimitiveType.Cube, Cloth(dress[f]), new Vector3(x + 0.5f, 4.5f, -2.5f), new Vector3(1f, 0.65f, 0.02f), default, false);
            }
            P(tr, PrimitiveType.Cylinder, era <= 4 ? Pale : Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(5.5f, 1.2f, -1f), new Vector3(0.8f, 1.2f, 0.8f));
            Fire(tr, new Vector3(5.5f, 2.45f, -1f), 1f);
            for (int i = 0; i < 18; i++) { float a = 0.6f + i * 0.1f; Person(tr, i % 4 == 0 ? "Jump_toIdle" : i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4f + (i % 9) * 1f, 0, 4f + (i / 9) * 1.1f), 180f, i % 5 == 0); }
            v.look = v.at + Vector3.up * 1.5f; v.view = 14f;
        }

        // ------------------------------------------------------------ families

        void GrandBench()
        {
            var v = Place("T20 grandparents on the bench", 2, 10, () => Day && Dry && !Winter, 4f, 40f, 3f); if (v == null || Crowded(v, 4f)) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, era <= 4 ? Pale : Planks, new Vector3(0, 0.42f, 0), new Vector3(1.8f, 0.08f, 0.45f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cube, era <= 4 ? Pale : Metal(new Color(0.2f, 0.25f, 0.22f)), new Vector3(s * 0.75f, 0.2f, 0), new Vector3(0.12f, 0.4f, 0.4f));
            Person(tr, "Sitting_Talking_Loop", new Vector3(-0.4f, 0, 0.05f), 180f);
            Person(tr, "Sitting_Idle_Loop", new Vector3(0.4f, 0, 0.05f), 180f);
            Person(tr, "Sitting_Idle_Loop", new Vector3(-0.3f, -0.42f, -0.6f), 0f, true);       // a little one at their feet
            Person(tr, "Idle_Loop", new Vector3(0.6f, 0, -0.7f), 200f, true);
            v.look = v.at + Vector3.up * 0.8f; v.view = 8f;
        }

        void SundayTable()
        {
            var v = Place("T21 the family at the long table", 4, 10, () => Wd == 6 && H > 12.5f && H < 16.5f && Dry || TestAll, 6f, 50f, 6f); if (v == null || Crowded(v, 7f)) return;
            if (!Footprint(v, 5f, 4f)) return;
            var tr = v.go.transform;
            var cloth = Cloth(new Color(0.95f, 0.93f, 0.88f));
            Table(tr, Vector3.zero, 5f, 1f, Planks, Wood, cloth);
            var plate = Paint(new Color(0.96f, 0.96f, 0.94f), 0.5f);
            for (int s = 0; s < 10; s++)
            {
                bool far = s >= 5; float x = -2f + (s % 5) * 1f;
                P(tr, PrimitiveType.Cylinder, plate, new Vector3(x, 0.79f, far ? 0.25f : -0.25f), new Vector3(0.26f, 0.01f, 0.26f), default, false);
                Person(tr, s % 2 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(x, 0, far ? 0.85f : -0.85f), far ? 180f : 0f, s == 3 || s == 7);
            }
            Person(tr, "Sitting_Talking_Loop", new Vector3(2.95f, 0, 0), -90f);      // the old head of the family at the end
            P(tr, PrimitiveType.Sphere, M("clay_plaster", new Color(0.75f, 0.45f, 0.25f)), new Vector3(0, 0.86f, 0), new Vector3(0.6f, 0.2f, 0.4f), default, false);      // the roast
            for (int c = 0; c < 2; c++) Person(tr, "Jog_Fwd_Loop", new Vector3(-3.5f + c * 0.8f, 0, 2f), 90f, true);
            v.look = v.at + Vector3.up * 0.9f; v.view = 10f;
        }
    }
}
