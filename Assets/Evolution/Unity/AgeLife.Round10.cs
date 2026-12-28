using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round ten in the towns: lessons under the big tree, the schoolhouse with its bell, the university and its
    /// graduation day; the lighthouse with its turning beam, the fishing fleet at the quay, a wreck on the rocks and the
    /// lifeboat; the observatory, the laboratory, the radio telescope and the whole town watching the rocket go up.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round10Builders()
        {
            yield return TreeSchool; yield return Schoolhouse; yield return University;
            yield return Lighthouse; yield return FishingFleet; yield return Shipwreck;
            yield return Observatory; yield return Laboratory; yield return RadioTelescope; yield return SkyWatchCrowd;
        }

        static Material Slate => StructureVisuals.Mat("rusty_metal_02", 2f, new Color(0.16f, 0.18f, 0.17f), 0.1f);
        static Material Whitewash => StructureVisuals.Mat("clay_plaster", 1.4f, new Color(1.25f, 1.22f, 1.15f), 0.1f, "Building", 0.8f);
        static Material Brick => StructureVisuals.Mat("clay_plaster", 1.6f, new Color(0.88f, 0.62f, 0.52f), 0.08f, "Building", 0.7f);
        static Material Roof => StructureVisuals.Mat("clay_plaster", 1.4f, new Color(0.62f, 0.3f, 0.2f), 0.1f);

        /// <summary>An unlit see-through colour (a light beam, a screen, a bulb): the particle shader, which is always in the build.</summary>
        static Material Unlit(Color c) { var m = new Material(Shader.Find("Evolution/Particle")) { name = "AgeLifeUnlit" }; m.SetColor("_Color", c); m.color = c; return m; }

        /// <summary>A solid thing that gives off its own light (a screen, a bulb).</summary>
        static Material GlowMat(Color c, float intensity = 1f) { var m = new Material(Shader.Find("Evolution/Glow")) { name = "AgeLifeGlow" }; m.SetColor("_Color", c); m.SetFloat("_Intensity", intensity); return m; }

        static Material leafMat;
        static Material LeafMat { get { if (leafMat == null) { leafMat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "AgeLifeLeaf" }; leafMat.SetFloat("_UseVertexColor", 0f); leafMat.SetColor("_Color", new Color(0.36f, 0.55f, 0.24f)); leafMat.SetFloat("_Glossiness", 0.08f); } return leafMat; } }
        /// <summary>A tree's crown as many small clumps of leaves (one big sphere drew dark).</summary>
        static void Canopy(Transform tr, Vector3 c, float r)
        {
            for (int k = 0; k < 26; k++)
            {
                float a = k * 2.399f, y = (k % 5) / 4f;
                float rr = r * Mathf.Sqrt(1f - (y - 0.4f) * (y - 0.4f)) * (0.55f + (k % 3) * 0.2f);
                P(tr, PrimitiveType.Sphere, LeafMat, c + new Vector3(Mathf.Cos(a) * rr, (y - 0.4f) * r * 1.1f, Mathf.Sin(a) * rr), new Vector3(1.6f, 1.1f, 1.5f) * (r / 3f), new Vector3(0, k * 37f, 0), false);
            }
        }

        static Material PaleStone => StructureVisuals.Mat("stacked_stone_wall", 1.4f, new Color(1.3f, 1.28f, 1.22f), 0.08f, "Building", 0.9f);

        /// <summary>Turns a scene so its front (local -z) faces the way the camera usually comes from.</summary>
        static void FaceFront(Vig v) { v.go.transform.rotation = Quaternion.Euler(0, 218.5f, 0); }
        static Vector3 L(Vig v, Vector3 local) => v.go.transform.TransformPoint(local);

        /// <summary>The open sea nearest the town and the way out to it.</summary>
        bool SeaSpot(float from, out Vec2 at, out Vec2 dir)
        {
            at = default; dir = default;
            for (float r = from; r < 1400f; r += 30f)
                for (int k = 0; k < 24; k++)
                {
                    var d = new Vec2(Mathf.Cos(k * 0.2618f), Mathf.Sin(k * 0.2618f));
                    var q = centre + d * r;
                    var b = world.BiomeAt(q);
                    if ((b == Biome.Sea || b == Biome.DeepSea) && world.HeightAt(q) < Sea - 1.5f) { at = q; dir = d; return true; }
                }
            return false;
        }

        // ------------------------------------------------------------ schools

        void TreeSchool()
        {
            var v = Place("V1 lessons under the big tree", 2, 4, () => Day && Dry && Wd != 6, 10f, 40f, 6f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var bark = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.5f, 0.4f, 0.32f));
            P(tr, PrimitiveType.Cylinder, bark, new Vector3(0, 2.2f, 2f), new Vector3(0.9f, 2.2f, 0.9f));
                        Canopy(tr, new Vector3(0, 5.2f, 2f), 3.2f);
            P(tr, PrimitiveType.Cube, Slate, new Vector3(0.9f, 1.3f, 1.4f), new Vector3(1.2f, 0.8f, 0.05f), new Vector3(0, 0, 0));      // the slate on the trunk
            Person(tr, "Idle_Talking_Loop", new Vector3(0, 0, 1.0f), 180f);
            for (int i = 0; i < 8; i++)
                Person(tr, "Sitting_Idle_Loop", new Vector3(-2.1f + (i % 4) * 1.4f, 0, -1.2f - (i / 4) * 1.2f), 0f, true);
            v.look = L(v, new Vector3(0, 1.2f, 0.5f)); v.view = 13f;
        }

        void Schoolhouse()
        {
            var v = Place("V2 the schoolhouse and its bell", 3, 6, () => true, 12f, 60f, 8f); if (v == null) return;
            if (!Footprint(v, 6f, 6f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2f, 0), new Vector3(9f, 4f, 6f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.6f, -1.55f), new Vector3(9.4f, 0.15f, 3.6f), new Vector3(-30f, 0, 0));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 4.6f, 1.55f), new Vector3(9.4f, 0.15f, 3.6f), new Vector3(30f, 0, 0));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.1f, -3.02f), new Vector3(1.3f, 2.2f, 0.06f));      // the door
            for (int w = 0; w < 4; w++) if (w != 2) P(tr, PrimitiveType.Cube, Paint(new Color(0.45f, 0.6f, 0.7f), 0.85f), new Vector3(-3.3f + w * 2.2f, 2.3f, -3.02f), new Vector3(1.1f, 1.3f, 0.05f), default, false);
            // the little bell tower on the ridge
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 6.2f, 0), new Vector3(1.2f, 1.6f, 1.2f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 7.2f, 0), new Vector3(1.5f, 0.3f, 1.5f));
            var bell = new GameObject("Bell").transform; bell.SetParent(tr, false); bell.localPosition = new Vector3(0, 6.9f, 0);
            P(bell, PrimitiveType.Cylinder, Metal(new Color(0.8f, 0.6f, 0.28f)), new Vector3(0, -0.3f, 0), new Vector3(0.6f, 0.3f, 0.6f));
            // children going in, a teacher at the door; at playtime they run in the yard
            for (int i = 0; i < 6; i++) Person(tr, i % 2 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-2.5f + i, 0, -5f - (i % 2)), 0f, true);
            Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0, -3.6f), 180f);
            float t = 0f;
            v.tick = dt => { t += dt; bool ring = (H > 7.8f && H < 8.1f) || TestAll; bell.localRotation = Quaternion.Euler(0, 0, ring ? Mathf.Sin(t * 3f) * 30f : 0f); };
            v.look = v.at + Vector3.up * 2.6f; v.view = 16f;
        }

        void University()
        {
            var v = Place("V3 the university and graduation day", 4, 10, () => tribe.school >= 4 || TestAll, 40f, 200f, 14f); if (v == null) return;
            if (!Footprint(v, 18f, 14f)) return;
            FaceFront(v); var tr = v.go.transform;
            var stone = StructureVisuals.Mat("stacked_stone_wall", 1.4f, new Color(1.35f, 1.3f, 1.2f), 0.08f, "Building", 0.9f);
            P(tr, PrimitiveType.Cube, StructureVisuals.Mat("dirt", 3f, new Color(0.55f, 0.75f, 0.4f), 0.05f, "Ground", 0.6f), new Vector3(0, 0.03f, -2f), new Vector3(26f, 0.06f, 16f), default, false);      // the lawn of the quad
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 5f, 9f), new Vector3(30f, 10f, 6f));      // the main hall
            P(tr, PrimitiveType.Cube, stone, new Vector3(-15f, 4f, -1f), new Vector3(6f, 8f, 16f));      // the two wings
            P(tr, PrimitiveType.Cube, stone, new Vector3(15f, 4f, -1f), new Vector3(6f, 8f, 16f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 10.4f, 9f), new Vector3(30.6f, 0.8f, 6.6f));
            P(tr, PrimitiveType.Cube, stone, new Vector3(0, 13f, 9f), new Vector3(4f, 6f, 4f));      // the clock tower
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.93f, 0.85f), 0.3f), new Vector3(0, 14f, 6.95f), new Vector3(2.2f, 0.05f, 2.2f), new Vector3(90f, 0, 0), false);
            P(tr, PrimitiveType.Cube, Metal(new Color(0.45f, 0.6f, 0.5f)), new Vector3(0, 16.6f, 9f), new Vector3(4.4f, 1.2f, 4.4f));
            for (int c = 0; c < 8; c++) P(tr, PrimitiveType.Cylinder, stone, new Vector3(-10.5f + c * 3f, 3.5f, 5.6f), new Vector3(0.8f, 3.5f, 0.8f));
            for (int w = 0; w < 9; w++) P(tr, PrimitiveType.Cube, Paint(new Color(0.4f, 0.5f, 0.6f), 0.85f), new Vector3(-12f + w * 3f, 7.6f, 5.97f), new Vector3(1.2f, 2f, 0.05f), default, false);
            // the students in black gowns; on graduation day the caps go up
            var gown = Cloth(new Color(0.08f, 0.08f, 0.1f));
            var caps = new List<Transform>();
            for (int i = 0; i < 14; i++)
            {
                var s = Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-6.5f + (i % 7) * 2.1f, 0, -2f - (i / 7) * 2.2f), 180f + (i % 5 - 2) * 12f);
                if (s == null) continue;
                P(s.transform, PrimitiveType.Cylinder, gown, new Vector3(0, 0.75f, 0), new Vector3(0.52f, 0.7f, 0.52f), default, false);
                var cap = P(s.transform, PrimitiveType.Cube, gown, new Vector3(0, 1.86f, 0), new Vector3(0.34f, 0.03f, 0.34f), new Vector3(0, 45f, 0), false).transform;
                caps.Add(cap);
            }
            for (int f = 0; f < 6; f++) Person(tr, "Idle_Loop", new Vector3(-8f + f * 3.2f, 0, -8.5f), 0f, f % 2 == 1);      // the families
            float t = 0f;
            v.tick = dt =>
            {
                t += dt; bool grad = sim.Graduation(tribe) || TestAll;
                for (int i = 0; i < caps.Count; i++)
                {
                    float ph = grad ? Mathf.Repeat(t * 0.5f + i * 0.13f, 1f) : 0f;
                    float up = grad ? Mathf.Sin(ph * Mathf.PI) * 3.5f : 0f;
                    caps[i].localPosition = new Vector3(0, 1.86f + up, 0); caps[i].localRotation = Quaternion.Euler(grad ? ph * 400f : 0f, 45f + ph * 300f, 0);
                }
            };
            v.look = L(v, new Vector3(0, 4f, 2f)); v.view = 34f;
        }

        // ------------------------------------------------------------ ships and harbours

        void Lighthouse()
        {
            if (!In(3, 10) || !SeaSpot(40f, out var sea, out var dir)) return;
            var land = sea - dir * 30f;
            for (int k = 0; k < 12 && world.IsWaterAt(land); k++) land -= dir * 10f;
            if (world.IsWaterAt(land)) return;
            var v = V("V4 the lighthouse on the point", 3, 10, () => tribe.lighthouse || TestAll, G(land), 700f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            P(tr, PrimitiveType.Cylinder, PaleStone, new Vector3(0, -1f, 0), new Vector3(8f, 2.4f, 8f));      // the rock it stands on
            var white = Whitewash; var red = Paint(new Color(0.75f, 0.15f, 0.12f), 0.3f);
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cylinder, s % 2 == 0 ? white : red, new Vector3(0, 1.5f + s * 3f, 0), new Vector3(4.2f - s * 0.3f, 1.5f, 4.2f - s * 0.3f));
            P(tr, PrimitiveType.Cylinder, Metal(new Color(0.15f, 0.16f, 0.15f)), new Vector3(0, 18.2f, 0), new Vector3(3.6f, 0.2f, 3.6f));
            P(tr, PrimitiveType.Cylinder, Paint(new Color(1f, 0.95f, 0.8f), 0.9f), new Vector3(0, 19.4f, 0), new Vector3(2f, 1f, 2f));      // the lantern room
            P(tr, PrimitiveType.Sphere, red, new Vector3(0, 20.6f, 0), new Vector3(2.3f, 1.2f, 2.3f));
            Person(tr, "Idle_Loop", new Vector3(2.2f, 18.3f, 0), 90f);      // the keeper on the gallery
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(-6f, 1.5f, -2f), new Vector3(5f, 3f, 4f));      // the keeper's cottage
            P(tr, PrimitiveType.Cube, Roof, new Vector3(-6f, 3.2f, -2f), new Vector3(5.4f, 0.4f, 4.4f));
            var beam = new GameObject("Beam").transform; beam.SetParent(tr, false); beam.localPosition = new Vector3(0, 19.4f, 0);
            var glow = Unlit(new Color(1f, 0.92f, 0.7f, 0.22f));
            var b = P(beam, PrimitiveType.Cylinder, glow, new Vector3(0, 0, 30f), new Vector3(1.2f, 30f, 1.2f), new Vector3(90f, 0, 0), false);
            var lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(beam, false); lamp.type = LightType.Point; lamp.range = 30f; lamp.intensity = 2.2f; lamp.color = new Color(1f, 0.9f, 0.7f);
            v.tick = dt =>
            {
                bool dark = Night || Dusk || world.storm || TestAll;
                b.SetActive(dark && !TestAll || Night); lamp.enabled = dark;
                beam.Rotate(0, dt * 40f, 0, Space.Self);
            };
            v.look = v.at + Vector3.up * 12f; v.view = 40f;
        }

        void FishingFleet()
        {
            if (!In(3, 6) || !SeaSpot(30f, out var sea, out var dir)) return;
            var v = V("V5 the fishing fleet at the quay", 3, 6, () => tribe.ships > 0 || TestAll, new Vector3(sea.x, Sea, sea.y), 600f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.y, 0, -dir.x));
            var hull = StructureVisuals.Mat("rough_wood", 1f, new Color(0.9f, 0.75f, 0.58f));
            Color[] paints = { new Color(0.15f, 0.35f, 0.6f), new Color(0.75f, 0.2f, 0.15f), new Color(0.9f, 0.85f, 0.75f), new Color(0.2f, 0.5f, 0.35f) };
            P(tr, PrimitiveType.Cube, PaleStone, new Vector3(0, -0.6f, -6f), new Vector3(30f, 3f, 4f));      // the quay
            int n = Mathf.Clamp(tribe.ships, 4, 7);
            var boats = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                var bt = new GameObject("Boat").transform; bt.SetParent(tr, false); bt.localPosition = new Vector3(-12f + i * 4f, 0, -1.5f + (i % 2) * 2.5f);
                P(bt, PrimitiveType.Cube, hull, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.8f, 5f));
                P(bt, PrimitiveType.Cube, Paint(paints[(i + tribe.id) % paints.Length], 0.4f), new Vector3(0, 0.75f, 0), new Vector3(1.7f, 0.12f, 5.1f), default, false);
                P(bt, PrimitiveType.Cylinder, Wood, new Vector3(0, 2.8f, 0.4f), new Vector3(0.1f, 2.4f, 0.1f), default, false);
                if (era >= 5) P(bt, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.3f, -1.2f), new Vector3(1.2f, 1f, 1.2f), default, false);      // the wheelhouse
                if (i == 1) Person(bt, "Idle_Loop", new Vector3(0, 0.7f, 1f), 90f);
                boats.Add(bt);
            }
            for (int f = 0; f < 4; f++) Person(tr, f % 2 == 0 ? "Walk_Carry_Loop" : "Idle_Talking_Loop", new Vector3(-6f + f * 3.5f, 0.9f, -6f), 0f);
            for (int c = 0; c < 5; c++) P(tr, PrimitiveType.Cube, Planks, new Vector3(-9f + c * 1.3f, 1.2f, -7f), new Vector3(0.8f, 0.5f, 0.6f));      // crates of fish
            float t = 0f;
            v.tick = dt => { t += dt; for (int i = 0; i < boats.Count; i++) boats[i].localPosition = new Vector3(boats[i].localPosition.x, Mathf.Sin(t * 0.9f + i) * 0.12f, boats[i].localPosition.z); };
            v.look = v.at + new Vector3(0, 1.5f, 0); v.view = 24f;
        }

        void Shipwreck()
        {
            if (!In(3, 10) || !SeaSpot(30f, out var sea, out var dir)) return;
            for (int k = 0; k < 4 && world.IsWaterAt(sea + dir * 30f); k++) sea += dir * 30f;
            sea += new Vec2(-dir.y, dir.x) * 60f;
            if (!world.IsWaterAt(sea)) sea -= new Vec2(-dir.y, dir.x) * 120f;
            var v = V("V6 a wreck on the rocks and the lifeboat", 3, 10, () => (world.storm && tribe.wrecks > 0) || TestAll, new Vector3(sea.x, Sea, sea.y), 600f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.y, 0, -dir.x));
            var hull = StructureVisuals.Mat("rough_wood", 1f, new Color(0.85f, 0.7f, 0.55f));
            for (int r = 0; r < 5; r++) P(tr, PrimitiveType.Sphere, PaleStone, new Vector3(-4f + r * 2.4f, 0.2f, (r % 2) * 2f), new Vector3(3f, 2.2f + r % 3, 2.6f));      // the rocks
            var wreck = new GameObject("Wreck").transform; wreck.SetParent(tr, false); wreck.localPosition = new Vector3(0, 0.6f, 4f); wreck.localRotation = Quaternion.Euler(0, 25f, 22f);
            P(wreck, PrimitiveType.Cube, hull, Vector3.zero, new Vector3(4f, 1.8f, 13f));
            P(wreck, PrimitiveType.Cylinder, Wood, new Vector3(0, 4.5f, 1f), new Vector3(0.25f, 4.5f, 0.25f));
            P(wreck, PrimitiveType.Cube, Cloth(new Color(0.85f, 0.8f, 0.7f)), new Vector3(1.2f, 5f, 1f), new Vector3(2.5f, 3f, 0.05f), new Vector3(0, 0, 25f));      // the torn sail
            // the lifeboat (or the rowing boat in the old days) coming out
            var boat = new GameObject("Lifeboat").transform; boat.SetParent(tr, false);
            var orange = Paint(era >= 6 ? new Color(0.95f, 0.45f, 0.1f) : new Color(0.3f, 0.35f, 0.5f), 0.4f);
            P(boat, PrimitiveType.Cube, orange, new Vector3(0, 0.3f, 0), new Vector3(2f, 0.9f, 6f));
            if (era >= 6) P(boat, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.3f, -0.6f), new Vector3(1.6f, 1.1f, 2f));
            for (int i = 0; i < 4; i++) Person(boat, "Idle_Loop", new Vector3(i % 2 == 0 ? -0.5f : 0.5f, 0.7f, 1f + (i / 2) * 1.3f), 0f);
            float t = 0f;
            v.tick = dt =>
            {
                t += dt;
                wreck.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 3f, 25f, 22f + Mathf.Sin(t * 1.1f) * 4f);
                boat.localPosition = new Vector3(14f - Mathf.PingPong(t * 0.8f, 9f), Mathf.Sin(t * 1.4f) * 0.4f, -4f + Mathf.PingPong(t * 0.4f, 5f));
                boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.2f) * 6f, -70f, Mathf.Sin(t * 0.9f) * 8f);
            };
            v.look = v.at + new Vector3(0, 2f, 0); v.view = 28f;
        }

        // ------------------------------------------------------------ science and the space race

        void Observatory()
        {
            var v = Place("V7 the observatory on the hill", 4, 10, () => tribe.observatory || TestAll, 60f, 260f, 10f); if (v == null) return;
            if (!Footprint(v, 8f, 8f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Whitewash, new Vector3(0, 2.2f, 0), new Vector3(9f, 2.2f, 9f));
            var dome = new GameObject("Dome").transform; dome.SetParent(tr, false); dome.localPosition = new Vector3(0, 6f, 0);
            P(dome, PrimitiveType.Sphere, Paint(new Color(0.82f, 0.85f, 0.9f), 0.65f), Vector3.zero, new Vector3(9.2f, 9.2f, 9.2f));
            P(dome, PrimitiveType.Cube, Paint(new Color(0.22f, 0.24f, 0.28f), 0.3f), new Vector3(0, 2.2f, -3.3f), new Vector3(1.4f, 3.6f, 0.4f), new Vector3(38f, 0, 0), false);      // the open slit
            P(dome, PrimitiveType.Cylinder, Metal(new Color(0.2f, 0.22f, 0.25f)), new Vector3(0, 2.6f, -3.1f), new Vector3(0.5f, 1.6f, 0.5f), new Vector3(50f, 0, 0), false);      // the telescope
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.1f, -4.52f), new Vector3(1.2f, 2.2f, 0.06f));
            Person(tr, "Idle_Talking_Loop", new Vector3(1.6f, 0, -6f), 180f);
            Person(tr, "Idle_Loop", new Vector3(-0.4f, 0, -6.3f), 160f, true);
            float dt0 = 0f; v.tick = dt => { dt0 += dt; dome.localRotation = Quaternion.Euler(0, Mathf.Sin(dt0 * 0.05f) * 25f, 0); };
            v.look = v.at + Vector3.up * 5f; v.view = 18f;
        }

        void Laboratory()
        {
            var v = Place("V8 the laboratory", 5, 10, () => tribe.laboratory || TestAll, 10f, 80f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var coat = Cloth(new Color(1.1f, 1.1f, 1.08f));
            var glass = Unlit(new Color(0.7f, 0.9f, 1f, 0.45f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2.5f, 2.2f), new Vector3(8f, 5f, 0.3f));      // the back wall and the bench
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.95f, 0.6f), new Vector3(6f, 0.1f, 1.4f));
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, new Vector3(l < 2 ? -2.8f : 2.8f, 0.45f, l % 2 == 0 ? 0.05f : 1.15f), new Vector3(0.1f, 0.9f, 0.1f));
            Color[] liquids = { new Color(0.3f, 0.8f, 0.4f), new Color(0.85f, 0.3f, 0.6f), new Color(0.3f, 0.55f, 0.95f), new Color(0.95f, 0.8f, 0.2f) };
            for (int f = 0; f < 8; f++)
            {
                var pos = new Vector3(-2.5f + f * 0.7f, 1.12f, 0.5f + (f % 2) * 0.4f);
                P(tr, PrimitiveType.Cylinder, glass, pos + Vector3.up * 0.14f, new Vector3(0.18f, 0.16f, 0.18f), default, false);
                P(tr, PrimitiveType.Sphere, Paint(liquids[f % liquids.Length], 0.9f), pos + Vector3.up * 0.06f, new Vector3(0.16f, 0.1f, 0.16f), default, false);
            }
            for (int s = 0; s < 3; s++) P(tr, PrimitiveType.Cube, Wood, new Vector3(0, 2.2f + s * 0.8f, 2f), new Vector3(6f, 0.06f, 0.3f));      // the shelves of jars
            for (int j = 0; j < 12; j++) P(tr, PrimitiveType.Cylinder, Paint(liquids[j % 4] * 0.7f, 0.8f), new Vector3(-2.6f + (j % 6) * 1f, 2.42f + (j / 6) * 0.8f, 2f), new Vector3(0.22f, 0.17f, 0.22f), default, false);
            for (int k = 0; k < 2; k++)
            {
                var sci = Person(tr, k == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1f + k * 2.2f, 0, -0.4f), 0f);
                if (sci != null) P(sci.transform, PrimitiveType.Cylinder, coat, new Vector3(0, 0.95f, 0), new Vector3(0.5f, 0.6f, 0.5f), default, false);
            }
            var lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(tr, false); lamp.transform.localPosition = new Vector3(0, 3.5f, -0.5f); lamp.type = LightType.Point; lamp.range = 8f; lamp.intensity = 1.2f; lamp.color = new Color(1f, 0.96f, 0.9f);
            v.look = L(v, new Vector3(0, 1.4f, 0.6f)); v.view = 6.5f;
        }

        void RadioTelescope()
        {
            var v = Place("V9 the radio telescope", 7, 10, () => true, 120f, 400f, 14f); if (v == null) return;
            if (!Footprint(v, 10f, 10f)) return;
            FaceFront(v); var tr = v.go.transform;
            var white = Paint(new Color(0.95f, 0.95f, 0.93f), 0.35f);
            P(tr, PrimitiveType.Cube, Stone, new Vector3(0, 0.5f, 0), new Vector3(8f, 1f, 8f));
            P(tr, PrimitiveType.Cylinder, white, new Vector3(0, 5f, 0), new Vector3(1.6f, 4.5f, 1.6f));
            var head = new GameObject("Dish").transform; head.SetParent(tr, false); head.localPosition = new Vector3(0, 10f, 0); head.localRotation = Quaternion.Euler(-50f, 0, 0);
            P(head, PrimitiveType.Sphere, white, new Vector3(0, 0, 0), new Vector3(16f, 16f, 3.2f));      // the dish
            P(head, PrimitiveType.Sphere, Metal(new Color(0.55f, 0.58f, 0.6f)), new Vector3(0, 0, -0.9f), new Vector3(15f, 15f, 2.4f));
            for (int a = 0; a < 3; a++) P(head, PrimitiveType.Cylinder, white, Quaternion.Euler(0, 0, a * 120f) * new Vector3(0, 3.4f, -3.2f), new Vector3(0.2f, 4f, 0.2f), new Vector3(-60f, 0, a * 120f), false);
            P(head, PrimitiveType.Sphere, white, new Vector3(0, 0, -6.5f), new Vector3(1.2f, 1.2f, 1.2f), default, false);
            Person(tr, "Idle_Loop", new Vector3(5f, 0, -5f), 220f);
            float t = 0f;
            v.tick = dt => { t += dt; head.localRotation = Quaternion.Euler(-50f + Mathf.Sin(t * 0.05f) * 8f, t * 1.5f, 0); };
            v.look = v.at + Vector3.up * 8f; v.view = 30f;
        }

        void SkyWatchCrowd()
        {
            var v = Place("V10 the whole town watching the rocket", 5, 10, () => sim.InSkyWatch(tribe) || TestAll, 6f, 60f, 9f); if (v == null) return;
            if (!Footprint(v, 8f, 8f)) return;
            FaceFront(v); var tr = v.go.transform;
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.399f, r = 2f + (i % 6) * 1.1f;
                Person(tr, i % 5 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), (i % 4) * 8f - 12f, i % 3 == 0);
            }
            // the rocket climbing on its trail of smoke, far off over the sea
            var rocket = new GameObject("Rocket").transform; rocket.SetParent(tr, false);
            P(rocket, PrimitiveType.Cylinder, Paint(new Color(0.95f, 0.95f, 0.95f), 0.5f), Vector3.zero, new Vector3(1.2f, 4f, 1.2f));
            P(rocket, PrimitiveType.Sphere, Paint(new Color(0.8f, 0.15f, 0.1f), 0.5f), new Vector3(0, 4f, 0), new Vector3(1.2f, 2f, 1.2f));
            Fire(rocket, new Vector3(0, -4.6f, 0), 1.6f);
            var smoke = Cloth(new Color(0.95f, 0.95f, 0.95f));
            var puffs = new List<Transform>();
            for (int s = 0; s < 14; s++) puffs.Add(P(tr, PrimitiveType.Sphere, smoke, Vector3.zero, Vector3.one * (2f + s * 0.4f), default, false).transform);
            // a screen for the moon walk, in the square
            if (era >= 7) P(tr, PrimitiveType.Cube, Paint(new Color(0.25f, 0.3f, 0.35f), 0.8f), new Vector3(-9f, 3.5f, 10f), new Vector3(7f, 4f, 0.2f));
            float t = 0f;
            v.tick = dt =>
            {
                t = Mathf.Repeat(t + dt * 0.08f, 1f);
                var basePos = new Vector3(12f, 0, 70f);
                var pos = basePos + new Vector3(t * 10f, t * t * 120f + 6f, t * 12f);
                rocket.localPosition = pos; rocket.localRotation = Quaternion.Euler(t * 25f, 0, -t * 15f);
                for (int s = 0; s < puffs.Count; s++) { float u = Mathf.Max(0f, t - s * 0.02f); puffs[s].localPosition = basePos + new Vector3(u * 10f, u * u * 120f + 2f, u * 12f); }
            };
            v.look = L(v, new Vector3(0, 8f, 20f)); v.view = 40f;
        }
    }
}
