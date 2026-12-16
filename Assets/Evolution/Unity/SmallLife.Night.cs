using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Animals of the night: bats hawking over water and clearings at dusk and before dawn, moths round the
    /// camp fires on warm nights, and a badger on its rounds through the dark.</summary>
    public partial class SmallLife
    {
        Material mothMat;
        Mesh batBody, batWingL, batWingR, moth, badger;
        readonly List<Matrix4x4> batBodies = new List<Matrix4x4>(), batWingsL = new List<Matrix4x4>(), batWingsR = new List<Matrix4x4>(), moths = new List<Matrix4x4>(), badgers = new List<Matrix4x4>();

        class Bat { public Vector3 pos, vel; public float phase, turnAt; }
        readonly List<Bat> colony = new List<Bat>();
        Vector3 batCentre; bool batsOut;

        class Moth { public Fire fire; public float radius, height, speed, phase, wob; }
        readonly List<Moth> mothsOut = new List<Moth>();
        float mothScan, mothClock;

        class Badger { public Vector3 pos; public float yaw, pause, fleeUntil; public bool placed; }
        readonly Badger brock = new Badger();

        public static bool TestNight;      // for the visual test: bats, moths and the badger out whatever the hour
        public static int BatsShown, MothsShown, BadgersShown;
        public static Vector3 FirstBat, FirstMoth, FirstBadger;

        bool Wet(float x, float z) { var wv = EvolutionGame.Instance.WorldView; return wv != null && wv.UnderWater(x, z); }
        float Surface(Vec2 q)
        {
            if (!Wet(q.x, q.y)) return float.NaN;
            float rl = world.RiverLevelAt(q);
            return float.IsNaN(rl) ? EvolutionGame.Instance.WorldView.WaterLevelAt(q) : rl;
        }

        void InitNight()
        {
            mothMat = new Material(mat) { name = "Moth" }; mothMat.SetColor("_Emission", new Color(0.32f, 0.2f, 0.1f));      // pale wings lit by the flames
            batBody = BatBodyMesh(); batWingL = BatWingMesh(-1); batWingR = BatWingMesh(1); moth = MothMesh(); badger = BadgerMesh();
        }

        void Night(Vector3 cp, float dt, bool paused, float h, float d, float temp)
        {
            BatsShown = MothsShown = BadgersShown = 0;
            bool dusk = (h > 18f && h < 20.5f) || (h > 4.3f && h < 6f);
            bool batTime = TestNight || (dusk && d > 80f && d < 285f && temp > 8f && !world.raining && world.wind < 0.6f);
            if (batTime) Bats(cp, dt, paused); else batsOut = false;
            bool dark = h > 19.5f || h < 4.5f;
            bool mothTime = TestNight || (dark && d > 90f && d < 260f && temp > 10f && !world.raining);
            if (mothTime) Moths(cp, dt, paused); else mothsOut.Clear();
            bool badgerTime = TestNight || ((h > 20.5f || h < 4f) && d > 60f && d < 300f && temp > 2f && world.snow < 0.5f);
            if (badgerTime) BadgerRounds(cp, dt, paused); else brock.placed = false;
            Draw(batBody, batBodies); Draw(batWingL, batWingsL); Draw(batWingR, batWingsR); DrawMoths(); Draw(badger, badgers);
        }

        // ------------------------------------------------------------ bats

        void Bats(Vector3 cp, float dt, bool paused)
        {
            if (!batsOut || (new Vector2(batCentre.x - cp.x, batCentre.z - cp.z)).sqrMagnitude > 50f * 50f)
            {
                colony.Clear(); batsOut = false;
                // over open water if there is some near, else over a clearing
                for (int k = 0; k < 40 && !batsOut; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 6f + (float)rnd.NextDouble() * 30f;
                    var q = new Vec2(cp.x + Mathf.Cos(a) * r, cp.z + Mathf.Sin(a) * r);
                    if (!Wet(q.x, q.y) && k < 30) continue;
                    if (world.IsWaterAt(q) && world.BiomeAt(q) != Biome.Pond && !Wet(q.x, q.y)) continue;     // not out over the sea
                    batCentre = GroundAt(q, 0f); batsOut = true;
                }
                if (!batsOut) return;
                int n = 3 + rnd.Next(4);
                for (int i = 0; i < n; i++)
                    colony.Add(new Bat { pos = batCentre + new Vector3(((float)rnd.NextDouble() - 0.5f) * 10f, 2f + (float)rnd.NextDouble() * 4f, ((float)rnd.NextDouble() - 0.5f) * 10f), vel = Random.insideUnitSphere * 4f, phase = (float)rnd.NextDouble() * 10f });
            }
            foreach (var b in colony)
            {
                if (!paused)
                {
                    // jinking flight: sudden turns after insects, pulled back over the hunting ground, 1.5-6 m up
                    if (Time.time > b.turnAt)
                    {
                        b.turnAt = Time.time + 0.25f + (float)rnd.NextDouble() * 0.9f;
                        Vector3 home = batCentre + Vector3.up * 3.5f - b.pos;
                        b.vel = (Quaternion.Euler(0f, ((float)rnd.NextDouble() - 0.5f) * 160f, 0f) * b.vel).normalized * (4f + (float)rnd.NextDouble() * 3f) + home * 0.12f;
                        b.vel.y = Mathf.Clamp(b.vel.y + ((float)rnd.NextDouble() - 0.5f) * 2f, -1.5f, 1.5f);
                    }
                    b.pos += b.vel * dt;
                    float gy = world.HeightAt(new Vec2(b.pos.x, b.pos.z));
                    float sl = Surface(new Vec2(b.pos.x, b.pos.z));
                    float lv = float.IsNaN(sl) ? gy : Mathf.Max(gy, sl);
                    if (b.pos.y < lv + 1.2f) { b.pos.y = lv + 1.2f; b.vel.y = Mathf.Abs(b.vel.y) + 0.5f; }
                    if (b.pos.y > lv + 7f) b.vel.y = -Mathf.Abs(b.vel.y);
                }
                Vector3 fwd = b.vel.sqrMagnitude > 0.01f ? b.vel.normalized : Vector3.forward;
                var rot = Quaternion.LookRotation(new Vector3(fwd.x, fwd.y * 0.5f, fwd.z));
                var m = Matrix4x4.TRS(b.pos, rot, Vector3.one);
                batBodies.Add(m);
                float flap = Mathf.Sin(Time.time * 38f + b.phase) * 50f;      // quick, deep wingbeats
                batWingsL.Add(m * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, flap)));
                batWingsR.Add(m * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -flap)));
                if (BatsShown == 0) FirstBat = b.pos;
                BatsShown++;
            }
        }

        // ------------------------------------------------------------ moths at the fires

        void Moths(Vector3 cp, float dt, bool paused)
        {
            mothScan -= dt;
            if (mothScan <= 0f)
            {
                mothScan = 3f;
                var keep = new List<Moth>();
                foreach (var f in world.fires)
                {
                    if (!f.alive || f.kind != FireKind.Camp) continue;
                    if ((new Vector2(f.pos.x - cp.x, f.pos.y - cp.z)).sqrMagnitude > 40f * 40f) continue;
                    int have = 0;
                    foreach (var mo in mothsOut) if (mo.fire == f) { keep.Add(mo); have++; }
                    for (int i = have; i < 6; i++)
                        keep.Add(new Moth { fire = f, radius = 0.25f + (float)rnd.NextDouble() * 0.8f, height = 0.5f + (float)rnd.NextDouble() * 0.9f, speed = (1.5f + (float)rnd.NextDouble() * 2.5f) * (rnd.NextDouble() < 0.5 ? 1f : -1f), phase = (float)rnd.NextDouble() * 10f, wob = (float)rnd.NextDouble() * 10f });
                }
                mothsOut.Clear(); mothsOut.AddRange(keep);
            }
            if (!paused) mothClock += dt;
            float t = mothClock;
            foreach (var mo in mothsOut)
            {
                if (!mo.fire.alive) continue;
                var c = GroundAt(mo.fire.pos, 0f);
                // circling the flames, darting in and out, now and then dipping close
                float a = mo.phase + t * mo.speed;
                float r = mo.radius * (0.7f + 0.3f * Mathf.Sin(t * 2.3f + mo.wob)) + Mathf.Max(0f, Mathf.Sin(t * 0.7f + mo.wob)) * 0.4f;
                var p = c + new Vector3(Mathf.Cos(a) * r, mo.height + Mathf.Sin(t * 3.1f + mo.wob) * 0.25f + Mathf.PerlinNoise(t * 4f, mo.wob) * 0.2f, Mathf.Sin(a) * r);
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(mo.speed);
                float flap = ((int)(t * 40f + mo.wob * 7f) % 2 == 0) ? 1f : 0.35f;      // fluttering wings: a blur of two angles
                moths.Add(Matrix4x4.TRS(p, Quaternion.LookRotation(tangent), new Vector3(flap, 1f, 1f) * 1.4f));
                if (MothsShown == 0) FirstMoth = p;
                MothsShown++;
            }
        }

        void DrawMoths()
        {
            if (moths.Count == 0) return;
            var rp = new RenderParams(mothMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
            Graphics.RenderMeshInstanced(rp, moth, 0, moths);
            moths.Clear();
        }

        // ------------------------------------------------------------ badger

        void BadgerRounds(Vector3 cp, float dt, bool paused)
        {
            if (!brock.placed || (new Vector2(brock.pos.x - cp.x, brock.pos.z - cp.z)).sqrMagnitude > 60f * 60f)
            {
                for (int k = 0; k < 16; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = TestNight ? 4f + (float)rnd.NextDouble() * 3f : 12f + (float)rnd.NextDouble() * 30f;
                    var q = new Vec2(cp.x + Mathf.Cos(a) * r, cp.z + Mathf.Sin(a) * r);
                    var bi = world.BiomeAt(q);
                    if ((bi != Biome.Forest && bi != Biome.Grassland) || world.IsWaterAt(q) || Wet(q.x, q.y)) continue;
                    brock.pos = GroundAt(q, 0f); brock.yaw = (float)rnd.NextDouble() * 360f; brock.placed = true;
                    break;
                }
                if (!brock.placed) return;
            }
            if (!TestNight && (PersonNear(brock.pos, 7f) || (new Vector2(brock.pos.x - cp.x, brock.pos.z - cp.z)).sqrMagnitude < 3f * 3f)) brock.fleeUntil = Time.time + 6f;
            bool fleeing = Time.time < brock.fleeUntil;
            if (!paused)
            {
                brock.pause -= dt;
                if (fleeing || brock.pause <= 0f)
                {
                    if (fleeing)
                    {
                        // trundling off fast, away from the watcher
                        Vector3 away = brock.pos - cp; away.y = 0f;
                        if (away.sqrMagnitude > 0.01f) brock.yaw = Mathf.MoveTowardsAngle(brock.yaw, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg, dt * 200f);
                    }
                    var fwd = Quaternion.Euler(0f, brock.yaw, 0f) * Vector3.forward;
                    var n2 = new Vec2(brock.pos.x + fwd.x * (fleeing ? 1.6f : 0.45f) * dt, brock.pos.z + fwd.z * (fleeing ? 1.6f : 0.45f) * dt);
                    if (world.IsWaterAt(n2) || Wet(n2.x, n2.y)) brock.yaw += 140f; else brock.pos = GroundAt(n2, 0f);
                    if (!fleeing && rnd.NextDouble() < dt * 0.3) { brock.pause = 1f + (float)rnd.NextDouble() * 3f; brock.yaw += ((float)rnd.NextDouble() - 0.5f) * 70f; }
                }
            }
            // nose down snuffling for worms when it stops; a rolling gait when it walks
            float nose = brock.pause > 0f && !fleeing ? 6f + Mathf.Sin(Time.time * 10f) * 3f : 0f;
            float roll = brock.pause > 0f && !fleeing ? 0f : Mathf.Sin(Time.time * (fleeing ? 14f : 7f)) * 3f;
            badgers.Add(Matrix4x4.TRS(brock.pos, Quaternion.Euler(nose, brock.yaw, roll), Vector3.one));
            FirstBadger = brock.pos;
            BadgersShown++;
        }

        // ------------------------------------------------------------ meshes

        static Mesh BatBodyMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color fur = new Color(0.22f, 0.16f, 0.12f);
            PondLife.Ellipsoid(v, n, c, t, Vector3.zero, new Vector3(0.016f, 0.016f, 0.035f), u => fur, 7, 5);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.004f, 0.036f), Vector3.one * 0.011f, u => fur * 0.9f, 6, 4);
            for (int s = -1; s <= 1; s += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.006f, 0.014f, 0.04f), new Vector3(0.003f, 0.008f, 0.003f), u => fur * 0.7f, 4, 3);     // ears
            return PondLife.Build("BatBody", v, n, c, t);
        }

        /// <summary>One wing: a thin membrane between the long finger bones, scalloped at the trailing edge; both faces.</summary>
        static Mesh BatWingMesh(int side)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color skin = new Color(0.16f, 0.12f, 0.1f).linear;
            // the outline from the shoulder out to the wing tip and back along the scalloped edge to the hip
            Vector3[] ring = { new Vector3(0.012f, 0f, 0.025f), new Vector3(0.07f, 0.004f, 0.035f), new Vector3(0.14f, 0f, 0.01f), new Vector3(0.11f, 0f, -0.02f), new Vector3(0.08f, 0f, -0.012f), new Vector3(0.05f, 0f, -0.03f), new Vector3(0.012f, 0f, -0.025f) };
            var centre = new Vector3(0.05f, 0f, 0f);
            for (int face = 0; face < 2; face++)
            {
                int i0 = v.Count;
                v.Add(new Vector3(centre.x * side, centre.y, centre.z)); n.Add(face == 0 ? Vector3.up : Vector3.down); c.Add(skin);
                foreach (var r in ring) { v.Add(new Vector3(r.x * side, r.y, r.z)); n.Add(face == 0 ? Vector3.up : Vector3.down); c.Add(skin); }
                for (int k = 0; k < ring.Length - 1; k++)
                {
                    int a = i0 + 1 + k, b = i0 + 2 + k;
                    bool flip = (face == 0) == (side > 0);
                    if (flip) { t.Add(i0); t.Add(b); t.Add(a); } else { t.Add(i0); t.Add(a); t.Add(b); }
                }
            }
            return PondLife.Build(side < 0 ? "BatWingL" : "BatWingR", v, n, c, t);
        }

        static Mesh MothMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color body = new Color(0.62f, 0.56f, 0.46f);
            PondLife.Ellipsoid(v, n, c, t, Vector3.zero, new Vector3(0.004f, 0.004f, 0.011f), u => body, 5, 3);
            // pale wings as two flattened ellipsoids out to the sides (scaled in x for the flutter)
            for (int s = -1; s <= 1; s += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.012f, 0.002f, 0f), new Vector3(0.012f, 0.0012f, 0.009f), u => new Color(0.82f, 0.78f, 0.68f), 6, 3);
            return PondLife.Build("Moth", v, n, c, t);
        }

        static Mesh BadgerMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color grey = new Color(0.45f, 0.43f, 0.41f), black = new Color(0.06f, 0.06f, 0.06f), white = new Color(0.86f, 0.85f, 0.82f);
            // the low, wedge-shaped body, grizzled grey above and dark beneath
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.17f, 0f), new Vector3(0.16f, 0.12f, 0.33f), u => u.y < -0.35f ? black : grey * (0.88f + 0.24f * Mathf.PerlinNoise(u.x * 11f, u.z * 11f)), 12, 8);
            // the head: white with a black stripe over each eye from the nose back to the ears
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.15f, 0.36f), new Vector3(0.075f, 0.07f, 0.13f), u => Mathf.Abs(Mathf.Abs(u.x) - 0.45f) < 0.2f && u.y > -0.2f ? black : white, 10, 7);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.13f, 0.49f), Vector3.one * 0.016f, u => black, 5, 3);      // the nose
            for (int s = -1; s <= 1; s += 2)
            {
                PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.05f, 0.22f, 0.3f), new Vector3(0.016f, 0.014f, 0.01f), u => white, 5, 3);       // ears tipped white
                for (int f = -1; f <= 1; f += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.1f, 0.05f, f * 0.2f), new Vector3(0.04f, 0.06f, 0.05f), u => black, 6, 4);     // short black legs
            }
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.2f, -0.33f), new Vector3(0.035f, 0.03f, 0.06f), u => grey * 1.1f, 6, 4);      // stubby tail
            return PondLife.Build("Badger", v, n, c, t);
        }
    }
}
