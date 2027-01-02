using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-five: summer by the sea by age (the sponge divers, the ferry coming in, sunbeds and the beach
    /// bar, children jumping off the jetty); shops and trades on the street (the grocer's crates, the butcher's, the
    /// knife grinder on his bicycle, the koulouri seller, the florist's buckets); and sick days and healing by age
    /// (cupping glasses and the herb woman, the pharmacy with its green cross, a child in bed with the flu).</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round25Builders()
        {
            yield return SpongeDivers; yield return Ferry; yield return BeachBar; yield return JettyJumps;
            yield return GrocerCrates; yield return Butcher; yield return KnifeGrinder; yield return KoulouriSeller; yield return Florist;
            yield return Cupping; yield return Pharmacy; yield return FluSeason;
        }

        bool SeaSummer => D >= 150 && D <= 250;

        // ------------------------------------------------------------ summer by the sea

        void SpongeDivers()
        {
            if (!In(3, 5) || !CoastAny(out var shore, out var dir, 260f, -640f, 900f)) return;
            var v = V("G1 the sponge divers' boat", 3, 5, () => (Day && SeaSummer) || TestAll, G(shore), 600f); if (v == null || Crowded(v, 26f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // a broad caique anchored out in clear water, sponges strung along its rail to dry; before the age of industry a
            // naked diver goes down holding a flat stone, after it a diver in a copper helmet with two men working the air pump
            var boat = Boat(tr, new Vector3(0, sea, 14f), 90f, tribe.id + 1, 8f);
            var sponge = Paint(new Color(0.75f, 0.55f, 0.3f), 0.2f);
            for (int s = 0; s < 10; s++) P(boat, PrimitiveType.Sphere, sponge, new Vector3(-0.9f + (s % 2) * 1.8f, 1.1f, -2.4f + (s / 2) * 1.2f), new Vector3(0.28f, 0.22f, 0.26f), default, false);
            Transform diver = null;
            if (era <= 4)
            {
                var d = Person(tr, "Idle_Loop", new Vector3(1.6f, sea + 0.8f, 14f), 90f); if (d != null) { diver = d.transform; P(diver, PrimitiveType.Cube, PaleStone, new Vector3(0.3f, 0.9f, 0.3f), new Vector3(0.35f, 0.06f, 0.25f), default, false); }
            }
            else
            {
                var d = Person(tr, "Idle_Loop", new Vector3(1.6f, sea + 0.8f, 14f), 90f);
                if (d != null) { diver = d.transform; Dress(d, Cloth(new Color(0.55f, 0.5f, 0.42f)), false); P(diver, PrimitiveType.Sphere, Copper, new Vector3(0, 1.65f, 0), new Vector3(0.5f, 0.5f, 0.5f), default, false); P(diver, PrimitiveType.Cylinder, Paint(new Color(0.15f, 0.15f, 0.15f), 0.4f), new Vector3(0, 1.65f, 0.24f), new Vector3(0.18f, 0.02f, 0.18f), new Vector3(90f, 0, 0), false); }
                P(boat, PrimitiveType.Cube, Metal(new Color(0.55f, 0.15f, 0.12f)), new Vector3(0, 1f, 1f), new Vector3(0.6f, 0.5f, 0.5f));      // the air pump
                for (int k = 0; k < 2; k++) Person(boat, "Idle_Loop", new Vector3(k == 0 ? -0.5f : 0.5f, 0.75f, 1f), k == 0 ? 90f : 270f);
            }
            Person(boat, "Sitting_Idle_Loop", new Vector3(0, 0.75f, -2f), 0f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t / 14f, 1f);
                if (diver != null) diver.localPosition = new Vector3(1.6f + Mathf.Clamp01(u * 6f) * 0.8f, u < 0.15f ? sea + 0.8f - u * 6f : u < 0.75f ? sea - 2.5f : sea - 2.5f + (u - 0.75f) * 13f, 14f);      // over the side, down, and up again
                var bp = boat.localPosition; bp.y = sea + Mathf.Sin(t * 0.8f) * 0.1f; boat.localPosition = bp;
            };
            v.look = L(v, new Vector3(0, 1f, 12f)); v.view = 18f; SeaView(v);
        }

        void Ferry()
        {
            if (!In(5, 10) || !CoastFree(out var shore, out var dir, 34f, -180f, 540f, -980f)) return;
            var v = V("G2 the ferry coming in", 5, 10, () => (H > 7f && H < 21f) || TestAll, G(shore), 700f); if (v == null || Crowded(v, 34f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // the quay, the ferry backing in stern first with its ramp coming down, people with bags and cars coming off, a lorry waiting
            P(tr, PrimitiveType.Cube, Concrete, new Vector3(0, -0.2f, -1f), new Vector3(34f, 1.2f, 8f));
            var ship = new GameObject("Ferry").transform; ship.SetParent(tr, false); ship.localPosition = new Vector3(0, sea, 22f);
            var white = Paint(new Color(1.15f, 1.15f, 1.1f), 0.5f); var blue = Paint(new Color(0.15f, 0.3f, 0.65f), 0.5f);
            P(ship, PrimitiveType.Cube, blue, new Vector3(0, 0.6f, 0), new Vector3(10f, 3f, 34f));
            P(ship, PrimitiveType.Cube, white, new Vector3(0, 3.6f, 3f), new Vector3(9.6f, 3f, 22f));
            P(ship, PrimitiveType.Cube, white, new Vector3(0, 6.2f, 6f), new Vector3(8f, 2.2f, 12f));
            for (int w = 0; w < 10; w++) P(ship, PrimitiveType.Cube, Paint(new Color(0.12f, 0.15f, 0.2f), 0.9f), new Vector3(4.81f, 3.8f, -6f + w * 2.2f), new Vector3(0.02f, 0.8f, 1.4f), default, false);
            P(ship, PrimitiveType.Cylinder, Paint(new Color(0.9f, 0.2f, 0.15f), 0.5f), new Vector3(0, 8.6f, 8f), new Vector3(1.8f, 1.6f, 1.8f));      // the funnel
            Smoke(ship, new Vector3(0, 10.5f, 8f), 3f, 1.5f, new Color(0.45f, 0.45f, 0.45f, 0.5f), 5f, 0.8f);
            var ramp = new GameObject("Ramp").transform; ramp.SetParent(ship, false); ramp.localPosition = new Vector3(0, 2f, -17f);
            P(ramp, PrimitiveType.Cube, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(0, 0, -3f), new Vector3(7f, 0.2f, 6f), default, false);
            // people walking off with bags, cars driving off along the quay
            var walkers = new List<Transform>();
            for (int p = 0; p < 8; p++) { var w = Person(tr, "Walk_Loop", Vector3.zero, 180f, p % 4 == 3); if (w != null) { walkers.Add(w.transform); if (p % 2 == 0) P(w.transform, PrimitiveType.Cube, Paint(Banner[p % Banner.Length], 0.5f), new Vector3(0.3f, 0.35f, 0), new Vector3(0.2f, 0.45f, 0.6f), default, false); } }
            var cars = new List<Transform>();
            for (int c = 0; c < 2; c++) { var car = new GameObject("Car").transform; car.SetParent(tr, false); P(car, PrimitiveType.Cube, Paint(Banner[(c + 1) % Banner.Length] * 1.1f, 0.7f), new Vector3(0, 0.75f, 0), new Vector3(1.8f, 1f, 4.2f)); P(car, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.9f), new Vector3(0, 1.45f, -0.2f), new Vector3(1.6f, 0.6f, 2.2f)); cars.Add(car); }
            P(tr, PrimitiveType.Cube, Paint(new Color(0.8f, 0.8f, 0.78f), 0.5f), new Vector3(10f, 2f, -2f), new Vector3(2.5f, 3.2f, 8f));      // a lorry waiting to board
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t / 40f, 1f);
                float dock = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.25f));      // backing in
                ship.localPosition = new Vector3(0, sea + Mathf.Sin(t * 0.5f) * 0.08f, Mathf.Lerp(60f, 22f, dock));
                ramp.localRotation = Quaternion.Euler(Mathf.Lerp(-70f, 8f, Mathf.Clamp01((u - 0.25f) / 0.08f)), 0, 0);
                float off = Mathf.Clamp01((u - 0.35f) / 0.5f);
                for (int i = 0; i < walkers.Count; i++) { float k = Mathf.Clamp01(off * 1.6f - i * 0.08f); walkers[i].localPosition = new Vector3(-2.5f + (i % 4) * 1.6f, k > 0f ? 0.4f : -30f, Mathf.Lerp(3f, -4f - i * 0.3f, k)); }
                for (int i = 0; i < cars.Count; i++) { float k = Mathf.Clamp01(off * 1.3f - 0.2f - i * 0.25f); cars[i].localPosition = new Vector3(-8f * k + 2f * i, k > 0f ? 0.4f : -30f, Mathf.Lerp(2f, -2.5f, Mathf.Clamp01(k * 3f))); cars[i].localRotation = Quaternion.Euler(0, k > 0.33f ? -90f : 180f, 0); }
            };
            v.look = L(v, new Vector3(0, 3f, 10f)); v.view = 34f; SeaView(v);
        }

        void BeachBar()
        {
            if (!In(7, 10) || !CoastAny(out var shore, out var dir, 340f, -760f, 1100f)) return;
            var v = V("G3 sunbeds and the beach bar", 7, 10, () => (SeaSummer && Day && Dry) || TestAll, G(shore - dir * 4f), 500f); if (v == null || Crowded(v, 26f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)); Paved(v, 3f);
            // rows of white sunbeds under straw umbrellas, people lying in the sun, the bar hut with bottles and a bartender, a speaker, a waiter with a tray
            var bed = Paint(new Color(1.15f, 1.15f, 1.12f), 0.5f); var straw = Straw;
            for (int r = 0; r < 2; r++)
                for (int k = 0; k < 5; k++)
                {
                    var c = new Vector3(-8f + k * 4f, 0, 3f + r * 4f);
                    P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(0, 1.2f, 0), new Vector3(0.06f, 1.2f, 0.06f), default, false);
                    P(tr, PrimitiveType.Cylinder, straw, c + new Vector3(0, 2.4f, 0), new Vector3(2.6f, 0.25f, 2.6f));
                    foreach (float s in new[] { -0.7f, 0.7f })
                    {
                        P(tr, PrimitiveType.Cube, bed, c + new Vector3(s, 0.3f, 0), new Vector3(0.65f, 0.08f, 1.9f));
                        P(tr, PrimitiveType.Cube, bed, c + new Vector3(s, 0.5f, -0.85f), new Vector3(0.65f, 0.06f, 0.5f), new Vector3(-45f, 0, 0), false);
                        if ((k + r) % 3 != 2) Person(tr, "Sitting_Idle_Loop", c + new Vector3(s, 0.3f, -0.3f), 0f);
                        P(tr, PrimitiveType.Cube, Cloth(Banner[(k + r) % Banner.Length]), c + new Vector3(s, 0.35f, 0.4f), new Vector3(0.55f, 0.02f, 0.8f), default, false);      // towels
                    }
                }
            P(tr, PrimitiveType.Cube, Wood, new Vector3(9f, 1.3f, -1f), new Vector3(4f, 2.6f, 2.4f));
            P(tr, PrimitiveType.Cube, straw, new Vector3(9f, 2.8f, -1f), new Vector3(5f, 0.35f, 3.4f));
            for (int b = 0; b < 8; b++) P(tr, PrimitiveType.Cylinder, Paint(b % 2 == 0 ? new Color(0.2f, 0.55f, 0.3f) : new Color(0.75f, 0.5f, 0.2f), 0.9f), new Vector3(7.6f + b * 0.35f, 2.2f, 0.15f), new Vector3(0.08f, 0.15f, 0.08f), default, false);
            Person(tr, "Idle_Loop", new Vector3(9f, 0, 0.6f), 0f);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.08f, 0.08f, 0.08f), 0.5f), new Vector3(6.8f, 0.5f, 0.5f), new Vector3(0.5f, 1f, 0.4f));      // the speaker
            var waiter = Person(tr, "Walk_Loop", new Vector3(4f, 0, 1f), 0f);
            if (waiter != null) { Dress(waiter, Cloth(new Color(1.15f, 1.15f, 1.1f)), false); P(waiter.transform, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0.3f, 1.25f, 0.2f), new Vector3(0.4f, 0.01f, 0.4f), default, false); }
            float t = 0f; v.tick = dt => { t += dt; if (waiter != null) { waiter.transform.localPosition = new Vector3(Mathf.PingPong(t * 0.9f, 14f) - 6f, 0, 1f); waiter.transform.localRotation = Quaternion.Euler(0, Mathf.Repeat(t * 0.9f, 28f) < 14f ? 90f : 270f, 0); } };
            v.look = L(v, new Vector3(0, 1f, 4f)); v.view = 20f; SeaView(v);
        }

        void JettyJumps()
        {
            if (!In(4, 10) || !CoastFree(out var shore, out var dir, 24f, -420f, 720f, -1200f)) return;
            var v = V("G4 children jumping off the jetty", 4, 10, () => (SeaSummer && Day && Dry) || TestAll, G(shore), 500f); if (v == null || Crowded(v, 24f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // a jetty out over the water (wooden, concrete from the age of engines), kids running along it and leaping in with a splash, heads bobbing
            var deck = era >= 6 ? Concrete : Planks;
            P(tr, PrimitiveType.Cube, deck, new Vector3(0, sea + 1.2f, 7f), new Vector3(2.4f, 0.25f, 14f));
            for (int p = 0; p < 6; p++) foreach (float x in new[] { -1f, 1f }) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(x, sea - 0.5f, 1f + p * 2.4f), new Vector3(0.18f, 1.8f, 0.18f), default, false);
            var jumpers = new List<Transform>();
            for (int k = 0; k < 4; k++) { var c = Person(tr, "Jog_Fwd_Loop", Vector3.zero, 0f, true); if (c != null) jumpers.Add(c.transform); }
            var heads = new List<Transform>();
            for (int k = 0; k < 4; k++) { var hd = P(tr, PrimitiveType.Sphere, Paint(new Color(0.45f, 0.3f, 0.2f), 0.4f), new Vector3(-3f + k * 1.5f, sea + 0.05f, 16f + (k % 2) * 2f), Vector3.one * 0.22f, default, false); heads.Add(hd.transform); }
            var splash = Smoke(tr, new Vector3(0, sea + 0.1f, 14.8f), 0f, 0.5f, new Color(1f, 1f, 1f, 0.8f), 0.8f, 3f);
            var sm = splash.main; sm.gravityModifier = 1.5f; sm.useUnscaledTime = true;
            Person(tr, "Sitting_Idle_Loop", new Vector3(-0.8f, sea + 1.35f, 3f), 90f);      // a mother watching from the jetty
            float t = 0f; int lastSplash = -1;
            v.tick = dt =>
            {
                t += dt;
                for (int k = 0; k < jumpers.Count; k++)
                {
                    float u = Mathf.Repeat(t / 6f + k * 0.25f, 1f);
                    float z = u < 0.6f ? Mathf.Lerp(1f, 13.8f, u / 0.6f) : 13.8f + (u - 0.6f) * 4f;
                    float y = u < 0.6f ? sea + 1.35f : sea + 1.35f + Mathf.Sin(Mathf.Clamp01((u - 0.6f) / 0.25f) * Mathf.PI) * 1.2f - Mathf.Clamp01((u - 0.6f) / 0.25f) * 2f;
                    jumpers[k].localPosition = new Vector3((k - 1.5f) * 0.4f, u > 0.9f ? -50f : y, z);
                    int idx = (int)(t / 6f + k * 0.25f);
                    if (u > 0.84f && u < 0.9f && idx * 10 + k != lastSplash) { lastSplash = idx * 10 + k; splash.Emit(20); }
                }
                for (int k = 0; k < heads.Count; k++) { var p = heads[k].localPosition; p.y = sea + 0.05f + Mathf.Sin(t * 2f + k) * 0.06f; heads[k].localPosition = p; }
            };
            v.look = L(v, new Vector3(0, sea + 1.5f, 9f)); v.view = 16f; SeaView(v);
        }

        // ------------------------------------------------------------ shops and trades on the street

        void GrocerCrates()
        {
            var v = PlaceRetry("G5 the grocer's crates on the pavement", 4, 10, () => (Day && Wd < 6) || TestAll, 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // the shop front with its striped awning, tiers of crates (tomatoes, oranges, peppers, lettuces, lemons), the hanging scale, the grocer weighing for a woman with a basket
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 2f), new Vector3(6f, 3.6f, 0.3f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.12f, 0.1f, 0.08f), 0.2f), new Vector3(0, 1.2f, 1.84f), new Vector3(2f, 2.4f, 0.02f), default, false);      // the open door
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cube, Paint(s % 2 == 0 ? new Color(0.35f, 0.8f, 0.45f) : new Color(1.2f, 1.18f, 1.1f), 0.3f), new Vector3(-2.5f + s, 2.9f, 1.2f), new Vector3(1f, 0.05f, 1.6f), new Vector3(-18f, 0, 0), false);
            Color[] fruit = { new Color(1f, 0.15f, 0.1f), new Color(1.1f, 0.6f, 0.1f), new Color(0.3f, 0.7f, 0.2f), new Color(0.5f, 0.85f, 0.35f), new Color(1.15f, 1.05f, 0.25f), new Color(0.5f, 0.2f, 0.45f) };
            for (int c = 0; c < 12; c++)
            {
                var at = new Vector3(-2.5f + (c % 6) * 0.95f, 0.25f + (c / 6) * 0.35f, 0.8f + (c / 6) * 0.45f);
                P(tr, PrimitiveType.Cube, Planks, at, new Vector3(0.85f, 0.3f, 0.5f));
                P(tr, PrimitiveType.Cube, StructureVisuals.Mat("stacked_stone_wall", 5f, fruit[c % fruit.Length] * 1.35f, 0.45f), at + new Vector3(0, 0.17f, 0), new Vector3(0.78f, 0.06f, 0.44f), default, false);      // heaped fruit
            }
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.75f, 0.78f)), new Vector3(2.9f, 1.6f, 0.6f), new Vector3(0.35f, 0.02f, 0.35f), default, false);      // the scale's pan
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.4f, 0.4f, 0.42f)), new Vector3(2.9f, 2.2f, 0.6f), new Vector3(0.02f, 0.6f, 0.02f), default, false);
            var grocer = Person(tr, "Idle_Talking_Loop", new Vector3(2.6f, 0, 1.1f), 200f); if (grocer != null) Dress(grocer, Cloth(new Color(0.75f, 0.6f, 0.4f)), false);
            var wom = Person(tr, "Idle_Talking_Loop", new Vector3(3.2f, 0, -0.2f), 20f); if (wom != null) P(wom.transform, PrimitiveType.Cylinder, StructureVisuals.Mat("rough_wood", 2f, new Color(1f, 0.85f, 0.6f)), new Vector3(0.3f, 0.7f, 0.1f), new Vector3(0.35f, 0.18f, 0.35f), default, false);
            Person(tr, "Idle_Loop", new Vector3(-1.5f, 0, -0.6f), 10f);
            v.look = L(v, new Vector3(0, 1f, 0.6f)); v.view = 8f;
        }

        void Butcher()
        {
            var v = PlaceRetry("G6 the butcher's shop", 3, 8, () => (Day && Wd < 6) || TestAll, 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // the open front, the rail of hooks with the hanging carcasses, the round wooden block, the butcher in his apron bringing the cleaver down, customers waiting
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 2.4f), new Vector3(5f, 3.6f, 0.3f));
            foreach (float x in new[] { -2.5f, 2.5f }) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(x, 1.8f, 1.2f), new Vector3(0.3f, 3.6f, 2.5f));
            P(tr, PrimitiveType.Cube, Metal(new Color(0.6f, 0.6f, 0.62f)), new Vector3(0, 2.6f, 1.6f), new Vector3(4.2f, 0.05f, 0.05f), default, false);      // the rail
            var meat = Paint(new Color(1.05f, 0.55f, 0.5f), 0.5f); var fat = Paint(new Color(1.1f, 1f, 0.9f), 0.4f);
            for (int h = 0; h < 4; h++) { P(tr, PrimitiveType.Capsule, meat, new Vector3(-1.5f + h * 1f, 1.9f, 1.6f), new Vector3(0.55f, 0.6f, 0.4f)); P(tr, PrimitiveType.Cylinder, meat, new Vector3(-1.5f + h * 1f, 1.3f, 1.6f), new Vector3(0.12f, 0.25f, 0.12f), default, false); P(tr, PrimitiveType.Capsule, fat, new Vector3(-1.5f + h * 1f, 1.8f, 1.48f), new Vector3(0.35f, 0.6f, 0.05f), default, false); }
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0.6f, 0.45f, 0.4f), new Vector3(0.8f, 0.45f, 0.8f));      // the block
            P(tr, PrimitiveType.Cube, meat, new Vector3(0.6f, 0.95f, 0.4f), new Vector3(0.4f, 0.1f, 0.25f), default, false);
            var b = Person(tr, "Idle_Loop", new Vector3(0.6f, 0, 1.1f), 180f); if (b != null) Dress(b, Cloth(new Color(1.15f, 1.15f, 1.1f)), false);
            var cleaver = new GameObject("Cleaver").transform; cleaver.SetParent(tr, false); cleaver.localPosition = new Vector3(0.75f, 1.2f, 0.6f);
            P(cleaver, PrimitiveType.Cube, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 0, -0.15f), new Vector3(0.02f, 0.12f, 0.2f), default, false);
            P(cleaver, PrimitiveType.Cylinder, Wood, new Vector3(0, 0, 0.05f), new Vector3(0.03f, 0.08f, 0.03f), new Vector3(90f, 0, 0), false);
            for (int c = 0; c < 2; c++) Person(tr, c == 0 ? "Idle_Talking_Loop" : "Idle_FoldArms_Loop", new Vector3(-0.8f + c * 1.2f, 0, -0.8f), 0f);
            float t = 0f; v.tick = dt => { t += dt; float k = Mathf.Abs(Mathf.Sin(t * 2.2f)); cleaver.localRotation = Quaternion.Euler(-60f + k * 80f, 0, 0); cleaver.localPosition = new Vector3(0.75f, 1.05f + k * 0.35f, 0.55f); };
            v.look = L(v, new Vector3(0, 1.2f, 1f)); v.view = 7f;
        }

        void KnifeGrinder()
        {
            var v = PlaceRetry("G7 the knife grinder on his bicycle", 5, 8, () => (Day && Wd < 6) || TestAll, 4f, 60f, 4f, 4f, 2f); if (v == null) return;
            Paved(v, 4f); FaceFront(v); var tr = v.go.transform;
            // the bicycle up on its stand, the grinder pedalling so the stone spins on the handlebars, sparks flying off the blade, a woman with knives
            var bike = Bike(tr, 2, false); bike.transform.localPosition = new Vector3(0, 0.15f, 0); bike.transform.localRotation = Quaternion.Euler(0, 90f, 0);
            var stone = new GameObject("Stone").transform; stone.SetParent(tr, false); stone.localPosition = new Vector3(0.55f, 1.05f, 0);
            P(stone, PrimitiveType.Cylinder, PaleStone, Vector3.zero, new Vector3(0.35f, 0.04f, 0.35f), new Vector3(0, 0, 90f), false);
            var spark = GlowMat(new Color(1f, 0.75f, 0.3f), 5f); var sparks = new List<Transform>();
            for (int s = 0; s < 10; s++) sparks.Add(P(tr, PrimitiveType.Sphere, spark, Vector3.zero, Vector3.one * 0.03f, default, false).transform);
            P(tr, PrimitiveType.Cube, Metal(new Color(0.85f, 0.85f, 0.88f)), new Vector3(0.75f, 1.12f, 0.05f), new Vector3(0.02f, 0.03f, 0.25f), new Vector3(0, 30f, 0), false);      // the blade on the stone
            var woman = Person(tr, "Idle_Talking_Loop", new Vector3(1.8f, 0, 0.6f), 240f);
            if (woman != null) for (int k = 0; k < 3; k++) P(woman.transform, PrimitiveType.Cube, Metal(new Color(0.85f, 0.85f, 0.88f)), new Vector3(0.25f, 0.95f, 0.3f + k * 0.03f), new Vector3(0.02f, 0.03f, 0.22f), default, false);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; stone.Rotate(Vector3.up, 900f * dt, Space.Self);
                for (int s = 0; s < sparks.Count; s++) { float u = Mathf.Repeat(t * 3f + s * 0.1f, 1f); sparks[s].localPosition = new Vector3(0.8f + u * 0.5f, 1.1f - u * u * 0.6f, 0.05f + (s % 3 - 1) * u * 0.2f); sparks[s].localScale = Vector3.one * (0.035f * (1f - u)); }
            };
            v.look = L(v, new Vector3(0.5f, 1f, 0)); v.view = 5f;
        }

        void KoulouriSeller()
        {
            var v = V("G8 the koulouri seller in the morning", 4, 9, () => (H > 6.5f && H < 11f && Dry) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(313); ClearPath(path);
            // a man wheeling his glass-topped cart of sesame rings (a wooden tray on his head in the older ages) along the street, people stopping to buy
            var seller = Walker(v, "Walk_Loop", path, 0.9f, 0.52f);
            var ring = Paint(new Color(0.85f, 0.55f, 0.25f), 0.4f);
            if (seller != null)
            {
                if (era <= 5) { P(seller.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 1.9f, 0), new Vector3(0.8f, 0.04f, 0.8f), default, false); for (int r = 0; r < 10; r++) P(seller.transform, PrimitiveType.Cylinder, ring, new Vector3(Mathf.Cos(r * 0.63f) * 0.28f, 1.95f + (r / 5) * 0.04f, Mathf.Sin(r * 0.63f) * 0.28f), new Vector3(0.14f, 0.015f, 0.14f), default, false); }
                else
                {
                    P(seller.transform, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.88f), 0.4f), new Vector3(0, 0.75f, 0.9f), new Vector3(0.7f, 0.5f, 0.9f));
                    P(seller.transform, PrimitiveType.Cube, Paint(new Color(0.75f, 0.85f, 0.95f), 0.95f), new Vector3(0, 1.1f, 0.9f), new Vector3(0.7f, 0.2f, 0.9f), default, false);
                    for (int r = 0; r < 8; r++) P(seller.transform, PrimitiveType.Cylinder, ring, new Vector3(-0.2f + (r % 4) * 0.13f, 1.02f, 0.65f + (r / 4) * 0.3f), new Vector3(0.12f, 0.015f, 0.12f), default, false);
                    foreach (float s in new[] { -0.35f, 0.35f }) P(seller.transform, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.3f), new Vector3(s, 0.2f, 0.9f), new Vector3(0.35f, 0.03f, 0.35f), new Vector3(0, 0, 90f), false);
                }
            }
            for (int b = 0; b < 3; b++) Walker(v, b == 1 ? "Walk_Loop" : "Idle_Loop", path, 0.9f, 0.52f - 0.004f - b * 0.003f, b == 2);
            if (seller != null) LookAtWalker(v, seller, 1.2f); v.view = 10f;
        }

        void Florist()
        {
            var v = PlaceRetry("G9 the florist's buckets", 6, 10, () => (Day && Wd < 7) || TestAll, 4f, 60f, 4f, 4f, 2f); if (v == null) return;
            Paved(v, 4f); FaceFront(v); var tr = v.go.transform;
            // zinc buckets of flowers out on the pavement in tiers, the florist wrapping a bouquet in paper at a little table, a man waiting
            P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.45f, 0.35f), 0.5f), new Vector3(0, 1.8f, 1.8f), new Vector3(5f, 3.6f, 0.3f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.8f, 0.9f, 0.95f), 0.95f), new Vector3(0, 1.6f, 1.64f), new Vector3(3.6f, 2f, 0.02f), default, false);      // the window
            Color[] fl = { new Color(1.1f, 0.2f, 0.25f), new Color(1.15f, 1.1f, 1.05f), new Color(1.15f, 0.95f, 0.2f), new Color(1.2f, 0.6f, 0.85f), new Color(0.6f, 0.45f, 1.1f), new Color(1.15f, 0.55f, 0.15f) };
            for (int b = 0; b < 12; b++)
            {
                var at = new Vector3(-2f + (b % 6) * 0.75f, (b / 6) * 0.4f, 1f - (b / 6) * 0.55f);
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.77f, 0.8f)), at + new Vector3(0, 0.22f, 0), new Vector3(0.4f, 0.22f, 0.4f));
                P(tr, PrimitiveType.Sphere, Paint(fl[b % fl.Length], 0.3f), at + new Vector3(0, 0.75f, 0), new Vector3(0.55f, 0.45f, 0.55f), default, false);
                P(tr, PrimitiveType.Sphere, LeafMat, at + new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.3f, 0.5f), default, false);
            }
            Table(tr, new Vector3(2.2f, 0, 0), 0.8f, 0.6f, Wood, Wood);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.05f, 0.95f), 0.3f), new Vector3(2.2f, 0.9f, 0), new Vector3(0.3f, 0.15f, 0.3f), default, false);
            P(tr, PrimitiveType.Sphere, Paint(new Color(1.2f, 0.6f, 0.85f), 0.3f), new Vector3(2.2f, 1.05f, 0), new Vector3(0.3f, 0.2f, 0.3f), default, false);
            Person(tr, "Idle_Loop", new Vector3(2.2f, 0, 0.6f), 180f);
            Person(tr, "Idle_Talking_Loop", new Vector3(2.8f, 0, -0.9f), -20f);
            v.look = L(v, new Vector3(0, 0.8f, 0.5f)); v.view = 7f;
        }

        // ------------------------------------------------------------ sick days and healing by age

        void Cupping()
        {
            var v = PlaceRetry("G10 cupping glasses and the herb woman", 2, 6, () => (Winter || Autumn || TestAll) && (Day || Dusk), 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // a room cut open: a man face down on a bed with glass cups on his back, the old woman lighting one with a flame, bunches of herbs drying from a beam, pots and a mortar, the wife watching
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 0), new Vector3(5f, 0.1f, 4f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.5f, 2f), new Vector3(5f, 3f, 0.2f)); P(tr, PrimitiveType.Cube, Whitewash, new Vector3(-2.5f, 1.5f, 0), new Vector3(0.2f, 3f, 4f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.4f, 0.8f), new Vector3(2f, 0.5f, 0.9f)); P(tr, PrimitiveType.Cube, Cloth(new Color(0.8f, 0.7f, 0.55f)), new Vector3(0, 0.7f, 0.8f), new Vector3(2f, 0.1f, 0.9f), default, false);
            // the man lying down (a long body of the skin colour) with the cups on his back
            P(tr, PrimitiveType.Capsule, Paint(new Color(0.85f, 0.62f, 0.48f), 0.4f), new Vector3(0, 0.9f, 0.8f), new Vector3(0.45f, 0.85f, 0.32f), new Vector3(0, 0, 90f));
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.3f, 0.2f, 0.15f), 0.3f), new Vector3(-1f, 0.95f, 0.8f), Vector3.one * 0.28f, default, false);
            var glass = Paint(new Color(0.75f, 0.85f, 0.9f), 0.98f);
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Sphere, glass, new Vector3(-0.4f + (c % 3) * 0.3f, 1.15f, 0.7f + (c / 3) * 0.2f), new Vector3(0.12f, 0.1f, 0.12f), default, false);
            var healer = Person(tr, "Idle_Loop", new Vector3(0.4f, 0.1f, -0.2f), 0f); if (healer != null) Dress(healer, Cloth(new Color(0.12f, 0.12f, 0.14f)), true);
            var flame = GlowMat(new Color(1f, 0.6f, 0.25f), 3f);
            var fl = P(tr, PrimitiveType.Sphere, flame, new Vector3(0.6f, 1.2f, 0.4f), new Vector3(0.05f, 0.09f, 0.05f), default, false).transform;
            for (int h = 0; h < 6; h++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.45f, 0.55f, 0.25f), 0.2f), new Vector3(-1.8f + h * 0.5f, 2.4f, 1.6f), new Vector3(0.15f, 0.25f, 0.15f), default, false);      // herbs drying
            for (int p = 0; p < 4; p++) P(tr, PrimitiveType.Sphere, Clay, new Vector3(-2f + p * 0.35f, 0.25f, 1.6f), new Vector3(0.3f, 0.35f, 0.3f));
            Person(tr, "Idle_FoldArms_Loop", new Vector3(1.9f, 0.1f, 0.2f), 250f);
            float t = 0f; v.tick = dt => { t += dt; fl.localScale = new Vector3(0.05f, 0.08f + Mathf.Sin(t * 14f) * 0.015f, 0.05f); };
            v.look = L(v, new Vector3(0, 1f, 0.6f)); v.view = 7f;
        }

        void Pharmacy()
        {
            var v = PlaceRetry("G11 the pharmacy with its green cross", 5, 10, () => Day || Dusk || TestAll, 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // the shop front with the glowing green cross, the pharmacist in white behind the counter, shelves of little boxes and jars, a queue, a mother with a coughing child
            P(tr, PrimitiveType.Cube, Paint(new Color(1.05f, 1.05f, 1.02f), 0.4f), new Vector3(0, 0.05f, 0.8f), new Vector3(5f, 0.1f, 3.6f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.6f, 2.6f), new Vector3(5f, 3.2f, 0.2f));
            for (int s = 0; s < 3; s++) for (int b = 0; b < 12; b++) P(tr, PrimitiveType.Cube, Paint(b % 3 == 0 ? new Color(1.1f, 1.1f, 1.05f) : Banner[(b + s) % Banner.Length] * 1.15f, 0.5f), new Vector3(-2f + b * 0.35f, 1f + s * 0.5f, 2.42f), new Vector3(0.28f, 0.3f, 0.15f), default, false);
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 0.5f, 1.4f), new Vector3(3.6f, 1f, 0.6f));
            var ph = Person(tr, "Idle_Talking_Loop", new Vector3(0.3f, 0.1f, 2f), 180f); if (ph != null) Dress(ph, Cloth(new Color(1.15f, 1.15f, 1.12f)), false);
            var cross = new GameObject("Cross").transform; cross.SetParent(tr, false); cross.localPosition = new Vector3(2.6f, 2.8f, 1.8f);
            var green = GlowMat(new Color(0.2f, 1f, 0.35f), 2.6f);
            P(cross, PrimitiveType.Cube, green, Vector3.zero, new Vector3(0.1f, 0.8f, 0.26f), default, false); P(cross, PrimitiveType.Cube, green, Vector3.zero, new Vector3(0.1f, 0.26f, 0.8f), default, false);
            for (int q = 0; q < 3; q++) Person(tr, q == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-0.3f + q * 0.1f, 0.1f, 0.6f - q * 0.8f), 0f);
            Person(tr, "Idle_Loop", new Vector3(1.4f, 0.1f, -0.2f), 330f, true);
            float t = 0f; var rends = cross.GetComponentsInChildren<Renderer>();
            v.tick = dt => { t += dt; bool on = ((int)(t * 2f)) % 4 != 3; foreach (var r in rends) if (r != null) r.enabled = on; };      // the cross blinks as they do
            v.look = L(v, new Vector3(0, 1.2f, 1f)); v.view = 8f;
        }

        void FluSeason()
        {
            var v = PlaceRetry("G12 a child in bed with the flu", 4, 10, () => ((Winter || D < 70) && (Day || Dusk)) || TestAll, 4f, 60f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // a bedroom cut open: the child tucked up in bed, a hot-water bottle, the mother on the edge with a bowl of soup, a thermometer; from the age of industry the doctor with his bag
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 0), new Vector3(4.5f, 0.1f, 4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.8f, 0.95f), 0.3f), new Vector3(0, 1.5f, 2f), new Vector3(4.5f, 3f, 0.2f)); P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.8f, 0.95f), 0.3f), new Vector3(-2.25f, 1.5f, 0), new Vector3(0.2f, 3f, 4f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-0.5f, 0.3f, 1f), new Vector3(1f, 0.4f, 1.8f)); P(tr, PrimitiveType.Cube, Wood, new Vector3(-0.5f, 0.6f, 1.88f), new Vector3(1f, 1f, 0.06f));
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.7f, 1f)), new Vector3(-0.5f, 0.58f, 0.85f), new Vector3(1f, 0.18f, 1.4f));      // the blanket
            P(tr, PrimitiveType.Cube, Cloth(new Color(1.15f, 1.15f, 1.1f)), new Vector3(-0.5f, 0.6f, 1.65f), new Vector3(0.8f, 0.12f, 0.35f), default, false);      // the pillow
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.92f, 0.7f, 0.55f), 0.4f), new Vector3(-0.5f, 0.78f, 1.55f), Vector3.one * 0.22f, default, false);      // the child's head on the pillow
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.95f, 0.55f, 0.55f)), new Vector3(-0.5f, 0.92f, 1.58f), new Vector3(0.2f, 0.03f, 0.1f), default, false);      // the cold flannel
            var mum = Person(tr, "Sitting_Idle_Loop", new Vector3(0.25f, 0.1f, 1f), 270f);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.08f, 1f), 0.5f), new Vector3(0.1f, 0.85f, 0.75f), new Vector3(0.2f, 0.05f, 0.2f), default, false);      // the bowl of soup
            Table(tr, new Vector3(1.4f, 0, 1.4f), 0.6f, 0.5f, Wood, Wood);
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cylinder, Paint(b == 0 ? new Color(0.5f, 0.3f, 0.15f) : new Color(1.1f, 1.1f, 1.05f), 0.6f), new Vector3(1.25f + b * 0.15f, 0.88f, 1.4f), new Vector3(0.06f, 0.1f, 0.06f), default, false);
            if (era >= 5) { var doc = Person(tr, "Idle_Talking_Loop", new Vector3(0.6f, 0.1f, -0.3f), 320f); if (doc != null) { Dress(doc, Cloth(new Color(0.15f, 0.15f, 0.18f)), false); P(doc.transform, PrimitiveType.Cube, Paint(new Color(0.15f, 0.08f, 0.05f), 0.6f), new Vector3(0.3f, 0.35f, 0), new Vector3(0.15f, 0.25f, 0.4f), default, false); } }
            P(tr, PrimitiveType.Cube, Paint(new Color(0.7f, 0.85f, 1f), 0.95f), new Vector3(1f, 1.7f, 1.88f), new Vector3(1f, 1f, 0.03f), default, false);      // the window
            for (int f = 0; f < 6; f++) P(tr, PrimitiveType.Sphere, Paint(new Color(1.2f, 1.2f, 1.2f), 0.3f), new Vector3(0.7f + (f % 3) * 0.25f, 1.5f + (f / 3) * 0.3f, 1.86f), Vector3.one * 0.05f, default, false);      // snow on the glass
            v.look = L(v, new Vector3(0, 0.9f, 0.9f)); v.view = 7f;
        }
    }
}
