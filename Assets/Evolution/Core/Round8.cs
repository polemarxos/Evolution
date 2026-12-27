using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A winner at the games: who, where, when and at what.</summary>
    public class Champion { public int personId, tribe, year; public string name, sport; public bool female; }

    /// <summary>Round eight: families over the generations (grandparents minding the little ones, what the old pass on to
    /// their children, family reunions), food of every age (the shared oven, bakeries, taverns, street food, restaurants)
    /// and sport (wrestling and races, then the games every four years with their champions).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int GrandMinding, Inherited, Reunions, Wrestles, Races, GamesHeld, FoodFirsts;
        /// <summary>Champions of the games, oldest first (saved, v17).</summary>
        public readonly List<Champion> champions = new List<Champion>();
        public static bool TestGames, NoRound8Life;

        // ------------------------------------------------------------ families


        /// <summary>Everyone alive who came from this person: children, grandchildren and further down.</summary>
        public List<Person> LivingDescendants(Person root, int maxDepth = 4)
        {
            var res = new List<Person>(); var front = new List<Person> { root };
            var seen = new HashSet<int> { root.id };
            for (int d = 0; d < maxDepth && front.Count > 0; d++)
            {
                var next = new List<Person>();
                foreach (var o in people)
                {
                    if (seen.Contains(o.id)) continue;
                    foreach (var f in front) if (o.motherId == f.id || o.fatherId == f.id) { next.Add(o); seen.Add(o.id); if (o.alive) res.Add(o); break; }
                }
                front = next;
            }
            return res;
        }

        public IEnumerable<Person> KidsOf(Person p) => people.Where(o => o.motherId == p.id || o.fatherId == p.id);

        public bool IsGrandparentOf(Person old, Person kid)
        {
            var m = Get(kid.motherId); var f = Get(kid.fatherId);
            return (m != null && (m.motherId == old.id || m.fatherId == old.id)) || (f != null && (f.motherId == old.id || f.fatherId == old.id));
        }

        /// <summary>The old ones' part of the day (called from the Brain for adults): mind a grandchild while the parents are
        /// away at work; the head of a big family at the reunion.</summary>
        void ElderLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (p.AgeYears < 48f || IsAsleep(p) || p.hunger > 0.6f || p.sickness > 0.2f) return;
            float hr = world.HourOfDay;
            if (hr >= 8f && hr < 17f && distHome < 120f && !world.IsDark)
            {
                foreach (var k in alivePeople)
                {
                    if (k.tribe != p.tribe || k.AgeYears >= 7f || k.AgeYears < 0.5f || Vec2.SqrDist(k.pos, p.pos) > 70f * 70f || !IsGrandparentOf(p, k)) continue;
                    var mum = Get(k.motherId);
                    if (mum != null && mum.alive && Vec2.SqrDist(mum.pos, k.pos) < 30f * 30f) continue;      // the mother is there herself
                    string g = p.sex == Sex.Female ? "grandma" : "grandpa";
                    Add(0.75f, ActionKind.Socialize, k.pos + new Vec2(0.9f, 0.5f), rng.Chance(0.5f) ? $"Come here, little {k.name}. Sit with {g} while your mother works." : $"Careful, {k.name}! Stay where {g} can see you.", rng.Range(25f, 50f), other: k);
                    GrandMinding++;
                    break;
                }
            }
        }

        /// <summary>When someone dies: what they knew goes to the eldest grown child they leave, and for the great ones the
        /// family home and trade too (chronicle).</summary>
        void PassOn(Person p)
        {
            if (!p.IsAdult) return;
            var t = TribeOf(p); if (t == null || t.era < Era.NewStoneAge) return;
            Person heir = null;
            foreach (var o in people) if ((o.motherId == p.id || o.fatherId == p.id) && o.alive && o.IsAdult && o.tribe == p.tribe && (heir == null || o.ageDays > heir.ageDays)) heir = o;
            if (heir == null) return;
            Idea best = default; float bs = 0.35f;
            foreach (var kv in p.skills) if (!heir.Knows(kv.Key) && kv.Value > bs) { bs = kv.Value; best = kv.Key; }
            if (bs > 0.35f) Learn(heir, best, bs * 0.6f, $"from {p.name}, my {(p.sex == Sex.Female ? "mother" : "father")}");
            Inherited++;
            heir.Think(world.minute, p.sex == Sex.Female ? $"Mother's things are mine to keep now. Her house, her tools, her ways." : $"Father's things are mine to keep now. His house, his tools, his ways.", "inherit" + p.id);
            heir.AddLife(world.Year, $"Inherited the home and tools of {p.name}.");
            bool great = p.epithet != null || p.id == t.leaderId || greats.Any(g => g.personId == p.id);
            if (great && t.era >= Era.BronzeAge)
            {
                string trade = bs > 0.35f ? $" and the secrets of {Ideas.Name(best)}" : "";
                chronicle.Add(world, EventKind.Tribe, $"The house of {p.name} passed to {heir.name}, {(p.sex == Sex.Female ? "her" : "his")} eldest, with {(p.sex == Sex.Female ? "her" : "his")} tools{trade}.", heir);
            }
        }

        /// <summary>Once a year in high summer, the oldest heads of the biggest families call everyone home for a feast.</summary>
        void YearlyReunions()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                Person head = null; int most = 0;
                foreach (var o in Members(t.id))
                {
                    if (o.AgeYears < 55f) continue;
                    int n = LivingDescendants(o).Count(d => d.tribe == t.id);
                    if (n > most) { most = n; head = o; }
                }
                if (head == null || most < 8 || !rng.Chance(0.5f)) continue;
                t.reunionOf = head.id;
                long day = (world.Year - 1) * (long)World.DaysPerYear + 200 + rng.Range(0, 20);
                t.reunionUntil = day * World.MinutesPerDay + 21 * 60;
                Reunions++;
            }
        }

        public bool InReunion(Tribe t) => t != null && t.reunionOf >= 0 && world.minute < t.reunionUntil && world.minute > t.reunionUntil - 5 * 60;

        void ReunionLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InReunion(tribe) || IsAsleep(p) || distHome > 800f || p.AgeYears < 3f) return;
            var head = Get(tribe.reunionOf);
            if (head == null || !head.alive) return;
            if (!tribe.reunionTold)
            {
                tribe.reunionTold = true;
                int n = LivingDescendants(head).Count(d => d.tribe == tribe.id);
                chronicle.Add(world, EventKind.Bond, $"The whole family of {head.name} came together for a feast: {n} children, grandchildren and great-grandchildren round one table.", head);
                head.AddLife(world.Year, $"The whole family came home for a feast: {n} of them.");
            }
            if (p.id == head.id) { Add(1.2f, ActionKind.Socialize, tribe.home + new Vec2(-4f, -3f), "Look at you all. All of you came from two people in a cave... well, from me, at least.", 60); return; }
            if (p.motherId < 0 && p.fatherId < 0) return;
            bool kin = false; var q = p;
            for (int d = 0; d < 4 && q != null && !kin; d++) { kin = q.motherId == head.id || q.fatherId == head.id; q = Get(q.motherId) ?? Get(q.fatherId); }
            if (!kin) return;
            float a = (p.id * 2.399f) % 6.283f;
            var spot = tribe.home + new Vec2(-4f, -3f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (2.6f + (p.id % 3) * 1.1f);
            Add(1.1f, ActionKind.Socialize, spot, rng.Chance(0.5f) ? $"The whole family is here! {head.name} is so happy." : "Pass the bread! And tell that story again, the one about the bear.", 60, other: head);
        }

        // ------------------------------------------------------------ food of every age

        void YearlyFood()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                if (!t.bakery && t.era >= Era.BronzeAge && TribeHas(t.id, Idea.Baking) && t.townsfolk >= 80f && rng.Chance(0.4f))
                { t.bakery = true; FoodFirsts++; chronicle.Add(world, EventKind.Milestone, $"The first bakery in {t.name}: before dawn the baker lights the big oven, and the whole street smells of bread.", null, t.home); }
                if (!t.tavern && t.era >= Era.IronAge && TribeHas(t.id, Idea.Fermentation) && t.townsfolk >= 120f && rng.Chance(0.4f))
                { t.tavern = true; FoodFirsts++; chronicle.Add(world, EventKind.Milestone, $"A tavern opened in {t.name}: wine from the barrel, olives and bread, and singing late into the night.", null, t.home); }
                if (!t.streetFood && t.era >= Era.MillsAndPrint && t.townsfolk >= 500f && rng.Chance(0.4f))
                { t.streetFood = true; FoodFirsts++; chronicle.Add(world, EventKind.Milestone, $"Food sellers fill the squares of {t.name}: grilled meat, roasted chestnuts and hot pies, eaten standing up.", null, t.home); }
                if (!t.restaurant && t.era >= Era.Industry && t.townsfolk >= 1000f && rng.Chance(0.4f))
                { t.restaurant = true; FoodFirsts++; chronicle.Add(world, EventKind.Milestone, $"The first restaurant in {t.name}: white tablecloths, a menu to choose from and waiters in black.", null, t.home); }
            }
        }

        /// <summary>What a meal is like in this age, for the people's thoughts at the table.</summary>
        public static string MealOf(Era e, int k)
        {
            if (e <= Era.OldStoneAge) return k % 2 == 0 ? "Meat from the fire, berries, and the marrow from the bones." : "Roasted roots in the ashes. Hot! Blow on them.";
            if (e <= Era.NewStoneAge) return k % 2 == 0 ? "Porridge of grain and milk, and the cheese is good this year." : "Flat bread from the hot stones, and a stew in the clay pot.";
            if (e <= Era.IronAge) return k % 2 == 0 ? "Bread, olives, cheese and a little wine. A good table." : "Lentil soup and bread, figs after. Like every day, and good.";
            if (e <= Era.MillsAndPrint) return k % 2 == 0 ? "A pie from the baker and a jug of ale." : "Pork and beans, and bread with butter.";
            if (e <= Era.Modern) return k % 2 == 0 ? "Tinned peas and fried fish, and tea with sugar." : "Sunday roast with potatoes. The whole family at the table.";
            if (e <= Era.Information) return k % 2 == 0 ? "Pasta again? Fine, with plenty of cheese." : "Takeaway tonight, nobody wants to cook.";
            return k % 2 == 0 ? "Fresh greens from the tower farm and bread from the printer." : "Grown meat, they say it tastes the same. It does.";
        }

        // ------------------------------------------------------------ sport

        /// <summary>The young ones' sport (called from the Brain): wrestling in the evenings, races to the big tree.</summary>
        void SportLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (NoRound8Life) return;
            float age = p.AgeYears, hr = world.HourOfDay;
            if (age < 8f || age > 24f || IsAsleep(p) || p.hunger > 0.35f || p.thirst > 0.4f || p.fatigue > 0.4f || p.sickness > 0.1f || world.raining || world.IsDark || distHome > 150f) return;
            if (tribe.era <= Era.NewStoneAge && age >= 14f) return;      // the early bands need every grown pair of hands: only the children play
            if ((uint)(p.id * 2654435761u + (uint)(world.minute / 30) * 40503u) % 100u >= (tribe.era <= Era.NewStoneAge ? 25u : 45u)) return;      // only now and then (a hash, so the dice of the world stay as they were)
            if (hr < 16.5f || hr > 19.5f) return;
            Person rival = null; float rd = 40f * 40f;
            foreach (var o in alivePeople)
            {
                if (o == p || o.tribe != p.tribe || o.sex != p.sex || Math.Abs(o.AgeYears - age) > 6f || o.AgeYears < 8f) continue;
                float d = Vec2.SqrDist(o.pos, p.pos); if (d < rd) { rd = d; rival = o; }
            }
            if (rival == null) return;
            if (p.sex == Sex.Male && age >= 14f && tribe.era <= Era.IronAge && rng.Chance(0.5f))
            {
                Add(0.45f, ActionKind.Socialize, rival.pos + new Vec2(0.7f, 0f), rng.Chance(0.5f) ? $"Come on, {rival.name}, wrestle me! First one on his back loses." : $"I'll throw you down this time, {rival.name}!", 15, other: rival);
                Wrestles++;
            }
            else
            {
                Add(0.4f, ActionKind.Wander, tribe.home + new Vec2(35f, 10f) + rng.InCircle(4f), rng.Chance(0.5f) ? $"Race you to the big tree, {rival.name}! Go!" : "Faster, faster! I'm winning!", 6);
                Races++;
            }
        }

        static readonly string[] bronzeSports = { "foot race", "wrestling", "stone throw" };
        static readonly string[] ironSports = { "foot race", "wrestling", "chariot race", "javelin", "long jump" };
        static readonly string[] millsSports = { "horse race", "wrestling", "foot race", "archery" };
        static readonly string[] modernSports = { "hundred metres", "marathon", "high jump", "swimming", "football final" };
        static readonly string[] futureSports = { "hundred metres", "low-gravity high jump", "drone race", "marathon" };

        public static string[] SportsOf(Era e) => e <= Era.BronzeAge ? bronzeSports : e <= Era.IronAge ? ironSports : e <= Era.MillsAndPrint ? millsSports : e < Era.NearFuture ? modernSports : futureSports;

        public bool Games(Tribe t) => t != null && (TestGames || world.minute < t.gamesUntil);

        /// <summary>Every fourth summer the bigger peoples hold their games: the young compete, a champion is crowned with
        /// olive leaves (or a medal), and the names are remembered.</summary>
        void YearlyGames()
        {
            if (world.Year % 4 != 0) return;
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.BronzeAge || t.townsfolk < 150f) continue;
                var young = Members(t.id).Where(o => o.AgeYears >= 15f && o.AgeYears <= 32f && o.health > 0.6f).ToList();
                if (young.Count == 0) continue;
                var sports = SportsOf(t.era);
                string sport = sports[rng.Range(0, sports.Length)];
                Person win = null; float bs = -1f;
                foreach (var o in young) { float s = o.genes.strength + rng.Range(0f, 0.6f) + (sport.Contains("race") || sport.Contains("metres") || sport == "marathon" ? o.speedBonus * 0.2f : 0f); if (s > bs) { bs = s; win = o; } }
                long day = (world.Year - 1) * (long)World.DaysPerYear + 185 + rng.Range(0, 10);
                t.gamesUntil = (day + 3) * World.MinutesPerDay;
                GamesHeld++;
                int guests = t.met.Count(id => { var o = tribes.FirstOrDefault(x => x.id == id); return o != null && !o.extinct; });
                champions.Add(new Champion { personId = win.id, tribe = t.id, year = world.Year, name = win.name, sport = sport, female = win.sex == Sex.Female });
                win.AddLife(world.Year, $"Won the {sport} at the games of {t.name}.");
                win.Think(world.minute, t.era >= Era.Industry ? "The gold medal! My hands are shaking. Everyone is cheering for me!" : "The olive crown is mine! They will sing my name tonight.", "champ" + world.Year);
                string crown = t.era >= Era.Industry ? "the gold medal" : "the crown of olive leaves";
                chronicle.Add(world, EventKind.Milestone, guests > 0 && t.era >= Era.Modern
                    ? $"The games of {t.name}, with athletes from {guests + 1} peoples: {win.name} won the {sport} and {crown}."
                    : $"At the games of {t.name}, {win.name} won the {sport} and {crown}.", win);
            }
        }

        // ------------------------------------------------------------ the yearly round

        void YearlyRound8()
        {
            YearlyReunions();
            YearlyFood();
            YearlyGames();
        }
    }
}
