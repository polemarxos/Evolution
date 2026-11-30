using System;
using System.IO;
using System.Linq;
using Evolution.Core;

/// probe seed toYear [fromSave]: runs a world and every 5 years prints what the metal ages need; saves /tmp/probe_<seed>_<year>.sav
public static class ProbeTest
{
    public static void Run(string[] args)
    {
        int seed = int.Parse(args[1]), toYear = int.Parse(args[2]);
        Simulation sim = args.Length > 3 ? SaveGame.Load(File.OpenRead(args[3])) : new Simulation(seed);
        var had = new System.Collections.Generic.HashSet<Idea>();
        while (sim.world.Year < toYear)
        {
            sim.StepMinutes(World.MinutesPerDay * World.DaysPerYear * 5);
            var t = sim.tribes[0];
            var kinds = string.Join(" ", sim.world.structures.Where(s => s.tribe == t.id).GroupBy(s => s.kind).Select(g => $"{g.Key}:{g.Count()}{(g.Any(s => !s.Complete) ? "*" : "")}"));
            string stock = string.Join(" ", new[] { Item.Stick, Item.Clay, Item.Granite, Item.CopperOre, Item.Charcoal, Item.Copper }.Select(i => $"{i}:{t.Stock(i)}"));
            var living = sim.people.Where(p => p.alive && p.tribe == t.id).ToList();
            string know = string.Join(" ", new[] { Idea.Kiln, Idea.Charcoal, Idea.Smelting }.Select(i => $"{i}:{living.Count(p => p.Knows(i))}"));
            var now = Enum.GetValues(typeof(Idea)).Cast<Idea>().Where(i => i != Idea.Count && sim.TribeHas(t.id, i)).ToList();
            string fresh = string.Join(",", now.Where(i => !had.Contains(i))); foreach (var i in now) had.Add(i);
            Console.WriteLine($"   new: {fresh}");
            var thinker = living.Where(p => p.IsAdult).OrderByDescending(p => p.IQ).FirstOrDefault();
            if (thinker != null) Console.WriteLine($"   cands({thinker.name} IQ {thinker.IQ:0}): {string.Join(",", sim.InsightCandidates(thinker).Select(d => d.id))} | net {sim.NetworkSize(t.id)}");
            Console.WriteLine($"Y{sim.world.Year} pop {living.Count} era {t.era} town {t.townsfolk:0} | {kinds} | {stock} | {know}");
            using var f = File.Create($"/tmp/probe_{seed}_{sim.world.Year}.sav"); SaveGame.Save(sim, f, "probe");
        }
    }
}
