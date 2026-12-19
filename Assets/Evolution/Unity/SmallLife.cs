using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>The small life near the watcher: bees working the flowers on warm days, a hedgehog snuffling through
    /// the grass at dusk (it rolls into a ball when someone comes close), and squirrels in the trees that run across
    /// the ground, dash up a trunk and sit there. Looks only; nothing of it is in the simulation.</summary>
    public partial class SmallLife : MonoBehaviour
    {
        World world;
        System.Random rnd;
        Mesh bee, beeWings, hedgehog, hedgeBall, squirrel, nut;
        Material mat;
        MaterialPropertyBlock props;
        readonly List<Matrix4x4> nuts = new List<Matrix4x4>(), bees = new List<Matrix4x4>(), wings = new List<Matrix4x4>(), hogs = new List<Matrix4x4>(), balls = new List<Matrix4x4>(), squirrels = new List<Matrix4x4>();

        class Bee { public Vector3 pos, to; public float rest; }
        readonly List<Bee> swarm = new List<Bee>();
        Vector3 beeCentre; bool beesOut;

        class Hog { public Vector3 pos; public float yaw, pause, curledUntil; public bool placed; }
        readonly Hog hog = new Hog();

        class Squirrel { public Vector3 pos; public Vector3 tree; public float trunk = 0.2f, yaw, state, until, climb, height; public int mode; }      // mode 0 on the ground, 1 going up, 2 sitting up the trunk, 3 coming down
        readonly List<Squirrel> squirrelsOut = new List<Squirrel>();
        Vector3 squirrelCentre; bool squirrelsPlaced;

        public static bool Test, TestSquirrelGround, TestHold, TestCache;
        public static int NutsCached;
        bool Caching => TestCache || world.DayOfYear > 180f && world.DayOfYear < 262f;      // for the visual test: everything out whatever the season and hour
        public static int BeesShown, HogsShown, SquirrelsShown;
        public static Vector3 FirstBee, FirstHog, FirstSquirrel, FirstSquirrelTree;

        public void Init(World w)
        {
            world = w;
            rnd = new System.Random(w.seed + 313);
            bee = BeeMesh(); beeWings = WingsMesh(); hedgehog = HogMesh(false); hedgeBall = HogMesh(true); squirrel = SquirrelMesh(); nut = NutMesh();
            mat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "SmallLife" };
            mat.SetFloat("_UseVertexColor", 1f); mat.SetColor("_Color", Color.white); mat.SetFloat("_Glossiness", 0.15f);
            props = new MaterialPropertyBlock(); props.SetFloat("_InstAmbient", 1f);
            InitNight();      // after the material: the moths' material is made from it
        }

        void Update()
        {
            var cam = Camera.main;
            var g = EvolutionGame.Instance;
            if (cam == null || world == null || g == null || g.Sim == null || SpaceView.Active) return;
            Vector3 cp = cam.transform.position;
            var c2 = new Vec2(cp.x, cp.z);
            if (cp.y - world.HeightAt(c2) > 30f) { beesOut = false; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.5f);
            bool paused = TestHold || g.CurrentSpeed() <= 0f && !Test && !TestNight;
            float h = world.HourOfDay, d = world.DayOfYear;
            float temp = world.TemperatureAt(c2);
            BeesShown = HogsShown = SquirrelsShown = 0;

            bool beeTime = Test || (d > 25f && d < 200f && h > 9f && h < 18f && temp > 13f && !world.raining && world.wind < 0.7f);
            if (beeTime) Bees(cp, dt, paused); else beesOut = false;
            bool hogTime = Test || (d > 40f && d < 250f && (h > 19.5f || h < 5f) && temp > 6f);
            if (hogTime) Hedgehog(cp, dt, paused); else hog.placed = false;
            bool squirrelTime = Test || (h > 6.5f && h < 18.5f && !world.storm && world.snow < 0.6f);
            if (squirrelTime) Squirrels(cp, dt, paused); else squirrelsPlaced = false;

            Draw(bee, bees); Draw(beeWings, wings); Draw(hedgehog, hogs); Draw(hedgeBall, balls); Draw(squirrel, squirrels); Draw(nut, nuts);
            Night(cp, dt, paused, h, d, temp);
            Webs(cp, h, d);
        }

        bool PersonNear(Vector3 at, float r)
        {
            var c = new Vec2(at.x, at.z);
            foreach (var p in EvolutionGame.Instance.Sim.AliveNow) if (Vec2.SqrDist(p.pos, c) < r * r) return true;
            return false;
        }

        Vector3 GroundAt(Vec2 q, float lift) => new Vector3(q.x, world.HeightAt(q) + lift, q.y);

        // ------------------------------------------------------------ bees

        void Bees(Vector3 cp, float dt, bool paused)
        {
            // a patch of flowering grass near the camera
            if (!beesOut || (new Vector2(beeCentre.x - cp.x, beeCentre.z - cp.z)).sqrMagnitude > 25f * 25f)
            {
                swarm.Clear(); beesOut = false;
                for (int k = 0; k < 12 && !beesOut; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 4f + (float)rnd.NextDouble() * 10f;
                    var q = new Vec2(cp.x + Mathf.Cos(a) * r, cp.z + Mathf.Sin(a) * r);
                    if (world.BiomeAt(q) != Biome.Grassland && !Test || world.IsWaterAt(q)) continue;
                    beeCentre = GroundAt(q, 0f); beesOut = true;
                }
                if (!beesOut) return;
                int n = 8 + rnd.Next(8);
                for (int i = 0; i < n; i++) { var b = new Bee { pos = FlowerSpot() }; b.to = b.pos; swarm.Add(b); }
            }
            foreach (var b in swarm)
            {
                if (!paused)
                {
                    Vector3 to = b.to - b.pos;
                    if (to.sqrMagnitude < 0.0025f)
                    {
                        b.rest -= dt;      // working a flower
                        if (b.rest <= 0f) { b.to = rnd.NextDouble() < 0.7 ? b.pos + new Vector3((float)rnd.NextDouble() * 1.6f - 0.8f, 0f, (float)rnd.NextDouble() * 1.6f - 0.8f) : FlowerSpot(); b.to.y = world.HeightAt(new Vec2(b.to.x, b.to.z)) + 0.15f + (float)rnd.NextDouble() * 0.35f; b.rest = 0.6f + (float)rnd.NextDouble() * 2.5f; }
                    }
                    else b.pos = Vector3.MoveTowards(b.pos, b.to, dt * 1.8f);
                }
                Vector3 fly = b.to - b.pos; fly.y = 0f;
                float yaw = fly.sqrMagnitude > 1e-4f ? Mathf.Atan2(fly.x, fly.z) * Mathf.Rad2Deg : (b.pos.x * 37f) % 360f;
                float hover = Mathf.Sin(Time.time * 9f + b.pos.x * 5f) * 0.01f;
                var m = Matrix4x4.TRS(b.pos + Vector3.up * hover, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                bees.Add(m);
                // wings a blur: drawn at a random beat angle each frame
                wings.Add(m * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, ((int)(Time.time * 60f + b.pos.z * 13f) % 2 == 0) ? 25f : -25f)));
                if (BeesShown == 0) FirstBee = b.pos;
                BeesShown++;
            }
        }

        Vector3 FlowerSpot()
        {
            var q = new Vec2(beeCentre.x + ((float)rnd.NextDouble() * 2f - 1f) * 5f, beeCentre.z + ((float)rnd.NextDouble() * 2f - 1f) * 5f);
            return GroundAt(q, 0.15f + (float)rnd.NextDouble() * 0.35f);
        }

        // ------------------------------------------------------------ hedgehog

        void Hedgehog(Vector3 cp, float dt, bool paused)
        {
            var g = EvolutionGame.Instance;
            if (!hog.placed || (new Vector2(hog.pos.x - cp.x, hog.pos.z - cp.z)).sqrMagnitude > 45f * 45f)
            {
                for (int k = 0; k < 12; k++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Test ? 3f + (float)rnd.NextDouble() * 3f : 8f + (float)rnd.NextDouble() * 25f;
                    var q = new Vec2(cp.x + Mathf.Cos(a) * r, cp.z + Mathf.Sin(a) * r);
                    var bi = world.BiomeAt(q);
                    if ((bi != Biome.Grassland && bi != Biome.Forest) || world.IsWaterAt(q)) continue;
                    hog.pos = GroundAt(q, 0f); hog.yaw = (float)rnd.NextDouble() * 360f; hog.placed = true; hog.pause = 0f;
                    break;
                }
                if (!hog.placed) return;
            }
            bool scared = !Test && (PersonNear(hog.pos, 3f) || (new Vector2(hog.pos.x - cp.x, hog.pos.z - cp.z)).sqrMagnitude < 1.5f * 1.5f);
            if (scared) hog.curledUntil = Time.time + 20f;
            if (Time.time < hog.curledUntil)
            {
                balls.Add(Matrix4x4.TRS(hog.pos + Vector3.up * 0.07f, Quaternion.Euler(0f, hog.yaw, 0f), Vector3.one));
            }
            else
            {
                if (!paused)
                {
                    // snuffling along: a few steps, a stop to nose in the grass, a turn
                    hog.pause -= dt;
                    if (hog.pause <= 0f)
                    {
                        var fwd = Quaternion.Euler(0f, hog.yaw, 0f) * Vector3.forward;
                        var next = hog.pos + fwd * 0.25f * dt;
                        var n2 = new Vec2(next.x, next.z);
                        if (world.IsWaterAt(n2)) hog.yaw += 120f; else hog.pos = GroundAt(n2, 0f);
                        if (rnd.NextDouble() < dt * 0.4) { hog.pause = 0.8f + (float)rnd.NextDouble() * 2.5f; hog.yaw += ((float)rnd.NextDouble() - 0.5f) * 90f; }
                    }
                }
                float sniff = hog.pause > 0f ? Mathf.Sin(Time.time * 12f) * 3f : 0f;
                hogs.Add(Matrix4x4.TRS(hog.pos, Quaternion.Euler(sniff, hog.yaw, 0f), Vector3.one));
            }
            FirstHog = hog.pos;
            HogsShown++;
        }

        // ------------------------------------------------------------ squirrels

        void Squirrels(Vector3 cp, float dt, bool paused)
        {
            if (!squirrelsPlaced || (new Vector2(squirrelCentre.x - cp.x, squirrelCentre.z - cp.z)).sqrMagnitude > 30f * 30f)
            {
                squirrelsOut.Clear(); squirrelsPlaced = true; squirrelCentre = cp;
                var trees = new List<Vector3>(); radii.Clear();
                // the trunks of the woods as drawn: obstacles of trunk size standing in forest
                ObstacleMap.Near(cp.x, cp.z, 40f, obstacles);
                foreach (var o in obstacles)
                {
                    if (o.z < 0.12f || o.z > 0.45f) continue;      // trunk-sized, not a boulder
                    var q = new Vec2(o.x, o.y);
                    if (world.BiomeAt(q) != Biome.Forest) continue;
                    var gp = GroundAt(q, 0f);
                    trees.Add(new Vector3(gp.x, gp.y, gp.z)); radii.Add(o.z);
                    if (trees.Count >= 30) break;
                }
                foreach (var n in world.NodesNear(new Vec2(cp.x, cp.z), 40)) { if (trees.Count >= 30) break; if (n.alive && n.kind == NodeKind.Tree) { trees.Add(GroundAt(n.pos, 0f)); radii.Add(0.25f); } }
                if (trees.Count < 2) return;
                int count = Mathf.Min(trees.Count / 4 + 1, 3);
                for (int i = 0; i < count; i++)
                {
                    int ti = rnd.Next(trees.Count); var t = trees[ti];
                    squirrelsOut.Add(new Squirrel { tree = t, trunk = radii[ti], pos = t + new Vector3(0.25f, 0f, 0f), mode = 2, height = 2f + (float)rnd.NextDouble() * 3f, climb = 2f, until = Time.time + 2f + (float)rnd.NextDouble() * 6f });
                }
                treeList = trees;
            }
            foreach (var s in squirrelsOut)
            {
                float now = Time.time;
                if (TestSquirrelGround && s.mode != 0 && s.mode != 4) { s.mode = 0; s.climb = 0f; s.pos = s.tree + new Vector3(1.4f, 0f, 0.8f); s.pos.y = world.HeightAt(new Vec2(s.pos.x, s.pos.z)); s.until = 0f; }
                bool scared = !Test && PersonNear(s.pos, 6f);
                if (!paused)
                {
                    if (scared && s.mode == 0) { s.mode = 1; }      // up the nearest trunk
                    switch (s.mode)
                    {
                        case 0:
                            {
                                Vector3 to = s.tree - s.pos; to.y = 0f;
                                if (to.magnitude < 0.3f) { s.mode = 1; break; }
                                // autumn: stopping to bury a nut for the winter
                                if (Caching && now > s.until && (TestCache || rnd.NextDouble() < dt * 0.2)) { s.mode = 4; s.until = now + 2f + (float)rnd.NextDouble() * 2f; break; }
                                // bounding across the ground in short dashes
                                if (now > s.until) { s.pos += to.normalized * Mathf.Min(to.magnitude, 2.6f * dt); s.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; if (rnd.NextDouble() < dt * 0.8) s.until = now + 0.4f + (float)rnd.NextDouble(); }
                                s.pos.y = world.HeightAt(new Vec2(s.pos.x, s.pos.z));
                                break;
                            }
                        case 1:
                            s.climb = Mathf.MoveTowards(s.climb, s.height, dt * 2.2f);
                            if (s.climb >= s.height) { s.mode = 2; s.until = now + 3f + (float)rnd.NextDouble() * 8f; }
                            break;
                        case 2:
                            if (now > s.until && !scared) s.mode = 3;
                            break;
                        case 4:
                            if (now > s.until && !TestCache) { s.mode = 0; s.until = now + 0.3f; }
                            break;
                        case 3:
                            s.climb = Mathf.MoveTowards(s.climb, 0f, dt * 2.6f);
                            if (s.climb <= 0f && treeList != null && treeList.Count > 0) { s.mode = 0; int ti = rnd.Next(treeList.Count); s.tree = treeList[ti]; s.trunk = radii[ti]; s.until = now + 0.5f; }
                            break;
                    }
                }
                Matrix4x4 m;
                if (s.mode == 0) m = Matrix4x4.TRS(s.pos, Quaternion.Euler(0f, s.yaw, 0f), Vector3.one);
                else if (s.mode == 4)
                {
                    // nose down, scrabbling at the ground with a nut in front of it
                    m = Matrix4x4.TRS(s.pos, Quaternion.Euler(0f, s.yaw, 0f) * Quaternion.Euler(22f + Mathf.Sin(now * 16f) * 7f, 0f, 0f), Vector3.one);
                    var fwd = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward;
                    var nutAt = s.pos + fwd * 0.12f; nutAt.y = world.HeightAt(new Vec2(nutAt.x, nutAt.z)) + 0.008f;
                    nuts.Add(Matrix4x4.TRS(nutAt, Quaternion.Euler(0f, s.yaw * 2f, 0f), Vector3.one));
                    NutsCached++;
                }
                else
                {
                    // on the trunk: head up (or down coming down), clinging to the bark on the side away from the tree's middle
                    Vector3 at = s.tree + new Vector3(s.trunk + 0.05f, s.climb, 0f);      // clinging to the bark, not inside the trunk
                    m = Matrix4x4.TRS(at, Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(s.mode == 3 ? 80f : -80f, 0f, 0f), Vector3.one);
                    s.pos = at;
                }
                squirrels.Add(m);
                if (SquirrelsShown == 0) { FirstSquirrel = s.pos; FirstSquirrelTree = s.tree; }
                SquirrelsShown++;
            }
        }
        List<Vector3> treeList; readonly List<float> radii = new List<float>(); readonly List<Vector3> obstacles = new List<Vector3>();

        void Draw(Mesh mesh, List<Matrix4x4> list)
        {
            if (list.Count == 0 || mesh == null) return;
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
            Graphics.RenderMeshInstanced(rp, mesh, 0, list);
            list.Clear();
        }

        // ------------------------------------------------------------ meshes

        static Mesh BeeMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color amber = new Color(0.85f, 0.6f, 0.12f), black = new Color(0.06f, 0.05f, 0.04f);
            // abdomen striped, thorax fuzzy brown, small dark head
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0f, -0.006f), new Vector3(0.0045f, 0.0045f, 0.0075f), u => Mathf.Repeat(u.z * 2.5f + 0.2f, 1f) < 0.5f ? amber : black, 7, 5);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.0005f, 0.004f), Vector3.one * 0.0038f, u => new Color(0.45f, 0.32f, 0.15f), 6, 4);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0f, 0.0085f), Vector3.one * 0.0026f, u => black, 5, 4);
            return PondLife.Build("Bee", v, n, c, t);
        }

        static Mesh WingsMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color wing = new Color(0.82f, 0.85f, 0.88f);
            for (int s = -1; s <= 1; s += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.006f, 0.004f, 0.002f), new Vector3(0.006f, 0.0005f, 0.0035f), u => wing, 6, 3);
            return PondLife.Build("BeeWings", v, n, c, t);
        }

        /// <summary>A hedgehog, about 22 cm long: a mound of brown-grey spines with pale tips, a pointed snout and dark
        /// little feet; curled, a spiny ball.</summary>
        static Mesh HogMesh(bool curled)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            System.Func<Vector3, Color> spines = u =>
            {
                float speck = Mathf.PerlinNoise(u.x * 9f + 3f, u.z * 9f + u.y * 7f);
                return speck > 0.62f ? new Color(0.6f, 0.53f, 0.43f) : new Color(0.27f, 0.21f, 0.15f);      // brown spines with paler tips, not cream
            };
            if (curled) { PondLife.Ellipsoid(v, n, c, t, Vector3.zero, new Vector3(0.075f, 0.07f, 0.08f), spines, 12, 8); Spines(v, n, c, t, Vector3.zero, new Vector3(0.075f, 0.07f, 0.08f), true); return PondLife.Build("HedgehogBall", v, n, c, t); }
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.055f, 0f), new Vector3(0.075f, 0.06f, 0.11f), u => u.y < -0.3f ? new Color(0.5f, 0.42f, 0.32f) : spines(u), 12, 8);
            Spines(v, n, c, t, new Vector3(0f, 0.055f, 0f), new Vector3(0.075f, 0.06f, 0.11f), false);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.04f, 0.115f), new Vector3(0.028f, 0.026f, 0.045f), u => new Color(0.55f, 0.45f, 0.35f), 8, 5);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.038f, 0.16f), Vector3.one * 0.008f, u => new Color(0.05f, 0.04f, 0.04f), 5, 3);
            for (int s = -1; s <= 1; s += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.016f, 0.05f, 0.125f), Vector3.one * 0.005f, u => new Color(0.03f, 0.03f, 0.03f), 5, 3);
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.04f, 0.008f, f * 0.05f), new Vector3(0.012f, 0.008f, 0.016f), u => new Color(0.2f, 0.15f, 0.12f), 5, 3);
            return PondLife.Build("Hedgehog", v, n, c, t);
        }

        /// <summary>A hazelnut: a brown shell with a paler cap where it sat in its husk.</summary>
        static Mesh NutMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.008f, 0f), new Vector3(0.008f, 0.009f, 0.008f), u => u.y < -0.5f ? new Color(0.62f, 0.52f, 0.38f) : new Color(0.42f, 0.27f, 0.13f), 7, 5);
            return PondLife.Build("Nut", v, n, c, t);
        }

        /// <summary>The spines: a few hundred thin spikes standing out of the back, swept backwards, dark with pale tips.</summary>
        static void Spines(List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t, Vector3 centre, Vector3 rad, bool all)
        {
            var sr = new System.Random(5);
            Color dark = new Color(0.24f, 0.18f, 0.13f).linear, pale = new Color(0.72f, 0.66f, 0.55f).linear;
            for (int i = 0; i < 420; i++)
            {
                // a point on the shell (above the flanks only, unless rolled up), its outward normal
                var u = new Vector3((float)sr.NextDouble() * 2f - 1f, (float)sr.NextDouble() * 2f - 1f, (float)sr.NextDouble() * 2f - 1f);
                if (u.sqrMagnitude > 1f || u.sqrMagnitude < 0.01f) { i--; continue; }
                u.Normalize();
                if (!all && (u.y < -0.15f || u.z > 0.75f)) continue;       // not on the belly or the face
                Vector3 at = centre + Vector3.Scale(u, rad) * 0.97f;
                Vector3 nrm = new Vector3(u.x / rad.x, u.y / rad.y, u.z / rad.z).normalized;
                Vector3 dir = (nrm + (all ? Vector3.zero : Vector3.back * 0.9f)).normalized;      // swept back over the body
                float len = 0.016f + (float)sr.NextDouble() * 0.008f, w = 0.0016f;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized * w, up2 = Vector3.Cross(dir, side).normalized * w;
                int i0 = v.Count;
                v.Add(at + side); v.Add(at - side * 0.5f + up2); v.Add(at - side * 0.5f - up2); v.Add(at + dir * len);
                n.Add(side.normalized); n.Add((up2 - side * 0.5f).normalized); n.Add((-up2 - side * 0.5f).normalized); n.Add(dir);
                bool tipPale = sr.NextDouble() < 0.6;
                c.Add(dark); c.Add(dark); c.Add(dark); c.Add(tipPale ? pale : dark);
                t.AddRange(new[] { i0, i0 + 1, i0 + 3, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0, i0 + 3 });
                t.AddRange(new[] { i0, i0 + 3, i0 + 1, i0 + 1, i0 + 3, i0 + 2, i0 + 2, i0 + 3, i0 });      // both faces: they are thin
            }
        }

        /// <summary>A red squirrel, nose along +z, feet at y = 0: slim russet body, pale belly, tufted ears and a big
        /// bushy tail curled up over its back.</summary>
        static Mesh SquirrelMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color fur = new Color(0.46f, 0.26f, 0.14f), belly = new Color(0.9f, 0.85f, 0.75f);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.055f, 0f), new Vector3(0.035f, 0.04f, 0.075f), u => u.y < -0.3f ? belly : fur, 9, 6);
            PondLife.Ellipsoid(v, n, c, t, new Vector3(0f, 0.085f, 0.075f), new Vector3(0.026f, 0.026f, 0.03f), u => u.y < -0.4f ? belly : fur, 8, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.013f, 0.112f, 0.07f), new Vector3(0.005f, 0.012f, 0.004f), u => fur * 0.85f, 5, 3);
                PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.016f, 0.092f, 0.095f), Vector3.one * 0.004f, u => new Color(0.02f, 0.02f, 0.02f), 4, 3);
                PondLife.Ellipsoid(v, n, c, t, new Vector3(s * 0.025f, 0.02f, -0.03f), new Vector3(0.012f, 0.02f, 0.025f), u => fur * 0.9f, 5, 3);
            }
            // the tail: a chain of soft pieces sweeping back and up over the back
            for (int k = 0; k < 6; k++)
            {
                float a = k / 5f * Mathf.PI * 0.85f;
                var at = new Vector3(0f, 0.05f + Mathf.Sin(a) * 0.1f, -0.07f - Mathf.Cos(a) * 0.06f + k * 0.008f);
                PondLife.Ellipsoid(v, n, c, t, at, new Vector3(0.03f, 0.035f, 0.035f), u => fur * (0.85f + 0.15f * Mathf.PerlinNoise(u.x * 5f, u.y * 5f + k)), 7, 5);
            }
            return PondLife.Build("Squirrel", v, n, c, t);
        }
    }
}
