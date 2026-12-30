using System;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round seventeen: wars of the later ages seen at home (trenches, air raids, shelters, peace treaties, the
    /// memorial), visitors and travel (inns, hotels, souvenirs, cruise ships, the airport) and faith of each age
    /// (wayside shrines, the monastery, the cathedral, a quiet chapel among the towers).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int TourismSteps, FaithSteps, Treaties, Memorials17;
        /// <summary>For the visual test: show the war scenes and the treaty whatever the dice.</summary>
        public static bool TestWar17;

        /// <summary>A war of the engine ages or later is on for this town: a campaign that involves it and hasn't come home
        /// for more than 20 days.</summary>
        public bool AtWarNow(Tribe t)
        {
            if (TestWar17) return true;
            if (t == null || t.era < Era.Industry) return false;
            foreach (var c in campaigns)
                if ((c.attacker == t.id || c.defender == t.id) && world.minute < c.home + 20L * World.MinutesPerDay) return true;
            return false;
        }
        public bool PeaceNow(Tribe t) => TestWar17 || (t != null && world.minute < t.peaceUntil);

        /// <summary>0 none, 1 an inn for travellers, 2 hotels and souvenirs, 3 cruise ships call, 4 the airport.</summary>
        int TourismFor(Tribe t) =>
            t.era >= Era.Modern && t.townsfolk >= 3000f ? 4
            : t.era >= Era.EnginesAndWires && t.townsfolk >= 2000f && t.ships > 0 ? 3
            : t.era >= Era.Industry && t.townsfolk >= 1000f ? 2
            : t.era >= Era.MillsAndPrint && t.townsfolk >= 300f ? 1 : 0;

        /// <summary>0 none, 1 wayside shrines, 2 the monastery, 3 the cathedral, 4 a quiet chapel among the towers.</summary>
        int FaithFor(Tribe t)
        {
            if (ShrineStage(t) < 1) return 0;
            return t.era >= Era.Information ? 4
                : t.era >= Era.MillsAndPrint && t.townsfolk >= 1000f ? 3
                : t.era >= Era.IronAge && t.townsfolk >= 200f ? 2 : 1;
        }

        void YearlyRound17()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int k = TourismFor(t);
                if (k > t.tourism)
                {
                    t.tourism = k; TourismSteps++;
                    chronicle.Add(world, EventKind.Tribe,
                        k == 1 ? $"Travellers stop in {t.name} now, and an inn with a painted sign gives them a bed and a hot supper."
                        : k == 2 ? $"Visitors come to {t.name} just to look at it. There is a grand hotel, and stalls selling little copies of the temple."
                        : k == 3 ? $"The first cruise ship called at {t.name}. Two thousand visitors came down the gangway, bought everything and were gone by night."
                        : $"{t.name} opened an airport. You can be at the other end of the world by tomorrow, and people from there are here today.", null, t.home);
                }
                int f = FaithFor(t);
                if (f > t.faith)
                {
                    t.faith = f; FaithSteps++;
                    chronicle.Add(world, f >= 3 ? EventKind.Milestone : EventKind.Belief,
                        f == 1 ? $"Little shrines stand at the crossroads round {t.name} now. People leave flowers and a lamp burning."
                        : f == 2 ? $"Monks built a monastery above {t.name}. They keep bees, copy books and ring a bell seven times a day."
                        : f == 3 ? $"The cathedral of {t.name} is finished at last, after three lifetimes of building. Its towers can be seen from the sea."
                        : $"Among the glass towers of {t.name} someone built a small white chapel, open to anyone who wants a quiet minute.", null, t.home);
                }
                // the war memorial, once a town of the engine ages has been at war
                if (!t.warMemorial && t.everAtWar && t.era >= Era.Industry && t.townsfolk >= 300f)
                {
                    t.warMemorial = true; Memorials17++;
                    chronicle.Add(world, EventKind.Tribe, $"{t.name} raised a memorial to those who did not come back from the wars. Every name is cut into the stone.", null, t.home);
                }
            }
            // peace: two peoples of the engine ages that fought this past year sign a treaty (half the time)
            foreach (var a in tribes)
            {
                if (a.extinct || a.era < Era.Industry) continue;
                foreach (var b in tribes)
                {
                    if (b.id <= a.id || b.extinct || b.era < Era.Industry) continue;
                    bool fought = campaigns.Any(c => ((c.attacker == a.id && c.defender == b.id) || (c.attacker == b.id && c.defender == a.id)) && world.minute - c.home < World.DaysPerYear * (long)World.MinutesPerDay);
                    if (!fought || !rng.Chance(0.5f)) continue;
                    a.treaties++; b.treaties++; Treaties++;
                    long until = (world.minute / World.MinutesPerDay + 2) * World.MinutesPerDay + 13 * 60;
                    a.peaceUntil = b.peaceUntil = until;
                    chronicle.Add(world, EventKind.Milestone, $"{a.name} and {b.name} signed a peace treaty. Church bells rang in both towns, and the soldiers came home.", null, a.home);
                }
            }
        }
    }
}
