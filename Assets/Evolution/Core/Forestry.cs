using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Towns eat their woods: timber, firewood and new fields clear a widening ring of stumps round them,
    /// until a later age plants the hills again.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int TreesFelled, TreesPlanted;
        readonly HashSet<int> woodsToldCut = new HashSet<int>(), woodsToldPlanted = new HashSet<int>();

        public float WoodsRadius(Tribe t) => Math.Min(1100f, 180f + (float)Math.Sqrt(Math.Max(0f, t.townsfolk)) * 5f);

        void YearlyForestry()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.townsfolk < 200f) continue;
                bool replant = t.era >= Era.Information || TribeHas(t.id, Idea.SolarPower);
                float R = WoodsRadius(t), R2 = R * R;
                int felled = 0, planted = 0, standing = 0;
                foreach (var n in world.nodes)
                {
                    if (!n.alive || n.kind != NodeKind.Tree || Vec2.SqrDist(n.pos, t.home) > R2) continue;
                    bool stump = n.extra == Item.Log && n.extraAmount <= 0;
                    if (replant)
                    {
                        if (stump && rng.Chance(0.12f)) { n.extraAmount = 3; planted++; }
                    }
                    else if (t.era >= Era.IronAge && !stump)
                    {
                        standing++;
                        // the nearer the town, the more surely it goes
                        float near = 1f - (float)Math.Sqrt(Vec2.SqrDist(n.pos, t.home) / R2);
                        if (rng.Chance(0.05f + near * 0.2f)) { n.extra = Item.Log; n.extraAmount = 0; felled++; }
                    }
                }
                TreesFelled += felled; TreesPlanted += planted;
                if (felled > 20 && woodsToldCut.Add(t.id))
                    chronicle.Add(world, EventKind.Nature, $"The woods round {t.name} are going: timber for houses and ships, firewood for the hearths, and the cleared ground for fields.", null, t.home);
                if (planted > 20 && woodsToldPlanted.Add(t.id))
                    chronicle.Add(world, EventKind.Nature, $"The people of {t.name} are planting trees on the bare hills round the town again.", null, t.home);
            }
        }
    }
}
