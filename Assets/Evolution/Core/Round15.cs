using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    /// <summary>Round fifteen: work of each age (workshops, mills, factory floors, offices, screens), fashion (dyers, the
    /// dressmaker, the department store, the fashion show), parks and squares, and gossip: people talk about what has
    /// really happened in their town lately.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int JobSteps, FashionSteps, ParkSteps, Gossips;

        /// <summary>0 none, 1 workshops (weavers, potters), 2 mills and guild halls, 3 the factory floor, 4 offices, 5 screens.</summary>
        int JobsFor(Tribe t) =>
            t.era >= Era.Information && TribeHas(t.id, Idea.Internet) ? 5
            : t.era >= Era.EnginesAndWires && t.townsfolk >= 800f ? 4
            : t.era >= Era.Industry ? 3
            : t.era >= Era.MillsAndPrint ? 2
            : t.era >= Era.BronzeAge && t.townsfolk >= 40f && TribeHas(t.id, Idea.Weaving) ? 1 : 0;

        /// <summary>0 none, 1 the dyers' street, 2 the dressmaker and the hatter, 3 the department store, 4 the fashion show.</summary>
        int FashionFor(Tribe t) =>
            t.era >= Era.Modern && t.townsfolk >= 2000f ? 4
            : t.era >= Era.Industry && t.townsfolk >= 1000f ? 3
            : t.era >= Era.MillsAndPrint && t.townsfolk >= 200f ? 2
            : t.era >= Era.IronAge && t.townsfolk >= 80f && TribeHas(t.id, Idea.Weaving) ? 1 : 0;

        /// <summary>0 none, 1 a square with a fountain, 2 a public park with a pond and boats.</summary>
        int ParkFor(Tribe t) =>
            t.era >= Era.Industry && t.townsfolk >= 1000f ? 2
            : t.era >= Era.MillsAndPrint && t.townsfolk >= 300f ? 1 : 0;

        void YearlyRound15()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int j = JobsFor(t);
                if (j > t.jobs)
                {
                    t.jobs = j; JobSteps++;
                    chronicle.Add(world, EventKind.Tribe,
                        j == 1 ? $"The weavers and potters of {t.name} have their own street now, and you can hear the looms from the square."
                        : j == 2 ? $"Mills turn all day in {t.name}, and the trades have their guild halls, each with its own sign over the door."
                        : j == 3 ? $"The first factory of {t.name} opened. Hundreds go in at the whistle and come out black with soot."
                        : j == 4 ? $"Offices open in {t.name}: rows of desks, typewriters clattering, clerks in collars who never touch a hammer."
                        : $"In {t.name} half the town works in front of screens now, and some of them never leave home to do it.", null, t.home);
                }
                int f = FashionFor(t);
                if (f > t.fashion)
                {
                    t.fashion = f; FashionSteps++;
                    chronicle.Add(world, EventKind.Tribe,
                        f == 1 ? $"The dyers of {t.name} hang their cloth out to dry in red, blue and saffron yellow, and the river runs a different colour every week."
                        : f == 2 ? $"A dressmaker and a hatter opened in {t.name}. Nobody with a little money is seen in last year's hat any more."
                        : f == 3 ? $"{t.name} has a department store, five floors of it, with a lift and a doorman."
                        : $"The first fashion show of {t.name}: models down a lit runway, cameras flashing, and the whole town arguing about it the next day.", null, t.home);
                }
                int k = ParkFor(t);
                if (k > t.park)
                {
                    t.park = k; ParkSteps++;
                    chronicle.Add(world, EventKind.Tribe,
                        k == 1 ? $"{t.name} paved its main square and put a fountain in the middle. On hot evenings the whole town sits round it."
                        : $"{t.name} opened a public park, with flower beds, a pond with ducks and rowing boats, and benches for everyone.", null, t.home);
                }
            }
        }

        static readonly string[] GossipLead =
        {
            "Everyone at the well is talking about it:", "At the market they say:", "The talk in the tavern tonight:",
            "Over the garden fence:", "At the café everyone says:", "On the phone all evening:"
        };

        /// <summary>In the late afternoon, in every town, a few people pass on the latest news of their own town: something
        /// that really happened there lately (a fire, a wedding, a death, a new disco), heard from a neighbour.</summary>
        void DailyGossip()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.BronzeAge || t.townsfolk < 40f) continue;
                // the latest thing that happened in or near this town in the last 40 days
                ChronicleEntry news = null;
                for (int i = chronicle.entries.Count - 1; i >= 0 && i >= chronicle.entries.Count - 400; i--)
                {
                    var e = chronicle.entries[i];
                    if (world.minute - e.minute > 40L * World.MinutesPerDay) break;
                    if (e.kind == EventKind.Info || e.kind == EventKind.Learned || e.kind == EventKind.Language) continue;
                    if (Vec2.SqrDist(e.where, t.home) > 1500f * 1500f) continue;
                    news = e; break;
                }
                if (news == null) continue;
                var folk = Members(t.id);
                if (folk.Count < 2) continue;
                int lead = t.era <= Era.IronAge ? (int)(world.Day % 3) : t.era <= Era.MillsAndPrint ? 1 + (int)(world.Day % 3) : t.era <= Era.EnginesAndWires ? 3 + (int)(world.Day % 2) : 4 + (int)(world.Day % 2);
                int n = Math.Min(2, folk.Count / 8 + 1);
                for (int i = 0; i < n; i++)
                {
                    var a = folk[(int)((world.Day * 11 + i * 17 + t.id * 3) % folk.Count)];
                    var b = folk[(int)((world.Day * 11 + i * 17 + t.id * 3 + 1 + world.Day % 5) % folk.Count)];
                    if (a == b || !a.alive || !b.alive || !a.IsAdult || a.id == news.personId) continue;
                    a.Think(world.minute, $"{GossipLead[lead]} {news.text}", "gossip" + news.minute);
                    if (b.IsAdult || b.Stage == LifeStage.Child) b.Think(world.minute, $"Heard it from {a.name}: {news.text}", "gossip" + news.minute);
                    Gossips++;
                }
            }
        }
    }
}
