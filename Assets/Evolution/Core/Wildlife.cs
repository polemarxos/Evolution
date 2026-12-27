using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Deer graze and flee; wolves hunt deer and, rarely, a lone human in the dark.</summary>
    public partial class Simulation
    {
        /// <summary>Where the player's camera is looking (set by the game each frame; null when headless).</summary>
        public static Vec2? WatchPoint;
        float stepMul = 1f;
        public static bool AnimalLod = true;

        bool NobodyNear(Vec2 at, float r)
        {
            float r2 = r * r;
            if (WatchPoint.HasValue && Vec2.SqrDist(WatchPoint.Value, at) < r2) return false;
            foreach (var p in alivePeople) if (Vec2.SqrDist(p.pos, at) < r2) return false;
            return true;
        }

        public static readonly long[] ProfA = new long[11]; public static readonly long[] CountA = new long[11];
        const int FarStep = 5, FarStep2 = 10; public static long FarTicks, NearTicks, Lod2Minutes;
        void TickAnimals()
        {
            // only once a band has grown past the iron age: the small early bands live off the wild herds and are
            // touchy about how they move (in tests the coarse steps cost the first bands a person or two)
            bool lod = false;
            bool lod2 = false;      // round eight: once a people works with engines, the unseen wild herds take ten-minute steps
            if (AnimalLod) foreach (var t in tribes) if (!t.extinct && t.era >= Era.IronAge) { lod = true; if (t.era >= Era.Industry) lod2 = true; }
            if (lod2) Lod2Minutes++; int farStep = lod2 ? FarStep2 : FarStep; float nearR = lod2 ? 550f : 700f;
            bool night = world.IsNight;
            wolvesNow.Clear(); foreach (var w0 in world.animals) if (w0.alive && w0.species == Species.Wolf) wolvesNow.Add(w0);
            int count = world.animals.Count;     // animals born during this tick start moving next tick
            for (int i = 0; i < count; i++)
            {
                var a = world.animals[i];
                if (!a.alive) continue;
                a.ageDays += 1f / World.MinutesPerDay;
                // Wild animals far from everyone (people and the watching camera) move in three-minute steps: a late
                // game has hundreds of animals and ticking each every minute was over half of the simulation's time.
                // (checked on every step it takes, so someone walking up finds it back at full pace within three minutes)
                // (five-minute steps far away since round three: big late worlds spent most of their time on unseen herds)
                if ((a.far && (world.minute + a.id) % farStep == 0) || (world.minute + a.id) % 10 == 0) a.far = lod && a.ownerTribe < 0 && world.minute >= a.fleeUntil && NobodyNear(a.pos, nearR);
                if (a.far && (world.minute + a.id) % farStep != 0) continue;
                stepMul = a.far ? farStep : 1f; if (a.far) FarTicks++; else NearTicks++;
                long pt = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                if ((world.minute + a.id) % (a.far ? (lod2 ? 120 : 60) : 10) == 0) AnimalFeelings(a);      // far off and unseen: once an hour (two in late worlds)
                if (Profiling) { long n1 = System.Diagnostics.Stopwatch.GetTimestamp(); ProfA[10] += n1 - pt; pt = n1; }
                switch (a.species)
                {
                    case Species.Deer: TickDeer(a); break;
                    case Species.Fox: TickFox(a); break;
                    case Species.Wolf: TickWolf(a, night); break;
                    case Species.Dog: TickDog(a); break;
                    case Species.Bear: TickBear(a); break;
                    default: TickGrazer(a); break;
                }
                if (Profiling) { ProfA[(int)a.species] += System.Diagnostics.Stopwatch.GetTimestamp() - pt; CountA[(int)a.species]++; }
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
            float coat = a.species switch { Species.Bear => -16f, Species.Goat => -12f, Species.Boar => -8f, Species.Aurochs => -12f, Species.Wolf => -10f, Species.Alpaca => -14f, Species.Horse => -6f, Species.Fox => -8f, Species.Dog => -4f, _ => -2f };
            bool shelter = world.BiomeAt(a.pos) == Biome.Forest;
            a.cold = MathUtil.Clamp01((coat + 8f - t - (shelter ? 3f : 0f)) / 12f);
            bool sun = !world.raining && world.HourOfDay > 11 && world.HourOfDay < 16;
            a.heat = MathUtil.Clamp01((t + (sun && !shelter ? 6f : 0f) - (a.species == Species.Alpaca || a.species == Species.Aurochs ? 22f : 25f)) / 10f);
            a.fear = world.minute < a.fleeUntil ? 1f : Math.Max(0f, a.fear - 0.2f);
            Vec2 centre = a.ownerTribe >= 0 && a.ownerTribe < tribes.Count ? tribes[a.ownerTribe].home : HerdCenter(a.herd, a.pos);
            float apart = Vec2.Dist(centre, a.pos);
            a.bond = MathUtil.Clamp01(1f - apart / 120f) * (a.species == Species.Fox ? 0.3f : 1f);
            a.calm = MathUtil.Clamp01(1f - Math.Max(Math.Max(a.cold, a.heat), Math.Max(a.fear, a.hunger)) * 0.9f + a.bond * 0.2f - 0.1f);
            bool wasSheltering = a.mood == "huddled";
            a.mood = a.fear > 0.5f ? "afraid" : a.cold > 0.5f ? "cold" : a.heat > 0.5f ? "hot" : a.hunger > 0.6f ? "hungry" : a.calm > 0.6f ? "content" : "restless";
            if (wasSheltering && world.storm && a.fear < 0.5f) a.mood = "huddled";
            if (world.minute < a.fleeUntil || a.species == Species.Dog || a.far) return;      // (far off nobody sees where it shelters)
            if (world.storm && a.ownerTribe < 0 && a.species != Species.Wolf && a.species != Species.Bear && a.species != Species.Fox && (world.minute + a.id) % 30 == 0)
            {
                // a storm: the herd goes in under the nearest trees and stands it out there
                ResourceNode tree = null; float bd = 220f * 220f;
                foreach (var n in world.NodesNear(a.pos, 220)) if (n.alive && n.kind == NodeKind.Tree) { float d = Vec2.SqrDist(n.pos, a.pos); if (d < bd) { bd = d; tree = n; } }
                if (tree != null) { Vec2 into = tree.pos + rng.InCircle(4f); if (world.IsWalkable(into)) { a.target = into; a.mood = "huddled"; } }
            }
            else if (a.cold > 0.5f && (world.minute + a.id) % 60 == 0)
            {
                // huddle: the whole herd draws in close, under the trees if there are any near
                Vec2 into = centre + rng.InCircle(8f);
                foreach (var n in world.NodesNear(a.pos, 250)) if (n.kind == NodeKind.Tree) { into = Vec2.MoveTowards(into, n.pos, 40f); break; }
                if (world.IsWalkable(into)) a.target = into;
            }
            else if (a.heat > 0.5f && (world.minute + a.id) % 60 == 0)
            {
                ResourceNode best = null;
                foreach (var n in world.NodesNear(a.pos, 400)) if (n.kind == NodeKind.Tree || n.kind == NodeKind.Pond) { best = n; break; }
                if (best != null && world.IsWalkable(best.pos)) a.target = best.pos + rng.InCircle(5f);
            }
        }

        bool Sheltering(Animal a) => world.storm && a.mood == "huddled";

        /// <summary>A young animal keeps close to a grown one of its herd (its mother, as far as we can tell).</summary>
        Vec2 YoungFollow(Animal a, Vec2 t)
        {
            if (a.ageDays > 300) return t;
            // the adult to follow is looked for once an hour, not every time the young one picks a new spot
            Animal mother = a.followCache;
            if (mother == null || !mother.alive || world.minute - a.followMinute > 60)
            {
                mother = null; float bd = 200f * 200f;
                foreach (var o in world.animals)
                    if (o != a && o.alive && o.herd == a.herd && o.species == a.species && o.ageDays > 700) { float d = Vec2.SqrDist(o.pos, a.pos); if (d < bd) { bd = d; mother = o; } }
                a.followCache = mother; a.followMinute = world.minute;
            }
            if (mother != null && Vec2.SqrDist(mother.pos, a.pos) > 200f * 200f) mother = null;
            return mother != null ? mother.target + rng.InCircle(2.2f) : t;      // at her side
        }

        readonly Dictionary<int, (ResourceNode node, long minute)> drinkSpots = new Dictionary<int, (ResourceNode, long)>();
        /// <summary>At dawn and at dusk the herd goes down to drink.</summary>
        Vec2 MaybeDrink(Animal a, Vec2 t)
        {
            float h = world.HourOfDay;
            if (!((h > 5.5f && h < 7.5f) || (h > 18f && h < 20f)) || !rng.Chance(0.5f)) return t;
            // one watering place per herd, looked up once in a while
            if (!drinkSpots.TryGetValue(a.herd, out var ds) || world.minute - ds.minute > 120 || (ds.node != null && Vec2.SqrDist(ds.node.pos, a.pos) > 450f * 450f))
            {
                ds = (world.NearestNode(a.pos, 400f, n => (n.kind == NodeKind.Pond || n.kind == NodeKind.Spring) && n.IsWater), world.minute);
                drinkSpots[a.herd] = ds;
            }
            return ds.node != null ? ds.node.pos + rng.InCircle(3f) : t;
        }

        readonly List<ResourceNode> carcassCache = new List<ResourceNode>();
        long carcassMinute = -1;
        /// <summary>The carcasses lying about, gathered once every half hour instead of searched for by every fox.</summary>
        List<ResourceNode> Carcasses()
        {
            if (carcassMinute < 0 || world.minute - carcassMinute >= 30)
            {
                carcassMinute = world.minute; carcassCache.Clear();
                foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Carcass) carcassCache.Add(n);
            }
            return carcassCache;
        }

        readonly Dictionary<int, (int key, Vec2 spot)> pastures = new Dictionary<int, (int, Vec2)>();

        /// <summary>Where a wild herd wants to be this season: open grass high in the hills in spring and summer, sheltered
        /// woods low down near water in autumn and winter, always well away from people's camps.</summary>
        Vec2 SeasonPasture(int herd, Vec2 centre)
        {
            int key = world.Year * 4 + (int)world.Season;
            if (pastures.TryGetValue(herd, out var pv) && pv.key == key) return pv.spot;
            var r = new Rng(world.seed * 7919 + herd * 104729 + key);
            bool warm = world.Season == Season.Spring || world.Season == Season.Summer;
            Vec2 best = centre; float bestScore = float.MinValue;
            for (int i = 0; i < 48; i++)
            {
                Vec2 q = centre + r.InCircle(900f);
                if (!world.IsWalkable(q)) continue;
                var b = world.BiomeAt(q); float h = world.HeightAt(q);
                float score = warm
                    ? (b == Biome.Grassland || b == Biome.Hills ? 2f : 0f) + h * 0.02f
                    : (b == Biome.Forest ? 2f : 0f) - h * 0.02f;
                foreach (var t in tribes) { if (t.extinct) continue; float d = Vec2.Dist(t.home, q); if (d < 250f) score -= (250f - d) / 100f; }
                score -= Vec2.Dist(q, centre) / 1500f;      // no further than it must
                if (score > bestScore) { bestScore = score; best = q; }
            }
            pastures[herd] = (key, best);
            return best;
        }

        /// <summary>Next grazing spot for a wild herd animal: near the herd, the herd drifting towards its season's pasture,
        /// and never into a camp (smoke, dogs and spears).</summary>
        Vec2 WildGrazeTarget(Animal a, float radius)
        {
            Vec2 centre = HerdCenter(a.herd, a.pos);
            Vec2 pasture = SeasonPasture(a.herd, centre);
            centre = Vec2.MoveTowards(centre, pasture, 45f);
            Vec2 t = centre + rng.InCircle(radius);
            foreach (var tr in tribes)
            {
                if (tr.extinct) continue;
                float d = Vec2.Dist(t, tr.home), keep = 70f;
                if (d < keep) t = tr.home + (d > 0.1f ? (t - tr.home) * (1f / d) : new Vec2(1, 0)) * keep;
            }
            foreach (var f in world.fires) if (f.alive && Vec2.SqrDist(f.pos, t) < 50f * 50f) t = f.pos + (t - f.pos).Normalized * 50f;
            return t;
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

        [NonSerialized] readonly List<Animal> wolvesNow = new List<Animal>();

        /// <summary>A wild grazer that sees wolves close, or a wolf on its final rush, bolts and takes the herd with it.</summary>
        bool FleeWolves(Animal a)
        {
            if (a.ownerTribe >= 0 || world.minute < a.fleeUntil) return false;
            foreach (var w in wolvesNow)
            {
                float d2 = Vec2.SqrDist(w.pos, a.pos);
                bool rushing = w.prey != null && !w.stalking && w.hunger > 0.5f;
                if (d2 < (rushing ? 75f * 75f : 30f * 30f)) { Bolt(a, a.pos - w.pos); return true; }
            }
            return false;
        }

        /// <summary>Bolting: away from the danger, and the alarm runs through the herd: those near go the same way.</summary>
        void Bolt(Animal a, Vec2 away, bool spread = true)
        {
            var dir = away.Normalized; if (dir.x == 0 && dir.y == 0) dir = new Vec2(1, 0);
            a.target = a.pos + dir * 160; a.fleeUntil = (int)world.minute + 10; a.boltedAt = (int)world.minute;
            if (!spread) return;
            foreach (var o in world.animals)
            {
                if (o == a || !o.alive || o.herd != a.herd || o.species != a.species || world.minute < o.fleeUntil || Vec2.SqrDist(o.pos, a.pos) > 70f * 70f) continue;
                var d2 = (dir + rng.InCircle(0.35f)).Normalized;
                o.target = o.pos + d2 * 150; o.fleeUntil = (int)world.minute + 9 + rng.Range(0, 4); o.boltedAt = (int)world.minute + 1;
            }
        }

        void TickDeer(Animal d)
        {
            float speed = 25f;
            // Flee from people walking close (unless very still).
            if (world.minute % 3 == 0)
                foreach (var p in alivePeople)
                {
                    if (!p.alive || p.Stage == LifeStage.Baby) continue;
                    float dist2 = Vec2.SqrDist(p.pos, d.pos);
                    bool stalking = p.action.kind == ActionKind.Hunt;
                    if (dist2 < (stalking ? 14 * 14 : 35 * 35))
                    {
                        // a careless walker startles the whole herd; a hunter creeping up only the one that sees him
                        if (world.minute >= d.fleeUntil) Bolt(d, d.pos - p.pos, !stalking);
                        else { d.target = d.pos + (d.pos - p.pos).Normalized * 150; d.fleeUntil = (int)world.minute + 10; }
                        break;
                    }
                }
            if (world.minute % 2 == 0) FleeWolves(d);
            if (world.minute < d.fleeUntil) speed = 110f;
            else if (Sheltering(d)) { }      // stays in under the trees till the storm passes
            else if (Vec2.SqrDist(d.pos, d.target) < 9 || world.minute % 240 == d.id % 240 || (d.ownerTribe >= 0 && (world.minute % 1440 == 390 + d.id % 20 || world.minute % 1440 == 1170 + d.id % 20)))
            {
                // Graze near the herd; a tame herd goes out to its pasture in the morning and comes back to the pen at dusk
                Vec2 t = d.ownerTribe >= 0 ? TameGrazeTarget(d) : WildGrazeTarget(d, 60f);
                t = YoungFollow(d, t);
                t = MaybeDrink(d, t);
                if (world.IsWalkable(t)) d.target = t;
            }
            Vec2 next = Vec2.MoveTowards(d.pos, d.target, stepMul * speed * (world.minute < d.fleeUntil ? 1f : 0.3f));
            if (world.IsWalkable(next)) d.pos = next; else d.target = d.pos + rng.InCircle(50);
        }

        [NonSerialized] readonly Dictionary<int, Vec2> tamePastures = new Dictionary<int, Vec2>();

        /// <summary>Where a tribe's herd grazes by day: open grass 110-260 m from home, on the same land.</summary>
        public Vec2 PastureOf(Tribe t)
        {
            if (tamePastures.TryGetValue(t.id, out var v) && Vec2.SqrDist(v, t.home) < 400f * 400f) return v;
            Vec2 best = t.home + new Vec2(40, 25); float bs = -1f;
            var r = new Rng(t.id * 7919 + 13);
            for (int i = 0; i < 40; i++)
            {
                float a = r.Value() * 6.283f, dd = 110f + r.Value() * 150f;
                var q = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * dd;
                if (!world.IsWalkable(q) || !OnSameLand(q, t.home)) continue;
                var b = world.BiomeAt(q);
                float sc = b == Biome.Grassland ? 2f : b == Biome.Hills ? 1.2f : b == Biome.Forest ? 0.3f : 0f;
                if (sc <= 0f) continue;
                foreach (var n in world.NodesNear(q, 40f)) if (n.alive && n.kind == NodeKind.Field) { sc *= 0.2f; break; }      // not in the crops
                sc += r.Value() * 0.3f;
                if (sc > bs) { bs = sc; best = q; }
            }
            tamePastures[t.id] = best;
            return best;
        }

        public Vec2 PenOf(Tribe t) => t.home + new Vec2(40, 25);

        /// <summary>Out to the pasture from early morning until dusk in the warm months; in the pen at night, in winter
        /// and in storms.</summary>
        Vec2 TameGrazeTarget(Animal d)
        {
            if (d.ownerTribe >= tribes.Count) return HerdCenter(d.herd, d.pos) + rng.InCircle(60);
            var t = tribes[d.ownerTribe];
            float h = world.HourOfDay;
            bool outside = h >= 6.5f && h < 19.5f && world.Season != Season.Winter && !world.storm && !InTown(t);
            if (outside) return PastureOf(t) + rng.InCircle(35f);
            return PenOf(t) + rng.InCircle(9f);
        }

        /// <summary>The child (8-15) who takes the herd out, if the band has one.</summary>
        public Person HerderOf(int tribe)
        {
            Person best = null;
            foreach (var p in alivePeople)
                if (p.alive && p.tribe == tribe && p.AgeYears >= 8f && p.AgeYears < 16f && (best == null || p.ageDays > best.ageDays)) best = p;
            return best;
        }

        /// <summary>Foxes roam alone, nose around for mice and carrion, and slip away from people and wolves.</summary>
        void TickFox(Animal f)
        {
            float speed = 18f;
            if (world.minute % 4 == 0)
                foreach (var p in alivePeople)
                    if (p.alive && Vec2.SqrDist(p.pos, f.pos) < 40 * 40)
                    {
                        f.target = f.pos + (f.pos - p.pos).Normalized * 120; f.fleeUntil = (int)world.minute + 8; break;
                    }
            if (world.minute < f.fleeUntil) speed = 90f;
            else if (Vec2.SqrDist(f.pos, f.target) < 9 || world.minute % 180 == f.id % 180)
            {
                // Sniff toward a carcass if there is one nearby, otherwise wander.
                ResourceNode carcass = null;
                foreach (var n in Carcasses()) if (n.Has && Vec2.SqrDist(n.pos, f.pos) < 300f * 300f) { carcass = n; break; }
                Vec2 t = carcass != null ? carcass.pos + rng.InCircle(3) : f.pos + rng.InCircle(150);
                if (world.IsWalkable(t)) f.target = t;
            }
            Vec2 next = Vec2.MoveTowards(f.pos, f.target, stepMul * (world.minute < f.fleeUntil ? speed : speed * 0.4f));
            if (world.IsWalkable(next)) f.pos = next; else f.target = f.pos + rng.InCircle(40);
        }

        /// <summary>
        /// Bears wander the woods alone, eating berries and fish, and sleep through the winter in a den. They avoid people,
        /// but one surprised close up, or a mother with cubs, can charge.
        /// </summary>
        void TickBear(Animal b)
        {
            if (world.Season == Season.Winter && world.DayOfYear > 285) return;      // asleep in the den
            float speed = 14f;
            if (world.minute % 5 == 0)
                foreach (var p in alivePeople)
                {
                    if (!p.alive || p.Stage == LifeStage.Baby) continue;
                    float d2 = Vec2.SqrDist(p.pos, b.pos);
                    if (d2 > 45f * 45f) continue;
                    // the people see it and are afraid
                    if (p.fear < 0.6f) { p.fear = Math.Max(p.fear, 0.7f); p.Think(world.minute, "A bear! Big as a rock. Back away slowly...", "bear"); }
                    if (d2 > 10f * 10f) continue;
                    bool torch = p.Count(Item.Torch) > 0 || world.NearestFire(p.pos, 25f) != null;
                    int company = 0; foreach (var o in alivePeople) if (o.alive && o != p && o.IsAdult && Vec2.SqrDist(o.pos, p.pos) < 20f * 20f) company++;
                    if (torch || company >= 2 || world.minute < b.fleeUntil + 60 * 24 * 20 || !rng.Chance(0.08f))
                    {
                        b.target = b.pos + (b.pos - p.pos).Normalized * 200f; b.fleeUntil = (int)world.minute + 20;
                        break;
                    }
                    // a charge
                    float wound = rng.Range(0.25f, 0.6f) * (1.2f - p.genes.strength * 0.4f);
                    p.injury = Math.Min(1f, p.injury + wound); p.health -= wound * 0.35f;
                    p.fear = 1f; p.React("fear");
                    p.Think(world.minute, "The bear came at me! Claws... I ran.", "bearattack");
                    chronicle.Add(world, EventKind.Danger, $"{p.name} was mauled by a bear.", p, p.pos);
                    b.fleeUntil = (int)world.minute;
                    b.target = b.pos + rng.InCircle(300f);
                    if (p.health <= 0) Die(p, "a bear");
                    break;
                }
            if (world.minute < b.fleeUntil) speed = 70f;
            else if (Vec2.SqrDist(b.pos, b.target) < 16 || world.minute % 400 == b.id % 400)
            {
                // to berries in summer and autumn, to the river for fish, otherwise roam the woods
                Vec2 t = b.pos + rng.InCircle(350f);
                if (world.Season == Season.Summer || world.Season == Season.Autumn)
                    foreach (var n in world.NodesNear(b.pos, 500f)) if ((n.kind == NodeKind.BerryBush || n.kind == NodeKind.FishShoal || n.kind == NodeKind.HazelBush) && n.Has) { t = n.pos + rng.InCircle(4f); break; }
                foreach (var tr in tribes) if (!tr.extinct && Vec2.Dist(t, tr.home) < 250f) t = tr.home + (t - tr.home).Normalized * 250f;
                if (world.IsWalkable(t)) b.target = t;
            }
            Vec2 next = Vec2.MoveTowards(b.pos, b.target, stepMul * (world.minute < b.fleeUntil ? speed : speed * 0.4f));
            if (world.IsWalkable(next)) b.pos = next; else b.target = b.pos + rng.InCircle(60f);
        }

        void TickWolf(Animal w, bool night)
        {
            w.hunger = Math.Min(1f, w.hunger + 1f / (16 * World.MinutesPerDay));      // a pack kills every week or two: the herds of a small island can bear it
            float speed = 30f;
            bool hunting = w.hunger > 0.5f && (night || world.HourOfDay < 7 || world.HourOfDay > 18) && world.minute >= w.restUntil;

            if (hunting && world.minute % 5 == 0)
            {
                // Avoid fires and groups of people.
                var fire = world.NearestFire(w.pos, 40);
                // some nights a hungry pack circles a camp just outside the firelight, watching, never coming in
                var camp = (world.Day + w.herd) % 3 == 0 && night ? world.NearestFire(w.pos, 170) : null;
                if (camp != null && camp.kind != FireKind.Wild)
                {
                    Vec2 off = w.pos - camp.pos; float d0 = Math.Max(1f, off.Length);
                    Vec2 dir = off * (1f / d0);
                    float turn = 0.45f * ((w.id & 1) == 0 ? 1f : -1f);           // half the pack goes round one way
                    Vec2 round = new Vec2(dir.x * (float)Math.Cos(turn) - dir.y * (float)Math.Sin(turn), dir.x * (float)Math.Sin(turn) + dir.y * (float)Math.Cos(turn));
                    Vec2 t2 = camp.pos + round * (55f + (w.id % 4) * 6f);
                    if (world.IsWalkable(t2)) w.target = t2;
                    if (world.minute % 20 == 0)
                        foreach (var p in alivePeople)
                            if (p.alive && p.tribe >= 0 && !IsAsleep(p) && p.AgeYears >= 4 && Vec2.SqrDist(p.pos, w.pos) < 90f * 90f && Vec2.SqrDist(p.pos, camp.pos) < 20f * 20f)
                                p.Think(world.minute, rng.Chance(0.5f) ? "Eyes out there in the dark, going round and round. Keep the fire high." : "The grey hunters are watching us. They will not come into the light.", "wolfeyes");
                }
                else if (fire != null) { w.target = w.pos + (w.pos - fire.pos).Normalized * 120; }
                else
                {
                    // A lone person in the dark, far from home, without fire.
                    Person prey = null;
                    foreach (var p in alivePeople)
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
                        foreach (var d in world.animals) if (d.alive && (d.species == Species.Deer || d.species == Species.Alpaca || d.species == Species.Goat) && (d.ownerTribe < 0 || rng.Chance(0.3f))) { float dd = Vec2.SqrDist(d.pos, w.pos) * (d.species == Species.Goat ? 1.5f : 1f); if (dd < bd) { bd = dd; best = d; } }
                        w.prey = best;
                        if (best != null) w.target = best.pos;
                    }
                }
            }
            else if (Vec2.SqrDist(w.pos, w.target) < 16 || world.minute % 300 == w.id % 300)
            {
                // the pack roams together, the leader choosing the way
                Vec2 pack = HerdCenter(w.herd, w.pos);
                Vec2 t = (pack.x == w.pos.x && pack.y == w.pos.y) ? w.pos + rng.InCircle(300) : pack + rng.InCircle(25f) + (pack - w.pos).Normalized * 10f;
                if (rng.Chance(0.25f)) t = pack + rng.InCircle(300);
                if (world.IsWalkable(t)) w.target = t;
            }

            // Stalking: slow and low while the prey is still unaware, the rush only over the last forty metres.
            if (!hunting || (w.prey != null && !w.prey.alive)) w.prey = null;
            float toPrey = Vec2.Dist(w.pos, w.target);
            // the final rush: once close, the pack runs the animal down (faster than a fleeing deer over a short way)
            bool rush = hunting && w.prey != null && Vec2.SqrDist(w.pos, w.prey.pos) < 45f * 45f;
            if (rush) { w.target = w.prey.pos; toPrey = Vec2.Dist(w.pos, w.target); if (w.rushFrom < 0) w.rushFrom = world.minute; }
            else w.rushFrom = -1;
            // a rush that has not caught it in a few minutes is lost: the pack gives up and rests the night out
            if (rush && world.minute - w.rushFrom > 6)
            {
                foreach (var m in world.animals) if (m.alive && m.species == Species.Wolf && m.herd == w.herd) { m.restUntil = world.minute + 8 * 60; m.prey = null; m.rushFrom = -1; }
                return;
            }
            w.stalking = hunting && !rush && toPrey > 40f && toPrey < 260f;
            Vec2 next = Vec2.MoveTowards(w.pos, w.target, stepMul * (rush ? 150f : hunting ? 60f : speed));      // (the creeping is shown on screen; in game minutes the approach takes as long as before)
            if (world.IsWalkable(next)) w.pos = next; else w.target = w.pos + rng.InCircle(60);

            if (!hunting || (world.minute % 5 != 0 && !rush)) return;

            // Catch deer
            foreach (var d in world.animals)
            {
                if (!d.alive || (d.species != Species.Deer && d.species != Species.Alpaca && d.species != Species.Goat) || Vec2.SqrDist(d.pos, w.pos) > 6 * 6) continue;
                // When prey is scarce the last animals are the wariest; wolves mostly fail and go hungry.
                int prey = 0; foreach (var o in world.animals) if (o.alive && o.species == d.species && o.ownerTribe < 0) prey++;
                float tries = rush ? 0.3f : 1f;      // checked every minute on the rush, every five otherwise
                float scarce = Math.Min(1f, prey / 30f);
                if (rng.Chance(tries * (d.ownerTribe >= 0 ? 0.25f : 0.12f * scarce * scarce)))      // most chases fail, and the last few of a kind are the wariest
                {
                    d.alive = false; WolfKills[(int)d.species]++;
                    var carcass = world.AddNode(NodeKind.Carcass, Item.RawMeat, d.pos, 10, 0, Item.Hide, 1);
                    carcass.expiresDay = world.Day + 3;
                    foreach (var pack in world.animals) if (pack.alive && pack.herd == w.herd) pack.hunger = 0f;
                }
                return;
            }

            // Attack a person
            foreach (var p in alivePeople)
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
                    p.kills++; p.bigKills++;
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
