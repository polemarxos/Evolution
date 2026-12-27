using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round nine in the towns: the watch of each age (torches at night, the guard, the constable, the police car),
    /// the prison and a wanted poster; a wedding at the holy place, the procession, the bell tower, the great temple; dogs
    /// on the lead, cats on the steps, the stables and the zoo.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round9Builders()
        {
            yield return NightWatch; yield return TownGuard; yield return Constable; yield return PoliceCar; yield return Prison; yield return Wanted;
            yield return HolyWedding; yield return Procession9; yield return BellTower; yield return GreatTemple;
            yield return DogOnLead; yield return CatsOnSteps; yield return Stables; yield return Zoo;
        }

        static Mesh cat;
        static Mesh Cat(Color c) => Blobs("Cat", (new Vector3(0, 0.14f, 0), new Vector3(0.09f, 0.1f, 0.2f), c), (new Vector3(0, 0.24f, 0.19f), new Vector3(0.07f, 0.07f, 0.07f), c),
                                                 (new Vector3(0.035f, 0.31f, 0.2f), new Vector3(0.015f, 0.03f, 0.01f), c), (new Vector3(-0.035f, 0.31f, 0.2f), new Vector3(0.015f, 0.03f, 0.01f), c),
                                                 (new Vector3(0, 0.2f, -0.3f), new Vector3(0.02f, 0.02f, 0.13f), c));

        GameObject Walker(Vig v, string clip, List<Vector3> path, float speed, float offset, bool child = false)
        {
            var w = Person(v.go.transform, clip, Vector3.zero, 0f, child);
            if (w == null) return null;
            w.transform.SetParent(v.go.transform, true);
            Walk(w, path, speed, Lane, offset);
            return w;
        }

        // ------------------------------------------------------------ the watch of each age

        void NightWatch()
        {
            var v = V("U1 the night watch with torches", 2, 3, () => Night && Dry, G(centre), 300f); if (v == null) return;
            var path = Street(5);
            for (int i = 0; i < 2; i++)
            {
                var w = Walker(v, "Walk_Loop", path, 1.0f, 0.4f + i * 0.015f);
                if (w == null) continue;
                P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 1.3f, 0.2f), new Vector3(0.05f, 0.35f, 0.05f), new Vector3(15f, 0, 0), false);
                Fire(w.transform, new Vector3(0.25f, 1.7f, 0.28f), 0.3f);
            }
            v.look = path.Count > 0 ? path[path.Count / 2] + Vector3.up * 1.5f : v.at; v.view = 12f;
        }

        void TownGuard()
        {
            var v = Place("U2 the town guard", 3, 4, () => Day, 2f, 25f, 4f); if (v == null) return;
            var tr = v.go.transform;
            var iron = Metal(new Color(0.55f, 0.55f, 0.57f)); var red = Cloth(new Color(0.6f, 0.15f, 0.12f));
            for (int i = 0; i < 3; i++)
            {
                var g = Person(tr, i == 2 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1.2f + i * 1.2f, 0, 0), 180f);
                if (g == null) continue;
                P(g.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1.2f, 0.1f), new Vector3(0.04f, 1.2f, 0.04f), default, false);      // the spear
                P(g.transform, PrimitiveType.Cylinder, iron, new Vector3(0.3f, 2.45f, 0.1f), new Vector3(0.06f, 0.08f, 0.06f), default, false);
                P(g.transform, PrimitiveType.Cylinder, red, new Vector3(-0.32f, 1.0f, 0.12f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(0, 0, 90f), false);      // the round shield
                P(g.transform, PrimitiveType.Sphere, iron, new Vector3(0, 1.72f, 0), new Vector3(0.24f, 0.16f, 0.26f), default, false);      // the helmet
            }
            v.look = v.at + Vector3.up * 1.2f; v.view = 9f;
        }

        void Constable()
        {
            var v = V("U3 the constable on the beat", 5, 6, () => true, G(centre), 300f); if (v == null) return;
            var path = Street(9);
            var c = Walker(v, "Walk_Formal_Loop", path, 0.9f, 0.3f);
            if (c != null)
            {
                var navy = Cloth(new Color(0.1f, 0.12f, 0.22f));
                P(c.transform, PrimitiveType.Cylinder, navy, new Vector3(0, 1.92f, 0), new Vector3(0.22f, 0.14f, 0.24f), default, false);      // the tall helmet
                P(c.transform, PrimitiveType.Sphere, navy, new Vector3(0, 2.04f, 0), new Vector3(0.22f, 0.12f, 0.24f), default, false);
                P(c.transform, PrimitiveType.Cylinder, Metal(new Color(0.9f, 0.75f, 0.3f)), new Vector3(0, 1.95f, 0.12f), new Vector3(0.05f, 0.005f, 0.05f), new Vector3(90f, 0, 0), false);      // the badge
                P(c.transform, PrimitiveType.Cylinder, navy, new Vector3(0, 0.9f, 0), new Vector3(0.5f, 0.55f, 0.5f), default, false);      // the long coat
            }
            v.look = path.Count > 0 ? path[path.Count / 3] + Vector3.up * 1.2f : v.at; v.view = 9f;
        }

        void PoliceCar()
        {
            var v = V("U4 the police car", 7, 10, () => true, G(centre), 300f); if (v == null) return;
            var car = new GameObject("PoliceCar"); car.transform.SetParent(v.go.transform, false);
            var white = Paint(new Color(0.93f, 0.94f, 0.95f), 0.7f); var dark = Paint(new Color(0.08f, 0.1f, 0.2f), 0.6f);
            P(car.transform, PrimitiveType.Cube, white, new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.6f, 4.3f));
            P(car.transform, PrimitiveType.Cube, dark, new Vector3(0, 0.62f, 0), new Vector3(1.82f, 0.18f, 4.32f), default, false);      // the stripe
            P(car.transform, PrimitiveType.Cube, Paint(new Color(0.15f, 0.18f, 0.22f), 0.9f), new Vector3(0, 1.1f, -0.2f), new Vector3(1.6f, 0.45f, 2.2f));
            var blue = P(car.transform, PrimitiveType.Cube, Glow(new Color(0.2f, 0.4f, 1f) * 3f), new Vector3(-0.3f, 1.4f, -0.2f), new Vector3(0.5f, 0.12f, 0.25f), default, false);
            var redL = P(car.transform, PrimitiveType.Cube, Glow(new Color(1f, 0.15f, 0.1f) * 3f), new Vector3(0.3f, 1.4f, -0.2f), new Vector3(0.5f, 0.12f, 0.25f), default, false);
            for (int w = 0; w < 4; w++) P(car.transform, PrimitiveType.Cylinder, Paint(new Color(0.06f, 0.06f, 0.06f), 0.2f), new Vector3(w % 2 == 0 ? -0.9f : 0.9f, 0.33f, w < 2 ? -1.4f : 1.4f), new Vector3(0.65f, 0.12f, 0.65f), new Vector3(0, 0, 90f));
            var lamp = Lamp(car.transform, new Vector3(0, 1.8f, -0.2f), new Color(0.3f, 0.45f, 1f), 9f, 1.4f);
            Walk(car, Street(13), 9f, city ? roadW * 0.25f : 0f, 0.2f);
            float t = 0f;
            v.tick = dt => { t += dt; bool on = (int)(t * 4f) % 2 == 0; blue.SetActive(on); redL.SetActive(!on); lamp.color = on ? new Color(0.3f, 0.45f, 1f) : new Color(1f, 0.2f, 0.15f); };
            v.look = v.at + Vector3.up * 1.2f; v.view = 14f;
        }

        void Prison()
        {
            var at = tribe.home + new Vec2(-46f, 38f);
            if (!In(4, 8)) return;
            var v = V("U5 the prison", 4, 8, () => true, G(at)); if (v == null) return;
            var tr = v.go.transform;
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.6f, new Color(1.25f, 1.2f, 1.12f), 0.08f, "Building", 0.85f);
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 2.2f, -3f), new Vector3(9f, 4.4f, 5f));
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 4.5f, -3f), new Vector3(9.4f, 0.3f, 5.4f));
            var iron = Metal(new Color(0.22f, 0.22f, 0.24f));
            for (int w = 0; w < 4; w++)
            {
                var c = new Vector3(-3.3f + w * 2.2f, 2.8f, -0.48f);
                P(tr, PrimitiveType.Cube, Paint(new Color(0.05f, 0.05f, 0.06f), 0.1f), c, new Vector3(0.8f, 0.7f, 0.04f), default, false);
                for (int b = 0; b < 4; b++) P(tr, PrimitiveType.Cylinder, iron, c + new Vector3(-0.3f + b * 0.2f, 0, -0.03f), new Vector3(0.04f, 0.36f, 0.04f), default, false);
            }
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.1f, -0.48f), new Vector3(1.2f, 2.2f, 0.06f), default, false);      // the heavy door
            var g = Person(tr, "Idle_Loop", new Vector3(1.2f, 0, 0.6f), 180f);
            if (g != null) P(g.transform, PrimitiveType.Cylinder, iron, new Vector3(0.25f, 0.95f, 0.1f), new Vector3(0.12f, 0.01f, 0.12f), new Vector3(90f, 0, 0), false);      // the keys
            v.look = v.at + new Vector3(0, 2f, -1f); v.view = 16f;
        }

        void Wanted()
        {
            var v = Place("U6 a wanted poster", 3, 7, () => Day && (TestAll || sim.outlaws.Exists(o => o.tribe == tribe.id && o.until < 0)), 2f, 20f, 3f); if (v == null) return;
            var tr = v.go.transform;
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.8f, 1f, 0), new Vector3(0.08f, 1f, 0.08f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.6f, 0), new Vector3(1.8f, 1f, 0.06f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.92f, 0.86f, 0.7f), 0.1f), new Vector3(-0.35f, 1.6f, 0.04f), new Vector3(0.5f, 0.7f, 0.01f), default, false);
            P(tr, PrimitiveType.Sphere, Paint(new Color(0.2f, 0.15f, 0.1f), 0.1f), new Vector3(-0.35f, 1.7f, 0.05f), new Vector3(0.22f, 0.26f, 0.01f), default, false);      // the face drawn on it
            P(tr, PrimitiveType.Cube, Paint(new Color(0.95f, 0.93f, 0.85f), 0.1f), new Vector3(0.4f, 1.55f, 0.04f), new Vector3(0.6f, 0.45f, 0.01f), default, false);
            Person(tr, "Idle_Talking_Loop", new Vector3(-0.4f, 0, 1.1f), 180f);
            Person(tr, "Idle_FoldArms_Loop", new Vector3(0.5f, 0, 1.2f), 190f);
            v.look = v.at + Vector3.up * 1.3f; v.view = 6f;
        }

        // ------------------------------------------------------------ faith and festivals

        void HolyWedding()
        {
            var holy = sim.HolyPlace(tribe);
            if (!In(1, 5) || holy == null) return;
            var at = holy.Value + new Vec2(9f, -6f);
            var v = V("U7 a wedding at the holy place", 1, 5, () => sim.InWedding(tribe) || (Wd == 5 && H > 15f && H < 18f && Dry), G(at)); if (v == null) return;
            var tr = v.go.transform;
            var flowers = Paint(new Color(0.95f, 0.85f, 0.4f), 0.3f);
            var a = Person(tr, "Idle_Talking_Loop", new Vector3(-0.35f, 0, 0), 0f); var b = Person(tr, "Idle_Loop", new Vector3(0.35f, 0, 0), 0f);
            foreach (var p in new[] { a, b }) if (p != null) P(p.transform, PrimitiveType.Cylinder, flowers, new Vector3(0, 1.74f, 0), new Vector3(0.24f, 0.03f, 0.24f), default, false);      // garlands
            for (int i = 0; i < 12; i++)
            {
                float ang = Mathf.PI + i * Mathf.PI / 11f;
                Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : i % 4 == 1 ? "Dance_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(ang) * 3.2f, 0, Mathf.Sin(ang) * 3.2f + 0.5f), -ang * Mathf.Rad2Deg + 90f, i % 4 == 0);
            }
            var petals = Smoke(tr, new Vector3(0, 3f, 0), 25f, 0.12f, new Color(1f, 0.85f, 0.9f, 0.9f), 3f, 0.3f);
            var m = petals.main; m.gravityModifier = 0.15f;
            v.look = v.at + Vector3.up * 1.1f; v.view = 9f;
        }

        void Procession9()
        {
            var holy = sim.HolyPlace(tribe);
            if (!In(1, 6) || holy == null) return;
            var v = V("U8 the procession to the holy place", 1, 6, () => sim.InProcession(tribe) || (D > 95 && D < 110 && H > 9f && H < 12f), G(tribe.home + (holy.Value - tribe.home) * 0.5f), 400f); if (v == null) return;
            var path = Line(tribe.home, holy.Value, 16);
            // the image of the spirit carried on a litter by four, the people singing behind
            var lit = new GameObject("Litter"); lit.transform.SetParent(v.go.transform, false);
            P(lit.transform, PrimitiveType.Cube, Wood, new Vector3(0, 1.15f, 0), new Vector3(1.2f, 0.12f, 2.2f));
            P(lit.transform, PrimitiveType.Cube, Cloth(new Color(0.7f, 0.15f, 0.2f)), new Vector3(0, 1.25f, 0), new Vector3(1.0f, 0.08f, 1.8f));
            P(lit.transform, PrimitiveType.Cylinder, Pale, new Vector3(0, 1.7f, 0), new Vector3(0.35f, 0.4f, 0.35f));
            P(lit.transform, PrimitiveType.Sphere, Pale, new Vector3(0, 2.25f, 0), new Vector3(0.28f, 0.3f, 0.28f));
            for (int k = 0; k < 4; k++) Person(lit.transform, "Walk_Carry_Loop", new Vector3(k % 2 == 0 ? -0.75f : 0.75f, 0, k < 2 ? -0.8f : 0.8f), 0f);
            Walk(lit, path, 0.8f, 0f, 0.3f);
            for (int i = 0; i < 12; i++) Walker(v, "Walk_Loop", path, 0.8f, 0.3f - 0.01f - i * 0.006f, i % 4 == 0);
            v.look = path[path.Count / 3] + Vector3.up * 1.4f; v.view = 14f;
        }

        void BellTower()
        {
            var v = Place("U9 the bell tower", 4, 8, () => true, 6f, 40f, 4f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 6f, 0), new Vector3(3f, 12f, 3f));
            P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 13.5f, 0), new Vector3(3.4f, 0.4f, 3.4f));
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cube, Pale, new Vector3(c % 2 == 0 ? -1.4f : 1.4f, 15f, c < 2 ? -1.4f : 1.4f), new Vector3(0.4f, 2.8f, 0.4f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f), new Vector3(0, 16.8f, 0), new Vector3(3.6f, 0.5f, 3.6f));
            var pivot = new GameObject("Bell").transform; pivot.SetParent(tr, false); pivot.localPosition = new Vector3(0, 16.2f, 0);
            P(pivot, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.55f, 0.25f)), new Vector3(0, -0.6f, 0), new Vector3(1f, 0.55f, 1f));
            float t = 0f, next = 0f;
            v.tick = dt =>
            {
                bool ringing = (Wd == 6 && H > 9.5f && H < 10.2f) || TestAll || (H % 1f) < 0.03f;
                t += dt; pivot.localRotation = Quaternion.Euler(0, 0, ringing ? Mathf.Sin(t * 2.4f) * 35f : 0f);
                next -= dt;
                if (ringing && next <= 0f && !TestAll) { next = 1.3f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Bell(), pivot.position, 0.35f, 0.8f, 200f); }
            };
            v.look = v.at + Vector3.up * 9f; v.view = 30f;
        }

        void GreatTemple()
        {
            var holy = sim.HolyPlace(tribe);
            if (!In(4, 10) || holy == null) return;
            var at = holy.Value + new Vec2(-30f, 14f);
            var v = V("U10 the great temple", 4, 10, () => tribe.greatTemple || TestAll, G(at), 600f); if (v == null) return;
            if (!Footprint(v, 16f, 22f)) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.4f, new Color(1.4f, 1.36f, 1.28f), 0.08f, "Building", 0.9f);
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, -1f, 0), new Vector3(26f, 2.4f, 36f));      // the platform, down to the ground
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 6f, 0), new Vector3(18f, 12f, 30f));
            P(tr, PrimitiveType.Cylinder, stone, new Vector3(0, 13f, 0), new Vector3(12f, 1.5f, 12f));      // the drum
            P(tr, PrimitiveType.Sphere, Metal(new Color(0.45f, 0.6f, 0.5f)), new Vector3(0, 14f, 0), new Vector3(12f, 10f, 12f));      // the green copper dome
            P(tr, PrimitiveType.Cube, stone, new Vector3(11f, 12f, 12f), new Vector3(4f, 24f, 4f));      // the bell tower
            P(tr, PrimitiveType.Cube, Metal(new Color(0.45f, 0.6f, 0.5f)), new Vector3(11f, 25f, 12f), new Vector3(4.4f, 2f, 4.4f));
            for (int c = 0; c < 6; c++) P(tr, PrimitiveType.Cylinder, stone, new Vector3(-7.5f + c * 3f, 4f, -15.8f), new Vector3(1.1f, 4f, 1.1f));      // the columns of the porch
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 8.4f, -15.8f), new Vector3(18f, 1.2f, 2.4f));
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 10f, -15.8f), new Vector3(16f, 2.2f, 2.2f), new Vector3(0, 0, 0));      // the pediment over the porch
            P(tr, PrimitiveType.Cube, stone, new Vector3(-4.2f, 10.8f, -15.8f), new Vector3(9f, 0.6f, 2.3f), new Vector3(0, 0, 14f));
            P(tr, PrimitiveType.Cube, stone, new Vector3(4.2f, 10.8f, -15.8f), new Vector3(9f, 0.6f, 2.3f), new Vector3(0, 0, -14f));
            for (int st = 0; st < 4; st++) P(tr, PrimitiveType.Cube, stone, new Vector3(0, 0.2f + st * 0.3f - 0.9f, -17.6f - st * 0.5f + 1.5f), new Vector3(20f - st, 0.3f, 1f));      // the steps
            var dark = Paint(new Color(0.12f, 0.12f, 0.14f), 0.6f); var gold = Metal(new Color(1.1f, 0.85f, 0.35f));
            for (int w = 0; w < 6; w++) { P(tr, PrimitiveType.Cube, dark, new Vector3(9.02f, 6f, -10f + w * 4f), new Vector3(0.05f, 3.4f, 1.4f), default, false); P(tr, PrimitiveType.Cube, dark, new Vector3(-9.02f, 6f, -10f + w * 4f), new Vector3(0.05f, 3.4f, 1.4f), default, false); }
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 2.6f, -15.02f), new Vector3(3f, 5f, 0.1f));      // the great door
            P(tr, PrimitiveType.Cylinder, stone, new Vector3(0, 19.6f, 0), new Vector3(2.2f, 1.4f, 2.2f));      // the lantern on the dome
            P(tr, PrimitiveType.Sphere, gold, new Vector3(0, 21.6f, 0), new Vector3(1.2f, 1.2f, 1.2f), default, false);
            P(tr, PrimitiveType.Cube, gold, new Vector3(11f, 27.6f, 12f), new Vector3(0.2f, 2.4f, 0.2f), default, false);
            for (int sv = 0; sv < 2; sv++) { P(tr, PrimitiveType.Cube, stone, new Vector3(sv == 0 ? -11f : 11f, 0.9f, -19f), new Vector3(1.6f, 1.8f, 1.6f)); P(tr, PrimitiveType.Capsule, stone, new Vector3(sv == 0 ? -11f : 11f, 3.2f, -19f), new Vector3(0.9f, 1.4f, 0.9f)); }      // statues by the steps
            for (int i = 0; i < 10; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Walk_Loop", new Vector3(-8f + i * 1.8f, 0.2f, -19f - (i % 3)), 0f, i % 4 == 0);
            v.look = L(v, new Vector3(0, 9f, -6f)); v.view = 52f;
        }

        // ------------------------------------------------------------ animals in town

        void DogOnLead()
        {
            var v = V("U11 walking the dog", 2, 10, () => Day || Dusk, G(centre), 300f); if (v == null || cv == null) return;
            var path = Street(21);
            Color[] coats = { new Color(0.55f, 0.38f, 0.2f), new Color(0.15f, 0.13f, 0.12f), new Color(0.85f, 0.8f, 0.7f) };
            for (int i = 0; i < 2; i++)
            {
                var w = Walker(v, "Walk_Loop", path, 1.1f, 0.15f + i * 0.2f);
                var holder = new GameObject("Dog"); holder.transform.SetParent(v.go.transform, false);
                var dgs = cv.MakeBeast(holder.transform, "dog", 0.55f, coats[(tribe.id + i) % coats.Length]);
                if (dgs != null) dgs.Keep("Walk", 1.3f);
                Walk(holder, path, 1.1f, Lane + 0.7f, 0.15f + i * 0.2f + 0.004f);
            }
            v.look = path.Count > 0 ? path[path.Count / 4] + Vector3.up * 0.8f : v.at; v.view = 8f;
        }

        void CatsOnSteps()
        {
            var v = Place("U12 cats on the steps", 3, 10, () => Day && Dry, 2f, 25f, 3f); if (v == null) return;
            var tr = v.go.transform;
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Cube, Pale, new Vector3(0, 0.1f + s * 0.18f, -s * 0.35f), new Vector3(2.6f, 0.2f + s * 0.36f, 0.4f + 0.01f), default, true);
            Color[] cc = { new Color(0.12f, 0.11f, 0.1f), new Color(0.85f, 0.55f, 0.25f), new Color(0.6f, 0.58f, 0.55f), new Color(0.92f, 0.9f, 0.86f) };
            for (int k = 0; k < 4; k++) Mesh(tr, Cat(cc[(k + tribe.id) % cc.Length]), VC, new Vector3(-0.9f + k * 0.6f, 0.2f + (k % 3) * 0.18f + 0.18f, -(k % 3) * 0.35f + 0.05f), k * 70f + 20f, 1.5f);
            Person(tr, "Idle_Loop", new Vector3(0.9f, 0, 0.8f), 200f, true);
            v.look = v.at + Vector3.up * 0.5f; v.view = 3.4f;
        }

        void Stables()
        {
            var v = Place("U13 the stables", 3, 6, () => true, 10f, 60f, 7f); if (v == null || cv == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.5f, -1.8f), new Vector3(10f, 3f, 0.2f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f), new Vector3(0, 3.2f, -0.6f), new Vector3(10.4f, 0.15f, 3f), new Vector3(-10f, 0, 0));
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Cube, Planks, new Vector3(-5f + s * 3.33f, 0.7f, -0.4f), new Vector3(0.12f, 1.4f, 2.6f));
            for (int h = 0; h < 3; h++)
            {
                var hold = new GameObject("H").transform; hold.SetParent(tr, false); hold.localPosition = new Vector3(-3.3f + h * 3.33f, 0, -0.6f);
                var st = cv.MakeSteed(hold, 60 + h); if (st != null) st.Keep("Idle", 1f);
            }
            var groom = Person(tr, "Walk_Carry_Loop", Vector3.zero, 0f);
            if (groom != null) { groom.transform.SetParent(v.go.transform, true); Walk(groom, new List<Vector3> { v.at + new Vector3(-4f, 0, 2f), v.at + new Vector3(4f, 0, 2f), v.at + new Vector3(-4f, 0, 2f) }, 0.9f, 0f, 0f); }
            for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cylinder, M("clay_plaster", new Color(0.85f, 0.75f, 0.4f)), new Vector3(5.6f, 0.45f, -0.5f + b * 1f), new Vector3(0.8f, 0.45f, 0.8f), new Vector3(0, 0, 90f));      // bales
            for (int s2 = 0; s2 < 5; s2++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-5f + s2 * 2.5f, 1.6f, 0.9f), new Vector3(0.18f, 1.6f, 0.18f));      // the posts holding the roof
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 3.1f, -1.2f), new Vector3(10f, 0.1f, 1.4f));      // the hay loft
            for (int h2 = 0; h2 < 6; h2++) P(tr, PrimitiveType.Cube, M("clay_plaster", new Color(0.9f, 0.78f, 0.42f)), new Vector3(-4f + h2 * 1.6f, 3.4f, -1.2f), new Vector3(1.2f, 0.5f, 0.9f), new Vector3(0, h2 * 13f, 0), false);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.3f, 1.4f), new Vector3(6f, 0.5f, 0.6f));      // the water trough
            P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.5f, 0.55f), 0.9f), new Vector3(0, 0.52f, 1.4f), new Vector3(5.8f, 0.04f, 0.5f), default, false);
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.9f, 0.82f, 0.55f), 0.05f, "Ground", 0.5f), new Vector3(0, 0.02f, -0.5f), new Vector3(10f, 0.04f, 2.8f), default, false);      // straw on the floor
            var led = new GameObject("Led").transform; led.SetParent(tr, false); led.localPosition = new Vector3(3.5f, 0, 3.2f); led.localRotation = Quaternion.Euler(0, 90f, 0);
            var ls = cv.MakeSteed(led, 77); if (ls != null) ls.Keep("Idle", 1f);
            Person(tr, "Idle_Talking_Loop", new Vector3(2.2f, 0, 3.4f), 90f);
            v.look = v.at + new Vector3(0, 1.4f, 1f); v.view = 12f;
        }

        void Zoo()
        {
            var v = Place("U14 the zoo", 5, 10, () => Day && (tribe.zoo || TestAll), 30f, 140f, 14f); if (v == null || cv == null) return;
            if (!Footprint(v, 16f, 10f)) return;
            var tr = v.go.transform;
            var bars = Metal(new Color(0.3f, 0.32f, 0.3f));
            string[] kinds = { "wolf", "stag", "alpaca", "fox" };
            float[] hts = { 0.9f, 1.5f, 1.6f, 0.5f };
            for (int e = 0; e < 4; e++)
            {
                var c = new Vector3(-12f + e * 8f, 0, 0);
                P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.85f, 0.88f, 0.75f), 0.05f, "Ground", 0.5f), c + new Vector3(0, 0.03f, 0), new Vector3(7f, 0.05f, 7f), default, false);
                for (int side = 0; side < 4; side++)
                    for (int k = 0; k < 14; k++)
                    {
                        float u = -3.5f + k * 0.5f;
                        var pos = side == 0 ? new Vector3(u, 0.8f, -3.5f) : side == 1 ? new Vector3(u, 0.8f, 3.5f) : side == 2 ? new Vector3(-3.5f, 0.8f, u) : new Vector3(3.5f, 0.8f, u);
                        if (side == 1 && Mathf.Abs(u) < 1.6f) continue;      // the glass at the front is open to the visitors' eyes
                        P(tr, PrimitiveType.Cylinder, bars, c + pos, new Vector3(0.05f, 0.8f, 0.05f), default, false);
                    }
                for (int n = 0; n < (e == 1 ? 1 : 2); n++)
                {
                    var hold = new GameObject(kinds[e]).transform; hold.SetParent(tr, false); hold.localPosition = c + new Vector3(-1f + n * 2f, 0, -0.5f + n); hold.localRotation = Quaternion.Euler(0, 160f + n * 50f, 0);
                    var b = cv.MakeBeast(hold, kinds[e], hts[e]); if (b != null) b.Keep("Idle", 1f);
                }
                for (int p = 0; p < 3; p++) Person(tr, p == 0 ? "Idle_Talking_Loop" : "Idle_Loop", c + new Vector3(-1f + p, 0, 5f), 180f, p != 0);
            }
            v.look = v.at + Vector3.up * 1f; v.view = 30f;
        }
    }
}
