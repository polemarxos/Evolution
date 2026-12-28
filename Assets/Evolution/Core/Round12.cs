using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round twelve: medicine of each age (the healer's hut, the physician, the surgeon, the modern hospital where
    /// children are born), fires in the towns and the brigades that fight them (bucket chains, the horse pump, fire engines),
    /// crafts and shops of each age (smithy and cobbler, tailor and barber, corner shop, supermarket), and nights out.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int MedicineSteps, TownFires, GreatFires, BrigadeSteps, ShopSteps, Cinemas, NightsOut, Shopping;
        public static bool TestTownFire;

        // ------------------------------------------------------------ medicine

        /// <summary>0 none, 1 the healer's hut, 2 a physician with written herbals, 3 surgeons at the hospital, 4 a modern hospital.</summary>
        int MedicineFor(Tribe t) =>
            t.hospital && TribeHas(t.id, Idea.Antibiotics) && t.era >= Era.Industry ? 4
            : t.hospital && t.era >= Era.MillsAndPrint ? 3
            : TribeHas(t.id, Idea.Herbalism) && t.era >= Era.IronAge ? 2
            : TribeHas(t.id, Idea.Medicine) && Members(t.id).Count >= 8 ? 1 : 0;

        void YearlyMedicineSteps()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int m = MedicineFor(t);
                if (m <= t.medicine) continue;
                t.medicine = m; MedicineSteps++;
                chronicle.Add(world, m >= 3 ? EventKind.Milestone : EventKind.Tribe,
                    m == 1 ? $"{t.name} built a hut for the sick, with bunches of drying herbs under the roof. The healer sleeps there too."
                    : m == 2 ? $"A physician in {t.name} writes down every remedy that works. People come from far away to be seen."
                    : m == 3 ? $"Surgeons now work at the hospital of {t.name}: they set bones, sew wounds and cut out what is rotten."
                    : $"The new hospital of {t.name} has bright wards, ambulances at the door, and a ward where the town's babies are born.", null, t.home);
            }
        }

        /// <summary>A child born where there is a modern hospital: the first one is told.</summary>
        void BornInHospital(Person baby)
        {
            var t = TribeOf(baby);
            if (t.medicine < 4 || t.hospitalBirth) return;
            t.hospitalBirth = true;
            chronicle.Add(world, EventKind.Milestone, $"{baby.name} was the first baby of {t.name} born in the hospital, under bright lamps, with a nurse and a doctor there.", baby, t.home);
        }

        // ------------------------------------------------------------ fires in town

        int BrigadeFor(Tribe t) =>
            t.era >= Era.EnginesAndWires && t.townsfolk >= 500f ? 3 : t.era >= Era.MillsAndPrint && t.townsfolk >= 500f ? 2 : t.fires > 0 ? 1 : 0;

        public static readonly string[] BrigadeNames = { "", "bucket chains", "a fire station with a horse pump", "fire engines" };

        void YearlyFires()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.BronzeAge || t.townsfolk < 100f) continue;
                // the brigade grows with the town and its age
                int b = BrigadeFor(t);
                if (b > t.brigade)
                {
                    t.brigade = b; BrigadeSteps++;
                    if (b >= 2)
                        chronicle.Add(world, EventKind.Tribe, b == 2 ? $"{t.name} has a fire station now: a bell tower, a horse-drawn pump and men who sleep in their boots."
                            : $"The fire brigade of {t.name} got its first engines: red, loud, with ladders that reach the roofs.", null, t.home);
                }
                // a fire in town: dry summers and crowded wooden streets make it likelier, a good brigade makes it smaller
                float p = 0.22f * (world.minute < world.heatUntil || world.drought ? 1.8f : 1f) * (t.era >= Era.Industry ? 0.7f : 1f);
                if (!rng.Chance(p)) continue;
                long day = world.minute / World.MinutesPerDay + 1 + rng.Range(0, 300);
                t.fireFrom = day * World.MinutesPerDay + (20 + rng.Range(0, 6)) * 60; t.fireUntil = t.fireFrom + 7 * 60;
                t.fireSpot = rng.Range(0, 1000);
                t.fires++; TownFires++;
                bool great = t.brigade < 2 && t.townsfolk > 1500f && rng.Chance(0.2f);
                float lost = t.townsfolk * (great ? 0.06f : t.brigade >= 3 ? 0.002f : t.brigade == 2 ? 0.006f : 0.015f);
                t.townsfolk = Math.Max(20f, t.townsfolk - lost);
                if (great)
                {
                    GreatFires++; t.greatFireYear = world.Year;
                    chronicle.Add(world, EventKind.Danger, $"The great fire of {t.name}: it burned for two days and took whole streets. {(int)lost} people lost their lives or their homes.", null, t.home);
                }
                else if (t.fires == 1)
                    chronicle.Add(world, EventKind.Danger, $"A house caught fire in {t.name}. Everyone ran with buckets from the well, and a long chain of hands put it out before it spread.", null, t.home);
            }
            // a year after a great fire the streets are built again, in stone
            foreach (var t in tribes)
                if (!t.extinct && t.greatFireYear == world.Year - 1)
                    chronicle.Add(world, EventKind.Tribe, $"The burnt streets of {t.name} were built again, in stone and brick this time, with wider roads so a fire can't jump across.", null, t.home);
        }

        public bool InTownFire(Tribe t) => t != null && (TestTownFire || (world.minute >= t.fireFrom && world.minute < t.fireUntil));

        /// <summary>Where this year's fire is: a house a little way from the centre.</summary>
        public Vec2 FireSpot(Tribe t)
        {
            float a = (t.fireSpot % 360) * 0.01745f, r = 30f + (t.fireSpot % 7) * 6f;
            return t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
        }

        void FireLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InTownFire(tribe) || IsAsleep(p) || p.AgeYears < 12f || distHome > 600f || p.hunger > 0.85f) return;
            var at = FireSpot(tribe);
            bool chain = tribe.brigade <= 1;
            if (!chain && (p.id % 3) != 0) return;      // later the brigade fights it: only some come to watch
            float k = (p.id % 17) / 17f;
            var spot = chain ? at + new Vec2(4f + k * 22f, (p.id % 2) * 0.8f) : at + new Vec2(-10f - k * 8f, 6f + (p.id % 5));
            Add(chain ? 1.25f : 0.9f, ActionKind.Socialize, spot, chain ? "Fire! Pass the buckets, faster!" : "Stand back, let the firemen through!", 30);
        }

        // ------------------------------------------------------------ crafts and shops

        int ShopsFor(Tribe t) =>
            t.era >= Era.Modern && t.townsfolk >= 2000f ? 4 : t.era >= Era.Industry && t.townsfolk >= 500f ? 3
            : t.era >= Era.IronAge && t.townsfolk >= 150f ? 2 : t.era >= Era.BronzeAge && t.townsfolk >= 40f ? 1 : 0;

        void YearlyShops()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int s = ShopsFor(t);
                if (s > t.shops)
                {
                    t.shops = s; ShopSteps++;
                    chronicle.Add(world, EventKind.Tribe,
                        s == 1 ? $"In {t.name} the smith's hammer rings from dawn, and next door a cobbler makes shoes to order."
                        : s == 2 ? $"{t.name} has a tailor's now, and a barber who shaves, pulls teeth and tells you all the gossip."
                        : s == 3 ? $"Every street corner in {t.name} has its little shop: bread, soap, nails, sweets for the children, all on tick until Friday."
                        : $"The first supermarket opened in {t.name}: trolleys, music, and more kinds of everything than anyone needs.", null, t.home);
                }
                if (!t.cinema && t.era >= Era.EnginesAndWires && t.townsfolk >= 800f)
                {
                    t.cinema = true; Cinemas++;
                    chronicle.Add(world, EventKind.Milestone, $"A cinema opened in {t.name}. On the first night the queue went round the block, and people screamed when the train came at them on the screen.", null, t.home);
                }
            }
        }

        static readonly string[][] buys =
        {
            new string[0],
            new[] { "I had the smith mend the sickle. He wanted two loaves for it.", "New shoes from the cobbler. They pinch, but they'll soften." },
            new[] { "The tailor took my measurements. He says the coat will be ready after the full moon.", "The barber cut my hair and told me who is courting whom." },
            new[] { "Bought soap and matches at the corner shop. I'll pay on Friday.", "The shopkeeper gave the children a sweet each again." },
            new[] { "The supermarket had forty kinds of bread. I came home with the same one as always.", "Queued at the supermarket for half an hour, for milk." },
        };

        void DailyShopping()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.shops == 0) continue;
                var folk = Members(t.id); if (folk.Count == 0) continue;
                var p = folk[(int)((world.Day * 11 + t.id * 5) % folk.Count)];
                if (!p.alive || !p.IsAdult || world.Day % 3 != t.id % 3) continue;
                var lines = buys[t.shops];
                p.Think(world.minute, lines[world.Day % lines.Length], "shop" + world.Day); Shopping++;
            }
        }

        // ------------------------------------------------------------ nights out

        /// <summary>From the age of mills, now and then a grown-up stays out late: the tavern, the music hall, the cinema
        /// (gated on a hash, so the world's dice don't change).</summary>
        void NightOut(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (tribe.era < Era.MillsAndPrint || tribe.townsfolk < 200f || !p.IsAdult || p.AgeYears > 60f || distHome > 500f) return;
            float h = world.HourOfDay; if (h < 21f || h > 23.4f) return;
            if (p.hunger > 0.6f || p.fatigue > 0.8f || p.pregnant) return;
            if (((p.id * 13 + world.Day * 7) % 6) != 0) return;
            if (h < 21.05f) NightsOut++;
            var spot = tribe.home + new Vec2(22f + (p.id % 5) * 1.2f, 18f + (p.id % 3));
            string what = tribe.cinema && world.Day % 2 == 0 ? "The film starts at nine. We'll sit in the back row." : tribe.era >= Era.Industry ? "One more song at the music hall, then home." : "One more cup at the tavern, then home.";
            Add(0.7f, ActionKind.Socialize, spot, what, 40);
        }

        void YearlyRound12()
        {
            YearlyMedicineSteps();
            YearlyFires();
            YearlyShops();
        }

        void Round12Life(Person p, Tribe tribe, float distHome, Adder Add)
        {
            FireLife(p, tribe, distHome, Add);
            NightOut(p, tribe, distHome, Add);
        }
    }
}
