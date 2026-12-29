using System;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round fourteen: music and dance of each age (circle dances, the brass band, the concert hall, the disco)
    /// and the town's building works (a new bridge, the first stone-paved road).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int MusicSteps, BuildingWorks, Dances;

        /// <summary>0 none, 1 circle dances, 2 the brass band, 3 the concert hall, 4 the disco.</summary>
        int MusicFor(Tribe t) =>
            t.era >= Era.Modern && t.townsfolk >= 1500f ? 4
            : t.era >= Era.Industry && t.townsfolk >= 2000f ? 3
            : t.era >= Era.Industry ? 2
            : t.era >= Era.BronzeAge && t.townsfolk >= 40f ? 1 : 0;

        void YearlyMusic()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int m = MusicFor(t);
                if (m <= t.music) continue;
                t.music = m; MusicSteps++;
                chronicle.Add(world, m >= 3 ? EventKind.Milestone : EventKind.Tribe,
                    m == 1 ? $"In {t.name} they dance in a circle on feast nights now, arms on each other's shoulders, the old ones leading."
                    : m == 2 ? $"{t.name} has a brass band. On Sundays it plays in the square, a little out of tune, and nobody minds."
                    : m == 3 ? $"{t.name} opened a concert hall. At the first concert the orchestra played for two hours and the hall stood to clap."
                    : $"The young of {t.name} dance all night at the new disco, under coloured lights, to music their parents can't stand.", null, t.home);
            }
        }

        /// <summary>Once a year in a growing town: big works (a stone bridge, paved roads, a new quarter going up).</summary>
        void YearlyBuildingWorks()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.era < Era.IronAge || t.townsfolk < 300f) continue;
                int stage = t.era >= Era.Industry ? 3 : t.era >= Era.MillsAndPrint ? 2 : 1;
                if (stage <= t.works) continue;
                t.works = stage; BuildingWorks++;
                chronicle.Add(world, EventKind.Tribe,
                    stage == 1 ? $"Masons in {t.name} are building a stone bridge, arch by arch, on a frame of timber. It will take three summers."
                    : stage == 2 ? $"The main streets of {t.name} are being paved with stone, and the mud of a thousand winters is gone."
                    : $"Cranes stand over {t.name}: a whole new quarter is going up, and the old houses on the hill are coming down.", null, t.home);
            }
        }

        /// <summary>On feast nights and holidays the young dance (part of the holiday gathering); counted for the tests.</summary>
        public bool DanceNight(Tribe t) => t != null && t.music >= 1 && (Holiday(t) != null || InCeremony(t));

        void YearlyRound14()
        {
            YearlyMusic();
            YearlyBuildingWorks();
        }
    }
}
