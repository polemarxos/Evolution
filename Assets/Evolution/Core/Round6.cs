using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round six: walled towns besieged and taken, coins and the price of bread, books and libraries and the
    /// first plays, explorers sent out to the edge of the known land (and the map filling in behind them), and first
    /// meetings with distant peoples.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int SiegesLaid, TownsFallen, CoinsStruck, Expeditions, FirstContacts, PlaysStaged, LibrariesBuilt;
        public static bool TestFall;

        // ------------------------------------------------------------ sieges

        /// <summary>A walled camp is not taken in an afternoon: the attackers camp before the walls and storm them at the end.</summary>
        void MaybeSiege(Campaign c, Tribe defender)
        {
            if (Walls(defender) == 0 || defender.townsfolk >= 300f) return;
            c.siege = true;
            c.to = defender.home - (defender.home - c.from).Normalized * (WallRadius(defender) + 14f);
            c.battleEnd = c.arrive + 8 * 60;       // a day before the walls, the assault in its last hour
            c.home = c.battleEnd + (c.arrive - c.start);
            SiegesLaid++;
        }

        /// <summary>The ring the walls are built on (the view uses the same).</summary>
        public float WallRadius(Tribe t) => Math.Min(48f, Math.Max(26f, 26f + Members(t.id).Count * 0.6f));

        /// <summary>The walls are stormed: the camp burns, the ruler is cast out and the town pays tribute for ten years.</summary>
        void TownFalls(Tribe att, Tribe def)
        {
            def.fallenDay = world.Day; TownsFallen++;
            var old = Get(def.leaderId);
            var next = Members(def.id).Where(p => p.IsAdult && p.id != def.leaderId && p.AgeYears < 60f).OrderByDescending(p => p.genes.strength + p.genes.intelligence * 0.5f).FirstOrDefault();
            if (next != null)
            {
                def.leaderId = next.id; def.ruleSince = world.Year;
                if (def.rule == Rule.Kingdom) def.dynastyId = next.id;
            }
            def.tributeTo = att.id; def.tributeUntil = world.Year + 10;
            foreach (var it in def.store.Keys.Where(k => Items.Get(k).isFood).ToList()) { int take = def.Stock(it) / 2; if (take > 0) { def.Take(it, take); att.Put(it, take); } }
            def.townsfolk *= 0.85f;
            foreach (var p in Members(def.id)) { p.fear = Math.Max(p.fear, 0.8f); p.Think(world.minute, $"They came over the walls in the night. The houses are burning. Where are the children?", "fell" + world.Day); }
            chronicle.Add(world, EventKind.War, $"{att.name} stormed the walls of {def.name}. The houses burned through the night.", null, def.home);
            if (old != null && old.alive && next != null) chronicle.Add(world, EventKind.Tribe, $"{old.name} was cast out of {def.name}, and {next.name} rules there now.", null, def.home);
            chronicle.Add(world, EventKind.Tribe, $"{def.name} must send a share of every harvest to {att.name} for ten years.", null, def.home);
            if (def.rule == Rule.Kingdom && old != null) RaiseMonument(att, "the taking of " + def.name);
        }

        /// <summary>For the visual test: a siege of this people's walls right now, in camp or at the assault.</summary>
        public Campaign TestSiege(Tribe def, Vec2 from, Era era, bool assault)
        {
            var c = new Campaign { attacker = def.id, defender = def.id, from = from, era = era, soldiers = 16, won = true, siege = true };
            c.to = def.home - (def.home - from).Normalized * (WallRadius(def) + 14f);
            long m = world.minute;
            c.start = m - 120; c.arrive = m - (assault ? 430 : 120); c.battleEnd = c.arrive + 480; c.home = c.battleEnd + 120;
            campaigns.Clear(); campaigns.Add(c);
            return c;
        }

        void YearlyTribute()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.tributeTo < 0 || t.tributeTo >= tribes.Count) continue;
                var to = tribes[t.tributeTo];
                if (world.Year > t.tributeUntil || to.extinct)
                {
                    if (!to.extinct) chronicle.Add(world, EventKind.Tribe, $"{t.name} has paid its last tribute to {to.name} and is its own master again.", null, t.home);
                    t.tributeTo = -1; continue;
                }
                foreach (var it in t.store.Keys.Where(k => Items.Get(k).isFood).ToList()) { int take = t.Stock(it) / 5; if (take > 0) { t.Take(it, take); to.Put(it, take); } }
                ChangeAttitude(t.id, to.id, -0.05f);
            }
        }

        // ------------------------------------------------------------ coins and prices

        static readonly string[] coinMarks = { "an owl", "an ear of wheat", "a horse", "a ship", "the sun", "a bull" };

        void YearlyMoney()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                if (!t.coins && t.era >= Era.BronzeAge && TribeHas(t.id, Idea.Metalwork) && (TribeHas(t.id, Idea.Writing) || t.townsfolk > 150f) && rng.Chance(0.25f))
                {
                    t.coins = true; CoinsStruck++;
                    string mark = t.rule == Rule.Kingdom ? "the ruler's head" : coinMarks[(t.id * 7 + world.Year) % coinMarks.Length];
                    chronicle.Add(world, EventKind.Discovery, t.era >= Era.IronAge ? $"{t.name} struck its first coins: little discs of silver, stamped with {mark}." : $"{t.name} struck its first coins: little discs of bronze, stamped with {mark}.", null, t.home);
                }
                // the price of bread: up in a drought or after a war, back down after good harvests
                float before = t.price;
                float push = (world.drought ? 0.35f : -0.08f) + (t.raidedDay > world.Day - 360 ? 0.15f : 0f) + (t.tributeTo >= 0 ? 0.08f : 0f) + rng.Range(-0.1f, 0.12f);
                t.price = Math.Max(0.6f, Math.Min(3f, t.price + push + (1f - t.price) * 0.25f));
                if (!t.coins || t.townsfolk < 50f) continue;
                if (before < 1.8f && t.price >= 1.8f)
                    chronicle.Add(world, EventKind.Tribe, $"Bread costs twice what it did in {t.name}. The poor line up at the granary doors, and the merchants keep their shutters closed.", null, t.home);
                else if (before >= 1.6f && t.price < 1.2f)
                    chronicle.Add(world, EventKind.Tribe, $"The harvest was good and prices in {t.name} have fallen again.", null, t.home);
            }
        }

        // ------------------------------------------------------------ books, libraries, plays

        void YearlyBooks()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || !TribeHas(t.id, Idea.Writing) || t.era < Era.BronzeAge || Members(t.id).Count == 0) continue;
                int n = 1 + (int)(Math.Sqrt(Math.Max(0f, t.townsfolk)) / 10f);
                if (TribeHas(t.id, Idea.Paper)) n *= 3;
                if (TribeHas(t.id, Idea.Printing)) n *= 10;
                t.books += n;
                if (!t.library && t.books >= 40 && TribeHas(t.id, Idea.Masonry))
                {
                    t.library = true; LibrariesBuilt++;
                    chronicle.Add(world, EventKind.Milestone, TribeHas(t.id, Idea.Paper)
                        ? $"{t.name} opened a library: {t.books} books on its shelves, and anyone who can read may come in."
                        : $"{t.name} built a library: {t.books} scrolls on its shelves, and anyone who can read may come in.", null, t.home);
                }
                if (t.era >= Era.IronAge && t.plays == 0 && rng.Chance(0.35f))
                {
                    string spirit = Spirit(t);
                    chronicle.Add(world, EventKind.Milestone, spirit != null
                        ? $"The first play was staged in {t.name}: actors in masks told the story of {spirit}, and the whole town came to watch."
                        : $"The first play was staged in {t.name}: actors in masks told an old story, and the whole town came to watch.", null, t.home);
                    t.plays = 1; PlaysStaged++;
                }
                else if (t.plays > 0) t.plays++;
            }
        }

        /// <summary>For the view: a play is on this evening (every tenth evening, 17-19 h) in a town that has a theatre.</summary>
        public bool PlayTonight(Tribe t) => t != null && t.plays > 0 && world.Day % 10 == (t.id % 10) && world.HourOfDay > 16.5f && world.HourOfDay < 19.5f;

        // ------------------------------------------------------------ explorers and the map

        public const int SeenN = 128;
        /// <summary>What anyone has seen of the world (for the map), 128 x 128 cells of 32 m.</summary>
        public float SeenCell => World.Grid * World.Cell / SeenN;

        public void Reveal(Vec2 at, float r)
        {
            float cs = SeenCell; int rr = (int)Math.Ceiling(r / cs);
            int cx = (int)(at.x / cs), cy = (int)(at.y / cs);
            for (int y = cy - rr; y <= cy + rr; y++)
                for (int x = cx - rr; x <= cx + rr; x++)
                {
                    if (x < 0 || y < 0 || x >= SeenN || y >= SeenN || world.seen[x, y]) continue;
                    float dx = (x + 0.5f) * cs - at.x, dy = (y + 0.5f) * cs - at.y;
                    if (dx * dx + dy * dy <= r * r) { world.seen[x, y] = true; world.seenVersion++; }
                }
        }
        public bool Seen(Vec2 at) { float cs = SeenCell; int x = (int)(at.x / cs), y = (int)(at.y / cs); return x >= 0 && y >= 0 && x < SeenN && y < SeenN && world.seen[x, y]; }

        /// <summary>Every half hour: what the people (and their towns) can see from where they are.</summary>
        void TickSeen()
        {
            if (world.minute % 30 != 0) return;
            foreach (var p in alivePeople) Reveal(p.pos, p.explorer ? 320f : 160f);
            if (world.minute % 600 == 0)
                foreach (var t in tribes) if (!t.extinct) Reveal(t.home, t.townsfolk > 200f ? 500f + (float)Math.Sqrt(t.townsfolk) * 2f : 300f);
        }

        void YearlyExpeditions()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.NewStoneAge || world.minute < t.expeditionUntil) continue;
                var folk = Members(t.id).Where(p => p.IsAdult && p.AgeYears < 50f && p.id != t.leaderId && p.health > 0.6f && !p.pilgrim
                                                 && !alivePeople.Any(c => c.motherId == p.id && c.AgeYears < 3f)).ToList();
                if (folk.Count < 4 || !rng.Chance(TribeHas(t.id, Idea.Mapmaking) ? 0.7f : 0.35f)) continue;
                // the nearest stretch of the same land nobody has seen yet, a good way out
                Vec2 best = default; float bd = float.MaxValue; bool found = false;
                float cs = SeenCell;
                for (int y = 0; y < SeenN; y += 2)
                    for (int x = 0; x < SeenN; x += 2)
                    {
                        if (world.seen[x, y]) continue;
                        var q = new Vec2((x + 0.5f) * cs, (y + 0.5f) * cs);
                        float d = Vec2.SqrDist(q, t.home);
                        if (d < 900f * 900f || d > 5000f * 5000f || d >= bd || !world.IsWalkable(q) || world.InCave(q) || !OnSameLand(t.home, q)) continue;
                        bd = d; best = q; found = true;
                    }
                if (!found) continue;
                t.expeditionTo = best; t.expeditionUntil = world.minute + 9L * World.MinutesPerDay; t.expeditionReached = false;
                int n = 0;
                foreach (var p in folk.OrderByDescending(p => p.genes.curiosity).Take(3)) { p.explorer = true; n++; p.Think(world.minute, "We go out to the land nobody has seen. I will remember every hill and river.", "explore" + world.Year); }
                Expeditions++;
                string dir = Compass(best - t.home);
                chronicle.Add(world, EventKind.Tribe, $"{n} explorers set out from {t.name} towards the unknown land {dir}.", null, t.home);
            }
        }

        static string Compass(Vec2 d)
        {
            float a = (float)(Math.Atan2(d.y, d.x) * 180.0 / Math.PI);
            return a > 45f && a <= 135f ? "in the north" : a > -45f && a <= 45f ? "in the east" : a > -135f && a <= -45f ? "in the south" : "in the west";
        }

        /// <summary>An explorer's day: out to the edge, a look round, home again with the news.</summary>
        public bool ExplorerTarget(Person p, out Vec2 to, out string why)
        {
            to = default; why = null;
            if (!p.explorer) return false;
            var t = TribeOf(p);
            if (t == null || world.minute > t.expeditionUntil) { p.explorer = false; return false; }
            if (!t.expeditionReached && Vec2.Dist(p.pos, t.expeditionTo) < 40f) ExpeditionArrives(t);
            if (!t.expeditionReached) { to = t.expeditionTo + new Vec2((p.id % 5) - 2f, (p.id % 3) - 1f) * 2f; why = "On and on, to where no one of us has been. What is past that ridge?"; return true; }
            if (Vec2.Dist(p.pos, t.home) < 30f) { p.explorer = false; return false; }
            to = t.home; why = "Home again, with so much to tell."; return true;
        }

        void ExpeditionArrives(Tribe t)
        {
            t.expeditionReached = true;
            var at = t.expeditionTo;
            // a people they have never met, living near where they went?
            foreach (var o in tribes)
            {
                if (o == t || o.extinct || t.met.Contains(o.id) || Vec2.Dist(o.home, at) > 900f) continue;
                t.met.Add(o.id); o.met.Add(t.id); FirstContacts++;
                ChangeAttitude(t.id, o.id, 0.1f);
                string gift = o.era >= Era.BronzeAge ? "bronze pins" : TribeHas(o.id, Idea.Pottery) ? "painted pots" : "shell beads";
                chronicle.Add(world, EventKind.Tribe, $"Explorers from {t.name} came upon {o.name}: people they had never seen, speaking words they did not know. They came home with {gift} and a new name to remember.", null, o.home);
                return;
            }
            bool river = world.rivers.Any(rv => !rv.still && rv.path.Any(q => Vec2.SqrDist(q, at) < 300f * 300f));
            bool sea = false; for (int k = 0; k < 16 && !sea; k++) sea = world.IsWaterAt(at + new Vec2((float)Math.Cos(k * 0.39f), (float)Math.Sin(k * 0.39f)) * 350f);
            float h = world.HeightAt(at);
            string what = h > World.SeaLevel + 70f ? "high mountains, cold and bare, with the whole land below them"
                        : river ? "a great river, wide and full of fish" : sea ? "the shore of a far sea" : world.BiomeAt(at) == Biome.Forest ? "deep forest where the deer have never seen a hunter" : "open grassland with herds as far as they could see";
            chronicle.Add(world, EventKind.Tribe, $"The explorers of {t.name} reached {what}.", null, at);
        }

        // ------------------------------------------------------------ children

        [NonSerialized] public int HideAndSeek, Quarrels, Lessons;
        /// <summary>More of a child's day: hide-and-seek among the trees, a tower of stones, a quarrel with a brother or
        /// sister and making it up again, lessons in the morning once the people write, and small jobs for the older ones.</summary>
        public delegate void Adder(float s, ActionKind k, Vec2 target, string reason, float work = 0, ResourceNode node = null, Fire fire = null, Item item = Item.None, Idea idea = default, Animal animal = null, Structure st = null, Person other = null);
        void KidsGames(Person p, Tribe tribe, Person mate, float idle, float distHome, Adder Add)
        {
            float age = p.AgeYears, hr = world.HourOfDay;
            if (p.hunger > 0.55f || p.thirst > 0.55f) return;
            // the little ones build towers of pebbles by the fire and knock them down again
            if (age >= 2f && age < 5f && distHome < 30f)
                Add(idle * 0.45f, ActionKind.Idle, tribe.home + new Vec2(2.5f, 1.5f) + rng.InCircle(2f), rng.Chance(0.5f) ? "A tower of stones! Higher, higher... it falls! Again!" : "One stone, two stones, three stones.", 10);
            // hide-and-seek: the one who counts stands at a tree with eyes shut, the others hide behind trees and rocks
            if (age >= 5f && age < 12f && mate != null && !world.IsDark && world.snow < 0.3f && distHome < 120f)
            {
                bool counter = (world.minute / 20 + mate.id) % 2 == 0 && p.id < mate.id;
                ResourceNode cover = null; float cd = 30f * 30f;
                foreach (var n in world.NodesNear(p.pos, 30f))
                    if (n.alive && (n.kind == NodeKind.Tree || n.kind == NodeKind.GraniteRocks || n.kind == NodeKind.LimestoneRocks)) { float d = Vec2.SqrDist(n.pos, p.pos); if (d > 64f && d < cd) { cd = d; cover = n; } }
                if (cover != null)
                {
                    if (counter) Add(idle * 0.55f, ActionKind.Idle, p.pos, rng.Chance(0.5f) ? "...eight, nine, ten! Ready or not, here I come!" : "Eyes shut. One, two, three, four...", 6);
                    else
                    {
                        var behind = cover.pos + (cover.pos - mate.pos).Normalized * 1.1f;
                        Add(idle * 0.55f, ActionKind.Wander, behind, $"Shh! Behind the {(cover.kind == NodeKind.Tree ? "big tree" : "rocks")}. {mate.name} won't find me here.", 6);
                    }
                    HideAndSeek++;
                }
            }
            // brothers and sisters: a quarrel over a stick or a toy, and making up again later
            if (age >= 4f && age < 13f && p.motherId >= 0)
            {
                Person sib = null;
                foreach (var o in alivePeople) if (o != p && o.motherId == p.motherId && o.AgeYears >= 3f && o.AgeYears < 14f && Vec2.SqrDist(o.pos, p.pos) < 10f * 10f) { sib = o; break; }
                if (sib != null && rng.Chance(0.02f))
                {
                    float aff = p.Affinity(sib.id);
                    if (aff > -0.2f && p.anger < 0.3f && rng.Chance(0.5f))
                    {
                        p.anger = Math.Min(1f, p.anger + 0.3f); sib.anger = Math.Min(1f, sib.anger + 0.3f);
                        p.AddAffinity(sib.id, -0.08f); sib.AddAffinity(p.id, -0.08f);
                        p.Think(world.minute, rng.Chance(0.5f) ? $"That's mine! Give it back, {sib.name}!" : $"{sib.name} always gets the best one. It's not fair!", "sib" + world.Day);
                        sib.Think(world.minute, $"I had it first! Go away, {p.name}!", "sib" + world.Day);
                        Quarrels++;
                    }
                    else if (p.anger < 0.2f)
                    {
                        p.AddAffinity(sib.id, 0.12f); sib.AddAffinity(p.id, 0.12f);
                        p.Think(world.minute, rng.Chance(0.5f) ? $"Sorry, {sib.name}. You can have it." : $"{sib.name} and me, we are best together.", "sibok" + world.Day);
                    }
                }
            }
            // lessons in the morning once the people write: signs in wet clay, wax tablets, slates, exercise books, screens
            if (age >= 6f && age < 13f && TribeHas(tribe.id, Idea.Writing) && world.Day % 7 < 5 && hr >= 8f && hr < 11f && distHome < 200f)
            {
                Person teacher = null;
                foreach (var o in Members(tribe.id)) if (o.IsAdult && !IsAsleep(o) && (o.role == Role.Priest || o.AgeYears > 35f) && Vec2.Dist(o.pos, tribe.home) < 80f) { teacher = o; break; }
                if (teacher != null)
                {
                    string slate = tribe.era >= Era.Information ? "on our screens" : tribe.era >= Era.Modern ? "in our exercise books" : tribe.era >= Era.Industry ? "on our slates" : tribe.era >= Era.IronAge ? "on wax tablets" : "in the wet clay";
                    float a = (p.id * 2.399f) % 6.283f;
                    var spot = tribe.home + new Vec2(-6f, 7f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * 2.2f;
                    Add(idle * 0.9f, ActionKind.Socialize, spot, $"Lessons with {teacher.name}: we write our names {slate}.", 40, other: teacher);
                    Lessons++;
                }
            }
            // the older ones start to help: water from the river, sticks for the fire
            if (age >= 10f && age < 14f && !world.IsDark && rng.Chance(0.3f))
                Add(idle * 0.5f, ActionKind.Wander, tribe.home + rng.InCircle(12f), rng.Chance(0.5f) ? "Mother sent me for water. The jar is heavy, but I don't spill any." : "I carry sticks for the fire. Bigger ones than last year!", 15);
        }

        // ------------------------------------------------------------ the yearly round

        void YearlyRound6()
        {
            YearlyMoney();
            YearlyBooks();
            YearlyTribute();
            YearlyExpeditions();
        }
    }
}
