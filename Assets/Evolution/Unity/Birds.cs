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
        enum Kind { Gull, Crow, Starling, Eagle }

        class Bird { public Vector3 pos, vel; public float phase, flapUntil, offset, height; }

        class Flock
        {
            public Kind kind;
            public Vector3 anchor;
            public float radius, altitude, speed, nextMove, orbitSpeed;
            public readonly List<Bird> birds = new List<Bird>();
        }

        World world;
        readonly List<Flock> flocks = new List<Flock>();
        Mesh[][] meshes;                         // [kind][frame]: wings up, level, down
        Material mat;
        MaterialPropertyBlock props;
        readonly List<Matrix4x4>[] batch = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        System.Random rnd = new System.Random(1);

        /// <summary>How many birds are flying now (for the sound of wings and calls).</summary>
        public static int Flying { get; private set; }
        public static Vector3 NearestFlock { get; private set; }

        public void Init(World w)
        {
            world = w;
            rnd = new System.Random(w.seed);
            meshes = new Mesh[4][];
            meshes[(int)Kind.Gull] = BuildFrames(0.62f, 0.16f, new Color(0.92f, 0.93f, 0.95f), new Color(0.62f, 0.66f, 0.7f), new Color(0.12f, 0.12f, 0.13f));
            meshes[(int)Kind.Crow] = BuildFrames(0.46f, 0.15f, new Color(0.08f, 0.08f, 0.09f), new Color(0.06f, 0.06f, 0.07f), new Color(0.04f, 0.04f, 0.05f));
            meshes[(int)Kind.Starling] = BuildFrames(0.19f, 0.07f, new Color(0.16f, 0.14f, 0.15f), new Color(0.12f, 0.11f, 0.12f), new Color(0.1f, 0.09f, 0.1f));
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
            var frames = new Mesh[3];
            float[] angles = { 38f, 4f, -30f };
            for (int f = 0; f < 3; f++)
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
                for (int side = -1; side <= 1; side += 2)
                {
                    float a = angles[f] * Mathf.Deg2Rad;
                    Vector3 root0 = new Vector3(side * w * 0.6f, 0, L * 0.18f), root1 = new Vector3(side * w * 0.6f, 0, -L * 0.15f);
                    Vector3 dir = new Vector3(side * Mathf.Cos(a), Mathf.Sin(a), 0);
                    Vector3 mid0 = root0 + dir * halfSpan * 0.5f + new Vector3(0, 0, L * 0.02f), mid1 = root1 + dir * halfSpan * 0.5f;
                    // the hand bends a little further than the arm, and sweeps back
                    float a2 = (angles[f] * 1.4f) * Mathf.Deg2Rad;
                    Vector3 dir2 = new Vector3(side * Mathf.Cos(a2), Mathf.Sin(a2), 0);
                    Vector3 tipP = mid0 + dir2 * halfSpan * 0.5f + new Vector3(0, 0, -L * 0.25f);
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
                if (grounded) continue;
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
                    Vector3 want = (target - b.pos);
                    Vector3 desired = want.normalized * f.speed;
                    if (want.magnitude < 6f) desired *= want.magnitude / 6f + 0.4f;
                    b.vel = Vector3.MoveTowards(b.vel, desired, 6f * dt);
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
            Flying = flying; NearestFlock = nearestPos;
        }

        void Draw(Kind k)
        {
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
            for (int fr = 0; fr < 3; fr++)
            {
                var list = batch[fr];
                if (list.Count == 0) continue;
                for (int i = 0; i < list.Count; i += 1023) Graphics.RenderMeshInstanced(rp, meshes[(int)k][fr], 0, list, Mathf.Min(1023, list.Count - i), i);
                list.Clear();
            }
        }
    }
}
