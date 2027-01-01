using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twelve in the towns: the healer's hut, the bone-setter, the modern hospital with its ambulance; a house
    /// on fire with a bucket chain, a horse pump or a fire engine, and the fire station; the smithy, the cobbler and tailor,
    /// the barber, the corner shop, the supermarket; the cinema, a café and the night bus after dark; umbrellas, puddles,
    /// steam from the drains and fog in the harbour.</summary>
    public partial class AgeLife
    {
        IEnumerable<Action> Round12Builders()
        {
            yield return HealersHut; yield return BoneSetter; yield return ModernHospital;
            yield return HouseOnFire; yield return FireStation;
            yield return Smithy; yield return CobblerTailor; yield return Barber; yield return CornerShop; yield return Supermarket;
            yield return CinemaNight; yield return NightCafe; yield return NightBus;
            yield return Umbrellas; yield return Puddles; yield return DrainSteam; yield return HarbourFog;
        }

        /// <summary>Drops a scene that stands on a steep slope (more than <paramref name="rise"/> metres up or down across it).</summary>
        bool Flat(Vig v, float r, float rise = 2.2f)
        {
            if (v == null) return false;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 9; k++)
            {
                var q = new Vec2(v.at.x + (k % 3 - 1) * r, v.at.z + (k / 3 - 1) * r);
                float h = world.HeightAt(q); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            if (hi - lo <= rise) return true;
            vigs.Remove(v); Destroy(v.go); return false;
        }

        /// <summary>Like Place, but tries several spots (wider each time) for one that is fairly flat and not on top of
        /// another scene, then clears the wild growth off it and off the camera's usual line.</summary>
        Vig PlaceGood(string name, int lo, int hi, Func<bool> when, float r0, float r1, float clear, float r, float rise = -1f)
        {
            if (era < lo || era > hi) return null;
            if (rise < 0f) rise = Mathf.Max(2.2f, r * 0.45f);
            Vec2 best = default; float bestRise = float.MaxValue;
            for (int k = 0; k < 10; k++)
            {
                var q = Spot(r0, r1 * (1f + k * 0.3f), clear);
                bool crowded = false;
                float near = Mathf.Max(r * 1.6f + 3f, 16f);
                foreach (var o in vigs) if ((new Vector2(o.at.x - q.x, o.at.z - q.y)).sqrMagnitude < near * near) { crowded = true; break; }
                if (!crowded) foreach (var kv in CityView.Layout) { float rr = kv.Value.maxR + 4f + r; if (Vec2.SqrDist(kv.Value.centre, q) < rr * rr) { crowded = true; break; } }
                if (!crowded && Railway.NearAny(q, r + 6f)) crowded = true;      // a scene once stood across the town's railway
                if (crowded) continue;
                bool wet = false;
                for (int j = 0; j < 9 && !wet; j++) wet = world.IsWaterAt(new Vec2(q.x + (j % 3 - 1) * r, q.y + (j / 3 - 1) * r));
                if (wet) continue;      // never out on the water (a garage band and the neon street once stood on the sea floor)
                float lo2 = float.MaxValue, hi2 = float.MinValue;
                for (int j = 0; j < 9; j++) { float h = world.HeightAt(new Vec2(q.x + (j % 3 - 1) * r, q.y + (j / 3 - 1) * r)); lo2 = Mathf.Min(lo2, h); hi2 = Mathf.Max(hi2, h); }
                if (hi2 - lo2 < bestRise) { bestRise = hi2 - lo2; best = q; }
                if (bestRise <= rise) break;
            }
            if (bestRise > rise * 1.8f || bestRise == float.MaxValue) return null;      // nowhere flat enough near the town
            var v = V(name, lo, hi, when, G(best)); if (v == null) return null;
            var wv = GetComponent<WorldView>();
            if (wv != null)
            {
                wv.ClearDecor(best, r + 3f);
                for (float d = 4f; d < 20f; d += 4f) wv.ClearDecor(new Vec2(best.x + 0.62f * d, best.y + 0.78f * d), 4f);
            }
            return v;
        }

        /// <summary>Gets a small scene ready: dropped if it lands on another scene or a steep slope; otherwise the wild
        /// trees, bushes and boulders are cleared off it and off the line the camera usually looks along.</summary>
        bool Settle(Vig v, float r, float rise = 2.2f)
        {
            if (v == null || Crowded(v, r * 1.6f + 4f) || !Flat(v, r, rise)) return false;
            var wv = GetComponent<WorldView>(); if (wv == null) return true;
            wv.ClearDecor(new Vec2(v.at.x, v.at.z), r + 3f);
            for (float d = 4f; d < v.view * 0.7f + 6f; d += 4f) wv.ClearDecor(new Vec2(v.at.x + 0.62f * d, v.at.z + 0.78f * d), 4f);
            return true;
        }

        /// <summary>Keeps the camera's mark on the first of a scene's walkers (street scenes had the people off frame).</summary>
        void LookAtWalker(Vig v, GameObject w, float up = 1.4f)
        {
            if (w == null) return;
            var old = v.tick; var t = w.transform;
            v.tick = dt => { old?.Invoke(dt); if (t != null) v.look = t.position + Vector3.up * up; };
        }

        static readonly Color Coat = new Color(1.15f, 1.15f, 1.12f);

        // ------------------------------------------------------------ medicine

        void HealersHut()
        {
            var v = PlaceGood("X1 the healer's hut", 1, 3, () => tribe.medicine >= 1 || TestAll, 8f, 40f, 4f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            var thatch = M("clay_plaster", new Color(0.85f, 0.75f, 0.45f));
            P(tr, PrimitiveType.Cylinder, Clay, new Vector3(0, 1.1f, 1.5f), new Vector3(4f, 1.1f, 4f));
            P(tr, PrimitiveType.Sphere, thatch, new Vector3(0, 2.4f, 1.5f), new Vector3(4.8f, 2.2f, 4.8f));      // the thatched roof
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.9f, -0.5f), new Vector3(0.9f, 1.8f, 0.05f));
            for (int k = 0; k < 7; k++) P(tr, PrimitiveType.Cylinder, Paint(k % 2 == 0 ? new Color(0.45f, 0.6f, 0.3f) : new Color(0.6f, 0.55f, 0.3f), 0.1f), new Vector3(-1.5f + k * 0.5f, 1.9f, -0.6f), new Vector3(0.18f, 0.25f, 0.18f), default, false);      // bunches of herbs under the eaves
            P(tr, PrimitiveType.Cube, Planks, new Vector3(1.8f, 0.4f, -1.2f), new Vector3(1.8f, 0.15f, 0.7f));      // a bench with a sick man on it
            Person(tr, "Sitting_Idle_Loop", new Vector3(1.8f, 0.05f, -1.3f), 180f);
            Person(tr, "Idle_Talking_Loop", new Vector3(0.8f, 0, -1.8f), 60f);
            P(tr, PrimitiveType.Cylinder, Clay, new Vector3(-1.4f, 0.25f, -1.4f), new Vector3(0.5f, 0.25f, 0.5f));      // the pot of brew
            Fire(tr, new Vector3(-1.4f, 0.02f, -1.4f), 0.35f);
            v.look = L(v, new Vector3(0.5f, 1.2f, 0)); v.view = 8f;
        }

        void BoneSetter()
        {
            var v = PlaceGood("X2 the bone-setter", 2, 5, () => tribe.medicine >= 2 || TestAll, 6f, 40f, 4f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.6f, 2f), new Vector3(6f, 3.2f, 0.25f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0.6f), new Vector3(2.1f, 0.1f, 0.8f));      // the table
            for (int l = 0; l < 4; l++) P(tr, PrimitiveType.Cube, Wood, new Vector3(l < 2 ? -0.95f : 0.95f, 0.35f, l % 2 == 0 ? 0.3f : 0.9f), new Vector3(0.08f, 0.7f, 0.08f));
            var pat = Person(tr, "Sitting_Idle_Loop", new Vector3(0.2f, 0.4f, 0.6f), 90f);
            if (pat != null) P(pat.transform, PrimitiveType.Cylinder, Cloth(new Color(1.2f, 1.2f, 1.15f)), new Vector3(0.18f, 1.05f, 0.25f), new Vector3(0.14f, 0.2f, 0.14f), new Vector3(70f, 0, 0), false);      // the splinted arm
            var doc = Person(tr, "Idle_Talking_Loop", new Vector3(-0.3f, 0, -0.4f), 30f);
            if (doc != null) P(doc.transform, PrimitiveType.Cylinder, Cloth(new Color(0.25f, 0.22f, 0.2f)), new Vector3(0, 0.9f, 0), new Vector3(0.52f, 0.6f, 0.52f), default, false);      // the dark gown
            for (int s = 0; s < 6; s++) P(tr, PrimitiveType.Cylinder, Paint(new Color(0.55f + s * 0.05f, 0.4f, 0.3f), 0.6f), new Vector3(-2.2f + s * 0.25f, 1.55f, 1.82f), new Vector3(0.14f, 0.12f, 0.14f), default, false);      // jars on the shelf
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-1.6f, 1.4f, 1.85f), new Vector3(1.8f, 0.05f, 0.25f));
            Person(tr, "Idle_Loop", new Vector3(1.6f, 0, -1f), 300f, true);      // a worried child
            v.look = L(v, new Vector3(0, 1f, 0.5f)); v.view = 6.5f;
        }

        void ModernHospital()
        {
            var v = PlaceGood("X3 the hospital and the ambulance", 5, 10, () => tribe.medicine >= 4 || TestAll, 30f, 180f, 12f, 10f, 4f); if (v == null || !Footprint(v, 14f, 10f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 7f, 6f), new Vector3(26f, 14f, 10f));
            var glass = Paint(new Color(0.45f, 0.62f, 0.75f), 0.9f);
            for (int f = 0; f < 4; f++) P(tr, PrimitiveType.Cube, glass, new Vector3(0, 2.2f + f * 3.2f, 0.98f), new Vector3(24f, 1.4f, 0.05f), default, false);      // window bands
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2.2f, -1.5f), new Vector3(8f, 0.3f, 5f));      // the canopy over the entrance
            for (int c = 0; c < 2; c++) P(tr, PrimitiveType.Cylinder, Whitewash, new Vector3(c == 0 ? -3.6f : 3.6f, 1.1f, -3.6f), new Vector3(0.25f, 1.1f, 0.25f));
            var red = Paint(new Color(0.85f, 0.12f, 0.12f), 0.3f);
            P(tr, PrimitiveType.Cube, red, new Vector3(0, 12f, 0.9f), new Vector3(0.8f, 2.6f, 0.1f), default, false);      // the red cross
            P(tr, PrimitiveType.Cube, red, new Vector3(0, 12f, 0.9f), new Vector3(2.6f, 0.8f, 0.1f), default, false);
            // the ambulance at the door
            var amb = new GameObject("Ambulance").transform; amb.SetParent(tr, false); amb.localPosition = new Vector3(2f, 0, -4.5f); amb.localRotation = Quaternion.Euler(0, 90f, 0);
            P(amb, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.05f), 0.6f), new Vector3(0, 1.3f, -0.5f), new Vector3(2.1f, 2.2f, 3.6f));
            P(amb, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.05f), 0.6f), new Vector3(0, 0.95f, 1.8f), new Vector3(2f, 1.5f, 1.4f));
            P(amb, PrimitiveType.Cube, red, new Vector3(0, 1.3f, -0.5f), new Vector3(2.12f, 0.3f, 3.62f), default, false);      // the red band
            P(amb, PrimitiveType.Cube, glass, new Vector3(0, 1.35f, 2.52f), new Vector3(1.7f, 0.6f, 0.04f), default, false);
            for (int w = 0; w < 4; w++) P(amb, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.2f), new Vector3(w < 2 ? -1.05f : 1.05f, 0.38f, w % 2 == 0 ? -1.4f : 1.6f), new Vector3(0.76f, 0.1f, 0.76f), new Vector3(0, 0, 90f), false);
            var lamp = P(amb, PrimitiveType.Cube, GlowMat(new Color(0.3f, 0.5f, 1f), 2f), new Vector3(0, 2.5f, 0.6f), new Vector3(0.9f, 0.18f, 0.25f), default, false).GetComponent<Renderer>();
            // a stretcher going in
            var str = Person(tr, "Walk_Carry_Loop", new Vector3(-1f, 0, -2.6f), 0f);
            Person(tr, "Walk_Carry_Loop", new Vector3(-1f, 0, -4.4f), 0f);
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.08f), 0.3f), new Vector3(-1f, 0.85f, -3.5f), new Vector3(0.6f, 0.15f, 2f), default, false);
            for (int i = 0; i < 3; i++) { var n = Person(tr, "Idle_Loop", new Vector3(3f + i * 1.2f, 0, -2.2f), 200f); if (n != null) P(n.transform, PrimitiveType.Cylinder, Cloth(Coat), new Vector3(0, 0.95f, 0), new Vector3(0.5f, 0.6f, 0.5f), default, false); }
            float t = 0f;
            v.tick = dt => { t += dt; if (lamp != null) lamp.enabled = Mathf.Repeat(t * 2.5f, 1f) < 0.5f; };
            v.look = L(v, new Vector3(0, 4f, -1f)); v.view = 30f;
        }

        // ------------------------------------------------------------ fires

        void HouseOnFire()
        {
            if (!In(2, 10)) return;
            var at = sim.FireSpot(tribe);
            var v = V("X4 a house on fire", 2, 10, () => sim.InTownFire(tribe) || TestAll, G(at), 500f); if (v == null || Crowded(v, 8f)) return;
            FaceFront(v); var tr = v.go.transform;
            var burnt = StructureVisuals.Mat("rough_wood", 1f, new Color(0.35f, 0.3f, 0.27f));
            P(tr, PrimitiveType.Cube, era >= 4 ? Brick : Planks, new Vector3(0, 2f, 3f), new Vector3(6f, 4f, 5f));
            P(tr, PrimitiveType.Cube, burnt, new Vector3(-1.2f, 4.5f, 3f), new Vector3(3.6f, 0.2f, 5.4f), new Vector3(0, 0, 25f));      // half the roof fallen in
            for (int k = 0; k < 3; k++) Fire(tr, new Vector3(-1.8f + k * 1.6f, 3.8f + (k % 2) * 0.6f, 2.4f + (k % 2)), 1.6f);
            Fire(tr, new Vector3(1.6f, 1.6f, 0.45f), 0.9f);      // out of the window
            Smoke(tr, new Vector3(0, 5f, 3f), 14f, 3f, new Color(0.18f, 0.17f, 0.16f, 0.7f), 10f, 2f);
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(tr, false); glow.transform.localPosition = new Vector3(0, 3f, 0); glow.type = LightType.Point; glow.range = 18f; glow.intensity = 2.5f; glow.color = new Color(1f, 0.55f, 0.2f);
            if (era <= 4)
            {
                // the bucket chain from the well
                P(tr, PrimitiveType.Cylinder, Stone, new Vector3(9f, 0.4f, -3f), new Vector3(1.2f, 0.4f, 1.2f));
                for (int i = 0; i < 9; i++)
                {
                    var p = Person(tr, "Idle_Loop", new Vector3(8.5f - i * 0.95f, 0, -2.6f + i * 0.35f), 90f + (i % 2) * 180f, i == 8);
                    if (p != null) P(p.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.25f, 0.85f, 0.25f), new Vector3(0.22f, 0.15f, 0.22f), default, false);      // a bucket
                }
            }
            else
            {
                var engine = new GameObject("Engine").transform; engine.SetParent(tr, false); engine.localPosition = new Vector3(6f, 0, -2f); engine.localRotation = Quaternion.Euler(0, -20f, 0);
                var red = Paint(new Color(0.85f, 0.1f, 0.08f), 0.5f);
                if (era == 5)
                {
                    P(engine, PrimitiveType.Cube, red, new Vector3(0, 1.1f, 0), new Vector3(1.6f, 1f, 2.6f));      // the horse pump
                    P(engine, PrimitiveType.Cylinder, Metal(new Color(1f, 0.8f, 0.4f)), new Vector3(0, 2f, 0.3f), new Vector3(0.6f, 0.6f, 0.6f));
                    for (int w = 0; w < 4; w++) P(engine, PrimitiveType.Cylinder, Wood, new Vector3(w < 2 ? -0.85f : 0.85f, 0.55f, w % 2 == 0 ? -0.9f : 0.9f), new Vector3(1.1f, 0.06f, 1.1f), new Vector3(0, 0, 90f), false);
                    var h = new GameObject("H").transform; h.SetParent(engine, false); h.localPosition = new Vector3(0, 0, 3.2f);
                    if (cv != null) { var st = cv.MakeSteed(h, 81); if (st != null) st.Keep("Idle", 1f); }
                }
                else
                {
                    P(engine, PrimitiveType.Cube, red, new Vector3(0, 1.4f, 0), new Vector3(2.4f, 2.2f, 7f));      // the fire engine
                    P(engine, PrimitiveType.Cube, Paint(new Color(0.4f, 0.55f, 0.65f), 0.9f), new Vector3(0, 2f, 3.52f), new Vector3(2.1f, 0.8f, 0.05f), default, false);
                    for (int w = 0; w < 6; w++) P(engine, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.2f), new Vector3(w % 2 == 0 ? -1.2f : 1.2f, 0.45f, -2.4f + (w / 2) * 2.4f), new Vector3(0.9f, 0.12f, 0.9f), new Vector3(0, 0, 90f), false);
                    var ladder = P(engine, PrimitiveType.Cube, Metal(new Color(0.8f, 0.8f, 0.82f)), new Vector3(0, 4.5f, -3f), new Vector3(0.6f, 0.15f, 9f), new Vector3(-35f, 0, 0), false);
                    var beacon = P(engine, PrimitiveType.Cube, GlowMat(new Color(0.3f, 0.5f, 1f), 2f), new Vector3(0, 2.6f, 2.6f), new Vector3(1f, 0.2f, 0.3f), default, false).GetComponent<Renderer>();
                    float bt = 0f; var old = v.tick; v.tick = dt => { old?.Invoke(dt); bt += dt; if (beacon != null) beacon.enabled = Mathf.Repeat(bt * 3f, 1f) < 0.5f; };
                }
                // firemen with the hose
                for (int i = 0; i < 4; i++)
                {
                    var f = Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(2.5f + i * 0.9f, 0, -1.2f - i * 0.4f), 330f);
                    if (f == null) continue;
                    P(f.transform, PrimitiveType.Sphere, Paint(era >= 7 ? new Color(0.95f, 0.85f, 0.2f) : new Color(0.75f, 0.6f, 0.25f), 0.6f), new Vector3(0, 1.85f, 0), new Vector3(0.3f, 0.2f, 0.34f), default, false);      // the helmet
                }
                // the jet of water
                var water = new GameObject("Jet").transform; water.SetParent(tr, false); water.localPosition = new Vector3(2.5f, 1.2f, -1.2f);
                var ps = water.gameObject.AddComponent<ParticleSystem>();
                var main = ps.main; main.startLifetime = 1.1f; main.startSpeed = 11f; main.startSize = 0.25f; main.startColor = new Color(0.85f, 0.9f, 1f, 0.55f); main.gravityModifier = 0.6f; main.maxParticles = 400;
                var em = ps.emission; em.rateOverTime = 160f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.05f;
                water.localRotation = Quaternion.LookRotation(new Vector3(-0.4f, 0.55f, 0.75f));
                water.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            }
            for (int i = 0; i < 8; i++) Person(tr, "Idle_Loop", new Vector3(-7f + (i % 4) * 1.1f, 0, -4f - (i / 4) * 1f), 30f, i % 3 == 0);      // the neighbours watching
            v.look = L(v, new Vector3(1f, 2.5f, 0)); v.view = 17f;
        }

        void FireStation()
        {
            var v = PlaceGood("X5 the fire station", 4, 10, () => tribe.brigade >= 2 || TestAll, 15f, 90f, 7f, 5f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 3f, 2.5f), new Vector3(9f, 6f, 5f));
            var red = Paint(new Color(0.85f, 0.1f, 0.08f), 0.5f);
            for (int d = 0; d < 2; d++) P(tr, PrimitiveType.Cube, red, new Vector3(d == 0 ? -2.2f : 2.2f, 1.8f, -0.02f), new Vector3(3.2f, 3.6f, 0.05f), default, false);      // the big doors
            P(tr, PrimitiveType.Cube, Brick, new Vector3(3.8f, 6.5f, 4f), new Vector3(2f, 13f, 2f));      // the tower where the hoses dry
            P(tr, PrimitiveType.Cube, Roof, new Vector3(3.8f, 13.2f, 4f), new Vector3(2.4f, 0.4f, 2.4f));
            var bell = new GameObject("Bell").transform; bell.SetParent(tr, false); bell.localPosition = new Vector3(3.8f, 12f, 2.9f);
            P(bell, PrimitiveType.Cylinder, Metal(new Color(0.9f, 0.7f, 0.3f)), new Vector3(0, -0.2f, 0), new Vector3(0.6f, 0.3f, 0.6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.05f, 0.9f), 0.3f), new Vector3(-1f, 5f, -0.03f), new Vector3(4f, 0.6f, 0.04f), default, false);      // the sign
            for (int i = 0; i < 3; i++)
            {
                var f = Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-3f + i * 1.3f, 0, -1.6f), 180f);
                if (f != null) P(f.transform, PrimitiveType.Sphere, Paint(new Color(0.75f, 0.6f, 0.25f), 0.6f), new Vector3(0, 1.85f, 0), new Vector3(0.3f, 0.2f, 0.34f), default, false);
            }
            v.look = L(v, new Vector3(0, 3f, 0)); v.view = 15f;
        }

        // ------------------------------------------------------------ crafts and shops

        void Smithy()
        {
            var v = PlaceGood("X6 the smithy", 2, 6, () => (tribe.shops >= 1 || TestAll) && Day, 6f, 40f, 4f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            for (int c = 0; c < 4; c++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(c < 2 ? -2.4f : 2.4f, 1.3f, c % 2 == 0 ? -0.6f : 2.6f), new Vector3(0.18f, 1.3f, 0.18f));
            P(tr, PrimitiveType.Cube, Roof, new Vector3(0, 2.7f, 1f), new Vector3(5.6f, 0.2f, 4.2f), new Vector3(-6f, 0, 0));
            P(tr, PrimitiveType.Cube, Stone, new Vector3(-1.4f, 0.5f, 2f), new Vector3(1.6f, 1f, 1.2f));      // the forge
            Fire(tr, new Vector3(-1.4f, 1.02f, 2f), 0.5f);
            P(tr, PrimitiveType.Cube, Metal(new Color(0.35f, 0.35f, 0.38f)), new Vector3(0.6f, 0.75f, 0.8f), new Vector3(0.7f, 0.25f, 0.3f));      // the anvil on its stump
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0.6f, 0.3f, 0.8f), new Vector3(0.5f, 0.3f, 0.5f));
            var smith = Person(tr, "Idle_Loop", new Vector3(0.6f, 0, 0.1f), 0f);
            Transform hammer = null;
            if (smith != null)
            {
                P(smith.transform, PrimitiveType.Cube, Cloth(new Color(0.4f, 0.28f, 0.18f)), new Vector3(0, 0.9f, 0.14f), new Vector3(0.45f, 0.7f, 0.05f), default, false);      // the leather apron
                hammer = new GameObject("Hammer").transform; hammer.SetParent(smith.transform, false); hammer.localPosition = new Vector3(0.3f, 1.25f, 0.35f);
                P(hammer, PrimitiveType.Cylinder, Wood, new Vector3(0, 0, 0.15f), new Vector3(0.04f, 0.18f, 0.04f), new Vector3(90f, 0, 0), false);
                P(hammer, PrimitiveType.Cube, Metal(new Color(0.3f, 0.3f, 0.32f)), new Vector3(0, 0, 0.33f), new Vector3(0.1f, 0.1f, 0.18f), default, false);
            }
            for (int k = 0; k < 5; k++) P(tr, PrimitiveType.Cube, Metal(new Color(0.4f, 0.38f, 0.36f)), new Vector3(2.2f, 1.3f + k * 0.25f, 2.55f), new Vector3(0.7f, 0.04f, 0.05f), new Vector3(0, 0, k * 8f), false);      // tools on the back wall
            Person(tr, "Idle_Talking_Loop", new Vector3(2f, 0, -1.4f), 220f);      // a customer with a broken sickle
            float t = 0f;
            v.tick = dt => { t += dt; if (hammer != null) hammer.localRotation = Quaternion.Euler(Mathf.Abs(Mathf.Sin(t * 4f)) * -70f + 20f, 0, 0); };
            v.look = L(v, new Vector3(0, 1.1f, 1f)); v.view = 8f;
        }

        void CobblerTailor()
        {
            var v = PlaceGood("X7 the cobbler and the tailor", 2, 5, () => (tribe.shops >= 1 || TestAll) && Day, 4f, 40f, 4f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 1.6f), new Vector3(7f, 3.6f, 0.3f));
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -1.8f : 1.8f;
                P(tr, PrimitiveType.Cube, Cloth(Banner[(s + tribe.id) % Banner.Length]), new Vector3(x, 2.6f, 0.8f), new Vector3(3f, 0.05f, 1.6f), new Vector3(-12f, 0, 0), false);      // the awning
                P(tr, PrimitiveType.Cube, Planks, new Vector3(x, 0.75f, 0.6f), new Vector3(2.4f, 0.08f, 0.7f));
                Person(tr, "Sitting_Idle_Loop", new Vector3(x, 0, 1.15f), 180f);
            }
            for (int k = 0; k < 6; k++) P(tr, PrimitiveType.Cube, Paint(new Color(0.35f + k * 0.04f, 0.22f, 0.14f), 0.5f), new Vector3(-2.8f + k * 0.38f, 0.86f, 0.5f), new Vector3(0.12f, 0.14f, 0.3f), default, false);      // shoes on the cobbler's bench
            for (int k = 0; k < 4; k++) P(tr, PrimitiveType.Cylinder, Cloth(Banner[k % Banner.Length]), new Vector3(1.0f + k * 0.5f, 0.86f, 0.5f), new Vector3(0.3f, 0.1f, 0.3f), new Vector3(0, 0, 90f), false);      // bolts of cloth
            var dummy = P(tr, PrimitiveType.Capsule, Cloth(new Color(0.3f, 0.35f, 0.55f)), new Vector3(3.2f, 1f, 0.6f), new Vector3(0.45f, 0.6f, 0.35f));      // a coat on the dummy
            for (int i = 0; i < 3; i++) Person(tr, i == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-1.5f + i * 1.6f, 0, -0.8f), 0f, i == 2);
            v.look = L(v, new Vector3(0, 1f, 0.6f)); v.view = 8.5f;
        }

        void Barber()
        {
            var v = PlaceGood("X8 the barber", 3, 7, () => (tribe.shops >= 2 || TestAll) && Day, 4f, 40f, 4f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 1.8f, 1.5f), new Vector3(5f, 3.6f, 0.3f));
            var pole = new GameObject("Pole").transform; pole.SetParent(tr, false); pole.localPosition = new Vector3(-2f, 1.8f, 1.2f);
            for (int s = 0; s < 6; s++) P(pole, PrimitiveType.Cylinder, Paint(s % 3 == 0 ? new Color(0.85f, 0.12f, 0.12f) : s % 3 == 1 ? new Color(1.1f, 1.1f, 1.08f) : new Color(0.15f, 0.25f, 0.7f), 0.6f), new Vector3(0, -0.5f + s * 0.18f, 0), new Vector3(0.18f, 0.09f, 0.18f), new Vector3(0, 0, 18f), false);      // the striped pole
            P(tr, PrimitiveType.Cube, Paint(new Color(0.85f, 0.9f, 0.95f), 0.95f), new Vector3(0.4f, 1.5f, 1.33f), new Vector3(1.2f, 0.9f, 0.03f), default, false);      // the mirror
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.12f, 0.12f)), new Vector3(0.4f, 0.55f, 0.8f), new Vector3(0.7f, 0.12f, 0.6f));      // the chair
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.12f, 0.12f)), new Vector3(0.4f, 1f, 1.05f), new Vector3(0.7f, 0.8f, 0.1f));
            var sitter = Person(tr, "Sitting_Idle_Loop", new Vector3(0.4f, 0.15f, 0.75f), 180f);
            if (sitter != null) P(sitter.transform, PrimitiveType.Cylinder, Cloth(Coat), new Vector3(0, 1.05f, 0), new Vector3(0.6f, 0.35f, 0.6f), default, false);      // the cape
            var b = Person(tr, "Idle_Talking_Loop", new Vector3(1.1f, 0, 0.6f), 250f);
            if (b != null) P(b.transform, PrimitiveType.Cylinder, Cloth(Coat), new Vector3(0, 0.95f, 0), new Vector3(0.5f, 0.55f, 0.5f), default, false);
            Person(tr, "Sitting_Idle_Loop", new Vector3(-1.2f, 0.1f, 0.9f), 150f);      // waiting his turn
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-1.2f, 0.42f, 0.9f), new Vector3(1f, 0.08f, 0.45f));
            float t = 0f;
            v.tick = dt => { t += dt; pole.localRotation = Quaternion.Euler(0, t * 60f, 0); };
            v.look = L(v, new Vector3(0, 1f, 0.6f)); v.view = 6.5f;
        }

        void CornerShop()
        {
            var v = PlaceGood("X9 the corner shop", 5, 8, () => (tribe.shops >= 3 || TestAll) && Day, 3f, 40f, 4f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 2.4f, 2f), new Vector3(6f, 4.8f, 3.6f));
            var win = Paint(new Color(0.45f, 0.6f, 0.7f), 0.95f);
            P(tr, PrimitiveType.Cube, win, new Vector3(-1.4f, 1.4f, 0.18f), new Vector3(2.4f, 1.6f, 0.04f), default, false);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(1.4f, 1.1f, 0.18f), new Vector3(1f, 2.2f, 0.04f), default, false);      // the door
            P(tr, PrimitiveType.Cube, Cloth(new Color(0.2f, 0.45f, 0.3f)), new Vector3(0, 2.6f, -0.3f), new Vector3(6.2f, 0.05f, 1.2f), new Vector3(-15f, 0, 0), false);      // the awning
            P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1f, 0.85f), 0.3f), new Vector3(0, 3.5f, 0.17f), new Vector3(4f, 0.5f, 0.04f), default, false);      // the sign
            Color[] fruit = { new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.65f, 0.15f), new Color(0.4f, 0.65f, 0.2f) };
            for (int c = 0; c < 3; c++)
            {
                P(tr, PrimitiveType.Cube, Planks, new Vector3(-2.4f + c * 0.9f, 0.4f, -0.4f), new Vector3(0.8f, 0.4f, 0.6f));      // crates outside
                P(tr, PrimitiveType.Sphere, Paint(fruit[c], 0.5f), new Vector3(-2.4f + c * 0.9f, 0.65f, -0.4f), new Vector3(0.7f, 0.2f, 0.5f), default, false);
            }
            var keeper = Person(tr, "Idle_Talking_Loop", new Vector3(1.4f, 0, -0.5f), 200f);
            if (keeper != null) P(keeper.transform, PrimitiveType.Cube, Cloth(Coat), new Vector3(0, 0.85f, 0.14f), new Vector3(0.45f, 0.65f, 0.05f), default, false);      // the apron
            var shopper = Person(tr, "Idle_Loop", new Vector3(0.3f, 0, -1.4f), 20f);
            if (shopper != null) P(shopper.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.3f, 0.7f, 0.1f), new Vector3(0.35f, 0.15f, 0.35f), default, false);      // a basket
            Person(tr, "Idle_Loop", new Vector3(-1f, 0, -1.6f), 10f, true);
            v.look = L(v, new Vector3(0, 1.4f, 0)); v.view = 9f;
        }

        void Supermarket()
        {
            var v = PlaceGood("X10 the supermarket", 7, 10, () => (tribe.shops >= 4 || TestAll) && Day, 30f, 200f, 14f, 12f, 3.5f); if (v == null || !Footprint(v, 16f, 12f)) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 3f, 8f), new Vector3(30f, 6f, 14f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.45f, 0.62f, 0.75f), 0.95f), new Vector3(0, 2f, 0.97f), new Vector3(20f, 3.6f, 0.05f), default, false);      // the glass front
            P(tr, PrimitiveType.Cube, Paint(Banner[(tribe.id + 1) % Banner.Length], 0.4f), new Vector3(0, 5.2f, 0.9f), new Vector3(12f, 1.2f, 0.1f), default, false);      // the sign
            var asphalt = StructureVisuals.Mat("rusty_metal_02", 4f, new Color(0.38f, 0.38f, 0.4f), 0.05f);
            P(tr, PrimitiveType.Cube, asphalt, new Vector3(0, 0.02f, -7f), new Vector3(30f, 0.04f, 14f), default, false);      // the car park
            for (int l = 0; l < 7; l++) P(tr, PrimitiveType.Cube, Paint(new Color(1.1f, 1.1f, 1.05f), 0.2f), new Vector3(-12f + l * 4f, 0.05f, -9f), new Vector3(0.12f, 0.02f, 5f), default, false);
            Color[] cars = { new Color(0.75f, 0.12f, 0.1f), new Color(0.2f, 0.3f, 0.6f), new Color(0.85f, 0.85f, 0.85f), new Color(0.15f, 0.15f, 0.16f) };
            for (int c = 0; c < 5; c++)
            {
                var car = new GameObject("Car").transform; car.SetParent(tr, false); car.localPosition = new Vector3(-10f + c * 4f + (c % 2) * 0.3f, 0, -9f);
                P(car, PrimitiveType.Cube, Paint(cars[c % cars.Length], 0.7f), new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.7f, 4.2f));
                P(car, PrimitiveType.Cube, Paint(cars[c % cars.Length], 0.7f), new Vector3(0, 1.15f, -0.2f), new Vector3(1.6f, 0.5f, 2.2f));
                P(car, PrimitiveType.Cube, Paint(new Color(0.3f, 0.4f, 0.5f), 0.95f), new Vector3(0, 1.15f, -0.2f), new Vector3(1.62f, 0.38f, 2f), default, false);
            }
            var metal = Metal(new Color(0.75f, 0.75f, 0.78f));
            for (int i = 0; i < 5; i++)
            {
                var p = Person(tr, i % 2 == 0 ? "Walk_Loop" : "Idle_Loop", new Vector3(-4f + i * 2f, 0, -2.2f - (i % 2) * 1.2f), i % 2 == 0 ? 180f : 0f, i == 3);
                // a trolley in front of them
                var tro = new GameObject("Trolley").transform; tro.SetParent(tr, false); tro.localPosition = new Vector3(-4f + i * 2f, 0, -2.9f - (i % 2) * 1.2f);
                P(tro, PrimitiveType.Cube, metal, new Vector3(0, 0.7f, 0), new Vector3(0.55f, 0.45f, 0.8f), default, false);
                P(tro, PrimitiveType.Cube, Paint(Banner[i % Banner.Length], 0.4f), new Vector3(0, 0.85f, 0), new Vector3(0.4f, 0.2f, 0.6f), default, false);      // the shopping
            }
            v.look = L(v, new Vector3(0, 2.5f, -2f)); v.view = 26f;
        }

        // ------------------------------------------------------------ night life

        void CinemaNight()
        {
            var v = PlaceGood("X11 the cinema at night", 6, 10, () => (tribe.cinema || TestAll) && (Dusk || Night || TestAll), 6f, 60f, 6f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Brick, new Vector3(0, 4f, 3f), new Vector3(10f, 8f, 6f));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.12f, 0.12f), 0.5f), new Vector3(0, 3.5f, -0.4f), new Vector3(8f, 1.4f, 1.2f));      // the marquee
            var bulbs = GlowMat(new Color(1f, 0.85f, 0.5f), 2.2f);
            for (int b = 0; b < 16; b++) P(tr, PrimitiveType.Sphere, bulbs, new Vector3(-3.75f + b * 0.5f, 2.77f, -1.02f), Vector3.one * 0.14f, default, false);
            for (int b = 0; b < 16; b++) P(tr, PrimitiveType.Sphere, bulbs, new Vector3(-3.75f + b * 0.5f, 4.23f, -1.02f), Vector3.one * 0.14f, default, false);
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.95f, 0.85f), 1.2f), new Vector3(0, 3.5f, -1.03f), new Vector3(6.5f, 0.9f, 0.02f), default, false);      // the lit title board
            P(tr, PrimitiveType.Cube, GlowMat(new Color(0.9f, 0.25f, 0.3f), 1.6f), new Vector3(0, 6.5f, -0.02f), new Vector3(1f, 3.4f, 0.1f), default, false);      // the upright sign
            for (int d = 0; d < 3; d++) P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.8f, 0.5f), 0.8f), new Vector3(-1.5f + d * 1.5f, 1.2f, -0.02f), new Vector3(1.1f, 2.2f, 0.04f), default, false);      // lit doors
            var light = new GameObject("Light").AddComponent<Light>(); light.transform.SetParent(tr, false); light.transform.localPosition = new Vector3(0, 2.5f, -2.5f); light.type = LightType.Point; light.range = 12f; light.intensity = 1.5f; light.color = new Color(1f, 0.85f, 0.6f);
            for (int i = 0; i < 10; i++) Person(tr, i % 3 == 0 ? "Idle_Talking_Loop" : "Idle_Loop", new Vector3(-4f + i * 0.85f, 0, -2.4f - (i % 2) * 0.7f), 0f + (i % 3 - 1) * 15f);      // the queue
            v.look = L(v, new Vector3(0, 2.5f, -1f)); v.view = 13f;
        }

        void NightCafe()
        {
            var v = PlaceGood("X12 a café after dark", 4, 10, () => (Dusk || Night || TestAll) && Dry, 4f, 40f, 5f, 3f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(0, 2f, 2.4f), new Vector3(7f, 4f, 0.3f));
            for (int d = 0; d < 2; d++) P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.78f, 0.45f), 0.9f), new Vector3(d == 0 ? -1.6f : 1.6f, 1.3f, 2.23f), new Vector3(1.8f, 1.6f, 0.04f), default, false);      // lit windows
            var lampMat = GlowMat(new Color(1f, 0.82f, 0.5f), 2f);
            for (int k = 0; k < 9; k++) P(tr, PrimitiveType.Sphere, lampMat, new Vector3(-3.2f + k * 0.8f, 2.6f - Mathf.Sin(k / 8f * Mathf.PI) * 0.3f, 0.4f), Vector3.one * 0.12f, default, false);      // a string of bulbs over the tables
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(tr, false); l.transform.localPosition = new Vector3(0, 2.4f, 0); l.type = LightType.Point; l.range = 9f; l.intensity = 1.2f; l.color = new Color(1f, 0.8f, 0.5f);
            for (int t = 0; t < 3; t++)
            {
                var c = new Vector3(-2.4f + t * 2.4f, 0, 0.4f);
                Table(tr, c, 0.8f, 0.8f, Planks, Metal(new Color(0.2f, 0.2f, 0.2f)));
                P(tr, PrimitiveType.Cylinder, Paint(new Color(0.9f, 0.88f, 0.8f), 0.6f), c + new Vector3(0.15f, 0.82f, 0), new Vector3(0.08f, 0.05f, 0.08f), default, false);      // cups
                for (int s = 0; s < 2; s++) Person(tr, s == 0 ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop", c + new Vector3(s == 0 ? -0.6f : 0.6f, 0, 0), s == 0 ? 90f : -90f);
            }
            var w = Person(tr, "Walk_Carry_Loop", new Vector3(1.2f, 0, -0.9f), 270f);
            if (w != null) P(w.transform, PrimitiveType.Cube, Cloth(Coat), new Vector3(0, 0.85f, 0.14f), new Vector3(0.45f, 0.65f, 0.05f), default, false);
            v.look = L(v, new Vector3(0, 1f, 0.4f)); v.view = 9f;
        }

        void NightBus()
        {
            var v = PlaceGood("X13 the night bus", 7, 10, () => Night || TestAll, 4f, 60f, 6f, 4f); if (v == null) return;
            FaceFront(v); var tr = v.go.transform;
            // the shelter
            P(tr, PrimitiveType.Cube, Paint(new Color(0.45f, 0.6f, 0.7f), 0.95f), new Vector3(-3f, 1.2f, 1.2f), new Vector3(3f, 2.2f, 0.05f), default, false);
            P(tr, PrimitiveType.Cube, Metal(new Color(0.5f, 0.5f, 0.52f)), new Vector3(-3f, 2.35f, 0.7f), new Vector3(3.2f, 0.08f, 1.2f));
            P(tr, PrimitiveType.Cube, GlowMat(new Color(1f, 0.95f, 0.85f), 1f), new Vector3(-3f, 2.28f, 0.7f), new Vector3(2.4f, 0.03f, 0.3f), default, false);
            Person(tr, "Sitting_Idle_Loop", new Vector3(-3.4f, 0.1f, 0.85f), 180f);
            Person(tr, "Idle_Loop", new Vector3(-2.2f, 0, 0.4f), 120f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-3.2f, 0.42f, 0.9f), new Vector3(1.6f, 0.08f, 0.4f));
            // the bus, with lit windows, pulling in
            var bus = new GameObject("Bus").transform; bus.SetParent(tr, false); bus.localRotation = Quaternion.Euler(0, 90f, 0);
            P(bus, PrimitiveType.Cube, Paint(Banner[tribe.id % Banner.Length], 0.6f), new Vector3(0, 1.7f, 0), new Vector3(2.5f, 3f, 11f));
            P(bus, PrimitiveType.Cube, GlowMat(new Color(1f, 0.92f, 0.75f), 1.1f), new Vector3(1.26f, 2.1f, 0), new Vector3(0.02f, 1f, 9.5f), default, false);
            P(bus, PrimitiveType.Cube, GlowMat(new Color(1f, 0.92f, 0.75f), 1.1f), new Vector3(-1.26f, 2.1f, 0), new Vector3(0.02f, 1f, 9.5f), default, false);
            for (int h = 0; h < 2; h++) P(bus, PrimitiveType.Sphere, GlowMat(new Color(1f, 1f, 0.9f), 3f), new Vector3(h == 0 ? -0.9f : 0.9f, 0.8f, 5.52f), Vector3.one * 0.3f, default, false);
            for (int w = 0; w < 4; w++) P(bus, PrimitiveType.Cylinder, Paint(new Color(0.1f, 0.1f, 0.1f), 0.2f), new Vector3(w % 2 == 0 ? -1.25f : 1.25f, 0.5f, w < 2 ? -3.5f : 3.5f), new Vector3(1f, 0.12f, 1f), new Vector3(0, 0, 90f), false);
            float t = 0f;
            v.tick = dt => { t += dt; float u = Mathf.Repeat(t * 0.05f, 1f); bus.localPosition = new Vector3(Mathf.Lerp(-30f, 30f, u < 0.45f ? u / 0.45f * 0.5f : u < 0.6f ? 0.5f : 0.5f + (u - 0.6f) / 0.4f * 0.5f), 0, -1.6f); };
            v.look = L(v, new Vector3(-1.5f, 1.4f, 0)); v.view = 12f;
        }

        // ------------------------------------------------------------ weather on towns

        void Umbrellas()
        {
            var v = V("X14 umbrellas in the rain", 4, 10, () => world.raining || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(47); ClearPath(path);
            Color[] cols = { new Color(0.75f, 0.15f, 0.12f), new Color(0.2f, 0.4f, 0.8f), new Color(0.95f, 0.8f, 0.2f), new Color(0.25f, 0.6f, 0.35f) };
            GameObject first = null;
            for (int i = 0; i < 8; i++)
            {
                var w = Walker(v, "Walk_Loop", (i % 2 == 0) ? path : Reverse(path), 1.2f, 0.15f + i * 0.05f, i % 4 == 3);
                if (w == null) continue;
                first ??= w;
                P(w.transform, PrimitiveType.Cylinder, Metal(new Color(0.3f, 0.3f, 0.3f)), new Vector3(0.2f, 1.75f, 0.15f), new Vector3(0.025f, 0.45f, 0.025f), default, false);
                P(w.transform, PrimitiveType.Sphere, Paint(cols[i % cols.Length] * 1.4f, 0.6f), new Vector3(0.2f, 2.25f, 0.15f), new Vector3(1.5f, 0.45f, 1.5f), default, false);      // the umbrella
            }
            LookAtWalker(v, first);
            v.view = 13f;
        }

        void Puddles()
        {
            var v = V("X15 puddles on the street", 3, 10, () => world.raining || world.wet > 0.35f || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(53); if (path.Count < 2) return;
            var tr = v.go.transform;
            var water = Paint(new Color(0.62f, 0.68f, 0.74f), 0.9f);
            for (int i = 0; i < path.Count && i < 30; i += 2)
            {
                var a = path[i];
                for (int k = 0; k < 2; k++)
                {
                    var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); UnityEngine.Object.Destroy(puddle.GetComponent<Collider>());
                    puddle.transform.SetParent(tr, true);
                    puddle.transform.position = a + new Vector3((k - 0.5f) * 1.6f + (i % 3) * 0.4f, 0.03f, (i % 5) * 0.3f);
                    puddle.transform.localScale = new Vector3(1.2f + (i % 4) * 0.3f, 0.005f, 0.8f + (k % 2) * 0.4f);
                    puddle.GetComponent<Renderer>().sharedMaterial = water;
                }
            }
            var w = Walker(v, "Walk_Loop", path, 1.1f, 0.3f);
            LookAtWalker(v, w, 0.8f);
            v.look = path[Mathf.Min(path.Count - 1, 4)] + Vector3.up; v.view = 8f;
        }

        void DrainSteam()
        {
            var v = V("X16 steam from the drains", 6, 10, () => Temp < 8f || TestAll, G(centre), 300f); if (v == null) return;
            var path = Street(59); if (path.Count < 3) return;
            var tr = v.go.transform;
            for (int i = 1; i < path.Count && i < 12; i += 4)
            {
                var at = path[i];
                var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder); UnityEngine.Object.Destroy(lid.GetComponent<Collider>());
                lid.transform.SetParent(tr, true); lid.transform.position = at + Vector3.up * 0.02f; lid.transform.localScale = new Vector3(0.7f, 0.01f, 0.7f);
                lid.GetComponent<Renderer>().sharedMaterial = Metal(new Color(0.3f, 0.3f, 0.32f));
                var holder = new GameObject("Steam").transform; holder.SetParent(tr, true); holder.position = at;
                Smoke(holder, Vector3.zero, 16f, 2.4f, new Color(0.6f, 0.62f, 0.66f, 0.8f), 5f, 0.9f);
            }
            var w = Walker(v, "Walk_Formal_Loop", path, 1f, 0.1f);
            LookAtWalker(v, w, 1.2f);
            v.look = path[1] + Vector3.up * 1.2f; v.view = 9f;
        }

        void HarbourFog()
        {
            if (!In(3, 10) || !SeaSpot(30f, out var sea, out var dir)) return;
            for (int k = 0; k < 3 && world.IsWaterAt(sea + dir * 40f); k++) sea += dir * 40f;
            sea += new Vec2(dir.y, -dir.x) * 70f; if (!world.IsWaterAt(sea)) sea -= new Vec2(dir.y, -dir.x) * 140f;
            var v = V("X17 fog in the harbour", 3, 10, () => world.fog > 0.3f || TestAll, new Vector3(sea.x, Sea, sea.y), 600f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
            for (int k = 0; k < 4; k++)
            {
                var bank = new GameObject("Fog").transform; bank.SetParent(tr, false); bank.localPosition = new Vector3(-12f + k * 8f, 1f, 6f + (k % 2) * 6f);
                var ps = Smoke(bank, Vector3.zero, 10f, 14f, new Color(0.85f, 0.87f, 0.9f, 0.8f), 18f, 0.15f);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(10f, 1f, 6f);
            }
            // a ship's shape in the fog with its light
            var hull = StructureVisuals.Mat("rough_wood", 1f, new Color(0.8f, 0.72f, 0.6f));
            P(tr, PrimitiveType.Cube, hull, new Vector3(4f, 0.6f, 18f), new Vector3(4f, 2f, 16f));
            P(tr, PrimitiveType.Cube, Whitewash, new Vector3(4f, 2.8f, 14f), new Vector3(3f, 2.4f, 4f));
            P(tr, PrimitiveType.Sphere, GlowMat(new Color(1f, 0.9f, 0.6f), 3f), new Vector3(4f, 4.4f, 14f), Vector3.one * 0.4f, default, false);
            v.look = v.at + Vector3.up * 3f; v.view = 30f;
        }
    }
}
