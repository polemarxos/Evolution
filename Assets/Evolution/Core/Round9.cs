using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>An outlaw of the roads: who, where, when, and how it ended.</summary>
    public class Outlaw { public string name; public int tribe, from, until = -1; public bool female; public string end; }

    /// <summary>Round nine: crime and the law (thefts, the watch of each age, trials, prison, the outlaws of the roads),
    /// faith and festivals (weddings everyone comes to, the yearly procession to the holy place, the great temple) and
    /// animals in the towns (the zoo).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int Thefts, Caught, Trials, Jailed, Weddings, Processions, Zoos, GreatTemples;
        /// <summary>The outlaws of the roads (saved, v18).</summary>
        public readonly List<Outlaw> outlaws = new List<Outlaw>();
        public static bool TestProcession;

        // ------------------------------------------------------------ the watch of each age

        /// <summary>0 none, 1 a night watch, 2 the town guard, 3 constables, 4 police.</summary>
        public static int WatchFor(Tribe t) => t == null ? 0 : t.era >= Era.EnginesAndWires ? 4 : t.era >= Era.Industry ? 3 : t.era >= Era.IronAge ? 2 : t.era >= Era.BronzeAge && t.townsfolk >= 50f ? 1 : 0;
        static readonly string[] watchNames = { "", "a night watch", "a town guard", "constables", "a police force" };

        void YearlyWatch()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int w = WatchFor(t);
                if (w <= t.watch) continue;
                t.watch = w;
                chronicle.Add(world, EventKind.Tribe, w == 1 ? $"{t.name} set up a night watch: men with torches walk the lanes until dawn."
                    : w == 2 ? $"{t.name} now keeps a town guard, with spears at the gates and in the market."
                    : w == 3 ? $"The first constables walk the streets of {t.name}, with a whistle and a lamp."
                    : $"{t.name} has a police force now, with stations, uniforms and, before long, cars with sirens.", null, t.home);
            }
        }

        // ------------------------------------------------------------ thefts, trials, prison

        /// <summary>Once a day: someone hungry may take food from another of their people. With a watch they may be caught,
        /// with laws they answer for it, and in the later ages a repeat offender goes to prison instead of into exile.</summary>
        void DailyCrime()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.NewStoneAge) continue;
                var folk = Members(t.id);
                if (folk.Count < 8) continue;
                foreach (var p in folk)
                {
                    if (!p.IsAdult || p.hunger < 0.62f || p.jailed || !rng.Chance(0.015f)) continue;
                    Person victim = null; Item what = Item.None;
                    foreach (var o in folk)
                    {
                        if (o == p || Vec2.SqrDist(o.pos, p.pos) > 60f * 60f) continue;
                        foreach (var it in new[] { Item.Bread, Item.CookedMeat, Item.Fish, Item.RawMeat })
                            if (o.Count(it) > 0) { victim = o; what = it; break; }
                        if (victim != null) break;
                    }
                    if (victim == null || !victim.Remove(what)) continue;
                    p.Add(what);
                    Thefts++;
                    victim.AddAffinity(p.id, -0.15f);
                    string thing = Items.Get(what).name;
                    float catchChance = 0.25f + WatchFor(t) * 0.15f;
                    if (!rng.Chance(catchChance))
                    {
                        victim.Think(world.minute, $"My {thing} is gone! Someone took it while I wasn't looking.", "robbed" + world.Day);
                        p.Think(world.minute, "Nobody saw. I was so hungry... but it sits heavy in me.", "stole" + world.Day);
                        continue;
                    }
                    Caught++;
                    victim.AddAffinity(p.id, -0.25f);
                    p.offences++;
                    victim.Think(world.minute, $"It was {p.name} who took my {thing}!", "robbed" + world.Day);
                    if (!TribeHas(t.id, Idea.Laws)) { chronicle.Add(world, EventKind.Tribe, $"{p.name} was caught taking {thing} from {victim.name}.", p); continue; }
                    Judge(t, p, victim, thing);
                }
            }
        }

        /// <summary>The law of the age deals with a thief: amends at first; for one who does it again, a trial before the
        /// elders or the judges, and then exile (early) or prison (from the age of mills and print).</summary>
        void Judge(Tribe t, Person p, Person victim, string thing)
        {
            if (p.offences < 3)
            {
                chronicle.Add(world, EventKind.Tribe, $"{p.name} was caught taking {thing} from {victim.name}, and by the law of {t.name} had to pay it back twice over.", p);
                return;
            }
            Trials++;
            p.offences = 0;
            bool judges = t.era >= Era.IronAge && TribeHas(t.id, Idea.Writing);
            if (t.era >= Era.MillsAndPrint)
            {
                p.jailed = true; p.exiledUntil = world.Day + 60; Jailed++;
                chronicle.Add(world, EventKind.Tribe, $"{p.name} stood trial before the judges of {t.name} for stealing again, and was sent to prison for two months.", p);
                p.Think(world.minute, "Four walls and a little window. Two months. I will not come back here.", "jailed");
                p.AddLife(world.Year, "Spent two months in prison for stealing.");
            }
            else
            {
                p.exiledUntil = world.Day + 90;
                chronicle.Add(world, EventKind.Tribe, judges ? $"{p.name} was tried before the judges of {t.name} for stealing again, and sent away from the town for a season."
                                                             : $"The elders of {t.name} heard what {p.name} had done, again, and sent {(p.sex == Sex.Female ? "her" : "him")} away for a season.", p);
                p.Think(world.minute, "They sent me away. Alone in the wild... I must change.", "exiled");
            }
        }

        public Vec2 PrisonSpot(Tribe t) => t.home + new Vec2(-46f, 38f);

        /// <summary>The prisoner's day (from the Brain): kept at the prison, fed there; free again when the time is up.</summary>
        bool PrisonLife(Person p, Tribe tribe, Adder Add)
        {
            if (!p.jailed) return false;
            if (world.Day >= p.exiledUntil) { p.jailed = false; p.Think(world.minute, "Free. The sky is so wide.", "freed"); return false; }
            p.hunger = Math.Min(p.hunger, 0.45f); p.thirst = Math.Min(p.thirst, 0.4f);      // bread and water through the door
            Add(1.6f, ActionKind.Idle, PrisonSpot(tribe) + new Vec2((p.id % 3) - 1, 0), rng.Chance(0.5f) ? "Four walls and a little window." : "Counting the days scratched on the wall.", 60);
            return true;
        }

        // ------------------------------------------------------------ the outlaws of the roads

        void YearlyOutlaws()
        {
            foreach (var ol in outlaws)
            {
                if (ol.until >= 0) continue;
                var t = ol.tribe >= 0 && ol.tribe < tribes.Count ? tribes[ol.tribe] : null;
                if (t == null || t.extinct) { ol.until = world.Year; ol.end = "vanished"; continue; }
                if (world.Year - ol.from < 2 || !rng.Chance(0.35f)) continue;
                ol.until = world.Year;
                if (rng.Chance(0.35f + WatchFor(t) * 0.12f))
                {
                    ol.end = "caught";
                    chronicle.Add(world, EventKind.Danger, $"The outlaw {ol.name} was caught at last by {watchNames[Math.Max(1, WatchFor(t))]} of {t.name}, and spent the rest of {(ol.female ? "her" : "his")} days in prison.", null, t.home);
                }
                else
                {
                    ol.end = "escaped";
                    chronicle.Add(world, EventKind.Danger, $"The outlaw {ol.name} has not been seen on the roads round {t.name} for a long time. Some say {(ol.female ? "she" : "he")} sailed away; the songs say {(ol.female ? "she" : "he")} is still out there.", null, t.home);
                }
            }
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.IronAge || t.townsfolk < 300f || outlaws.Any(o => o.tribe == t.id && o.until < 0) || !rng.Chance(0.06f)) continue;
                bool f = rng.Chance(0.2f);
                var ol = new Outlaw { name = Names.Make(f ? Sex.Female : Sex.Male, rng, people.Select(x => x.name).ToList()), tribe = t.id, from = world.Year, female = f };
                outlaws.Add(ol);
                chronicle.Add(world, EventKind.Danger, t.era >= Era.Industry ? $"A gang led by {ol.name} robs banks and trains round {t.name}. The newspapers can't get enough of {(f ? "her" : "him")}."
                                                                            : $"An outlaw called {ol.name} robs travellers on the roads round {t.name}, and the poor say {(f ? "she" : "he")} gives some of it back to them.", null, t.home);
            }
        }

        // ------------------------------------------------------------ weddings, processions, the great temple

        /// <summary>A wedding the next afternoon: everyone near comes and stands round the couple at home.</summary>
        void PlanWedding(Tribe t, Person a, Person b)
        {
            if (t == null || t.era < Era.NewStoneAge) return;
            t.weddingA = a.id; t.weddingB = b.id;
            long day = world.minute / World.MinutesPerDay + 1;
            t.weddingUntil = day * World.MinutesPerDay + 17 * 60;
            Weddings++;
        }

        public bool InWedding(Tribe t) => t != null && t.weddingA >= 0 && world.minute < t.weddingUntil && world.minute > t.weddingUntil - 3 * 60;

        /// <summary>What a wedding is like in this age (for the chronicle).</summary>
        public static string WeddingOf(Era e, string a, string b) =>
            e <= Era.NewStoneAge ? $"{a} and {b} were joined before the fire. The whole band feasted and sang for them."
            : e <= Era.IronAge ? $"{a} and {b} were married at the holy place, with garlands, an offering and a feast for everyone."
            : e <= Era.MillsAndPrint ? $"{a} and {b} were married in the temple; the bells rang and the whole street came out to throw grain."
            : e <= Era.EnginesAndWires ? $"{a} and {b} were married. Family and friends filled the hall; there was dancing until late."
            : e <= Era.Information ? $"{a} and {b} got married: a photographer, a band, a cake taller than the children."
            : $"{a} and {b} were married under a sky full of drones drawing their names in light.";

        void WeddingLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InWedding(tribe) || IsAsleep(p) || distHome > 500f || p.AgeYears < 3f) return;
            var spot = tribe.home + new Vec2(5f, -4f);
            if (p.id == tribe.weddingA || p.id == tribe.weddingB) { Add(1.3f, ActionKind.Socialize, spot + new Vec2(p.id == tribe.weddingA ? -0.5f : 0.5f, 0f), p.id == tribe.weddingA ? "Today, before everyone." : "My heart is beating so fast.", 60, other: Get(p.id == tribe.weddingA ? tribe.weddingB : tribe.weddingA)); return; }
            float a = (p.id * 2.399f) % 3.14f + 3.3f;
            var at = spot + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (3.5f + (p.id % 4) * 1f);
            var bride = Get(tribe.weddingA);
            Add(1.05f, ActionKind.Socialize, at, rng.Chance(0.5f) ? "A wedding! Everyone has come." : "Look how happy they are.", 60, other: bride);
        }

        /// <summary>Once a year in spring, a people with a shrine walks in procession from home to the holy place.</summary>
        public bool InProcession(Tribe t) => t != null && (TestProcession || (ShrineStage(t) >= 1 && world.DayOfYear == 100 + t.id % 7 && world.HourOfDay >= 9f && world.HourOfDay < 11.5f));

        void ProcessionLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InProcession(tribe) || IsAsleep(p) || distHome > 600f || p.AgeYears < 4f || p.hunger > 0.8f) return;
            var holy = HolyPlace(tribe); if (holy == null) return;
            if (tribe.processionYear != world.Year)
            {
                tribe.processionYear = world.Year; Processions++;
                if (tribe.processions++ == 0) chronicle.Add(world, EventKind.Belief, $"For the first time the people of {tribe.name} walked in procession to the holy place, singing, with the image of {Spirit(tribe)} carried in front.", null, holy.Value);
            }
            // a line from home to the holy place, each where their place in the line puts them on the walk
            float hr = world.HourOfDay, prog = Math.Min(1f, (hr - 9f) / 1.6f);
            float place = (p.id % 23) / 23f * 0.25f;
            var at = tribe.home + (holy.Value - tribe.home) * Math.Max(0f, prog - place);
            Add(1.1f, ActionKind.Wander, at + new Vec2((p.id % 2 == 0 ? -0.7f : 0.7f), 0f), rng.Chance(0.5f) ? $"We walk to {Spirit(tribe)}'s place, all of us together." : "Sing louder! The whole hill can hear us.", 20);
        }

        void YearlyGreatTemples()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.greatTemple || t.era < Era.MillsAndPrint || t.townsfolk < 2000f || ShrineStage(t) < 1 || !rng.Chance(0.2f)) continue;
                t.greatTemple = true; GreatTemples++;
                chronicle.Add(world, EventKind.Milestone, $"After forty years of building, the great temple of {t.name} is finished: a dome over the town, a bell tower you can see from the sea, and room inside for thousands.", null, HolyPlace(t) ?? t.home);
            }
        }

        // ------------------------------------------------------------ animals in town

        void YearlyZoos()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.zoo || t.era < Era.Industry || t.townsfolk < 5000f || !rng.Chance(0.25f)) continue;
                t.zoo = true; Zoos++;
                chronicle.Add(world, EventKind.Milestone, $"{t.name} opened a zoo: bears, wolves and wild horses from the far side of the island, and children pressing their faces to the bars.", null, t.home);
            }
        }

        // ------------------------------------------------------------ the rounds

        void YearlyRound9()
        {
            YearlyWatch();
            YearlyOutlaws();
            YearlyGreatTemples();
            YearlyZoos();
        }

        /// <summary>The round-nine parts of a person's choice (from the Brain): true when they are in prison and the rest of
        /// the day's choices should not apply.</summary>
        bool Round9Life(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (PrisonLife(p, tribe, Add)) return true;
            WeddingLife(p, tribe, distHome, Add);
            ProcessionLife(p, tribe, distHome, Add);
            SkyWatchLife(p, tribe, distHome, Add);
            Round11Life(p, tribe, distHome, Add);
            Round12Life(p, tribe, distHome, Add);
            Round13Life(p, tribe, distHome, Add);
            return false;
        }
    }
}
