using System;
using System.Collections.Generic;

namespace Evolution.Game
{
    /// <summary>
    /// Round twenty-five: a small formant speech synthesizer for the townsfolk's Greek lines (no recordings: everything is
    /// made here). A whole line is spoken as one breath: the words run into each other, the formants glide from sound to
    /// sound instead of jumping, the stressed syllable of each word (the last but one, as Greek mostly is) is higher, longer
    /// and louder, the voice falls over the line and rises at a question. The source is a glottal pulse with a little
    /// jitter, shimmer and breath; four cascaded formants shape it; hissing and rushing sounds are filtered noise; stops
    /// close, burst and breathe out. A touch of room echo takes the edge off. Plain C# (no Unity), so it can be rendered
    /// and listened to outside the game.
    /// </summary>
    public static class VoiceEngine
    {
        public const int Rate = 32000;

        struct Ph
        {
            public float f1, f2, f3, f4;        // formant targets (Hz, for a man)
            public float dur;                   // seconds
            public float voice;                 // 0-1 how much of the glottal source
            public float noise, noiseF, noiseBw; // hiss: gain, centre, width
            public int stop;                    // 0 none, 1 unvoiced stop (p t k), 2 voiced stop (b d g)
            public bool vowel, nasal;
        }

        static Ph V(float f1, float f2, float f3, float dur = 0.11f) => new Ph { f1 = f1, f2 = f2, f3 = f3, f4 = 3500, dur = dur, voice = 1f, vowel = true };
        static Ph Fr(float f, float bw, float gain, float voice, float dur = 0.085f, float f2 = 1500f) => new Ph { f1 = 400, f2 = f2, f3 = 2500, f4 = 3500, dur = dur, voice = voice, noise = gain, noiseF = f, noiseBw = bw };
        static Ph St(int kind, float burstF, float f2) => new Ph { f1 = 300, f2 = f2, f3 = 2500, f4 = 3500, dur = kind == 1 ? 0.075f : 0.06f, voice = kind == 2 ? 0.25f : 0f, noise = 1f, noiseF = burstF, noiseBw = 1800, stop = kind };
        static Ph So(float f1, float f2, float f3, bool nasal, float dur = 0.065f) => new Ph { f1 = f1, f2 = f2, f3 = f3, f4 = 3500, dur = dur, voice = 0.85f, nasal = nasal };

        /// <summary>Greek as written in Latin letters (the way it sounds: "xristos anesti", "kalimera") into sounds.</summary>
        static List<(Ph ph, bool wordEnd)> Parse(string text)
        {
            var list = new List<(Ph, bool)>();
            string s = text.ToLowerInvariant();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; char n = i + 1 < s.Length ? s[i + 1] : ' ';
                Ph p; bool ok = true;
                switch (c)
                {
                    case 'a': p = V(760, 1300, 2500); break;
                    case 'e': p = V(480, 1800, 2500); break;
                    case 'i': case 'y': p = V(300, 2250, 2950); break;
                    case 'o': p = V(500, 880, 2450); break;
                    case 'u': p = V(330, 780, 2300); break;
                    case 'm': p = So(260, 1100, 2300, true); break;
                    case 'n': p = So(260, 1550, 2500, true); break;
                    case 'l': p = So(360, 1200, 2500, false); break;
                    case 'r': p = So(420, 1300, 1900, false, 0.045f); break;      // the Greek tapped r
                    case 'p': p = St(1, 1000, 900); break;
                    case 't':
                        if (n == 'h') { p = Fr(4200, 3000, 0.35f, 0f, 0.09f, 1700); i++; }      // θ
                        else if (n == 's' || n == 'z') { p = Fr(6000, 2800, 0.9f, n == 'z' ? 0.5f : 0f, 0.11f, 1800); i++; }      // τσ, τζ
                        else p = St(1, 3800, 1700);
                        break;
                    case 'k': p = St(1, 2300, 1600); break;
                    case 'b': p = St(2, 1000, 900); break;
                    case 'd': p = n == 'h' ? Fr(4000, 3000, 0.25f, 0.6f, 0.08f, 1600) : St(2, 3500, 1700); if (n == 'h') i++; break;      // δ written "dh"
                    case 'g': p = n == 'i' || n == 'e' || n == 'y' ? Fr(2800, 1500, 0.2f, 0.7f, 0.07f, 2000) : Fr(1600, 1200, 0.2f, 0.7f, 0.07f, 1300); break;      // γ
                    case 's': p = Fr(6200, 2600, 1.0f, 0f, 0.1f, 1800); break;
                    case 'z': p = Fr(6000, 2600, 0.6f, 0.6f, 0.09f, 1800); break;
                    case 'f': p = Fr(4500, 4000, 0.3f, 0f, 0.09f, 1300); break;
                    case 'v': p = Fr(4000, 4000, 0.15f, 0.7f, 0.07f, 1300); break;
                    case 'x': case 'h': p = n == 'i' || n == 'e' ? Fr(3200, 1400, 0.45f, 0f, 0.09f, 2100) : Fr(1700, 1100, 0.5f, 0f, 0.09f, 1200); break;      // χ
                    case 'c': p = St(1, 2500, 1700); break;
                    case 'j': p = So(300, 2200, 2900, false, 0.05f); break;
                    case 'w': p = So(320, 700, 2300, false, 0.05f); break;
                    case '\'': ok = false; p = default; break;
                    case ' ': case ',': case '!': case '?': case ';': case '.':
                        ok = false; p = default;
                        if (list.Count > 0) { var last = list[list.Count - 1]; list[list.Count - 1] = (last.Item1, true); }
                        if (c == ',') list.Add((new Ph { dur = 0.12f }, true));      // a short pause
                        break;
                    default: ok = false; p = default; break;
                }
                if (ok) list.Add((p, false));
            }
            if (list.Count > 0) { var last = list[list.Count - 1]; list[list.Count - 1] = (last.Item1, true); }
            return list;
        }

