using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Flocks of birds in the sky: gulls wheeling over the shore, crows and starlings over the land. They fly at real
    /// speed whatever the game speed, flap to climb and glide to turn, keep near where the camera looks, and land for the
    /// night and in storms. Drawn with a handful of instanced meshes (wings up, level, down).
    /// </summary>
    public class Birds : MonoBehaviour
    {
        enum Kind { Gull, Crow, Starling, Eagle, Goose, Butterfly, Dragonfly, Robin, Tit }

        /// <summary>For the visual test: the next eagle stoops now. Stoops counts frames spent diving.</summary>
        public static bool TestStoop; public static int Stoops; public static Vector3 StoopAt;
        class Bird { public Vector3 pos, vel, ground; public float phase, flapUntil, offset, height, yaw, peck, hopAt, stoopAt = -1f, nextStoop; public Vector3 stoopTo; public bool down; }

        class Flock
        {
            public Kind kind;
            public Vector3 anchor;
            public float radius, altitude, speed, nextMove, orbitSpeed;
            /// <summary>0 in the air, 1 coming down to land, 2 on the ground.</summary>
            public int state; public float stateUntil, nextLand, alarmCheck; public bool alarmed; public Vector3 landSpot;
            public readonly List<Bird> birds = new List<Bird>();
        }

        World world;
        readonly List<Flock> flocks = new List<Flock>();
        Mesh[][] meshes;                         // [kind][frame]: wings up, level, down
        Material mat;
        MaterialPropertyBlock props;
        readonly List<Matrix4x4>[] batch = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        System.Random rnd = new System.Random(1);

        /// <summary>How many birds are flying now (for the sound of wings and calls).</summary>
        public static int Flying { get; private set; }
        public static Vector3 NearestFlock { get; private set; }
        /// <summary>Nearest gull and crow (in the air or on the ground) and how far, for their calls; far away if none.</summary>
        public static Vector3 NearestGull { get; private set; }
        public static Vector3 NearestCrow { get; private set; }

        public void Init(World w)
        {
            world = w;
            rnd = new System.Random(w.seed);
            meshes = new Mesh[9][];
            meshes[(int)Kind.Gull] = BuildFrames(0.62f, 0.16f, new Color(0.92f, 0.93f, 0.95f), new Color(0.62f, 0.66f, 0.7f), new Color(0.12f, 0.12f, 0.13f));
            meshes[(int)Kind.Crow] = BuildFrames(0.46f, 0.15f, new Color(0.08f, 0.08f, 0.09f), new Color(0.06f, 0.06f, 0.07f), new Color(0.04f, 0.04f, 0.05f));
            meshes[(int)Kind.Starling] = BuildFrames(0.19f, 0.07f, new Color(0.16f, 0.14f, 0.15f), new Color(0.12f, 0.11f, 0.12f), new Color(0.1f, 0.09f, 0.1f));
            meshes[(int)Kind.Butterfly] = BuildFrames(0.035f, 0.008f, new Color(0.15f, 0.1f, 0.05f), new Color(0.95f, 0.55f, 0.12f), new Color(0.1f, 0.08f, 0.06f));
            meshes[(int)Kind.Dragonfly] = BuildFrames(0.045f, 0.022f, new Color(0.12f, 0.38f, 0.48f).linear, new Color(0.72f, 0.78f, 0.8f).linear, new Color(0.05f, 0.08f, 0.1f).linear);
            meshes[(int)Kind.Robin] = BuildFrames(0.11f, 0.05f, new Color(0.42f, 0.33f, 0.24f).linear, new Color(0.38f, 0.3f, 0.21f).linear, new Color(0.85f, 0.42f, 0.18f).linear);
            meshes[(int)Kind.Tit] = BuildFrames(0.1f, 0.045f, new Color(0.62f, 0.62f, 0.2f).linear, new Color(0.3f, 0.42f, 0.42f).linear, new Color(0.08f, 0.08f, 0.09f).linear);
            meshes[(int)Kind.Goose] = BuildFrames(0.8f, 0.26f, new Color(0.45f, 0.42f, 0.38f), new Color(0.38f, 0.35f, 0.32f), new Color(0.1f, 0.1f, 0.1f));
            meshes[(int)Kind.Eagle] = BuildFrames(1.05f, 0.3f, new Color(0.3f, 0.22f, 0.14f), new Color(0.24f, 0.17f, 0.1f), new Color(0.08f, 0.07f, 0.06f));
            mat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "Birds" };
            mat.SetFloat("_UseVertexColor", 1f);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Glossiness", 0.15f);
            props = new MaterialPropertyBlock();
            props.SetFloat("_InstAmbient", 1f);
            MakeFlock(Kind.Gull, 14); MakeFlock(Kind.Gull, 8);
            MakeFlock(Kind.Crow, 9); MakeFlock(Kind.Starling, 60);
            MakeFlock(Kind.Eagle, 1); MakeFlock(Kind.Eagle, 2);
        }

        void MakeFlock(Kind k, int n)
        {
            var f = new Flock
            {
                kind = k,
                radius = k == Kind.Starling ? 30f : k == Kind.Gull ? 55f : k == Kind.Eagle ? 110f : 40f,
                altitude = k == Kind.Starling ? 22f : k == Kind.Gull ? 30f : k == Kind.Eagle ? 75f : 26f,
                speed = k == Kind.Gull ? 9f : k == Kind.Crow ? 10f : k == Kind.Eagle ? 11f : 13f,
                orbitSpeed = k == Kind.Starling ? 0.35f : k == Kind.Eagle ? 0.08f : 0.12f
            };
            for (int i = 0; i < n; i++)
                f.birds.Add(new Bird { phase = (float)rnd.NextDouble() * 6.28f, offset = (float)rnd.NextDouble() * 6.28f, height = (float)rnd.NextDouble() * 2f - 1f });
            flocks.Add(f);
        }

        /// <summary>A bird: a spindle body and two wings in three poses. Two-sided so it looks right from below.</summary>
        static Mesh[] BuildFrames(float halfSpan, float bodyLen, Color body, Color wing, Color tip)
        {
            var frames = new Mesh[4];
            float[] angles = { 38f, 4f, -30f, -78f };
            for (int f = 0; f < 4; f++)
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                void Tri(Vector3 a, Vector3 b, Vector3 d, Color ca, Color cb, Color cd)
                {
                    // both sides, each with its own vertices: shared ones would get normals that cancel out (NaN)
                    int i = v.Count; v.Add(a); v.Add(b); v.Add(d); c.Add(ca); c.Add(cb); c.Add(cd);
                    t.Add(i); t.Add(i + 1); t.Add(i + 2);
                    int j = v.Count; v.Add(a); v.Add(b); v.Add(d); c.Add(ca); c.Add(cb); c.Add(cd);
                    t.Add(j); t.Add(j + 2); t.Add(j + 1);
                }
                float L = bodyLen * 2.6f, w = bodyLen * 0.42f;
                Vector3 nose = new Vector3(0, 0, L * 0.55f), tail = new Vector3(0, 0, -L * 0.5f);
                Vector3 l = new Vector3(-w, 0, 0), r = new Vector3(w, 0, 0), up = new Vector3(0, w * 0.8f, 0), dn = new Vector3(0, -w * 0.7f, 0);
                Tri(nose, r, up, body, body, body); Tri(nose, up, l, body, body, body); Tri(nose, dn, r, body, body, body); Tri(nose, l, dn, body, body, body);
                Tri(tail, up, r, body, body, body); Tri(tail, l, up, body, body, body); Tri(tail, r, dn, body, body, body); Tri(tail, dn, l, body, body, body);
                // tail fan
                Tri(tail, tail + new Vector3(-w * 1.6f, 0, -L * 0.35f), tail + new Vector3(w * 1.6f, 0, -L * 0.35f), body, wing, wing);
                float span = f == 3 ? halfSpan * 0.16f : halfSpan;
                if (f == 3)
                {
                    // standing: a raised head and two thin legs
                    Vector3 hb = nose + new Vector3(0, w * 0.9f, -L * 0.05f), hn = nose + new Vector3(0, w * 1.1f, L * 0.18f);
                    Tri(nose, hb + new Vector3(w * 0.5f, 0, 0), hn, body, body, tip); Tri(nose, hn, hb - new Vector3(w * 0.5f, 0, 0), body, tip, body);
                    Tri(hb - new Vector3(w * 0.5f, 0, 0), hn, hb + new Vector3(w * 0.5f, 0, 0), body, tip, body);
                    for (int lg = -1; lg <= 1; lg += 2)
                    {
                        Vector3 top = new Vector3(lg * w * 0.35f, -w * 0.5f, 0), foot = new Vector3(lg * w * 0.4f, -w * 0.5f - bodyLen * 0.55f, L * 0.05f);
                        Tri(top, foot, top + new Vector3(0, 0, L * 0.06f), tip, tip, tip);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float a = angles[f] * Mathf.Deg2Rad;
                    Vector3 root0 = new Vector3(side * w * 0.6f, 0, L * 0.18f), root1 = new Vector3(side * w * 0.6f, 0, -L * 0.15f);
                    Vector3 dir = new Vector3(side * Mathf.Cos(a), Mathf.Sin(a), 0);
                    Vector3 mid0 = root0 + dir * span * 0.5f + new Vector3(0, 0, L * 0.02f), mid1 = root1 + dir * span * 0.5f;
                    // the hand bends a little further than the arm, and sweeps back
                    float a2 = (angles[f] * 1.4f) * Mathf.Deg2Rad;
                    Vector3 dir2 = new Vector3(side * Mathf.Cos(a2), Mathf.Sin(a2), 0);
                    Vector3 tipP = mid0 + dir2 * span * 0.5f + new Vector3(0, 0, -L * 0.25f);
                    Tri(root0, mid0, root1, wing, wing, wing); Tri(root1, mid0, mid1, wing, wing, wing);
                    Tri(mid0, tipP, mid1, wing, tip, wing);
                }
                var m = new Mesh { name = "Bird" + f };
                m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
                // flat normals per triangle, set by hand (never NaN, even for slivers)
                var nn = new Vector3[v.Count];
                for (int k = 0; k < t.Count; k += 3)
                {
                    Vector3 fn = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
                    fn = fn.sqrMagnitude > 1e-12f ? fn.normalized : Vector3.up;
                    nn[t[k]] = fn; nn[t[k + 1]] = fn; nn[t[k + 2]] = fn;
                }
                m.normals = nn;
                m.RecalculateBounds();
                frames[f] = m;
            }
            return frames;
        }

        Vector3 PickAnchor(Flock f, Vector3 around)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 80f + (float)rnd.NextDouble() * 420f;
                var q = new Vec2(around.x + Mathf.Cos(a) * d, around.z + Mathf.Sin(a) * d);
                if (q.x < 50 || q.y < 50 || q.x > World.Size - 50 || q.y > World.Size - 50) continue;
                bool water = world.IsWaterAt(q);
                var b = world.BiomeAt(q);
                bool ok = f.kind == Kind.Gull ? (water || b == Biome.Beach) && NearLand(q)
                        : f.kind == Kind.Crow ? !water && (b == Biome.Grassland || b == Biome.Forest || b == Biome.Hills)
                        : f.kind == Kind.Eagle ? !water && (b == Biome.Hills || b == Biome.Mountain)
                        : !water && b != Biome.Beach;
                if (!ok && tries < 30) continue;
                return new Vector3(q.x, Mathf.Max(world.HeightAt(q), World.SeaLevel), q.y);
            }
            return around;
        }

        bool NearLand(Vec2 q)
        {
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; if (!world.IsWaterAt(q + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * 120f)) return true; }
            return false;
        }

        void Update()
        {
            if (world == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            bool grounded = world.IsDark || world.storm;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (EvolutionGame.Instance != null && EvolutionGame.Instance.CurrentSpeed() <= 0f) dt = 0f;     // paused
            Vector3 camPos = cam.transform.position;
            foreach (var bl in batch) bl.Clear();
            int flying = 0; float nearest = float.MaxValue; Vector3 nearestPos = default;
            foreach (var f in flocks)
            {
                // keep the flocks where someone can see them; move on now and then
                bool far = new Vector2(f.anchor.x - camPos.x, f.anchor.z - camPos.z).sqrMagnitude > 900f * 900f;
                if (f.anchor == default || far || Time.time > f.nextMove)
                {
                    bool first = f.anchor == default || far;
                    f.anchor = PickAnchor(f, first ? camPos : f.anchor);
                    f.nextMove = Time.time + 40f + (float)rnd.NextDouble() * 70f;
                    if (first)
                        foreach (var b in f.birds)
                            b.pos = f.anchor + new Vector3(Mathf.Cos(b.offset) * f.radius, f.altitude + b.height * 4f, Mathf.Sin(b.offset) * f.radius);
                }
                if (grounded) { f.state = 0; foreach (var b in f.birds) b.down = false; continue; }
                if ((f.kind == Kind.Gull || f.kind == Kind.Crow) && LandAndFeed(f, dt, camPos)) { Draw(f.kind); flying += f.state == 1 ? f.birds.Count : 0; continue; }
                float time = Time.time;
                foreach (var b in f.birds)
                {
                    // each bird follows its own point on a slowly turning ring around the anchor, at its own height
                    float ang = time * f.orbitSpeed * (f.kind == Kind.Starling ? 1f : 0.8f + 0.4f * Mathf.Sin(b.offset * 3f)) + b.offset;
                    float rad = f.radius * (0.6f + 0.4f * Mathf.Sin(b.offset * 5f + time * 0.07f));
                    if (f.kind == Kind.Starling) rad = f.radius * (0.35f + 0.25f * Mathf.Sin(time * 0.6f + b.offset));   // a murmuration breathing in and out
                    Vector3 target = f.anchor + new Vector3(Mathf.Cos(ang) * rad, f.altitude + b.height * 5f + 3f * Mathf.Sin(time * 0.2f + b.offset), Mathf.Sin(ang) * rad);
                    float groundY = Mathf.Max(world.HeightAt(new Vec2(target.x, target.z)), World.SeaLevel);
                    if (target.y < groundY + 12f) target.y = groundY + 12f;
                    // an eagle now and then folds its wings and stoops on something in the grass, then climbs away
                    bool stooping = false;
                    if (f.kind == Kind.Eagle)
                    {
                        if (b.nextStoop == 0f) b.nextStoop = time + 20f + (float)rnd.NextDouble() * 60f;
                        if (TestStoop || time > b.nextStoop)
                        {
                            TestStoop = false;
                            b.nextStoop = time + 70f + (float)rnd.NextDouble() * 90f; b.stoopAt = time;
                            var g = new Vec2(b.pos.x + b.vel.x * 2.5f, b.pos.z + b.vel.z * 2.5f);
                            b.stoopTo = new Vector3(g.x, Mathf.Max(world.HeightAt(g), World.SeaLevel) + 0.6f, g.y);
                        }
                        float st = time - b.stoopAt;
                        if (b.stoopAt >= 0f && st < 9f)
                        {
                            if (st < 4f && (b.pos - b.stoopTo).sqrMagnitude > 4f) { target = b.stoopTo; stooping = true; Stoops++; StoopAt = b.pos; }
                            else if (st < 5.2f) { target = b.stoopTo + Vector3.up * 1.5f + b.vel.normalized * 4f; stooping = true; }      // the strike, wings mantling
                        }
                    }
                    Vector3 want = (target - b.pos);
                    Vector3 desired = want.normalized * (stooping ? f.speed * 3.2f : f.speed);
                    if (want.magnitude < 6f) desired *= want.magnitude / 6f + 0.4f;
                    b.vel = Vector3.MoveTowards(b.vel, desired, (stooping ? 22f : 6f) * dt);
                    if (b.vel.sqrMagnitude < 4f) b.vel = (b.vel.sqrMagnitude < 0.01f ? Vector3.forward : b.vel.normalized) * 2f;   // birds never hover
                    b.pos += b.vel * dt;
                    // flap to climb or speed up, glide otherwise (gulls glide most)
                    bool climbing = b.vel.y > 0.4f || want.magnitude > f.radius * 1.5f;
                    if (climbing || Time.time < b.flapUntil) { if (!climbing && rnd.NextDouble() < dt * 0.1) b.flapUntil = Time.time; }
                    else if (rnd.NextDouble() < dt * (f.kind == Kind.Gull ? 0.15 : f.kind == Kind.Eagle ? 0.03 : 0.5)) b.flapUntil = Time.time + 0.8f + (float)rnd.NextDouble() * 1.6f;
                    bool flap = climbing || Time.time < b.flapUntil;
                    float rate = f.kind == Kind.Gull ? 3.2f : f.kind == Kind.Crow ? 4f : f.kind == Kind.Eagle ? 1.8f : 11f;
                    if (flap) b.phase += dt * rate * Mathf.PI * 2f;
                    int frame = flap ? (Mathf.Sin(b.phase) > 0.35f ? 0 : Mathf.Sin(b.phase) < -0.35f ? 2 : 1) : 1;
                    if (stooping) frame = 2;      // wings folded back
                    // bank into the turn
                    Vector3 fwd = b.vel.sqrMagnitude > 0.01f ? b.vel.normalized : Vector3.forward;
                    float bank = Mathf.Clamp(Vector3.Cross(fwd, want.normalized).y * 50f, -40f, 40f);
                    var rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, -bank);
                    batch[frame].Add(Matrix4x4.TRS(b.pos, rot, Vector3.one));
                    flying++;
                    float dd = (b.pos - camPos).sqrMagnitude;
                    if (dd < nearest) { nearest = dd; nearestPos = b.pos; }
                }
                Draw(f.kind);
            }
            if (!grounded) flying += Migrants(camPos, dt); else SkeinVisible = false;
            Butterflies(camPos, dt);
            Dragonflies(camPos, dt);
            WinterBirds(camPos, dt);
            Nests(camPos, dt);
            Flying = flying; NearestFlock = nearestPos;
            Vector3 g0 = new Vector3(1e6f, 0, 0), c0 = g0; float gd = float.MaxValue, cd = float.MaxValue;
            foreach (var f in flocks)
            {
                if (grounded || f.birds.Count == 0 || (f.kind != Kind.Gull && f.kind != Kind.Crow)) continue;
                var bp = f.birds[0].pos; float d = (bp - camPos).sqrMagnitude;
                if (f.kind == Kind.Gull && d < gd) { gd = d; g0 = bp; }
                if (f.kind == Kind.Crow && d < cd) { cd = d; c0 = bp; }
            }
            NearestGull = g0; NearestCrow = c0;
        }

        // ------------------------------------------------------------ landing

        /// <summary>For the visual test: puts the first flock of gulls (or crows) down on the ground at a spot.</summary>
        public void TestLand(Vector3 spot, bool gulls)
        {
            foreach (var f in flocks)
            {
                if (f.kind != (gulls ? Kind.Gull : Kind.Crow)) continue;
                f.anchor = spot; f.nextMove = Time.time + 600f; f.landSpot = spot; f.state = 2; f.stateUntil = Time.time + 600f; f.nextLand = Time.time + 600f;
                f.alarmed = false; f.alarmCheck = Time.time + 600f;
                foreach (var b in f.birds)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rnd.NextDouble()) * 6f;
                    var q = new Vec2(spot.x + Mathf.Cos(a) * r, spot.z + Mathf.Sin(a) * r);
                    b.ground = new Vector3(q.x, Mathf.Max(world.HeightAt(q), World.SeaLevel) + LegHeight(f.kind), q.y);
                    b.pos = b.ground; b.down = true; b.yaw = (float)rnd.NextDouble() * 360f; b.hopAt = Time.time + 600f;
                }
                return;
            }
        }

        static float LegHeight(Kind k) => (k == Kind.Gull ? 0.16f : 0.15f) * 0.76f;

        /// <summary>Now and then a flock of gulls comes down on the beach, or crows on open grass, to walk about and peck.
        /// They go up again all together when someone comes near or after a while. Returns false while the flock is in the air.</summary>
        bool LandAndFeed(Flock f, float dt, Vector3 camPos)
        {
            float now = Time.time;
            if (f.nextLand == 0f) f.nextLand = now + 30f + (float)rnd.NextDouble() * 90f;
            if (f.state == 0)
            {
                if (now < f.nextLand) return false;
                f.nextLand = now + 70f + (float)rnd.NextDouble() * 120f;
                if (!FindLandSpot(f, out var spot)) return false;
                f.landSpot = spot; f.state = 1; f.stateUntil = now + 40f;
                foreach (var b in f.birds)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rnd.NextDouble()) * (f.kind == Kind.Gull ? 9f : 6f);
                    var q = new Vec2(spot.x + Mathf.Cos(a) * r, spot.z + Mathf.Sin(a) * r);
                    b.ground = new Vector3(q.x, Mathf.Max(world.HeightAt(q), World.SeaLevel) + LegHeight(f.kind), q.y);
                    b.down = false; b.yaw = (float)rnd.NextDouble() * 360f; b.hopAt = now + (float)rnd.NextDouble() * 4f;
                }
            }
            // something comes near: everyone up at once
            bool alarm = (new Vector2(f.landSpot.x - camPos.x, f.landSpot.z - camPos.z).sqrMagnitude < 9f * 9f && camPos.y - f.landSpot.y < 6f) || f.alarmed;
            if (now > f.alarmCheck) { f.alarmCheck = now + 0.5f; f.alarmed = PersonNear(f.landSpot, 16f); }
            if (f.state == 2 && (alarm || now > f.stateUntil) || f.state == 1 && now > f.stateUntil)
            {
                f.state = 0;
                foreach (var b in f.birds)
                {
                    b.down = false;
                    var away = new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f).normalized;
                    b.vel = away * 3f + Vector3.up * (4f + (float)rnd.NextDouble() * 2f);
                    b.flapUntil = now + 2.5f + (float)rnd.NextDouble();
                    b.pos += Vector3.up * 0.05f;
                }
                return false;
            }
            int downCount = 0;
            float rate = f.kind == Kind.Gull ? 3.2f : 4f;
            foreach (var b in f.birds)
            {
                if (!b.down)
                {
                    // glide in, flap to brake at the end, then fold the wings
                    Vector3 to = b.ground - b.pos;
                    float d = to.magnitude;
                    if (d < 0.6f) { b.down = true; b.pos = b.ground; b.vel = Vector3.zero; if (to.sqrMagnitude > 0.0001f) b.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
                    else
                    {
                        float sp = Mathf.Clamp(d * 0.6f, 1.5f, f.speed);
                        b.vel = Vector3.MoveTowards(b.vel, to / d * sp, 8f * dt);
                        b.pos += b.vel * dt;
                        bool flap = d < 8f || b.vel.y > 0.2f;
                        if (flap) b.phase += dt * rate * 1.4f * Mathf.PI * 2f;
                        int fr = flap ? (Mathf.Sin(b.phase) > 0.35f ? 0 : Mathf.Sin(b.phase) < -0.35f ? 2 : 1) : 1;
                        Vector3 fwd = b.vel.sqrMagnitude > 0.01f ? b.vel.normalized : Vector3.forward;
                        // nose up as it brakes
                        var rot = Quaternion.LookRotation(new Vector3(fwd.x, Mathf.Max(fwd.y, -0.3f) + (d < 6f ? 0.6f : 0f), fwd.z));
                        batch[fr].Add(Matrix4x4.TRS(b.pos, rot, Vector3.one));
                        continue;
                    }
                }
                downCount++;
                // on the ground: a few steps now and then, head down to peck, a look around
                if (now > b.hopAt)
                {
                    b.hopAt = now + 1.5f + (float)rnd.NextDouble() * 5f;
                    b.yaw += ((float)rnd.NextDouble() - 0.5f) * 140f;
                    float y = b.yaw * Mathf.Deg2Rad;
                    var q = new Vec2(b.ground.x + Mathf.Sin(y) * 0.35f, b.ground.z + Mathf.Cos(y) * 0.35f);
                    if (!world.IsWaterAt(q) || f.kind == Kind.Gull) b.ground = new Vector3(q.x, Mathf.Max(world.HeightAt(q), World.SeaLevel) + LegHeight(f.kind), q.y);
                }
                b.pos = Vector3.MoveTowards(b.pos, b.ground, dt * 0.8f);
                float pk = Mathf.PerlinNoise(now * 0.9f, b.offset * 3f);
                float pitch = pk > 0.55f ? 35f * Mathf.Clamp01((pk - 0.55f) * 6f) * (0.5f + 0.5f * Mathf.Sin(now * 14f + b.offset)) : -12f;   // pecking, or upright and alert
                batch[3].Add(Matrix4x4.TRS(b.pos, Quaternion.Euler(pitch, b.yaw, 0f), Vector3.one));
            }
            if (f.state == 1 && downCount == f.birds.Count) { f.state = 2; f.stateUntil = now + 25f + (float)rnd.NextDouble() * 50f; }
            return true;
        }

        bool FindLandSpot(Flock f, out Vector3 spot)
        {
            spot = default;
            for (int tries = 0; tries < 24; tries++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * 140f;
                var q = new Vec2(f.anchor.x + Mathf.Cos(a) * d, f.anchor.z + Mathf.Sin(a) * d);
                // in winter crows come in to the edge of a camp for the scraps
                bool hungry = f.kind == Kind.Crow && (world.Season == Season.Winter || world.snow > 0.3f) && tries < 14;
                if (hungry && CampNear(new Vector3(f.anchor.x, 0f, f.anchor.z), out var home))
                {
                    q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (20f + (float)rnd.NextDouble() * 14f);
                    if (world.IsWaterAt(q) || PersonNear(new Vector3(q.x, 0, q.y), 18f)) continue;
                    spot = new Vector3(q.x, world.HeightAt(q), q.y);
                    return true;
                }
                if (world.IsWaterAt(q)) continue;
                var bio = world.BiomeAt(q);
                if (f.kind == Kind.Gull ? bio != Biome.Beach : bio != Biome.Grassland && bio != Biome.Hills) continue;
                if (PersonNear(new Vector3(q.x, 0, q.y), 30f)) continue;
                spot = new Vector3(q.x, world.HeightAt(q), q.y);
                return true;
            }
            return false;
        }

        static bool CampNear(Vector3 at, out Vec2 home)
        {
            home = default;
            var g = EvolutionGame.Instance;
            if (g == null || g.Sim == null) return false;
            float best = 700f * 700f; bool found = false;
            foreach (var t in g.Sim.tribes) { if (t.extinct) continue; float d = Vec2.SqrDist(t.home, new Vec2(at.x, at.z)); if (d < best) { best = d; home = t.home; found = true; } }
            return found;
        }

        static bool PersonNear(Vector3 at, float r)
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.Sim == null) return false;
            var c = new Vec2(at.x, at.z);
            foreach (var p in g.Sim.AliveNow) if (p.alive && Vec2.SqrDist(p.pos, c) < r * r) return true;
            return false;
        }

        // ------------------------------------------------------------ butterflies

        readonly Vector3[] flyPos = new Vector3[24], flyVel = new Vector3[24];
        readonly float[] flyPhase = new float[24];
        bool fliesPlaced;

        /// <summary>On warm, dry days in spring and summer butterflies flit over the grass near the watcher (when the
        /// camera is low enough to see something so small).</summary>
        void Butterflies(Vector3 cam, float dt)
        {
            var season = world.Season;
            float h = world.HourOfDay;
            float groundY = world.HeightAt(new Vec2(cam.x, cam.z));
            bool on = (season == Season.Summer || season == Season.Spring) && h > 9f && h < 18f && !world.raining && cam.y - groundY < 25f;
            if (!on) { fliesPlaced = false; return; }
            for (int i = 0; i < flyPos.Length; i++)
            {
                bool far = (new Vector2(flyPos[i].x - cam.x, flyPos[i].z - cam.z)).sqrMagnitude > 45f * 45f;
                if (!fliesPlaced || far)
                {
                    float a = (float)rnd.NextDouble() * 6.283f, d = 6f + (float)rnd.NextDouble() * 34f;
                    var q = new Vec2(cam.x + Mathf.Cos(a) * d, cam.z + Mathf.Sin(a) * d);
                    var b = world.BiomeAt(q);
                    if (world.IsWaterAt(q) || (b != Biome.Grassland && b != Biome.Hills)) { flyPos[i] = new Vector3(q.x, -999f, q.y); continue; }
                    flyPos[i] = new Vector3(q.x, world.HeightAt(q) + 0.5f + (float)rnd.NextDouble() * 0.8f, q.y);
                }
                if (flyPos[i].y < -900f) continue;
                // an erratic, fluttering path a little above the grass
                flyVel[i] = Vector3.Lerp(flyVel[i], new Vector3((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 1.4f - 0.7f, (float)rnd.NextDouble() * 2f - 1f) * 1.6f, dt * 2f);
                flyPos[i] += flyVel[i] * dt;
                float gy = world.HeightAt(new Vec2(flyPos[i].x, flyPos[i].z));
                flyPos[i].y = Mathf.Clamp(flyPos[i].y, gy + 0.25f, gy + 2.2f);
                flyPhase[i] += dt * 9f * Mathf.PI * 2f;
                float sn = Mathf.Sin(flyPhase[i]);
                var fwd = flyVel[i].sqrMagnitude > 0.001f ? flyVel[i].normalized : Vector3.forward;
                batch[sn > 0.2f ? 0 : sn < -0.2f ? 2 : 1].Add(Matrix4x4.TRS(flyPos[i], Quaternion.LookRotation(fwd), Vector3.one * 1.4f));
            }
            fliesPlaced = true;
            Draw(Kind.Butterfly);
        }

        // ------------------------------------------------------------ small birds round the camp in winter

        class Hopper { public Vector3 pos, ground; public float yaw, hopStart = -1f, nextHop, peckUntil; public bool robin, away; public Vector3 hopFrom, hopTo; }
        readonly List<Hopper> hoppers = new List<Hopper>();
        Vec2 hopperCamp; bool hoppersOut;
        public static bool TestWinterBirds;
        public static int HoppersShown;
        public static Vector3 FirstHopper;

        /// <summary>In winter and when snow lies, a few robins and tits come round a camp by day: they hop about on the
        /// ground near the people, peck, look round, and flit off a few metres when someone comes too close.</summary>
        void WinterBirds(Vector3 cam, float dt)
        {
            float h = world.HourOfDay;
            bool season = (world.Season == Season.Winter || world.snow > 0.3f) && h > 7.5f && h < 16.5f && !world.storm;
            HoppersShown = 0;
            if (!(season || TestWinterBirds) || cam.y - world.HeightAt(new Vec2(cam.x, cam.z)) > 30f || !CampNear(cam, out var home) || Vec2.Dist(home, new Vec2(cam.x, cam.z)) > 60f) { hoppersOut = false; return; }
            if (!hoppersOut || Vec2.SqrDist(home, hopperCamp) > 1f)
            {
                hoppers.Clear(); hopperCamp = home;
                int n = 4 + rnd.Next(4);
                for (int i = 0; i < n; i++) { var hp = new Hopper { robin = i % 3 == 0 }; hp.ground = Spot(home, 4f, 14f); hp.pos = hp.ground; hp.yaw = (float)rnd.NextDouble() * 360f; hp.nextHop = Time.time + (float)rnd.NextDouble() * 2f; hoppers.Add(hp); }
                hoppersOut = true;
            }
            foreach (var hp in hoppers)
            {
                float now = Time.time;
                // someone within 2.5 m: off a few metres in a quick flit
                if (hp.hopStart < 0f && (PersonNear(hp.pos, 2.5f) || (new Vector2(hp.pos.x - cam.x, hp.pos.z - cam.z)).sqrMagnitude < 2.2f * 2.2f && !TestWinterBirds))
                { hp.hopFrom = hp.pos; hp.hopTo = Spot(home, 5f, 16f); hp.hopStart = now; hp.away = true; }
                else if (hp.hopStart < 0f && now > hp.nextHop)
                {
                    float a = hp.yaw * Mathf.Deg2Rad + ((float)rnd.NextDouble() - 0.5f) * 2f, d = 0.15f + (float)rnd.NextDouble() * 0.35f;
                    var q = new Vec2(hp.pos.x + Mathf.Sin(a) * d, hp.pos.z + Mathf.Cos(a) * d);
                    hp.hopFrom = hp.pos; hp.hopTo = new Vector3(q.x, world.HeightAt(q) + 0.02f, q.y); hp.hopStart = now; hp.away = false;
                }
                float dur = hp.away ? 1.2f : 0.18f;
                if (hp.hopStart >= 0f)
                {
                    float k = Mathf.Clamp01((now - hp.hopStart) / dur);
                    hp.pos = Vector3.Lerp(hp.hopFrom, hp.hopTo, k) + Vector3.up * ((hp.away ? 1.6f : 0.08f) * 4f * k * (1f - k));
                    Vector3 dir = hp.hopTo - hp.hopFrom; dir.y = 0f;
                    if (dir.sqrMagnitude > 1e-4f) hp.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    if (k >= 1f) { hp.hopStart = -1f; hp.nextHop = now + 0.3f + (float)rnd.NextDouble() * 1.6f; if (rnd.NextDouble() < 0.4) hp.peckUntil = now + 0.25f; }
                }
                int fr = hp.hopStart >= 0f && hp.away ? ((int)(now * 30f) % 3) : 3;
                float pitch = now < hp.peckUntil ? 40f : 0f;
                var kind = hp.robin ? Kind.Robin : Kind.Tit;
                hopBatch[(int)kind - (int)Kind.Robin][fr].Add(Matrix4x4.TRS(hp.pos + Vector3.up * 0.035f, Quaternion.Euler(pitch, hp.yaw, 0f), Vector3.one));
                if (HoppersShown == 0) FirstHopper = hp.pos;
                HoppersShown++;
            }
            for (int k = 0; k < 2; k++)
            {
                for (int fr = 0; fr < 4; fr++) { batch[fr].AddRange(hopBatch[k][fr]); hopBatch[k][fr].Clear(); }
                Draw(k == 0 ? Kind.Robin : Kind.Tit);
            }
        }

        readonly List<Matrix4x4>[][] hopBatch = { new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() }, new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() } };

        Vector3 Spot(Vec2 home, float rMin, float rMax)
        {
            for (int k = 0; k < 10; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = rMin + (float)rnd.NextDouble() * (rMax - rMin);
                var q = home + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (!world.IsWaterAt(q)) return new Vector3(q.x, world.HeightAt(q) + 0.02f, q.y);
            }
            return new Vector3(home.x, world.HeightAt(home) + 0.02f, home.y);
        }

        // ------------------------------------------------------------ dragonflies over ponds

        readonly Vector3[] dfPos = new Vector3[8], dfTo = new Vector3[8];
        readonly float[] dfWait = new float[8];
        Vec2 dfPond; float dfPondR = -1f;
        public static bool TestDragonflies;
        public static int DragonfliesShown;
        public static Vector3 FirstDragonfly;      // for the visual test

        /// <summary>On warm summer days dragonflies hover over the nearest pond and dart from spot to spot, a hand or
        /// two above the water.</summary>
        void Dragonflies(Vector3 cam, float dt)
        {
            float d = world.DayOfYear, h = world.HourOfDay;
            var c2 = new Vec2(cam.x, cam.z);
            bool on = (d > 55f && d < 200f && h > 9f && h < 18.5f && !world.raining && world.TemperatureAt(c2) > 13f || TestDragonflies) && cam.y - world.HeightAt(c2) < 25f;
            var wv = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
            if (!on || wv == null) { dfPondR = -1f; return; }
            // the nearest pond within 70 m of the camera
            Vec2 pc = default; float pr = -1f, best = float.MaxValue;
            foreach (var pd in world.ponds) { float dd = Vec2.Dist(pd.center, c2) - pd.radius; if (dd < 70f && dd < best) { best = dd; pc = pd.center; pr = pd.radius; } }
            if (pr < 0f) { dfPondR = -1f; return; }
            float level = wv.WaterLevelAt(pc);
            if (float.IsNaN(level)) return;
            Vector3 Spot()
            {
                for (int k = 0; k < 6; k++)
                {
                    var q = pc + new Vec2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * pr * 0.95f;
                    if (world.HeightAt(q) < level - 0.05f) return new Vector3(q.x, level + 0.25f + (float)rnd.NextDouble() * 0.9f, q.y);
                }
                return new Vector3(pc.x, level + 0.6f, pc.y);
            }
            bool fresh = dfPondR < 0f || Vec2.SqrDist(dfPond, pc) > 1f;
            dfPond = pc; dfPondR = pr;
            int n = Mathf.Clamp((int)(pr / 3f), 3, dfPos.Length);
            for (int i = 0; i < n; i++)
            {
                if (fresh) { dfPos[i] = Spot(); dfTo[i] = dfPos[i]; dfWait[i] = (float)rnd.NextDouble() * 2f; }
                Vector3 to = dfTo[i] - dfPos[i];
                if (to.sqrMagnitude < 0.01f)
                {
                    dfWait[i] -= dt;      // hovering
                    if (dfWait[i] <= 0f) { dfTo[i] = rnd.NextDouble() < 0.5 ? dfPos[i] + new Vector3((float)rnd.NextDouble() * 6f - 3f, (float)rnd.NextDouble() * 0.6f - 0.3f, (float)rnd.NextDouble() * 6f - 3f) : Spot(); dfTo[i].y = Mathf.Clamp(dfTo[i].y, level + 0.2f, level + 1.4f); dfWait[i] = 0.4f + (float)rnd.NextDouble() * 2.2f; }
                }
                else if (!(TestDragonflies && i == 0)) dfPos[i] = Vector3.MoveTowards(dfPos[i], dfTo[i], dt * 5.5f);      // a quick dart (the test holds the first one still for its close-up)
                Vector3 look = to.sqrMagnitude > 0.01f ? new Vector3(to.x, 0f, to.z) : new Vector3(Mathf.Cos(i * 1.7f), 0f, Mathf.Sin(i * 1.7f));
                if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
                int fr = ((int)(Time.time * 40f) + i) % 3;      // wings a blur
                float bob = Mathf.Sin(Time.time * 3f + i) * 0.03f;
                batch[fr].Add(Matrix4x4.TRS(dfPos[i] + Vector3.up * bob, Quaternion.LookRotation(look), Vector3.one * 1.3f));
            }
            DragonfliesShown = n; FirstDragonfly = dfPos[0];
            Draw(Kind.Dragonfly);
        }

        // ------------------------------------------------------------ nests on the ground by the water

        Mesh nestMesh, eggMesh, chickMesh, twigMesh; Mesh[] sitter;
        readonly List<Matrix4x4> flyDraw = new List<Matrix4x4>(), twigDraw = new List<Matrix4x4>();
        public static int TwigsCarried; public static float TestTwigPhase = -1f; public static Vector3 FirstTwigBird;
        Material nestMat;
        readonly List<Matrix4x4> nestDraw = new List<Matrix4x4>(), eggDraw = new List<Matrix4x4>(), chickDraw = new List<Matrix4x4>(), sitDraw = new List<Matrix4x4>();
        public static int NestsShown, ChicksShown;
        public static bool TestNests;      // for the visual test: nests anywhere near the camera, whatever the season
        public static int TestNestStage = 1;
        bool testCells;

        static float Hash(int x, int y, int s) { uint h = (uint)(x * 73856093 ^ y * 19349663 ^ s * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / (float)0x1000000; }

        /// <summary>A place for a nest: grass near water, not paved, not where people are.</summary>
        public bool NestSpot(int cx, int cz, out Vector3 at, float yawSeed = 0f)
        {
            at = default;
            if (Hash(cx, cz, 5) > (TestNests ? 0.5f : 0.14f)) return false;
            var q = new Vec2((cx + 0.2f + Hash(cx, cz, 6) * 0.6f) * 10f, (cz + 0.2f + Hash(cx, cz, 7) * 0.6f) * 10f);
            if (world.IsWaterAt(q)) return false;
            var b = world.BiomeAt(q);
            if (b != Biome.Grassland && b != Biome.Hills) return false;      // on grass, never the sand (the swash drew over it)
            if (GrassField.Paved.Contains((Mathf.FloorToInt(q.x / GrassField.PaveCell), Mathf.FloorToInt(q.y / GrassField.PaveCell)))) return false;
            bool water = TestNests;
            for (int k = 0; k < 8 && !water; k++) { float a = k * Mathf.PI / 4f; if (world.IsWaterAt(q + new Vec2(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f))) water = true; }
            if (!water) return false;
            at = new Vector3(q.x, world.HeightAt(q), q.y);
            return true;
        }

        /// <summary>In spring, ground-nesting birds (plovers, lapwings) lay in a scrape of twigs on the grass near water:
        /// eggs first, then downy chicks running round the nest. The parent sits on the nest, and slips off when someone
        /// comes near. Only drawn close to the camera.</summary>
        // nest spots per 10 m cell, and whether nests are out: the grass is kept off them (blades hid the nest)
        readonly Dictionary<(int, int), Vector3?> nestCells = new Dictionary<(int, int), Vector3?>();
        bool nestingNow, nestHoleSet;
        bool NestHole(float x, float z)
        {
            if (!nestingNow) return false;
            var key = (Mathf.FloorToInt(x / 10f), Mathf.FloorToInt(z / 10f));
            if (!nestCells.TryGetValue(key, out var at)) { at = NestSpot(key.Item1, key.Item2, out var a) ? a : (Vector3?)null; nestCells[key] = at; }
            return at.HasValue && (at.Value.x - x) * (at.Value.x - x) + (at.Value.z - z) * (at.Value.z - z) < 0.9f * 0.9f;      // the nest and a ring round it, where the chicks run
        }

        void Nests(Vector3 cam, float dt)
        {
            NestsShown = 0; ChicksShown = 0; TwigsCarried = 0;
            int doy = world.DayOfYear;
            bool building = doy >= 24 && doy < 35, eggs = doy >= 35 && doy < 72, chicks = doy >= 72 && doy < 110;
            if (TestNests) { building = TestNestStage == 0; eggs = TestNestStage == 1; chicks = TestNestStage == 2; }
            if (!nestHoleSet) { GrassField.Hole = NestHole; nestHoleSet = true; }
            bool nesting = building || eggs || chicks;
            if (nesting != nestingNow || (TestNests && nestCells.Count > 0 && !testCells)) { nestingNow = nesting; nestCells.Clear(); testCells = TestNests; GrassField.PavedVersion++; }
            if (!TestNests && testCells) { testCells = false; nestCells.Clear(); GrassField.PavedVersion++; }
            float groundY = world.HeightAt(new Vec2(cam.x, cam.z));
            if (!nesting || cam.y - groundY > 30f) return;
            if (nestMesh == null)
            {
                nestMesh = NestMesh(); eggMesh = Blob(0.022f, 0.03f, new Color(0.74f, 0.72f, 0.58f), new Color(0.3f, 0.25f, 0.18f), 1);
                chickMesh = Blob(0.035f, 0.035f, new Color(0.62f, 0.55f, 0.4f), new Color(0.2f, 0.17f, 0.12f), 2);
                twigMesh = Blob(0.005f, 0.09f, new Color(0.36f, 0.27f, 0.17f), new Color(0.3f, 0.22f, 0.14f), 3);
                sitter = BuildFrames(0.24f, 0.1f, new Color(0.45f, 0.38f, 0.28f), new Color(0.35f, 0.3f, 0.22f), new Color(0.1f, 0.1f, 0.1f));
                nestMat = mat;
            }
            int c0x = Mathf.FloorToInt((cam.x - 40f) / 10f), c1x = Mathf.FloorToInt((cam.x + 40f) / 10f);
            int c0z = Mathf.FloorToInt((cam.z - 40f) / 10f), c1z = Mathf.FloorToInt((cam.z + 40f) / 10f);
            float t = Time.time;
            for (int cx = c0x; cx <= c1x; cx++)
                for (int cz = c0z; cz <= c1z; cz++)
                {
                    if (!NestSpot(cx, cz, out var at)) continue;
                    float dc = (at - cam).sqrMagnitude;
                    if (dc > 40f * 40f) continue;
                    float yaw = Hash(cx, cz, 8) * 360f;
                    if (building)
                    {
                        // the nest half made, and a parent flying in from the grass with a twig, laying it, and off for the next
                        float made = TestNests ? 0.6f : Mathf.Clamp01((doy - 24 + (float)world.HourOfDay / 24f) / 11f);
                        nestDraw.Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), new Vector3(0.5f + 0.5f * made, 0.3f + 0.7f * made, 0.5f + 0.5f * made)));
                        NestsShown++;
                        if ((at - cam).sqrMagnitude < 5f * 5f) continue;      // too close: it won't come in
                        float cyc = 7f + Hash(cx, cz, 10) * 3f, ph = TestTwigPhase >= 0f ? TestTwigPhase : (t + Hash(cx, cz, 11) * 20f) % cyc;
                        float ang = Hash(cx, cz, 12) * 6.283f + Mathf.Floor((t + Hash(cx, cz, 11) * 20f) / cyc) * 1.9f;
                        Vector3 far = at + new Vector3(Mathf.Cos(ang) * 14f, 0f, Mathf.Sin(ang) * 14f);
                        far.y = world.HeightAt(new Vec2(far.x, far.z));
                        Vector3 bp; Vector3 dir; bool flying = true, carrying;
                        if (ph < 3f) { float k = ph / 3f; bp = Vector3.Lerp(far, at, k) + Vector3.up * (0.08f + Mathf.Sin(k * Mathf.PI) * 2.2f); dir = at - far; carrying = true; }
                        else if (ph < 4.6f) { bp = at + Vector3.up * 0.07f; dir = at - far; flying = false; carrying = ph < 4f; }
                        else { float k = Mathf.Clamp01((ph - 4.6f) / 3f); bp = Vector3.Lerp(at, far, k) + Vector3.up * (0.08f + Mathf.Sin(k * Mathf.PI) * 2.2f); dir = far - at; carrying = false; }
                        dir.y = 0f;
                        var rot = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.forward);
                        if (flying) flyDraw.Add(Matrix4x4.TRS(bp, rot, Vector3.one));
                        else { sitDraw.Add(Matrix4x4.TRS(bp, rot, Vector3.one)); }
                        if (carrying) FirstTwigBird = bp;
                        if (carrying) twigDraw.Add(Matrix4x4.TRS(bp + rot * new Vector3(0f, 0.01f, 0.13f), rot * Quaternion.Euler(0f, 80f, 0f), Vector3.one));
                        TwigsCarried++;
                        continue;
                    }
                    nestDraw.Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one));
                    NestsShown++;
                    // anyone near? the parent slips off
                    bool disturbed = dc < 5f * 5f;
                    var p2 = new Vec2(at.x, at.z);
                    foreach (var pp in EvolutionGame.Instance != null ? EvolutionGame.Instance.Sim.people : null ?? new List<Person>())
                        if (pp.alive && Vec2.SqrDist(pp.pos, p2) < 9f * 9f) { disturbed = true; break; }
                    int n = 3 + (int)(Hash(cx, cz, 9) * 2f);
                    if (eggs)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * 6.283f / n + yaw * 0.0174f;
                            eggDraw.Add(Matrix4x4.TRS(at + new Vector3(Mathf.Cos(a) * 0.028f, 0.035f, Mathf.Sin(a) * 0.028f), Quaternion.Euler(70f, a * 57.3f, 0f), Vector3.one));
                        }
                        if (!disturbed) sitDraw.Add(Matrix4x4.TRS(at + Vector3.up * 0.07f, Quaternion.Euler(0, yaw, 0), Vector3.one));
                    }
                    else
                    {
                        // chicks potter about the nest, stopping to peck; they huddle under the parent when it is cold
                        for (int i = 0; i < n; i++)
                        {
                            float ph = t * 0.35f + i * 2.1f + cx;
                            float r = disturbed ? 0.12f : 0.25f + 0.35f * Mathf.PerlinNoise(ph, i);
                            float a = i * 6.283f / n + Mathf.Sin(ph * 0.7f) * 1.2f;
                            var cp = at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                            cp.y = world.HeightAt(new Vec2(cp.x, cp.z)) + 0.03f + Mathf.Max(0f, Mathf.Sin(ph * 9f)) * 0.008f;
                            chickDraw.Add(Matrix4x4.TRS(cp, Quaternion.Euler(Mathf.Sin(ph * 3f) > 0.7f ? 35f : 0f, a * 57.3f + 90f, 0f), Vector3.one));
                            ChicksShown++;
                        }
                        if (!disturbed) sitDraw.Add(Matrix4x4.TRS(at + new Vector3(0.3f, 0.07f, 0.1f), Quaternion.Euler(0, yaw + 40f, 0), Vector3.one));
                    }
                }
            var rp = new RenderParams(nestMat) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, matProps = props, worldBounds = new Bounds(cam, Vector3.one * 200f) };
            if (nestDraw.Count > 0) Graphics.RenderMeshInstanced(rp, nestMesh, 0, nestDraw);
            if (eggDraw.Count > 0) Graphics.RenderMeshInstanced(rp, eggMesh, 0, eggDraw);
            if (chickDraw.Count > 0) Graphics.RenderMeshInstanced(rp, chickMesh, 0, chickDraw);
            if (sitDraw.Count > 0) Graphics.RenderMeshInstanced(rp, sitter[3], 0, sitDraw);
            if (flyDraw.Count > 0) Graphics.RenderMeshInstanced(rp, sitter[(int)(t * 14f) % 4], 0, flyDraw);
            if (twigDraw.Count > 0) Graphics.RenderMeshInstanced(rp, twigMesh, 0, twigDraw);
            nestDraw.Clear(); eggDraw.Clear(); chickDraw.Clear(); sitDraw.Clear(); flyDraw.Clear(); twigDraw.Clear();
        }

        /// <summary>A shallow scrape lined with a ring of twigs and dry grass.</summary>
        static Mesh NestMesh()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var rnd = new System.Random(3);
            void Box(Vector3 a, Vector3 b, float w, Color col)
            {
                Vector3 d = (b - a).normalized, s = Vector3.Cross(d, Vector3.up).normalized * w, u = Vector3.up * w;
                int i0 = v.Count;
                Vector3[] p = { a - s - u, a + s - u, a + s + u, a - s + u, b - s - u, b + s - u, b + s + u, b - s + u };
                v.AddRange(p); for (int k = 0; k < 8; k++) c.Add(col.linear);
                int[] f = { 0, 3, 2, 0, 2, 1, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2, 1, 2, 6, 1, 6, 5, 0, 4, 7, 0, 7, 3 };
                foreach (int k in f) tr.Add(i0 + k);
            }
            // the floor: a dark disc of dry grass
            int ci = v.Count; v.Add(new Vector3(0, 0.012f, 0)); c.Add(new Color(0.32f, 0.26f, 0.17f).linear);
            for (int k = 0; k <= 12; k++) { float a = k * Mathf.PI * 2f / 12f; v.Add(new Vector3(Mathf.Cos(a) * 0.1f, 0.01f, Mathf.Sin(a) * 0.1f)); c.Add(new Color(0.4f, 0.33f, 0.22f).linear); }
            for (int k = 0; k < 12; k++) { tr.Add(ci); tr.Add(ci + 2 + k); tr.Add(ci + 1 + k); }
            // the rim: twigs laid round in two layers
            for (int layer = 0; layer < 2; layer++)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI * 2f / 16f + layer * 0.2f, a2 = a + 0.55f + (float)rnd.NextDouble() * 0.2f;
                    float r = 0.1f + (float)rnd.NextDouble() * 0.015f, y = 0.012f + layer * 0.014f;
                    var col = Color.Lerp(new Color(0.42f, 0.33f, 0.2f), new Color(0.6f, 0.52f, 0.36f), (float)rnd.NextDouble());
                    Box(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(a2) * r, y + 0.005f, Mathf.Sin(a2) * r), 0.006f, col);
                }
            var m = new Mesh { name = "Nest" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>An egg (kind 1: speckled oval) or a downy chick (kind 2: round body, small head, dark bill).</summary>
        static Mesh Blob(float rx, float ry, Color main, Color dark, int kind)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            void Ball(Vector3 o, float ax, float ay, float az, Color col, Color spot, float spots)
            {
                int i0 = v.Count, R = 7, S = 10;
                for (int y = 0; y <= R; y++)
                    for (int x = 0; x <= S; x++)
                    {
                        float th = Mathf.PI * y / R, ph = 2f * Mathf.PI * x / S;
                        var n = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        v.Add(o + new Vector3(n.x * ax, n.y * ay, n.z * az));
                        float sp = Mathf.PerlinNoise(x * 1.7f + o.x * 50f, y * 1.9f);
                        c.Add((sp > 1f - spots ? spot : col).linear);
                    }
                for (int y = 0; y < R; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int a = i0 + y * (S + 1) + x, b = a + S + 1;
                        tr.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            }
            if (kind == 1) Ball(Vector3.zero, rx, ry, rx, main, dark, 0.3f);
            else if (kind == 3) Ball(Vector3.zero, rx, rx, ry, main, dark, 0.3f);      // a twig, long along z
            else
            {
                Ball(new Vector3(0, ry, 0), rx, ry * 0.85f, rx * 1.15f, main, dark, 0.15f);                    // body
                Ball(new Vector3(0, ry * 1.9f, rx * 0.8f), rx * 0.55f, rx * 0.55f, rx * 0.55f, main, dark, 0.1f);  // head
                Ball(new Vector3(0, ry * 1.85f, rx * 1.35f), rx * 0.12f, rx * 0.1f, rx * 0.25f, dark, dark, 0f);   // bill
                Ball(new Vector3(0.012f, 0.004f, 0f), 0.004f, 0.012f, 0.004f, dark, dark, 0f);                   // legs
                Ball(new Vector3(-0.012f, 0.004f, 0f), 0.004f, 0.012f, 0.004f, dark, dark, 0f);
            }
            var m = new Mesh { name = kind == 1 ? "Egg" : "Chick" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ geese on passage

        Vector3 skeinPos, skeinDir; float nextSkein; bool skeinOn;
        float[] wingPhase = new float[17];

        /// <summary>In autumn skeins of geese pass over high in a V, heading south; in spring they come back north.
        /// One every few minutes of watching, at about 18 m/s and 90 m up.</summary>
        /// <summary>Where the passing skein is now, for people to look up at it (SkeinVisible false when none).</summary>
        public static Vector3 SkeinNow; public static bool SkeinVisible, TestSkeinOverhead;
        int Migrants(Vector3 cam, float dt)
        {
            var season = world.Season;
            bool passage = season == Season.Autumn || season == Season.Spring || TestSkeinOverhead;
            if (TestSkeinOverhead && (!skeinOn || (new Vector2(skeinPos.x - cam.x, skeinPos.z - cam.z)).magnitude > 60f))
            {
                // the test: a skein right over the watcher, flying on
                skeinOn = true; skeinDir = new Vector3(0.25f, 0, -1f).normalized;
                skeinPos = cam - skeinDir * 40f; skeinPos.y = world.HeightAt(new Vec2(cam.x, cam.z)) + 45f;
            }
            SkeinVisible = false;
            if (!skeinOn)
            {
                if (!passage || Time.time < nextSkein) return 0;
                skeinOn = true;
                skeinDir = season == Season.Autumn ? new Vector3(0.25f, 0, -1f).normalized : new Vector3(-0.2f, 0, 1f).normalized;
                var side = Vector3.Cross(Vector3.up, skeinDir);
                skeinPos = cam - skeinDir * 700f + side * ((float)rnd.NextDouble() * 300f - 150f);
                skeinPos.y = Mathf.Max(world.HeightAt(new Vec2(cam.x, cam.z)), World.SeaLevel) + 90f;
            }
            skeinPos += skeinDir * 18f * dt;
            SkeinNow = skeinPos; SkeinVisible = true;
            if (Vector3.Dot(skeinPos - cam, skeinDir) > 800f) { skeinOn = false; nextSkein = Time.time + 150f + (float)rnd.NextDouble() * 200f; return 0; }
            var right = Vector3.Cross(Vector3.up, skeinDir);
            var rot = Quaternion.LookRotation(skeinDir);
            for (int i = 0; i < 17; i++)
            {
                int rank = (i + 1) / 2; float sideSign = i == 0 ? 0f : (i % 2 == 0 ? 1f : -1f);
                var p = skeinPos - skeinDir * rank * 3.2f + right * sideSign * rank * 2.6f + Vector3.up * Mathf.Sin(Time.time * 0.7f + i) * 0.4f;
                wingPhase[i] += dt * 2.6f * Mathf.PI * 2f;
                float sn = Mathf.Sin(wingPhase[i] + i * 0.4f);
                batch[sn > 0.35f ? 0 : sn < -0.35f ? 2 : 1].Add(Matrix4x4.TRS(p, rot, Vector3.one));
            }
            Draw(Kind.Goose);
            return 17;
        }

        void Draw(Kind k)
        {
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
            for (int fr = 0; fr < 4; fr++)
            {
                var list = batch[fr];
                if (list.Count == 0) continue;
                for (int i = 0; i < list.Count; i += 1023) Graphics.RenderMeshInstanced(rp, meshes[(int)k][fr], 0, list, Mathf.Min(1023, list.Count - i), i);
                list.Clear();
            }
        }
    }
}
