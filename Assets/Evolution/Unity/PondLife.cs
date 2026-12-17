using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Life on the ponds near the watcher: a few mallards paddling about and up-ending to feed, frogs sitting
    /// on the lily pads in summer (they plop in when someone comes close), and at dusk and dawn fish rising, each one
    /// a ring spreading on the still water. Only drawn and run near the camera; nothing of it is in the simulation.</summary>
    public partial class PondLife : MonoBehaviour
    {
        World world;
        System.Random rnd;
        Mesh drake, hen, frog, spawnMesh, gooseMesh;
        readonly List<Matrix4x4> geeseDraw = new List<Matrix4x4>();
        public static bool TestGeese; public static int GeeseShown; public static Vector3 FirstGoose;
        readonly List<Matrix4x4> spawnClumps = new List<Matrix4x4>();
        public static bool TestSpawn; public static int SpawnShown; public static Vector3 FirstSpawn;
        Material mat;
        MaterialPropertyBlock props;
        readonly List<Matrix4x4> drakes = new List<Matrix4x4>(), hens = new List<Matrix4x4>(), frogs = new List<Matrix4x4>();

        class Duck { public Vector3 pos; public float yaw, turn; public Vector3 to; public bool male, goose; public float dabbleUntil, nextDabble, speed; }
        class Frog { public Vector3 pos; public float yaw; public float hiddenUntil; }
        class Pond { public Vec2 c; public float r, level; public List<Duck> ducks = new List<Duck>(); public List<Frog> frogs = new List<Frog>(); public float nextRise, nextLeap; public Heron heron; public List<Vector3> spawn; public List<Duck> geese; }
        readonly Dictionary<int, Pond> active = new Dictionary<int, Pond>();

        public static bool Test;                 // for the visual test: ducks, frogs and rises whatever the season and hour
        public static Vector3 TestCentre;        // and the ducks gathered here (a spot on the water in front of the camera)
        public static int DucksShown, FrogsShown, Rises;
        public static Vector3 FirstFrog;      // for the visual test

        public void Init(World w)
        {
            world = w;
            rnd = new System.Random(w.seed + 77);
            drake = DuckMesh(true); hen = DuckMesh(false); frog = FrogMesh(); spawnMesh = SpawnMesh(); gooseMesh = GooseMesh();
            heronMesh = HeronMesh(); otterMesh = OtterMesh(); fishMesh = FishMesh(); flyQuad = Quad();
            mat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "PondLife" };
            mat.SetFloat("_UseVertexColor", 1f); mat.SetColor("_Color", Color.white); mat.SetFloat("_Glossiness", 0.2f);
            props = new MaterialPropertyBlock(); props.SetFloat("_InstAmbient", 1f);
        }

        void Update()
        {
            var cam = Camera.main;
            var g = EvolutionGame.Instance;
            if (cam == null || world == null || g == null || g.WorldView == null || SpaceView.Active) return;
            Vector3 cp = cam.transform.position;
            var c2 = new Vec2(cp.x, cp.z);
            float dt = Mathf.Min(Time.deltaTime, 0.5f);
            float speed = g.CurrentSpeed();
            bool paused = speed <= 0f && !Test;
            float h = world.HourOfDay, day = world.DayOfYear;
            bool frozen = world.pondIce > 0.25f && !Test;
            DucksShown = 0; FrogsShown = 0; SpawnShown = 0; GeeseShown = 0; HeronsShown = 0; OttersShown = 0; FirefliesLit = 0;

            // which ponds are near enough to bother with
            for (int i = 0; i < world.ponds.Count; i++)
            {
                var pd = world.ponds[i];
                float d = Vec2.Dist(pd.center, c2) - pd.radius;
                bool near = d < 150f && cp.y - world.HeightAt(c2) < 80f;
                if (!near) { active.Remove(i); continue; }
                if (!active.TryGetValue(i, out var pond))
                {
                    float level = g.WorldView.WaterLevelAt(pd.center);
                    if (float.IsNaN(level)) continue;
                    pond = new Pond { c = pd.center, r = pd.radius, level = level };
                    int n = 2 + (i * 7 + world.seed) % 4;
                    for (int k = 0; k < n; k++)
                    {
                        var at = WaterSpot(pond);
                        pond.ducks.Add(new Duck { pos = at, to = at, yaw = (float)rnd.NextDouble() * 360f, male = k % 2 == 0, nextDabble = Time.time + (float)rnd.NextDouble() * 8f, speed = 0.25f });
                    }
                    int fcount = 0;
                    foreach (var pad in g.WorldView.lilyPads2)
                    {
                        if (Vec2.Dist(pad, pd.center) > pd.radius * 1.3f || rnd.NextDouble() > 0.3 || fcount >= 6) continue;
                        float fa = (float)rnd.NextDouble() * Mathf.PI * 2f;      // off the middle, where a flower may stand
                        pond.frogs.Add(new Frog { pos = new Vector3(pad.x + Mathf.Cos(fa) * 0.09f, level + 0.05f, pad.y + Mathf.Sin(fa) * 0.09f), yaw = fa * Mathf.Rad2Deg + 180f });
                        fcount++;
                    }
                    active[i] = pond;
                }
                if (Test && TestCentre != Vector3.zero && Vec2.Dist(pond.c, new Vec2(TestCentre.x, TestCentre.z)) < pond.r * 1.4f)
                    foreach (var dk in pond.ducks) if ((dk.pos - TestCentre).sqrMagnitude > 64f) { dk.pos = TestCentre + new Vector3((float)rnd.NextDouble() * 5f - 2.5f, 0f, (float)rnd.NextDouble() * 5f - 2.5f); dk.pos.y = pond.level; dk.to = dk.pos; }

                if (!frozen) Ducks(pond, cp, dt, paused, h);
                // autumn (and early spring): greylag geese gather on the ponds before and after their passage
                bool geeseTime = TestGeese || (day > 195f && day < 262f || day > 18f && day < 48f) && !frozen;
                if (geeseTime && d < 200f)
                {
                    if (pond.geese == null)
                    {
                        pond.geese = new List<Duck>();
                        int ng = TestGeese ? 16 : 8 + (i * 5 + world.seed) % 14;
                        for (int k = 0; k < ng; k++) { var at = WaterSpot(pond); pond.geese.Add(new Duck { pos = at, to = at, yaw = (float)rnd.NextDouble() * 360f, goose = true, nextDabble = Time.time + (float)rnd.NextDouble() * 10f, speed = 0.3f }); }
                    }
                    if (Test && TestCentre != Vector3.zero) foreach (var gs in pond.geese) if ((gs.pos - TestCentre).sqrMagnitude > 100f) { gs.pos = TestCentre + new Vector3((float)rnd.NextDouble() * 8f - 4f, 0f, (float)rnd.NextDouble() * 8f - 4f); gs.to = gs.pos; }
                    Ducks(pond, pond.geese, cp, dt, paused, h);
                }
                else pond.geese = null;
                // frog spawn in the early spring shallows, a few clumps by the bank
                if ((TestSpawn || day > 15f && day < 75f && world.pondIce < 0.1f) && d < 60f) FrogSpawn(pond);
                bool frogTime = Test || (day > 50f && day < 230f && h > 7f && h < 21f && world.TemperatureAt(pond.c) > 10f && !frozen);
                if (frogTime && d < 45f) Frogs(pond, cp, paused);
                if (!frozen) { PondHeron(pond, cp, paused); if (d < 70f && !paused) MaybeLeap(ref pond.nextLeap, () => WaterSpot(pond), cp, h); }
                bool riseTime = Test || ((h > 5f && h < 7.5f || h > 18f && h < 21.5f) && day > 40f && day < 240f && !frozen && !world.raining);
                if (riseTime && d < 70f && !paused && Time.time > pond.nextRise)
                {
                    pond.nextRise = Time.time + 1.5f + (float)rnd.NextDouble() * 4.5f;
                    var at = WaterSpot(pond);
                    g.Creatures.RingAt(new Vector3(at.x, pond.level + 0.03f, at.z), 0.8f);
                    Rises++;
                    if ((at - cp).sqrMagnitude < 40f * 40f) AudioManager.Instance?.PlaySynthAt(SfxSynth.Plip(rnd.Next(2)), at, 0.25f, 0.9f + (float)rnd.NextDouble() * 0.2f, 40f);
                }
            }
            Rivers(cp, dt, paused, h, day, frozen);
            Fireflies(cp, dt, h, day);
            WeatherOnWater(cp, dt, h);
            Draw(drake, drakes); Draw(hen, hens); Draw(frog, frogs); Draw(spawnMesh, spawnClumps); Draw(gooseMesh, geeseDraw); Draw(heronMesh, herons); Draw(otterMesh, otters); Draw(fishMesh, fishes);
        }

        void FrogSpawn(Pond pond)
        {
            if (pond.spawn == null)
            {
                pond.spawn = new List<Vector3>();
                var wv = EvolutionGame.Instance.WorldView;
                var sr = new System.Random((int)(pond.c.x * 13 + pond.c.y * 7));
                for (int k = 0; k < 200 && pond.spawn.Count < 3; k++)
                {
                    float a = (float)sr.NextDouble() * Mathf.PI * 2f, r = pond.r * (0.5f + (float)sr.NextDouble() * 0.42f);      // inside the water disc
                    var q = pond.c + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                    float depth = pond.level - world.HeightAt(q);
                    if (depth < 0.06f || depth > 0.35f || !wv.FreshWaterAt(q)) continue;      // shallow, still water by the bank
                    pond.spawn.Add(new Vector3(q.x, pond.level - 0.012f, q.y));
                }
            }
            for (int i = 0; i < pond.spawn.Count; i++)
            {
                spawnClumps.Add(Matrix4x4.TRS(pond.spawn[i], Quaternion.Euler(0f, i * 97f + pond.c.x, 0f), Vector3.one * (0.8f + i * 0.15f)));
                if (SpawnShown == 0) FirstSpawn = pond.spawn[i];
                SpawnShown++;
            }
        }

        /// <summary>A clump of frog spawn: a raft of jelly eggs, each a clear grey bead with a black egg at its heart.</summary>
        static Mesh SpawnMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            var sr = new System.Random(77);
            for (int i = 0; i < 160; i++)
            {
                float a = (float)sr.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)sr.NextDouble()) * 0.16f;
                var at = new Vector3(Mathf.Cos(a) * r, -0.012f * (float)sr.NextDouble() + (0.16f - r) * 0.06f, Mathf.Sin(a) * r * 0.8f);
                Ellipsoid(v, n, c, t, at, Vector3.one * 0.0075f, u => u.y > 0.75f && Mathf.Abs(u.x) < 0.3f ? new Color(0.05f, 0.05f, 0.045f) : new Color(0.74f, 0.77f, 0.72f), 6, 4);      // clear jelly round a small black egg
            }
            return Build("FrogSpawn", v, n, c, t);
        }

        /// <summary>A random point on the pond where the water really is (not the dry bank inside the pond's circle).</summary>
        Vector3 WaterSpot(Pond pond)
        {
            var wv = EvolutionGame.Instance.WorldView;
            for (int k = 0; k < 12; k++)
            {
                var q = pond.c + new Vec2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * pond.r * 0.9f;
                if (wv.FreshWaterAt(q) && world.HeightAt(q) < pond.level - 0.15f) return new Vector3(q.x, pond.level, q.y);
            }
            return new Vector3(pond.c.x, pond.level, pond.c.y);
        }

        void Ducks(Pond pond, Vector3 cp, float dt, bool paused, float h) => Ducks(pond, pond.ducks, cp, dt, paused, h);

        void Ducks(Pond pond, List<Duck> flock, Vector3 cp, float dt, bool paused, float h)
        {
            bool night = (h < 5f || h > 21f) && !Test;
            var g = EvolutionGame.Instance;
            foreach (var dk in flock)
            {
                if (!paused && !night)
                {
                    // shy: paddle off from anyone close (the camera too)
                    Vector3 away = Vector3.zero;
                    if ((dk.pos - cp).sqrMagnitude < 7f * 7f && !Test) away = dk.pos - cp;
                    foreach (var p in g.Sim.AliveNow) { var pp = WorldView.ToWorld(world, p.pos); if ((pp - dk.pos).sqrMagnitude < 9f * 9f) { away = dk.pos - pp; break; } }
                    away.y = 0f;
                    if (away.sqrMagnitude > 0.01f) { var t2 = dk.pos + away.normalized * 6f; if (g.WorldView.FreshWaterAt(new Vec2(t2.x, t2.z))) dk.to = t2; dk.speed = 0.9f; }
                    Vector3 to = dk.to - dk.pos; to.y = 0f;
                    if (to.sqrMagnitude < 0.09f)
                    {
                        dk.speed = 0.22f + (float)rnd.NextDouble() * 0.12f;
                        dk.to = rnd.NextDouble() < 0.6 ? dk.pos + new Vector3((float)rnd.NextDouble() * 6f - 3f, 0f, (float)rnd.NextDouble() * 6f - 3f) : WaterSpot(pond);
                        if (!g.WorldView.FreshWaterAt(new Vec2(dk.to.x, dk.to.z))) dk.to = WaterSpot(pond);
                    }
                    else if (Time.time > dk.dabbleUntil)
                    {
                        float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                        dk.yaw = Mathf.MoveTowardsAngle(dk.yaw, want, dt * 90f);
                        Vector3 fwd = Quaternion.Euler(0f, dk.yaw, 0f) * Vector3.forward;
                        dk.pos += fwd * dk.speed * dt;
                    }
                    // up-ending to feed now and then, with a ring on the water
                    if (Time.time > dk.nextDabble)
                    {
                        dk.dabbleUntil = Time.time + 1.2f + (float)rnd.NextDouble() * 1.5f;
                        dk.nextDabble = dk.dabbleUntil + 4f + (float)rnd.NextDouble() * 10f;
                        g.Creatures.RingAt(dk.pos + Vector3.up * 0.03f, 0.7f);
                    }
                }
                dk.pos.y = pond.level;
                float bob = Mathf.Sin(Time.time * 1.7f + dk.pos.x) * 0.006f;
                float tip = Time.time < dk.dabbleUntil && !night ? 70f : 0f;
                var m = Matrix4x4.TRS(dk.pos + Vector3.up * bob, Quaternion.Euler(0f, dk.yaw, 0f) * Quaternion.Euler(tip, 0f, 0f), Vector3.one);
                if (dk.goose) { geeseDraw.Add(m); GeeseShown++; if (GeeseShown == 1) FirstGoose = dk.pos; }
                else { (dk.male ? drakes : hens).Add(m); DucksShown++; }
            }
        }

        void Frogs(Pond pond, Vector3 cp, bool paused)
        {
            var g = EvolutionGame.Instance;
            foreach (var f in pond.frogs)
            {
                if (Time.time < f.hiddenUntil) continue;
                bool close = (f.pos - cp).sqrMagnitude < 3.5f * 3.5f && !Test;
                foreach (var p in g.Sim.AliveNow) { if (close) break; var pp = WorldView.ToWorld(world, p.pos); if ((pp - f.pos).sqrMagnitude < 5f * 5f) close = true; }
                if (close && !paused)
                {
                    // plop: in it goes
                    f.hiddenUntil = Time.time + 40f + (float)rnd.NextDouble() * 60f;
                    g.Creatures.RingAt(new Vector3(f.pos.x, pond.level + 0.03f, f.pos.z), 0.6f);
                    AudioManager.Instance?.PlaySynthAt(SfxSynth.Plip(2), f.pos, 0.35f, 1.1f, 30f);
                    continue;
                }
                frogs.Add(Matrix4x4.TRS(new Vector3(f.pos.x, pond.level + 0.035f, f.pos.z), Quaternion.Euler(0f, f.yaw, 0f), Vector3.one));
                if (FrogsShown == 0) FirstFrog = new Vector3(f.pos.x, pond.level + 0.035f, f.pos.z);
                FrogsShown++;
            }
        }

        void Draw(Mesh mesh, List<Matrix4x4> list)
        {
            if (list.Count == 0 || mesh == null) return;
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
            Graphics.RenderMeshInstanced(rp, mesh, 0, list);
            list.Clear();
        }

        // ------------------------------------------------------------ meshes

        internal static void Ellipsoid(List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t, Vector3 centre, Vector3 rad, System.Func<Vector3, Color> colour, int seg = 10, int rings = 7)
        {
            int i0 = v.Count;
            for (int r = 0; r <= rings; r++)
            {
                float th = Mathf.PI * r / rings;
                for (int s = 0; s <= seg; s++)
                {
                    float ph = 2f * Mathf.PI * s / seg;
                    var u = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(centre + Vector3.Scale(u, rad));
                    n.Add(new Vector3(u.x / rad.x, u.y / rad.y, u.z / rad.z).normalized);
                    c.Add(colour(u).linear);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = i0 + r * (seg + 1) + s, b = a + seg + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
        }

        internal static Mesh Build(string name, List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>A mallard sitting on the water (waterline at y = 0): drake with a green head, chestnut breast and grey
        /// flanks, or a mottled brown hen.</summary>
        static Mesh DuckMesh(bool male)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color flank = male ? new Color(0.62f, 0.6f, 0.56f) : new Color(0.48f, 0.36f, 0.22f);
            Color back = male ? new Color(0.3f, 0.27f, 0.24f) : new Color(0.36f, 0.26f, 0.16f);
            Color breast = male ? new Color(0.42f, 0.24f, 0.16f) : new Color(0.52f, 0.4f, 0.26f);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.03f, 0f), new Vector3(0.11f, 0.08f, 0.2f), u => u.z > 0.55f ? breast : u.y > 0.45f ? back : flank);
            // tail
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.07f, -0.19f), new Vector3(0.04f, 0.025f, 0.06f), u => male ? new Color(0.12f, 0.12f, 0.12f) : back, 6, 4);
            // neck and head
            Color head = male ? new Color(0.08f, 0.3f, 0.14f) : new Color(0.44f, 0.33f, 0.2f);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.12f, 0.14f), new Vector3(0.035f, 0.06f, 0.035f), u => u.y < -0.5f && male ? new Color(0.9f, 0.9f, 0.88f) : head, 7, 5);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.185f, 0.16f), new Vector3(0.042f, 0.04f, 0.052f), u => head, 8, 6);
            // bill
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.175f, 0.225f), new Vector3(0.02f, 0.01f, 0.035f), u => male ? new Color(0.85f, 0.75f, 0.2f) : new Color(0.7f, 0.45f, 0.2f), 6, 4);
            // eyes
            Ellipsoid(v, n, c, t, new Vector3(0.036f, 0.195f, 0.18f), Vector3.one * 0.007f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            Ellipsoid(v, n, c, t, new Vector3(-0.036f, 0.195f, 0.18f), Vector3.one * 0.007f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            return Build(male ? "Drake" : "Hen", v, n, c, t);
        }

        /// <summary>A greylag goose, about 80 cm: grey-brown with pale-edged feathers, a white stern, orange bill.</summary>
        static Mesh GooseMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color grey = new Color(0.47f, 0.44f, 0.4f), dark = new Color(0.33f, 0.3f, 0.27f), pale = new Color(0.72f, 0.7f, 0.66f);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.05f, 0f), new Vector3(0.19f, 0.14f, 0.36f), u => u.z < -0.7f && u.y < 0.2f ? new Color(0.9f, 0.9f, 0.88f) : u.y > 0.2f && Mathf.Sin(u.z * 30f) > 0.6f ? pale : u.y > 0.35f ? dark : grey, 12, 8);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.13f, -0.34f), new Vector3(0.07f, 0.04f, 0.09f), u => new Color(0.88f, 0.88f, 0.86f), 6, 4);       // the white stern
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.25f, 0.27f), new Vector3(0.045f, 0.16f, 0.05f), u => grey * 1.05f, 7, 6);       // long neck
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.42f, 0.31f), new Vector3(0.05f, 0.05f, 0.07f), u => grey, 8, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.405f, 0.4f), new Vector3(0.022f, 0.018f, 0.05f), u => new Color(0.9f, 0.52f, 0.22f), 6, 4);    // orange bill
            Ellipsoid(v, n, c, t, new Vector3(0.042f, 0.43f, 0.34f), Vector3.one * 0.008f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            Ellipsoid(v, n, c, t, new Vector3(-0.042f, 0.43f, 0.34f), Vector3.one * 0.008f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            return Build("Goose", v, n, c, t);
        }

        /// <summary>A frog squatting on a pad, about 7 cm long: green-brown back, paler throat, two bulging eyes.</summary>
        static Mesh FrogMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color backC = new Color(0.3f, 0.4f, 0.15f), belly = new Color(0.72f, 0.7f, 0.5f);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.018f, 0f), new Vector3(0.024f, 0.017f, 0.036f), u => u.y > -0.2f ? (Mathf.PerlinNoise(u.x * 6f, u.z * 6f) > 0.6f ? backC * 0.6f : backC) : belly, 8, 6);
            Ellipsoid(v, n, c, t, new Vector3(0f, 0.022f, 0.03f), new Vector3(0.02f, 0.013f, 0.018f), u => u.y > -0.3f ? backC : belly, 7, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                Ellipsoid(v, n, c, t, new Vector3(s * 0.012f, 0.034f, 0.033f), Vector3.one * 0.0065f, u => u.z > 0.3f ? new Color(0.05f, 0.04f, 0.02f) : new Color(0.75f, 0.6f, 0.2f), 6, 4);
                // folded hind legs
                Ellipsoid(v, n, c, t, new Vector3(s * 0.024f, 0.008f, -0.018f), new Vector3(0.01f, 0.008f, 0.026f), u => backC * 0.9f, 6, 4);
            }
            return Build("Frog", v, n, c, t);
        }
    }
}
