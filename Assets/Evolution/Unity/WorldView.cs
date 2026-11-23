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

        public static Material LitMaterial, LitVertexMaterial, WaterMaterial, SkyMaterial, FireParticleMaterial, SmokeParticleMaterial;
        Light sun;
        GameObject skyDome;
        ParticleSystem rain;

        // Instanced vegetation: one batch per visual kind
        class Batch
        {
            public Mesh mesh;
            public readonly List<Matrix4x4> matrices = new List<Matrix4x4>();
            public bool shadows = true;
        }
        readonly Dictionary<string, Batch> batches = new Dictionary<string, Batch>();
        readonly Dictionary<string, Mesh[]> meshVariants = new Dictionary<string, Mesh[]>();
        float rebuildTimer;
        RenderParams rpShadow, rpNoShadow;

        readonly Dictionary<int, GameObject> fireObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> structureObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> woodpiles = new Dictionary<int, GameObject>();
        float flash;
        public bool shadowsOn = true;
        public float viewDistance = 1800f;

        public static void EnsureMaterials()
        {
            if (LitMaterial != null) return;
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
            BuildMeshVariants();
            rpShadow = new RenderParams(LitVertexMaterial) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(new Vector3(World.Size / 2, 100, World.Size / 2), new Vector3(World.Size, 600, World.Size)) };
            rpNoShadow = rpShadow; rpNoShadow.shadowCastingMode = ShadowCastingMode.Off;
            RebuildBatches();
        }

        // ------------------------------------------------------------ terrain

        void BuildTerrain()
        {
            const int chunks = 4;
            int per = World.Grid / chunks;
            var noise = new Noise(world.seed + 5);
            for (int cx = 0; cx < chunks; cx++)
                for (int cy = 0; cy < chunks; cy++)
                {
                    var verts = new List<Vector3>();
                    var cols = new List<Color>();
                    var tris = new List<int>();
                    int n = per + 1;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            int gx = cx * per + x, gy = cy * per + y;
                            float h = world.height[gx, gy];
                            verts.Add(new Vector3(gx * World.Cell, h, gy * World.Cell));
                            cols.Add(GroundColor(gx, gy, h, noise));
                        }
                    for (int y = 0; y < per; y++)
                        for (int x = 0; x < per; x++)
                        {
                            int i = y * n + x;
                            tris.Add(i); tris.Add(i + n); tris.Add(i + 1);
                            tris.Add(i + 1); tris.Add(i + n); tris.Add(i + n + 1);
                        }
                    var mesh = new Mesh { name = $"Terrain{cx}_{cy}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(transform);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = LitVertexMaterial;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.layer = 0;
                }
        }

        Color GroundColor(int gx, int gy, float h, Noise noise)
        {
            int bx = Mathf.Clamp(gx, 0, World.Grid - 1), by = Mathf.Clamp(gy, 0, World.Grid - 1);
            var b = world.biome[bx, by];
            float n = noise.Fbm(gx * 0.11f, gy * 0.11f, 3);
            float slope = 0;
            if (gx > 0 && gy > 0 && gx < World.Grid && gy < World.Grid)
                slope = (Mathf.Abs(world.height[gx + 1, gy] - world.height[gx - 1, gy]) + Mathf.Abs(world.height[gx, gy + 1] - world.height[gx, gy - 1])) / (World.Cell * 2);
            Color grass = Color.Lerp(new Color(0.33f, 0.47f, 0.2f), new Color(0.46f, 0.52f, 0.24f), n);
            Color forest = Color.Lerp(new Color(0.2f, 0.32f, 0.14f), new Color(0.3f, 0.3f, 0.16f), n);
            Color sand = Color.Lerp(new Color(0.76f, 0.7f, 0.52f), new Color(0.68f, 0.62f, 0.45f), n);
            Color rock = Color.Lerp(new Color(0.45f, 0.43f, 0.4f), new Color(0.55f, 0.52f, 0.47f), n);
            Color seabed = new Color(0.45f, 0.42f, 0.32f);
            Color c;
            switch (b)
            {
                case Biome.DeepSea: case Biome.Sea: c = seabed; break;
                case Biome.Beach: c = sand; break;
                case Biome.Forest: c = forest; break;
                case Biome.Hills: c = Color.Lerp(grass, rock, 0.55f + n * 0.3f); break;
                case Biome.Mountain: c = h > 270 ? Color.Lerp(rock, Color.white, Mathf.InverseLerp(270, 300, h)) : rock; break;
                case Biome.Pond: c = new Color(0.3f, 0.3f, 0.22f); break;
                default: c = grass; break;
            }
            if (slope > 0.45f) c = Color.Lerp(c, rock, Mathf.InverseLerp(0.45f, 0.9f, slope));
            return c;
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
                // Water surface just below the lowest rim point.
                float rim = float.MaxValue;
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2;
                    rim = Mathf.Min(rim, world.HeightAt(pd.center + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (pd.radius * 1.1f)));
                }
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(disc.GetComponent<Collider>());
                disc.name = "Pond";
                disc.transform.SetParent(transform);
                disc.transform.position = new Vector3(pd.center.x, rim - 0.4f, pd.center.y);
                disc.transform.localScale = new Vector3(pd.radius * 2.3f, 0.02f, pd.radius * 2.3f);
                var mr = disc.GetComponent<MeshRenderer>();
                mr.sharedMaterial = WaterMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------ sky, light, weather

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

        // ------------------------------------------------------------ vegetation & rocks

        void BuildMeshVariants()
        {
            Mesh[] V(System.Func<int, Mesh> f, int n) { var a = new Mesh[n]; for (int i = 0; i < n; i++) a[i] = f(i * 31 + 7); return a; }
            meshVariants["broadleaf"] = V(s => MeshFactory.BroadleafTree(s), 4);
            meshVariants["pine"] = V(MeshFactory.PineTree, 3);
            meshVariants["apple"] = V(s => MeshFactory.BroadleafTree(s, new Color(0.3f, 0.48f, 0.2f), true, new Color(0.8f, 0.15f, 0.1f)), 2);
            meshVariants["appleBare"] = V(s => MeshFactory.BroadleafTree(s, new Color(0.3f, 0.48f, 0.2f)), 2);
            meshVariants["hazel"] = V(s => MeshFactory.Bush(s, new Color(0.55f, 0.4f, 0.2f), true), 2);
            meshVariants["blueBush"] = V(s => MeshFactory.Bush(s, new Color(0.2f, 0.25f, 0.7f), true), 2);
            meshVariants["redBush"] = V(s => MeshFactory.Bush(s, new Color(0.85f, 0.1f, 0.1f), true), 2);
            meshVariants["bareBush"] = V(s => MeshFactory.Bush(s, Color.black, false), 2);
            meshVariants["willow"] = V(MeshFactory.Willow, 2);
            meshVariants["grass"] = V(s => MeshFactory.GrassTuft(s, new Color(0.7f, 0.65f, 0.35f), 24, 0.6f), 3);
            meshVariants["fiber"] = V(s => MeshFactory.GrassTuft(s, new Color(0.35f, 0.5f, 0.22f), 18, 0.9f), 2);
            meshVariants["reeds"] = V(s => MeshFactory.GrassTuft(s, new Color(0.45f, 0.55f, 0.28f), 30, 1.8f), 2);
            meshVariants["roots"] = V(s => MeshFactory.GrassTuft(s, new Color(0.3f, 0.55f, 0.25f), 10, 0.4f), 2);
            meshVariants["grain"] = V(s => MeshFactory.GrainPatch(s, 1.2f), 2);
            meshVariants["field"] = V(s => MeshFactory.GrainPatch(s, 3.5f), 2);
            meshVariants["fieldSprout"] = V(s => MeshFactory.GrassTuft(s, new Color(0.4f, 0.6f, 0.25f), 60, 0.3f), 1);
            meshVariants["mushroom"] = V(s => MeshFactory.Mushrooms(s, new Color(0.5f, 0.35f, 0.2f)), 1);
            meshVariants["toadstool"] = V(s => MeshFactory.Mushrooms(s, new Color(0.85f, 0.1f, 0.08f)), 1);
            meshVariants["flint"] = V(s => MeshFactory.Rocks(s, new Color(0.3f, 0.28f, 0.27f), 4, 0.5f), 2);
            meshVariants["granite"] = V(s => MeshFactory.Rocks(s, new Color(0.58f, 0.53f, 0.5f), 3, 1.4f), 3);
            meshVariants["limestone"] = V(s => MeshFactory.Rocks(s, new Color(0.78f, 0.76f, 0.68f), 3, 1.2f), 2);
            meshVariants["obsidian"] = V(s => MeshFactory.Rocks(s, new Color(0.08f, 0.07f, 0.09f), 3, 0.7f), 1);
            meshVariants["pyrite"] = V(s => MeshFactory.Rocks(s, new Color(0.72f, 0.62f, 0.3f), 3, 0.6f), 1);
            meshVariants["copper"] = V(s => MeshFactory.Rocks(s, new Color(0.3f, 0.52f, 0.42f), 3, 0.9f), 1);
            meshVariants["clay"] = V(s => MeshFactory.Flat(s, new Color(0.66f, 0.42f, 0.28f), 2.2f), 1);
            meshVariants["shellfish"] = V(s => MeshFactory.Rocks(s, new Color(0.25f, 0.24f, 0.3f), 8, 0.18f), 1);
            meshVariants["carcass"] = new[] { MeshFactory.Carcass() };
        }

        string VisualKey(ResourceNode n, out bool shadow)
        {
            shadow = true;
            switch (n.kind)
            {
                case NodeKind.Tree:
                    return world.BiomeAt(n.pos) == Biome.Forest && (n.id % 3 == 0 || world.HeightAt(n.pos) > 120) ? "pine" : "broadleaf";
                case NodeKind.AppleTree: return n.amount > 2 ? "apple" : "appleBare";
                case NodeKind.HazelBush: return n.amount > 2 ? "hazel" : "bareBush";
                case NodeKind.BerryBush: return n.amount > 2 ? "blueBush" : "bareBush";
                case NodeKind.PoisonBerryBush: return n.amount > 2 ? "redBush" : "bareBush";
                case NodeKind.Willow: return "willow";
                case NodeKind.GrassPatch: shadow = false; return "grass";
                case NodeKind.FiberPlants: shadow = false; return "fiber";
                case NodeKind.Reeds: shadow = false; return "reeds";
                case NodeKind.RootPatch: shadow = false; return "roots";
                case NodeKind.MushroomPatch: shadow = false; return n.amount >= 1 ? "mushroom" : null;
                case NodeKind.ToadstoolPatch: shadow = false; return n.amount >= 1 ? "toadstool" : null;
                case NodeKind.GrainPatch: return n.amount >= 1 ? "grain" : "roots";
                case NodeKind.Field: return n.amount >= 5 ? "field" : "fieldSprout";
                case NodeKind.FlintRocks: return "flint";
                case NodeKind.GraniteRocks: return "granite";
                case NodeKind.LimestoneRocks: return "limestone";
                case NodeKind.ObsidianRocks: return "obsidian";
                case NodeKind.PyriteRocks: return "pyrite";
                case NodeKind.CopperRocks: return "copper";
                case NodeKind.ClayBank: shadow = false; return "clay";
                case NodeKind.ShellfishBed: shadow = false; return n.amount >= 1 ? "shellfish" : null;
                case NodeKind.Carcass: return "carcass";
                default: return null;   // water, fish
            }
        }

        void RebuildBatches()
        {
            foreach (var b in batches.Values) b.matrices.Clear();
            foreach (var n in world.nodes)
            {
                if (!n.alive) continue;
                string key = VisualKey(n, out bool shadow);
                if (key == null) continue;
                var variants = meshVariants[key];
                int vi = (n.id * 7919) % variants.Length;
                string bk = key + vi;
                if (!batches.TryGetValue(bk, out var batch)) { batch = new Batch { mesh = variants[vi], shadows = shadow }; batches[bk] = batch; }
                float rot = (n.id * 137.5f) % 360f;
                float scale = 0.85f + ((n.id * 31) % 40) / 100f;
                Vector3 p = ToWorld(world, n.pos, -0.05f);
                batch.matrices.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, rot, 0), Vector3.one * scale));
            }
        }

        void DrawBatches()
        {
            var cam = Camera.main;
            Vector3 cp = cam != null ? cam.transform.position : Vector3.zero;
            float maxD2 = viewDistance * viewDistance;
            foreach (var b in batches.Values)
            {
                if (b.matrices.Count == 0) continue;
                var rp = b.shadows && shadowsOn ? rpShadow : rpNoShadow;
                // Simple distance culling into a scratch list.
                scratch.Clear();
                foreach (var m in b.matrices)
                {
                    Vector3 pos = m.GetColumn(3);
                    float dx = pos.x - cp.x, dz = pos.z - cp.z;
                    if (dx * dx + dz * dz < maxD2) scratch.Add(m);
                }
                for (int i = 0; i < scratch.Count; i += 1023)
                    Graphics.RenderMeshInstanced(rp, b.mesh, 0, scratch, Mathf.Min(1023, scratch.Count - i), i);
            }
        }
        readonly List<Matrix4x4> scratch = new List<Matrix4x4>(4096);

        // ------------------------------------------------------------ fires & structures

        GameObject MakeFire(Fire f)
        {
            var go = new GameObject("Fire " + f.id);
            go.transform.SetParent(transform);
            go.transform.position = ToWorld(world, f.pos, 0.05f);
            if (f.kind != FireKind.Wild)
            {
                var pit = new GameObject("Pit");
                pit.transform.SetParent(go.transform, false);
                pit.AddComponent<MeshFilter>().sharedMesh = MeshFactory.LogsAndStones();
                pit.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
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
                    Mesh mesh = s.kind == StructureKind.Cave ? MeshFactory.Cave() : s.kind == StructureKind.Hut ? MeshFactory.Hut(s.id) : MeshFactory.Kiln();
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = LitVertexMaterial;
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
                        pos += uphill * 3f - Vector3.up * 1.5f;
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
            if (rebuildTimer <= 0) { RebuildBatches(); SyncStructures(); rebuildTimer = 1.5f; }
            SyncFires();
            DrawBatches();
        }

        public void ShowLightning() { flash = 1f; }
    }
}
