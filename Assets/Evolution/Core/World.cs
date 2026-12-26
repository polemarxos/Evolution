using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    public enum Biome : byte { DeepSea, Sea, Beach, Grassland, Forest, Hills, Mountain, Pond }

    public enum NodeKind : byte
    {
        Tree, AppleTree, HazelBush, BerryBush, PoisonBerryBush, Willow, GrassPatch, FiberPlants, Reeds,
        RootPatch, MushroomPatch, ToadstoolPatch, GrainPatch, Field,
        FlintRocks, GraniteRocks, LimestoneRocks, ObsidianRocks, PyriteRocks, CopperRocks, ClayBank, TinRocks, IronRocks,
        Pond, Shore, ShellfishBed, FishShoal, Carcass, Spring
    }

    [Serializable]
    public class ResourceNode
    {
        public int id;
        public NodeKind kind;
        public Item item;          // main thing you get by gathering
        public Item extra;         // second thing (logs from trees with an axe, hide/bone from a carcass)
        public Vec2 pos;
        public float amount, max, regrowPerDay;
        public int extraAmount;
        public bool infinite;      // water
        public bool alive = true;
        public float radius = 1.5f;
        public int plantedByTribe = -1;
        public int expiresDay = -1;

        public bool Has => alive && (infinite || amount >= 1f);
        public bool IsWater => item == Item.FreshWater || item == Item.SeaWater;
    }

    public enum FireKind : byte { Wild, Camp, Kiln }

    [Serializable]
    public class Scar { public Vec2 pos; public float radius; public int day; }

    /// <summary>A boulder that broke loose from a steep slope and rolled down it (path in 2 m steps).</summary>
    public class Rockfall { public readonly List<Vec2> path = new List<Vec2>(); public long minute; public float size; public int serial; }

    [Serializable]
    public class Fire
    {
        public int id;
        public FireKind kind;
        public Vec2 pos;
        public float fuelMinutes;
        public int tribe = -1;
        public bool alive = true;
        public float TempC => kind == FireKind.Kiln ? 1150f : 750f;
    }

    public enum StructureKind : byte { Cave, Hut, Kiln, Longhouse, StoneHouse, Granary, Forge, Mill, Factory, Grave, Painting, Shelter }

    [Serializable]
    public class Structure
    {
        public int id;
        public StructureKind kind;
        public Vec2 pos;
        public int tribe = -1;
        public int capacity;
        public float condition = 1f;
        public float progress = 1f;   // 0-1 while being built
        public string label;          // who lies in a grave, what a painting shows
        public int subject;
        public int year;
        /// <summary>Its people are gone and someone from another band has found what is left.</summary>
        public bool ruinFound;
        public bool IsHome => kind == StructureKind.Cave || kind == StructureKind.Shelter || kind == StructureKind.Hut || kind == StructureKind.Longhouse || kind == StructureKind.StoneHouse;
        public bool Complete => progress >= 1f;
    }

    public enum Species : byte { Deer, Wolf, Fox, Alpaca, Horse, Aurochs, Dog, Bear, Boar, Goat }

    [Serializable]
    public class Animal
    {
        /// <summary>No one near (not a person, not the camera): ticks every third minute with triple steps.</summary>
        [NonSerialized] public bool far;
        public int id;
        public Species species;
        public Vec2 pos, target;
        public float health = 1f;
        [NonSerialized] public Animal followCache; [NonSerialized] public long followMinute = -9999;
        public int herd;
        public bool alive = true;
        public float hunger;      // wolves only
        public int ownerTribe = -1;   // tamed / herded animals
        public int ownerId = -1;      // a dog's person
        public int fleeUntil;     // minute
        public float ageDays;
        /// <summary>What the animal feels (0-1): cold, heat, fear, contentment and its bond with its herd or owner.</summary>
        [NonSerialized] public float cold, heat, fear, calm = 0.6f, bond = 0.5f;
        [NonSerialized] public string mood;
        /// <summary>A hunting wolf creeping up on its prey (slow, low).</summary>
        [NonSerialized] public bool stalking;
        /// <summary>The animal a hunting wolf has picked out; on the final rush it follows it rather than where it stood.</summary>
        [NonSerialized] public Animal prey;
        /// <summary>A herd animal that has just bolted from danger (for the view: the first bounds).</summary>
        [NonSerialized] public int boltedAt = -9999;
        /// <summary>Wolves: when the current rush began, and until when a failed pack rests before hunting again.</summary>
        [NonSerialized] public long rushFrom = -1, restUntil = -1;
    }

    public enum Season { Spring, Summer, Autumn, Winter }

    /// <summary>The land, its resources, weather and wildlife.</summary>
    public class World
    {
        public const int Grid = 512;
        public const float Cell = 8f;
        public const float Size = Grid * Cell;   // 4096 m
        public const float SeaLevel = 20f;
        public const int MinutesPerDay = 1440;
        public const int DaysPerYear = 360;

        public readonly int seed;
        public readonly float[,] height = new float[Grid + 1, Grid + 1];
        public readonly Biome[,] biome = new Biome[Grid, Grid];
        public readonly float[,] moisture = new float[Grid, Grid];

        public readonly List<ResourceNode> nodes = new List<ResourceNode>();
        public readonly Dictionary<int, ResourceNode> nodeById = new Dictionary<int, ResourceNode>();
        public readonly List<ResourceNode> volunteers = new List<ResourceNode>();
        public readonly List<Fire> fires = new List<Fire>();
        public readonly List<Structure> structures = new List<Structure>();
        public readonly List<Animal> animals = new List<Animal>();
        public readonly List<(Vec2 center, float radius)> ponds = new List<(Vec2, float)>();
        /// <summary>Rivers from the mountains to the sea: centre line, width (m) and water surface height at each point.</summary>
        public readonly List<River> rivers = new List<River>();
        /// <summary>Recent rockfalls, for the view to roll the stones (not saved; the boulders stay as ground rock).</summary>
        [NonSerialized] public readonly List<Rockfall> rockfalls = new List<Rockfall>();
        [NonSerialized] public int rockfallSerial;

        /// <summary>Steepness here as rise over run, from the terrain 3 m around.</summary>
        public float SlopeAt(Vec2 p, out Vec2 downhill)
        {
            const float e = 3f;
            float dx = (HeightAt(p + new Vec2(e, 0)) - HeightAt(p - new Vec2(e, 0))) / (2 * e);
            float dy = (HeightAt(p + new Vec2(0, e)) - HeightAt(p - new Vec2(0, e))) / (2 * e);
            var g = new Vec2(-dx, -dy); float m = g.Length;
            downhill = m > 1e-4f ? g * (1f / m) : new Vec2(0, 0);
            return m;
        }

        const float FloodCell = 16f;
        const int FloodCells = (int)(Size / FloodCell);
        [NonSerialized] int[] floodCell;
        /// <summary>For each 16 m cell near a river, the closest river point, so flood checks are cheap.</summary>
        void BuildFloodCells()
        {
            floodCell = new int[FloodCells * FloodCells];
            var bestD = new float[FloodCells * FloodCells];
            for (int i = 0; i < floodCell.Length; i++) { floodCell[i] = -1; bestD[i] = float.MaxValue; }
            for (int r = 0; r < rivers.Count; r++)
                for (int i = 0; i < rivers[r].path.Count; i++)
                {
                    var q = rivers[r].path[i]; int rad = 5;
                    int qx = (int)(q.x / FloodCell), qy = (int)(q.y / FloodCell);
                    for (int y = qy - rad; y <= qy + rad; y++)
                        for (int x = qx - rad; x <= qx + rad; x++)
                        {
                            if (x < 0 || y < 0 || x >= FloodCells || y >= FloodCells) continue;
                            var c = new Vec2((x + 0.5f) * FloodCell, (y + 0.5f) * FloodCell);
                            float d = Vec2.SqrDist(c, q); int idx = y * FloodCells + x;
                            if (d < bestD[idx]) { bestD[idx] = d; floodCell[idx] = (r << 16) | i; }
                        }
                }
        }

        /// <summary>The river's surface level at a point if the point is within the river's channel (half its width plus
        /// three metres, as wide as the water mesh), else NaN. Uses the same 16 m cell lookup as the floods.</summary>
        public float RiverLevelAt(Vec2 p)
        {
            if (floodCell == null) BuildFloodCells();
            int cx = (int)(p.x / FloodCell), cy = (int)(p.y / FloodCell);
            if (cx < 0 || cy < 0 || cx >= FloodCells || cy >= FloodCells) return float.NaN;
            int code = floodCell[cy * FloodCells + cx];
            if (code < 0) return float.NaN;
            var rvc = rivers[code >> 16]; int pi = code & 0xFFFF;
            float best = float.MaxValue, lvl = 0f, w = 0f;
            for (int i = Math.Max(0, pi - 4); i < Math.Min(rvc.path.Count, pi + 5); i++)
            {
                float d = Vec2.SqrDist(rvc.path[i], p);
                if (d < best) { best = d; lvl = rvc.level[i]; w = rvc.width[i]; }
            }
            if (best == float.MaxValue || best > (w * 0.5f + 3f) * (w * 0.5f + 3f)) return float.NaN;      // as wide as the river's water mesh
            return lvl;
        }

        /// <summary>How deep the flood water stands here (m), 0 when dry. The river rises up to ~2 m and spreads over low ground beside it.</summary>
        public float FloodDepthAt(Vec2 p)
        {
            if (flood < 0.05f) return 0f;
            if (floodCell == null) BuildFloodCells();
            int cx = (int)(p.x / FloodCell), cy = (int)(p.y / FloodCell);
            if (cx < 0 || cy < 0 || cx >= FloodCells || cy >= FloodCells) return 0f;
            int code = floodCell[cy * FloodCells + cx];
            if (code < 0) return 0f;
            var rvc = rivers[code >> 16]; int pi = code & 0xFFFF;
            float best = float.MaxValue, lvl = 0f, w = 0f;
            for (int i = Math.Max(0, pi - 4); i < Math.Min(rvc.path.Count, pi + 5); i++)
            {
                float d = Vec2.SqrDist(rvc.path[i], p);
                if (d < best) { best = d; lvl = rvc.level[i]; w = rvc.width[i]; }
            }
            if (best == float.MaxValue) return 0f;
            float reach = w * 0.5f + 3f + flood * 12f;
            if (best > reach * reach) return 0f;
            float surface = lvl + flood * 3.2f;
            return Math.Max(0f, surface - HeightAt(p));
        }
        public class River { public readonly List<Vec2> path = new List<Vec2>(); public readonly List<float> width = new List<float>(), level = new List<float>(); public bool still; }

        /// <summary>Bends cut through by great floods (saved, v14: replayed on the land made from the seed): river, from, to.</summary>
        public readonly List<(int river, int from, int to)> riverCuts = new List<(int, int, int)>();
        /// <summary>Where the land last changed (for the view to rebuild it) and how many times.</summary>
        [NonSerialized] public int landVersion; [NonSerialized] public Vec2 landChangeMin, landChangeMax, lastCut;

        /// <summary>A great flood cuts through the neck of a loop of the river: a straight new channel, and the old loop
        /// left behind as a still, curved lake. Returns false if the river has no loop tight enough.</summary>
        public bool CutMeander(int r, Rng rng, float maxRatio = 0.72f)
        {
            if (r < 0 || r >= rivers.Count || rivers[r].still) return false;
            var rv = rivers[r]; int n = rv.path.Count;
            int bi = -1, bj = -1; float bestRatio = maxRatio;
            for (int i = n / 6; i < n * 5 / 6; i += 1)
                for (int j = i + 8; j < Math.Min(n - 5, i + 70); j += 2)
                {
                    float chord = Vec2.Dist(rv.path[i], rv.path[j]);
                    if (chord > 180f || chord < 20f) continue;
                    float arc = 0f; for (int k = i; k < j; k++) arc += Vec2.Dist(rv.path[k], rv.path[k + 1]);
                    float ratio = chord / arc;
                    if (ratio < bestRatio) { bestRatio = ratio; bi = i; bj = j; }
                }
            if (bi < 0) return false;
            ApplyCut(r, bi, bj);
            riverCuts.Add((r, bi, bj));
            return true;
        }

        void ApplyCut(int r, int i, int j)
        {
            var rv = rivers[r];
            Vec2 a = rv.path[i], b = rv.path[j];
            // the old loop becomes still water at the level of its lowest point
            var loop = new River { still = true };
            float still = float.MaxValue; for (int k = i; k <= j; k++) still = Math.Min(still, rv.level[k]);
            for (int k = i; k <= j; k++) { loop.path.Add(rv.path[k]); loop.width.Add(rv.width[k] * 0.85f); loop.level.Add(still); }
            // the new straight channel
            var np = new List<Vec2>(); var nw = new List<float>(); var nl = new List<float>();
            for (int k = 0; k <= i; k++) { np.Add(rv.path[k]); nw.Add(rv.width[k]); nl.Add(rv.level[k]); }
            float len = Vec2.Dist(a, b); int steps = Math.Max(2, (int)(len / 8f));
            for (int s = 1; s < steps; s++)
            {
                float t = s / (float)steps;
                np.Add(a + (b - a) * t); nw.Add(MathUtil.Lerp(rv.width[i], rv.width[j], t)); nl.Add(MathUtil.Lerp(rv.level[i], rv.level[j], t));
            }
            for (int k = j; k < rv.path.Count; k++) { np.Add(rv.path[k]); nw.Add(rv.width[k]); nl.Add(rv.level[k]); }
            rv.path.Clear(); rv.path.AddRange(np); rv.width.Clear(); rv.width.AddRange(nw); rv.level.Clear(); rv.level.AddRange(nl);
            rivers.Add(loop);
            // carve the new channel into the land
            Vec2 lo = new Vec2(Math.Min(a.x, b.x), Math.Min(a.y, b.y)), hi = new Vec2(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
            for (int s = i; s <= i + steps; s++)
            {
                var p = rv.path[s]; float w = rv.width[s], bedH = rv.level[s] - 1.4f;
                int cx = (int)(p.x / Cell), cy = (int)(p.y / Cell), rad = (int)((w * 0.5f + 24f) / Cell) + 1;
                for (int x = cx - rad; x <= cx + rad; x++)
                    for (int y = cy - rad; y <= cy + rad; y++)
                    {
                        if (x < 0 || y < 0 || x > Grid || y > Grid) continue;
                        float d = Vec2.Dist(new Vec2(x * Cell, y * Cell), p);
                        float edge = d - w * 0.5f;
                        float target = edge <= 0 ? bedH : bedH + 1.4f + edge * 0.35f + edge * edge * 0.012f;
                        if (target < height[x, y]) height[x, y] = target;
                        if (edge < -1f && x < Grid && y < Grid) riverMask[x, y] = true;
                    }
                foreach (var nd in nodes) if (nd.alive && nd.kind != NodeKind.Field && Vec2.SqrDist(nd.pos, p) < (w * 0.5f + 3f) * (w * 0.5f + 3f)) nd.alive = false;
            }
            floodCell = null;
            landChangeMin = lo - new Vec2(60f, 60f); landChangeMax = hi + new Vec2(60f, 60f);
            lastCut = (a + b) * 0.5f;
            landVersion++;
        }

        /// <summary>After a load: cut again the bends that were cut in this history.</summary>
        public void ReplayCuts(List<(int river, int from, int to)> cuts)
        {
            riverCuts.Clear();
            foreach (var c in cuts) { if (c.river < rivers.Count && c.to < rivers[c.river].path.Count) { ApplyCut(c.river, c.from, c.to); riverCuts.Add(c); } }
        }
        readonly bool[,] riverMask = new bool[Grid, Grid];

        // Spatial hash for nodes (128 m buckets)
        const float Bucket = 128f;
        const int Buckets = (int)(Size / Bucket);
        readonly List<ResourceNode>[,] nodeGrid = new List<ResourceNode>[Buckets, Buckets];

        public long minute;            // game minutes since start
        public bool raining, storm;
        /// <summary>Wind strength 0-1 and the direction it blows towards (radians).</summary>
        public float wind = 0.25f, windDir = 1f;
        /// <summary>How wet the ground is, 0-1: rain soaks it, sun and warmth dry it.</summary>
        public float wet;
        /// <summary>How far the rivers have risen over their banks after long heavy rain, 0-1 (about 3 m at 1).</summary>
        public float flood;
        /// <summary>Floods so far (saved, v13: the river mouths grow new land) and the day the last one went down.</summary>
        public int floodCount; [NonSerialized] public int lastFloodDay = -999;
        /// <summary>Rain water still running off the hills into the rivers (hours of rain, fading).</summary>
        public float runoff;
        /// <summary>A bank of fog rolling in from the sea on still mornings (0-1), and how many more hours it lies.</summary>
        [NonSerialized] public float fog, fogHours;
        /// <summary>Land burned by wildfire; it turns green again over a few years.</summary>
        public readonly List<Scar> scars = new List<Scar>();
        /// <summary>Foot traffic on a 4 m grid: where people walk often, a path is worn into the ground.</summary>
        public const int TrampleGrid = 1024;
        public readonly byte[] trample = new byte[TrampleGrid * TrampleGrid];
        public void Tread(Vec2 p)
        {
            int x = (int)(p.x / (Size / TrampleGrid)), y = (int)(p.y / (Size / TrampleGrid));
            if (x < 0 || y < 0 || x >= TrampleGrid || y >= TrampleGrid) return;
            int i = y * TrampleGrid + x;
            if (trample[i] < 255) trample[i]++;
        }
        public int trampleVersion;
        /// <summary>Grass grows back on paths nobody uses any more.</summary>
        public void RegrowPaths()
        {
            for (int i = 0; i < trample.Length; i++) if (trample[i] > 0) trample[i] = (byte)(trample[i] * 31 / 32);
            trampleVersion++;
        }
        public void Scorch(Vec2 p, float radius)
        {
            foreach (var s in scars)
                if (Vec2.Dist(s.pos, p) < s.radius + radius * 0.5f && Day - s.day < 200)
                {
                    float d = Vec2.Dist(s.pos, p) + radius;
                    if (d > s.radius) { s.pos = s.pos + (p - s.pos) * (0.5f * (d - s.radius) / Math.Max(d, 0.01f)); s.radius = Math.Min(160f, (s.radius + d) * 0.5f + 2f); }
                    s.day = Day;
                    return;
                }
            scars.Add(new Scar { pos = p, radius = radius, day = Day });
            if (scars.Count > 16) scars.RemoveAt(0);
        }
        public float snow;             // 0-1 snow lying on the ground
        public float pondIce;          // 0-1 ice on the ponds
        public float yearTempOffset;   // a cold or warm year
        public bool drought;
        /// <summary>Round seven: a hurricane, heatwave or blizzard coming or under way (not saved: they pass in days), and
        /// how many days the drought has lasted (the rivers shrink after 45).</summary>
        [NonSerialized] public long hurricaneAt, hurricaneUntil, heatAt, heatUntil, blizzardAt, blizzardUntil; [NonSerialized] public string hurricaneName;
        [NonSerialized] public int droughtDays, lastStormDay = -999;
        /// <summary>What anyone has seen of the world (Simulation.Reveal), saved from v15; bumped on every change for the map.</summary>
        public bool[,] seen = new bool[Simulation.SeenN, Simulation.SeenN]; [NonSerialized] public int seenVersion;
        /// <summary>Extra carbon in the air from burning (ppm above the old sky's 280).</summary>
        public float carbon;
        /// <summary>How far the sea has risen since the engines began (metres): warm water swells and ice on land melts.</summary>
        public float seaRise;
        /// <summary>Degrees warmer than before the engines, from the carbon (about 3 degrees per doubling).</summary>
        public float Warming => 3f * (float)Math.Log((280f + carbon) / 280f, 2.0);
        public float ash;              // volcanic ash in the sky (0-1)
        public int volcanoDay = -1;
        /// <summary>An earthquake: the minute it strikes (-1 none pending), where, how hard (0.4-1). Not saved: a quake
        /// in the air when the game is saved simply never comes.</summary>
        [NonSerialized] public long quakeAt = -1; [NonSerialized] public Vec2 quakeCentre; [NonSerialized] public float quakeMag;
        /// <summary>The last quake that struck (for the view: the shaking, the rumble).</summary>
        [NonSerialized] public long quakeStruck = -1;
        /// <summary>Sky wonders (not saved): a comet hanging in the night sky between two days, in a direction; a solar
        /// eclipse at a minute (darkest then, the dimming lasting forty minutes either side); a lunar eclipse at a minute
        /// (the full moon red for an hour either side).</summary>
        [NonSerialized] public int cometFrom = -1, cometTo = -1; [NonSerialized] public float cometAz, cometEl, cometTail;
        [NonSerialized] public long solarAt = -1, lunarAt = -1;
        public float MoonPhase => (float)((minute / (double)MinutesPerDay) % 29.53 / 29.53);
        /// <summary>How much of the sun the moon covers now (0-1; 1 only for the few minutes of totality).</summary>
        public float SolarNow(double m)
        {
            if (solarAt < 0) return 0f; double t = Math.Abs(m - solarAt);
            return t > 40 ? 0f : t < 3 ? 1f : (float)(1 - (t - 3) / 37) * 0.92f;
        }
        /// <summary>How red the moon is now (0-1).</summary>
        public float LunarNow(double m)
        {
            if (lunarAt < 0) return 0f; double t = Math.Abs(m - lunarAt);
            return t > 90 ? 0f : t < 45 ? 1f : (float)(1 - (t - 45) / 45);
        }
        public bool CometNow => cometFrom >= 0 && Day >= cometFrom && Day <= cometTo;
        /// <summary>A tsunami after a strong quake: the minute the sea starts to draw back, and the wave's height in metres.</summary>
        [NonSerialized] public long surgeStart = -1; [NonSerialized] public float surgePeak;
        /// <summary>Where and when the last wave came ashore (for the view: the wrack it left along the shore).</summary>
        [NonSerialized] public Vec2 lastWave; [NonSerialized] public int lastWaveDay = -1; [NonSerialized] public float lastWavePeak;
        /// <summary>The sea's height above or below its level now because of a tsunami: first it draws back for ten minutes,
        /// then the wave runs in over ten more, stands, and drains away over an hour.</summary>
        public float SurgeAt(long minute)
        {
            if (surgeStart < 0) return 0f;
            float t = minute - surgeStart;
            if (t < 0f || t > 100f) return 0f;
            if (t < 10f) return -2.5f * (float)Math.Sin(t / 10f * Math.PI * 0.5f);
            if (t < 20f) { float k = (t - 10f) / 10f; return -2.5f + (surgePeak + 2.5f) * k * k * (3f - 2f * k); }
            if (t < 30f) return surgePeak;
            return surgePeak * (float)Math.Pow(1f - (t - 30f) / 70f, 1.5f);
        }
        public Vec2 volcano;
        public readonly List<(Vec2 center, float radius)> islets = new List<(Vec2, float)>();
        public float rainHours;
        public Vec2 caveEntrance;
        /// <summary>Direction from the cave mouth into the hill (the shelter's back wall is that way).</summary>
        public Vec2 caveDir = new Vec2(0, 1);
        /// <summary>A spot inside the rock shelter: across (-1..1 of its width) and depth (0 mouth .. 1 back wall).</summary>
        public Vec2 CaveSpot(float across, float depth)
        {
            Vec2 side = new Vec2(caveDir.y, -caveDir.x);
            return caveEntrance + caveDir * (0.8f + depth * 5.6f) + side * (across * 3.0f * (1f - depth * 0.35f));
        }
        /// <summary>True if a point is inside the shelter.</summary>
        public bool InCave(Vec2 p)
        {
            Vec2 d = p - (caveEntrance + caveDir * 3.5f);
            Vec2 side = new Vec2(caveDir.y, -caveDir.x);
            float u = Vec2.Dot(d, side) / 4.2f, v = Vec2.Dot(d, caveDir) / 4.5f;
            return u * u + v * v < 1f && Vec2.Dot(p - caveEntrance, caveDir) > -0.5f;
        }
        public Structure cave;

        int nextId = 1;
        public int NewId() => nextId++;
        public int PeekNextId() => nextId;
        public void SetNextId(int id) => nextId = id;

        /// <summary>Used when loading a save: swap in the saved plants, rocks and carcasses.</summary>
        public void ReplaceNodes(List<ResourceNode> saved)
        {
            nodes.Clear(); nodeById.Clear(); volunteers.Clear();
            for (int x = 0; x < Buckets; x++) for (int y = 0; y < Buckets; y++) nodeGrid[x, y].Clear();
            foreach (var n in saved)
            {
                nodes.Add(n); nodeById[n.id] = n; BucketOf(n.pos).Add(n);
                if (n.plantedByTribe == -2) volunteers.Add(n);
            }
        }
        readonly Rng rng;

        public int Day => (int)(minute / MinutesPerDay);
        public int Year => Day / DaysPerYear + 1;
        public int DayOfYear => Day % DaysPerYear;
        public float HourOfDay => (minute % MinutesPerDay) / 60f;
        public Season Season => (Season)(DayOfYear / 90);
        public bool IsNight => HourOfDay < 6f || HourOfDay >= 20.5f;
        public bool IsDark => HourOfDay < 5.5f || HourOfDay >= 21f;

        public readonly float predators;
        public float baseTempOffset;

        /// <summary>Which version of the island generator made this world (2: two far islands more, springs and rock shelters).</summary>
        public readonly int gen;

        public World(int seed, float predators = 1f, int gen = 2)
        {
            this.seed = seed;
            this.predators = predators;
            this.gen = gen;
            rng = new Rng(seed * 31 + 7);
            for (int x = 0; x < Buckets; x++)
                for (int y = 0; y < Buckets; y++)
                    nodeGrid[x, y] = new List<ResourceNode>();
            Generate();
        }

        // ---------------------------------------------------------------- terrain

        void Generate()
        {
            var hn = new Noise(seed);
            var mn = new Noise(seed + 101);
            var rn = new Noise(seed + 202);
            Vec2 c = new Vec2(Size / 2, Size / 2);

            for (int x = 0; x <= Grid; x++)
                for (int y = 0; y <= Grid; y++)
                {
                    float wx = x * Cell, wy = y * Cell;
                    float d = Vec2.Dist(new Vec2(wx, wy), c) / (Size * 0.5f);
                    float coastWobble = (hn.Fbm(wx / 900f + 50, wy / 900f + 50, 3) - 0.5f) * 0.35f;
                    float island = MathUtil.Clamp01(1f - (float)Math.Pow(MathUtil.Clamp01((d + coastWobble - 0.32f) / 0.45f), 1.6));
                    float n = hn.Fbm(wx / 1400f, wy / 1400f, 5);
                    // Domain-warped ridges give real mountain chains with valleys between them.
                    float warpX = (hn.Fbm(wx / 1600f + 9, wy / 1600f, 3) - 0.5f) * 500f, warpY = (hn.Fbm(wx / 1600f, wy / 1600f + 9, 3) - 0.5f) * 500f;
                    float ridge = 1f - Math.Abs(rn.Fbm((wx + warpX) / 1000f, (wy + warpY) / 1000f, 5) * 2f - 1f);
                    float mountainMask = Math.Max(MathUtil.Clamp01((mn.Fbm(wx / 2600f + 3, wy / 2600f + 3, 2) - 0.36f) * 2.6f), MathUtil.Clamp01(0.8f - d * 1.6f));
                    float detail = (hn.Fbm(wx / 90f, wy / 90f, 3) - 0.5f) * 6f;
                    float h = island * (30f + n * 110f + (float)Math.Pow(ridge, 2.4) * 330f * mountainMask * island + detail) - 18f;
                    height[x, y] = h;
                }

            // Small islands out at sea, only reachable by boat.
            for (int k = 0; k < 3; k++)
            {
                float ang = (seed * 0.37f + k * 2.1f) % 6.2831853f;
                Vec2 ic = c + new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang)) * (Size * 0.445f);
                float ir = 150f + k * 40f;
                islets.Add((ic, ir));
                int cx0 = (int)(ic.x / Cell), cy0 = (int)(ic.y / Cell), rr = (int)(ir * 1.6f / Cell);
                for (int x = Math.Max(0, cx0 - rr); x <= Math.Min(Grid, cx0 + rr); x++)
                    for (int y = Math.Max(0, cy0 - rr); y <= Math.Min(Grid, cy0 + rr); y++)
                    {
                        float dd = Vec2.Dist(new Vec2(x * Cell, y * Cell), ic) / ir;
                        if (dd > 1.6f) continue;
                        float bump = (float)Math.Exp(-dd * dd * 1.8f) * (60f + k * 15f) + (hn.Fbm(x * 0.15f, y * 0.15f, 3) - 0.5f) * 10f - 22f;
                        if (bump > height[x, y]) height[x, y] = bump;
                    }
            }

            // Two larger far islands, a long voyage away (worlds made since the 29 Nov update)
            if (gen >= 2)
                for (int k = 0; k < 2; k++)
                {
                    float ang = (seed * 0.37f + 1.05f + k * 3.14159f) % 6.2831853f;
                    Vec2 ic = c + new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang)) * (Size * 0.43f);
                    float ir = 260f + k * 50f;
                    bool clash = false;
                    foreach (var o in islets) if (Vec2.Dist(o.center, ic) < o.radius + ir + 150f) clash = true;
                    if (clash) continue;
                    islets.Add((ic, ir));
                    int cx0 = (int)(ic.x / Cell), cy0 = (int)(ic.y / Cell), rr = (int)(ir * 1.6f / Cell);
                    for (int x = Math.Max(0, cx0 - rr); x <= Math.Min(Grid, cx0 + rr); x++)
                        for (int y = Math.Max(0, cy0 - rr); y <= Math.Min(Grid, cy0 + rr); y++)
                        {
                            float dd = Vec2.Dist(new Vec2(x * Cell, y * Cell), ic) / ir;
                            if (dd > 1.6f) continue;
                            float bump = (float)Math.Exp(-dd * dd * 1.6f) * (90f + k * 20f) + (hn.Fbm(x * 0.12f + 40, y * 0.12f, 3) - 0.5f) * 14f - 22f;
                            if (bump > height[x, y]) height[x, y] = bump;
                        }
                }

            // Fresh-water ponds in low inland hollows
            int pondTries = 0;
            while (ponds.Count < 6 && pondTries++ < 4000)
            {
                Vec2 p = new Vec2(rng.Range(400f, Size - 400f), rng.Range(400f, Size - 400f));
                float h = HeightAt(p);
                if (h < SeaLevel + 8 || h > 110) continue;
                bool far = true;
                foreach (var q in ponds) if (Vec2.Dist(q.center, p) < 600) far = false;
                if (!far) continue;
                float r = rng.Range(28f, 60f);
                ponds.Add((p, r));
                CarvePond(p, r);
            }

            CarveRivers();

            for (int x = 0; x < Grid; x++)
                for (int y = 0; y < Grid; y++)
                {
                    float wx = (x + 0.5f) * Cell, wy = (y + 0.5f) * Cell;
                    float h = HeightAt(new Vec2(wx, wy));
                    float m = mn.Fbm(wx / 700f, wy / 700f, 4);
                    moisture[x, y] = m;
                    biome[x, y] = Classify(new Vec2(wx, wy), h, m);
                }

            // The highest peak can wake as a volcano.
            float top = float.MinValue;
            for (int x = 0; x <= Grid; x += 4) for (int y = 0; y <= Grid; y += 4) if (height[x, y] > top) { top = height[x, y]; volcano = new Vec2(x * Cell, y * Cell); }
            PlaceCave();
            PopulateNodes();
            if (gen >= 2) PlaceSpringsAndShelters();
            SpawnAnimals();
        }

        /// <summary>
        /// Two or three rivers: each starts at a spring high in the hills and runs downhill the way water would (always to
        /// the lowest neighbour; where a hollow would trap it, it cuts through), widening as it goes, until it reaches the sea.
        /// The channel is carved into the land and its cells become fresh water.
        /// </summary>
        void CarveRivers()
        {
            var rr = new Rng(seed * 13 + 5);
            int want = 2 + (seed % 2);
            for (int attempt = 0; attempt < 400 && rivers.Count < want; attempt++)
            {
                Vec2 src = new Vec2(rr.Range(600f, Size - 600f), rr.Range(600f, Size - 600f));
                float h0 = HeightAt(src);
                if (h0 < 120f || h0 > 260f) continue;
                bool far = true;
                foreach (var o in rivers) if (Vec2.Dist(o.path[0], src) < 1100f) far = false;
                foreach (var pd in ponds) if (Vec2.Dist(pd.center, src) < 300f) far = false;
                if (!far) continue;
                // trace downhill on the height grid, 2 cells per step
                var pts = new List<Vec2> { src };
                Vec2 cur = src, heading = new Vec2(0, 0);
                bool reachedSea = false;
                for (int step = 0; step < 900; step++)
                {
                    float hc = HeightAt(cur);
                    if (hc < SeaLevel - 1.5f) { reachedSea = true; break; }
                    Vec2 best = cur; float bestH = float.MaxValue;
                    for (int a = 0; a < 16; a++)
                    {
                        float ang = a / 16f * 6.2831853f;
                        Vec2 d = new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang));
                        Vec2 q = cur + d * 16f;
                        if (q.x < 10 || q.y < 10 || q.x > Size - 10 || q.y > Size - 10) continue;
                        float hq = HeightAt(q) - (heading.Length > 0 ? Vec2.Dot(d, heading) * 0.6f : 0f);   // keep some momentum
                        bool back = false;
                        for (int k = Math.Max(0, pts.Count - 12); k < pts.Count - 1; k++) if (Vec2.Dist(pts[k], q) < 12f) back = true;
                        if (back) continue;
                        if (hq < bestH) { bestH = hq; best = q; }
                    }
                    if (best.x == cur.x && best.y == cur.y) break;
                    heading = (best - cur).Normalized;
                    cur = best;
                    pts.Add(cur);
                }
                if (!reachedSea || pts.Count < 40) continue;
                var river = new River();
                // smooth the line
                for (int i = 0; i < pts.Count; i++)
                {
                    Vec2 a = pts[Math.Max(0, i - 2)], b = pts[i], c2 = pts[Math.Min(pts.Count - 1, i + 2)];
                    river.path.Add(new Vec2((a.x + b.x * 2 + c2.x) / 4f, (a.y + b.y * 2 + c2.y) / 4f));
                }
                // bed falls steadily to the sea
                float bed = HeightAt(river.path[0]) - 1.5f;
                for (int i = 0; i < river.path.Count; i++)
                {
                    float t = i / (float)(river.path.Count - 1);
                    float w = MathUtil.Lerp(9f, 26f, (float)Math.Sqrt(t));
                    float ground = HeightAt(river.path[i]);
                    bed = Math.Min(bed - 0.02f, ground - 1.6f - t * 1.2f);
                    river.width.Add(w);
                    river.level.Add(Math.Max(bed + 1.2f + t * 0.6f, SeaLevel - 0.25f));
                }
                // carve the channel: flat bed in the middle, banks sloping up over a few cells
                for (int i = 0; i < river.path.Count; i++)
                {
                    Vec2 p = river.path[i];
                    float w = river.width[i], bedH = river.level[i] - 1.4f;
                    int cx = (int)(p.x / Cell), cy = (int)(p.y / Cell), rad = (int)((w * 0.5f + 24f) / Cell) + 1;
                    for (int x = cx - rad; x <= cx + rad; x++)
                        for (int y = cy - rad; y <= cy + rad; y++)
                        {
                            if (x < 0 || y < 0 || x > Grid || y > Grid) continue;
                            float d = Vec2.Dist(new Vec2(x * Cell, y * Cell), p);
                            float edge = d - w * 0.5f;
                            float target = edge <= 0 ? bedH : bedH + 1.4f + edge * 0.35f + edge * edge * 0.012f;
                            if (target < height[x, y]) height[x, y] = target;
                            if (edge < -1f && x < Grid && y < Grid) riverMask[x, y] = true;
                        }
                }
                rivers.Add(river);
            }
        }

        void CarvePond(Vec2 p, float r)
        {
            float bottom = HeightAt(p) - 4f;
            int cx = (int)(p.x / Cell), cy = (int)(p.y / Cell);
            int rad = (int)(r * 2.2f / Cell) + 2;
            for (int x = cx - rad; x <= cx + rad; x++)
                for (int y = cy - rad; y <= cy + rad; y++)
                {
                    if (x < 0 || y < 0 || x > Grid || y > Grid) continue;
                    float d = Vec2.Dist(new Vec2(x * Cell, y * Cell), p);
                    float t = MathUtil.Clamp01(d / (r * 2.2f));
                    float target = MathUtil.Lerp(bottom, height[x, y], t * t);
                    if (target < height[x, y]) height[x, y] = target;
                }
            // From island 3 on: a lip all round. On a slope the downhill rim was lower than the pond's own bed, so the
            // water (set just under the lowest rim) lay below the ground: a "pond" nobody could see, that animals and
            // people still drank from. The lip holds the water in, and the pond shows.
            if (gen < 3) return;
            float lip = bottom + 3.4f;
            for (int x = cx - rad; x <= cx + rad; x++)
                for (int y = cy - rad; y <= cy + rad; y++)
                {
                    if (x < 0 || y < 0 || x > Grid || y > Grid) continue;
                    float d = Vec2.Dist(new Vec2(x * Cell, y * Cell), p);
                    if (d < r * 0.75f || d > r * 1.6f) continue;
                    // a gentle shelving bank: up from under the water at 0.75 r, past the waterline near r, to the lip at 1.2 r
                    // (a steep rise right at the edge read as a cliff round a reservoir), then easing out into the land
                    float want;
                    if (d < r * 1.2f) { float u = (d - r * 0.75f) / (r * 0.45f); want = MathUtil.Lerp(lip - 1.6f, lip, u * (2f - u)); }
                    else { float k = MathUtil.Clamp01((d - r * 1.2f) / (r * 0.4f)); want = MathUtil.Lerp(lip, height[x, y], k * k * (3f - 2f * k)); }
                    if (want > height[x, y]) height[x, y] = want;
                }
        }

        Biome Classify(Vec2 p, float h, float m)
        {
            int rx = (int)(p.x / Cell), ry = (int)(p.y / Cell);
            if (rx >= 0 && ry >= 0 && rx < Grid && ry < Grid && riverMask[rx, ry] && h > SeaLevel - 1f) return Biome.Pond;   // river water is fresh
            foreach (var pd in ponds) if (Vec2.Dist(pd.center, p) < pd.radius) return Biome.Pond;
            if (h < SeaLevel - 12) return Biome.DeepSea;
            if (h < SeaLevel) return Biome.Sea;
            if (h < SeaLevel + 3.5f) return Biome.Beach;
            if (h > 250) return Biome.Mountain;
            if (h > 155) return Biome.Hills;
            if (m > 0.5f) return Biome.Forest;
            return Biome.Grassland;
        }

        public float HeightAt(Vec2 p)
        {
            float gx = MathUtil.Clamp(p.x / Cell, 0, Grid - 0.001f), gy = MathUtil.Clamp(p.y / Cell, 0, Grid - 0.001f);
            if (float.IsNaN(gx)) gx = 0f; if (float.IsNaN(gy)) gy = 0f;      // a broken position (NaN) must not take the whole frame down
            int x = (int)gx, y = (int)gy;
            float fx = gx - x, fy = gy - y;
            float a = height[x, y], b = height[x + 1, y], c = height[x, y + 1], d = height[x + 1, y + 1];
            return MathUtil.Lerp(MathUtil.Lerp(a, b, fx), MathUtil.Lerp(c, d, fx), fy);
        }

        /// <summary>
        /// Tobler's hiking function: walking speed on a slope relative to flat ground (fastest slightly downhill,
        /// much slower up steep hills or down very steep ones). dir must be a unit vector.
        /// </summary>
        public float WalkFactor(Vec2 at, Vec2 dir)
        {
            float slope = (HeightAt(at + dir * 4f) - HeightAt(at - dir * 4f)) / 8f;
            float f = (float)(Math.Exp(-3.5 * Math.Abs(slope + 0.05)) / Math.Exp(-3.5 * 0.05));
            return Math.Max(0.3f, Math.Min(1.15f, f));
        }

        public Biome BiomeAt(Vec2 p)
        {
            float fx = MathUtil.Clamp(p.x / Cell, 0, Grid - 1), fy = MathUtil.Clamp(p.y / Cell, 0, Grid - 1);
            if (float.IsNaN(fx)) fx = 0f; if (float.IsNaN(fy)) fy = 0f;
            return biome[(int)fx, (int)fy];
        }

        public bool IsWaterAt(Vec2 p) { var b = BiomeAt(p); return b == Biome.Sea || b == Biome.DeepSea || b == Biome.Pond; }
        public bool IsWalkable(Vec2 p) { var b = BiomeAt(p); return b != Biome.DeepSea && b != Biome.Sea && b != Biome.Pond && p.x > 0 && p.y > 0 && p.x < Size && p.y < Size; }

        void PlaceCave()
        {
            // A rocky hillside near fresh water and woods.
            Vec2 best = new Vec2(Size / 2, Size / 2);
            float bestScore = float.MinValue;
            for (int i = 0; i < 6000; i++)
            {
                Vec2 p = new Vec2(rng.Range(500f, Size - 500f), rng.Range(500f, Size - 500f));
                float h = HeightAt(p);
                if (h < 70 || h > 170 || !IsWalkable(p)) continue;
                float pondD = float.MaxValue;
                foreach (var pd in ponds) pondD = Math.Min(pondD, Vec2.Dist(pd.center, p) - pd.radius);
                if (pondD < 60) continue;
                float slope = Math.Abs(HeightAt(p + new Vec2(20, 0)) - HeightAt(p - new Vec2(20, 0))) + Math.Abs(HeightAt(p + new Vec2(0, 20)) - HeightAt(p - new Vec2(0, 20)));
                int forest = 0;
                for (int k = 0; k < 16; k++) if (BiomeAt(p + rng.InCircle(300)) == Biome.Forest) forest++;
                float score = -pondD * 0.02f + slope * 0.4f + forest * 0.6f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            caveEntrance = best;
            {
                float gx = HeightAt(best + new Vec2(8, 0)) - HeightAt(best - new Vec2(8, 0)), gy = HeightAt(best + new Vec2(0, 8)) - HeightAt(best - new Vec2(0, 8));
                var up = new Vec2(gx, gy);
                caveDir = up.Length > 0.01f ? up.Normalized : new Vec2(0, 1);
            }
            // A rock shelter has a level floor: shape a terrace into the hillside (the back of the shelter is cut into the slope).
            float floor = HeightAt(best);
            int cx = (int)(best.x / Cell), cy = (int)(best.y / Cell);
            for (int gx = cx - 5; gx <= cx + 5; gx++)
                for (int gy = cy - 5; gy <= cy + 5; gy++)
                {
                    if (gx < 0 || gy < 0 || gx > Grid || gy > Grid) continue;
                    float d = Vec2.Dist(new Vec2(gx * Cell, gy * Cell), best);
                    float w = d < 14f ? 1f : d > 34f ? 0f : 1f - (d - 14f) / 20f;
                    w = w * w * (3f - 2f * w);
                    height[gx, gy] = height[gx, gy] + (floor - height[gx, gy]) * w;
                }
            cave = new Structure { id = NewId(), kind = StructureKind.Cave, pos = best, capacity = 12, tribe = 0 };
            structures.Add(cave);
        }

        // ---------------------------------------------------------------- resources

        public ResourceNode AddNode(NodeKind kind, Item item, Vec2 pos, float max, float regrowPerDay, Item extra = Item.None, int extraAmount = 0)
        {
            var n = new ResourceNode { id = NewId(), kind = kind, item = item, pos = pos, max = max, amount = max, regrowPerDay = regrowPerDay, extra = extra, extraAmount = extraAmount };
            nodes.Add(n);
            nodeById[n.id] = n;
            BucketOf(pos).Add(n);
            return n;
        }

        List<ResourceNode> BucketOf(Vec2 p)
        {
            int bx = (int)MathUtil.Clamp(p.x / Bucket, 0, Buckets - 1), by = (int)MathUtil.Clamp(p.y / Bucket, 0, Buckets - 1);
            return nodeGrid[bx, by];
        }

        /// <summary>The nearest live node within a radius that passes a test, without allocating (hot path of every decision).</summary>
        public ResourceNode NearestNode(Vec2 p, float radius, Func<ResourceNode, bool> ok)
        {
            int x0 = (int)MathUtil.Clamp((p.x - radius) / Bucket, 0, Buckets - 1), x1 = (int)MathUtil.Clamp((p.x + radius) / Bucket, 0, Buckets - 1);
            int y0 = (int)MathUtil.Clamp((p.y - radius) / Bucket, 0, Buckets - 1), y1 = (int)MathUtil.Clamp((p.y + radius) / Bucket, 0, Buckets - 1);
            ResourceNode best = null; float bd = radius * radius;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    var list = nodeGrid[x, y];
                    for (int i = 0; i < list.Count; i++)
                    {
                        var n = list[i];
                        if (!n.alive) continue;
                        float d = Vec2.SqrDist(n.pos, p);
                        if (d > bd || !ok(n)) continue;
                        bd = d; best = n;
                    }
                }
            return best;
        }

        public IEnumerable<ResourceNode> NodesNear(Vec2 p, float radius)
        {
            int x0 = (int)MathUtil.Clamp((p.x - radius) / Bucket, 0, Buckets - 1), x1 = (int)MathUtil.Clamp((p.x + radius) / Bucket, 0, Buckets - 1);
            int y0 = (int)MathUtil.Clamp((p.y - radius) / Bucket, 0, Buckets - 1), y1 = (int)MathUtil.Clamp((p.y + radius) / Bucket, 0, Buckets - 1);
            float r2 = radius * radius;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    foreach (var n in nodeGrid[x, y])
                        if (n.alive && Vec2.SqrDist(n.pos, p) <= r2) yield return n;
        }

        void Scatter(Biome b, int count, Action<Vec2> place)
        {
            int placed = 0, tries = 0;
            while (placed < count && tries++ < count * 60)
            {
                Vec2 p = new Vec2(rng.Range(0f, Size), rng.Range(0f, Size));
                if (BiomeAt(p) != b) continue;
                place(p);
                placed++;
            }
        }

        void PopulateNodes()
        {
            Scatter(Biome.Forest, 2600, p => AddNode(NodeKind.Tree, Item.Stick, p, 6, 1.5f, Item.Log, 4));
            Scatter(Biome.Grassland, 350, p => AddNode(NodeKind.Tree, Item.Stick, p, 4, 1f, Item.Log, 3));
            Scatter(Biome.Forest, 140, p => AddNode(NodeKind.AppleTree, Item.Apples, p, 25, 0, Item.Stick, 3));
            Scatter(Biome.Forest, 160, p => AddNode(NodeKind.HazelBush, Item.Hazelnuts, p, 20, 0));
            Scatter(Biome.Grassland, 160, p => AddNode(NodeKind.BerryBush, Item.BlueBerries, p, 20, 0));
            Scatter(Biome.Forest, 120, p => AddNode(NodeKind.BerryBush, Item.BlueBerries, p, 20, 0));
            Scatter(Biome.Grassland, 110, p => AddNode(NodeKind.PoisonBerryBush, Item.RedBerries, p, 20, 0));
            Scatter(Biome.Forest, 90, p => AddNode(NodeKind.PoisonBerryBush, Item.RedBerries, p, 20, 0));
            Scatter(Biome.Grassland, 400, p => AddNode(NodeKind.GrassPatch, Item.DryGrass, p, 30, 6));
            Scatter(Biome.Grassland, 200, p => AddNode(NodeKind.FiberPlants, Item.PlantFiber, p, 20, 2));
            Scatter(Biome.Forest, 160, p => AddNode(NodeKind.FiberPlants, Item.PlantFiber, p, 20, 2));
            Scatter(Biome.Grassland, 160, p => AddNode(NodeKind.RootPatch, Item.Roots, p, 12, 0.3f));
            Scatter(Biome.Forest, 110, p => AddNode(NodeKind.MushroomPatch, Item.Mushrooms, p, 8, 0));
            Scatter(Biome.Forest, 90, p => AddNode(NodeKind.ToadstoolPatch, Item.Toadstools, p, 8, 0));
            Scatter(Biome.Grassland, 120, p => AddNode(NodeKind.GrainPatch, Item.WildGrain, p, 20, 0));
            Scatter(Biome.Hills, 140, p => AddNode(NodeKind.FlintRocks, Item.Flint, p, 40, 0.2f));
            Scatter(Biome.Beach, 60, p => AddNode(NodeKind.FlintRocks, Item.Flint, p, 20, 0.2f));
            Scatter(Biome.Grassland, 40, p => AddNode(NodeKind.FlintRocks, Item.Flint, p, 15, 0.1f));
            Scatter(Biome.Hills, 260, p => AddNode(NodeKind.GraniteRocks, Item.Granite, p, 60, 0.5f));
            Scatter(Biome.Grassland, 120, p => AddNode(NodeKind.GraniteRocks, Item.Granite, p, 30, 0.3f));
            Scatter(Biome.Mountain, 120, p => AddNode(NodeKind.GraniteRocks, Item.Granite, p, 60, 0.5f));
            Scatter(Biome.Hills, 80, p => AddNode(NodeKind.LimestoneRocks, Item.Limestone, p, 40, 0.3f));
            Scatter(Biome.Mountain, 25, p => AddNode(NodeKind.ObsidianRocks, Item.Obsidian, p, 20, 0.05f));
            Scatter(Biome.Hills, 30, p => AddNode(NodeKind.PyriteRocks, Item.Pyrite, p, 15, 0.05f));
            Scatter(Biome.Mountain, 25, p => AddNode(NodeKind.PyriteRocks, Item.Pyrite, p, 15, 0.05f));
            Scatter(Biome.Mountain, 30, p => AddNode(NodeKind.CopperRocks, Item.CopperOre, p, 30, 0.05f));
            Scatter(Biome.Hills, 12, p => AddNode(NodeKind.CopperRocks, Item.CopperOre, p, 20, 0.05f));
            Scatter(Biome.Beach, 140, p => AddNode(NodeKind.ShellfishBed, Item.Shellfish, p, 15, 2));
            Scatter(Biome.Hills, 25, p => AddNode(NodeKind.IronRocks, Item.IronOre, p, 40, 0.05f));
            Scatter(Biome.Mountain, 10, p => AddNode(NodeKind.TinRocks, Item.TinOre, p, 25, 0.03f));
            // Islands: rare stones that are not found at home
            for (int k = 0; k < islets.Count; k++)
            {
                var il = islets[k];
                for (int i = 0; i < 4; i++)
                {
                    Vec2 p = il.center + rng.InCircle(il.radius * 0.6f);
                    if (!IsWalkable(p)) continue;
                    if (k == 0) AddNode(NodeKind.TinRocks, Item.TinOre, p, 40, 0.05f);
                    else if (k == 1) AddNode(NodeKind.ObsidianRocks, Item.Obsidian, p, 30, 0.05f);
                    else AddNode(NodeKind.IronRocks, Item.IronOre, p, 40, 0.05f);
                }
                for (int i = 0; i < 18; i++) { Vec2 p = il.center + rng.InCircle(il.radius * 0.8f); if (IsWalkable(p)) AddNode(NodeKind.Tree, Item.Stick, p, 6, 1.5f, Item.Log, 4); }
                for (int i = 0; i < 4; i++) { Vec2 p = il.center + rng.InCircle(il.radius * 0.7f); if (IsWalkable(p)) AddNode(NodeKind.BerryBush, Item.BlueBerries, p, 20, 0); }
                var w2 = AddNode(NodeKind.Pond, Item.FreshWater, il.center + rng.InCircle(20), 1, 0); w2.infinite = true;
            }

            // Things that cluster around ponds; ponds themselves; shore water
            foreach (var pd in ponds)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = rng.Range(0f, 6.283f);
                    Vec2 edge = pd.center + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (pd.radius + 4);
                    var w = AddNode(NodeKind.Pond, Item.FreshWater, edge, 1, 0); w.infinite = true;
                }
                for (int i = 0; i < 4; i++) AddNode(NodeKind.Reeds, Item.Reed, EdgeOf(pd, 3), 25, 3);
                for (int i = 0; i < 3; i++) AddNode(NodeKind.ClayBank, Item.Clay, EdgeOf(pd, 6), 50, 0.5f);
                for (int i = 0; i < 2; i++) AddNode(NodeKind.Willow, Item.WillowBark, EdgeOf(pd, 12), 10, 0.3f, Item.Stick, 4);
                for (int i = 0; i < 2; i++) AddNode(NodeKind.FishShoal, Item.Fish, pd.center + rng.InCircle(pd.radius * 0.6f), 12, 1.2f);
            }
            // Rivers: fresh water to drink all along them, fish, reeds and willows on the banks, clay in the bends.
            foreach (var rv in rivers)
                for (int i = 6; i < rv.path.Count; i += 9)
                {
                    Vec2 p = rv.path[i], next = rv.path[Math.Min(rv.path.Count - 1, i + 1)];
                    Vec2 side = new Vec2(next.y - p.y, p.x - next.x).Normalized * (rv.width[i] * 0.5f + 3f) * (i % 18 < 9 ? 1f : -1f);
                    var w = AddNode(NodeKind.Pond, Item.FreshWater, p + side, 1, 0); w.infinite = true;
                    if (i % 27 == 6) AddNode(NodeKind.FishShoal, Item.Fish, p, 10, 1f);
                    if (i % 36 == 15) AddNode(NodeKind.Reeds, Item.Reed, p + side * 1.2f, 20, 3);
                    if (i % 45 == 24) AddNode(NodeKind.Willow, Item.WillowBark, p + side * 2.2f, 10, 0.3f, Item.Stick, 4);
                    if (i % 54 == 33) AddNode(NodeKind.ClayBank, Item.Clay, p + side * 1.4f, 50, 0.5f);
                }
            int shoreCount = 0;
            for (int i = 0; i < 40000 && shoreCount < 120; i++)
            {
                Vec2 p = new Vec2(rng.Range(0f, Size), rng.Range(0f, Size));
                if (BiomeAt(p) != Biome.Beach) continue;
                var w = AddNode(NodeKind.Shore, Item.SeaWater, p, 1, 0); w.infinite = true;
                shoreCount++;
                if (shoreCount % 4 == 0) AddNode(NodeKind.FishShoal, Item.Fish, p + rng.InCircle(25), 10, 1.5f);
            }

            // Make sure the cave has what a first family needs within reach of a curious walker.
            Vec2 cv = caveEntrance;
            AddNode(NodeKind.FlintRocks, Item.Flint, NearLand(cv, 250), 25, 0.2f);
            AddNode(NodeKind.GraniteRocks, Item.Granite, NearLand(cv, 60), 40, 0.3f);
            AddNode(NodeKind.BerryBush, Item.BlueBerries, NearLand(cv, 200), 20, 0);
            AddNode(NodeKind.PoisonBerryBush, Item.RedBerries, NearLand(cv, 150), 20, 0);
            AddNode(NodeKind.GrassPatch, Item.DryGrass, NearLand(cv, 80), 30, 6);
            AddNode(NodeKind.FiberPlants, Item.PlantFiber, NearLand(cv, 120), 20, 2);
            AddNode(NodeKind.RootPatch, Item.Roots, NearLand(cv, 180), 12, 0.3f);
            AddNode(NodeKind.Tree, Item.Stick, NearLand(cv, 60), 6, 1.5f, Item.Log, 4);
            AddNode(NodeKind.Tree, Item.Stick, NearLand(cv, 90), 6, 1.5f, Item.Log, 4);
            AddNode(NodeKind.AppleTree, Item.Apples, NearLand(cv, 300), 25, 0, Item.Stick, 3);
            AddNode(NodeKind.HazelBush, Item.Hazelnuts, NearLand(cv, 260), 20, 0);
        }

        Vec2 EdgeOf((Vec2 center, float radius) pd, float outward)
        {
            float a = rng.Range(0f, 6.283f);
            return pd.center + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (pd.radius + outward + rng.Range(0f, 6f));
        }

        public Vec2 NearLand(Vec2 c, float radius)
        {
            for (int i = 0; i < 200; i++)
            {
                Vec2 p = c + rng.InCircle(radius);
                if (IsWalkable(p) && Vec2.Dist(p, c) > 15) return p;
            }
            return c + new Vec2(10, 10);
        }

        // ---------------------------------------------------------------- animals

        void SpawnAnimals()
        {
            for (int h = 0; h < 7; h++) SpawnHerd(h, rng.Range(4, 8));
            SpawnFoxes();
            SpawnGrazers(Species.Alpaca, Biome.Hills, 3, 5, 300);
            SpawnGrazers(Species.Horse, Biome.Grassland, 2, 6, 400);
            SpawnGrazers(Species.Aurochs, Biome.Grassland, 2, 5, 500);
            SpawnGrazers(Species.Goat, Biome.Hills, 3, 6, 600);
            SpawnGrazers(Species.Boar, Biome.Forest, 3, 5, 700);
            for (int b = 0; b < (int)Math.Round(2 * Math.Max(0.5f, predators)); b++)
            {
                Vec2 bc = RandomLand(Biome.Forest);
                animals.Add(new Animal { id = NewId(), species = Species.Bear, pos = bc, target = bc, herd = 800 + b, ageDays = rng.Range(1500, 5000) });
            }
            for (int pk = 0; pk < (int)Math.Round(2 * predators); pk++)
            {
                Vec2 c = RandomLand(Biome.Forest);
                int n = rng.Range(3, 5);
                for (int i = 0; i < n; i++)
                    animals.Add(new Animal { id = NewId(), species = Species.Wolf, pos = c + rng.InCircle(20), target = c, herd = 100 + pk, ageDays = rng.Range(400, 1500) });
            }
        }

        /// <summary>Springs of clear water high in the hills, and rock overhangs a band could shelter under, waiting to be found.</summary>
        void PlaceSpringsAndShelters()
        {
            int springs = 0, shelters = 0;
            for (int i = 0; i < 3000 && (springs < 5 || shelters < 4); i++)
            {
                Vec2 p = new Vec2(rng.Range(300f, Size - 300f), rng.Range(300f, Size - 300f));
                var b = BiomeAt(p); float h = HeightAt(p);
                if (b != Biome.Hills && b != Biome.Forest) continue;
                if (Vec2.Dist(p, caveEntrance) < 500f) continue;
                if (springs < 5 && h > 90f && rng.Chance(0.5f))
                {
                    bool far = true; foreach (var n in nodes) if (n.kind == NodeKind.Spring && Vec2.Dist(n.pos, p) < 500f) far = false;
                    if (!far) continue;
                    var w = AddNode(NodeKind.Spring, Item.FreshWater, p, 1, 0); w.infinite = true;
                    springs++;
                }
                else if (shelters < 4 && h > 60f && SlopeAt(p, out _) > 0.35f)
                {
                    bool far = true; foreach (var st in structures) if (st.kind == StructureKind.Shelter && Vec2.Dist(st.pos, p) < 600f) far = false;
                    if (!far) continue;
                    structures.Add(new Structure { id = NewId(), kind = StructureKind.Shelter, pos = p, capacity = 8, tribe = -1, progress = 1f });
                    shelters++;
                }
            }
        }

        void SpawnGrazers(Species s, Biome b, int herds, int size, int herdBase)
        {
            for (int h = 0; h < herds; h++)
            {
                Vec2 c = RandomLand(b);
                for (int i = 0; i < size; i++)
                    animals.Add(new Animal { id = NewId(), species = s, pos = c + rng.InCircle(20), target = c, herd = herdBase + h, ageDays = rng.Range(300, 2000) });
            }
        }

        void SpawnFoxes()
        {
            for (int i = 0; i < 6; i++)
            {
                Vec2 c = RandomLand(i % 2 == 0 ? Biome.Forest : Biome.Grassland);
                animals.Add(new Animal { id = NewId(), species = Species.Fox, pos = c, target = c, herd = 200 + i, ageDays = rng.Range(300, 1200) });
            }
        }

        void Regrow(Species sp, int cap, Biome home, int herdBase, Rng r)
        {
            int count = 0;
            Animal parent = null;
            foreach (var a in animals) if (a.alive && a.species == sp && a.ownerTribe < 0) { count++; if (parent == null || r.Chance(0.2f)) parent = a; }
            if (count >= cap) return;
            if (count == 0)
            {
                if (r.Chance(0.01f))
                {
                    if (sp == Species.Deer) SpawnHerd(r.Range(0, 7), 5);
                    else SpawnGrazers(sp, home, 1, 4, herdBase + r.Range(0, 20));
                }
                return;
            }
            if (Season != Season.Spring) return;
            // about one young per two adults each spring, slowing as the land fills up
            float chance = Math.Min(0.9f, count * 0.006f * (1f - count / (float)cap) * 6f + (count < cap / 4 ? 0.12f : 0.03f));
            if (r.Chance(chance))
            {
                animals.Add(new Animal { id = NewId(), species = sp, pos = parent.pos + r.InCircle(5), target = parent.target, herd = parent.herd });
                Simulation.Births[(int)sp]++;
            }
        }

        void SpawnHerd(int herd, int n)
        {
            Vec2 c = RandomLand(Biome.Grassland);
            if (Vec2.Dist(c, caveEntrance) < 400) c = RandomLand(Biome.Grassland);
            for (int i = 0; i < n; i++)
                animals.Add(new Animal { id = NewId(), species = Species.Deer, pos = c + rng.InCircle(25), target = c, herd = herd, ageDays = rng.Range(200, 2000) });
        }

        public Vec2 RandomLand(Biome preferred)
        {
            for (int i = 0; i < 5000; i++)
            {
                Vec2 p = new Vec2(rng.Range(200f, Size - 200f), rng.Range(200f, Size - 200f));
                if (BiomeAt(p) == preferred) return p;
            }
            return caveEntrance;
        }

        // ---------------------------------------------------------------- climate

        /// <summary>Air temperature in °C at a place, now.</summary>
        public float TemperatureAt(Vec2 p)
        {
            // Warmest mid-summer (day 135), coldest mid-winter (day 315): about 24 °C to -2 °C.
            float seasonal = 11f + 13f * (float)Math.Cos((DayOfYear - 135) / (float)DaysPerYear * 6.2831853f);
            float daily = -5f * (float)Math.Cos((HourOfDay - 3f) / 24f * 6.2831853f);
            float altitude = -Math.Max(0, HeightAt(p) - SeaLevel) * 0.0065f;
            float rain = raining ? -3f : 0f;
            return seasonal + daily + altitude + rain + yearTempOffset + baseTempOffset + Warming - ash * 5f + Simulation.ExtremeTemperature(this);
        }

        public void TickWeather(Rng r)
        {
            if (minute % 60 != 0) return;
            // Wind: calm most days, gusty in rain, strong in storms; it slowly turns.
            float windTarget = storm ? 0.9f : raining ? 0.55f : 0.15f + 0.25f * (float)Math.Abs(Math.Sin(minute * 0.00021 + seed));
            wind = MathUtil.Clamp01(wind + (windTarget - wind) * 0.35f + r.Range(-0.06f, 0.06f));
            windDir += r.Range(-0.15f, 0.15f);
            // Ground: soaked by rain, dried by sun and warmth.
            float tAir = TemperatureAt(caveEntrance);
            if (raining) wet = Math.Min(1f, wet + (storm ? 0.25f : 0.12f));
            else wet = Math.Max(0f, wet - (0.006f + Math.Max(0f, tAir) * 0.0025f) * (IsNight ? 0.4f : 1.4f) * (1f + wind));
            // Rivers: a day of storm on soaked ground sends them over their banks; they fall back slowly.
            runoff = raining ? runoff + (storm ? 1f : 0.3f) : runoff * 0.96f;
            float hourNow = HourOfDay;
            if (fogHours <= 0f && !raining && wind < 0.3f && hourNow > 3.5f && hourNow < 6.5f && (Season == Season.Spring || Season == Season.Autumn) && r.Chance(0.06f)) fogHours = r.Range(3f, 9f);
            if (fogHours > 0f) { fogHours -= 1f; if (wind > 0.5f || raining) fogHours = 0f; }
            fog = MathUtil.Clamp01(fog + ((fogHours > 0f ? 1f : 0f) - fog) * 0.45f);
            // autumn gales: the wind rises hard even without rain
            if (Season == Season.Autumn && !raining && r.Chance(0.01f)) wind = Math.Max(wind, 0.85f);
            float floodTarget = rivers.Count == 0 ? 0f : MathUtil.Clamp01((runoff - 12f) / 14f);
            flood = MathUtil.Clamp01(flood + (floodTarget - flood) * (floodTarget > flood ? 0.07f : 0.03f));
            if (minute % (MinutesPerDay * 3) == 0) RegrowPaths();
            scars.RemoveAll(s => Day - s.day > DaysPerYear * 4);
            float rainChance = Season switch { Season.Spring => 0.035f, Season.Summer => 0.018f, Season.Autumn => 0.045f, _ => 0.04f };
            if (drought && Season == Season.Summer) rainChance *= 0.15f;
            float tNow = TemperatureAt(caveEntrance);
            if (raining && tNow < 1f) snow = Math.Min(1f, snow + (storm ? 0.08f : 0.04f));
            else if (tNow > 2f) snow = Math.Max(0f, snow - (tNow - 2f) * 0.006f * (raining ? 2f : 1f));
            if (tNow < -1f) pondIce = Math.Min(1f, pondIce + 0.01f); else if (tNow > 1f) pondIce = Math.Max(0f, pondIce - 0.02f);
            ash = Math.Max(0f, ash - 0.0004f);
            if (!raining)
            {
                if (r.Chance(rainChance))
                {
                    raining = true;
                    rainHours = r.Range(2f, 14f);
                    storm = (Season == Season.Summer && r.Chance(0.45f)) || r.Chance(0.12f);
                }
            }
            else
            {
                rainHours -= 1f;
                if (rainHours <= 0) { raining = false; storm = false; }
            }
        }

        // ---------------------------------------------------------------- fires & structures

        public Fire StartFire(FireKind kind, Vec2 p, float fuel, int tribe)
        {
            var f = new Fire { id = NewId(), kind = kind, pos = p, fuelMinutes = fuel, tribe = tribe };
            fires.Add(f);
            return f;
        }

        public Fire NearestFire(Vec2 p, float maxDist, bool campOnly = false)
        {
            Fire best = null;
            float bd = maxDist * maxDist;
            foreach (var f in fires)
            {
                if (!f.alive || (campOnly && f.kind == FireKind.Wild)) continue;
                float d = Vec2.SqrDist(f.pos, p);
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        public Structure NearestStructure(Vec2 p, StructureKind kind, float maxDist, int tribe = -1)
        {
            Structure best = null;
            float bd = maxDist * maxDist;
            foreach (var s in structures)
            {
                if (s.kind != kind || (tribe >= 0 && s.tribe != tribe && s.kind != StructureKind.Cave)) continue;
                float d = Vec2.SqrDist(s.pos, p);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public void TickDaily(Rng r)
        {
            var season = Season;
            foreach (var n in nodes)
            {
                if (!n.alive) continue;
                if (n.expiresDay >= 0 && Day >= n.expiresDay) { n.alive = false; continue; }
                switch (n.kind)
                {
                    case NodeKind.BerryBush:
                    case NodeKind.PoisonBerryBush:
                        if (season == Season.Summer || (season == Season.Autumn && DayOfYear < 220)) n.amount = Math.Min(n.max, n.amount + 2.5f);
                        else if (season == Season.Winter) n.amount = Math.Max(0, n.amount - 3f);
                        break;
                    case NodeKind.AppleTree:
                        if (season == Season.Autumn) n.amount = Math.Min(n.max, n.amount + 2f);
                        else if (season == Season.Winter || season == Season.Spring) n.amount = Math.Max(0, n.amount - 1f);
                        break;
                    case NodeKind.HazelBush:
                        if (season == Season.Autumn) n.amount = Math.Min(n.max, n.amount + 1.5f);
                        break;
                    case NodeKind.MushroomPatch:
                    case NodeKind.ToadstoolPatch:
                        if (season == Season.Autumn || (season == Season.Spring && raining)) n.amount = Math.Min(n.max, n.amount + 1.5f);
                        else n.amount = Math.Max(0, n.amount - 1f);
                        break;
                    case NodeKind.GrainPatch:
                        if (season == Season.Summer && DayOfYear > 150) n.amount = Math.Min(n.max, n.amount + 1.5f);
                        break;
                    case NodeKind.Field:
                        if (season == Season.Summer || (season == Season.Autumn && DayOfYear < 210)) n.amount = Math.Min(n.max, n.amount + 2.5f);
                        else if (season == Season.Winter) n.amount = Math.Max(0, n.amount - 1.5f);      // grain left standing shatters and rots
                        break;
                    case NodeKind.RootPatch:
                        if (season != Season.Winter) n.amount = Math.Min(n.max, n.amount + n.regrowPerDay);
                        break;
                    case NodeKind.Tree:
                        n.amount = Math.Min(n.max, n.amount + n.regrowPerDay * (raining || storm ? 2 : 1));
                        // a felled tree's stump sprouts and a new tree grows over about 25 years
                        if (n.extra == Item.Log && n.extraAmount <= 0 && (n.id + Day) % (DaysPerYear * 25) == 0) n.extraAmount = 3;
                        break;
                    default:
                        if (n.regrowPerDay > 0) n.amount = Math.Min(n.max, n.amount + n.regrowPerDay);
                        break;
                }
            }

            foreach (var s in structures)
                if (s.kind == StructureKind.Hut) s.condition = Math.Max(0, s.condition - 0.002f);
            structures.RemoveAll(s => (s.kind == StructureKind.Hut || s.kind == StructureKind.Longhouse || s.kind == StructureKind.Granary) && s.condition <= 0);

            // Wildlife recovers: each species breeds in spring up to what the island can feed,
            // and if hunters wipe one out, a new herd eventually wanders in or swims across.
            Regrow(Species.Deer, 70, Biome.Grassland, 0, r);
            Regrow(Species.Alpaca, 18, Biome.Hills, 300, r);
            Regrow(Species.Horse, 16, Biome.Grassland, 400, r);
            Regrow(Species.Aurochs, 12, Biome.Grassland, 500, r);
            Regrow(Species.Goat, 22, Biome.Hills, 600, r);
            Regrow(Species.Boar, 18, Biome.Forest, 700, r);
            int wolves = 0;
            foreach (var a in animals) if (a.alive && a.species == Species.Wolf) wolves++;
            if (wolves < 8 && season == Season.Spring && r.Chance(0.03f))
            {
                var parent = animals.Find(a => a.alive && a.species == Species.Wolf);
                if (parent != null) animals.Add(new Animal { id = NewId(), species = Species.Wolf, pos = parent.pos, target = parent.target, herd = parent.herd });
            }
            animals.RemoveAll(a => !a.alive);
            fires.RemoveAll(f => !f.alive);
            foreach (var n in nodes) if (!n.alive && n.kind == NodeKind.Carcass) nodeById.Remove(n.id);
            nodes.RemoveAll(n => !n.alive && n.kind == NodeKind.Carcass);
            if (Day % 30 == 0) RebuildBuckets();
        }

        void RebuildBuckets()
        {
            foreach (var n in nodes) if (!n.alive) nodeById.Remove(n.id);
            nodes.RemoveAll(n => !n.alive);
            volunteers.RemoveAll(n => !n.alive);
            for (int x = 0; x < Buckets; x++) for (int y = 0; y < Buckets; y++) nodeGrid[x, y].Clear();
            foreach (var n in nodes) BucketOf(n.pos).Add(n);
        }
    }
}
