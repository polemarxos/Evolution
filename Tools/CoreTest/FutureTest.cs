using System;
using System.Linq;
using Evolution.Core;

/// <summary>future seed startEra years [rival]: jumps a band to an age with a matching town and watches what follows.</summary>
static class FutureTest
{
    public static void Run(string[] args)
    {
        int seed = int.Parse(args[1]);
        var era = (Era)int.Parse(args[2]);
        int years = int.Parse(args[3]);
        bool rival = args.Length > 4 && args[4] == "rival";
        Simulation.Profiling = Environment.GetEnvironmentVariable("EVO_PROF") == "1";
        var sim = new Simulation(seed);
        var t0 = sim.tribes[0];
        // start a few years in, so the band has grown a little
        long warm = sim.world.minute + 2L * World.DaysPerYear * World.MinutesPerDay;
        while (sim.world.minute < warm) sim.Step();
        float town = sim.TownCapacity(0);
        sim.GrantAge(t0, era, 0f);
        t0.townsfolk = sim.TownCapacity(0) * 0.8f;
        if (rival)
        {
            var other = sim.FoundTown(t0.home + new Vec2(2500f, 1500f), "The Rivals", era, t0.townsfolk * 0.7f);
            sim.SetAttitude(t0.id, other.id, -0.9f);
        }
        sim.chronicle.OnEntry += e => { if (e.kind == EventKind.Milestone || e.kind == EventKind.War || e.kind == EventKind.Nature || e.kind == EventKind.Discovery || (e.kind == EventKind.Tribe && Environment.GetEnvironmentVariable("FUT_TRIBE") == "1")) Console.WriteLine($"  Y{e.year} [{e.kind}] {e.text}"); };
        long end = sim.world.minute + (long)years * World.DaysPerYear * World.MinutesPerDay;
        int last = -1;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool life = Environment.GetEnvironmentVariable("FUT_LIFE") == "1"; int day0 = sim.world.Day;
        int lastHour = -1;
        while (sim.world.minute < end && sim.Population > 0)
        {
            sim.Step();
            if (life && sim.world.Day - day0 < 20 && (int)sim.world.HourOfDay != lastHour && (sim.world.Day % 7 == 2 || sim.world.Day % 7 == 6))
            {
                lastHour = (int)sim.world.HourOfDay;
                Console.WriteLine($"   D{sim.world.Day} {lastHour:00}h: " + string.Join(", ", sim.people.Where(p => p.alive).GroupBy(p => p.action.kind + (p.driving ? "(car)" : "")).Select(g => g.Key + ":" + g.Count())));
            }
            if (sim.world.Year != last && sim.world.Year % 5 == 0)
            {
                last = sim.world.Year;
                Console.WriteLine($"-- Y{sim.world.Year}: pop {sim.Population}, " + string.Join("; ", sim.tribes.Where(t => !t.extinct).Select(t => $"{t.name} {t.era} town {t.townsfolk:0} dirty {t.dirtyPower:0.00}")) + $", ideas {sim.everDiscovered.Count}/{(int)Idea.Count}, carbon {sim.world.carbon:0} warming {sim.world.Warming:0.00} ({sw.Elapsed.TotalSeconds:0}s)");
            }
        }
        if (Simulation.Profiling) for (int i = 0; i < Simulation.Prof.Length; i++) Console.WriteLine($"  {Simulation.ProfNames[i]}: {Simulation.Prof[i] / (double)System.Diagnostics.Stopwatch.Frequency:0.0}s");
        if (Simulation.Profiling) for (int i = 0; i < 11; i++) Console.WriteLine($"  animal {(i < 10 ? ((Species)i).ToString() : "feelings")}: {Simulation.ProfA[i] / (double)System.Diagnostics.Stopwatch.Frequency:0.0}s over {Simulation.CountA[i]} ticks");
        Console.WriteLine($"end Y{sim.world.Year}: transcended {sim.transcended} ({sim.transcendedYear}), ideas {sim.everDiscovered.Count}");
        Console.WriteLine($"animals {sim.world.animals.Count(a => a.alive)}, far {sim.world.animals.Count(a => a.alive && a.far)}, wild {sim.world.animals.Count(a => a.alive && a.ownerTribe < 0)}, people {sim.people.Count(p => p.alive)}");
        Console.WriteLine($"far ticks {Simulation.FarTicks}, near ticks {Simulation.NearTicks}, lod2 minutes {Simulation.Lod2Minutes}, minutes {sim.world.minute}");
        Console.WriteLine($"r13: holidays {sim.HolidaysKept}, story hours {sim.StoryHours}, birthdays {sim.Birthdays}, kids {sim.KidsHelping}, processions {sim.Processions}, walks {sim.EveningWalks}, nights {sim.NightsOut}");
        Console.WriteLine($"r20: day notes {sim.DayNotes}; a day: {sim.DayInTown(sim.Members(sim.tribes[0].id).FirstOrDefault(x => x.dayLog != null && x.dayLog.Count > 2)) ?? "(none)"}");
        {
            // a long game must save and load whole
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            var ms = new System.IO.MemoryStream(); SaveGame.Save(sim, ms, "future");
            long size = ms.Length; ms.Position = 0;
            var back = SaveGame.Load(ms);
            Console.WriteLine($"save {size / 1024} KB in {sw2.ElapsedMilliseconds} ms; loaded: year {back.world.Year}, pop {back.Population} (was {sim.Population}), towns {back.tribes.Count(t => !t.extinct)} (was {sim.tribes.Count(t => !t.extinct)}), townsfolk {back.tribes.Sum(t => t.townsfolk):0} (was {sim.tribes.Sum(t => t.townsfolk):0}), history {back.worldHistory.Count}, ideas {back.everDiscovered.Count}");
            back.StepMinutes(World.MinutesPerDay * 30);
            Console.WriteLine($"a month after loading: pop {back.Population}");
        }
    }
}
