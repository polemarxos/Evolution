using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eleven in the towns: the elders' council, the king's court, a candidate on a box before the vote, the
    /// parliament house, a protest march; the town crier, the paper boy, the radio on the porch, the televisions in a shop
    /// window; newcomers arriving with their carts; the evening walk, lunch on the benches; and the seasons: winter
    /// lights, the summer market, harvest stalls and shovelling snow.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round11Builders()
        {
            yield return EldersCouncil; yield return KingsCourt; yield return Candidate; yield return ParliamentHouse; yield return ProtestMarch;
            yield return TownCrier; yield return Newsstand; yield return RadioPorch; yield return TvWindow; yield return Newcomers;
            yield return EveningStroll; yield return LunchBenches; yield return WinterLights; yield return SummerMarket; yield return HarvestStalls; yield return SnowShovels;
        }

        /// <summary>Clears the wild trees and bushes along a street a scene walks (the forest test worlds hid them).</summary>
        void ClearPath(List<Vector3> path)
        {
            var wv = GetComponent<WorldView>(); if (wv == null) return;
            for (int i = 0; i < path.Count; i++)
            {
                wv.ClearDecor(new Vec2(path[i].x, path[i].z), 8f);
                if (i > 0) wv.ClearDecor(new Vec2((path[i].x + path[i - 1].x) * 0.5f, (path[i].z + path[i - 1].z) * 0.5f), 8f);
            }
        }

        bool WinterNow => world.Season == Season.Winter || TestAll;
        static readonly Color[] Banner = { new Color(0.8f, 0.2f, 0.15f), new Color(0.15f, 0.35f, 0.7f), new Color(0.95f, 0.8f, 0.25f), new Color(0.2f, 0.55f, 0.3f), new Color(0.92f, 0.9f, 0.85f) };

        // ------------------------------------------------------------ politics

        void EldersCouncil()
        {
            var v = Place("W1 the elders' council by the fire", 1, 3, () => (tribe.council || TestAll) && (Dusk || Night), 6f, 30f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            Fire(tr, new Vector3(0, 0, 0), 0.8f);
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Sphere, Stone, new Vector3(Mathf.Cos(s * 1.047f) * 0.7f, 0.1f, Mathf.Sin(s * 1.047f) * 0.7f), new Vector3(0.35f, 0.22f, 0.35f), default, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + 0.5f;
                Person(tr, i == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", new Vector3(Mathf.Cos(a) * 2.2f, 0, Mathf.Sin(a) * 2.2f), Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg);
            }
            Person(tr, "Idle_Loop", new Vector3(0, 0, 3.4f), 180f);      // the chief stands and listens
            v.look = v.at + Vector3.up * 0.9f; v.view = 9f;
        }

        void KingsCourt()
        {
            var v = Place("W2 the king's court", 2, 5, () => (tribe.court || TestAll) && Day, 15f, 70f, 7f); if (v == null) return;
            if (!Footprint(v, 7f, 6f)) return;
            FaceFront(v); var tr = v.go.transform;
            var red = Cloth(new Color(0.65f, 0.12f, 0.12f)); var gold = Metal(new Color(1.1f, 0.85f, 0.35f));
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 0.15f, 2.5f), new Vector3(5f, 0.3f, 3f));      // the dais
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 3f, 4f), new Vector3(10f, 6f, 0.4f));      // the back wall
            P(tr, PrimitiveType.Cube, red, new Vector3(0, 2.6f, 3.75f), new Vector3(2.4f, 4.4f, 0.05f), default, false);      // the hanging behind the throne
            P(tr, PrimitiveType.Cube, gold, new Vector3(0, 0.75f, 2.8f), new Vector3(1.1f, 0.9f, 0.9f));      // the throne
            P(tr, PrimitiveType.Cube, gold, new Vector3(0, 1.7f, 3.15f), new Vector3(1.1f, 1.6f, 0.2f));
            var king = Person(tr, "Sitting_Talking_Loop", new Vector3(0, 0.6f, 2.7f), 180f);
            if (king != null) P(king.transform, PrimitiveType.Cylinder, gold, new Vector3(0, 1.8f, 0), new Vector3(0.24f, 0.07f, 0.24f), default, false);      // the crown
            for (int g = 0; g < 2; g++) Person(tr, "Idle_Loop", new Vector3(g == 0 ? -2.2f : 2.2f, 0.3f, 2.4f), 180f);
            for (int i = 0; i < 5; i++) Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1.2f + (i % 3) * 1.2f, 0, -0.5f - (i / 3) * 1.4f - (i == 0 ? -0.6f : 0f)), 0f, i == 4);
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(c < 2 ? -4.5f : 4.5f, 2.5f, c % 2 == 0 ? 3.5f : -1.5f), new Vector3(0.6f, 2.5f, 0.6f));
            v.look = L(v, new Vector3(0, 1.4f, 1.5f)); v.view = 11f;
        }

        void Candidate()
        {
            var v = Place("W3 a candidate on a box before the vote", 4, 10, () => sim.InCampaign(tribe) || TestAll, 4f, 30f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.3f, 2f), new Vector3(1f, 0.6f, 0.8f));      // the box
            var c = Person(tr, "Idle_Talking_Loop", new Vector3(0, 0.6f, 2f), 180f);
            // the wall with the posters
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 1.8f, 4f), new Vector3(9f, 3.6f, 0.3f));
            for (int i = 0; i < 6; i++)
            {
                var col = Banner[(i / 2 + tribe.id) % Banner.Length];
                P(tr, PrimitiveType.Cube, Paint(col, 0.2f), new Vector3(-3.5f + i * 1.4f, 1.9f, 3.83f), new Vector3(1f, 1.4f, 0.02f), default, false);
                P(tr, PrimitiveType.Sphere, Paint(new Color(0.85f, 0.7f, 0.6f), 0.2f), new Vector3(-3.5f + i * 1.4f, 2.1f, 3.81f), new Vector3(0.45f, 0.55f, 0.02f), default, false);      // the face on the poster
            }
            for (int i = 0; i < 12; i++)
            {
                float a = -1.2f + i * 0.22f, r = 3.2f + (i % 3) * 0.9f;
                Person(tr, i % 4 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(Mathf.Sin(a) * r, 0, 2f - Mathf.Cos(a) * r), Mathf.Atan2(-Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Rad2Deg, i % 5 == 0);
            }
            v.look = L(v, new Vector3(0, 1.6f, 1.5f)); v.view = 12f;
        }

        void ParliamentHouse()
        {
            var v = Place("W4 the parliament house", 5, 10, () => tribe.parliament || TestAll, 40f, 220f, 14f); if (v == null) return;
            if (!Footprint(v, 16f, 12f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 5f, 5f), new Vector3(32f, 10f, 12f));
            for (int st = 0; st < 5; st++) P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, -0.5f + st * 0.3f, -2.5f + st * 0.55f), new Vector3(16f - st, 0.3f, 1.2f));
            for (int c = 0; c < 8; c++) P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(-7f + c * 2f, 4.5f, -1f), new Vector3(0.9f, 4f, 0.9f));
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, 9.2f, -1f), new Vector3(17f, 1f, 2.4f));
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(-4.3f, 10.2f, -1f), new Vector3(9.4f, 0.6f, 2.5f), new Vector3(0, 0, 12f));
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(4.3f, 10.2f, -1f), new Vector3(9.4f, 0.6f, 2.5f), new Vector3(0, 0, -12f));
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, 11.5f, 5f), new Vector3(9f, 1.5f, 9f));
            P(tr, PrimitiveType.Sphere, Metal(new Color(0.5f, 0.66f, 0.56f)), new Vector3(0, 13f, 5f), new Vector3(9f, 8f, 9f));      // the dome
            var dark = Paint(new Color(0.15f, 0.16f, 0.2f), 0.7f);
            for (int w = 0; w < 10; w++) if (w < 3 || w > 6) P(tr, PrimitiveType.Cube, dark, new Vector3(-14f + w * 3.1f, 6f, -1.02f), new Vector3(1.3f, 2.6f, 0.05f), default, false);
            // the flag on the dome
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.6f, 0.6f, 0.6f)), new Vector3(0, 19f, 5f), new Vector3(0.1f, 2.5f, 0.1f), default, false);
            var flag = P(tr, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.2f), new Vector3(1f, 20.6f, 5f), new Vector3(2f, 1.2f, 0.03f), default, false).transform;
            for (int i = 0; i < 8; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Walk_Formal_Loop", new Vector3(-6f + i * 1.7f, 0, -4.5f - (i % 2)), 180f + (i % 3) * 20f);
            float t = 0f;
            v.tick = dt => { t += dt; flag.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 2.5f) * 14f, 0); };
            v.look = L(v, new Vector3(0, 7f, -1f)); v.view = 46f;
        }

        void ProtestMarch()
        {
            var v = V("W5 a protest march", 4, 10, () => sim.InProtest(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(31); ClearPath(path);
            GameObject first = null;
            for (int i = 0; i < 14; i++)
            {
                var w = Walker(v, i % 4 == 0 ? "Walk_Formal_Loop" : "Walk_Loop", path, 0.9f, 0.3f + (i % 7) * 0.006f + (i / 7) * 0.004f);
                first ??= w;
                if (w == null || i % 3 != 0) continue;
                // a banner on two poles held up high
                P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 1.6f, 0.2f), new Vector3(0.04f, 0.9f, 0.04f), default, false);
                P(w.transform, PrimitiveType.Cube, Paint(Banner[(i / 3) % Banner.Length], 0.2f), new Vector3(0.9f, 2.3f, 0.2f), new Vector3(1.3f, 0.6f, 0.03f), default, false);
            }
            v.look = path.Count > 0 ? path[path.Count / 3] + Vector3.up * 1.6f : v.at; v.view = 13f;
            LookAtWalker(v, first, 1.6f);
        }

        // ------------------------------------------------------------ the news

        void TownCrier()
        {
            var v = Place("W6 the town crier", 2, 4, () => (tribe.media >= 1 || TestAll) && H > 7.5f && H < 11f, 3f, 25f, 4f); if (v == null || Crowded(v, 6f)) return;
            FaceFront(v); var tr = v.go.transform;
            var crier = Person(tr, "Idle_Talking_Loop", new Vector3(0, 0, 1.2f), 180f);
            Transform bell = null;
            if (crier != null)
            {
                P(crier.transform, PrimitiveType.Cylinder, Cloth(new Color(0.55f, 0.12f, 0.15f)), new Vector3(0, 0.9f, 0), new Vector3(0.52f, 0.55f, 0.52f), default, false);      // the red coat
                P(crier.transform, PrimitiveType.Cylinder, Cloth(new Color(0.12f, 0.1f, 0.1f)), new Vector3(0, 1.9f, 0), new Vector3(0.3f, 0.06f, 0.3f), default, false);      // the hat
                bell = new GameObject("Bell").transform; bell.SetParent(crier.transform, false); bell.localPosition = new Vector3(0.35f, 1.35f, 0.25f);
                P(bell, PrimitiveType.Cylinder, Metal(new Color(0.9f, 0.7f, 0.3f)), new Vector3(0, -0.1f, 0), new Vector3(0.14f, 0.1f, 0.14f), default, false);
            }
            for (int i = 0; i < 7; i++) Person(tr, "Idle_Loop", new Vector3(-2.4f + i * 0.8f, 0, -1.2f - (i % 2) * 0.8f), 0f, i % 3 == 0);
            float t = 0f;
            v.tick = dt => { t += dt; if (bell != null) bell.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9f) * 30f); };
            v.look = L(v, new Vector3(0, 1.4f, 0.3f)); v.view = 8f;
        }

        void Newsstand()
        {
            var v = Place("W7 the paper boy and the newsstand", 4, 7, () => (tribe.media >= 2 || TestAll) && Day, 3f, 30f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var green = Paint(new Color(0.38f, 0.62f, 0.45f), 0.4f); var paper = Paint(new Color(0.92f, 0.9f, 0.84f), 0.1f);
            P(tr, PrimitiveType.Cube, green, new Vector3(0, 1.2f, 2f), new Vector3(2.6f, 2.4f, 1.6f));      // the kiosk
            P(tr, PrimitiveType.Cube, green, new Vector3(0, 2.55f, 1.7f), new Vector3(3f, 0.15f, 2.2f));
            for (int s = 0; s < 3; s++) for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cube, paper, new Vector3(-0.9f + k * 0.6f, 0.9f + s * 0.45f, 1.18f), new Vector3(0.45f, 0.35f, 0.02f), new Vector3(-8f, 0, 0), false);      // the papers on show
            Person(tr, "Idle_Loop", new Vector3(0, 0, 2.2f), 180f);      // the seller inside
            var boy = Person(tr, "Idle_Talking_Loop", new Vector3(2.2f, 0, 0.2f), 200f, true);
            if (boy != null) P(boy.transform, PrimitiveType.Cube, paper, new Vector3(0.2f, 0.85f, 0.2f), new Vector3(0.35f, 0.25f, 0.1f), default, false);
            for (int i = 0; i < 3; i++)
            {
                var r = Person(tr, "Idle_Loop", new Vector3(-2.2f + i * 1.1f, 0, -0.6f), 10f);
                if (r != null) P(r.transform, PrimitiveType.Cube, paper, new Vector3(0, 1.25f, 0.32f), new Vector3(0.5f, 0.38f, 0.02f), new Vector3(-20f, 0, 0), false);      // reading
            }
            v.look = L(v, new Vector3(0, 1.3f, 1f)); v.view = 8f;
        }

        void RadioPorch()
        {
            var v = Place("W8 the family round the radio", 6, 6, () => (tribe.media >= 3 || TestAll) && (Dusk || Night || TestAll), 6f, 40f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.1f, 0.5f), new Vector3(5f, 0.2f, 4f));      // the porch
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 2.6f), new Vector3(5.4f, 3.6f, 0.2f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.5f, 1.6f), new Vector3(0.9f, 0.6f, 0.5f));      // the table
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("rough_wood", 0.5f, new Color(0.75f, 0.5f, 0.32f), 0.4f), new Vector3(0, 1.05f, 1.6f), new Vector3(0.55f, 0.5f, 0.3f));      // the wireless
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.85f, 0.75f, 0.5f), 0.3f), new Vector3(0, 1.1f, 1.44f), new Vector3(0.3f, 0.01f, 0.3f), new Vector3(90f, 0, 0), false);      // the speaker cloth
            var glow = new GameObject("Dial").AddComponent<Light>(); glow.transform.SetParent(tr, false); glow.transform.localPosition = new Vector3(0, 1.2f, 1.2f); glow.type = LightType.Point; glow.range = 4f; glow.intensity = 0.9f; glow.color = new Color(1f, 0.8f, 0.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = -1f + i * 0.5f;
                Person(tr, i < 3 ? "Sitting_Idle_Loop" : "Idle_Loop", new Vector3(Mathf.Sin(a) * 1.6f, 0.2f, 1.6f - Mathf.Cos(a) * 1.6f), Mathf.Atan2(-Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Rad2Deg, i == 4);
            }
            v.look = L(v, new Vector3(0, 1f, 1.2f)); v.view = 7f;
        }

        void TvWindow()
        {
            var v = Place("W9 televisions in a shop window", 7, 10, () => (tribe.media >= 4 || TestAll), 3f, 40f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 2f, 1.4f), new Vector3(6f, 4f, 0.3f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.16f, 0.18f), 0.8f), new Vector3(0, 1.4f, 1.24f), new Vector3(4.6f, 2f, 0.05f), default, false);      // the dark window
            var screens = new List<Renderer>();
            var screenMat = GlowMat(new Color(0.6f, 0.8f, 1f), 1.1f);
            for (int k = 0; k < 6; k++)
            {
                var pos = new Vector3(-1.6f + (k % 3) * 1.6f, 0.95f + (k / 3) * 0.95f, 1.2f);
                P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.2f, 0.18f), 0.4f), pos + new Vector3(0, 0, 0.08f), new Vector3(1.2f, 0.85f, 0.25f), default, false);
                var s = P(tr, PrimitiveType.Cube, screenMat, pos + new Vector3(0, 0, -0.02f), new Vector3(0.95f, 0.65f, 0.02f), default, false).GetComponent<Renderer>();
                screens.Add(s);
            }
            for (int i = 0; i < 7; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-2.4f + i * 0.8f, 0, -0.6f - (i % 2) * 0.7f), 0f, i % 4 == 1);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                screenMat.SetColor("_Color", Color.Lerp(new Color(0.55f, 0.75f, 1f), new Color(1f, 0.85f, 0.6f), Mathf.PingPong(t * 0.3f, 1f)) * (0.95f + Mathf.Sin(t * 5f) * 0.05f));
            };
            v.look = L(v, new Vector3(0, 1.3f, 0.6f)); v.view = 7f;
        }

        void Newcomers()
        {
            var v = V("W10 newcomers arriving with their carts", 2, 10, () => sim.InArrivals(tribe) || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(37); ClearPath(path);
            var cloth = new[] { Cloth(new Color(0.55f, 0.45f, 0.35f)), Cloth(new Color(0.35f, 0.4f, 0.5f)), Cloth(new Color(0.6f, 0.3f, 0.25f)) };
            GameObject first = null;
            for (int i = 0; i < 9; i++)
            {
                var w = Walker(v, i % 3 == 0 ? "Walk_Carry_Loop" : "Walk_Loop", path, 0.7f, 0.25f + i * 0.007f, i % 4 == 3);
                first ??= w;
                if (w == null || i % 3 != 0) continue;
                // a bundle on the back, a handcart with the household piled on it
                P(w.transform, PrimitiveType.Sphere, cloth[(i / 3) % 3], new Vector3(0, 1.35f, -0.3f), new Vector3(0.5f, 0.55f, 0.4f), default, false);
                if (era <= 6)
                {
                    var cart = new GameObject("Cart").transform; cart.SetParent(w.transform, false); cart.localPosition = new Vector3(0, 0, 1.2f);
                    P(cart, PrimitiveType.Cube, Planks, new Vector3(0, 0.6f, 0), new Vector3(1f, 0.15f, 1.4f), default, false);
                    for (int k = 0; k < 2; k++) P(cart, PrimitiveType.Cylinder, Wood, new Vector3(k == 0 ? -0.55f : 0.55f, 0.4f, 0), new Vector3(0.8f, 0.04f, 0.8f), new Vector3(0, 0, 90f), false);
                    P(cart, PrimitiveType.Cube, cloth[(i + 1) % 3], new Vector3(0, 0.95f, 0), new Vector3(0.85f, 0.55f, 1.2f), default, false);
                    P(cart, PrimitiveType.Cube, Wood, new Vector3(0.1f, 1.35f, -0.2f), new Vector3(0.5f, 0.3f, 0.5f), new Vector3(0, 20f, 0), false);      // a chair on top
                }
                else P(w.transform, PrimitiveType.Cube, Paint(new Color(0.3f, 0.2f, 0.15f), 0.5f), new Vector3(0.35f, 0.45f, 0), new Vector3(0.2f, 0.5f, 0.7f), default, false);      // a suitcase
            }
            v.look = path.Count > 0 ? path[path.Count / 3] + Vector3.up * 1.2f : v.at; v.view = 11f;
            LookAtWalker(v, first, 1.2f);
        }

        // ------------------------------------------------------------ routines

        void EveningStroll()
        {
            var v = V("W11 the evening walk", 2, 10, () => Dusk && Dry && !WinterNow || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(41); ClearPath(path);
            for (int i = 0; i < 10; i++)
            {
                bool back = i % 2 == 1;
                var w = Walker(v, i % 5 == 0 ? "Walk_Formal_Loop" : "Walk_Loop", back ? Reverse(path) : path, 0.55f, 0.1f + i * 0.08f, i % 4 == 2);
                if (i == 0) LookAtWalker(v, w, 1.2f);
            }
            v.look = path.Count > 0 ? path[path.Count / 2] + Vector3.up * 1.2f : v.at; v.view = 12f;
        }
        static List<Vector3> Reverse(List<Vector3> p) { var r = new List<Vector3>(p); r.Reverse(); return r; }

        void LunchBenches()
        {
            var v = Place("W12 lunch on the benches", 5, 10, () => (H > 12f && H < 14f && Dry && !WinterNow) || TestAll, 4f, 40f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var paper = Paint(new Color(0.92f, 0.9f, 0.84f), 0.1f);
            for (int b = 0; b < 3; b++)
            {
                var c = new Vector3(-3.2f + b * 3.2f, 0, 0.8f);
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.08f, 0.45f));
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.75f, 0.22f), new Vector3(1.8f, 0.4f, 0.06f));
                for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Metal(new Color(0.25f, 0.27f, 0.25f)), c + new Vector3(l == 0 ? -0.8f : 0.8f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.45f));
                for (int s = 0; s < 2; s++)
                {
                    var p = Person(tr, s == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(s == 0 ? -0.45f : 0.45f, 0.05f, -0.05f), 180f);
                    if (p != null) P(p.transform, PrimitiveType.Cube, paper, new Vector3(0, 0.7f, 0.3f), new Vector3(0.18f, 0.08f, 0.12f), default, false);      // the sandwich in its paper
                }
            }
            Canopy(tr, new Vector3(0, 4.6f, 2.6f), 2.8f);      // a plane tree over them
            P(tr, PrimitiveType.Cylinder, StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.8f, 0.72f, 0.6f)), new Vector3(0, 1.6f, 2.6f), new Vector3(0.5f, 1.6f, 0.5f));
            v.look = L(v, new Vector3(0, 1f, 0.8f)); v.view = 10f;
        }

        // ------------------------------------------------------------ seasons

        void WinterLights()
        {
            var v = V("W13 winter lights over the street", 2, 10, () => WinterNow && (Dusk || Night || TestAll), G(centre), 300f); if (v == null) return;
            var path = Street(43); ClearPath(path); if (path.Count < 2) return;
            var tr = v.go.transform;
            var warm = GlowMat(new Color(1f, 0.82f, 0.45f), 2f);
            int strings = 0;
            for (int i = 1; i < path.Count && strings < 6; i += Mathf.Max(1, path.Count / 6), strings++)
            {
                var a = path[i - 1]; var b = path[i]; var mid = (a + b) * 0.5f;
                var dir = (b - a); dir.y = 0; if (dir.sqrMagnitude < 0.01f) continue; dir.Normalize();
                var side = new Vector3(-dir.z, 0, dir.x) * 5f;
                for (int k = 0; k <= 10; k++)
                {
                    float u = k / 10f;
                    var pos = Vector3.Lerp(mid - side, mid + side, u) + Vector3.up * (5f - Mathf.Sin(u * Mathf.PI) * 0.8f);
                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.Destroy(bulb.GetComponent<Collider>());
                    bulb.transform.SetParent(tr, true); bulb.transform.position = pos; bulb.transform.localScale = Vector3.one * (era >= 5 ? 0.18f : 0.35f);
                    bulb.GetComponent<Renderer>().sharedMaterial = era >= 5 ? warm : Paint(new Color(0.9f, 0.3f, 0.2f), 0.5f);
                }
                if (strings % 2 == 0) { var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(tr, true); l.transform.position = mid + Vector3.up * 4.5f; l.type = LightType.Point; l.range = 10f; l.intensity = 1.2f; l.color = new Color(1f, 0.8f, 0.5f); }
            }
            GameObject lead = null;
            for (int i = 0; i < 6; i++) { var w = Walker(v, "Walk_Loop", path, 0.7f, 0.2f + i * 0.1f, i % 3 == 1); lead ??= w; }
            v.look = path[path.Count / 3] + Vector3.up * 3f; v.view = 14f;
            LookAtWalker(v, lead, 3f);
        }

        void SummerMarket()
        {
            var v = Place("W14 the summer market", 2, 10, () => (world.Season == Season.Summer && Day) || TestAll, 4f, 40f, 7f); if (v == null) return;
            if (!Footprint(v, 7f, 5f)) return;
            FaceFront(v); var tr = v.go.transform;
            Color[] fruit = { new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.65f, 0.15f), new Color(0.4f, 0.65f, 0.2f), new Color(0.45f, 0.15f, 0.35f), new Color(0.95f, 0.85f, 0.3f) };
            for (int s = 0; s < 4; s++)
            {
                var c = new Vector3(-5.4f + s * 3.6f, 0, 1.5f);
                P(tr, PrimitiveType.Cube, Planks, c + new Vector3(0, 0.8f, 0), new Vector3(2.6f, 0.1f, 1.1f));
                for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cylinder, Wood, c + new Vector3(l < 2 ? -1.2f : 1.2f, 1.2f, l % 2 == 0 ? -0.5f : 0.5f), new Vector3(0.06f, 1.2f, 0.06f));
                P(tr, PrimitiveType.Cube, Cloth(Banner[(s + tribe.id) % Banner.Length]), c + new Vector3(0, 2.45f, 0), new Vector3(2.9f, 0.05f, 1.6f), new Vector3(-8f, 0, 0), false);      // the awning
                for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Sphere, Paint(fruit[(s + k) % fruit.Length], 0.5f), c + new Vector3(-1f + (k % 3) * 1f, 0.97f, -0.25f + (k / 3) * 0.5f), new Vector3(0.7f, 0.25f, 0.4f), default, false);      // heaps of fruit
                Person(tr, s % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", c + new Vector3(0, 0, 1.1f), 180f);
            }
            for (int i = 0; i < 9; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Walk_Loop", new Vector3(-6f + i * 1.5f, 0, -0.8f - (i % 2) * 0.9f), (i % 2 == 0 ? 0f : 90f), i % 4 == 2);
            v.look = L(v, new Vector3(0, 1.2f, 1f)); v.view = 14f;
        }

        void HarvestStalls()
        {
            var v = Place("W15 harvest stalls", 1, 10, () => (world.Season == Season.Autumn && Day) || TestAll, 4f, 40f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var orange = Paint(new Color(0.95f, 0.5f, 0.12f), 0.3f); var apple = Paint(new Color(0.8f, 0.15f, 0.12f), 0.5f); var grain = M("clay_plaster", new Color(0.9f, 0.78f, 0.42f));
            for (int k = 0; k < 9; k++) P(tr, PrimitiveType.Sphere, orange, new Vector3(-2.5f + (k % 5) * 0.8f, 0.25f + (k / 5) * 0.4f, 1.6f - (k / 5) * 0.3f), new Vector3(0.6f, 0.45f, 0.6f), default, false);      // pumpkins
            for (int b = 0; b < 3; b++)
            {
                P(tr, PrimitiveType.Cylinder, Wood, new Vector3(1.2f + b * 0.9f, 0.3f, 1.5f), new Vector3(0.7f, 0.3f, 0.7f));      // baskets
                for (int a = 0; a < 5; a++) P(tr, PrimitiveType.Sphere, apple, new Vector3(1.2f + b * 0.9f + (a % 3 - 1) * 0.15f, 0.62f, 1.5f + (a / 3 - 0.5f) * 0.15f), Vector3.one * 0.14f, default, false);
            }
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Cylinder, grain, new Vector3(4.6f, 0.45f, 0.4f + s * 1f), new Vector3(0.8f, 0.45f, 0.8f), new Vector3(0, 0, 90f));      // sheaves and bales
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-2f + i * 1.2f, 0, -0.6f), i % 2 == 0 ? 0f : 30f, i == 3);
            Person(tr, "Idle_Loop", new Vector3(0, 0, 2.6f), 180f);
            v.look = L(v, new Vector3(0.5f, 0.8f, 1f)); v.view = 9f;
        }

        void SnowShovels()
        {
            var v = Place("W16 shovelling snow", 2, 10, () => world.snow > 0.3f || TestAll, 3f, 35f, 4f); if (v == null || Crowded(v, 7f)) return;
            FaceFront(v); var tr = v.go.transform;
            var snow = StructureVisuals.Mat("clay_plaster", 3f, new Color(1.35f, 1.38f, 1.42f), 0.25f, "Building", 1f);
            for (int h = 0; h < 4; h++) P(tr, PrimitiveType.Sphere, snow, new Vector3(-3f + h * 2f, 0.1f, 1.8f + (h % 2) * 0.4f), new Vector3(1.6f, 0.9f, 1.2f), default, false);      // heaps by the wall
            P(tr, PrimitiveType.Cube, snow, new Vector3(0, 0.03f, -1.5f), new Vector3(9f, 0.06f, 2.4f), default, false);
            for (int i = 0; i < 4; i++)
            {
                var p = Person(tr, "Walk_Carry_Loop", new Vector3(-2.4f + i * 1.6f, 0, 0.4f), 20f + i * 30f, i == 3);
                if (p == null) continue;
                P(p.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 0.8f, 0.35f), new Vector3(0.03f, 0.55f, 0.03f), new Vector3(40f, 0, 0), false);      // the shovel
                P(p.transform, PrimitiveType.Cube, Metal(new Color(0.55f, 0.55f, 0.58f)), new Vector3(0.25f, 0.3f, 0.8f), new Vector3(0.3f, 0.03f, 0.35f), new Vector3(40f, 0, 0), false);
            }
            v.look = L(v, new Vector3(0, 0.9f, 0.6f)); v.view = 9f;
        }
    }
}
