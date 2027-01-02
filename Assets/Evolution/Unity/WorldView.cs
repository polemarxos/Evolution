using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Draws the land, water, plants, rocks, fires, buildings, sky and weather.</summary>
    public partial class WorldView : MonoBehaviour
    {
        Simulation sim;
        World world;

        public static Material RiverMaterial, FloodMaterial, CaveRockMat;
        readonly List<GameObject> floodSheets = new List<GameObject>();
        /// <summary>The running rivers' water (they sink between their banks in a long drought).</summary>
        readonly List<GameObject> riverSheets = new List<GameObject>();
        float shownLow; public static float RiverLow; public static int TestDroughtDays = -1;
        void UpdateRiverLow()
        {
            int dd = TestDroughtDays >= 0 ? TestDroughtDays : world.droughtDays;
            float want = Mathf.Clamp01((dd - 20) / 30f) * 0.6f;
            shownLow = TestDroughtDays >= 0 ? want : Mathf.MoveTowards(shownLow, want, Time.deltaTime * 0.01f);
            RiverLow = shownLow;
            foreach (var r in riverSheets) if (r != null && Mathf.Abs(r.transform.localPosition.y + shownLow) > 0.001f) r.transform.localPosition = new Vector3(0f, -shownLow, 0f);
        }
        float sFlood;
        public static bool TestLilies;     // for the visual test: lilies whatever the season
        public static Material LitMaterial, LitVertexMaterial, WaterMaterial, PondMaterial, SkyMaterial, FireParticleMaterial, SmokeParticleMaterial, SnowParticleMaterial, TerrainMaterial;
        public static Material ReedMaterial;      // reeds and lilies: sway with the wind
        Light sun;
        GameObject skyDome;
        ParticleSystem rain;

        InstanceField decor, simNodes, ground;
        readonly Dictionary<(VisualAsset, int), List<Matrix4x4>> frame = new Dictionary<(VisualAsset, int), List<Matrix4x4>>();
        float rebuildTimer;
        bool groundSeason;
        int groundForest;
        public static bool TestForestFloor;      // for the visual test: mushrooms or bluebells all over the forest floor
        public void TestRebuildGround() { var c = Camera.main; if (c != null) RebuildGround(c.transform.position); }
        static int ForestSeason(int doy) => doy >= 190 && doy < 265 ? 2 : doy >= 25 && doy < 95 ? 1 : 0;      // mushrooms, bluebells, neither
        Vector3 groundCenter = new Vector3(-9999, 0, -9999);

        readonly Dictionary<int, GameObject> fireObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> structureObjects = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> woodpiles = new Dictionary<int, GameObject>();
        readonly List<(Vec2 center, float radius, float level)> pondLevels = new List<(Vec2, float, float)>();
        float flash;
        public bool shadowsOn = true;
        public float viewDistance = 2000f;
        public float grassDensity = 1f;
        GrassField meadow;

        public static void EnsureMaterials()
        {
            if (LitMaterial != null) return;
            ArtLibrary.Init();
            var lit = Shader.Find("Evolution/Lit") ?? Shader.Find("Standard");
            LitVertexMaterial = new Material(lit) { enableInstancing = true, name = "EvoLitVC" };
            LitVertexMaterial.SetFloat("_UseVertexColor", 1f);
            var reedSh = Shader.Find("Evolution/Reeds");
            ReedMaterial = reedSh != null ? new Material(reedSh) { name = "EvoReeds" } : LitVertexMaterial;
            LitMaterial = new Material(lit) { enableInstancing = true, name = "EvoLit" };
            LitMaterial.SetFloat("_UseVertexColor", 0f);
            WaterMaterial = new Material(Shader.Find("Evolution/Water") ?? Shader.Find("Standard")) { name = "EvoWater" };
            WaterMaterial.SetFloat("_WaveScale", 1.6f);
            WaterMaterial.SetTexture("_Swell", ArtLibrary.Tex("Art/Water/water_swell_nor"));
            WaterMaterial.SetTexture("_Ripple", ArtLibrary.Tex("Art/Water/water_ripple_nor"));
            PondMaterial = new Material(WaterMaterial) { name = "EvoPond" };
            PondMaterial.SetFloat("_WaveScale", 0.25f);
            PondMaterial.SetFloat("_Surf", 0f);
            PondMaterial.SetFloat("_Calm", 1f);      // still water: it had the sea's swell and whitecaps
            // fresh water: peaty, green-brown, darker sooner than the clear sea
            PondMaterial.SetColor("_Color", new Color(0.08f, 0.2f, 0.13f, 1f));
            PondMaterial.SetColor("_Deep", new Color(0.02f, 0.05f, 0.04f, 1f));
            PondMaterial.SetVector("_Absorb", new Vector4(0.9f, 0.45f, 0.6f, 0f));
            SkyMaterial = new Material(Shader.Find("Evolution/Sky") ?? Shader.Find("Unlit/Color")) { name = "EvoSky" };
            var dot = MeshFactory.SoftDot();
            var particle = Shader.Find("Evolution/Particle") ?? Shader.Find("Sprites/Default");
            FireParticleMaterial = new Material(particle) { name = "EvoFire", mainTexture = dot };
            FireParticleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            FireParticleMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
            SmokeParticleMaterial = new Material(particle) { name = "EvoSmoke", mainTexture = dot };
            SmokeParticleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            SmokeParticleMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SnowParticleMaterial = new Material(particle) { name = "EvoSnowFlake", mainTexture = dot };
            SnowParticleMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            SnowParticleMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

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
            sim = s; world = s.world; current = this;
            var w0 = world;
            InstanceField.GroundHeight = (x, z) => w0.HeightAt(new Vec2(x, z));
            EnsureMaterials();
            BuildTerrain();
            BuildWater();
            BuildSkyAndLight();
            BuildRain();
            ObstacleMap.Clear();
            decor = new InstanceField(World.Size) { obstacleOwner = 1 };
            simNodes = new InstanceField(World.Size) { obstacleOwner = 2 };
            ground = new InstanceField(World.Size) { obstacleOwner = 3 }; groundCleared.Clear(); groundClearedKeys.Clear();
            meadow = new GrassField(world);
            BuildDecor();
            RebuildSimNodes();
            BuildSprings();
            gameObject.AddComponent<Birds>().Init(world);
            gameObject.AddComponent<PondLife>().Init(world);
            gameObject.AddComponent<SmallLife>().Init(world); gameObject.AddComponent<Wonders>().Init(world); gameObject.AddComponent<PloughTeam>().Init(world);
            GrassField.UnderWater = UnderWater;      // no grass blades under pond or river water
            gameObject.AddComponent<VillageView>().Init(sim);
            gameObject.AddComponent<CityView>().Init(sim);
            gameObject.AddComponent<AgeLife>().Init(sim);
            gameObject.AddComponent<SeaTrade>().Init(sim);
            gameObject.AddComponent<Caravans>().Init(sim);
            gameObject.AddComponent<Armies>().Init(sim);
            gameObject.AddComponent<SkyExtras>().Init(world);
            if (GetComponent<SpaceView>() == null) gameObject.AddComponent<SpaceView>();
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

            terrainWeights = weights;
            landSeen = world.landVersion;      // a loaded history's cuts are already in the land
            for (int cx = 0; cx < chunks; cx++)
                for (int cy = 0; cy < chunks; cy++)
                {
                    var mesh = ChunkMesh(cx, cy);
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(transform);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = TerrainMaterial;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    terrainChunks[(cx, cy)] = go;
                }
        }

        const int ChunkPer = 32;
        Vector4[,] terrainWeights;
        readonly Dictionary<(int, int), GameObject> terrainChunks = new Dictionary<(int, int), GameObject>();
        Mesh ChunkMesh(int cx, int cy)
        {
            const int per = ChunkPer;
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
                    var w = terrainWeights[gx, gy];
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
            return mesh;
        }

        /// <summary>The land changed (a river cut through a bend): the terrain pieces there and every river are made again.</summary>
        int landSeen;
        public static int LandRebuilds;
        void UpdateLand()
        {
            if (world.landVersion == landSeen) return;
            landSeen = world.landVersion;
            float span = ChunkPer * World.Cell;
            int x0 = Mathf.Max(0, (int)(world.landChangeMin.x / span)), x1 = (int)(world.landChangeMax.x / span);
            int y0 = Mathf.Max(0, (int)(world.landChangeMin.y / span)), y1 = (int)(world.landChangeMax.y / span);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                {
                    if (!terrainChunks.TryGetValue((cx, cy), out var go) || go == null) continue;
                    var mesh = ChunkMesh(cx, cy);
                    var old = go.GetComponent<MeshFilter>().sharedMesh;
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    go.GetComponent<MeshCollider>().sharedMesh = mesh;
                    if (old != null) Destroy(old);
                }
            BuildRivers();
            // trees and plants that stood in the new channel
            ClearArea(world.lastCut, 4f);
            RebuildSimNodes();
            LandRebuilds++;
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
            // A finer grid near the island so waves and shore foam look smooth.
            sea.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Grid(64);
            sea.GetComponent<MeshRenderer>().sharedMaterial = WaterMaterial;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Rivers: a ribbon of water down the carved channel, flowing to the sea.
            RiverMaterial = new Material(PondMaterial) { name = "EvoRiver" };
            RiverMaterial.SetFloat("_Flow", 1f);
            RiverMaterial.SetFloat("_WaveScale", 0.3f);
            RiverMaterial.SetVector("_Absorb", new Vector4(0.7f, 0.25f, 0.3f, 0f));
            RiverMaterial.SetColor("_Color", new Color(0.07f, 0.22f, 0.18f, 1f));
            FloodMaterial = new Material(RiverMaterial) { name = "EvoFlood" };
            FloodMaterial.SetColor("_Color", new Color(0.42f, 0.33f, 0.2f, 1f));      // brown with mud
            FloodMaterial.SetVector("_Absorb", new Vector4(0.9f, 1.0f, 1.2f, 0f));
            FloodMaterial.SetColor("_Deep", new Color(0.3f, 0.23f, 0.14f, 1f));
            BuildRivers();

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
                mr.sharedMaterial = PondMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var pads = LilyPads(pd.center, pd.radius, level);
                if (pads != null) { pads.transform.SetParent(transform, true); lilyPads.Add(pads); }
                var reeds = Reeds(pd.center, pd.radius, level);
                if (reeds != null) { reeds.transform.SetParent(transform, true); reedBeds.Add(reeds.GetComponent<MeshRenderer>()); }
            }
        }


        GameObject riverHolder;
        /// <summary>Every river's water: the flood sheet, the ribbon, the foam at its mouth, stones and reeds. A loop left
        /// behind by a cut is still water: pond water, no flood sheet, no mouth.</summary>
        void BuildRivers()
        {
            if (riverHolder != null) Destroy(riverHolder);
            riverHolder = new GameObject("Rivers"); riverHolder.transform.SetParent(transform, false);
            floodSheets.Clear(); riverSheets.Clear();
            riverMouths.RemoveAll(m => m == null);
            foreach (var rv in world.rivers) BuildRiver(rv);
        }

        void BuildRiver(World.River rv)
        {
            int mouths0 = riverMouths.Count;
            // A wide sheet that rises with the flood: under the land when the river is low, over the banks when it floods.
            if (!rv.still)
            {
                var fv = new List<Vector3>(); var fc = new List<Color>(); var ft = new List<int>();
                for (int i = 0; i < rv.path.Count; i++)
                {
                    Vec2 p = rv.path[i], a = rv.path[Mathf.Max(0, i - 1)], b = rv.path[Mathf.Min(rv.path.Count - 1, i + 1)];
                    Vec2 dir = (b - a).Normalized;
                    Vec2 side = new Vec2(dir.y, -dir.x) * (rv.width[i] * 0.5f + 34f);
                    Color c = new Color(dir.x * 0.5f + 0.5f, dir.y * 0.5f + 0.5f, 0.6f, 1f);
                    fv.Add(new Vector3(p.x - side.x, rv.level[i], p.y - side.y)); fc.Add(c);
                    fv.Add(new Vector3(p.x + side.x, rv.level[i], p.y + side.y)); fc.Add(c);
                    if (i > 0) { int k = fv.Count - 4; ft.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
                }
                var fm = new Mesh { name = "Flood", indexFormat = IndexFormat.UInt32 };
                fm.SetVertices(fv); fm.SetColors(fc); fm.SetTriangles(ft, 0);
                fm.RecalculateNormals(); fm.RecalculateBounds();
                if (fm.normals.Length > 0 && fm.normals[0].y < 0) { ft.Reverse(); fm.SetTriangles(ft, 0); fm.RecalculateNormals(); }
                var fgo = new GameObject("Flood");
                fgo.transform.SetParent(riverHolder.transform);
                fgo.AddComponent<MeshFilter>().sharedMesh = fm;
                var fr = fgo.AddComponent<MeshRenderer>(); fr.sharedMaterial = FloodMaterial; fr.shadowCastingMode = ShadowCastingMode.Off;
                fgo.SetActive(false);
                floodSheets.Add(fgo);
            }
            var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
            // the mouth: where the path first reaches the sea. The river's surface eases down to the sea's over the
            // last 45 m and fans out under it, so the two waters meet at the sea's own edge instead of a raised
            // river slab ending in a straight line out over the waves.
            int mouth = -1;
            if (!rv.still) for (int i = 0; i < rv.path.Count; i++) { var bi = world.BiomeAt(rv.path[i]); if (bi == Biome.Sea || bi == Biome.DeepSea) { mouth = i; break; } }
            float[] toMouth = new float[rv.path.Count];
            if (mouth >= 0) for (int i = mouth - 1; i >= 0; i--) toMouth[i] = toMouth[i + 1] + Vec2.Dist(rv.path[i], rv.path[i + 1]);
            int last = mouth >= 0 ? Mathf.Max(1, mouth) : rv.path.Count - 1;      // ends at the shore: the sea is see-through, and a river sheet under it showed as a dark slab
            for (int i = 0; i <= last; i++)
            {
                Vec2 p = rv.path[i], a = rv.path[Mathf.Max(0, i - 1)], b = rv.path[Mathf.Min(rv.path.Count - 1, i + 1)];
                Vec2 dir = (b - a).Normalized;
                float fan = mouth >= 0 && i >= mouth ? 1.6f : 1f;
                Vec2 side = new Vec2(dir.y, -dir.x) * (rv.width[i] * 0.5f + 2.5f) * fan;
                float lvl = rv.level[i];
                if (mouth >= 0)
                {
                    float under = World.SeaLevel - 0.33f;      // just under the sea's surface (drawn at SeaLevel - 0.3)
                    if (i >= mouth) lvl = under;
                    else if (toMouth[i] < 45f) lvl = Mathf.Lerp(under, lvl, Mathf.SmoothStep(0f, 1f, toMouth[i] / 45f));
                }
                float slope = i > 0 ? Mathf.Clamp01((rv.level[i - 1] - lvl) * 0.8f + 0.25f) : 0.3f;
                Color c = new Color(dir.x * 0.5f + 0.5f, dir.y * 0.5f + 0.5f, slope, 1f);
                verts.Add(new Vector3(p.x - side.x, lvl, p.y - side.y)); cols.Add(c);
                verts.Add(new Vector3(p.x + side.x, lvl, p.y + side.y)); cols.Add(c);
                if (i > 0) { int k = verts.Count - 4; tris.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            var mesh = new Mesh { name = "River", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0) { tris.Reverse(); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); }
            var go = new GameObject(rv.still ? "Oxbow lake" : "River");
            go.transform.SetParent(riverHolder.transform);
            if (!rv.still) riverSheets.Add(go);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = rv.still ? PondMaterial : RiverMaterial; mr.shadowCastingMode = ShadowCastingMode.Off;
            if (mouth > 0) RiverMouthFoam(rv, mouth);
            var bed = RiverStones(rv);
            if (bed != null) bed.transform.SetParent(riverHolder.transform, true);
            var rreeds = RiverReeds(rv);
            if (rreeds != null) { rreeds.transform.SetParent(riverHolder.transform, true); reedBeds.Add(rreeds.GetComponent<MeshRenderer>()); }
        
            for (int k = mouths0; k < riverMouths.Count; k++) if (riverMouths[k] != null) riverMouths[k].transform.SetParent(riverHolder.transform, true);
        }

        readonly List<GameObject> lilyPads = new List<GameObject>();
        /// <summary>Each lily patch: its middle, the way out to the bank, and the bank behind it.</summary>
        public readonly List<(Vec2 at, Vec2 outward, Vec2 bank)> lilyPatches = new List<(Vec2, Vec2, Vec2)>();
        /// <summary>The bigger lily pads, where frogs sit.</summary>
        public readonly List<Vec2> lilyPads2 = new List<Vec2>();
        bool lilyShown = true;

        /// <summary>Water lilies in two or three patches near a pond's edge, where the water is shallow and still:
        /// round pads with a notch, a few white or pink flowers. Out from late spring to autumn, gone under the ice.</summary>
        GameObject LilyPads(Vec2 c, float r, float level)
        {
            var rnd = new System.Random((int)(c.x * 13 + c.y * 7));
            var v = new List<Vector3>(); var col = new List<Color>(); var tr = new List<int>();
            int patches = 2 + rnd.Next(2);
            for (int pi = 0; pi < patches; pi++)
            {
                float a0 = (float)rnd.NextDouble() * Mathf.PI * 2f;
                // the patch sits where the water is shallow: walk in from the bank
                Vec2 dir = new Vec2(Mathf.Cos(a0), Mathf.Sin(a0));
                float edge = r * 0.3f;
                for (float rr = r * 0.3f; rr < r * 2.2f; rr += 1f) { if (world.BiomeAt(c + dir * rr) != Biome.Pond || world.HeightAt(c + dir * rr) > level - 0.1f) break; edge = rr; }
                Vec2 pc = c + dir * Mathf.Max(r * 0.3f, edge - 3.5f);
                lilyPatches.Add((pc, dir, c + dir * (edge + 1f)));
                int n = 14 + rnd.Next(18);
                for (int k = 0; k < n; k++)
                {
                    Vec2 q = pc + new Vec2(((float)rnd.NextDouble() - 0.5f) * 6f, ((float)rnd.NextDouble() - 0.5f) * 6f);
                    if (world.BiomeAt(q) != Biome.Pond || world.HeightAt(q) > level - 0.08f) continue;
                    float pr = 0.12f + (float)rnd.NextDouble() * 0.16f, rot = (float)rnd.NextDouble() * 360f;
                    if (pr > 0.2f) lilyPads2.Add(q);      // big enough for a frog to sit on
                    Color g = Color.Lerp(new Color(0.18f, 0.32f, 0.12f), new Color(0.3f, 0.42f, 0.16f), (float)rnd.NextDouble()).linear;
                    Vector3 o = new Vector3(q.x - c.x, 0.032f + k * 0.0004f, q.y - c.y);      // the pond disc is a flat cylinder whose top is 2 cm over the level
                    // a disc with a slit to the middle
                    int i0 = v.Count; v.Add(o); col.Add(g * 0.85f);
                    const int seg = 14;
                    for (int s = 0; s <= seg; s++)
                    {
                        float ang = (rot + 22f + s * (316f / seg)) * Mathf.Deg2Rad;
                        float wob = 1f + 0.06f * Mathf.Sin(s * 2.7f + k);
                        v.Add(o + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * pr * wob); col.Add(g);
                    }
                    for (int s = 0; s < seg; s++) { tr.Add(i0); tr.Add(i0 + s + 2); tr.Add(i0 + s + 1); tr.Add(i0); tr.Add(i0 + s + 1); tr.Add(i0 + s + 2); }     // both sides
                    // now and then a flower: a little cup of petals
                    if (rnd.NextDouble() < 0.12)
                    {
                        Color pet = (rnd.NextDouble() < 0.7 ? new Color(0.95f, 0.93f, 0.88f) : new Color(0.93f, 0.62f, 0.72f)).linear;
                        Color mid = new Color(0.95f, 0.8f, 0.25f).linear;
                        int j0 = v.Count; v.Add(o + Vector3.up * 0.03f); col.Add(mid);
                        for (int s = 0; s < 10; s++)
                        {
                            float ang = s * Mathf.PI * 2f / 10f, rad = s % 2 == 0 ? 0.075f : 0.035f;
                            v.Add(o + new Vector3(Mathf.Cos(ang) * rad, s % 2 == 0 ? 0.055f : 0.02f, Mathf.Sin(ang) * rad)); col.Add(pet);
                        }
                        for (int s = 0; s < 10; s++) { int a = j0 + 1 + s, b = j0 + 1 + (s + 1) % 10; tr.Add(j0); tr.Add(b); tr.Add(a); tr.Add(j0); tr.Add(a); tr.Add(b); }
                    }
                }
            }
            if (tr.Count == 0) return null;
            for (int i = 0; i < col.Count; i++) { var cc = col[i]; cc.a = 0.12f; col[i] = cc; }      // a little free: they rock on the water
            var m = new Mesh { name = "LilyPads" };
            m.SetVertices(v); m.SetColors(col); m.SetTriangles(tr, 0);
            var nrm = new Vector3[v.Count]; for (int i = 0; i < nrm.Length; i++) nrm[i] = Vector3.up; m.normals = nrm;
            m.RecalculateBounds();
            var go = new GameObject("LilyPads");
            go.transform.position = new Vector3(c.x, level, c.y);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = ReedMaterial; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        readonly List<MeshRenderer> reedBeds = new List<MeshRenderer>();
        Color reedTint = new Color(-1, 0, 0);

        /// <summary>Reed beds in runs along a pond's waterline: thin leaning blades a metre or two tall, some clumps with
        /// brown bulrush heads. Green in summer, straw-coloured from autumn till the new shoots come in spring.</summary>
        GameObject Reeds(Vec2 c, float r, float level)
        {
            var rnd = new System.Random((int)(c.x * 7 + c.y * 13) + 5);
            var v = new List<Vector3>(); var nrm = new List<Vector3>(); var col = new List<Color>(); var tr = new List<int>(); var uv = new List<Vector2>();
            float runSeed = (float)rnd.NextDouble() * 50f;
            const int around = 48;
            for (int ai = 0; ai < around; ai++)
            {
                float a = (ai + (float)rnd.NextDouble() * 0.6f) / around * Mathf.PI * 2f;
                if (Mathf.PerlinNoise(runSeed, ai * 0.35f) < 0.42f) continue;      // in runs, with open banks between
                Vec2 dir = new Vec2(Mathf.Cos(a), Mathf.Sin(a));
                float shore = -1f;
                for (float rr = r * 0.5f; rr < r * 1.8f; rr += 0.4f) if (world.HeightAt(c + dir * rr) > level - 0.05f) { shore = rr; break; }
                if (shore < 0f) continue;
                Vec2 cc = c + dir * (shore - 0.4f - (float)rnd.NextDouble() * 0.8f);      // standing in the shallows
                ReedClump(v, nrm, col, tr, uv, cc, c, level, level, rnd);
            }
            if (tr.Count == 0) return null;
            var m = new Mesh { name = "Reeds", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            var go = new GameObject("Reeds");
            go.transform.position = new Vector3(c.x, level, c.y);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = ReedMaterial;
            return go;
        }

        /// <summary>One clump of reeds standing round a point in the shallows, some with bulrush heads; positions relative
        /// to (c, originY), the water surface there at level.</summary>
        void ReedClump(List<Vector3> v, List<Vector3> nrm, List<Color> col, List<int> tr, List<Vector2> uv, Vec2 cc, Vec2 c, float originY, float level, System.Random rnd)
        {
            bool bulrush = rnd.NextDouble() < 0.3;
            int blades = 12 + rnd.Next(12);
            for (int k = 0; k < blades; k++)
            {
                Vec2 q = cc + new Vec2(((float)rnd.NextDouble() - 0.5f) * 1.3f, ((float)rnd.NextDouble() - 0.5f) * 1.3f);
                float gy = world.HeightAt(q);
                if (gy > level + 0.6f) continue;
                Vector3 b0 = new Vector3(q.x - c.x, Mathf.Min(gy, level) - 0.05f - originY, q.y - c.y);
                float h = 0.9f + (float)rnd.NextDouble() * 1.0f, w = 0.018f + (float)rnd.NextDouble() * 0.014f;
                float yaw = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Vector3 lean = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)) * (0.08f + (float)rnd.NextDouble() * 0.3f);
                Vector3 across = new Vector3(-Mathf.Sin(yaw + 1.2f), 0, Mathf.Cos(yaw + 1.2f)) * w;
                float shade = 0.8f + (float)rnd.NextDouble() * 0.3f;
                Color cb = new Color(shade * 0.85f, shade * 0.85f, shade * 0.8f, 0f), ct = new Color(shade * 1.05f, shade * 1.05f, shade, 1f);
                Vector3 mid = b0 + Vector3.up * h * 0.55f + lean * 0.3f, tip = b0 + Vector3.up * h + lean;
                Blade(v, nrm, col, tr, b0, mid, tip, across, cb, ct); while (uv.Count < v.Count) uv.Add(Vector2.zero);
                if (bulrush && k % 5 == 0)
                {
                    // a bulrush: a stiff stalk with a brown head near the top
                    Vector3 top = b0 + Vector3.up * (h + 0.25f) + lean * 0.2f;
                    Vector3 ac2 = across.normalized * 0.012f;
                    Blade(v, nrm, col, tr, b0, Vector3.Lerp(b0, top, 0.5f), top, ac2, cb, ct); while (uv.Count < v.Count) uv.Add(Vector2.zero);
                    Vector3 hb = Vector3.Lerp(b0, top, 0.78f), ht = Vector3.Lerp(b0, top, 0.93f);
                    Color brown = new Color(0.28f, 0.17f, 0.09f).linear;
                    for (int sdi = 0; sdi < 2; sdi++)
                    {
                        Vector3 ax = sdi == 0 ? across.normalized * 0.03f : Vector3.Cross(Vector3.up, across.normalized) * 0.03f;
                        int i0 = v.Count;
                        v.Add(hb - ax); v.Add(hb + ax); v.Add(ht + ax); v.Add(ht - ax);
                        Vector3 nn = Vector3.Cross(ax, ht - hb).normalized;
                        Color bh = brown; bh.a = 0.8f; Color bt = brown; bt.a = 0.93f;
                        col.Add(bh); col.Add(bh); col.Add(bt); col.Add(bt);
                        for (int z = 0; z < 4; z++) { nrm.Add(nn); uv.Add(new Vector2(1f, 0f)); }
                        tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0); tr.Add(i0 + 3); tr.Add(i0 + 2);
                        tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 3);
                    }
                }
            }
        }

        /// <summary>Reeds along a river's edges, in runs where the bank shelves into shallow water.</summary>
        GameObject RiverReeds(World.River rv)
        {
            var rnd = new System.Random(rv.path.Count * 17 + (int)rv.path[0].y);
            var v = new List<Vector3>(); var nrm = new List<Vector3>(); var col = new List<Color>(); var tr = new List<int>(); var uv = new List<Vector2>();
            Vec2 c = rv.path[0];
            float runSeed = (float)rnd.NextDouble() * 50f;
            for (int i = 2; i < rv.path.Count - 2 && v.Count < 150000; i += 2)
            {
                Vec2 dir = (rv.path[i + 1] - rv.path[i - 1]).Normalized, side = new Vec2(dir.y, -dir.x);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (Mathf.PerlinNoise(runSeed + sd * 13f, i * 0.09f) < 0.5f) continue;      // runs of reeds, open banks between
                    float half = rv.width[i] * 0.5f + 2f;
                    float edge = -1f;
                    for (float s2 = 0f; s2 < half + 2f; s2 += 0.3f) if (world.HeightAt(rv.path[i] + side * (sd * s2)) > rv.level[i] - 0.05f) { edge = s2; break; }
                    if (edge < 0.8f) continue;
                    Vec2 cc = rv.path[i] + side * (sd * (edge - 0.3f - (float)rnd.NextDouble() * 0.5f));
                    ReedClump(v, nrm, col, tr, uv, cc, c, 0f, rv.level[i], rnd);
                }
            }
            if (tr.Count == 0) return null;
            var m = new Mesh { name = "RiverReeds", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            var go = new GameObject("RiverReeds");
            go.transform.position = new Vector3(c.x, 0f, c.y);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = ReedMaterial;
            return go;
        }

        /// <summary>One tapering blade in two segments, both faces, lit from the side it is seen.</summary>
        static void Blade(List<Vector3> v, List<Vector3> nrm, List<Color> col, List<int> tr, Vector3 b0, Vector3 mid, Vector3 tip, Vector3 across, Color cb, Color ct)
        {
            Vector3 n = Vector3.Cross(across, tip - b0).normalized;
            for (int face = 0; face < 2; face++)
            {
                int i0 = v.Count;
                v.Add(b0 - across); v.Add(b0 + across); v.Add(mid - across * 0.7f); v.Add(mid + across * 0.7f); v.Add(tip);
                Vector3 fn = face == 0 ? n : -n;
                for (int z = 0; z < 5; z++) nrm.Add((fn + Vector3.up * 0.3f).normalized);
                col.Add(cb); col.Add(cb); col.Add(Color.Lerp(cb, ct, 0.6f)); col.Add(Color.Lerp(cb, ct, 0.6f)); col.Add(ct);
                if (face == 0) { tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0 + 3); tr.Add(i0 + 2); tr.Add(i0 + 4); tr.Add(i0 + 3); }
                else { tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0 + 3); tr.Add(i0 + 2); tr.Add(i0 + 2); tr.Add(i0 + 3); tr.Add(i0 + 4); }
            }
        }

        /// <summary>Cobbles and pebbles on the bed of a river where it runs shallow enough to see the bottom: rounded,
        /// half sunk in the gravel, grey and brown. Seen through the water (the river shader looks through to them).</summary>
        GameObject RiverStones(World.River rv)
        {
            var rnd = new System.Random(rv.path.Count * 31 + (int)rv.path[0].x);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Vector3 origin = new Vector3(rv.path[0].x, 0f, rv.path[0].y);
            for (int i = 1; i < rv.path.Count - 1 && v.Count < 200000; i++)
            {
                Vec2 p = rv.path[i], dir = (rv.path[i + 1] - rv.path[i - 1]).Normalized;
                Vec2 side = new Vec2(dir.y, -dir.x);
                float lvl = rv.level[i], half = rv.width[i] * 0.5f;
                int count = 2 + rnd.Next(4);
                for (int k = 0; k < count; k++)
                {
                    Vec2 q = p + side * (((float)rnd.NextDouble() * 2f - 1f) * half) + dir * (((float)rnd.NextDouble() * 2f - 1f) * 1.5f);
                    float gy = world.HeightAt(q);
                    if (gy > lvl - 0.04f || gy < lvl - 1.3f) continue;      // only where the bottom can be seen
                    float r0 = 0.06f + (float)rnd.NextDouble() * 0.18f;
                    var rad = new Vector3(r0 * (0.8f + (float)rnd.NextDouble() * 0.5f), r0 * 0.45f, r0 * (0.8f + (float)rnd.NextDouble() * 0.6f));
                    float g = 0.3f + (float)rnd.NextDouble() * 0.25f;
                    Color sc = rnd.NextDouble() < 0.35 ? new Color(g * 1.05f, g * 0.88f, g * 0.7f) : new Color(g, g * 0.98f, g * 0.95f);
                    float moss = (float)rnd.NextDouble() * 0.5f;
                    PondLife.Ellipsoid(v, n, c, t, new Vector3(q.x, gy - rad.y * 0.35f, q.y) - origin, rad, u => Color.Lerp(sc, new Color(0.22f, 0.28f, 0.12f), u.y > 0.4f ? moss : 0f), 7, 4);
                }
            }
            if (t.Count == 0) return null;
            var m = PondLife.Build("RiverStones", v, n, c, t);
            var go = new GameObject("RiverStones");
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = LitVertexMaterial; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>True where a pond's or river's surface stands above the ground (no grass or weeds grow there).</summary>
        public bool UnderWater(float x, float z)
        {
            var p = new Vec2(x, z);
            float h = world.HeightAt(p);
            foreach (var pl in pondLevels) if (Vec2.SqrDist(pl.center, p) < pl.radius * pl.radius * 1.69f) return pl.level > h;
            float rl = world.RiverLevelAt(p);
            return !float.IsNaN(rl) && rl > h;
        }

        /// <summary>Fresh water you can see at a point: inside a pond where its surface is above the ground, or a river.</summary>
        public bool FreshWaterAt(Vec2 q)
        {
            if (world.BiomeAt(q) != Biome.Pond) return false;
            foreach (var pl in pondLevels) if (Vec2.Dist(pl.center, q) < pl.radius * 1.3f) return pl.level + 0.02f > world.HeightAt(q) + 0.03f;
            return true;      // a river
        }

        /// <summary>Water surface height near a point (pond or sea), or NaN if none.</summary>
        public float WaterLevelAt(Vec2 p)
        {
            foreach (var pl in pondLevels) if (Vec2.Dist(pl.center, p) < pl.radius * 1.3f) return pl.level + 0.02f;      // the top of the disc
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
            RenderSettings.ambientMode = AmbientMode.Custom;     // we fill the ambient probe ourselves (see UpdateAmbientProbe)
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

        bool rainIsSnow, wasRaining;
        float rainbow;
        float sAutumn, sBare, sSnow, sDry, sIce;

        /// <summary>Rain falls as streaks; snow drifts slowly in big soft flakes.</summary>
        void SetPrecipitation(bool snow)
        {
            rainIsSnow = snow;
            var main = rain.main;
            var vel = rain.velocityOverLifetime;
            var r = rain.GetComponent<ParticleSystemRenderer>();
            var noise = rain.noise;
            if (snow)
            {
                main.startLifetime = 9f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startColor = new Color(1f, 1f, 1f, 0.85f);
                vel.y = new ParticleSystem.MinMaxCurve(-1.6f); vel.x = new ParticleSystem.MinMaxCurve(-0.4f);
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.sharedMaterial = SnowParticleMaterial;
                noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.3f;
                var em = rain.emission; em.rateOverTime = 900;
            }
            else
            {
                main.startLifetime = 1.2f; main.startSize = 0.075f;
                main.startColor = new Color(0.8f, 0.84f, 0.92f, 0.62f);      // (at 0.45 and 6 cm the drops vanished against a grey sky)
                vel.y = new ParticleSystem.MinMaxCurve(-28f); vel.x = new ParticleSystem.MinMaxCurve(-2f);
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.sharedMaterial = SmokeParticleMaterial;
                noise.enabled = false;
                var em = rain.emission; em.rateOverTime = 3000;
            }
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        /// <summary>Feeds the season into every shader: autumn colours, bare trees, dry grass, snow and ice.</summary>
        void UpdateSeasons(float cloud)
        {
            float d = world.DayOfYear;                 // 0 spring, 90 summer, 180 autumn, 270 winter
            float autumn = d >= 180 ? Smooth(185, 240, d) : 0f;           // leaves turn, then fall; spring leaves come out green
            float bare = d >= 180 ? Smooth(245, 290, d) : 1f - Smooth(15, 50, d);
            float dry = (world.drought ? 0.85f : 0.3f) * Smooth(110, 160, d) * (1f - Smooth(200, 240, d));
            float k = SnapWeather ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 0.8f);
            sAutumn = Mathf.Lerp(sAutumn, autumn, k); sBare = Mathf.Lerp(sBare, bare, k);
            sDry = Mathf.Lerp(sDry, dry, k); sSnow = Mathf.Lerp(sSnow, world.snow, k); sIce = Mathf.Lerp(sIce, world.pondIce, k);
            bool lilies = (d >= 40 && d < 220 || TestLilies) && sIce < 0.1f;      // pads up in late spring, gone by mid-autumn and under ice
            if (lilies != lilyShown) { lilyShown = lilies; foreach (var lp in lilyPads) if (lp != null) lp.SetActive(lilies); }
            // reeds: green from late spring, straw in autumn and winter, paler under snow
            {
                float dead = Mathf.Max(sAutumn, sBare);
                Color tint = Color.Lerp(new Color(0.48f, 0.6f, 0.3f), new Color(0.8f, 0.68f, 0.46f), dead);      // material colours are gamma: these read as mid green and pale straw
                tint = Color.Lerp(tint, new Color(0.72f, 0.72f, 0.7f), sSnow * 0.35f);
                if (Mathf.Abs(tint.r - reedTint.r) + Mathf.Abs(tint.g - reedTint.g) > 0.01f)
                {
                    reedTint = tint;
                    var pb = new MaterialPropertyBlock(); pb.SetColor(ColorId, tint);
                    foreach (var rb in reedBeds) if (rb != null) rb.SetPropertyBlock(pb);
                }
            }
            float blossom = TestBlossom ? 1f : Smooth(16, 28, d) * (1f - Smooth(48, 64, d));
            Shader.SetGlobalFloat("_EvoBlossom", blossom);
            Shader.SetGlobalFloat("_EvoAutumn", sAutumn);
            Shader.SetGlobalFloat("_EvoBare", sBare);
            Shader.SetGlobalFloat("_EvoDry", sDry);
            Shader.SetGlobalFloat("_EvoSnow", sSnow);
            // frost: a clear, still night below freezing leaves rime that the morning sun melts
            float hr = world.HourOfDay, tAir = world.TemperatureAt(world.caveEntrance);
            float frostWant = !world.raining && hr > 2.5f && hr < 10.5f ? Mathf.Clamp01((1.5f - tAir) / 4f) * Mathf.Clamp01((10.5f - hr) / 2.5f) * (1f - world.wind * 0.6f) : 0f;
            if (TestFrost) frostWant = 0.5f;
            sFrost = Mathf.Lerp(sFrost, frostWant * (1f - sSnow), k);
            Shader.SetGlobalFloat("_EvoFrost", sFrost);
            // leaves lie on the ground from the first fall until the snow and rot take them in late winter
            float litter = d >= 200 ? Smooth(205, 255, d) : 1f - Smooth(0, 40, d) * 1f;
            if (d < 200 && d >= 40) litter = 0f;
            sLitter = Mathf.Lerp(sLitter, litter, k);
            Shader.SetGlobalFloat("_EvoLitter", sLitter);
            // wildflowers from mid-spring into early summer
            float bloom = Smooth(25, 55, d) * (1f - Smooth(115, 150, d));
            sBloom = Mathf.Lerp(sBloom, bloom, k);
            Shader.SetGlobalFloat("_EvoBloom", sBloom);
            UpdateFallingLeaves(sAutumn * (1f - sBare * 0.6f) * (d >= 180 && d < 290 ? 1f : 0f));
            UpdateBlowingLeaves((d >= 200 && d < 300 ? Mathf.Max(sAutumn, sBare) : 0f) * (1f - sSnow) * (world.raining ? 0.3f : 1f));
            UpdateIcicles();
            UpdateFireflies();
            PondMaterial.SetFloat("_Ice", sIce);
            if (RiverMaterial != null) RiverMaterial.SetFloat("_Ice", sIce * 0.5f);
            sFlood = Mathf.Lerp(sFlood, world.flood, k);
            foreach (var fs in floodSheets)
            {
                bool on = sFlood > 0.04f;
                if (fs.activeSelf != on) fs.SetActive(on);
                if (on) fs.transform.localPosition = new Vector3(0f, -0.6f + sFlood * 3.8f, 0f);
            }
            if (RiverMaterial != null) RiverMaterial.SetColor("_Color", Color.Lerp(new Color(0.07f, 0.22f, 0.18f, 1f), new Color(0.24f, 0.18f, 0.1f, 1f), Mathf.Clamp01(sFlood * 2f)));
            WaterMaterial.SetFloat("_WaveScale", world.minute < world.hurricaneUntil ? 3f : world.storm ? 2.2f : 1.6f);
            UpdateWeatherGlobals(k);
        }

        float sWind, sWet, sFrost, sLitter, sBloom;
        ParticleSystem leafFall;

        /// <summary>Autumn leaves spinning down around the camera wherever there are trees, drifting with the wind.</summary>
        void UpdateFallingLeaves(float amount)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (leafFall == null)
            {
                leafFall = new GameObject("Falling leaves").AddComponent<ParticleSystem>();
                leafFall.transform.SetParent(transform);
                var m = leafFall.main;
                m.startLifetime = 9f; m.startSpeed = 0.3f; m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                m.startRotation3D = true; m.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.35f, 0.08f), new Color(0.85f, 0.62f, 0.15f));
                m.gravityModifier = 0.05f; m.maxParticles = 600; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = leafFall.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(60f, 6f, 60f);
                var rot = leafFall.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-4f, 4f); rot.y = new ParticleSystem.MinMaxCurve(-3f, 3f); rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                var noise = leafFall.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f;
                var r = leafFall.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = LeafParticleMaterial();
                r.alignment = ParticleSystemRenderSpace.World;
            }
            // only where trees stand around the camera
            Vec2 c2 = new Vec2(cam.transform.position.x, cam.transform.position.z);
            float trees = world.BiomeAt(c2) == Biome.Forest ? 1f : 0.25f;
            var em = leafFall.emission; em.rateOverTime = 45f * amount * trees * (1f + world.wind);
            leafFall.transform.position = new Vector3(c2.x, Mathf.Max(world.HeightAt(c2), World.SeaLevel) + 9f, c2.y);
            var vel = leafFall.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * world.wind * 2f); vel.y = new ParticleSystem.MinMaxCurve(-0.7f); vel.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * world.wind * 2f);
            if (amount > 0.05f && !leafFall.isPlaying) leafFall.Play();
            else if (amount <= 0.05f && leafFall.isPlaying) leafFall.Stop();
        }

        ParticleSystem leafSkitter;
        public static bool TestBlowingLeaves, TestPuddleRain, TestFrost;
        public static bool SnapWeather, TestBlossom;      // for the visual test: weather shows at once instead of easing in

        /// <summary>Dry fallen leaves on the ground in autumn, lifted by gusts and skittering along with the wind, a hop
        /// and a tumble at a time. Only near trees, and more the stronger the wind.</summary>
        void UpdateBlowingLeaves(float amount)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (TestBlowingLeaves) amount = 1f;
            if (leafSkitter == null)
            {
                leafSkitter = new GameObject("Blowing leaves").AddComponent<ParticleSystem>();
                leafSkitter.transform.SetParent(transform);
                var m = leafSkitter.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
                m.startRotation3D = true; m.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.28f, 0.1f), new Color(0.72f, 0.5f, 0.18f));
                m.gravityModifier = 0.35f; m.maxParticles = 400; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = leafSkitter.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 0.1f, 30f);
                var rot = leafSkitter.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-8f, 8f); rot.y = new ParticleSystem.MinMaxCurve(-5f, 5f); rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
                var noise = leafSkitter.noise; noise.enabled = true; noise.strength = 1.1f; noise.frequency = 0.8f;
                var col = leafSkitter.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D; col.bounce = 0.3f; col.dampen = 0.3f; col.radiusScale = 0.4f;
                var r = leafSkitter.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = LeafParticleMaterial();
                r.alignment = ParticleSystemRenderSpace.World;
            }
            Vec2 c2 = new Vec2(cam.transform.position.x, cam.transform.position.z);
            int trees = 0;
            for (int i = 0; i < 8; i++) if (world.BiomeAt(c2 + new Vec2(Mathf.Cos(i * 0.785f), Mathf.Sin(i * 0.785f)) * 20f) == Biome.Forest) trees++;
            if (world.BiomeAt(c2) == Biome.Forest) trees += 3;
            float wind = TestBlowingLeaves ? 0.8f : world.wind;
            float rate = amount * Mathf.Clamp01(trees / 6f) * Mathf.Clamp01((wind - 0.2f) * 2f) * 60f;
            if (TestBlowingLeaves) rate = 320f;      // the test has a few frames to show them
            bool low = cam.transform.position.y - world.HeightAt(c2) < 25f;
            var em = leafSkitter.emission; em.rateOverTime = low ? rate : 0f;
            Vector3 ahead = cam.transform.forward; ahead.y = 0f;
            Vec2 at = TestBlowingLeaves && ahead.sqrMagnitude > 1e-4f ? c2 + new Vec2(ahead.x, ahead.z).Normalized * 6f : c2;
            var lsh = leafSkitter.shape; lsh.scale = TestBlowingLeaves ? new Vector3(12f, 0.1f, 12f) : new Vector3(30f, 0.1f, 30f);
            leafSkitter.transform.position = new Vector3(at.x, Mathf.Max(world.HeightAt(at), World.SeaLevel) + 0.15f, at.y);
            var vel = leafSkitter.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            float push = 1.5f + wind * 4f;
            vel.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * push * 0.5f, Mathf.Cos(world.windDir) * push);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 1.4f);      // gusts lift them a little
            vel.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * push * 0.5f, Mathf.Sin(world.windDir) * push);
            if (rate > 0.5f && low && !leafSkitter.isPlaying) leafSkitter.Play();
            else if ((rate <= 0.5f || !low) && leafSkitter.isPlaying) leafSkitter.Stop();
        }

        ParticleSystem fireflies;
        /// <summary>Warm summer nights: fireflies blinking low over the grass near water and woods.</summary>
        void UpdateFireflies()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (fireflies == null)
            {
                fireflies = new GameObject("Fireflies").AddComponent<ParticleSystem>();
                fireflies.transform.SetParent(transform);
                var m = fireflies.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f); m.startSpeed = 0.1f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
                m.startColor = new Color(0.75f, 1f, 0.35f, 1f); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = fireflies.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 1.5f, 40f);
                var n = fireflies.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.3f;
                var c = fireflies.colorOverLifetime; c.enabled = true;
                var g = new Gradient();
                // each one flashes a few times as it drifts
                g.SetKeys(new[] { new GradientColorKey(new Color(0.8f, 1f, 0.4f), 0), new GradientColorKey(new Color(0.8f, 1f, 0.4f), 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0, 0.25f), new GradientAlphaKey(0, 0.45f), new GradientAlphaKey(1, 0.55f), new GradientAlphaKey(0, 0.68f), new GradientAlphaKey(1, 0.85f), new GradientAlphaKey(0, 1f) });
                c.color = g;
                fireflies.GetComponent<ParticleSystemRenderer>().sharedMaterial = FireParticleMaterial;
            }
            Vec2 c2 = new Vec2(cam.transform.position.x, cam.transform.position.z);
            float hr = world.HourOfDay;
            bool night = hr > 21.5f || hr < 3.5f;
            bool summer = world.Season == Season.Summer || (world.Season == Season.Spring && world.DayOfYear > 60);
            var b = world.BiomeAt(c2);
            float want = night && summer && !world.raining && world.TemperatureAt(c2) > 14f && (b == Biome.Grassland || b == Biome.Forest) ? 1f : 0f;
            var em = fireflies.emission; em.rateOverTime = 22f * want;
            fireflies.transform.position = new Vector3(c2.x, Mathf.Max(world.HeightAt(c2), World.SeaLevel) + 1.2f, c2.y);
            if (want > 0 && !fireflies.isPlaying) fireflies.Play(); else if (want <= 0 && fireflies.isPlaying) fireflies.Stop();
        }

        static Material leafMat;
        static Material LeafParticleMaterial()
        {
            if (leafMat != null) return leafMat;
            // a small leaf shape: a pointed oval with a stem, drawn into a texture
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "LeafParticle", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float half = 0.42f * (1f - v * v) * (v > 0 ? 1f - v * 0.4f : 1f);
                    bool leaf = Mathf.Abs(u) < half && v > -0.85f && v < 0.95f;
                    bool vein = Mathf.Abs(u) < 0.03f && v > -0.95f;
                    byte a = (byte)(leaf ? 255 : vein ? 200 : 0);
                    byte shade = (byte)(leaf ? 230 - Mathf.Abs(u) * 60 : 140);
                    px[y * S + x] = new Color32(shade, shade, shade, a);
                }
            tex.SetPixels32(px); tex.Apply(true);
            leafMat = new Material(SmokeParticleMaterial) { name = "Leaves" };
            leafMat.mainTexture = tex;
            return leafMat;
        }
        Texture2D scarTex; Color32[] scarPix; float scarTimer; int scarHash = -1;
        Texture2D trampleTex;
        int trampleVersionShown = -1;
        float trampleTimer;

        /// <summary>Wind, wet ground, wildfire scars and worn paths for the shaders; rain and smoke drift with the wind.</summary>
        void UpdateWeatherGlobals(float k)
        {
            sWind = Mathf.Lerp(sWind, world.wind, k); sWet = Mathf.Lerp(sWet, world.wet, k);
            Shader.SetGlobalFloat("_EvoWind", sWind * (world.minute < world.hurricaneUntil ? 1.35f : 1f));      // the trees bend low in a hurricane
            Shader.SetGlobalVector("_EvoWindDir", new Vector4(Mathf.Cos(world.windDir), 0, Mathf.Sin(world.windDir), 0));
            Shader.SetGlobalFloat("_EvoWet", sWet);
            Shader.SetGlobalFloat("_EvoRainNow", world.raining && !(world.TemperatureAt(world.caveEntrance) < 0.5f) || TestPuddleRain ? (world.storm ? 1f : 0.6f) : 0f);      // rain (not snow) falling now: rings in the puddles
            // burned land: paint the scars into a small map of the island every few seconds
            scarTimer -= Time.unscaledDeltaTime;
            if (scarTex == null || scarTimer <= 0f)
            {
                scarTimer = 2f;
                const int N = 256;
                if (scarTex == null)
                {
                    scarTex = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Scars" };
                    scarPix = new Color32[N * N];
                    Shader.SetGlobalTexture("_EvoScarTex", scarTex);
                    Shader.SetGlobalVector("_EvoScarScale", new Vector4(1f / World.Size, 0, 0, 0));
                }
                int hash = world.scars.Count * 7919 + world.Day;
                foreach (var sc in world.scars) hash = hash * 31 + (int)(sc.radius * 10) + sc.day + (int)sc.pos.x;
                if (hash != scarHash)
                {
                    scarHash = hash;
                    System.Array.Clear(scarPix, 0, scarPix.Length);
                    float cell = World.Size / N;
                    foreach (var sc in world.scars)
                    {
                        float age = Mathf.Clamp01((world.Day - sc.day) / (World.DaysPerYear * 3.5f));
                        int x0 = Mathf.Max(0, (int)((sc.pos.x - sc.radius) / cell) - 1), x1 = Mathf.Min(N - 1, (int)((sc.pos.x + sc.radius) / cell) + 1);
                        int y0 = Mathf.Max(0, (int)((sc.pos.y - sc.radius) / cell) - 1), y1 = Mathf.Min(N - 1, (int)((sc.pos.y + sc.radius) / cell) + 1);
                        for (int y = y0; y <= y1; y++)
                            for (int x = x0; x <= x1; x++)
                            {
                                float dx = (x + 0.5f) * cell - sc.pos.x, dy = (y + 0.5f) * cell - sc.pos.y;
                                float b = Mathf.Clamp01((sc.radius - Mathf.Sqrt(dx * dx + dy * dy)) / 12f + 0.35f);
                                int i = y * N + x;
                                byte br = (byte)(b * 255);
                                if (br > scarPix[i].r) { scarPix[i].r = br; scarPix[i].g = (byte)(age * 255); }
                            }
                    }
                    scarTex.SetPixels32(scarPix);
                    scarTex.Apply(false);
                }
            }

            // worn paths: refresh the footprint map now and then
            trampleTimer -= Time.unscaledDeltaTime;
            if (trampleTex == null || (trampleTimer <= 0f && trampleVersionShown != world.trampleVersion))
            {
                if (trampleTex == null)
                {
                    trampleTex = new Texture2D(World.TrampleGrid, World.TrampleGrid, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Trample" };
                    TerrainMaterial.SetTexture("_Trample", trampleTex);
                    TerrainMaterial.SetVector("_TrampleScale", new Vector4(1f / World.Size, 0, 0, 0));
                }
                trampleTex.SetPixelData(world.trample, 0);
                trampleTex.Apply(false);
                trampleVersionShown = world.trampleVersion;
                trampleTimer = 3f;
            }

            // rain slants with the wind
            if (rain != null)
            {
                var vel = rain.velocityOverLifetime;
                float wx = Mathf.Cos(world.windDir) * sWind * (rainIsSnow ? 4f : 9f), wz = Mathf.Sin(world.windDir) * sWind * (rainIsSnow ? 4f : 9f);
                vel.x = new ParticleSystem.MinMaxCurve(wx); vel.z = new ParticleSystem.MinMaxCurve(wz);
            }
        }

        /// <summary>
        /// Unity only fills the ambient light probe when lighting is baked, so set it ourselves every frame from the
        /// sky, horizon and ground colours. Without this everything in shade is pitch black.
        /// </summary>
        void UpdateAmbientProbe()
        {
            var sh = new SphericalHarmonicsL2();
            Color sky = RenderSettings.ambientSkyColor.linear, eq = RenderSettings.ambientEquatorColor.linear, gr = RenderSettings.ambientGroundColor.linear;
            // Skylight in shade looks grey-blue in photos, not cyan: take out most of the sky's saturation.
            float sl = sky.grayscale; sky = Color.Lerp(new Color(sl, sl, sl), sky, 0.35f);
            float el = eq.grayscale; eq = Color.Lerp(new Color(el, el, el), eq, 0.4f);
            // Open sky lights shade far more than the old flat term did: real shadows are blue-grey, not black.
            // A uniform part plus light from above (sky) and below (bounce off the ground).
            sh.AddAmbientLight((sky * 0.45f + eq * 0.4f + gr * 0.15f) * 1.5f);
            sh.AddDirectionalLight(Vector3.up, sky * 0.9f, 1f);
            sh.AddDirectionalLight(Vector3.down, gr * 0.5f, 1f);
            RenderSettings.ambientProbe = sh;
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
            bool hurricane = world.minute < world.hurricaneUntil && world.raining;
            if (hurricane) cloud = 0.85f;

            // round twenty-two: the golden hour. With the sun low (about 2-16 degrees up) its light turns deep gold and is a
            // little stronger than the plain fall-off gave, so towns glow warm at sunrise and sunset with long shadows,
            // and the sky near the sun goes orange and pink
            float golden = Mathf.Clamp01(1f - Mathf.Abs(elevation - 7f) / 9f) * (1f - cloud);
            Golden = golden;
            Color sunCol = Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1f, 0.96f, 0.88f), Mathf.InverseLerp(0, 30, elevation));
            sunCol = Color.Lerp(sunCol, new Color(1f, 0.62f, 0.32f), golden * 0.55f);
            sun.color = sunCol;
            sun.intensity = Mathf.Lerp(0f, 1.35f, day) * (1f - cloud * 0.7f) * (1f - world.ash * 0.6f) + flash * 2f + golden * 0.35f;
            sun.shadowStrength = 0.85f * (1 - cloud);
            sun.shadows = shadowsOn ? LightShadows.Soft : LightShadows.None;

            Color zenith = Color.Lerp(new Color(0.01f, 0.015f, 0.04f), new Color(0.24f, 0.45f, 0.82f), day);
            Color horizon = Color.Lerp(new Color(0.03f, 0.04f, 0.08f), new Color(0.72f, 0.82f, 0.93f), day);
            horizon = Color.Lerp(horizon, new Color(0.95f, 0.5f, 0.3f), dusk * 0.7f);
            horizon = Color.Lerp(horizon, new Color(1f, 0.55f, 0.38f), golden * 0.35f);
            zenith = Color.Lerp(zenith, new Color(0.38f, 0.36f, 0.62f), golden * 0.3f);      // a violet-pink blush overhead
            Color grey = Color.Lerp(new Color(0.05f, 0.05f, 0.06f), new Color(0.55f, 0.57f, 0.6f), day);
            if (hurricane) grey = new Color(grey.r * 0.68f, grey.g * 0.78f, grey.b * 0.74f);      // the green-black sky of a hurricane
            zenith = Color.Lerp(zenith, grey, cloud); horizon = Color.Lerp(horizon, grey * 1.1f, cloud);
            if (flash > 0) { zenith += Color.white * flash * 0.6f; horizon += Color.white * flash * 0.6f; }
            SkyMaterial.SetColor("_Zenith", zenith);
            SkyMaterial.SetColor("_Horizon", horizon);
            SkyMaterial.SetColor("_Ground", horizon * 0.6f);
            SkyMaterial.SetVector("_SunDir", -sun.transform.forward);
            SkyMaterial.SetColor("_SunColor", sunCol * (1 - cloud) * day);
            // wonders: the eclipse dims the day and lets the brightest stars through, the comet, the red moon, shooting stars
            double mNow = world.minute + (EvolutionGame.Instance != null ? 0.0 : 0.0);
            float eclipse = world.SolarNow(mNow) * Mathf.Clamp01(day * 3f);
            SkyMaterial.SetFloat("_Stars", Mathf.Max((1 - day) * (1 - cloud), eclipse * 0.7f * (1 - cloud)));
            SkyMaterial.SetFloat("_EvoEclipse", eclipse);
            SkyMaterial.SetFloat("_EvoBlood", world.LunarNow(mNow) * Mathf.Clamp01(1f - day * 2f));
            {
                float dy = world.DayOfYear;
                bool shower = dy >= 216 && dy <= 226;          // the summer meteor shower, peaking on day 221
                SkyMaterial.SetFloat("_EvoMeteors", (shower ? 0.35f - Mathf.Abs(dy - 221f) * 0.05f : 0.04f) + (TestMeteors ? 1f : 0f));
                if (world.CometNow || TestComet)
                {
                    float into = TestComet ? 0.5f : (world.Day - world.cometFrom) / (float)Mathf.Max(1, world.cometTo - world.cometFrom);
                    float bright = Mathf.Sin(Mathf.Clamp01(into) * Mathf.PI) * 0.85f + 0.15f;      // grows, peaks, fades
                    var cd = Quaternion.Euler(-world.cometEl, world.cometAz, 0f) * Vector3.forward;
                    SkyMaterial.SetVector("_EvoComet", new Vector4(cd.x, cd.y, cd.z, bright));
                }
                else SkyMaterial.SetVector("_EvoComet", Vector4.zero);
            }
            sun.intensity *= 1f - eclipse * 0.92f;
            UpdateMoon(day, cloud);
            UpdateClouds(day, cloud);      // round twenty-six: broken cloud and its shadows, sunbeams after rain
            SkyMaterial.SetFloat("_Cloud", 0.3f + cloud * 0.9f + Broken * 0.35f);
            SkyMaterial.SetFloat("_CloudDark", cloud);
            SkyMaterial.SetColor("_CloudLight", Color.Lerp(new Color(0.08f, 0.09f, 0.12f), Color.Lerp(Color.white, new Color(1f, 0.7f, 0.5f), dusk * 0.8f), day));
            SkyMaterial.SetFloat("_Ash", world.ash);
            Shader.SetGlobalColor("_EvoSkyZenith", zenith);
            Shader.SetGlobalColor("_EvoSkyHorizon", horizon);

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.06f, 0.07f, 0.12f), zenith * 0.9f + new Color(0.1f, 0.1f, 0.1f), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.05f, 0.05f, 0.08f), horizon * 0.7f, day) + new Color(0.14f, 0.08f, 0.04f) * golden;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.03f, 0.03f, 0.03f), new Color(0.22f, 0.2f, 0.16f), day);
            // the orbital mirrors of the far future: the night is a silvery dusk
            if (AgeLife.Mirrors && day < 0.5f) { float k = (0.5f - day) * 2f; RenderSettings.ambientSkyColor += new Color(0.07f, 0.075f, 0.09f) * k; RenderSettings.ambientEquatorColor += new Color(0.05f, 0.05f, 0.06f) * k; RenderSettings.ambientGroundColor += new Color(0.03f, 0.03f, 0.03f) * k; }
            if (eclipse > 0.01f) { float k = 1f - eclipse * 0.8f; RenderSettings.ambientSkyColor *= k; RenderSettings.ambientEquatorColor *= k; RenderSettings.ambientGroundColor *= k; }
            // in space the sky is black: almost no fill light and no bright sky mirrored in every surface
            // (the island's day sky reflected at grazing angles had washed the planet below to plain white)
            if (SpaceView.Active)
            {
                RenderSettings.ambientSkyColor *= 0.12f; RenderSettings.ambientEquatorColor *= 0.12f; RenderSettings.ambientGroundColor *= 0.12f;
            }
            RenderSettings.reflectionIntensity = SpaceView.Active ? 0.08f : 0.5f;     // the bright default sky mirrored in rock and wood made them look wet and glossy
            RenderSettings.fogColor = horizon;
            UpdateAmbientProbe();
            Color ambSky = RenderSettings.ambientSkyColor * 0.9f + RenderSettings.ambientEquatorColor * 0.3f;
            float asl = ambSky.grayscale;
            Shader.SetGlobalColor("_EvoAmbSky", Color.Lerp(new Color(asl, asl, asl), ambSky, 0.45f));
            Shader.SetGlobalColor("_EvoAmbGround", RenderSettings.ambientGroundColor * 0.6f + RenderSettings.ambientEquatorColor * 0.5f);
            if (CaveRockMat != null) CaveRockMat.SetColor("_EmissionColor", Color.Lerp(new Color(asl, asl, asl), ambSky, 0.45f) * 0.8f);
            RenderSettings.fogStartDistance = world.raining ? 60f : viewDistance * 0.3f;
            RenderSettings.fogEndDistance = world.raining ? viewDistance * 0.45f : viewDistance;

            var cam = Camera.main;
            if (cam != null)
            {
                skyDome.transform.position = cam.transform.position;
                skyDome.transform.localScale = Vector3.one * cam.farClipPlane * 1.8f;
                cam.farClipPlane = Mathf.Max(viewDistance + 200f, 2000f);
                cam.backgroundColor = SpaceView.Active ? Color.black : horizon;     // past the far plane: black in space
                RenderSettings.fog = !SpaceView.Active;      // no air, no haze: the moon's horizon is sharp
                var rp = rain.transform; rp.position = cam.transform.position + Vector3.up * 25f + cam.transform.forward * 15f;
            }

            bool snowing = world.raining && world.TemperatureAt(world.caveEntrance) < 1f;
            if (snowing != rainIsSnow) SetPrecipitation(snowing);
            if (world.raining && !SpaceView.Active && !rain.isPlaying) rain.Play();
            else if ((!world.raining || SpaceView.Active) && rain.isPlaying) rain.Stop();
            // a blizzard: snow in a storm comes thick and sideways
            {
                var em = rain.emission;
                if (rainIsSnow) em.rateOverTime = world.storm ? 3200f : 900f;
                else
                {
                    // a storm drives the rain sideways; a hurricane in sheets
                    em.rateOverTime = hurricane ? 9000f : world.storm ? 4500f : 3000f;
                    var vel = rain.velocityOverLifetime;
                    float gust = hurricane ? 16f : world.storm ? 7f : 2f;
                    vel.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * gust); vel.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * gust);
                    vel.y = new ParticleSystem.MinMaxCurve(hurricane ? -24f : -28f);
                }
                if (rainIsSnow)
                {
                    var vel = rain.velocityOverLifetime;
                    float gust = world.storm ? 7f : 0.4f;
                    vel.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * gust); vel.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * gust);
                }
            }
            // a rainbow when the rain stops and the sun is low behind the watcher
            if (wasRaining && !world.raining && world.HourOfDay > 7f && world.HourOfDay < 18.5f && cloud < 0.85f) rainbow = 1f;
            wasRaining = world.raining;
            rainbow = Mathf.Max(0f, rainbow - Mathf.Min(Time.unscaledDeltaTime, 0.1f) * 0.012f * Mathf.Clamp(EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 1f, 0.5f, 20f));
            Shader.SetGlobalFloat("_EvoRainbow", rainbow * Mathf.Clamp01(day * 2f));
            UpdateSeasons(cloud);

            var fx = PostEffects.Instance;
            if (fx != null)
            {
                float h = world.HourOfDay;
                float morning = Mathf.Clamp01(1f - Mathf.Abs(h - 6.5f) / 2.5f);
                bool misty = world.Season == Season.Autumn || world.Season == Season.Spring;
                float mist = Mathf.Clamp01(morning * (misty ? 0.9f : 0.45f) * (1f - world.wind * 0.6f) * (world.TemperatureAt(world.caveEntrance) < 12f ? 1.15f : 0.8f) + (world.raining ? 0.35f : 0f));      // dawn mist lies in the valleys on still, cool mornings
                fx.sunDir = -sun.transform.forward;
                fx.sunColor = sunCol * day * (1f - cloud * 0.8f);
                fx.fogColor = Color.Lerp(horizon, grey, 0.3f) * Mathf.Lerp(0.35f, 1f, day);
                // a fog bank off the sea: thick and low, the whole coast grey
                float bank = world.fog;
                bool blizzard = world.storm && rainIsSnow;
                fx.fogDensity = Mathf.Lerp(0.00016f, 0.0016f, mist) + world.ash * 0.002f + bank * 0.006f + (blizzard ? 0.008f : 0f);
                fx.fogFalloff = Mathf.Lerp(Mathf.Lerp(0.012f, 0.045f, mist), 0.02f, Mathf.Max(bank, blizzard ? 1f : 0f));
                // sea fog and dawn mist come in banks that roll with the wind, not as an even grey
                fx.fogBanks = Mathf.Clamp01(Mathf.Max(bank, mist * 0.8f)) * (blizzard ? 0f : 1f);
                if (hurricane) { fx.fogBanks = 0f; fx.fogDensity = 0.0011f; fx.fogFalloff = 0.02f; }      // driving rain, not a fog bank
                float drift = Time.unscaledDeltaTime * Mathf.Min(EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 1f, 60f) * (1.2f + world.wind * 5f);
                fx.fogDrift += new Vector2(-0.8f, -0.6f) * drift;
                if (fx.fogDrift.sqrMagnitude > 1e8f) fx.fogDrift = Vector2.zero;
                if (SpaceView.Active) { fx.fogDensity = 0f; fx.haze = 0f; }        // no air in space
                // coal smoke over an industrial town: a brown pall, thickest near the town
                float smog = CityView.Smog;
                if (smog > 0.01f)
                {
                    fx.fogDensity += smog * 0.0045f;
                    fx.fogColor = Color.Lerp(fx.fogColor, new Color(0.55f, 0.5f, 0.42f) * Mathf.Lerp(0.25f, 1f, day), smog * 0.7f);
                }
                                if (blizzard) fx.fogColor = Color.Lerp(fx.fogColor, new Color(0.82f, 0.85f, 0.9f) * Mathf.Lerp(0.3f, 1f, day), 0.7f);
                // heat haze on hot, still afternoons
                float tAirH = world.TemperatureAt(world.caveEntrance);
                fx.haze = Mathf.Clamp01((tAirH - 24f) / 8f) * Mathf.Clamp01(1f - Mathf.Abs(h - 14f) / 4f) * (world.raining ? 0f : 1f) * (1f - world.wind * 0.7f);
                fx.fogBase = World.SeaLevel + 4f;
                fx.warmth = dusk * 0.9f - sSnow * 0.4f - (1f - day) * 0.6f;
                fx.exposure = Mathf.Lerp(2.3f, 1.45f, day);
                fx.shafts = 0.9f + Beams * 1.6f; fx.fogDensity += Beams * 0.0004f;      // moist air after rain: the sun's rays show
                fx.saturation = Mathf.Lerp(0.8f, 1.03f, day) - cloud * 0.1f;
            }

            if (world.storm && Random.value < 0.004f) { flash = 1f; Strikes++; }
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

        /// <summary>A point lowered to the lowest ground within the radius, so an object rests on a slope instead of hovering.</summary>
        Vector3 Seated(Vector3 p, float radius)
        {
            float hc = world.HeightAt(new Vec2(p.x, p.z)), m = hc;
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; m = Mathf.Min(m, world.HeightAt(new Vec2(p.x + Mathf.Cos(a) * radius, p.z + Mathf.Sin(a) * radius))); }
            p.y = Mathf.Min(p.y, hc) - (hc - m) * 0.5f;
            return p;
        }

        bool AtCave(Vec2 p, float r) => Vec2.SqrDist(p, world.caveEntrance + world.caveDir * CaveShelter.CentreZ) < r * r;

        Light moon;
        /// <summary>
        /// The moon goes round once in 29.5 days: new moon near the sun, full moon opposite it. At night it lights the land
        /// with a faint, cold light that is strong at full moon and gone at new moon.
        /// </summary>
        void UpdateMoon(float day, float cloud)
        {
            if (moon == null)
            {
                var go = new GameObject("Moon");
                go.transform.SetParent(transform);
                moon = go.AddComponent<Light>();
                moon.type = LightType.Directional;
                moon.color = new Color(0.62f, 0.72f, 1f);
                moon.shadows = LightShadows.Soft;
                moon.shadowStrength = 0.6f;
            }
            float phase = (float)((world.minute / (double)World.MinutesPerDay) % 29.53 / 29.53);
            // the moon crosses the sky on the sun's path, later each day by its phase (full moon rises at sunset)
            float hourM = world.HourOfDay - phase * 24f;
            float dayAngle = (hourM - 6f) / 24f * 360f;
            float season = Mathf.Cos((world.DayOfYear - 135) / 360f * Mathf.PI * 2);
            float elevation = Mathf.Sin(dayAngle * Mathf.Deg2Rad) * (55f - season * 12f);     // high in winter, low in summer
            Vector3 moonDir = -(Quaternion.Euler(elevation, dayAngle + 90f, 0) * Vector3.forward);
            SkyMaterial.SetVector("_MoonDir", moonDir);
            SkyMaterial.SetFloat("_MoonPhase", phase);
            float full = 1f - Mathf.Abs(phase * 2f - 1f);            // 0 new .. 1 full
            float up = Mathf.Clamp01(moonDir.y * 4f);
            moon.transform.rotation = Quaternion.LookRotation(-moonDir);
            moon.intensity = (1f - day) * full * up * 0.22f * (1f - cloud * 0.85f);
            float blood = world.LunarNow(world.minute);
            moon.color = Color.Lerp(new Color(0.62f, 0.72f, 1f), new Color(0.75f, 0.28f, 0.16f), blood);
            moon.intensity *= 1f - blood * 0.7f;
            moon.enabled = moon.intensity > 0.005f;
            Shader.SetGlobalVector("_EvoMoonDir", new Vector4(moonDir.x, moonDir.y, moonDir.z, moon.intensity * 4.5f));
            moon.shadows = shadowsOn ? LightShadows.Soft : LightShadows.None;
        }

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
                    if (AtCave(p, 14f)) continue;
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
            const float step = 2.3f;
            const float radius = 100f;
            int r = (int)(radius / step);
            int ox = (int)(cam.x / step), oy = (int)(cam.z / step);
            var grassA = ArtLibrary.Plant("grass_bermuda_01", 25f);   // grass_medium_01 is a 6 m row of variants with striped alpha: it rendered as black shapes
            var grassB = ArtLibrary.Plant("grass_medium_02", 30f);
            var bermuda = ArtLibrary.Plant("grass_bermuda_01", 25f);
            var fern = ArtLibrary.Plant("fern_02", 40f);
            var weed = ArtLibrary.Plant("shrub_02", 30f);
            var nettle = ArtLibrary.Plant("fern_02", 40f);   // nettle_plant is a 3 m row with striped alpha that drew black leaves
            var shrub = ArtLibrary.Plant("shrub_04", 40f);
            var pebbles = ArtLibrary.Rock("rock_07", Color.white, "", 30f);
            var stone = ArtLibrary.Rock("stone_01", Color.white, "", 30f);
            var stump = ArtLibrary.Rock("tree_stump_01", Color.white, "", 50f);
            var log = ArtLibrary.Rock("dead_tree_trunk", Color.white, "", 50f);
            // Wild flowers bloom from spring into early summer.
            int doy = world.DayOfYear;
            bool blooming = doy >= 20 && doy < 170;
            groundSeason = blooming; groundForest = ForestSeason(doy);
            var flowers = new[] { ArtLibrary.Plant("flower_empodium", 30f), ArtLibrary.Plant("flower_gazania", 30f), ArtLibrary.Plant("flower_heliophila", 30f), ArtLibrary.Plant("flower_ursinia", 30f) };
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
                    if (AtCave(p, 10f) || GroundCleared(px, py) || UnderWater(px, py)) continue;
                    var b = world.BiomeAt(p);
                    float yaw = H01(x, y, 14) * 360f, sc = 0.75f + H01(x, y, 15) * 0.6f;
                    switch (b)
                    {
                        case Biome.Grassland:
                            if (roll < 0.16f) ground.Add(roll < 0.08f ? grassA : grassB, Ground(p), yaw, sc * 1.5f);
                            else if (roll < 0.22f || (roll >= 0.5f && roll < 0.56f)) ground.Add(bermuda, Ground(p), yaw, sc * 1.8f);
                            else if (roll < 0.74f)
                            {
                                // weeds grow in drifts, not evenly: thick in some stretches, open grass in between
                                float drift = Mathf.PerlinNoise(px * 0.028f + 5.3f, py * 0.028f + 9.1f);
                                if (drift > 0.47f) ground.Add(weed, Ground(p), yaw, sc * (0.8f + drift * 0.6f));
                                else if (roll < 0.4f) ground.Add(bermuda, Ground(p), yaw, sc * 1.6f);
                            }
                            else if (roll < 0.75f) ground.Add(pebbles, Ground(p, 0.02f), yaw, sc);
                            else if (blooming && (roll < 0.79f || (roll < 0.97f && Mathf.PerlinNoise(px * 0.045f + 11.3f, py * 0.045f + 23.9f) > 0.56f)))
                            {
                                // flowers grow in patches of one kind
                                int kind = (int)(H01(x / 5, y / 5, 31) * 5) % 5;
                                ground.Add(Flowers()[kind], Ground(p), yaw, sc * 1.35f);
                            }
                            break;
                        case Biome.Forest:
                            // autumn: mushrooms in rings and patches; spring: bluebells carpeting the lighter woods
                            if (doy >= 190 && doy < 265 && (roll > 0.9f && Mathf.PerlinNoise(px * 0.07f + 4.1f, py * 0.07f + 8.3f) > 0.55f || TestForestFloor && roll > 0.55f))
                            { ground.Add(Mushrooms()[(int)(H01(x / 3, y / 3, 51) * 3) % 3 * 2 + (int)(H01(x, y, 52) * 2)], Ground(p, 0.01f), yaw, sc * 1.2f); break; }
                            if (doy >= 25 && doy < 95 && roll > 0.6f && (Mathf.PerlinNoise(px * 0.05f + 17.3f, py * 0.05f + 2.9f) > 0.5f || TestForestFloor))
                            { ground.Add(BluebellAssets()[(int)(H01(x, y, 53) * 3) % 3], Ground(p, 0.01f), yaw, sc * 1.4f); break; }
                            if (roll < 0.26f && Mathf.PerlinNoise(px * 0.04f + 2.7f, py * 0.04f + 7.7f) > (roll < 0.18f ? 0.38f : 0.62f)) ground.Add(fern, Ground(p), yaw, sc * 1.15f);   // fern beds in the damp hollows
                            else if (roll < 0.26f) { }
                            else if (roll < 0.3f) ground.Add(shrub, Ground(p), yaw, sc * 1.5f);
                            else if (roll < 0.33f) ground.Add(nettle, Ground(p), yaw, sc);
                            else if (roll < 0.334f) ground.Add(stump, Ground(p, 0.1f), yaw, sc);
                            else if (roll < 0.338f) ground.Add(log, Ground(p, 0.05f), yaw, sc * 1.2f);
                            break;
                        case Biome.Hills:
                            if (roll < 0.22f && Slope(p) < 0.9f) ground.Add(roll < 0.1f ? grassA : bermuda, Ground(p), yaw, sc * 1.4f);
                            else if (roll >= 0.5f && roll < 0.53f) ground.Add(stone, Ground(p, 0.05f), yaw, sc * 2f);
                            break;
                        case Biome.Mountain:
                            if (roll < 0.05f) ground.Add(stone, Ground(p, 0.05f), yaw, sc * 3f);
                            break;
                        case Biome.Beach:
                            if (roll < 0.04f) ground.Add(pebbles, Ground(p, 0.02f), yaw, sc * 1.5f);
                            break;
                    }
                }
            // Spring flowers in drifts on the open grass near the camera: denser than the general cover, in patches of one kind
            if (blooming)
            {
                const float fstep = 1.1f; int fr = (int)(45f / fstep);
                int fx0 = (int)(cam.x / fstep), fy0 = (int)(cam.z / fstep);
                for (int x = fx0 - fr; x <= fx0 + fr; x++)
                    for (int y = fy0 - fr; y <= fy0 + fr; y++)
                    {
                        float px = (x + H01(x, y, 41)) * fstep, py = (y + H01(x, y, 42)) * fstep;
                        float dx = px - cam.x, dy = py - cam.z;
                        if (dx * dx + dy * dy > 45f * 45f) continue;
                        float drift = Mathf.PerlinNoise(px * 0.06f + 31.7f, py * 0.06f + 4.3f);
                        if (drift < 0.5f || H01(x, y, 43) > (drift - 0.5f) * 2.2f * grassDensity) continue;
                        Vec2 q = new Vec2(px, py);
                        if (GroundCleared(px, py)) continue;
                        if (world.BiomeAt(q) != Biome.Grassland || AtCave(q, 10f) || Slope(q) > 0.6f) continue;
                        int kind = (int)(Mathf.PerlinNoise(px * 0.03f + 9.1f, py * 0.03f + 1.7f) * 7f) % 5;
                        ground.Add(Flowers()[kind], Ground(q), H01(x, y, 44) * 360f, 0.9f + H01(x, y, 45) * 0.6f);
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
        VisualAsset[] procFlowers;
        VisualAsset procStubble, procShoots, procGreenCrop, procRipeCrop, procBareStubble;

        /// <summary>Wild flowers made in code (the scanned ones had broken alpha): daisies, buttercups, cranesbill, poppies,
        /// cornflowers.</summary>
        VisualAsset[] procMushrooms, procBluebells;
        VisualAsset[] Mushrooms()
        {
            if (procMushrooms != null) return procMushrooms;
            procMushrooms = new VisualAsset[6];
            for (int i = 0; i < 6; i++) { VisualAsset slot = null; procMushrooms[i] = Proc(ref slot, "mushrooms" + i, ToolMeshes.MushroomClump(i / 2, 61 + i * 13)); }
            return procMushrooms;
        }
        VisualAsset[] BluebellAssets()
        {
            if (procBluebells != null) return procBluebells;
            procBluebells = new VisualAsset[3];
            for (int i = 0; i < 3; i++) { VisualAsset slot = null; procBluebells[i] = Proc(ref slot, "bluebells" + i, ToolMeshes.Bluebells(71 + i * 11)); }
            return procBluebells;
        }

        VisualAsset[] Flowers()
        {
            if (procFlowers != null) return procFlowers;
            var kinds = new (Color petal, Color centre, int petals, float size)[]
            {
                (new Color(0.95f, 0.95f, 0.92f), new Color(0.95f, 0.75f, 0.1f), 9, 0.8f),     // daisies
                (new Color(0.98f, 0.82f, 0.08f), new Color(0.75f, 0.6f, 0.05f), 5, 0.8f),      // buttercups
                (new Color(0.62f, 0.38f, 0.82f), new Color(0.35f, 0.2f, 0.45f), 5, 1f),        // cranesbill
                (new Color(0.85f, 0.1f, 0.06f), new Color(0.08f, 0.06f, 0.06f), 4, 1.3f),      // poppies
                (new Color(0.25f, 0.42f, 0.9f), new Color(0.2f, 0.15f, 0.4f), 7, 1f),          // cornflowers
            };
            procFlowers = new VisualAsset[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                VisualAsset slot = null;
                procFlowers[i] = Proc(ref slot, "flowers" + i, ToolMeshes.FlowerClump(kinds[i].petal, kinds[i].centre, 17 + i * 7, kinds[i].petals, kinds[i].size));
            }
            return procFlowers;
        }

        VisualAsset Proc(ref VisualAsset slot, string key, Mesh m)
        {
            if (slot != null) return slot;
            slot = new VisualAsset { key = key, lod0Distance = 40f, castShadows = false };
            slot.lods[0] = m; slot.lods[1] = m;
            slot.materials[0] = new[] { LitVertexMaterial }; slot.materials[1] = slot.materials[0];
            return slot;
        }

        readonly HashSet<int> standingTrees = new HashSet<int>();
        bool initialised;
        readonly List<(GameObject go, Vector3 axis, float angle, float speed, float landed)> falling = new List<(GameObject, Vector3, float, float, float)>();

        /// <summary>A felled tree tips over: slowly at first, faster and faster under its own weight, then crashes and lies there.</summary>
        void FellTree(VisualAsset a, Vector3 pos, float yaw, float scale)
        {
            if (a == null || Camera.main == null || (Camera.main.transform.position - pos).sqrMagnitude > 400f * 400f) return;
            var go = AssetObject(a, "Falling tree");
            go.transform.SetParent(transform);
            go.transform.SetPositionAndRotation(pos + Vector3.up * 0.6f, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            float dir = Random.Range(0f, 360f);
            var axis = Quaternion.Euler(0, dir, 0) * Vector3.right;
            falling.Add((go, axis, 0f, 0.02f, -1f));
        }

        // ---- rockfalls: the stone rolls down at real speed, spinning, hopping over bumps, and stays where it stops
        class RollingRock { public GameObject go; public Rockfall rf; public float dist, speed, radius, total; public Vector3 axisSpin; public bool done; }
        readonly List<RollingRock> rolling = new List<RollingRock>();
        int rockfallSeen;
        VisualAsset rollRockAsset;

        /// <summary>For the screenshot test: let rolling stones move on by this many seconds at once.</summary>
        public void AdvanceRockfalls(float seconds) { for (float t = 0; t < seconds; t += 0.04f) UpdateRockfalls(0.04f); }
        /// <summary>For the screenshot test: show the flood level at once instead of easing to it.</summary>
        public void SnapFlood()
        {
            sFlood = world.flood;
            foreach (var fs in floodSheets) { fs.SetActive(sFlood > 0.04f); fs.transform.localPosition = new Vector3(0f, -0.6f + sFlood * 3.8f, 0f); }
        }

        /// <summary>Where the newest rolling stone is now (for the screenshot test).</summary>
        public bool LastRock(out Vector3 pos)
        {
            pos = default;
            if (rolling.Count == 0 || rolling[rolling.Count - 1].go == null) return false;
            pos = rolling[rolling.Count - 1].go.transform.position; return true;
        }

        void UpdateRockfalls() => UpdateRockfalls(Mathf.Min(Time.deltaTime, 0.05f));
        void UpdateRockfalls(float dt)
        {
            foreach (var rf in world.rockfalls)
            {
                if (rf.serial <= rockfallSeen) continue;
                rockfallSeen = rf.serial;
                if (rollRockAsset == null) rollRockAsset = ArtLibrary.Rock("boulder_01", new Color(0.8f, 0.77f, 0.72f), "_fall", 200f);
                var go = AssetObject(rollRockAsset, "FallenRock");
                go.transform.SetParent(transform, false);
                float scale = rf.size * 0.25f;
                go.transform.localScale = Vector3.one * scale;
                var r = new RollingRock { go = go, rf = rf, radius = Mathf.Max(0.2f, rf.size * 0.5f) };
                // spin about the stone's own middle, not the model's base
                var rend = go.GetComponentInChildren<MeshRenderer>();
                if (rend != null && go.transform.childCount > 0)
                {
                    go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
                    var bc = rend.bounds.center;
                    go.transform.GetChild(0).position -= bc;
                    r.radius = Mathf.Max(0.15f, rend.bounds.extents.y);
                }
                for (int i = 1; i < rf.path.Count; i++) r.total += Vec2.Dist(rf.path[i - 1], rf.path[i]);
                // seen late (fast-forward or loading): it has already come to rest
                if (world.minute - rf.minute > 20) r.dist = r.total;
                rolling.Add(r);
                if (rolling.Count > 30) { if (rolling[0].go != null) Destroy(rolling[0].go); rolling.RemoveAt(0); }
            }
            foreach (var r in rolling)
            {
                if (r.done || r.go == null) continue;
                // where along the path
                float left = r.dist; int seg = 1;
                while (seg < r.rf.path.Count - 1 && left > Vec2.Dist(r.rf.path[seg - 1], r.rf.path[seg])) { left -= Vec2.Dist(r.rf.path[seg - 1], r.rf.path[seg]); seg++; }
                Vec2 a = r.rf.path[seg - 1], b = r.rf.path[seg];
                float segLen = Mathf.Max(0.01f, Vec2.Dist(a, b));
                Vec2 p = a + (b - a) * Mathf.Clamp01(left / segLen);
                float slope = (world.HeightAt(a) - world.HeightAt(b)) / segLen;
                // rolling ball on an incline: a = 5/7 g sinθ, less rolling resistance
                float sinT = slope / Mathf.Sqrt(1f + slope * slope);
                r.speed = Mathf.Clamp(r.speed + (5f / 7f * 9.81f * sinT - 0.9f) * dt, 0f, 14f);
                if (r.dist < 1f) r.speed = Mathf.Max(r.speed, 1.5f);
                r.dist += r.speed * dt;
                Vec2 dir = (b - a) * (1f / segLen);
                float hop = Mathf.Abs(Mathf.Sin(r.dist * 0.9f + r.rf.serial)) * Mathf.Clamp01(r.speed / 8f) * 0.6f;
                r.go.transform.position = new Vector3(p.x, world.HeightAt(p) + r.radius * 0.85f + hop, p.y);
                var axis = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0, dir.y));
                if (axis.sqrMagnitude > 1e-4f) r.go.transform.rotation = Quaternion.AngleAxis(r.speed * dt / r.radius * Mathf.Rad2Deg, axis) * r.go.transform.rotation;
                if (r.dist >= r.total || (r.speed <= 0.01f && r.dist > 2f))
                {
                    r.done = true;
                    var end = r.rf.path[r.rf.path.Count - 1];
                    if (r.dist >= r.total) r.go.transform.position = new Vector3(end.x, world.HeightAt(end), end.y);
                    SettleObject(r.go, rollRockAsset);
                    ObstacleMap.Add(r.go.transform.position.x, r.go.transform.position.z, r.radius + 0.2f, 60);
                }
            }
        }

        void UpdateFalling()
        {
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var f = falling[i];
                if (f.go == null) { falling.RemoveAt(i); continue; }
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                if (f.landed < 0f)
                {
                    // a toppling pole: angular acceleration grows with how far it leans (g/L * sin θ)
                    float accel = 1.6f * Mathf.Sin(Mathf.Max(f.angle, 2f) * Mathf.Deg2Rad) * 60f;
                    f.speed += accel * dt;
                    float step = f.speed * dt;
                    f.angle += step;
                    f.go.transform.rotation = Quaternion.AngleAxis(step, f.axis) * f.go.transform.rotation;
                    if (f.angle >= 84f) { f.landed = Time.time; f.go.transform.rotation = Quaternion.AngleAxis(-3f, f.axis) * f.go.transform.rotation; }   // a small bounce
                }
                else if (Time.time - f.landed > 45f) { Destroy(f.go); falling.RemoveAt(i); continue; }
                falling[i] = f;
            }
        }

        void RebuildSimNodes()
        {
            simNodes.Clear();
            int falls = 0;      // a town's year of felling arrives all at once: only a few are seen to fall
            foreach (var n in world.nodes)
            {
                if (!n.alive) continue;
                Vec2 p = n.pos;
                if (AtCave(p, 10f)) continue;     // nothing grows through the rock shelter
                int v = Mathf.Abs(n.id * 7919) % 4;
                float yaw = (n.id * 137.5f) % 360f;
                float sc = 0.85f + ((n.id * 31) % 40) / 100f;
                switch (n.kind)
                {
                    case NodeKind.Tree:
                        // felled for its logs: only the stump is left (the tree grows back slowly)
                        bool pine = world.BiomeAt(p) == Biome.Forest && (n.id % 3 == 0 || world.HeightAt(p) > 120);
                        if (n.extra == Item.Log && n.extraAmount <= 0)
                        {
                            simNodes.Add(ArtLibrary.Rock("tree_stump_01", Color.white, "", 50f), Ground(p, 0.1f), yaw, sc * 0.9f);
                            // it was standing a moment ago: let it fall
                            if (standingTrees.Remove(n.id) && initialised && falls++ < 4) FellTree(pine ? ArtLibrary.Conifer(1 + v % 3) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc);
                            break;
                        }
                        standingTrees.Add(n.id);
                        simNodes.Add(pine ? ArtLibrary.Conifer(1 + v % 3) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc); break;
                    case NodeKind.AppleTree: simNodes.Add(n.amount > 2 ? ArtLibrary.AppleTree(1 + v % 2) : ArtLibrary.Broadleaf(1 + v), Ground(p, 0.3f), yaw, sc * 0.8f); break;
                    case NodeKind.Willow: simNodes.Add(ArtLibrary.Broadleaf(2), Ground(p, 0.3f), yaw, sc * 0.9f); break;
                    case NodeKind.BerryBush: simNodes.Add(n.amount > 2 ? ArtLibrary.Bush("bluebush", 1 + v % 2) : ArtLibrary.Bush("bush", 1), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.PoisonBerryBush: simNodes.Add(n.amount > 2 ? ArtLibrary.Bush("redbush", 1 + v % 2) : ArtLibrary.Bush("bush", 1), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.HazelBush: simNodes.Add(ArtLibrary.Bush("hazel", 1 + v % 2), Ground(p, 0.1f), yaw, sc); break;
                    case NodeKind.GrassPatch: simNodes.Add(ArtLibrary.Plant("grass_medium_02", 30f, false, new Color(1.05f, 1.0f, 0.8f)), Ground(p), yaw, 1.2f); break;
                    case NodeKind.FiberPlants: simNodes.Add(ArtLibrary.Plant("shrub_02", 30f, false, new Color(0.85f, 1f, 0.8f)), Ground(p), yaw, 1.1f); break;
                    case NodeKind.Reeds: simNodes.Add(ArtLibrary.Plant("grass_medium_02", 30f), Ground(p), yaw, 3f); break;
                    case NodeKind.RootPatch: simNodes.Add(ArtLibrary.Plant("shrub_02", 30f), Ground(p), yaw, 0.7f); break;
                    case NodeKind.MushroomPatch: if (n.amount >= 1) simNodes.Add(Proc(ref procMushroom, "mush", MeshFactory.Mushrooms(1, new Color(0.5f, 0.35f, 0.2f))), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.ToadstoolPatch: if (n.amount >= 1) simNodes.Add(Proc(ref procToadstool, "toad", MeshFactory.Mushrooms(2, new Color(0.85f, 0.1f, 0.08f))), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.GrainPatch: simNodes.Add(n.amount >= 1 ? Proc(ref procGrain, "grain", MeshFactory.GrainPatch(3, 1.2f)) : ArtLibrary.Plant("grass_bermuda_01", 25f), Ground(p, 0f), yaw, n.amount >= 1 ? 1f : 3f); break;
                    case NodeKind.Field:
                    {
                        // the field's year: bare tilled earth in winter, green shoots in spring, tall green stalks in early
                        // summer that turn gold, reaped stubble with stooks of sheaves once the grain is taken
                        int doy = world.DayOfYear; var season = world.Season;
                        VisualAsset crop = null;
                        if (season == Season.Winter) crop = doy < 300 ? Proc(ref procStubble, "stubble", MeshFactory.Stubble(8, 1.05f)) : null;      // then bare tilled earth until spring
                        else if (n.amount < 5) crop = season == Season.Autumn || doy > 200 ? Proc(ref procStubble, "stubble", MeshFactory.Stubble(8, 1.05f)) : Proc(ref procSprout, "sprout", MeshFactory.GrassTuft(5, new Color(0.4f, 0.6f, 0.25f), 60, 0.3f));
                        else if (season == Season.Spring) crop = Proc(ref procShoots, "shoots", MeshFactory.GrainCrop(6, 1.05f, new Color(0.3f, 0.5f, 0.16f), 0.4f, false));
                        else if (season == Season.Summer && doy < 160) crop = Proc(ref procGreenCrop, "greencrop", MeshFactory.GrainCrop(7, 1.05f, new Color(0.36f, 0.52f, 0.18f), 0.9f, true));
                        else crop = Proc(ref procRipeCrop, "ripecrop", MeshFactory.GrainCrop(9, 1.05f, new Color(0.62f, 0.48f, 0.2f), 0.95f, true));
                        if (crop != null)
                        {
                            // in 5 x 5 clumps lined up with the tilled plot, each on the ground under it, so a field on a slope
                            // is not half buried
                            float fy = -yaw * Mathf.Deg2Rad;
                            Vec2 ax = new Vec2(Mathf.Cos(fy), Mathf.Sin(fy)), ay = new Vec2(-ax.y, ax.x);
                            bool stooks = crop == procStubble;
                            for (int fi = -2; fi <= 2; fi++)
                                for (int fj = -2; fj <= 2; fj++)
                                {
                                    if (stooks && ((fi + fj * 3 + n.id) % 4 != 0)) { simNodes.Add(Proc(ref procBareStubble, "barestubble", MeshFactory.Stubble(11, 1.05f, false)), Ground(p + ax * (fi * 2.1f) + ay * (fj * 1.9f), 0f), yaw + fi * 7f, 1f); continue; }
                                    simNodes.Add(crop, Ground(p + ax * (fi * 2.1f) + ay * (fj * 1.9f), 0f), yaw + (fi * 31 + fj * 17) % 360, 1f);
                                }
                        }
                        break;     // fills the tilled plot (VillageView)
                    }
                    case NodeKind.FlintRocks: simNodes.Add(ArtLibrary.Rock("rock_07", new Color(0.55f, 0.52f, 0.5f), "_flint"), Ground(p, 0.02f), yaw, 3f); break;
                    case NodeKind.GraniteRocks: simNodes.Add(ArtLibrary.Rock(v % 2 == 0 ? "boulder_01" : "namaqualand_boulder_02", new Color(1f, 0.95f, 0.92f)), Ground(p, 0.25f), yaw, sc); break;
                    case NodeKind.LimestoneRocks: simNodes.Add(ArtLibrary.Rock("boulder_01", new Color(1.35f, 1.3f, 1.2f), "_lime"), Ground(p, 0.25f), yaw, sc * 0.9f); break;
                    case NodeKind.ObsidianRocks: simNodes.Add(ArtLibrary.Rock("stone_01", new Color(0.18f, 0.16f, 0.2f), "_obs"), Ground(p, 0.05f), yaw, 3.5f); break;
                    case NodeKind.PyriteRocks: simNodes.Add(ArtLibrary.Rock("stone_01", new Color(1.4f, 1.15f, 0.55f), "_pyr"), Ground(p, 0.05f), yaw, 3f); break;
                    case NodeKind.CopperRocks: simNodes.Add(ArtLibrary.Rock("namaqualand_boulder_02", new Color(0.65f, 1.05f, 0.85f), "_cu"), Ground(p, 0.25f), yaw, sc * 0.8f); break;
                    case NodeKind.ClayBank: simNodes.Add(Proc(ref procClay, "clay", MeshFactory.Flat(1, new Color(0.4f, 0.29f, 0.21f), 2.2f)), Ground(p, 0.05f), yaw, 1f); break;
                    case NodeKind.ShellfishBed: if (n.amount >= 1) simNodes.Add(Proc(ref procShell, "shell", MeshFactory.Rocks(3, new Color(0.25f, 0.24f, 0.3f), 8, 0.18f)), Ground(p, 0f), yaw, 1f); break;
                    case NodeKind.Carcass:
                        {
                            // where the killed animal itself still lies, it is the carcass: no second one beside it
                            bool body = false;
                            foreach (var d in CreatureView.DeadBodies) if ((d.x - p.x) * (d.x - p.x) + (d.z - p.y) * (d.z - p.y) < 9f) { body = true; break; }
                            if (body) break;
                        }
                        simNodes.Add(Proc(ref procCarcass, "carcass", MeshFactory.Carcass()), Ground(p, 0f), yaw, 1f); break;
                }
            }
        }

        /// <summary>Springs: a small clear pool welling up among stones, a trickle of bubbles, ferns around it.</summary>
        void BuildSprings()
        {
            var stone = ArtLibrary.Rock("rock_07", new Color(0.8f, 0.8f, 0.76f), "_spring", 40f);
            foreach (var n in world.nodes)
            {
                if (n.kind != NodeKind.Spring) continue;
                var go = new GameObject("Spring");
                go.transform.SetParent(transform);
                go.transform.position = Ground(n.pos, -0.06f);
                var pool = new GameObject("Pool");
                pool.transform.SetParent(go.transform, false);
                pool.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Flat(2, Color.white, 1.7f);
                pool.AddComponent<MeshRenderer>().sharedMaterial = PondMaterial;
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f;
                    var r = AssetObject(stone, "Stone");
                    r.transform.SetParent(go.transform, false);
                    Vector3 wp = go.transform.position + new Vector3(Mathf.Cos(a) * 1.9f, 0, Mathf.Sin(a) * 1.9f);
                    r.transform.position = new Vector3(wp.x, world.HeightAt(new Vec2(wp.x, wp.z)), wp.z);
                    r.transform.localScale = Vector3.one * (0.35f + (i % 3) * 0.12f);
                    SettleObject(r, stone);
                }
                var bub = new GameObject("Bubbles").AddComponent<ParticleSystem>();
                bub.transform.SetParent(go.transform, false); bub.transform.localPosition = Vector3.up * 0.02f; bub.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var m = bub.main; m.startLifetime = 0.8f; m.startSpeed = 0.15f; m.startSize = 0.06f; m.startColor = new Color(1f, 1f, 1f, 0.5f); m.maxParticles = 40;
                var e = bub.emission; e.rateOverTime = 6f;
                var sh = bub.shape; sh.radius = 0.5f;
                bub.GetComponent<ParticleSystemRenderer>().sharedMaterial = SmokeParticleMaterial;
            }
        }

        void DrawVegetation()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            bool bloomNow = world.DayOfYear >= 20 && world.DayOfYear < 170;
            int forestNow = ForestSeason(world.DayOfYear);
            if ((cp - groundCenter).sqrMagnitude > 18f * 18f || bloomNow != groundSeason || forestNow != groundForest) RebuildGround(cp);
            foreach (var l in frame.Values) l.Clear();
            float detail = Mathf.Clamp(QualitySettings.lodBias / 1.4f, 0.8f, 1.6f);       // more detail further out at 1440p and 4K
            float lodScale = Mathf.Clamp(cam.fieldOfView / 60f, 0.4f, 1.5f) * detail;
            decor.Collect(cp, viewDistance, lodScale, frame);
            simNodes.Collect(cp, viewDistance, lodScale, frame);
            ground.Collect(cp, 130f * detail, lodScale, frame);
            InstanceField.Draw(frame, shadowsOn, cp);
            if (meadow != null) { meadow.density = grassDensity; meadow.Draw(cp, shadowsOn); }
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
                // The stone ring lies on the hillside; the flames and smoke still rise straight up.
                Quaternion lie = Quaternion.FromToRotation(Vector3.up, CreatureView.TerrainNormal(world, go.transform.position, 1.1f));
                pit.transform.rotation = lie; logs.transform.rotation = lie;
                go.transform.position = Seated(go.transform.position, 0.9f) + Vector3.up * 0.03f;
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

            // embers: sparks that leap up, drift and wink out
            var sparks = new GameObject("Embers").AddComponent<ParticleSystem>();
            sparks.transform.SetParent(go.transform, false);
            sparks.transform.localPosition = Vector3.up * (f.kind == FireKind.Wild ? 2f : 0.3f);
            sparks.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var spm = sparks.main;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.8f); spm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f * size, 3f * size);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f); spm.gravityModifier = -0.05f;
            spm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f, 1f), new Color(1f, 0.8f, 0.35f, 1f));
            spm.simulationSpace = ParticleSystemSimulationSpace.World; spm.maxParticles = 120;
            var spe = sparks.emission; spe.rateOverTime = 9 * size;
            var sps = sparks.shape; sps.shapeType = ParticleSystemShapeType.Cone; sps.angle = 20; sps.radius = 0.2f * size;
            var spn = sparks.noise; spn.enabled = true; spn.strength = 0.8f; spn.frequency = 1.2f;
            var spc = sparks.colorOverLifetime; spc.enabled = true;
            var sgr = new Gradient();
            sgr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.75f, 0.3f), 0), new GradientColorKey(new Color(1f, 0.3f, 0.05f), 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) });
            spc.color = sgr;
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = FireParticleMaterial;

            var smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(go.transform, false);
            smoke.transform.localPosition = Vector3.up * (f.kind == FireKind.Wild ? 6f : 1.2f);
            smoke.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var sm = smoke.main;
            sm.startLifetime = 6f; sm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f); sm.startSize = new ParticleSystem.MinMaxCurve(0.8f * size, 1.6f * size);
            sm.startColor = new Color(0.35f, 0.35f, 0.35f, 0.25f); sm.simulationSpace = ParticleSystemSimulationSpace.World; sm.maxParticles = 200;
            var sem = smoke.emission; sem.rateOverTime = 6 * size;
            // Smoke drifts with the wind instead of rising in a perfect column.
            var svel = smoke.velocityOverLifetime; svel.enabled = true; svel.space = ParticleSystemSimulationSpace.World;
            svel.x = new ParticleSystem.MinMaxCurve(0.3f, 0.9f); svel.y = new ParticleSystem.MinMaxCurve(0f, 0f); svel.z = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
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
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 18f * size; l.intensity = 1.4f;
            l.shadows = LightShadows.None;
            return go;
        }

        /// <summary>Lowers a placed rock object until its underside rests on the ground (no edge in the air).</summary>
        public static void SettleObject(GameObject go, VisualAsset a)
        {
            if (go == null || a == null || go.transform.childCount == 0) return;
            var child = go.transform.GetChild(0);
            var m = child.localToWorldMatrix;
            var m2 = InstanceField.DropToGround(a, m, 0.06f);
            go.transform.position += new Vector3(0, m2.m13 - m.m13, 0);
        }

        /// <summary>A GameObject showing the detailed version of an art asset.</summary>
        public static GameObject AssetObject(VisualAsset a, string name)
        {
            var go = new GameObject(name);
            if (a == null || a.lods[0] == null) return go;
            // The mesh sits in a child that carries the model's own rotation and scale from its file.
            var child = new GameObject("Mesh");
            child.transform.SetParent(go.transform, false);
            child.transform.localPosition = a.offset.GetColumn(3);
            child.transform.localRotation = a.offset.rotation;
            child.transform.localScale = a.offset.lossyScale * a.baseScale;
            child.AddComponent<MeshFilter>().sharedMesh = a.lods[0];
            var amr = child.AddComponent<MeshRenderer>(); amr.sharedMaterials = a.materials[0];
            // single objects get the same sky fill in the shade as the instanced copies
            var amp = new MaterialPropertyBlock(); amp.SetFloat("_InstAmbient", 1f); amr.SetPropertyBlock(amp);
            return go;
        }

        /// <summary>A rock shelter: two long boulders as walls, one across the back, a slab for the roof and darkness inside.
        /// Local +z points into the hill; the opening faces -z.</summary>
        /// <summary>The rock shelter: one sculpted rock shell, open to the valley, its walls solid for people and animals.</summary>
        void BuildCave(GameObject root)
        {
            int seed = world.seed;
            var shell = new GameObject("Shelter");
            shell.transform.SetParent(root.transform, false);
            shell.transform.localPosition = new Vector3(0, -0.05f, 0);
            shell.AddComponent<MeshFilter>().sharedMesh = CaveShelter.Build(seed);
            var mr = shell.AddComponent<MeshRenderer>();
            // a plain Standard rock material on the shell's own UVs (lit and shaded like the people standing in it)
            var rockMat = new Material(Shader.Find("Standard")) { name = "CaveRock" };
            var rd = ArtLibrary.Tex("Art/Ground/rock_diff"); var rn = ArtLibrary.Tex("Art/Ground/rock_nor");
            if (rd != null) rockMat.SetTexture("_MainTex", rd);
            if (rn != null) { rockMat.SetTexture("_BumpMap", rn); rockMat.EnableKeyword("_NORMALMAP"); }
            rockMat.SetColor("_Color", new Color(1.25f, 1.2f, 1.12f));     // a pale weathered outcrop in the sun
            rockMat.SetFloat("_Glossiness", 0.08f); rockMat.SetFloat("_Metallic", 0f);
            // sky fill in the shade: the texture glows faintly with the ambient light (set every frame in the sky update)
            rockMat.EnableKeyword("_EMISSION");
            rockMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (rd != null) rockMat.SetTexture("_EmissionMap", rd);
            CaveRockMat = rockMat;
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            // a few fallen blocks at the mouth, resting on the ground
            var block = ArtLibrary.Rock("boulder_01", new Color(0.85f, 0.8f, 0.75f), "_cave", 200f);
            foreach (var (x, z, s, yaw) in new[] { (-5.6f, -0.6f, 0.55f, 40f), (5.9f, 0.4f, 0.45f, 160f), (-4.4f, -2.2f, 0.3f, 75f) })
            {
                var r = AssetObject(block, "Block");
                r.transform.SetParent(root.transform, false);
                Vector3 wp = root.transform.TransformPoint(new Vector3(x, 0, z));
                r.transform.position = new Vector3(wp.x, world.HeightAt(new Vec2(wp.x, wp.z)), wp.z);
                r.transform.localRotation = Quaternion.Euler(0, yaw, 0); r.transform.localScale = Vector3.one * s;
                SettleObject(r, block);
                ObstacleMap.Add(r.transform.position.x, r.transform.position.z, 2.2f * s, 50);
            }
            foreach (var c in CaveShelter.WallCircles(seed))
            {
                Vector3 w = root.transform.TransformPoint(new Vector3(c.x, 0, c.y));
                ObstacleMap.Add(w.x, w.z, c.z, 50);
            }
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
                var smokeT = kv.Value.transform.Find("Smoke");
                if (smokeT != null)
                {
                    var sv = smokeT.GetComponent<ParticleSystem>().velocityOverLifetime;
                    float ws = 0.3f + sWind * 4f;
                    sv.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(world.windDir) * ws * 0.6f, Mathf.Cos(world.windDir) * ws);
                    sv.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(world.windDir) * ws * 0.6f, Mathf.Sin(world.windDir) * ws);
                }
                var l = kv.Value.GetComponentInChildren<Light>();
                if (l != null) l.intensity = (f.fuelMinutes < 20 ? 0.5f : 1.4f) * (0.85f + Mathf.PerlinNoise(Time.time * 4f, f.id) * 0.3f);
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
                    var wp = ToWorld(world, t.fire.pos + new Vec2(2.5f, 1.5f));
                    go.transform.position = Seated(wp, 0.7f);
                    go.transform.rotation = Quaternion.FromToRotation(Vector3.up, CreatureView.TerrainNormal(world, wp, 0.8f)) * Quaternion.Euler(0, t.id * 37f, 0);
                    woodpiles[t.id] = go;
                }
                woodpiles[t.id].transform.localScale = Vector3.one * Mathf.Clamp(t.woodpile / 30f, 0.3f, 1.4f);
            }
        }

        /// <summary>Paintings go on the back wall of the cave (or on a flat standing stone by an open camp).</summary>
        GameObject PlacePainting(Structure s)
        {
            var go = StructureVisuals.Painting(s);
            go.transform.SetParent(transform);
            GameObject home = null;
            foreach (var other in world.structures)
                if (other.kind != StructureKind.Painting && other.IsHome && Vec2.Dist(other.pos, s.pos) < 1f && structureObjects.TryGetValue(other.id, out var h)) { home = h; if (other.kind == StructureKind.Cave) break; }
            int i = s.subject;
            float size = 1.1f + (s.id % 3) * 0.25f;
            if (home != null && home.name == "Cave")
            {
                go.transform.SetParent(home.transform, false);
                // on the back wall of the shelter, facing into the room
                float x = -1.7f + (i % 4) * 1.1f, yy = 1.2f + (i / 4 % 3) * 0.9f;
                float psi = Mathf.Asin(Mathf.Clamp01(yy / CaveShelter.Height));
                float zz = CaveShelter.CentreZ + CaveShelter.RadiusZ * Mathf.Cos(psi) * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / CaveShelter.RadiusX) * (x / CaveShelter.RadiusX))) - 0.45f;
                Vector3 wp = home.transform.TransformPoint(new Vector3(x, 0, zz));
                float g = world.HeightAt(new Vec2(wp.x, wp.z)) - home.transform.position.y;
                go.transform.localPosition = new Vector3(x, g + yy, zz);
                float face = Mathf.Atan2(x, zz - CaveShelter.CentreZ) * Mathf.Rad2Deg;
                go.transform.localRotation = Quaternion.Euler(0, face, (i * 13) % 11 - 5);   // a quad shows its face towards -z: into the room
            }
            else
            {
                var slab = AssetObject(ArtLibrary.Rock("namaqualand_boulder_02", new Color(0.95f, 0.92f, 0.88f), "_slab", 80f), "Slab");
                slab.transform.SetParent(go.transform, false);
                slab.transform.localPosition = new Vector3(0, -0.6f, 0.9f);
                slab.transform.localScale = new Vector3(1.6f, 2f, 0.9f);
                Vec2 at = s.pos + new Vec2(-6f + i * 1.7f, -7f);
                go.transform.position = ToWorld(world, at, 1.1f);
            }
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        readonly HashSet<int> ruined = new HashSet<int>();

        /// <summary>A building whose people are gone: roof fallen in, walls broken down to stumps, a scatter of rubble,
        /// moss and weathering over all of it.</summary>
        void MakeRuin(GameObject go, Structure s)
        {
            var rnd = new System.Random(s.id);
            float top = 0f;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            float baseY = go.transform.position.y;
            foreach (Transform c in go.transform)
            {
                var r = c.GetComponent<Renderer>();
                if (r == null) { if (c.GetComponent<ParticleSystem>() != null || c.GetComponent<Light>() != null) Destroy(c.gameObject); continue; }
                var b = r.bounds;
                if (b.min.y - baseY > (top - baseY) * 0.45f) { Destroy(c.gameObject); continue; }      // roof and upper parts gone
                // what stands is broken off at uneven heights and leans a little
                float keep = 0.3f + (float)rnd.NextDouble() * 0.4f;
                c.localScale = new Vector3(c.localScale.x, c.localScale.y * keep, c.localScale.z);
                c.localPosition = new Vector3(c.localPosition.x, c.localPosition.y * keep, c.localPosition.z);
                c.localRotation = Quaternion.Euler(rnd.Next(-6, 6), 0, rnd.Next(-6, 6)) * c.localRotation;
                if (r.sharedMaterial != null) r.sharedMaterial = AgedMaterial(r.sharedMaterial, 4);     // weathered, mossy (a property block turns the instanced shader black)
            }
            var rubble = ArtLibrary.Rock("rock_07", new Color(0.7f, 0.68f, 0.62f), "_ruin", 40f);
            for (int i = 0; i < 7; i++)
            {
                var rk = AssetObject(rubble, "Rubble");
                rk.transform.SetParent(go.transform, false);
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 1.5f + (float)rnd.NextDouble() * 3.5f;
                Vector3 wp = go.transform.TransformPoint(new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d));
                rk.transform.position = new Vector3(wp.x, world.HeightAt(new Vec2(wp.x, wp.z)), wp.z);
                rk.transform.localRotation = Quaternion.Euler(0, rnd.Next(0, 360), 0);
                rk.transform.localScale = Vector3.one * (0.4f + (float)rnd.NextDouble() * 0.6f);
                SettleObject(rk, rubble);
            }
        }

        public void ForceSync() { SyncStructures(); }
        public void ForceNodes() { RebuildSimNodes(); }
        public string GroundInfo() { int fl = 0; if (procFlowers != null) foreach (var f in procFlowers) fl += ground.CountOf(f); return $"blooming {groundSeason}, flower clumps {fl}"; }
        readonly Dictionary<int, int> builtStyle = new Dictionary<int, int>();
        static int HomeStyle(int era) => era < 5 ? (era >= 3 ? 1 : 0) : era <= 6 ? 2 : era <= 8 ? 3 : 4;
        public void TestRainbow() { rainbow = 1f; }

        /// <summary>A house or workshop standing on a railway line (built before the line came) is not drawn.</summary>
        static bool OnRails(Structure s) => s.kind != StructureKind.Cave && s.kind != StructureKind.Grave && s.kind != StructureKind.Painting
            && Railway.NearAny(s.pos, s.kind == StructureKind.Factory || s.kind == StructureKind.Longhouse ? 9f : 6f);
        public static int HiddenOnRails;
        /// <summary>0-1: how golden the light is now (the sun low, a clear sky).</summary>
        public static float Golden;
        public void HideNearRails()
        {
            foreach (var s in world.structures)
                if (structureObjects.TryGetValue(s.id, out var go) && go != null && go.activeSelf && OnRails(s)) { go.SetActive(false); HiddenOnRails++; }
        }

        void SyncStructures()
        {
            ClearTradeRoads();
            foreach (var s in world.structures)
            {
                // a band died out: its buildings turn into ruins
                if (structureObjects.TryGetValue(s.id, out var old) && old != null && !ruined.Contains(s.id) && s.kind != StructureKind.Cave && s.kind != StructureKind.Grave && s.kind != StructureKind.Painting
                    && s.tribe >= 0 && s.tribe < sim.tribes.Count && sim.tribes[s.tribe].extinct)
                { Destroy(old); structureObjects.Remove(s.id); looks.Remove(s.id); }
                // homes are rebuilt in the style of a new age (a brick house after steam, a modern house later)
                if ((s.kind == StructureKind.StoneHouse || s.kind == StructureKind.Longhouse) && structureObjects.TryGetValue(s.id, out var prev) && prev != null && !ruined.Contains(s.id)
                    && s.tribe >= 0 && s.tribe < sim.tribes.Count && builtStyle.TryGetValue(s.id, out var st0) && st0 != HomeStyle((int)sim.tribes[s.tribe].era))
                { Destroy(prev); structureObjects.Remove(s.id); looks.Remove(s.id); }
                if (!structureObjects.TryGetValue(s.id, out var go))
                {
                    if (s.kind == StructureKind.Painting) { structureObjects[s.id] = PlacePainting(s); continue; }
                    go = new GameObject(s.kind.ToString());
                    go.transform.SetParent(transform);
                    Vector3 pos = ToWorld(world, s.pos, -0.3f);
                    float yaw = (s.id * 61) % 360;
                    if (s.kind == StructureKind.Cave)
                    {
                        // Open towards the valley, the rock set into the slope behind: the same direction the simulation uses
                        // for the shelter's inside (sleeping places, hearth, walls).
                        Vector3 uphill = new Vector3(world.caveDir.x, 0, world.caveDir.y).normalized;
                        if (uphill.sqrMagnitude < 0.01f) uphill = Vector3.forward;
                        pos = ToWorld(world, world.caveEntrance, -0.3f);
                        yaw = Quaternion.LookRotation(uphill).eulerAngles.y;
                    }
                    else if (s.kind != StructureKind.Grave)
                    {
                        // Buildings sit on the lowest corner of their footprint so none float above a slope.
                        float r = s.kind == StructureKind.Factory ? 9f : s.kind == StructureKind.Longhouse ? 6.5f : 3.5f;
                        // nothing grows on a floor: clear out to the corners of the footprint (ferns once grew in the bedrooms)
                        float clear = s.kind == StructureKind.Longhouse ? 7.6f : s.kind == StructureKind.StoneHouse ? 5.4f : s.kind == StructureKind.Factory ? 11f : r;
                        if (s.kind != StructureKind.Shelter) { decor?.RemoveWithin(s.pos.x, s.pos.y, clear + 1f); ClearGround(s.pos.x, s.pos.y, clear); }
                        float low = pos.y + 0.3f;
                        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; low = Mathf.Min(low, world.HeightAt(s.pos + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * r)); }
                        pos.y = low - 0.1f;
                    }
                    go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                    if (s.kind == StructureKind.Cave) BuildCave(go);
                    else
                    {
                        var tribe = s.tribe >= 0 && s.tribe < sim.tribes.Count ? sim.tribes[s.tribe] : null;
                        StructureVisuals.Build(go, s, tribe != null ? (int)tribe.era : 0);
                        // the rooms inside stand on the highest ground of the floor, not under the earth of a slope
                        foreach (Transform ch in go.transform)
                            if (ch.name == "Rooms" && ch.localPosition.y < 0.01f)
                            {
                                float hi = pos.y;
                                for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 4; float rr = i == 8 ? 0f : 2.2f; hi = Mathf.Max(hi, world.HeightAt(s.pos + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * rr)); }
                                ch.localPosition = new Vector3(0, Mathf.Min(hi - pos.y, 1.2f), 0);
                            }
                        builtStyle[s.id] = HomeStyle(tribe != null ? (int)tribe.era : 0);
                        if (tribe != null && tribe.extinct) { MakeRuin(go, s); ruined.Add(s.id); }
                    }
                    structureObjects[s.id] = go;
                    if (OnRails(s)) { go.SetActive(false); HiddenOnRails++; }
                }
                if (go == null) continue;
                if (s.kind != StructureKind.Painting && s.kind != StructureKind.Cave && s.kind != StructureKind.Grave && s.kind != StructureKind.Shelter && !ruined.Contains(s.id)) StageAndWeather(s, go);
            }
            var gone = new List<int>();
            foreach (var kv in structureObjects) if (!world.structures.Exists(s => s.id == kv.Key)) { if (kv.Value != null && kv.Value.name != "Cave") StartCoroutine(Collapse(kv.Value)); else Destroy(kv.Value); gone.Add(kv.Key); }
            foreach (var g in gone) { structureObjects.Remove(g); looks.Remove(g); }
        }

        class BuildLook { public Renderer[] parts; public float[] rank; public GameObject scaffold; public Material[] baseMats; public float shownPr = -1f, shownCond = -1f; public bool stone; }
        readonly Dictionary<int, BuildLook> looks = new Dictionary<int, BuildLook>();
        static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>A building goes up in stages - footings and frame first, then walls, the roof last, inside a
        /// scaffold of poles - and as the years pass timber darkens and moss creeps over it, until it is mended.</summary>
        void StageAndWeather(Structure s, GameObject go)
        {
            if (!looks.TryGetValue(s.id, out var L) || L.parts == null || L.parts.Length == 0 || L.parts[0] == null)
            {
                L = new BuildLook();
                var all = go.GetComponentsInChildren<MeshRenderer>(true);
                var list = new List<Renderer>();
                foreach (var r in all) if (r.sharedMaterial != null) list.Add(r);
                L.parts = list.ToArray();
                L.rank = new float[L.parts.Length];
                
                float baseY = go.transform.position.y, top = baseY + 0.5f;
                foreach (var r in L.parts) top = Mathf.Max(top, r.bounds.max.y);
                for (int i = 0; i < L.parts.Length; i++)
                {
                    var b = L.parts[i].bounds;
                    // what rests lowest goes up first; a part's own height pushes it a little later
                    L.rank[i] = Mathf.Clamp01(((b.min.y - baseY) * 0.7f + (b.center.y - baseY) * 0.3f) / Mathf.Max(0.5f, top - baseY));
                    string mn = L.parts[i].sharedMaterial.name;
                    if (mn.Contains("thatch") || mn.Contains("roof")) L.rank[i] = Mathf.Max(L.rank[i], 0.8f);     // the roof goes on last
                }
                L.stone = s.kind == StructureKind.StoneHouse || s.kind == StructureKind.Factory || s.kind == StructureKind.Kiln || s.kind == StructureKind.Forge;
                looks[s.id] = L;
            }
            float pr = Mathf.Clamp01(s.progress);
            go.transform.localScale = Vector3.one;
            if (Mathf.Abs(pr - L.shownPr) > 0.01f || (pr >= 1f && L.shownPr < 1f))
            {
                L.shownPr = pr;
                if (L.parts.Length <= 1)
                    go.transform.localScale = new Vector3(1, Mathf.Max(0.15f, pr), 1);      // a single piece simply rises
                else
                    for (int i = 0; i < L.parts.Length; i++) if (L.parts[i] != null) L.parts[i].enabled = pr >= 1f || L.rank[i] <= pr * 1.1f + 0.02f;
                if (pr < 1f && L.scaffold == null)
                {
                    float rad = s.kind == StructureKind.Factory ? 9.5f : s.kind == StructureKind.Longhouse ? 6.8f : s.kind == StructureKind.Mill ? 4.5f : 3.4f;
                    float hgt = s.kind == StructureKind.Factory ? 12f : s.kind == StructureKind.Mill ? 8f : 4.5f;
                    L.scaffold = StructureVisuals.Scaffold(go.transform, rad, hgt);
                }
                else if (pr >= 1f && L.scaffold != null) { Destroy(L.scaffold); L.scaffold = null; }
            }
            int stage = Mathf.Clamp(Mathf.RoundToInt((1f - Mathf.Clamp01(s.condition)) * 4f), 0, 4);    // 0 new .. 4 rotting
            if (stage != Mathf.RoundToInt(L.shownCond))
            {
                L.shownCond = stage;
                for (int i = 0; i < L.parts.Length; i++)
                {
                    var r = L.parts[i]; if (r == null) continue;
                    if (L.baseMats == null) { L.baseMats = new Material[L.parts.Length]; for (int k = 0; k < L.parts.Length; k++) L.baseMats[k] = L.parts[k] != null ? L.parts[k].sharedMaterial : null; }
                    var bm = L.baseMats[i]; if (bm == null) continue;
                    r.sharedMaterial = AgedMaterial(bm, L.stone ? stage / 2 : stage);
                }
            }
        }

        static readonly Dictionary<(Material, int), Material> agedMats = new Dictionary<(Material, int), Material>();
        /// <summary>The same surface after years of weather: darker, and greened by moss and damp.</summary>
        const bool AgeTint = true;
        static Material AgedMaterial(Material m, int stage)
        {
            if (!AgeTint || stage <= 0) return m;
            return StructureVisuals.Aged(m, stage) ?? m;       // only the photo-textured building surfaces age
        }

        /// <summary>A building that is destroyed falls in on itself, tilting and sinking, then the wreck stays a while.</summary>
        System.Collections.IEnumerator Collapse(GameObject go)
        {
            float t = 0f;
            var axis = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.right;
            Vector3 s0 = go.transform.localScale;
            while (t < 1.6f && go != null)
            {
                float dt = Time.deltaTime; t += dt;
                float k = t / 1.6f;
                go.transform.rotation = Quaternion.AngleAxis(60f * k * k * dt / 1.6f * 2f, axis) * go.transform.rotation;
                go.transform.localScale = new Vector3(s0.x * (1f + 0.15f * k), s0.y * Mathf.Lerp(1f, 0.25f, k * k), s0.z * (1f + 0.15f * k));
                yield return null;
            }
            yield return new WaitForSeconds(60f);
            if (go != null) Destroy(go);
        }

        ParticleSystem plume;

        /// <summary>A towering ash column over the volcano after it erupts.</summary>
        void UpdateVolcano()
        {
            bool active = world.ash > 0.03f;
            if (!active) { if (plume != null && plume.isPlaying) plume.Stop(); return; }
            if (plume == null)
            {
                plume = new GameObject("Volcano plume").AddComponent<ParticleSystem>();
                plume.transform.SetParent(transform);
                plume.transform.position = ToWorld(world, world.volcano, 5f);
                plume.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var m = plume.main;
                m.startLifetime = 40f; m.startSpeed = new ParticleSystem.MinMaxCurve(18f, 30f); m.startSize = new ParticleSystem.MinMaxCurve(30f, 70f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.2f, 0.19f, 0.8f), new Color(0.38f, 0.35f, 0.32f, 0.7f));
                m.maxParticles = 1500; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = plume.shape; sh.angle = 10; sh.radius = 12f;
                var sz = plume.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 4f));
                var vel = plume.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(6f); vel.y = new ParticleSystem.MinMaxCurve(-2f); vel.z = new ParticleSystem.MinMaxCurve(2f);
                var col = plume.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.5f, 0.2f), 0), new GradientColorKey(Color.white, 0.08f), new GradientColorKey(Color.white, 1) },
                          new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0, 1) });
                col.color = g;
                plume.GetComponent<ParticleSystemRenderer>().sharedMaterial = SmokeParticleMaterial;
                var glow = new GameObject("Lava glow").AddComponent<Light>();
                glow.transform.SetParent(plume.transform, false);
                glow.type = LightType.Point; glow.color = new Color(1f, 0.35f, 0.1f); glow.range = 400f; glow.intensity = 3f;
                glow.gameObject.AddComponent<Flicker>().baseIntensity = 3f;
            }
            var em = plume.emission; em.rateOverTime = 8f + world.ash * 40f;
            if (!plume.isPlaying) plume.Play();
        }

        GameObject seaPlane; float shownRise = -1f, shownWarm = -99f; public static float shownSurge;
        public static bool TestMeteors, TestComet;
        /// <summary>A warmer world: the sea stands higher on the beaches and the snow line climbs the mountains.</summary>
        void UpdateClimate()
        {
            if (seaPlane == null) seaPlane = GameObject.Find("Sea");
            UpdateWrack();
            UpdateRiverLand(); UpdateRiverLow();
            UpdateLand();
            UpdateSplashes();
            // a tsunami: the sea draws back off the shore, then the wave runs in over the low ground and drains away
            float surgeWant = world.SurgeAt(world.minute);
            shownSurge = Mathf.MoveTowards(shownSurge, surgeWant, Time.deltaTime * Mathf.Max(0.6f, Mathf.Abs(surgeWant - shownSurge) * 1.5f));
            float rise = world.seaRise + shownSurge;
            if (Mathf.Abs(rise - shownRise) > 0.01f && seaPlane != null)
            {
                shownRise = rise;
                var p = seaPlane.transform.position; p.y = World.SeaLevel - 0.3f + rise; seaPlane.transform.position = p;
                TerrainMaterial.SetFloat("_SeaLevel", World.SeaLevel + rise);
            }
            float wm = world.Warming;
            if (Mathf.Abs(wm - shownWarm) > 0.02f) { shownWarm = wm; TerrainMaterial.SetFloat("_SnowLine", 330f + Mathf.Max(0f, wm) * 150f); }
        }

        void Update()
        {
            if (sim == null) return;
            UpdateClimate();
            UpdateSkyAndLight();
            UpdateVolcano();
            rebuildTimer -= Time.unscaledDeltaTime;
            if (rebuildTimer <= 0) { RebuildSimNodes(); initialised = true; SyncStructures(); rebuildTimer = 2f; }
            SyncFires();
            FireLife();
            DrawVegetation();
            UpdateFalling();
            UpdateRockfalls();
        }

        public void ShowLightning() { flash = 1f; Strikes++; }
        static WorldView current;
        /// <summary>Rebuild the village dressing now (for the screenshot test).</summary>
        readonly HashSet<int> clearedFields = new HashSet<int>();
        /// <summary>Wild trees, bushes and boulders drawn as scenery are taken away where a field is tilled.</summary>
        public void ClearForField(ResourceNode field)
        {
            if (!clearedFields.Add(field.id)) return;
            decor.RemoveWithin(field.pos.x, field.pos.y, 8.5f);
            ClearGround(field.pos.x, field.pos.y, 7f);
            GrassField.Pave(field.pos.x, field.pos.y, 7f);       // no ferns or tall grass coming up through the crop
            // and the trees standing on it are felled: farmers do not plough round a pine
            foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Tree && Vec2.SqrDist(n.pos, field.pos) < 10f * 10f) n.alive = false;
            simNodes.RemoveWithin(field.pos.x, field.pos.y, 10f);
        }
        /// <summary>Removes scenery (trees, bushes, rocks, grass) from a patch the town builds on.</summary>
        /// <summary>For the visual test: what each part of a building is drawn with.</summary>
        public string DescribeStructure(int id)
        {
            if (!structureObjects.TryGetValue(id, out var go) || go == null) return "none";
            var sb = new System.Text.StringBuilder();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var m = r.sharedMaterial; if (m == null) { sb.Append(r.name + ": null; "); continue; }
                sb.Append($"{r.name}: {m.name} sh={m.shader.name} col={(m.HasProperty(ColorId) ? m.GetColor(ColorId).ToString() : "-")} tex={(m.mainTexture != null ? m.mainTexture.name : "NONE")} kw=[{string.Join(",", m.shaderKeywords)}] q={m.renderQueue} inst={m.enableInstancing}; ");
            }
            return sb.ToString();
        }

        /// <summary>Clears a building plot outright: the trees standing on it are felled in the world too (a school or
        /// works once had two pines growing up through its floor), then the ground cover is cleared.</summary>
        public void ClearPlot(Vec2 c, float r)
        {
            foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Tree && Vec2.SqrDist(n.pos, c) < r * r) n.alive = false;
            simNodes?.RemoveWithin(c.x, c.y, r);
            GrassField.Pave(c.x, c.y, r);
            plots.Add((c, r));
            ClearArea(c, r);
        }

        // Ground cover cleared for fields, roads, squares and buildings. The cover is rebuilt round the camera as it moves,
        // so the clearings are kept here: weeds and ferns once grew back through the market square and the streets.
        const float ClearCell = 6f;
        readonly Dictionary<(int, int), List<Vector3>> groundCleared = new Dictionary<(int, int), List<Vector3>>();
        readonly HashSet<(int, int, int)> groundClearedKeys = new HashSet<(int, int, int)>();
        /// <summary>Where a river runs into the sea: flecks of foam and fresh water drifting out on the sea's surface,
        /// spreading as they go.</summary>
        void RiverMouthFoam(World.River rv, int mouth)
        {
            Vec2 p = rv.path[mouth], prev = rv.path[Mathf.Max(0, mouth - 1)];
            Vec2 dir = (p - prev).Normalized;
            var go = new GameObject("River mouth");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(p.x, World.SeaLevel - 0.26f, p.y);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.9f); m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.92f, 0.95f, 0.96f, 0.42f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(rv.width[mouth] + 3f, 0.01f, 1f);
            sh.randomDirectionAmount = 0.35f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.85f, 0.8f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = SmokeParticleMaterial; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            ps.Simulate(14f, true, false, false); ps.Play();      // already spread out when the world is first seen
            riverMouths.Add(go);
        }
        public readonly List<GameObject> riverMouths = new List<GameObject>();

        /// <summary>No ferns or wild ground cover here (town parks are mown lawns).</summary>
        public void ClearGroundCover(Vec2 c, float r) => ClearGround(c.x, c.y, r);
        void ClearGround(float x, float z, float r)
        {
            ground?.RemoveWithin(x, z, r);
            if (!groundClearedKeys.Add(((int)(x * 2f), (int)(z * 2f), (int)(r * 4f)))) return;
            int x0 = Mathf.FloorToInt((x - r) / ClearCell), x1 = Mathf.FloorToInt((x + r) / ClearCell), z0 = Mathf.FloorToInt((z - r) / ClearCell), z1 = Mathf.FloorToInt((z + r) / ClearCell);
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                {
                    if (!groundCleared.TryGetValue((i, j), out var l)) { l = new List<Vector3>(); groundCleared[(i, j)] = l; }
                    l.Add(new Vector3(x, z, r));
                }
        }
        bool GroundCleared(float x, float z)
        {
            if (groundCleared.Count == 0 || !groundCleared.TryGetValue((Mathf.FloorToInt(x / ClearCell), Mathf.FloorToInt(z / ClearCell)), out var l)) return false;
            foreach (var c in l) if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) < c.z * c.z) return true;
            return false;
        }

        public void ClearArea(Vec2 c, float r) { decor.RemoveWithin(c.x, c.y, r); ClearGround(c.x, c.y, r); }

        /// <summary>Clears roads: trees on them are felled in the world, and no tree, bush or fern is drawn on the
        /// carriageway (city streets once had pines and ferns standing in the middle of them). One pass over the
        /// world's trees for all the segments together.</summary>
        readonly HashSet<(int, int, int, int, int)> clearedSegs = new HashSet<(int, int, int, int, int)>();
        readonly HashSet<(int, int)> clearedLots = new HashSet<(int, int)>();
        public void ClearRoads(List<(Vec2 a, Vec2 b)> segs, float halfWidth)
        {
            // each street is cleared once (a growing city is rebuilt many times over the years)
            segs = segs.FindAll(sg => clearedSegs.Add(((int)sg.a.x, (int)sg.a.y, (int)sg.b.x, (int)sg.b.y, (int)(halfWidth * 2f))));
            if (segs.Count == 0) return;
            const float G = 8f;
            var cells = new HashSet<(int, int)>();
            foreach (var (a, b) in segs)
            {
                float len = Vec2.Dist(a, b);
                for (float d = 0f; d <= len; d += 3f)
                {
                    var p = a + (b - a) * (len > 0.01f ? d / len : 0f);
                    decor.RemoveWithin(p.x, p.y, halfWidth + 1.5f);
                    ClearGround(p.x, p.y, halfWidth);
                    GrassField.Pave(p.x, p.y, halfWidth);
                    simNodes.RemoveWithin(p.x, p.y, halfWidth + 1.5f);
                    cells.Add(((int)(p.x / G), (int)(p.y / G)));
                }
            }
            float r2 = (halfWidth + 1.5f) * (halfWidth + 1.5f);
            foreach (var n in world.nodes)
            {
                if (!n.alive || n.kind != NodeKind.Tree || !cells.Contains(((int)(n.pos.x / G), (int)(n.pos.y / G)))) continue;
                foreach (var (a, b) in segs)
                    if (SegDist2(n.pos, a, b) < r2) { n.alive = false; break; }
            }
        }

        /// <summary>Square building lots (centre, half width): their trees are felled and nothing is drawn growing on them.</summary>
        /// <summary>Takes the decorative trees and bushes off a small spot (AgeLife's scenes), leaving the grass.</summary>
        public void ClearDecor(Vec2 c, float r) { decor.RemoveWithin(c.x, c.y, r); }

        public void ClearLots(List<Vec2> lots, float half)
        {
            lots = lots.FindAll(c => clearedLots.Add(((int)c.x, (int)c.y)));
            if (lots.Count == 0) return;
            const float G = 8f;
            var cells = new HashSet<(int, int)>();
            foreach (var c in lots)
            {
                decor.RemoveWithin(c.x, c.y, half * 1.42f); ClearGround(c.x, c.y, half * 1.3f); simNodes.RemoveWithin(c.x, c.y, half * 1.42f);
                GrassField.Pave(c.x, c.y, half);
                for (float x = c.x - half; x <= c.x + half; x += G) for (float y = c.y - half; y <= c.y + half; y += G) cells.Add(((int)(x / G), (int)(y / G)));
            }
            foreach (var n in world.nodes)
            {
                if (!n.alive || n.kind != NodeKind.Tree || !cells.Contains(((int)(n.pos.x / G), (int)(n.pos.y / G)))) continue;
                foreach (var c in lots) if (Mathf.Abs(n.pos.x - c.x) < half && Mathf.Abs(n.pos.y - c.y) < half) { n.alive = false; break; }
            }
        }

        /// <summary>A planted street tree (a young broadleaf, pruned to a clear trunk) on a pavement.</summary>
        readonly HashSet<(int, int)> streetTrees = new HashSet<(int, int)>();
        readonly List<(Vec2 c, float r)> plots = new List<(Vec2, float)>();
        public void AddStreetTree(Vec2 at, int v)
        {
            foreach (var (c, r) in plots) if (Vec2.SqrDist(c, at) < (r + 3f) * (r + 3f)) return;     // not over a school or the market
            if (!streetTrees.Add((Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y)))) return;     // planted already (the city was rebuilt)
            var a = ArtLibrary.Broadleaf(1 + Mathf.Abs(v) % 3);
            decor.Add(a, Ground(at, 0.3f), (v * 47) % 360, 0.55f + (Mathf.Abs(v) % 5) * 0.04f);
        }

        static float SegDist2(Vec2 p, Vec2 a, Vec2 b)
        {
            var ab = b - a; float l2 = ab.x * ab.x + ab.y * ab.y;
            float t = l2 < 1e-4f ? 0f : Mathf.Clamp01(((p.x - a.x) * ab.x + (p.y - a.y) * ab.y) / l2);
            var q = a + ab * t; return Vec2.SqrDist(p, q);
        }

        readonly HashSet<(int, int)> clearedRoutes = new HashSet<(int, int)>();
        /// <summary>The trodden trade roads between camps and towns are kept clear too.</summary>
        void ClearTradeRoads()
        {
            foreach (var (ia, ib) in sim.TradeRoutes)
            {
                if (ia >= sim.tribes.Count || ib >= sim.tribes.Count || !clearedRoutes.Add((ia, ib))) continue;
                ClearRoads(new List<(Vec2, Vec2)> { (sim.tribes[ia].home, sim.tribes[ib].home) }, 3.5f);
            }
        }
        public void RefreshVillage() { var v = GetComponent<VillageView>(); if (v != null) v.ForceUpdate(); }
        /// <summary>A lightning flash (the thunder sound asks for it).</summary>
        public static void Lightning() { if (current != null) { current.flash = 1f; Strikes++; } }
        /// <summary>Counts flashes, so the sky can draw a bolt for each even when a slow frame swallows the flash.</summary>
        public static int Strikes;
        public static float FlashLevel => current != null ? current.flash : 0f;

        /// <summary>What is being drawn this frame (for the automatic visual test).</summary>
        public string DebugInfo()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"sun {sun.intensity:0.00} {sun.color} ambient sky {RenderSettings.ambientSkyColor} fog {RenderSettings.fogStartDistance:0}-{RenderSettings.fogEndDistance:0}");
            sb.AppendLine($"weather wind {world.wind:0.00} wet {world.wet:0.00} flood {world.flood:0.00} scars {world.scars.Count} scarTex {(scarTex != null)} trample {(trampleTex != null)} globals wet {Shader.GetGlobalFloat("_EvoWet"):0.00} wind {Shader.GetGlobalFloat("_EvoWind"):0.00}");
            int total = 0;
            foreach (var kv in frame)
            {
                if (kv.Value.Count == 0) continue;
                total += kv.Value.Count;
                var a = kv.Key.Item1; var mesh = a.lods[kv.Key.Item2]; var mats = a.materials[kv.Key.Item2];
                string ms = mats == null ? "no mats" : string.Join(",", System.Array.ConvertAll(mats, m => m == null ? "null" : $"{m.shader.name}[{(m.HasProperty("_MainTex") && m.mainTexture != null ? m.mainTexture.name : "no tex")}]"));
                sb.AppendLine($"  draw {a.key} lod{kv.Key.Item2} x{kv.Value.Count} mesh {(mesh != null ? mesh.name + " v" + mesh.vertexCount + " sub" + mesh.subMeshCount + " b" + mesh.bounds.size : "null")} {ms} offset {a.offset.lossyScale} {a.offset.rotation.eulerAngles} first {kv.Value[0].GetColumn(3)}");
            }
            sb.AppendLine($"instances drawn {total}, structures {structureObjects.Count}, fires {fireObjects.Count}");
            return sb.ToString();
        }
    }
}