        struct Res
        {
            double a, b, c, y1, y2;
            public void Set(double f, double bw)
            {
                double r = Math.Exp(-Math.PI * bw / Rate), th = 2 * Math.PI * f / Rate;
                b = 2 * r * Math.Cos(th); c = -r * r; a = 1 - b - c;      // unit gain at DC: a cascade of these keeps its level
            }
            public double Run(double x) { double y = a * x + b * y1 + c * y2; y2 = y1; y1 = y; return y; }
        }

        /// <summary>Speaks a line. voice: 0 man, 1 woman, 2 child. variant 0-4 nudges pitch and timbre so people differ.
        /// question: the pitch rises at the end.</summary>
        public static float[] Speak(string text, int voice, int variant, bool question = false, bool exclaim = false)
        {
            var seq = Parse(text);
            var rnd = new Random((text.GetHashCode() * 31) ^ (voice * 7 + variant));
            double f0Base = (voice == 0 ? 112 : voice == 1 ? 208 : 285) * (0.93 + variant * 0.035);
            double fs = voice == 0 ? 1.0 : voice == 1 ? 1.16 : 1.3;      // formants scale with a smaller throat
            fs *= 0.98 + variant * 0.012;
            double breath = voice == 0 ? 0.035 : voice == 1 ? 0.08 : 0.06;
            double range = exclaim ? 1.35 : 1.0;

            // stress: in each word the vowel before the last (the last if there is one vowel) is stressed
            int count = seq.Count; var stressed = new bool[count];
            for (int i = 0, w0 = 0; i < count; i++)
                if (seq[i].wordEnd)
                {
                    var vowels = new List<int>(); for (int k = w0; k <= i; k++) if (seq[k].ph.vowel) vowels.Add(k);
                    if (vowels.Count >= 2) stressed[vowels[vowels.Count - 2]] = true; else if (vowels.Count == 1) stressed[vowels[0]] = true;
                    w0 = i + 1;
                }
            // lay out each sound's start and length
            var starts = new double[count + 1]; double tt = 0.04;
            for (int i = 0; i < count; i++)
            {
                var p = seq[i].ph; double d = p.dur * (stressed[i] ? 1.45 : 1.0) * (0.94 + rnd.NextDouble() * 0.12);
                if (p.vowel && i == count - 1) d *= 1.6;      // the last vowel is drawn out
                if (voice == 2) d *= 1.08;
                starts[i] = tt; tt += d;
            }
            starts[count] = tt;
            double total = tt + 0.25;
            int N = (int)(total * Rate);
            var outp = new float[N];
            Res r1 = default, r2 = default, r3 = default, r4 = default, rn = default, nas = default;
            double phase = 0, period = 1.0 / f0Base, shim = 1, jitter = 0, hpPrev = 0;
            int idx = 0;
            for (int s = 0; s < N; s++)
            {
                double t = s / (double)Rate;
                while (idx < count - 1 && t >= starts[idx + 1]) idx++;
                if (count == 0) break;
                var p = seq[idx].ph; double segT = (t - starts[idx]) / Math.Max(1e-4, starts[idx + 1] - starts[idx]);
                bool after = t >= starts[count];
                // formant targets glide from this sound to the next over the last 35 % of it (coarticulation)
                var nx = idx + 1 < count ? seq[idx + 1].ph : p;
                if (nx.dur == 0f && nx.f1 == 0f) nx = p;
                double g = segT < 0.65 ? 0 : (segT - 0.65) / 0.35; g = g * g * (3 - 2 * g);
                double F1 = Lerp(p.f1 == 0 ? 500 : p.f1, nx.f1 == 0 ? 500 : nx.f1, g) * fs, F2 = Lerp(p.f2 == 0 ? 1500 : p.f2, nx.f2 == 0 ? 1500 : nx.f2, g) * fs;
                double F3 = Lerp(p.f3 == 0 ? 2500 : p.f3, nx.f3 == 0 ? 2500 : nx.f3, g) * fs, F4 = 3500 * fs;
                if ((s & 15) == 0) { r1.Set(F1, 70 + F1 * 0.06); r2.Set(F2, 90 + F2 * 0.04); r3.Set(F3, 140); r4.Set(F4, 220); }      // the filters follow the glide every 0.5 ms (every sample was needlessly slow)

                // pitch: falling over the line (declination), a bump on the stressed vowels, a rise at a question
                double prog = t / Math.Max(0.1, starts[count]);
                double f0 = f0Base * (1.12 - 0.25 * prog) * range;
                if (stressed[idx] && p.vowel) f0 *= 1.0 + 0.16 * Math.Sin(Math.PI * segT) * range;
                if (question && prog > 0.78) f0 *= 1.0 + (prog - 0.78) * 1.6;
                else if (prog > 0.85) f0 *= 1.0 - (prog - 0.85) * 0.6;
                f0 *= 1 + 0.006 * Math.Sin(2 * Math.PI * 4.8 * t);      // a faint natural wobble

                // the glottal source: a pulse each period (opening slowly, closing sharply), with jitter and shimmer
                phase += 1.0 / Rate;
                if (phase >= period * (1 + jitter)) { phase -= period * (1 + jitter); period = 1.0 / f0; jitter = (rnd.NextDouble() - 0.5) * 0.02; shim = 1 + (rnd.NextDouble() - 0.5) * 0.1; }
                double q = phase / period, glot;
                if (q < 0.55) glot = 0.5 - 0.5 * Math.Cos(Math.PI * q / 0.55);
                else if (q < 0.7) glot = Math.Cos(0.5 * Math.PI * (q - 0.55) / 0.15);
                else glot = 0;
                // differentiate (the lips radiate the flow's change) for a brighter, speech-like source
                double src = (glot - hpPrev) * 18.0 * shim; hpPrev = glot;
                double noise = rnd.NextDouble() * 2 - 1;
                double env = 1;
                double voiceAmt = p.voice, hiss = p.noise;
                if (p.stop > 0)
                {
                    // closure (silence, or a voiced murmur), then the burst, then breath for p t k
                    if (segT < 0.55) { hiss = 0; voiceAmt = p.stop == 2 ? 0.2 : 0; }
                    else if (segT < 0.68) { hiss = 1.4; voiceAmt = p.stop == 2 ? 0.4 : 0; }
                    else { hiss = p.stop == 1 ? 0.35 * (1 - segT) : 0.1; voiceAmt = p.stop == 2 ? 0.8 : 0.1; }
                }
                if (p.dur > 0 && p.f1 == 0 && p.noise == 0 && !p.vowel) { voiceAmt = 0; hiss = 0; }      // a pause
                double voiced = src * voiceAmt + noise * breath * voiceAmt * 2.5;
                double y = r4.Run(r3.Run(r2.Run(r1.Run(voiced))));
                if ((s & 15) == 0) { nas.Set(270 * fs, 100); rn.Set((p.noiseF > 0 ? p.noiseF : 2000) * Math.Min(fs, 1.15), p.noiseBw > 0 ? p.noiseBw : 1500); }
                if (p.nasal) y = y * 0.35 + nas.Run(voiced) * 0.5;
                if (hiss > 0) y += rn.Run(noise) * hiss * 0.9;
                // loudness: stressed vowels louder, onsets and ends soft
                env = (p.vowel ? (stressed[idx] ? 1.15 : 0.85) : p.nasal ? 0.6 : 0.75);
                double edge = Math.Min(1, Math.Min(t / 0.03, (starts[count] - t) / 0.06 + 0.15));
                if (after) edge = Math.Max(0, 1 - (t - starts[count]) / 0.05);
                outp[s] = (float)(y * env * Math.Max(0, edge));
            }
            // clean up: remove the low rumble, add a little room, level it
            double lp = 0; for (int s = 0; s < N; s++) { lp += (outp[s] - lp) * 0.012; outp[s] -= (float)lp; }
            Room(outp);
            float peak = 1e-5f; foreach (var x in outp) peak = Math.Max(peak, Math.Abs(x));
            for (int s = 0; s < N; s++) { float x = outp[s] / peak; outp[s] = (float)(Math.Tanh(x * 1.6) / Math.Tanh(1.6) * 0.75); }
            return outp;
        }

        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>A very small room: three short echoes blended in quietly.</summary>
        static void Room(float[] x)
        {
            int[] d = { (int)(0.019 * Rate), (int)(0.027 * Rate), (int)(0.041 * Rate) }; float[] gns = { 0.18f, 0.12f, 0.08f };
            var y = (float[])x.Clone();
            for (int k = 0; k < d.Length; k++) for (int i = d[k]; i < x.Length; i++) y[i] += x[i - d[k]] * gns[k];
            Array.Copy(y, x, x.Length);
        }
    }
}
