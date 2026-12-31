using System;

namespace Evolution.Core
{
    /// <summary>Round nineteen: the lives of the people in the town shown in its streets (the wedding party, a new baby
    /// brought home, the funeral going by); market day, the trade fair with traders from another town, the livestock
    /// auction, the stock exchange; the school day (children walking to school, the yard at break, the classroom, sports
    /// day). No dice: every one of these comes from the clock, the calendar or what has just happened.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int NewBabies, Funerals, TradeFairs, Exchanges, FairDays;
        /// <summary>For the visual test: every round-19 scene shows whatever the hour.</summary>
        public static bool TestShow19;

        bool SchoolTerm => !(world.DayOfYear >= 180 && world.DayOfYear <= 245) && world.Day % 7 < 5;
        float Hr => world.HourOfDay;

        public bool NewBaby(Tribe t) => TestShow19 || (t != null && world.minute < t.babyUntil && Hr > 9f && Hr < 18f);
        public bool Funeral(Tribe t) => TestShow19 || (t != null && world.minute < t.funeralUntil && world.minute > t.funeralUntil - 150);
        public bool MarketDay(Tribe t) => TestShow19 || (t != null && t.era >= Era.IronAge && t.townsfolk >= 100f && world.Day % 7 == 2 && Hr > 6.5f && Hr < 13.5f);
        public bool TradeFair(Tribe t) => TestShow19 || (t != null && t.market >= 1 && world.DayOfYear >= 255 && world.DayOfYear <= 257 && Hr > 9f && Hr < 18.5f);
        public bool AuctionDay(Tribe t) => TestShow19 || (t != null && t.era >= Era.MillsAndPrint && t.era <= Era.EnginesAndWires && t.townsfolk >= 200f && world.Day % 7 == 4 && Hr > 9f && Hr < 12.5f);
        public bool ExchangeOpen(Tribe t) => TestShow19 || (t != null && t.market >= 2 && world.Day % 7 < 5 && Hr > 9f && Hr < 17f);
        public bool SchoolRun(Tribe t) => TestShow19 || (t != null && t.school >= 1 && SchoolTerm && (Hr > 7.5f && Hr < 8.4f || Hr > 15f && Hr < 15.7f));
        public bool BreakTime(Tribe t) => TestShow19 || (t != null && t.school >= 1 && SchoolTerm && (Hr > 10f && Hr < 10.4f || Hr > 12.3f && Hr < 13.2f));
        public bool InClass(Tribe t) => TestShow19 || (t != null && t.school >= 1 && SchoolTerm && Hr > 8.4f && Hr < 15f);
        public bool SportsDay(Tribe t) => TestShow19 || (t != null && t.school >= 2 && world.DayOfYear == 165 && Hr > 10f && Hr < 16f);

        /// <summary>The town the traders at this year's fair came from, if any.</summary>
        public string FairGuests(Tribe t)
        {
            if (t == null) return null;
            Tribe pick = null; int best = int.MaxValue;
            foreach (var o in tribes)
            {
                if (o == t || o.extinct || o.era < Era.MillsAndPrint || Members(o.id).Count == 0) continue;
                int h = (o.id * 7919 + world.Year * 31) & 0xffff;
                if (h < best) { best = h; pick = o; }
            }
            return pick?.name;
        }

        void BabyHome(Person mother, Person child)
        {
            var t = TribeOf(mother);
            if (t == null || t.era < Era.MillsAndPrint || t.townsfolk < 40f) return;
            t.babyUntil = world.minute + 3L * World.MinutesPerDay; t.babyName = child.name; NewBabies++;
        }

        void FuneralFor(Person p)
        {
            var t = TribeOf(p);
            if (t == null || t.era < Era.MillsAndPrint || t.townsfolk < 40f || p.AgeYears < 1f) return;
            long day = world.minute / World.MinutesPerDay + 2;      // the second day after, late in the morning
            t.funeralUntil = day * World.MinutesPerDay + 13 * 60; t.funeralName = p.name; Funerals++;
        }

        void YearlyRound19()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0 || t.townsfolk < 40f) continue;
                int want = t.era >= Era.EnginesAndWires && t.townsfolk >= 2000f ? 2 : t.era >= Era.MillsAndPrint && t.townsfolk >= 500f && FairGuests(t) != null ? 1 : 0;
                if (want <= t.market) continue;
                t.market = want;
                if (want == 1) { TradeFairs++; chronicle.Add(world, EventKind.Tribe, $"{t.name} holds a trade fair every autumn now. Merchants come from {FairGuests(t)} with their wagons, and for three days the whole town is a market.", null, t.home); }
                else { Exchanges++; chronicle.Add(world, EventKind.Milestone, $"{t.name} opened a stock exchange. Men in dark suits shout prices at each other all day, and fortunes are made and lost before lunch.", null, t.home); }
            }
        }

        /// <summary>Every evening: the first day of the trade fair goes in the chronicle.</summary>
        void DailyRound19()
        {
            if (world.DayOfYear != 255) return;
            foreach (var t in tribes)
            {
                if (t.extinct || t.market < 1) continue;
                var g = FairGuests(t); if (g == null) continue;
                FairDays++;
                chronicle.Add(world, EventKind.Info, $"The trade fair opened in {t.name}. The traders of {g} set up their stalls in the square.", null, t.home);
            }
        }
    }
}
