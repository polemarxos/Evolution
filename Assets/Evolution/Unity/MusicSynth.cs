using System;
using System.Collections.Generic;

namespace Evolution.Game
{
    /// <summary>
    /// Background music made for the age being watched, a new piece each time: a bone flute over a frame drum and a hummed
    /// drone in the stone ages, a lyre over a drone in bronze and iron, lute and recorder dances in the age of mills, a
    /// piano waltz with strings in the steam towns, electric piano with a soft beat in the modern world, and slow synth
    /// pads with a glassy arpeggio in the future. A tense mood (war, disaster) turns it minor and darker; night and loss
    /// make it slow and quiet. Pure code, built on a worker thread (no Unity calls in here).
    /// </summary>
    public static class MusicSynth
    {
        public const int Rate = 22050;
        public enum Mood { Calm, Tense, Sad }

        public static float[] Make(int era, Mood mood, int seed, out string name)
        {
            var rnd = new Random(seed);
            bool minor = mood != Mood.Calm || rnd.NextDouble() < 0.25;
            float tempo = era <= 1 ? 76 : era <= 3 ? 84 : era == 4 ? 112 : era <= 6 ? 150 : era <= 8 ? 82 : 70;
            if (mood == Mood.Sad) tempo *= 0.78f; else if (mood == Mood.Tense) tempo *= 1.08f;
            float seconds = 64f + (float)rnd.NextDouble() * 24f;
            int n = (int)(seconds * Rate);
            var buf = new float[n];
            float root = 146.8f * (float)Math.Pow(2, rnd.Next(0, 7) / 12.0);      // somewhere between D3 and A3
            int[] scale = era <= 1 ? (minor ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 })
                        : era <= 3 ? (minor ? new[] { 0, 1, 3, 5, 7, 8, 10 } : new[] { 0, 2, 3, 5, 7, 9, 10 })
                        : minor ? new[] { 0, 2, 3, 5, 7, 8, 10 } : new[] { 0, 2, 4, 5, 7, 9, 11 };
            float beat = 60f / tempo;
            float F(int degree, int octave = 0)
            {
                int len = scale.Length; int o = (int)Math.Floor(degree / (double)len); int d = degree - o * len;
                return root * (float)Math.Pow(2, (scale[d] + 12 * (o + octave)) / 12.0);
            }
            // the melody: four-bar phrases that come back with small changes
            var phrase = new List<(float t, int deg, float len)>();
            {
                int deg = 0; float t = 0f; float bar = era == 5 || era == 6 ? 3 : 4;
                float[] lens = era <= 1 ? new[] { 1f, 2f, 1.5f, 0.5f } : era == 4 ? new[] { 0.5f, 0.5f, 1f, 1.5f } : era <= 6 ? new[] { 1f, 1f, 1f, 2f } : new[] { 0.5f, 1f, 1.5f, 2f };
                while (t < bar * 4)
                {
                    float l = lens[rnd.Next(lens.Length)];
                    deg += rnd.Next(-2, 3); deg = Math.Max(-3, Math.Min(9, deg));
                    if (rnd.NextDouble() < 0.18) { t += l; continue; }      // a breath
                    phrase.Add((t, deg, l)); t += l;
                }
            }
            float phraseLen = (era == 5 || era == 6 ? 3 : 4) * 4 * beat;
            // chords under it: I, IV, V and vi (or i, iv, v, VI)
            int[][] prog = { new[] { 0, 3, 4, 0 }, new[] { 0, 5, 3, 4 }, new[] { 0, 4, 5, 3 }, new[] { 5, 3, 0, 4 } };
            var chords = prog[rnd.Next(prog.Length)];
            float barLen = (era == 5 || era == 6 ? 3 : 4) * beat;
            float sparse = mood == Mood.Sad ? 0.55f : 1f;

