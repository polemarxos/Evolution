using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Rivers and the night: a grey heron standing still in the shallows (it strikes now and then, and is gone
    /// when someone comes near), otters swimming and diving along a river, fish leaping out of rivers and ponds, and on
    /// warm summer nights fireflies blinking over the banks.</summary>
    public partial class PondLife
    {
        Mesh heronMesh, otterMesh, fishMesh, flyQuad;
        Material flyMat;
        readonly List<Matrix4x4> herons = new List<Matrix4x4>(), otters = new List<Matrix4x4>(), fishes = new List<Matrix4x4>();

        class Heron { public Vector3 pos; public float yaw, strikeUntil, nextStrike, goneUntil; public bool placed; }
        class Otter { public float idx, dir = 1f, diveUntil, nextDive, goneUntil; public bool placed; }
        class Leap { public Vector3 from, to; public float t0; }
        readonly Dictionary<int, Heron> riverHerons = new Dictionary<int, Heron>();
        readonly Dictionary<int, Otter> riverOtters = new Dictionary<int, Otter>();
        readonly Dictionary<int, float> riverLeapAt = new Dictionary<int, float>();
        readonly List<Leap> leaps = new List<Leap>();
        readonly Vector3[] flies = new Vector3[40]; readonly Vector3[] flyVel = new Vector3[40]; readonly float[] flyPh = new float[40];
        bool fliesOut;

        public static int HeronsShown, OttersShown, Leaps, FirefliesLit;
        public static Vector3 FirstHeron, FirstOtter;      // for the visual test

        bool Scared(Vector3 at, Vector3 cp, float personR, float camR)
        {
            if (!Test && (at - cp).sqrMagnitude < camR * camR) return true;
            foreach (var p in EvolutionGame.Instance.Sim.AliveNow) { var pp = WorldView.ToWorld(world, p.pos); if ((pp - at).sqrMagnitude < personR * personR) return true; }
            return false;
        }

        // ------------------------------------------------------------ rivers

        void Rivers(Vector3 cp, float dt, bool paused, float h, float day, bool frozen)
        {
            var c2 = new Vec2(cp.x, cp.z);
            for (int r = 0; r < world.rivers.Count; r++)
            {
                var rv = world.rivers[r];
                int near = -1; float bd = float.MaxValue;
                for (int i = 0; i < rv.path.Count; i += 2) { float d = Vec2.SqrDist(rv.path[i], c2); if (d < bd) { bd = d; near = i; } }
                if (near < 0 || bd > 130f * 130f || cp.y - world.HeightAt(c2) > 80f) { riverHerons.Remove(r); riverOtters.Remove(r); continue; }
                if (frozen) continue;
                // the heron
                if (!riverHerons.TryGetValue(r, out var he)) { he = new Heron(); riverHerons[r] = he; }
                if (!he.placed) PlaceRiverHeron(rv, near, he);
                DrawHeron(he, cp, paused);
                // the otter, at dawn and dusk (and some days in the daytime)
                bool otterTime = Test || h < 8f && h > 4.5f || h > 17.5f && h < 21.5f || (world.Day + r) % 3 == 0 && h > 8f && h < 17.5f;
                if (otterTime) { if (!riverOtters.TryGetValue(r, out var ot)) { ot = new Otter(); riverOtters[r] = ot; } OtterSwim(rv, near, ot, cp, dt, paused); }
                // a fish leaping now and then
                if (!paused && bd < 70f * 70f)
                {
                    riverLeapAt.TryGetValue(r, out float next);
                    MaybeLeap(ref next, () =>
                    {
                        int j = Mathf.Clamp(near + rnd.Next(-6, 7), 1, rv.path.Count - 2);
                        Vec2 dir = (rv.path[j + 1] - rv.path[j - 1]).Normalized, side = new Vec2(dir.y, -dir.x);
                        Vec2 q = rv.path[j] + side * (((float)rnd.NextDouble() * 2f - 1f) * rv.width[j] * 0.35f);
                        return new Vector3(q.x, rv.level[j], q.y);
                    }, cp, h);
                    riverLeapAt[r] = next;
                }
            }
            // the leaps in the air
            for (int i = leaps.Count - 1; i >= 0; i--)
            {
                var lp = leaps[i];
                float k = (Time.time - lp.t0) / 0.7f;
                if (k >= 1f)
                {
                    EvolutionGame.Instance.Creatures.RingAt(lp.to + Vector3.up * 0.03f, 0.9f);
                    if ((lp.to - cp).sqrMagnitude < 45f * 45f) AudioManager.Instance?.PlaySynthAt(SfxSynth.Plip(1), lp.to, 0.35f, 0.85f + (float)rnd.NextDouble() * 0.2f, 45f);
                    leaps.RemoveAt(i); continue;
                }
                Vector3 at = Vector3.Lerp(lp.from, lp.to, k) + Vector3.up * (4f * 0.38f * k * (1f - k));
                Vector3 flat = lp.to - lp.from; flat.y = 0f;
                float pitch = Mathf.Lerp(-55f, 55f, k);
                fishes.Add(Matrix4x4.TRS(at, Quaternion.LookRotation(flat.normalized) * Quaternion.Euler(pitch, 0f, 0f), Vector3.one));
            }
        }

        /// <summary>Every few seconds near open water a fish may come out in a short arc (more often at dusk and dawn).</summary>
        void MaybeLeap(ref float next, System.Func<Vector3> spot, Vector3 cp, float h)
        {
            if (Time.time < next) return;
            bool dusk = h > 5f && h < 8f || h > 18f && h < 21.5f;
            next = Time.time + (dusk || Test ? 3f : 9f) + (float)rnd.NextDouble() * (dusk || Test ? 6f : 20f);
            if (!Test && (h < 4.5f || h > 22f)) return;
            Vector3 from = spot();
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            var to = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.6f + (float)rnd.NextDouble() * 0.5f);
            EvolutionGame.Instance.Creatures.RingAt(from + Vector3.up * 0.03f, 0.7f);
            leaps.Add(new Leap { from = from, to = to, t0 = Time.time });
            Leaps++;
        }

        void PlaceRiverHeron(World.River rv, int near, Heron he)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                int j = Mathf.Clamp(near + rnd.Next(-25, 26), 1, rv.path.Count - 2);
                Vec2 dir = (rv.path[j + 1] - rv.path[j - 1]).Normalized, side = new Vec2(dir.y, -dir.x) * (rnd.NextDouble() < 0.5 ? 1f : -1f);
                float half = rv.width[j] * 0.5f + 1.5f;
                for (float s = 0.2f; s < half; s += 0.3f)
                {
                    Vec2 q = rv.path[j] + side * (half - s);
                    float depth = rv.level[j] - world.HeightAt(q);
                    if (depth > 0.08f && depth < 0.35f)
                    {
                        he.pos = new Vector3(q.x, world.HeightAt(q), q.y);
                        Vec2 look = side * -0.6f + dir * (((float)rnd.NextDouble() * 2f - 1f));
                        he.yaw = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
                        he.placed = true; he.nextStrike = Time.time + 5f + (float)rnd.NextDouble() * 15f;
                        return;
                    }
                }
            }
        }

        void PondHeron(Pond pond, Vector3 cp, bool paused)
        {
            if (pond.heron == null)
            {
                pond.heron = new Heron();
                if (((int)(pond.c.x * 3 + pond.c.y)) % 2 != 0 && !Test) return;      // not every pond has one
                var wv = EvolutionGame.Instance.WorldView;
                for (int k = 0; k < 30; k++)
                {
                    var q = pond.c + new Vec2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * pond.r * 1.1f;
                    float depth = pond.level - world.HeightAt(q);
                    if (depth > 0.08f && depth < 0.35f && wv.FreshWaterAt(q))
                    {
                        pond.heron.pos = new Vector3(q.x, world.HeightAt(q), q.y);
                        Vec2 look = pond.c - q; pond.heron.yaw = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg + (float)rnd.NextDouble() * 60f - 30f;
                        pond.heron.placed = true; pond.heron.nextStrike = Time.time + 5f + (float)rnd.NextDouble() * 15f;
                        break;
                    }
                }
            }
            if (pond.heron.placed) DrawHeron(pond.heron, cp, paused);
        }

        void DrawHeron(Heron he, Vector3 cp, bool paused)
        {
            if (!he.placed || Time.time < he.goneUntil) return;
            if (!paused && Scared(he.pos, cp, 25f, 12f)) { he.goneUntil = Time.time + 150f; he.placed = false; return; }      // off it flaps
            if (!paused && Time.time > he.nextStrike) { he.strikeUntil = Time.time + 0.45f; he.nextStrike = Time.time + 8f + (float)rnd.NextDouble() * 25f; if (rnd.NextDouble() < 0.4) EvolutionGame.Instance.Creatures.RingAt(he.pos + Quaternion.Euler(0f, he.yaw, 0f) * Vector3.forward * 0.45f + Vector3.up * 0.25f, 0.6f); }
            float strike = Time.time < he.strikeUntil ? 28f : 0f;
            herons.Add(Matrix4x4.TRS(he.pos, Quaternion.Euler(0f, he.yaw, 0f) * Quaternion.Euler(strike, 0f, 0f), Vector3.one));
            if (HeronsShown == 0) FirstHeron = he.pos;
            HeronsShown++;
        }

        void OtterSwim(World.River rv, int near, Otter ot, Vector3 cp, float dt, bool paused)
        {
            if (!ot.placed) { ot.idx = Mathf.Clamp(near + (Test ? rnd.Next(0, 3) : rnd.Next(-20, 21)), 1, rv.path.Count - 2); ot.dir = rnd.NextDouble() < 0.5 ? 1f : -1f; ot.placed = true; ot.nextDive = Time.time + 4f; }
            if (Time.time < ot.goneUntil) return;
            int i = Mathf.Clamp((int)ot.idx, 1, rv.path.Count - 2);
            Vec2 dir = (rv.path[i + 1] - rv.path[i - 1]).Normalized, side = new Vec2(dir.y, -dir.x);
            float seg = Mathf.Max(0.5f, Vec2.Dist(rv.path[i + 1], rv.path[i]));
            if (!paused)
            {
                ot.idx += ot.dir * 0.9f * dt / seg;
                if (ot.idx < near - 40 || ot.idx > near + 40 || ot.idx < 1 || ot.idx > rv.path.Count - 2) ot.dir = -ot.dir;
                if (Time.time > ot.nextDive) { ot.diveUntil = Time.time + 1.5f + (float)rnd.NextDouble() * 2f; ot.nextDive = ot.diveUntil + 4f + (float)rnd.NextDouble() * 8f; }
            }
            float fr = ot.idx - i;
            Vec2 q = rv.path[i] + (rv.path[i + 1] - rv.path[i]) * Mathf.Clamp01(fr) + side * (Mathf.Sin(Time.time * 0.3f + i) * rv.width[i] * 0.25f);
            Vector3 at = new Vector3(q.x, rv.level[i] - 0.04f, q.y);
            if (!paused && Scared(at, cp, 15f, 6f)) { ot.goneUntil = Time.time + 90f; ot.placed = false; EvolutionGame.Instance.Creatures.RingAt(at + Vector3.up * 0.07f, 1.1f); return; }
            if (Time.time < ot.diveUntil) return;      // under water
            float bob = Mathf.Sin(Time.time * 2.2f) * 0.012f;
            float yaw = Mathf.Atan2(dir.x * ot.dir, dir.y * ot.dir) * Mathf.Rad2Deg;
            otters.Add(Matrix4x4.TRS(at + Vector3.up * bob, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
            if (OttersShown == 0) FirstOtter = at;
            OttersShown++;
        }

        // ------------------------------------------------------------ weather on the water

        ParticleSystem mist; bool mistWarmed;
        public static bool TestMist, TestRainRings;
        public static int RainRings;

        /// <summary>The water surface at a point: a pond's level, a river's, or NaN on dry land.</summary>
        float SurfaceAt(Vec2 q)
        {
            var wv = EvolutionGame.Instance.WorldView;
            if (!wv.UnderWater(q.x, q.y)) return float.NaN;
            float rl = world.RiverLevelAt(q);
            if (!float.IsNaN(rl)) return rl;
            return wv.WaterLevelAt(q);
        }

        /// <summary>Rain falling on ponds and rivers near the camera: rings everywhere on the water. On still, cool
        /// mornings mist lies on the water and drifts slowly off it with the air.</summary>
        void WeatherOnWater(Vector3 cp, float dt, float h)
        {
            var c2 = new Vec2(cp.x, cp.z);
            float temp = world.TemperatureAt(c2);
            bool rain = world.raining && temp > 0.5f || TestRainRings;
            if (rain && cp.y - world.HeightAt(c2) < 30f)
            {
                int n = Mathf.Min(40, Mathf.CeilToInt(dt * (world.storm ? 60f : 35f)));
                for (int i = 0; i < n; i++)
                {
                    var q = c2 + new Vec2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * 22f;
                    float lv = SurfaceAt(q);
                    if (float.IsNaN(lv)) continue;
                    EvolutionGame.Instance.Creatures.RingAt(new Vector3(q.x, lv + 0.03f, q.y), 0.35f + (float)rnd.NextDouble() * 0.25f);
                    RainRings++;
                }
            }
            // morning mist on the water
            float morning = Mathf.Clamp01(1f - Mathf.Abs(h - 6.5f) / 3f);
            float misty = TestMist ? 1f : morning * Mathf.Clamp01((15f - temp) / 8f) * Mathf.Clamp01((0.4f - world.wind) * 4f) * (world.raining ? 0f : 1f) * (world.pondIce > 0.6f ? 0.3f : 1f);
            if (misty < 0.05f || cp.y - world.HeightAt(c2) > 120f) { if (mist != null && mist.isPlaying) mist.Stop(); return; }
            if (mist == null)
            {
                mist = new GameObject("Water mist").AddComponent<ParticleSystem>();
                mist.transform.SetParent(transform);
                var m = mist.main; m.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(4f, 8f);
                m.startColor = new Color(0.86f, 0.88f, 0.9f, 0.16f); m.maxParticles = 600; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var e = mist.emission; e.enabled = false;
                var sz = mist.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.4f));
                var col = mist.colorOverLifetime; col.enabled = true;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                var r = mist.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.SmokeParticleMaterial; r.sortMode = ParticleSystemSortMode.Distance;
                mist.Play();
            }
            if (!mist.isPlaying) mist.Play();
            bool warm = TestMist && !mistWarmed;      // the test shows a morning that has been misty for a while
            int want = warm ? 260 : Mathf.CeilToInt(dt * 18f * misty);
            for (int i = 0, tries = 0; i < want && tries < want * 12; tries++)
            {
                var q = c2 + new Vec2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * 70f;
                float lv = SurfaceAt(q);
                if (float.IsNaN(lv)) continue;
                i++;
                var ep = new ParticleSystem.EmitParams { position = new Vector3(q.x, lv + 0.3f + (float)rnd.NextDouble() * 0.9f, q.y), velocity = new Vector3(Mathf.Cos(world.windDir), 0.02f, Mathf.Sin(world.windDir)) * (0.15f + world.wind * 0.6f), applyShapeToPosition = false };
                mist.Emit(ep, 1);
            }
            if (warm) { mist.Simulate(5f, true, false, false); mist.Play(); mistWarmed = true; }
            if (!TestMist) mistWarmed = false;
        }

        // ------------------------------------------------------------ fireflies

        void Fireflies(Vector3 cp, float dt, float h, float day)
        {
            var c2 = new Vec2(cp.x, cp.z);
            bool season = day > 70f && day < 190f && (h > 21.3f || h < 2.5f) && !world.raining && world.TemperatureAt(c2) > 12f;
            bool waterNear = false;
            foreach (var pd in world.ponds) if (Vec2.Dist(pd.center, c2) - pd.radius < 60f) { waterNear = true; break; }
            if (!waterNear) foreach (var rv in world.rivers) { for (int i = 0; i < rv.path.Count; i += 4) if (Vec2.SqrDist(rv.path[i], c2) < 60f * 60f) { waterNear = true; break; } if (waterNear) break; }
            if (!(season || Test && TestFireflies) || !waterNear || cp.y - world.HeightAt(c2) > 30f) { fliesOut = false; return; }
            if (flyMat == null) { flyMat = CityView.Glow(new Color(0.75f, 1f, 0.25f) * 7f); }
            for (int i = 0; i < flies.Length; i++)
            {
                if (!fliesOut || (new Vector2(flies[i].x - cp.x, flies[i].z - cp.z)).sqrMagnitude > 30f * 30f)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = TestFireflies ? 2f + (float)rnd.NextDouble() * 8f : 2f + (float)rnd.NextDouble() * 24f;
                        var q = c2 + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                        if (world.IsWaterAt(q)) continue;
                        flies[i] = new Vector3(q.x, world.HeightAt(q) + 0.3f + (float)rnd.NextDouble() * 1.6f, q.y);
                        flyPh[i] = (float)rnd.NextDouble() * 10f;
                        break;
                    }
                }
                flyVel[i] = Vector3.Lerp(flyVel[i], new Vector3((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 0.8f - 0.4f, (float)rnd.NextDouble() * 2f - 1f) * 0.35f, dt);
                flies[i] += flyVel[i] * dt;
                float gy = world.HeightAt(new Vec2(flies[i].x, flies[i].z));
                flies[i].y = Mathf.Clamp(flies[i].y, gy + 0.2f, gy + 2.4f);
                // each one flashes for a moment every few seconds
                float period = 2.2f + (i % 5) * 0.6f;
                float ph = Mathf.Repeat(Time.time + flyPh[i], period) / period;
                float glow = TestFireflies ? 1f : Mathf.Clamp01(1f - Mathf.Abs(ph - 0.06f) / 0.06f);
                if (glow <= 0.01f || (flies[i] - cp).sqrMagnitude < 1.5f * 1.5f) continue;      // one right at the lens would bloom into a ball
                var rp = new RenderParams(flyMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(flies[i], Vector3.one) };
                Graphics.RenderMesh(rp, flyQuad, 0, Matrix4x4.TRS(flies[i], Quaternion.LookRotation(flies[i] - cp), Vector3.one * (0.05f + 0.04f * glow)));
                FirefliesLit++;
            }
            fliesOut = true;
        }

        public static bool TestFireflies;

        // ------------------------------------------------------------ meshes

        static Mesh Quad()
        {
            var m = new Mesh { name = "FlyQuad" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A grey heron standing in the water, feet at y = 0: long legs, grey body, white neck in an S, black
        /// crest stripe, long yellow bill. About 0.95 m tall.</summary>
        static Mesh HeronMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color grey = new Color(0.55f, 0.57f, 0.6f), dark = new Color(0.25f, 0.26f, 0.28f), white = new Color(0.86f, 0.86f, 0.84f), leg = new Color(0.45f, 0.4f, 0.3f), bill = new Color(0.85f, 0.7f, 0.25f), black = new Color(0.06f, 0.06f, 0.07f);
            for (int s = -1; s <= 1; s += 2) Ellipsoid(v, n, c, t, new Vector3(s * 0.04f, 0.28f, 0f), new Vector3(0.012f, 0.28f, 0.012f), u => leg, 5, 4);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.6f, -0.02f), new Vector3(0.1f, 0.11f, 0.22f), u => u.y > 0.3f ? grey : u.z < -0.6f ? dark : Color.Lerp(grey, white, 0.4f), 10, 7);
            // the folded wings' dark flight feathers along the sides
            for (int s = -1; s <= 1; s += 2) Ellipsoid(v, n, c, t, new Vector3(s * 0.085f, 0.61f, -0.08f), new Vector3(0.02f, 0.06f, 0.15f), u => dark, 6, 4);
            // neck: an S of small pieces
            Vector3[] neck = { new Vector3(0, 0.7f, 0.15f), new Vector3(0, 0.77f, 0.17f), new Vector3(0, 0.83f, 0.15f), new Vector3(0, 0.88f, 0.17f) };
            foreach (var p in neck) Ellipsoid(v, n, c, t, p, new Vector3(0.03f, 0.045f, 0.03f), u => u.z > 0.6f ? Color.Lerp(white, dark, 0.3f) : white, 7, 5);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.93f, 0.2f), new Vector3(0.03f, 0.03f, 0.045f), u => u.y > 0.6f && Mathf.Abs(u.x) > 0.3f ? black : white, 8, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.95f, 0.14f), new Vector3(0.006f, 0.008f, 0.06f), u => black, 5, 3);      // the crest plume
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.925f, 0.3f), new Vector3(0.008f, 0.01f, 0.075f), u => bill, 6, 4);
            return Build("Heron", v, n, c, t);
        }

        /// <summary>An otter swimming, the waterline at y = 0: only back, head and tail show.</summary>
        static Mesh OtterMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color brown = new Color(0.27f, 0.19f, 0.12f), pale = new Color(0.55f, 0.48f, 0.38f);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.0f, 0f), new Vector3(0.09f, 0.06f, 0.3f), u => brown, 10, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.04f, 0.3f), new Vector3(0.06f, 0.05f, 0.07f), u => u.y < -0.2f || u.z > 0.8f ? pale : brown, 8, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.0f, -0.38f), new Vector3(0.035f, 0.025f, 0.16f), u => brown, 6, 4);
            for (int s = -1; s <= 1; s += 2) Ellipsoid(v, n, c, t, new Vector3(s * 0.03f, 0.075f, 0.32f), Vector3.one * 0.008f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            return Build("Otter", v, n, c, t);
        }

        /// <summary>A trout-sized fish, nose along +z.</summary>
        static Mesh FishMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color back = new Color(0.3f, 0.34f, 0.28f), belly = new Color(0.85f, 0.85f, 0.8f);
            Ellipsoid(v, n, c, t, Vector3.zero, new Vector3(0.025f, 0.045f, 0.13f), u => u.y > 0.1f ? back : belly, 8, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0f, -0.15f), new Vector3(0.006f, 0.04f, 0.035f), u => back, 5, 4);
            return Build("Fish", v, n, c, t);
        }
    }
}
