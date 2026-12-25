using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// The long road from stone to steam. Later ideas are not stumbled on with a stone in the hand:
    /// clever people with full bellies and spare time think, combine what they know and sometimes understand something new.
    /// Every step needs the earlier ones, enough people, and words to carry it.
    /// </summary>
    public partial class Simulation
    {
        readonly Dictionary<int, HashSet<Idea>> tribeKnows = new Dictionary<int, HashSet<Idea>>();
        readonly Dictionary<int, List<Person>> tribeMembers = new Dictionary<int, List<Person>>();
        long membersMinute = -1;

        /// <summary>Living members of a band (cached for an hour of game time).</summary>
        public List<Person> Members(int tribe)
        {
            if (membersMinute / 60 != world.minute / 60 || membersMinute < 0)
            {
                tribeMembers.Clear();
                foreach (var p in alivePeople)
                {
                    if (!p.alive) continue;
                    if (!tribeMembers.TryGetValue(p.tribe, out var l)) { l = new List<Person>(); tribeMembers[p.tribe] = l; }
                    l.Add(p);
                }
                membersMinute = world.minute;
            }
            return tribeMembers.TryGetValue(tribe, out var r) ? r : empty;
        }
        static readonly List<Person> empty = new List<Person>();

        /// <summary>Does anyone alive in the band know this (or is it written down)?</summary>
        public bool TribeHas(int tribe, Idea idea)
        {
            if (!tribeKnows.TryGetValue(tribe, out var set)) { set = new HashSet<Idea>(); tribeKnows[tribe] = set; RefreshTribeKnowledge(tribe); }
            return set.Contains(idea);
        }
        public bool TribeHas(Person p, Idea idea) => TribeHas(p.tribe, idea);

        public void RefreshTribeKnowledge(int tribe)
        {
            if (!tribeKnows.TryGetValue(tribe, out var set)) { set = new HashSet<Idea>(); tribeKnows[tribe] = set; }
            set.Clear();
            foreach (var p in Members(tribe)) foreach (var k in p.skills.Keys) set.Add(k);
            if (tribe >= 0 && tribe < tribes.Count) foreach (var k in tribes[tribe].written) set.Add(k);
        }

        public Era EraOf(int tribe)
        {
            int best = 0;
            if (!tribeKnows.TryGetValue(tribe, out var set)) return Era.OldStoneAge;
            foreach (var i in set) best = Math.Max(best, Ideas.Get(i).era);
            return (Era)best;
        }

        /// <summary>How much faster a band invents, from science and writing.</summary>
        float InventionBoost(int tribe)
        {
            float b = 1f;
            if (tribe >= 0 && tribe < tribes.Count && LeaderTrait(tribes[tribe]) == "wise") b *= 1.1f;      // a curious leader keeps the clever ones at it
            if (TribeHas(tribe, Idea.Writing)) b *= 1.3f;
            if (TribeHas(tribe, Idea.Mathematics)) b *= 1.4f;
            if (TribeHas(tribe, Idea.Printing)) b *= 1.5f;
            if (TribeHas(tribe, Idea.Science)) b *= 2.5f;
            if (TribeHas(tribe, Idea.Telegraph)) b *= 1.1f;
            if (TribeHas(tribe, Idea.Computers)) b *= 1.4f;
            if (TribeHas(tribe, Idea.Internet)) b *= 1.3f;
            if (TribeHas(tribe, Idea.ArtificialIntelligence)) b *= 1.6f;
            if (TribeHas(tribe, Idea.MindUpload)) b *= 1.3f;
            return b;
        }

        /// <summary>Extra things in the world an insight needs (you cannot think of bronze without ever having seen tin).</summary>
        bool WorldAllows(Person p, Idea i)
        {
            var t = TribeOf(p);
            switch (i)
            {
                // green rock and a working kiln at hand: a thinker can work out smelting without the lucky accident
                case Idea.Smelting: return (p.knownNodes.Any(id => NodeById(id)?.item == Item.CopperOre) || t.Stock(Item.CopperOre) > 0) && world.structures.Any(s => s.tribe == t.id && s.kind == StructureKind.Kiln && s.Complete);
                case Idea.Metalwork: return t.Stock(Item.Copper) > 0 || p.Count(Item.Copper) > 0 || p.Knows(Idea.Smelting);
                // tin and iron ore can also come by trade: a market town hears of them and sees them (where the island
                // has none near the camp, a band once stayed in the bronze age for ever)
                case Idea.Bronze: return p.knownNodes.Any(id => NodeById(id)?.item == Item.TinOre) || t.Stock(Item.TinOre) > 0 || t.townsfolk >= 40f;
                case Idea.Ironworking: return p.knownNodes.Any(id => NodeById(id)?.item == Item.IronOre) || t.Stock(Item.IronOre) > 0 || t.townsfolk >= 40f;
                case Idea.Taming: return world.animals.Any(a => a.alive && a.species == Species.Wolf && Vec2.Dist(a.pos, t.home) < 900);
                case Idea.Herding: return world.animals.Any(a => a.alive && (a.species == Species.Alpaca || a.species == Species.Aurochs) && Vec2.Dist(a.pos, t.home) < 1500);
                case Idea.Riding: return world.animals.Any(a => a.alive && a.species == Species.Horse && Vec2.Dist(a.pos, t.home) < 1500);
                case Idea.Salt: return world.HeightAt(t.home) < 200 && p.knownNodes.Any(id => NodeById(id)?.item == Item.SeaWater);
                case Idea.Boats: return p.knownNodes.Any(id => NodeById(id)?.item == Item.SeaWater);
                case Idea.Planting: return world.volunteers.Any(n => n.alive && Vec2.Dist(n.pos, t.home) < 200) || world.NodesNear(t.home, 400).Any(n => n.kind == NodeKind.GrainPatch);
                case Idea.Painting: return t.homeStructure != null || world.structures.Any(s => s.tribe == t.id && s.kind == StructureKind.Hut);
                default: return true;
            }
        }

        /// <summary>How many minds an idea can draw on: the band itself plus friendly neighbours it trades and marries with.</summary>
        public int NetworkSize(int tribe)
        {
            float n = Members(tribe).Count + (tribe >= 0 && tribe < tribes.Count ? tribes[tribe].townsfolk : 0f);
            foreach (var o in tribes)
                if (o.id != tribe && !o.extinct && Attitude(tribe, o.id) > 0.2f) n += Members(o.id).Count + o.townsfolk * (TribeHas(tribe, Idea.Internet) ? 1f : TribeHas(tribe, Idea.Telegraph) ? 0.5f : 0.2f);
            return (int)Math.Min(int.MaxValue / 2, n);
        }

        public IEnumerable<IdeaDef> InsightCandidates(Person p)
        {
            var t = TribeOf(p);
            int members = NetworkSize(p.tribe);
            foreach (var d in Ideas.Defs)
            {
                if (d == null || !d.insight || p.Knows(d.id)) continue;
                if (members < d.minPeople || t.lexicon.stage < d.minSpeech) continue;
                if (d.era > (int)t.era + 1) continue;          // one age at a time (a colony once leapt to the last age)
                bool ok = true;
                foreach (var n in d.needs) if (!p.Knows(n) && !(t.written.Contains(n) && p.AgeYears > 12)) { ok = false; break; }
                if (!ok || !WorldAllows(p, d.id)) continue;
                yield return d;
            }
        }

        static readonly string[] insightOpeners = { "I see it now!", "It comes to me in the quiet:", "Yes... yes!", "Why did nobody see this?", "My hands and my head agree:" };

        /// <summary>Thinking time: a mind turns over what it knows. Returns true if something new was understood.</summary>
        bool TryInsight(Person p)
        {
            if (p.AgeYears < 12) return false;
            var cands = InsightCandidates(p).ToList();
            if (cands.Count == 0) return false;
            var d = cands[rng.Range(0, cands.Count)];
            if (p.inspiredBy == d.id && p.inspiredUntil > world.Day) { }   // dream boost handled below
            float ease = 1f - d.difficulty;
            // after steam the ages take about as long as they did in real history: a century for engines and wires,
            // decades for each age after that (computers and AI speed it up through InventionBoost)
            float eraFactor = d.era switch { 0 => 1f, 1 => 0.35f, 2 => 0.3f, 3 => 0.16f, 4 => 0.08f, 5 => 0.03f, 6 => 0.003f, 7 => 0.006f, 8 => 0.004f, 9 => 0.003f, 10 => 0.002f, _ => 0.0015f };
            int members = NetworkSize(p.tribe);
            float crowd = (float)Math.Sqrt(Math.Max(1f, members / (float)Math.Max(2, d.minPeople)));
            if (d.era >= 6) crowd = Math.Min(3f, crowd);     // a city of millions does not think a million times faster
            float mind = MathUtil.Clamp01((p.IQ - 60f) / 70f);
            float chance = 0.0035f * options.discovery * eraFactor * ease * ease * (0.2f + mind * 1.6f) * (0.5f + p.genes.curiosity) * crowd * InventionBoost(p.tribe);
            if (p.inspiredBy == d.id && p.inspiredUntil >= world.Day) chance *= 3f;
            if (p.hunger > 0.5f || p.bodyHeat > 0.4f) chance *= 0.3f;
            if (!rng.Chance(chance))
            {
                if (rng.Chance(0.05f)) p.Story(d.id, $"{When}: wondered about it — {d.description.Split('.')[0].ToLower()}... not yet.");
                return false;
            }
            p.Story(d.id, $"{When}: turned it over in my head for a long time");
            Discover(p, d.id, $"{rng.Pick(insightOpeners)} {d.description}", "{0} understood: " + d.description.TrimEnd('.') + ".");
            OnInsightLearned(p, d.id);
            return true;
        }

        /// <summary>Some ideas change the world the moment they are understood.</summary>
        void OnInsightLearned(Person p, Idea i)
        {
            var t = TribeOf(p);
            switch (i)
            {
                case Idea.Taming:
                    var pup = world.animals.Where(a => a.alive && a.species == Species.Wolf).OrderBy(a => Vec2.SqrDist(a.pos, t.home)).FirstOrDefault();
                    SpawnDog(p, pup != null ? pup.pos : t.home);
                    chronicle.Add(world, EventKind.Milestone, $"{p.name} brought a wolf pup home and raised it by the fire. The first dog.", p);
                    break;
                case Idea.Herding:
                    TameHerd(t, Species.Alpaca, 4);
                    chronicle.Add(world, EventKind.Milestone, $"{p.name}'s people now keep a herd of wild sheep near home.", p);
                    break;
                case Idea.Riding:
                    TameHerd(t, Species.Horse, 2);
                    break;
                case Idea.Plough:
                    TameHerd(t, Species.Aurochs, 2);
                    break;
                case Idea.Writing:
                    chronicle.Add(world, EventKind.Milestone, $"{p.name} pressed marks into wet clay that stand for words. From now on, knowledge can outlive the people who hold it.", p);
                    break;
                case Idea.Myths:
                    TellMyth(p, null);
                    break;
            }
            RefreshTribeKnowledge(p.tribe);
            if (Ideas.Get(i).era > (int)t.era)
            {
                t.era = (Era)Math.Min(Ideas.Get(i).era, (int)t.era + 1);
                chronicle.Add(world, EventKind.Milestone, $"{t.name} enter a new age: the {Ideas.EraNames[(int)t.era]}.", p);
            }
        }

        // ------------------------------------------------------------ effects of knowledge on daily life

        public float CarryBonus(Person p) => (TribeHas(p, Idea.Baskets) ? 6f : 0f) * 1f + (TribeHas(p, Idea.Wheel) ? 8f : 0f);

        public float SpoilFactor(Tribe t, Item it)
        {
            float f = 1f;
            bool meat = it == Item.RawMeat || it == Item.Fish || it == Item.CookedMeat || it == Item.CookedFish;
            if (meat && TribeHas(t.id, Idea.Drying)) f *= 0.5f;
            if (meat && TribeHas(t.id, Idea.Salt)) f *= 0.4f;
            if ((it == Item.WildGrain || it == Item.Bread || it == Item.Hazelnuts) && TribeHas(t.id, Idea.Granary)) f *= 0.25f;
            return f;
        }

        public float FieldYield(int tribe)
        {
            float y = 1f;
            if (TribeHas(tribe, Idea.Calendar)) y *= 1.3f;
            if (TribeHas(tribe, Idea.Irrigation)) y *= 1.4f;
            if (TribeHas(tribe, Idea.Plough)) y *= 1.6f;
            if (TribeHas(tribe, Idea.Ironworking)) y *= 1.25f;
            if (TribeHas(tribe, Idea.Watermill)) y *= 1.3f;
            if (TribeHas(tribe, Idea.SteamPower)) y *= 1.5f;
            return y;
        }

        public float DiseaseFactor(int tribe)
        {
            float f = 1f;
            if (TribeHas(tribe, Idea.Medicine)) f *= 0.85f;
            if (TribeHas(tribe, Idea.Herbalism)) f *= 0.6f;
            if (TribeHas(tribe, Idea.Vaccines)) f *= 0.3f;
            return f;
        }

        public float HuntBonus(Person p)
        {
            float b = 1f;
            if (TribeHas(p, Idea.Bow)) b *= 1.8f;
            if (Members(p.tribe).Any(o => o != p && false)) b *= 1f;
            if (world.animals.Any(a => a.alive && a.species == Species.Dog && a.ownerId == p.id)) b *= 1.4f;
            if (TribeHas(p, Idea.Bronze)) b *= 1.15f;
            if (TribeHas(p, Idea.Ironworking)) b *= 1.2f;
            if (TribeHas(p, Idea.Riding)) b *= 1.3f;
            return b;
        }

        /// <summary>Daily work done by herds, fields, mills and machines: food that does not need foraging.</summary>
        void DailyProduction(Tribe t)
        {
            int members = Members(t.id).Count;
            if (members == 0) return;
            int herd = world.animals.Count(a => a.alive && a.ownerTribe == t.id && (a.species == Species.Alpaca || a.species == Species.Aurochs));
            if (herd > 0)
            {
                t.Put(Item.Milk, Math.Max(1, herd / 2));
                if (world.DayOfYear % 7 == 0) t.Put(Item.Wool, herd / 2);
                // The herd grows in spring, up to what the band can keep; extra animals are slaughtered in autumn.
                int herdMax = members + 6;
                bool Herded(Animal x) => x.alive && x.ownerTribe == t.id && (x.species == Species.Alpaca || x.species == Species.Aurochs);
                if (world.Season == Season.Spring && herd < herdMax && rng.Chance(Math.Min(0.5f, 0.01f * herd)))
                {
                    var a = world.animals.FirstOrDefault(Herded);
                    if (a != null) world.animals.Add(new Animal { id = world.NewId(), species = a.species, pos = a.pos, target = a.target, herd = a.herd, ownerTribe = t.id });
                }
                if (world.Season == Season.Autumn && herd > Math.Max(4, herdMax * 2 / 3) && rng.Chance(herd > herdMax ? 0.4f : 0.05f))
                {
                    var a = world.animals.FirstOrDefault(Herded);
                    if (a != null) { a.alive = false; t.Put(Item.RawMeat, a.species == Species.Aurochs ? 30 : 12); t.Put(Item.Hide, 1); }
                }
            }
            // Later ages: specialists and machines produce food for the many
            if (t.era >= Era.BronzeAge)
            {
                int fields = world.nodes.Count(n => n.alive && n.kind == NodeKind.Field && n.plantedByTribe == t.id);
                if (world.Season != Season.Winter) t.Put(Item.WildGrain, (int)(fields * 0.6f * FieldYield(t.id) * (world.drought ? 0.4f : 1f)));
            }
            if (TribeHas(t.id, Idea.Fermentation) && t.Stock(Item.WildGrain) > 20 && world.DayOfYear % 10 == 0) { t.Take(Item.WildGrain, 6); t.Put(Item.Ale, 4); }
            if (TribeHas(t.id, Idea.Salt) && world.DayOfYear % 15 == 0) t.Put(Item.Salt, 2);
            if (TribeHas(t.id, Idea.Weaving) && t.Stock(Item.PlantFiber) + t.Stock(Item.Wool) > 6 && world.DayOfYear % 20 == 0)
            {
                if (!t.Take(Item.Wool, 4)) t.Take(Item.PlantFiber, Math.Min(6, t.Stock(Item.PlantFiber)));
                t.Put(Item.Cloth, 2);
            }
            // Clothes for those without, from cloth
            if (t.Stock(Item.Cloth) >= 2)
                foreach (var p in Members(t.id)) if (!p.wearsClothes && p.Stage != LifeStage.Baby && t.Take(Item.Cloth, 2)) { p.wearsClothes = true; p.clothesCloth = true; }
            // Buildings that come with the age
            if (TribeHas(t.id, Idea.Longhouse) && t.homeStructure?.kind != StructureKind.Cave || TribeHas(t.id, Idea.Masonry))
                PlanBuildings(t);
        }

        /// <summary>As the band grows and learns, their home becomes a village.</summary>
        void PlanBuildings(Tribe t)
        {
            if (world.Day % 20 != 0) return;
            int members = Members(t.id).Count;
            int capacity = (t.homeStructure?.capacity ?? 0);
            foreach (var s in world.structures) if (s.tribe == t.id && s.Complete) capacity += s.capacity;
            StructureKind kind = TribeHas(t.id, Idea.Masonry) ? StructureKind.StoneHouse : StructureKind.Longhouse;
            bool canBuild = TribeHas(t.id, Idea.Longhouse) || TribeHas(t.id, Idea.Masonry);
            if (canBuild && capacity < members + 2 && !world.structures.Any(s => s.tribe == t.id && !s.Complete))
            {
                var spot = FreeSpot(t, 30 + world.structures.Count(s => s.tribe == t.id) * 6f, 13f);
                world.structures.Add(new Structure { id = world.NewId(), kind = kind, pos = spot, tribe = t.id, capacity = kind == StructureKind.StoneHouse ? 8 : 10, progress = 0.05f });
            }
            // Workshops and mills as knowledge grows
            void Ensure(Idea i, StructureKind k)
            {
                if (TribeHas(t.id, i) && !world.structures.Any(s => s.tribe == t.id && s.kind == k))
                    world.structures.Add(new Structure { id = world.NewId(), kind = k, pos = FreeSpot(t, 50, k == StructureKind.Factory ? 20f : 12f), tribe = t.id, capacity = 0, progress = 0.05f });
            }
            Ensure(Idea.Granary, StructureKind.Granary);
            Ensure(Idea.Smelting, StructureKind.Forge);
            Ensure(Idea.Watermill, StructureKind.Mill);
            Ensure(Idea.SteamPower, StructureKind.Factory);
        }

        /// <summary>A flat-enough patch of land near home that no other building, grave or fire already uses.</summary>
        Vec2 FreeSpot(Tribe t, float radius, float clearance)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                for (int i = 0; i < 40; i++)
                {
                    Vec2 p = world.NearLand(t.home, radius);
                    bool free = Vec2.Dist(p, t.home) > 18;
                    foreach (var s in world.structures)
                        if (s.kind != StructureKind.Painting && Vec2.Dist(s.pos, p) < clearance + (s.kind == StructureKind.Factory ? 10 : s.kind == StructureKind.Cave ? 12 : s.kind == StructureKind.Grave ? 2 : 6)) { free = false; break; }
                    if (free && t.fire != null && Vec2.Dist(t.fire.pos, p) < 8) free = false;
                    float slope = Math.Abs(world.HeightAt(p + new Vec2(6, 0)) - world.HeightAt(p - new Vec2(6, 0))) + Math.Abs(world.HeightAt(p + new Vec2(0, 6)) - world.HeightAt(p - new Vec2(0, 6)));
                    if (free && slope < 4.5f) return p;
                }
                radius *= 1.4f;
            }
            return world.NearLand(t.home, radius);
        }

        /// <summary>Unfinished buildings rise a little each day when the band has hands free.</summary>
        void DailyBuild(Tribe t)
        {
            int hands = Members(t.id).Count(p => p.IsAdult && p.health > 0.5f);
            foreach (var s in world.structures)
                if (s.tribe == t.id && !s.Complete && s.kind != StructureKind.Hut && s.kind != StructureKind.Kiln)
                {
                    s.progress = Math.Min(1f, s.progress + 0.01f * Math.Min(hands, 8) * (TribeHas(t.id, Idea.Wheel) ? 1.5f : 1f));
                    if (s.Complete) chronicle.Add(world, EventKind.Info, $"{t.name} finished a {StructureName(s.kind)}.", null, s.pos);
                }
        }

        public static string StructureName(StructureKind k) => k switch
        {
            StructureKind.Cave => "cave", StructureKind.Hut => "hut", StructureKind.Kiln => "kiln", StructureKind.Longhouse => "longhouse",
            StructureKind.StoneHouse => "stone house", StructureKind.Granary => "granary", StructureKind.Forge => "forge", StructureKind.Mill => "mill",
            StructureKind.Factory => "steam workshop", StructureKind.Grave => "grave", StructureKind.Painting => "cave painting", _ => k.ToString().ToLower()
        };
    }
}
