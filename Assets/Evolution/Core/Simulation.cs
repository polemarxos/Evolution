using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A band living together around one home, sharing a store and a fire.</summary>
    [Serializable]
    public class Tribe
    {
        public int id;
        public string name;
        public Vec2 home;
        public Structure homeStructure;      // the cave, or null for an open camp
        public Fire fire;                    // the home fire, if any
        public int woodpile;                 // sticks stacked by the fire
        public long fireLitMinute;
        public int fireLostDay = -999;
        public readonly Dictionary<Item, int> store = new Dictionary<Item, int>();
        public int foundedDay;
        public bool extinct;
        public Lexicon lexicon = new Lexicon();
        public readonly HashSet<Idea> written = new HashSet<Idea>();
        public Era era;
        public int leaderId = -1;
        /// <summary>How the tribe is ruled (saved), the house that rules a kingdom, since when, and the laws it has made.</summary>
        public Rule rule; public int dynastyId = -1, ruleSince; public List<string> laws = new List<string>();
        [NonSerialized] public long ceremonyUntil; [NonSerialized] public string ceremony;
        /// <summary>Round four (saved, v13): the way of their faith, statues and monuments raised, a sea wall, the camp moved up from the sea.</summary>
        public int faithWay; public List<Statue> statues = new List<Statue>(); public bool seawall;
        /// <summary>Round five (saved, v14): has known war (and builds walls), how many generations its herds have been bred.</summary>
        public bool everAtWar; public int breedYears;
        /// <summary>Round six (saved, v15): coins and the price of bread, books and a library, plays staged, the day the walls
        /// fell and the tribute owed since, the peoples met.</summary>
        public bool coins, library; public float price = 1f; public int books, plays, fallenDay = -99999, tributeTo = -1, tributeUntil;
        public HashSet<int> met = new HashSet<int>();
        /// <summary>Round seven (saved, v16): a hospital, the vaccine brought round, ships held in quarantine since.</summary>
        public bool hospital, vaccinated, quarantined;
        [NonSerialized] public long plagueUntil, quarantineUntil;
        /// <summary>Round eight (saved, v17): the first bakery, tavern, street food and restaurant; the games and the family reunion.</summary>
        public bool bakery, tavern, streetFood, restaurant;
        [NonSerialized] public long gamesUntil, reunionUntil; [NonSerialized] public int reunionOf = -1; [NonSerialized] public bool reunionTold;
        /// <summary>Round nine (saved, v18): the watch of the age, the great temple, the zoo, processions walked.</summary>
        public int watch, processions; public bool greatTemple, zoo;
        [NonSerialized] public int weddingA = -1, weddingB = -1, processionYear; [NonSerialized] public long weddingUntil;
        /// <summary>Round ten (saved, v19): schools and how many read, graduations, ships, the lighthouse, wrecks, the observatory and the laboratory.</summary>
        public int school, graduations, ships, wrecks; public float literacy; public bool lighthouse, observatory, laboratory;
        [NonSerialized] public long graduationUntil, skyWatchUntil; [NonSerialized] public string skyWatch;
        /// <summary>Round eleven (saved, v20): council, court, parliament, campaigns and protests so far, the news, people who moved in.</summary>
        public bool council, court, parliament, newQuarter; public int campaigns, protests, media, arrivals, movedIn;
        [NonSerialized] public long campaignFrom, campaignUntil, protestUntil, arrivalsUntil;
        /// <summary>Round twelve (saved, v21): medicine, the first hospital birth, fires so far, the brigade, shops, the cinema, the year of a great fire.</summary>
        public int medicine, fires, brigade, shops, greatFireYear = -99; public bool hospitalBirth, cinema;
        [NonSerialized] public long fireFrom, fireUntil; [NonSerialized] public int fireSpot;
        /// <summary>Round thirteen (saved, v22): getting about, holidays kept (bits), the market hall, memoirs written.</summary>
        public int transport, holidays, memoirs; public bool marketHall;
        /// <summary>Round fourteen (saved, v23): music of each age, the stage of the town's building works.</summary>
        public int music, works;
        /// <summary>Round fifteen (saved, v24): work, fashion and parks of each age.</summary>
        public int jobs, fashion, park;
        /// <summary>Round sixteen (saved, v25): the town team, cups won, bank robberies; when the cup parade, a robbery
        /// chase and a jailbreak are on (not saved).</summary>
        public int league, cups, robberies; [NonSerialized] public long cupUntil, robberyUntil, jailbreakUntil;
        /// <summary>Round seventeen (saved, v26): tourism and faith stages, peace treaties signed, the war memorial; when the
        /// peace signing shows (not saved).</summary>
        public int tourism, faith, treaties; public bool warMemorial; [NonSerialized] public long peaceUntil;
        /// <summary>Round eighteen (saved, v27): which inventions were shown off (bits), the space-age stage, the flood and
        /// rubble times; what's being shown now (not saved).</summary>
        public int shown, space, market; [NonSerialized] public long babyUntil, funeralUntil; [NonSerialized] public string babyName, funeralName; public long floodUntil, rubbleUntil, rebuildUntil; [NonSerialized] public long demoUntil, astroUntil; [NonSerialized] public string demoWhat;
        [NonSerialized] public long expeditionUntil; [NonSerialized] public Vec2 expeditionTo; [NonSerialized] public bool expeditionReached;
        [NonSerialized] public long pilgrimUntil; [NonSerialized] public Vec2 pilgrimTo; [NonSerialized] public int pilgrimFrom = -1;
        public readonly List<Myth> myths = new List<Myth>();
        public readonly HashSet<int> visitedIslets = new HashSet<int>();
        public readonly List<ToolRecord> tools = new List<ToolRecord>();
        /// <summary>People of the town around the band, counted rather than simulated.</summary>
        public float townsfolk;
        /// <summary>The middle of the town (worked out once, from the land).</summary>
        public Vec2 townCentre; public bool townCentreSet;
        /// <summary>The town's power is out until this minute (not saved: a blackout is one night).</summary>
        [NonSerialized] public long blackoutUntil;
        [NonSerialized] public int lastCraftInsight = -100;
        /// <summary>Streets empty until this minute (a pandemic keeps people indoors).</summary>
        [NonSerialized] public long quietUntil;
        /// <summary>Share of the town's power that comes from burning coal and oil (0-1).</summary>
        public float dirtyPower;
        /// <summary>How black the town's sky is from its chimneys (0-1).</summary>
        public float smoke;
        /// <summary>The band's holy place on the high ground (Culture.cs), worked out from its home; not saved.</summary>
        [NonSerialized] public Vec2 holy, holyFor; [NonSerialized] public bool holySet;
        /// <summary>Hard times and what came after: the last raid on the camp, the loss being mourned and the stones raised for the dead.</summary>
        [NonSerialized] public int raidedDay = -99999, lossDay, lossDead, hungerYear = -1;
        [NonSerialized] public string lossKind;
        [NonSerialized] public List<Memorial> memorials = new List<Memorial>();
        /// <summary>The day of the band's last kill: while that meat lasts, nobody goes out after more.</summary>
        [NonSerialized] public int lastKillDay = -99;
        /// <summary>How readily this people turns to clean power once it can (0-1, from its character).</summary>
        public float greenMind => ((id * 37 + 11) % 100) / 100f;

        public int Stock(Item i) => store.TryGetValue(i, out var c) ? c : 0;
        public void Put(Item i, int n) { if (n > 0) store[i] = Stock(i) + n; }
        public bool Take(Item i, int n = 1)
        {
            int c = Stock(i);
            if (c < n) return false;
            if (c == n) store.Remove(i); else store[i] = c - n;
            return true;
        }
        public bool HasFire => fire != null && fire.alive;
    }

    /// <summary>How the world is set up before the first morning.</summary>
    [Serializable]
    public class SimOptions
    {
        public int couples = 2;            // 1-5
        public int climate = 0;            // -1 mild, 0 temperate, 1 harsh
        public float predators = 1f;       // 0 none, 1 normal, 2 many
        public float discovery = 1f;       // 0.5 slow (very realistic), 1 normal, 2 fast
        public int worldGen = 3;           // island generator version (old saves keep the island they were made on); 3: ponds have a lip
        public string Describe() => $"{couples} couple{(couples > 1 ? "s" : "")}, {(climate < 0 ? "mild" : climate > 0 ? "harsh" : "temperate")} climate, {(predators <= 0 ? "no" : predators > 1.5f ? "many" : "some")} predators, {(discovery < 0.8f ? "slow" : discovery > 1.5f ? "fast" : "normal")} discovery";
    }

    /// <summary>Who made a tool, from what and how.</summary>
    [Serializable]
    public class ToolRecord
    {
        public Item item;
        public int makerId;
        public string maker;
        public int year, day;
        public string materials;
        public string method;
        public bool firstEver;
    }

    [Serializable]
    public class FeedEntry
    {
        public int personId;
        public string name;
        public long minute;
        public string text;
        public bool fromAI;
        public bool idea;
    }

    /// <summary>
    /// The whole simulated history. One Step() = one game minute. Pure C#, no engine code,
    /// so it can run headless for centuries in tests and inside Unity for the observer.
    /// </summary>
    public partial class Simulation
    {
        public readonly World world;
        public readonly Rng rng;
        public readonly Chronicle chronicle = new Chronicle();
        public readonly List<Person> people = new List<Person>();
        public readonly Dictionary<int, Person> byId = new Dictionary<int, Person>();
        public readonly List<Tribe> tribes = new List<Tribe>();
        public readonly HashSet<Idea> everDiscovered = new HashSet<Idea>();
        public readonly HashSet<string> usedNames = new HashSet<string>();
        public int births, deaths;
        public int peakPopulation;
        /// <summary>Everyone's thoughts, newest last (the in-game mind log).</summary>
        public readonly List<FeedEntry> thoughtFeed = new List<FeedEntry>();
        public readonly Dictionary<(int, int), float> relations = new Dictionary<(int, int), float>();
        public readonly List<string> yearSummaries = new List<string>();
        /// <summary>The year each idea was first discovered anywhere on the island.</summary>
        public readonly Dictionary<Idea, int> firstYear = new Dictionary<Idea, int>();

        /// <summary>Raised once a day per living person with a summary of the day (for AI-written thoughts).</summary>
        public event Action<Person> OnDayEnded;

        int nextPersonId = 1;

        public readonly SimOptions options;

        public Simulation(int seed) : this(seed, false, null) { }
        public Simulation(int seed, SimOptions opts) : this(seed, false, opts) { }

        /// <summary>forLoad = true builds only the land; a save then fills in everything else.</summary>
        public Simulation(int seed, bool forLoad, SimOptions opts = null)
        {
            options = opts ?? new SimOptions();
            world = new World(seed, options.predators, options.worldGen);
            world.baseTempOffset = options.climate * -3.5f;
            rng = new Rng(seed * 7919 + 13);
            world.minute = 50 * World.MinutesPerDay + 7 * 60;   // late spring, early morning
            chronicle.OnEntry += RecordLife;
            if (forLoad) return;

            var t = new Tribe { id = 0, name = "The Cave People", home = world.caveEntrance, homeStructure = world.cave, foundedDay = world.Day };
            tribes.Add(t);

            // Two couples who know nothing.
            var names = new List<string>();
            for (int k = 0; k < Math.Max(1, Math.Min(5, options.couples)); k++)
            {
                var f = Spawn(Sex.Female, rng.Range(18f, 24f), 0); var m = Spawn(Sex.Male, rng.Range(19f, 26f), 0);
                Bond(f, m, false);
                names.Add($"{f.name} & {m.name}");
            }
            foreach (var p in people)
            {
                p.pos = world.caveEntrance + rng.InCircle(6);
                p.Think(world.minute, "Cold stone. Light outside. I am hungry.");
            }
            string count = names.Count == 1 ? "One couple wakes" : $"{(names.Count == 2 ? "Two" : names.Count == 3 ? "Three" : names.Count == 4 ? "Four" : "Five")} couples wake";
            chronicle.Add(world, EventKind.Milestone, $"{count} in a cave with nothing. No fire, no tools, no words: {string.Join(", ", names)}.");
            peakPopulation = people.Count;
        }

        /// <summary>For the visual test: a person of a given age in a band.</summary>
        public Person SpawnForTest(Sex sex, float ageYears, int tribe) => Spawn(sex, ageYears, tribe);

        Person Spawn(Sex sex, float ageYears, int tribe)
        {
            var p = new Person
            {
                id = nextPersonId++, sex = sex, ageDays = ageYears * World.DaysPerYear, tribe = tribe,
                genes = Genome.Random(rng), name = Names.Make(sex, rng, usedNames)
            };
            p.bornDay = world.Day - (int)p.ageDays;
            usedNames.Add(p.name);
            Wire(p);
            people.Add(p);
            byId[p.id] = p;
            return p;
        }

        public void Wire(Person p) { p.onThought = OnThought; }

        internal void WriteCounters(System.IO.BinaryWriter w) { w.Write(births); w.Write(deaths); w.Write(peakPopulation); w.Write(nextPersonId); w.Write(everLitHomeFire); }
        internal void ReadCounters(System.IO.BinaryReader r) { births = r.ReadInt32(); deaths = r.ReadInt32(); peakPopulation = r.ReadInt32(); nextPersonId = r.ReadInt32(); everLitHomeFire = r.ReadBoolean(); }

        // First experiences worth writing down: the observer sees the band's first days, not only the big discoveries.
        static readonly HashSet<string> firstTimeKeys = new HashSet<string> { "pond", "deerfled", "wolf", "wolfbite", "salt", "bark", "burn", "play", "torch", "cookidea", "spearbroke", "teachfail", "watchfire", "homefire", "torchdied", "kill", "burnt", "pain" };
        readonly HashSet<string> chronicledFirsts = new HashSet<string>();

        void OnThought(Person p, Thought t)
        {
            if (t.text == "What happens if...") return;
            string key = p.lastThoughtKey;
            if (key != null && firstTimeKeys.Contains(key) && chronicledFirsts.Add(key) && !t.fromAI)
                chronicle.Add(world, EventKind.Info, $"{p.name}: \"{t.text}\"", p);
            for (int i = thoughtFeed.Count - 1; i >= Math.Max(0, thoughtFeed.Count - 30); i--)
                if (thoughtFeed[i].personId == p.id && thoughtFeed[i].text == t.text && t.minute - thoughtFeed[i].minute < World.MinutesPerDay) return;
            bool idea = t.text.Contains("!") && (t.text.Contains("I can") || t.text.Contains("We can") || t.text.Contains("sharp") || t.text.Contains("fire") || t.text.Contains("make"));
            thoughtFeed.Add(new FeedEntry { personId = p.id, name = p.name, minute = t.minute, text = t.text, fromAI = t.fromAI, idea = idea });
            if (thoughtFeed.Count > 3000) thoughtFeed.RemoveRange(0, 500);
        }

        public void AddAIThought(Person p, string text)
        {
            var t = new Thought { minute = world.minute, text = text, fromAI = true };
            p.thoughts.Add(t);
            if (p.thoughts.Count > 60) p.thoughts.RemoveAt(0);
            OnThought(p, t);
        }

        public void RecordTool(Person p, Item item, string materials, string method)
        {
            var t = TribeOf(p);
            bool first = !tribes.Any(tr => tr.tools.Any(r => r.item == item));
            t.tools.Add(new ToolRecord { item = item, makerId = p.id, maker = p.name, year = world.Year, day = world.DayOfYear + 1, materials = materials, method = method, firstEver = first });
            if (t.tools.Count > 400) t.tools.RemoveAt(0);
        }

        public ToolRecord LastToolBy(Person p, Item item)
        {
            for (int i = TribeOf(p).tools.Count - 1; i >= 0; i--)
            {
                var r = TribeOf(p).tools[i];
                if (r.item == item && r.makerId == p.id) return r;
            }
            for (int i = TribeOf(p).tools.Count - 1; i >= 0; i--) if (TribeOf(p).tools[i].item == item) return TribeOf(p).tools[i];
            return null;
        }

        public string When => $"Y{world.Year} D{world.DayOfYear + 1}";

        public Person Get(int id) => id >= 0 && byId.TryGetValue(id, out var p) ? p : null;
        public Tribe TribeOf(Person p) => tribes[p.tribe];
        public IEnumerable<Person> Living => people.Where(p => p.alive);
        /// <summary>The people alive now (a cached list; do not change it).</summary>
        public IReadOnlyList<Person> AliveNow => alivePeople;
        /// <summary>Everyone alive at the start of this minute. The people list keeps all who ever lived (the family tree
        /// needs them), so per-minute scans go through this instead: a late game has thousands dead to a hundred alive.</summary>
        List<Person> alivePeople
        {
            get
            {
                // refreshed once a minute, and whenever someone is born or arrives (the list grew)
                if (aliveMinute != world.minute || aliveFrom != people.Count)
                {
                    // a new list, not a cleared one: a loop further up the stack may still be walking the old one
                    aliveList = new List<Person>(aliveList.Count + 4);
                    foreach (var ap in people) if (ap.alive) aliveList.Add(ap);
                    aliveMinute = world.minute; aliveFrom = people.Count;
                }
                return aliveList;
            }
        }
        List<Person> aliveList = new List<Person>();
        long aliveMinute = -1; int aliveFrom = -1;
        internal void InvalidateAlive() => aliveMinute = -1;
        public int Population { get { int n = 0; foreach (var p in alivePeople) if (p.alive) n++; return n; } }

        // ================================================================ main loop

        /// <summary>Time spent per part of the step (ticks), when profiling is on (Tools/CoreTest "prof").</summary>
        public static bool Profiling;
        /// <summary>For tests: the next flood that goes down cuts a bend.</summary>
        public static bool TestCut;
        public static readonly long[] Prof = new long[6];
        public static readonly string[] ProfNames = { "weather+fires", "animals", "people", "evening", "daily", "damage" };
        static long T0 => System.Diagnostics.Stopwatch.GetTimestamp();

        public void Step()
        {
            long t = Profiling ? T0 : 0;
            world.minute++;
            world.TickWeather(rng);
            if (world.minute % 60 == 0) Lightning();
            if (world.quakeAt >= 0 || world.surgeStart >= 0) TickQuake();
            if (world.solarAt >= 0 || world.lunarAt >= 0 || world.CometNow) TickSky();
            if (world.minute % 60 == 30) { WeatherDamage(); if (Profiling) { long n0 = T0; Prof[5] += n0 - t; t = n0; } }
            TickFires();
            TickSeen();
            TickExtremes();
            if (world.minute % 60 == 7) DailyExtremes();
            if (world.minute % World.MinutesPerDay == 611) DailyCrime();
            if (world.minute % World.MinutesPerDay == 620) DailyShipwrecks();
            if (world.minute % World.MinutesPerDay == 480) DailyNews();
            if (world.minute % World.MinutesPerDay == 660) DailyShopping();
            if (world.minute % World.MinutesPerDay == 420) DailyBirthdays();
            if (world.DayOfYear == World.DaysPerYear - 1 && world.minute % World.MinutesPerDay == 23 * 60 + 2) NewYearWake();
            if (world.minute % World.MinutesPerDay == 900) DailyKidsHelp();
            if (world.minute % World.MinutesPerDay == 1030) DailyGossip();
            if (world.minute % World.MinutesPerDay == 1040) DailyRound18();
            if (world.minute % World.MinutesPerDay == 1045) DailyRound19();
            if (Profiling) { long n0 = T0; Prof[0] += n0 - t; t = n0; }
            TickAnimals();
            if (Profiling) { long n0 = T0; Prof[1] += n0 - t; t = n0; }

            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                if (!p.alive) continue;
                TickPerson(p);
            }
            if (Profiling) { long n0 = T0; Prof[2] += n0 - t; t = n0; }

            long m = world.minute % World.MinutesPerDay;
            if (m == 19 * 60) EveningGathering();
            if (Profiling) { long n0 = T0; Prof[3] += n0 - t; t = n0; }
            if (m == 0) Daily();
            if (Profiling) { long n0 = T0; Prof[4] += n0 - t; }
        }

        /// <summary>Branch history: same world and people, but a different future from here on.</summary>
        public void Reseed(int newSeed) => rng.Reseed(newSeed);

        public void StepMinutes(int n) { for (int i = 0; i < n; i++) Step(); }

        // ================================================================ nature

        long lastLightningLog = -999999;
        void Lightning()
        {
            if (!world.storm) return;
            if (!rng.Chance(0.3f)) return;
            // Strike somewhere on the island, often on trees.
            for (int i = 0; i < 20; i++)
            {
                Vec2 p = new Vec2(rng.Range(0f, World.Size), rng.Range(0f, World.Size));
                var b = world.BiomeAt(p);
                if (b != Biome.Forest && b != Biome.Grassland && b != Biome.Hills) continue;
                if (world.raining && rng.Chance(0.5f)) return;    // the rain smothers it
                var f = world.StartFire(FireKind.Wild, p, rng.Range(360f, 900f), -1);
                foreach (var person in alivePeople)
                {
                    if (!person.alive || IsAsleep(person)) continue;
                    float d = Vec2.Dist(person.pos, p);
                    if (d < 1200)
                    {
                        person.Think(world.minute, d < 300 ? "Fire fell from the sky into the tree! It eats the wood. It is hot." : "A light from the sky... smoke over the trees.", "lightning");
                        person.Log("saw lightning set a tree on fire");
                        if (!person.Knows(Idea.FireKeeping)) person.Story(Idea.FireKeeping, $"{When}: saw lightning set a tree on fire");
                        person.fear = Math.Max(person.fear, d < 150 ? 0.4f : 0.1f);
                    }
                }
                if (Vec2.Dist(p, tribes[0].home) < 1500 && world.minute - lastLightningLog > 60L * 24 * 40)
                {
                    lastLightningLog = world.minute;
                    chronicle.Add(world, EventKind.Nature, "Lightning sets a tree ablaze.", null, p);
                }
                return;
            }
        }

        /// <summary>
        /// A wildfire creeps through dry grass and forest, faster with the wind behind it; rain and wet ground stop it.
        /// It leaves black, burned land that greens again over the next years.
        /// </summary>
        void SpreadWildfire(Fire f)
        {
            if (world.minute % 20 != 0) return;
            var b = world.BiomeAt(f.pos);
            if (b == Biome.Forest || b == Biome.Grassland || b == Biome.Hills) world.Scorch(f.pos, 14f);
            if (world.raining || world.wet > 0.35f) return;
            int wild = 0; foreach (var o in world.fires) if (o.alive && o.kind == FireKind.Wild) wild++;
            if (wild > 24) return;
            float dry = (world.drought ? 2f : 1f) * (world.Season == Season.Summer ? 1.6f : world.Season == Season.Winter ? 0.3f : 0.8f) * (1f - world.wet);
            if (!rng.Chance(0.22f * dry * (0.5f + world.wind))) return;
            float ang = world.windDir + rng.Range(-1.1f, 1.1f) * (1.2f - world.wind);
            Vec2 np = f.pos + new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang)) * rng.Range(12f, 26f);
            var nb = world.BiomeAt(np);
            if (nb != Biome.Forest && nb != Biome.Grassland && nb != Biome.Hills) return;
            foreach (var s in world.scars) if (Vec2.Dist(s.pos, np) < s.radius * 0.6f && world.Day - s.day > 2) return;   // already burned
            foreach (var o in world.fires) if (o.alive && o.kind == FireKind.Wild && Vec2.Dist(o.pos, np) < 10f) return;
            world.StartFire(FireKind.Wild, np, rng.Range(180f, 480f) * (nb == Biome.Forest ? 1.6f : 0.7f), -1);
            // what grows there is burned
            foreach (var n in world.nodes)
                if (n.alive && Vec2.SqrDist(n.pos, np) < 18f * 18f && (n.kind == NodeKind.BerryBush || n.kind == NodeKind.HazelBush || n.kind == NodeKind.GrassPatch || n.kind == NodeKind.MushroomPatch || n.kind == NodeKind.Field || n.kind == NodeKind.GrainPatch))
                    n.amount = 0;
        }

        /// <summary>
        /// Storms tear at light buildings (a branch hut can be flattened in one night; timber and stone stand longer);
        /// a wildfire that reaches a hut burns it down. People mend what is damaged when the weather is calm.
        /// </summary>
        bool floodTold;

        /// <summary>Rain loosens stones on steep ground: now and then a boulder breaks away and rolls down, hurting anyone in its way.</summary>
        public Rockfall Rockfalls(bool force = false)
        {
            if (!force && !world.raining && world.wet < 0.7f) return null;
            if (!force && !rng.Chance(world.storm ? 0.004f : 0.0008f)) return null;
            if (tribes.Count == 0) return null;
            var t = tribes[rng.Range(0, tribes.Count)];
            if (Members(t.id).Count == 0) return null;
            for (int attempt = 0; attempt < (force ? 400 : 40); attempt++)
            {
                Vec2 start = t.home + rng.InCircle(force ? 1200f : 350f);
                if (!world.IsWalkable(start) || world.InCave(start) || Vec2.Dist(start, t.home) < 30f) continue;
                if (world.SlopeAt(start, out var down) < (force ? 0.4f : 0.65f)) continue;     // only cliffs and very steep slopes shed rocks
                var rf = new Rockfall { minute = world.minute, size = rng.Range(0.5f, 1.3f), serial = ++world.rockfallSerial };
                Vec2 cur = start; rf.path.Add(cur);
                float speed = 0f;
                for (int i = 0; i < 90; i++)
                {
                    float sl = world.SlopeAt(cur, out var d);
                    speed = Math.Max(0f, speed + sl * 1.6f - 0.35f);     // gains speed on steep ground, rolls to a stop on the flat
                    if (sl < 0.08f || (speed <= 0f && i > 2) || !world.IsWalkable(cur + d * 2f)) break;
                    cur = cur + d * 2f; rf.path.Add(cur);
                }
                if (rf.path.Count < 6) continue;
                world.rockfalls.Add(rf);
                if (world.rockfalls.Count > 12) world.rockfalls.RemoveAt(0);
                Person hit = null;
                foreach (var p in alivePeople)
                {
                    if (!p.alive) continue;
                    foreach (var q in rf.path)
                        if (Vec2.SqrDist(p.pos, q) < 2.2f * 2.2f)
                        {
                            p.injury = Math.Min(1f, p.injury + 0.25f + rf.size * 0.25f);
                            p.fear = 1f; p.React("pain");
                            p.Think(world.minute, "A stone came down the hill and struck me! The pain!", "rockhit");
                            hit = p; break;
                        }
                }
                foreach (var p in alivePeople)
                    if (p.alive && p != hit && Vec2.Dist(p.pos, rf.path[rf.path.Count - 1]) < 40f)
                    { p.fear = Math.Max(p.fear, 0.6f); p.Think(world.minute, "Thunder from the hill! Rocks came rolling down.", "rockfall"); }
                foreach (var st in world.structures)
                    if (st.Complete && (st.kind == StructureKind.Hut || st.kind == StructureKind.Granary))
                        foreach (var q in rf.path) if (Vec2.SqrDist(st.pos, q) < 9f) { st.condition = Math.Max(0f, st.condition - 0.5f * rf.size); break; }
 bool seen = hit != null; foreach (var p in alivePeople) if (p.alive && Vec2.Dist(p.pos, rf.path[rf.path.Count - 1]) < 60f) seen = true;
                if (seen) chronicle.Add(world, EventKind.Danger, hit != null ? $"A falling rock struck {hit.name}." : $"Rocks crashed down the slope near {t.name}.", hit, rf.path[rf.path.Count - 1]);
                return rf;
            }
            return null;
        }

        /// <summary>Camps whose people are gone slowly fall into ruin (thatch and poles within a year or two, stone over
        /// many). When someone from another band comes upon them they wonder who lived there, and now and then they work
        /// out something the vanished people knew from what they left behind.</summary>
        /// <summary>Explorers come upon springs of clear water and rock shelters in the hills; the band remembers them.</summary>
        void FindPlaces()
        {
            foreach (var p in alivePeople)
            {
                if (!p.alive || p.AgeYears < 10 || world.minute % 60 != 30) continue;
                foreach (var st in world.structures)
                {
                    if (st.kind != StructureKind.Shelter || st.ruinFound || Vec2.SqrDist(st.pos, p.pos) > 40f * 40f) continue;
                    st.ruinFound = true;
                    chronicle.Add(world, EventKind.Discovery, $"{p.name} found a rock shelter in the hills: a dry place out of the wind.", p, st.pos);
                    p.Think(world.minute, "Under the overhang it is dry and still. A good place to sleep.", "shelter");
                }
                foreach (var n in world.NodesNear(p.pos, 40f))
                {
                    if (n.kind != NodeKind.Spring || p.knownNodes.Contains(n.id)) continue;
                    foreach (var o in Members(p.tribe)) o.knownNodes.Add(n.id);
                    if (springsTold.Add(n.id))
                    {
                        chronicle.Add(world, EventKind.Discovery, $"{p.name} found a spring of clear cold water in the hills.", p, n.pos);
                        p.Think(world.minute, "Water comes out of the rock by itself! Cold and clean.", "spring");
                    }
                }
            }
        }
        readonly HashSet<int> springsTold = new HashSet<int>();

        void Ruins()
        {
            foreach (var s in world.structures)
            {
                if (s.tribe < 0 || s.tribe >= tribes.Count || !tribes[s.tribe].extinct || s.kind == StructureKind.Cave || s.kind == StructureKind.Grave || s.kind == StructureKind.Painting) continue;
                bool stone = s.kind == StructureKind.StoneHouse || s.kind == StructureKind.Kiln || s.kind == StructureKind.Forge || s.kind == StructureKind.Mill || s.kind == StructureKind.Factory;
                s.condition = Math.Max(stone ? 0.02f : 0f, s.condition - (stone ? 0.000025f : 0.0001f));     // timber rots away, stone stays
                if (s.ruinFound) continue;
                foreach (var p in alivePeople)
                {
                    if (!p.alive || p.tribe == s.tribe || p.AgeYears < 8 || Vec2.SqrDist(p.pos, s.pos) > 25f * 25f) continue;
                    s.ruinFound = true;
                    var dead = tribes[s.tribe];
                    chronicle.Add(world, EventKind.Discovery, $"{p.name} came upon the ruins of a {StructureName(s.kind)} of {dead.name}.", p, s.pos);
                    p.Think(world.minute, "Fallen walls and cold old ashes. People lived here once. Where did they go?", "ruins");
                    // what they left behind can teach: a tool, a pot, a mark
                    var known = new List<Idea>();
                    foreach (var o in alivePeople)
                        if (!o.alive && o.tribe == s.tribe)
                            foreach (var idea in o.skills.Keys) if (!p.Knows(idea) && !known.Contains(idea) && Ideas.Defs[(int)idea].era <= (int)TribeOf(p).era + 1) known.Add(idea);
                    if (known.Count > 0 && rng.Chance(0.35f))
                    {
                        var idea = known[rng.Range(0, known.Count)];
                        p.skills[idea] = 0.15f;
                        chronicle.Add(world, EventKind.Learned, $"From what {dead.name} left behind, {p.name} understood {Ideas.Name(idea).ToLower()}.", p, s.pos);
                        p.Think(world.minute, "They made it like this... so that is how it works!", "ruinidea");
                    }
                    break;
                }
            }
        }

        void WeatherDamage()
        {
            Rockfalls();
            Ruins();
            FindPlaces();
            if (!floodTold && world.flood > 0.5f && world.rivers.Count > 0)
            {
                floodTold = true;
                chronicle.Add(world, EventKind.Danger, "The river is over its banks!", null, world.rivers[0].path[world.rivers[0].path.Count / 2]);
            }
            else if (floodTold && world.flood < 0.1f)
            {
                floodTold = false;
                chronicle.Add(world, EventKind.Nature, "The water goes down. The river is back in its bed.", null, world.rivers[0].path[world.rivers[0].path.Count / 2]);
                world.floodCount++; world.lastFloodDay = world.Day;
                // a great flood can cut through the neck of a bend: the river runs straight, the old loop is a still lake
                if ((rng.Chance(0.3f) || TestCut) && world.riverCuts.Count < 6)
                {
                    int r0 = rng.Range(0, world.rivers.Count);
                    for (int k = 0; k < world.rivers.Count; k++)
                    {
                        int rr = (r0 + k) % world.rivers.Count;
                        if (world.rivers[rr].still || !world.CutMeander(rr, rng)) continue;
                        var near = tribes.Where(t => !t.extinct).OrderBy(t => Vec2.Dist(t.home, world.lastCut)).FirstOrDefault();
                        chronicle.Add(world, EventKind.Nature, near != null && Vec2.Dist(near.home, world.lastCut) < 3000f
                            ? $"The flood cut straight through the great bend of the river near {near.name}. The river runs the short way now; the old loop is a still, curved lake."
                            : "The flood cut straight through a great bend of the river. The old loop is a still, curved lake now.", null, world.lastCut);
                        break;
                    }
                    TestCut = false;
                }
                if (world.floodCount % 3 == 0) chronicle.Add(world, EventKind.Nature, "Flood after flood, the river has carried mud down to the sea: there is new land at its mouth now, sandbanks and reeds.", null, world.rivers[0].path[world.rivers[0].path.Count - 1]);
            }
            foreach (var s in world.structures)
            {
                if (s.kind != StructureKind.Hut && s.kind != StructureKind.Longhouse && s.kind != StructureKind.Granary) continue;
                if (!s.Complete) continue;
                float before = s.condition;
                if (world.storm) s.condition = Math.Max(0f, s.condition - rng.Range(0f, s.kind == StructureKind.Hut ? 0.05f : 0.012f) * (0.5f + world.wind));
                foreach (var f in world.fires)
                    if (f.alive && f.kind == FireKind.Wild && Vec2.SqrDist(f.pos, s.pos) < 14f * 14f) { s.condition = 0f; break; }
                bool flooded = false;
                if (world.flood > 0.2f) { float fd = world.FloodDepthAt(s.pos); if (fd > 0.2f) { flooded = true; s.condition = Math.Max(0f, s.condition - fd * (s.kind == StructureKind.Hut ? 0.12f : 0.05f)); } }
                // mending in calm weather
                if (!world.storm && !flooded && s.condition < 0.95f && s.condition > 0f && s.tribe >= 0 && s.tribe < tribes.Count && !tribes[s.tribe].extinct && Vec2.Dist(tribes[s.tribe].home, s.pos) < 200) s.condition = Math.Min(1f, s.condition + 0.004f);
                if (before > 0f && s.condition <= 0f && s.tribe >= 0 && s.tribe < tribes.Count && !tribes[s.tribe].extinct)
                {
                    bool fire = !world.storm && !flooded;
                    string tn = tribes[s.tribe].name, sn = StructureName(s.kind);
                    chronicle.Add(world, EventKind.Danger, flooded ? $"The flooded river swept away a {sn} of {tn}." : fire ? $"Wildfire burned down a {sn} of {tn}." : $"The storm flattened a {sn} of {tn}.", null, s.pos);
                    foreach (var p in Members(s.tribe)) { p.Think(world.minute, flooded ? "The river took our home. Only mud where it stood." : fire ? "The fire ate our home! Only black sticks left." : "The wind threw our hut down. We must build again.", "lost home"); p.mood = Math.Max(0f, p.mood - 0.15f); }
                }
            }
        }

        void TickFires()
        {
            for (int fi = 0, fc = world.fires.Count; fi < fc; fi++)    // new wildfire spots join next minute
            {
                var f = world.fires[fi];
                if (!f.alive) continue;
                float burn = 1f;
                bool sheltered = false;
                foreach (var t in tribes) if (t.fire == f && t.homeStructure != null && Vec2.Dist(f.pos, t.homeStructure.pos) < 25) sheltered = true;
                if (world.raining && !sheltered && f.kind != FireKind.Kiln) burn = f.kind == FireKind.Wild ? 3f : 2f;
                if (f.kind == FireKind.Wild) SpreadWildfire(f);
                if (f.kind == FireKind.Camp && world.IsNight) burn *= 0.5f;   // banked embers at night
                f.fuelMinutes -= burn;
                if (f.fuelMinutes < 30)
                {
                    foreach (var t in tribes)
                        if (t.fire == f && t.woodpile > 0) { t.woodpile--; f.fuelMinutes += Items.Get(Item.Stick).fuelMinutes; }
                }
                if (f.fuelMinutes <= 0)
                {
                    f.alive = false;
                    foreach (var t in tribes)
                        if (t.fire == f)
                        {
                            t.fire = null;
                            if (world.minute - t.fireLitMinute > World.MinutesPerDay * 3 && world.Day - t.fireLostDay > 3)
                                chronicle.Add(world, EventKind.Danger, $"The fire of {t.name} has gone out.", null, f.pos);
                            t.fireLostDay = world.Day;
                            foreach (var p in alivePeople) if (p.alive && p.tribe == t.id && Vec2.Dist(p.pos, t.home) < 80) p.Think(world.minute, "The fire is dead. Only grey dust.", "firedied");
                        }
                }
            }
        }

        // ================================================================ people: body

        public bool IsAsleep(Person p) => p.action.kind == ActionKind.Sleep && p.action.arrived;

        public bool AtHome(Person p, float radius = 30f) => Vec2.Dist(p.pos, TribeOf(p).home) < radius;

        /// <summary>How warm a person actually feels, °C.</summary>
        [NonSerialized] readonly Dictionary<int, int> childFever = new Dictionary<int, int>();
        public static long FeverCases, FeverDeaths;

        /// <summary>The chance a child's fever ends in death: up to one in two left alone, about one in seven with ordinary care,
        /// much less with the mother by it, food, warmth and a healer; more for a child left without its mother.</summary>
        float ChildFeverRisk(Person p)
        {
            FeverCases++;
            float risk = 0.5f;
            var mo = Get(p.motherId);
            if (mo == null || !mo.alive) risk *= 1.5f;
            if (p.hunger > 0.6f) risk *= 1.5f; else if (p.hunger < 0.35f) risk *= 0.85f;
            if (p.bodyHeat > 0.3f) risk *= 1.4f;
            if (world.Season == Season.Winter) risk *= 1.15f;
            // what was done for the child shows in how far the fever has come down by now
            risk *= 0.55f + Math.Min(1f, p.sickness) * 0.9f;
            if (TribeHas(p, Idea.Medicine)) risk *= 0.85f;
            if (TribeHas(p, Idea.Herbalism)) risk *= 0.8f;
            if (TribeHas(p, Idea.Pottery)) risk *= 0.9f;         // boiled water and broth
            if (TribeHas(p, Idea.Vaccines)) risk *= 0.3f;
            if (TribeHas(p, Idea.Antibiotics)) risk *= 0.4f;
            risk *= DiseaseFactor(p.tribe) * (1.3f - p.genes.resilience * 0.6f);
            return Math.Min(0.8f, risk);
        }

        public float FeltTemperature(Person p)
        {
            float t = world.TemperatureAt(p.pos);
            // a baby held against its mother, inside her wrap, shares her warmth
            if (p.Stage == LifeStage.Baby)
            {
                var mom = Get(p.motherId);
                if (mom != null && mom.alive && Vec2.SqrDist(mom.pos, p.pos) < 4f) t += mom.wearsClothes ? 12f : 7f;
            }
            var tribe = TribeOf(p);
            bool inCave = tribe.homeStructure != null && tribe.homeStructure.kind == StructureKind.Cave && Vec2.Dist(p.pos, tribe.homeStructure.pos) < 18;
            if (!inCave)
            {
                var cave = world.NearestStructure(p.pos, StructureKind.Cave, 18) ?? world.NearestStructure(p.pos, StructureKind.Shelter, 10);
                if (cave != null) inCave = true;
            }
            if (inCave) t = MathUtil.Lerp(t, 12f, 0.8f);
            else
            {
                Structure home = null;
                foreach (var st in world.structures) if (st.IsHome && st.kind != StructureKind.Cave && st.Complete && Vec2.SqrDist(st.pos, p.pos) < 100) { home = st; break; }
                if (home != null) t = MathUtil.Lerp(t, home.kind == StructureKind.StoneHouse ? 16f : 14f, home.kind == StructureKind.Hut ? 0.7f : 0.85f);
                else if (world.raining) t -= 4f;
            }
            var fire = world.NearestFire(p.pos, 30);
            if (fire != null)
            {
                float d = Vec2.Dist(fire.pos, p.pos);
                float heat = fire.kind == FireKind.Wild ? 10f : 16f;
                if (d < 8) t += heat; else t += heat * (1f - (d - 8f) / 22f);
            }
            if (p.wearsClothes) t += 10f + (TribeHas(p, Idea.BoneNeedles) ? 5f : 0f) + (p.clothesCloth ? 2f : 0f);
            // before anyone can make clothes, hunters still sleep under the raw furs of what they killed
            else if (IsAsleep(p) && TribeHas(p, Idea.Hunting)) t += 5f;
            if (p.Count(Item.Torch) > 0) t += 3f;
            if (p.action.kind != ActionKind.Sleep && p.action.kind != ActionKind.Idle && p.action.kind != ActionKind.Socialize) t += 3f;
            if (p.Stage == LifeStage.Baby) t = Math.Max(t, FeltTemperatureOf(Get(p.motherId)) + (p.AgeYears < 1.5f ? 8f : 4f));   // carried skin to skin, wrapped in the mother's arms and furs
            return t;
        }

        float FeltTemperatureOf(Person m) => m != null && m.alive ? FeltTemperatureNoBaby(m) : -50f;
        float FeltTemperatureNoBaby(Person m) { var s = m.Stage; return s == LifeStage.Baby ? 0 : FeltTemperature(m); }

        int HuddleCount(Person p)
        {
            int n = 0;
            foreach (var o in alivePeople) if (o != p && o.alive && Vec2.SqrDist(o.pos, p.pos) < 9f) n++;
            return n;
        }

        /// <summary>Nobody walks or sleeps in a fire. Whoever touches the flames is burned, cries out and jumps back.</summary>
        void FireContact(Person p, bool asleep)
        {
            if (p.onBoat) return;
            foreach (var f in world.fires)
            {
                if (!f.alive) continue;
                float r = f.kind == FireKind.Wild ? 5f : 0.7f;
                float d = Vec2.Dist(p.pos, f.pos);
                if (d >= r) continue;
                p.burn = Math.Min(1f, p.burn + (f.kind == FireKind.Wild ? 0.35f : 0.15f));
                p.injury = Math.Min(1f, p.injury + 0.05f);
                p.fear = Math.Max(p.fear, 0.6f);
                p.anger = Math.Min(1f, p.anger + 0.05f);
                p.React("pain");
                p.Think(world.minute, p.AgeYears < 6 ? "Hot! It bit me! Mama!" : "Aah! The fire bites my skin! Back, back!", "burnt");
                Vec2 away = d > 0.01f ? (p.pos - f.pos).Normalized : new Vec2((float)Math.Cos(p.id), (float)Math.Sin(p.id));
                p.pos = f.pos + away * (r + 0.7f);
                if (asleep) p.action.arrived = false;
                p.nextDecision = (int)Math.Min(p.nextDecision, world.minute + 1);
                return;
            }
        }

        /// <summary>Pain from the body; joy and anger fade with time; heat in the sun; love near the people one loves.</summary>
        void Feelings(Person p)
        {
            // Going out into the dark from a camp with a fire: take a burning branch along (wolves keep away from it).
            if (world.IsDark && p.AgeYears >= 10 && p.Count(Item.Torch) == 0 && p.Knows(Idea.FireKeeping))
            {
                var tt = TribeOf(p);
                if (tt.HasFire && Vec2.SqrDist(p.pos, tt.fire.pos) < 12f * 12f && Vec2.SqrDist(p.action.target, p.pos) > 40f * 40f) p.Add(Item.Torch);
            }
            else if (!world.IsDark && p.Count(Item.Torch) > 0 && TribeOf(p).HasFire && world.minute % 30 == 0) p.Remove(Item.Torch);     // burnt out by morning
            // A deep wound heals into a scar.
            if (p.injury - p.lastInjury > 0.2f && p.scars < 9) p.scars++;
            p.lastInjury = p.injury;
            // A deep wound left dirty can fester into a fever (less with medicine known, washed in boiled water later on).
            if (p.injury > 0.4f && p.sickness < 0.3f && world.minute % 360 == p.id % 360)
            {
                float care = p.Knows(Idea.Medicine) ? 0.5f : 1f;
                if (p.Knows(Idea.Herbalism)) care *= 0.5f;
                if (rng.Chance(0.06f * care * (1.2f - p.genes.resilience * 0.5f)))
                {
                    p.sickness = Math.Min(1f, p.sickness + 0.45f);
                    p.Think(world.minute, "The wound is hot and red. Fever is in me.", "woundfever");
                    if (p.IsAdult) chronicle.Add(world, EventKind.Danger, $"{p.name}'s wound has turned to fever.", p);
                }
            }
            if (world.minute % World.MinutesPerDay == 0) p.immunity = Math.Max(0f, p.immunity - 1f / (World.DaysPerYear * 8f));
            if (world.minute % 5 == (p.id % 5))
            {
                // Heat: hot air, the midday sun on bare skin, hard work. Shade, water and evening cool it.
                float tAir = world.TemperatureAt(p.pos);
                bool sun = !world.raining && world.HourOfDay > 10 && world.HourOfDay < 17;
                bool shade = world.BiomeAt(p.pos) == Biome.Forest || (TribeOf(p).homeStructure != null && Vec2.Dist(p.pos, TribeOf(p).homeStructure.pos) < 10);
                bool working = !IsAsleep(p) && p.action.kind != ActionKind.Idle && p.action.kind != ActionKind.Socialize && p.action.kind != ActionKind.WarmUp;
                float felt = tAir + (sun && !shade ? 5f : 0f) + (working ? 3f : 0f) + (p.wearsClothes ? 2f : 0f);
                float wantHeat = MathUtil.Clamp01((felt - 27f) / 10f);
                if (world.IsWaterAt(p.pos)) wantHeat = 0f;
                float hb = p.heat;
                p.heat = MathUtil.Clamp01(p.heat + (wantHeat - p.heat) * 0.15f);
                if (p.heat > 0.2f) p.thirst = Math.Min(1f, p.thirst + p.heat * 0.004f);
                if (p.heat > 0.55f && hb <= 0.55f) p.Think(world.minute, "The sun burns. Sweat runs into my eyes. Shade... water.", "hot");
                // Love: the partner, the children, the parents close by.
                float best = 0f; string who = null;
                foreach (var o in Members(p.tribe))
                {
                    if (o == p || !o.alive) continue;
                    bool family = o.id == p.partnerId || o.motherId == p.id || o.fatherId == p.id || p.motherId == o.id || p.fatherId == o.id;
                    float aff = p.Affinity(o.id) + (family ? 0.5f : 0f);
                    if (aff < 0.3f) continue;
                    float near = Vec2.Dist(o.pos, p.pos) < 15f ? 1f : 0.35f;
                    float v = MathUtil.Clamp01(aff) * near;
                    if (v > best) { best = v; who = o.name; }
                }
                float lb = p.love;
                p.love = MathUtil.Clamp01(p.love + (best - p.love) * 0.2f);
                p.lovedName = who;
                if (p.love > 0.6f && lb <= 0.6f && who != null) p.Think(world.minute, $"{who} is near. My heart is warm.", "love");
            }
            float need = Math.Max(p.hunger, p.thirst) > 0.9f ? (Math.Max(p.hunger, p.thirst) - 0.9f) * 5f : 0f;
            float target = Math.Max(Math.Max(p.burn, p.injury * 0.9f), Math.Max(p.sickness * 0.6f, Math.Max(need * 0.5f, p.bodyHeat > 0.45f ? p.bodyHeat * 0.6f : 0f)));
            if (p.pregnant && world.Day - p.conceivedDay > 260) target = Math.Max(target, 0.35f);
            float before = p.pain;
            p.pain = MathUtil.Clamp01(p.pain + (target - p.pain) * 0.05f);
            if (p.pain > 0.45f && before <= 0.45f) { p.React("pain"); p.Think(world.minute, p.burn > 0.3f ? "My skin burns where the fire touched it." : p.injury > 0.3f ? "It hurts. Every step hurts." : p.sickness > 0.3f ? "My body aches all over." : "I hurt. I need rest.", "pain"); }
            p.anger = Math.Max(0f, p.anger - 0.0015f);
            p.joy = Math.Max(0f, p.joy - 0.001f);
        }

        /// <summary>A happy moment: shows on the face and the body, lifts the mood.</summary>
        public void Rejoice(Person p, float amount, string thought = null, string key = null)
        {
            if (p == null || !p.alive) return;
            p.joy = Math.Min(1f, p.joy + amount);
            p.mood = Math.Min(1f, p.mood + amount * 0.3f);
            p.React("joy");
            if (thought != null) p.Think(world.minute, thought, key);
        }

        string FindWaterDbg(Person p) { var t = TribeOf(p); return $"stock {t.Stock(Item.FreshWater)} carry {p.Count(Item.FreshWater)} pots {p.Count(Item.ClayPot)}"; }
        public static bool DebugDeaths = Environment.GetEnvironmentVariable("EVO_DBG") == "1";
        void TickPerson(Person p)
        {
            if (DebugDeaths && world.minute % 30 == 0 && p.thirst > 0.9f) Console.WriteLine($"   STK Y{world.Year} D{world.DayOfYear} h{world.HourOfDay:0.0} {p.name} pos {p.pos.x:0.0},{p.pos.y:0.0} b {world.BiomeAt(p.pos)} h {world.HeightAt(p.pos):0.0} walk {world.IsWalkable(p.pos)} act {p.action.kind} arr {p.action.arrived} tgt {p.action.target.x:0},{p.action.target.y:0} tb {world.BiomeAt(p.action.target)}");
            p.ageDays += 1f / World.MinutesPerDay;
            bool asleep = IsAsleep(p);
            float kid = p.AgeYears < 10 ? 0.65f : 1f;

            // Needs
            float temp = world.TemperatureAt(p.pos);
            p.hunger = Math.Min(1f, p.hunger + 0.00058f * kid * (p.pregnant ? 1.2f : 1f) * (asleep ? 0.6f : 1f));
            p.thirst = Math.Min(1f, p.thirst + 0.0008f * (temp > 24 ? 1.35f : 1f) * (asleep ? 0.5f : 1f) * (world.raining && !asleep ? 0.5f : 1f));
            if (asleep) p.fatigue = Math.Max(0f, p.fatigue - 0.0019f);
            else p.fatigue = Math.Min(1f, p.fatigue + 0.00068f);
            p.fear = Math.Max(0f, p.fear - 0.004f);

            // Warmth
            if (world.minute % 5 == 0)
            {
                float felt = FeltTemperature(p);
                if (asleep) felt += Math.Min(3, HuddleCount(p)) * 2f;
                if (felt < 12f) p.bodyHeat = Math.Min(1f, p.bodyHeat + (12f - felt) * 0.00028f * (p.AgeYears < 3 ? 1.4f : 1f) * (1.3f - p.genes.resilience * 0.6f));
                else p.bodyHeat = Math.Max(0f, p.bodyHeat - 0.006f);
                p.cold = p.bodyHeat;
            }

            // Babies are carried and nursed by their mother.
            if (p.Stage == LifeStage.Baby)
            {
                var mom = Get(p.motherId);
                if (mom == null || !mom.alive) mom = FindWetNurse(p);
                if (mom != null)
                {
                    p.pos = mom.pos + new Vec2(0.4f, 0.2f);
                    if ((p.AgeYears < 1.5f || p.hunger > 0.4f) && mom.hunger < 0.85f && p.hunger > 0.2f) { p.hunger -= 0.002f; mom.hunger = Math.Min(1f, mom.hunger + 0.0006f); }
                    if (p.thirst > 0.2f && mom.thirst < 0.9f) { p.thirst -= 0.002f; mom.thirst = Math.Min(1f, mom.thirst + 0.0004f); }
                }
                else if (p.AgeYears < 1f)
                {
                    // No milk: someone carries the baby and feeds it water and chewed food, which keeps it alive only with luck.
                    var carer = people.FirstOrDefault(o => o.alive && o.tribe == p.tribe && o.IsAdult);
                    if (carer != null) { p.pos = carer.pos + new Vec2(0.4f, 0.2f); if (p.thirst > 0.2f) p.thirst -= 0.002f; }
                    p.hunger = Math.Min(1f, p.hunger + (carer != null ? 0.0004f : 0.0015f));
                    if (carer != null && p.hunger > 0.5f && world.minute % 120 == 0) BabyFedByTribe(p);
                }
                else if (world.minute % 120 == 0) BabyFedByTribe(p);
            }

            // Health
            float dmg = 0f;
            if (p.hunger >= 0.99f) dmg += 0.00005f;
            if (p.thirst >= 0.99f) dmg += 0.00025f;
            if (p.bodyHeat > 0.6f) dmg += (p.bodyHeat - 0.6f) * 0.0012f;
            if (p.sickness > 0) { dmg += p.sickness * 0.00022f; p.sickness = Math.Max(0, p.sickness - (asleep ? 0.0005f : 0.00025f) * (0.5f + p.genes.resilience)); }
            if (p.injury > 0) { dmg += p.injury * 0.00003f; p.injury = Math.Max(0, p.injury - (asleep ? 0.00015f : 0.00008f)); }
            // Burns heal over a couple of weeks; until then they hurt and slowly sap strength.
            if (p.burn > 0) { dmg += p.burn * 0.00004f; p.burn = Math.Max(0f, p.burn - (asleep ? 0.00009f : 0.00005f)); }
            FireContact(p, asleep);
            Feelings(p);
            if (dmg > 0) p.health -= dmg;
            else if (p.hunger < 0.7f && p.thirst < 0.7f && p.bodyHeat < 0.3f) p.health = Math.Min(1f, p.health + 0.0004f * (asleep ? 2f : 1f));

            if (p.health <= 0f)
            {
                string cause = p.thirst >= 0.99f ? "thirst" : p.bodyHeat > 0.6f ? "cold" : p.hunger >= 0.99f ? "starvation" : p.sickness > 0.2f ? "sickness" : p.injury > 0.2f ? "wounds" : "weakness";
                Die(p, cause);
                return;
            }

            if (p.Stage == LifeStage.Baby) return;

            // Torches burn down.
            if (p.Count(Item.Torch) > 0 && world.minute % 90 == 0 && rng.Chance(world.raining ? 0.6f : 0.25f))
            {
                p.Remove(Item.Torch);
                p.Think(world.minute, "The burning stick died in my hand.", "torchdied");
            }

            // Spoilage of carried food (checked hourly)
            if (world.minute % 60 == 0) SpoilCarried(p);

            Perceive(p);
            RunBrain(p);
        }

        Person FindWetNurse(Person baby)
        {
            foreach (var w in alivePeople)
                if (w.alive && w.tribe == baby.tribe && w.sex == Sex.Female && w.IsAdult && world.Day - w.lastBirthDay < 900 && w.id != baby.motherId)
                    return w;
            return null;
        }

        void BabyFedByTribe(Person baby)
        {
            var t = TribeOf(baby);
            if (baby.hunger > 0.4f)
            {
                foreach (var it in new[] { Item.Bread, Item.CookedFish, Item.CookedMeat, Item.BlueBerries, Item.Apples })
                    if (t.Take(it)) { baby.hunger = Math.Max(0, baby.hunger - Items.Get(it).kcal / 1200f); break; }
            }
            baby.thirst = Math.Max(0, baby.thirst - 0.3f);
            // Someone carries the toddler.
            foreach (var o in alivePeople) if (o.alive && o.tribe == baby.tribe && o.IsAdult) { baby.pos = o.pos + new Vec2(0.4f, 0.2f); break; }
        }

        void SpoilCarried(Person p)
        {
            foreach (var it in p.inventory.Keys.ToList())
            {
                var d = Items.Get(it);
                if (!d.spoils && !(d.isFood && d.spoilDays < 100)) continue;
                float chancePerHour = p.Count(it) / (d.spoilDays * 24f);
                if (rng.Chance(Math.Min(0.5f, chancePerHour))) p.Remove(it);
            }
        }

        // ================================================================ life & death

        public void Die(Person p, string cause)
        {
            if (DebugDeaths && (cause == "cold" || cause == "thirst")) { var t = TribeOf(p); var f = world.NearestFire(p.pos, 300); Console.WriteLine($"   DBG {cause} Y{world.Year} D{world.DayOfYear} h{world.HourOfDay:0} {p.name} age {p.AgeYears:0.0} air {world.TemperatureAt(p.pos):0} felt {FeltTemperature(p):0} asleep {IsAsleep(p)} act {p.action?.kind} {p.action?.reason} thought:{p.lastThoughtKey} thome {Vec2.Dist(p.pos, t.home):0} tgt {(p.action != null ? Vec2.Dist(p.pos, p.action.target) : -1):0} home {(t.homeStructure != null ? Vec2.Dist(p.pos, t.homeStructure.pos) : -1):0} fire {(f != null ? Vec2.Dist(p.pos, f.pos) : -1):0} fires {world.fires.Count(x => x.alive)} clothes {p.wearsClothes} hunger {p.hunger:0.00} thirst {p.thirst:0.00} water {(FindWaterDbg(p))}"); }
            if (!p.alive) return;
            p.alive = false;
            p.causeOfDeath = cause;
            p.diedDay = world.Day;
            deaths++;
            FuneralFor(p);
            string age = p.AgeYears < 1 ? $"{(int)(p.ageDays)} days old" : $"aged {(int)p.AgeYears}";
            chronicle.Add(world, EventKind.Death, $"{p.name} died of {cause}, {age}.", p);
            MaybeStatue(p);
            GreatDied(p);
            PassOn(p);
            if (epidemic && (cause.Contains("fever") || cause.Contains("sick") || cause.Contains("plague"))) epidemicDead++;
            Remember(p);
            if (p.partnerId >= 0) { var partner = Get(p.partnerId); if (partner != null && partner.partnerId == p.id) partner.partnerId = -1; }
            // Drop what they carried at home if close, otherwise it lies where they fell.
            if (AtHome(p, 60)) foreach (var kv in p.inventory) TribeOf(p).Put(kv.Key, kv.Value);
            p.inventory.Clear();

            foreach (var o in alivePeople)
            {
                if (!o.alive || o.tribe != p.tribe) continue;
                float aff = o.Affinity(p.id);
                bool kin = o.motherId == p.id || o.fatherId == p.id || p.motherId == o.id || p.fatherId == o.id || o.partnerId == p.id;
                if (kin || aff > 0.3f || Vec2.Dist(o.pos, p.pos) < 50)
                {
                    o.Think(world.minute, kin ? $"{p.name} does not wake. {p.Pronoun} is cold and still. Why?" : $"{p.name} is gone.", "death" + p.id);
                    o.Log($"{p.name} died");
                    o.loneliness = Math.Min(1f, o.loneliness + (kin ? 0.5f : 0.2f));
                }
            }

            // Grief
            foreach (var o in alivePeople)
                if (o.alive && (o.partnerId == p.id || o.motherId == p.id || o.fatherId == p.id || p.motherId == o.id || p.fatherId == o.id)) { o.grief = Math.Min(1f, o.grief + 0.6f); o.React("grief"); }
            OnDeathRituals(p);
            // Knowledge only lives in heads (unless it was written down).
            foreach (var idea in p.skills.Keys)
            {
                bool someoneKnows = people.Any(o => o.alive && o.Knows(idea)) || tribes.Any(t => t.written.Contains(idea));
                if (!someoneKnows)
                    chronicle.Add(world, EventKind.Lost, $"The knowledge of {Ideas.Name(idea).ToLower()} died with {p.name}.", p);
            }

            var tribe = TribeOf(p);
            if (!people.Any(o => o.alive && o.tribe == tribe.id) && tribe.townsfolk >= 20f) MoveInFromTown(tribe);   // the town lives on
            if (!people.Any(o => o.alive && o.tribe == tribe.id))
            {
                tribe.extinct = true;
                chronicle.Add(world, EventKind.Tribe, $"{tribe.name} are no more.", p);
            }
            if (Population == 0) chronicle.Add(world, EventKind.Milestone, "No humans remain. The island is quiet.");
        }

        void Bond(Person a, Person b, bool announce)
        {
            a.partnerId = b.id; b.partnerId = a.id;
            a.AddAffinity(b.id, 0.6f); b.AddAffinity(a.id, 0.6f);
            if (announce)
            {
                var bt = TribeOf(a);
                if (bt.era >= Era.NewStoneAge && TribeHas(bt.id, Idea.Myths))
                {
                    // a wedding: the band gathers, eats and sings for the new couple
                    chronicle.Add(world, EventKind.Bond, WeddingOf(bt.era, a.name, b.name), a);
                    PlanWedding(bt, a, b);
                    foreach (var o in Members(bt.id)) if (o != a && o != b && Vec2.Dist(o.pos, a.pos) < 200f) Rejoice(o, 0.2f, $"{a.name} and {b.name} are together now. A good day.", "wedding" + a.id);
                }
                else chronicle.Add(world, EventKind.Bond, $"{a.name} and {b.name} became a couple.", a);
                a.Think(world.minute, $"I want to stay near {b.name}. Always.");
                b.Think(world.minute, $"{a.name} sleeps beside me now.");
            }
        }

        /// <summary>Coefficient of kinship (probability two random alleles are identical by descent).</summary>
        public float Kinship(Person a, Person b, int depth = 0)
        {
            if (a == null || b == null || depth > 6) return 0f;
            if (a == b) return 0.5f * (1f + a.inbreeding);
            // Recurse through the younger one's parents.
            Person younger = a.bornDay >= b.bornDay ? a : b, other = younger == a ? b : a;
            var m = Get(younger.motherId); var f = Get(younger.fatherId);
            if (m == null && f == null) return 0f;
            return 0.5f * (Kinship(m, other, depth + 1) + Kinship(f, other, depth + 1));
        }

        readonly HashSet<int> deadAnimalsSeen = new HashSet<int>();
        /// <summary>For the headless checks: animals killed by hunters, by species.</summary>
        public static readonly int[] HuntKills = new int[16], WolfKills = new int[16], Births = new int[16];

        void Daily()
        {
            // animals that died before yesterday's tally are only a carcass now: drop them from the list
            if (world.animals.Count > 0)
            {
                world.animals.RemoveAll(a => !a.alive && deadAnimalsSeen.Contains(a.id));
                deadAnimalsSeen.Clear();
                foreach (var a in world.animals) if (!a.alive) deadAnimalsSeen.Add(a.id);
            }
            world.TickDaily(rng);
            var season = world.Season;
            if (world.DayOfYear == 0)
            {
                if (world.Year > 1) yearSummaries.Add(SummariseYear(world.Year - 1));
                chronicle.Add(world, EventKind.Info, $"Year {world.Year} begins. {Population} people live.");
                YearlyClimate();
                YearlyTowns();
                YearlyCulture();
                YearlyRecovery();
                YearlyPolitics();
                YearlyMigration();
                YearlyForestry();
                YearlyFaith();
                YearlySea();
                YearlyBreeding();
                YearlyRound6();
                YearlyRound7();
                YearlyRound8();
                YearlyRound9();
                YearlyRound10();
                YearlyRound11();
                YearlyRound12();
                YearlyRound13();
                YearlyRound14();
                YearlyRound15();
                YearlyRound16();
                YearlyRound17();
                YearlyRound18();
                YearlyRound19();
                foreach (var t in tribes) if (!t.extinct) ChooseLeader(t);
            }
            membersMinute = -1;
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                RefreshTribeKnowledge(t.id);
                if (TribeHas(t.id, Idea.Writing)) foreach (var p in Members(t.id)) foreach (var k in p.skills.Keys) t.written.Add(k);
                if (world.DayOfYear % 10 == 0) AssignRoles(t);
                DailyProduction(t);
                DailyBuild(t);
                MaybePaint(t);
                if (TribeHas(t.id, Idea.Myths) && rng.Chance(0.01f)) { var teller = Members(t.id).Where(p => p.Knows(Idea.Myths)).OrderBy(_ => rng.Value()).FirstOrDefault(); if (teller != null) TellMyth(teller, null); }
                // Fields grow better with farming knowledge
                float extra = FieldYield(t.id) - 1f;
                if (extra > 0 && (season == Season.Summer || season == Season.Spring))
                    foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Field && n.plantedByTribe == t.id) n.amount = Math.Min(n.max, n.amount + 2.5f * extra);
            }
            DailyDisasters();
            DailyFirsts();
            DailyTribeRelations();
            DailyStories();
            DailyCharacters();
            DailyPeople();
            DailyHardTimes();

            foreach (var p in people.ToList())
            {
                if (!p.alive) continue;

                // Aging and background dangers of a world without medicine.
                float y = p.AgeYears;
                float hazard = 0.00003f;
                if (y < 5) hazard += 0.0001f * (1.6f - p.genes.resilience) * (1f + p.inbreeding * 4f) * DiseaseFactor(p.tribe);
                if (y > 35) hazard += 0.00002f * (float)Math.Exp(0.085 * (y - 35)) * (1.6f - p.genes.longevity);
                if (p.hunger > 0.8f) hazard *= 2f;
                hazard *= 1.25f - p.genes.intelligence * 0.5f;       // clever people avoid more accidents
                // A tiny band looks after every member: the founders' lineage only survives if luck is on its side,
                // and the island we watch is one of the lucky ones.
                int band = Members(p.tribe).Count;
                if (band < 12) hazard *= 0.35f; else if (band < 25) hazard *= 0.65f;
                if (y < 16) p.nurture = Math.Min(15f, p.nurture + 0.0015f * (1 + (int)TribeOf(p).lexicon.stage) * (0.5f + p.genes.curiosity));
                // A child left behind on an islet when the boats went home is fetched: someone paddles back for them.
                if (y < 14 && !OnSameLand(p.pos, TribeOf(p).home))
                {
                    bool grownUpHere = false;
                    foreach (var o in alivePeople) if (o.alive && o.tribe == p.tribe && o.IsAdult && Vec2.SqrDist(o.pos, p.pos) < 1500f * 1500f && OnSameLand(o.pos, p.pos)) { grownUpHere = true; break; }
                    if (!grownUpHere)
                    {
                        var mo = Get(p.motherId);
                        var to = mo != null && mo.alive && OnSameLand(mo.pos, TribeOf(p).home) ? mo.pos : TribeOf(p).home;
                        p.pos = to + rng.InCircle(1.5f);
                        p.Think(world.minute, "They came back for me in the boat!", "relief");
                    }
                }
                // Small children: the background danger comes as a fever that lasts a few days. Whether the child
                // lives depends on care: the mother close, enough to eat, warmth, a healer with bark and herbs.
                if (y < 5 && !childFever.ContainsKey(p.id) && rng.Chance(hazard * 3f))
                {
                    p.sickness = Math.Max(p.sickness, 0.55f + rng.Value() * 0.35f);
                    childFever[p.id] = world.Day + 3 + rng.Range(0, 3);
                    p.Think(world.minute, "Hot... so hot. Mama.", "fever");
                    var mo = Get(p.motherId);
                    if (mo != null && mo.alive) mo.Think(world.minute, $"{p.name} is burning hot and will not eat.", "worry");
                    continue;
                }
                if (childFever.TryGetValue(p.id, out int ends) && world.Day >= ends)
                {
                    childFever.Remove(p.id);
                    if (rng.Chance(ChildFeverRisk(p)))
                    {
                        FeverDeaths++;
                        Die(p, "a childhood fever");
                        continue;
                    }
                    p.sickness = Math.Min(p.sickness, 0.1f);
                    p.immunity = Math.Min(1f, p.immunity + 0.2f);
                    var mo = Get(p.motherId);
                    if (mo != null && mo.alive) mo.Think(world.minute, $"The fever has left {p.name}. Cool again, and hungry.", "relief");
                    continue;
                }
                if (y >= 5 && rng.Chance(hazard))
                {
                    Die(p, y > 50 ? "old age" : rng.Chance(0.5f) ? "a fever" : "an accident");
                    continue;
                }

                // Birthdays
                if ((int)p.ageDays % World.DaysPerYear == 0 && p.ageDays > 1)
                {
                    int yy = (int)Math.Round(p.AgeYears);
                    if (yy == 15) chronicle.Add(world, EventKind.Info, $"{p.name} is now grown.", p);
                }

                // Pregnancy
                if (p.pregnant && world.Day - p.conceivedDay >= 270) GiveBirth(p);
                DailyFeelings(p);
                if (IsAsleep(p)) MaybeDream(p);
                p.carryBonus = CarryBonus(p);
                p.speedBonus = TribeHas(p, Idea.Riding) && p.IsAdult ? 1.4f : 1f;

                // Day summary for the mind writer, then reset.
                if (p.todayLog.Count > 0 && p.Stage != LifeStage.Baby) OnDayEnded?.Invoke(p);
                p.todayLog.Clear();
            }

            FormCouples();
            SpoilStores();
            if (world.DayOfYear % 30 == 0) foreach (var t in tribes) if (!t.extinct) UpdateSpeechStage(t);
            CheckTribeSplit();

            int pop = Population;
            peakPopulation = Math.Max(peakPopulation, pop);
            if (world.DayOfYear % 30 == 0 || world.Day % 30 == 0)
            {
                var c = chronicle.census;
                if (c.Count == 0 || c[c.Count - 1].year != world.Year || world.DayOfYear % 90 == 0)
                    c.Add((world.Year, pop, everDiscovered.Count));
            }
        }

        void FormCouples()
        {
            var single = people.Where(p => p.alive && p.AgeYears >= 16 && p.partnerId < 0).ToList();
            foreach (var a in single)
            {
                if (a.partnerId >= 0) continue;
                if (a.courting >= 0) { var cb = Get(a.courting); if (Court(a, single) && cb != null && cb.partnerId < 0) Bond(a, cb, true); continue; }
                if (world.Day < a.courtCool || !rng.Chance(0.04f + a.genes.sociability * 0.03f)) continue;
                Person best = null; float bestScore = float.MinValue;
                foreach (var b in single)
                {
                    if (b == a || b.partnerId >= 0 || b.sex == a.sex) continue;
                    if (Vec2.Dist(TribeOf(a).home, TribeOf(b).home) > 2500) continue;
                    float kin = Kinship(a, b);
                    if (kin >= 0.2f) continue;              // never parent/child or full siblings
                    float ageGap = Math.Abs(a.AgeYears - b.AgeYears);
                    float score = a.Affinity(b.id) + b.genes.intelligence * 0.25f + b.genes.strength * 0.1f - kin * 6f - ageGap * 0.03f + rng.Value() * 0.3f - (b.AgeYears > 45 ? 0.5f : 0);
                    if (score > bestScore) { bestScore = score; best = b; }
                }
                // most couples begin with a courtship: days of walking together and small gifts, then an answer
                if (best != null && a.courting < 0 && best.tribe == a.tribe && world.Day > 30 && rng.Chance(0.8f)) { BeginCourting(a, best); best = null; }
                if (best != null)
                {
                    Bond(a, best, true);
                    if (best.tribe != a.tribe)
                    {
                        var mover = a.sex == Sex.Female ? a : best;
                        var stay = mover == a ? best : a;
                        mover.tribe = stay.tribe;
                        chronicle.Add(world, EventKind.Tribe, $"{mover.name} leaves home to live with {TribeOf(stay).name}.", mover);
                    }
                }
            }
        }

        public void TryConceive(Person f)
        {
            if (f.sex != Sex.Female || f.pregnant || f.partnerId < 0) return;
            float y = f.AgeYears;
            if (y < 16 || y > 44) return;
            if (world.Day - f.lastBirthDay < (TribeHas(f, Idea.Planting) || TribeHas(f, Idea.Herding) ? 430 : 600)) return;      // still nursing
            var m = Get(f.partnerId);
            if (m == null || !m.alive) return;
            // Couples share a sleeping place most nights; checked once a day, so "together" means the same camp, not the same spot.
            if (Vec2.Dist(m.pos, f.pos) > 150 && !(Vec2.Dist(m.pos, TribeOf(m).home) < 200 && Vec2.Dist(f.pos, TribeOf(f).home) < 200)) return;
            if (f.health < 0.5f || f.hunger > 0.75f) return;
            float fert = (f.genes.fertility + m.genes.fertility) * 0.5f;
            float ageFactor = y > 38 ? 0.4f : y > 33 ? 0.75f : 1f;
            // town families have fewer children (the demographic turn), and the families we follow stay a watchable size:
            // without it the bands of a modern island grew to hundreds of simulated people
            var ft = TribeOf(f);
            if (InTown(ft))
            {
                int mem = Members(ft.id).Count;
                ageFactor *= mem > 32 ? 0.05f : mem > 22 ? 0.3f : 0.7f;
                if (alivePeople.Count > 160) ageFactor *= 0.25f;     // the whole island's followed families, kept watchable
            }
            if (rng.Chance(0.014f * (0.4f + fert * 1.2f) * ageFactor))
            {
                f.pregnant = true;
                f.conceivedDay = world.Day;
                f.pregnantById = m.id;
            }
        }

        void GiveBirth(Person mother)
        {
            mother.pregnant = false;
            mother.lastBirthDay = world.Day;
            var father = Get(mother.pregnantById);
            float inbreeding = Kinship(mother, father);
            float risk = 0.012f + (mother.AgeYears > 38 ? 0.02f : 0f) + (1f - mother.health) * 0.08f + (mother.hunger > 0.7f ? 0.02f : 0);
            if (world.NearestFire(mother.pos, 20) != null) risk *= 0.8f;

            var child = Spawn(rng.Chance(0.51f) ? Sex.Male : Sex.Female, 0, mother.tribe);
            string given = NameInLanguage(TribeOf(mother), child);
            if (given != null) { usedNames.Remove(child.name); child.name = given; usedNames.Add(given); }
            child.ageDays = 0;
            child.bornDay = world.Day;
            BornInHospital(child);
            child.motherId = mother.id;
            child.fatherId = father?.id ?? -1;
            child.inbreeding = inbreeding;
            child.genes = Genome.Inherit(mother.genes, father?.genes ?? mother.genes, inbreeding, rng);
            child.generation = Math.Max(mother.generation, father?.generation ?? 0) + 1;
            child.pos = mother.pos;
            child.hunger = 0.1f; child.thirst = 0.1f;
            child.immunity = mother.immunity * 0.5f;      // carried over in her milk for the first years
            births++;
            BabyHome(mother, child);

            var namesake = NamedAfter(child, mother, father);
            string parents = father != null ? $"{mother.name} and {father.name}" : mother.name;
            chronicle.Add(world, EventKind.Birth, $"{child.name} is born to {parents}." + (child.nameMeaning != null ? $" The name means \"{child.nameMeaning}\"." : "") + (inbreeding >= 0.06f ? " (close kin parents)" : ""), child);
            if (namesake != null)
                chronicle.Add(world, EventKind.Birth, namesake.Value.grand
                    ? (child.sex == Sex.Female ? $"{child.name} carries the name of her grandmother." : $"{child.name} carries the name of his grandfather.")
                    : (child.sex == Sex.Female ? $"{child.name} carries the name of a woman the band still talks about." : $"{child.name} carries the name of a man the band still talks about."), child);
            mother.Think(world.minute, $"Pain... then a small crying one. {child.name}. Mine.");
            Rejoice(mother, 0.7f);
            if (father != null && father.alive) Rejoice(father, 0.6f);
            mother.Log($"gave birth to {child.name}");
            if (father != null && father.alive) { father.Think(world.minute, $"A new small one: {child.name}. I must find more food now."); father.Log($"became father of {child.name}"); }
            foreach (var o in alivePeople) if (o.alive && o.tribe == mother.tribe && o != mother) o.AddAffinity(mother.id, 0.05f);

            if (rng.Chance(0.035f + inbreeding * 0.5f + (1f - mother.health) * 0.1f)) Die(child, "a hard birth");
            if (rng.Chance(risk)) Die(mother, "childbirth");
        }

        void SpoilStores()
        {
            foreach (var t in tribes)
            {
                int pots = t.Stock(Item.ClayPot);
                foreach (var it in t.store.Keys.ToList())
                {
                    var d = Items.Get(it);
                    if (!d.isFood && !d.spoils && it != Item.Hide) continue;
                    int c = t.Stock(it);
                    float rate = 1f / d.spoilDays * SpoilFactor(t, it);
                    if (pots > 0 && (it == Item.WildGrain || it == Item.Hazelnuts || it == Item.Bread || it == Item.Roots)) rate *= Math.Max(0.25f, 1f - pots * 0.15f);
                    if (world.Season == Season.Winter) rate *= 0.6f;
                    float expected = c * rate;
                    int lost = (int)expected + (rng.Chance(expected - (int)expected) ? 1 : 0);
                    if (lost > 0) t.Take(it, Math.Min(c, lost));
                }
            }
        }

        // ================================================================ social life

        void EveningGathering()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var here = people.Where(p => p.alive && p.tribe == t.id && Vec2.Dist(p.pos, t.home) < 60).ToList();
                if (here.Count == 0) continue;

                // Share food: everyone brings what they carry into the store, then the hungriest eat first.
                foreach (var p in here)
                    foreach (var it in p.inventory.Keys.ToList())
                        if (Items.Get(it).isFood) { t.Put(it, p.Count(it)); p.inventory.Remove(it); }
                foreach (var p in here.OrderByDescending(x => x.hunger + (x.AgeYears < 10 ? 0.3f : 0)))
                {
                    int guard = 0;
                    while (p.hunger > 0.3f && guard++ < 6)
                    {
                        Item food = BestStoreFood(p, t);
                        if (food == Item.None) break;
                        t.Take(food);
                        Consume(p, food, true);
                    }
                }

                // Talk, bond, teach.
                foreach (var a in here)
                {
                    a.loneliness = Math.Max(0, a.loneliness - 0.3f);
                    foreach (var b in here)
                        if (a != b && rng.Chance(0.3f)) a.AddAffinity(b.id, 0.01f + a.genes.sociability * 0.02f);
                }
                Teach(here);
                ShareFoodBeliefs(here);
                ShareMaps(here);
                EveningFestival(t, here);
                // Talking by the fire sparks ideas.
                foreach (var p in here) if (p.IsAdult && rng.Chance(0.35f + (int)t.lexicon.stage * 0.08f)) TryInsight(p);
            }

            // Night: couples sleep together.
            foreach (var p in alivePeople) if (p.alive && p.sex == Sex.Female) TryConceive(p);
        }

        public Item BestStoreFood(Person p, Tribe t)
        {
            Item best = Item.None; float bestScore = 0;
            foreach (var kv in t.store)
            {
                var d = Items.Get(kv.Key);
                if (!d.isFood || kv.Value <= 0) continue;
                var belief = p.Belief(kv.Key);
                if (belief == FoodBelief.Harmful) continue;
                float score = d.kcal / 1000f + (belief == FoodBelief.Safe ? 1f : 0f) + (d.spoils ? 0.3f : 0);
                if (belief == FoodBelief.Unknown && p.hunger < 0.85f) continue;
                if (score > bestScore) { bestScore = score; best = kv.Key; }
            }
            return best;
        }

        void Teach(List<Person> group)
        {
            foreach (var teacher in group)
            {
                if (teacher.AgeYears < 8 || teacher.skills.Count == 0) continue;
                if (!rng.Chance(0.25f + teacher.genes.sociability * 0.4f)) continue;
                // Prefer own children, then the young, then anyone.
                var learners = group.Where(l => l != teacher && l.AgeYears >= 4).OrderByDescending(l =>
                    (l.motherId == teacher.id || l.fatherId == teacher.id ? 2f : 0f) + (l.AgeYears < 16 ? 1f : 0f) + teacher.Affinity(l.id) + rng.Value()).ToList();
                foreach (var l in learners)
                {
                    var unknown = teacher.skills.Where(kv => !l.Knows(kv.Key) && kv.Value > 0.15f).Select(kv => kv.Key).ToList();
                    if (unknown.Count == 0) continue;
                    var idea = rng.Pick(unknown);
                    var lex = TribeOf(teacher).lexicon;
                    string word = Speak(teacher, ConceptOf(idea), true);
                    float chance = 0.22f * l.LearnRate * (0.5f + teacher.Skill(idea)) * lex.TeachBonus * (word != null ? 1.2f : 0.85f);
                    if (rng.Chance(chance))
                    {
                        Learn(l, idea, 0.08f + teacher.Skill(idea) * 0.15f, $"taught by {teacher.name}");
                        l.Story(idea, $"{When}: {teacher.name} showed me" + (word != null ? $", saying \"{word}\"" : " with hands and grunts"));
                        if (word != null) l.Think(world.minute, $"\"{word}\"... {teacher.name} says it and shows me. Now I understand.", "taughtword" + idea);
                        teacher.AddAffinity(l.id, 0.03f); l.AddAffinity(teacher.id, 0.05f); teacher.taught++;
                        teacher.Log($"showed {l.name} how to do {Ideas.Name(idea).ToLower()}");
                    }
                    else if (teacher.skills.ContainsKey(idea) && l.skills.ContainsKey(idea) == false)
                        l.Think(world.minute, $"{teacher.name} shows me {Ideas.Name(idea).ToLower()}. My hands don't understand yet.", "teachfail");
                    break;
                }
            }
        }

        void ShareFoodBeliefs(List<Person> group)
        {
            foreach (var a in group)
                foreach (var kv in a.foodBeliefs)
                    foreach (var b in group)
                    {
                        if (a == b || b.Belief(kv.Key) != FoodBelief.Unknown || kv.Value == FoodBelief.Unknown) continue;
                        float chance = (kv.Value == FoodBelief.Harmful ? 0.5f : 0.3f) * TribeOf(a).lexicon.TeachBonus;   // warnings spread fast
                        if (rng.Chance(chance * (0.5f + a.genes.sociability)))
                        {
                            b.foodBeliefs[kv.Key] = kv.Value;
                            if (kv.Value == FoodBelief.Harmful)
                            {
                                string w = Speak(a, Items.Name(kv.Key), true);
                                string bad = Speak(a, "bad, makes sick", true);
                                string said = w != null ? $"\"{w}{(bad != null ? " " + bad : "")}!\" " : "";
                                b.Think(world.minute, $"{said}{a.name} holds the belly and points at the {Items.Name(kv.Key)}. I will not eat them.", "warn" + kv.Key);
                            }
                        }
                    }
        }

        readonly HashSet<int> campMap = new HashSet<int>();

        void ShareMaps(List<Person> group)
        {
            // People describe places they found (food, water, stones): everyone hears a little of what the camp knows.
            campMap.Clear();
            foreach (var a in group) campMap.UnionWith(a.knownNodes);
            foreach (var b in group)
            {
                if (b.knownNodes.Count >= campMap.Count) continue;
                int shared = 0;
                foreach (var id in campMap)
                    if (b.knownNodes.Add(id) && ++shared > 40 * Math.Min(4, group.Count / 4 + 1)) break;
            }
        }

        public void Learn(Person p, Idea idea, float skill, string how)
        {
            if (p.Knows(idea)) { p.skills[idea] = Math.Min(1f, p.skills[idea] + skill * 0.5f); return; }
            p.skills[idea] = MathUtil.Clamp(skill, 0.05f, 1f);
            if (p.AgeYears < 16) p.nurture = Math.Min(15f, p.nurture + 0.6f * (1f - p.nurture / 15f));
            if (how == "discovered") p.Story(idea, $"{When}: I understood it myself!");
            else if (how.StartsWith("watching")) p.Story(idea, $"{When}: learned by {how}");
            p.learnedDay[idea] = world.Day;
            p.learnedFrom[idea] = how;
            p.Log($"learned {Ideas.Name(idea).ToLower()} ({how})");
            if (how != "discovered")
                chronicle.Add(world, EventKind.Learned, $"{p.name} learned {Ideas.Name(idea).ToLower()}, {how}.", p);
        }

        // ================================================================ tribes

        void CheckTribeSplit()
        {
            if (world.Day % 30 != 0) return;
            foreach (var t in tribes.ToList())
            {
                if (t.extinct) continue;
                var members = people.Where(p => p.alive && p.tribe == t.id).ToList();
                // Bands split; farming villages and towns hold together much longer.
                int splitAt = t.era == Era.OldStoneAge ? 30 : t.era == Era.NewStoneAge ? 55 : 90;
                if (members.Count < splitAt) continue;
                int capacity = (t.homeStructure?.capacity ?? 0) + world.structures.Count(s => s.kind == StructureKind.Hut && s.tribe == t.id) * 4;
                if (members.Count < capacity + 6 && members.Count < splitAt + 10) continue;

                // A young couple leads a group away to find a new home.
                var leader = members.Where(p => p.partnerId >= 0 && p.AgeYears >= 18 && p.AgeYears < 35).OrderByDescending(p => p.genes.curiosity + rng.Value() * 0.3f).FirstOrDefault();
                if (leader == null) continue;
                var leavers = new HashSet<Person> { leader };
                var partner = Get(leader.partnerId); if (partner != null) leavers.Add(partner);
                foreach (var m in members) if (leavers.Contains(Get(m.motherId)) || leavers.Contains(Get(m.fatherId))) leavers.Add(m);
                foreach (var m in members.Where(m => m.partnerId >= 0 && !leavers.Contains(m) && m.genes.curiosity > 0.5f).Take(2))
                {
                    leavers.Add(m); var mp = Get(m.partnerId); if (mp != null) leavers.Add(mp);
                    foreach (var k in members) if (k.motherId == m.id || k.fatherId == m.id) leavers.Add(k);
                }
                if (leavers.Count < 7 || members.Count - leavers.Count < 12) continue;

                Vec2 home = FindNewHome(t.home);
                // a rock shelter someone has found, still free, makes a ready home
                Structure shelter = null;
                foreach (var st in world.structures)
                    if (st.kind == StructureKind.Shelter && st.ruinFound && st.tribe < 0 && Vec2.Dist(st.pos, t.home) < 2500f) { shelter = st; break; }
                if (shelter != null) { home = shelter.pos; shelter.tribe = tribes.Count; }
                var nt = new Tribe { id = tribes.Count, name = $"{leader.name}'s People", home = home, foundedDay = world.Day, era = t.era, homeStructure = shelter };
                foreach (var w in t.lexicon.words.Values) nt.lexicon.words[w.concept] = new Word { concept = w.concept, sound = w.sound, coinedBy = w.coinedBy, coinedDay = w.coinedDay, uses = 1 };
                nt.lexicon.stage = t.lexicon.stage;
                nt.written.UnionWith(t.written);
                foreach (var m in t.myths) nt.myths.Add(m);
                tribes.Add(nt);
                SplitBeliefs(t, nt);
                nt.rule = t.rule == Rule.Kingdom ? Rule.Chiefdom : t.rule;      // the ones who leave a crown behind follow a chief of their own
                relations[(t.id, nt.id)] = 0.6f;
                foreach (var it in t.store.Keys.ToList()) { int half = t.Stock(it) / 3; if (half > 0) { t.Take(it, half); nt.Put(it, half); } }
                bool canMakeFire = leavers.Any(p => p.Knows(Idea.FireBySparks) || p.Knows(Idea.FireByFriction));
                foreach (var p in leavers)
                {
                    p.tribe = nt.id;
                    p.action = new PersonAction { kind = ActionKind.GoHome, target = home, reason = "new home" };
                    p.Think(world.minute, "Too many mouths here. We walk to a new place, near water.");
                }
                if (t.HasFire && !canMakeFire) { leader.Add(Item.Torch); }
                chronicle.Add(world, EventKind.Tribe, $"The people have grown too many. {leader.name} leads {leavers.Count} people away to found {nt.name}.", leader, home);
            }
        }

        Vec2 FindNewHome(Vec2 from)
        {
            Vec2 best = from; float bestScore = float.MinValue;
            // With boats, an empty island is a fine new home.
            if (tribes.Any(tr => TribeHas(tr.id, Idea.Boats)))
                foreach (var il in world.islets)
                    if (!tribes.Any(tr => !tr.extinct && Vec2.Dist(tr.home, il.center) < il.radius * 1.5f) && rng.Chance(0.5f))
                        return world.NearLand(il.center, il.radius * 0.4f);
            for (int i = 0; i < 800; i++)
            {
                Vec2 p = world.NearLand(from, 2200);
                float d = Vec2.Dist(p, from);
                if (d < 900) continue;
                bool tooClose = tribes.Any(t => !t.extinct && Vec2.Dist(t.home, p) < 800);
                if (tooClose) continue;
                float water = float.MaxValue;
                foreach (var pd in world.ponds) water = Math.Min(water, Vec2.Dist(pd.center, p) - pd.radius);
                var b = world.BiomeAt(p);
                float score = -water * 0.01f + (b == Biome.Forest ? 1 : b == Biome.Grassland ? 1.5f : 0) - d * 0.0005f + rng.Value();
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }
    }
}
