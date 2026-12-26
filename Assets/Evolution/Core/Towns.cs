using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// From village to city to the stars. The families the observer follows are only a few of the people: once a band
    /// farms, builds in stone and writes, a town grows around it whose people are counted, not simulated one by one.
    /// Their numbers carry the later ages (an atomic physicist needs a city behind them), their power stations warm the
    /// sky, and their weapons grow until a war could end everything.
    /// </summary>
    public partial class Simulation
    {
        /// <summary>A first that the world should see: the first flight, the first broadcast, the first launch.</summary>
        public event Action<Idea, Tribe> OnFirst;
        /// <summary>A nuclear war: attacker, victim.</summary>
        public event Action<Tribe, Tribe> OnAtomicWar;

        /// <summary>One line a year for the world graphs: year, everyone in towns, carbon, sea rise, number of towns.</summary>
        public readonly List<(int year, float town, float carbon, float sea, int towns)> worldHistory = new List<(int, float, float, float, int)>();
        public bool transcended;
        public int transcendedYear = -1;
        readonly HashSet<int> carbonWarnings = new HashSet<int>();

        /// <summary>How many people a town can feed and house with what its people know.</summary>
        public float TownCapacity(int tribe)
        {
            bool H(Idea i) => TribeHas(tribe, i);
            float k = 0f;
            // farming villages feed far more people than a band of foragers; every step after that multiplies it
            if (H(Idea.Granary) && H(Idea.Planting)) k = 40f;
            if (H(Idea.Plough)) k = 90f;
            if (H(Idea.Irrigation)) k *= 1.4f;
            if (H(Idea.Masonry) && H(Idea.Writing)) k = Math.Max(k, 220f);
            if (H(Idea.Ironworking)) k = 500f;
            if (H(Idea.Watermill)) k = 1500f;
            if (H(Idea.Printing)) k = 3500f;
            if (H(Idea.SteamPower)) k = 8000f;
            if (H(Idea.Steel)) k = 25000f;
            if (H(Idea.Combustion)) k = 50000f;
            if (H(Idea.Cars)) k = 150000f;
            if (H(Idea.Computers)) k = 450000f;
            if (H(Idea.Robotics) || H(Idea.FusionPower)) k = 1200000f;
            if (H(Idea.SpaceStations)) k = 2500000f;
            if (H(Idea.OrbitalRing)) k = 20000000f;
            if (H(Idea.Antibiotics)) k *= 1.3f;
            return k;
        }

        /// <summary>Energy each townsperson uses, by age (1 = a modern city).</summary>
        static float EnergyPerHead(Era e) => e switch
        {
            Era.Industry => 0.15f, Era.EnginesAndWires => 0.45f, Era.Modern => 1f, Era.Information => 1.3f,
            Era.NearFuture => 1.6f, Era.SpaceAge => 2.2f, Era.FarBeyond => 3f, _ => 0f
        };

        /// <summary>Once a year: towns grow or shrink, power is burned, the sky keeps the smoke, the towns invent.</summary>
        void YearlyTowns()
        {
            float totalDirty = 0f;
            foreach (var t in tribes)
            {
                if (t.extinct) { t.townsfolk = 0f; continue; }
                float k = TownCapacity(t.id);
                // Real towns grow slowly until medicine and machines: about half a percent a year, then a few percent.
                // villages grew by a percent or two a year where food was sure; medicine and machines push it higher
                float r = 0.015f;
                if (TribeHas(t.id, Idea.Plough)) r += 0.005f;
                if (TribeHas(t.id, Idea.Herbalism)) r += 0.003f;
                if (TribeHas(t.id, Idea.Vaccines)) r += 0.008f;
                if (TribeHas(t.id, Idea.Antibiotics)) r += 0.008f;
                if (TribeHas(t.id, Idea.SteamPower)) r += 0.006f;
                if (TribeHas(t.id, Idea.GeneEditing)) r += 0.004f;
                if (k <= 0f) { t.townsfolk = Math.Max(0f, t.townsfolk * 0.9f); continue; }
                if (t.townsfolk < 4f) t.townsfolk = Math.Min(k, 4f + Members(t.id).Count * 0.5f);
                float growth = r * t.townsfolk * (1f - t.townsfolk / k);
                // Country people move in: the island's farms and hamlets (not simulated one by one) send their young
                // to the town, more once it has mills, print shops and, above all, factories.
                float migrants = (TribeHas(t.id, Idea.Writing) ? 0.5f : 0f) + (TribeHas(t.id, Idea.Watermill) ? 1.5f : 0f)
                               + (TribeHas(t.id, Idea.Printing) ? 3f : 0f) + (TribeHas(t.id, Idea.SteamPower) ? 10f : 0f);
                growth += migrants * Math.Max(0f, 1f - t.townsfolk / k);
                if (world.drought) growth -= t.townsfolk * 0.01f * (TribeHas(t.id, Idea.Irrigation) ? 0.3f : 1f);
                if (epidemic) growth -= t.townsfolk * (TribeHas(t.id, Idea.Antibiotics) ? 0.002f : TribeHas(t.id, Idea.Vaccines) ? 0.01f : 0.04f);
                // A hot world costs harvests and lives
                float w = world.Warming;
                if (w > 1.5f) growth -= t.townsfolk * 0.004f * (w - 1.5f);
                t.townsfolk = Math.Max(0f, t.townsfolk + growth);

                // Power: steam and engines burn coal and oil; clean power takes over once it exists.
                if (TribeHas(t.id, Idea.SteamPower) && t.dirtyPower <= 0f) t.dirtyPower = 1f;
                float target = t.dirtyPower;
                if (TribeHas(t.id, Idea.NuclearFission)) target = Math.Min(target, 0.85f);
                if (TribeHas(t.id, Idea.SolarPower) || TribeHas(t.id, Idea.WindPower)) target -= 0.025f * (0.6f + t.greenMind);
                if (TribeHas(t.id, Idea.FusionPower)) target -= 0.12f;
                if (world.Warming > 1f && TribeHas(t.id, Idea.Satellites)) target -= 0.01f * world.Warming;   // they can measure it now
                float before = t.dirtyPower;
                t.dirtyPower = MathUtil.Clamp(target, TribeHas(t.id, Idea.FusionPower) ? 0f : 0.03f, 1f);
                if (before > 0.5f && t.dirtyPower <= 0.5f) chronicle.Add(world, EventKind.Milestone, $"{t.name} now make more of their power from sun and wind than from smoke.", null, t.home);
                if (before > 0.05f && t.dirtyPower <= 0.05f) chronicle.Add(world, EventKind.Milestone, $"The last smokestack of {t.name} went cold. Their power is clean.", null, t.home);
                // a big town does not burn in proportion to its size (shared power stations, trains, flats)
                float dirty = (float)Math.Pow(Math.Max(0f, t.townsfolk), 0.7) * EnergyPerHead(t.era) * t.dirtyPower;
                // coal towns are the smokiest, whatever their size
                t.smoke = MathUtil.Clamp01(dirty / 1500f + (t.era == Era.Industry || t.era == Era.EnginesAndWires ? 0.35f : 0f) * t.dirtyPower);
                totalDirty += dirty;

                TownInsight(t);
                TownRefill(t);
            }
            TownColonies();
            AgeDisasters();
            worldHistory.Add((world.Year, tribes.Where(x => !x.extinct).Sum(x => x.townsfolk), world.carbon, world.seaRise, tribes.Count(x => !x.extinct)));

            // The sky keeps the carbon; forests and seas slowly take it back.
            world.carbon = Math.Max(0f, world.carbon * 0.996f + totalDirty * 4e-4f);
            float wm = world.Warming;
            foreach (var (deg, text) in new[] { (0.5f, "The old people say the winters were colder when they were young. The thermometers agree."),
                                                (1.0f, "The world is a full degree warmer than before the engines. Summers burn and storms grow fiercer."),
                                                (2.0f, "Two degrees warmer. The sea creeps up the beaches; harvests fail in the hot years."),
                                                (3.0f, "Three degrees. The island is changing faster than its forests can follow.") })
            {
                int key = (int)(deg * 10);
                if (wm >= deg && carbonWarnings.Add(key)) chronicle.Add(world, EventKind.Nature, text);
                if (wm < deg - 0.3f && carbonWarnings.Remove(key) && deg >= 1f) chronicle.Add(world, EventKind.Milestone, $"The air is cleaner and the warming is falling back below {deg:0} degrees.");
            }
            // the sea rises slowly while the world is warm: about 3 mm a year per degree, faster once the great ice melts
            float rise = Math.Max(0f, wm) * 0.003f + Math.Max(0f, wm - 2f) * 0.012f;
            float seaBefore = world.seaRise;
            world.seaRise = Math.Min(8f, world.seaRise + rise);
            foreach (var mark in new[] { 0.25f, 0.5f, 1f, 2f, 4f })
                if (seaBefore < mark && world.seaRise >= mark)
                    chronicle.Add(world, EventKind.Nature, mark < 1f ? $"The sea has risen {mark * 100:0} cm. High tides now reach the old beach huts." : $"The sea has risen {mark:0} m. Low fields by the shore are lost to the salt water.");
            if (world.seaRise > 0.5f)
                foreach (var n in world.nodes)
                    if (n.alive && n.kind == NodeKind.Field && world.HeightAt(n.pos) < World.SeaLevel + world.seaRise + 1f) n.alive = false;
            AtomicDanger();
        }

        /// <summary>A disaster of the age happened to a town: "plague", "accident", "blackout", "pandemic".</summary>
        public event Action<string, Tribe> OnDisaster;

        /// <summary>A crowded town sends people out to found a new one on open land elsewhere: the islands fill with towns
        /// that become neighbours, partners or rival nations.</summary>
        void TownColonies()
        {
            int live = tribes.Count(t => !t.extinct);
            if (live >= 7) return;
            foreach (var t in tribes.ToList())
            {
                if (t.extinct || t.townsfolk < 1500f || t.era < Era.IronAge || !rng.Chance(0.06f)) continue;
                // the farthest good land from every town
                Vec2 best = t.home; float bestScore = 0f;
                for (int k = 0; k < 60; k++)
                {
                    var q = new Vec2(rng.Range(200f, World.Size - 200f), rng.Range(200f, World.Size - 200f));
                    if (!world.IsWalkable(q) || world.HeightAt(q) > 140f || world.HeightAt(q) < World.SeaLevel + 4f) continue;
                    if (!TribeHas(t.id, Idea.Sail) && !OnSameLand(t.home, q)) continue;      // across the sea only with ships
                    float near = float.MaxValue;
                    foreach (var o in tribes) if (!o.extinct) near = Math.Min(near, Vec2.Dist(o.home, q));
                    if (near > bestScore && near > 900f) { bestScore = near; best = q; }
                }
                if (bestScore <= 0f) continue;
                float settlers = t.townsfolk * 0.18f;
                t.townsfolk -= settlers;
                // the colony takes the old name with a new word in front, never one already in use
                var prefixes = new[] { "New ", "Far ", "East ", "West ", "South ", "North ", "Upper ", "Lower ", "High ", "Port " };
                string root = t.name.Replace("The ", "");
                foreach (var pf in prefixes) if (root.StartsWith(pf)) { root = root.Substring(pf.Length); break; }
                string name = null;
                int start = rng.Range(0, prefixes.Length);
                for (int k = 0; k < prefixes.Length && name == null; k++)
                {
                    string cand = prefixes[(start + k) % prefixes.Length] + root;
                    if (!tribes.Any(x => x.name == cand)) name = cand;
                }
                if (name == null) name = "New " + root + " " + (tribes.Count + 1);
                var c = FoundTown(best, name, t.era, settlers);
                foreach (var k in t.written) c.written.Add(k);
                c.dirtyPower = t.dirtyPower;
                SetAttitude(t.id, c.id, 0.55f);
                if (!OnSameLand(t.home, best))
                {
                    // across the sea: they sail, and ships keep going between the old town and the new
                    chronicle.Add(world, EventKind.Tribe, $"A fleet sailed from {t.name} with about {(int)settlers:N0} settlers aboard, across the sea to found {name} on another shore.", null, best);
                    AddTradeRoute(t.id, c.id);
                }
                else chronicle.Add(world, EventKind.Tribe, $"About {(int)settlers:N0} people left {t.name} to found a new town: {name}.", null, best);
                return;      // one a year at most
            }
        }

        /// <summary>The disasters that belong to an age: plague in crowded towns before vaccines, explosions in the works,
        /// a city gone dark, and in a world of aeroplanes, a pandemic that reaches every town.</summary>
        void AgeDisasters()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.townsfolk < 300f) continue;
                bool vacc = TribeHas(t.id, Idea.Vaccines), anti = TribeHas(t.id, Idea.Antibiotics);
                if (t.era >= Era.BronzeAge && t.era <= Era.Industry && !vacc && rng.Chance(0.015f))
                {
                    float lost = PlagueStruck(t, t.townsfolk * rng.Range(0.12f, 0.3f)); t.townsfolk -= lost;
                    chronicle.Add(world, EventKind.Danger, $"The plague came to {t.name}. Carts went through the streets for the dead; about {(int)lost:N0} people died.", null, t.home);
                    if (!epidemic) { epidemic = true; epidemicUntil = world.Day + rng.Range(30, 80); var first = Members(t.id).FirstOrDefault(); if (first != null) { first.sickness = 0.6f; first.contagious = true; } }
                    OnDisaster?.Invoke("plague", t); MarkLoss(t, "plague", (int)lost);
                }
                if (t.era >= Era.Industry && t.dirtyPower > 0.2f && rng.Chance(0.025f))
                {
                    int dead = rng.Range(6, 60) * (t.era >= Era.Modern ? 3 : 1);
                    t.townsfolk = Math.Max(0f, t.townsfolk - dead);
                    chronicle.Add(world, EventKind.Danger, rng.Chance(0.5f)
                        ? $"A boiler exploded in the works of {t.name}. {dead} workers were killed."
                        : $"Fire swept through a factory of {t.name}. {dead} people died before it was put out.", null, t.home);
                    OnDisaster?.Invoke("accident", t); MarkLoss(t, "fire", dead);
                }
                if (TribeHas(t.id, Idea.Electricity) && rng.Chance(TribeHas(t.id, Idea.FusionPower) ? 0.005f : TribeHas(t.id, Idea.Computers) ? 0.02f : 0.04f))
                {
                    t.blackoutUntil = world.minute + rng.Range(6, 30) * 60;
                    chronicle.Add(world, EventKind.Danger, $"The lights went out all over {t.name}. For a night the city was as dark as the old cave.", null, t.home);
                    OnDisaster?.Invoke("blackout", t);
                }
            }
            // a pandemic travels by air to every town at once
            if (tribes.Any(t => !t.extinct && TribeHas(t.id, Idea.Flight) && t.townsfolk > 10000f) && rng.Chance(0.012f))
            {
                float total = 0f;
                foreach (var t in tribes)
                {
                    if (t.extinct || t.townsfolk < 50f) continue;
                    float share = TribeHas(t.id, Idea.GeneEditing) ? 0.003f : TribeHas(t.id, Idea.Genetics) ? 0.008f : TribeHas(t.id, Idea.Vaccines) ? 0.02f : 0.05f;
                    float lost = t.townsfolk * share; t.townsfolk -= lost; total += lost;
                    t.quietUntil = world.minute + 40L * World.MinutesPerDay;
                    OnDisaster?.Invoke("pandemic", t); MarkLoss(t, "sickness", (int)lost);
                }
                if (!epidemic) { epidemic = true; epidemicUntil = world.Day + rng.Range(60, 150); var first = people.FirstOrDefault(p => p.alive); if (first != null) { first.sickness = 0.5f; first.contagious = true; } }
                chronicle.Add(world, EventKind.Danger, $"A new sickness flew from town to town with the aeroplanes. Schools closed, streets emptied; about {(int)total:N0} people died before it passed.");
            }
        }

        /// <summary>A town is full of minds: universities, workshops and laboratories understand new things even if
        /// none of the families we follow is the one who has the idea. The credit goes to the band's cleverest adult.</summary>
        public static bool InsightDebug = Environment.GetEnvironmentVariable("EVO_INS") == "1";
        void TownInsight(Tribe t)
        {
            if (t.townsfolk < 50f) return;
            var thinker = Members(t.id).Where(p => p.IsAdult && p.health > 0.3f).OrderByDescending(p => p.IQ + p.genes.curiosity * 20f).FirstOrDefault();
            if (thinker == null) return;
            var cands = InsightCandidates(thinker).ToList();
            if (InsightDebug && world.Year % 5 == 0) Console.WriteLine($"   INS Y{world.Year} {t.name} era {t.era} town {t.townsfolk:0} net {NetworkSize(t.id)} boost {InventionBoost(t.id):0.00}: " + string.Join(", ", cands.Select(c => $"{c.name}(e{c.era},d{c.difficulty:0.00},min{c.minPeople})")));
            if (cands.Count == 0) return;
            int tries = 1 + (int)Math.Log10(t.townsfolk);
            for (int i = 0; i < tries && cands.Count > 0; i++)
            {
                var d = cands[rng.Range(0, cands.Count)];
                float ease = 1f - d.difficulty * 0.85f;
                float crowd = (float)Math.Sqrt(Math.Max(0f, NetworkSize(t.id) / (float)Math.Max(2, d.minPeople)));
                // tuned so the ages after steam take about as long as they did in real history (a century and more for
                // engines and wires, decades for computers), and then speed up as computers and AI join the thinking
                // (0.006: at 0.002 a steam town often waited 50 years and more for its first idea of the next age)
                float chance = 0.006f * options.discovery * ease * Math.Min(4f, crowd) * InventionBoost(t.id) / (1f + d.era * 0.6f);
                // before steam the town is a market town of workshops, scribes and travellers: its crafts and talk carry
                // the last steps to printing, science and the engine far more than the band's own evening thoughts
                if (d.era <= 5)
                {
                    // one such step every few years at most: otherwise iron, printing, science and steam came in a single decade
                    if (world.Year - t.lastCraftInsight < 4) continue;
                    chance = 0.4f * options.discovery * ease * Math.Min(4f, crowd) * InventionBoost(t.id) / (1f + d.era * 0.3f);
                }
                else if (t.townsfolk < 200f) continue;
                // the mid-century: cars, plastics, television, the atom, rockets, then the first computers came within a
                // few decades of each other; at the plain rate a modern town waited 30-40 years for each of them
                else if (d.era == 7) chance *= 4f;
                else if (d.era == 8) chance *= 1.8f;
                // every town has its own temper: some are restless and inventive, some slow and careful (colonies
                // of one mother town had moved into each new age in the same year)
                chance *= t.id == 0 ? 1f : 0.7f + (((t.id + 7) * 2654435761u) % 1000u) / 1000f * 0.6f;     // the first town keeps the usual pace
                if (!rng.Chance(Math.Min(0.6f, chance))) continue;
                cands.Remove(d);
                if (d.era <= 5) t.lastCraftInsight = world.Year;
                thinker.Story(d.id, $"{When}: worked on it for years with many others");
                Discover(thinker, d.id, $"We did it. {d.description}", "In the workshops and laboratories of {0}'s town, people understood: " + d.description.TrimEnd('.') + ".");
                OnInsightLearned(thinker, d.id);
            }
        }

        /// <summary>The families we follow are part of a town: when they shrink, newcomers from the town join them.</summary>
        void TownRefill(Tribe t)
        {
            int alive = Members(t.id).Count;
            if (t.townsfolk < 30f || alive >= 8) return;
            int add = Math.Min(4, 8 - alive);
            for (int i = 0; i < add; i += 2) MoveInFromTown(t);
        }

        /// <summary>A young couple from the town comes to live with the band, bringing what the town knows.</summary>
        public void MoveInFromTown(Tribe t)
        {
            var a = Spawn(Sex.Male, rng.Range(19f, 30f), t.id);
            var b = Spawn(Sex.Female, rng.Range(18f, 28f), t.id);
            foreach (var p in new[] { a, b })
            {
                p.pos = t.home + new Vec2(rng.Range(-6f, 6f), rng.Range(-6f, 6f));
                p.wearsClothes = true; p.clothesCloth = true;
                foreach (var k in t.written) p.skills[k] = 0.35f;
                foreach (var k in TribeKnowledge(t.id)) if (!p.skills.ContainsKey(k)) p.skills[k] = 0.25f;
            }
            Bond(a, b, false);
            RefreshTribeKnowledge(t.id);
            membersMinute = -1;
            chronicle.Add(world, EventKind.Birth, $"{a.name} and {b.name} from the town came to live with {t.name}.", a);
        }

        IEnumerable<Idea> TribeKnowledge(int tribe)
        {
            if (!tribeKnows.TryGetValue(tribe, out var set)) return Enumerable.Empty<Idea>();
            return set.ToList();
        }

        readonly HashSet<Idea> firstsSeen = new HashSet<Idea>();
        bool firstsPrimed;

        /// <summary>Big moments the camera should not miss: the first time anyone in the world reaches them.
        /// (After a load the ones already reached are noted silently.)</summary>
        void DailyFirsts()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                // the town's farms, mills and shops feed the families we follow: bread, cooked meat and fresh water at home
                if (t.townsfolk > 200f)
                {
                    int n = Members(t.id).Count;
                    if (t.Stock(Item.Bread) < n * 4) t.Put(Item.Bread, n * 2);
                    if (t.Stock(Item.CookedMeat) < n * 2) t.Put(Item.CookedMeat, n);
                }
                // town people buy their clothes
                if (t.townsfolk > 50f && world.DayOfYear % 30 == 0)
                    foreach (var p in Members(t.id)) if (p.Stage != LifeStage.Baby && !p.wearsClothes) { p.wearsClothes = true; p.clothesCloth = true; }
                foreach (var i in bigMoments.Keys)
                    if (TribeHas(t.id, i) && firstsSeen.Add(i) && firstsPrimed)
                    {
                        var who = Members(t.id).Where(p => p.IsAdult).OrderBy(_ => rng.Value()).FirstOrDefault();
                        chronicle.Add(world, EventKind.Milestone, string.Format(bigMoments[i], t.name, who?.name ?? t.name), who, t.home);
                        OnFirst?.Invoke(i, t);
                        string mon = i switch { Idea.SteamPower => "the first steam engine", Idea.Flight => "the first flight", Idea.Rocketry => "the first rocket", Idea.SpaceStations => "the first people to live in space", Idea.MoonBase => "the first people on the Moon", Idea.Starships => "the first starship", _ => null };
                        if (mon != null) RaiseMonument(t, mon);
                        if (i == Idea.Transcendence && !transcended) { transcended = true; transcendedYear = world.Year; }
                    }
            }
            firstsPrimed = true;
        }

        static readonly Dictionary<Idea, string> bigMoments = new Dictionary<Idea, string>
        {
            { Idea.SteamPower, "The first steam engine of {0} coughed into life. The age of machines has begun." },
            { Idea.Telegraph, "The first message ran down a wire from {0}'s town, faster than any runner." },
            { Idea.Flight, "{1} flew! For a few seconds a machine of {0} hung in the air above the fields." },
            { Idea.Cars, "The first motor car of {0} rattled down the road, frightening every horse." },
            { Idea.Radio, "Music came out of a box in {0}'s town, sent through the air from far away." },
            { Idea.Television, "The whole town of {0} gathered around a glowing screen to watch the first broadcast." },
            { Idea.NuclearFission, "The scientists of {0} split the atom. A new fire, a million times stronger than any before." },
            { Idea.Rocketry, "A rocket of {0} climbed on a pillar of fire and did not come down: the first machine in space." },
            { Idea.Computers, "The first computer of {0} filled a room and calculated in a second what took a year." },
            { Idea.Internet, "Every library of {0} is now one, open to anyone with a screen." },
            { Idea.ArtificialIntelligence, "A machine of {0} answered a question no one had taught it. Something new is thinking." },
            { Idea.FusionPower, "A small sun was lit in {0}'s laboratories, and held. Clean power without end." },
            { Idea.SpaceStations, "People of {0} now live in a home circling high above the island." },
            { Idea.MoonBase, "{1} stepped onto the moon. The island hangs blue in the black sky above them." },
            { Idea.SpaceElevator, "The space elevator of {0} is finished: a thread from the ground to the stars." },
            { Idea.Starships, "The first starship of {0} left orbit for the other planets." },
            { Idea.OrbitalRing, "A ring of light now circles the whole world: the orbital cities of {0}." },
            { Idea.Interstellar, "A ship of {0} set sail for another sun. Those aboard will never come back; their grandchildren will arrive." },
            { Idea.Transcendence, "Minds, machines and starlight became one. The people of {0} went beyond everything that came before. Their story, which began with two couples in a cave, is complete." },
        };

        /// <summary>Once two hostile towns hold the atom, every year carries a small risk of the unthinkable.</summary>
        void AtomicDanger()
        {
            var armed = tribes.Where(t => !t.extinct && TribeHas(t.id, Idea.NuclearFission)).ToList();
            for (int i = 0; i < armed.Count; i++)
                for (int j = 0; j < tribes.Count; j++)
                {
                    var a = armed[i]; var b = tribes[j];
                    if (b == a || b.extinct || b.townsfolk < 100f) continue;
                    float att = Attitude(a.id, b.id);
                    if (att > -0.6f) continue;
                    // Deterrence: when both can answer, they almost never dare. Talking (radio, internet) helps too.
                    float chance = TribeHas(b.id, Idea.NuclearFission) ? 0.0015f : 0.006f;
                    if (TribeHas(a.id, Idea.Internet)) chance *= 0.5f;
                    if (TribeHas(a.id, Idea.Laws)) chance *= 0.7f;
                    if (!rng.Chance(chance)) continue;
                    AtomicWar(a, b);
                    return;
                }
        }

        void AtomicWar(Tribe a, Tribe b)
        {
            float lostB = b.townsfolk * 0.65f; b.townsfolk -= lostB;
            bool answer = TribeHas(b.id, Idea.NuclearFission);
            float lostA = 0f;
            if (answer) { lostA = a.townsfolk * 0.55f; a.townsfolk -= lostA; }
            int dead = 0;
            foreach (var p in Members(b.id).ToList()) if (rng.Chance(0.4f)) { Die(p, $"the atomic fire of {a.name}"); dead++; }
            if (answer) foreach (var p in Members(a.id).ToList()) if (rng.Chance(0.3f)) { Die(p, $"the atomic answer of {b.name}"); dead++; }
            world.ash = Math.Min(1f, world.ash + (answer ? 0.8f : 0.35f));        // the smoke of burning cities darkens the sky
            ChangeAttitude(a.id, b.id, -0.4f);
            foreach (var o in tribes) if (!o.extinct && o != a && o != b) ChangeAttitude(o.id, a.id, -0.5f);
            chronicle.Add(world, EventKind.War, answer
                ? $"Atomic war. {a.name} and {b.name} burned each other's cities. About {(int)(lostA + lostB):N0} people died in a single day, and smoke hides the sun."
                : $"{a.name} used the atom against {b.name}. About {(int)lostB:N0} people died in a single day.", null, b.home);
            foreach (var p in alivePeople) if (p.alive) { p.fear = 1f; p.grief = Math.Min(1f, p.grief + 0.5f); p.Think(world.minute, "The sky turned white over the city. Nothing will be the same.", "atom" + world.Year); }
            OnAtomicWar?.Invoke(a, b);
        }

        /// <summary>How strong a band's fighters are, by age: spears to rifles to tanks and aircraft.</summary>
        float ArmsFactor(int tribe)
        {
            float f = 1f;
            if (TribeHas(tribe, Idea.Bow)) f *= 1.4f;
            if (TribeHas(tribe, Idea.Bronze)) f *= 1.3f;
            if (TribeHas(tribe, Idea.Ironworking)) f *= 1.5f;
            if (TribeHas(tribe, Idea.SteamPower)) f *= 2f;      // rifles and cannon
            if (TribeHas(tribe, Idea.Chemistry)) f *= 1.5f;     // high explosives
            if (TribeHas(tribe, Idea.Steel)) f *= 1.5f;
            if (TribeHas(tribe, Idea.Combustion)) f *= 2f;      // tanks
            if (TribeHas(tribe, Idea.Flight)) f *= 2f;          // aircraft
            if (TribeHas(tribe, Idea.Computers)) f *= 1.5f;
            if (TribeHas(tribe, Idea.Robotics)) f *= 2f;        // drones
            return f;
        }

        /// <summary>The weapons of an age, for the chronicle.</summary>
        string WeaponsOf(int tribe) =>
            TribeHas(tribe, Idea.Robotics) ? "drones" :
            TribeHas(tribe, Idea.Flight) ? "aircraft and tanks" :
            TribeHas(tribe, Idea.Combustion) ? "rifles and armoured cars" :
            TribeHas(tribe, Idea.Chemistry) || TribeHas(tribe, Idea.SteamPower) ? "rifles and cannon" :
            TribeHas(tribe, Idea.Ironworking) ? "iron swords" :
            TribeHas(tribe, Idea.Bronze) ? "bronze blades" :
            TribeHas(tribe, Idea.Bow) ? "bows and spears" : "spears";

        // ------------------------------------------------------------ for tests and the visual check

        /// <summary>Gives a band everything up to (and including) an age, written down, with a town of the given size.</summary>
        public void GrantAge(Tribe t, Era upTo, float townsfolk)
        {
            foreach (var d in Ideas.Defs)
                if (d != null && d.era <= (int)upTo)
                {
                    t.written.Add(d.id); everDiscovered.Add(d.id);
                    if (!firstYear.ContainsKey(d.id)) firstYear[d.id] = world.Year;
                    foreach (var p in Members(t.id)) if (p.IsAdult && !p.skills.ContainsKey(d.id)) p.skills[d.id] = 0.4f;
                }
            t.era = upTo;
            if (upTo >= Era.BronzeAge) t.lexicon.stage = SpeechStage.Stories;
            t.townsfolk = Math.Max(t.townsfolk, townsfolk);
            if (TribeHas(t.id, Idea.SteamPower) && t.dirtyPower <= 0f) t.dirtyPower = 1f;
            RefreshTribeKnowledge(t.id);
            foreach (var i in bigMoments.Keys) if (TribeHas(t.id, i)) firstsSeen.Add(i);
            var fit = RuleForAge(t); if (fit > t.rule) t.rule = fit;
        }

        /// <summary>A new town elsewhere on the islands with a couple to follow.</summary>
        public Tribe FoundTown(Vec2 home, string name, Era era, float townsfolk)
        {
            // on dry, walkable land near the wanted spot
            for (float r = 0f; r < 3000f && !(world.IsWalkable(home) && world.HeightAt(home) > World.SeaLevel + 3f); r += 25f)
                for (int k = 0; k < 16; k++) { var q = home + new Vec2((float)Math.Cos(k * 0.39f) * r, (float)Math.Sin(k * 0.39f) * r); if (world.IsWalkable(q) && world.HeightAt(q) > World.SeaLevel + 3f) { home = q; break; } }
            var t = new Tribe { id = tribes.Count, name = name, home = home, foundedDay = world.Day, era = era };
            tribes.Add(t);
            MoveInFromTown(t);
            GrantAge(t, era, townsfolk);
            t.rule = RuleForAge(t);
            return t;
        }

        public void SetAttitude(int a, int b, float v) { var key = a < b ? (a, b) : (b, a); relations[key] = MathUtil.Clamp(v, -1f, 1f); }
    }
}
