using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Once the people live in space, the camera can go there (Z): the space station circling above a blue planet,
    /// with ships leaving for the other worlds, and the moon base, with the home planet hanging in a black sky.
    /// The sets are built far above the island so the island's own scenery is out of range.
    /// </summary>
    public class SpaceView : MonoBehaviour
    {
        public enum Place { None, Station, Moon }
        public static Place Current { get; private set; } = Place.None;
        public static bool Active => Current != Place.None;
        public static SpaceView Instance { get; private set; }

        static readonly Vector3 StationAt = new Vector3(World.Size * 0.5f, 40000f, World.Size * 0.5f);
        static readonly Vector3 MoonAt = new Vector3(World.Size * 0.5f + 20000f, 40000f, World.Size * 0.5f);
        GameObject station, moon;
        Material planetMat, atmoMat, hullMat, panelMat, goldMat, regolithMat, glowMat;
        float yaw = 30f, pitch = 12f, dist = 90f;
        Vector3 savedPos; Quaternion savedRot; float savedFov;

        void Awake() { Instance = this; }

        public bool Available(Place p)
        {
            var g = EvolutionGame.Instance; if (g == null || g.Sim == null) return false;
            var sim = g.Sim;
            foreach (var t in sim.tribes)
                if (!t.extinct && sim.TribeHas(t.id, p == Place.Moon ? Idea.MoonBase : Idea.SpaceStations)) return true;
            return false;
        }

        /// <summary>Z: island → station → moon → island (skipping what they have not reached).</summary>
        public void Cycle()
        {
            var next = Current == Place.None ? Place.Station : Current == Place.Station ? Place.Moon : Place.None;
            if (next == Place.Station && !Available(Place.Station)) next = Place.None;
            if (next == Place.Moon && !Available(Place.Moon)) next = Place.None;
            Go(next);
        }

        public void Go(Place p)
        {
            var cam = Camera.main; if (cam == null) return;
            if (Current == Place.None && p != Place.None) { savedPos = cam.transform.position; savedRot = cam.transform.rotation; savedFov = cam.fieldOfView; }
            Current = p;
            Shader.SetGlobalFloat("_EvoSpace", p == Place.None ? 0f : 1f);
            EnsureSets();
            if (station != null) station.SetActive(p == Place.Station);
            if (moon != null) moon.SetActive(p == Place.Moon);
            if (p == Place.None)
            {
                cam.transform.SetPositionAndRotation(savedPos, savedRot); cam.fieldOfView = savedFov;
            }
            else { dist = p == Place.Station ? 150f : 70f; pitch = p == Place.Station ? 22f : 10f; cam.fieldOfView = 50f; }
        }

        void LateUpdate()
        {
            if (!Active) return;
            var cam = Camera.main; if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 3f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -60f, 80f); }
            else yaw += dt * 2.5f;                    // a slow drift round the set
            dist = Mathf.Clamp(dist * (1f - Input.mouseScrollDelta.y * 0.08f), 25f, 400f);
            if (TestFreeCamera) return;      // the visual test places the camera itself for close-ups
            Vector3 focus = Current == Place.Station ? StationAt : MoonAt + Vector3.up * 6f;
            Vector3 pos = focus + Quaternion.Euler(pitch, yaw, 0) * new Vector3(0, 0, -dist);
            if (Current == Place.Moon) pos.y = Mathf.Max(pos.y, MoonAt.y + 2f);
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
            Shader.SetGlobalVector("_EvoSunDirWS", RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up);
        }

        // ------------------------------------------------------------------ the sets

        static GameObject Part(Transform parent, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        static Material Std(string name, Color c, float gloss, float metal = 0f)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = c };
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            return m;
        }

        void EnsureSets()
        {
            if (station != null) return;
            hullMat = Std("Hull", new Color(0.86f, 0.86f, 0.84f), 0.5f, 0.2f);
            panelMat = Std("Panels", new Color(0.12f, 0.1f, 0.05f), 0.85f, 0.6f);
            goldMat = Std("Foil", new Color(0.85f, 0.65f, 0.25f), 0.8f, 0.9f);
            // grey dust: the triplanar building shader has no shiny grazing reflections (the Standard one made the far plain glow)
            regolithMat = StructureVisuals.Mat("gravel", 4f, new Color(0.55f, 0.55f, 0.56f), 0.02f, "Ground");
            glowMat = CityView.Glow(new Color(1f, 0.9f, 0.7f) * 3f); glowMat.name = "SpaceLights";
            glowMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            // white tint: the colours are all in the painted map (a blue tint had turned land and cloud into plain blue)
            planetMat = Std("Planet", new Color(0.9f, 0.9f, 0.9f), 0f);
            planetMat.SetFloat("_SpecularHighlights", 0f); planetMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            planetMat.SetFloat("_GlossyReflections", 0f); planetMat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            planetMat.SetTexture("_MainTex", PlanetTexture());
            var atmoShader = Shader.Find("Evolution/Atmosphere");
            if (atmoShader != null)
            {
                // from low orbit almost everything is seen at a grazing angle: a sharp rim, not a glow over the whole planet
                atmoMat = new Material(atmoShader) { name = "Atmosphere" };
                atmoMat.SetFloat("_Power", 7f); atmoMat.SetColor("_Color", new Color(0.22f, 0.42f, 0.95f));
            }

            BuildStation();
            BuildMoon();
            station.SetActive(false); moon.SetActive(false);
        }

        /// <summary>Oceans, continents, ice caps and cloud bands, painted from noise.</summary>
        static Texture2D PlanetTexture()
        {
            // From orbit only a few percent of the globe is in view, so the map needs detail at small scales too:
            // continents from broad noise, ragged coasts and mountains from fine noise, clouds in small cells.
            const int W = 2048, H = 1024;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Planet", anisoLevel = 4, filterMode = FilterMode.Trilinear };
            var px = new Color[W * H];
            System.Threading.Tasks.Parallel.For(0, H, y =>
            {
                float lat = (y / (float)H - 0.5f) * Mathf.PI;
                for (int x = 0; x < W; x++)
                {
                    float lon = x / (float)W * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float n = Noise(p * 2.1f) * 0.5f + Noise(p * 6.3f) * 0.25f + Noise(p * 19f) * 0.15f + Noise(p * 57f) * 0.1f;
                    n = (n - 0.5f) * 3f + 0.5f;     // the averaged noise sits close to one half: stretch it
                    float ice = Mathf.Abs(Mathf.Sin(lat));
                    float dry = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(lat) - 0.4f) * 4f);    // deserts near the tropics
                    // land and sea blend across a narrow band, so the coasts are not stair-stepped close up
                    float hgt = Mathf.Clamp01((n - 0.52f) * 3f);
                    Color land = Color.Lerp(new Color(0.16f, 0.27f, 0.1f), new Color(0.62f, 0.52f, 0.34f), Mathf.Clamp01(dry * 0.8f + Noise(p * 9f) - 0.5f));
                    land = Color.Lerp(land, new Color(0.45f, 0.4f, 0.35f), hgt * 0.6f);
                    Color sea = Color.Lerp(new Color(0.01f, 0.05f, 0.16f), new Color(0.06f, 0.24f, 0.38f), Mathf.Clamp01((n - 0.42f) * 10f));   // shelf seas lighter
                    float shore = Mathf.Clamp01((n - 0.51f) / 0.02f);
                    Color c = Color.Lerp(sea, land, shore * shore * (3f - 2f * shore));
                    if (ice > 0.9f) c = Color.Lerp(c, new Color(0.92f, 0.95f, 1f), Mathf.Clamp01((ice - 0.9f) * 15f));
                    float cloud = Mathf.Clamp01((Noise(p * 5f + Vector3.one * 7f) * 0.45f + Noise(p * 17f + Vector3.one * 3f) * 0.35f + Noise(p * 45f) * 0.2f - 0.5f) * 5f);
                    c = Color.Lerp(c, Color.white, cloud * 0.9f);
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            });
            tex.SetPixels(px); tex.Apply(true);
            return tex;
        }

        static Mesh fineSphere;
        /// <summary>A unit-diameter sphere with many more faces than Unity's own (the planet's edge is seen up close).</summary>
        static Mesh FineSphere()
        {
            if (fineSphere != null) return fineSphere;
            const int SEG = 160, RINGS = 90;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= RINGS; j++)
                for (int i = 0; i <= SEG; i++)
                {
                    float th = j / (float)RINGS * Mathf.PI, ph = i / (float)SEG * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(d * 0.5f); n.Add(d); uv.Add(new Vector2(i / (float)SEG, 1f - j / (float)RINGS));
                }
            for (int j = 0; j < RINGS; j++)
                for (int i = 0; i < SEG; i++)
                {
                    int a = j * (SEG + 1) + i, b = a + SEG + 1;
                    tri.Add(a); tri.Add(a + 1); tri.Add(b);
                    tri.Add(a + 1); tri.Add(b + 1); tri.Add(b);
                }
            fineSphere = new Mesh { name = "FineSphere", indexFormat = IndexFormat.UInt32 };
            fineSphere.SetVertices(v); fineSphere.SetNormals(n); fineSphere.SetUVs(0, uv); fineSphere.SetTriangles(tri, 0);
            fineSphere.RecalculateBounds(); fineSphere.RecalculateTangents();
            return fineSphere;
        }

        static float Noise(Vector3 p) => (Mathf.PerlinNoise(p.x + 11.3f, p.y + 2.1f) + Mathf.PerlinNoise(p.y + 5.7f, p.z + 8.9f) + Mathf.PerlinNoise(p.z + 3.3f, p.x + 6.1f)) / 3f;

        GameObject Planet(Transform parent, Vector3 localPos, float radius)
        {
            var pl = Part(parent, PrimitiveType.Sphere, planetMat, localPos, Vector3.one * radius * 2f);
            pl.GetComponent<MeshFilter>().sharedMesh = FineSphere();      // a smooth limb, not a polygon
            pl.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            pl.GetComponent<MeshRenderer>().receiveShadows = false;     // the real planet is hundreds of km below: no station shadow on it
            // tilt the poles away: the station and the moon look down on the tropics and middle latitudes, not on
            // the north pole (the planet had looked plain white, then plain blue: it was all ice cap and its tint)
            pl.transform.localRotation = Quaternion.Euler(0f, 0f, 68f);
            pl.AddComponent<Spinner>().axis = Vector3.up;
            pl.GetComponent<Spinner>().degreesPerSecond = 0.4f;
            if (atmoMat != null)
            {
                var air = Part(parent, PrimitiveType.Sphere, atmoMat, localPos, Vector3.one * radius * 2.06f);
                air.GetComponent<MeshFilter>().sharedMesh = FineSphere();
                air.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return pl;
        }

        void BuildStation()
        {
            station = new GameObject("Space station set");
            station.transform.SetParent(transform, false);
            station.transform.position = StationAt;
            var t = station.transform;
            // the planet below fills the lower sky (an orbit of a few hundred km over a planet of thousands)
            Planet(t, new Vector3(0, -1560f, 0), 1500f);
            var core = new GameObject("Station"); core.transform.SetParent(t, false);
            var c = core.transform;
            // the long truss with solar wings at both ends
            Part(c, PrimitiveType.Cube, hullMat, Vector3.zero, new Vector3(80f, 2.2f, 2.2f));
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    float x = s * (32f + k * 9f);
                    Part(c, PrimitiveType.Cube, panelMat, new Vector3(x, 0, 18f), new Vector3(7f, 0.15f, 30f));
                    Part(c, PrimitiveType.Cube, panelMat, new Vector3(x, 0, -18f), new Vector3(7f, 0.15f, 30f));
                }
            // pressurised modules along the middle, a docking node, radiators
            for (int k = -2; k <= 2; k++) Part(c, PrimitiveType.Cylinder, hullMat, new Vector3(0, -3.5f, k * 9f), new Vector3(4.2f, 4.5f, 4.2f), new Vector3(90, 0, 0));
            Part(c, PrimitiveType.Sphere, hullMat, new Vector3(0, -3.5f, 24f), Vector3.one * 5f);
            // the habitat ring where people live, turning slowly for gravity, its windows lit
            {
                var ringGo = new GameObject("Habitat ring"); ringGo.transform.SetParent(c, false); ringGo.transform.localPosition = new Vector3(0f, -3.5f, -40f);
                float RR = 26f;
                for (int k = 0; k < 28; k++)
                {
                    float a0 = k / 28f * Mathf.PI * 2f, a1 = (k + 1) / 28f * Mathf.PI * 2f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * RR, Mathf.Sin(a0) * RR, 0f), p1 = new Vector3(Mathf.Cos(a1) * RR, Mathf.Sin(a1) * RR, 0f);
                    var seg = Part(ringGo.transform, PrimitiveType.Cylinder, hullMat, (p0 + p1) * 0.5f, new Vector3(5f, (p1 - p0).magnitude * 0.52f, 5f));
                    seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized);
                    var win = Part(ringGo.transform, PrimitiveType.Cube, glowMat, (p0 + p1) * 0.5f * 1.0f + new Vector3(0f, 0f, 2.55f), new Vector3(1.6f, 1.6f, 0.1f));
                    win.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized);
                    win.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    if (k % 7 == 0)
                    {
                        var spoke = Part(ringGo.transform, PrimitiveType.Cylinder, hullMat, (p0 * 0.5f), new Vector3(1.4f, RR * 0.5f, 1.4f));
                        spoke.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p0.normalized);
                    }
                }
                Part(ringGo.transform, PrimitiveType.Sphere, hullMat, Vector3.zero, Vector3.one * 6f);
                Part(c, PrimitiveType.Cylinder, hullMat, new Vector3(0f, -3.5f, -32f), new Vector3(2f, 8f, 2f), new Vector3(90, 0, 0));
                var sp = ringGo.AddComponent<Spinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 4f;
                HabitatAt = ringGo.transform;
            }
            Part(c, PrimitiveType.Cylinder, goldMat, new Vector3(0, -3.5f, -27f), new Vector3(4.6f, 3f, 4.6f), new Vector3(90, 0, 0));
            for (int k = -1; k <= 1; k += 2) Part(c, PrimitiveType.Cube, Std("Radiator", new Color(0.95f, 0.95f, 0.97f), 0.3f), new Vector3(k * 12f, -8f, 0), new Vector3(3f, 10f, 0.1f));
            // a ring of lit windows and blinking lights
            for (int k = -2; k <= 2; k++) { var w = Part(c, PrimitiveType.Cube, glowMat, new Vector3(2.15f, -3.5f, k * 9f), new Vector3(0.05f, 0.4f, 1.6f)); w.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            core.transform.localRotation = Quaternion.Euler(0, 20f, 0);
            // ships coming and going
            var ships = new GameObject("Traffic"); ships.transform.SetParent(t, false);
            ships.AddComponent<Departures>().Build(hullMat, glowMat);
            // two astronauts out on a spacewalk along the truss, and a supply ship coming in to dock
            for (int k = 0; k < 2; k++)
            {
                var a = Astronaut(c, k);
                var f = a.AddComponent<Spacewalk>(); f.from = new Vector3(-14f + k * 22f, 1.6f, k == 0 ? 1.4f : -1.4f); f.to = f.from + new Vector3(8f, 0, 0); f.seed = k * 2.1f;
                if (k == 0) EvaAt = a.transform;
            }
            var sup = new GameObject("Supply ship"); sup.transform.SetParent(c, false);
            Part(sup.transform, PrimitiveType.Cylinder, hullMat, Vector3.zero, new Vector3(3.4f, 4f, 3.4f), new Vector3(90, 0, 0));
            Part(sup.transform, PrimitiveType.Sphere, hullMat, new Vector3(0, 0, 4f), new Vector3(3.4f, 3.4f, 2.4f));
            foreach (float x in new[] { -4f, 4f }) Part(sup.transform, PrimitiveType.Cube, panelMat, new Vector3(x, 0, -1f), new Vector3(5f, 0.1f, 2.4f));
            var blink = Part(sup.transform, PrimitiveType.Sphere, glowMat, new Vector3(0, 1.8f, 3f), Vector3.one * 0.3f);
            var dk = sup.AddComponent<Docking>(); dk.port = new Vector3(0, -3.5f, 27.5f); dk.axis = Vector3.forward;
            DockingShip = sup.transform;
        }

        public static Transform EvaAt, DockingShip, MoonWalkerAt; public static Transform GreenhouseAt, HabitatAt;
        public static bool TestFreeCamera;

        /// <summary>A figure in a white pressure suit: body, helmet with a gold visor, life-support pack, arms and legs.</summary>
        GameObject Astronaut(Transform parent, int seed)
        {
            var a = new GameObject("Astronaut"); a.transform.SetParent(parent, false);
            var suit = Std("Suit", new Color(0.92f, 0.92f, 0.9f), 0.25f);
            Part(a.transform, PrimitiveType.Capsule, suit, new Vector3(0, 1.05f, 0), new Vector3(0.6f, 0.45f, 0.45f));
            Part(a.transform, PrimitiveType.Sphere, suit, new Vector3(0, 1.72f, 0), Vector3.one * 0.42f);
            Part(a.transform, PrimitiveType.Sphere, goldMat, new Vector3(0, 1.73f, 0.1f), new Vector3(0.32f, 0.26f, 0.26f));
            Part(a.transform, PrimitiveType.Cube, suit, new Vector3(0, 1.15f, -0.32f), new Vector3(0.5f, 0.65f, 0.25f));
            foreach (float x in new[] { -0.38f, 0.38f })
            {
                Part(a.transform, PrimitiveType.Capsule, suit, new Vector3(x, 1.15f, 0.05f), new Vector3(0.18f, 0.32f, 0.18f), new Vector3(0, 0, x * 40f));
                Part(a.transform, PrimitiveType.Capsule, suit, new Vector3(x * 0.4f, 0.42f, 0), new Vector3(0.2f, 0.4f, 0.2f));
            }
            return a;
        }

        void BuildMoon()
        {
            moon = new GameObject("Moon base set");
            moon.transform.SetParent(transform, false);
            moon.transform.position = MoonAt;
            var t = moon.transform;
            // grey dust plain with a few low crater rims
            Part(t, PrimitiveType.Cylinder, regolithMat, new Vector3(0, -0.5f, 0), new Vector3(6000f, 0.5f, 6000f)).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var rnd = new System.Random(7);
            for (int k = 0; k < 14; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 60f + (float)rnd.NextDouble() * 600f, size = 10f + (float)rnd.NextDouble() * 60f;
                var rim = Part(t, PrimitiveType.Sphere, regolithMat, new Vector3(Mathf.Cos(a) * r, -size * 0.42f, Mathf.Sin(a) * r), new Vector3(size, size * 0.12f + 0.5f, size));
                Part(t, PrimitiveType.Sphere, regolithMat, new Vector3(Mathf.Cos(a) * r, -size * 0.38f, Mathf.Sin(a) * r), new Vector3(size * 0.8f, size * 0.12f, size * 0.8f));
                rim.name = "Crater";
            }
            // the base: domes joined by tubes, solar arrays, a landing pad and a rover
            var domeMat = Std("Dome", new Color(0.62f, 0.62f, 0.6f), 0.35f);
            Vector3[] domes = { Vector3.zero, new Vector3(22f, 0, 6f), new Vector3(-18f, 0, 12f), new Vector3(4f, 0, -20f) };
            float[] sizes = { 18f, 11f, 12f, 9f };
            for (int k = 0; k < domes.Length; k++)
            {
                Part(t, PrimitiveType.Sphere, domeMat, domes[k], new Vector3(sizes[k], sizes[k] * 0.9f, sizes[k]));
                var win = Part(t, PrimitiveType.Cube, glowMat, domes[k] + new Vector3(0, 2f, -sizes[k] * 0.46f), new Vector3(sizes[k] * 0.5f, 0.6f, 0.1f));
                win.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                if (k > 0)
                {
                    Vector3 mid = (domes[0] + domes[k]) * 0.5f + Vector3.up * 1.5f;
                    var tube = Part(t, PrimitiveType.Cylinder, domeMat, mid, new Vector3(2.6f, (domes[k] - domes[0]).magnitude * 0.5f, 2.6f));
                    tube.transform.rotation = Quaternion.FromToRotation(Vector3.up, (domes[k] - domes[0]).normalized);
                }
            }
            for (int k = 0; k < 8; k++)
                Part(t, PrimitiveType.Cube, panelMat, new Vector3(40f + (k % 4) * 7f, 2.2f, -30f + (k / 4) * 9f), new Vector3(6f, 0.1f, 4f), new Vector3(-25f, 0, 0));
            Part(t, PrimitiveType.Cylinder, Std("Pad", new Color(0.55f, 0.55f, 0.53f), 0.1f), new Vector3(-60f, 0.1f, -40f), new Vector3(30f, 0.2f, 30f));
            var lander = new GameObject("Lander"); lander.transform.SetParent(t, false); lander.transform.localPosition = new Vector3(-60f, 0, -40f);
            Part(lander.transform, PrimitiveType.Cylinder, hullMat, new Vector3(0, 9f, 0), new Vector3(6f, 8f, 6f));
            Part(lander.transform, PrimitiveType.Sphere, hullMat, new Vector3(0, 17f, 0), new Vector3(6f, 7f, 6f));
            var rover = new GameObject("Rover"); rover.transform.SetParent(t, false);
            Part(rover.transform, PrimitiveType.Cube, hullMat, new Vector3(0, 1f, 0), new Vector3(2.4f, 1f, 4f));
            for (int w = 0; w < 4; w++) Part(rover.transform, PrimitiveType.Cylinder, Std("Tyre", new Color(0.1f, 0.1f, 0.1f), 0.2f), new Vector3((w % 2 - 0.5f) * 2.8f, 0.5f, (w / 2 - 0.5f) * 3f), new Vector3(1f, 0.25f, 1f), new Vector3(0, 0, 90));
            var circ = rover.AddComponent<Circler>(); circ.centre = MoonAt + new Vector3(10f, 0, 0); circ.radius = 70f; circ.speed = 3f;
            // people out on the surface in the low gravity: loping hops between the domes and the pad
            for (int k = 0; k < 3; k++)
            {
                var a = Astronaut(t, 10 + k);
                var w = a.AddComponent<MoonWalk>(); w.a = new Vector3(8f + k * 3f, 0, -12f + k * 2f); w.b = new Vector3(-45f + k * 4f, 0, -32f + k * 3f); w.seed = k * 1.3f;
                if (k == 0) MoonWalkerAt = a.transform;
            }
            // the lander hops: lifts off in a cloud of dust, hangs, settles again
            var hop = lander.AddComponent<LanderHop>(); hop.dust = VillageView.Puff(t, new Vector3(-60f, 0.5f, -40f), 6f, new Color(0.6f, 0.6f, 0.58f, 0.5f), 0f);
            // living on the Moon: a greenhouse dome of struts over rows of green, people tending them in shirtsleeves,
            // children bounding about in the low gravity
            {
                var gh = new GameObject("Greenhouse"); gh.transform.SetParent(t, false); gh.transform.localPosition = new Vector3(42f, 0f, 22f);
                var strut = Std("Strut", new Color(0.85f, 0.86f, 0.88f), 0.5f);
                float R = 14f;
                for (int m = 0; m < 12; m++)
                {
                    float a = m / 12f * Mathf.PI * 2f;
                    for (int s2 = 0; s2 < 6; s2++)
                    {
                        float e0 = s2 / 6f * Mathf.PI * 0.5f, e1 = (s2 + 1) / 6f * Mathf.PI * 0.5f;
                        Vector3 p0 = new Vector3(Mathf.Cos(a) * Mathf.Cos(e0), Mathf.Sin(e0), Mathf.Sin(a) * Mathf.Cos(e0)) * R;
                        Vector3 p1 = new Vector3(Mathf.Cos(a) * Mathf.Cos(e1), Mathf.Sin(e1), Mathf.Sin(a) * Mathf.Cos(e1)) * R;
                        var bar = Part(gh.transform, PrimitiveType.Cylinder, strut, (p0 + p1) * 0.5f, new Vector3(0.18f, (p1 - p0).magnitude * 0.5f, 0.18f));
                        bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized);
                    }
                }
                for (int ring = 1; ring <= 3; ring++)
                {
                    float e = ring / 4f * Mathf.PI * 0.5f, rr = Mathf.Cos(e) * R, yy = Mathf.Sin(e) * R;
                    for (int m = 0; m < 24; m++)
                    {
                        float a0 = m / 24f * Mathf.PI * 2f, a1 = (m + 1) / 24f * Mathf.PI * 2f;
                        Vector3 p0 = new Vector3(Mathf.Cos(a0) * rr, yy, Mathf.Sin(a0) * rr), p1 = new Vector3(Mathf.Cos(a1) * rr, yy, Mathf.Sin(a1) * rr);
                        var bar = Part(gh.transform, PrimitiveType.Cylinder, strut, (p0 + p1) * 0.5f, new Vector3(0.14f, (p1 - p0).magnitude * 0.5f, 0.14f));
                        bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized);
                    }
                }
                Part(gh.transform, PrimitiveType.Cylinder, Std("GreenhouseFloor", new Color(0.46f, 0.45f, 0.43f), 0.08f), new Vector3(0f, 0.08f, 0f), new Vector3(R * 2f, 0.08f, R * 2f));
                // the glass: a thin, faintly tinted shell that mirrors the black sky
                var glass = Std("GreenhouseGlass", new Color(0.75f, 0.85f, 0.9f, 0.12f), 0.96f);
                glass.SetFloat("_Mode", 3f); glass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); glass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite", 0); glass.DisableKeyword("_ALPHATEST_ON"); glass.DisableKeyword("_ALPHABLEND_ON"); glass.EnableKeyword("_ALPHAPREMULTIPLY_ON"); glass.renderQueue = 3000;
                Part(gh.transform, PrimitiveType.Sphere, glass, Vector3.zero, Vector3.one * R * 2f).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                // raised beds of dark soil in rows, each full of plants: lettuces low and round, beans and tomatoes tall on canes
                var soil = Std("BedSoil", new Color(0.17f, 0.12f, 0.08f), 0.05f);
                var timber = Std("BedEdge", new Color(0.55f, 0.5f, 0.44f), 0.2f);
                Material[] greens = { Std("Leaf1", new Color(0.16f, 0.42f, 0.14f), 0.25f), Std("Leaf2", new Color(0.3f, 0.55f, 0.18f), 0.25f), Std("Leaf3", new Color(0.12f, 0.32f, 0.12f), 0.2f) };
                var fruit = Std("Tomato", new Color(0.75f, 0.12f, 0.08f), 0.5f);
                var cane = Std("Cane", new Color(0.6f, 0.52f, 0.36f), 0.1f);
                var grnd = new System.Random(77);
                var beds = new GameObject("Beds").transform; beds.SetParent(gh.transform, false);
                for (int row = -2; row <= 2; row++)
                {
                    float z = row * 3.4f, halfLen = Mathf.Sqrt(Mathf.Max(0f, (R - 3f) * (R - 3f) - z * z));
                    if (halfLen < 2f) continue;
                    Part(beds, PrimitiveType.Cube, timber, new Vector3(0f, 0.3f, z), new Vector3(halfLen * 2f, 0.44f, 1.5f));
                    Part(beds, PrimitiveType.Cube, soil, new Vector3(0f, 0.53f, z), new Vector3(halfLen * 2f - 0.2f, 0.02f, 1.3f));
                    bool tall = row % 2 != 0;
                    for (float x = -halfLen + 0.5f; x < halfLen - 0.4f; x += tall ? 0.9f : 0.55f)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var at = new Vector3(x + (float)grnd.NextDouble() * 0.1f, 0.54f, z + side * 0.32f);
                            if (tall)
                            {
                                Part(beds, PrimitiveType.Cylinder, cane, at + Vector3.up * 0.8f, new Vector3(0.03f, 0.8f, 0.03f));
                                for (int l = 0; l < 4; l++)
                                {
                                    var lp = at + new Vector3(((float)grnd.NextDouble() - 0.5f) * 0.3f, 0.3f + l * 0.33f, ((float)grnd.NextDouble() - 0.5f) * 0.3f);
                                    Part(beds, PrimitiveType.Sphere, greens[grnd.Next(3)], lp, new Vector3(0.42f, 0.3f, 0.42f) * (1.1f - l * 0.12f));
                                    if (grnd.NextDouble() < 0.5) Part(beds, PrimitiveType.Sphere, fruit, lp + new Vector3(0.16f, -0.08f, 0.1f), Vector3.one * 0.09f);
                                }
                            }
                            else
                                for (int l = 0; l < 3; l++)
                                    Part(beds, PrimitiveType.Sphere, greens[grnd.Next(3)], at + new Vector3(((float)grnd.NextDouble() - 0.5f) * 0.12f, 0.08f + l * 0.03f, ((float)grnd.NextDouble() - 0.5f) * 0.12f), new Vector3(0.38f, 0.18f, 0.38f) * (1f - l * 0.2f));
                        }
                }
                StaticBatchingUtility.Combine(beds.gameObject);      // a thousand small parts drawn as a few batches
                for (int k = -1; k <= 1; k++) Part(gh.transform, PrimitiveType.Cube, glowMat, new Vector3(0f, R * 0.62f, k * 3.4f), new Vector3(R * 1.1f, 0.12f, 0.35f));     // rows of grow lights
                var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
                if (cv != null)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var go = cv.MakeExtra(5100 + k * 7, (int)Era.SpaceAge, gh.transform);
                        if (go == null) continue;
                        go.transform.localPosition = new Vector3(-4f + k * 4f, 0.16f, k % 2 == 0 ? 1.7f : -1.7f);
                        go.transform.localRotation = Quaternion.Euler(0f, k % 2 == 0 ? 180f : 0f, 0f);
                        cv.PlayExtra(go, k == 1 ? "Idle_Talking_Loop" : "Farm_Harvest", k * 0.4f);
                        if (k == 0) GreenhouseAt = go.transform;
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        var kid = cv.MakeChildExtra(5200 + k * 7, (int)Era.SpaceAge, gh.transform);
                        if (kid == null) continue;
                        var bounce = kid.AddComponent<MoonWalk>(); bounce.a = new Vector3(-6f + k * 3f, 0.16f, 8.5f); bounce.b = new Vector3(6f - k * 2f, 0.16f, 8.5f); bounce.seed = 4f + k;
                        cv.PlayExtra(kid, "Jog_Fwd_Loop", k * 0.5f);
                    }
                }
            }
            // home, hanging in the black sky
            Planet(t, new Vector3(-900f, 420f, 1400f), 60f);
        }
    }

    /// <summary>Ships leaving the station for the other worlds: they drift out of the dock, light their engines and
    /// accelerate away until they are a point of light; another follows a while later.</summary>
    public class Departures : MonoBehaviour
    {
        GameObject ship; Light flame; float t = -5f, wait;
        public void Build(Material hull, Material glow)
        {
            ship = new GameObject("Starship"); ship.transform.SetParent(transform, false);
            void P(PrimitiveType ty, Material m, Vector3 pos, Vector3 sc, Vector3 eu = default)
            {
                var g = GameObject.CreatePrimitive(ty); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(ship.transform, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.transform.localRotation = Quaternion.Euler(eu);
                g.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            P(PrimitiveType.Capsule, hull, Vector3.zero, new Vector3(5f, 18f, 5f), new Vector3(90, 0, 0));
            P(PrimitiveType.Cylinder, hull, new Vector3(0, 0, -6f), new Vector3(12f, 0.5f, 12f), new Vector3(90, 0, 0));
            P(PrimitiveType.Sphere, glow, new Vector3(0, 0, -23f), new Vector3(4f, 4f, 2f));
            flame = new GameObject("Engine light").AddComponent<Light>(); flame.transform.SetParent(ship.transform, false);
            flame.transform.localPosition = new Vector3(0, 0, -28f); flame.type = LightType.Point; flame.range = 120f; flame.color = new Color(0.6f, 0.75f, 1f);
        }
        void Update()
        {
            if (ship == null) return;
            float dt = Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f);
            if (wait > 0f) { wait -= dt; ship.SetActive(false); return; }
            ship.SetActive(true);
            t += dt;
            // 20 s drifting clear of the dock at 1 m/s, then accelerating at 2 g
            float x = t < 20f ? t * 1f : 20f + (t - 20f) * 1f + 0.5f * 20f * (t - 20f) * (t - 20f);
            ship.transform.localPosition = new Vector3(-150f, 40f, 160f) + new Vector3(0.3f, 0.15f, 1f).normalized * x;
            ship.transform.localRotation = Quaternion.LookRotation(new Vector3(0.3f, 0.15f, 1f));
            flame.intensity = t > 20f ? 5f : 0f;
            if (x > 6000f) { t = -5f; wait = Random.Range(40f, 90f); }
        }
    }

    /// <summary>Hand over hand along the truss: slow drift between two points, turning a little, never quite still.</summary>
    public class Spacewalk : MonoBehaviour
    {
        public Vector3 from, to; public float seed;
        void Update()
        {
            float t = Time.time * 0.04f + seed;
            float u = 0.5f - 0.5f * Mathf.Cos(t);
            transform.localPosition = Vector3.Lerp(from, to, u) + new Vector3(0, Mathf.Sin(t * 3.1f) * 0.15f, 0);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 25f - 60f, Mathf.Sin(t) * 30f + 90f, Mathf.Sin(t * 0.7f) * 15f);
        }
    }

    /// <summary>A supply ship: comes in slowly along the docking axis, holds at the port, then backs away and leaves.</summary>
    public class Docking : MonoBehaviour
    {
        public Vector3 port, axis = Vector3.forward; float t;
        public void Snap(float at) { t = at; Update(); }
        void Update()
        {
            t = Mathf.Repeat(t + Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f), 160f);
            // 0-60 s approach from 120 m, 60-120 docked, 120-160 backing away
            float d = t < 60f ? Mathf.Lerp(120f, 4f, Mathf.SmoothStep(0f, 1f, t / 60f)) : t < 120f ? 4f : Mathf.Lerp(4f, 160f, (t - 120f) / 40f);
            transform.localPosition = port + axis * d;
            transform.localRotation = Quaternion.LookRotation(-axis);
        }
    }

    /// <summary>A loping low-gravity walk between two places on the Moon, a long float at each step.</summary>
    public class MoonWalk : MonoBehaviour
    {
        public Vector3 a, b; public float seed;
        void Update()
        {
            float t = Time.time * 0.02f + seed;
            float u = 0.5f - 0.5f * Mathf.Cos(t);
            var p = Vector3.Lerp(a, b, u);
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 1.6f + seed * 3f)) * 0.35f;
            transform.localPosition = p + Vector3.up * hop;
            var dir = (b - a) * Mathf.Sign(Mathf.Sin(t)); dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(8f, 0, 0);
        }
    }

    /// <summary>The lander's hop: a burst of engine, up thirty metres, a hover, down again on the pad, every minute or so.</summary>
    public class LanderHop : MonoBehaviour
    {
        public ParticleSystem dust; float t; Vector3 baseP; bool init;
        void Update()
        {
            if (!init) { init = true; baseP = transform.localPosition; }
            t = Mathf.Repeat(t + Time.deltaTime * Mathf.Clamp(Time.timeScale, 0f, 1f), 70f);
            float h = t < 40f ? 0f : t < 50f ? Mathf.SmoothStep(0f, 30f, (t - 40f) / 10f) : t < 58f ? 30f : Mathf.SmoothStep(30f, 0f, (t - 58f) / 12f);
            transform.localPosition = baseP + Vector3.up * h;
            if (dust != null) { var e = dust.emission; e.rateOverTime = (t > 38f && t < 52f) || (t > 64f && t < 70f) ? 40f : 0f; }
        }
    }
}
