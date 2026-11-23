using System; using System.IO; using System.Linq; using Evolution.Core;
public static class SaveTest {
  public static void Run() {
    var sim = new Simulation(3);
    sim.StepMinutes(1440 * 360 * 8);
    var ms = new MemoryStream(); SaveGame.Save(sim, ms, "test");
    Console.WriteLine($"saved {ms.Length/1024} KB, year {sim.world.Year}, pop {sim.Population}, words {sim.tribes[0].lexicon.words.Count} stage {sim.tribes[0].lexicon.stage}, tools {sim.tribes[0].tools.Count}, feed {sim.thoughtFeed.Count}");
    ms.Position = 0; var info = SaveGame.ReadInfo(ms); Console.WriteLine($"info {info.name} y{info.year} pop {info.population}");
    ms.Position = 0; var b = SaveGame.Load(ms);
    Console.WriteLine($"loaded year {b.world.Year}, pop {b.Population}, nodes {b.world.nodes.Count}/{sim.world.nodes.Count}, people {b.people.Count}");
    // Both continue identically?
    sim.StepMinutes(1440 * 30); b.StepMinutes(1440 * 30);
    Console.WriteLine($"after 30 days: orig pop {sim.Population} ent {sim.chronicle.entries.Count} | loaded pop {b.Population} ent {b.chronicle.entries.Count}");
    var p = sim.people.First(x => x.alive); var q = b.Get(p.id);
    Console.WriteLine($"person {p.name} pos {p.pos} vs {q.pos}, hunger {p.hunger:0.000} vs {q.hunger:0.000}");
    foreach (var w in sim.tribes[0].lexicon.words.Values.Take(12)) Console.WriteLine($"  word {w.sound} = {w.concept}");
    foreach (var t in sim.tribes[0].tools.Take(5)) Console.WriteLine($"  tool {Items.Name(t.item)} by {t.maker} Y{t.year}: {t.materials} / {t.method}");
    foreach (var kv in sim.people.Where(x=>x.ideaStory.Count>0).First().ideaStory.Take(2)) Console.WriteLine($"  story {kv.Key}: {string.Join(" | ", kv.Value)}");
    Console.WriteLine("IQ: " + string.Join(", ", sim.people.Where(x=>x.alive).Select(x => $"{x.name}:{x.IQ:0}")));
    foreach (var f in sim.thoughtFeed.Skip(sim.thoughtFeed.Count-8)) Console.WriteLine($"  {f.name}: {f.text}");
  }
}
