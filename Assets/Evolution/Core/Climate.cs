using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Cold years, droughts, floods, sickness and the mountain that wakes up.</summary>
    public partial class Simulation
    {
        readonly HashSet<int> feverCrossed = new HashSet<int>();

        bool epidemic;
        int epidemicUntil; [NonSerialized] int epidemicDead;
        public bool Epidemic => epidemic;

        void YearlyClimate()
        {
            // Some years are colder or warmer; a few are brutally cold.
            float r = rng.Gaussian();
            world.yearTempOffset = r * 1.4f;
            if (rng.Chance(0.06f)) { world.yearTempOffset -= 6f; chronicle.Add(world, EventKind.Nature, "A bitter cold year begins. The winter will be long and hard."); }
            world.drought = rng.Chance(0.08f * (1f + Math.Max(0f, world.Warming) * 0.4f));     // a warmer world dries out more often
            if (world.drought) chronicle.Add(world, EventKind.Nature, "Little rain this year. The berries will be few and the ponds low.");
        }

        void DailyDisasters()
        {
            // Floods after very long rain
            if (world.raining && world.rainHours > 12 && rng.Chance(0.04f))
            {
                int drowned = 0, fields = 0;
                foreach (var n in world.nodes) if (n.alive && (n.kind == NodeKind.Field || n.kind == NodeKind.GrainPatch) && world.HeightAt(n.pos) < World.SeaLevel + 25) { n.amount *= 0.3f; drowned++; if (n.kind == NodeKind.Field) fields++; }
                if (fields > 0) chronicle.Add(world, EventKind.Nature, "Days of rain flooded the low ground. Fields were washed away.");
                else if (drowned > 0 && rng.Chance(0.3f)) chronicle.Add(world, EventKind.Nature, "Days of rain flooded the low ground and flattened the wild grain.");
            }
            // Drought withers berries
            if (world.drought && world.Season == Season.Summer)
                foreach (var n in world.nodes) if (n.alive && (n.kind == NodeKind.BerryBush || n.kind == NodeKind.GrainPatch)) n.amount *= 0.97f;

            // Epidemics: crowded bands and herds bring sickness
            if (!epidemic)
            {
                int pop = Population;
                bool herds = world.animals.Any(a => a.alive && a.ownerTribe >= 0 && a.species != Species.Dog);
                float chance = pop < 15 ? 0.00005f : 0.0002f * (pop / 30f) * (herds ? 1.8f : 1f);
                if (rng.Chance(chance))
                {
                    epidemic = true; epidemicUntil = world.Day + rng.Range(20, 60);
                    var first = people.Where(p => p.alive).OrderBy(_ => rng.Value()).FirstOrDefault();
                    if (first != null) { first.sickness = 0.6f; first.contagious = true; chronicle.Add(world, EventKind.Danger, $"A coughing fever has begun with {first.name}. It passes from person to person.", first); }
                }
            }
            else if (world.Day > epidemicUntil)
            {
                epidemic = false; feverCrossed.Clear();
                foreach (var p in alivePeople) { if (p.alive && p.contagious) p.immunity = Math.Max(p.immunity, 0.8f); p.contagious = false; }
                chronicle.Add(world, EventKind.Info, epidemicDead > 0 ? $"The fever has passed. {epidemicDead} died of it." : "The fever has passed. No one died of it.");
                AfterFever();
                epidemicDead = 0;
            }
            if (epidemic)
                foreach (var p in alivePeople)
                {
                    if (!p.alive || !p.contagious) continue;
                    // it passes to anyone close by, of any band: met on the trail, at a trade, in a raid
                    foreach (var o in alivePeople)
                    {
                        if (!o.alive || o == p || o.contagious || Vec2.SqrDist(o.pos, p.pos) >= 400) continue;
                        float guard = 1f - o.immunity * 0.9f;
                        if (o.tribe != p.tribe) guard *= 0.5f;        // strangers keep a little more apart
                        if (!rng.Chance(0.15f * DiseaseFactor(o.tribe) * (1.3f - o.genes.resilience * 0.6f) * guard)) continue;
                        o.sickness = Math.Min(1f, o.sickness + 0.5f); o.contagious = true;
                        o.Think(world.minute, "Hot and cold at once. My chest burns when I cough.", "fever");
                        if (o.tribe != p.tribe && !feverCrossed.Contains(o.tribe))
                        {
                            feverCrossed.Add(o.tribe);
                            chronicle.Add(world, EventKind.Danger, $"The fever crossed to {TribeOf(o).name} from {TribeOf(p).name}.", o, o.pos);
                        }
                    }
                    if (p.sickness < 0.05f)
                    {
                        p.contagious = false;
                        p.immunity = 1f;      // lived through it: protected for years
                    }
                }

            MaybeScheduleQuake();
            MaybeSkyWonders();
            // The volcano: the highest peak sometimes wakes
            if (world.volcanoDay < 0 && rng.Chance(0.00003f))
            {
                world.volcanoDay = world.Day;
                world.ash = 1f;
                world.yearTempOffset -= 3f;
                for (int i = 0; i < 6; i++) world.StartFire(FireKind.Wild, world.volcano + rng.InCircle(400), rng.Range(600f, 2000f), -1);
                chronicle.Add(world, EventKind.Nature, "The mountain roared and spat fire and smoke. Ash darkens the sky; the summer will be cold.", null, world.volcano);
                foreach (var p in alivePeople) if (p.alive) { p.fear = Math.Max(p.fear, 0.7f); p.Think(world.minute, "The mountain is angry! The sky is black at midday.", "volcano"); }
            }
            if (world.volcanoDay >= 0 && world.Day - world.volcanoDay > 120) world.volcanoDay = -1;
        }
    }
}
