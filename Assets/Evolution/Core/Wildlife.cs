using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Deer graze and flee; wolves hunt deer and, rarely, a lone human in the dark.</summary>
    public partial class Simulation
    {
        void TickAnimals()
        {
            bool night = world.IsNight;
            int count = world.animals.Count;     // animals born during this tick start moving next tick
            for (int i = 0; i < count; i++)
            {
                var a = world.animals[i];
                if (!a.alive) continue;
                a.ageDays += 1f / World.MinutesPerDay;
                if ((world.minute + a.id) % 10 == 0) AnimalFeelings(a);
                switch (a.species)
                {
                    case Species.Deer: TickDeer(a); break;
                    case Species.Fox: TickFox(a); break;
                    case Species.Wolf: TickWolf(a, night); break;
                    case Species.Dog: TickDog(a); break;
                    default: TickGrazer(a); break;
                }
            }
        }

        /// <summary>
        /// Animals feel too: cold (thin-coated deer suffer more than shaggy aurochs), heat at midday in summer, fear after
        /// a chase, the comfort of the herd (or of their people, for tame ones). Cold herds draw close together and go
        /// down into the trees; hot animals look for shade and water; a contented animal grazes and rests.
        /// </summary>
        void AnimalFeelings(Animal a)
        {
            float t = world.TemperatureAt(a.pos) - (world.raining ? 2f : 0f) - (world.storm ? 3f : 0f);
            float coat = a.species switch { Species.Aurochs => -12f, Species.Wolf => -10f, Species.Alpaca => -14f, Species.Horse => -6f, Species.Fox => -8f, Species.Dog => -4f, _ => -2f };
            bool shelter = world.BiomeAt(a.pos) == Biome.Forest;
            a.cold = MathUtil.Clamp01((coat + 8f - t - (shelter ? 3f : 0f)) / 12f);
            bool sun = !world.raining && world.HourOfDay > 11 && world.HourOfDay < 16;
            a.heat = MathUtil.Clamp01((t + (sun && !shelter ? 6f : 0f) - (a.species == Species.Alpaca || a.species == Species.Aurochs ? 22f : 25f)) / 10f);
            a.fear = world.minute < a.fleeUntil ? 1f : Math.Max(0f, a.fear - 0.2f);
            Vec2 centre = a.ownerTribe >= 0 && a.ownerTribe < tribes.Count ? tribes[a.ownerTribe].home : HerdCenter(a.herd, a.pos);
            float apart = Vec2.Dist(centre, a.pos);
            a.bond = MathUtil.Clamp01(1f - apart / 120f) * (a.species == Species.Fox ? 0.3f : 1f);
            a.calm = MathUtil.Clamp01(1f - Math.Max(Math.Max(a.cold, a.heat), Math.Max(a.fear, a.hunger)) * 0.9f + a.bond * 0.2f - 0.1f);
            a.mood = a.fear > 0.5f ? "afraid" : a.cold > 0.5f ? "cold" : a.heat > 0.5f ? "hot" : a.hunger > 0.6f ? "hungry" : a.calm > 0.6f ? "content" : "restless";
            if (world.minute < a.fleeUntil || a.species == Species.Dog) return;
            if (a.cold > 0.5f && (world.minute + a.id) % 60 == 0)
            {
                // huddle: the whole herd draws in close, under the trees if there are any near
                Vec2 into = centre + rng.InCircle(8f);
                foreach (var n in world.NodesNear(a.pos, 250)) if (n.kind == NodeKind.Tree) { into = Vec2.MoveTowards(into, n.pos, 40f); break; }
                if (world.IsWalkable(into)) a.target = into;
            }
            else if (a.heat > 0.5f && (world.minute + a.id) % 60 == 0)
            {
                ResourceNode best = null;
                foreach (var n in world.NodesNear(a.pos, 400)) if (n.kind == NodeKind.Tree || n.kind == NodeKind.Pond) { best = n; if (n.kind == NodeKind.Pond) break; }
                if (best != null && world.IsWalkable(best.pos)) a.target = best.pos + rng.InCircle(5f);
            }
        }

        readonly Dictionary<int, (float x, float y, int n)> herdSums = new Dictionary<int, (float, float, int)>();
        long herdSumMinute = -1;

        /// <summary>Middle of a herd, recomputed every half hour for all herds at once (one pass instead of one per animal).</summary>
        Vec2 HerdCenter(int herd, Vec2 fallback)
        {
            if (herdSumMinute < 0 || world.minute - herdSumMinute >= 30)
            {
                herdSumMinute = world.minute;
                herdSums.Clear();
                foreach (var o in world.animals)
                {
                    if (!o.alive) continue;
                    herdSums.TryGetValue(o.herd, out var s);
                    herdSums[o.herd] = (s.x + o.pos.x, s.y + o.pos.y, s.n + 1);
                }
            }
            return herdSums.TryGetValue(herd, out var h) && h.n > 0 ? new Vec2(h.x / h.n, h.y / h.n) : fallback;
        }

        void TickDeer(Animal d)
        {
            float speed = 25f;
            // Flee from people walking close (unless very still).
            if (world.minute % 3 == 0)
                foreach (var p in people)
                {
                    if (!p.alive || p.Stage == LifeStage.Baby) continue;
                    float dist2 = Vec2.SqrDist(p.pos, d.pos);
                    bool stalking = p.action.kind == ActionKind.Hunt;
                    if (dist2 < (stalking ? 14 * 14 : 35 * 35))
                    {
                        Vec2 away = (d.pos - p.pos).Normalized;
                        d.target = d.pos + away * 150;
                        d.fleeUntil = (int)world.minute + 10;
                        break;
                    }
                }
            if (world.minute < d.fleeUntil) speed = 110f;
            else if (Vec2.SqrDist(d.pos, d.target) < 9 || world.minute % 240 == d.id % 240)
            {
                // Graze near the herd.
                Vec2 center = d.pos;
                center = HerdCenter(d.herd, d.pos);
                Vec2 t = center + rng.InCircle(60);
                if (rng.Chance(0.05f)) t = center + rng.InCircle(400);
                if (world.IsWalkable(t)) d.target = t;
            }
            Vec2 next = Vec2.MoveTowards(d.pos, d.target, speed * (world.minute < d.fleeUntil ? 1f : 0.3f));
            if (world.IsWalkable(next)) d.pos = next; else d.target = d.pos + rng.InCircle(50);
        }

        /// <summary>Foxes roam alone, nose around for mice and carrion, and slip away from people and wolves.</summary>
        void TickFox(Animal f)
        {
            float speed = 18f;
            if (world.minute % 4 == 0)
                foreach (var p in people)
                    if (p.alive && Vec2.SqrDist(p.pos, f.pos) < 40 * 40)
                    {
                        f.target = f.pos + (f.pos - p.pos).Normalized * 120; f.fleeUntil = (int)world.minute + 8; break;
                    }
            if (world.minute < f.fleeUntil) speed = 90f;
            else if (Vec2.SqrDist(f.pos, f.target) < 9 || world.minute % 180 == f.id % 180)
            {
                // Sniff toward a carcass if there is one nearby, otherwise wander.
                ResourceNode carcass = null;
                foreach (var n in world.NodesNear(f.pos, 300)) if (n.kind == NodeKind.Carcass && n.Has) { carcass = n; break; }
                Vec2 t = carcass != null ? carcass.pos + rng.InCircle(3) : f.pos + rng.InCircle(150);
                if (world.IsWalkable(t)) f.target = t;
            }
            Vec2 next = Vec2.MoveTowards(f.pos, f.target, world.minute < f.fleeUntil ? speed : speed * 0.4f);
            if (world.IsWalkable(next)) f.pos = next; else f.target = f.pos + rng.InCircle(40);
        }

        void TickWolf(Animal w, bool night)
        {
            w.hunger = Math.Min(1f, w.hunger + 1f / (3 * World.MinutesPerDay));
            float speed = 30f;
            bool hunting = w.hunger > 0.5f && (night || world.HourOfDay < 7 || world.HourOfDay > 18);

            if (hunting && world.minute % 5 == 0)
            {
                // Avoid fires and groups of people.
                var fire = world.NearestFire(w.pos, 40);
                if (fire != null) { w.target = w.pos + (w.pos - fire.pos).Normalized * 120; }
                else
                {
                    // A lone person in the dark, far from home, without fire.
                    Person prey = null;
                    foreach (var p in people)
                    {
                        if (!p.alive || Vec2.SqrDist(p.pos, w.pos) > 120 * 120) continue;
                        if (p.Count(Item.Torch) > 0 || AtHome(p, 120)) continue;
                        int company = people.Count(o => o.alive && o != p && o.IsAdult && Vec2.SqrDist(o.pos, p.pos) < 30 * 30);
                        if (company >= 1) continue;
                        prey = p; break;
                    }
                    if (prey != null && w.hunger > 0.8f) w.target = prey.pos;
                    else
                    {
                        Animal best = null; float bd = 600 * 600;
                        foreach (var d in world.animals) if (d.alive && (d.species == Species.Deer || d.species == Species.Alpaca) && (d.ownerTribe < 0 || rng.Chance(0.3f))) { float dd = Vec2.SqrDist(d.pos, w.pos); if (dd < bd) { bd = dd; best = d; } }
                        if (best != null) w.target = best.pos;
                    }
                }
            }
            else if (Vec2.SqrDist(w.pos, w.target) < 16 || world.minute % 300 == w.id % 300)
            {
                Vec2 t = w.pos + rng.InCircle(300);
                if (world.IsWalkable(t)) w.target = t;
            }

            Vec2 next = Vec2.MoveTowards(w.pos, w.target, (hunting ? 60f : speed));
            if (world.IsWalkable(next)) w.pos = next; else w.target = w.pos + rng.InCircle(60);

            if (!hunting || world.minute % 5 != 0) return;

            // Catch deer
            foreach (var d in world.animals)
            {
                if (!d.alive || (d.species != Species.Deer && d.species != Species.Alpaca) || Vec2.SqrDist(d.pos, w.pos) > 6 * 6) continue;
                // When prey is scarce the last animals are the wariest; wolves mostly fail and go hungry.
                int prey = 0; foreach (var o in world.animals) if (o.alive && o.species == d.species && o.ownerTribe < 0) prey++;
                if (rng.Chance(d.ownerTribe >= 0 ? 0.25f : 0.25f * Math.Min(1f, prey / 30f)))
                {
                    d.alive = false;
                    var carcass = world.AddNode(NodeKind.Carcass, Item.RawMeat, d.pos, 10, 0, Item.Hide, 1);
                    carcass.expiresDay = world.Day + 3;
                    foreach (var pack in world.animals) if (pack.alive && pack.herd == w.herd) pack.hunger = 0f;
                }
                return;
            }

            // Attack a person
            foreach (var p in people)
            {
                if (!p.alive || Vec2.SqrDist(p.pos, w.pos) > 4 * 4 || w.hunger < 0.9f) continue;
                // Wolves rarely risk a human: only a lone one, far from home, in the dark, without fire.
                if (!world.IsDark || AtHome(p, 200) || p.Count(Item.Torch) > 0) continue;
                if (world.animals.Any(d => d.alive && d.species == Species.Dog && Vec2.SqrDist(d.pos, p.pos) < 25 * 25)) continue;   // dogs keep wolves away
                if (people.Any(o => o.alive && o != p && o.AgeYears >= 12 && Vec2.SqrDist(o.pos, p.pos) < 30 * 30)) continue;
                if (!rng.Chance(0.01f)) continue;
                bool armed = p.Count(Item.Spear) > 0 || p.Count(Item.CopperKnife) > 0;
                if (armed && rng.Chance(0.3f + p.genes.strength * 0.3f + p.Skill(Idea.Hunting) * 0.2f))
                {
                    w.alive = false;
                    var carcass = world.AddNode(NodeKind.Carcass, Item.RawMeat, w.pos, 6, 0, Item.Hide, 1);
                    carcass.expiresDay = world.Day + 3;
                    p.knownNodes.Add(carcass.id);
                    chronicle.Add(world, EventKind.Danger, $"{p.name} fought off a wolf and killed it with a spear.", p);
                    p.Think(world.minute, "The grey hunter jumped at me... my spear was faster.", "killwolf");
                    p.Log("killed a wolf that attacked");
                }
                else
                {
                    float wound = rng.Range(0.15f, 0.55f) * (1.2f - p.genes.strength * 0.4f);
                    p.injury = Math.Min(1f, p.injury + wound);
                    p.health -= wound * 0.4f;
                    p.fear = 1f; p.React("fear");
                    p.Think(world.minute, "Teeth! Blood! Run!", "wolfbite");
                    p.Log("was attacked by a wolf");
                    chronicle.Add(world, EventKind.Danger, $"{p.name} was attacked by a wolf in the dark.", p);
                    w.hunger = 0.3f;
                    w.target = w.pos + rng.InCircle(200);
                    if (p.health <= 0) Die(p, "a wolf attack");
                }
                return;
            }
        }
    }
}
