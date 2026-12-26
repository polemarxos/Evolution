using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Bands meet, trade, share ideas, marry, quarrel and sometimes fight.</summary>
    public partial class Simulation
    {
        readonly HashSet<(int, int)> alliances = new HashSet<(int, int)>();
        bool alliancesPrimed;      // the first pass after a start or a load only notes who is allied, silently
        readonly HashSet<(int, int)> tradeRoutes = new HashSet<(int, int)>();
        public IEnumerable<(int, int)> TradeRoutes => tradeRoutes;
        /// <summary>For tests: opens a trade road between two tribes.</summary>
        public void AddTradeRoute(int a, int b) => tradeRoutes.Add(a < b ? (a, b) : (b, a));
        public IEnumerable<(int, int)> Alliances => alliances;

        public float Attitude(int a, int b)
        {
            if (a == b) return 1f;
            var key = a < b ? (a, b) : (b, a);
            return relations.TryGetValue(key, out var v) ? v : 0.2f;
        }

        void ChangeAttitude(int a, int b, float d)
        {
            var key = a < b ? (a, b) : (b, a);
            relations[key] = MathUtil.Clamp(Attitude(a, b) + d, -1f, 1f);
        }

        void DailyTribeRelations()
        {
            var live = tribes.Where(t => !t.extinct && Members(t.id).Count > 0).ToList();
            for (int i = 0; i < live.Count; i++)
                for (int j = i + 1; j < live.Count; j++)
                {
                    var a = live[i]; var b = live[j];
                    float dist = Vec2.Dist(a.home, b.home);
                    // Shared ancestry keeps peace; crowding and hunger breed mistrust.
                    float hungerA = 1f - StoredFoodKcal(a) / (float)Math.Max(1, Members(a.id).Count * 5000);
                    float hungerB = 1f - StoredFoodKcal(b) / (float)Math.Max(1, Members(b.id).Count * 5000);
                    float scarce = Math.Max(hungerA, hungerB);
                    float drift = (0.1f - Attitude(a.id, b.id)) * 0.002f;             // feelings fade back towards wary neutrality
                    if (dist < 1200) drift -= 0.0006f;                                 // crowding
                    if (scarce > 0.6f && (world.drought || world.Season == Season.Winter)) drift -= 0.002f;   // hunger breeds mistrust
                    if (TribeHas(a.id, Idea.Laws) || TribeHas(b.id, Idea.Laws)) drift += 0.002f;
                    if (LeaderTrait(a) == "warlike" || LeaderTrait(b) == "warlike") drift -= 0.0008f;      // a hard leader looks for a fight
                    if (LeaderTrait(a) == "generous" || LeaderTrait(b) == "generous") drift += 0.0005f;
                    ChangeAttitude(a.id, b.id, drift);

                    float att = Attitude(a.id, b.id);
                    // close friends become allies, sworn to stand together
                    var pairKey = a.id < b.id ? (a.id, b.id) : (b.id, a.id);
                    if (att > 0.6f && alliances.Add(pairKey) && alliancesPrimed)
                        chronicle.Add(world, EventKind.Tribe, $"{a.name} and {b.name} swore an alliance: an attack on one is an attack on both.", null, a.home);
                    else if (att < 0.3f && alliances.Remove(pairKey) && alliancesPrimed)
                        chronicle.Add(world, EventKind.Tribe, $"The alliance between {a.name} and {b.name} is broken.", null, a.home);
                    bool route = (TribeHas(a.id, Idea.Wheel) || TribeHas(a.id, Idea.Boats)) && (TribeHas(b.id, Idea.Wheel) || TribeHas(b.id, Idea.Boats));
                    if (!rng.Chance(dist < 1500 || route ? 0.03f : 0.008f)) continue;
                    if (att > -0.2f) Trade(a, b);
                    else if (att < -0.45f && scarce > 0.5f && rng.Chance(0.5f)) Raid(StrongerHungrier(a, b), a, b);
                    else if (att < -0.55f && a.townsfolk > 100f && b.townsfolk > 100f && world.Day - LastWar(a, b) > 3 * World.DaysPerYear && rng.Chance((TribeHas(a.id, Idea.NuclearFission) && TribeHas(b.id, Idea.NuclearFission) ? 0.04f : 0.15f) * (HasLaw(a, "peace") || HasLaw(b, "peace") ? 0.4f : 1f)))
                        Raid(StrongerHungrier(a, b), a, b);      // rival states go to war over land and pride, not only hunger
                }
            alliancesPrimed = true;
        }

        Tribe StrongerHungrier(Tribe a, Tribe b)
        {
            float need(Tribe t) => 1f - StoredFoodKcal(t) / (float)Math.Max(1, Members(t.id).Count * 5000);
            float power(Tribe t) => (Members(t.id).Count(p => p.IsAdult) + (float)Math.Sqrt(t.townsfolk) * 0.3f) * ArmsFactor(t.id);
            return need(a) * power(a) >= need(b) * power(b) ? a : b;
        }

        void Trade(Tribe a, Tribe b)
        {
            var pa = Members(a.id).Where(p => p.IsAdult).OrderBy(_ => rng.Value()).FirstOrDefault();
            var pb = Members(b.id).Where(p => p.IsAdult).OrderBy(_ => rng.Value()).FirstOrDefault();
            if (pa == null || pb == null) return;
            // Goods: each gives what it has most of.
            Item give(Tribe t) => t.store.Where(kv => kv.Value > 6 && kv.Key != Item.Milk).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
            Item ga = give(a), gb = give(b);
            string goods = "";
            if (ga != Item.None && a.Take(ga, 4)) { b.Put(ga, 4); goods += Items.Name(ga); }
            if (gb != Item.None && b.Take(gb, 4)) { a.Put(gb, 4); goods += (goods.Length > 0 ? " for " : "") + Items.Name(gb); }
            // Ideas travel with people.
            string idea = null;
            foreach (var (from, to, teacher, learner) in new[] { (a, b, pa, pb), (b, a, pb, pa) })
            {
                var unknown = teacher.skills.Keys.Where(k => !TribeHas(to.id, k)).ToList();
                if (unknown.Count > 0 && rng.Chance(0.4f))
                {
                    var k = rng.Pick(unknown);
                    Learn(learner, k, 0.1f, $"from {teacher.name} of {from.name}");
                    learner.Story(k, $"{When}: {teacher.name} of {from.name} showed us");
                    RefreshTribeKnowledge(to.id);
                    idea = Ideas.Name(k).ToLower();
                }
            }
            // Words drift between neighbours too
            foreach (var w in a.lexicon.words.Values.ToList()) if (!b.lexicon.words.ContainsKey(w.concept) && rng.Chance(0.05f)) b.lexicon.words[w.concept] = new Word { concept = w.concept, sound = w.sound, coinedBy = w.coinedBy, coinedDay = world.Day, uses = 1 };
            ChangeAttitude(a.id, b.id, 0.08f);
            MaybeMarryAcross(a, b);
            MaybeHoldFair(a, b, ga, gb);
            // regular traders wear a road between the two camps
            float dist = Vec2.Dist(a.home, b.home);
            if (dist > 300f && (TribeHas(a.id, Idea.Wheel) || TribeHas(b.id, Idea.Wheel) || TribeHas(a.id, Idea.Boats)))
            {
                var key = a.id < b.id ? (a.id, b.id) : (b.id, a.id);
                if (tradeRoutes.Add(key)) chronicle.Add(world, EventKind.Tribe, $"A trade road now runs between {a.name} and {b.name}.", pa, a.home);
                for (float d = 0; d < dist; d += 6f)
                {
                    Vec2 q = a.home + (b.home - a.home) * (d / dist);
                    if (world.IsWalkable(q)) for (int k = 0; k < 12; k++) world.Tread(q);
                }
            }
            pa.Think(world.minute, $"People from {b.name} came. We gave and they gave. They are not so strange.", "trade" + b.id);
            if (goods.Length > 0 || idea != null)
                chronicle.Add(world, EventKind.Tribe, $"{a.name} and {b.name} met and traded" + (goods.Length > 0 ? $" ({goods})" : "") + (idea != null ? $"; the knowledge of {idea} passed between them" : "") + ".", pa);
        }

        // ------------------------------------------------------------ market days between villages

        /// <summary>A market day at a meeting place between two villages: a few people from each walk there with
        /// what they have to spare, spread it on hides and spend the morning bartering and talking.</summary>
        public class Fair { public Vec2 spot; public long start, end; public int a, b; public readonly HashSet<int> goers = new HashSet<int>(); public Item goodsA, goodsB; }
        [NonSerialized] public readonly List<Fair> fairs = new List<Fair>();
        [NonSerialized] readonly Dictionary<(int, int), int> lastFair = new Dictionary<(int, int), int>();

        void MaybeHoldFair(Tribe a, Tribe b, Item ga, Item gb)
        {
            if (a.townsfolk >= 50f || b.townsfolk >= 50f) return;           // towns have their market squares
            float dist = Vec2.Dist(a.home, b.home);
            if (dist > 2500f || !OnSameLand(a.home, b.home)) return;
            var key = a.id < b.id ? (a.id, b.id) : (b.id, a.id);
            if (lastFair.TryGetValue(key, out int last) && world.Day - last < 25) return;
            // the meeting place: halfway, on open dry ground
            Vec2 mid = (a.home + b.home) * 0.5f, spot = mid; bool ok = false;
            for (int i = 0; i < 20 && !ok; i++) { var q = mid + rng.InCircle(60f); if (world.IsWalkable(q) && !world.IsWaterAt(q) && OnSameLand(q, a.home)) { spot = q; ok = true; } }
            if (!ok) return;
            lastFair[key] = world.Day;
            long dayStart = (world.minute / World.MinutesPerDay + 1) * World.MinutesPerDay;
            var f = new Fair { spot = spot, start = dayStart + 9 * 60, end = dayStart + 15 * 60, a = a.id, b = b.id, goodsA = ga, goodsB = gb };
            foreach (var t in new[] { a, b })
                foreach (var p in Members(t.id).Where(p => p.IsAdult && p.health > 0.5f).OrderBy(_ => rng.Value()).Take(2 + rng.Range(0, 3))) f.goers.Add(p.id);
            fairs.Add(f);
            fairs.RemoveAll(x => world.minute > x.end + World.MinutesPerDay);
            chronicle.Add(world, EventKind.Tribe, $"{a.name} and {b.name} will meet tomorrow for a market day halfway between their homes.", null, spot);
        }

        /// <summary>The market day this person is going to now, if any.</summary>
        public Fair FairFor(Person p)
        {
            foreach (var f in fairs) if (world.minute >= f.start - 150 && world.minute < f.end && f.goers.Contains(p.id)) return f;
            return null;
        }

        readonly Dictionary<(int, int), int> lastWar = new Dictionary<(int, int), int>();
        int LastWar(Tribe a, Tribe b) => lastWar.TryGetValue(a.id < b.id ? (a.id, b.id) : (b.id, a.id), out var d) ? d : -99999;

        void Raid(Tribe attacker, Tribe a, Tribe b)
        {
            lastWar[a.id < b.id ? (a.id, b.id) : (b.id, a.id)] = world.Day;
            var defender = attacker == a ? b : a;
            var warriors = Members(attacker.id).Where(p => p.IsAdult && p.AgeYears < 45 && p.health > 0.6f).OrderByDescending(p => p.genes.strength).Take(4).ToList();
            var guards = Members(defender.id).Where(p => p.IsAdult && p.AgeYears < 55).ToList();
            if (warriors.Count == 0) return;
            // a town's army fights beside the band: soldiers in proportion to its people, armed by its age
            float atk = (warriors.Sum(w => 0.5f + w.genes.strength + (w.Count(Item.Spear) > 0 ? 0.4f : 0)) + (float)Math.Sqrt(attacker.townsfolk) * 0.3f) * ArmsFactor(attacker.id);
            float def = (guards.Sum(w => 0.5f + w.genes.strength) + (float)Math.Sqrt(defender.townsfolk) * 0.3f) * 1.2f * ArmsFactor(defender.id);
            // allies come to help
            string helpers = null;
            foreach (var ally in tribes)
            {
                if (ally.extinct || ally == defender || ally == attacker) continue;
                var k = ally.id < defender.id ? (ally.id, defender.id) : (defender.id, ally.id);
                if (!alliances.Contains(k) || Vec2.Dist(ally.home, defender.home) > 3000f) continue;
                def += Members(ally.id).Where(p => p.IsAdult && p.AgeYears < 50).Take(3).Sum(w => 0.5f + w.genes.strength) * 0.8f;
                helpers = helpers == null ? ally.name : helpers + " and " + ally.name;
                ChangeAttitude(ally.id, attacker.id, -0.2f);
            }
            bool win = rng.Value() * (atk + def) < atk;
            var loserSide = win ? guards : warriors;
            int deaths = 0;
            foreach (var p in loserSide.OrderBy(_ => rng.Value()).Take(2))
            {
                if (rng.Chance(0.35f)) { Die(p, win ? $"a raid by {attacker.name}" : $"a failed raid on {defender.name}"); deaths++; }
                else { p.injury = Math.Min(1f, p.injury + 0.4f); }
            }
            // town wars cost the towns too
            float townLoss = 0f;
            if (defender.townsfolk > 50f && attacker.townsfolk > 50f)
            {
                float scale = (float)Math.Min(0.15, 0.01 * ArmsFactor(attacker.id));
                townLoss = (win ? defender.townsfolk : attacker.townsfolk) * scale;
                if (win) defender.townsfolk -= townLoss; else attacker.townsfolk -= townLoss;
            }
            if (win)
            {
                foreach (var it in defender.store.Keys.Where(k => Items.Get(k).isFood).ToList()) { int take = defender.Stock(it) / 2; if (take > 0) { defender.Take(it, take); attacker.Put(it, take); } }
            }
            foreach (var p in Members(defender.id)) { p.fear = Math.Max(p.fear, 0.6f); p.anger = Math.Min(1f, p.anger + 0.6f); p.React("anger"); p.Think(world.minute, $"Men from {attacker.name} came with spears! " + (win ? "They took our food." : "We drove them away."), "raid" + world.Day); foreach (var w in warriors) p.AddAffinity(w.id, -0.5f); }
            March(attacker, defender, win, warriors.Count + (int)Math.Sqrt(Math.Max(0f, attacker.townsfolk)) / 4);
            {
                var camp = campaigns.Count > 0 ? campaigns[campaigns.Count - 1] : null;
                if (camp != null && camp.siege && camp.defender == defender.id && camp.start == world.minute && win && (TestFall || rng.Chance(0.35f))) { camp.fell = true; TownFalls(attacker, defender); }
            }
            defender.raidedDay = world.Day;
            if (deaths > 0 || townLoss >= 1f) MarkLoss(win ? defender : attacker, "war", Math.Max(deaths, (int)townLoss));
            ChangeAttitude(attacker.id, defender.id, -0.25f);
            if (attacker.townsfolk > 50f && defender.townsfolk > 50f)
                chronicle.Add(world, EventKind.War, $"{attacker.name} went to war against {defender.name} with {WeaponsOf(attacker.id)}" + (win ? " and won." : " but were beaten back.")
                    + (helpers != null ? $" {helpers} fought beside {defender.name}." : "") + (townLoss >= 1f ? $" About {(int)townLoss:N0} people died." : deaths > 0 ? $" {deaths} died." : ""), warriors[0], defender.home);
            else
            chronicle.Add(world, EventKind.War, $"{attacker.name} raided {defender.name}" + (helpers != null ? $", who were helped by {helpers}," : "") + (win ? " and carried off food" : " but were driven off") + (deaths > 0 ? $"; {deaths} died" : "") + ".", warriors[0], defender.home);
        }
    }
}
