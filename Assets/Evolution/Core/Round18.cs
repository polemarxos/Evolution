using System;

namespace Evolution.Core
{
    /// <summary>Round eighteen: new inventions shown off in the square (the steam carriage, the first car, the flying
    /// machine, the first radio) and the yearly science fair; disasters that hit the towns (a flood in the streets,
    /// a quake's rubble and the rescue, then the rebuilding); and town life of the space age (the rocket works, children's
    /// model rockets, the astronauts' parade, the space museum).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int Demos, Fairs, TownFloods, TownQuakes, SpaceSteps;
        /// <summary>For the visual test: every round-18 scene shows whatever the dice.</summary>
        public static bool TestShow18;
        [NonSerialized] long lastQuakeSeen = -1;

        static readonly (Idea idea, string what)[] Shows =
        {
            (Idea.SteamPower, "steam carriage"), (Idea.Cars, "motor car"), (Idea.Flight, "flying machine"), (Idea.Radio, "radio")
        };

        public string DemoNow(Tribe t) => TestShow18 ? "all" : t != null && world.minute < t.demoUntil ? t.demoWhat : null;
        public bool ScienceFair(Tribe t) => TestShow18 || (t != null && t.era >= Era.Industry && t.school >= 2 && t.townsfolk >= 300f && world.DayOfYear >= 120 && world.DayOfYear <= 121 && world.HourOfDay > 9.5f && world.HourOfDay < 17f);
        public bool FloodNow(Tribe t) => TestShow18 || (t != null && world.minute < t.floodUntil);
        public bool RubbleNow(Tribe t) => TestShow18 || (t != null && world.minute < t.rubbleUntil);
        public bool RebuildNow(Tribe t) => TestShow18 || (t != null && world.minute >= t.rubbleUntil && world.minute < t.rebuildUntil);
        public bool AstroParade(Tribe t) => TestShow18 || (t != null && world.minute < t.astroUntil);

        /// <summary>0 none, 1 rockets (the works, children's model rockets), 2 people in space (the parade), 3 the space museum.</summary>
        int SpaceFor(Tribe t) =>
            TribeHas(t.id, Idea.MoonBase) || t.era >= Era.SpaceAge ? 3
            : TribeHas(t.id, Idea.SpaceStations) || TribeHas(t.id, Idea.Satellites) ? 2
            : TribeHas(t.id, Idea.Rocketry) ? 1 : 0;

        void YearlyRound18()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0 || t.townsfolk < 40f) continue;
                // the first time the town has each of these, it is shown off in the square the next day
                for (int i = 0; i < Shows.Length; i++)
                {
                    if ((t.shown & (1 << i)) != 0 || !TribeHas(t.id, Shows[i].idea)) continue;
                    t.shown |= 1 << i; Demos++;
                    t.demoWhat = Shows[i].what;
                    t.demoUntil = (world.minute / World.MinutesPerDay + 2) * World.MinutesPerDay + 15 * 60;
                    chronicle.Add(world, EventKind.Discovery,
                        i == 0 ? $"An engineer of {t.name} drove a steam carriage through the square. It hissed, it shook, it went as fast as a walking man, and the whole town followed it."
                        : i == 1 ? $"The first motor car in {t.name} coughed into life in the square. A man walked in front of it with a red flag, as the new law said."
                        : i == 2 ? $"Over the fields of {t.name} a flying machine of wood and canvas left the ground for twelve seconds. The crowd threw their hats in the air."
                        : $"The whole of {t.name} stood round a loudspeaker in the square and heard a voice from a city two hundred miles away.", null, t.home);
                    break;      // one a year is enough to talk about
                }
                // floods in the streets of river towns, in spring
                if (t.era >= Era.BronzeAge && t.townsfolk >= 200f && NearRiver(t.home, 400f) && rng.Chance(0.06f))
                {
                    TownFloods++;
                    long day = (world.minute / World.MinutesPerDay + 1 + rng.Range(0, 40)) * World.MinutesPerDay;
                    t.floodUntil = day + 5L * World.MinutesPerDay;
                    t.rubbleUntil = Math.Max(t.rubbleUntil, 0); t.rebuildUntil = Math.Max(t.rebuildUntil, t.floodUntil + 30L * World.MinutesPerDay);
                    chronicle.Add(world, EventKind.Danger, $"The river burst its banks and ran through the streets of {t.name}. People rowed boats down the main street and carried the old ones out on their backs.", null, t.home);
                }
                // the space age comes to town
                int sp = SpaceFor(t);
                if (sp > t.space)
                {
                    t.space = sp; SpaceSteps++;
                    if (sp == 2) t.astroUntil = (world.minute / World.MinutesPerDay + 3) * World.MinutesPerDay + 13 * 60;
                    chronicle.Add(world, sp >= 2 ? EventKind.Milestone : EventKind.Tribe,
                        sp == 1 ? $"{t.name} builds rockets now, in a works the size of a cathedral. Every child in town has a cardboard one."
                        : sp == 2 ? $"The astronauts of {t.name} came home and rode through the town in an open car, waving, under a snow of paper."
                        : $"{t.name} opened a museum of the space age, with a real rocket standing outside it, taller than the church.", null, t.home);
                }
            }
        }

        /// <summary>Every afternoon: a quake that has just struck leaves rubble in the towns near it (rescue for ten days,
        /// then two months of rebuilding).</summary>
        void DailyRound18()
        {
            if (world.quakeStruck < 0 || world.quakeStruck == lastQuakeSeen || world.minute - world.quakeStruck > World.MinutesPerDay) return;
            lastQuakeSeen = world.quakeStruck;
            float range = 700f + 900f * world.quakeMag;
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.IronAge || t.townsfolk < 100f || Vec2.Dist(t.home, world.quakeCentre) > range) continue;
                TownQuakes++;
                t.rubbleUntil = world.quakeStruck + 10L * World.MinutesPerDay;
                t.rebuildUntil = t.rubbleUntil + 60L * World.MinutesPerDay;
                chronicle.Add(world, EventKind.Danger, $"The quake brought houses down in {t.name}. Neighbours dug in the rubble with their hands, and from the morning the rescue teams came.", null, t.home);
            }
        }

        bool NearRiver(Vec2 at, float r)
        {
            foreach (var rv in world.rivers)
                for (int i = 0; i < rv.path.Count; i += 3) if (Vec2.SqrDist(rv.path[i], at) < r * r) return true;
            return false;
        }
    }
}
