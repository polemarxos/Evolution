using UnityEngine;

namespace Evolution.Game
{
    /// <summary>An earthquake felt through the camera: a deep rumble and the view shaking hard, then less and less, for
    /// a few seconds when one strikes. The offset is taken back off before the camera moves again, so it never drifts.</summary>
    [DefaultExecutionOrder(1000)]
    public class QuakeShake : MonoBehaviour
    {
        Vector3 applied; long seen = -1; float t = -1f, strength;
        public static float TestShake = -1f;

        void Update()
        {
            transform.position -= applied; applied = Vector3.zero;
        }

        void LateUpdate()
        {
            var g = EvolutionGame.Instance; if (g == null || g.Sim == null || SpaceView.Active) return;
            var w = g.Sim.world;
            if (w.quakeStruck >= 0 && w.quakeStruck != seen)
            {
                seen = w.quakeStruck;
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(w.quakeCentre.x, w.quakeCentre.y));
                strength = w.quakeMag * Mathf.Clamp01(1.3f - d / 2500f);
                if (strength > 0.05f)
                {
                    t = 0f;
                    var am = AudioManager.Instance;
                    if (am != null) am.PlaySynthAt(SfxSynth.Rumble(), transform.position + Vector3.down * 3f, Mathf.Clamp01(0.4f + strength), 1f, 500f);
                }
            }
            if (TestShake >= 0f) { t = TestShake; strength = 1f; }
            if (t < 0f) return;
            t += Time.unscaledDeltaTime;
            const float len = 7f;
            if (t > len) { t = -1f; return; }
            float env = Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI * 0.5f) * (1f - t / len) * (1f - t / len);
            float a = 0.35f * strength * env, tt = Time.unscaledTime;
            applied = new Vector3((Mathf.PerlinNoise(tt * 13f, 1.3f) - 0.5f) * 2f * a, (Mathf.PerlinNoise(tt * 17f, 7.1f) - 0.5f) * 1.2f * a, (Mathf.PerlinNoise(tt * 11f, 3.7f) - 0.5f) * 2f * a);
            transform.position += applied;
        }
    }
}