            int bars = (int)(seconds / barLen);
            for (int b = 0; b < bars; b++)
            {
                float t0 = b * barLen; int ch = chords[b % 4];
                bool intro = b < 2, outro = b >= bars - 2;
                if (era <= 1)
                {
                    Drone(buf, t0, barLen, F(0, -1), 0.05f);
                    if (!intro && mood != Mood.Sad) for (int k = 0; k < 4; k++) if (k != 1 || rnd.NextDouble() < 0.4) Drum(buf, t0 + k * beat, k == 0 ? 0.32f : 0.18f, rnd);
                }
                else if (era <= 3)
                {
                    Drone(buf, t0, barLen, F(0, -1), 0.04f); Drone(buf, t0, barLen, F(4, -1), 0.025f);
                    for (int k = 0; k < 8; k++) if (rnd.NextDouble() < 0.75 * sparse) Pluck(buf, t0 + k * beat * 0.5f, F(ch + new[] { 0, 2, 4, 7 }[k % 4]), 1.6f, 0.16f, rnd, 0.996f);
                    if (!intro && mood == Mood.Tense) for (int k = 0; k < 4; k++) Drum(buf, t0 + k * beat, k % 2 == 0 ? 0.28f : 0.14f, rnd);
                }
                else if (era == 4)
                {
                    for (int k = 0; k < 4; k++) { Pluck(buf, t0 + k * beat, F(ch, -1), 1.2f, 0.18f, rnd, 0.994f); Pluck(buf, t0 + k * beat + beat * 0.5f, F(ch + 2), 0.8f, 0.1f, rnd, 0.993f); Pluck(buf, t0 + k * beat + beat * 0.5f, F(ch + 4), 0.8f, 0.09f, rnd, 0.993f); }
                    if (!intro && mood != Mood.Sad) for (int k = 0; k < 8; k++) Hat(buf, t0 + k * beat * 0.5f, k % 2 == 0 ? 0.05f : 0.03f, rnd);
                }
                else if (era <= 6)
                {
                    // a waltz: the bass on one, the chord on two and three, strings holding underneath
                    Piano(buf, t0, F(ch, -2), 1.4f, 0.22f);
                    for (int k = 1; k < 3; k++) foreach (int d in new[] { 0, 2, 4 }) Piano(buf, t0 + k * beat, F(ch + d, -1), 0.6f, 0.08f);
                    Strings(buf, t0, barLen, F(ch, 0), F(ch + 2, 0), 0.05f * sparse);
                }
                else if (era <= 8)
                {
                    foreach (int d in new[] { 0, 2, 4, 6 }) EPiano(buf, t0, F(ch + d, -1), barLen * 0.9f, 0.07f);
                    Bass(buf, t0, F(ch, -2), beat * 1.5f, 0.2f); Bass(buf, t0 + beat * 2.5f, F(ch, -2), beat, 0.15f);
                    if (!intro && !outro && mood != Mood.Sad)
                        for (int k = 0; k < 8; k++) { if (k % 4 == 0) Kick(buf, t0 + k * beat * 0.5f, 0.35f); if (k % 4 == 2) Snare(buf, t0 + k * beat * 0.5f, 0.12f, rnd); Hat(buf, t0 + k * beat * 0.5f, 0.025f, rnd); }
                }
                else
                {
                    foreach (int d in new[] { 0, 2, 4 }) Pad(buf, t0, barLen * 1.1f, F(ch + d, -1), 0.05f);
                    if (!intro) for (int k = 0; k < 16; k++) if (rnd.NextDouble() < 0.85 * sparse) Glass(buf, t0 + k * beat * 0.25f, F(ch + new[] { 0, 2, 4, 7, 9, 7, 4, 2 }[k % 8], 1), 0.6f, 0.05f);
                }
            }
            // the tune, coming in after the intro and every other time round
            float start = 2 * barLen;
            for (float pt = start; pt + phraseLen < seconds - barLen; pt += phraseLen)
            {
                if (rnd.NextDouble() < 0.3 && pt > start) continue;
                foreach (var (t, deg, len) in phrase)
                {
                    int d2 = deg + (rnd.NextDouble() < 0.15 ? rnd.Next(-1, 2) : 0);
                    float at = pt + t * beat, dur = len * beat;
                    if (era <= 1) Flute(buf, at, F(d2, 1), dur, 0.16f * sparse, rnd);
                    else if (era <= 3) { if (rnd.NextDouble() < 0.5) Flute(buf, at, F(d2, 1), dur, 0.12f, rnd); else Pluck(buf, at, F(d2, 1), dur + 0.6f, 0.2f, rnd, 0.997f); }
                    else if (era == 4) Flute(buf, at, F(d2, 1), dur, 0.11f, rnd);
                    else if (era <= 6) Piano(buf, at, F(d2, 1), dur + 0.4f, 0.16f);
                    else if (era <= 8) EPiano(buf, at, F(d2, 1), dur, 0.12f);
                    else Glass(buf, at, F(d2, 1), dur + 1f, 0.1f);
                }
            }
            Reverb(buf, era >= 9 ? 0.45f : era <= 3 ? 0.35f : 0.22f);
            // fade in and out, and keep it under the sounds of the world
            float peak = 0.001f; for (int i = 0; i < n; i++) peak = Math.Max(peak, Math.Abs(buf[i]));
            float g = 0.7f / peak; int fade = Rate * 3;
            for (int i = 0; i < n; i++) { float e = Math.Min(1f, Math.Min(i / (float)fade, (n - i) / (float)fade)); buf[i] *= g * e; }
            name = $"synth_{era}_{mood}_{seed}";
            return buf;
        }

