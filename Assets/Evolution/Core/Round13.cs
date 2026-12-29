using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round thirteen: getting about in each age (donkey carts, the stagecoach, the railway station, trams, buses
    /// and bicycles); the year's holidays (the New Year, carnival, the spring candles, the national day, birthdays); the
    /// covered market; and old age (elders telling stories in the square, memoirs).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int TransportSteps, HolidaysKept, MarketHalls, Memoirs, StoryHours, Birthdays, KidsHelping;
        public static string TestHoliday;

        // ------------------------------------------------------------ getting about

        /// <summary>0 on foot, 1 donkeys and carts, 2 the stagecoach, 3 the railway station, 4 trams, 5 buses and bicycles.</summary>
        int TransportFor(Tribe t) =>
            TribeHas(t.id, Idea.Cars) && t.era >= Era.Modern ? 5
            : TribeHas(t.id, Idea.Electricity) && t.era >= Era.EnginesAndWires && t.townsfolk >= 1500f ? 4
            : TribeHas(t.id, Idea.SteamPower) && t.era >= Era.Industry ? 3
            : TribeHas(t.id, Idea.Riding) && t.era >= Era.MillsAndPrint ? 2
            : TribeHas(t.id, Idea.Wheel) && t.era >= Era.BronzeAge ? 1 : 0;

        void YearlyTransport()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int m = TransportFor(t);
                if (m <= t.transport) continue;
                t.transport = m; TransportSteps++;
                chronicle.Add(world, m >= 3 ? EventKind.Milestone : EventKind.Tribe,
                    m == 1 ? $"Donkeys with carts now carry the harvest into {t.name}, and the children ride on top of the sacks."
                    : m == 2 ? $"A stagecoach now runs from {t.name} twice a week, with four horses and a horn that you hear from the hills."
                    : m == 3 ? $"The railway came to {t.name}. On the first day the whole town stood on the platform to watch the engine pull in, hissing steam."
                    : m == 4 ? $"Trams run down the main street of {t.name} now, ringing their bells, sparks flying from the wire."
                    : $"{t.name} has buses on every route now, and the young ride bicycles everywhere.", null, t.home);
            }
        }

        // ------------------------------------------------------------ holidays

        public static readonly string[] HolidayNames = { "new year", "carnival", "spring candles", "national day" };

        /// <summary>The holiday being kept right now by a people, or null: the New Year at midnight (from the Bronze Age),
        /// carnival in late winter (from the Iron Age), candles on the spring night (with a faith), the national day parade
        /// (a kingdom or a republic from the age of industry).</summary>
        public string Holiday(Tribe t)
        {
            if (t == null || t.era < Era.BronzeAge) return null;
            if (TestHoliday != null) return TestHoliday;
            int d = world.DayOfYear; float h = world.HourOfDay;
            if (d == DaysPerYearMinus1 && h >= 23f) return "new year";
            if (d == 0 && h < 0.7f) return "new year";
            if (t.era >= Era.IronAge && d == 340 && h > 15f && h < 19f) return "carnival";
            if (ShrineStage(t) >= 1 && d == 40 && h > 21f && h < 22.6f) return "spring candles";
            if (t.era >= Era.Industry && t.rule >= Rule.Kingdom && d == 25 && h > 10f && h < 12f) return "national day";
            return null;
        }
        const int DaysPerYearMinus1 = World.DaysPerYear - 1;

        void HolidayLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            var hol = Holiday(tribe);
            if (hol == null || distHome > 700f || IsAsleep(p) && hol != "new year" || p.AgeYears < 3f || p.hunger > 0.85f) return;
            if ((tribe.holidays & (1 << Array.IndexOf(HolidayNames, hol))) == 0)
            {
                tribe.holidays |= 1 << Array.IndexOf(HolidayNames, hol); HolidaysKept++;
                chronicle.Add(world, EventKind.Belief,
                    hol == "new year" ? (tribe.era >= Era.Industry ? $"{tribe.name} saw the year out with fireworks over the square, and everyone kissed everyone at midnight." : $"{tribe.name} lit a great fire at midnight to burn the old year away, and the young jumped over it.")
                    : hol == "carnival" ? $"Carnival in {tribe.name}: masks, painted faces, a straw king on a cart and flour thrown in the street, before the lean weeks."
                    : hol == "spring candles" ? $"On the spring night the people of {tribe.name} walked home from the holy place each with a candle, trying to keep it lit in the wind."
                    : $"{tribe.name} kept its national day: soldiers and schoolchildren marched past the {Title(tribe, Get(tribe.leaderId))}, and every window had a flag.", null, tribe.home);
            }
            float a = (p.id * 2.399f) % 6.283f, r = 2f + (p.id % 9) * 1.2f;
            var spot = tribe.home + new Vec2(6f, -14f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
            if (hol == "national day") spot = tribe.home + new Vec2(-25f + (p.id % 25) * 2f, -14f + (p.id % 2) * 3f);
            if (hol == "spring candles") { var holy = HolyPlace(tribe); float u = ((p.id % 23) / 23f); if (holy != null) spot = holy.Value + (tribe.home - holy.Value) * Math.Min(1f, (world.HourOfDay - 21f) / 1.4f - u * 0.3f); }
            string say = hol == "new year" ? (p.AgeYears < 12f ? "Is it midnight yet? Is it?" : "Happy new year! May it be kinder than the last.")
                : hol == "carnival" ? "Guess who I am under the mask!" : hol == "spring candles" ? "Shield the flame with your hand, don't let it go out." : "Look, there's our school in the parade!";
            Add(hol == "new year" ? 1.7f : 1.2f, ActionKind.Socialize, spot, say, 30);
        }

        /// <summary>At eleven on the last night of the year the towns get up again (sleepers never decide anything).</summary>
        void NewYearWake()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.BronzeAge) continue;
                foreach (var p in Members(t.id))
                    if (p.alive && p.AgeYears >= 6f && IsAsleep(p) && Vec2.Dist(p.pos, t.home) < 700f) { p.action = new PersonAction { kind = ActionKind.Idle }; p.nextDecision = (int)world.minute; }
            }
        }

        /// <summary>Once a day: those whose birthday it is (from the Iron Age, when people count their years).</summary>
        void DailyBirthdays()
        {
            int d = world.DayOfYear;
            foreach (var p in people)
            {
                if (!p.alive || p.AgeYears < 1f || p.bornDay % World.DaysPerYear != d) continue;
                var t = TribeOf(p); if (t.era < Era.IronAge) continue;
                int age = (int)Math.Round(p.AgeYears);
                p.Think(world.minute, p.AgeYears < 12f ? $"It's my birthday! I'm {age} today. There will be honey cake." : age % 10 == 0 ? $"{age} years old today. Where did they all go?" : "My birthday. They all came round in the evening and sang.", "birthday" + world.Year);
                Birthdays++;
            }
        }

        // ------------------------------------------------------------ the market hall

        void YearlyMarketHall()
        {
            foreach (var t in tribes)
                if (!t.extinct && !t.marketHall && t.era >= Era.Industry && t.townsfolk >= 1000f && t.coins)
                {
                    t.marketHall = true; MarketHalls++;
                    chronicle.Add(world, EventKind.Tribe, $"{t.name} built a covered market hall of iron and glass: fish at one end, cheese and olives at the other, and the shouting never stops.", null, t.home);
                }
        }

        // ------------------------------------------------------------ old age

        /// <summary>Afternoons in the towns: the old sit in the square and tell the children how it was (hash-gated).</summary>
        void ElderStory(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (tribe.era < Era.BronzeAge || tribe.townsfolk < 40f || distHome > 400f || IsAsleep(p)) return;
            float h = world.HourOfDay; if (h < 16f || h > 18.5f || world.raining) return;
            bool old = p.AgeYears >= 62f, kid = p.AgeYears >= 4f && p.AgeYears < 11f;
            if (!old && !kid) return;
            if (((p.id * 7 + world.Day * 3) % (old ? 4 : 5)) != 0 || p.hunger > 0.6f) return;
            if (old && h < 16.05f) StoryHours++;
            var spot = tribe.home + new Vec2(-12f, 10f) + (old ? new Vec2((p.id % 3) * 1.2f, 0f) : new Vec2(-2f + (p.id % 5), 2.5f + (p.id % 2)));
            Add(0.75f, ActionKind.Socialize, spot, old ? "When I was your age, all this was fields. We had no shoes and we were happy." : "Tell the one about the great storm again!", 30);
        }

        readonly HashSet<int> memoirWriters = new HashSet<int>();

        /// <summary>Once a year: an old man or woman of a reading town writes down the story of their life.</summary>
        void YearlyMemoirs()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.school < 2 || !TribeHas(t.id, Idea.Printing)) continue;
                var who = Members(t.id).Where(p => p.alive && p.AgeYears >= 70f && !memoirWriters.Contains(p.id)).OrderByDescending(p => p.AgeYears).FirstOrDefault();
                if (who == null || (who.id + world.Year) % 3 != 0) continue;
                memoirWriters.Add(who.id); t.memoirs++; Memoirs++;
                who.Think(world.minute, "I wrote it all down, from the beginning. Someone should remember how it was.", "memoir");
                if (t.memoirs == 1)
                    chronicle.Add(world, EventKind.Tribe, $"{who.name}, the oldest in {t.name}, wrote down the story of a whole life. The printers made a book of it, and the young read it aloud in the evenings.", who, t.home);
            }
        }

        /// <summary>Children over six help at their parent's work now and then, and think about it.</summary>
        void DailyKidsHelp()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.BronzeAge) continue;
                var kids = Members(t.id).Where(p => p.alive && p.AgeYears >= 6f && p.AgeYears < 13f).ToList();
                if (kids.Count == 0) continue;
                var k = kids[(world.Day * 5 + t.id) % kids.Count];
                if (world.Day % 4 != t.id % 4) continue;
                string line = t.shops >= 1 && k.id % 2 == 0 ? "I held the horse while Father shod it. It snorted at me!"
                    : t.era >= Era.Industry ? "I helped at the shop after school and got a coin for it." : "I carried water for the field workers all morning.";
                k.Think(world.minute, line, "helped" + world.Day); KidsHelping++;
            }
        }

        void YearlyRound13()
        {
            YearlyTransport();
            YearlyMarketHall();
            YearlyMemoirs();
        }

        void Round13Life(Person p, Tribe tribe, float distHome, Adder Add)
        {
            HolidayLife(p, tribe, distHome, Add);
            ElderStory(p, tribe, distHome, Add);
        }
    }
}
