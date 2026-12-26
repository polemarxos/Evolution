using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A war seen on the ground: the attackers march from their home to the other's, fight at its edge, and
    /// go home again (the outcome is decided when the war begins; the march shows it).</summary>
    public class Campaign { public int attacker, defender; public long start, arrive, battleEnd, home; public int soldiers; public bool won, siege, fell; public Vec2 from, to; public Era era; }

    public partial class Simulation
    {
        [NonSerialized] public readonly List<Campaign> campaigns = new List<Campaign>();
        [NonSerialized] public int CampaignsMarched;

        /// <summary>Starts the march that shows a raid or a war between two peoples on the same land.</summary>
        void March(Tribe attacker, Tribe defender, bool won, int soldiers)
        {
            if (!OnSameLand(attacker.home, defender.home)) return;
            campaigns.RemoveAll(c => world.minute > c.home);
            float dist = Vec2.Dist(attacker.home, defender.home);
            float speed = attacker.era >= Era.Modern ? 400f : TribeHas(attacker.id, Idea.Riding) ? 140f : 80f;      // metres a minute: on foot, mounted, in lorries
            long march = Math.Max(20L, (long)(dist / speed));
            var dir = (defender.home - attacker.home).Normalized;
            var c = new Campaign
            {
                attacker = attacker.id, defender = defender.id, won = won, era = attacker.era,
                soldiers = Math.Max(4, Math.Min(24, soldiers)),
                from = attacker.home + dir * 40f, to = defender.home - dir * (defender.townsfolk > 200f ? 160f : 40f),
                start = world.minute
            };
            c.arrive = c.start + march; c.battleEnd = c.arrive + 40; c.home = c.battleEnd + march;
            MaybeSiege(c, defender);
            campaigns.Add(c);
            CampaignsMarched++;
            attacker.everAtWar = true; defender.everAtWar = true;
        }

        public Campaign CampaignNear(Vec2 p, float r)
        {
            foreach (var c in campaigns)
            {
                if (world.minute > c.home) continue;
                var at = CampaignPos(c);
                if (Vec2.SqrDist(at, p) < r * r) return c;
            }
            return null;
        }

        /// <summary>Where the head of the column is now, and what it is doing: 0 marching, 1 fighting, 2 going home.</summary>
        public Vec2 CampaignPos(Campaign c) => CampaignPos(c, out _);
        public Vec2 CampaignPos(Campaign c, out int phase)
        {
            long m = world.minute;
            if (m < c.arrive) { phase = 0; return c.from + (c.to - c.from) * ((m - c.start) / (float)Math.Max(1, c.arrive - c.start)); }
            if (m < c.battleEnd) { phase = 1; return c.to; }
            phase = 2; return c.to + (c.from - c.to) * Math.Min(1f, (m - c.battleEnd) / (float)Math.Max(1, c.home - c.battleEnd));
        }

        /// <summary>For the visual test: a campaign right now between two points.</summary>
        public Campaign TestCampaign(Vec2 from, Vec2 to, Era era, int phase)
        {
            var c = new Campaign { attacker = 0, defender = 0, from = from, to = to, era = era, soldiers = 14, won = true };
            long m = world.minute;
            c.start = phase == 0 ? m - 10 : m - 60; c.arrive = phase == 0 ? m + 10 : m - 5; c.battleEnd = c.arrive + 40; c.home = c.battleEnd + 20;
            campaigns.Clear(); campaigns.Add(c);
            return c;
        }

        /// <summary>Herds kept and bred year after year change: smaller, tamer, in more colours.</summary>
        void YearlyBreeding()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var kinds = world.animals.Where(a => a.alive && a.ownerTribe == t.id && a.species != Species.Dog).Select(a => a.species).Distinct().ToList();
                if (kinds.Count == 0) continue;
                t.breedYears++;
                if (t.breedYears == 15)
                    chronicle.Add(world, EventKind.Tribe, $"The herds of {t.name} have been bred for many generations now: tamer and calmer than their wild kin, and no two coats alike.", null, t.home);
                if (t.breedYears == 40 && kinds.Contains(Species.Aurochs))
                    chronicle.Add(world, EventKind.Tribe, $"The cattle of {t.name} are smaller than the wild aurochs now, patched black and white and brown, and give milk all year.", null, t.home);
            }
        }

        /// <summary>How far bred a tame animal looks (0 wild .. 1 long bred), for the view.</summary>
        public float Bred(Animal a) => a.ownerTribe < 0 || a.ownerTribe >= tribes.Count ? 0f : Math.Min(1f, tribes[a.ownerTribe].breedYears / 40f);

        /// <summary>The walls a people builds once it has known war: 0 none, 1 a palisade of stakes, 2 stone walls with towers.</summary>
        public static int TestWalls = -1; public static bool TestCastle;
        public int Walls(Tribe t) => TestWalls >= 0 ? TestWalls : t == null || !t.everAtWar || t.era < Era.NewStoneAge ? 0 : t.era >= Era.IronAge && TribeHas(t.id, Idea.Masonry) ? 2 : 1;
        /// <summary>A castle on the high ground for a kingdom of the iron age to the age of print.</summary>
        public bool Castle(Tribe t) => TestCastle || t != null && t.rule == Rule.Kingdom && t.era >= Era.IronAge && t.era <= Era.MillsAndPrint && TribeHas(t.id, Idea.Masonry);
    }
}