        // ------------------------------------------------------------ instruments

        static int S(float t) => (int)(t * Rate);

        static void Drone(float[] b, float t0, float dur, float f, float a)
        {
            int s0 = S(t0), n = S(dur);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = (s0 + i) / (float)Rate;
                b[s0 + i] += a * (float)(Math.Sin(6.2832 * f * t) * 0.7 + Math.Sin(6.2832 * f * 2.003 * t) * 0.25 + Math.Sin(6.2832 * f * 3.01 * t) * 0.1);
            }
        }

        static void Flute(float[] b, float t0, float f, float dur, float a, Random rnd)
        {
            int s0 = S(t0), n = S(dur + 0.15f); float ph = 0f, br = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Math.Min(1f, t / 0.07f) * Math.Min(1f, (n - i) / (Rate * 0.12f));
                float vib = 1f + 0.006f * (float)Math.Sin(6.2832 * 5.2 * t) * Math.Min(1f, t / 0.4f);
                ph += 6.2832f * f * vib / Rate;
                br += (((float)rnd.NextDouble() - 0.5f) - br) * 0.15f; float breath = br * 0.06f * (0.4f + Math.Max(0f, 1f - t * 3f));
                b[s0 + i] += a * env * ((float)Math.Sin(ph) + 0.18f * (float)Math.Sin(2 * ph) + breath);
            }
        }

        /// <summary>A plucked string (Karplus-Strong): a lyre, a lute, a harp.</summary>
        static void Pluck(float[] b, float t0, float f, float dur, float a, Random rnd, float decay)
        {
            int p = Math.Max(2, (int)(Rate / f)); var ring = new float[p];
            for (int i = 0; i < p; i++) ring[i] = (float)rnd.NextDouble() * 2f - 1f;
            int s0 = S(t0), n = S(dur); int k = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                int k2 = (k + 1) % p;
                float v = ring[k]; ring[k] = (ring[k] + ring[k2]) * 0.5f * decay; k = k2;
                float env = Math.Min(1f, (n - i) / (Rate * 0.05f));
                b[s0 + i] += a * v * env;
            }
        }

        static void Piano(float[] b, float t0, float f, float dur, float a)
        {
            int s0 = S(t0), n = S(dur + 0.6f);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = (float)Math.Exp(-t * 2.2) * Math.Min(1f, t / 0.004f) * Math.Min(1f, (n - i) / (Rate * 0.1f));
                double v = 0; for (int h = 1; h <= 6; h++) v += Math.Sin(6.2832 * f * h * (1 + 0.0004 * h * h) * t) * Math.Exp(-t * h * 0.9) / h;
                b[s0 + i] += a * env * (float)v;
            }
        }

        static void Strings(float[] b, float t0, float dur, float f1, float f2, float a)
        {
            int s0 = S(t0), n = S(dur); float lp = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = (s0 + i) / (float)Rate, tt = i / (float)Rate;
                float env = Math.Min(1f, tt / 0.5f) * Math.Min(1f, (n - i) / (Rate * 0.4f));
                float saw = Saw(f1 * 0.998f, t) + Saw(f1 * 1.003f, t) + Saw(f2, t) * 0.8f;
                lp += (saw - lp) * 0.08f;
                b[s0 + i] += a * env * lp;
            }
        }

        static float Saw(float f, float t) { double x = f * t; return (float)(2 * (x - Math.Floor(x + 0.5))); }

        static void EPiano(float[] b, float t0, float f, float dur, float a)
        {
            int s0 = S(t0), n = S(dur + 0.4f);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = (float)Math.Exp(-t * 1.4) * Math.Min(1f, t / 0.005f) * Math.Min(1f, (n - i) / (Rate * 0.15f));
                float idx = 1.6f * (float)Math.Exp(-t * 6);
                b[s0 + i] += a * env * (float)Math.Sin(6.2832 * f * t + idx * Math.Sin(6.2832 * f * t));
            }
        }

        static void Bass(float[] b, float t0, float f, float dur, float a)
        {
            int s0 = S(t0), n = S(dur);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Math.Min(1f, t / 0.01f) * (float)Math.Exp(-t * 1.5) * Math.Min(1f, (n - i) / (Rate * 0.05f));
                b[s0 + i] += a * env * (float)(Math.Sin(6.2832 * f * t) + 0.3 * Math.Sin(6.2832 * f * 2 * t));
            }
        }

        static void Pad(float[] b, float t0, float dur, float f, float a)
        {
            int s0 = S(t0), n = S(dur); float lp = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = (s0 + i) / (float)Rate, tt = i / (float)Rate;
                float env = Math.Min(1f, tt / 1.2f) * Math.Min(1f, (n - i) / (Rate * 1.0f));
                float v = Saw(f * 0.995f, t) + Saw(f * 1.005f, t) + (float)Math.Sin(6.2832 * f * 0.5 * t);
                lp += (v - lp) * (0.03f + 0.02f * (float)Math.Sin(tt * 0.7));
                b[s0 + i] += a * env * lp;
            }
        }

        static void Glass(float[] b, float t0, float f, float dur, float a)
        {
            int s0 = S(t0), n = S(dur);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = (float)Math.Exp(-t * 3) * Math.Min(1f, t / 0.003f);
                b[s0 + i] += a * env * (float)(Math.Sin(6.2832 * f * t) + 0.4 * Math.Sin(6.2832 * f * 2.76 * t) * Math.Exp(-t * 5));
            }
        }

        static void Drum(float[] b, float t0, float a, Random rnd)
        {
            int s0 = S(t0), n = S(0.35f); float ph = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate; float f = 55f + 60f * (float)Math.Exp(-t * 30);
                ph += 6.2832f * f / Rate;
                b[s0 + i] += a * (float)Math.Exp(-t * 9) * ((float)Math.Sin(ph) + ((float)rnd.NextDouble() - 0.5f) * 0.3f * (float)Math.Exp(-t * 40));
            }
        }

        static void Kick(float[] b, float t0, float a)
        {
            int s0 = S(t0), n = S(0.3f); float ph = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate; float f = 48f + 110f * (float)Math.Exp(-t * 40);
                ph += 6.2832f * f / Rate;
                b[s0 + i] += a * (float)Math.Exp(-t * 12) * (float)Math.Sin(ph);
            }
        }

        static void Snare(float[] b, float t0, float a, Random rnd)
        {
            int s0 = S(t0), n = S(0.2f); float lp = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate; float w = (float)rnd.NextDouble() * 2f - 1f; lp += (w - lp) * 0.4f;
                b[s0 + i] += a * (float)Math.Exp(-t * 18) * (lp + 0.4f * (float)Math.Sin(6.2832 * 190 * t));
            }
        }

        static void Hat(float[] b, float t0, float a, Random rnd)
        {
            int s0 = S(t0), n = S(0.06f); float prev = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate; float w = (float)rnd.NextDouble() * 2f - 1f;
                b[s0 + i] += a * (float)Math.Exp(-t * 60) * (w - prev); prev = w;
            }
        }

        /// <summary>A small room: four combs and two all-passes (Schroeder).</summary>
        static void Reverb(float[] b, float mix)
        {
            int n = b.Length; var wet = new float[n];
            int[] combs = { 1116, 1188, 1277, 1356 }; float fb = 0.8f;
            foreach (int d0 in combs)
            {
                int d = d0 * Rate / 44100; var line = new float[d]; int k = 0; float lp = 0f;
                for (int i = 0; i < n; i++) { float o = line[k]; lp = o * 0.7f + lp * 0.3f; line[k] = b[i] + lp * fb; k = (k + 1) % d; wet[i] += o * 0.25f; }
            }
            foreach (int d0 in new[] { 556, 441 })
            {
                int d = d0 * Rate / 44100; var line = new float[d]; int k = 0;
                for (int i = 0; i < n; i++) { float bo = line[k]; float x = wet[i]; float y = -x + bo; line[k] = x + bo * 0.5f; k = (k + 1) % d; wet[i] = y; }
            }
            for (int i = 0; i < n; i++) b[i] = b[i] * (1f - mix * 0.5f) + wet[i] * mix;
        }
    }
}
