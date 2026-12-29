using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round sixteen: the town team, the stadium and the cup final between towns; bank robberies and jailbreaks
    /// with detectives on the case; and who's who in town (each grown-up's trade, picked from what the town has).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int LeagueSteps, CupFinals, Robberies, Jailbreaks;
        /// <summary>For the visual test: show the cup parade, the robbery chase and the jailbreak whatever the dice.</summary>
        public static bool TestCrime16;

        /// <summary>0 none, 1 a town team, 2 a stadium.</summary>
        int LeagueFor(Tribe t) =>
            t.era >= Era.EnginesAndWires && t.townsfolk >= 2000f ? 2
            : t.era >= Era.Industry && t.townsfolk >= 800f ? 1 : 0;

        public bool CupParade(Tribe t) => TestCrime16 || (t != null && world.minute < t.cupUntil);
        public bool RobberyNow(Tribe t) => TestCrime16 || (t != null && world.minute < t.robberyUntil);
        public bool JailbreakNow(Tribe t) => TestCrime16 || (t != null && world.minute < t.jailbreakUntil);
        /// <summary>A match on Saturday afternoons when the town has a team.</summary>
        public bool MatchDay(Tribe t) => t != null && t.league >= 1 && world.Day % 7 == 6 && world.HourOfDay > 14.5f && world.HourOfDay < 17.5f;

        void YearlyRound16()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int l = LeagueFor(t);
                if (l > t.league)
                {
                    t.league = l; LeagueSteps++;
                    chronicle.Add(world, l == 2 ? EventKind.Milestone : EventKind.Tribe,
                        l == 1 ? $"{t.name} has its own football team now. On Saturdays half the town stands round the pitch and the other half pretends not to care."
                        : $"{t.name} built a stadium of concrete and floodlights. Thirty thousand sang at the first match.", null, t.home);
                }
            }
            // the cup final between two towns with teams, in late spring
            var teams = tribes.Where(t => !t.extinct && t.league >= 1).ToList();
            if (teams.Count >= 2)
            {
                var a = teams[rng.Range(0, teams.Count)]; var b = teams[(teams.IndexOf(a) + 1 + rng.Range(0, teams.Count - 1)) % teams.Count];
                var win = rng.Value() < 0.5f + (a.league - b.league) * 0.15f ? a : b; var lose = win == a ? b : a;
                win.cups++; CupFinals++;
                long day = (world.minute / World.MinutesPerDay + 1) * World.MinutesPerDay;
                win.cupUntil = day + 2 * World.MinutesPerDay;
                chronicle.Add(world, EventKind.Tribe, win.cups == 1
                    ? $"{win.name} beat {lose.name} in the cup final, its first cup ever. The team went round the town on an open bus and nobody went to work the next day."
                    : $"{win.name} won the cup again, beating {lose.name} in the final. That makes {win.cups}.", null, win.home);
            }
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                // a bank robbery in a big town of engines and wires or later
                if (t.era >= Era.EnginesAndWires && t.townsfolk >= 1500f && rng.Chance(0.12f))
                {
                    t.robberies++; Robberies++;
                    t.robberyUntil = (world.minute / World.MinutesPerDay + 1 + rng.Range(0, 60)) * World.MinutesPerDay + 14 * 60;
                    bool caught = rng.Chance(t.watch >= 3 ? 0.7f : 0.35f);
                    chronicle.Add(world, EventKind.Tribe, caught
                        ? $"Masked men robbed the bank of {t.name} and fled in a car. The police chased them through the streets and caught them at the bridge."
                        : $"Masked men robbed the bank of {t.name} and got away. The detectives are still looking, and the town talks of nothing else.", null, t.home);
                }
                // a jailbreak from the town prison
                var held = Members(t.id).Where(p => p.alive && p.jailed).ToList();
                if (held.Count > 0 && rng.Chance(0.1f))
                {
                    var p = held[rng.Range(0, held.Count)]; Jailbreaks++;
                    t.jailbreakUntil = (world.minute / World.MinutesPerDay + 1) * World.MinutesPerDay + 22 * 60;
                    bool back = rng.Chance(t.watch >= 3 ? 0.75f : 0.4f);
                    if (!back) { p.jailed = false; p.exiledUntil = 0; }
                    chronicle.Add(world, EventKind.Tribe, back
                        ? $"{p.name} climbed over the wall of the prison of {t.name} on a rope of knotted sheets, and was caught again before morning."
                        : $"{p.name} broke out of the prison of {t.name} on a rope of knotted sheets and was never caught.", p, t.home);
                }
            }
        }

        /// <summary>Who's who: the trade a grown-up townsperson works at, from what the town has and a hash of their id.
        /// Null outside a town or for the very young and old.</summary>
        public string TownTrade(Person p)
        {
            var t = TribeOf(p);
            if (t == null || t.townsfolk < 40f || t.era < Era.BronzeAge || !p.alive || !p.IsAdult || p.AgeYears >= 70f) return null;
            if (t.leaderId == p.id) return t.rule == Rule.Republic ? "the mayor" : t.rule == Rule.Kingdom ? "the king" : "the chief";
            if (champions.Any(c => c.personId == p.id)) return "the champion";
            var trades = new List<string>();
            if (t.bakery) trades.Add("the baker");
            if (t.shops >= 1) { trades.Add("the smith"); trades.Add("the cobbler"); }
            if (t.shops >= 2) { trades.Add("the tailor"); trades.Add("the barber"); }
            if (t.shops >= 3) trades.Add("the shopkeeper");
            if (t.tavern) trades.Add("the innkeeper");
            if (t.jobs >= 1) { trades.Add("a weaver"); trades.Add("a potter"); }
            if (t.jobs >= 2) trades.Add("the miller");
            if (t.jobs >= 3) { trades.Add("a factory hand"); trades.Add("a factory hand"); }
            if (t.jobs >= 4) trades.Add("a clerk");
            if (t.jobs >= 5) trades.Add("works at a screen");
            if (t.school >= 1) trades.Add("the teacher");
            if (t.medicine >= 1) trades.Add(t.medicine >= 3 ? "the doctor" : "the healer");
            if (t.medicine >= 3) trades.Add("a nurse");
            if (t.watch >= 1) trades.Add(t.watch >= 3 ? "a constable" : "on the watch");
            if (t.brigade >= 2) trades.Add("a firefighter");
            if (t.media >= 2) trades.Add("writes for the paper");
            if (t.music >= 2) trades.Add("plays in the band");
            if (t.league >= 1) trades.Add("plays for the town team");
            if (t.ships > 0) trades.Add("a sailor");
            if (t.fashion >= 1) trades.Add(t.fashion >= 2 ? "the dressmaker" : "a dyer");
            if (t.transport >= 3) trades.Add("works on the railway");
            if (t.park >= 1) trades.Add("the gardener");
            if (trades.Count == 0) return null;
            return trades[(int)((uint)(p.id * 2654435761u) % (uint)trades.Count)];
        }
    }
}
