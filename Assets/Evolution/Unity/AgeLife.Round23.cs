using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-three: winter and the holidays by age (carol singers at the door, the Christmas market, the
    /// New Year's pie with its coin, a snowball fight and a snowman, the blessing of the waters at Epiphany); shepherds and
    /// the mountains (the flock going up to the summer pastures, milking in the stone fold, the shepherd's hut); night life
    /// by age (the bouzouki club, the open-air cinema, the kiosk at night, the queue outside the club); wind moving
    /// through the town; and people looking up at fireworks, a plane, a rocket or a comet.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round23Builders()
        {
            yield return CarolSingers; yield return ChristmasMarket; yield return Vasilopita; yield return SnowballFight; yield return Epiphany;
            yield return FlockUp; yield return Sheepfold; yield return ShepherdHut;
            yield return BouzoukiClub; yield return OpenAirCinema; yield return KioskAtNight; yield return ClubQueue;
        }

        bool Yuletide => D >= 340 || D <= 6;
        static Material Fleece => StructureVisuals.Mat("clay_plaster", 3f, new Color(1.4f, 1.38f, 1.3f), 0.05f);

        /// <summary>A sheep (there is no sheep model: a woolly body on four thin legs with a dark face), now and then
        /// lowering its head to graze.</summary>
        Transform Sheep(Transform parent, Vector3 local, float yaw, int seed)
        {
            var s = new GameObject("Sheep").transform; s.SetParent(parent, false); s.localPosition = local; s.localRotation = Quaternion.Euler(0, yaw, 0);
            var face = Paint(seed % 5 == 0 ? new Color(0.12f, 0.1f, 0.09f) : new Color(0.85f, 0.8f, 0.72f), 0.2f);
            var wool = seed % 7 == 0 ? StructureVisuals.Mat("clay_plaster", 3f, new Color(0.35f, 0.28f, 0.22f), 0.05f) : Fleece;
            P(s, PrimitiveType.Sphere, wool, new Vector3(0, 0.55f, 0), new Vector3(0.55f, 0.5f, 0.85f));
            var head = new GameObject("Head").transform; head.SetParent(s, false); head.localPosition = new Vector3(0, 0.62f, 0.42f);
            P(head, PrimitiveType.Sphere, face, new Vector3(0, 0, 0.12f), new Vector3(0.2f, 0.22f, 0.3f), default, false);
            for (int l = 0; l < 4; l++) P(s, PrimitiveType.Cylinder, Paint(new Color(0.15f, 0.13f, 0.12f), 0.2f), new Vector3(l % 2 == 0 ? -0.15f : 0.15f, 0.16f, l < 2 ? 0.25f : -0.25f), new Vector3(0.06f, 0.16f, 0.06f), default, false);
            return s;
        }

        // ------------------------------------------------------------ winter and the holidays

        void CarolSingers()
        {
            var v = V("I1 carol singers at the doors", 3, 10, () => ((D >= 352 && D <= 354) || D >= 359 || D <= 0 || D == 5) && (Day || Dusk) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(233); ClearPath(path);
            // children going door to door with triangles, one with a paper boat or a lantern, a woman at her door with sweets
            GameObject first = null; var steel = Metal(new Color(0.85f, 0.85f, 0.88f));
            for (int i = 0; i < 4; i++)
            {
                var k = Walker(v, "Walk_Loop", path, 0.7f, 0.5f - i * 0.004f, true); if (k == null) continue; if (first == null) first = k;
                if (i != 2) { P(k.transform, PrimitiveType.Cube, steel, new Vector3(0.18f, 0.95f, 0.3f), new Vector3(0.02f, 0.22f, 0.02f), new Vector3(0, 0, 30f), false); P(k.transform, PrimitiveType.Cube, steel, new Vector3(0.24f, 0.95f, 0.3f), new Vector3(0.02f, 0.22f, 0.02f), new Vector3(0, 0, -30f), false); }      // the triangle
                else P(k.transform, PrimitiveType.Cube, GlowMat(era >= 5 ? new Color(1f, 0.85f, 0.5f) : new Color(1f, 0.6f, 0.3f), 1.6f), new Vector3(0.2f, 1.05f, 0.35f), new Vector3(0.35f, 0.18f, 0.12f), default, false);      // a lit boat / lantern
                P(k.transform, PrimitiveType.Cylinder, Cloth(Banner[i % Banner.Length]), new Vector3(0, 1.08f, 0), new Vector3(0.24f, 0.04f, 0.24f), default, false);      // woolly hats
            }
            if (path.Count >= 2)
            {
                var d = (path[1] - path[0]); d.y = 0f; d.Normalize(); var side = Vector3.Cross(Vector3.up, d);
                var at = Vector3.Lerp(path[0], path[1], 0.5f) + side * (Lane + 2f);
                var lady = Person(v.go.transform, "Idle_Talking_Loop", v.go.transform.InverseTransformPoint(at), Yaw(at, at - side) - v.go.transform.eulerAngles.y);
                if (lady != null) P(lady.transform, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.85f, 0.5f), 0.5f), new Vector3(0.2f, 1.0f, 0.3f), new Vector3(0.25f, 0.03f, 0.25f), default, false);      // a plate of sweets
            }
            if (first != null) LookAtWalker(v, first, 1f); v.view = 11f;
        }

        void ChristmasMarket()
        {
            var v = PlaceRetry("I2 the Christmas market", 5, 10, () => (Yuletide && (H > 15f || H < 0.5f)) || TestAll, 8f, 120f, 11f, 11f, 2f); if (v == null) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // the big tree hung with lights in the middle, wooden huts round it, strings of bulbs, a chestnut seller, a carousel from the modern age
            var fir = Paint(new Color(0.3f, 0.55f, 0.3f), 0.2f);
            for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, fir, new Vector3(0, 1.5f + k * 1.6f, 0), new Vector3(3.6f - k * 0.85f, 0.9f, 3.6f - k * 0.85f));
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.85f, 0.3f), 3f), new Vector3(0, 8.2f, 0), Vector3.one * 0.5f, default, false);      // the star
            Color[] bulbs = { new Color(1f, 0.3f, 0.25f), new Color(1f, 0.85f, 0.35f), new Color(0.35f, 0.6f, 1f), new Color(0.4f, 1f, 0.5f) };
            var lights = new List<Renderer>();
            for (int b = 0; b < 36; b++) { float a = b * 0.9f, y = 1.2f + b * 0.18f, r = 1.9f - y * 0.2f; var g = P(tr, PrimitiveType.Sphere, GlowMat(bulbs[b % 4], 2.4f), new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Vector3.one * 0.14f, default, false); lights.Add(g.GetComponent<Renderer>()); }
            for (int h = 0; h < 6; h++)
            {
                float a = h / 6f * Mathf.PI * 2f + 0.3f; var c = new Vector3(Mathf.Cos(a) * 7f, 0, Mathf.Sin(a) * 7f);
                var hut = new GameObject("Hut").transform; hut.SetParent(tr, false); hut.localPosition = c; hut.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg - 90f, 0);
                P(hut, PrimitiveType.Cube, Planks, new Vector3(0, 1.2f, 0.5f), new Vector3(2.4f, 2.4f, 1.4f));
                P(hut, PrimitiveType.Cube, Roof, new Vector3(0, 2.55f, 0.4f), new Vector3(2.8f, 0.2f, 1.9f), new Vector3(-12f, 0, 0));
                P(hut, PrimitiveType.Cube, GlowMat(new Color(1f, 0.82f, 0.5f), 1.2f), new Vector3(0, 1.3f, -0.21f), new Vector3(2f, 0.9f, 0.02f), default, false);      // the lit counter
                P(hut, PrimitiveType.Cube, Cloth(Banner[h % Banner.Length]), new Vector3(0, 0.9f, -0.25f), new Vector3(2.2f, 0.2f, 0.1f), default, false);
                Person(hut, "Idle_Loop", new Vector3(0, 0, 0.6f), 180f);
                Person(tr, h % 2 == 0 ? "Idle_Talking_Loop" : "Walk_Loop", c * 0.7f + new Vector3(0.6f, 0, 0), h * 60f, h == 3);
            }
            Fire(tr, new Vector3(4f, 0.8f, -3.5f), 0.25f); P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.22f)), new Vector3(4f, 0.45f, -3.5f), new Vector3(0.6f, 0.45f, 0.6f));      // the chestnut brazier
            Person(tr, "Idle_Loop", new Vector3(4.8f, 0, -3.8f), 270f);
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < lights.Count; i++) if (lights[i] != null) lights[i].enabled = ((int)(t * 2f) + i) % 3 != 0; };      // the lights twinkle
            v.look = L(v, new Vector3(0, 2.5f, 0)); v.view = 20f;
        }

        void Vasilopita()
        {
            var v = PlaceRetry("I3 cutting the New Year's pie", 3, 10, () => (D <= 1 && H > 0f && H < 14f) || HolidayNow == "new year" || TestAll, 4f, 60f, 6f, 6f, 2f); if (v == null) return;
            Paved(v, 6f); FaceFront(v); var tr = v.go.transform;
            // a room cut open: the family round the table, the father cutting the round pie with the year on it, a lit tree or a boat in the corner
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.05f, 0), new Vector3(6f, 0.1f, 5f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.5f, 2.5f), new Vector3(6f, 3f, 0.2f)); P(tr, PrimitiveType.Cube, Whitewash, new Vector3(-3f, 1.5f, 0), new Vector3(0.2f, 3f, 5f));
            Table(tr, new Vector3(0, 0, 0.5f), 2f, 1.1f, Wood, Wood, Cloth(new Color(1.1f, 1.05f, 0.95f)));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.7f, 0.35f), 0.4f), new Vector3(0, 0.82f, 0.5f), new Vector3(0.55f, 0.05f, 0.55f), default, false);      // the pie
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 0.95f, 0.8f), 0.3f), new Vector3(0, 0.86f, 0.5f), new Vector3(0.3f, 0.005f, 0.3f), default, false);
            var coin = P(tr, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.85f, 0.35f)), new Vector3(0.12f, 0.9f, 0.45f), new Vector3(0.06f, 0.005f, 0.06f), default, false);
            for (int s = 0; s < 6; s++) { float x = -0.9f + (s % 3) * 0.9f; bool near = s < 3; Person(tr, s == 1 ? "Idle_Loop" : "Sitting_Idle_Loop", new Vector3(x, 0.1f, near ? -0.3f : 1.3f), near ? 0f : 180f, s == 2 || s == 4); }
            if (era >= 5)
            {
                var fir = Paint(new Color(0.3f, 0.55f, 0.3f), 0.2f);
                for (int k = 0; k < 3; k++) P(tr, PrimitiveType.Cylinder, fir, new Vector3(-2.3f, 0.5f + k * 0.5f, 1.8f), new Vector3(1f - k * 0.25f, 0.3f, 1f - k * 0.25f));
                for (int b = 0; b < 10; b++) P(tr, PrimitiveType.Sphere, GlowMat(b % 2 == 0 ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.35f), 2f), new Vector3(-2.3f + Mathf.Cos(b) * 0.4f, 0.5f + b * 0.12f, 1.8f + Mathf.Sin(b) * 0.4f), Vector3.one * 0.08f, default, false);
            }
            else { P(tr, PrimitiveType.Cube, Wood, new Vector3(-2.3f, 0.9f, 1.8f), new Vector3(0.3f, 0.2f, 0.8f)); P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-2.3f, 1.3f, 1.8f), new Vector3(0.03f, 0.4f, 0.03f), default, false); }      // the little wooden boat of the old ages
            float t = 0f;
            v.tick = dt => { t += dt; coin.transform.localPosition = new Vector3(0.12f, 0.9f + Mathf.Abs(Mathf.Sin(t * 0.8f)) * 0.08f, 0.45f); };
            v.look = L(v, new Vector3(0, 1f, 0.5f)); v.view = 8f;
        }

        void SnowballFight()
        {
            var v = PlaceRetry("I4 a snowball fight and a snowman", 2, 10, () => (world.snow > 0.3f && Day) || TestAll, 4f, 60f, 7f, 7f, 2f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var snow = Paint(new Color(1.2f, 1.2f, 1.22f), 0.3f);
            P(tr, PrimitiveType.Cylinder, snow, new Vector3(0, 0.02f, 0), new Vector3(12f, 0.02f, 9f), default, false);      // the trampled snow
            // the snowman: three balls, coal eyes, a carrot nose, a scarf and a hat
            P(tr, PrimitiveType.Sphere, snow, new Vector3(3f, 0.45f, 2f), Vector3.one * 0.9f); P(tr, PrimitiveType.Sphere, snow, new Vector3(3f, 1.15f, 2f), Vector3.one * 0.65f); P(tr, PrimitiveType.Sphere, snow, new Vector3(3f, 1.65f, 2f), Vector3.one * 0.45f);
            foreach (float x in new[] { -0.08f, 0.08f }) P(tr, PrimitiveType.Sphere, Paint(new Color(0.05f, 0.05f, 0.05f), 0.5f), new Vector3(3f + x, 1.72f, 1.8f), Vector3.one * 0.05f, default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1.05f, 0.5f, 0.12f), 0.4f), new Vector3(3f, 1.64f, 1.72f), new Vector3(0.05f, 0.1f, 0.05f), new Vector3(90f, 0, 0), false);
            P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.8f, 0.15f, 0.12f)), new Vector3(3f, 1.42f, 2f), new Vector3(0.5f, 0.06f, 0.5f), default, false);
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.4f), new Vector3(3f, 1.95f, 2f), new Vector3(0.3f, 0.15f, 0.3f), default, false);
            // two sides of children behind little walls of snow, balls flying between them
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, snow, new Vector3(-3f, 0.3f, s == 0 ? -2f : 2.5f), new Vector3(3f, 0.6f, 0.5f));
            for (int k = 0; k < 6; k++) Person(tr, k % 3 == 1 ? "Crouch_Idle_Loop" : "Idle_Loop", new Vector3(-4.2f + (k % 3) * 1.2f, 0, k < 3 ? -2.8f : 3.3f), k < 3 ? 0f : 180f, true);
            var balls = new List<Transform>(); for (int b = 0; b < 4; b++) balls.Add(P(tr, PrimitiveType.Sphere, snow, Vector3.zero, Vector3.one * 0.14f, default, false).transform);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int b = 0; b < balls.Count; b++)
                {
                    float u = Mathf.Repeat(t * 0.7f + b * 0.27f, 1f); bool fwd = b % 2 == 0;
                    float z = Mathf.Lerp(fwd ? -2.6f : 3.1f, fwd ? 3.1f : -2.6f, u);
                    balls[b].localPosition = new Vector3(-4.2f + b * 0.8f, 1.2f + Mathf.Sin(u * Mathf.PI) * 1.4f, z);
                }
            };
            v.look = L(v, new Vector3(-1f, 0.9f, 0.5f)); v.view = 11f;
        }

        void Epiphany()
        {
            if (!In(3, 10) || !CoastAny(out var shore, out var dir, -160f, 420f, -760f)) return;
            var v = V("I5 the blessing of the waters at Epiphany", 3, 10, () => (D == 5 && H > 9f && H < 13f) || TestAll, G(shore), 500f); if (v == null || Crowded(v, 26f)) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            float sea = Sea - v.at.y;
            // the priest in gold at the water's edge, the cross on its ribbon thrown out, young men diving after it, a crowd behind, a white dove
            var priest = Person(tr, "Idle_Loop", new Vector3(0, 0, 0.5f), 0f);
            if (priest != null) { Dress(priest, Cloth(new Color(1.1f, 0.9f, 0.45f)), true); P(priest.transform, PrimitiveType.Cylinder, Cloth(new Color(0.1f, 0.1f, 0.1f)), new Vector3(0, 1.85f, 0), new Vector3(0.28f, 0.14f, 0.28f), default, false); }
            var cross = new GameObject("Cross").transform; cross.SetParent(tr, false);
            P(cross, PrimitiveType.Cube, Metal(new Color(1.1f, 0.85f, 0.35f)), Vector3.zero, new Vector3(0.05f, 0.35f, 0.05f), default, false); P(cross, PrimitiveType.Cube, Metal(new Color(1.1f, 0.85f, 0.35f)), new Vector3(0, 0.07f, 0), new Vector3(0.22f, 0.05f, 0.05f), default, false);
            var divers = new List<Transform>();
            for (int d = 0; d < 5; d++) { var p = Person(tr, "Jog_Fwd_Loop", new Vector3(-4f + d * 2f, sea - 0.9f, 6f + (d % 2) * 1.5f), 0f); if (p != null) divers.Add(p.transform); }
            for (int c = 0; c < 10; c++) Person(tr, c % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-6f + c * 1.3f, 0, -3f - (c % 2) * 1.2f), 0f, c == 4);
            var flag = P(tr, PrimitiveType.Cube, Paint(new Color(0.35f, 0.55f, 1.1f), 0.3f), new Vector3(-3f, 2.6f, -1.5f), new Vector3(0.8f, 0.5f, 0.02f), default, false);
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-3.42f, 1.6f, -1.5f), new Vector3(0.04f, 1.6f, 0.04f), default, false);
            var dove = P(tr, PrimitiveType.Sphere, Paint(new Color(1.2f, 1.2f, 1.2f), 0.3f), Vector3.zero, new Vector3(0.18f, 0.15f, 0.3f), default, false).transform;
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; float u = Mathf.Repeat(t / 10f, 1f);
                // the throw, the swim, the cross held up
                float arc = Mathf.Clamp01(u / 0.25f);
                cross.localPosition = u < 0.25f ? Vector3.Lerp(new Vector3(0.3f, 1.6f, 0.8f), new Vector3(0, sea, 8f), arc) + Vector3.up * Mathf.Sin(arc * Mathf.PI) * 3f : new Vector3(0, sea + (u > 0.75f ? 1.6f : 0.05f), 8f);
                for (int d = 0; d < divers.Count; d++) { var p = divers[d].localPosition; p.z = Mathf.Lerp(6f + (d % 2) * 1.5f, 8f - Mathf.Abs(d - 2) * 0.6f, Mathf.Clamp01((u - 0.2f) / 0.5f)); p.x = Mathf.Lerp(-4f + d * 2f, (d - 2) * 0.7f, Mathf.Clamp01((u - 0.2f) / 0.5f)); divers[d].localPosition = p; }
                dove.localPosition = new Vector3(Mathf.Cos(t) * 4f, 5f + Mathf.Sin(t * 1.3f), 3f + Mathf.Sin(t) * 3f);
                flag.transform.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3f) * 15f, 0);
            };
            v.look = L(v, new Vector3(0, 1.2f, 4f)); v.view = 15f; SeaView(v);
        }

        // ------------------------------------------------------------ shepherds and the mountains

        /// <summary>The highest open ground near the town (the summer pastures), or false.</summary>
        bool HighSpot(float r0, float r1, out Vec2 best)
        {
            best = default; float bh = float.MinValue;
            for (int k = 0; k < 60; k++)
            {
                float a = k * 2.399f, r = r0 + (r1 - r0) * (k / 60f);
                var q = centre + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (!world.IsWalkable(q) || world.IsWaterAt(q) || Railway.NearAny(q, 14f)) continue;
                float h = world.HeightAt(q), h2 = world.HeightAt(q + new Vec2(6f, 0f)), h3 = world.HeightAt(q + new Vec2(0f, 6f));
                if (Mathf.Abs(h2 - h) > 3f || Mathf.Abs(h3 - h) > 3f) continue;
                bool clash = false; foreach (var o in vigs) if ((new Vector2(o.at.x - q.x, o.at.z - q.y)).sqrMagnitude < 24f * 24f) { clash = true; break; }
                if (clash) continue;
                if (h > bh) { bh = h; best = q; }
            }
            return bh > float.MinValue;
        }

        void FlockUp()
        {
            var v = PlaceRetry("I6 the flock going up to the summer pastures", 2, 10, () => ((D >= 120 && D <= 140) || (D >= 280 && D <= 300)) && Day || TestAll, 80f, 300f, 12f, 12f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // a path up the hill; the flock streaming along it with bells, the shepherd with his crook in front, dogs at the sides, mules with the gear
            var path = new List<Vector3>(); for (int k = 0; k <= 10; k++) path.Add(L(v, new Vector3(-12f + k * 2.4f, 0, Mathf.Sin(k * 0.6f) * 2f)));
            for (int k = 0; k < path.Count; k++) { var p = path[k]; p.y = world.HeightAt(new Vec2(p.x, p.z)); path[k] = p; }
            var flock = new List<Transform>();
            for (int s = 0; s < 24; s++) flock.Add(Sheep(tr, Vector3.zero, 90f, s + tribe.id));
            var shep = Person(tr, "Walk_Loop", Vector3.zero, 90f);
            if (shep != null) P(shep.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.9f, 0.2f), new Vector3(0.04f, 0.9f, 0.04f), default, false);
            var mule = Beast(tr, "horse", Vector3.zero, 90f, 0.7f, new Color(0.35f, 0.28f, 0.22f), "Walk");
            Beast(tr, "dog", new Vector3(0, 0, -2.5f), 90f, 0.8f, new Color(0.9f, 0.88f, 0.82f), "Walk");
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int s = 0; s < flock.Count; s++)
                {
                    float u = Mathf.Repeat(t * 0.03f - s * 0.012f, 1f) * (path.Count - 1); int i = Mathf.Min((int)u, path.Count - 2);
                    var w = Vector3.Lerp(path[i], path[i + 1], u - i) + new Vector3(0, 0, ((s * 37) % 9 - 4) * 0.35f);
                    flock[s].position = w; var d = path[i + 1] - path[i]; d.y = 0f; flock[s].rotation = Quaternion.LookRotation(d);
                }
                if (shep != null) { float u = Mathf.Repeat(t * 0.03f + 0.03f, 1f) * (path.Count - 1); int i = Mathf.Min((int)u, path.Count - 2); shep.transform.position = Vector3.Lerp(path[i], path[i + 1], u - i); var d = path[i + 1] - path[i]; d.y = 0f; shep.transform.rotation = Quaternion.LookRotation(d); }
            };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 22f;
        }

        void Sheepfold()
        {
            var v = PlaceRetry("I7 milking in the stone sheepfold", 2, 10, () => (H > 5f && H < 8.5f) || (H > 17f && H < 19.5f) || TestAll, 60f, 260f, 9f, 9f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // a ring of dry-stone wall, the sheep crowded in, a narrow gap where two shepherds sit milking into pails
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(1f, 0.95f, 0.88f), 0.08f);
            for (int k = 0; k < 20; k++) { if (k == 15) continue; float a = k / 20f * Mathf.PI * 2f; P(tr, PrimitiveType.Cube, stone, new Vector3(Mathf.Cos(a) * 5f, 0.6f, Mathf.Sin(a) * 5f), new Vector3(1.7f, 1.2f, 0.6f), new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0)); }
            for (int s = 0; s < 18; s++) { float a = s * 2.4f, r = 0.8f + (s % 4) * 0.9f; Sheep(tr, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), s * 47f, s + 3); }
            float ga = 15 / 20f * Mathf.PI * 2f; var gap = new Vector3(Mathf.Cos(ga) * 5f, 0, Mathf.Sin(ga) * 5f);
            for (int m = 0; m < 2; m++)
            {
                var pos = gap * 1.15f + new Vector3(m * 1.2f - 0.6f, 0, 0);
                Person(tr, "Sitting_Idle_Loop", pos, Yaw(pos, gap) );
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.8f, 0.82f)), pos + (gap - pos).normalized * 0.5f + new Vector3(0, 0.15f, 0), new Vector3(0.28f, 0.15f, 0.28f), default, false);
            }
            Beast(tr, "dog", gap * 1.5f + new Vector3(1.5f, 0, 0), 30f, 0.8f, new Color(0.25f, 0.2f, 0.15f));
            v.look = L(v, new Vector3(0, 0.8f, 0)); v.view = 14f;
        }

        void ShepherdHut()
        {
            if (!In(2, 10) || !HighSpot(200f, 700f, out var hs)) return;
            var v = V("I8 the shepherd's hut on the mountain", 2, 10, () => (D > 110 && D < 300) || TestAll, G(hs), 700f); if (v == null || !Settle(v, 7f, 3f)) return;
            FaceFront(v); var tr = v.go.transform;
            // a low stone hut with a roof of slabs, smoke from the fire inside, the copper pot for cheese, fleeces drying, bells on a nail
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.2f, new Color(1f, 0.95f, 0.88f), 0.08f);
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 1.1f, 2f), new Vector3(4f, 2.2f, 3f));
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("stacked_stone_wall", 0.8f, new Color(0.75f, 0.72f, 0.68f), 0.08f), new Vector3(0, 2.35f, 2f), new Vector3(4.4f, 0.3f, 3.4f), new Vector3(-6f, 0, 0));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.06f, 0.05f, 0.04f), 0.1f), new Vector3(0.6f, 0.8f, 0.49f), new Vector3(0.8f, 1.5f, 0.02f), default, false);      // the doorway
            Smoke(tr, new Vector3(-1.2f, 2.7f, 2.2f), 3f, 0.8f, new Color(0.75f, 0.75f, 0.78f, 0.5f), 5f, 0.6f);
            Fire(tr, new Vector3(-1.5f, 0.2f, -0.8f), 0.35f);
            P(tr, PrimitiveType.Sphere, Copper, new Vector3(-1.5f, 0.75f, -0.8f), new Vector3(0.8f, 0.6f, 0.8f));
            for (int k = 0; k < 3; k++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-1.5f + Mathf.Cos(k * 2.1f) * 0.45f, 0.8f, -0.8f + Mathf.Sin(k * 2.1f) * 0.45f), new Vector3(0.04f, 0.8f, 0.04f), new Vector3(Mathf.Sin(k * 2.1f) * 20f, 0, -Mathf.Cos(k * 2.1f) * 20f), false);
            for (int f = 0; f < 3; f++) P(tr, PrimitiveType.Cube, Fleece, new Vector3(1.6f + f * 0.2f, 0.9f, 0.3f + f * 0.6f), new Vector3(0.05f, 0.8f, 0.6f), default, false);
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(2.5f, 0.6f, 0.9f), new Vector3(0.05f, 0.6f, 0.05f), default, false); P(tr, PrimitiveType.Cylinder, Wood, new Vector3(1.4f, 0.6f, 0.9f), new Vector3(0.05f, 0.6f, 0.05f), default, false);
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.05f, 0.9f), 0.3f), new Vector3(-3f + c * 0.35f, 0.9f, 0.9f), new Vector3(0.28f, 0.1f, 0.28f), default, false);      // cheeses on a board
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-2.5f, 0.8f, 0.9f), new Vector3(1.6f, 0.05f, 0.4f), default, false);
            Person(tr, "Sitting_Idle_Loop", new Vector3(-0.6f, 0, -0.8f), 270f);
            Person(tr, "Idle_Loop", new Vector3(2f, 0, -1.2f), 200f, true);
            for (int s = 0; s < 8; s++) Sheep(tr, new Vector3(-5f + (s % 4) * 2.2f, 0, -4f - (s / 4) * 1.8f), s * 50f, s + 11);
            Beast(tr, "dog", new Vector3(1.2f, 0, -2.5f), 160f, 0.85f, new Color(0.9f, 0.88f, 0.82f));
            v.look = L(v, new Vector3(0, 1.2f, 0.5f)); v.view = 14f;
        }

        // ------------------------------------------------------------ night life by age

        void BouzoukiClub()
        {
            var v = PlaceRetry("I9 the bouzouki night", 6, 8, () => (Night && (Wd == 5 || Wd == 6)) || TestAll, 10f, 120f, 9f, 9f, 2f); if (v == null || !Footprint(v, 7f, 5f)) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            // a hall cut open: the stage with the band (bouzoukis, a singer at the microphone), tables crowded with bottles, plates flying, flowers thrown, a man dancing the zeibekiko
            P(tr, PrimitiveType.Cube, Paint(new Color(0.6f, 0.4f, 0.32f), 0.5f), new Vector3(0, 0.05f, 0), new Vector3(12f, 0.1f, 9f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.55f, 0.32f, 0.38f), 0.3f), new Vector3(0, 2f, 4.5f), new Vector3(12f, 4f, 0.2f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.22f, 0.26f), 0.5f), new Vector3(0, 0.4f, 3f), new Vector3(6f, 0.6f, 2.6f));      // the stage
            for (int m = 0; m < 4; m++)
            {
                var mu = Person(tr, m == 0 ? "Idle_Loop" : "Sitting_Idle_Loop", new Vector3(-2.2f + m * 1.5f, 0.7f, 3.3f), 180f);
                if (mu != null && m > 0) { P(mu.transform, PrimitiveType.Sphere, Wood, new Vector3(0.1f, 0.75f, 0.3f), new Vector3(0.3f, 0.12f, 0.32f), default, false); P(mu.transform, PrimitiveType.Cube, Wood, new Vector3(0.35f, 0.85f, 0.3f), new Vector3(0.5f, 0.04f, 0.04f), new Vector3(0, 0, 15f), false); }
            }
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.2f, 0.22f)), new Vector3(-2.2f, 1.4f, 2.9f), new Vector3(0.02f, 0.7f, 0.02f), default, false);      // the microphone stand
            var spot = GlowMat(new Color(1f, 0.55f, 0.8f), 1.6f);
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Sphere, spot, new Vector3(-3f + s * 3f, 3.8f, 3.5f), Vector3.one * 0.3f, default, false);
            var green = Paint(new Color(0.15f, 0.4f, 0.2f), 0.9f);
            for (int t0 = 0; t0 < 4; t0++)
            {
                var c = new Vector3(-4f + (t0 % 2) * 8f, 0, -0.5f - (t0 / 2) * 2.5f);
                Table(tr, c, 1.4f, 1f, Cloth(new Color(1.1f, 1.08f, 1f)), Metal(new Color(0.3f, 0.3f, 0.3f)));
                for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cylinder, green, c + new Vector3(-0.3f + b * 0.3f, 0.9f, 0), new Vector3(0.08f, 0.15f, 0.08f), default, false);
                for (int p2 = 0; p2 < 3; p2++) Person(tr, p2 == 1 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(-0.6f + p2 * 0.6f, 0, -0.8f), 0f);
            }
            var dancer = Person(tr, "Dance_Loop", new Vector3(0, 0.1f, 0.5f), 180f);
            // plates arcing through the air and breaking on the floor, a shower of carnations
            var plateM = Paint(new Color(1.15f, 1.15f, 1.12f), 0.6f); var flower = Paint(new Color(1.1f, 0.2f, 0.25f), 0.3f);
            var plates = new List<Transform>(); for (int p3 = 0; p3 < 4; p3++) plates.Add(P(tr, PrimitiveType.Cylinder, plateM, Vector3.zero, new Vector3(0.25f, 0.01f, 0.25f), default, false).transform);
            for (int sh = 0; sh < 24; sh++) P(tr, PrimitiveType.Cube, plateM, new Vector3(-1f + (sh % 6) * 0.35f, 0.11f, 0.2f + (sh / 6) * 0.3f), new Vector3(0.1f, 0.01f, 0.07f), new Vector3(0, sh * 37f, 0), false);      // broken pieces
            var petals = new List<Transform>(); for (int f = 0; f < 20; f++) petals.Add(P(tr, PrimitiveType.Sphere, flower, Vector3.zero, Vector3.one * 0.08f, default, false).transform);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                for (int i = 0; i < plates.Count; i++) { float u = Mathf.Repeat(t * 0.6f + i * 0.25f, 1f); plates[i].localPosition = Vector3.Lerp(new Vector3(-4f + i * 2.5f, 1.2f, -1f), new Vector3(-0.5f + i * 0.3f, 0.12f, 0.5f), u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.2f; plates[i].Rotate(0, 0, 300f * dt); }
                for (int f = 0; f < petals.Count; f++) { float u = Mathf.Repeat(t * 0.25f + f * 0.05f, 1f); petals[f].localPosition = new Vector3(-1.5f + (f % 5) * 0.7f + Mathf.Sin(t + f) * 0.2f, 3f - u * 2.9f, 0.5f + (f / 5) * 0.2f); }
                if (dancer != null) dancer.transform.localRotation = Quaternion.Euler(0, 180f + t * 40f, 0);
            };
            v.look = L(v, new Vector3(0, 1.2f, 1f)); v.view = 13f;
        }

        void OpenAirCinema()
        {
            var v = PlaceRetry("I10 the open-air cinema", 5, 10, () => (Summer && (H > 20.8f || H < 1f)) || TestAll, 8f, 140f, 11f, 11f, 2f); if (v == null || !Footprint(v, 8f, 7f)) return;
            Paved(v, 11f); FaceFront(v); var tr = v.go.transform;
            // whitewashed walls round a yard, the big screen on the far wall, rows of folding chairs, the projection beam, jasmine and bougainvillea on the walls
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 3f, 7f), new Vector3(14f, 6f, 0.4f));
            foreach (float x in new[] { -7f, 7f }) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(x, 1.5f, 0), new Vector3(0.3f, 3f, 14f));
            var screen = P(tr, PrimitiveType.Cube, GlowMat(new Color(0.75f, 0.8f, 0.9f), 1.2f), new Vector3(0, 3.6f, 6.75f), new Vector3(9f, 4f, 0.05f), default, false).GetComponent<Renderer>();
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 8; c++)
                {
                    var at = new Vector3(-4.2f + c * 1.2f, 0, 2.5f - r * 1.4f);
                    P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.45f, 0.35f), 0.4f), at + new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.05f, 0.5f), default, false);
                    if ((r * 8 + c) % 3 != 2) Person(tr, (r + c) % 4 == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", at, 0f, (r + c) % 5 == 0);
                }
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, -6.5f), new Vector3(2.5f, 3.6f, 2f));      // the projection box
            var beam = GlowMat(new Color(0.55f, 0.6f, 0.75f), 0.12f);
            var ray = P(tr, PrimitiveType.Cube, beam, new Vector3(0, 3.1f, 0.1f), new Vector3(0.5f, 0.4f, 13f), new Vector3(-2.5f, 0, 0), false).GetComponent<Renderer>();
            for (int f = 0; f < 18; f++) P(tr, PrimitiveType.Sphere, Paint(f % 2 == 0 ? new Color(1.2f, 1.2f, 1.15f) : new Color(1.1f, 0.35f, 0.75f), 0.2f), new Vector3(f < 9 ? -6.8f : 6.8f, 1f + (f % 3) * 0.6f, -5f + (f % 9) * 1.3f), new Vector3(0.3f, 0.5f, 0.6f), default, false);      // jasmine and bougainvillea
            var ice = Person(tr, "Walk_Loop", new Vector3(-6f, 0, 0), 0f);      // the boy selling drinks between the rows
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                if (screen != null) { float k = 0.8f + 0.2f * Mathf.PerlinNoise(t * 3f, 0f); screen.material.SetFloat("_Intensity", 1.2f * k); }      // the picture flickers
                if (ice != null) ice.transform.localPosition = new Vector3(-6f, 0, Mathf.PingPong(t * 0.6f, 8f) - 5f);
            };
            v.look = L(v, new Vector3(0, 2f, 2f)); v.view = 17f;
        }

        void KioskAtNight()
        {
            var v = PlaceRetry("I11 the kiosk late at night", 5, 10, () => Night || Dusk || TestAll, 4f, 50f, 5f, 5f, 2f); if (v == null) return;
            Paved(v, 5f); FaceFront(v); var tr = v.go.transform;
            // the little lit box on the corner hung all over with papers and sweets, the fridge glowing, the owner inside, a scooter and a customer buying cigarettes
            var green = Paint(new Color(0.35f, 0.7f, 0.5f), 0.5f);
            P(tr, PrimitiveType.Cube, green, new Vector3(0, 1.25f, 0.5f), new Vector3(1.8f, 2.5f, 1.6f));
            P(tr, PrimitiveType.Cube, green, new Vector3(0, 2.6f, 0.3f), new Vector3(2.6f, 0.15f, 2.4f));      // the overhanging roof
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.92f, 0.75f), 1.6f), new Vector3(0, 1.5f, -0.31f), new Vector3(1.4f, 1f, 0.02f), default, false);      // the lit window
            for (int m = 0; m < 14; m++) P(tr, PrimitiveType.Cube, Paint(Banner[m % Banner.Length] * 1.15f, 0.5f), new Vector3(-0.85f + (m % 7) * 0.28f, 0.5f + (m / 7) * 0.35f, -0.32f), new Vector3(0.22f, 0.28f, 0.02f), default, false);      // magazines and sweets
            for (int p = 0; p < 6; p++) P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.05f), 0.3f), new Vector3(0.93f, 0.6f + (p % 3) * 0.55f, 0.1f + (p / 3) * 0.7f), new Vector3(0.02f, 0.4f, 0.55f), default, false);      // newspapers on the side
            P(tr, PrimitiveType.Cube, GlowMat(new Color(0.75f, 0.85f, 1f), 0.7f), new Vector3(-1.5f, 0.9f, 0.4f), new Vector3(0.7f, 1.8f, 0.6f), default, false);      // the fridge outside
            Person(tr, "Idle_Loop", new Vector3(0, 0.3f, 0.5f), 180f);
            Person(tr, "Idle_Talking_Loop", new Vector3(0.2f, 0, -1.1f), 0f);
            P(tr, PrimitiveType.Cube, Paint(new Color(0.75f, 0.15f, 0.12f), 0.6f), new Vector3(2f, 0.45f, -1f), new Vector3(0.35f, 0.5f, 1.4f)); foreach (float z in new[] { -1.6f, -0.4f }) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.08f, 0.08f, 0.08f), 0.3f), new Vector3(2f, 0.22f, z), new Vector3(0.44f, 0.05f, 0.44f), new Vector3(0, 0, 90f), false);      // the scooter
            v.look = L(v, new Vector3(0, 1.2f, 0f)); v.view = 7f;
        }

        void ClubQueue()
        {
            var v = V("I12 the queue outside the club", 7, 10, () => (Night && (Wd == 5 || Wd == 6)) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(257); ClearPath(path); if (path.Count < 2) return;
            // a black door with a neon sign and a rope line, the bouncer with folded arms, a queue along the pavement, a taxi dropping off
            var d = path[1] - path[0]; d.y = 0f; d.Normalize(); var side = Vector3.Cross(Vector3.up, d);
            var door = Vector3.Lerp(path[0], path[1], 0.5f) + side * (Lane + 3.2f); door.y = Mathf.Max(door.y, world.HeightAt(new Vec2(door.x, door.z)));
            var tr = v.go.transform; float face = Yaw(door, door - side) - tr.eulerAngles.y;
            var club = new GameObject("Club").transform; club.SetParent(tr, false); club.position = door; club.localRotation = Quaternion.Euler(0, face, 0);
            P(club, PrimitiveType.Cube, Paint(new Color(0.05f, 0.05f, 0.06f), 0.6f), new Vector3(0, 1.3f, -0.6f), new Vector3(1.6f, 2.6f, 0.2f));
            P(club, PrimitiveType.Cube, GlowMat(new Color(1f, 0.25f, 0.8f), 2.6f), new Vector3(0, 3.1f, -0.55f), new Vector3(2.6f, 0.45f, 0.05f), default, false);
            P(club, PrimitiveType.Cube, GlowMat(new Color(0.3f, 0.8f, 1f), 2.2f), new Vector3(0, 3.5f, -0.55f), new Vector3(1.8f, 0.08f, 0.05f), default, false);
            for (int k = 0; k < 5; k++) P(club, PrimitiveType.Cylinder, Metal(new Color(1.05f, 0.85f, 0.35f)), new Vector3(1.2f + k * 1.2f, 0.45f, 0.5f), new Vector3(0.06f, 0.45f, 0.06f), default, false);
            P(club, PrimitiveType.Cube, Cloth(new Color(0.65f, 0.1f, 0.12f)), new Vector3(3.6f, 0.75f, 0.5f), new Vector3(4.8f, 0.05f, 0.05f), default, false);      // the rope
            var bouncer = Person(club, "Idle_FoldArms_Loop", new Vector3(0.9f, 0, 0.6f), 0f);
            if (bouncer != null) Dress(bouncer, Cloth(new Color(0.06f, 0.06f, 0.07f)), false);
            for (int q = 0; q < 9; q++) { var p = Person(club, q % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(1.6f + q * 0.7f, 0, 1f), 270f + (q % 2) * 30f); if (p != null && era >= 8 && q % 3 == 1) P(p.transform, PrimitiveType.Cube, GlowMat(new Color(0.75f, 0.85f, 1f), 1.6f), new Vector3(0.05f, 1.45f, 0.35f), new Vector3(0.08f, 0.15f, 0.01f), default, false); }
            P(club, PrimitiveType.Cube, Paint(new Color(1.05f, 0.85f, 0.15f), 0.6f), new Vector3(3f, 0.75f, 3.2f), new Vector3(1.8f, 1.1f, 4.2f));      // the taxi at the kerb
            P(club, PrimitiveType.Cube, GlowMat(new Color(1f, 1f, 0.85f), 1.5f), new Vector3(3f, 1.42f, 3.2f), new Vector3(0.6f, 0.15f, 0.3f), default, false);
            v.look = door + Vector3.up * 1.3f + side * 1.5f; v.view = 12f; v.camDir = d;      // seen along the street (from the usual corner the camera was inside a block)
        }
    }
}
