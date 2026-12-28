using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>People who move: families leaving a small town for a bigger one with work, and a lonely young
    /// grown-up who goes to live with a friendly neighbouring band.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int Movers;

        void YearlyMigration()
        {
            var live = tribes.Where(t => !t.extinct).ToList();
            if (live.Count < 2) return;
            // towns: work draws people from the smaller to the bigger
            foreach (var a in live.OrderBy(_ => rng.Value()))
            {
                if (a.townsfolk < 200f || !rng.Chance(0.2f)) continue;
                var b = live.Where(o => o != a && o.townsfolk > a.townsfolk * 1.6f && Attitude(a.id, b: o.id) > 0.2f && (OnSameLand(a.home, o.home) || TribeHas(a.id, Idea.Sail)))
                            .OrderByDescending(o => o.townsfolk).FirstOrDefault();
                if (b == null) continue;
                float n = a.townsfolk * rng.Range(0.01f, 0.035f);
                a.townsfolk -= n; b.townsfolk += n;
                Movers += (int)n; Arrived(a, b, (int)n);
                chronicle.Add(world, EventKind.Tribe, $"About {(int)n:N0} people left {a.name} for {b.name}, looking for work.", null, b.home);
                break;      // one such move a year
            }
            // bands: a lonely young grown-up goes to live with friendly neighbours
            foreach (var a in live)
            {
                if (a.townsfolk >= 50f || !rng.Chance(0.25f)) continue;
                var folk = Members(a.id);
                if (folk.Count < 7) continue;
                var mover = folk.Where(p => p.IsAdult && p.AgeYears < 32f && p.partnerId < 0 && p.loneliness > 0.5f && p.id != a.leaderId && p.courting < 0)
                                .OrderByDescending(p => p.loneliness).FirstOrDefault();
                if (mover == null) continue;
                var b = live.Where(o => o != a && Attitude(a.id, o.id) > 0.3f && OnSameLand(a.home, o.home) && Members(o.id).Count >= 4 && Vec2.Dist(a.home, o.home) < 4000f)
                            .OrderBy(o => Vec2.Dist(a.home, o.home)).FirstOrDefault();
                if (b == null) continue;
                mover.tribe = b.id;
                mover.loneliness *= 0.5f;
                Movers++;
                mover.Think(world.minute, $"There is nothing for me here. I will go and live with {b.name}.", "moved" + b.id);
                foreach (var p in folk) if (p != mover && p.Affinity(mover.id) > 0.4f) p.Think(world.minute, $"{mover.name} has gone to live with {b.name}. I will miss them.", "missed" + mover.id);
                chronicle.Add(world, EventKind.Tribe, $"{mover.name} left {a.name} to live with {b.name}.", mover, b.home);
                RefreshTribeKnowledge(b.id);
                break;
            }
        }
    }
}
