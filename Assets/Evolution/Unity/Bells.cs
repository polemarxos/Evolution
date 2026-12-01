using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The temple bell: rung before the service on the day of rest (a peal of strokes at 8:45), and once
    /// for each hour from 7 in the morning to 9 at night, heard across the town.</summary>
    public class Bells : MonoBehaviour
    {
        AudioSource src;
        int lastHour = -1, strokesLeft; float nextStroke;

        void Start()
        {
            src = AudioManager.Spatial(gameObject, SfxSynth.Bell(), 30f, 1400f);
            if (src != null) { src.loop = false; src.Stop(); }
        }

        void Update()
        {
            var sim = EvolutionGame.Instance != null ? EvolutionGame.Instance.Sim : null;
            if (sim == null || src == null) return;
            var w = sim.world; float h = w.HourOfDay; int hour = (int)h;
            if (hour != lastHour)
            {
                lastHour = hour;
                if (hour >= 7 && hour <= 21 && EvolutionGame.Instance.CurrentSpeed() <= 60f) { strokesLeft = hour > 12 ? hour - 12 : hour; nextStroke = Time.unscaledTime; }
            }
            if (w.Day % 7 == 6 && h > 8.7f && h < 9f && strokesLeft == 0 && EvolutionGame.Instance.CurrentSpeed() <= 60f) { strokesLeft = 12; nextStroke = Time.unscaledTime; }
            if (strokesLeft > 0 && Time.unscaledTime >= nextStroke)
            {
                src.volume = AudioManager.Level * 0.9f;
                src.PlayOneShot(src.clip);
                strokesLeft--;
                nextStroke = Time.unscaledTime + 2.2f;
            }
        }
    }
}
