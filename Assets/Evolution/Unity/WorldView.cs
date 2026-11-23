using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Draws the land, water, plants, rocks, fires, buildings, sky and weather.</summary>
    public class WorldView : MonoBehaviour
    {
        Simulation sim;
        World world;

        public static Material LitMaterial, LitVertexMaterial, WaterMaterial, SkyMaterial, FireParticleMaterial, SmokeParticleMaterial, TerrainMaterial;
        Light sun;
        GameObject skyDome;
        ParticleSystem rain;

        InstanceField decor, simNodes, ground;
        readonly Dictionary<(VisualAsset, int), List<Matrix4x4>> frame = new Dictionary<(VisualAsset, int), List<Matrix4x4>>();
        float rebuildTimer;
        Vector3 groundCenter = new Vector3(-9999, 0, -9999);

        readonly Dictionary<int, GameObject> fireObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> structureObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> woodpiles = new Dictionary<int, GameObject>();
        readonly List<(Vec2 center, float radius, float level)> pondLevels = new List<(Vec2, float, float)>();
        float flash;
        public bool shadowsOn = true;
        public float viewDistance = 2000f;
        public float grassDensity = 1f;

        public static void EnsureMaterials()
        {
            if (LitMaterial != null) return;
            ArtLibrary.Init();
            var lit = Shader.Find("Evolution/Lit") ?? Shader.Find("Standard");
            LitVertexMaterial = new Material(lit) { enableInstancing = true, name = "EvoLitVC" };
            LitVertexMaterial.SetFloat("_UseVertexColor", 1f);
            LitMaterial = new Material(lit) { enableInstancing = true, name = "EvoLit" };
            LitMaterial.SetFloat("_UseVertexColor", 0f);
            WaterMaterial = new Material(Shader.Find("Evolution/Water") ?? Shader.Find("Standard")) { name = "EvoWater" };
            SkyMaterial = new Material(Shader.Find("Evolution/Sky") ?? Shader.Find("Unlit/Color")) { name = "EvoSky" };
            var dot = MeshFactory.SoftDot();
            var particle = Shader.Find("Evolution/Particle") ?? Shader.Find("Sprites/Default");
            FireParticleMaterial = new Material(particle) { name = "EvoFire", mainTexture = dot };
            FireParticleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            FireParticleMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
            SmokeParticleMaterial = new Material(particle) { name = "EvoSmoke", mainTexture = dot };
            SmokeParticleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            SmokeParticleMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

            TerrainMaterial = new Material(Shader.Find("Evolution/Terrain") ?? lit) { name = "EvoTerrain" };
            void T(string prop, string tex) { var t = ArtLibrary.Tex("Art/Ground/" + tex); if (t != null) TerrainMaterial.SetTexture(prop, t); }
            T("_Grass", "grass_diff"); T("_GrassN", "grass_nor");
            T("_Forest", "forest_diff"); T("_ForestN", "forest_nor");
            T("_Sand", "sand_diff"); T("_SandN", "sand_nor");
            T("_Dirt", "dirt_diff"); T("_DirtN", "dirt_nor");
            T("_Rock", "rock_diff"); T("_RockN", "rock_nor");
            T("_Snow", "snow_diff");
            TerrainMaterial.SetFloat("_SeaLevel", World.SeaLevel);
        }

        public static Vector3 ToWorld(World w, Vec2 p, float lift = 0f) => new Vector3(p.x, w.HeightAt(p) + lift, p.y);

        public void Build(Simulation s)
        {
            sim = s; world = s.world;
            EnsureMaterials();
            BuildTerrain();
            BuildWater();
            BuildSkyAndLight();
            BuildRain();
            decor = new InstanceField(World.Size);
            simNodes = new InstanceField(World.Size);
            ground = new InstanceField(World.Size);
            BuildDecor();
            RebuildSimNodes();
        }

        // ------------------------------------------------------------ terrain

        static Vector4 BiomeWeights(Biome b) => b switch
        {
            Biome.Grassland => new Vector4(1f, 0.05f, 0f, 0.05f),
            Biome.Forest => new Vector4(0.25f, 1f, 0f, 0.1f),
            Biome.Beach => new Vector4(0f, 0f, 1f, 0f),
            Biome.Sea => new Vector4(0f, 0f, 0.7f, 0.3f),
            Biome.DeepSea => new Vector4(0f, 0f, 0.5f, 0.5f),
            Biome.Hills => new Vector4(0.55f, 0.05f, 0f, 0.45f),
            Biome.Mountain => new Vector4(0.1f, 0f, 0f, 1f),
            Biome.Pond => new Vector4(0f, 0.2f, 0.2f, 0.8f),
            _ => new Vector4(1, 0, 0, 0)
        };

        void BuildTerrain()
        {
            const int per = 32;
            int chunks = World.Grid / per;
            // Smoothed biome weights per grid vertex
            var weights = new Vector4[World.Grid + 1, World.Grid + 1];
            for (int x = 0; x <= World.Grid; x++)
                for (int y = 0; y <= World.Grid; y++)
                {
                    Vector4 w = Vector4.zero; int c = 0;
                    for (int dx = -2; dx <= 1; dx++)
                        for (int dy = -2; dy <= 1; dy++)
                        {
                            int bx = Mathf.Clamp(x + dx, 0, World.Grid - 1), by = Mathf.Clamp(y + dy, 0, World.Grid - 1);
                            w += BiomeWeights(world.biome[bx, by]); c++;
                        }
                    weights[x, y] = w / c;
                }

            for (int cx = 0; cx < chunks; cx++)
                for (int cy = 0; cy < chunks; cy++)
                {
                    var verts = new List<Vector3>();
                    var cols = new List<Color>();
                    var uvs = new List<Vector2>();
                    var tris = new List<int>();
                    int n = per + 1;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            int gx = cx * per + x, gy = cy * per + y;
                            float h = world.height[gx, gy];
                            verts.Add(new Vector3(gx * World.Cell, h, gy * World.Cell));
                            var w = weights[gx, gy];
                            cols.Add(new Color(w.x, w.y, w.z, w.w));
                            uvs.Add(new Vector2(gx * World.Cell / 5f, gy * World.Cell / 5f));
                        }
                    for (int y = 0; y < per; y++)
                        for (int x = 0; x < per; x++)
                        {
                            int i = y * n + x;
                            tris.Add(i); tris.Add(i + n); tris.Add(i + 1);
                            tris.Add(i + 1); tris.Add(i + n); tris.Add(i + n + 1);
                        }
                    var mesh = new Mesh { name = $"Terrain{cx}_{cy}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
                    mesh.RecalculateNormals(); FixSeamNormals(mesh, cx * per, cy * per, n);
                    mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(transform);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = TerrainMaterial;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
        }

        /// <summary>Normals from the whole height field, so chunk edges do not show seams.</summary>
        void FixSeamNormals(Mesh mesh, int ox, int oy, int n)
        {
            var normals = new Vector3[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int gx = ox + x, gy = oy + y;
                    float hl = world.height[Mathf.Max(gx - 1, 0), gy], hr = world.height[Mathf.Min(gx + 1, World.Grid), gy];
                    float hd = world.height[gx, Mathf.Max(gy - 1, 0)], hu = world.height[gx, Mathf.Min(gy + 1, World.Grid)];
                    normals[y * n + x] = new Vector3(hl - hr, 2f * World.Cell, hd - hu).normalized;
                }
            mesh.normals = normals;
        }

        void BuildWater()
        {
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Destroy(sea.GetComponent<Collider>());
            sea.name = "Sea";
            sea.transform.SetParent(transform);
            sea.transform.position = new Vector3(World.Size / 2, World.SeaLevel - 0.3f, World.Size / 2);
            sea.transform.localScale = new Vector3(World.Size / 10f * 3f, 1, World.Size / 10f * 3f);
            sea.GetComponent<MeshRenderer>().sharedMaterial = WaterMaterial;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            foreach (var pd in world.ponds)
            {
                float rim = float.MaxValue;
                for (int i = 0; i < 24; i++)
                {
                    float a = i / 24f * Mathf.PI * 2;
                    rim = Mathf.Min(rim, world.HeightAt(pd.center + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (pd.radius * 1.15f)));
                }
                float level = rim - 0.35f;
                pondLevels.Add((pd.center, pd.radius, level));
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(disc.GetComponent<Collider>());
                disc.name = "Pond";
                disc.transform.SetParent(transform);
                disc.transform.position = new Vector3(pd.center.x, level, pd.center.y);
                disc.transform.localScale = new Vector3(pd.radius * 2.4f, 0.02f, pd.radius * 2.4f);
                var mr = disc.GetComponent<MeshRenderer>();
                mr.sharedMaterial = WaterMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Water surface height near a point (pond or sea), or NaN if none.</summary>
        public float WaterLevelAt(Vec2 p)
        {
            foreach (var pl in pondLevels) if (Vec2.Dist(pl.center, p) < pl.radius * 1.3f) return pl.level;
            if (world.HeightAt(p) < World.SeaLevel + 1f) return World.SeaLevel - 0.3f;
            return float.NaN;
        }

        void BuildSkyAndLight()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            RenderSettings.sun = sun;

            skyDome = new GameObject("Sky");
            skyDome.transform.SetParent(transform);
            skyDome.AddComponent<MeshFilter>().sharedMesh = MeshFactory.SkyDome();
            var mr = skyDome.AddComponent<MeshRenderer>();
            mr.sharedMaterial = SkyMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            skyDome.transform.localScale = Vector3.one * 9000f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = null;
        }

        void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.loop = true; main.startLifetime = 1.2f; main.startSpeed = 0f; main.startSize = 0.06f;
            main.maxParticles = 6000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.45f);
            var vel = rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-2f); vel.y = new ParticleSystem.MinMaxCurve(-28f); vel.z = new ParticleSystem.MinMaxCurve(0f);
            var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(80, 1, 80);
            var em = rain.emission; em.rateOverTime = 3000;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 6f; r.velocityScale = 0.03f;
            r.sharedMaterial = SmokeParticleMaterial;
        }

        void UpdateSkyAndLight()
        {
            float hour = world.HourOfDay;
            float dayAngle = (hour - 6f) / 24f * 360f;                 // 6:00 sunrise at horizon
            float season = Mathf.Cos((world.DayOfYear - 135) / 360f * Mathf.PI * 2);   // 1 summer, -1 winter
            float elevation = Mathf.Sin(dayAngle * Mathf.Deg2Rad) * (55f + season * 15f);
            float azimuth = dayAngle + 90f;
            sun.transform.rotation = Quaternion.Euler(Mathf.Max(elevation, -10f), azimuth, 0);
            float day = Mathf.Clamp01(Mathf.InverseLerp(-6f, 12f, elevation));
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(elevation - 4f) / 14f);
            float cloud = world.raining ? (world.storm ? 0.75f : 0.5f) : 0f;

            Color sunCol = Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1f, 0.96f, 0.88f), Mathf.InverseLerp(0, 30, elevation));
            sun.color = sunCol;
            sun.intensity = Mathf.Lerp(0f, 1.25f, day) * (1f - cloud * 0.7f) + flash * 2f;
            sun.shadowStrength = 0.85f * (1 - cloud);
            sun.shadows = shadowsOn ? LightShadows.Soft : LightShadows.None;

            Color zenith = Color.Lerp(new Color(0.01f, 0.015f, 0.04f), new Color(0.24f, 0.45f, 0.82f), day);
            Color horizon = Color.Lerp(new Color(0.03f, 0.04f, 0.08f), new Color(0.72f, 0.82f, 0.93f), day);
            horizon = Color.Lerp(horizon, new Color(0.95f, 0.5f, 0.3f), dusk * 0.7f);
            Color grey = Color.Lerp(new Color(0.05f, 0.05f, 0.06f), new Color(0.55f, 0.57f, 0.6f), day);
            zenith = Color.Lerp(zenith, grey, cloud); horizon = Color.Lerp(horizon, grey * 1.1f, cloud);
            if (flash > 0) { zenith += Color.white * flash * 0.6f; horizon += Color.white * flash * 0.6f; }
            SkyMaterial.SetColor("_Zenith", zenith);
            SkyMaterial.SetColor("_Horizon", horizon);
            SkyMaterial.SetColor("_Ground", horizon * 0.6f);
            SkyMaterial.SetVector("_SunDir", -sun.transform.forward);
            SkyMaterial.SetColor("_SunColor", sunCol * (1 - cloud) * day);
            SkyMaterial.SetFloat("_Stars", (1 - day) * (1 - cloud));

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.06f, 0.07f, 0.12f), zenith * 0.9f + new Color(0.1f, 0.1f, 0.1f), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.05f, 0.05f, 0.08f), horizon * 0.7f, day);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.03f, 0.03f, 0.03f), new Color(0.22f, 0.2f, 0.16f), day);
            RenderSettings.fogColor = horizon;
            RenderSettings.fogStartDistance = world.raining ? 60f : 250f;
            RenderSettings.fogEndDistance = world.raining ? viewDistance * 0.45f : viewDistance;

            var cam = Camera.main;
            if (cam != null)
            {
                skyDome.transform.position = cam.transform.position;
                skyDome.transform.localScale = Vector3.one * cam.farClipPlane * 1.8f;
                cam.farClipPlane = Mathf.Max(viewDistance + 200f, 2000f);
                cam.backgroundColor = horizon;
                var rp = rain.transform; rp.position = cam.transform.position + Vector3.up * 25f + cam.transform.forward * 15f;
            }

            if (world.raining && !rain.isPlaying) rain.Play();
            else if (!world.raining && rain.isPlaying) rain.Stop();

            if (world.storm && Random.value < 0.004f) flash = 1f;
            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime * 4f);
        }

        // ------------------------------------------------------------ vegetation, rocks, ground cover

        static uint Hash(int x, int y, int salt)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(salt * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return h;
        }
        static float H01(int x, int y, int salt) => (Hash(x, y, salt) & 0xFFFFFF) / (float)0x1000000;

        float Slope(Vec2 p)
        {
            float a = world.HeightAt(p + new Vec2(3, 0)) - world.HeightAt(p - new Vec2(3, 0));
            float b = world.HeightAt(p + new Vec2(0, 3)) - world.HeightAt(p - new Vec2(0, 3));
            return Mathf.Sqrt(a * a + b * b) / 6f;
        }

        Vector3 Ground(Vec2 p, float sink = 0.05f) => new Vector3(p.x, world.HeightAt(p) - sink, p.y);

        /// <summary>The forests, scattered trees and boulders that make the island feel full (looks only; people use the simulated ones).</summary>
        void BuildDecor()
        {
            decor.Clear();
            const float step = 9f;
            int cells = (int)(World.Size / step);
            Vec2 cave = world.caveEntrance;
            for (int x = 0; x < cells; x++)
                for (int y = 0; y < cells; y++)
                {
                    float r = H01(x, y, 1);
                    Vec2 p = new Vec2((x + H01(x, y, 2)) * step, (y + H01(x, y, 3)) * step);
                    var b = world.BiomeAt(p);
                    if (b == Biome.DeepSea || b == Biome.Sea || b == Biome.Pond) continue;
                    if (Vec2.Dist(p, cave) < 30f) continue;
                    float h = world.HeightAt(p);
                    float slope = Slope(p);
                    float yaw = H01(x, y, 4) * 360f;
                    float sc = 0.8f + H01(x, y, 5) * 0.5f;
                    int v = (int)(H01(x, y, 6) * 4);
                    switch (b)
                    {
                        case Biome.Forest:
                            if (slope < 0.8f && r < 0.62f)
                            {
                                bool pine = h > 120f || H01(x / 6, y / 6, 7) < 0.3f;
                                decor.Add(pine ? ArtLibrary.Conifer(1 + v % 3) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc);
                            }
                            else if (r < 0.66f) decor.Add(ArtLibrary.Rock("rock_moss_set_01", new Color(0.9f, 0.95f, 0.85f)), Ground(p, 0.2f), yaw, sc * 0.8f);
                            break;
                        case Biome.Grassland:
                            if (r < 0.035f && slope < 0.6f) decor.Add(ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc);
                            else if (r < 0.055f) decor.Add(ArtLibrary.Bush("bush", 1), Ground(p, 0.1f), yaw, sc * 1.2f);
                            else if (r < 0.062f) decor.Add(ArtLibrary.Rock("boulder_01", Color.white), Ground(p, 0.3f), yaw, sc);
                            break;
                        case Biome.Hills:
                            if (r < 0.16f && slope < 0.9f) decor.Add(ArtLibrary.Conifer(1 + v % 3), Ground(p, 0.3f), yaw, sc * 0.9f);
                            else if (r < 0.23f) decor.Add(ArtLibrary.Rock(v % 2 == 0 ? "namaqualand_boulder_02" : "rock_moss_set_02", Color.white), Ground(p, 0.3f), yaw, sc * 1.3f, H01(x, y, 8) * 20f);
                            break;
                        case Biome.Mountain:
                            if (r < 0.05f && h < 320f && slope < 0.9f) decor.Add(ArtLibrary.Conifer(1 + v % 3), Ground(p, 0.3f), yaw, sc * 0.75f);
                            else if (r < 0.16f) decor.Add(ArtLibrary.Rock(v % 2 == 0 ? "boulder_01" : "namaqualand_boulder_02", new Color(0.9f, 0.9f, 0.92f)), Ground(p, 0.4f), yaw, sc * 2.2f, H01(x, y, 8) * 30f);
                            break;
                        case Biome.Beach:
                            if (r < 0.012f) decor.Add(ArtLibrary.Rock("dead_tree_trunk", new Color(0.85f, 0.82f, 0.78f)), Ground(p, 0.05f), yaw, sc * 1.4f);
                            else if (r < 0.03f) decor.Add(ArtLibrary.Rock("coast_rocks_01", Color.white, "", 120f), Ground(p, 0.8f), yaw, 0.12f * sc);
                            break;
                    }
                }
        }

        /// <summary>Grass, ferns, weeds and pebbles in a circle around the camera.</summary>
        void RebuildGround(Vector3 cam)
        {
            ground.Clear();
            if (grassDensity <= 0.01f) return;
            const float step = 2.6f;
            const float radius = 120f;
            int r = (int)(radius / step);
            int ox = (int)(cam.x / step), oy = (int)(cam.z / step);
            var grassA = ArtLibrary.Plant("grass_medium_01", 30f);
            var grassB = ArtLibrary.Plant("grass_medium_02", 30f);
            var bermuda = ArtLibrary.Plant("grass_bermuda_01", 25f);
            var fern = ArtLibrary.Plant("fern_02", 40f);
            var weed = ArtLibrary.Plant("weed_plant_02", 30f);
            var nettle = ArtLibrary.Plant("nettle_plant", 30f);
            var shrub = ArtLibrary.Plant("shrub_04", 40f);
            var pebbles = ArtLibrary.Rock("rock_07", Color.white, "", 30f);
            var stone = ArtLibrary.Rock("stone_01", Color.white, "", 30f);
            var stump = ArtLibrary.Rock("tree_stump_01", Color.white, "", 50f);
            var log = ArtLibrary.Rock("dead_tree_trunk", Color.white, "", 50f);
            float r2 = radius * radius;
            for (int x = ox - r; x <= ox + r; x++)
                for (int y = oy - r; y <= oy + r; y++)
                {
                    float px = (x + H01(x, y, 11)) * step, py = (y + H01(x, y, 12)) * step;
                    float dx = px - cam.x, dy = py - cam.z;
                    if (dx * dx + dy * dy > r2) continue;
                    float roll = H01(x, y, 13);
                    if (roll > grassDensity) continue;
                    roll /= Mathf.Max(0.01f, grassDensity);
                    Vec2 p = new Vec2(px, py);
                    var b = world.BiomeAt(p);
                    float yaw = H01(x, y, 14) * 360f, sc = 0.75f + H01(x, y, 15) * 0.6f;
                    switch (b)
                    {
                        case Biome.Grassland:
                            if (roll < 0.55f) ground.Add(roll < 0.3f ? grassA : grassB, Ground(p), yaw, sc * 1.3f);
                            else if (roll < 0.7f) ground.Add(bermuda, Ground(p), yaw, sc * 1.6f);
                            else if (roll < 0.74f) ground.Add(weed, Ground(p), yaw, sc);
                            else if (roll < 0.75f) ground.Add(pebbles, Ground(p, 0.02f), yaw, sc);
                            break;
                        case Biome.Forest:
                            if (roll < 0.18f) ground.Add(fern, Ground(p), yaw, sc);
                            else if (roll < 0.26f) ground.Add(grassB, Ground(p), yaw, sc);
                            else if (roll < 0.3f) ground.Add(shrub, Ground(p), yaw, sc * 1.5f);
                            else if (roll < 0.33f) ground.Add(nettle, Ground(p), yaw, sc);
                            else if (roll < 0.334f) ground.Add(stump, Ground(p, 0.1f), yaw, sc);
                            else if (roll < 0.338f) ground.Add(log, Ground(p, 0.05f), yaw, sc * 1.2f);
                            break;
                        case Biome.Hills:
                            if (roll < 0.3f && Slope(p) < 0.7f) ground.Add(roll < 0.15f ? grassA : bermuda, Ground(p), yaw, sc * 1.2f);
                            else if (roll < 0.36f) ground.Add(stone, Ground(p, 0.05f), yaw, sc * 2f);
                            break;
                        case Biome.Mountain:
                            if (roll < 0.05f) ground.Add(stone, Ground(p, 0.05f), yaw, sc * 3f);
                            break;
                        case Biome.Beach:
                            if (roll < 0.04f) ground.Add(pebbles, Ground(p, 0.02f), yaw, sc * 1.5f);
                            break;
                    }
                }
            // Reeds around ponds
            foreach (var pd in world.ponds)
            {
                if (Vec2.Dist(pd.center, new Vec2(cam.x, cam.z)) > radius + pd.radius) continue;
                int count = (int)(pd.radius * 2.5f * grassDensity);
                for (int i = 0; i < count; i++)
                {
                    float a = H01(i, (int)pd.center.x, 21) * Mathf.PI * 2;
                    float rr = pd.radius * (0.95f + H01(i, (int)pd.center.y, 22) * 0.35f);
                    Vec2 p = pd.center + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                    ground.Add(grassB, Ground(p, 0.1f), a * 57f, 2.6f + H01(i, 3, 23));
                }
            }
            groundCenter = cam;
        }

        // Sim resources: what people actually gather. Mapped to the right model per kind.
        VisualAsset procMushroom, procToadstool, procGrain, procField, procSprout, procClay, procShell, procCarcass;

        VisualAsset Proc(ref VisualAsset slot, string key, Mesh m)
        {
            if (slot != null) return slot;
            slot = new VisualAsset { key = key, lod0Distance = 40f, castShadows = false };
            slot.lods[0] = m; slot.lods[1] = m;
            slot.materials[0] = new[] { LitVertexMaterial }; slot.materials[1] = slot.materials[0];
            return slot;
        }

        void RebuildSimNodes()
        {
            simNodes.Clear();
            foreach (var n in world.nodes)
            {
                if (!n.alive) continue;
                Vec2 p = n.pos;
                int v = Mathf.Abs(n.id * 7919) % 4;
                float yaw = (n.id * 137.5f) % 360f;
                float sc = 0.85f + ((n.id * 31) % 40) / 100f;
                switch (n.kind)
                {
                    case NodeKind.Tree:
                        bool pine = world.BiomeAt(p) == Biome.Forest && (n.id % 3 == 0 || world.HeightAt(p) > 120);
                        simNodes.Add(pine ? ArtLibrary.Conifer(1 + v % 3) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc); break;
                    case NodeKind.AppleTree: simNodes.Add(n.amount > 2 ? ArtLibrary.AppleTree(1 + v % 2) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc * 0.8f); break;
                    case NodeKind.Willow: simNodes.Add(ArtLibrary.Broadleaf(2), Ground(p, 0.3f), yaw, sc * 0.9f); break;
                    case NodeKind.BerryBush: simNodes.Add(n.amount > 2 ? ArtLibrary.Bush("bluebush", 1 + v % 2) : ArtLibrary.Bush("bush", 1), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.PoisonBerryBush: simNodes.Add(n.amount > 2 ? ArtLibrary.Bush("redbush", 1 + v % 2) : ArtLibrary.Bush("bush", 1), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.HazelBush: simNodes.Add(ArtLibrary.Bush("hazel", 1 + v % 2), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.GrassPatch: simNodes.Add(ArtLibrary.Plant("grass_medium_01", 30f, false, new Color(1.1f, 1.0f, 0.75f)), Ground(p), yaw, 2f); break;
                    case NodeKind.FiberPlants: simNodes.Add(ArtLibrary.Plant("nettle_plant", 30f), Ground(p), yaw, 1.4f); break;
                    case NodeKind.Reeds: simNodes.Add(ArtLibrary.Plant("grass_medium_02", 30f), Ground(p), yaw, 3f); break;
                    case NodeKind.RootPatch: simNodes.Add(ArtLibrary.Plant("weed_plant_02", 30f), Ground(p), yaw, 1.6f); break;
                    case NodeKind.MushroomPatch: if (n.amount >= 1) simNodes.Add(Proc(ref procMushroom, "mush", MeshFactory.Mushrooms(1, new Color(0.5f, 0.35f, 0.2f))), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.ToadstoolPatch: if (n.amount >= 1) simNodes.Add(Proc(ref procToadstool, "toad", MeshFactory.Mushrooms(2, new Color(0.85f, 0.1f, 0.08f))), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.GrainPatch: simNodes.Add(n.amount >= 1 ? Proc(ref procGrain, "grain", MeshFactory.GrainPatch(3, 1.2f)) : ArtLibrary.Plant("grass_bermuda_01", 25f), Ground(p, 0f), yaw, n.amount >= 1 ? 1f : 3f); break;
                    case NodeKind.Field: simNodes.Add(n.amount >= 5 ? Proc(ref procField, "field", MeshFactory.GrainPatch(4, 3.5f)) : Proc(ref procSprout, "sprout", MeshFactory.GrassTuft(5, new Color(0.4f, 0.6f, 0.25f), 60, 0.3f)), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.FlintRocks: simNodes.Add(ArtLibrary.Rock("rock_07", new Color(0.55f, 0.52f, 0.5f), "_flint"), Ground(p, 0.02f), yaw, 3f); break;
                    case NodeKind.GraniteRocks: simNodes.Add(ArtLibrary.Rock(v % 2 == 0 ? "boulder_01" : "namaqualand_boulder_02", new Color(1f, 0.95f, 0.92f)), Ground(p, 0.25f), yaw, sc); break;
                    case NodeKind.LimestoneRocks: simNodes.Add(ArtLibrary.Rock("boulder_01", new Color(1.35f, 1.3f, 1.2f), "_lime"), Ground(p, 0.25f), yaw, sc * 0.9f); break;
                    case NodeKind.ObsidianRocks: simNodes.Add(ArtLibrary.Rock("stone_01", new Color(0.18f, 0.16f, 0.2f), "_obs"), Ground(p, 0.05f), yaw, 3.5f); break;
                    case NodeKind.PyriteRocks: simNodes.Add(ArtLibrary.Rock("stone_01", new Color(1.4f, 1.15f, 0.55f), "_pyr"), Ground(p, 0.05f), yaw, 3f); break;
                    case NodeKind.CopperRocks: simNodes.Add(ArtLibrary.Rock("namaqualand_boulder_02", new Color(0.65f, 1.05f, 0.85f), "_cu"), Ground(p, 0.25f), yaw, sc * 0.8f); break;
                    case NodeKind.ClayBank: simNodes.Add(Proc(ref procClay, "clay", MeshFactory.Flat(1, new Color(0.66f, 0.42f, 0.28f), 2.2f)), Ground(p, 0.05f), yaw, 1f); break;
                    case NodeKind.ShellfishBed: if (n.amount >= 1) simNodes.Add(Proc(ref procShell, "shell", MeshFactory.Rocks(3, new Color(0.25f, 0.24f, 0.3f), 8, 0.18f)), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.Carcass: simNodes.Add(Proc(ref procCarcass, "carcass", MeshFactory.Carcass()), Ground(p, 0f), yaw, 1f); break;
                }
            }
        }

        void DrawVegetation()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            if ((cp - groundCenter).sqrMagnitude > 18f * 18f) RebuildGround(cp);
            foreach (var l in frame.Values) l.Clear();
            float lodScale = Mathf.Clamp(cam.fieldOfView / 60f, 0.4f, 1.5f);
            decor.Collect(cp, viewDistance, lodScale, frame);
            simNodes.Collect(cp, viewDistance, lodScale, frame);
            ground.Collect(cp, 130f, lodScale, frame);
            InstanceField.Draw(frame, shadowsOn, cp);
        }

        // ------------------------------------------------------------ fires & structures

        GameObject MakeFire(Fire f)
        {
            var go = new GameObject("Fire " + f.id);
            go.transform.SetParent(transform);
            go.transform.position = ToWorld(world, f.pos, 0.05f);
            if (f.kind != FireKind.Wild)
            {
                var pitAsset = ArtLibrary.Rock("stone_fire_pit", Color.white);
                var pit = AssetObject(pitAsset, "Pit");
                pit.transform.SetParent(go.transform, false);
                pit.transform.localScale = Vector3.one * 1.1f;
                var logs = new GameObject("Logs");
                logs.transform.SetParent(go.transform, false);
                logs.AddComponent<MeshFilter>().sharedMesh = MeshFactory.LogsAndStones();
                logs.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
                logs.transform.localScale = Vector3.one * 0.6f;
            }
            float size = f.kind == FireKind.Wild ? 4f : 1f;
            var flames = new GameObject("Flames").AddComponent<ParticleSystem>();
            flames.transform.SetParent(go.transform, false);
            flames.transform.localPosition = Vector3.up * (f.kind == FireKind.Wild ? 3f : 0.2f);
            flames.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var main = flames.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * size, 1.8f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f * size, 0.7f * size);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.12f, 0.9f), new Color(1f, 0.8f, 0.3f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = flames.emission; em.rateOverTime = 40 * size;
            var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = 0.25f * size;
            var col = flames.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1, 0.8f, 0.4f), 0), new GradientColorKey(new Color(1, 0.3f, 0.05f), 0.6f), new GradientColorKey(new Color(0.3f, 0.05f, 0), 1) },
                      new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = flames.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            flames.GetComponent<ParticleSystemRenderer>().sharedMaterial = FireParticleMaterial;

            var smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(go.transform, false);
            smoke.transform.localPosition = Vector3.up * (f.kind == FireKind.Wild ? 6f : 1.2f);
            smoke.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var sm = smoke.main;
            sm.startLifetime = 6f; sm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f); sm.startSize = new ParticleSystem.MinMaxCurve(0.8f * size, 1.6f * size);
            sm.startColor = new Color(0.35f, 0.35f, 0.35f, 0.25f); sm.simulationSpace = ParticleSystemSimulationSpace.World; sm.maxParticles = 200;
            var sem = smoke.emission; sem.rateOverTime = 6 * size;
            var ssz = smoke.sizeOverLifetime; ssz.enabled = true; ssz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.5f));
            var scol = smoke.colorOverLifetime; scol.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(Color.gray, 0), new GradientColorKey(Color.gray, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(0, 1) });
            scol.color = sg;
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = SmokeParticleMaterial;

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = Vector3.up * 1.5f * size;
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 22f * size; l.intensity = 2.2f;
            l.shadows = LightShadows.None;
            return go;
        }

        /// <summary>A GameObject showing the detailed version of an art asset.</summary>
        public static GameObject AssetObject(VisualAsset a, string name)
        {
            var go = new GameObject(name);
            if (a == null || a.lods[0] == null) return go;
            go.AddComponent<MeshFilter>().sharedMesh = a.lods[0];
            go.AddComponent<MeshRenderer>().sharedMaterials = a.materials[0];
            return go;
        }

        /// <summary>A rock shelter: big scanned boulders around a dark opening.</summary>
        void BuildCave(GameObject root)
        {
            var big = ArtLibrary.Rock("namaqualand_boulder_02", new Color(0.92f, 0.9f, 0.88f), "_cave", 200f);
            var moss = ArtLibrary.Rock("rock_moss_set_01", Color.white, "_cave", 200f);
            var boulder = ArtLibrary.Rock("boulder_01", new Color(0.9f, 0.88f, 0.86f), "_cave", 200f);
            void Rock(VisualAsset a, Vector3 pos, Vector3 euler, float scale)
            {
                var r = AssetObject(a, "Rock");
                r.transform.SetParent(root.transform, false);
                r.transform.localPosition = pos; r.transform.localRotation = Quaternion.Euler(euler); r.transform.localScale = Vector3.one * scale;
            }
            Rock(big, new Vector3(-5.5f, -0.5f, 2.5f), new Vector3(0, 80, 0), 7f);
            Rock(big, new Vector3(5.5f, -0.5f, 2.5f), new Vector3(0, -95, 0), 7.5f);
            Rock(boulder, new Vector3(0, 3.2f, 3.5f), new Vector3(15, 30, 0), 6.5f);
            Rock(big, new Vector3(0, 0.5f, 9f), new Vector3(0, 0, 0), 10f);
            Rock(moss, new Vector3(-8, -0.5f, -0.5f), new Vector3(0, 40, 0), 2.2f);
            Rock(moss, new Vector3(8.5f, -0.5f, -1f), new Vector3(0, 160, 0), 2.0f);
            var dark = new GameObject("Shadow");
            dark.transform.SetParent(root.transform, false);
            dark.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Flat(9, new Color(0.03f, 0.025f, 0.02f), 1f);
            dark.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
            dark.transform.localPosition = new Vector3(0, 1.8f, 3.6f);
            dark.transform.localRotation = Quaternion.Euler(-80, 0, 0);
            dark.transform.localScale = new Vector3(3.2f, 1f, 2.4f);
        }

        void SyncFires()
        {
            foreach (var f in world.fires)
            {
                if (!f.alive) continue;
                if (!fireObjects.ContainsKey(f.id)) fireObjects[f.id] = MakeFire(f);
            }
            var dead = new List<int>();
            foreach (var kv in fireObjects)
            {
                var f = world.fires.Find(x => x.id == kv.Key);
                if (f == null || !f.alive) { Destroy(kv.Value); dead.Add(kv.Key); continue; }
                var l = kv.Value.GetComponentInChildren<Light>();
                if (l != null) l.intensity = (f.fuelMinutes < 20 ? 0.8f : 2.2f) * (0.85f + Mathf.PerlinNoise(Time.time * 4f, f.id) * 0.3f);
            }
            foreach (var d in dead) fireObjects.Remove(d);

            foreach (var t in sim.tribes)
            {
                if (t.extinct || !t.HasFire || t.woodpile <= 0) { if (woodpiles.TryGetValue(t.id, out var w)) { Destroy(w); woodpiles.Remove(t.id); } continue; }
                if (!woodpiles.ContainsKey(t.id))
                {
                    var go = new GameObject("Woodpile");
                    go.transform.SetParent(transform);
                    go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Woodpile();
                    go.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
                    go.transform.position = ToWorld(world, t.fire.pos + new Vec2(2.5f, 1.5f));
                    woodpiles[t.id] = go;
                }
                woodpiles[t.id].transform.localScale = Vector3.one * Mathf.Clamp(t.woodpile / 30f, 0.3f, 1.4f);
            }
        }

        void SyncStructures()
        {
            foreach (var s in world.structures)
            {
                if (!structureObjects.TryGetValue(s.id, out var go))
                {
                    go = new GameObject(s.kind.ToString());
                    go.transform.SetParent(transform);
                    if (s.kind == StructureKind.Cave) BuildCave(go);
                    else
                    {
                        Mesh mesh = s.kind == StructureKind.Hut ? MeshFactory.Hut(s.id) : MeshFactory.Kiln();
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        go.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
                    }
                    Vector3 pos = ToWorld(world, s.pos, -0.3f);
                    float yaw = (s.id * 61) % 360;
                    if (s.kind == StructureKind.Cave)
                    {
                        // Face downhill, set the rock behind the entrance.
                        Vec2 dx = new Vec2(8, 0), dy = new Vec2(0, 8);
                        float gx = world.HeightAt(s.pos + dx) - world.HeightAt(s.pos - dx), gy = world.HeightAt(s.pos + dy) - world.HeightAt(s.pos - dy);
                        Vector3 uphill = new Vector3(gx, 0, gy).normalized;
                        if (uphill.sqrMagnitude < 0.01f) uphill = Vector3.forward;
                        yaw = Quaternion.LookRotation(uphill).eulerAngles.y;
                        pos += uphill * 0.5f - Vector3.up * 0.4f;
                    }
                    go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                    structureObjects[s.id] = go;
                }
                float pr = Mathf.Clamp01(s.progress);
                go.transform.localScale = s.kind == StructureKind.Cave ? Vector3.one : new Vector3(1, Mathf.Max(0.15f, pr), 1);
            }
            var gone = new List<int>();
            foreach (var kv in structureObjects) if (!world.structures.Exists(s => s.id == kv.Key)) { Destroy(kv.Value); gone.Add(kv.Key); }
            foreach (var g in gone) structureObjects.Remove(g);
        }

        void Update()
        {
            if (sim == null) return;
            UpdateSkyAndLight();
            rebuildTimer -= Time.unscaledDeltaTime;
            if (rebuildTimer <= 0) { RebuildSimNodes(); SyncStructures(); rebuildTimer = 2f; }
            SyncFires();
            DrawVegetation();
        }

        public void ShowLightning() { flash = 1f; }
    }
}
