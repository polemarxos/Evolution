using System;
using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Everyday life of the later ages round the town nearest the camera: a hundred small scenes, each with the age it
    /// belongs to, the hours and the season it happens in, built once for the town and shown when the camera is close
    /// enough. Potters at the wheel and washerwomen at the river in the Bronze Age, windmills and maypoles in the age of
    /// mills, lamplighters and brass bands in the steam towns, joggers and ice-cream vans in the modern city, delivery
    /// drones and holograms later, and the starships at the end.
    /// </summary>
    public partial class AgeLife : MonoBehaviour
    {
        public class Vig
        {
            public string name; public int lo, hi; public Func<bool> when; public GameObject go; public Action<float> tick;
            public Vector3 at; public float range = 220f; public Vector3 look; public float view = 12f; public bool low;
            public int always;      // 0 not known yet, 1 there whatever the hour and season, 2 comes and goes
            public bool seenOff;    // its time was seen to be over at least once
            public Vector3 camDir;  // the way to look at it from, when it matters (out to sea from the shore); zero for any way
        }

        Simulation sim; World world; CreatureView cv;
        readonly List<Vig> vigs = new List<Vig>();
        GameObject root; string key = ""; Tribe tribe; int era; System.Random rnd;
        Vec2 centre; float townR; bool city; List<List<Vector3>> streets; float roadW;
        float check;
        public static AgeLife Instance { get; private set; }
        /// <summary>For the visual test: every scene shows whatever the hour and season.</summary>
        public static bool TestAll;
        /// <summary>The streets of the town in view (for tests and the weather moods).</summary>
        public List<List<Vector3>> Streets => streets;
        /// <summary>Round twenty-one: the scene's own moment has come (its hour, day or event), not merely \"always there\".</summary>
        public bool Happening(Vig v) { if (v == null || v.when == null) return false; bool keep = TestAll; TestAll = false; try { return v.when(); } finally { TestAll = keep; } }
        /// <summary>For the visual test: only the scene whose name starts with this is shown (night shots with every scene lit were far too slow).</summary>
        public static string TestOnly;
        public static int Shown, Built;
        public IReadOnlyList<Vig> Scenes => vigs;
        /// <summary>The town whose scenes are built now.</summary>
        public Tribe Town => tribe;

        public void Init(Simulation s) { sim = s; world = s.world; Instance = this; }

        float H => probeH >= 0f ? probeH : world.HourOfDay; float D => probeD >= 0f ? probeD : world.DayOfYear; int Wd => probeWd >= 0 ? probeWd : world.Day % 7;
        float probeH = -1f, probeD = -1f; int probeWd = -1;

        /// <summary>Is this scene simply there, whatever the hour, the day of the week and the season (a cathedral, a
        /// stall that never shuts)? Tried at eight made-up times; a scene seen to stop at least once always counts as
        /// coming and going. The "On now" list and the tour leave the always-there ones out.</summary>
        public bool AlwaysThere(Vig v)
        {
            if (v == null || v.when == null) return true;
            if (v.seenOff) return false;
            if (v.always == 0)
            {
                bool keep = TestAll; TestAll = false; bool all = true;
                try
                {
                    float[] hs = { 3f, 8.5f, 11f, 14.5f, 17f, 21f, 23.5f, 6f }; float[] ds = { 20f, 110f, 200f, 290f, 350f, 160f, 60f, 250f };
                    for (int i = 0; i < hs.Length && all; i++) { probeH = hs[i]; probeD = ds[i]; probeWd = i % 7; if (!v.when()) all = false; }
                }
                catch { all = false; }
                finally { probeH = probeD = -1f; probeWd = -1; TestAll = keep; }
                v.always = all ? 1 : 2;
            }
            return v.always == 1;
        }
        bool Night => H < 5.8f || H > 19.8f; bool Dusk => H > 17.3f && H < 20.5f; bool Day => H > 7f && H < 18.5f;
        bool Summer => D > 150 && D < 245; bool Winter => D > 330 || D < 50; bool Spring => D > 70 && D < 150; bool Autumn => D >= 245 && D <= 330;
        bool Dry => !world.raining; float Temp => world.TemperatureAt(centre);
        bool Has(Idea i) => sim.TribeHas(tribe.id, i);

        Vector3 lastGoodCam; Quaternion lastGoodRot = Quaternion.identity; public static int CameraRescues;
        /// <summary>A camera pushed to NaN (by anything) would leave every system working on a broken position: put it
        /// back where it last was.</summary>
        void LateUpdate0()
        {
            var cam = Camera.main; if (cam == null) return;
            var p = cam.transform.position; var r = cam.transform.rotation;
            bool bad = float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z) || Mathf.Abs(p.x) > 1e6f || Mathf.Abs(p.z) > 1e6f || float.IsNaN(r.x + r.y + r.z + r.w);
            if (bad) { cam.transform.SetPositionAndRotation(lastGoodCam, lastGoodRot); CameraRescues++; if (CameraRescues < 5) Debug.LogWarning($"[AgeLife] camera was at {p}, put back at {lastGoodCam}"); }
            else { lastGoodCam = p; lastGoodRot = r; }
        }

        int unloadIn;
        void Update()
        {
            LateUpdate0();
            if (unloadIn > 0 && --unloadIn == 0) Resources.UnloadUnusedAssets();
            var cam = Camera.main; var g = EvolutionGame.Instance;
            if (sim == null || cam == null || g == null || SpaceView.Active) { if (root != null) root.SetActive(false); return; }
            if (cv == null) cv = g.Creatures;
            check -= Time.unscaledDeltaTime;
            if (check <= 0f)
            {
                check = 1f;
                Vector3 cp = cam.transform.position; var c2 = new Vec2(cp.x, cp.z);
                // the town nearest the camera, of the Bronze Age on
                Tribe best = null; float bd = 900f * 900f; Vec2 bc = default;
                foreach (var t in sim.tribes)
                {
                    if (t.extinct || t.era < Era.BronzeAge) continue;
                    var c = CityView.Layout.TryGetValue(t.id, out var l) && CityView.HasCity(t.id) ? l.centre : t.home;
                    float d = Vec2.SqrDist(c, c2) * (tribe != null && t.id == tribe.id ? (TestAll ? 0.02f : 0.6f) : 1f);      // stay with the town in view unless another is clearly nearer (in the test grids: stay, a scene far out once made the town switch and rebuild mid-grid)
                    if (d < bd) { bd = d; best = t; bc = c; }
                }
                if (best == null) { if (root != null) root.SetActive(false); return; }
                bool hasCity = CityView.HasCity(best.id) && CityView.Layout.ContainsKey(best.id);
                string k = $"{best.id}|{(int)best.era}|{hasCity}|{(int)bc.x / 8},{(int)bc.y / 8}|{(hasCity ? CityView.Layout[best.id].lines.Count : 0)}";
                if (k != key) { key = k; Rebuild(best, bc, hasCity); }
                if (root != null) root.SetActive(true);
                Shown = 0;
                foreach (var v in vigs)
                {
                    bool now = v.when == null || TestAll || v.when();
                    if (!TestAll && !now) v.seenOff = true;
                    bool on = now && (v.at - cp).sqrMagnitude < v.range * v.range;
                    if (TestOnly != null && !v.name.StartsWith(TestOnly)) on = false;
                    if (v.go.activeSelf != on) v.go.SetActive(on);
                    if (on) Shown++;
                }
            }
            BuildSome(TestAll ? 100 : 2);
            UpdateMood();
            UpdateSky();
            float dt = Mathf.Min(Time.deltaTime, 0.25f);
            foreach (var v in vigs) if (v.tick != null && v.go != null && v.go.activeSelf) v.tick(dt);
        }

        void Rebuild(Tribe t, Vec2 c, bool hasCity)
        {
            if (root != null) { Destroy(root); unloadIn = 2; }      // the people's clothes meshes and the like are freed a moment later
            vigs.Clear();
            root = new GameObject("AgeLife"); root.transform.SetParent(transform, false);
            tribe = t; era = (int)t.era; centre = c; city = hasCity; rnd = new System.Random(t.id * 7919 + era * 31);
            if (hasCity) { var l = CityView.Layout[t.id]; townR = l.maxR; streets = l.lines; roadW = l.rw; }
            else { townR = 18f + Mathf.Sqrt(sim.Members(t.id).Count) * 4f; streets = null; roadW = 0f; }
            Built = 0;
            // built a few scenes a frame, so a new age or a new town doesn't stall the game
            pending = Builders().GetEnumerator(); Building = true;
        }
        IEnumerator<Action> pending;
        /// <summary>Still putting the town's scenes together (a few each frame).</summary>
        public static bool Building;
        void BuildSome(int n)
        {
            if (pending == null) return;
            for (int i = 0; i < n; i++)
            {
                if (!pending.MoveNext()) { pending = null; Building = false; Built = vigs.Count; try { AddOnlookers(); } catch (Exception e) { Debug.LogWarning($"AgeLife onlookers: {e.Message}"); } try { Conversations(); } catch (Exception e) { Debug.LogWarning($"AgeLife talk: {e.Message}"); } try { Grounding(); } catch (Exception e) { Debug.LogWarning($"AgeLife grounding: {e.Message}"); } try { Feelings(); } catch (Exception e) { Debug.LogWarning($"AgeLife faces: {e.Message}"); } DressForWeather(); return; }
                try { pending.Current(); }
                catch (Exception e) { Debug.LogWarning($"AgeLife {vigs.Count}: {e.Message}"); }
            }
            Built = vigs.Count;
        }

        IEnumerable<Action> Builders()
        {
            // Bronze and Iron towns
            yield return Potter; yield return Procession; yield return OxCart; yield return WellWater; yield return Press;
            yield return Threshing; yield return GooseChild; yield return OilLamps; yield return GateGuards; yield return Beacon;
            yield return NetMenders; yield return BreadOven; yield return Washerwomen; yield return Crier; yield return Donkey;
            // mills and print
            yield return Windmill; yield return SundayCrowd; yield return HarvestFire; yield return ShepherdFlock; yield return HayCart;
            yield return Busker; yield return Watchman; yield return Ducks; yield return Funeral; yield return RoofSnow;
            yield return WinterSmoke; yield return Caravan; yield return Juggler; yield return Maypole; yield return Shearing;
            foreach (var b in Round6Builders()) yield return b;
            foreach (var b in Round7Builders()) yield return b;
            foreach (var b in Round8Builders()) yield return b;
            foreach (var b in Round9Builders()) yield return b;
            foreach (var b in Round10Builders()) yield return b;
            foreach (var b in Round11Builders()) yield return b;
            foreach (var b in Round12Builders()) yield return b;
            foreach (var b in Round13Builders()) yield return b;
            foreach (var b in Round14Builders()) yield return b;
            foreach (var b in Round15Builders()) yield return b;
            foreach (var b in Round16Builders()) yield return b;
            foreach (var b in Round17Builders()) yield return b;
            foreach (var b in Round18Builders()) yield return b;
            foreach (var b in Round19Builders()) yield return b;
            foreach (var b in Round20Builders()) yield return b;
            foreach (var b in Round21Builders()) yield return b;
            foreach (var b in Round22Builders()) yield return b;
            foreach (var b in Round23Builders()) yield return b;
            foreach (var b in Round24Builders()) yield return b;
            foreach (var b in Round25Builders()) yield return b;
            foreach (var b in Round26Builders()) yield return b;
            foreach (var b in ModernBuilders()) yield return b;
            foreach (var b in SkyBuilders()) yield return b;
        }

        // ------------------------------------------------------------ helpers

        Vig V(string name, int lo, int hi, Func<bool> when, Vector3 at, float range = 220f)
        {
            if (era < lo || era > hi) return null;
            if (float.IsNaN(at.x + at.y + at.z) || float.IsInfinity(at.x + at.y + at.z)) return null;      // a spot that didn't work out
            var v = new Vig { name = name, lo = lo, hi = hi, when = when, at = at, range = range, look = at + Vector3.up * 1.2f };
            v.go = new GameObject(name); v.go.transform.SetParent(root.transform, false); v.go.transform.position = at;
            // clear the decorative trees and bushes off the spot (ground-level scenes only)
            if (Mathf.Abs(at.y - world.HeightAt(new Vec2(at.x, at.z))) < 2f) GetComponent<WorldView>()?.ClearDecor(new Vec2(at.x, at.z), 9f);
            v.go.SetActive(false);
            vigs.Add(v);
            return v;
        }
        bool In(int lo, int hi) => era >= lo && era <= hi;

        Vector3 G(Vec2 q, float lift = 0f) => new Vector3(q.x, world.HeightAt(q) + lift, q.y);
        float Sea => World.SeaLevel + world.seaRise;

        bool Clear(Vec2 q, float r)
        {
            if (!world.IsWalkable(q) || world.InCave(q) || world.BiomeAt(q) == Biome.Forest) return false;
            if (world.HeightAt(q) < Sea + 0.4f) return false;
            float h0 = world.HeightAt(q);
            for (int i = 0; i < 4; i++) if (Mathf.Abs(world.HeightAt(q + new Vec2(Mathf.Cos(i * 1.57f), Mathf.Sin(i * 1.57f)) * r) - h0) > r * 0.45f + 0.3f) return false;
            foreach (var s in world.structures) if (Vec2.SqrDist(s.pos, q) < (r + 4f) * (r + 4f)) return false;
            foreach (var n in world.NodesNear(q, r + 2f)) if (n.alive && (n.kind == NodeKind.Field || n.kind == NodeKind.Tree)) return false;
            foreach (var v in vigs) if (Vec2.SqrDist(new Vec2(v.at.x, v.at.z), q) < (r + 3f) * (r + 3f)) return false;
            if (Railway.NearAny(q, r + 5f)) return false;      // never across the railway
            return true;
        }

        /// <summary>A level, open spot between r0 and r1 from the town centre (outside the city blocks).</summary>
        Vec2 Spot(float r0, float r1, float clear = 3f)
        {
            if (city) { r0 += townR + 22f; r1 += townR + 22f; }      // clear of the outer blocks
            Vec2 q = default;
            for (int k = 0; k < 160; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = r0 + (float)rnd.NextDouble() * (r1 - r0);
                q = centre + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (Clear(q, clear)) return q;
                if (k == 80) clear *= 0.6f;
            }
            return q;
        }

        /// <summary>A spot by the water: the river bank or the sea shore nearest the town.</summary>
        bool Waterside(out Vec2 bank, out Vec2 water, float max = 260f)
        {
            bank = water = default; float best = max * max; bool found = false;
            foreach (var rv in world.rivers)
                for (int i = 0; i < rv.path.Count; i += 2)
                {
                    float d = Vec2.SqrDist(rv.path[i], centre); if (d > best || d < 25f * 25f) continue;
                    var dir = i + 1 < rv.path.Count ? rv.path[i + 1] - rv.path[i] : rv.path[i] - rv.path[i - 1];
                    var side = new Vec2(-dir.y, dir.x).Normalized;
                    var b = rv.path[i] + side * (rv.width[i] * 0.5f + 1.2f);
                    if (!world.IsWalkable(b) || world.InCave(b)) continue;
                    best = d; bank = b; water = rv.path[i]; found = true;
                }
            if (found) return true;
            for (int k = 0; k < 400; k++)
            {
                float a = k * 0.37f, r = 20f + k * 0.7f;
                var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (r > max) break;
                if (!world.IsWalkable(q)) continue;
                for (int j = 0; j < 8; j++)
                {
                    var w = q + new Vec2(Mathf.Cos(j * 0.785f), Mathf.Sin(j * 0.785f)) * 3f;
                    if (world.IsWaterAt(w) && world.HeightAt(q) > Sea + 0.15f) { bank = q; water = w; return true; }
                }
            }
            return false;
        }

        static Mesh cube, sph, cyl;
        static Mesh Prim(PrimitiveType t)
        {
            if (cube == null)
            {
                foreach (var pt in new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Cylinder })
                {
                    var tmp = GameObject.CreatePrimitive(pt); var m = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
                    if (pt == PrimitiveType.Cube) cube = m; else if (pt == PrimitiveType.Sphere) sph = m; else cyl = m;
                }
            }
            return t == PrimitiveType.Cube ? cube : t == PrimitiveType.Sphere ? sph : cyl;
        }

        static GameObject P(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadows = true)
        {
            var g = new GameObject(type.ToString());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
            g.AddComponent<MeshFilter>().sharedMesh = Prim(type);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        static GameObject Mesh(Transform parent, Mesh m, Material mat, Vector3 pos, float yaw = 0f, float scale = 1f)
        {
            var g = new GameObject(m.name); g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * scale;
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        static Material M(string tex, Color c, float gloss = 0.08f) => StructureVisuals.Mat(tex, 1f, c, gloss);
        static Material Wood => StructureVisuals.Mat("rough_wood", 1.5f, new Color(0.72f, 0.6f, 0.47f));
        static Material Planks => StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.8f, 0.68f, 0.52f));
        static Material Stone => StructureVisuals.Mat("stacked_stone_wall", 2f, new Color(0.82f, 0.8f, 0.76f));
        static Material Clay => StructureVisuals.Mat("clay_plaster", 0.8f, new Color(0.86f, 0.6f, 0.42f));
        static Material Cloth(Color c) => StructureVisuals.Mat("clay_plaster", 2f, c);
        static Material Metal(Color c) => StructureVisuals.Mat("rusty_metal_02", 1f, c, 0.45f);
        static Material Paint(Color c, float gloss = 0.5f) => StructureVisuals.Mat("clay_plaster", 4f, c, gloss, "Building", 1f);

        static Material vcMat;
        static Material VC { get { if (vcMat == null) { vcMat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "AgeLifeVC" }; vcMat.SetFloat("_UseVertexColor", 1f); vcMat.SetColor("_Color", Color.white); vcMat.SetFloat("_Glossiness", 0.12f); } return vcMat; } }

        /// <summary>A mesh of a few coloured blobs (geese, ducks, sheep, a dog).</summary>
        static Mesh Blobs(string name, params (Vector3 at, Vector3 r, Color c)[] parts)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            foreach (var p in parts) PondLife.Ellipsoid(v, n, c, t, p.at, p.r, _ => p.c, 10, 6);
            // (PondLife.Ellipsoid already stores linear colours)
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
        static Mesh goose, duck, sheep, dog, sheared;
        static void AnimalMeshes()
        {
            if (goose != null) return;
            Color w = new Color(0.95f, 0.94f, 0.9f), o = new Color(0.95f, 0.55f, 0.1f);
            goose = Blobs("Goose", (new Vector3(0, 0.32f, 0), new Vector3(0.17f, 0.15f, 0.3f), w), (new Vector3(0, 0.62f, 0.24f), new Vector3(0.04f, 0.2f, 0.04f), w),
                                   (new Vector3(0, 0.8f, 0.28f), new Vector3(0.05f, 0.05f, 0.08f), w), (new Vector3(0, 0.79f, 0.37f), new Vector3(0.02f, 0.02f, 0.05f), o),
                                   (new Vector3(0.07f, 0.08f, 0), new Vector3(0.015f, 0.09f, 0.015f), o), (new Vector3(-0.07f, 0.08f, 0), new Vector3(0.015f, 0.09f, 0.015f), o));
            Color dh = new Color(0.12f, 0.35f, 0.2f), db = new Color(0.5f, 0.42f, 0.32f);
            duck = Blobs("Duck", (new Vector3(0, 0.06f, 0), new Vector3(0.11f, 0.08f, 0.2f), db), (new Vector3(0, 0.17f, 0.15f), new Vector3(0.06f, 0.06f, 0.07f), dh),
                                 (new Vector3(0, 0.16f, 0.23f), new Vector3(0.025f, 0.015f, 0.05f), new Color(0.85f, 0.75f, 0.2f)));
            Color wool = new Color(0.74f, 0.7f, 0.62f), face = new Color(0.15f, 0.13f, 0.12f);
            sheep = Blobs("Sheep", (new Vector3(0, 0.62f, 0), new Vector3(0.36f, 0.32f, 0.55f), wool), (new Vector3(0, 0.72f, 0.58f), new Vector3(0.12f, 0.14f, 0.18f), face),
                                   (new Vector3(0.18f, 0.22f, 0.35f), new Vector3(0.04f, 0.24f, 0.04f), face), (new Vector3(-0.18f, 0.22f, 0.35f), new Vector3(0.04f, 0.24f, 0.04f), face),
                                   (new Vector3(0.18f, 0.22f, -0.35f), new Vector3(0.04f, 0.24f, 0.04f), face), (new Vector3(-0.18f, 0.22f, -0.35f), new Vector3(0.04f, 0.24f, 0.04f), face));
            sheared = Blobs("Sheared", (new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.22f, 0.5f), new Color(0.78f, 0.72f, 0.65f)), (new Vector3(0, 0.3f, 0.55f), new Vector3(0.11f, 0.12f, 0.17f), face));
            Color dc = new Color(0.45f, 0.3f, 0.17f);
            dog = Blobs("Dog", (new Vector3(0, 0.42f, 0), new Vector3(0.14f, 0.16f, 0.36f), dc), (new Vector3(0, 0.58f, 0.38f), new Vector3(0.1f, 0.1f, 0.13f), dc),
                               (new Vector3(0, 0.55f, 0.5f), new Vector3(0.05f, 0.05f, 0.08f), dc), (new Vector3(0, 0.55f, -0.38f), new Vector3(0.03f, 0.03f, 0.15f), dc),
                               (new Vector3(0.08f, 0.17f, 0.25f), new Vector3(0.03f, 0.18f, 0.03f), dc), (new Vector3(-0.08f, 0.17f, 0.25f), new Vector3(0.03f, 0.18f, 0.03f), dc),
                               (new Vector3(0.08f, 0.17f, -0.25f), new Vector3(0.03f, 0.18f, 0.03f), dc), (new Vector3(-0.08f, 0.17f, -0.25f), new Vector3(0.03f, 0.18f, 0.03f), dc));
        }

        int seedN;
        /// <summary>A person of the age (a passer-by body) standing at pos facing yaw, playing clip.</summary>
        GameObject Person(Transform parent, string clip, Vector3 local, float yaw, bool child = false)
        {
            if (cv == null) return null;
            int s = tribe.id * 100000 + era * 1000 + (seedN++);
            var go = child ? cv.MakeChildExtra(s, era, parent) : cv.MakeExtra(s, era, parent);
            if (go == null) return null;
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            float ph = (float)rnd.NextDouble();
            cv.PlayExtra(go, clip, ph);
            var ec = go.AddComponent<ExtraClip>(); ec.clip = clip; ec.phase = ph; ec.child = child;
            if (local.y < 0.15f) ContactShadow(go.transform, child ? 0.6f : 0.85f);      // round twenty-five: standing on the ground, not floating over it
            return go;
        }
        /// <summary>For the town weather: a person of this town's age added to a scene.</summary>
        public GameObject MakePerson(Transform parent, string clip, Vector3 local, float yaw, bool child = false) => Person(parent, clip, local, yaw, child);

        /// <summary>A path on the ground: a loop round c, or a line out from the town.</summary>
        List<Vector3> Loop(Vec2 c, float r, int n = 14)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f; l.Add(G(c + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r)); }
            return l;
        }
        List<Vector3> Line(Vec2 a, Vec2 b, int n = 12)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= n; i++) l.Add(G(a + (b - a) * (i / (float)n)));
            return l;
        }
        /// <summary>A street of the town, or a lane out of the village.</summary>
        List<Vector3> Street(int pick)
        {
            if (streets != null && streets.Count > 0)
            {
                var best = streets[Mathf.Abs(pick) % streets.Count];
                // the space-age maglev runs over the longest straight street: keep street scenes off that one (the
                // camera saw them from under the deck)
                if (era >= (int)Era.SpaceAge && streets.Count > 1)
                {
                    List<Vector3> longest = null; float ll = 0f;
                    foreach (var st in streets) { float len = st.Count >= 2 ? Vector3.Distance(st[0], st[st.Count - 1]) : 0f; if (len > ll) { ll = len; longest = st; } }
                    if (best == longest) best = streets[(Mathf.Abs(pick) + 1) % streets.Count];
                }
                if (best.Count >= 2) return best;
            }
            float a = pick * 1.3f;
            var from = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (townR * 0.4f);
            var to = centre + new Vec2(Mathf.Cos(a + 0.6f), Mathf.Sin(a + 0.6f)) * (townR + 40f);
            return Line(from, to);
        }
        float Lane => city ? roadW * 0.5f + 1.1f : 0f;

        Driver Walk(GameObject go, List<Vector3> path, float speed, float lane, float offset)
        {
            var d = go.AddComponent<Driver>(); d.points = path; d.speed = speed; d.lane = lane; d.offset = offset;
            return d;
        }

        ParticleSystem Smoke(Transform parent, Vector3 local, float rate, float size, Color c, float life = 6f, float speed = 0.9f)
        {
            var go = new GameObject("Smoke"); go.transform.SetParent(parent, false); go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = life; main.startSpeed = speed; main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = c; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300; main.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.15f; sh.rotation = new Vector3(-90, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0f, 1) }); col.color = gr;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            float wx = Mathf.Cos(world.windDir) * world.wind * 3f, wz = Mathf.Sin(world.windDir) * world.wind * 3f;
            vel.x = new ParticleSystem.MinMaxCurve(wx); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(wz);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            return ps;
        }
        ParticleSystem Fire(Transform parent, Vector3 local, float size)
        {
            var go = new GameObject("Fire"); go.transform.SetParent(parent, false); go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 0.8f; main.startSpeed = 1.2f * size; main.startSize = new ParticleSystem.MinMaxCurve(0.4f * size, 0.9f * size);
            main.startColor = new Color(1f, 0.6f, 0.25f, 0.9f); main.maxParticles = 200; main.gravityModifier = -0.15f;
            var em = ps.emission; em.rateOverTime = 40f * size;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.35f * size; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0), new GradientColorKey(new Color(0.9f, 0.25f, 0.05f), 1) }, new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) }); col.color = gr;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.FireParticleMaterial;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * size;
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 9f * size; l.intensity = 2.2f; l.shadows = LightShadows.None;
            go.AddComponent<FlameFlicker>();
            return ps;
        }
        Light Lamp(Transform parent, Vector3 local, Color c, float range, float intensity)
        {
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }
        static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
        static Material Glow(Color c) { if (!glows.TryGetValue(c, out var m) || m == null) glows[c] = m = CityView.Glow(c); return m; }
        static readonly Dictionary<Color, Material> clothMats = new Dictionary<Color, Material>();

        Vig Place(string name, int lo, int hi, Func<bool> when, float r0, float r1, float clear = 3f)
        {
            if (era < lo || era > hi) return null;
            var q = Spot(r0, r1, clear);
            return V(name, lo, hi, when, G(q));
        }
        float Yaw(Vector3 from, Vector3 to) { var d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // ============================================================ Bronze and Iron towns (1-15)

        void Potter()
        {
            var v = Place("01 potter's wheel", 2, 6, () => Day && !world.raining, 8f, 30f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.25f, 0.6f), new Vector3(0.5f, 0.5f, 0.4f));      // the seat
            var wheel = P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.62f, 0), new Vector3(0.55f, 0.03f, 0.55f)).transform;
            var pot = P(wheel, PrimitiveType.Sphere, Clay, new Vector3(0, 4.5f, 0), new Vector3(0.45f, 7f, 0.45f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.3f, 0), new Vector3(0.08f, 0.3f, 0.08f));
            for (int i = 0; i < 5; i++) P(tr, PrimitiveType.Sphere, Clay, new Vector3(0.9f + (i % 3) * 0.35f, 0.14f, -0.3f + (i / 3) * 0.4f), new Vector3(0.28f, 0.3f, 0.28f));
            Person(tr, "Sitting_Idle_Loop", new Vector3(0, 0.0f, 0.62f), 180f);
            v.tick = dt => wheel.Rotate(0, 400f * dt, 0, Space.Self);
            v.look = v.at + new Vector3(0, 0.7f, 0);
        }

        void Procession()
        {
            var v = Place("02 temple procession", 2, 4, () => world.Day % 12 == 0 && H > 9.5f && H < 12.5f, 10f, 25f); if (v == null) return;
            var path = Loop(new Vec2(v.at.x, v.at.z), 14f);
            for (int i = 0; i < 7; i++)
            {
                var p = Person(v.go.transform, "Walk_Formal_Loop", Vector3.zero, 0f);
                if (p == null) break;
                p.transform.SetParent(v.go.transform, true);
                Walk(p, path, 0.9f, 0f, i * 0.025f);
                if (i == 3)
                {
                    // the god carried on a litter
                    var lit = new GameObject("Litter").transform; lit.SetParent(p.transform, false); lit.localPosition = new Vector3(0, 1.75f, 0.1f);
                    P(lit, PrimitiveType.Cube, Planks, Vector3.zero, new Vector3(0.9f, 0.08f, 1.3f));
                    P(lit, PrimitiveType.Cylinder, Metal(new Color(0.85f, 0.65f, 0.3f)), new Vector3(0, 0.45f, 0), new Vector3(0.25f, 0.4f, 0.25f));
                    P(lit, PrimitiveType.Sphere, Metal(new Color(0.85f, 0.65f, 0.3f)), new Vector3(0, 0.95f, 0), new Vector3(0.25f, 0.25f, 0.25f));
                }
            }
            v.view = 18f;
        }

        void OxCart()
        {
            var v = Place("03 ox cart", 2, 5, () => Day, 4f, 20f); if (v == null || cv == null) return;
            var team = new GameObject("Team"); team.transform.SetParent(v.go.transform, false);
            var ox = cv.MakeSteed(team.transform, 41, true); if (ox == null) return;
            ox.Keep("Walk", 0.6f);
            var cart = new GameObject("Cart").transform; cart.SetParent(team.transform, false); cart.localPosition = new Vector3(0, 0, -2.6f);
            P(cart, PrimitiveType.Cube, Planks, new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.08f, 2.0f));
            P(cart, PrimitiveType.Cube, Planks, new Vector3(0.62f, 0.95f, 0), new Vector3(0.05f, 0.4f, 2.0f)); P(cart, PrimitiveType.Cube, Planks, new Vector3(-0.62f, 0.95f, 0), new Vector3(0.05f, 0.4f, 2.0f));
            for (int s = -1; s <= 1; s += 2) P(cart, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.8f, 0.55f, 0), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90));
            P(cart, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.6f, 1.6f), new Vector3(0.07f, 0.9f, 0.07f), new Vector3(80, 0, 0));
            for (int i = 0; i < 4; i++) P(cart, PrimitiveType.Sphere, Clay, new Vector3(-0.3f + (i % 2) * 0.6f, 1.05f, -0.5f + (i / 2) * 0.7f), new Vector3(0.4f, 0.5f, 0.4f));
            var man = Person(team.transform, "Walk_Loop", new Vector3(0.9f, 0, 1.2f), 0f);
            Walk(team, Street(3), 0.9f, Lane, 0.2f);
            v.range = 400f;
        }

        void WellWater()
        {
            var v = Place("04 drawing water", 2, 6, () => H > 6.5f && H < 10f || H > 16.5f && H < 19f, 6f, 22f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.42f, 0), new Vector3(1.5f, 0.42f, 1.5f));
            P(tr, PrimitiveType.Cylinder, M("rough_wood", new Color(0.03f, 0.04f, 0.05f)), new Vector3(0, 0.85f, 0), new Vector3(1.15f, 0.02f, 1.15f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 0.72f, 1.25f, 0), new Vector3(0.09f, 0.82f, 0.09f));
            var bar = P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 1.95f, 0), new Vector3(0.1f, 0.78f, 0.1f), new Vector3(0, 0, 90)).transform;
            var rope = P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.6f, 0.5f, 0.35f)), new Vector3(0, 1.4f, 0), new Vector3(0.015f, 0.55f, 0.015f), default, false).transform;
            var bucket = P(tr, PrimitiveType.Cylinder, Planks, new Vector3(0, 0.9f, 0), new Vector3(0.28f, 0.15f, 0.28f)).transform;
            Person(tr, "Idle_Loop", new Vector3(0, 0, 1.1f), 180f);
            var jar = Person(tr, "Idle_Talking_Loop", new Vector3(1.3f, 0, 0.6f), 230f);
            P(tr, PrimitiveType.Sphere, Clay, new Vector3(1.1f, 0.25f, 0.2f), new Vector3(0.35f, 0.5f, 0.35f));
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt; float y = 1.0f + Mathf.PingPong(tt * 0.25f, 0.85f) - 0.85f * 0.5f + 0.42f;
                bucket.localPosition = new Vector3(0, y, 0);
                rope.localPosition = new Vector3(0, (1.95f + y) * 0.5f, 0); rope.localScale = new Vector3(0.015f, (1.95f - y) * 0.5f, 0.015f);
                bar.localRotation = Quaternion.Euler(tt * 120f, 0, 90);
            };
        }

        void Press()
        {
            var v = Place("05 olive and grape press", 2, 5, () => Autumn && Day, 8f, 30f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.35f, 0), new Vector3(1.8f, 0.35f, 1.8f));
            P(tr, PrimitiveType.Cylinder, M("clay_plaster", new Color(0.35f, 0.12f, 0.2f)), new Vector3(0, 0.71f, 0), new Vector3(1.5f, 0.02f, 1.5f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-1.4f, 1.3f, 0), new Vector3(0.3f, 2.6f, 0.3f));
            var beam = new GameObject("Beam").transform; beam.SetParent(tr, false); beam.localPosition = new Vector3(-1.4f, 1.6f, 0);
            P(beam, PrimitiveType.Cube, Wood, new Vector3(1.8f, 0, 0), new Vector3(3.8f, 0.3f, 0.3f));
            P(beam, PrimitiveType.Cube, Stone, new Vector3(3.6f, -0.4f, 0), new Vector3(0.6f, 0.5f, 0.6f));
            for (int i = 0; i < 6; i++) P(tr, PrimitiveType.Sphere, Clay, new Vector3(2.3f + (i % 3) * 0.4f, 0.25f, -0.8f + (i / 3) * 0.5f), new Vector3(0.35f, 0.5f, 0.35f));
            Person(tr, "Push_Loop", new Vector3(2.4f, 0, 0.7f), 270f);
            float tt = 0f;
            v.tick = dt => { tt += dt; beam.localRotation = Quaternion.Euler(0, 0, -4f + Mathf.Sin(tt * 0.6f) * 4f); };
        }

        void Threshing()
        {
            var v = Place("06 threshing floor", 2, 5, () => D > 175 && D < 235 && Day && Dry, 15f, 40f, 6f); if (v == null || cv == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.05f, 0), new Vector3(9f, 0.06f, 9f));
            P(tr, PrimitiveType.Cylinder, M("clay_plaster", new Color(0.92f, 0.8f, 0.45f)), new Vector3(0, 0.12f, 0), new Vector3(8.2f, 0.04f, 8.2f));
            var rig = new GameObject("Ox").transform; rig.SetParent(tr, false);
            var ox = cv.MakeSteed(rig, 42, true); if (ox != null) ox.Keep("Walk", 0.5f);
            P(rig, PrimitiveType.Cube, Planks, new Vector3(0, 0.15f, -1.8f), new Vector3(1.2f, 0.08f, 0.8f));      // the threshing sledge
            Person(rig, "Walk_Loop", new Vector3(0.1f, 0.2f, -1.8f), 0f);
            float a = 0f;
            v.tick = dt => { a += dt * 0.22f; rig.localPosition = new Vector3(Mathf.Cos(a) * 2.8f, 0.12f, Mathf.Sin(a) * 2.8f); rig.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); };
            v.view = 14f;
        }

        void GooseChild()
        {
            var v = Place("07 child herding geese", 2, 6, () => Day && !Winter, 8f, 35f); if (v == null) return;
            AnimalMeshes();
            var flock = new GameObject("Flock").transform; flock.SetParent(v.go.transform, false);
            var child = Person(flock, "Walk_Loop", new Vector3(0, 0, -2.2f), 0f, true);
            var geese = new List<Transform>();
            for (int i = 0; i < 7; i++) geese.Add(Mesh(flock, goose, VC, new Vector3((i % 3 - 1) * 0.6f, 0, (i / 3) * 0.6f), 0f, 0.95f).transform);
            P(flock, PrimitiveType.Cylinder, Wood, new Vector3(0.35f, 0.9f, -2.0f), new Vector3(0.03f, 0.9f, 0.03f), new Vector3(25, 0, 0));
            Walk(flock.gameObject, Line(new Vec2(v.at.x - 18f, v.at.z), new Vec2(v.at.x + 18f, v.at.z + 6f)), 0.55f, 0f, 0.3f);
            float tt = 0f;
            v.tick = dt => { tt += dt; for (int i = 0; i < geese.Count; i++) geese[i].localRotation = Quaternion.Euler(Mathf.Sin(tt * 6f + i) * 4f, Mathf.Sin(tt * 0.7f + i) * 14f, 0); };
        }

        void OilLamps()
        {
            if (!In(2, 4)) return;
            // a little clay lamp burning by each doorway of the town after dark
            int n = 0;
            foreach (var s in world.structures)
            {
                if (s.tribe != tribe.id || !s.IsHome || s.kind == StructureKind.Cave || Vec2.Dist(s.pos, centre) > 120f || n >= 10) continue;
                var v = V("08 oil lamps " + n, 2, 4, () => Night || Dusk && H > 19f, G(s.pos + new Vec2(2.6f, 0.4f)), 160f); if (v == null) return;
                P(v.go.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.6f, 0), new Vector3(0.07f, 0.6f, 0.07f));
                P(v.go.transform, PrimitiveType.Sphere, Clay, new Vector3(0, 1.25f, 0), new Vector3(0.16f, 0.08f, 0.12f));
                P(v.go.transform, PrimitiveType.Sphere, Glow(new Color(1f, 0.7f, 0.3f) * 3f), new Vector3(0.06f, 1.33f, 0), new Vector3(0.03f, 0.06f, 0.03f), default, false);
                Lamp(v.go.transform, new Vector3(0, 1.45f, 0), new Color(1f, 0.65f, 0.35f), 6f, 1.1f);
                v.go.AddComponent<FlameFlicker>();
                n++;
            }
        }

        void GateGuards()
        {
            var v = Place("09 gate guards", 3, 5, () => true, 22f, 45f, 4f); if (v == null) return;
            var tr = v.go.transform; float yaw = Yaw(v.at, G(centre));
            tr.rotation = Quaternion.Euler(0, yaw, 0);
            // a stretch of wall with a gateway, a guard either side
            var wall = Stone;
            P(tr, PrimitiveType.Cube, wall, new Vector3(-4.5f, 2f, 0), new Vector3(6f, 4f, 1.4f));
            P(tr, PrimitiveType.Cube, wall, new Vector3(4.5f, 2f, 0), new Vector3(6f, 4f, 1.4f));
            P(tr, PrimitiveType.Cube, wall, new Vector3(0, 4.3f, 0), new Vector3(3.2f, 0.9f, 1.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                var g = Person(tr, "Idle_FoldArms_Loop", new Vector3(s * 1.15f, 0, -1.2f), 180f + s * 10f);
                if (g == null) continue;
                P(g.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.35f, 1.2f, 0.1f), new Vector3(0.035f, 1.2f, 0.035f));
                P(g.transform, PrimitiveType.Sphere, Metal(new Color(0.6f, 0.55f, 0.5f)), new Vector3(0.35f, 2.45f, 0.1f), new Vector3(0.06f, 0.18f, 0.03f));
            }
            v.look = v.at + Vector3.up * 2f; v.view = 14f;
        }

        void Beacon()
        {
            if (!In(2, 5)) return;
            // the highest ground within reach: a stack of wood that burns on feast nights and in times of war
            Vec2 best = centre; float bh = -1f;
            for (int i = 0; i < 300; i++)
            {
                float a = i * 0.61f, r = 80f + (i % 30) * 12f;
                var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!world.IsWalkable(q)) continue;
                float hq = world.HeightAt(q); if (hq > bh) { bh = hq; best = q; }
            }
            var v = V("10 beacon fire", 2, 5, () => (Night || Dusk) && (world.Day % 9 == 0), G(best), 1600f); if (v == null) return;
            for (int i = 0; i < 10; i++) P(v.go.transform, PrimitiveType.Cylinder, Wood, new Vector3(0, 0.6f, 0), new Vector3(0.12f, 0.9f, 0.12f), new Vector3(70, i * 36f, 0));
            Fire(v.go.transform, new Vector3(0, 0.6f, 0), 2.6f);
            Smoke(v.go.transform, new Vector3(0, 2.5f, 0), 8f, 2.5f, new Color(0.25f, 0.23f, 0.22f, 0.6f), 9f, 1.5f);
            v.go.GetComponentInChildren<Light>().range = 40f; v.go.GetComponentInChildren<Light>().intensity = 4f;
            v.view = 30f;
        }

        void NetMenders()
        {
            if (!In(2, 7) || !Waterside(out var bank, out var water, 300f)) return;
            var v = V("11 mending nets", 2, 7, () => Day && !world.raining, G(bank)); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.Euler(0, Yaw(v.at, G(water)) + 90f, 0);
            var net = Cloth(new Color(0.4f, 0.36f, 0.28f));
            for (int s = -1; s <= 1; s += 2) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(s * 1.6f, 0.9f, 0), new Vector3(0.07f, 0.9f, 0.07f));
            P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 1.75f, 0), new Vector3(0.05f, 1.65f, 0.05f), new Vector3(0, 0, 90));
            P(tr, PrimitiveType.Cube, net, new Vector3(0, 1.15f, 0), new Vector3(3.1f, 1.2f, 0.02f), new Vector3(0, 0, 0));
            P(tr, PrimitiveType.Cube, net, new Vector3(0.6f, 0.06f, 0.9f), new Vector3(1.6f, 0.08f, 1.1f));
            Person(tr, "Sitting_Talking_Loop", new Vector3(0.6f, 0, 1.3f), 180f);
            Person(tr, "Crouch_Idle_Loop", new Vector3(-0.9f, 0, 0.8f), 160f);
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Sphere, Cloth(new Color(0.85f, 0.75f, 0.55f)), new Vector3(-1.5f + i * 0.2f, 0.06f, 1.4f), new Vector3(0.12f, 0.12f, 0.12f));
        }

        void BreadOven()
        {
            var v = Place("12 bread oven at dawn", 2, 6, () => H > 4.5f && H < 9f, 4f, 22f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Sphere, Clay, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 1.6f, 1.8f));
            P(tr, PrimitiveType.Cylinder, Stone, new Vector3(0, 0.2f, 0), new Vector3(2.0f, 0.2f, 2.0f));
            P(tr, PrimitiveType.Cube, Glow(new Color(1f, 0.45f, 0.12f) * 2.5f), new Vector3(0, 0.55f, 0.86f), new Vector3(0.5f, 0.4f, 0.05f), default, false);
            Lamp(tr, new Vector3(0, 0.6f, 1.3f), new Color(1f, 0.55f, 0.25f), 5f, 1.4f);
            Smoke(tr, new Vector3(0, 1.3f, -0.3f), 5f, 1.1f, new Color(0.55f, 0.53f, 0.5f, 0.5f));
            var baker = Person(tr, "Idle_Loop", new Vector3(0.3f, 0, 1.9f), 180f);
            if (baker != null) P(baker.transform, PrimitiveType.Cube, Planks, new Vector3(0.2f, 1.0f, 0.9f), new Vector3(0.25f, 0.03f, 1.6f), new Vector3(-10, 0, 0));
            for (int i = 0; i < 6; i++) P(tr, PrimitiveType.Sphere, M("clay_plaster", new Color(0.75f, 0.5f, 0.25f)), new Vector3(-1.4f + (i % 3) * 0.3f, 0.75f, 1.0f + (i / 3) * 0.3f), new Vector3(0.22f, 0.12f, 0.22f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(-1.1f, 0.35f, 1.15f), new Vector3(1.0f, 0.7f, 0.7f));
        }

        void Washerwomen()
        {
            if (!In(2, 6) || !Waterside(out var bank, out var water)) return;
            var v = V("13 washing at the river", 2, 6, () => Day && Dry, G(bank)); if (v == null) return;
            var tr = v.go.transform; float yaw = Yaw(v.at, G(water)); tr.rotation = Quaternion.Euler(0, yaw, 0);
            Color[] cols = { new Color(0.9f, 0.88f, 0.8f), new Color(0.65f, 0.25f, 0.2f), new Color(0.3f, 0.38f, 0.6f) };
            for (int i = 0; i < 3; i++)
            {
                Person(tr, "Crouch_Idle_Loop", new Vector3(i * 1.4f - 1.4f, 0, 0), 0f);
                P(tr, PrimitiveType.Cube, Stone, new Vector3(i * 1.4f - 1.4f, 0.08f, 0.8f), new Vector3(0.7f, 0.16f, 0.5f));
                P(tr, PrimitiveType.Cube, Cloth(cols[i]), new Vector3(i * 1.4f - 1.4f, 0.18f, 0.8f), new Vector3(0.5f, 0.02f, 0.4f));
            }
            P(tr, PrimitiveType.Cylinder, Withy, new Vector3(2.4f, 0.22f, -0.6f), new Vector3(0.6f, 0.22f, 0.6f));
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cube, Cloth(cols[i % 3]), new Vector3(-2.6f + i * 0.55f, 0.04f, -1.5f), new Vector3(0.5f, 0.02f, 0.8f), new Vector3(0, i * 20f, 0));
        }
        static Material Withy => StructureVisuals.Mat("rough_wood", 0.8f, new Color(0.62f, 0.5f, 0.34f));

        void Crier()
        {
            var v = Place("14 market crier", 2, 6, () => H > 8f && H < 13f, 3f, 18f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.25f, 0), new Vector3(1.0f, 0.5f, 1.0f));
            var c = Person(tr, "Idle_Talking_Loop", new Vector3(0, 0.5f, 0), 0f);
            float next = 0f;
            v.tick = dt =>
            {
                next -= dt; if (next > 0f || TestAll) return;
                next = 7f + (float)rnd.NextDouble() * 8f;
                AudioManager.Instance?.PlaySynthAt(SfxSynth.Crowd(), v.at + Vector3.up * 1.7f, 0.45f, 1.25f, 45f);
            };
            v.look = v.at + Vector3.up * 1.6f;
        }

        void Donkey()
        {
            var v = Place("15 donkey with panniers", 2, 6, () => Day, 5f, 25f); if (v == null || cv == null) return;
            var team = new GameObject("Donkey"); team.transform.SetParent(v.go.transform, false);
            var d = new GameObject("Body").transform; d.SetParent(team.transform, false); d.localScale = Vector3.one * 0.72f;
            var s = cv.MakeSteed(d, 3); if (s == null) return;
            s.Keep("Walk", 0.7f);
            for (int k = -1; k <= 1; k += 2)
            {
                P(d, PrimitiveType.Cylinder, Withy, new Vector3(k * 0.42f, 1.15f, 0), new Vector3(0.45f, 0.3f, 0.45f));
                P(d, PrimitiveType.Sphere, Clay, new Vector3(k * 0.42f, 1.45f, 0), new Vector3(0.3f, 0.2f, 0.3f));
            }
            P(d, PrimitiveType.Cube, Cloth(new Color(0.55f, 0.2f, 0.15f)), new Vector3(0, 1.55f, 0), new Vector3(0.6f, 0.05f, 0.8f));
            Person(team.transform, "Walk_Loop", new Vector3(-0.8f, 0, 0.9f), 0f);
            Walk(team, Street(5), 0.95f, -Lane, 0.6f);
            v.range = 400f;
        }

        // ============================================================ mills and print (16-30)

        void Windmill()
        {
            if (!In(4, 6)) return;
            Vec2 best = Spot(40f, 140f, 5f); float bh = world.HeightAt(best);
            for (int i = 0; i < 30; i++) { var q = Spot(40f, 160f, 5f); float hq = world.HeightAt(q); if (hq > bh) { bh = hq; best = q; } }
            var v = V("16 windmill", 4, 6, () => true, G(best), 900f); if (v == null) return;
            var tr = v.go.transform; tr.rotation = Quaternion.Euler(0, world.windDir * Mathf.Rad2Deg, 0);
            P(tr, PrimitiveType.Cylinder, M("clay_plaster", new Color(0.92f, 0.9f, 0.84f)), new Vector3(0, 4.5f, 0), new Vector3(4.4f, 4.5f, 4.4f));
            P(tr, PrimitiveType.Sphere, M("rough_wood", new Color(0.5f, 0.38f, 0.26f)), new Vector3(0, 9.0f, 0), new Vector3(4.6f, 2.6f, 4.6f));
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 1.1f, 2.22f), new Vector3(1.0f, 2.0f, 0.1f));
            var hub = new GameObject("Sails").transform; hub.SetParent(tr, false); hub.localPosition = new Vector3(0, 8.6f, 2.6f);
            for (int i = 0; i < 4; i++)
            {
                var arm = new GameObject("Arm").transform; arm.SetParent(hub, false); arm.localRotation = Quaternion.Euler(0, 0, i * 90f);
                P(arm, PrimitiveType.Cube, Wood, new Vector3(0, 4f, 0), new Vector3(0.22f, 8f, 0.18f));
                P(arm, PrimitiveType.Cube, Cloth(new Color(0.88f, 0.84f, 0.74f)), new Vector3(0.75f, 4.6f, 0.05f), new Vector3(1.3f, 6.2f, 0.03f));
            }
            v.tick = dt => hub.Rotate(0, 0, -(20f + world.wind * 80f) * dt, Space.Self);
            v.look = v.at + Vector3.up * 7f; v.view = 30f;
        }

        void SundayCrowd()
        {
            var v = Place("17 Sunday crowd at the bells", 4, 7, () => Wd == 6 && H > 9.5f && H < 12.5f, 4f, 20f, 4f); if (v == null) return;
            var tr = v.go.transform;
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.9f, r = 1.2f + (i % 3) * 1.1f;
                Person(tr, i % 3 == 0 ? "Idle_Loop" : "Idle_Talking_Loop", new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), -a * Mathf.Rad2Deg - 90f, i == 4 || i == 7);
            }
            v.view = 12f;
        }

        void HarvestFire()
        {
            var v = Place("18 harvest bonfire", 2, 6, () => D > 248 && D < 256 && (H > 19f || H < 1f), 12f, 35f, 6f); if (v == null) return;
            var tr = v.go.transform;
            for (int i = 0; i < 14; i++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(0, 1f, 0), new Vector3(0.18f, 1.5f, 0.18f), new Vector3(65, i * 26f, 0));
            Fire(tr, new Vector3(0, 0.8f, 0), 3.5f);
            Smoke(tr, new Vector3(0, 4f, 0), 10f, 3f, new Color(0.3f, 0.28f, 0.26f, 0.5f), 8f, 2f);
            var ring = new GameObject("Dancers").transform; ring.SetParent(tr, false);
            for (int i = 0; i < 10; i++) { float a = i / 10f * Mathf.PI * 2f; Person(ring, "Dance_Loop", new Vector3(Mathf.Cos(a) * 6f, 0, Mathf.Sin(a) * 6f), -a * Mathf.Rad2Deg); }
            v.tick = dt => ring.Rotate(0, 9f * dt, 0);
            v.view = 18f;
        }

        void ShepherdFlock()
        {
            var v = Place("19 shepherd driving a flock", 3, 6, () => H > 6f && H < 11f && !Winter, 6f, 30f); if (v == null) return;
            AnimalMeshes();
            var flock = new GameObject("Flock").transform; flock.SetParent(v.go.transform, false);
            var sheepList = new List<Transform>();
            for (int i = 0; i < 14; i++) sheepList.Add(Mesh(flock, sheep, VC, new Vector3((i % 4 - 1.5f) * 0.9f + (float)rnd.NextDouble() * 0.3f, 0, (i / 4) * 1.1f), (float)rnd.NextDouble() * 30f - 15f).transform);
            var sh = Person(flock, "Walk_Loop", new Vector3(0.3f, 0, -1.6f), 0f);
            if (sh != null) P(sh.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.35f, 0.9f, 0.2f), new Vector3(0.03f, 0.95f, 0.03f), new Vector3(8, 0, 0));
            var dg = Mesh(flock, dog, VC, new Vector3(-2.4f, 0, 1.5f), 20f).transform;
            Walk(flock.gameObject, Street(7), 0.7f, 0f, 0.1f);
            float tt = 0f;
            v.tick = dt => { tt += dt; for (int i = 0; i < sheepList.Count; i++) sheepList[i].localPosition = new Vector3(sheepList[i].localPosition.x, Mathf.Abs(Mathf.Sin(tt * 5f + i)) * 0.05f, sheepList[i].localPosition.z); dg.localPosition = new Vector3(-2.4f + Mathf.Sin(tt * 0.8f) * 0.8f, 0, 1.5f + Mathf.Sin(tt * 0.5f) * 2f); };
            v.range = 400f;
        }

        void HayCart()
        {
            var v = Place("20 hay cart", 4, 6, () => D > 160 && D < 220 && Day && Dry, 10f, 40f, 4f); if (v == null || cv == null) return;
            var team = new GameObject("Team"); team.transform.SetParent(v.go.transform, false);
            var horse = cv.MakeSteed(team.transform, 7); if (horse != null) horse.Keep("Walk", 0.7f);
            var cart = new GameObject("Cart").transform; cart.SetParent(team.transform, false); cart.localPosition = new Vector3(0, 0, -3f);
            P(cart, PrimitiveType.Cube, Planks, new Vector3(0, 0.9f, 0), new Vector3(1.8f, 0.1f, 3f));
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) P(cart, PrimitiveType.Cylinder, Wood, new Vector3(s * 1.0f, 0.6f, f * 1.0f), new Vector3(1.1f, 0.05f, 1.1f), new Vector3(0, 0, 90));
            P(cart, PrimitiveType.Sphere, M("clay_plaster", new Color(0.85f, 0.75f, 0.4f)), new Vector3(0, 1.9f, 0), new Vector3(2.4f, 2.0f, 3.6f));
            Person(cart, "Sitting_Idle_Loop", new Vector3(0.2f, 2.6f, 0.5f), 0f);
            Walk(team, Street(9), 1.1f, Lane, 0.5f);
            v.range = 400f;
        }

        void Busker()
        {
            var v = Place("21 street musician", 4, 8, () => H > 10f && H < 20f && Dry, 3f, 18f); if (v == null) return;
            var tr = v.go.transform;
            var m = Person(tr, "Sitting_Idle_Loop", new Vector3(0, 0, 0), 180f);
            P(tr, PrimitiveType.Cube, Planks, new Vector3(0, 0.22f, 0.1f), new Vector3(0.5f, 0.44f, 0.4f));
            // a fiddle or a guitar on the knee, a hat on the ground for coins
            var inst = era >= 7 ? new Color(0.55f, 0.3f, 0.12f) : new Color(0.45f, 0.22f, 0.08f);
            P(tr, PrimitiveType.Sphere, Paint(inst, 0.6f), new Vector3(0.12f, 0.85f, -0.3f), new Vector3(0.32f, 0.42f, 0.1f), new Vector3(0, 0, 30));
            P(tr, PrimitiveType.Cube, Paint(new Color(0.15f, 0.1f, 0.06f)), new Vector3(0.38f, 1.12f, -0.3f), new Vector3(0.05f, 0.5f, 0.03f), new Vector3(0, 0, 30));
            P(tr, PrimitiveType.Cylinder, Cloth(new Color(0.15f, 0.13f, 0.12f)), new Vector3(0.1f, 0.05f, -0.9f), new Vector3(0.35f, 0.05f, 0.35f));
            for (int i = 0; i < 3; i++) Person(tr, "Idle_Loop", new Vector3(-1.3f + i * 1.3f, 0, -2.6f - (i % 2) * 0.5f), 0f + (i - 1) * 15f, i == 1);
            float next = 1f;
            v.tick = dt => { next -= dt; if (next > 0f || TestAll) return; next = 3.5f; AudioManager.Instance?.PlaySynthAt(SfxSynth.Beat(rnd.Next(3)), v.at + Vector3.up, 0.25f, 1.6f, 35f); };
            v.view = 9f;
        }

        void Watchman()
        {
            var v = Place("22 night watchman", 4, 5, () => Night, 2f, 15f); if (v == null) return;
            var w = Person(v.go.transform, "Walk_Loop", Vector3.zero, 0f); if (w == null) return;
            w.transform.SetParent(v.go.transform, true);
            var lan = new GameObject("Lantern").transform; lan.SetParent(w.transform, false); lan.localPosition = new Vector3(0.35f, 0.85f, 0.25f);
            P(lan, PrimitiveType.Cube, Metal(new Color(0.3f, 0.28f, 0.25f)), Vector3.zero, new Vector3(0.16f, 0.24f, 0.16f));
            P(lan, PrimitiveType.Cube, Glow(new Color(1f, 0.75f, 0.4f) * 3f), Vector3.zero, new Vector3(0.12f, 0.16f, 0.17f), default, false);
            Lamp(lan, Vector3.zero, new Color(1f, 0.7f, 0.4f), 8f, 1.6f);
            P(w.transform, PrimitiveType.Cylinder, Wood, new Vector3(-0.35f, 1.1f, 0.1f), new Vector3(0.03f, 1.2f, 0.03f));
            Walk(w, Street(11), 0.8f, Lane, 0.4f);
            v.range = 300f;
        }

        void Ducks()
        {
            if (!In(3, 9)) return;
            // the nearest pond, or a quiet reach of the river
            Vec2 at = default; bool found = false; float bd = 300f * 300f;
            for (int i = 0; i < 900; i++)
            {
                float a = i * 0.41f, r = 10f + i * 0.33f;
                var q = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (world.BiomeAt(q) == Biome.Pond) { float d = Vec2.SqrDist(q, centre); if (d < bd) { bd = d; at = q; found = true; } }
            }
            if (!found) return;
            float level = EvolutionGame.Instance.WorldView.WaterLevelAt(at);
            if (float.IsNaN(level) || float.IsInfinity(level)) level = world.HeightAt(at);
            var v = V("23 ducks on the pond", 3, 9, () => !(Temp < -1f), new Vector3(at.x, level, at.y)); if (v == null) return;
            AnimalMeshes();
            var ds = new List<Transform>();
            for (int i = 0; i < 6; i++) ds.Add(Mesh(v.go.transform, duck, VC, new Vector3(i * 0.7f, 0, (i % 2) * 0.5f), i * 30f).transform);
            float tt = (float)rnd.NextDouble() * 9f;
            v.tick = dt =>
            {
                tt += dt;
                for (int i = 0; i < ds.Count; i++)
                {
                    float a = tt * 0.08f + i * 0.5f, r = 2.5f + i * 0.4f;
                    var p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(tt * 1.7f + i) * 0.015f, Mathf.Sin(a) * r);
                    if (!world.IsWaterAt(new Vec2(v.at.x + p.x, v.at.z + p.z))) p *= 0.5f;
                    ds[i].localPosition = p; ds[i].localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                }
            };
            v.view = 9f;
        }

        void Funeral()
        {
            var v = Place("24 funeral procession", 4, 8, () => world.Day % 17 == 3 && H > 10f && H < 12f, 6f, 20f); if (v == null) return;
            var group = new GameObject("Mourners"); group.transform.SetParent(v.go.transform, false);
            Color black = new Color(0.08f, 0.08f, 0.09f);
            // four bearers with the coffin on their shoulders, the family behind
            var coffin = new GameObject("Coffin").transform; coffin.SetParent(group.transform, false); coffin.localPosition = new Vector3(0, 1.5f, 0);
            P(coffin, PrimitiveType.Cube, M("rough_wood", new Color(0.35f, 0.22f, 0.12f), 0.3f), Vector3.zero, new Vector3(0.6f, 0.4f, 2.0f));
            P(coffin, PrimitiveType.Cube, Cloth(black), new Vector3(0, 0.21f, 0), new Vector3(0.65f, 0.02f, 1.6f));
            for (int i = 0; i < 4; i++) Person(group.transform, "Walk_Formal_Loop", new Vector3(i % 2 == 0 ? -0.5f : 0.5f, 0, i < 2 ? 0.7f : -0.7f), 0f);
            for (int i = 0; i < 6; i++) Person(group.transform, "Walk_Formal_Loop", new Vector3((i % 2 - 0.5f) * 0.9f, 0, -2.2f - (i / 2) * 1.1f), 0f, i == 5);
            Walk(group, Street(13), 0.55f, Lane, 0.3f);
            v.range = 400f;
        }

        void RoofSnow()
        {
            // the snow cover shader already whitens roofs; the scene here is people clearing their doorsteps
            var v = Place("25 snow on roofs, clearing doorsteps", 2, 8, () => world.snow > 0.3f && Day, 4f, 20f); if (v == null) return;
            var p = Person(v.go.transform, "TreeChopping_Loop", Vector3.zero, 90f);
            if (p != null) P(p.transform, PrimitiveType.Cube, Planks, new Vector3(0.1f, 0.5f, 0.5f), new Vector3(0.4f, 0.02f, 0.3f), new Vector3(30, 0, 0));
            for (int i = 0; i < 3; i++) P(v.go.transform, PrimitiveType.Sphere, M("clay_plaster", new Color(0.95f, 0.96f, 0.98f)), new Vector3(1f + i * 0.4f, 0.1f, 0.4f), new Vector3(0.6f, 0.3f, 0.5f));
        }

        void WinterSmoke()
        {
            // thick smoke from every chimney on cold days (the houses' own chimneys smoke thinly the rest of the year)
            if (!In(2, 6)) return;
            int n = 0;
            foreach (var s in world.structures)
            {
                if (s.tribe != tribe.id || !s.IsHome || s.kind == StructureKind.Cave || Vec2.Dist(s.pos, centre) > 150f || n >= 8) continue;
                var v = V("26 winter chimney smoke " + n, 2, 6, () => Temp < 6f, G(s.pos, 4.5f), 500f); if (v == null) return;
                Smoke(v.go.transform, Vector3.zero, 6f, 1.6f, new Color(0.62f, 0.6f, 0.58f, 0.6f), 9f, 1.1f);
                n++;
            }
        }

        void Caravan()
        {
            var v = Place("27 merchants' caravan", 3, 6, () => world.Day % 6 == 1 && Day, 30f, 80f, 4f); if (v == null || cv == null) return;
            var a = new Vec2(v.at.x, v.at.z); var dir = (a - centre).Normalized;
            var path = Line(a + dir * 120f, centre + dir * (townR + 4f), 20);
            for (int i = 0; i < 4; i++)
            {
                var beast = new GameObject("Beast" + i); beast.transform.SetParent(v.go.transform, false);
                var b = new GameObject("Body").transform; b.SetParent(beast.transform, false); b.localScale = Vector3.one * (i % 2 == 0 ? 1f : 0.75f);
                var st = cv.MakeSteed(b, 20 + i); if (st != null) st.Keep("Walk", 0.7f);
                for (int k = -1; k <= 1; k += 2) P(b, PrimitiveType.Cube, Cloth(new[] { new Color(0.6f, 0.25f, 0.15f), new Color(0.75f, 0.6f, 0.35f) }[i % 2]), new Vector3(k * 0.45f, 1.3f, 0), new Vector3(0.35f, 0.5f, 0.7f));
                if (i % 2 == 0) Person(beast.transform, "Walk_Loop", new Vector3(-0.9f, 0, 0.8f), 0f);
                Walk(beast, path, 0.85f, 0f, 0.05f + i * 0.035f);
            }
            v.range = 500f; v.view = 20f;
        }

        void Juggler()
        {
            var v = Place("28 juggler at the fair", 4, 7, () => (world.Day % 10 == 5 || Wd == 5) && Day, 4f, 20f); if (v == null) return;
            var tr = v.go.transform;
            Person(tr, "Idle_Loop", Vector3.zero, 0f);
            var balls = new List<Transform>();
            Color[] cols = { new Color(0.9f, 0.2f, 0.15f), new Color(0.95f, 0.8f, 0.2f), new Color(0.2f, 0.4f, 0.9f) };
            for (int i = 0; i < 3; i++) balls.Add(P(tr, PrimitiveType.Sphere, Paint(cols[i]), Vector3.zero, Vector3.one * 0.1f, default, false).transform);
            for (int i = 0; i < 6; i++) { float a = Mathf.PI * (0.65f + i * 0.14f); Person(tr, "Idle_Loop", new Vector3(Mathf.Cos(a) * 3.2f, 0, Mathf.Sin(a) * 3.2f + 3f), Yaw(new Vector3(Mathf.Cos(a) * 3.2f, 0, Mathf.Sin(a) * 3.2f + 3f), Vector3.zero), i % 3 == 0); }
            float tt = 0f;
            v.tick = dt =>
            {
                tt += dt;
                for (int i = 0; i < 3; i++)
                {
                    float u = (tt * 1.2f + i / 3f) % 1f;
                    float x = Mathf.Cos(u * Mathf.PI * 2f) * 0.3f, y = 1.25f + Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.7f;
                    balls[i].localPosition = new Vector3(x, y, 0.35f);
                }
            };
            v.view = 8f;
        }

        void Maypole()
        {
            var v = Place("29 maypole dance", 4, 6, () => D > 112 && D < 128 && Day && Dry, 6f, 30f, 6f); if (v == null) return;
            var tr = v.go.transform;
            P(tr, PrimitiveType.Cylinder, Paint(new Color(0.92f, 0.9f, 0.84f)), new Vector3(0, 3.5f, 0), new Vector3(0.18f, 3.5f, 0.18f));
            P(tr, PrimitiveType.Sphere, M("rough_wood", new Color(0.3f, 0.55f, 0.2f)), new Vector3(0, 7f, 0), new Vector3(0.9f, 0.5f, 0.9f));
            var ring = new GameObject("Ring").transform; ring.SetParent(tr, false);
            Color[] cols = { new Color(0.9f, 0.2f, 0.25f), new Color(0.95f, 0.85f, 0.25f), new Color(0.25f, 0.5f, 0.9f), new Color(0.3f, 0.75f, 0.35f) };
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f; var at = new Vector3(Mathf.Cos(a) * 4f, 0, Mathf.Sin(a) * 4f);
                Person(ring, "Walk_Loop", at, -a * Mathf.Rad2Deg + (i % 2 == 0 ? 0f : 180f), i % 3 == 1);
                // the ribbon from the top of the pole to the dancer's hand
                var mid = (at + new Vector3(0, 1.3f, 0) + new Vector3(0, 6.8f, 0)) * 0.5f; var dir = new Vector3(0, 6.8f, 0) - (at + new Vector3(0, 1.3f, 0));
                var rb = P(ring, PrimitiveType.Cube, Cloth(cols[i % 4]), mid, new Vector3(0.05f, dir.magnitude, 0.005f), default, false);
                rb.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
            v.tick = dt => ring.Rotate(0, 20f * dt, 0);
            v.look = v.at + Vector3.up * 2.5f; v.view = 14f;
        }

        void Shearing()
        {
            var v = Place("30 sheep shearing", 3, 6, () => D > 140 && D < 175 && Day && Dry, 8f, 35f); if (v == null) return;
            AnimalMeshes();
            var tr = v.go.transform;
            var lying = Mesh(tr, sheared, VC, new Vector3(0, 0, 0), 90f).transform; lying.localRotation = Quaternion.Euler(0, 90f, 80f);
            Person(tr, "Crouch_Idle_Loop", new Vector3(0, 0, 0.7f), 180f);
            P(tr, PrimitiveType.Sphere, M("clay_plaster", new Color(0.88f, 0.85f, 0.78f)), new Vector3(1.3f, 0.25f, 0.1f), new Vector3(1.2f, 0.5f, 0.9f));
            for (int i = 0; i < 5; i++) Mesh(tr, sheep, VC, new Vector3(-2.5f - (i % 3) * 1.1f, 0, -1f + (i / 3) * 1.3f), 60f + i * 20f);
            for (int i = 0; i < 4; i++) P(tr, PrimitiveType.Cylinder, Wood, new Vector3(-3.6f + i * 1.2f, 0.5f, -2.2f), new Vector3(0.07f, 0.5f, 0.07f));
            P(tr, PrimitiveType.Cube, Wood, new Vector3(-1.8f, 0.7f, -2.2f), new Vector3(4.2f, 0.06f, 0.06f));
        }
    }

    /// <summary>A light that flickers like a flame.</summary>
    public class FlameFlicker : MonoBehaviour
    {
        Light[] ls; float[] base0; float seed;
        void Start() { ls = GetComponentsInChildren<Light>(); base0 = new float[ls.Length]; for (int i = 0; i < ls.Length; i++) base0[i] = ls[i].intensity; seed = UnityEngine.Random.value * 10f; }
        void Update() { float f = 0.82f + Mathf.PerlinNoise(Time.time * 7f, seed) * 0.36f; for (int i = 0; i < ls.Length; i++) if (ls[i] != null) ls[i].intensity = base0[i] * f; }
    }
}
