using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A stone raised for the dead of a hard time.</summary>
    public class Memorial { public Vec2 pos; public int year; public string what; }

    /// <summary>Hard times and the years after them: hunger in a dry summer, the watch kept after a raid,
    /// and a town that rebuilds and raises a stone for the ones it lost.</summary>
    public partial class Simulation
    {
        /// <summary>A town or band lost people to something; a year or two on it will have rebuilt and remember them.</summary>
        void MarkLoss(Tribe t, string kind, int dead)
        {
            if (t == null || t.extinct || dead <= 0) return;
            if (t.lossKind != null && t.lossDead >= dead) return;      // the worse loss is the one remembered
            t.lossKind = kind; t.lossDay = world.Day; t.lossDead = dead;
        }

        public bool Raided(Tribe t, int days = 25) => t != null && world.Day - t.raidedDay < days;

        void YearlyRecovery()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.lossKind == null || world.Day - t.lossDay < World.DaysPerYear) continue;
                if (t.memorials == null) t.memorials = new List<Memorial>();
                var r = new Rng(t.id * 977 + t.memorials.Count * 31 + 3);
                Vec2 at = t.home;
                for (int k = 0; k < 20; k++)
                {
                    float a = r.Range(0f, 6.283f), d = r.Range(14f, 24f);
                    var q = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                    if (world.IsWalkable(q)) { at = q; break; }
                }
                string what = t.lossKind == "plague" ? "the plague" : t.lossKind == "fire" ? "the fire" : t.lossKind == "sickness" ? "the sickness" : t.lossKind == "war" ? "the war" : t.lossKind == "storm" ? "the great storm" : "the hard years";
                t.memorials.Add(new Memorial { pos = at, year = world.Year, what = what });
                if (t.memorials.Count > 6) t.memorials.RemoveAt(0);
                chronicle.Add(world, EventKind.Tribe, t.townsfolk > 50f
                    ? $"{t.name} has rebuilt after {what}. A stone by the square names the {t.lossDead:N0} who died."
                    : $"{t.name} raised a stone for the ones lost to {what}. The old ones tell the children their names.", null, at);
                foreach (var p in Members(t.id)) if (p.IsAdult) p.Think(world.minute, $"We raised a stone for the ones lost to {what}. We are still here.", "memorial" + world.Year);
                t.lossKind = null;
            }
        }

        /// <summary>A dry summer with little in the store is a hungry one: the band goes further for roots and the
        /// children go thin. After a raid the grown men take turns to keep watch.</summary>
        void DailyHardTimes()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var folk = Members(t.id);
                if (folk.Count == 0) continue;
                if (world.drought && world.Season == Season.Summer && t.hungerYear != world.Year)
                {
                    int food = 0;
                    foreach (var kv in t.store) if (Items.Get(kv.Key).isFood) food += kv.Value;
                    if (food < folk.Count * (HasLaw(t, "share") ? 1 : 2) && folk.Average(p => p.hunger) > 0.45f)
                    {
                        t.hungerYear = world.Year;
                        chronicle.Add(world, EventKind.Nature, t.townsfolk > 200f
                            ? $"Bread is dear in {t.name}. The dry year burned the fields, and the poor go hungry."
                            : $"Hunger in {t.name}: the drought took the berries, and the children are thin.", null, t.home);
                        foreach (var p in folk) if (p.IsAdult) p.Think(world.minute, "Little rain. We walk far for roots, and still the children cry for food.", "hunger" + world.Year);
                    }
                }
                if (Raided(t, 3) && world.minute % 1440 == 0)
                    foreach (var p in folk) if (p.IsAdult && p.sex == Sex.Male && p.AgeYears < 50) { p.Think(world.minute, "I keep watch tonight. They may come back.", "watch" + world.Day); break; }
            }
        }
    }
}
