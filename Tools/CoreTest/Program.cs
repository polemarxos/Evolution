using System;
using System.Linq;
using Evolution.Core;
if (args.Length > 0 && args[0] == "save") { SaveTest.Run(); return; }
if (args.Length > 0 && args[0] == "future") { FutureTest.Run(args); return; }
if (args.Length > 0 && args[0] == "alive") { AliveTest.Run(args); return; }
if (args.Length > 0 && args[0] == "cut") { CutTest.Run(); return; }
if (args.Length > 0 && args[0] == "probe") { ProbeTest.Run(args); return; }

int seeds = args.Length > 0 ? int.Parse(args[0]) : 5;
int years = args.Length > 1 ? int.Parse(args[1]) : 100;
bool verbose = args.Length > 2 && args[2] == "v";
int first = args.Length > 3 ? int.Parse(args[3]) : 1;
var sw = System.Diagnostics.Stopwatch.StartNew();
Simulation.Profiling = Environment.GetEnvironmentVariable("EVO_PROF") == "1";
Simulation.NoRound8Life = Environment.GetEnvironmentVariable("EVO_NO8") == "1";
Simulation.AnimalLod = Environment.GetEnvironmentVariable("EVO_NOLOD") != "1";
for (int s = first; s < first + seeds; s++)
{
    var sim = new Simulation(s);
    if (verbose) foreach (var e0 in sim.chronicle.entries) Console.WriteLine($"  Y{e0.year} D{e0.day} [{e0.kind}] {e0.text}");
    if (verbose) sim.chronicle.OnEntry += e => { if (e.kind != EventKind.Learned) Console.WriteLine($"  Y{e.year} D{e.day} [{e.kind}] {e.text}"); };
    long end = sim.world.minute + (long)years * World.DaysPerYear * World.MinutesPerDay;
    int lastYear = 0;
    while (sim.world.minute < end && sim.Population > 0)
    {
        sim.Step();
        if (verbose && sim.world.Year != lastYear && sim.world.Year % (args.Length > 4 ? int.Parse(args[4]) : 10) == 0) { lastYear = sim.world.Year; Console.WriteLine($"  -- Y{sim.world.Year}: pop {sim.Population}, tribes {sim.tribes.Count(t=>!t.extinct)}, ideas {sim.everDiscovered.Count}, animals {sim.world.animals.Count} [{string.Join(" ", sim.world.animals.Where(a=>a.alive).GroupBy(a => a.species + (a.ownerTribe>=0?"*":"")).Select(g => g.Key + ":" + g.Count()))}], era {sim.tribes.Max(t => t.era)}, town {sim.tribes.Sum(t => t.townsfolk):0}"); }
    }
    var ideas = string.Join(", ", sim.everDiscovered.Select(i => i.ToString()));
    var causes = string.Join(", ", sim.people.Where(p => !p.alive).GroupBy(p => p.causeOfDeath).Select(g => $"{g.Key}:{g.Count()}"));
    Console.WriteLine($"seed {s}: year {sim.world.Year}, pop {sim.Population} (peak {sim.peakPopulation}), births {sim.births}, deaths {sim.deaths}, tribes {sim.tribes.Count}\n   ideas[{sim.everDiscovered.Count}]: {ideas}\n   deaths: {causes}");
    Console.WriteLine($"   rule: {string.Join(", ", sim.tribes.Where(t => !t.extinct).Select(t => t.name + " " + t.rule + " laws " + (t.laws?.Count ?? 0)))}; showings {sim.ShowingsHeld}, movers {sim.Movers}, felled {sim.TreesFelled}; pilgrims {sim.Pilgrims}, statues {sim.StatuesRaised}, schisms {sim.Schisms}, floods {sim.world.floodCount}, cuts {sim.world.riverCuts.Count}, at war {sim.tribes.Count(t => t.everAtWar)}, bred {(sim.tribes.Count > 0 ? sim.tribes.Max(t => t.breedYears) : 0)}y");
    Console.WriteLine($"   r6: sieges {sim.SiegesLaid}, fallen {sim.TownsFallen}, coins {sim.CoinsStruck}, expeditions {sim.Expeditions}, contacts {sim.FirstContacts}, plays {sim.PlaysStaged}, libraries {sim.LibrariesBuilt}, hide {sim.HideAndSeek}, quarrels {sim.Quarrels}, lessons {sim.Lessons}, seen {sim.world.seen.Cast<bool>().Count(b => b) * 100 / (Simulation.SeenN * Simulation.SeenN)}%");
    Console.WriteLine($"   r7: greats {sim.greats.Count}, hospitals {sim.HospitalsBuilt}, hurricanes {sim.Hurricanes}, heatwaves {sim.Heatwaves}, blizzards {sim.Blizzards}, river droughts {sim.RiverDroughts}");
    Console.WriteLine($"   r8: grand-minding {sim.GrandMinding}, passed on {sim.Inherited}, reunions {sim.Reunions}, wrestles {sim.Wrestles}, races {sim.Races}, games {sim.GamesHeld}, champions {sim.champions.Count}, food firsts {sim.FoodFirsts}, timeline {sim.chronicle.keep.Count}");
    Console.WriteLine($"   r9: thefts {sim.Thefts}, caught {sim.Caught}, trials {sim.Trials}, jailed {sim.Jailed}, weddings {sim.Weddings}, processions {sim.Processions}, outlaws {sim.outlaws.Count}, temples {sim.GreatTemples}, zoos {sim.Zoos}");
    Console.WriteLine($"   r10: schools {sim.SchoolsOpened}, universities {sim.Universities}, graduations {sim.Graduations}, lighthouses {sim.Lighthouses}, wrecks {sim.Wrecks}, rescues {sim.Rescues}, observatories {sim.Observatories}, labs {sim.Labs}, sky watches {sim.SkyWatches}, year stats {sim.yearStats.Count}");
    Console.WriteLine($"   r11: councils {sim.Councils}, courts {sim.Courts}, campaigns {sim.Campaigns}, parliaments {sim.Parliaments}, protests {sim.Protests}, media {sim.MediaSteps}, moves {sim.Moves}, quarters {sim.NewQuarters}, evening walks {sim.EveningWalks}");
    Console.WriteLine($"   r12: medicine {sim.MedicineSteps}, fires {sim.TownFires}, great fires {sim.GreatFires}, brigades {sim.BrigadeSteps}, shops {sim.ShopSteps}, cinemas {sim.Cinemas}, nights out {sim.NightsOut}, shopping {sim.Shopping}");
    Console.WriteLine($"   r13: transport {sim.TransportSteps}, holidays {sim.HolidaysKept}, market halls {sim.MarketHalls}, memoirs {sim.Memoirs}, story hours {sim.StoryHours}, birthdays {sim.Birthdays}, kids helping {sim.KidsHelping}");
    Console.WriteLine($"   r14: music {sim.MusicSteps}, works {sim.BuildingWorks}, holidays {sim.HolidaysKept}, walks {sim.EveningWalks}");
    Console.WriteLine($"   r15: jobs {sim.JobSteps}, fashion {sim.FashionSteps}, parks {sim.ParkSteps}, gossip {sim.Gossips}");
    Console.WriteLine($"   r16: league {sim.LeagueSteps}, finals {sim.CupFinals}, robberies {sim.Robberies}, jailbreaks {sim.Jailbreaks}");
    Console.WriteLine($"   r17: tourism {sim.TourismSteps}, faith {sim.FaithSteps}, treaties {sim.Treaties}, memorials {sim.Memorials17}");
    Console.WriteLine($"   r18: demos {sim.Demos}, floods {sim.TownFloods}, quakes {sim.TownQuakes}, space {sim.SpaceSteps}");
    Console.WriteLine($"   r19: babies {sim.NewBabies}, funerals {sim.Funerals}, fairs {sim.TradeFairs}, fair days {sim.FairDays}, exchanges {sim.Exchanges}");
    Console.WriteLine($"   r20: day notes {sim.DayNotes}");
}
Console.WriteLine("wolves took: " + string.Join(" ", Enumerable.Range(0, 10).Where(i => Simulation.WolfKills[i] > 0).Select(i => (Species)i + ":" + Simulation.WolfKills[i])) + "  born: " + string.Join(" ", Enumerable.Range(0, 10).Where(i => Simulation.Births[i] > 0).Select(i => (Species)i + ":" + Simulation.Births[i])));
Console.WriteLine("hunted: " + string.Join(" ", Enumerable.Range(0, 10).Where(i => Simulation.HuntKills[i] > 0).Select(i => (Species)i + ":" + Simulation.HuntKills[i])));
Console.WriteLine($"time {sw.Elapsed.TotalSeconds:0.0}s, routes {Simulation.RouteCalls} (cut {Simulation.RouteCut}, not found {Simulation.RouteLong}) in {Simulation.RouteTicks / (double)System.Diagnostics.Stopwatch.Frequency:0.0}s, child fevers {Simulation.FeverCases}, died {Simulation.FeverDeaths}");
if (Simulation.Profiling) for (int i = 0; i < Simulation.Prof.Length; i++) Console.WriteLine($"  {Simulation.ProfNames[i]}: {Simulation.Prof[i] / (double)System.Diagnostics.Stopwatch.Frequency:0.0}s");
