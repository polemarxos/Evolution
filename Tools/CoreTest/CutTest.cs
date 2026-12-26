using System; using System.IO; using System.Linq; using Evolution.Core;
public static class CutTest {
  public static void Run() {
    for (int seed = 1; seed <= 4; seed++)
    {
      var sim = new Simulation(seed);
      var w = sim.world;
      string before = string.Join(",", w.rivers.Select(r => r.path.Count));
      int cuts = 0;
      for (int r = 0; r < w.rivers.Count; r++) if (!w.rivers[r].still && w.CutMeander(r, sim.rng)) cuts++;
      string after = string.Join(",", w.rivers.Select(r => (r.still ? "s" : "") + r.path.Count));
      Console.WriteLine($"seed {seed}: rivers {before} -> {after}, cuts {cuts}, at {w.lastCut}, water at cut {w.IsWaterAt(w.lastCut)}, level {w.RiverLevelAt(w.lastCut)}");
      var ms = new MemoryStream(); SaveGame.Save(sim, ms, "cut"); ms.Position = 0;
      var b = SaveGame.Load(ms);
      Console.WriteLine($"   loaded rivers {string.Join(",", b.world.rivers.Select(r => (r.still ? "s" : "") + r.path.Count))}, height same {Math.Abs(b.world.HeightAt(w.lastCut) - w.HeightAt(w.lastCut)) < 0.01f}");
    }
  }
}
