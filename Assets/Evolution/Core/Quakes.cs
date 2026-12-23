using System;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Earthquakes: rare (one in fifteen or twenty years), a few minutes of shaking that cracks and throws down huts,
    /// sends rocks down the slopes, drives people out of their homes and herds into flight. A strong one can raise a
    /// tsunami: the sea draws back from the shore, then a wave of several metres runs in over the low ground.
    /// </summary>
    public partial class Simulation
    {
        /// <summary>From the daily disasters: now and then a quake is due at some minute of the coming day.</summary>
        void MaybeScheduleQuake()
        {
            if (world.quakeAt >= 0 || tribes.Count == 0 || !rng.Chance(0.00016f)) return;
            var t = tribes[rng.Range(0, tribes.Count)];
            ScheduleQuake(t.home + rng.InCircle(1500f), rng.Range(0.45f, 1f), world.minute + rng.Range(60, 1380), null);
        }

        public const string QuakeLife = "Lived through the day the earth shook.", WaveLife = "Ran from the great wave.";
        bool? forceWave;
        /// <summary>Sets a quake (the visual test uses it; wave: null decides by itself, true or false forces it).</summary>
        public void ScheduleQuake(Vec2 centre, float mag, long minute, bool? wave)
        {
            world.quakeCentre = centre; world.quakeMag = mag; world.quakeAt = minute; forceWave = wave;
        }

        void TickQuake()
        {
            if (world.quakeAt >= 0 && world.minute >= world.quakeAt) Quake();
            if (world.surgeStart >= 0) TickSurge();
        }

        void Quake()
        {
            float mag = world.quakeMag; var c = world.quakeCentre;
            world.quakeAt = -1; world.quakeStruck = world.minute;
            float range = 700f + 900f * mag;
            int fell = 0, cracked = 0;
            foreach (var s in world.structures)
            {
                if (!s.Complete || s.condition <= 0f) continue;
                if (s.kind != StructureKind.Hut && s.kind != StructureKind.Longhouse && s.kind != StructureKind.Granary) continue;
                float d = Vec2.Dist(s.pos, c); if (d > range) continue;
                float k = s.kind == StructureKind.Hut ? 0.9f : s.kind == StructureKind.Longhouse ? 0.6f : 0.75f;
                float dmg = mag * (1f - d / range) * k * rng.Range(0.6f, 1.4f);
                s.condition = Math.Max(0f, s.condition - dmg);
                if (s.condition <= 0f) fell++; else if (dmg > 0.15f) cracked++;
            }
            int hurt = 0;
            foreach (var p in alivePeople)
            {
                if (!p.alive) continue;
                float d = Vec2.Dist(p.pos, c); if (d > range) continue;
                float shake = mag * (1f - d / range);
                p.fear = Math.Max(p.fear, 0.5f + shake * 0.5f); p.React("fear");
                // out of the houses into the open, away from walls and trees
                if (!IsAsleep(p) || shake > 0.3f)
                {
                    var away = p.pos + rng.InCircle(1f).Normalized * 12f;
                    if (world.IsWalkable(away)) p.action = new PersonAction { kind = ActionKind.Flee, target = away, workMinutes = 15, reason = "The ground is shaking! Out, out into the open!" };
                }
                bool home = world.structures.Any(s => s.condition <= 0f && s.IsHome && Vec2.SqrDist(s.pos, p.pos) < 36f);
                if (home && rng.Chance(0.35f * mag)) { p.injury = Math.Min(1f, p.injury + rng.Range(0.1f, 0.4f)); p.React("pain"); hurt++; }
                p.Think(world.minute, shake > 0.5f ? "The earth is moving under me! The walls are falling!" : "The ground trembled. Everything shook and rattled.", "quake");
                if (p.AgeYears >= 4f) p.AddLife(world.Year, QuakeLife);
            }
            foreach (var a in world.animals)
                if (a.alive && a.species != Species.Dog && a.ownerTribe < 0 && Vec2.SqrDist(a.pos, c) < range * range && world.minute >= a.fleeUntil)
                    Bolt(a, rng.InCircle(1f), true);
            int rocks = 1 + (int)(mag * 4f);
            for (int i = 0; i < rocks; i++) Rockfalls(true);
            chronicle.Add(world, EventKind.Danger, (mag > 0.75f ? "The earth shook hard and long!" : "The earth shook.") + $" {fell} homes thrown down, {cracked} cracked, {hurt} people hurt.", null, c);
            bool wave = forceWave ?? (mag > 0.72f && rng.Chance(0.55f));
            forceWave = null;
            if (wave) { world.surgeStart = world.minute + rng.Range(15, 35); world.surgePeak = 3.5f + 5f * Math.Max(0f, mag - 0.7f) / 0.3f; }
        }

        bool surgeWarned, surgeTold;
        void TickSurge()
        {
            long t = world.minute - world.surgeStart;
            if (t > 100) { world.surgeStart = -1; world.lastWave = world.quakeCentre; world.lastWaveDay = world.Day; world.lastWavePeak = world.surgePeak; surgeWarned = surgeTold = false; return; }
            if (t < 0) return;
            float level = World.SeaLevel + world.seaRise, top = level + world.surgePeak + 3f;
            // the sea goes out: those near the shore who see it run for high ground
            if (t >= 2 && !surgeWarned)
            {
                surgeWarned = true;
                foreach (var p in alivePeople)
                {
                    if (!p.alive || world.HeightAt(p.pos) > top || p.Stage == LifeStage.Baby) continue;
                    Vec2 best = p.pos; float bh = world.HeightAt(p.pos);
                    for (int i = 0; i < 24; i++)
                    {
                        var q = p.pos + rng.InCircle(600f);
                        if (!world.IsWalkable(q)) continue;
                        float h = world.HeightAt(q) - Vec2.Dist(q, p.pos) * 0.01f;
                        if (h > bh) { bh = h; best = q; }
                    }
                    p.action = new PersonAction { kind = ActionKind.Flee, target = best, workMinutes = 90, reason = "The sea has gone out! Run to the high ground!" };
                    p.fear = 1f;
                    p.Think(world.minute, "The sea is running away from the shore... something terrible is coming!", "tsunami");
                    if (p.AgeYears >= 4f) p.AddLife(world.Year, WaveLife);
                }
                chronicle.Add(world, EventKind.Danger, "The sea drew back from the shore, far out, baring the sea floor.", null, world.quakeCentre);
            }
            float surge = world.SurgeAt(world.minute);
            if (surge <= 0.5f) return;
            if (!surgeTold && surge > world.surgePeak * 0.8f)
            {
                surgeTold = true;
                chronicle.Add(world, EventKind.Danger, $"A great wave came in from the sea and ran far up the shore, {world.surgePeak:0} metres high.", null, world.quakeCentre);
            }
            float water = level + surge;
            foreach (var s in world.structures)
            {
                if (!s.Complete || s.condition <= 0f) continue;
                if (s.kind != StructureKind.Hut && s.kind != StructureKind.Longhouse && s.kind != StructureKind.Granary) continue;
                float depth = water - world.HeightAt(s.pos);
                if (depth > 0.3f) s.condition = Math.Max(0f, s.condition - depth * 0.06f);
            }
            foreach (var p in alivePeople)
            {
                if (!p.alive) continue;
                float depth = water - world.HeightAt(p.pos);
                if (depth < 0.6f) continue;
                p.injury = Math.Min(1f, p.injury + Math.Min(0.06f, depth * 0.02f));
                p.health -= Math.Min(0.05f, depth * 0.015f);
                p.fear = 1f;
                if (world.minute % 5 == 0) p.Think(world.minute, "The water! It is everywhere, pulling at me!", "wave");
            }
        }
    }
}
