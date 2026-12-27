using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>One year's figures for the statistics window.</summary>
    public class YearStat { public int year, people, births, deaths, thefts, trials; public float townsfolk, price, literacy; public int ships, schools; }

    /// <summary>Round ten: schools and universities (from a teacher under a tree to graduations), ships and harbours
    /// (fleets, lighthouses, shipwrecks and rescues), science and the space race (the observatory, the laboratory, the
    /// whole town watching the first rocket, the first satellite and people on the moon), and the yearly figures for the
    /// statistics window.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int SchoolsOpened, Universities, Graduations, Lighthouses, Wrecks, Rescues, Observatories, Labs, SkyWatches;
        /// <summary>A figure for each finished year (saved, v19).</summary>
        public readonly List<YearStat> yearStats = new List<YearStat>();
        [NonSerialized] int statBirths, statDeaths, statThefts, statTrials;
        public static bool TestGraduation, TestSkyWatch;

        // ------------------------------------------------------------ schools

        /// <summary>0 none, 1 a teacher under a tree, 2 a schoolhouse, 3 school for every child, 4 a university too.</summary>
        public static string[] SchoolNames = { "", "lessons under the big tree", "a schoolhouse", "schools for every child", "a university" };

        void YearlySchools()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int s = !TribeHas(t.id, Idea.Writing) ? 0 : t.era >= Era.MillsAndPrint && TribeHas(t.id, Idea.Printing) && t.townsfolk >= 1000f ? 4
                      : t.era >= Era.Industry ? 3 : t.era >= Era.IronAge && t.townsfolk >= 100f ? 2 : 1;
                if (s > t.school)
                {
                    t.school = s; SchoolsOpened++;
                    if (s == 4) Universities++;
                    chronicle.Add(world, s == 4 ? EventKind.Milestone : EventKind.Tribe,
                        s == 1 ? $"In {t.name} the children now sit under the big tree in the mornings while one of the old ones teaches them their letters."
                        : s == 2 ? $"{t.name} built a schoolhouse with a bell, benches and a slate on the wall."
                        : s == 3 ? $"Every child in {t.name} now goes to school, rich or poor, girl or boy."
                        : $"The university of {t.name} opened its doors: lecture halls, a great library and students from every street.", null, t.home);
                }
                // the share who can read grows with the schools
                float target = s == 0 ? 0f : s == 1 ? 0.12f : s == 2 ? 0.3f : s == 3 ? 0.85f : 0.97f;
                t.literacy += (target - t.literacy) * 0.12f;
                // graduation day at the university, early summer
                if (t.school >= 4 && rng.Chance(0.6f))
                {
                    Graduations++;
                    if (t.graduations++ == 0)
                        chronicle.Add(world, EventKind.Milestone, $"The first students of the university of {t.name} graduated: caps in the air, proud families on the steps.", null, t.home);
                    long day = (world.Year - 1) * (long)World.DaysPerYear + 165 + rng.Range(0, 8);
                    t.graduationUntil = day * World.MinutesPerDay + 13 * 60;
                }
            }
        }

        public bool Graduation(Tribe t) => t != null && (TestGraduation || (world.minute < t.graduationUntil && world.minute > t.graduationUntil - 4 * 60));

        // ------------------------------------------------------------ ships and harbours

        void YearlyHarbours()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || !TribeHas(t.id, Idea.Sail)) continue;
                int routes = TradeRoutes.Count(r => r.Item1 == t.id || r.Item2 == t.id);
                int want = 1 + routes * 2 + (int)(t.townsfolk / 2000f) + (int)t.era;
                t.ships += Math.Sign(want - t.ships) * Math.Max(1, Math.Abs(want - t.ships) / 3);
                t.ships = Math.Max(0, Math.Min(t.ships, 80));
                if (!t.lighthouse && t.era >= Era.IronAge && t.ships >= 4 && rng.Chance(0.3f))
                {
                    t.lighthouse = true; Lighthouses++;
                    chronicle.Add(world, EventKind.Milestone, $"{t.name} built a lighthouse on the point. At night its fire guides the ships home past the rocks.", null, t.home);
                }
            }
        }

        /// <summary>A storm at sea (daily, while it blows): a ship of a sea-going people may be lost on the rocks; from the
        /// age of engines a lifeboat goes out and saves the crew; a lighthouse makes it rarer.</summary>
        void DailyShipwrecks()
        {
            if (!world.storm) return;
            foreach (var t in tribes)
            {
                if (t.extinct || t.ships <= 0) continue;
                float p = (world.minute < world.hurricaneUntil ? 0.35f : 0.06f) * Math.Min(1f, t.ships / 8f) * (t.lighthouse ? 0.5f : 1f);
                if (!rng.Chance(p)) continue;
                t.ships--; t.wrecks++; Wrecks++;
                bool rescue = t.era >= Era.EnginesAndWires ? rng.Chance(0.85f) : t.era >= Era.MillsAndPrint ? rng.Chance(0.45f) : rng.Chance(0.15f);
                int crew = 6 + rng.Range(0, 20);
                if (rescue)
                {
                    Rescues++;
                    chronicle.Add(world, EventKind.Danger, t.era >= Era.EnginesAndWires
                        ? $"A ship of {t.name} was driven onto the rocks in the storm. The lifeboat went out into the night and brought all {crew} of her crew home."
                        : $"A ship of {t.name} broke up on the rocks in the storm. Fishermen rowed out through the waves and pulled the crew from the sea.", null, t.home);
                }
                else
                {
                    if (t.townsfolk > crew) t.townsfolk -= crew;
                    chronicle.Add(world, EventKind.Danger, $"A ship of {t.name} went down in the storm with all {crew} of her crew. The bells rang for them for three days.", null, t.home);
                }
            }
        }

        // ------------------------------------------------------------ science and the space race

        void YearlyScience()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                if (!t.observatory && TribeHas(t.id, Idea.Optics) && TribeHas(t.id, Idea.Astronomy) && t.townsfolk >= 300f && rng.Chance(0.35f))
                {
                    t.observatory = true; Observatories++;
                    chronicle.Add(world, EventKind.Milestone, $"{t.name} built an observatory on the hill: a dome that opens to the night and a great telescope inside. They have counted the moons of the next planet.", null, t.home);
                }
                if (!t.laboratory && TribeHas(t.id, Idea.Chemistry) && t.era >= Era.Industry && rng.Chance(0.35f))
                {
                    t.laboratory = true; Labs++;
                    chronicle.Add(world, EventKind.Milestone, $"The first laboratory in {t.name}: glass flasks, burners and people in white coats measuring everything twice.", null, t.home);
                }
            }
            // the space race: two peoples with rockets push each other on
            var racers = tribes.Where(t => !t.extinct && TribeHas(t.id, Idea.Rocketry)).ToList();
            if (racers.Count >= 2 && !spaceRaceTold)
            {
                spaceRaceTold = true;
                chronicle.Add(world, EventKind.Milestone, $"{racers[0].name} and {racers[1].name} are racing each other to space. Every launch is in every newspaper.");
            }
        }
        [NonSerialized] bool spaceRaceTold;

        /// <summary>Called when an idea is found for the first time anywhere: the first rocket, the first satellite and people
        /// on the moon are watched by the whole town (they gather in the square and look up, or at the screens).</summary>
        void SkyWatchFor(Person p, Idea idea)
        {
            if (idea != Idea.Rocketry && idea != Idea.Satellites && idea != Idea.MoonBase && idea != Idea.SpaceStations) return;
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.Industry) continue;
                t.skyWatch = idea == Idea.Rocketry ? "rocket" : idea == Idea.Satellites ? "satellite" : idea == Idea.MoonBase ? "moon" : "station";
                long day = world.minute / World.MinutesPerDay + 1;
                t.skyWatchUntil = day * World.MinutesPerDay + (t.skyWatch == "satellite" ? 23 : 21) * 60;
            }
            SkyWatches++;
            chronicle.Add(world, EventKind.Milestone, idea == Idea.Rocketry ? "Tomorrow the first rocket goes up. Whole towns will stand in the squares to watch it climb."
                : idea == Idea.Satellites ? "A new star crosses the sky tonight, faster than any star: the first satellite. Everyone will be outside, looking up."
                : idea == Idea.MoonBase ? "People are living on the moon. Tomorrow evening the screens in every square will show them walking there."
                : "People are going to live up there, circling the island. Everyone is gathering to watch the station go over.");
        }

        public bool InSkyWatch(Tribe t) => t != null && (TestSkyWatch || (t.skyWatch != null && world.minute < t.skyWatchUntil && world.minute > t.skyWatchUntil - 2 * 60));

        void SkyWatchLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InSkyWatch(tribe) || IsAsleep(p) || distHome > 700f || p.AgeYears < 3f) return;
            float a = (p.id * 2.399f) % 6.283f;
            var spot = tribe.home + new Vec2(-8f, 6f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (2f + (p.id % 5) * 1.3f);
            string what = tribe.skyWatch == "rocket" ? "There it goes! Look at it climb!" : tribe.skyWatch == "satellite" ? "Look up, there, the moving star! It's ours!" : tribe.skyWatch == "moon" ? "People walking on the moon. Look at the sky, and then the screen... the same moon!" : "Look up, the station is going over!";
            Add(1.15f, ActionKind.Socialize, spot, what, 40);
        }

        // ------------------------------------------------------------ the figures of the year

        /// <summary>After loading: this year's figures count from now (the counters of crimes are not saved).</summary>
        public void StatBaseline() { statBirths = births; statDeaths = deaths; statThefts = Thefts; statTrials = Trials; }

        void RecordYear()
        {
            int people = alivePeople.Count;
            float tf = 0f, price = 0f, lit = 0f; int n = 0, ships = 0, schools = 0;
            foreach (var t in tribes) { if (t.extinct) continue; tf += t.townsfolk; price += t.price; lit += t.literacy; ships += t.ships; if (t.school > 0) schools++; n++; }
            yearStats.Add(new YearStat
            {
                year = world.Year, people = people, births = births - statBirths, deaths = deaths - statDeaths, thefts = Thefts - statThefts, trials = Trials - statTrials,
                townsfolk = tf, price = n > 0 ? price / n : 1f, literacy = n > 0 ? lit / n : 0f, ships = ships, schools = schools
            });
            statBirths = births; statDeaths = deaths; statThefts = Thefts; statTrials = Trials;
            if (yearStats.Count > 2000) yearStats.RemoveAt(0);
        }

        /// <summary>Deaths of everyone who ever lived on the island, by cause (for the statistics window).</summary>
        public List<(string cause, int count)> DeathsByCause()
        {
            var d = new Dictionary<string, int>();
            foreach (var p in people)
            {
                if (p.alive || string.IsNullOrEmpty(p.causeOfDeath)) continue;
                string c = p.causeOfDeath;
                if (c.Contains("old age")) c = "old age"; else if (c.Contains("fever") || c.Contains("sick") || c.Contains("plague")) c = "sickness";
                else if (c.Contains("cold")) c = "cold"; else if (c.Contains("hunger") || c.Contains("starv")) c = "hunger"; else if (c.Contains("thirst")) c = "thirst";
                else if (c.Contains("wolf") || c.Contains("bear") || c.Contains("boar") || c.Contains("aurochs")) c = "wild animals";
                else if (c.Contains("drown") || c.Contains("wave") || c.Contains("flood")) c = "drowning"; else if (c.Contains("war") || c.Contains("raid") || c.Contains("battle")) c = "war";
                else if (c.Contains("birth")) c = "childbirth"; else c = "accidents";
                d[c] = d.TryGetValue(c, out var k) ? k + 1 : 1;
            }
            return d.OrderByDescending(kv => kv.Value).Select(kv => (kv.Key, kv.Value)).ToList();
        }

        void YearlyRound10()
        {
            YearlySchools();
            YearlyHarbours();
            YearlyScience();
            RecordYear();
        }
    }
}
