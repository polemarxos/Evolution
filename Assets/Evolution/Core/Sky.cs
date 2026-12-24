using System;

namespace Evolution.Core
{
    /// <summary>
    /// Wonders in the sky: a comet that hangs over the island for some weeks every few lifetimes, a solar eclipse that
    /// turns midday to dusk, a lunar eclipse that turns the full moon red. People look up, are afraid or amazed, and
    /// the old tell the children of what they saw.
    /// </summary>
    public partial class Simulation
    {
        public const string CometLife = "Saw the star with the burning tail.", SolarLife = "Saw the sun go dark at midday.", LunarLife = "Saw the moon turn red.";
        bool solarTold, lunarTold;

        /// <summary>From the daily disasters: once in a while one of these is set for the coming days.</summary>
        void MaybeSkyWonders()
        {
            if (!world.CometNow && world.Day > world.cometTo + 3000 && rng.Chance(1f / (World.DaysPerYear * 35f))) StartComet();
            if (world.solarAt < 0 && rng.Chance(1f / (World.DaysPerYear * 22f)))
                world.solarAt = (long)(world.Day + 1) * World.MinutesPerDay + rng.Range(10 * 60, 15 * 60);
            if (world.lunarAt < 0 && rng.Chance(1f / (World.DaysPerYear * 6f)))
            {
                // the next full moon, in the middle of its night
                for (int d = 1; d < 31; d++)
                {
                    long m = (long)(world.Day + d) * World.MinutesPerDay + 60;
                    double ph = (m / (double)World.MinutesPerDay) % 29.53 / 29.53;
                    if (Math.Abs(ph - 0.5) < 0.02) { world.lunarAt = m; break; }
                }
            }
        }

        public void StartComet(int days = 25)
        {
            world.cometFrom = world.Day; world.cometTo = world.Day + days;
            world.cometAz = rng.Range(0f, 360f); world.cometEl = rng.Range(22f, 48f); world.cometTail = rng.Range(-60f, 60f);
            chronicle.Add(world, EventKind.Nature, "A star with a long burning tail has come into the night sky.", null, null);
        }

        /// <summary>Test hooks: the eclipse at a given minute.</summary>
        public void SetSolarEclipse(long minute) { world.solarAt = minute; solarTold = false; }
        public void SetLunarEclipse(long minute) { world.lunarAt = minute; lunarTold = false; }

        void TickSky()
        {
            long m = world.minute;
            // the comet: each evening those awake see it again
            if (world.CometNow && m % World.MinutesPerDay == 21 * 60 + 30)
                foreach (var p in alivePeople)
                {
                    if (!p.alive || IsAsleep(p) || p.AgeYears < 3f) continue;
                    p.Think(m, rng.Chance(0.5f) ? "That star with the tail of fire... what does it want of us?" : "The tailed star is there again tonight, brighter than before.", "comet");
                    if (p.AgeYears >= 4f) p.AddLife(world.Year, CometLife);
                    p.fear = Math.Max(p.fear, 0.25f);
                }
            if (world.solarAt >= 0)
            {
                if (!solarTold && m >= world.solarAt)
                {
                    solarTold = true;
                    chronicle.Add(world, EventKind.Nature, "At midday the moon ate the sun. For a few breaths it was night, and the birds fell silent.", null, null);
                    foreach (var p in alivePeople)
                    {
                        if (!p.alive || IsAsleep(p)) continue;
                        p.fear = Math.Max(p.fear, 0.8f); p.React("fear");
                        p.Think(m, "The sun is going out! It is dark in the middle of the day!", "eclipse");
                        if (p.AgeYears >= 4f) p.AddLife(world.Year, SolarLife);
                    }
                }
                if (m > world.solarAt + 60) { world.solarAt = -1; solarTold = false; }
            }
            if (world.lunarAt >= 0)
            {
                if (!lunarTold && m >= world.lunarAt)
                {
                    lunarTold = true;
                    chronicle.Add(world, EventKind.Nature, "In the night the full moon turned red as blood, then slowly came back.", null, null);
                    foreach (var p in alivePeople)
                    {
                        if (!p.alive || IsAsleep(p)) continue;
                        p.fear = Math.Max(p.fear, 0.4f);
                        p.Think(m, "The moon is bleeding... red as a wound.", "bloodmoon");
                        if (p.AgeYears >= 4f) p.AddLife(world.Year, LunarLife);
                    }
                }
                if (m > world.lunarAt + 120) { world.lunarAt = -1; lunarTold = false; }
            }
        }
    }
}
