using System.Collections.Generic;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Small sounds made from filtered noise, so the world has them without recordings: footfalls on grass, earth,
    /// sand, snow, stone and in shallow water; stone knapping and wood chopping; thunder; rumbling rocks; a summer drone of
    /// insects; gulls crying. Each kind has a few variants so repeats don't sound mechanical.
    /// </summary>
    public static class SfxSynth
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public enum Surface { Grass, Earth, Sand, Snow, Stone, Water }

        class Filter    // two-pole band-pass
        {
            float b1, b2, a0, y1, y2;
            public Filter(float f, float bw) { Set(f, bw); }
            public void Set(float f, float bw) { float r = Mathf.Exp(-Mathf.PI * bw / Rate); b1 = 2 * r * Mathf.Cos(2 * Mathf.PI * f / Rate); b2 = -r * r; a0 = 1 - r; }
            public float Run(float x) { float y = a0 * x + b1 * y1 + b2 * y2; y2 = y1; y1 = y; return y; }
        }

        static AudioClip Make(string key, float seconds, System.Func<int, System.Random, float> sample, int seed)
        {
            if (cache.TryGetValue(key, out var c)) return c;
            int n = (int)(seconds * Rate);
            var data = new float[n];
            var rnd = new System.Random(seed);
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) { data[i] = sample(i, rnd); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            float g = 0.9f / peak;
            for (int i = 0; i < n; i++) data[i] *= g;
            c = AudioClip.Create(key, n, 1, Rate, false);
            c.SetData(data, 0);
            cache[key] = c;
            return c;
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2 - 1);

        /// <summary>One footfall: heel then toe, coloured by what is underfoot.</summary>
        public static AudioClip Step(Surface s, int variant)
        {
            float f = s switch { Surface.Grass => 2600f, Surface.Earth => 900f, Surface.Sand => 3200f, Surface.Snow => 1800f, Surface.Stone => 1500f, _ => 700f };
            float bw = s switch { Surface.Grass => 3500f, Surface.Earth => 900f, Surface.Sand => 4000f, Surface.Snow => 2500f, Surface.Stone => 600f, _ => 1200f };
            float len = s == Surface.Water ? 0.32f : s == Surface.Snow ? 0.22f : 0.16f;
            var flt = new Filter(f * (0.9f + variant * 0.07f), bw);
            var low = new Filter(140f, 120f);
            return Make($"step_{s}_{variant}", len, (i, r) =>
            {
                float t = i / (float)Rate;
                float heel = Mathf.Exp(-t * 60f), toe = t > 0.045f ? Mathf.Exp(-(t - 0.045f) * 45f) * 0.7f : 0f;
                float env = heel + toe;
                float x = flt.Run(Noise(r)) * env;
                if (s == Surface.Snow) x *= 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 900f + (float)r.NextDouble()));   // crunch
                if (s == Surface.Water) x = flt.Run(Noise(r)) * Mathf.Exp(-t * 9f) * (0.5f + 0.5f * Mathf.Sin(t * 60f));
                return x + low.Run(Noise(r)) * heel * (s == Surface.Earth || s == Surface.Grass ? 2.5f : 1f);
            }, 100 + variant + (int)s * 10);
        }

        /// <summary>Stone on stone: a hard click with a short ring.</summary>
        public static AudioClip Knap(int variant)
        {
            var a = new Filter(3200f + variant * 400f, 300f); var b = new Filter(5200f + variant * 300f, 500f);
            return Make("knap" + variant, 0.18f, (i, r) => { float t = i / (float)Rate; float e = Mathf.Exp(-t * 70f); float n = Noise(r) * Mathf.Exp(-t * 400f); return a.Run(n) * e * 3f + b.Run(n) * e * 2f + n * 0.3f; }, 200 + variant);
        }

        /// <summary>A hammer on copper over a stone anvil: a bright clink with metal partials ringing out.</summary>
        public static AudioClip Anvil(int variant)
        {
            float f0 = 1180f + variant * 140f;
            return Make("anvil" + variant, 0.55f, (i, r) =>
            {
                float t = i / (float)Rate;
                float ring = Mathf.Sin(2 * Mathf.PI * f0 * t) * Mathf.Exp(-t * 9f) + 0.6f * Mathf.Sin(2 * Mathf.PI * f0 * 2.76f * t) * Mathf.Exp(-t * 14f)
                    + 0.35f * Mathf.Sin(2 * Mathf.PI * f0 * 5.4f * t) * Mathf.Exp(-t * 22f);
                return ring + Noise(r) * Mathf.Exp(-t * 300f) * 1.5f;
            }, 330 + variant);
        }

        /// <summary>An earthquake: a deep growl from under the ground swelling over a second, rolling on, with knocks and
        /// rattles in it, dying away over six seconds.</summary>
        public static AudioClip Rumble()
        {
            var lo = new Filter(45f, 40f); var mid = new Filter(160f, 120f);
            return Make("rumble", 7f, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 1.2f) * Mathf.Exp(-Mathf.Max(0f, t - 2f) * 0.6f);
                float growl = lo.Run(Noise(r)) * 3f + mid.Run(Noise(r)) * 0.6f * (0.6f + 0.4f * Mathf.Sin(t * 9f));
                float knock = (r.NextDouble() < 0.0006 ? 1f : 0f) * 4f;
                return (growl + knock * Noise(r)) * env;
            }, 777);
        }

        /// <summary>A flint scraper drawn over a stretched hide: a dry rasp.</summary>
        public static AudioClip Scrape(int variant)
        {
            var a = new Filter(1900f + variant * 250f, 1400f);
            return Make("scrape" + variant, 0.5f, (i, r) => { float t = i / (float)Rate; float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)); return a.Run(Noise(r)) * env * (0.7f + 0.3f * Mathf.Sin(t * 180f)); }, 360 + variant);
        }

        /// <summary>Wet clay pressed and patted between the hands.</summary>
        public static AudioClip Pat(int variant)
        {
            var a = new Filter(260f + variant * 40f, 220f);
            return Make("pat" + variant, 0.16f, (i, r) => { float t = i / (float)Rate; return a.Run(Noise(r)) * Mathf.Exp(-t * 45f) * 3f; }, 380 + variant);
        }

        /// <summary>Bellows or a blowpipe on the kiln: a breathy whoosh that rises and falls.</summary>
        public static AudioClip Whoosh(int variant)
        {
            var a = new Filter(420f + variant * 60f, 600f);
            return Make("whoosh" + variant, 0.9f, (i, r) => { float t = i / (float)Rate; float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.9f)); return a.Run(Noise(r)) * env * env; }, 400 + variant);
        }

        /// <summary>Fat dripping into the fire: a soft crackling hiss.</summary>
        public static AudioClip Sizzle(int variant)
        {
            var a = new Filter(3600f + variant * 300f, 2500f);
            return Make("sizzle" + variant, 1.2f, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.2f));
                float pop = r.NextDouble() < 0.0012 ? 6f : 0f;
                return a.Run(Noise(r)) * env * 0.7f + pop * Noise(r);
            }, 440 + variant);
        }

        /// <summary>The weaving sword beating the weft up on a loom: a soft wooden knock.</summary>
        public static AudioClip Beat(int variant)
        {
            var a = new Filter(620f + variant * 70f, 260f);
            return Make("beat" + variant, 0.2f, (i, r) => { float t = i / (float)Rate; return a.Run(Noise(r)) * Mathf.Exp(-t * 35f) * 2.5f; }, 420 + variant);
        }

        /// <summary>An axe or adze biting into wood: a dull knock with a hollow tone.</summary>
        public static AudioClip Chop(int variant)
        {
            var a = new Filter(380f + variant * 40f, 120f); var b = new Filter(1100f, 700f);
            return Make("chop" + variant, 0.3f, (i, r) => { float t = i / (float)Rate; float n = Noise(r); return a.Run(n) * Mathf.Exp(-t * 25f) * 4f + b.Run(n) * Mathf.Exp(-t * 80f); }, 300 + variant);
        }

        /// <summary>A firework shell bursting: a sharp bang, a short boom and, for some, a long crackle of falling stars.</summary>
        public static AudioClip Firework(int variant)
        {
            var low = new Filter(90f + variant * 15f, 120f); var hi = new Filter(2600f, 3000f); var mid = new Filter(700f, 900f);
            float len = variant % 2 == 0 ? 2.6f : 1.4f;
            return Make("firework" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate; float n = Noise(r);
                float bang = Mathf.Exp(-t * 18f), boom = Mathf.Exp(-t * 3.5f);
                float crackle = variant % 2 == 0 && t > 0.35f && r.NextDouble() < 0.004 * Mathf.Exp(-(t - 0.35f) * 1.2f) ? 1f : 0f;
                return mid.Run(n) * bang * 3f + low.Run(n) * boom * 5f + hi.Run(n) * bang * 0.8f + crackle * Noise(r) * 0.8f;
            }, 470 + variant);
        }

        /// <summary>Thunder: a crack (near strikes) and a long rolling rumble.</summary>
        public static AudioClip Thunder(int variant)
        {
            var low = new Filter(60f + variant * 10f, 80f); var mid = new Filter(240f, 300f); var hi = new Filter(1800f, 2500f);
            float len = 5f + variant;
            return Make("thunder" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate;
                float roll = Mathf.Clamp01(t * 4f) * Mathf.Exp(-t / (len * 0.35f)) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 3f, variant * 7f));
                float crack = variant % 2 == 0 ? Mathf.Exp(-t * 6f) : 0f;
                float n = Noise(r);
                return low.Run(n) * roll * 6f + mid.Run(n) * roll * 1.5f + hi.Run(n) * crack;
            }, 400 + variant);
        }

        /// <summary>A digging stick going into soil: a dull thud and the crumble of earth turned over.</summary>
        public static AudioClip Dig(int variant)
        {
            var thud = new Filter(140f + variant * 25f, 120f); var crumble = new Filter(1800f, 2200f);
            return Make("dig" + variant, 0.5f, (i, r) =>
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                float hit = thud.Run(n) * Mathf.Exp(-t * 35f) * 6f;
                float soil = crumble.Run(n) * Mathf.Clamp01((t - 0.05f) * 20f) * Mathf.Exp(-(t - 0.05f) * 9f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 60f, variant)) * 1.4f;
                return hit + (t > 0.05f ? soil : 0f);
            }, 4600 + variant);
        }

        /// <summary>Making fire: variant 0 the squeak and hiss of a bow drill, 1 a flint struck on pyrite (click and fizz).</summary>
        public static AudioClip FireMaking(int variant)
        {
            var hiss = new Filter(3500f, 3000f); float ph = 0f;
            return Make("firemake" + variant, variant == 0 ? 1.4f : 0.35f, (i, r) =>
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                if (variant == 1) return n * Mathf.Exp(-t * 90f) * 1.2f + hiss.Run(n) * Mathf.Exp(-t * 14f) * 0.8f;
                // the bow going back and forth: a rubbing squeal that rises and falls with each stroke
                float stroke = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.6f));
                float f = 600f + stroke * 500f;
                ph += 2f * Mathf.PI * f / Rate;
                return (Mathf.Sin(ph) * 0.25f + hiss.Run(n) * 1.3f) * stroke * Mathf.Clamp01(t * 10f) * Mathf.Clamp01((1.4f - t) * 6f);
            }, 4700 + variant);
        }

        /// <summary>A tawny owl: a long hoot, a pause, then a wavering "hoo-hoo-hooo" (variant 1 is the female's sharp
        /// "ke-wick").</summary>
        public static AudioClip Owl(int variant)
        {
            float ph = 0f;
            var breathy = new Filter(700f, 400f);
            return Make("owl" + variant, variant == 1 ? 0.9f : 4.2f, (i, r) =>
            {
                float t = i / (float)Rate;
                float f, env;
                if (variant == 1)
                {
                    // ke-wick: two bright rising notes
                    float k = t < 0.25f ? t / 0.25f : (t - 0.35f) / 0.35f;
                    f = t < 0.25f ? 1200f + k * 500f : 1100f + k * 700f;
                    env = t < 0.25f ? Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI) : t > 0.35f && t < 0.7f ? Mathf.Sin(Mathf.Clamp01((t - 0.35f) / 0.35f) * Mathf.PI) : 0f;
                }
                else if (t < 0.9f) { f = 420f + 40f * Mathf.Sin(t * 3.4f); env = Mathf.Sin(t / 0.9f * Mathf.PI) * (t < 0.1f ? t * 10f : 1f); }
                else if (t < 2.4f) { f = 400f; env = 0f; }
                else
                {
                    // hoo-hoo-hoooo, the last long and wavering
                    float u = t - 2.4f;
                    f = 400f + (u > 0.6f ? 15f * Mathf.Sin(u * 38f) : 0f);
                    env = u < 0.18f ? Mathf.Sin(u / 0.18f * Mathf.PI) : u < 0.25f ? 0f : u < 0.43f ? Mathf.Sin((u - 0.25f) / 0.18f * Mathf.PI) : u < 0.5f ? 0f : Mathf.Sin(Mathf.Clamp01((u - 0.5f) / 1.25f) * Mathf.PI);
                }
                ph += 2f * Mathf.PI * f / Rate;
                return (Mathf.Sin(ph) + 0.15f * Mathf.Sin(ph * 2f)) * env + breathy.Run(Noise(r)) * env * 0.4f;
            }, 4300 + variant);
        }

        /// <summary>Swifts screaming: a few thin, buzzing shrieks, sliding down.</summary>
        public static AudioClip SwiftScream(int variant)
        {
            float ph = 0f;
            return Make("swift" + variant, 1.1f, (i, r) =>
            {
                float t = i / (float)Rate;
                int k = (int)(t / 0.22f); float u = (t - k * 0.22f) / 0.16f;
                float env = u < 1f && k < 3 + variant % 2 ? Mathf.Sin(u * Mathf.PI) : 0f;
                float f = 5200f - u * 1400f + 300f * variant + 600f * Mathf.Sin(t * 260f);
                ph += 2f * Mathf.PI * f / Rate;
                return Mathf.Sin(ph) * env * 0.5f * (0.7f + 0.3f * Mathf.Sin(t * 900f));
            }, 4900 + variant);
        }

        /// <summary>A great spotted woodpecker drumming: a fast roll of knocks on dead wood, slowing a little.</summary>
        public static AudioClip Drumming(int variant)
        {
            var body = new Filter(900f + variant * 120f, 300f);
            return Make("drum" + variant, 1.0f, (i, r) =>
            {
                float t = i / (float)Rate;
                float rate = 18f - t * 4f, cyc = t * rate, u = (cyc - Mathf.Floor(cyc)) / rate;
                float env = t < 0.75f ? Mathf.Exp(-u * 260f) : 0f;
                return body.Run(Noise(r)) * env * 3f;
            }, 5000 + variant);
        }

        /// <summary>A log settling in the fire: a sharp crack with a short hiss after it.</summary>
        public static AudioClip Pop(int variant)
        {
            var body = new Filter(2200f + variant * 500f, 1800f);
            return Make("pop" + variant, 0.4f, (i, r) =>
            {
                float t = i / (float)Rate;
                return body.Run(Noise(r)) * (Mathf.Exp(-t * 90f) * 2.5f + Mathf.Exp(-t * 12f) * 0.25f);
            }, 5100 + variant);
        }

        /// <summary>A short phrase on an instrument of the age: 0 drum and bone flute, 1 lyre, 2 fiddle, 3 accordion,
        /// 4 guitar, 5 far-future synth. Variants pick the tune.</summary>
        public static AudioClip Tune(int instrument, int variant)
        {
            int[][] tunes = { new[] { 0, 2, 4, 2, 5, 4, 2, 0 }, new[] { 4, 5, 7, 5, 4, 2, 0, 2 }, new[] { 0, 4, 7, 9, 7, 4, 2, 4 } };
            var tune = tunes[variant % tunes.Length];
            float root = instrument == 0 ? 520f : instrument == 1 ? 330f : instrument == 2 ? 440f : instrument == 3 ? 262f : instrument == 4 ? 196f : 262f;
            int[] scale = { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16 };
            float noteLen = instrument == 2 ? 0.26f : 0.32f;
            var drum = new Filter(160f, 120f);
            return Make("tune" + instrument + "_" + variant, noteLen * tune.Length + 0.4f, (i, r) =>
            {
                float t = i / (float)Rate;
                int k = Mathf.Min(tune.Length - 1, (int)(t / noteLen)); float u = t - k * noteLen;
                float f = root * Mathf.Pow(2f, scale[Mathf.Clamp(tune[k], 0, scale.Length - 1)] / 12f);
                float ph = 2f * Mathf.PI * f * t, v;
                switch (instrument)
                {
                    case 0: // bone flute over a skin drum on every other note
                        v = (Mathf.Sin(ph) * 0.6f + Noise(r) * 0.05f) * Mathf.Min(1f, u * 30f) * Mathf.Exp(-u * 2f) * 0.6f;
                        if (k % 2 == 0) v += drum.Run(Noise(r)) * Mathf.Exp(-u * 18f) * 4f;
                        break;
                    case 1: case 4: // plucked strings: lyre, guitar
                        v = (Mathf.Sin(ph) + 0.5f * Mathf.Sin(ph * 2f) + 0.25f * Mathf.Sin(ph * 3f)) * Mathf.Exp(-u * (instrument == 1 ? 5f : 3.5f)) * 0.45f;
                        break;
                    case 2: // bowed fiddle: a sawtooth swelling with vibrato
                        { float vib = 1f + 0.006f * Mathf.Sin(t * 34f); float saw = 2f * ((f * vib * t) % 1f) - 1f; v = saw * Mathf.Min(1f, u * 12f) * 0.25f; }
                        break;
                    case 3: // accordion: reedy chord
                        { float sq(float x) => Mathf.Sign(Mathf.Sin(x)) * 0.5f + Mathf.Sin(x) * 0.5f; v = (sq(ph) + sq(ph * 1.2599f) * 0.6f + sq(ph * 1.4983f) * 0.5f) * Mathf.Min(1f, u * 20f) * 0.18f; }
                        break;
                    default: // the far future: soft sine pads
                        v = (Mathf.Sin(ph) + Mathf.Sin(ph * 1.5f) * 0.5f + Mathf.Sin(ph * 0.5f) * 0.4f) * Mathf.Min(1f, u * 4f) * Mathf.Exp(-u * 1.2f) * 0.3f;
                        break;
                }
                return v * Mathf.Clamp01((noteLen * tune.Length + 0.4f - t) * 4f);
            }, 5200 + instrument * 10 + variant);
        }

        /// <summary>A songbird's phrase: 0 blackbird (fluting, falling), 1 robin (thin, liquid trills), 2 great tit
        /// ("tea-cher tea-cher"), 3 wren (a fast loud rattle of notes). Variants change the tune.</summary>
        public static AudioClip Songbird(int kind, int variant)
        {
            var rnd = new System.Random(700 + kind * 31 + variant);
            int notes = kind == 3 ? 22 : kind == 2 ? 6 : kind == 1 ? 9 : 7;
            var f0 = new float[notes]; var f1 = new float[notes]; var len = new float[notes]; var gap = new float[notes];
            for (int n = 0; n < notes; n++)
            {
                switch (kind)
                {
                    case 0: f0[n] = 1500f + (float)rnd.NextDouble() * 900f; f1[n] = f0[n] * (0.75f + (float)rnd.NextDouble() * 0.2f); len[n] = 0.12f + (float)rnd.NextDouble() * 0.14f; gap[n] = 0.04f; break;
                    case 1: f0[n] = 3500f + (float)rnd.NextDouble() * 3000f; f1[n] = f0[n] + ((float)rnd.NextDouble() - 0.5f) * 1800f; len[n] = 0.05f + (float)rnd.NextDouble() * 0.09f; gap[n] = 0.03f; break;
                    case 2: f0[n] = n % 2 == 0 ? 5200f : 3600f; f1[n] = f0[n] * 0.96f; len[n] = n % 2 == 0 ? 0.08f : 0.12f; gap[n] = n % 2 == 0 ? 0.03f : 0.11f; break;
                    default: f0[n] = 4000f + (float)rnd.NextDouble() * 2200f; f1[n] = f0[n] * 1.1f; len[n] = 0.03f; gap[n] = 0.012f; break;
                }
            }
            float total = 0.1f; for (int n = 0; n < notes; n++) total += len[n] + gap[n];
            float ph = 0f;
            return Make("bird" + kind + "_" + variant, total + 0.2f, (i, r) =>
            {
                float t = i / (float)Rate - 0.05f, acc = 0f;
                for (int n = 0; n < notes; n++)
                {
                    if (t >= acc && t < acc + len[n])
                    {
                        float u = (t - acc) / len[n];
                        float f = Mathf.Lerp(f0[n], f1[n], u) * (1f + 0.012f * Mathf.Sin(t * 180f));
                        ph += 2f * Mathf.PI * f / Rate;
                        return Mathf.Sin(ph) * Mathf.Sin(u * Mathf.PI) * (kind == 3 ? 0.7f : 0.55f);
                    }
                    acc += len[n] + gap[n];
                }
                return 0f;
            }, 5600 + kind * 10 + variant);
        }

        /// <summary>A crowd clapping in time to a dance (a few dozen hands, each a little early or late).</summary>
        public static AudioClip Clapping(int variant)
        {
            float beat = 0.5f - variant * 0.06f; const float len = 4f;
            var offs = new float[18]; var rr = new System.Random(77 + variant); for (int k = 0; k < offs.Length; k++) offs[k] = (float)(rr.NextDouble() * 0.04);
            var hp = new Filter(2000f, 1800f);
            return Make("clap" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate, v = 0f;
                foreach (var o in offs) { float u = (t - o) % beat; if (u >= 0f && u < 0.02f) v += Mathf.Exp(-u * 260f); }
                return hp.Run(Noise(r) * v) * 1.6f;
            }, 5700 + variant);
        }

        /// <summary>A crowd cheering: many voices rising together and falling away.</summary>
        public static AudioClip Cheer(int variant)
        {
            const float len = 2.8f;
            var f1 = new Filter(620f, 380f); var f2 = new Filter(1150f, 600f); var f3 = new Filter(2400f, 900f);
            return Make("cheer" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((len - t) / 1.6f) * (1f + 0.2f * Mathf.Sin(t * (11f + variant * 3f)));
                float n = Noise(r);
                return (f1.Run(n) * 2.2f + f2.Run(n) * 1.5f + f3.Run(n) * 0.7f) * env * 1.4f;
            }, 5800 + variant);
        }

        /// <summary>Hooves on a road: a walking horse's four beats (on hard ground a ringing clop, on earth a thud).</summary>
        public static AudioClip Hooves(bool hard)
        {
            const float len = 2.4f, step = 0.3f;
            var bp = new Filter(hard ? 1400f : 260f, hard ? 600f : 180f);
            return Make("hooves" + hard, len, (i, r) =>
            {
                float t = i / (float)Rate, u = t % step;
                float v = u < 0.05f ? Mathf.Exp(-u * (hard ? 90f : 60f)) : 0f;
                return bp.Run(Noise(r) * v) * (hard ? 3f : 5f);
            }, 5900 + (hard ? 1 : 0));
        }

        /// <summary>A cuckoo in spring: the falling two-note "cuc-koo", four to seven times.</summary>
        public static AudioClip Cuckoo(int variant)
        {
            int calls = 4 + variant * 2;
            float ph = 0f;
            return Make("cuckoo" + variant, calls * 0.85f + 0.3f, (i, r) =>
            {
                float t = i / (float)Rate;
                float tc = t % 0.85f;
                float f = 0f, env = 0f;
                if (tc < 0.16f) { f = 690f; env = Mathf.Sin(tc / 0.16f * Mathf.PI); }
                else if (tc > 0.2f && tc < 0.46f) { f = 575f - (tc - 0.2f) * 60f; env = Mathf.Sin((tc - 0.2f) / 0.26f * Mathf.PI); }
                if (t > calls * 0.85f) env = 0f;
                ph += 2f * Mathf.PI * f / Rate;
                return (Mathf.Sin(ph) + 0.08f * Mathf.Sin(ph * 2f)) * env;
            }, 4400 + variant);
        }

        /// <summary>A pond full of frogs on a warm night: many voices croaking in overlapping trains of short ribbits,
        /// each frog at its own pitch and pace (loops seamlessly: every frog's rhythm divides the loop length).</summary>
        public static AudioClip FrogChorus()
        {
            const float len = 8f;
            var rnd = new System.Random(4242);
            int frogs = 9;
            var pitch = new float[frogs]; var period = new float[frogs]; var offs = new float[frogs]; var gain = new float[frogs]; var burst = new int[frogs];
            for (int k = 0; k < frogs; k++)
            {
                pitch[k] = 260f + (float)rnd.NextDouble() * 420f;
                period[k] = len / (3 + rnd.Next(6));          // whole number of calls per loop
                offs[k] = (float)rnd.NextDouble() * period[k];
                gain[k] = 0.35f + (float)rnd.NextDouble() * 0.65f;
                burst[k] = 2 + rnd.Next(3);                    // pulses in one call ("rib-bit", "rr-rr-rr")
            }
            var body = new Filter(900f, 900f);
            return Make("frogchorus", len, (i, r) =>
            {
                float t = i / (float)Rate, sum = 0f;
                for (int k = 0; k < frogs; k++)
                {
                    float tc = (t + offs[k]) % period[k];
                    float callLen = burst[k] * 0.07f;
                    if (tc > callLen) continue;
                    float pulse = tc % 0.07f;
                    float env = Mathf.Sin(Mathf.Clamp01(pulse / 0.05f) * Mathf.PI);
                    float f = pitch[k] * (1f + 0.15f * (1f - pulse / 0.07f));
                    // a buzzy croak: the tone and its harmonics, roughened
                    float ph = 2f * Mathf.PI * f * t;
                    sum += (Mathf.Sin(ph) + 0.5f * Mathf.Sin(ph * 2f) + 0.3f * Mathf.Sin(ph * 3f)) * env * gain[k];
                }
                return body.Run(sum) * 0.4f + sum * 0.6f + Noise(r) * 0.01f;
            }, 4242);
        }

        /// <summary>A small thing dropping into still water: a fish taking a fly, a frog jumping in.</summary>
        public static AudioClip Plip(int variant)
        {
            float f0 = 1500f + variant * 350f, f1 = 520f + variant * 90f; float ph = 0f;
            var splash = new Filter(3000f, 2500f);
            return Make("plip" + variant, 0.35f, (i, r) =>
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(f0, f1, Mathf.Clamp01(t / 0.05f));
                ph += 2f * Mathf.PI * f / Rate;
                return Mathf.Sin(ph) * Mathf.Exp(-t * 45f) + splash.Run(Noise(r)) * Mathf.Exp(-t * 30f) * (variant == 2 ? 1.5f : 0.6f);
            }, 950 + variant);
        }

        /// <summary>Pond ice settling in the cold: a sharp crack, then the falling "pew" of the sound running through the
        /// sheet (high notes arrive first), and a soft boom under it.</summary>
        public static AudioClip IceCrack(int variant)
        {
            var low = new Filter(70f + variant * 15f, 60f); var snap = new Filter(2600f, 2000f);
            float f0 = 2800f + variant * 500f, f1 = 180f + variant * 40f, sweep = 0.35f + variant * 0.12f;
            float ph = 0f;
            return Make("icecrack" + variant, 1.6f, (i, r) =>
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                float crack = snap.Run(n) * Mathf.Exp(-t * 60f) * 3f;
                float k = Mathf.Clamp01(t / sweep);
                float f = Mathf.Lerp(f0, f1, 1f - (1f - k) * (1f - k));
                ph += 2f * Mathf.PI * f / Rate;
                float pew = Mathf.Sin(ph) * Mathf.Clamp01(t * 200f) * Mathf.Exp(-t * 4.5f) * 0.6f;
                float boom = low.Run(n) * Mathf.Clamp01(t * 20f) * Mathf.Exp(-t * 3f) * 5f;
                return crack + pew + boom;
            }, 900 + variant);
        }

        /// <summary>Boulders tumbling: thuds and grinding over a low roar.</summary>
        public static AudioClip Rumble(int variant)
        {
            var low = new Filter(80f, 100f); var knock = new Filter(400f, 300f);
            float next = 0.1f;
            return Make("rumble" + variant, 3.5f, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 5f) * Mathf.Exp(-t * 0.8f);
                if (t > next) next = t + 0.08f + (float)r.NextDouble() * 0.3f;
                float hit = Mathf.Exp(-(next - t) * 0f) * Mathf.Exp(-((t + 1f) % 0.27f) * 30f);
                float n = Noise(r);
                return low.Run(n) * env * 5f + knock.Run(n) * hit * env * 3f;
            }, 500 + variant);
        }

        /// <summary>A summer meadow: cicada-like trills over the hum of bees and flies (loops seamlessly).</summary>
        public static AudioClip Insects()
        {
            var trill = new Filter(5200f, 1400f); var hum = new Filter(230f, 60f); var hum2 = new Filter(330f, 80f);
            const float len = 6f;
            return Make("insects", len, (i, r) =>
            {
                float t = i / (float)Rate;
                float pulse = 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 32f * t);                 // the trill rate
                float swell = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / len * 3f);           // whole number of swells per loop
                float n = Noise(r);
                return trill.Run(n) * pulse * pulse * swell * 1.2f + hum.Run(n) * 0.9f + hum2.Run(n) * 0.5f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * t / len * 2f));
            }, 600);
        }

        /// <summary>A gull's cry: a falling, slightly rough "kee-ow".</summary>
        public static AudioClip Gull(int variant)
        {
            float f0 = 1500f + variant * 150f;
            var f1 = new Filter(f0, 300f); var f2 = new Filter(f0 * 2f, 500f);
            float phase = 0f;
            return Make("gull" + variant, 0.55f, (i, r) =>
            {
                float t = i / (float)Rate;
                float pitch = Mathf.Lerp(f0 * 0.55f, f0 * 0.38f, t / 0.55f) * (1f + 0.04f * Mathf.Sin(t * 80f));
                phase += pitch / Rate;
                float saw = (phase % 1f) * 2f - 1f;
                float env = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((0.55f - t) * 6f);
                float src = saw + Noise(r) * 0.25f;
                return (f1.Run(src) * 2f + f2.Run(src)) * env;
            }, 700 + variant);
        }

        // ------------------------------------------------------------ animals

        /// <summary>A voiced animal call: a buzzy source (sawtooth with breath noise) at a gliding pitch, shaped by two
        /// vowel-like resonances. All the beasts' calls below are this with different numbers.</summary>
        static AudioClip Voice(string key, int seed, float len, System.Func<float, float> pitchAt, float f1, float f2, float rough, System.Func<float, float> envAt, float breath = 0.2f)
        {
            var r1 = new Filter(f1, f1 * 0.35f); var r2 = new Filter(f2, f2 * 0.3f); var lo = new Filter(f1 * 0.5f, f1 * 0.5f);
            float phase = 0f;
            return Make(key, len, (i, r) =>
            {
                float t = i / (float)Rate;
                float pitch = pitchAt(t) * (1f + rough * 0.06f * Noise(r));
                phase += pitch / Rate;
                float saw = (phase % 1f) * 2f - 1f;
                float src = saw + Noise(r) * breath;
                return (r1.Run(src) * 1.6f + r2.Run(src) * 0.9f + lo.Run(src) * 0.6f) * envAt(t);
            }, seed);
        }

        static float Swell(float t, float len, float att = 0.08f, float rel = 0.3f) => Mathf.Clamp01(t / att) * Mathf.Clamp01((len - t) / rel);

        /// <summary>A baby's cry: "waah... waah", a strained high voice that rises then falls, with a catch of breath between.</summary>
        public static AudioClip BabyCry(int v)
        {
            float len = 2.4f, f0 = 420f + v * 35f;
            return Voice("babycry" + v, 1500 + v, len, t =>
            {
                float ph = (t % 1.2f) / 1.0f;
                return f0 * (1f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(ph)) - 0.15f * ph) * (1f + 0.03f * Mathf.Sin(t * 2f * Mathf.PI * 7f));
            }, 1050f, 2900f, 0.7f, t =>
            {
                float ph = t % 1.2f;           // a 1 s wail, then a gasp of silence
                return Mathf.Clamp01(ph / 0.06f) * Mathf.Clamp01((1.0f - ph) / 0.2f) * Mathf.Clamp01((len - t) / 0.1f);
            }, 0.3f);
        }

        /// <summary>A small child's laugh: quick breathy "heh-heh-heh" bursts, high and bright.</summary>
        public static AudioClip BabyLaugh(int v)
        {
            float len = 0.9f + v * 0.1f, f0 = 380f + v * 40f;
            int bursts = 4 + v;
            return Voice("babylaugh" + v, 1600 + v, len, t => f0 * (1.15f - 0.25f * t / len), 800f, 2300f, 0.3f, t =>
            {
                float per = len / bursts, ph = (t % per) / per;
                return Mathf.Clamp01(ph / 0.1f) * Mathf.Clamp01((0.55f - ph) / 0.2f) * (1f - 0.4f * t / len);
            }, 0.7f);
        }

        /// <summary>Cattle lowing: a long nasal "mmmooo" that rises a little and falls away.</summary>
        public static AudioClip Low(int v)
        {
            float len = 1.5f + v * 0.25f, f0 = 105f + v * 12f;
            return Voice("low" + v, 1100 + v, len, t => f0 * (1f + 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len))), 420f, 900f, 0.4f, t => Swell(t, len, 0.3f, 0.5f), 0.12f);
        }

        /// <summary>A goat or sheep bleat: "meh-eh-eh", the voice wavering fast.</summary>
        public static AudioClip Bleat(int v)
        {
            float len = 0.7f + v * 0.1f, f0 = 330f + v * 60f;
            return Voice("bleat" + v, 1200 + v, len, t => f0 * (1f + 0.09f * Mathf.Sin(t * 2f * Mathf.PI * 11f)), 750f, 1900f, 0.5f, t => Swell(t, len, 0.03f, 0.2f) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 11f)), 0.25f);
        }

        /// <summary>A dog's bark: a short rough "wuf", twice now and then.</summary>
        public static AudioClip Bark(int v)
        {
            float len = v % 2 == 0 ? 0.22f : 0.5f, f0 = 260f + v * 40f;
            return Voice("bark" + v, 1400 + v, len, t => f0 * (1.25f - 0.5f * ((t % 0.25f) / 0.25f)), 600f, 1500f, 0.55f, t => { float ph = (t % 0.25f) / 0.25f; return Mathf.Clamp01(ph / 0.08f) * Mathf.Clamp01((0.7f - ph) / 0.3f); }, 0.45f);
        }

        /// <summary>A pigeon's soft "coo-roo-coo".</summary>
        public static AudioClip Coo(int v)
        {
            float len = 1.1f, f0 = 330f + v * 20f;
            return Voice("coo" + v, 1500 + v, len, t => f0 * (1f + 0.15f * Mathf.Sin(t / len * Mathf.PI * 3f)), 450f, 900f, 0.3f, t => 0.5f + 0.5f * Mathf.Sin(t / len * Mathf.PI * 3f - 1.5f), 0.08f);
        }

        /// <summary>A horse's whinny: a high squeal that falls and shakes into a rattle.</summary>
        public static AudioClip Whinny(int v)
        {
            float len = 1.3f, f0 = 900f + v * 80f;
            return Voice("whinny" + v, 1300 + v, len, t => Mathf.Lerp(f0, f0 * 0.35f, Mathf.Pow(t / len, 0.7f)) * (1f + 0.12f * Mathf.Sin(t * 2f * Mathf.PI * (14f + t * 10f))), 1100f, 2600f, 0.6f, t => Swell(t, len, 0.05f, 0.4f), 0.3f);
        }

        /// <summary>A stag's rutting roar in autumn: deep, rough and long.</summary>
        public static AudioClip StagRoar(int v)
        {
            float len = 2.2f, f0 = 75f + v * 10f;
            return Voice("roar" + v, 1400 + v, len, t => f0 * (1f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len))), 300f, 650f, 1.5f, t => Swell(t, len, 0.2f, 0.7f), 0.6f);
        }

        /// <summary>A deer's alarm bark: one short, harsh cough.</summary>
        public static AudioClip DeerBark(int v)
        {
            float len = 0.3f, f0 = 420f + v * 50f;
            return Voice("deerbark" + v, 1500 + v, len, t => f0 * (1f - t), 900f, 2000f, 1.2f, t => Mathf.Clamp01(t * 60f) * Mathf.Exp(-t * 12f), 0.8f);
        }

        /// <summary>A boar grunting while it roots: short, low, snuffling bursts.</summary>
        public static AudioClip BoarGrunt(int v)
        {
            float len = 1.2f;
            return Voice("boar" + v, 1600 + v, len, t => 95f + v * 10f, 350f, 800f, 1.8f, t => { float k = (t * (3.5f + v)) % 1f; return Mathf.Clamp01(k * 15f) * Mathf.Exp(-k * 9f) * Swell(t, len, 0.02f, 0.1f); }, 0.9f);
        }

        /// <summary>A crow's harsh "kraa", two or three times.</summary>
        public static AudioClip Caw(int v)
        {
            int n = 2 + v % 2; float one = 0.32f, gap = 0.18f, len = n * (one + gap);
            return Voice("caw" + v, 1700 + v, len, t => 520f + v * 30f - (t % (one + gap)) * 260f, 1200f, 2300f, 2.2f, t => { float k = t % (one + gap); return k < one ? Mathf.Clamp01(k * 40f) * Mathf.Clamp01((one - k) * 12f) : 0f; }, 0.7f);
        }

        /// <summary>Wind in the leaves: a rustling hiss that rises and falls in gusts (loops).</summary>
        public static AudioClip Leaves()
        {
            const float len = 9f;
            var hi = new Filter(3800f, 3200f); var mid = new Filter(1400f, 1200f);
            return Make("leaves", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float gust = 0.45f + 0.35f * Mathf.Sin(2 * Mathf.PI * t / len) + 0.2f * Mathf.Sin(2 * Mathf.PI * t / len * 3f + 1.3f);
                float flutter = 0.7f + 0.3f * Mathf.Sin(t * 37f + Mathf.Sin(t * 5f) * 3f);
                return (hi.Run(n) * 1.2f + mid.Run(n) * 0.5f) * gust * flutter;
            }, 1800);
        }

        // ------------------------------------------------------------ the sounds of the later ages (all loop seamlessly)

        /// <summary>A town's traffic: the low roll of tyres and engines with a car passing now and then.</summary>
        public static AudioClip Traffic()
        {
            var low = new Filter(90f, 60f); var mid = new Filter(420f, 300f); var tyre = new Filter(1600f, 1200f);
            const float len = 8f;
            return Make("traffic", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float pass = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2 * Mathf.PI * t / len * 3f)), 6f);   // three cars by per loop
                return low.Run(n) * 3f + mid.Run(n) * (0.4f + pass * 1.6f) + tyre.Run(n) * pass * 0.6f;
            }, 800);
        }

        /// <summary>An old town before engines (loops): a murmur of voices, hooves on cobbles, cart wheels creaking past
        /// and a hammer somewhere far off.</summary>
        public static AudioClip OldTown()
        {
            const float len = 10f;
            var voice = new Filter(520f, 380f); var voice2 = new Filter(900f, 500f); var wheel = new Filter(260f, 120f); var clop = new Filter(1300f, 700f);
            return Make("oldtown", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float murmur = (voice.Run(n) * 1.1f + voice2.Run(n) * 0.5f) * (0.6f + 0.4f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.43f + 1f));
                // a horse goes by in the middle of the loop: four-beat walk, 1.9 strides a second
                float by = Mathf.Clamp01(1f - Mathf.Abs(t - 5f) / 3.5f);
                float beat = (t * 1.9f * 4f) % 1f; float hoof = Mathf.Exp(-beat * 40f) * by;
                float cart = wheel.Run(n) * by * (0.5f + 0.5f * Mathf.Sin(t * 9f));
                float hammer = ((t * 0.9f) % 1f) < 0.02f ? Mathf.Sin(t * 2f * Mathf.PI * 1800f) * 0.25f : 0f;
                return murmur * 0.9f + clop.Run(n) * hoof * 5f + cart * 0.8f + hammer;
            }, 1900);
        }

        /// <summary>Trams in the street (loops): the hum of the motors, the clatter over rail joints and a bell.</summary>
        public static AudioClip Trams()
        {
            const float len = 12f;
            var rail = new Filter(700f, 400f); var hum = new Filter(120f, 40f);
            return Make("trams", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float by = Mathf.Clamp01(1f - Mathf.Abs(t - 6f) / 5f);
                float joint = ((t * 2.4f) % 1f) < 0.04f ? 1f : 0f;
                float whine = Mathf.Sin(2f * Mathf.PI * (380f + by * 120f) * t) * 0.08f * by;
                float bell = t > 2f && t < 3.2f ? Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Exp(-((t - 2f) % 0.4f) * 9f) * 0.3f : 0f;
                return hum.Run(n) * 2f * by + rail.Run(n) * joint * 3f * by + whine + bell;
            }, 2000);
        }

        /// <summary>A church bell struck once: the strike, hum and partials of a bronze bell (tuned to about A3), ringing
        /// out over six seconds.</summary>
        public static AudioClip Bell()
        {
            const float len = 6f, f0 = 220f;
            // bell partials relative to the strike note: hum, prime, tierce (minor third), quint, nominal, and a few above
            var parts = new (float ratio, float amp, float decay)[] { (0.5f, 0.5f, 0.35f), (1f, 0.8f, 0.6f), (1.2f, 0.55f, 0.8f), (1.5f, 0.35f, 1.0f), (2f, 0.6f, 1.1f), (2.5f, 0.25f, 1.6f), (2.67f, 0.2f, 1.8f), (3f, 0.18f, 2.2f), (4.07f, 0.12f, 3f) };
            return Make("bell", len, (i, r) =>
            {
                float t = i / (float)Rate, s = 0f;
                foreach (var (ratio, amp, decay) in parts) s += Mathf.Sin(2f * Mathf.PI * f0 * ratio * t + ratio) * amp * Mathf.Exp(-t * decay);
                s += Noise(r) * Mathf.Exp(-t * 60f) * 0.6f;      // the clapper's knock
                return s;
            }, 900);
        }

        /// <summary>A siren: the two-tone horn of an early fire engine (kind 0) or the rising and falling wail of a later
        /// ambulance or engine (kind 1).</summary>
        public static AudioClip Siren(int kind)
        {
            const float len = 4f;
            float phase = 0f;
            return Make("siren" + kind, len, (i, r) =>
            {
                float t = i / (float)Rate;
                float f = kind == 0 ? ((int)(t * 1.6f) % 2 == 0 ? 660f : 880f) : 700f + 350f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 2f));
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Clamp01(t * 8f) * Mathf.Clamp01((len - t) * 4f);
                return (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 3f)) * env;
            }, 950 + kind);
        }

        /// <summary>A building on fire: a deep roar with cracks and pops of burning timber.</summary>
        public static AudioClip Blaze()
        {
            var roar = new Filter(180f, 160f); var hiss = new Filter(2600f, 2000f);
            const float len = 5f;
            return Make("blaze", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float pop = r.NextDouble() < 0.0025 ? 5f : 0f;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t * 0.7f);
                return (roar.Run(n) * 3f + hiss.Run(n) * 0.5f) * swell + pop * Noise(r);
            }, 960);
        }

        /// <summary>A hurricane gust: a deep roar of wind that swells and howls through the trees and wires, then falls back.</summary>
        public static AudioClip StormGust(int variant)
        {
            const float len = 5f;
            var low = new Filter(140f, 160f); var mid = new Filter(420f, 260f); var howl = new Filter(780f + variant * 90f, 60f);
            return Make("gust" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.Clamp01(t / len) * Mathf.PI); env *= env;
                float wob = 1f + 0.35f * Mathf.Sin(t * (2.3f + variant)) + 0.2f * Mathf.Sin(t * 7.1f);
                if (i % 512 == 0) howl.Set(700f + variant * 90f + 260f * Mathf.Sin(t * 0.9f + variant), 50f);
                float n = Noise(r);
                return (low.Run(n) * 3.2f + mid.Run(n) * 1.8f + howl.Run(n) * 4f * env) * env * wob;
            }, 9100 + variant);
        }

        /// <summary>A cough: two or three dry barks with a rasp.</summary>
        public static AudioClip Cough(int variant)
        {
            float len = 0.9f + variant * 0.25f; int barks = 2 + variant % 2;
            var bp = new Filter(380f + variant * 70f, 420f); var hi = new Filter(1600f, 900f);
            return Make("cough" + variant, len, (i, r) =>
            {
                float t = i / (float)Rate, gap = len / (barks + 0.6f), u = t % gap;
                if (t > gap * barks) return 0f;
                float env = u < 0.012f ? u / 0.012f : Mathf.Exp(-(u - 0.012f) * 18f);
                float n = Noise(r);
                return (bp.Run(n) * 2.6f + hi.Run(n) * 0.8f) * env;
            }, 9200 + variant);
        }

        /// <summary>A farm tractor's diesel: a low knock that repeats, with a rattle on top (loops well at two seconds).</summary>
        public static AudioClip Engine(bool big)
        {
            const float len = 2f; float rpm = big ? 17f : 24f;
            var body = new Filter(big ? 70f : 95f, 60f); var rattle = new Filter(1100f, 700f);
            return Make("engine" + big, len, (i, r) =>
            {
                float t = i / (float)Rate, u = (t * rpm) % 1f;
                float knock = Mathf.Exp(-u * 9f);
                float n = Noise(r);
                return body.Run(n * knock) * 9f + rattle.Run(n) * 0.25f * (0.6f + knock) + Mathf.Sin(2f * Mathf.PI * rpm * 2f * t) * 0.15f;
            }, 9300 + (big ? 1 : 0));
        }

        /// <summary>A steam engine puffing: a chuff of steam every half second and a hiss under it.</summary>
        public static AudioClip Chuff()
        {
            const float len = 2f, rate = 2.2f;
            var puff = new Filter(700f, 900f); var hiss = new Filter(4200f, 3000f);
            return Make("chuff", len, (i, r) =>
            {
                float t = i / (float)Rate, u = (t * rate) % 1f, n = Noise(r);
                return puff.Run(n) * Mathf.Exp(-u * 7f) * 3f + hiss.Run(n) * 0.25f;
            }, 9400);
        }

        /// <summary>An early wireless: crackle and whistle round a faint voice-like hum.</summary>
        public static AudioClip RadioCrackle()
        {
            const float len = 3f;
            var band = new Filter(900f, 500f);
            return Make("radiocrackle", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float voice = band.Run(n) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 3.3f)) * 2f;
                float crack = r.NextDouble() < 0.0015 ? Noise(r) * 2f : 0f;
                float whistle = Mathf.Sin(2f * Mathf.PI * (1400f + 300f * Mathf.Sin(t * 0.9f)) * t) * 0.08f;
                return voice + crack + whistle + n * 0.08f;
            }, 9410);
        }

        /// <summary>Children playing: a crowd pitched high and quick (played with a higher pitch).</summary>
        public static AudioClip Playground() => Crowd();

        /// <summary>A ship's horn: two low notes together, a deep steady blast of four seconds.</summary>
        public static AudioClip ShipHorn()
        {
            const float len = 4.5f;
            return Make("shiphorn", len, (i, r) =>
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((len - t) * 3f);
                float s = 0f;
                for (int h = 1; h <= 6; h++) s += Mathf.Sin(2f * Mathf.PI * 110f * h * t) / h + Mathf.Sin(2f * Mathf.PI * 138.6f * h * t) / (h * 1.3f);
                return s * env * (1f + Noise(r) * 0.03f);
            }, 901);
        }

        /// <summary>The works: a steady machine hum with a heavy rhythmic clank.</summary>
        public static AudioClip Factory()
        {
            var hum = new Filter(110f, 20f); var hiss = new Filter(3000f, 2000f); var clank = new Filter(700f, 250f);
            const float len = 4f;
            return Make("factory", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float beat = t % 0.5f, hit = Mathf.Exp(-beat * 30f);                                 // two strokes a second
                return hum.Run(n) * 2.5f + Mathf.Sin(2 * Mathf.PI * 50f * t) * 0.15f + hiss.Run(n) * 0.25f + clank.Run(n) * hit * 3f;
            }, 801);
        }

        /// <summary>A street crowd: many voices blurred into a murmur.</summary>
        public static AudioClip Crowd()
        {
            var v1 = new Filter(300f, 150f); var v2 = new Filter(600f, 250f); var v3 = new Filter(1100f, 400f);
            const float len = 6f;
            return Make("crowd", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float syll = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 4.5f * t + Mathf.Sin(2 * Mathf.PI * t / len * 2f) * 3f);
                return (v1.Run(n) * 1.2f + v2.Run(n) + v3.Run(n) * 0.5f) * syll;
            }, 802);
        }

        /// <summary>A train: the clack of wheels over rail joints over a rolling rumble.</summary>
        public static AudioClip Train()
        {
            var low = new Filter(70f, 50f); var clack = new Filter(1200f, 600f);
            const float len = 3f;
            return Make("train", len, (i, r) =>
            {
                float t = i / (float)Rate, n = Noise(r);
                float a = t % 0.75f, b = (t + 0.12f) % 0.75f;
                float hit = Mathf.Exp(-a * 60f) + Mathf.Exp(-b * 60f);
                return low.Run(n) * 3f + clack.Run(n) * hit * 2.5f;
            }, 803);
        }

        /// <summary>A jet high overhead: broad, soft roar.</summary>
        public static AudioClip Jet()
        {
            var a = new Filter(250f, 400f); var b = new Filter(1800f, 2500f);
            return Make("jet", 5f, (i, r) => { float n = Noise(r); return a.Run(n) * 2f + b.Run(n) * 0.5f; }, 804);
        }

        /// <summary>A rocket's engines: a deep crackling thunder.</summary>
        public static AudioClip Rocket()
        {
            var low = new Filter(45f, 40f); var mid = new Filter(160f, 160f); var crack = new Filter(900f, 900f);
            return Make("rocket", 4f, (i, r) =>
            {
                float n = Noise(r);
                float pop = r.NextDouble() < 0.002 ? 1f : 0f;
                return low.Run(n) * 4f + mid.Run(n) * 2f + crack.Run(n + pop * 8f) * 0.8f;
            }, 805);
        }
    }
}
