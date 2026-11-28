using System;

namespace Evolution.Core
{
    /// <summary>2D position on the ground plane, in meters (x = east, y = north).</summary>
    [Serializable]
    public struct Vec2
    {
        public float x, y;
        public Vec2(float x, float y) { this.x = x; this.y = y; }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.x + b.x, a.y + b.y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.x - b.x, a.y - b.y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.x * s, a.y * s);

        public float Length => (float)Math.Sqrt(x * x + y * y);
        public float SqrLength => x * x + y * y;
        public Vec2 Normalized { get { float l = Length; return l > 1e-5f ? new Vec2(x / l, y / l) : new Vec2(0, 0); } }

        public static float Dist(Vec2 a, Vec2 b) => (a - b).Length;
        public static float Dot(Vec2 a, Vec2 b) => a.x * b.x + a.y * b.y;
        public static float SqrDist(Vec2 a, Vec2 b) => (a - b).SqrLength;

        /// <summary>Moves from a toward b by at most maxStep meters.</summary>
        public static Vec2 MoveTowards(Vec2 a, Vec2 b, float maxStep)
        {
            Vec2 d = b - a;
            float l = d.Length;
            if (l <= maxStep || l < 1e-5f) return b;
            return a + d * (maxStep / l);
        }

        public override string ToString() => $"({x:0},{y:0})";
    }

    /// <summary>Deterministic, fast random generator (xorshift128+), so a seed always replays the same history.</summary>
    [Serializable]
    public class Rng
    {
        ulong s0, s1;

        public Rng(int seed)
        {
            ulong z = (ulong)(seed == 0 ? 1 : seed) * 0x9E3779B97F4A7C15UL;
            s0 = SplitMix(ref z);
            s1 = SplitMix(ref z);
        }

        /// <summary>Starts a new random sequence (used for "what if" branches from a save).</summary>
        public void Reseed(int seed)
        {
            ulong z = (ulong)(seed == 0 ? 1 : seed) * 0x9E3779B97F4A7C15UL ^ s0;
            s0 = SplitMix(ref z);
            s1 = SplitMix(ref z);
        }

        static ulong SplitMix(ref ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            ulong r = z;
            r = (r ^ (r >> 30)) * 0xBF58476D1CE4E5B9UL;
            r = (r ^ (r >> 27)) * 0x94D049BB133111EBUL;
            return r ^ (r >> 31);
        }

        ulong Next()
        {
            ulong x = s0, y = s1;
            s0 = y;
            x ^= x << 23;
            s1 = x ^ y ^ (x >> 17) ^ (y >> 26);
            return s1 + y;
        }

        /// <summary>Uniform float in [0,1).</summary>
        public float Value() => (Next() >> 40) / (float)(1UL << 24);
        public float Range(float min, float max) => min + (max - min) * Value();
        public int Range(int min, int maxExclusive) => maxExclusive <= min ? min : min + (int)(Value() * (maxExclusive - min));
        public bool Chance(float p) => Value() < p;

        /// <summary>Approximately normal (mean 0, sd 1).</summary>
        public float Gaussian()
        {
            float u1 = Math.Max(1e-6f, Value()), u2 = Value();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        public Vec2 InCircle(float radius)
        {
            float a = Value() * 6.2831853f, r = radius * (float)Math.Sqrt(Value());
            return new Vec2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
        }

        public void Write(System.IO.BinaryWriter w) { w.Write(s0); w.Write(s1); }
        public void Read(System.IO.BinaryReader r) { s0 = r.ReadUInt64(); s1 = r.ReadUInt64(); }

        public T Pick<T>(System.Collections.Generic.IList<T> list) => list[Range(0, list.Count)];
    }

    /// <summary>Seeded value noise with fractal octaves, for terrain and moisture.</summary>
    public class Noise
    {
        readonly int[] perm = new int[512];

        public Noise(int seed)
        {
            var r = new Rng(seed);
            int[] p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;
            for (int i = 255; i > 0; i--) { int j = r.Range(0, i + 1); int t = p[i]; p[i] = p[j]; p[j] = t; }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
        }

        float Hash(int x, int y) => perm[(perm[x & 255] + y) & 511] / 255f;

        static float Smooth(float t) => t * t * (3f - 2f * t);

        public float Value(float x, float y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            float u = Smooth(xf), v = Smooth(yf);
            return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
        }

        /// <summary>Fractal sum in roughly [0,1].</summary>
        public float Fbm(float x, float y, int octaves)
        {
            float sum = 0, amp = 0.5f, norm = 0, f = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * f, y * f) * amp;
                norm += amp;
                amp *= 0.5f;
                f *= 2.03f;
            }
            return sum / norm;
        }
    }

    public static class MathUtil
    {
        public static float Clamp01(float v) => v < 0 ? 0 : (v > 1 ? 1 : v);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Math.Abs(b - a) < 1e-6f ? 0 : Clamp01((v - a) / (b - a));
    }
}
