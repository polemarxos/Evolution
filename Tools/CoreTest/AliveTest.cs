using System;
using System.Linq;
using Evolution.Core;

/// <summary>alive seed: a town in the age of industry, then the hours when town life should show: carnival, the story
/// hour, the evening walk, a night out, the New Year. Prints how many people are doing each at its hour.</summary>
static class AliveTest
{
    static readonly (string name, string[] says)[] Kinds =
    {
        ("carnival", new[] { "under the mask" }),
        ("new year", new[] { "midnight yet", "Happy new year" }),
        ("national day", new[] { "parade" }),
        ("story", new[] { "When I was your age", "great storm again" }),
        ("walk", new[] { "lovely evening", "all mud" }),
        ("night out", new[] { "film starts", "music hall", "at the tavern" }),
    };

    public static void Run(string[] args)
    {
        int seed = int.Parse(args[1]);
        var sim = new Simulation(seed);
        var t0 = sim.tribes[0];
        long warm = sim.world.minute + 2L * World.DaysPerYear * World.MinutesPerDay;
        while (sim.world.minute < warm) sim.Step();
        sim.GrantAge(t0, Era.Industry, 0f);
        t0.townsfolk = sim.TownCapacity(0) * 0.8f;
        t0.rule = sim.RuleForAge(t0);
        Console.WriteLine($"town {t0.name}: {sim.Members(t0.id).Count} people, {t0.townsfolk:0} townsfolk, rule {t0.rule}, era {t0.era}");
        Simulation.WatchPoint = t0.home;
        // carnival afternoon (day 340), then the evening walk, a night out, the New Year, then the national day (day 25)
        GoTo(sim, 340, 14.5f);
        Watch(sim, t0, 340, 15.2f, 19.0f, 0.5f);
        Watch(sim, t0, 340, 19.2f, 23.4f, 0.5f);
        GoTo(sim, 359, 22.8f);
        Watch(sim, t0, 359, 23.1f, 23.95f, 0.25f);
        GoTo(sim, 25, 9.5f);
        Watch(sim, t0, 25, 10.2f, 12f, 0.5f);
        Watch(sim, t0, 25, 16.1f, 18.4f, 0.5f);
        GoTo(sim, 150, 18.8f);
        Watch(sim, t0, 150, 19.2f, 20.3f, 0.25f);
        Watch(sim, t0, 150, 21.1f, 23.1f, 0.5f);
        Console.WriteLine($"  gossip {sim.Gossips}");
        foreach (var p in sim.Members(t0.id).Where(p => p.alive)) foreach (var th in p.thoughts.Where(x => x.text.StartsWith("Heard it") || x.text.Contains("talking about") || x.text.Contains("they say") || x.text.Contains("The talk"))) { Console.WriteLine($"    {p.name}: {th.text}"); break; }
        Console.WriteLine($"counters: holidays {sim.HolidaysKept}, story hours {sim.StoryHours}, walks {sim.EveningWalks}, nights {sim.NightsOut}");
    }

    static void GoTo(Simulation sim, int day, float hour)
    {
        long target = (sim.world.minute / (World.DaysPerYear * (long)World.MinutesPerDay) + 1) * World.DaysPerYear * (long)World.MinutesPerDay + day * (long)World.MinutesPerDay + (long)(hour * 60);
        if (target - sim.world.minute > World.DaysPerYear * (long)World.MinutesPerDay) target -= World.DaysPerYear * (long)World.MinutesPerDay;
        while (sim.world.minute < target) sim.Step();
    }

    static void Watch(Simulation sim, Tribe t, int day, float from, float to, float every)
    {
        for (float h = from; h <= to + 0.01f; h += every)
        {
            while (sim.world.HourOfDay < h && sim.world.DayOfYear == day) sim.Step();
            var folk = sim.Members(t.id).Where(p => p.alive).ToList();
            var counts = Kinds.Select(k => (k.name, n: folk.Count(p => p.action?.reason != null && k.says.Any(s => p.action.reason.Contains(s))))).Where(c => c.n > 0);
            if (h == from) foreach (var p in folk) Console.WriteLine($"     {p.name} {(int)p.AgeYears}y {p.action.kind}: {p.action.reason}  dist {Vec2.Dist(p.pos, t.home):0}");
            Console.WriteLine($"  day {day} {h:00.0}h  holiday {sim.Holiday(t) ?? "-"}: " + string.Join(", ", counts.Select(c => $"{c.name} {c.n}")) + $"  (asleep {folk.Count(p => sim.IsAsleep(p))}/{folk.Count})");
        }
    }
}
