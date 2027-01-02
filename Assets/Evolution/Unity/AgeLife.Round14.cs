using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round fourteen in the towns: builders on the scaffold, stonemasons, roadworks, a bridge going up and a
    /// house coming down; the circle dance, the concert hall, the disco and a garage band; stray dogs, pigeons, goats and
    /// horses in a paddock; house fronts lit by the light of each age and neon signs after dark.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round14Builders()
        {
            yield return Scaffold; yield return Stonemasons; yield return Roadworks; yield return BridgeGoingUp; yield return Demolition;
            yield return CircleDance; yield return ConcertHall; yield return Disco; yield return GarageBand;
            yield return StrayDogs; yield return Pigeons; yield return Goats; yield return Paddock;
            yield return LitWindows; yield return NeonSigns;
        }

        CreatureView.Steed Beast(Transform tr, string kind, Vector3 local, float yaw, float scale, Color? tint = null, string clip = "Idle")
        {
            if (cv == null) return null;
            var h = new GameObject(kind).transform; h.SetParent(tr, false); h.localPosition = local; h.localRotation = Quaternion.Euler(0, yaw, 0);
            var b = cv.MakeBeast(h, kind, scale, tint); if (b != null) b.Keep(clip, 1f);
            if (local.y < 0.15f) { bool big = kind == "horse" || kind == "cow" || kind == "bull" || kind == "stag" || kind == "alpaca"; ContactShadow(h, (big ? 1.1f : 0.6f) * scale, (big ? 2.6f : 1.1f) * scale); }
            return b;
        }

        // ------------------------------------------------------------ building works

        void Scaffold()
        {
            var v = PlaceGood("Z1 builders on the scaffold", 2, 6, () => Day && Dry, 10f, 80f, 7f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var wall = era <= 3 ? Stone : Brick;
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 1.8f, 1.5f), new Vector3(8f, 3.6f, 0.5f));      // the wall half built
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(-3.5f + s * 1.1f, 3.9f, 1.5f), new Vector3(1f, 0.5f, 0.5f));      // the course being laid
            P(tr, PrimitiveType.Cube, wall, new Vector3(-3.75f, 1.8f, 3.5f), new Vector3(0.5f, 3.6f, 4f));
            for (int p = 0; p < 4; p++) for (int r = 0; r < 2; r++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-4f + p * 2.7f, 2.6f, 0.2f - r * 0.9f), new Vector3(0.12f, 2.6f, 0.12f));      // the poles
            for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.6f + l * 2f, -0.25f), new Vector3(8.6f, 0.08f, 1f));      // the boards
            for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 1.6f + l * 2f, 0.2f), new Vector3(0.08f, 4.3f, 0.08f), new Vector3(0, 0, 90f), false);
            // a hoist: a beam, a rope and a basket going up and down
            P(tr, PrimitiveType.Cube, Wood, new Vector3(4.6f, 5.4f, -0.3f), new Vector3(1.6f, 0.12f, 0.12f));
            var basket = new GameObject("Basket").transform; basket.SetParent(tr, false);
            P(basket, PrimitiveType.Cylinder, Wood, Vector3.zero, new Vector3(0.5f, 0.25f, 0.5f));
            P(basket, PrimitiveType.Cube, wall, new Vector3(0, 0.3f, 0), new Vector3(0.35f, 0.2f, 0.25f), default, false);
            var rope = P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.8f, 0.72f, 0.55f)), new Vector3(5.2f, 3f, -0.3f), new Vector3(0.02f, 2f, 0.02f), default, false).transform;
            Person(tr, "Walk_Carry_Loop", new Vector3(-2f, 1.65f, -0.3f), 90f);
            Person(tr, "Crouch_Idle_Loop", new Vector3(0.5f, 3.65f, -0.2f), 0f);
            Person(tr, "Idle_Loop", new Vector3(2.5f, 3.65f, -0.3f), 0f);
            Person(tr, "Push_Loop", new Vector3(5.9f, 0, -0.3f), 270f);      // hauling the rope
            Person(tr, "Idle_Talking_Loop", new Vector3(-1f, 0, -2.5f), 20f);      // the master builder
            for (int s = 0; s < 5; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(1f + (s % 3) * 0.6f, 0.2f + (s / 3) * 0.4f, -2.2f), new Vector3(0.55f, 0.38f, 0.38f));      // the pile of stones or bricks
            float t = 0f;
            v.tick = dt => { t += dt; float y = 0.3f + (Mathf.Sin(t * 0.5f) * 0.5f + 0.5f) * 4.6f; basket.localPosition = new Vector3(5.2f, y, -0.3f); rope.localPosition = new Vector3(5.2f, (y + 5.4f) * 0.5f, -0.3f); rope.localScale = new Vector3(0.02f, (5.4f - y) * 0.5f, 0.02f); };
            v.look = L(v, new Vector3(0, 2.2f, 0)); v.view = 14f;
        }

        void Stonemasons()
        {
            var v = PlaceGood("Z2 stonemasons at work", 2, 5, () => Day, 8f, 60f, 5f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = PaleStone;
            for (int b = 0; b < 3; b++)
            {
                var c = new Vector3(-2.4f + b * 2.4f, 0, 0.4f);
                P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, 0.8f));      // the bench
                P(tr, PrimitiveType.Cube, stone, c + new Vector3(0, 0.85f, 0), new Vector3(0.9f, 0.5f, 0.6f));      // the block being dressed
                var m = Person(tr, "Idle_Loop", c + new Vector3(0, 0, -0.9f), 0f);
                if (m != null) P(m.transform, PrimitiveType.Cube, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(0.3f, 1.15f, 0.35f), new Vector3(0.08f, 0.08f, 0.25f), new Vector3(-30f, 0, 0), false);      // the chisel
            }
            P(tr, PrimitiveType.Cylinder, stone, new Vector3(3.6f, 1f, 2f), new Vector3(0.6f, 1f, 0.6f));      // a finished column
            P(tr, PrimitiveType.Cube, stone, new Vector3(3.6f, 2.1f, 2f), new Vector3(0.9f, 0.2f, 0.9f));
            for (int s = 0; s < 12; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(-3f + (s % 6) * 0.5f, 0.02f, -1.6f - (s / 6) * 0.4f), new Vector3(0.18f, 0.06f, 0.12f), new Vector3(0, s * 37f, 0), false);      // chips
            for (int s = 0; s < 4; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(-3.5f + (s % 2) * 1.1f, 0.3f + (s / 2) * 0.6f, 2.4f), new Vector3(1f, 0.6f, 0.7f));      // rough blocks from the quarry
            v.look = L(v, new Vector3(0, 0.9f, 0.4f)); v.view = 9f;
        }

        void Roadworks()
        {
            var v = PlaceGood("Z3 roadworks with a digger", 6, 10, () => Day, 8f, 90f, 7f, 10f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.25f, 0.27f), 0.2f), new Vector3(0, 0.03f, 0), new Vector3(12f, 0.06f, 6f), default, false);      // the road
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 2f, new Color(0.8f, 0.65f, 0.5f)), new Vector3(0, 0.06f, 0.4f), new Vector3(5f, 0.05f, 2.2f), default, false);      // the trench
            P(tr, PrimitiveType.Sphere, StructureVisuals.Mat("dirt", 2f, new Color(0.8f, 0.65f, 0.5f)), new Vector3(-3.6f, 0.3f, 0.4f), new Vector3(2f, 0.9f, 1.6f));      // the spoil heap
            var stripe = Paint(new Color(1.1f, 1.05f, 1f), 0.5f); var red = Paint(new Color(0.9f, 0.15f, 0.1f), 0.5f);
            for (int b = 0; b < 4; b++) { var c = new Vector3(-2.4f + b * 1.6f, 0, -1.3f); P(tr, PrimitiveType.Cube, b % 2 == 0 ? red : stripe, c + new Vector3(0, 0.75f, 0), new Vector3(1.4f, 0.22f, 0.06f)); for (int l = 0; l < 2; l++) P(tr, PrimitiveType.Cube, Metal(new Color(0.4f, 0.4f, 0.4f)), c + new Vector3(l == 0 ? -0.6f : 0.6f, 0.4f, 0), new Vector3(0.05f, 0.8f, 0.3f)); }      // barriers
            for (int c = 0; c < 4; c++) { P(tr, PrimitiveType.Cylinder, Paint(new Color(1f, 0.45f, 0.1f), 0.5f), new Vector3(-5f + c * 0.8f, 0.3f, -2.4f), new Vector3(0.3f, 0.3f, 0.3f)); P(tr, PrimitiveType.Cylinder, stripe, new Vector3(-5f + c * 0.8f, 0.4f, -2.4f), new Vector3(0.24f, 0.05f, 0.24f), default, false); }      // cones
            // the digger: body, cab, arm and bucket nodding into the trench
            var dig = new GameObject("Digger").transform; dig.SetParent(tr, false); dig.localPosition = new Vector3(3.2f, 0, 0.4f); dig.localRotation = Quaternion.Euler(0, 270f, 0);
            var yellow = Paint(new Color(1.05f, 0.75f, 0.1f), 0.6f);
            P(dig, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.15f), 0.3f), new Vector3(0, 0.35f, 0), new Vector3(2.2f, 0.6f, 3f));      // tracks
            P(dig, PrimitiveType.Cube, yellow, new Vector3(0, 1.2f, -0.3f), new Vector3(2f, 1.1f, 2.2f));
            P(dig, PrimitiveType.Cube, yellow, new Vector3(-0.4f, 2.2f, 0.2f), new Vector3(1f, 1f, 1.1f));
            P(dig, PrimitiveType.Cube, Paint(new Color(0.4f, 0.5f, 0.6f), 0.95f), new Vector3(-0.4f, 2.3f, 0.76f), new Vector3(0.9f, 0.7f, 0.02f), default, false);
            Person(dig, "Sitting_Idle_Loop", new Vector3(-0.4f, 1.55f, 0.2f), 0f);
            var arm = new GameObject("Arm").transform; arm.SetParent(dig, false); arm.localPosition = new Vector3(0.5f, 1.8f, 0.8f);
            P(arm, PrimitiveType.Cube, yellow, new Vector3(0, 0.6f, 1.2f), new Vector3(0.3f, 0.3f, 2.8f), new Vector3(-25f, 0, 0));
            P(arm, PrimitiveType.Cube, Metal(new Color(0.35f, 0.33f, 0.3f)), new Vector3(0, 0.2f, 2.7f), new Vector3(0.8f, 0.6f, 0.6f));
            for (int i = 0; i < 2; i++)
            {
                var w = Person(tr, i == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(-1f + i * 1.5f, 0, -2.2f), 20f - i * 40f);
                if (w != null) { P(w.transform, PrimitiveType.Cube, Paint(new Color(1.1f, 0.55f, 0.05f), 0.4f), new Vector3(0, 1.25f, 0), new Vector3(0.46f, 0.5f, 0.3f), default, false); P(w.transform, PrimitiveType.Sphere, Paint(new Color(1.1f, 0.95f, 0.15f), 0.6f), new Vector3(0, 1.78f, 0), new Vector3(0.3f, 0.16f, 0.32f), default, false); }      // vests and hard hats
            }
            float t = 0f;
            v.tick = dt => { t += dt; arm.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 18f + 10f, 0, 0); };
            v.look = L(v, new Vector3(0.5f, 1f, 0)); v.view = 13f;
        }

        void BridgeGoingUp()
        {
            var v = PlaceGood("Z4 a stone bridge going up", 3, 6, () => (tribe.works >= 1 || TestAll) && Day, 30f, 160f, 10f, 9f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = PaleStone;
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, stone, new Vector3(s == 0 ? -5f : 5f, 1.6f, 0), new Vector3(2f, 3.2f, 3f));      // the piers
            // the arch, stone voussoirs laid on a timber frame; the top few not yet in
            for (int k = 0; k < 13; k++)
            {
                float a = Mathf.PI * k / 12f; var c = new Vector3(-Mathf.Cos(a) * 4f, 3.2f + Mathf.Sin(a) * 3f, 0);
                if (k >= 5 && k <= 7) continue;
                P(tr, PrimitiveType.Cube, stone, c, new Vector3(0.9f, 0.6f, 3f), new Vector3(0, 0, (a - Mathf.PI / 2f) * Mathf.Rad2Deg));
            }
            for (int k = 0; k < 5; k++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-3.2f + k * 1.6f, 1.6f + Mathf.Sin(Mathf.PI * (k + 1) / 6f) * 1.6f, 0), new Vector3(0.15f, 1.6f + Mathf.Sin(Mathf.PI * (k + 1) / 6f) * 1.6f, 0.15f));      // the centring
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 6f, -0.8f), new Vector3(0.15f, 0.15f, 3.5f), default, false);
            // a crane wheel lifting the keystone
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 8.4f, -2f), new Vector3(0.25f, 2.6f, 0.25f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 10.9f, -0.6f), new Vector3(0.2f, 0.2f, 3f));
            var key = P(tr, PrimitiveType.Cube, stone, new Vector3(0, 7.8f, 0.8f), new Vector3(0.9f, 0.7f, 1f)).transform;
            for (int i = 0; i < 6; i++) Person(tr, i % 3 == 0 ? "Push_Loop" : i % 3 == 1 ? "Walk_Carry_Loop" : "Idle_Loop", new Vector3(-6f + i * 2.3f, 0, -2.8f - (i % 2) * 0.8f), i % 2 == 0 ? 0f : 90f);
            Person(tr, "Idle_Loop", new Vector3(-5f, 3.2f, 0), 90f); Person(tr, "Crouch_Idle_Loop", new Vector3(5f, 3.2f, 0.5f), 270f);
            float t = 0f;
            v.tick = dt => { t += dt; key.localPosition = new Vector3(0, 7.6f + Mathf.Sin(t * 0.4f) * 0.5f, 0.8f); };
            v.look = L(v, new Vector3(0, 3.5f, 0)); v.view = 20f;
        }

        void Demolition()
        {
            var v = PlaceGood("Z5 the wrecking ball", 5, 8, () => (tribe.works >= 3 || TestAll) && Day, 15f, 120f, 9f, 8f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // what's left of an old house: two walls, an empty window, rubble
            P(tr, PrimitiveType.Cube, Brick, new Vector3(-1f, 2.5f, 2f), new Vector3(5f, 5f, 0.4f));
            P(tr, PrimitiveType.Cube, Brick, new Vector3(-3.3f, 1.8f, 0.2f), new Vector3(0.4f, 3.6f, 3.6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.12f, 0.1f, 0.1f), 0.2f), new Vector3(-1f, 3f, 1.78f), new Vector3(1f, 1.2f, 0.02f), default, false);
            for (int r = 0; r < 14; r++) P(tr, PrimitiveType.Cube, Brick, new Vector3(-2f + (r % 5) * 0.9f, 0.2f + (r / 5) * 0.25f, -0.4f + (r % 3) * 0.6f), new Vector3(0.7f, 0.4f, 0.5f), new Vector3(r * 13f, r * 41f, r * 7f));
            Smoke(tr, new Vector3(-1f, 0.6f, 0.4f), 4f, 2.5f, new Color(0.75f, 0.68f, 0.6f, 0.5f), 4f, 0.5f);      // dust
            // the crane and its ball
            var crane = new GameObject("Crane").transform; crane.SetParent(tr, false); crane.localPosition = new Vector3(5f, 0, -1f);
            var y = Paint(new Color(1.05f, 0.75f, 0.1f), 0.6f);
            P(crane, PrimitiveType.Cube, Paint(new Color(0.15f, 0.15f, 0.15f), 0.3f), new Vector3(0, 0.4f, 0), new Vector3(2.6f, 0.8f, 3.4f));
            P(crane, PrimitiveType.Cube, y, new Vector3(0, 1.4f, 0.5f), new Vector3(2.4f, 1.3f, 2.4f));
            P(crane, PrimitiveType.Cube, y, new Vector3(-2.5f, 6f, 0.5f), new Vector3(0.35f, 0.35f, 10f), new Vector3(0, 90f, -55f));      // the boom
            var pivot = new GameObject("Pivot").transform; pivot.SetParent(crane, false); pivot.localPosition = new Vector3(-5.4f, 9.9f, 0.5f);
            P(pivot, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0, -2.5f, 0), new Vector3(0.04f, 2.5f, 0.04f), default, false);
            P(pivot, PrimitiveType.Sphere, Metal(new Color(0.25f, 0.25f, 0.27f)), new Vector3(0, -5.3f, 0), Vector3.one * 1.2f);
            for (int i = 0; i < 3; i++) Person(tr, "Idle_FoldArms_Loop", new Vector3(2f + i * 1.2f, 0, -5f), 330f);      // onlookers
            float t = 0f;
            v.tick = dt => { t += dt; pivot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.1f) * 32f - 8f); };
            v.look = L(v, new Vector3(0, 3f, 0)); v.view = 20f;
        }

        // ------------------------------------------------------------ music and dance

        void CircleDance()
        {
            var v = PlaceGood("Z6 the circle dance", 2, 6, () => (tribe.music >= 1 && (Dusk || HolidayNow != null)) || TestAll, 4f, 40f, 6f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var ring = new GameObject("Ring").transform; ring.SetParent(tr, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Person(ring, "Dance_Loop", new Vector3(Mathf.Cos(a) * 2.6f, 0, Mathf.Sin(a) * 2.6f), -a * Mathf.Rad2Deg, i % 5 == 3);
            }
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cube, Cloth(Banner[s % Banner.Length]), new Vector3(-2.5f + s, 3.2f, 3.6f), new Vector3(0.6f, 0.4f, 0.02f), new Vector3(0, 0, 180f), false);      // bunting
            P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.85f, 0.8f, 0.7f)), new Vector3(0, 3.3f, 3.6f), new Vector3(0.01f, 3.2f, 0.01f), new Vector3(0, 0, 90f), false);
            // the musicians: a lyre or a fiddle and a drum
            var m1 = Person(tr, "Sitting_Idle_Loop", new Vector3(-1f, 0.05f, 4.4f), 180f);
            Person(tr, "Sitting_Idle_Loop", new Vector3(1f, 0.05f, 4.4f), 180f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.42f, 4.45f), new Vector3(3f, 0.08f, 0.45f));
            P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.9f, 0.82f, 0.65f)), new Vector3(1f, 0.75f, 4f), new Vector3(0.45f, 0.12f, 0.45f), new Vector3(70f, 0, 0), false);      // the frame drum
            if (m1 != null) P(m1.transform, PrimitiveType.Cube, Wood, new Vector3(0, 1.1f, 0.35f), new Vector3(0.3f, 0.45f, 0.06f), new Vector3(-20f, 0, 0), false);
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(-5f + i * 2f, 0, -4.2f - (i % 2)), 0f, i == 3);
            if (Dusk || Night) { var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(0, 2.5f, 0); l.type = LightType.Point; l.range = 14f; l.intensity = 1.6f; l.color = new Color(1f, 0.7f, 0.4f); Fire(tr, new Vector3(0, 0.2f, 0), 0.8f); }
            float t = 0f;
            v.tick = dt => { t += dt; ring.localRotation = Quaternion.Euler(0, t * 14f, 0); };
            v.look = L(v, new Vector3(0, 1f, 0.5f)); v.view = 12f;
        }

        void ConcertHall()
        {
            var v = PlaceGood("Z7 the concert hall orchestra", 5, 8, () => tribe.music >= 3 || TestAll, 20f, 140f, 11f, 10f, 3.5f); if (v == null || !Footprint(v, 10f, 9f)) return;
            Paved(v, 12f); FaceFront(v); var tr = v.go.transform;
            // a hall cut open at the front: back and side walls, a ceiling, a gilt stage
            var wall = Paint(new Color(0.65f, 0.18f, 0.16f), 0.4f); var gilt = Metal(new Color(1.1f, 0.85f, 0.4f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 4f, 8f), new Vector3(18f, 8f, 0.4f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, wall, new Vector3(s == 0 ? -9f : 9f, 4f, 2f), new Vector3(0.4f, 8f, 12f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 8.1f, 2f), new Vector3(18.4f, 0.3f, 12.4f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.5f, 5.5f), new Vector3(14f, 1f, 5f));      // the stage
            P(tr, PrimitiveType.Cube, gilt, new Vector3(0, 7.2f, 3f), new Vector3(15f, 0.5f, 0.3f));      // the proscenium
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, gilt, new Vector3(s == 0 ? -7.4f : 7.4f, 4f, 3f), new Vector3(0.4f, 6.5f, 0.3f));
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.7f, 0.65f, 0.5f)), new Vector3(-5f + c * 2.5f, 7.2f, 6f), new Vector3(0.25f, 0.6f, 0.25f), default, false);      // organ pipes on the back wall
            for (int c = 0; c < 9; c++) P(tr, PrimitiveType.Cylinder, Metal(new Color(0.75f, 0.7f, 0.55f)), new Vector3(-4f + c, 5.5f + Mathf.Abs(c - 4) * -0.3f, 7.7f), new Vector3(0.3f, 1.6f - Mathf.Abs(c - 4) * 0.2f, 0.3f), default, false);
            // the orchestra in half rings round the conductor
            for (int r = 0; r < 2; r++) for (int i = 0; i < 7; i++)
            {
                float a = -1.1f + i * 0.37f, rad = 2.4f + r * 1.6f;
                var c = new Vector3(Mathf.Sin(a) * rad, 1.05f, 4f + Mathf.Cos(a) * rad);
                var m = Person(tr, "Sitting_Idle_Loop", c, 180f + a * Mathf.Rad2Deg);
                P(tr, PrimitiveType.Cube, Metal(new Color(0.15f, 0.15f, 0.15f)), c + new Vector3(-Mathf.Sin(a) * 0.6f, 0.9f, -Mathf.Cos(a) * 0.6f), new Vector3(0.4f, 0.3f, 0.02f), new Vector3(-20f, a * Mathf.Rad2Deg, 0), false);      // music stands
                if (m != null && r == 0 && i % 2 == 0) P(m.transform, PrimitiveType.Cube, Wood, new Vector3(0.15f, 1.1f, 0.25f), new Vector3(0.18f, 0.5f, 0.07f), new Vector3(0, 0, 30f), false);      // violins
                if (r == 1 && i % 3 == 1) P(tr, PrimitiveType.Cube, Wood, c + new Vector3(0.3f, 0.75f, 0.2f), new Vector3(0.45f, 1.3f, 0.2f), new Vector3(0, 0, 12f), false);      // cellos
            }
            var cond = Person(tr, "Idle_Loop", new Vector3(0, 1f, 3.4f), 0f);      // the conductor, his back to us
            Transform baton = null; if (cond != null) baton = P(cond.transform, PrimitiveType.Cylinder, Paint(new Color(1.1f, 1.1f, 1.05f), 0.4f), new Vector3(0.35f, 1.4f, 0.3f), new Vector3(0.01f, 0.2f, 0.01f), new Vector3(-50f, 0, 0), false).transform;
            // the audience in rows
            for (int r = 0; r < 4; r++) for (int i = 0; i < 9; i++) Person(tr, "Sitting_Idle_Loop", new Vector3(-6f + i * 1.5f, 0.05f, 0.5f - r * 1.3f), 0f, (r * 9 + i) % 11 == 4);
            var lamp = new GameObject("Chandelier").AddComponent<Light>(); lamp.transform.SetParent(tr, false); lamp.transform.localPosition = new Vector3(0, 7f, 1f); lamp.type = LightType.Point; lamp.range = 18f; lamp.intensity = 1.6f; lamp.color = new Color(1f, 0.85f, 0.6f);
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.85f, 0.55f), 2f), new Vector3(0, 7.2f, 1f), new Vector3(1.2f, 0.6f, 1.2f), default, false);
            float t = 0f;
            v.tick = dt => { t += dt; if (baton != null) baton.localRotation = Quaternion.Euler(-50f + Mathf.Sin(t * 3f) * 30f, Mathf.Cos(t * 1.5f) * 25f, 0); };
            v.look = L(v, new Vector3(0, 2f, 3f)); v.view = 24f;
        }

        void Disco()
        {
            var v = PlaceGood("Z8 the disco", 7, 9, () => (tribe.music >= 4 && (Night || H > 21f)) || TestAll, 15f, 120f, 9f, 8f, 3.5f); if (v == null || !Footprint(v, 8f, 7f)) return;
            Paved(v, 9f); FaceFront(v); var tr = v.go.transform;
            var black = Paint(new Color(0.06f, 0.06f, 0.08f), 0.6f);
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 3f, 5f), new Vector3(14f, 6f, 0.3f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, black, new Vector3(s == 0 ? -7f : 7f, 3f, 1.5f), new Vector3(0.3f, 6f, 7f));
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 6.1f, 1.5f), new Vector3(14.3f, 0.2f, 7.3f));
            // the floor of lit squares, changing colour
            Color[] cols = { new Color(1f, 0.2f, 0.5f), new Color(0.3f, 0.5f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 1f, 0.6f), new Color(0.8f, 0.3f, 1f) };
            var tiles = new List<(Renderer r, int k)>();
            var mats = new Material[cols.Length]; for (int c = 0; c < cols.Length; c++) mats[c] = GlowMat(cols[c], 1.6f);
            for (int x = 0; x < 8; x++) for (int z = 0; z < 5; z++)
            {
                var g = P(tr, PrimitiveType.Cube, mats[(x + z) % mats.Length], new Vector3(-5.25f + x * 1.5f, 0.04f, -1.5f + z * 1.3f), new Vector3(1.42f, 0.06f, 1.22f), default, false);
                tiles.Add((g.GetComponent<Renderer>(), x * 7 + z * 3));
            }
            var ball = new GameObject("Ball").transform; ball.SetParent(tr, false); ball.localPosition = new Vector3(0, 5.2f, 1.5f);
            P(ball, PrimitiveType.Sphere, Metal(new Color(1.2f, 1.2f, 1.25f)), Vector3.zero, Vector3.one * 0.9f);
            for (int k = 0; k < 10; k++) P(ball, PrimitiveType.Cube, GlowMat(new Color(1f, 1f, 1f), 3f), Quaternion.Euler(k * 36f, k * 71f, 0) * new Vector3(0, 0, 0.46f), Vector3.one * 0.12f, default, false);
            var spots = new List<Light>();
            for (int i = 0; i < 3; i++) { var l = new GameObject("Spot").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(-4f + i * 4f, 5.6f, 1.5f); l.type = LightType.Point; l.range = 9f; l.intensity = 2.2f; l.color = cols[i]; spots.Add(l); }
            P(tr, PrimitiveType.Cube, black, new Vector3(0, 0.6f, 4.2f), new Vector3(3f, 1.2f, 0.8f));      // the DJ's desk
            Person(tr, "Idle_Loop", new Vector3(0, 0, 4.8f), 180f);
            for (int i = 0; i < 18; i++) Person(tr, i % 6 == 5 ? "Idle_Talking_Loop" : "Dance_Loop", new Vector3(-5f + (i % 6) * 2f + (float)rnd.NextDouble() * 0.6f, 0.07f, -1.2f + (i / 6) * 1.9f), (float)rnd.NextDouble() * 360f);
            float t = 0f; int last = -1;
            v.tick = dt =>
            {
                t += dt; ball.localRotation = Quaternion.Euler(0, t * 40f, 0);
                int step = (int)(t * 2f); if (step != last) { last = step; foreach (var (r, k) in tiles) if (r != null) r.sharedMaterial = mats[(k + step) % mats.Length]; for (int i = 0; i < spots.Count; i++) spots[i].color = cols[(i + step) % cols.Length]; }
            };
            v.look = L(v, new Vector3(0, 1.2f, 1f)); v.view = 16f;
        }

        void GarageBand()
        {
            var v = PlaceGood("Z9 a band rehearsing in the garage", 7, 10, () => (H > 15f && H < 22f) || TestAll, 8f, 80f, 5f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.5f, 3f), new Vector3(6f, 3f, 0.3f));
            for (int s = 0; s < 2; s++) P(tr, PrimitiveType.Cube, Whitewash, new Vector3(s == 0 ? -3f : 3f, 1.5f, 0.5f), new Vector3(0.3f, 3f, 5f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.6f, 0.62f, 0.65f), 0.5f), new Vector3(0, 3.1f, 0.5f), new Vector3(6.4f, 0.2f, 5.4f));
            P(tr, PrimitiveType.Cube, Metal(new Color(0.7f, 0.72f, 0.75f)), new Vector3(0, 2.75f, -1.9f), new Vector3(5.8f, 0.5f, 0.1f));      // the rolled-up door
            // the drum kit
            var red = Paint(new Color(0.75f, 0.1f, 0.1f), 0.8f); var chrome = Metal(new Color(1.2f, 1.2f, 1.2f));
            P(tr, PrimitiveType.Cylinder, red, new Vector3(0, 0.35f, 2f), new Vector3(0.6f, 0.25f, 0.6f), new Vector3(90f, 0, 0));
            for (int d = 0; d < 2; d++) P(tr, PrimitiveType.Cylinder, red, new Vector3(d == 0 ? -0.45f : 0.45f, 0.75f, 1.6f), new Vector3(0.35f, 0.15f, 0.35f));
            for (int c = 0; c < 2; c++) { P(tr, PrimitiveType.Cylinder, chrome, new Vector3(c == 0 ? -0.9f : 0.9f, 0.6f, 1.9f), new Vector3(0.03f, 0.6f, 0.03f), default, false); P(tr, PrimitiveType.Cylinder, Metal(new Color(1.1f, 0.9f, 0.4f)), new Vector3(c == 0 ? -0.9f : 0.9f, 1.2f, 1.9f), new Vector3(0.5f, 0.01f, 0.5f), default, false); }
            Person(tr, "Sitting_Idle_Loop", new Vector3(0, 0.05f, 2.5f), 180f);
            P(tr, PrimitiveType.Cylinder, black0, new Vector3(0, 0.25f, 2.6f), new Vector3(0.4f, 0.25f, 0.4f));
            // guitar and bass with amps
            Color[] gc = { new Color(0.9f, 0.55f, 0.15f), new Color(0.1f, 0.1f, 0.1f) };
            for (int g = 0; g < 2; g++)
            {
                var m = Person(tr, "Dance_Loop", new Vector3(g == 0 ? -1.6f : 1.6f, 0, 0.8f), 180f + (g == 0 ? 15f : -15f));
                if (m != null) { P(m.transform, PrimitiveType.Cube, Paint(gc[g], 0.8f), new Vector3(0.05f, 1f, 0.22f), new Vector3(0.35f, 0.4f, 0.06f), new Vector3(0, 0, -30f), false); P(m.transform, PrimitiveType.Cube, Wood, new Vector3(-0.3f, 1.25f, 0.22f), new Vector3(0.55f, 0.05f, 0.04f), new Vector3(0, 0, 25f), false); }
                P(tr, PrimitiveType.Cube, black0, new Vector3(g == 0 ? -2.3f : 2.3f, 0.45f, 2f), new Vector3(0.8f, 0.9f, 0.5f));
                P(tr, PrimitiveType.Cube, Cloth(new Color(0.35f, 0.33f, 0.3f)), new Vector3(g == 0 ? -2.3f : 2.3f, 0.45f, 1.74f), new Vector3(0.65f, 0.6f, 0.02f), default, false);
            }
            var sing = Person(tr, "Idle_Loop", new Vector3(0, 0, -0.2f), 180f);
            P(tr, PrimitiveType.Cylinder, chrome, new Vector3(0, 0.75f, -0.6f), new Vector3(0.03f, 0.75f, 0.03f), default, false);      // the microphone stand
            P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.4f, 0.7f), 0.5f), new Vector3(-2.4f, 0.4f, -3f), new Vector3(1.8f, 0.8f, 3.6f));      // the family car pushed out
            for (int k = 0; k < 2; k++) Person(tr, "Idle_FoldArms_Loop", new Vector3(2.4f + k * 0.8f, 0, -3.2f), 0f, true);      // the neighbours' kids listening
            v.look = L(v, new Vector3(0, 1f, 1f)); v.view = 9f;
        }

        static Material black0 => Paint(new Color(0.08f, 0.08f, 0.09f), 0.5f);

        // ------------------------------------------------------------ animals round the town

        void StrayDogs()
        {
            var v = PlaceGood("Z10 stray dogs by the bins", 3, 10, () => !Night || TestAll, 6f, 60f, 4f, 7f); if (v == null || cv == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 0.8f, 2.2f), new Vector3(6f, 1.6f, 0.3f));      // a low yard wall (a tall one filled the shot)
            if (era >= 6) for (int b = 0; b < 2; b++) { P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.4f, 0.25f), 0.5f), new Vector3(1.2f + b * 1.3f, 0.6f, 1.3f), new Vector3(1.1f, 1.2f, 0.9f)); P(tr, PrimitiveType.Cube, Paint(new Color(0.2f, 0.32f, 0.2f), 0.5f), new Vector3(1.2f + b * 1.3f, 1.24f, 1.25f), new Vector3(1.15f, 0.08f, 1f), new Vector3(-8f, 0, 0)); }
            else for (int b = 0; b < 3; b++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(1f + b * 0.9f, 0.45f, 1.4f), new Vector3(0.7f, 0.45f, 0.7f));      // barrels of scraps
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.8f, 0.7f), 0.2f), new Vector3(0.5f + s * 0.35f, 0.04f, 0.4f - (s % 2) * 0.4f), new Vector3(0.22f, 0.04f, 0.16f), new Vector3(0, s * 47f, 0), false);      // scraps on the ground
            Color[] fur = { new Color(0.75f, 0.6f, 0.4f), new Color(0.3f, 0.26f, 0.22f), new Color(0.9f, 0.85f, 0.75f), new Color(0.55f, 0.4f, 0.3f) };
            for (int d = 0; d < 4; d++) Beast(tr, "dog", new Vector3(-1.5f + d * 1.2f, 0, -0.2f - (d % 2) * 0.9f), d * 75f + 20f, 0.85f + (d % 2) * 0.15f, fur[d], d == 1 ? "Walk" : "Idle");
            var p = Person(tr, "Crouch_Idle_Loop", new Vector3(-2.8f, 0, -0.6f), 90f, true);      // a child feeding one
            v.look = L(v, new Vector3(0, 0.5f, 0)); v.view = 7f;
        }

        void Pigeons()
        {
            var v = PlaceGood("Z11 pigeons in the square", 4, 10, () => (Day && Dry) || TestAll, 4f, 40f, 5f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var grey = Paint(new Color(0.82f, 0.83f, 0.88f), 0.3f); var neck = Paint(new Color(0.35f, 0.5f, 0.45f), 0.6f);
            var birds = new List<Transform>();
            for (int k = 0; k < 26; k++)
            {
                var b = new GameObject("Pigeon").transform; b.SetParent(tr, false);
                float a = k * 2.399f, r = 0.4f + (k % 7) * 0.45f;
                b.localPosition = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); b.localRotation = Quaternion.Euler(0, k * 53f, 0);
                P(b, PrimitiveType.Sphere, grey, new Vector3(0, 0.12f, 0), new Vector3(0.16f, 0.14f, 0.26f), default, false);
                P(b, PrimitiveType.Sphere, neck, new Vector3(0, 0.23f, 0.1f), new Vector3(0.09f, 0.09f, 0.09f), default, false);
                P(b, PrimitiveType.Cube, grey, new Vector3(0, 0.13f, -0.16f), new Vector3(0.1f, 0.03f, 0.14f), default, false);
                birds.Add(b);
            }
            var feeder = Person(tr, "Sitting_Idle_Loop", new Vector3(0, 0.05f, 1.6f), 180f);      // an old man with a bag of bread
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.42f, 1.65f), new Vector3(2f, 0.08f, 0.45f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.72f, 1.88f), new Vector3(2f, 0.4f, 0.06f));
            Person(tr, "Walk_Loop", new Vector3(-2.5f, 0, -1.5f), 60f, true);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                // they peck about, and now and then the flock goes up, circles and comes down again
                float cyc = t % 22f, up = cyc > 16f ? Mathf.Sin((cyc - 16f) / 6f * Mathf.PI) : 0f;
                for (int k = 0; k < birds.Count; k++)
                {
                    var b = birds[k]; float a = k * 2.399f, r = 0.4f + (k % 7) * 0.45f;
                    var basePos = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    var fly = new Vector3(Mathf.Cos(a + t * 1.3f) * (r + 2f), up * (3f + (k % 5) * 0.5f), Mathf.Sin(a + t * 1.3f) * (r + 2f));
                    b.localPosition = Vector3.Lerp(basePos + new Vector3(0, Mathf.Abs(Mathf.Sin(t * 3f + k)) * 0.02f, 0), fly, up);
                    if (up <= 0f) b.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(t * 4f + k * 1.7f)) * 25f, k * 53f + Mathf.Sin(t * 0.3f + k) * 30f, 0);
                }
            };
            v.look = L(v, new Vector3(0, 0.4f, 0.3f)); v.view = 6f;
        }

        void Goats()
        {
            var v = PlaceGood("Z12 goats in the village", 1, 5, () => Day || TestAll, 10f, 70f, 6f, 6f, 4f); if (v == null || cv == null) return;
            FaceFront(v); var tr = v.go.transform;
            // a dry-stone pen; the goats are deer-sized, short and brown or white
            for (int s = 0; s < 10; s++) { float a = s * Mathf.PI * 2f / 10f; if (s == 7) continue; P(tr, PrimitiveType.Cube, Stone, new Vector3(Mathf.Cos(a) * 4.5f, 0.4f, Mathf.Sin(a) * 4.5f), new Vector3(2.9f, 0.8f, 0.6f), new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0)); }
            Color[] coats = { new Color(0.45f, 0.32f, 0.22f), new Color(0.72f, 0.7f, 0.66f), new Color(0.2f, 0.18f, 0.16f), new Color(0.7f, 0.55f, 0.4f) };
            for (int g = 0; g < 7; g++) { float a = g * 2.2f, r = 0.8f + (g % 3) * 1.1f; Beast(tr, "deer", new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), g * 61f, 0.5f, coats[g % coats.Length], g % 3 == 0 ? "Walk" : "Idle"); }
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-2f, 0.3f, 2.4f), new Vector3(1.6f, 0.35f, 0.5f));      // the trough
            P(tr, PrimitiveType.Sphere, Cloth(new Color(0.78f, 0.68f, 0.38f)), new Vector3(2.4f, 0.3f, 2.2f), new Vector3(1.4f, 0.6f, 1f));      // hay
            var herd = Person(tr, "Idle_Loop", new Vector3(5.4f, 0, -1.5f), 250f, era <= 2);
            if (herd != null) P(herd.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.8f, 0.2f), new Vector3(0.03f, 0.85f, 0.03f), default, false);      // the crook
            v.look = L(v, new Vector3(0, 0.6f, 0)); v.view = 11f;
        }

        void Paddock()
        {
            var v = PlaceGood("Z13 horses in the paddock", 2, 7, () => Day || TestAll, 20f, 120f, 9f, 9f, 4f); if (v == null || cv == null) return;
            FaceFront(v); var tr = v.go.transform;
            // post and rail fence
            for (int s = 0; s < 4; s++) for (int k = 0; k <= 5; k++)
            {
                var a = new Vector3(-7f, 0, -5f); var dirs = new[] { new Vector3(14f, 0, 0), new Vector3(0, 0, 10f), new Vector3(-14f, 0, 0), new Vector3(0, 0, -10f) };
                var start = s == 0 ? a : s == 1 ? new Vector3(7f, 0, -5f) : s == 2 ? new Vector3(7f, 0, 5f) : new Vector3(-7f, 0, 5f);
                var p = start + dirs[s] * (k / 5f);
                P(tr, PrimitiveType.Cylinder, Wood, p + new Vector3(0, 0.6f, 0), new Vector3(0.14f, 0.6f, 0.14f));
                if (k < 5) for (int r = 0; r < 2; r++) { var m = p + dirs[s] * 0.1f; P(tr, PrimitiveType.Cube, Planks, m + new Vector3(0, 0.55f + r * 0.5f, 0), s % 2 == 0 ? new Vector3(2.8f, 0.1f, 0.06f) : new Vector3(0.06f, 0.1f, 2f), default, false); }
            }
            var horses = new List<Transform>();
            for (int h = 0; h < 4; h++) { var st = Horse(tr, new Vector3(-4f + h * 2.6f, 0, -1f + (h % 2) * 2.5f), h * 80f + 30f, 300 + h, h == 2 ? "Walk" : "Idle"); if (st != null) horses.Add(tr.GetChild(tr.childCount - 1)); }
            var foal = Horse(tr, new Vector3(-2.6f, 0, 2.6f), 150f, 309, "Idle"); if (foal != null) tr.GetChild(tr.childCount - 1).localScale = Vector3.one * 0.6f;
            Person(tr, "Idle_FoldArms_Loop", new Vector3(7.6f, 0, 0), 270f);      // leaning on the fence
            Person(tr, "Idle_Loop", new Vector3(7.6f, 0, 1f), 260f, true);
            float t = 0f;
            v.tick = dt => { t += dt; if (horses.Count > 2) { var w = horses[2]; w.localPosition = new Vector3(Mathf.Cos(t * 0.12f) * 4f, 0, Mathf.Sin(t * 0.12f) * 2.6f); w.localRotation = Quaternion.Euler(0, -t * 0.12f * Mathf.Rad2Deg, 0); } };
            v.look = L(v, new Vector3(0, 1f, 0)); v.view = 17f;
        }

        // ------------------------------------------------------------ lights after dark

        void LitWindows()
        {
            var v = PlaceGood("Z14 house fronts after dark", 2, 10, () => Night || Dusk || TestAll, 6f, 60f, 8f, 7f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // the light of each age: a candle, an oil lamp, gas, the bulb, the blue of a television
            Color light = era <= 3 ? new Color(1f, 0.55f, 0.2f) : era <= 4 ? new Color(1f, 0.7f, 0.35f) : era <= 5 ? new Color(1f, 0.85f, 0.5f) : era <= 6 ? new Color(1f, 0.9f, 0.7f) : new Color(0.95f, 0.95f, 1f);
            float glow = era <= 3 ? 1.1f : era <= 5 ? 1.6f : 2.2f;
            var lit = GlowMat(light, glow); var dark = Paint(new Color(0.08f, 0.09f, 0.11f), 0.9f);
            var tv = GlowMat(new Color(0.45f, 0.6f, 1f), 2.4f);
            Material[] walls = { Whitewash, Brick, era <= 3 ? Stone : Paint(new Color(0.85f, 0.7f, 0.45f), 0.3f), Whitewash };
            int floors = era <= 3 ? 1 : era <= 5 ? 2 : 3;
            var flick = new List<Renderer>();
            for (int h = 0; h < 4; h++)
            {
                float x = -6f + h * 4f;
                P(tr, PrimitiveType.Cube, walls[h], new Vector3(x, floors * 1.5f, 1.5f), new Vector3(3.9f, floors * 3f, 3f));
                P(tr, PrimitiveType.Cube, Roof, new Vector3(x, floors * 3f + 0.15f, 1.5f), new Vector3(4.1f, 0.3f, 3.3f));
                P(tr, PrimitiveType.Cube, Wood, new Vector3(x - 0.9f, 1f, -0.01f), new Vector3(0.9f, 2f, 0.04f), default, false);      // the door
                for (int f = 0; f < floors; f++) for (int w = 0; w < 2; w++)
                {
                    if (f == 0 && w == 0) continue;
                    int k = h * 7 + f * 3 + w; bool on = k % 5 != 2;
                    bool isTv = era >= 7 && k % 4 == 1;
                    var g = P(tr, PrimitiveType.Cube, !on ? dark : isTv ? tv : lit, new Vector3(x - 0.8f + w * 1.6f, 1.6f + f * 3f, -0.02f), new Vector3(0.9f, 1.1f, 0.04f), default, false);
                    if (isTv) flick.Add(g.GetComponent<Renderer>());
                    P(tr, PrimitiveType.Cube, Wood, new Vector3(x - 0.8f + w * 1.6f, 1.6f + f * 3f, -0.05f), new Vector3(0.06f, 1.1f, 0.03f), default, false);      // the window bar
                }
                if (h % 2 == 0) { var l = new GameObject("Window light").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(x, 1.6f, -1.2f); l.type = LightType.Point; l.range = 5f; l.intensity = era <= 3 ? 0.7f : 1.1f; l.color = light; }
            }
            // a lamp at the corner from gas on
            if (era >= 4)
            {
                P(tr, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.22f, 0.2f)), new Vector3(2.2f, 1.7f, -1.6f), new Vector3(0.1f, 1.7f, 0.1f));
                P(tr, PrimitiveType.Cube, GlowMat(era <= 5 ? new Color(1f, 0.8f, 0.45f) : new Color(1f, 0.92f, 0.8f), 3f), new Vector3(2.2f, 3.5f, -1.6f), new Vector3(0.35f, 0.4f, 0.35f), default, false);
                var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(2.2f, 3.3f, -1.6f); l.type = LightType.Point; l.range = 9f; l.intensity = 1.6f; l.color = era <= 5 ? new Color(1f, 0.78f, 0.45f) : new Color(1f, 0.92f, 0.82f);
            }
            Person(tr, "Walk_Loop", new Vector3(-1f, 0, -1.8f), 90f);
            float t = 0f;
            v.tick = dt => { t += dt; foreach (var r in flick) if (r != null) r.sharedMaterial.SetFloat("_Intensity", 1.8f + Mathf.PerlinNoise(t * 4f, r.GetInstanceID() * 0.01f) * 1.4f); };
            v.look = L(v, new Vector3(0, floors * 1.2f, 0)); v.view = 16f;
        }

        void NeonSigns()
        {
            var v = PlaceGood("Z15 neon signs on the shops", 6, 10, () => Night || Dusk || TestAll, 6f, 60f, 7f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            Color[] cols = { new Color(1f, 0.2f, 0.55f), new Color(0.2f, 0.85f, 1f), new Color(1f, 0.6f, 0.15f), new Color(0.5f, 1f, 0.35f) };
            var signs = new List<(Renderer r, Material on, float rate)>();
            for (int s = 0; s < 4; s++)
            {
                float x = -6f + s * 4f;
                P(tr, PrimitiveType.Cube, s % 2 == 0 ? Brick : Paint(new Color(0.4f, 0.42f, 0.45f), 0.4f), new Vector3(x, 3f, 1.5f), new Vector3(3.9f, 6f, 3f));
                P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.92f, 0.75f), 1.2f), new Vector3(x, 1.3f, -0.02f), new Vector3(3f, 1.8f, 0.04f), default, false);      // the lit shop window
                var on = GlowMat(cols[s], 3.2f);
                // the sign: a bar of light and a few "letters" under it
                var bar = P(tr, PrimitiveType.Cube, on, new Vector3(x, 3.2f, -0.12f), new Vector3(3f, 0.12f, 0.06f), default, false);
                signs.Add((bar.GetComponent<Renderer>(), on, 0.5f + s * 0.37f));
                for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cube, on, new Vector3(x - 1f + k * 0.66f, 2.75f, -0.12f), new Vector3(0.4f, 0.55f, 0.05f), default, false);
                var l = new GameObject("Neon").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(x, 2.9f, -1.2f); l.type = LightType.Point; l.range = 6f; l.intensity = 1.5f; l.color = cols[s];
            }
            for (int i = 0; i < 4; i++) Person(tr, i % 2 == 0 ? "Walk_Loop" : "Idle_Talking_Loop", new Vector3(-5f + i * 3f, 0, -1.8f - (i % 2) * 0.6f), i % 2 == 0 ? 90f : 200f);
            var wet = Paint(new Color(0.15f, 0.15f, 0.17f), 0.95f);
            P(tr, PrimitiveType.Cube, wet, new Vector3(0, 0.02f, -2.5f), new Vector3(16f, 0.03f, 3f), default, false);      // the shiny pavement
            float t = 0f;
            v.tick = dt => { t += dt; foreach (var (r, on, rate) in signs) if (r != null) on.SetFloat("_Intensity", Mathf.Sin(t * rate * 6f) > -0.85f ? 3.2f : 0.4f); };
            v.look = L(v, new Vector3(0, 2.5f, 0)); v.view = 15f;
        }
    }
}
