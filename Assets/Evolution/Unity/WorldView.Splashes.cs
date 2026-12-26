using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Rain hitting the ground round the watcher: small bursts of spray on the earth, stone and roofs nearby,
    /// thicker in a downpour. (Rain on water has its own rings.)</summary>
    public partial class WorldView
    {
        ParticleSystem splashes; float splashAcc;
        public static int Splashes; public static bool TestSplash;

        void UpdateSplashes()
        {
            var cam = Camera.main;
            bool rain = TestSplash || (world.raining && world.TemperatureAt(world.caveEntrance) > 1.5f);
            if (cam == null || !rain || SpaceView.Active) return;
            var cp = cam.transform.position;
            float h0 = world.HeightAt(new Vec2(cp.x, cp.z));
            if (cp.y - h0 > 40f) return;      // too high to see drops land
            if (splashes == null) splashes = MakeSplashPs();
            float rate = (world.storm ? 260f : 120f) * Mathf.Max(0.3f, world.wet);
            splashAcc += rate * Mathf.Min(Time.deltaTime, 0.1f);
            var fwd = cam.transform.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            while (splashAcc >= 1f)
            {
                splashAcc -= 1f;
                // mostly in front of the camera, where it can be seen
                var off = fwd * Random.Range(1.5f, 22f) + Vector3.Cross(Vector3.up, fwd) * Random.Range(-12f, 12f);
                var q = new Vec2(cp.x + off.x, cp.z + off.z);
                if (world.IsWaterAt(q)) continue;
                var at = new Vector3(q.x, world.HeightAt(q) + 0.03f, q.y);
                var ep = new ParticleSystem.EmitParams { position = at, velocity = Vector3.up * Random.Range(0.6f, 1.2f), startSize = Random.Range(0.05f, 0.11f), startLifetime = 0.25f, startColor = new Color(0.85f, 0.9f, 0.95f, 0.5f) };
                splashes.Emit(ep, 1);
                Splashes++;
            }
        }

        ParticleSystem MakeSplashPs()
        {
            var go = new GameObject("Rain splashes"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 800; m.playOnAwake = false; m.startSpeed = 0f; m.gravityModifier = 0.6f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.4f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = SmokeParticleMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }
}
