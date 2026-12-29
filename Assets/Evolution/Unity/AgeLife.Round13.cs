using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round thirteen in the towns: a donkey cart, the stagecoach, the railway station, a tram, buses and
    /// bicycles; the New Year, carnival, the spring candles and the national day; the olive harvest, the wine press,
    /// cheese making, the fish auction and the market hall; children's toys, a playground, a school trip; elders telling
    /// stories, the old folks' bench, a frail grandmother helped along; swimmers, sailing boats, the lido and divers.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round13Builders()
        {
            yield return DonkeyCart; yield return Stagecoach; yield return RailwayStation; yield return Tram; yield return BusesAndBikes;
            yield return NewYear; yield return Carnival; yield return SpringCandles; yield return NationalDay;
            yield return OliveHarvest; yield return WinePress; yield return CheeseMaking; yield return FishAuction; yield return MarketHall;
            yield return Toys; yield return Playground; yield return SchoolTrip;
            yield return ElderStories; yield return OldFolksBench; yield return HelpingGran;
            yield return Swimmers; yield return SailingBoats; yield return Lido; yield return Divers;
        }

        string HolidayNow => sim.Holiday(tribe);

        /// <summary>A beach or rocky shore near the town and the way out to sea from it.</summary>
        bool ShoreSpot(float from, out Vec2 shore, out Vec2 dir)
        {
            shore = default;
            if (!SeaSpot(from, out var sea, out dir)) return false;
            var land = sea;
            for (int k = 0; k < 40 && world.IsWaterAt(land); k++) land -= dir * 4f;
            if (world.IsWaterAt(land)) return false;
            shore = land; return true;
        }

        /// <summary>A shore spot shifted along the coast by <paramref name="side"/> metres and then onwards, clear of every
        /// town's blocks and port (the modern harbour filled the sea scenes with container ships).</summary>
        bool CoastSpot(float side, out Vec2 shore, out Vec2 dir)
        {
            shore = default;
            if (!ShoreSpot(30f, out var s0, out dir)) return false;
            var along = new Vec2(-dir.y, dir.x);
            for (int k = 0; k < 8; k++)
            {
                float off = side + Math.Sign(side == 0 ? 1 : side) * k * 60f;
                var q = s0 + along * off;
                for (int j = 0; j < 30 && world.IsWaterAt(q); j++) q -= dir * 4f;
                for (int j = 0; j < 30 && !world.IsWaterAt(q + dir * 4f); j++) q += dir * 4f;
                if (world.IsWaterAt(q)) continue;
                bool clash = false;
                foreach (var kv in CityView.Layout) { float rr = kv.Value.maxR + 45f; if (Vec2.SqrDist(kv.Value.centre, q) < rr * rr) { clash = true; break; } }
                if (clash) continue;
                shore = q; return true;
            }
            return false;
        }

        CreatureView.Steed Horse(Transform tr, Vector3 local, float yaw, int seed, string clip = "Walk")
        {
            if (cv == null) return null;
            var h = new GameObject("Horse").transform; h.SetParent(tr, false); h.localPosition = local; h.localRotation = Quaternion.Euler(0, yaw, 0);
            var st = cv.MakeSteed(h, seed); if (st != null) st.Keep(clip, 1f);
            return st;
        }

        void Wheels(Transform tr, float x, float z, float r, int n = 2)
        {
            for (int w = 0; w < n; w++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(w % 2 == 0 ? -x : x, r, z + (w / 2) * 1.8f), new Vector3(r * 2f, 0.05f, r * 2f), new Vector3(0, 0, 90f), false);
        }

        // ------------------------------------------------------------ getting about

        void DonkeyCart()
        {
            var v = V("Y1 a donkey cart on the road", 2, 4, () => (tribe.transport >= 1 || TestAll) && Day, G(centre), 300f); if (v == null || cv == null) return;
            var path = Street(61); ClearPath(path);
            var cart = new GameObject("Cart"); cart.transform.SetParent(v.go.transform, false);
            var ct = cart.transform;
            P(ct, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, -1.3f), new Vector3(1.2f, 0.12f, 1.8f));
            Wheels(ct, 0.7f, -1.3f, 0.45f);
            for (int s = 0; s < 3; s++) P(ct, PrimitiveType.Sphere, Cloth(new Color(0.8f, 0.7f, 0.5f)), new Vector3(-0.3f + s * 0.3f, 1.05f, -1.3f + (s % 2) * 0.4f), new Vector3(0.5f, 0.4f, 0.6f), default, false);      // sacks
            var don = new GameObject("Donkey").transform; don.SetParent(ct, false); don.localPosition = new Vector3(0, 0, 0.4f);
            var d = cv.MakeBeast(don, "donkey", 1.15f, new Color(0.55f, 0.52f, 0.5f)); if (d != null) d.Keep("Walk", 1.1f);
            Walk(cart, path, 0.9f, Lane, 0.35f);
            var kid = Person(ct, "Sitting_Idle_Loop", new Vector3(0, 0.9f, -1.6f), 0f, true);
            var w = Walker(v, "Walk_Loop", path, 0.9f, 0.352f);
            LookAtWalker(v, cart, 1.2f); v.view = 10f;
        }

        void Stagecoach()
        {
            var v = V("Y2 the stagecoach", 4, 5, () => (tribe.transport >= 2 || TestAll) && Day, G(centre), 300f); if (v == null || cv == null) return;
            var path = Street(67); ClearPath(path);
            var coach = new GameObject("Coach"); coach.transform.SetParent(v.go.transform, false); var ct = coach.transform;
            var paint = Paint(new Color(0.45f, 0.12f, 0.1f), 0.5f);
            P(ct, PrimitiveType.Cube, paint, new Vector3(0, 1.5f, -2.4f), new Vector3(1.7f, 1.5f, 2.4f));
            P(ct, PrimitiveType.Cube, Paint(new Color(0.15f, 0.12f, 0.1f), 0.4f), new Vector3(0, 2.3f, -2.4f), new Vector3(1.8f, 0.12f, 2.5f));
            P(ct, PrimitiveType.Cube, Paint(new Color(0.4f, 0.5f, 0.6f), 0.9f), new Vector3(0.86f, 1.65f, -2.4f), new Vector3(0.02f, 0.6f, 0.9f), default, false);
            for (int l = 0; l < 3; l++) P(ct, PrimitiveType.Cube, Cloth(new Color(0.5f, 0.42f, 0.32f)), new Vector3(-0.4f + l * 0.4f, 2.55f, -2.6f), new Vector3(0.35f, 0.35f, 0.5f), default, false);      // luggage on the roof
            Wheels(ct, 0.9f, -3.3f, 0.6f, 4);
            Person(ct, "Sitting_Idle_Loop", new Vector3(0, 1.75f, -0.95f), 0f);      // the driver
            for (int h = 0; h < 4; h++) Horse(ct, new Vector3(h % 2 == 0 ? -0.6f : 0.6f, 0, 0.8f + (h / 2) * 2.4f), 0f, 90 + h, "Walk");
            Walk(coach, path, 1.6f, Lane, 0.3f);
            LookAtWalker(v, coach, 1.6f); v.view = 14f;
        }

        void RailwayStation()
        {
            var v = PlaceGood("Y3 the railway station", 5, 7, () => tribe.transport >= 3 || TestAll, 40f, 260f, 14f, 10f, 6f); if (v == null || !Footprint(v, 20f, 8f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 2.5f, 7f), new Vector3(16f, 5f, 5f));      // the station house
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 5.3f, 7f), new Vector3(16.6f, 0.4f, 5.6f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 1f, 0.9f), 0.3f), new Vector3(0, 4.2f, 4.48f), new Vector3(1f, 0.04f, 1f), new Vector3(90f, 0, 0), false);      // the clock
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.45f, 2.5f), new Vector3(24f, 0.9f, 4f));      // the platform
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 3.4f, 2.6f), new Vector3(20f, 0.15f, 3.4f));      // the canopy
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.35f, 0.3f)), new Vector3(-9f + c * 3.6f, 2.1f, 1.2f), new Vector3(0.15f, 1.3f, 0.15f));
            var iron = Metal(new Color(0.45f, 0.42f, 0.4f));
            for (int r = 0; r < 2; r++) P(tr, PrimitiveType.Cube, iron, new Vector3(0, 0.08f, -0.8f + r * 1.4f), new Vector3(40f, 0.12f, 0.1f));      // the rails
            for (int s = 0; s < 26; s++) P(tr, PrimitiveType.Cube, Wood, new Vector3(-19f + s * 1.5f, 0.03f, -0.1f), new Vector3(0.25f, 0.06f, 2.2f), default, false);      // sleepers
            // the steam engine and two carriages
            var train = new GameObject("Train").transform; train.SetParent(tr, false); train.localPosition = new Vector3(-4f, 0, -0.1f);
            var black = Paint(new Color(0.12f, 0.12f, 0.13f), 0.6f); var green = Paint(new Color(0.2f, 0.4f, 0.28f), 0.5f);
            P(train, PrimitiveType.Cylinder, black, new Vector3(4f, 1.5f, 0), new Vector3(1.6f, 2.2f, 1.6f), new Vector3(0, 0, 90f));      // the boiler
            P(train, PrimitiveType.Cube, black, new Vector3(1.2f, 1.9f, 0), new Vector3(2f, 2.6f, 2f));      // the cab
            P(train, PrimitiveType.Cylinder, black, new Vector3(5.6f, 3f, 0), new Vector3(0.5f, 0.7f, 0.5f));      // the chimney
            Smoke(train, new Vector3(5.6f, 3.8f, 0), 9f, 1.8f, new Color(0.9f, 0.9f, 0.9f, 0.6f), 5f, 1.4f);
            for (int c = 0; c < 2; c++)
            {
                P(train, PrimitiveType.Cube, green, new Vector3(-4f - c * 7f, 1.7f, 0), new Vector3(6.5f, 2.6f, 2.2f));
                for (int w = 0; w < 5; w++) P(train, PrimitiveType.Cube, Paint(new Color(0.85f, 0.8f, 0.6f), 0.9f), new Vector3(-6.4f - c * 7f + w * 1.2f, 2f, 1.11f), new Vector3(0.8f, 0.7f, 0.02f), default, false);
            }
            for (int i = 0; i < 10; i++)
            {
                var p = Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : i % 3 == 1 ? "Walk_Carry_Loop" : "Idle_Loop", new Vector3(-8f + i * 1.7f, 0.9f, 2.2f + (i % 2) * 1.1f), 180f + (i % 3 - 1) * 30f, i % 4 == 2);
                if (p != null && i % 3 == 1) P(p.transform, PrimitiveType.Cube, Paint(new Color(0.35f, 0.22f, 0.14f), 0.4f), new Vector3(0.35f, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.65f), default, false);      // a suitcase
            }
            v.look = L(v, new Vector3(0, 2f, 1f)); v.view = 30f;
        }

        void Tram()
        {
            var v = V("Y4 a tram down the main street", 6, 7, () => (tribe.transport >= 4 || TestAll) && Day, G(centre), 300f); if (v == null) return;
            var path = Street(71); ClearPath(path);
            var tram = new GameObject("Tram"); tram.transform.SetParent(v.go.transform, false); var tt = tram.transform;
            var cream = Paint(new Color(1.05f, 0.98f, 0.82f), 0.5f); var red = Paint(new Color(0.7f, 0.14f, 0.1f), 0.5f);
            P(tt, PrimitiveType.Cube, red, new Vector3(0, 0.9f, 0), new Vector3(2.3f, 1.2f, 9f));
            P(tt, PrimitiveType.Cube, cream, new Vector3(0, 2.1f, 0), new Vector3(2.3f, 1.2f, 9f));
            P(tt, PrimitiveType.Cube, Paint(new Color(0.4f, 0.5f, 0.6f), 0.95f), new Vector3(0, 2.15f, 0), new Vector3(2.32f, 0.8f, 8f), default, false);
            P(tt, PrimitiveType.Cube, red, new Vector3(0, 2.85f, 0), new Vector3(2.4f, 0.2f, 9.2f));
            P(tt, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0, 4f, -1f), new Vector3(0.05f, 1.3f, 0.05f), new Vector3(30f, 0, 0), false);      // the trolley pole
            for (int i = 0; i < 4; i++) Person(tt, "Sitting_Idle_Loop", new Vector3(i % 2 == 0 ? -0.6f : 0.6f, 0.9f, -3f + i * 1.8f), 0f);
            Walk(tram, path, 2.2f, Lane, 0.3f);
            LookAtWalker(v, tram, 2f); v.view = 16f;
        }

        void BusesAndBikes()
        {
            var v = V("Y5 a bus and bicycles", 7, 10, () => (tribe.transport >= 5 || TestAll) && Day, G(centre), 300f); if (v == null) return;
            var path = Street(73); ClearPath(path);
            var bus = new GameObject("Bus"); bus.transform.SetParent(v.go.transform, false); var bt = bus.transform;
            P(bt, PrimitiveType.Cube, Paint(Banner[(tribe.id + 2) % Banner.Length], 0.6f), new Vector3(0, 1.7f, 0), new Vector3(2.5f, 3f, 11f));
            P(bt, PrimitiveType.Cube, Paint(new Color(0.35f, 0.45f, 0.55f), 0.95f), new Vector3(0, 2.2f, 0), new Vector3(2.52f, 1f, 10f), default, false);
            for (int w = 0; w < 4; w++) P(bt, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.2f), new Vector3(w % 2 == 0 ? -1.25f : 1.25f, 0.5f, w < 2 ? -3.5f : 3.5f), new Vector3(1f, 0.12f, 1f), new Vector3(0, 0, 90f), false);
            Walk(bus, path, 3f, Lane, 0.2f);
            GameObject firstBike = null;
            for (int b = 0; b < 4; b++)
            {
                var bike = new GameObject("Bike"); bike.transform.SetParent(v.go.transform, false); var k = bike.transform;
                var frame = Metal(Banner[b % Banner.Length]);
                for (int w = 0; w < 2; w++) P(k, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(0, 0.35f, w == 0 ? -0.5f : 0.5f), new Vector3(0.7f, 0.02f, 0.7f), new Vector3(0, 0, 90f), false);
                P(k, PrimitiveType.Cube, frame, new Vector3(0, 0.55f, 0), new Vector3(0.05f, 0.05f, 1f), new Vector3(-10f, 0, 0), false);
                P(k, PrimitiveType.Cube, frame, new Vector3(0, 0.7f, -0.15f), new Vector3(0.05f, 0.5f, 0.05f), default, false);
                Person(k, "Sitting_Idle_Loop", new Vector3(0, 0.25f, -0.15f), 0f, b == 3);
                Walk(bike, b % 2 == 0 ? path : Reverse(path), 4.5f, Lane + 1.6f, 0.1f + b * 0.18f);
                firstBike ??= bike;
            }
            LookAtWalker(v, firstBike, 1.2f); v.view = 12f;
        }

        // ------------------------------------------------------------ holidays

        void NewYear()
        {
            var v = PlaceGood("Y6 the New Year at midnight", 2, 10, () => HolidayNow == "new year" || TestAll, 4f, 40f, 8f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            if (era < 5)
            {
                for (int k = 0; k < 8; k++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(Mathf.Cos(k) * 0.5f, 0.6f, Mathf.Sin(k) * 0.5f), new Vector3(0.18f, 0.8f, 0.18f), new Vector3(Mathf.Cos(k) * 25f, 0, Mathf.Sin(k) * 25f));
                Fire(tr, new Vector3(0, 0.5f, 0), 2f);
                var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(0, 2f, 0); l.type = LightType.Point; l.range = 16f; l.intensity = 2.5f; l.color = new Color(1f, 0.6f, 0.25f);
            }
            else
            {
                // fireworks: shells of glowing sparks that open high over the square, fade and go up again
                // (built from small lit spheres: particle materials don't draw in the player)
                Color[] cols = { new Color(1f, 0.3f, 0.3f), new Color(0.4f, 0.8f, 1f), new Color(1f, 0.9f, 0.4f), new Color(0.6f, 1f, 0.5f) };
                var bursts = new List<(Transform t, Light l, float phase)>();
                for (int f = 0; f < 4; f++)
                {
                    var b = new GameObject("Burst").transform; b.SetParent(tr, false); b.localPosition = new Vector3(-12f + f * 8f, 26f + (f % 2) * 8f, 14f);
                    var m = GlowMat(cols[f], 4f);
                    for (int k = 0; k < 36; k++)
                    {
                        float yv = 1f - 2f * (k + 0.5f) / 36f, rr = Mathf.Sqrt(1f - yv * yv), a = k * 2.399f;
                        var d = new Vector3(Mathf.Cos(a) * rr, yv, Mathf.Sin(a) * rr);
                        P(b, PrimitiveType.Sphere, m, d, Vector3.one * 0.06f, default, false);
                        P(b, PrimitiveType.Sphere, m, d * 0.7f, Vector3.one * 0.04f, default, false);
                    }
                    var l = new GameObject("Flash").AddComponent<Light>(); l.transform.SetParent(b, false); l.type = LightType.Point; l.range = 40f; l.color = cols[f];
                    bursts.Add((b, l, f * 0.61f));
                }
                float ft = 0f;
                v.tick = dt =>
                {
                    ft += dt;
                    foreach (var (b, l, ph) in bursts)
                    {
                        float c = (ft * 0.4f + ph) % 1f;      // 2.5 s a burst
                        b.localScale = Vector3.one * (2f + c * 9f);
                        b.gameObject.SetActive(c < 0.8f);
                        l.intensity = c < 0.8f ? (1f - c / 0.8f) * 3f : 0f;
                    }
                };
            }
            for (int i = 0; i < 18; i++)
            {
                float a = i * 2.399f, r = 3f + (i % 5) * 1.1f;
                Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r - 1f), Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg, i % 3 == 0);
            }
            v.look = L(v, new Vector3(0, era < 5 ? 1.2f : 6f, 0)); v.view = era < 5 ? 14f : 30f;
        }

        void Carnival()
        {
            var v = V("Y7 carnival in the street", 3, 10, () => HolidayNow == "carnival" || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(79); ClearPath(path);
            // the straw king on his cart
            var cart = new GameObject("Float"); cart.transform.SetParent(v.go.transform, false); var ct = cart.transform;
            P(ct, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0), new Vector3(2f, 0.15f, 3f));
            Wheels(ct, 1.1f, -0.9f, 0.45f, 4);
            P(ct, PrimitiveType.Capsule, M("clay_plaster", new Color(0.9f, 0.78f, 0.4f)), new Vector3(0, 1.9f, 0), new Vector3(0.9f, 1f, 0.9f));      // the straw king
            P(ct, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.85f, 0.35f)), new Vector3(0, 3.05f, 0), new Vector3(0.5f, 0.15f, 0.5f), default, false);
            for (int s = 0; s < 6; s++) P(ct, PrimitiveType.Cube, Cloth(Banner[s % Banner.Length]), new Vector3(-0.9f + s * 0.36f, 1.2f, 1.52f), new Vector3(0.3f, 0.6f, 0.02f), default, false);      // streamers
            Walk(cart, path, 0.6f, Lane, 0.4f);
            Color[] masks = { new Color(1.1f, 1.05f, 0.95f), new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.2f, 0.25f), new Color(1.05f, 0.85f, 0.3f) };
            for (int i = 0; i < 12; i++)
            {
                var w = Walker(v, i % 3 == 0 ? "Walk_Formal_Loop" : "Walk_Loop", path, 0.6f, 0.37f + (i % 6) * 0.006f + (i / 6) * 0.004f, i % 4 == 1);
                if (w == null) continue;
                P(w.transform, PrimitiveType.Sphere, Paint(masks[i % masks.Length], 0.5f), new Vector3(0, 1.62f, 0.1f), new Vector3(0.22f, 0.14f, 0.08f), default, false);      // the mask
                if (i % 3 == 0) P(w.transform, PrimitiveType.Cylinder, Cloth(Banner[(i + 1) % Banner.Length]), new Vector3(0, 1.9f, 0), new Vector3(0.36f, 0.15f, 0.36f), default, false);      // a tall hat
            }
            LookAtWalker(v, cart, 1.8f); v.view = 12f;
        }

        void SpringCandles()
        {
            var v = V("Y8 the spring candles", 2, 10, () => HolidayNow == "spring candles" || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(83); ClearPath(path);
            var flame = GlowMat(new Color(1f, 0.75f, 0.35f), 3f); var wax = Paint(new Color(1.1f, 1.08f, 1f), 0.3f);
            GameObject first = null;
            for (int i = 0; i < 14; i++)
            {
                var w = Walker(v, "Walk_Loop", path, 0.5f, 0.3f + i * 0.012f, i % 3 == 1);
                if (w == null) continue;
                first ??= w;
                P(w.transform, PrimitiveType.Cylinder, wax, new Vector3(0.18f, 1.15f, 0.3f), new Vector3(0.04f, 0.14f, 0.04f), default, false);
                P(w.transform, PrimitiveType.Sphere, flame, new Vector3(0.18f, 1.33f, 0.3f), new Vector3(0.05f, 0.08f, 0.05f), default, false);
                if (i % 4 == 0) { var l = new GameObject("Flame").AddComponent<Light>(); l.transform.SetParent(w.transform, false); l.transform.localPosition = new Vector3(0.18f, 1.4f, 0.3f); l.type = LightType.Point; l.range = 4f; l.intensity = 1.2f; l.color = new Color(1f, 0.7f, 0.35f); }
            }
            LookAtWalker(v, first, 1.3f); v.view = 9f;
        }

        void NationalDay()
        {
            var v = V("Y9 the national day parade", 5, 10, () => HolidayNow == "national day" || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(89); ClearPath(path);
            var flagC = Banner[tribe.id % Banner.Length]; var navy = Cloth(new Color(0.12f, 0.15f, 0.3f));
            GameObject first = null;
            for (int i = 0; i < 16; i++)
            {
                bool school = i >= 8;
                var w = Walker(v, school ? "Walk_Loop" : "Walk_Formal_Loop", path, 0.9f, 0.3f + (i % 4) * 0.004f + (i / 4) * 0.006f, school);
                if (w == null) continue;
                first ??= w;
                if (!school) { P(w.transform, PrimitiveType.Cylinder, navy, new Vector3(0, 0.95f, 0), new Vector3(0.52f, 0.6f, 0.52f), default, false); P(w.transform, PrimitiveType.Cylinder, navy, new Vector3(0, 1.88f, 0), new Vector3(0.26f, 0.1f, 0.26f), default, false); }
                if (i % 4 == 0)
                {
                    P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.6f, 0.2f), new Vector3(0.03f, 0.9f, 0.03f), default, false);
                    P(w.transform, PrimitiveType.Cube, Cloth(flagC), new Vector3(0.65f, 2.2f, 0.2f), new Vector3(0.8f, 0.5f, 0.02f), default, false);
                }
            }
            // flags on the houses along the way
            var tr = v.go.transform;
            for (int k = 2; k < path.Count && k < 20; k += 3)
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.Destroy(pole.GetComponent<Collider>());
                pole.transform.SetParent(tr, true); pole.transform.position = path[k] + new Vector3(4f, 3.5f, 0); pole.transform.localScale = new Vector3(1.2f, 0.7f, 0.03f);
                pole.GetComponent<Renderer>().sharedMaterial = Cloth(flagC);
            }
            LookAtWalker(v, first, 1.6f); v.view = 13f;
        }

        // ------------------------------------------------------------ farms and food

        void OliveHarvest()
        {
            var v = PlaceGood("Y10 the olive harvest", 2, 10, () => (Autumn || TestAll) && Day, 30f, 150f, 10f, 9f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var bark = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.6f, 0.55f, 0.48f));
            var olive = LeafMat;
            for (int t = 0; t < 4; t++)
            {
                var c = new Vector3(-6f + (t % 2) * 8f, 0, (t / 2) * 7f);
                P(tr, PrimitiveType.Cylinder, bark, c + new Vector3(0, 1f, 0), new Vector3(0.5f, 1f, 0.5f), new Vector3(0, 0, 8f));
                for (int k = 0; k < 14; k++) { float a = k * 2.399f; P(tr, PrimitiveType.Sphere, olive, c + new Vector3(Mathf.Cos(a) * 1.4f, 2.4f + (k % 3) * 0.35f, Mathf.Sin(a) * 1.4f), new Vector3(1.4f, 0.7f, 1.2f), new Vector3(0, k * 31f, 0), false); }
                P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.75f, 0.2f, 0.15f)), c + new Vector3(0, 0.02f, 0), new Vector3(5f, 0.01f, 5f), default, false);      // the net under the tree
                for (int o = 0; o < 10; o++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.15f, 0.12f, 0.15f), 0.6f), c + new Vector3(Mathf.Cos(o * 1.7f) * (0.6f + o * 0.12f), 0.05f, Mathf.Sin(o * 1.7f) * (0.6f + o * 0.12f)), Vector3.one * 0.06f, default, false);      // olives on the net
                var p = Person(tr, "Idle_Loop", c + new Vector3(1.4f, 0, 0.2f), 270f);
                if (p != null) P(p.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.2f, 1.8f, 0.4f), new Vector3(0.03f, 1.2f, 0.03f), new Vector3(-35f, 0, 0), false);      // the beating pole
                Person(tr, "Kneeling_Loop", c + new Vector3(-1f, 0, 0.8f), 90f, t == 1);
            }
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Sphere, Cloth(new Color(0.8f, 0.72f, 0.55f)), new Vector3(-2f + s * 0.8f, 0.35f, -3f), new Vector3(0.6f, 0.7f, 0.6f));      // full sacks
            v.look = L(v, new Vector3(-2f, 1.5f, 2f)); v.view = 18f;
        }

        void WinePress()
        {
            var v = PlaceGood("Y11 the wine press", 2, 6, () => (Autumn || TestAll) && Day, 10f, 60f, 5f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 2.4f), new Vector3(7f, 3.6f, 0.3f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-1.2f, 0.45f, 0.8f), new Vector3(2.2f, 0.45f, 2.2f));      // the treading vat
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.35f, 0.08f, 0.2f), 0.7f), new Vector3(-1.2f, 0.88f, 0.8f), new Vector3(2f, 0.02f, 2f), default, false);      // the must
            for (int k = 0; k < 2; k++) Person(tr, "Walk_Loop", new Vector3(-1.6f + k * 0.8f, 0.5f, 0.8f), k * 140f);      // treading the grapes
            // the screw press
            P(tr, PrimitiveType.Cube, Wood, new Vector3(2f, 1.5f, 1f), new Vector3(0.3f, 3f, 0.3f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(2f, 0.4f, 1f), new Vector3(1.2f, 0.4f, 1.2f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(2f, 2.6f, 1f), new Vector3(2f, 0.15f, 0.15f));
            Person(tr, "Idle_Loop", new Vector3(3f, 0, 0.6f), 270f);
            for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-3f + b * 0.9f, 0.5f, -1f), new Vector3(0.7f, 0.5f, 0.7f), new Vector3(0, 0, 90f));      // barrels
            for (int c = 0; c < 3; c++) { P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0.5f + c * 0.7f, 0.25f, -0.4f), new Vector3(0.5f, 0.25f, 0.5f)); for (int g = 0; g < 4; g++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.4f, 0.15f, 0.35f), 0.4f), new Vector3(0.45f + c * 0.7f + (g % 2) * 0.12f, 0.52f, -0.42f + (g / 2) * 0.12f), Vector3.one * 0.18f, default, false); }      // baskets of grapes
            v.look = L(v, new Vector3(0, 1f, 0.6f)); v.view = 9f;
        }

        void CheeseMaking()
        {
            var v = PlaceGood("Y12 cheese making", 2, 6, () => Day, 10f, 60f, 5f, 4f); if (v == null || cv == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 1.4f, 2.2f), new Vector3(6f, 2.8f, 0.4f));
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.55f, 0.35f)), new Vector3(-1f, 0.6f, 0.8f), new Vector3(1f, 0.4f, 1f));      // the copper cauldron
            Fire(tr, new Vector3(-1f, 0.05f, 0.8f), 0.4f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(1.4f, 0.75f, 0.9f), new Vector3(2f, 0.08f, 0.8f));
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 0.95f, 0.7f), 0.3f), new Vector3(0.7f + c * 0.35f, 0.86f, 0.9f), new Vector3(0.3f, 0.07f, 0.3f), default, false);      // cheeses
            for (int s = 0; s < 3; s++) for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.8f, 0.45f), 0.3f), new Vector3(-2.4f + c * 0.45f, 1.2f + s * 0.45f, 1.95f), new Vector3(0.35f, 0.1f, 0.35f), default, false);      // aging on the shelves
            Person(tr, "Idle_Loop", new Vector3(-1f, 0, 0), 0f);
            Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0, 0.1f), 0f);
            var cowH = new GameObject("Cow").transform; cowH.SetParent(tr, false); cowH.localPosition = new Vector3(4f, 0, -1f); cowH.localRotation = Quaternion.Euler(0, 200f, 0);
            var cow = cv.MakeBeast(cowH, "cow", 1.4f); if (cow != null) cow.Keep("Idle", 1f);
            v.look = L(v, new Vector3(0.5f, 1f, 0.6f)); v.view = 10f;
        }

        void FishAuction()
        {
            if (!In(3, 10) || !CoastSpot(-70f, out var shore, out var dir)) return;
            var at = shore - dir * 6f; if (world.IsWaterAt(at)) return;
            var v = V("Y13 the fish auction on the quay", 3, 10, () => Day && H < 10f || TestAll, G(at), 500f); if (v == null || Crowded(v, 8f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(-dir.x, 0, -dir.y));
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.05f, 0), new Vector3(10f, 0.1f, 6f), default, false);
            var ice = Paint(new Color(0.9f, 0.95f, 1.05f), 0.9f); var fish = Paint(new Color(0.7f, 0.75f, 0.8f), 0.95f);
            for (int b = 0; b < 8; b++)
            {
                var c = new Vector3(-3.5f + (b % 4) * 2.3f, 0.2f, -0.8f + (b / 4) * 1.4f);
                P(tr, PrimitiveType.Cube, Planks, c, new Vector3(1.2f, 0.3f, 0.8f));
                P(tr, PrimitiveType.Cube, ice, c + new Vector3(0, 0.17f, 0), new Vector3(1.1f, 0.05f, 0.7f), default, false);
                for (int f = 0; f < 4; f++) P(tr, PrimitiveType.Capsule, b % 3 == 0 ? Paint(new Color(0.8f, 0.3f, 0.25f), 0.9f) : fish, c + new Vector3(-0.35f + f * 0.23f, 0.24f, 0), new Vector3(0.1f, 0.25f, 0.08f), new Vector3(90f, 0, 0), false);
            }
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0.1f, 2f), 180f);      // the auctioneer shouting the prices
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.25f, 2f), new Vector3(1f, 0.4f, 0.8f));
            for (int i = 0; i < 9; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4f + i, 0.1f, -2.6f - (i % 2) * 0.8f), 0f);
            v.look = v.at + Vector3.up * 1.2f; v.view = 12f;
        }

        void MarketHall()
        {
            var v = PlaceGood("Y14 the covered market hall", 5, 10, () => (tribe.marketHall || TestAll) && Day, 20f, 120f, 12f, 12f, 3.5f); if (v == null || !Footprint(v, 14f, 10f)) return;
            FaceFront(v); var tr = v.go.transform;
            var iron = Metal(new Color(0.3f, 0.38f, 0.35f)); var glass = Paint(new Color(0.75f, 0.85f, 0.9f), 0.95f);
            for (int c = 0; c < 6; c++) for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cylinder, iron, new Vector3(-10f + c * 4f, 3f, s == 0 ? -5f : 5f), new Vector3(0.3f, 3f, 0.3f));
            P(tr, PrimitiveType.Cube, glass, new Vector3(0, 7f, -2.6f), new Vector3(22f, 0.08f, 5.8f), new Vector3(-25f, 0, 0), false);      // the glass roof
            P(tr, PrimitiveType.Cube, glass, new Vector3(0, 7f, 2.6f), new Vector3(22f, 0.08f, 5.8f), new Vector3(25f, 0, 0), false);
            P(tr, PrimitiveType.Cube, iron, new Vector3(0, 8.3f, 0), new Vector3(22f, 0.2f, 0.2f));
            Color[] goods = { new Color(0.7f, 0.75f, 0.8f), new Color(1f, 0.9f, 0.6f), new Color(0.4f, 0.5f, 0.25f), new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.65f, 0.15f) };
            for (int s = 0; s < 8; s++)
            {
                var c = new Vector3(-8.5f + (s % 4) * 5.5f, 0, s < 4 ? -2.5f : 2.5f);
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.45f, 0), new Vector3(3.4f, 0.9f, 1.2f));
                for (int k = 0; k < 5; k++) P(tr, PrimitiveType.Sphere, Paint(goods[(s + k) % goods.Length], 0.5f), c + new Vector3(-1.3f + k * 0.65f, 0.98f, 0), new Vector3(0.55f, 0.2f, 0.8f), default, false);
                Person(tr, s % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", c + new Vector3(0, 0, s < 4 ? -1f : 1f), s < 4 ? 180f : 0f);
            }
            for (int i = 0; i < 10; i++) Person(tr, i % 3 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-9f + i * 2f, 0, (i % 2) * 0.8f - 0.4f), i % 2 == 0 ? 90f : 270f, i % 4 == 1);
            v.look = L(v, new Vector3(0, 2f, 0)); v.view = 24f;
        }

        // ------------------------------------------------------------ children

        void Toys()
        {
            var v = PlaceGood("Y15 children with their toys", 2, 10, () => Day && Dry, 4f, 40f, 4f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            for (int i = 0; i < 6; i++)
            {
                var kid = Person(tr, i % 2 == 0 ? "Idle_Loop" : "Walk_Loop", new Vector3(-2.5f + i, 0, (i % 2) * 1.2f), i * 50f, true);
                if (kid == null) continue;
                if (era <= 4)
                {
                    if (i % 2 == 0) P(kid.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.4f, 0.45f, 0.3f), new Vector3(0.7f, 0.02f, 0.7f), new Vector3(0, 0, 90f), false);      // a hoop
                    else P(tr, PrimitiveType.Cylinder, Paint(Banner[i % Banner.Length], 0.5f), new Vector3(-2.5f + i, 0.12f, (i % 2) * 1.2f + 0.6f), new Vector3(0.18f, 0.1f, 0.18f), default, false);      // a spinning top
                }
                else if (era <= 6) { P(kid.transform, PrimitiveType.Sphere, Paint(Banner[i % Banner.Length], 0.5f), new Vector3(0.2f, 1.6f, 0.4f), new Vector3(0.6f, 0.75f, 0.05f), default, false); P(kid.transform, PrimitiveType.Cylinder, Paint(new Color(1f, 1f, 0.95f), 0.2f), new Vector3(0.2f, 1.1f, 0.3f), new Vector3(0.005f, 0.5f, 0.005f), default, false); }      // kites on strings
                else { var car = P(tr, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.7f), new Vector3(-2.5f + i + 0.5f, 0.08f, (i % 2) * 1.2f + 0.5f), new Vector3(0.25f, 0.12f, 0.4f), default, false); }      // toy cars
            }
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.9f, 0.2f, 0.15f), 0.6f), new Vector3(1.5f, 0.12f, -1f), Vector3.one * 0.22f, default, false);      // a ball
            v.look = L(v, new Vector3(0, 0.8f, 0.5f)); v.view = 7f;
        }

        void Playground()
        {
            var v = PlaceGood("Y16 the playground", 5, 10, () => Day && Dry, 6f, 60f, 7f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var steel = Metal(new Color(0.8f, 0.2f, 0.15f)); var blue = Metal(new Color(0.2f, 0.35f, 0.7f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(1.1f, 1f, 0.8f), 0.05f, "Ground", 0.6f), new Vector3(0, 0.02f, 0), new Vector3(12f, 0.04f, 8f), default, false);      // sand
            // swings
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, steel, new Vector3(-4f + s * 3f, 1.25f, 2f), new Vector3(0.1f, 2.5f, 0.1f), new Vector3(0, 0, s == 0 ? 10f : -10f));
            P(tr, PrimitiveType.Cube, steel, new Vector3(-2.5f, 2.45f, 2f), new Vector3(3.2f, 0.1f, 0.1f));
            var seat = new GameObject("Swing").transform; seat.SetParent(tr, false); seat.localPosition = new Vector3(-2.5f, 2.45f, 2f);
            P(seat, PrimitiveType.Cube, Wood, new Vector3(0, -1.9f, 0), new Vector3(0.5f, 0.05f, 0.25f));
            for (int c = 0; c < 2; c++) P(seat, PrimitiveType.Cube, Metal(new Color(0.5f, 0.5f, 0.5f)), new Vector3(c == 0 ? -0.22f : 0.22f, -0.95f, 0), new Vector3(0.02f, 1.9f, 0.02f), default, false);
            Person(seat, "Sitting_Idle_Loop", new Vector3(0, -2.35f, -0.05f), 0f, true);
            // the slide
            P(tr, PrimitiveType.Cube, blue, new Vector3(3f, 0.9f, 1.5f), new Vector3(0.8f, 0.08f, 3.2f), new Vector3(-30f, 0, 0));
            for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, blue, new Vector3(l == 0 ? 2.6f : 3.4f, 0.9f, 3f), new Vector3(0.08f, 1.8f, 0.08f));
            // the roundabout
            var round = new GameObject("Round").transform; round.SetParent(tr, false); round.localPosition = new Vector3(0, 0.2f, -2f);
            P(round, PrimitiveType.Cylinder, Metal(new Color(0.95f, 0.75f, 0.2f)), Vector3.zero, new Vector3(2f, 0.05f, 2f));
            for (int k = 0; k < 2; k++) Person(round, "Sitting_Idle_Loop", new Vector3(k == 0 ? -0.6f : 0.6f, 0.05f, 0), k * 180f, true);
            for (int k = 0; k < 3; k++) Person(tr, k == 0 ? "Idle_Talking_Loop" : "Walk_Loop", new Vector3(-5f + k * 4f, 0, -3.5f + (k % 2)), k * 70f, k > 0);
            Person(tr, "Sitting_Idle_Loop", new Vector3(5f, 0.05f, -3f), 210f);      // a parent on the bench
            P(tr, PrimitiveType.Cube, Planks, new Vector3(5f, 0.42f, -3f), new Vector3(1.6f, 0.08f, 0.45f));
            float t = 0f;
            v.tick = dt => { t += dt; seat.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f) * 35f, 0, 0); round.localRotation = Quaternion.Euler(0, t * 40f, 0); };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 14f;
        }

        void SchoolTrip()
        {
            var v = V("Y17 a school trip", 3, 10, () => (Day && Wd != 6 && Dry) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(97); ClearPath(path);
            var teacher = Walker(v, "Walk_Formal_Loop", path, 0.8f, 0.31f);
            for (int i = 0; i < 12; i++)
            {
                var k = Walker(v, "Walk_Loop", path, 0.8f, 0.302f - (i / 2) * 0.004f, true);
                if (k != null && era >= 6) P(k.transform, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.5f), new Vector3(0, 0.85f, -0.18f), new Vector3(0.3f, 0.35f, 0.15f), default, false);      // school bags
            }
            Walker(v, "Walk_Loop", path, 0.8f, 0.272f);      // a second teacher at the back
            LookAtWalker(v, teacher, 1.2f); v.view = 11f;
        }

        // ------------------------------------------------------------ old age

        void ElderStories()
        {
            var v = PlaceGood("Y18 an elder telling stories", 2, 10, () => (H > 15.5f && H < 19f && Dry) || TestAll, 4f, 30f, 4f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 0.25f, 1.2f), new Vector3(1.6f, 0.5f, 0.6f));      // the stone seat
            var old = Person(tr, "Sitting_Talking_Loop", new Vector3(0, 0.15f, 1.15f), 180f);
            if (old != null) P(old.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.35f, 0.6f, 0.25f), new Vector3(0.03f, 0.55f, 0.03f), new Vector3(10f, 0, 0), false);      // the stick
            for (int i = 0; i < 7; i++)
            {
                float a = -1.2f + i * 0.4f;
                Person(tr, "Sitting_Idle_Loop", new Vector3(Mathf.Sin(a) * 2f, 0, 1.15f - Mathf.Cos(a) * 2f), Mathf.Atan2(-Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Rad2Deg, true);
            }
            Canopy(tr, new Vector3(0, 4.4f, 2.4f), 2.6f);
            P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.8f, 0.72f, 0.6f)), new Vector3(0, 1.6f, 2.4f), new Vector3(0.45f, 1.6f, 0.45f));
            v.look = L(v, new Vector3(0, 0.9f, 0.4f)); v.view = 7.5f;
        }

        void OldFolksBench()
        {
            var v = PlaceGood("Y19 the old folks' bench", 3, 10, () => (Day && Dry) || TestAll, 4f, 30f, 3f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.45f, 0.5f), new Vector3(2.6f, 0.08f, 0.45f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0.72f), new Vector3(2.6f, 0.4f, 0.06f));
            for (int s = 0; s < 3; s++)
            {
                var o = Person(tr, s == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(-0.8f + s * 0.8f, 0.05f, 0.45f), 180f);
                if (o != null && s == 0) P(o.transform, PrimitiveType.Cylinder, Cloth(new Color(0.15f, 0.15f, 0.17f)), new Vector3(0, 1.85f, 0.02f), new Vector3(0.28f, 0.05f, 0.28f), default, false);      // a flat cap
            }
            // the backgammon board between two of them
            P(tr, PrimitiveType.Cube, Wood, new Vector3(1.9f, 0.45f, 0.2f), new Vector3(0.5f, 0.9f, 0.5f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.55f, 0.35f), 0.4f), new Vector3(1.9f, 0.91f, 0.2f), new Vector3(0.6f, 0.03f, 0.45f), default, false);
            Person(tr, "Sitting_Idle_Loop", new Vector3(2.6f, 0.05f, 0.2f), 270f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(2.6f, 0.42f, 0.2f), new Vector3(0.45f, 0.08f, 0.45f));
            // pigeons at their feet
            for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Sphere, Paint(new Color(0.55f, 0.55f, 0.6f), 0.3f), new Vector3(-1f + k * 0.4f, 0.1f, -0.4f - (k % 2) * 0.3f), new Vector3(0.14f, 0.12f, 0.2f), new Vector3(0, k * 50f, 0), false);
            v.look = L(v, new Vector3(0.4f, 0.8f, 0.3f)); v.view = 6f;
        }

        void HelpingGran()
        {
            var v = V("Y20 helping grandmother along", 4, 10, () => Day || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(101); ClearPath(path);
            var gran = Walker(v, "Walk_Formal_Loop", path, 0.35f, 0.4f);
            if (gran != null) P(gran.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.45f, 0.2f), new Vector3(0.03f, 0.45f, 0.03f), default, false);      // her stick
            var helper = Walker(v, "Walk_Loop", path, 0.35f, 0.4005f);
            if (helper != null) helper.transform.localPosition += new Vector3(0.6f, 0, 0);
            if (era >= 7)
            {
                var chair = new GameObject("Chair"); chair.transform.SetParent(v.go.transform, false); var c = chair.transform;
                for (int w = 0; w < 2; w++) P(c, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(w == 0 ? -0.33f : 0.33f, 0.32f, 0), new Vector3(0.64f, 0.02f, 0.64f), new Vector3(0, 0, 90f), false);
                P(c, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.25f, 0.4f)), new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.08f, 0.45f));
                P(c, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.25f, 0.4f)), new Vector3(0, 0.8f, -0.22f), new Vector3(0.5f, 0.6f, 0.06f));
                Person(c, "Sitting_Idle_Loop", new Vector3(0, 0.1f, 0), 0f);
                Walk(chair, path, 0.6f, Lane - 1.2f, 0.25f);
                Walker(v, "Walk_Loop", path, 0.6f, 0.2493f);
            }
            LookAtWalker(v, gran, 1.2f); v.view = 7f;
        }

        // ------------------------------------------------------------ the sea near town

        void Swimmers()
        {
            if (!In(4, 10) || !CoastSpot(70f, out var shore, out var dir)) return;
            var v = V("Y21 swimmers at the beach", 4, 10, () => (Summer && Day) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 10f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            Color[] towels = { new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 0.9f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 0.8f, 0.5f) };
            for (int k = 0; k < 4; k++)
            {
                var c = new Vector3(-4f + k * 2.6f, 0.03f, -4f);
                P(tr, PrimitiveType.Cube, Cloth(towels[k]), c, new Vector3(0.9f, 0.02f, 1.8f), default, false);
                if (k % 2 == 0) { P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(0.6f, 1.1f, 0), new Vector3(0.04f, 1.1f, 0.04f), default, false); P(tr, PrimitiveType.Sphere, Cloth(towels[(k + 1) % 4]), c + new Vector3(0.6f, 2.1f, 0), new Vector3(2.2f, 0.4f, 2.2f), default, false); }      // a parasol
                Person(tr, "Sitting_Idle_Loop", c + new Vector3(0, 0.02f, 0.4f), 0f, k == 3);
            }
            // in the water: heads and shoulders bobbing
            var bobbers = new List<Transform>();
            for (int s = 0; s < 6; s++)
            {
                var p = Person(tr, "Idle_Loop", new Vector3(-5f + s * 2f, 0, 6f + (s % 3) * 2.5f), 180f, s % 3 == 0);
                if (p != null) bobbers.Add(p.transform);
            }
            P(tr, PrimitiveType.Sphere, Paint(new Color(1f, 0.4f, 0.2f), 0.6f), new Vector3(1f, 0.15f, 8f), Vector3.one * 0.4f, default, false);      // a beach ball
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < bobbers.Count; i++) if (bobbers[i] != null) { var lp = bobbers[i].localPosition; bobbers[i].position = new Vector3(bobbers[i].position.x, Sea - 1.15f + Mathf.Sin(t * 1.5f + i) * 0.08f, bobbers[i].position.z); } };
            v.look = v.at + tr.forward * 2f + Vector3.up * 1f; v.view = 14f;
        }

        void SailingBoats()
        {
            if (!In(4, 10) || !CoastSpot(150f, out var coast, out var dir)) return;
            var sea = coast + dir * 50f; if (!world.IsWaterAt(sea)) return;
            var v = V("Y22 sailing boats", 4, 10, () => (Day && world.wind > 0.15f && !world.storm) || TestAll, new Vector3(sea.x, Sea, sea.y), 600f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.y, 0, -dir.x));
            var boats = new List<Transform>();
            for (int b = 0; b < 3; b++)
            {
                var bt = new GameObject("Sail").transform; bt.SetParent(tr, false); bt.localPosition = new Vector3(-10f + b * 10f, 0, b * 6f); bt.localRotation = Quaternion.Euler(0, 20f + b * 15f, -8f);
                P(bt, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1f), 0.6f), new Vector3(0, 0.25f, 0), new Vector3(1.4f, 0.5f, 4.5f));
                P(bt, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 3.5f, 0.3f), new Vector3(0.08f, 3.2f, 0.08f), default, false);
                P(bt, PrimitiveType.Cube, Cloth(b == 1 ? new Color(0.9f, 0.3f, 0.25f) : new Color(1.1f, 1.08f, 1f)), new Vector3(0.05f, 3.6f, -0.6f), new Vector3(0.02f, 5.4f, 1.8f), new Vector3(0, 0, 0), false);      // the mainsail
                Person(bt, "Sitting_Idle_Loop", new Vector3(0, 0.3f, -1.6f), 90f);
                boats.Add(bt);
            }
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < boats.Count; i++) { boats[i].localPosition += boats[i].forward * dt * 1.2f; boats[i].localPosition = new Vector3(Mathf.Repeat(boats[i].localPosition.x + 30f, 60f) - 30f, Mathf.Sin(t + i) * 0.15f, Mathf.Repeat(boats[i].localPosition.z + 30f, 60f) - 30f); } };
            v.look = v.at + Vector3.up * 3f; v.view = 30f;
        }

        void Lido()
        {
            if (!In(6, 10) || !CoastSpot(-160f, out var shore, out var dir)) return;
            var at = shore - dir * 8f; if (world.IsWaterAt(at)) return;
            var v = V("Y23 the lido", 6, 10, () => (Summer && Day) || TestAll, G(at), 600f); if (v == null || Crowded(v, 12f) || !Footprint(v, 10f, 8f, false)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 0.4f, 0), new Vector3(16f, 0.8f, 10f));      // the deck
            P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.75f, 0.9f), 0.95f), new Vector3(0, 0.81f, 0), new Vector3(12f, 0.02f, 6f), default, false);      // the pool
            for (int l = 0; l < 5; l++) P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.05f), 0.3f), new Vector3(0, 0.83f, -2.4f + l * 1.2f), new Vector3(12f, 0.01f, 0.06f), default, false);      // lane lines
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(6.5f, 2.5f, 0), new Vector3(1f, 3.4f, 1f));      // the diving tower
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.4f, 0.7f), 0.4f), new Vector3(5.3f, 4.2f, 0), new Vector3(2.4f, 0.1f, 0.6f));
            Person(tr, "Idle_Loop", new Vector3(4.6f, 4.25f, 0), 270f);
            for (int s = 0; s < 4; s++) Person(tr, "Idle_Loop", new Vector3(-4f + s * 2.5f, -0.4f, -1.8f + (s % 2) * 2.4f), 90f, s % 2 == 0);      // in the water
            Color[] cols = { new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 0.9f), new Color(1f, 0.85f, 0.3f) };
            for (int k = 0; k < 5; k++) { P(tr, PrimitiveType.Cube, Cloth(cols[k % 3]), new Vector3(-6f + k * 2.6f, 0.85f, 4.2f), new Vector3(0.8f, 0.05f, 1.6f), default, false); Person(tr, "Sitting_Idle_Loop", new Vector3(-6f + k * 2.6f, 0.85f, 4.5f), 180f, k == 2); }
            v.look = v.at + Vector3.up * 1.5f; v.view = 20f;
        }

        void Divers()
        {
            if (!In(3, 10) || !CoastSpot(240f, out var shore, out var dir)) return;
            var at = shore - dir * 2f; if (world.IsWaterAt(at)) return;
            var v = V("Y24 divers off the rocks", 3, 10, () => (Summer && Day) || TestAll, G(at), 600f); if (v == null || Crowded(v, 10f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            for (int r = 0; r < 4; r++) P(tr, PrimitiveType.Sphere, PaleStone, new Vector3(-2f + r * 1.5f, 0.8f + (r % 2) * 0.8f, 1f + r * 0.5f), new Vector3(2.4f, 2f + (r % 2), 2.2f));
            var diver = new GameObject("Diver").transform; diver.SetParent(tr, false);
            var d = Person(diver, "Idle_Loop", Vector3.zero, 0f, true);
            for (int k = 0; k < 3; k++) Person(tr, k == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-2f + k * 1.2f, 2.2f, 1.2f), 0f, true);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t * 0.35f, 1f);
                var start = new Vector3(0.5f, 2.8f, 2.2f); var end = new Vector3(0.5f, -1.5f, 7f);
                diver.localPosition = Vector3.Lerp(start, end, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 2f;
                diver.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 160f, u), 0, 0);
            };
            v.look = v.at + tr.forward * 3f + Vector3.up * 1.5f; v.view = 12f;
        }
    }
}
