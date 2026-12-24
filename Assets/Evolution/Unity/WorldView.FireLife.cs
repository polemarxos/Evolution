using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// The camp fire through the night: a shower of sparks each time someone feeds it, a log settling with a crack now
    /// and then; late at night it burns down to a bed of glowing coals; on damp still mornings its smoke creeps low over
    /// the ground instead of rising; and the fire nearest the camera casts shadows, so the people round it throw them on
    /// the cave walls.
    /// </summary>
    public partial class WorldView
    {
        readonly Dictionary<int, float> fireFuel = new Dictionary<int, float>();
        readonly Dictionary<int, (Renderer bed, float popAt)> fireBits = new Dictionary<int, (Renderer, float)>();
        static Material coalMat;
        public static int SparkBursts, CoalBeds, LowSmoke; public static bool TestCoals, TestLowSmoke;
        Light shadowFire;

        void FireLife()
        {
            var cam = Camera.main; if (cam == null) return;
            Vector3 cp = cam.transform.position;
            float h = world.HourOfDay;
            bool lateNight = TestCoals || h > 0.5f && h < 5f;
            // a damp, still morning: smoke spreads out low
            bool damp = TestLowSmoke || (h > 4.5f && h < 9.5f && world.wind < 0.3f && (world.wet > 0.25f || world.fog > 0.2f || world.TemperatureAt(new Vec2(cp.x, cp.z)) < 6f));
            CoalBeds = 0; LowSmoke = 0;
            Light nearest = null; float nd = 35f * 35f;
            foreach (var f in world.fires)
            {
                if (!f.alive || f.kind == FireKind.Wild || !fireObjects.TryGetValue(f.id, out var go) || go == null) continue;
                float d2 = (go.transform.position - cp).sqrMagnitude;
                // fed: sparks fly up
                if (fireFuel.TryGetValue(f.id, out var last) && f.fuelMinutes > last + 15f && d2 < 90f * 90f)
                {
                    var em = go.transform.Find("Embers"); if (em != null) { em.GetComponent<ParticleSystem>().Emit(70); SparkBursts++; }
                    AudioManager.Instance?.PlaySynthAt(SfxSynth.FireMaking(1), go.transform.position + Vector3.up * 0.3f, 0.5f, 0.7f, 30f);
                }
                fireFuel[f.id] = f.fuelMinutes;
                if (d2 > 80f * 80f) continue;
                if (!fireBits.TryGetValue(f.id, out var bits) || bits.bed == null)
                {
                    if (coalMat == null) { coalMat = CityView.Glow(new Color(1f, 0.32f, 0.08f) * 2.2f); coalMat.name = "Coals"; }
                    var bed = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bed.GetComponent<Collider>());
                    bed.name = "Coals"; bed.transform.SetParent(go.transform, false); bed.transform.localPosition = new Vector3(0, 0.06f, 0); bed.transform.localScale = new Vector3(0.75f, 0.12f, 0.75f);
                    var r = bed.GetComponent<Renderer>(); r.sharedMaterial = coalMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bits = (r, Time.time + Random.Range(4f, 12f));
                }
                // burnt low: coals glowing under a little flame, the light deeper and redder
                bool coals = lateNight || f.fuelMinutes < 25f;
                bits.bed.enabled = coals || f.fuelMinutes < 60f;
                var flames = go.transform.Find("Flames")?.GetComponent<ParticleSystem>();
                if (flames != null) { var e = flames.emission; e.rateOverTime = coals ? 10f : 40f; var m = flames.main; m.startSizeMultiplier = coals ? 0.55f : 1f; }
                var l = go.GetComponentInChildren<Light>();
                if (l != null)
                {
                    if (coals) { l.color = new Color(1f, 0.38f, 0.12f); l.intensity *= 0.6f; } else l.color = new Color(1f, 0.6f, 0.25f);
                    if (d2 < nd) { nd = d2; nearest = l; }
                }
                if (coals) CoalBeds++;
                // a log shifting: a crack and a puff of sparks
                if (Time.time > bits.popAt && d2 < 40f * 40f)
                {
                    bits.popAt = Time.time + Random.Range(6f, 20f);
                    var em = go.transform.Find("Embers"); if (em != null) em.GetComponent<ParticleSystem>().Emit(coals ? 8 : 18);
                    AudioManager.Instance?.PlaySynthAt(SfxSynth.Pop(Random.Range(0, 3)), go.transform.position + Vector3.up * 0.2f, 0.45f, Random.Range(0.85f, 1.2f), 25f);
                }
                fireBits[f.id] = bits;
                // the smoke: rising and drifting, or spreading low and slow on a damp morning
                var sm = go.transform.Find("Smoke")?.GetComponent<ParticleSystem>();
                if (sm != null)
                {
                    var vel = sm.velocityOverLifetime; var main = sm.main;
                    if (damp)
                    {
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f); main.startLifetime = 14f; main.gravityModifier = 0.004f;
                        vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.02f);
                        var sz = sm.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.8f, 1, 5f));
                        LowSmoke++;
                    }
                    else
                    {
                        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f); main.startLifetime = 6f; main.gravityModifier = 0f;
                        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                        var sz = sm.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.5f));
                    }
                }
            }
            // firelight on the cave walls: the nearest fire at night casts soft shadows of the people round it
            bool night = h > 19f || h < 6f;
            if (shadowFire != null && shadowFire != nearest) shadowFire.shadows = LightShadows.None;
            shadowFire = night && shadowsOn ? nearest : null;
            if (shadowFire != null) { shadowFire.shadows = LightShadows.Soft; shadowFire.shadowStrength = 0.8f; shadowFire.shadowBias = 0.03f; }
        }
    }
}
