using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Saves and loads a whole history. The land itself is rebuilt from the seed; everything that changes
    /// (plants, fires, buildings, animals, people, minds, words, chronicle) is written out.
    /// </summary>
    public static class SaveGame
    {
        const int Magic = 0x45564F31;   // "EVO1"
        const int Version = 28;

        public class Info
        {
            public string name;
            public int seed, year, population, ideas;
            public DateTime savedAt;
        }

        // ------------------------------------------------------------ write

        public static void Save(Simulation sim, Stream stream, string name)
        {
            using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                w.Write(Magic); w.Write(Version);
                // Header (readable without loading everything)
                w.Write(name ?? ""); w.Write(sim.world.seed); w.Write(sim.world.Year); w.Write(sim.Population); w.Write(sim.everDiscovered.Count); w.Write(DateTime.UtcNow.Ticks);

                var world = sim.world;
                w.Write(world.minute); w.Write(world.raining); w.Write(world.storm); w.Write(world.rainHours);
                w.Write(world.snow); w.Write(world.pondIce); w.Write(world.yearTempOffset); w.Write(world.drought); w.Write(world.ash); w.Write(world.volcanoDay);
                w.Write(world.wind); w.Write(world.windDir); w.Write(world.wet);
                w.Write(world.scars.Count); foreach (var sc in world.scars) { WriteVec(w, sc.pos); w.Write(sc.radius); w.Write(sc.day); }
                w.Write(world.trample);
                w.Write(world.PeekNextId());
                w.Write(sim.options.couples); w.Write(sim.options.climate); w.Write(sim.options.predators); w.Write(sim.options.discovery); w.Write(sim.options.worldGen);
                sim.rng.Write(w);
                sim.WriteCounters(w);

                // Resource nodes
                w.Write(world.nodes.Count);
                foreach (var n in world.nodes)
                {
                    w.Write(n.id); w.Write((byte)n.kind); w.Write((int)n.item); w.Write((int)n.extra);
                    WriteVec(w, n.pos); w.Write(n.amount); w.Write(n.max); w.Write(n.regrowPerDay); w.Write(n.extraAmount);
                    w.Write(n.infinite); w.Write(n.alive); w.Write(n.radius); w.Write(n.plantedByTribe); w.Write(n.expiresDay);
                }
                w.Write(world.fires.Count);
                foreach (var f in world.fires) { w.Write(f.id); w.Write((byte)f.kind); WriteVec(w, f.pos); w.Write(f.fuelMinutes); w.Write(f.tribe); w.Write(f.alive); }
                w.Write(world.structures.Count);
                foreach (var s in world.structures) { w.Write(s.id); w.Write((byte)s.kind); WriteVec(w, s.pos); w.Write(s.tribe); w.Write(s.capacity); w.Write(s.condition); w.Write(s.progress); w.Write(s.label ?? ""); w.Write(s.subject); w.Write(s.year); w.Write(s.ruinFound); }
                w.Write(world.animals.Count);
                foreach (var a in world.animals) { w.Write(a.id); w.Write((byte)a.species); WriteVec(w, a.pos); WriteVec(w, a.target); w.Write(a.health); w.Write(a.herd); w.Write(a.alive); w.Write(a.hunger); w.Write(a.fleeUntil); w.Write(a.ageDays); w.Write(a.ownerTribe); w.Write(a.ownerId); }

                // Tribes
                w.Write(sim.tribes.Count);
                foreach (var t in sim.tribes)
                {
                    w.Write(t.id); w.Write(t.name); WriteVec(w, t.home); w.Write(t.homeStructure?.id ?? -1); w.Write(t.fire?.id ?? -1);
                    w.Write(t.woodpile); w.Write(t.fireLitMinute); w.Write(t.fireLostDay); w.Write(t.foundedDay); w.Write(t.extinct);
                    WriteDict(w, t.store, k => w.Write((int)k), v => w.Write(v));
                    w.Write((int)t.lexicon.stage);
                    w.Write(t.lexicon.words.Count);
                    foreach (var word in t.lexicon.words.Values) { w.Write(word.concept); w.Write(word.sound); w.Write(word.coinedBy); w.Write(word.coinedDay); w.Write(word.uses); }
                    w.Write(t.tools.Count);
                    foreach (var r in t.tools) { w.Write((int)r.item); w.Write(r.makerId); w.Write(r.maker ?? ""); w.Write(r.year); w.Write(r.day); w.Write(r.materials ?? ""); w.Write(r.method ?? ""); w.Write(r.firstEver); }
                    w.Write(t.written.Count); foreach (var i in t.written) w.Write((int)i);
                    w.Write((int)t.era); w.Write(t.leaderId);
                    w.Write(t.myths.Count); foreach (var m in t.myths) { w.Write(m.title); w.Write(m.text); w.Write(m.year); w.Write(m.tellerId); }
                    w.Write(t.visitedIslets.Count); foreach (var v in t.visitedIslets) w.Write(v);
                    w.Write(t.townsfolk); w.Write(t.dirtyPower);
                }

                // People
                w.Write(sim.people.Count);
                foreach (var p in sim.people) WritePerson(w, p);

                // Chronicle and knowledge
                w.Write(sim.chronicle.entries.Count);
                foreach (var e in sim.chronicle.entries) { w.Write(e.minute); w.Write(e.year); w.Write(e.day); w.Write((byte)e.kind); w.Write(e.text); w.Write(e.personId); WriteVec(w, e.where); }
                w.Write(sim.chronicle.census.Count);
                foreach (var c in sim.chronicle.census) { w.Write(c.year); w.Write(c.population); w.Write(c.ideas); }
                w.Write(sim.everDiscovered.Count);
                foreach (var i in sim.everDiscovered) w.Write((int)i);
                w.Write(sim.usedNames.Count);
                foreach (var n in sim.usedNames) w.Write(n);
                int feedStart = Math.Max(0, sim.thoughtFeed.Count - 1500);
                w.Write(sim.thoughtFeed.Count - feedStart);
                for (int i = feedStart; i < sim.thoughtFeed.Count; i++) { var f = sim.thoughtFeed[i]; w.Write(f.personId); w.Write(f.name); w.Write(f.minute); w.Write(f.text); w.Write(f.fromAI); w.Write(f.idea); }
                w.Write(sim.relations.Count); foreach (var kv in sim.relations) { w.Write(kv.Key.Item1); w.Write(kv.Key.Item2); w.Write(kv.Value); }
                w.Write(sim.yearSummaries.Count); foreach (var s in sim.yearSummaries) w.Write(s);
                w.Write(sim.firstYear.Count); foreach (var kv in sim.firstYear) { w.Write((int)kv.Key); w.Write(kv.Value); }
                w.Write(world.carbon); w.Write(sim.transcended); w.Write(sim.transcendedYear); w.Write(world.seaRise);
                w.Write(sim.worldHistory.Count); foreach (var h in sim.worldHistory) { w.Write(h.year); w.Write(h.town); w.Write(h.carbon); w.Write(h.sea); w.Write(h.towns); }
                // v12: how each tribe is ruled, its laws, and its hard times and memorials
                foreach (var t in sim.tribes)
                {
                    w.Write((byte)t.rule); w.Write(t.dynastyId); w.Write(t.ruleSince);
                    w.Write(t.laws?.Count ?? 0); if (t.laws != null) foreach (var l in t.laws) w.Write(l);
                    w.Write(t.raidedDay); w.Write(t.lossKind ?? ""); w.Write(t.lossDay); w.Write(t.lossDead);
                    w.Write(t.memorials?.Count ?? 0); if (t.memorials != null) foreach (var m in t.memorials) { WriteVec(w, m.pos); w.Write(m.year); w.Write(m.what ?? ""); }
                }
                // v14: bends of the rivers cut through by floods
                w.Write(world.riverCuts.Count); foreach (var c in world.riverCuts) { w.Write(c.river); w.Write(c.from); w.Write(c.to); }
                foreach (var t in sim.tribes) { w.Write(t.everAtWar); w.Write(t.breedYears); }
                foreach (var t in sim.tribes)
                {
                    w.Write(t.coins); w.Write(t.library); w.Write(t.price); w.Write(t.books); w.Write(t.plays); w.Write(t.fallenDay); w.Write(t.tributeTo); w.Write(t.tributeUntil);
                    w.Write(t.met.Count); foreach (var m in t.met) w.Write(m);
                }
                {
                    var bits = new byte[Simulation.SeenN * Simulation.SeenN / 8];
                    for (int y = 0; y < Simulation.SeenN; y++) for (int x = 0; x < Simulation.SeenN; x++) if (world.seen[x, y]) { int i = y * Simulation.SeenN + x; bits[i >> 3] |= (byte)(1 << (i & 7)); }
                    w.Write(bits);
                }
                // v16: hospitals, vaccines, quarantine; the great minds
                foreach (var t in sim.tribes) { w.Write(t.hospital); w.Write(t.vaccinated); w.Write(t.quarantined); }
                w.Write(sim.greats.Count);
                foreach (var g in sim.greats)
                {
                    w.Write(g.personId); w.Write(g.name ?? ""); w.Write(g.female); w.Write(g.tribe); w.Write(g.year); w.Write(g.born); w.Write(g.died); w.Write(g.skin); w.Write(g.hair);
                    w.Write(g.ideas.Count); foreach (var i in g.ideas) w.Write((int)i);
                }
                // v17: food firsts, the champions of the games, the timeline of big events
                foreach (var t in sim.tribes) { w.Write(t.bakery); w.Write(t.tavern); w.Write(t.streetFood); w.Write(t.restaurant); }
                w.Write(sim.champions.Count);
                foreach (var c in sim.champions) { w.Write(c.personId); w.Write(c.tribe); w.Write(c.year); w.Write(c.name ?? ""); w.Write(c.sport ?? ""); w.Write(c.female); }
                w.Write(sim.chronicle.keep.Count);
                foreach (var e in sim.chronicle.keep) { w.Write(e.minute); w.Write(e.year); w.Write(e.day); w.Write((byte)e.kind); w.Write(e.text); w.Write(e.personId); WriteVec(w, e.where); }
                // v18: the watch, processions, the great temple, the zoo; the outlaws
                foreach (var t in sim.tribes) { w.Write(t.watch); w.Write(t.processions); w.Write(t.greatTemple); w.Write(t.zoo); }
                w.Write(sim.outlaws.Count);
                foreach (var o in sim.outlaws) { w.Write(o.name ?? ""); w.Write(o.tribe); w.Write(o.from); w.Write(o.until); w.Write(o.female); w.Write(o.end ?? ""); }
                // v28: market stage per tribe
                foreach (var t in sim.tribes) w.Write(t.market);
                // v27: inventions shown, space stage, flood/rubble/rebuild times per tribe
                foreach (var t in sim.tribes) { w.Write(t.shown); w.Write(t.space); w.Write(t.floodUntil); w.Write(t.rubbleUntil); w.Write(t.rebuildUntil); }
                // v26: tourism, faith, treaties, war memorial per tribe
                foreach (var t in sim.tribes) { w.Write(t.tourism); w.Write(t.faith); w.Write(t.treaties); w.Write(t.warMemorial); }
                // v25: league, cups, robberies per tribe
                foreach (var t in sim.tribes) { w.Write(t.league); w.Write(t.cups); w.Write(t.robberies); }
                // v24: work, fashion, parks per tribe
                foreach (var t in sim.tribes) { w.Write(t.jobs); w.Write(t.fashion); w.Write(t.park); }
                // v23: music, building works per tribe
                foreach (var t in sim.tribes) { w.Write(t.music); w.Write(t.works); }
                // v22: getting about, holidays, the market hall, memoirs per tribe
                foreach (var t in sim.tribes) { w.Write(t.transport); w.Write(t.holidays); w.Write(t.memoirs); w.Write(t.marketHall); }
                // v21: medicine, fires, the brigade, shops, the cinema per tribe
                foreach (var t in sim.tribes) { w.Write(t.medicine); w.Write(t.fires); w.Write(t.brigade); w.Write(t.shops); w.Write(t.greatFireYear); w.Write(t.hospitalBirth); w.Write(t.cinema); }
                // v20: politics, the news, newcomers per tribe
                foreach (var t in sim.tribes) { w.Write(t.council); w.Write(t.court); w.Write(t.parliament); w.Write(t.newQuarter); w.Write(t.campaigns); w.Write(t.protests); w.Write(t.media); w.Write(t.arrivals); w.Write(t.movedIn); }
                // v19: schools, ships, science per tribe; the figures of each year
                foreach (var t in sim.tribes) { w.Write(t.school); w.Write(t.graduations); w.Write(t.ships); w.Write(t.wrecks); w.Write(t.literacy); w.Write(t.lighthouse); w.Write(t.observatory); w.Write(t.laboratory); }
                w.Write(sim.yearStats.Count);
                foreach (var y in sim.yearStats) { w.Write(y.year); w.Write(y.people); w.Write(y.births); w.Write(y.deaths); w.Write(y.thefts); w.Write(y.trials); w.Write(y.townsfolk); w.Write(y.price); w.Write(y.literacy); w.Write(y.ships); w.Write(y.schools); }
                // v13: faith, statues and monuments, the sea wall; floods so far
                w.Write(world.floodCount);
                foreach (var t in sim.tribes)
                {
                    w.Write(t.faithWay); w.Write(t.seawall);
                    w.Write(t.statues?.Count ?? 0); if (t.statues != null) foreach (var st in t.statues) { WriteVec(w, st.pos); w.Write(st.year); w.Write(st.name ?? ""); w.Write(st.title ?? ""); w.Write(st.female); w.Write(st.monument); w.Write(st.personId); }
                }
            }
        }

        static void WritePerson(BinaryWriter w, Person p)
        {
            w.Write(p.id); w.Write(p.name); w.Write((byte)p.sex); w.Write(p.ageDays); w.Write(p.bornDay); w.Write(p.generation);
            w.Write(p.motherId); w.Write(p.fatherId); w.Write(p.partnerId); w.Write(p.tribe); w.Write(p.alive); w.Write(p.causeOfDeath ?? ""); w.Write(p.diedDay);
            for (int i = 0; i < 8; i++) w.Write(p.genes[i]);
            w.Write(p.inbreeding); WriteVec(w, p.pos); w.Write(p.nextDecision);
            w.Write(p.hunger); w.Write(p.thirst); w.Write(p.fatigue); w.Write(p.cold); w.Write(p.loneliness); w.Write(p.fear);
            w.Write(p.health); w.Write(p.sickness); w.Write(p.injury); w.Write(p.bodyHeat);
            w.Write(p.pregnant); w.Write(p.conceivedDay); w.Write(p.pregnantById); w.Write(p.lastBirthDay);
            w.Write(p.wearsClothes); w.Write(p.discoveries); w.Write(p.wordsCoined); w.Write(p.nurture);
            w.Write(p.genes.skinTone); w.Write(p.genes.hairColor); w.Write(p.genes.height);
            w.Write((byte)p.role); w.Write(p.mood); w.Write(p.grief); w.Write(p.nameMeaning ?? ""); w.Write(p.clothesCloth); w.Write(p.onBoat);
            w.Write(p.burn); w.Write(p.anger); w.Write(p.joy);
            w.Write(p.genes.eyeColor); w.Write(p.genes.build); w.Write(p.scars);
            w.Write(p.immunity);
            w.Write(p.offences); w.Write(p.exiledUntil);
            w.Write(p.kills); w.Write(p.bigKills); w.Write(p.heals); w.Write(p.taught); w.Write(p.epithet ?? "");
            w.Write(p.life.Count); foreach (var e in p.life) { w.Write(e.year); w.Write(e.age); w.Write(e.text); }
            WriteDict(w, p.inventory, k => w.Write((int)k), v => w.Write(v));
            WriteDict(w, p.skills, k => w.Write((int)k), v => w.Write(v));
            WriteDict(w, p.foodBeliefs, k => w.Write((int)k), v => w.Write((byte)v));
            w.Write(p.knownNodes.Count); foreach (var id in p.knownNodes) w.Write(id);
            WriteDict(w, p.affinity, k => w.Write(k), v => w.Write(v));
            WriteDict(w, p.learnedDay, k => w.Write((int)k), v => w.Write(v));
            WriteDict(w, p.learnedFrom, k => w.Write((int)k), v => w.Write(v ?? ""));
            w.Write(p.ideaStory.Count);
            foreach (var kv in p.ideaStory) { w.Write((int)kv.Key); w.Write(kv.Value.Count); foreach (var s in kv.Value) w.Write(s); }
            w.Write(p.thoughts.Count);
            foreach (var t in p.thoughts) { w.Write(t.minute); w.Write(t.text); w.Write(t.fromAI); }
            w.Write(p.todayLog.Count); foreach (var s in p.todayLog) w.Write(s);
            // Current action
            var a = p.action;
            w.Write((byte)a.kind); WriteVec(w, a.target); w.Write(a.node?.id ?? -1); w.Write(a.fire?.id ?? -1); w.Write(a.other?.id ?? -1);
            w.Write(a.animal?.id ?? -1); w.Write(a.structure?.id ?? -1); w.Write((int)a.item); w.Write((int)a.idea); w.Write(a.workMinutes); w.Write(a.arrived); w.Write(a.reason ?? "");
        }

        // ------------------------------------------------------------ read

        public static Info ReadInfo(Stream stream)
        {
            using (var r = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("Not an Evolution save.");
                r.ReadInt32();
                return new Info { name = r.ReadString(), seed = r.ReadInt32(), year = r.ReadInt32(), population = r.ReadInt32(), ideas = r.ReadInt32(), savedAt = new DateTime(r.ReadInt64(), DateTimeKind.Utc) };
            }
        }

        public static Simulation Load(Stream stream)
        {
            using (var r = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("Not an Evolution save.");
                int version = r.ReadInt32();
                if (version > Version) throw new InvalidDataException("This save was made by a newer version of the game.");
                r.ReadString(); int seed = r.ReadInt32(); r.ReadInt32(); r.ReadInt32(); r.ReadInt32(); r.ReadInt64();

                long minute = r.ReadInt64(); bool raining = r.ReadBoolean(), storm = r.ReadBoolean(); float rainHours = r.ReadSingle();
                float snow = 0, ice = 0, yto = 0, ash = 0; bool drought = false; int vday = -1;
                if (version >= 2) { snow = r.ReadSingle(); ice = r.ReadSingle(); yto = r.ReadSingle(); drought = r.ReadBoolean(); ash = r.ReadSingle(); vday = r.ReadInt32(); }
                float wind = 0.25f, windDir = 1f, wet = 0f; var scars = new System.Collections.Generic.List<Scar>(); byte[] trample = null;
                if (version >= 4)
                {
                    wind = r.ReadSingle(); windDir = r.ReadSingle(); wet = r.ReadSingle();
                    int nsc = r.ReadInt32(); for (int i = 0; i < nsc; i++) scars.Add(new Scar { pos = ReadVec(r), radius = r.ReadSingle(), day = r.ReadInt32() });
                    trample = r.ReadBytes(World.TrampleGrid * World.TrampleGrid);
                }
                int nextId = r.ReadInt32();
                var opts = new SimOptions();
                if (version >= 2) { opts.couples = r.ReadInt32(); opts.climate = r.ReadInt32(); opts.predators = r.ReadSingle(); opts.discovery = r.ReadSingle(); }
                opts.worldGen = version >= 7 ? r.ReadInt32() : 1;
                var sim = new Simulation(seed, true, opts);
                var world = sim.world;
                world.minute = minute; world.raining = raining; world.storm = storm; world.rainHours = rainHours;
                world.snow = snow; world.pondIce = ice; world.yearTempOffset = yto; world.drought = drought; world.ash = ash; world.volcanoDay = vday;
                world.SetNextId(nextId);
                world.wind = wind; world.windDir = windDir; world.wet = wet; world.scars.AddRange(scars);
                if (trample != null) Buffer.BlockCopy(trample, 0, world.trample, 0, Math.Min(trample.Length, world.trample.Length));
                sim.rng.Read(r);
                sim.ReadCounters(r);

                int nn = r.ReadInt32();
                var nodes = new List<ResourceNode>(nn);
                for (int i = 0; i < nn; i++)
                {
                    var n = new ResourceNode
                    {
                        id = r.ReadInt32(), kind = (NodeKind)r.ReadByte(), item = (Item)r.ReadInt32(), extra = (Item)r.ReadInt32(),
                        pos = ReadVec(r), amount = r.ReadSingle(), max = r.ReadSingle(), regrowPerDay = r.ReadSingle(), extraAmount = r.ReadInt32(),
                        infinite = r.ReadBoolean(), alive = r.ReadBoolean(), radius = r.ReadSingle(), plantedByTribe = r.ReadInt32(), expiresDay = r.ReadInt32()
                    };
                    nodes.Add(n);
                }
                world.ReplaceNodes(nodes);

                world.fires.Clear();
                int nf = r.ReadInt32();
                for (int i = 0; i < nf; i++) world.fires.Add(new Fire { id = r.ReadInt32(), kind = (FireKind)r.ReadByte(), pos = ReadVec(r), fuelMinutes = r.ReadSingle(), tribe = r.ReadInt32(), alive = r.ReadBoolean() });
                world.structures.Clear();
                int ns = r.ReadInt32();
                for (int i = 0; i < ns; i++)
                {
                    var st = new Structure { id = r.ReadInt32(), kind = (StructureKind)r.ReadByte(), pos = ReadVec(r), tribe = r.ReadInt32(), capacity = r.ReadInt32(), condition = r.ReadSingle(), progress = r.ReadSingle() };
                    if (version >= 2) { st.label = r.ReadString(); st.subject = r.ReadInt32(); st.year = r.ReadInt32(); }
                    if (version >= 5) st.ruinFound = r.ReadBoolean();
                    world.structures.Add(st);
                }
                world.cave = world.structures.FirstOrDefault(s => s.kind == StructureKind.Cave);
                world.animals.Clear();
                int na = r.ReadInt32();
                for (int i = 0; i < na; i++)
                {
                    var an = new Animal { id = r.ReadInt32(), species = (Species)r.ReadByte(), pos = ReadVec(r), target = ReadVec(r), health = r.ReadSingle(), herd = r.ReadInt32(), alive = r.ReadBoolean(), hunger = r.ReadSingle(), fleeUntil = r.ReadInt32(), ageDays = r.ReadSingle() };
                    if (version >= 2) { an.ownerTribe = r.ReadInt32(); an.ownerId = r.ReadInt32(); }
                    world.animals.Add(an);
                }

                sim.tribes.Clear();
                int nt = r.ReadInt32();
                for (int i = 0; i < nt; i++)
                {
                    var t = new Tribe { id = r.ReadInt32(), name = r.ReadString(), home = ReadVec(r) };
                    int hs = r.ReadInt32(), fid = r.ReadInt32();
                    t.homeStructure = world.structures.FirstOrDefault(s => s.id == hs);
                    t.fire = world.fires.FirstOrDefault(f => f.id == fid);
                    t.woodpile = r.ReadInt32(); t.fireLitMinute = r.ReadInt64(); t.fireLostDay = r.ReadInt32(); t.foundedDay = r.ReadInt32(); t.extinct = r.ReadBoolean();
                    ReadDict(r, t.store, () => (Item)r.ReadInt32(), () => r.ReadInt32());
                    t.lexicon.stage = (SpeechStage)r.ReadInt32();
                    int nw = r.ReadInt32();
                    for (int k = 0; k < nw; k++) { var word = new Word { concept = r.ReadString(), sound = r.ReadString(), coinedBy = r.ReadInt32(), coinedDay = r.ReadInt32(), uses = r.ReadInt32() }; t.lexicon.words[word.concept] = word; }
                    int ntools = r.ReadInt32();
                    for (int k = 0; k < ntools; k++) t.tools.Add(new ToolRecord { item = (Item)r.ReadInt32(), makerId = r.ReadInt32(), maker = r.ReadString(), year = r.ReadInt32(), day = r.ReadInt32(), materials = r.ReadString(), method = r.ReadString(), firstEver = r.ReadBoolean() });
                    if (version >= 2)
                    {
                        int nwr = r.ReadInt32(); for (int k = 0; k < nwr; k++) t.written.Add((Idea)r.ReadInt32());
                        t.era = (Era)r.ReadInt32(); t.leaderId = r.ReadInt32();
                        int nm = r.ReadInt32(); for (int k = 0; k < nm; k++) t.myths.Add(new Myth { title = r.ReadString(), text = r.ReadString(), year = r.ReadInt32(), tellerId = r.ReadInt32() });
                        int nv = r.ReadInt32(); for (int k = 0; k < nv; k++) t.visitedIslets.Add(r.ReadInt32());
                    }
                    if (version >= 8) { t.townsfolk = r.ReadSingle(); t.dirtyPower = r.ReadSingle(); }
                    sim.tribes.Add(t);
                }

                sim.people.Clear(); sim.byId.Clear(); sim.InvalidateAlive();
                int np = r.ReadInt32();
                var pending = new List<(Person p, int node, int fire, int other, int animal, int structure)>();
                for (int i = 0; i < np; i++)
                {
                    var p = ReadPerson(r, version, out var refs);
                    sim.people.Add(p); sim.byId[p.id] = p; sim.Wire(p);
                    pending.Add((p, refs.node, refs.fire, refs.other, refs.animal, refs.structure));
                }
                foreach (var (p, node, fire, other, animal, structure) in pending)
                {
                    p.action.node = node >= 0 ? sim.NodeById(node) : null;
                    p.action.fire = fire >= 0 ? world.fires.FirstOrDefault(f => f.id == fire) : null;
                    p.action.other = sim.Get(other);
                    p.action.animal = animal >= 0 ? world.animals.FirstOrDefault(a => a.id == animal) : null;
                    p.action.structure = structure >= 0 ? world.structures.FirstOrDefault(s => s.id == structure) : null;
                }

                sim.chronicle.entries.Clear();
                int ne = r.ReadInt32();
                for (int i = 0; i < ne; i++) sim.chronicle.entries.Add(new ChronicleEntry { minute = r.ReadInt64(), year = r.ReadInt32(), day = r.ReadInt32(), kind = (EventKind)r.ReadByte(), text = r.ReadString(), personId = r.ReadInt32(), where = ReadVec(r) });
                sim.chronicle.census.Clear();
                int nc = r.ReadInt32();
                for (int i = 0; i < nc; i++) sim.chronicle.census.Add((r.ReadInt32(), r.ReadInt32(), r.ReadInt32()));
                sim.everDiscovered.Clear();
                int nd = r.ReadInt32();
                for (int i = 0; i < nd; i++) sim.everDiscovered.Add((Idea)r.ReadInt32());
                sim.usedNames.Clear();
                int nu = r.ReadInt32();
                for (int i = 0; i < nu; i++) sim.usedNames.Add(r.ReadString());
                sim.thoughtFeed.Clear();
                int nfeed = r.ReadInt32();
                for (int i = 0; i < nfeed; i++) sim.thoughtFeed.Add(new FeedEntry { personId = r.ReadInt32(), name = r.ReadString(), minute = r.ReadInt64(), text = r.ReadString(), fromAI = r.ReadBoolean(), idea = r.ReadBoolean() });
                if (version >= 2)
                {
                    int nr = r.ReadInt32(); for (int i = 0; i < nr; i++) { int a = r.ReadInt32(), b = r.ReadInt32(); sim.relations[(a, b)] = r.ReadSingle(); }
                    int ny = r.ReadInt32(); for (int i = 0; i < ny; i++) sim.yearSummaries.Add(r.ReadString());
                }
                if (version >= 3) { int nfy = r.ReadInt32(); for (int i = 0; i < nfy; i++) sim.firstYear[(Idea)r.ReadInt32()] = r.ReadInt32(); }
                if (version >= 8) { world.carbon = r.ReadSingle(); sim.transcended = r.ReadBoolean(); sim.transcendedYear = r.ReadInt32(); }
                if (version >= 9) world.seaRise = r.ReadSingle();
                if (version >= 10) { int nh = r.ReadInt32(); for (int i = 0; i < nh; i++) sim.worldHistory.Add((r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadInt32())); }
                if (version < 11) sim.RebuildLives();
                if (version >= 12)
                    foreach (var t in sim.tribes)
                    {
                        t.rule = (Rule)r.ReadByte(); t.dynastyId = r.ReadInt32(); t.ruleSince = r.ReadInt32();
                        int nl = r.ReadInt32(); t.laws = new List<string>(); for (int i = 0; i < nl; i++) t.laws.Add(r.ReadString());
                        t.raidedDay = r.ReadInt32(); string lk = r.ReadString(); t.lossKind = lk.Length > 0 ? lk : null; t.lossDay = r.ReadInt32(); t.lossDead = r.ReadInt32();
                        int nm = r.ReadInt32(); t.memorials = new List<Memorial>(); for (int i = 0; i < nm; i++) t.memorials.Add(new Memorial { pos = ReadVec(r), year = r.ReadInt32(), what = r.ReadString() });
                    }
                if (version >= 14) { int ncut = r.ReadInt32(); var cuts = new List<(int, int, int)>(); for (int i = 0; i < ncut; i++) cuts.Add((r.ReadInt32(), r.ReadInt32(), r.ReadInt32())); world.ReplayCuts(cuts); }
                if (version >= 14) foreach (var t in sim.tribes) { t.everAtWar = r.ReadBoolean(); t.breedYears = r.ReadInt32(); }
                if (version >= 15)
                {
                    foreach (var t in sim.tribes)
                    {
                        t.coins = r.ReadBoolean(); t.library = r.ReadBoolean(); t.price = r.ReadSingle(); t.books = r.ReadInt32(); t.plays = r.ReadInt32(); t.fallenDay = r.ReadInt32(); t.tributeTo = r.ReadInt32(); t.tributeUntil = r.ReadInt32();
                        int nm = r.ReadInt32(); t.met.Clear(); for (int i = 0; i < nm; i++) t.met.Add(r.ReadInt32());
                    }
                    var bits = r.ReadBytes(Simulation.SeenN * Simulation.SeenN / 8);
                    for (int y = 0; y < Simulation.SeenN; y++) for (int x = 0; x < Simulation.SeenN; x++) { int i = y * Simulation.SeenN + x; world.seen[x, y] = (bits[i >> 3] & (1 << (i & 7))) != 0; }
                    world.seenVersion++;
                }
                else foreach (var t in sim.tribes) if (!t.extinct) sim.Reveal(t.home, 1500f);      // an old save: what the peoples know around their homes
                sim.greats.Clear();
                if (version >= 16)
                {
                    foreach (var t in sim.tribes) { t.hospital = r.ReadBoolean(); t.vaccinated = r.ReadBoolean(); t.quarantined = r.ReadBoolean(); }
                    int ng = r.ReadInt32();
                    for (int i = 0; i < ng; i++)
                    {
                        var g = new Great { personId = r.ReadInt32(), name = r.ReadString(), female = r.ReadBoolean(), tribe = r.ReadInt32(), year = r.ReadInt32(), born = r.ReadInt32(), died = r.ReadInt32(), skin = r.ReadSingle(), hair = r.ReadSingle() };
                        int ni = r.ReadInt32(); for (int k = 0; k < ni; k++) g.ideas.Add((Idea)r.ReadInt32());
                        sim.greats.Add(g);
                    }
                }
                sim.champions.Clear(); sim.chronicle.keep.Clear();
                if (version >= 17)
                {
                    foreach (var t in sim.tribes) { t.bakery = r.ReadBoolean(); t.tavern = r.ReadBoolean(); t.streetFood = r.ReadBoolean(); t.restaurant = r.ReadBoolean(); }
                    int nc2 = r.ReadInt32();
                    for (int i = 0; i < nc2; i++) sim.champions.Add(new Champion { personId = r.ReadInt32(), tribe = r.ReadInt32(), year = r.ReadInt32(), name = r.ReadString(), sport = r.ReadString(), female = r.ReadBoolean() });
                    int nk = r.ReadInt32();
                    for (int i = 0; i < nk; i++) sim.chronicle.keep.Add(new ChronicleEntry { minute = r.ReadInt64(), year = r.ReadInt32(), day = r.ReadInt32(), kind = (EventKind)r.ReadByte(), text = r.ReadString(), personId = r.ReadInt32(), where = ReadVec(r) });
                }
                else foreach (var e in sim.chronicle.entries) if (Chronicle.Keeps(e.kind)) sim.chronicle.keep.Add(e);      // an old save: what is left of the chronicle
                sim.outlaws.Clear();
                if (version >= 18)
                {
                    foreach (var t in sim.tribes) { t.watch = r.ReadInt32(); t.processions = r.ReadInt32(); t.greatTemple = r.ReadBoolean(); t.zoo = r.ReadBoolean(); }
                    int no = r.ReadInt32();
                    for (int i = 0; i < no; i++) sim.outlaws.Add(new Outlaw { name = r.ReadString(), tribe = r.ReadInt32(), from = r.ReadInt32(), until = r.ReadInt32(), female = r.ReadBoolean(), end = r.ReadString() });
                }
                else foreach (var t in sim.tribes) t.watch = Simulation.WatchFor(t);      // an old save: the watch they would have by now, without the news of it
                if (version >= 28)
                    foreach (var t in sim.tribes) t.market = r.ReadInt32();
                if (version >= 27)
                    foreach (var t in sim.tribes) { t.shown = r.ReadInt32(); t.space = r.ReadInt32(); t.floodUntil = r.ReadInt64(); t.rubbleUntil = r.ReadInt64(); t.rebuildUntil = r.ReadInt64(); }
                if (version >= 26)
                    foreach (var t in sim.tribes) { t.tourism = r.ReadInt32(); t.faith = r.ReadInt32(); t.treaties = r.ReadInt32(); t.warMemorial = r.ReadBoolean(); }
                if (version >= 25)
                    foreach (var t in sim.tribes) { t.league = r.ReadInt32(); t.cups = r.ReadInt32(); t.robberies = r.ReadInt32(); }
                if (version >= 24)
                    foreach (var t in sim.tribes) { t.jobs = r.ReadInt32(); t.fashion = r.ReadInt32(); t.park = r.ReadInt32(); }
                if (version >= 23)
                    foreach (var t in sim.tribes) { t.music = r.ReadInt32(); t.works = r.ReadInt32(); }
                if (version >= 22)
                    foreach (var t in sim.tribes) { t.transport = r.ReadInt32(); t.holidays = r.ReadInt32(); t.memoirs = r.ReadInt32(); t.marketHall = r.ReadBoolean(); }
                if (version >= 21)
                    foreach (var t in sim.tribes) { t.medicine = r.ReadInt32(); t.fires = r.ReadInt32(); t.brigade = r.ReadInt32(); t.shops = r.ReadInt32(); t.greatFireYear = r.ReadInt32(); t.hospitalBirth = r.ReadBoolean(); t.cinema = r.ReadBoolean(); }
                if (version >= 20)
                    foreach (var t in sim.tribes) { t.council = r.ReadBoolean(); t.court = r.ReadBoolean(); t.parliament = r.ReadBoolean(); t.newQuarter = r.ReadBoolean(); t.campaigns = r.ReadInt32(); t.protests = r.ReadInt32(); t.media = r.ReadInt32(); t.arrivals = r.ReadInt32(); t.movedIn = r.ReadInt32(); }
                sim.yearStats.Clear();
                if (version >= 19)
                {
                    foreach (var t in sim.tribes) { t.school = r.ReadInt32(); t.graduations = r.ReadInt32(); t.ships = r.ReadInt32(); t.wrecks = r.ReadInt32(); t.literacy = r.ReadSingle(); t.lighthouse = r.ReadBoolean(); t.observatory = r.ReadBoolean(); t.laboratory = r.ReadBoolean(); }
                    int ny = r.ReadInt32();
                    for (int i = 0; i < ny; i++) sim.yearStats.Add(new YearStat { year = r.ReadInt32(), people = r.ReadInt32(), births = r.ReadInt32(), deaths = r.ReadInt32(), thefts = r.ReadInt32(), trials = r.ReadInt32(), townsfolk = r.ReadSingle(), price = r.ReadSingle(), literacy = r.ReadSingle(), ships = r.ReadInt32(), schools = r.ReadInt32() });
                }
                if (version >= 13) world.floodCount = r.ReadInt32();
                if (version >= 13)
                    foreach (var t in sim.tribes)
                    {
                        t.faithWay = r.ReadInt32(); t.seawall = r.ReadBoolean();
                        int nst = r.ReadInt32(); t.statues = new List<Statue>();
                        for (int i = 0; i < nst; i++) t.statues.Add(new Statue { pos = ReadVec(r), year = r.ReadInt32(), name = r.ReadString(), title = r.ReadString(), female = r.ReadBoolean(), monument = r.ReadBoolean(), personId = r.ReadInt32() });
                    }
                if (version < 12)
                    foreach (var t in sim.tribes)
                    {
                        // older saves: a people already in its kingdom or republic years gets the rule that fits
                        t.rule = sim.RuleForAge(t);
                    }
                sim.StatBaseline();
                return sim;
            }
        }

        static Person ReadPerson(BinaryReader r, int version, out (int node, int fire, int other, int animal, int structure) refs)
        {
            var p = new Person
            {
                id = r.ReadInt32(), name = r.ReadString(), sex = (Sex)r.ReadByte(), ageDays = r.ReadSingle(), bornDay = r.ReadInt32(), generation = r.ReadInt32(),
                motherId = r.ReadInt32(), fatherId = r.ReadInt32(), partnerId = r.ReadInt32(), tribe = r.ReadInt32(), alive = r.ReadBoolean()
            };
            p.causeOfDeath = r.ReadString(); if (p.causeOfDeath == "") p.causeOfDeath = null;
            p.diedDay = r.ReadInt32();
            p.genes = new Genome();
            for (int i = 0; i < 8; i++) p.genes[i] = r.ReadSingle();
            p.inbreeding = r.ReadSingle(); p.pos = ReadVec(r); p.nextDecision = r.ReadInt32();
            p.hunger = r.ReadSingle(); p.thirst = r.ReadSingle(); p.fatigue = r.ReadSingle(); p.cold = r.ReadSingle(); p.loneliness = r.ReadSingle(); p.fear = r.ReadSingle();
            p.health = r.ReadSingle(); p.sickness = r.ReadSingle(); p.injury = r.ReadSingle(); p.bodyHeat = r.ReadSingle();
            p.pregnant = r.ReadBoolean(); p.conceivedDay = r.ReadInt32(); p.pregnantById = r.ReadInt32(); p.lastBirthDay = r.ReadInt32();
            p.wearsClothes = r.ReadBoolean(); p.discoveries = r.ReadInt32(); p.wordsCoined = r.ReadInt32(); p.nurture = r.ReadSingle();
            if (version >= 2)
            {
                p.genes.skinTone = r.ReadSingle(); p.genes.hairColor = r.ReadSingle(); p.genes.height = r.ReadSingle();
                p.role = (Role)r.ReadByte(); p.mood = r.ReadSingle(); p.grief = r.ReadSingle(); p.nameMeaning = r.ReadString(); if (p.nameMeaning == "") p.nameMeaning = null;
                p.clothesCloth = r.ReadBoolean(); p.onBoat = r.ReadBoolean();
            }
            if (version >= 4) { p.burn = r.ReadSingle(); p.anger = r.ReadSingle(); p.joy = r.ReadSingle(); }
            if (version >= 5) { p.genes.eyeColor = r.ReadSingle(); p.genes.build = r.ReadSingle(); p.scars = r.ReadInt32(); }
            else
            {
                // older saves: looks the person never had, made up once from who they are
                uint h = (uint)(p.id * 2654435761u);
                p.genes.eyeColor = Math.Max(0f, (h % 1000) / 1000f * (1.05f - p.genes.skinTone * 0.85f));
                p.genes.build = 0.3f + ((h / 1000) % 1000) / 2500f;
            }
            if (version >= 6) p.immunity = r.ReadSingle();
            if (version >= 7) { p.offences = r.ReadInt32(); p.exiledUntil = r.ReadInt32(); }
            if (version >= 11)
            {
                p.kills = r.ReadInt32(); p.bigKills = r.ReadInt32(); p.heals = r.ReadInt32(); p.taught = r.ReadInt32();
                p.epithet = r.ReadString(); if (p.epithet == "") p.epithet = null;
                int nlife = r.ReadInt32(); for (int i = 0; i < nlife; i++) p.life.Add(new LifeEntry { year = r.ReadInt32(), age = r.ReadInt32(), text = r.ReadString() });
            }
            p.lastInjury = p.injury;
            ReadDict(r, p.inventory, () => (Item)r.ReadInt32(), () => r.ReadInt32());
            ReadDict(r, p.skills, () => (Idea)r.ReadInt32(), () => r.ReadSingle());
            ReadDict(r, p.foodBeliefs, () => (Item)r.ReadInt32(), () => (FoodBelief)r.ReadByte());
            int nk = r.ReadInt32(); for (int i = 0; i < nk; i++) p.knownNodes.Add(r.ReadInt32());
            ReadDict(r, p.affinity, () => r.ReadInt32(), () => r.ReadSingle());
            ReadDict(r, p.learnedDay, () => (Idea)r.ReadInt32(), () => r.ReadInt32());
            ReadDict(r, p.learnedFrom, () => (Idea)r.ReadInt32(), () => r.ReadString());
            int ns = r.ReadInt32();
            for (int i = 0; i < ns; i++) { var idea = (Idea)r.ReadInt32(); int c = r.ReadInt32(); var list = new List<string>(); for (int k = 0; k < c; k++) list.Add(r.ReadString()); p.ideaStory[idea] = list; }
            int nt = r.ReadInt32();
            for (int i = 0; i < nt; i++) p.thoughts.Add(new Thought { minute = r.ReadInt64(), text = r.ReadString(), fromAI = r.ReadBoolean() });
            int nl = r.ReadInt32(); for (int i = 0; i < nl; i++) p.todayLog.Add(r.ReadString());
            var a = new PersonAction { kind = (ActionKind)r.ReadByte(), target = ReadVec(r) };
            int node = r.ReadInt32(), fire = r.ReadInt32(), other = r.ReadInt32(), animal = r.ReadInt32(), structure = r.ReadInt32();
            a.item = (Item)r.ReadInt32(); a.idea = (Idea)r.ReadInt32(); a.workMinutes = r.ReadSingle(); a.arrived = r.ReadBoolean(); a.reason = r.ReadString();
            p.action = a;
            refs = (node, fire, other, animal, structure);
            return p;
        }

        // ------------------------------------------------------------ helpers

        static void WriteVec(BinaryWriter w, Vec2 v) { w.Write(v.x); w.Write(v.y); }
        static Vec2 ReadVec(BinaryReader r) => new Vec2(r.ReadSingle(), r.ReadSingle());

        static void WriteDict<K, V>(BinaryWriter w, Dictionary<K, V> d, Action<K> wk, Action<V> wv)
        {
            w.Write(d.Count);
            foreach (var kv in d) { wk(kv.Key); wv(kv.Value); }
        }

        static void ReadDict<K, V>(BinaryReader r, Dictionary<K, V> d, Func<K> rk, Func<V> rv)
        {
            d.Clear();
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++) { var k = rk(); d[k] = rv(); }
        }
    }
}
