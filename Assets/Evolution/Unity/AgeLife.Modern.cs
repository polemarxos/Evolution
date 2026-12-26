using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    public partial class AgeLife
    {
        IEnumerable<Action> ModernBuilders()
        {
            // industry and steam
            yield return FactoryStacks; yield return Lamplighter; yield return Barge; yield return PaperBoy; yield return Sweep;
            yield return WashingLines; yield return Telegraph; yield return Steamer; yield return RushCrowd; yield return Pub;
            yield return Skating; yield return Kites; yield return Bandstand; yield return FireEngine; yield return Vendor;
            yield return Balloon; yield return Whistle; yield return CoalCart;
            // modern
            yield return Cinema; yield return Sirens; yield return Joggers; yield return FoodStalls; yield return Concert;
            yield return IceCream; yield return DogWalkers; yield return Pylons; yield return Helicopter; yield return RadioMast;
            yield return Yachts; yield return Motorbikes; yield return SchoolBus; yield return PetrolStation; yield return TowerCrane;
            // information and the near future
            yield return Scooters; yield return Pods; yield return VerticalFarm; yield return Holograms; yield return DataCentre;
            yield return Chargers; yield return DroneShow; yield return GlassTower; yield return AirTaxiPad; yield return Seawall;
            yield return GreenStreet;
        }

        float SafeLevel(Vec2 q) { float l = EvolutionGame.Instance.WorldView.WaterLevelAt(q); return float.IsNaN(l) || float.IsInfinity(l) ? world.HeightAt(q) : l; }
        bool Weekend => Wd >= 5;
        bool Rush => H > 7.3f && H < 9.3f || H > 16.8f && H < 18.8f;
        bool Pandemic { get { foreach (var t in sim.tribes) if (world.minute < t.quietUntil) return true; return false; } }

        // ============================================================ industry and steam (31-50)

        void FactoryStacks()
        {
            var v = Place("31 factory chimneys", 5, 7, () => true, 15f, 70f, 9f); if (v == null) return;
            var tr = v.go.transform; var brick = StructureVisuals.Mat("red_brick", 2f, new Color(0.75f, 0.5f, 0.4f));
            P(tr, PrimitiveType.Cube, brick, new Vector3(0, 4f, 0), new Vector3(16f, 8f, 10f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, M("rusty_metal_02", new Color(0.35f, 0.33f, 0.3f)), new Vector3(-6f + i * 4f, 8.6f, 0), new Vector3(3.8f, 1.2f, 9.6f), new Vector3(0, 0, 18));
            for (int i = 0; i < 3; i++)
            {
                P(tr, PrimitiveType.Cylinder, brick, new Vector3(-5f + i * 5f, 14f, -3f), new Vector3(1.4f, 14f, 1.4f));
                Smoke(tr, new Vector3(-5f + i * 5f, 28.5f, -3f), 7f, 4.5f, new Color(0.2f, 0.19f, 0.18f, 0.7f), 18f, 1.6f);
            }
            for (int i = 0; i < 8; i++) P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.75f, 0.4f) * 0.8f), new Vector3(-7f + i * 2f, 3.5f, 5.02f), new Vector3(1.2f, 2f, 0.02f), default, false);
            v.range = 1200f; v.look = v.at + Vector3.up * 12f; v.view = 45f;
        }

        void Lamplighter()
        {
            var v = Place("32 lamplighter", 5, 6, () => H > 17f && H < 20.5f, 2f, 12f); if (v == null) return;
            var tr = v.go.transform;
            var lamps = new List<Light>();
            for (int i = 0; i < 5; i++)
            {
                var post = new Vector3(i * 9f, 0, 0);
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.12f, 0.13f, 0.12f)), post + new Vector3(0, 1.8f, 0), new Vector3(0.12f, 1.8f, 0.12f));
                P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.8f, 0.5f) * 1.5f), post + new Vector3(0, 3.8f, 0), new Vector3(0.35f, 0.45f, 0.35f), default, false);
                var l = Lamp(tr, post + new Vector3(0, 3.7f, 0), new Color(1f, 0.78f, 0.5f), 12f, 0f); lamps.Add(l);
            }
            var man = Person(tr, "Walk_Loop", Vector3.zero, 90f);
            if (man != null) P(man.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1.8f, 0.3f), new Vector3(0.025f, 1.5f, 0.025f), new Vector3(20, 0, 0));
            float x = -2f, pause = 0f;
            v.tick = dt =>
            {
                if (man == null) return;
                // walks the row, stopping at each post to light it with his pole; all out again when he has gone by
                if (pause > 0f) { pause -= dt; if (pause <= 0f) cv.PlayExtra(man, "Walk_Loop", 0f); return; }
                x += dt * 1.1f; if (x > 40f) { x = -2f; foreach (var l in lamps) l.intensity = 0f; }
                man.transform.localPosition = new Vector3(x, 0, 0.8f);
                for (int i = 0; i < lamps.Count; i++) if (lamps[i].intensity == 0f && x > i * 9f) { lamps[i].intensity = 1.8f; pause = 3f; cv.PlayExtra(man, "Idle_Loop", 0f); }
                if (TestAll) foreach (var l in lamps) l.intensity = 1.8f;
            };
            v.look = v.at + new Vector3(10f, 2.5f, 0); v.view = 16f;
        }

        void Barge()
        {
            if (!In(5, 7) || world.rivers.Count == 0) return;
            // the stretch of river nearest the town, a barge drawn along it
            World.River best = null; int bi = 0; float bd = 400f * 400f;
            foreach (var rv in world.rivers) for (int i = 0; i < rv.path.Count; i++) { float d = Vec2.SqrDist(rv.path[i], centre); if (d < bd) { bd = d; best = rv; bi = i; } }
            if (best == null) return;
            var path = new List<Vector3>();
            for (int i = Mathf.Max(0, bi - 12); i < Mathf.Min(best.path.Count, bi + 12); i++) { float lv = world.RiverLevelAt(best.path[i]); if (float.IsNaN(lv)) lv = world.HeightAt(best.path[i]); path.Add(new Vector3(best.path[i].x, lv + 0.05f, best.path[i].y)); }
            if (path.Count < 3) return;
            var v = V("34 canal barge", 5, 7, () => Day, path[path.Count / 2], 400f); if (v == null) return;
            var boat = new GameObject("Barge"); boat.transform.SetParent(v.go.transform, false);
            P(boat.transform, PrimitiveType.Cube, M("rough_wood", new Color(0.2f, 0.25f, 0.18f)), new Vector3(0, 0.3f, 0), new Vector3(1.9f, 0.8f, 11f));
            P(boat.transform, PrimitiveType.Cube, Paint(new Color(0.6f, 0.15f, 0.12f)), new Vector3(0, 1.0f, -3.8f), new Vector3(1.7f, 1.1f, 2.6f));
            P(boat.transform, PrimitiveType.Cylinder, Metal(new Color(0.15f, 0.15f, 0.15f)), new Vector3(0.5f, 1.9f, -3.5f), new Vector3(0.15f, 0.4f, 0.15f));
            for (int i = 0; i < 3; i++) P(boat.transform, PrimitiveType.Sphere, M("clay_plaster", new Color(0.1f, 0.1f, 0.1f)), new Vector3(0, 0.8f, -0.5f + i * 2.4f), new Vector3(1.5f, 0.6f, 2.0f));
            Person(boat.transform, "Idle_Loop", new Vector3(0, 0.7f, -5.2f), 0f);
            Walk(boat, path, 1.0f, 0f, 0.5f);
            v.view = 16f;
        }

        void PaperBoy()
        {
            var v = Place("35 newspaper boy", 5, 7, () => H > 6.5f && H < 11f, 2f, 10f); if (v == null) return;
            var tr = v.go.transform;
            var b = Person(tr, "Idle_Talking_Loop", Vector3.zero, 0f, true);
            if (b != null)
            {
                P(b.transform, PrimitiveType.Cube, Cloth(new Color(0.5f, 0.4f, 0.28f)), new Vector3(0.18f, 0.55f, 0), new Vector3(0.12f, 0.35f, 0.35f));
                P(b.transform, PrimitiveType.Cube, Paint(new Color(0.88f, 0.86f, 0.8f), 0.1f), new Vector3(-0.1f, 0.75f, 0.25f), new Vector3(0.3f, 0.02f, 0.22f), new Vector3(-40, 0, 0));
            }
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.9f, 0.88f, 0.82f)), new Vector3(0.6f, 0.2f, 0), new Vector3(0.45f, 0.4f, 0.35f));
            Person(tr, "Idle_Loop", new Vector3(-0.3f, 0, 1.2f), 180f);
            float next = 1f;
            v.tick = dt => { next -= dt; if (next > 0f || TestAll) return; next = 6f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Crowd(), v.at + Vector3.up * 1.2f, 0.3f, 1.6f, 30f); };
            v.view = 6f;
        }

        void Sweep()
        {
            var v = Place("36 chimney sweep", 5, 6, () => Day, 2f, 14f); if (v == null) return;
            var s = Person(v.go.transform, "Walk_Carry_Loop", Vector3.zero, 0f); if (s == null) return;
            s.transform.SetParent(v.go.transform, true);
            var soot = M("clay_plaster", new Color(0.06f, 0.06f, 0.06f));
            P(s.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1.6f, 0), new Vector3(0.025f, 1.3f, 0.025f), new Vector3(0, 0, 10));
            P(s.transform, PrimitiveType.Sphere, soot, new Vector3(0.53f, 2.9f, 0), new Vector3(0.5f, 0.5f, 0.5f));
            P(s.transform, PrimitiveType.Cylinder, soot, new Vector3(0, 1.85f, 0), new Vector3(0.28f, 0.12f, 0.28f));      // top hat
            P(s.transform, PrimitiveType.Cylinder, soot, new Vector3(0, 1.75f, 0), new Vector3(0.4f, 0.01f, 0.4f));
            Walk(s, Street(15), 1.0f, Lane, 0.2f);
            v.range = 300f;
        }

        void WashingLines()
        {
            var v = Place("37 washing lines", 5, 9, () => Day && Dry && !Winter, 2f, 18f, 4f); if (v == null) return;
            var tr = v.go.transform;
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 3f, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f));
            P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.9f, 0.9f, 0.88f)), new Vector3(0, 2.1f, 0), new Vector3(0.01f, 3f, 0.01f), new Vector3(0, 0, 90), false);
            Color[] cols = { Color.white, new Color(0.75f, 0.2f, 0.2f), new Color(0.3f, 0.45f, 0.75f), new Color(0.95f, 0.9f, 0.6f), new Color(0.9f, 0.9f, 0.92f), new Color(0.4f, 0.6f, 0.4f) };
            var sheets = new List<Transform>();
            for (int i = 0; i < 6; i++)
            {
                var hinge = new GameObject("Peg").transform; hinge.SetParent(tr, false); hinge.localPosition = new Vector3(-2.5f + i * 1.0f, 2.1f, 0);
                bool big = i % 3 == 0;
                P(hinge, PrimitiveType.Cube, Cloth(cols[i]), new Vector3(0, big ? -0.55f : -0.32f, 0), new Vector3(big ? 0.9f : 0.5f, big ? 1.1f : 0.62f, 0.01f), default, false);
                sheets.Add(hinge);
            }
            float tt = 0f;
            v.tick = dt => { tt += dt; for (int i = 0; i < sheets.Count; i++) sheets[i].localRotation = Quaternion.Euler(Mathf.Sin(tt * 2.2f + i) * 14f * (0.4f + world.wind), 0, 0); };
            v.view = 9f;
        }

        void Telegraph()
        {
            if (!In(6, 8)) return;
            // a line of poles along the road out of town, wires sagging between them
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            var dir = new Vec2(Mathf.Cos(a), Mathf.Sin(a)); var from = centre + dir * (townR + 6f);
            var v = V("38 telegraph poles", 6, 8, () => true, G(from + dir * 40f), 900f); if (v == null) return;
            var side = new Vec2(-dir.y, dir.x);
            Vector3? last = null; var wood = M("rough_wood", new Color(0.42f, 0.32f, 0.22f));
            for (int i = 0; i < 14; i++)
            {
                var q = from + dir * (i * 30f) + side * 4f;
                if (!world.IsWalkable(q)) break;
                var bottom = G(q) - v.at;
                P(v.go.transform, PrimitiveType.Cylinder, wood, bottom + new Vector3(0, 4.5f, 0), new Vector3(0.22f, 4.5f, 0.22f));
                P(v.go.transform, PrimitiveType.Cube, wood, bottom + new Vector3(0, 8.4f, 0), new Vector3(side.x * 1.6f + 0.1f, 0.1f, side.y * 1.6f + 0.1f));
                var top = bottom + new Vector3(0, 8.5f, 0);
                if (last.HasValue) for (int w = -1; w <= 1; w += 2) Wire(v.go.transform, last.Value + new Vector3(side.x, 0, side.y) * 0.7f * w, top + new Vector3(side.x, 0, side.y) * 0.7f * w, 0.6f);
                last = top;
            }
            v.look = v.at + Vector3.up * 6f; v.view = 30f;
        }
        void Wire(Transform parent, Vector3 a, Vector3 b, float sag, int segs = 8)
        {
            var m = Paint(new Color(0.08f, 0.08f, 0.08f));
            Vector3 Pt(float u) => Vector3.Lerp(a, b, u) - Vector3.up * sag * 4f * u * (1f - u);
            for (int i = 0; i < segs; i++)
            {
                Vector3 p0 = Pt(i / (float)segs), p1 = Pt((i + 1) / (float)segs);
                var g = P(parent, PrimitiveType.Cube, m, (p0 + p1) * 0.5f, new Vector3(0.025f, 0.025f, (p1 - p0).magnitude), default, false);
                g.transform.localRotation = Quaternion.LookRotation(p1 - p0);
            }
        }

        void Steamer()
        {
            if (!In(5, 7)) return;
            Vec2 sea = default; bool found = false;
            for (int i = 0; i < 300 && !found; i++) { float a = i * 0.47f, r = 150f + i * 3f; var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (world.BiomeAt(q) == Biome.DeepSea) { sea = q; found = true; } }
            if (!found) return;
            var v = V("39 steamship smoke", 5, 7, () => true, new Vector3(sea.x, Sea, sea.y), 2000f); if (v == null) return;
            var ship = new GameObject("Steamer"); ship.transform.SetParent(v.go.transform, false);
            var hull = Paint(new Color(0.1f, 0.1f, 0.11f));
            P(ship.transform, PrimitiveType.Cube, hull, new Vector3(0, 1.5f, 0), new Vector3(9f, 4f, 60f));
            P(ship.transform, PrimitiveType.Cube, Paint(new Color(0.9f, 0.88f, 0.82f)), new Vector3(0, 5f, -4f), new Vector3(7f, 3f, 24f));
            for (int i = 0; i < 2; i++)
            {
                P(ship.transform, PrimitiveType.Cylinder, Paint(new Color(0.75f, 0.2f, 0.1f)), new Vector3(0, 9f, -10f + i * 10f), new Vector3(2.4f, 3f, 2.4f));
                Smoke(ship.transform, new Vector3(0, 12.5f, -10f + i * 10f), 9f, 4f, new Color(0.15f, 0.14f, 0.13f, 0.75f), 20f, 2f);
            }
            var c = ship.AddComponent<Circler>(); c.centre = v.at - Vector3.up * 0.5f; c.radius = 260f; c.speed = 6f;
            v.view = 90f; v.look = v.at + Vector3.up * 8f;
        }

        void RushCrowd()
        {
            var v = V("40 rush hour crowd", 5, 9, () => Rush && !Weekend, G(centre)); if (v == null) return;
            for (int i = 0; i < 14; i++)
            {
                var p = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f); if (p == null) break;
                p.transform.SetParent(v.go.transform, true);
                if (era >= 7 && i % 3 == 0) P(p.transform, PrimitiveType.Cube, Cloth(new Color(0.15f, 0.12f, 0.1f)), new Vector3(0.3f, 0.85f, 0), new Vector3(0.08f, 0.3f, 0.4f));      // a briefcase
                Walk(p, Street(i), 1.45f, Lane + (i % 2) * 0.5f, (float)rnd.NextDouble());
                p.GetComponent<Driver>().walker = true;
            }
            v.range = 500f;
        }

        void Pub()
        {
            var v = Place("41 pub at night", 5, 8, () => H > 18.5f || H < 0.5f, 2f, 14f, 5f); if (v == null) return;
            var tr = v.go.transform; var brick = StructureVisuals.Mat("red_brick", 2f, new Color(0.7f, 0.45f, 0.35f));
            P(tr, PrimitiveType.Cube, brick, new Vector3(0, 3f, -2f), new Vector3(8f, 6f, 5f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.08f, 0.2f, 0.12f)), new Vector3(0, 1.6f, 0.52f), new Vector3(7.6f, 3.2f, 0.1f));
            for (int i = 0; i < 2; i++) P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.72f, 0.38f) * 1.6f), new Vector3(-2.2f + i * 4.4f, 1.6f, 0.58f), new Vector3(2.4f, 1.8f, 0.02f), default, false);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.7f, 0.3f), 0.6f), new Vector3(0, 3.6f, 0.6f), new Vector3(5f, 0.6f, 0.04f));
            Lamp(tr, new Vector3(0, 2f, 2f), new Color(1f, 0.7f, 0.4f), 10f, 1.6f);
            for (int i = 0; i < 5; i++) Person(tr, "Idle_Talking_Loop", new Vector3(-2.5f + i * 1.2f, 0, 1.8f + (i % 2) * 0.7f), 180f + (i - 2) * 25f);
            v.look = v.at + Vector3.up * 1.8f; v.view = 10f;
        }

        void Skating()
        {
            if (!In(5, 9)) return;
            Vec2 at = default; bool found = false; float bd = 400f * 400f;
            for (int i = 0; i < 1200; i++) { float a = i * 0.41f, r = 15f + i * 0.3f; var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (world.BiomeAt(q) == Biome.Pond) { float d = Vec2.SqrDist(q, centre); if (d < bd) { bd = d; at = q; found = true; } } }
            if (!found) return;
            var v = V("43 skating on the frozen pond", 5, 9, () => Temp < -2f, new Vector3(at.x, SafeLevel(at) + 0.02f, at.y)); if (v == null) return;
            var ring = new GameObject("Skaters").transform; ring.SetParent(v.go.transform, false);
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f; Person(ring, i % 2 == 0 ? "Idle_Loop" : "Walk_Formal_Loop", new Vector3(Mathf.Cos(a) * (3f + i % 2), 0, Mathf.Sin(a) * (3f + i % 2)), -a * Mathf.Rad2Deg, i == 3); }
            P(v.go.transform, PrimitiveType.Cylinder, M("clay_plaster", new Color(0.82f, 0.9f, 0.96f), 0.9f), new Vector3(0, -0.01f, 0), new Vector3(9f, 0.01f, 9f), default, false);
            v.tick = dt => ring.Rotate(0, 14f * dt, 0);
            v.view = 11f;
        }

        void Kites()
        {
            var v = Place("44 kites in the park", 5, 10, () => Day && Dry && (world.wind > 0.3f || Spring) , 6f, 40f, 5f); if (v == null) return;
            var tr = v.go.transform;
            var kites = new List<(Transform k, Vector3 hand)>();
            Color[] cols = { new Color(0.9f, 0.15f, 0.15f), new Color(0.95f, 0.8f, 0.15f), new Color(0.2f, 0.45f, 0.9f) };
            for (int i = 0; i < 3; i++)
            {
                var hand = new Vector3(i * 4f - 4f, 1.1f, 0);
                Person(tr, "Idle_Loop", hand - new Vector3(0, 1.1f, 0), world.windDir * Mathf.Rad2Deg + 180f, i != 1);
                var k = new GameObject("Kite").transform; k.SetParent(tr, false);
                P(k, PrimitiveType.Cube, Cloth(cols[i]), Vector3.zero, new Vector3(0.7f, 0.9f, 0.01f), new Vector3(0, 0, 45), false);
                for (int t = 0; t < 4; t++) P(k, PrimitiveType.Cube, Cloth(cols[(i + 1) % 3]), new Vector3(0, -0.6f - t * 0.25f, 0), new Vector3(0.1f, 0.06f, 0.01f), default, false);
                kites.Add((k, hand));
            }
            var lines = new List<Transform>();
            for (int i = 0; i < kites.Count; i++) lines.Add(P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.9f)), Vector3.zero, Vector3.one * 0.012f, default, false).transform);
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                var down = new Vector3(Mathf.Cos(world.windDir), 0, Mathf.Sin(world.windDir));
                for (int i = 0; i < kites.Count; i++)
                {
                    var p = kites[i].hand + down * (14f + i * 3f) + Vector3.up * (12f + i * 2f + Mathf.Sin(tt * 0.9f + i) * 1.5f) + new Vector3(Mathf.Sin(tt * 0.6f + i * 2f), 0, Mathf.Cos(tt * 0.5f + i)) * 1.5f;
                    kites[i].k.localPosition = p; kites[i].k.localRotation = Quaternion.LookRotation(-down) * Quaternion.Euler(-35f, 0, Mathf.Sin(tt * 1.7f + i) * 15f);
                    lines[i].localPosition = (p + kites[i].hand) * 0.5f;
                    lines[i].localScale = new Vector3(0.012f, 0.012f, (p - kites[i].hand).magnitude);
                    lines[i].localRotation = Quaternion.LookRotation(p - kites[i].hand);
                }
            };
            v.look = v.at + Vector3.up * 6f; v.view = 18f;
        }

        void Bandstand()
        {
            var v = Place("45 brass band in the bandstand", 5, 7, () => Weekend && H > 13f && H < 17.5f && Dry, 6f, 40f, 6f); if (v == null) return;
            var tr = v.go.transform; var iron = Paint(new Color(0.15f, 0.3f, 0.22f), 0.4f);
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.4f, 0), new Vector3(7f, 0.4f, 7f));
            for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; P(tr, PrimitiveType.Cylinder, iron, new Vector3(Mathf.Cos(a) * 3.2f, 2.2f, Mathf.Sin(a) * 3.2f), new Vector3(0.12f, 1.8f, 0.12f)); }
            P(tr, PrimitiveType.Cylinder, iron, new Vector3(0, 4.1f, 0), new Vector3(7.4f, 0.15f, 7.4f));
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.75f, 0.2f, 0.15f), 0.3f), new Vector3(0, 4.3f, 0), new Vector3(7.2f, 2.2f, 7.2f));
            var brass = Metal(new Color(0.9f, 0.7f, 0.3f));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var m = Person(tr, "Idle_Loop", new Vector3(Mathf.Cos(a) * 1.8f, 0.8f, Mathf.Sin(a) * 1.8f), -a * Mathf.Rad2Deg - 90f);
                if (m != null) P(m.transform, PrimitiveType.Cylinder, brass, new Vector3(0, 1.4f, 0.3f), new Vector3(0.18f, 0.25f, 0.18f), new Vector3(80, 0, 0));
            }
            for (int i = 0; i < 8; i++) { float a = i * 0.5f + 3.4f; Person(tr, i % 2 == 0 ? "Sitting_Idle_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(a) * 8f, 0, Mathf.Sin(a) * 8f), Yaw(new Vector3(Mathf.Cos(a) * 8f, 0, Mathf.Sin(a) * 8f), Vector3.zero), i == 5); }
            float next = 0f;
            v.tick = dt => { next -= dt; if (next > 0f || TestAll) return; next = 2.2f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Bell(), v.at + Vector3.up * 2f, 0.18f, 0.5f + (float)rnd.NextDouble() * 0.3f, 60f); };
            v.look = v.at + Vector3.up * 2f; v.view = 16f;
        }

        void FireEngine()
        {
            var v = Place("46 horse-drawn fire engine", 5, 6, () => world.Day % 11 == 4 && Day, 2f, 12f); if (v == null || cv == null) return;
            var team = new GameObject("FireEngine"); team.transform.SetParent(v.go.transform, false);
            for (int s = -1; s <= 1; s += 2) { var h = new GameObject("H").transform; h.SetParent(team.transform, false); h.localPosition = new Vector3(s * 0.7f, 0, 0); var st = cv.MakeSteed(h, 30 + s); if (st != null) st.Play("Gallop", 0.8f); }
            var cart = new GameObject("Engine").transform; cart.SetParent(team.transform, false); cart.localPosition = new Vector3(0, 0, -3.6f);
            var red = Paint(new Color(0.75f, 0.1f, 0.08f), 0.6f); var brass = Metal(new Color(0.9f, 0.7f, 0.3f));
            P(cart, PrimitiveType.Cube, red, new Vector3(0, 1.1f, 0), new Vector3(1.6f, 0.5f, 3.2f));
            P(cart, PrimitiveType.Cylinder, brass, new Vector3(0, 1.9f, -0.8f), new Vector3(0.7f, 0.6f, 0.7f));
            P(cart, PrimitiveType.Cylinder, brass, new Vector3(0, 2.7f, -0.8f), new Vector3(0.2f, 0.25f, 0.2f));
            Smoke(cart, new Vector3(0, 3f, -0.8f), 6f, 0.8f, new Color(0.3f, 0.3f, 0.3f, 0.6f), 3f, 1f);
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) P(cart, PrimitiveType.Cylinder, red, new Vector3(s * 0.9f, 0.6f, f * 1.1f), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90));
            for (int i = 0; i < 2; i++) Person(cart, "Sitting_Idle_Loop", new Vector3(-0.4f + i * 0.8f, 1.35f, 1.2f), 0f);
            Walk(team, Street(17), 6f, Lane, 0.1f);
            float next = 0f;
            v.tick = dt => { next -= dt; if (next > 0f || TestAll) return; next = 1.2f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Bell(), team.transform.position + Vector3.up * 2f, 0.35f, 2.2f, 120f); };
            v.range = 400f;
        }

        void Vendor()
        {
            var v = Place("47 street vendor's cart", 5, 8, () => H > 9f && H < 19f && Dry, 2f, 12f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.9f, 0), new Vector3(1.6f, 0.08f, 1.0f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.85f, 0.45f, 0), new Vector3(0.9f, 0.04f, 0.9f), new Vector3(0, 0, 90));
            Color[] fruit = { new Color(0.85f, 0.2f, 0.12f), new Color(0.95f, 0.6f, 0.1f), new Color(0.45f, 0.7f, 0.2f) };
            for (int i = 0; i < 12; i++) P(tr, PrimitiveType.Sphere, Paint(fruit[i % 3], 0.4f), new Vector3(-0.6f + (i % 4) * 0.4f, 1.02f, -0.3f + (i / 4) * 0.3f), Vector3.one * 0.14f);
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.85f, 0.85f, 0.8f)), new Vector3(0, 2.0f, 0), new Vector3(1.9f, 0.04f, 1.3f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.75f, 1.45f, 0.45f), new Vector3(0.03f, 0.55f, 0.03f));
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0, 1.0f), 180f);
            Person(tr, "Idle_Loop", new Vector3(0.2f, 0, -1.1f), 0f);
            v.view = 7f;
        }

        void Balloon()
        {
            var v = Place("48 hot-air balloon", 5, 8, () => (Weekend || world.Day % 10 == 5) && H > 7f && H < 11f && world.wind < 0.5f && Dry, 30f, 90f, 6f); if (v == null) return;
            var b = new GameObject("Balloon").transform; b.SetParent(v.go.transform, false);
            P(b, PrimitiveType.Sphere, Cloth(new Color(0.85f, 0.2f, 0.15f)), new Vector3(0, 14f, 0), new Vector3(11f, 13f, 11f));
            P(b, PrimitiveType.Sphere, Cloth(new Color(0.95f, 0.8f, 0.2f)), new Vector3(0, 14f, 0), new Vector3(11.1f, 4f, 11.1f));
            P(b, PrimitiveType.Cube, Withy, new Vector3(0, 1.5f, 0), new Vector3(1.4f, 1.1f, 1.4f));
            for (int i = 0; i < 4; i++) P(b, PrimitiveType.Cylinder, Cloth(new Color(0.4f, 0.35f, 0.3f)), new Vector3((i % 2 - 0.5f) * 1.6f, 4.8f, (i / 2 - 0.5f) * 1.6f), new Vector3(0.02f, 3f, 0.02f), default, false);
            Person(b, "Idle_Loop", new Vector3(0, 1.0f, 0), 0f);
            Fire(b, new Vector3(0, 3.2f, 0), 0.5f);
            float tt = 0f;
            v.tick = dt => { tt += dt; float u = Mathf.PingPong(tt * 0.01f, 1f); b.localPosition = new Vector3(u * 40f, u * 90f, u * 25f); };
            v.look = v.at + Vector3.up * 12f; v.view = 30f; v.range = 1500f;
        }

        void Whistle()
        {
            var v = V("49 factory whistle", 5, 7, () => true, G(centre)); if (v == null) return;
            int last = -1;
            v.tick = dt =>
            {
                int hh = Mathf.FloorToInt(H);
                if ((hh == 6 || hh == 14 || hh == 22) && hh != last && world.HourOfDay - hh < 0.1f) { last = hh; AudioManager.Instance?.PlaySynthAt(SfxSynth.ShipHorn(), v.at + Vector3.up * 20f, 0.7f, 1.6f, 800f); }
            };
        }

        void CoalCart()
        {
            var v = Place("50 coal cart", 5, 6, () => Day, 2f, 12f); if (v == null || cv == null) return;
            var team = new GameObject("Coal"); team.transform.SetParent(v.go.transform, false);
            var hs = cv.MakeSteed(team.transform, 18); if (hs != null) hs.Play("Walk", 0.6f);
            var cart = new GameObject("Cart").transform; cart.SetParent(team.transform, false); cart.localPosition = new Vector3(0, 0, -2.8f);
            P(cart, PrimitiveType.Cube, Planks, new Vector3(0, 1.0f, 0), new Vector3(1.6f, 0.6f, 2.4f));
            for (int i = 0; i < 6; i++) P(cart, PrimitiveType.Sphere, M("clay_plaster", new Color(0.1f, 0.1f, 0.1f), 0.35f), new Vector3(-0.4f + (i % 2) * 0.8f, 1.45f, -0.8f + (i / 2) * 0.8f), new Vector3(0.6f, 0.4f, 0.6f));
            for (int s = -1; s <= 1; s += 2) P(cart, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.9f, 0.6f, 0), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90));
            var man = Person(cart, "Walk_Loop", new Vector3(1.2f, 0, 1.8f), 0f);
            if (man != null) P(man.transform, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.18f, 0.16f)), new Vector3(0, 1.55f, -0.15f), new Vector3(0.5f, 0.3f, 0.3f));
            Walk(team, Street(19), 0.9f, Lane, 0.7f);
            v.range = 300f;
        }

        // ============================================================ modern (51-70)

        void Cinema()
        {
            var v = Place("54 cinema front", 7, 9, () => H > 17.5f || H < 1f, 2f, 14f, 6f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.82f, 0.75f), 0.2f), new Vector3(0, 5f, -4f), new Vector3(14f, 10f, 8f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.12f, 0.1f, 0.1f)), new Vector3(0, 4.2f, 0.4f), new Vector3(10f, 1.6f, 1.4f));      // the canopy
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.95f, 0.8f) * 2f), new Vector3(0, 4.2f, 1.12f), new Vector3(9.6f, 1.2f, 0.04f), default, false);
            var bulbs = new List<Renderer>();
            for (int i = 0; i < 24; i++) bulbs.Add(P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.8f, 0.4f) * 3f), new Vector3(-4.8f + i * 0.42f, 5.05f, 1.15f), Vector3.one * 0.12f, default, false).GetComponent<Renderer>());
            P(tr, PrimitiveType.Cube, Glow(new Color(0.9f, 0.15f, 0.2f) * 2.5f), new Vector3(0, 8f, 0.05f), new Vector3(1.4f, 4.5f, 0.3f), default, false);      // the vertical sign
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.85f, 0.6f) * 1.2f), new Vector3(0, 1.6f, 0.02f), new Vector3(6f, 3f, 0.05f), default, false);
            Lamp(tr, new Vector3(0, 3.5f, 3f), new Color(1f, 0.9f, 0.75f), 14f, 2f);
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-3f + i * 1.2f, 0, 2.2f + (i % 3) * 0.6f), 180f + (i - 3) * 20f);
            float tt = 0f;
            v.tick = dt => { tt += dt; int k = (int)(tt * 6f); for (int i = 0; i < bulbs.Count; i++) bulbs[i].enabled = (i + k) % 3 != 0; };
            v.look = v.at + Vector3.up * 3f; v.view = 14f;
        }

        void Sirens()
        {
            var v = V("55 ambulance and police lights", 7, 10, () => Pandemic || world.Day % 3 == 0 && (H > 13f && H < 14f || H > 21f && H < 22f), G(centre), 500f); if (v == null) return;
            for (int i = 0; i < 2; i++)
            {
                var car = new GameObject(i == 0 ? "Ambulance" : "Police"); car.transform.SetParent(v.go.transform, false);
                var body = Paint(i == 0 ? new Color(0.95f, 0.95f, 0.92f) : new Color(0.12f, 0.15f, 0.3f), 0.7f);
                P(car.transform, PrimitiveType.Cube, body, new Vector3(0, 1.0f, 0), new Vector3(2.0f, i == 0 ? 2.2f : 1.0f, i == 0 ? 5.5f : 4.5f));
                if (i == 1) P(car.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.12f), 0.9f), new Vector3(0, 1.75f, -0.3f), new Vector3(1.8f, 0.6f, 2.4f));
                if (i == 0) P(car.transform, PrimitiveType.Cube, Paint(new Color(0.85f, 0.15f, 0.1f)), new Vector3(0, 1.2f, 0), new Vector3(2.02f, 0.25f, 5.52f));
                for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) P(car.transform, PrimitiveType.Cylinder, Paint(new Color(0.05f, 0.05f, 0.05f)), new Vector3(s * 0.95f, 0.38f, f * 1.6f), new Vector3(0.7f, 0.12f, 0.7f), new Vector3(0, 0, 90));
                float top = i == 0 ? 2.15f : 2.1f;
                var bl = P(car.transform, PrimitiveType.Cube, Glow(new Color(0.2f, 0.4f, 1f) * 4f), new Vector3(-0.4f, top, 0.8f), new Vector3(0.6f, 0.15f, 0.25f), default, false).GetComponent<Renderer>();
                var rd = P(car.transform, PrimitiveType.Cube, Glow(i == 0 ? new Color(0.2f, 0.4f, 1f) * 4f : new Color(1f, 0.1f, 0.1f) * 4f), new Vector3(0.4f, top, 0.8f), new Vector3(0.6f, 0.15f, 0.25f), default, false).GetComponent<Renderer>();
                var la = Lamp(car.transform, new Vector3(0, top + 0.3f, 0.8f), new Color(0.3f, 0.45f, 1f), 18f, 3f);
                Walk(car, Street(21 + i), 13f, roadW * 0.25f, 0.3f + i * 0.2f);
                float tt = i * 0.17f;
                v.tick += dt => { tt += dt; bool a = (int)(tt * 6f) % 2 == 0; bl.enabled = a; rd.enabled = !a; la.color = a ? new Color(0.3f, 0.45f, 1f) : (i == 0 ? new Color(0.3f, 0.45f, 1f) : new Color(1f, 0.2f, 0.2f)); la.intensity = a ? 3f : 1.5f; };
            }
        }

        void Joggers()
        {
            var v = V("56 joggers", 7, 10, () => H > 6f && H < 8.5f || H > 18f && H < 20f, G(centre), 500f); if (v == null) return;
            for (int i = 0; i < 6; i++)
            {
                var p = Person(v.go.transform, "Jog_Fwd_Loop", Vector3.zero, 0f); if (p == null) break;
                p.transform.SetParent(v.go.transform, true);
                Walk(p, Street(30 + i * 3), 3.2f, Lane + 0.3f, (float)rnd.NextDouble());
            }
        }

        void FoodStalls()
        {
            var v = Place("59 street food stalls", 7, 10, () => H > 17f && H < 23.5f, 2f, 14f, 5f); if (v == null) return;
            var tr = v.go.transform;
            Color[] awn = { new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.75f, 0.2f), new Color(0.2f, 0.55f, 0.4f) };
            for (int i = 0; i < 3; i++)
            {
                var s = new Vector3(i * 3.4f - 3.4f, 0, 0);
                P(tr, PrimitiveType.Cube, Metal(new Color(0.75f, 0.76f, 0.78f)), s + new Vector3(0, 0.5f, 0), new Vector3(2.6f, 1.0f, 1.4f));
                P(tr, PrimitiveType.Cube, Cloth(awn[i]), s + new Vector3(0, 2.4f, 0.2f), new Vector3(2.9f, 0.06f, 1.9f), new Vector3(-8, 0, 0));
                for (int k = -1; k <= 1; k += 2) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.6f)), s + new Vector3(k * 1.3f, 1.7f, -0.6f), new Vector3(0.04f, 0.7f, 0.04f));
                for (int k = 0; k < 5; k++) P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.85f, 0.55f) * 2.5f), s + new Vector3(-1.2f + k * 0.6f, 2.25f, 1.1f), Vector3.one * 0.1f, default, false);
                Smoke(tr, s + new Vector3(0, 1.2f, 0), 4f, 0.7f, new Color(0.85f, 0.85f, 0.85f, 0.35f), 3f, 0.8f);
                Person(tr, "Idle_Loop", s + new Vector3(0, 0, -1.2f), 0f);
                Person(tr, "Idle_Talking_Loop", s + new Vector3(0.3f, 0, 1.4f), 180f, i == 1);
            }
            Lamp(tr, new Vector3(0, 2.2f, 1.6f), new Color(1f, 0.8f, 0.55f), 12f, 2f);
            v.look = v.at + Vector3.up * 1.5f; v.view = 11f;
        }

        void Concert()
        {
            var v = Place("60 open-air concert", 7, 11, () => Weekend && Summer && (H > 20f || H < 0.5f), 20f, 70f, 12f); if (v == null) return;
            var tr = v.go.transform; var black = Paint(new Color(0.06f, 0.06f, 0.07f));
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 0.8f, 0), new Vector3(14f, 1.6f, 7f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cube, black, new Vector3(s * 7f, 5f, 0), new Vector3(0.4f, 10f, 0.4f));
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 10f, 0), new Vector3(14.4f, 0.6f, 1f));
            P(tr, PrimitiveType.Cube, Glow(new Color(0.3f, 0.5f, 1f) * 1.5f), new Vector3(0, 6f, -3.4f), new Vector3(12f, 6f, 0.1f), default, false);
            var spots = new List<Light>();
            Color[] cols = { new Color(1f, 0.2f, 0.4f), new Color(0.3f, 0.5f, 1f), new Color(0.9f, 0.8f, 0.2f), new Color(0.3f, 1f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                var l = new GameObject("Spot").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(-5f + i * 3.3f, 9.6f, 0.5f);
                l.type = LightType.Spot; l.spotAngle = 30f; l.range = 40f; l.intensity = 6f; l.color = cols[i]; l.shadows = LightShadows.None; spots.Add(l);
            }
            for (int i = 0; i < 3; i++) Person(tr, "Dance_Loop", new Vector3(-3f + i * 3f, 1.6f, 0.5f), 180f);
            var crowd = new GameObject("Crowd").transform; crowd.SetParent(tr, false);
            for (int i = 0; i < 22; i++) Person(crowd, i % 3 == 0 ? "Idle_Loop" : "Dance_Loop", new Vector3(-8f + (i % 6) * 3.2f + (float)rnd.NextDouble(), 0, 7f + (i / 6) * 2.4f), 0f);
            float tt = 0f;
            v.tick = dt => { tt += dt; for (int i = 0; i < spots.Count; i++) spots[i].transform.localRotation = Quaternion.Euler(60f + Mathf.Sin(tt * 1.3f + i) * 25f, 180f + Mathf.Sin(tt * 0.9f + i * 2f) * 40f, 0); };
            v.look = v.at + Vector3.up * 4f; v.view = 30f;
        }

        void IceCream()
        {
            var v = Place("61 ice-cream van", 7, 8, () => Summer && H > 12f && H < 18f && Dry, 2f, 14f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.96f, 0.95f, 0.9f), 0.7f), new Vector3(0, 1.4f, 0), new Vector3(2.2f, 2.4f, 5.4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.6f, 0.75f), 0.6f), new Vector3(0, 0.7f, 0), new Vector3(2.22f, 0.5f, 5.42f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.12f), 0.9f), new Vector3(1.11f, 1.8f, 0.4f), new Vector3(0.02f, 1f, 2.4f));
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.9f, 0.75f, 0.45f)), new Vector3(0, 3.2f, 1.6f), new Vector3(0.5f, 0.9f, 0.5f));
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.05f, 0.05f, 0.05f)), new Vector3(s * 1.05f, 0.38f, f * 1.8f), new Vector3(0.7f, 0.12f, 0.7f), new Vector3(0, 0, 90));
            for (int i = 0; i < 4; i++) Person(tr, "Idle_Loop", new Vector3(2.2f + (i % 2) * 0.3f, 0, 1.2f - i * 0.9f), 270f, i != 2);
            float next = 0f;
            v.tick = dt => { next -= dt; if (next > 0f || TestAll) return; next = 20f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Bell(), v.at + Vector3.up * 2f, 0.25f, 2.6f, 80f); };
            v.view = 9f;
        }

        void DogWalkers()
        {
            var v = V("62 dog walkers", 6, 10, () => H > 6.5f && H < 9f || H > 17f && H < 21f, G(centre), 500f); if (v == null) return;
            AnimalMeshes();
            for (int i = 0; i < 4; i++)
            {
                var grp = new GameObject("Walker"); grp.transform.SetParent(v.go.transform, false);
                Person(grp.transform, "Walk_Loop", Vector3.zero, 0f);
                var d = Mesh(grp.transform, dog, VC, new Vector3(0.6f, 0, 1.4f), 0f, 0.8f + i * 0.1f).transform;
                Wire(grp.transform, new Vector3(0.3f, 0.95f, 0.2f), new Vector3(0.6f, 0.45f, 1.7f), 0.05f, 3);
                Walk(grp, Street(40 + i * 2), 1.2f, Lane, (float)rnd.NextDouble());
                float tt = i;
                v.tick += dt => { tt += dt; d.localPosition = new Vector3(0.6f, Mathf.Abs(Mathf.Sin(tt * 9f)) * 0.04f, 1.4f); };
            }
        }

        void Pylons()
        {
            if (!In(6, 9)) return;
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f; var dir = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
            var v = V("63 power pylons", 6, 9, () => true, G(centre + dir * (townR + 120f)), 2000f); if (v == null) return;
            var side = new Vec2(-dir.y, dir.x); var steel = Metal(new Color(0.55f, 0.56f, 0.58f));
            Vector3? last = null;
            for (int i = 0; i < 8; i++)
            {
                var q = centre + dir * (townR + 40f + i * 120f);
                if (!world.IsWalkable(q)) break;
                var b = G(q) - v.at;
                for (int k = 0; k < 4; k++) { float kx = (k % 2 - 0.5f) * 3f, kz = (k / 2 - 0.5f) * 3f; P(v.go.transform, PrimitiveType.Cube, steel, b + new Vector3(kx * 0.5f, 13f, kz * 0.5f), new Vector3(0.25f, 26f, 0.25f), new Vector3(kz * 2f, 0, -kx * 2f)); }
                for (int y = 0; y < 3; y++) P(v.go.transform, PrimitiveType.Cube, steel, b + new Vector3(0, 18f + y * 5f, 0), new Vector3(side.x * 11f + 0.3f, 0.3f, side.y * 11f + 0.3f));
                var top = b + new Vector3(0, 18f, 0);
                if (last.HasValue) for (int w = -1; w <= 1; w += 2) for (int y = 0; y < 3; y++) Wire(v.go.transform, last.Value + new Vector3(side.x, 0, side.y) * 5f * w + Vector3.up * y * 5f, top + new Vector3(side.x, 0, side.y) * 5f * w + Vector3.up * y * 5f, 3f, 10);
                last = top;
            }
            v.look = v.at + Vector3.up * 15f; v.view = 60f;
        }

        void Helicopter()
        {
            var v = V("64 helicopter", 7, 10, () => Day || TestAll, G(centre) + Vector3.up * 110f, 1500f); if (v == null) return;
            var h = new GameObject("Helicopter"); h.transform.SetParent(v.go.transform, false);
            var body = Paint(new Color(0.9f, 0.3f, 0.1f), 0.7f);
            P(h.transform, PrimitiveType.Sphere, body, Vector3.zero, new Vector3(2.4f, 2.4f, 4.5f));
            P(h.transform, PrimitiveType.Cylinder, body, new Vector3(0, 0.3f, -4.2f), new Vector3(0.4f, 2.6f, 0.4f), new Vector3(90, 0, 0));
            P(h.transform, PrimitiveType.Sphere, Paint(new Color(0.1f, 0.15f, 0.2f), 0.95f), new Vector3(0, 0.3f, 1.4f), new Vector3(1.8f, 1.4f, 1.8f));
            for (int s = -1; s <= 1; s += 2) P(h.transform, PrimitiveType.Cube, Paint(new Color(0.2f, 0.2f, 0.2f)), new Vector3(s * 0.9f, -1.5f, 0), new Vector3(0.1f, 0.1f, 3.6f));
            var rotor = new GameObject("Rotor").transform; rotor.SetParent(h.transform, false); rotor.localPosition = new Vector3(0, 1.4f, 0);
            for (int i = 0; i < 2; i++) P(rotor, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.15f)), Vector3.zero, new Vector3(0.35f, 0.05f, 11f), new Vector3(0, i * 90f, 0), false);
            var c = h.AddComponent<Circler>(); c.centre = v.at; c.radius = 160f; c.speed = 30f;
            h.AddComponent<Strobes>();
            v.tick = dt => rotor.Rotate(0, 1400f * dt, 0);
            v.view = 25f;
        }

        void RadioMast()
        {
            if (!In(7, 10)) return;
            Vec2 best = centre; float bh = -1f;
            for (int i = 0; i < 200; i++) { float a = i * 0.61f, r = townR + 100f + (i % 20) * 20f; var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (!world.IsWalkable(q)) continue; float hq = world.HeightAt(q); if (hq > bh) { bh = hq; best = q; } }
            var v = V("65 radio mast", 7, 10, () => true, G(best), 3000f); if (v == null) return;
            var tr = v.go.transform; Color red = new Color(0.9f, 0.15f, 0.1f), white = new Color(0.9f, 0.9f, 0.9f);
            for (int i = 0; i < 8; i++) P(tr, PrimitiveType.Cube, Paint(i % 2 == 0 ? red : white), new Vector3(0, 5f + i * 10f, 0), new Vector3(1.2f, 10f, 1.2f));
            var lights = new List<Renderer>();
            for (int i = 0; i < 3; i++) lights.Add(P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.1f, 0.05f) * 6f), new Vector3(0, 30f + i * 26f, 0.7f), Vector3.one * 0.9f, default, false).GetComponent<Renderer>());
            float tt = 0f;
            v.tick = dt => { tt += dt; bool on = (tt % 1.6f) < 0.8f; bool night = Night || Dusk; foreach (var l in lights) l.enabled = on && night || TestAll; };
            v.look = v.at + Vector3.up * 40f; v.view = 110f;
        }

        void Yachts()
        {
            if (!In(7, 10)) return;
            Vec2 sea = default; bool found = false;
            for (int i = 0; i < 400 && !found; i++) { float a = i * 0.47f, r = 80f + i * 2f; var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (world.BiomeAt(q) == Biome.Sea || world.BiomeAt(q) == Biome.DeepSea) { if (Sea - world.HeightAt(q) > 3f) { sea = q; found = true; } } }
            if (!found) return;
            var v = V("66 yachts", 7, 10, () => Day && !Winter, new Vector3(sea.x, Sea, sea.y), 1500f); if (v == null) return;
            for (int i = 0; i < 4; i++)
            {
                var y = new GameObject("Yacht"); y.transform.SetParent(v.go.transform, false);
                P(y.transform, PrimitiveType.Sphere, Paint(new Color(0.95f, 0.95f, 0.95f), 0.8f), new Vector3(0, 0.3f, 0), new Vector3(2.2f, 0.9f, 8f));
                P(y.transform, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 6f, 0.5f), new Vector3(0.12f, 5.6f, 0.12f));
                var sail = P(y.transform, PrimitiveType.Cube, Cloth(i % 2 == 0 ? Color.white : new Color(0.95f, 0.9f, 0.8f)), new Vector3(0, 5.5f, -1.6f), new Vector3(0.03f, 9f, 3.6f), new Vector3(-12, 8, 0), false);
                var c = y.AddComponent<Circler>(); c.centre = v.at + new Vector3(i * 25f, -0.1f, i * 15f); c.radius = 50f + i * 25f; c.speed = 4f + i;
            }
            v.view = 50f; v.look = v.at + Vector3.up * 4f;
        }

        void Motorbikes()
        {
            var v = V("67 motorbikes", 6, 9, () => Day || Dusk, G(centre), 500f); if (v == null) return;
            for (int i = 0; i < 3; i++)
            {
                var b = new GameObject("Bike"); b.transform.SetParent(v.go.transform, false);
                var col = Paint(new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.35f, 0.7f) }[i], 0.8f);
                for (int f = -1; f <= 1; f += 2) P(b.transform, PrimitiveType.Cylinder, Paint(new Color(0.05f, 0.05f, 0.05f)), new Vector3(0, 0.33f, f * 0.7f), new Vector3(0.65f, 0.06f, 0.65f), new Vector3(0, 0, 90));
                P(b.transform, PrimitiveType.Cube, col, new Vector3(0, 0.7f, 0.1f), new Vector3(0.35f, 0.35f, 1.1f));
                P(b.transform, PrimitiveType.Cube, Metal(new Color(0.7f, 0.7f, 0.7f)), new Vector3(0, 0.5f, -0.1f), new Vector3(0.3f, 0.25f, 0.6f));
                var rider = Person(b.transform, "Sitting_Idle_Loop", new Vector3(0, 0.25f, -0.2f), 0f);
                if (rider != null) P(rider.transform, PrimitiveType.Sphere, col, new Vector3(0, 1.62f, 0), Vector3.one * 0.3f);      // the helmet
                Walk(b, Street(50 + i * 5), 11f, roadW * 0.25f, (float)rnd.NextDouble());
            }
        }

        void SchoolBus()
        {
            var v = V("68 school bus", 7, 8, () => !Weekend && (H > 7.3f && H < 8.8f || H > 15f && H < 16.3f), G(centre), 500f); if (v == null) return;
            var bus = new GameObject("SchoolBus"); bus.transform.SetParent(v.go.transform, false);
            P(bus.transform, PrimitiveType.Cube, Paint(new Color(0.98f, 0.72f, 0.05f), 0.6f), new Vector3(0, 1.7f, 0), new Vector3(2.5f, 2.6f, 10f));
            P(bus.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.12f), 0.9f), new Vector3(0, 2.3f, 0), new Vector3(2.52f, 0.9f, 9f));
            P(bus.transform, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f)), new Vector3(0, 0.6f, 0), new Vector3(2.52f, 0.25f, 10.02f));
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) P(bus.transform, PrimitiveType.Cylinder, Paint(new Color(0.05f, 0.05f, 0.05f)), new Vector3(s * 1.2f, 0.5f, f * 3.4f), new Vector3(1f, 0.15f, 1f), new Vector3(0, 0, 90));
            for (int i = 0; i < 6; i++) Person(bus.transform, "Sitting_Idle_Loop", new Vector3(0.6f * (i % 2 == 0 ? 1 : -1), 0.6f, -3f + i * 1.2f), 0f, true);
            Walk(bus, Street(60), 8f, roadW * 0.25f, 0.2f);
        }

        void PetrolStation()
        {
            var v = Place("69 petrol station", 7, 8, () => true, 2f, 16f, 9f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 0.05f, 0), new Vector3(18f, 0.1f, 12f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.95f, 0.95f), 0.5f), new Vector3(0, 5.2f, 0), new Vector3(14f, 0.8f, 8f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.15f, 0.1f), 0.5f), new Vector3(0, 5.2f, 0), new Vector3(14.05f, 0.35f, 8.05f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.9f), 0.4f), new Vector3((i % 2 - 0.5f) * 8f, 2.4f, (i / 2 - 0.5f) * 4f), new Vector3(0.4f, 4.8f, 0.4f));
            for (int i = 0; i < 3; i++)
            {
                P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.15f, 0.1f), 0.5f), new Vector3(-4f + i * 4f, 0.9f, 0), new Vector3(0.7f, 1.7f, 0.5f));
                P(tr, PrimitiveType.Cube, Glow(new Color(0.9f, 0.95f, 1f) * 1.4f), new Vector3(-4f + i * 4f, 1.4f, 0.26f), new Vector3(0.5f, 0.35f, 0.02f), default, false);
            }
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 1f, 1f) * 2f), new Vector3(0, 4.78f, 0), new Vector3(12f, 0.04f, 6f), default, false);      // the lit underside of the canopy
            var l = Lamp(tr, new Vector3(0, 4.3f, 0), new Color(0.95f, 0.97f, 1f), 18f, 0f);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.83f, 0.8f), 0.3f), new Vector3(0, 2f, -7f), new Vector3(10f, 4f, 3.5f));
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.95f, 0.85f) * 1.3f), new Vector3(0, 1.6f, -5.24f), new Vector3(8f, 2.4f, 0.02f), default, false);
            Person(tr, "Idle_Loop", new Vector3(-2.5f, 0, 1f), 90f);
            v.tick = dt => l.intensity = Night || Dusk ? 3f : 0f;
            v.look = v.at + Vector3.up * 2.5f; v.view = 18f;
        }

        void TowerCrane()
        {
            var v = Place("70 tower crane", 7, 10, () => true, 2f, 20f, 6f); if (v == null) return;
            var tr = v.go.transform; var yellow = Paint(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, yellow, new Vector3((i % 2 - 0.5f) * 1.6f, 25f, (i / 2 - 0.5f) * 1.6f), new Vector3(0.25f, 50f, 0.25f));
            for (int y = 0; y < 12; y++) P(tr, PrimitiveType.Cube, yellow, new Vector3(0, 2f + y * 4f, 0.8f), new Vector3(1.8f, 0.15f, 0.15f), new Vector3(0, 0, 40));
            var jib = new GameObject("Jib").transform; jib.SetParent(tr, false); jib.localPosition = new Vector3(0, 50f, 0);
            P(jib, PrimitiveType.Cube, yellow, new Vector3(0, 0, 14f), new Vector3(1.2f, 1.2f, 40f));
            P(jib, PrimitiveType.Cube, Paint(new Color(0.5f, 0.5f, 0.5f)), new Vector3(0, -1f, -6f), new Vector3(2.4f, 2f, 3f));      // counterweight
            P(jib, PrimitiveType.Cube, Paint(new Color(0.9f, 0.9f, 0.9f), 0.8f), new Vector3(0, -1.6f, 1.5f), new Vector3(2f, 2f, 2f));      // cab
            var hook = P(jib, PrimitiveType.Cube, Paint(new Color(0.1f, 0.1f, 0.1f)), new Vector3(0, -15f, 22f), new Vector3(0.05f, 29f, 0.05f), default, false).transform;
            var red = new List<Renderer>
            {
                P(jib, PrimitiveType.Sphere, Glow(new Color(1f, 0.1f, 0.05f) * 6f), new Vector3(0, 1.0f, 33.5f), Vector3.one * 0.6f, default, false).GetComponent<Renderer>(),
                P(jib, PrimitiveType.Sphere, Glow(new Color(1f, 0.1f, 0.05f) * 6f), new Vector3(0, 1.0f, -7.5f), Vector3.one * 0.6f, default, false).GetComponent<Renderer>(),
                P(tr, PrimitiveType.Sphere, Glow(new Color(1f, 0.1f, 0.05f) * 6f), new Vector3(0, 52.5f, 0), Vector3.one * 0.6f, default, false).GetComponent<Renderer>()
            };
            float tt = 0f;
            v.tick = dt => { tt += dt; jib.localRotation = Quaternion.Euler(0, Mathf.Sin(tt * 0.05f) * 70f, 0); bool on = (Night || Dusk || TestAll) && tt % 2f < 1.2f; foreach (var r in red) r.enabled = on; };
            v.look = v.at + Vector3.up * 35f; v.view = 70f; v.range = 1500f;
        }

        // ============================================================ information and the near future (71-85)

        void Scooters()
        {
            var v = V("72 e-scooters", 8, 10, () => H > 7f && H < 22f, G(centre), 500f); if (v == null) return;
            for (int i = 0; i < 5; i++)
            {
                var s = new GameObject("Scooter"); s.transform.SetParent(v.go.transform, false);
                var deck = Paint(new Color(0.15f, 0.15f, 0.16f), 0.6f);
                P(s.transform, PrimitiveType.Cube, deck, new Vector3(0, 0.15f, 0), new Vector3(0.18f, 0.05f, 0.9f));
                P(s.transform, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(0, 0.6f, 0.42f), new Vector3(0.04f, 0.5f, 0.04f), new Vector3(-8, 0, 0));
                P(s.transform, PrimitiveType.Cube, Paint(new Color(0.2f, 0.85f, 0.4f)), new Vector3(0, 1.1f, 0.48f), new Vector3(0.5f, 0.04f, 0.04f));
                for (int f = -1; f <= 1; f += 2) P(s.transform, PrimitiveType.Cylinder, deck, new Vector3(0, 0.1f, f * 0.42f), new Vector3(0.2f, 0.03f, 0.2f), new Vector3(0, 0, 90));
                Person(s.transform, "Idle_Loop", new Vector3(0, 0.18f, -0.1f), 0f);
                Walk(s, Street(70 + i * 4), 5.5f, Lane - 0.8f, (float)rnd.NextDouble());
            }
        }

        void Pods()
        {
            var v = V("73 autonomous pods", 9, 11, () => true, G(centre), 500f); if (v == null) return;
            for (int i = 0; i < 6; i++)
            {
                var p = new GameObject("Pod"); p.transform.SetParent(v.go.transform, false);
                P(p.transform, PrimitiveType.Sphere, Paint(new Color(0.94f, 0.95f, 0.97f), 0.9f), new Vector3(0, 1.1f, 0), new Vector3(1.9f, 1.8f, 3.6f));
                P(p.transform, PrimitiveType.Sphere, Paint(new Color(0.1f, 0.14f, 0.18f), 0.95f), new Vector3(0, 1.35f, 0.2f), new Vector3(1.92f, 1.0f, 2.8f));
                P(p.transform, PrimitiveType.Cube, Glow(new Color(0.4f, 0.85f, 1f) * 3f), new Vector3(0, 0.6f, 1.75f), new Vector3(1.2f, 0.08f, 0.05f), default, false);
                for (int f = -1; f <= 1; f += 2) P(p.transform, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f)), new Vector3(0, 0.35f, f * 1.1f), new Vector3(0.6f, 0.95f, 0.6f), new Vector3(0, 0, 90));
                Walk(p, Street(80 + i * 3), 9f, -roadW * 0.25f, (float)rnd.NextDouble());
            }
        }

        void VerticalFarm()
        {
            var v = Place("74 vertical farm", 9, 11, () => true, 4f, 30f, 9f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.22f, 0.24f), 0.85f), new Vector3(0, 30f, 0), new Vector3(14f, 60f, 14f));
            for (int i = 0; i < 14; i++)
            {
                P(tr, PrimitiveType.Cube, Glow(new Color(0.85f, 0.3f, 1f) * 1.2f), new Vector3(0, 3f + i * 4.2f, 0), new Vector3(14.1f, 1.8f, 14.1f), default, false);
                P(tr, PrimitiveType.Cube, M("rough_wood", new Color(0.25f, 0.6f, 0.2f)), new Vector3(0, 2.1f + i * 4.2f, 0), new Vector3(14.15f, 0.5f, 14.15f));
            }
            P(tr, PrimitiveType.Cube, M("rough_wood", new Color(0.3f, 0.65f, 0.25f)), new Vector3(0, 60.3f, 0), new Vector3(13f, 0.6f, 13f));
            Lamp(tr, new Vector3(0, 20f, 10f), new Color(0.8f, 0.4f, 1f), 30f, 1.5f);
            v.look = v.at + Vector3.up * 25f; v.view = 75f; v.range = 1500f;
        }

        void Holograms()
        {
            var v = Place("75 holographic billboards", 9, 11, () => true, 2f, 14f, 5f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.32f, 0.35f)), new Vector3(0, 0.2f, 0), new Vector3(1.6f, 0.2f, 1.6f));
            var holo = new List<Transform>();
            Color[] cols = { new Color(0.2f, 0.9f, 1f), new Color(1f, 0.3f, 0.8f), new Color(0.5f, 1f, 0.6f) };
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Holo").transform; g.SetParent(tr, false); g.localPosition = new Vector3(0, 4f + i * 3.2f, 0);
                P(g, PrimitiveType.Cube, Glow(cols[i] * 1.5f), Vector3.zero, new Vector3(5f, 2.6f, 0.02f), default, false);
                P(g, PrimitiveType.Sphere, Glow(cols[(i + 1) % 3] * 2.5f), new Vector3(-1.5f, 0, 0.05f), Vector3.one * 1.2f, default, false);
                for (int k = 0; k < 3; k++) P(g, PrimitiveType.Cube, Glow(Color.white * 2f), new Vector3(0.7f, 0.6f - k * 0.55f, 0.05f), new Vector3(2.2f - k * 0.5f, 0.2f, 0.02f), default, false);
                holo.Add(g);
            }
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                for (int i = 0; i < holo.Count; i++)
                {
                    holo[i].localRotation = Quaternion.Euler(0, tt * (20f + i * 10f), 0);
                    holo[i].gameObject.SetActive(Mathf.PerlinNoise(tt * 4f, i * 5f) > 0.12f);      // the flicker
                }
            };
            v.look = v.at + Vector3.up * 6f; v.view = 14f;
        }

        void DataCentre()
        {
            var v = Place("77 data centre glow", 8, 11, () => true, 25f, 90f, 14f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.57f, 0.6f), 0.4f), new Vector3(0, 4.5f, 0), new Vector3(40f, 9f, 22f));
            for (int i = 0; i < 6; i++) P(tr, PrimitiveType.Cube, Glow(new Color(0.25f, 0.55f, 1f) * 2.2f), new Vector3(0, 1.5f + i * 1.3f, 11.02f), new Vector3(38f, 0.12f, 0.02f), default, false);
            for (int i = 0; i < 10; i++) { P(tr, PrimitiveType.Cylinder, Metal(new Color(0.65f, 0.66f, 0.68f)), new Vector3(-17f + i * 3.8f, 9.6f, -5f), new Vector3(2.4f, 0.6f, 2.4f)); }
            Lamp(tr, new Vector3(0, 3f, 14f), new Color(0.3f, 0.55f, 1f), 30f, 2f);
            v.look = v.at + Vector3.up * 4f; v.view = 40f; v.range = 1200f;
        }

        void Chargers()
        {
            var v = Place("78 charging stations", 9, 10, () => true, 2f, 14f, 6f); if (v == null) return;
            var tr = v.go.transform;
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(i * 3.2f - 4.8f, 0, 0);
                P(tr, PrimitiveType.Cube, Paint(new Color(0.92f, 0.93f, 0.95f), 0.7f), at + new Vector3(0, 0.8f, 0), new Vector3(0.45f, 1.6f, 0.3f));
                P(tr, PrimitiveType.Cube, Glow(new Color(0.2f, 1f, 0.45f) * 3f), at + new Vector3(0, 1.35f, 0.16f), new Vector3(0.3f, 0.12f, 0.02f), default, false);
                if (i % 2 == 0)
                {
                    // a car on charge
                    P(tr, PrimitiveType.Sphere, Paint(new[] { new Color(0.8f, 0.82f, 0.85f), new Color(0.15f, 0.2f, 0.35f) }[i / 2], 0.9f), at + new Vector3(0, 0.8f, 3f), new Vector3(1.9f, 1.3f, 4.6f));
                    Wire(tr, at + new Vector3(0, 1.1f, 0.2f), at + new Vector3(0.3f, 0.9f, 1.2f), 0.3f, 4);
                }
            }
            P(tr, PrimitiveType.Cube, Paint(new Color(0.3f, 0.32f, 0.35f), 0.3f), new Vector3(0, 4f, 1.5f), new Vector3(14f, 0.2f, 5f));      // the solar canopy
            P(tr, PrimitiveType.Cube, M("rusty_metal_02", new Color(0.12f, 0.16f, 0.3f), 0.9f), new Vector3(0, 4.12f, 1.5f), new Vector3(13.6f, 0.05f, 4.6f));
            for (int i = 0; i < 3; i++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.7f, 0.72f)), new Vector3(-6f + i * 6f, 2f, -0.6f), new Vector3(0.18f, 2f, 0.18f));
            v.look = v.at + Vector3.up * 1.5f + Vector3.forward * 1.5f; v.view = 12f;
        }

        void DroneShow()
        {
            var v = V("79 drone light show", 9, 11, () => (world.Day % 30 == 0 || D > 358f || D < 1f) && (H > 21f || H < 0.5f), G(centre) + Vector3.up * 120f, 2000f); if (v == null) return;
            var dots = new List<Transform>();
            var mats = new[] { Glow(new Color(0.3f, 0.6f, 1f) * 5f), Glow(new Color(1f, 0.4f, 0.8f) * 5f), Glow(new Color(1f, 0.95f, 0.8f) * 5f) };
            for (int i = 0; i < 150; i++) dots.Add(P(v.go.transform, PrimitiveType.Sphere, mats[i % 3], Vector3.zero, Vector3.one * 0.9f, default, false).transform);
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                // three shapes in turn, the swarm flowing from one to the next: a ring, a heart, a rising spiral
                float phase = tt / 12f; int a = (int)phase % 3, b = (a + 1) % 3; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((phase - Mathf.Floor(phase) - 0.7f) / 0.3f));
                for (int i = 0; i < dots.Count; i++) dots[i].localPosition = Vector3.Lerp(Shape(a, i, dots.Count, tt), Shape(b, i, dots.Count, tt), k);
            };
            v.look = v.at; v.view = 90f;
        }
        static Vector3 Shape(int s, int i, int n, float t)
        {
            float u = i / (float)n * Mathf.PI * 2f;
            if (s == 0) return new Vector3(Mathf.Cos(u + t * 0.2f) * 40f, Mathf.Sin(u * 3f + t) * 4f, Mathf.Sin(u + t * 0.2f) * 40f);
            if (s == 1) { float x = 16f * Mathf.Pow(Mathf.Sin(u), 3f), y = 13f * Mathf.Cos(u) - 5f * Mathf.Cos(2 * u) - 2f * Mathf.Cos(3 * u) - Mathf.Cos(4 * u); return new Vector3(x * 2.4f, y * 2.4f + 10f, 0); }
            return new Vector3(Mathf.Cos(u * 4f + t) * (10f + i * 0.2f), i * 0.45f - 20f, Mathf.Sin(u * 4f + t) * (10f + i * 0.2f));
        }

        void GlassTower()
        {
            // a glass tower with a helipad on the roof (81, 82), the sky in its windows
            var v = Place("81 glass skyscraper with rooftop helipad", 8, 11, () => true, 3f, 25f, 12f); if (v == null) return;
            var tr = v.go.transform;
            var glass = M("rusty_metal_02", new Color(0.35f, 0.45f, 0.55f), 0.97f);
            P(tr, PrimitiveType.Cube, glass, new Vector3(0, 45f, 0), new Vector3(20f, 90f, 20f));
            for (int i = 0; i < 22; i++) P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.77f, 0.8f), 0.6f), new Vector3(0, 2f + i * 4.1f, 0), new Vector3(20.1f, 0.35f, 20.1f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.3f, 0.3f, 0.32f), 0.2f), new Vector3(0, 90.2f, 0), new Vector3(14f, 0.2f, 14f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.95f, 0.95f)), new Vector3(0, 90.42f, 0), new Vector3(10f, 0.02f, 10f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.3f, 0.3f, 0.32f), 0.2f), new Vector3(0, 90.45f, 0), new Vector3(9.2f, 0.02f, 9.2f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.95f, 0.95f)), new Vector3(-1.6f, 90.47f, 0), new Vector3(0.6f, 0.02f, 4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.95f, 0.95f)), new Vector3(1.6f, 90.47f, 0), new Vector3(0.6f, 0.02f, 4f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.95f, 0.95f)), new Vector3(0, 90.47f, 0), new Vector3(2.6f, 0.02f, 0.6f));
            for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; P(tr, PrimitiveType.Sphere, Glow(new Color(0.3f, 1f, 0.4f) * 4f), new Vector3(Mathf.Cos(a) * 6.8f, 90.5f, Mathf.Sin(a) * 6.8f), Vector3.one * 0.3f, default, false); }
            v.look = v.at + Vector3.up * 60f; v.view = 120f; v.range = 2000f;
        }

        void AirTaxiPad()
        {
            var v = Place("83 air-taxi landing pad", 10, 11, () => true, 6f, 30f, 9f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.25f, 0.27f, 0.3f), 0.3f), new Vector3(0, 3f, 0), new Vector3(16f, 0.3f, 16f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.8f, 0.8f, 0.82f), 0.5f), new Vector3((i % 2 - 0.5f) * 8f, 1.4f, (i / 2 - 0.5f) * 8f), new Vector3(0.6f, 1.4f, 0.6f));
            for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2f; P(tr, PrimitiveType.Sphere, Glow(new Color(0.3f, 0.8f, 1f) * 4f), new Vector3(Mathf.Cos(a) * 7.6f, 3.2f, Mathf.Sin(a) * 7.6f), Vector3.one * 0.3f, default, false); }
            var taxi = new GameObject("AirTaxi").transform; taxi.SetParent(tr, false);
            P(taxi, PrimitiveType.Sphere, Paint(new Color(0.95f, 0.95f, 0.97f), 0.9f), Vector3.zero, new Vector3(2.4f, 1.6f, 4f));
            for (int i = 0; i < 4; i++)
            {
                var arm = new Vector3((i % 2 - 0.5f) * 5f, 0.5f, (i / 2 - 0.5f) * 4.5f);
                P(taxi, PrimitiveType.Cube, Paint(new Color(0.3f, 0.3f, 0.32f)), arm * 0.5f, new Vector3(Mathf.Abs(arm.x) + 0.2f, 0.15f, 0.2f));
                P(taxi, PrimitiveType.Cylinder, Paint(new Color(0.2f, 0.2f, 0.22f)), arm, new Vector3(2.2f, 0.04f, 2.2f), default, false);
            }
            taxi.gameObject.AddComponent<Strobes>();
            float tt = 0f;
            v.tick = dt => { tt += dt; float u = Mathf.PingPong(tt / 20f, 1f); float k = Mathf.SmoothStep(0, 1, u); taxi.localPosition = new Vector3(Mathf.Lerp(0, 60f, k), Mathf.Lerp(4.2f, 80f, k), Mathf.Lerp(0, 30f, k)); };
            v.look = v.at + Vector3.up * 6f; v.view = 26f;
        }

        void Seawall()
        {
            if (!In(9, 11) || world.seaRise < 0.25f) return;
            if (!Waterside(out var bank, out var water, townR + 200f)) return;
            var v = V("84 seawall against the rising sea", 9, 11, () => true, G(bank), 1200f); if (v == null) return;
            var tr = v.go.transform; float yaw = Yaw(v.at, new Vector3(water.x, v.at.y, water.y)) + 90f;
            tr.rotation = Quaternion.Euler(0, yaw, 0);
            var conc = StructureVisuals.Mat("clay_plaster", 3f, new Color(0.75f, 0.74f, 0.72f));
            for (int i = -6; i <= 6; i++)
            {
                var q = bank + new Vec2(Mathf.Cos((yaw) * Mathf.Deg2Rad) * 0f, 0f);
                P(tr, PrimitiveType.Cube, conc, new Vector3(i * 8f, 1.5f + world.seaRise * 0.5f, 0), new Vector3(8.05f, 3f + world.seaRise, 2.5f));
                P(tr, PrimitiveType.Cube, conc, new Vector3(i * 8f, 3.2f + world.seaRise, -0.6f), new Vector3(8.05f, 0.5f, 1.4f));
            }
            for (int i = 0; i < 4; i++) Person(tr, "Walk_Loop", new Vector3(-20f + i * 12f, 3.45f + world.seaRise, -0.6f), 90f, i == 2);
            v.look = v.at + Vector3.up * 2f; v.view = 30f;
        }

        void GreenStreet()
        {
            var v = Place("85 car-free street with trees", 8, 11, () => true, 2f, 14f, 10f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(0.82f, 0.8f, 0.76f)), new Vector3(0, 0.05f, 0), new Vector3(8f, 0.1f, 40f));
            for (int i = 0; i < 6; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = new Vector3(s * 3f, 0, -17f + i * 7f);
                    P(tr, PrimitiveType.Cylinder, Wood, at + new Vector3(0, 1.6f, 0), new Vector3(0.25f, 1.6f, 0.25f));
                    P(tr, PrimitiveType.Sphere, M("rough_wood", new Color(0.28f, 0.55f, 0.22f)), at + new Vector3(0, 4.2f, 0), new Vector3(3.4f, 3.2f, 3.4f));
                    P(tr, PrimitiveType.Cube, Planks, at + new Vector3(-s * 1.4f, 0.4f, 3f), new Vector3(0.5f, 0.08f, 1.8f));
                }
            }
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Walk_Loop" : "Idle_Talking_Loop", new Vector3((i % 3 - 1) * 1.2f, 0.1f, -12f + i * 4.5f), i % 2 == 0 ? 0f : 90f, i == 4);
            v.look = v.at + Vector3.up * 2f; v.view = 22f;
        }
    }

    /// <summary>Navigation lights on aircraft: red on the left, green on the right, a white strobe.</summary>
    public class Strobes : MonoBehaviour
    {
        Renderer red, green, white;
        void Start()
        {
            var rs = GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Vector3 lo = transform.InverseTransformPoint(b.min), hi = transform.InverseTransformPoint(b.max);
            float w = Mathf.Max(Mathf.Abs(lo.x), Mathf.Abs(hi.x)), s = Mathf.Max(0.3f, w * 0.06f);
            red = Dot(new Vector3(-w, 0, 0), new Color(1f, 0.1f, 0.05f) * 8f, s);
            green = Dot(new Vector3(w, 0, 0), new Color(0.1f, 1f, 0.2f) * 8f, s);
            white = Dot(new Vector3(0, 0, Mathf.Min(lo.z, hi.z)), Color.white * 10f, s);
        }
        Renderer Dot(Vector3 at, Color c, float s)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * s / Mathf.Max(0.01f, transform.lossyScale.x);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = CityView.Glow(c); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }
        void Update()
        {
            if (red == null) return;
            bool dark = CityView.NightNow > 0.3f || AgeLife.TestAll;
            float t = Time.time % 1.5f;
            red.enabled = green.enabled = dark;
            white.enabled = dark && (t < 0.08f || t > 0.25f && t < 0.33f);
        }
    }
}
