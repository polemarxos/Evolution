using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Someone remembered as one of the great minds: the first anywhere to find one or more things.</summary>
    public class Great { public int personId, tribe, year, born; public string name; public bool female; public List<Idea> ideas = new List<Idea>(); public int died = -1; public float skin, hair; }

    /// <summary>Round seven: great plagues and the medicine that beat them (doctors, hospitals, quarantine, vaccines),
    /// the great minds of every age, and the weather at its worst (hurricanes, droughts that dry the rivers, heatwaves,
    /// blizzards that close the roads).</summary>
    public partial class Simulation
    {
        [NonSerialized] public int HospitalsBuilt, Hurricanes, Heatwaves, Blizzards, RiverDroughts;
        /// <summary>The great minds, in the order they first found something (saved, v16).</summary>
        public readonly List<Great> greats = new List<Great>();
        public static bool TestPlague;

        // ------------------------------------------------------------ great minds

        void NoteGreat(Person p, Idea idea)
        {
            var d = Ideas.Get(idea);
            if (d == null || d.era < 1) return;      // the first fires and stones belong to everyone
            var g = greats.FirstOrDefault(x => x.personId == p.id);
            if (g == null)
            {
                g = new Great { personId = p.id, name = p.name, female = p.sex == Sex.Female, tribe = p.tribe, year = world.Year, born = world.Year - (int)p.AgeYears, skin = p.genes.skinTone, hair = p.genes.hairColor };
                greats.Add(g);
                var t = TribeOf(p);
                chronicle.Add(world, EventKind.Milestone, $"{p.name} of {(t != null ? t.name : "the island")} will be remembered among the great minds of the age: the first anywhere to master {Ideas.Name(idea)}.", p);
            }
            if (!g.ideas.Contains(idea)) g.ideas.Add(idea);
        }

        /// <summary>A great mind has died: the date for the gallery, and a statue once the people work stone.</summary>
        void GreatDied(Person p)
        {
            var g = greats.FirstOrDefault(x => x.personId == p.id);
            if (g == null) return;
            g.died = world.Year;
            var t = TribeOf(p);
            if (t == null || t.extinct || t.era < Era.BronzeAge || !TribeHas(t.id, Idea.Masonry)) return;
            t.statues ??= new List<Statue>();
            if (t.statues.Any(s => s.personId == p.id) || t.statues.Count(s => !s.monument) >= 8) return;
            var at = StatueSpot(t, t.statues.Count);
            t.statues.Add(new Statue { pos = at, year = world.Year, name = p.name, title = g.female ? "the Inventress" : "the Inventor", female = g.female, personId = p.id });
            StatuesRaised++;
            chronicle.Add(world, EventKind.Tribe, g.female ? $"{t.name} raised a statue of {p.name}, the inventress, who first mastered {Ideas.Name(g.ideas[0])}." : $"{t.name} raised a statue of {p.name}, the inventor, who first mastered {Ideas.Name(g.ideas[0])}.", null, at);
        }

        // ------------------------------------------------------------ plagues and medicine

        /// <summary>The plague is in this town (for the view: doctors in masks, the death cart, doors marked).</summary>
        public bool Plague(Tribe t) => t != null && (TestPlague || world.minute < t.plagueUntil);

        /// <summary>Called when the plague comes to a town: how much fewer die where there is medicine and a hospital, and
        /// ships held at anchor where trade comes by sea.</summary>
        float PlagueStruck(Tribe t, float lost)
        {
            t.plagueUntil = world.minute + 40L * World.MinutesPerDay;
            if (TribeHas(t.id, Idea.Medicine)) lost *= 0.85f;
            if (t.hospital) lost *= 0.7f;
            bool bySea = TradeRoutes.Any(r => r.Item1 == t.id || r.Item2 == t.id);
            if (bySea && t.era >= Era.IronAge)
            {
                t.quarantineUntil = t.plagueUntil;
                if (!t.quarantined)
                {
                    t.quarantined = true;
                    chronicle.Add(world, EventKind.Tribe, $"Ships coming to {t.name} must now lie at anchor for forty days before anyone may land. The plague came by sea once; it will not again.", null, t.home);
                }
            }
            return lost;
        }

        void YearlyMedicine()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                if (!t.hospital && t.era >= Era.IronAge && t.townsfolk >= 400f && TribeHas(t.id, Idea.Medicine) && TribeHas(t.id, Idea.Masonry) && rng.Chance(0.3f))
                {
                    t.hospital = true; HospitalsBuilt++;
                    chronicle.Add(world, EventKind.Milestone, $"{t.name} built its first hospital: a long hall of beds, where healers look after the sick of the whole town.", null, t.home);
                }
                if (!t.vaccinated && TribeHas(t.id, Idea.Vaccines) && t.townsfolk >= 100f)
                {
                    t.vaccinated = true;
                    chronicle.Add(world, EventKind.Milestone, $"Doctors of {t.name} went from house to house with the new vaccine. The pox that used to take one child in ten takes almost none now.", null, t.home);
                }
            }
        }

        // ------------------------------------------------------------ weather at its worst

        /// <summary>Every hour, after the ordinary weather: a hurricane, heatwave or blizzard in progress holds the sky.</summary>
        void TickExtremes()
        {
            if (world.minute % 60 != 5) return;
            if (world.minute < world.hurricaneUntil)
            {
                world.raining = true; world.storm = true; world.rainHours = Math.Max(world.rainHours, 2f);
                world.wind = 1f; world.runoff += 1.5f;
            }
            else if (world.hurricaneUntil > 0 && world.minute - world.hurricaneUntil < 60) HurricaneEnds();
            if (world.minute < world.blizzardUntil) { world.raining = true; world.storm = true; world.rainHours = Math.Max(world.rainHours, 2f); world.wind = Math.Max(world.wind, 0.85f); world.snow = Math.Min(1f, world.snow + 0.06f); }
            if (world.heatUntil > 0 && world.minute >= world.heatUntil && world.minute - world.heatUntil < 60)
                chronicle.Add(world, EventKind.Nature, "The heat has broken at last. A cool wind came in from the sea in the night.");
            // a drought that goes on: the rivers shrink
            if (world.minute % World.MinutesPerDay == 5)
            {
                world.droughtDays = world.drought && !world.raining ? world.droughtDays + 1 : Math.Max(0, world.droughtDays - 3);
                if (world.droughtDays == 45 && world.rivers.Count > 0)
                {
                    RiverDroughts++;
                    var near = tribes.Where(t => !t.extinct).OrderBy(t => world.rivers.Min(rv => rv.path.Min(q => Vec2.SqrDist(q, t.home)))).FirstOrDefault();
                    chronicle.Add(world, EventKind.Nature, near != null ? $"The river by {near.name} has shrunk to a trickle between cracked mud banks. The fish die in the last pools." : "The rivers have shrunk to a trickle between cracked mud banks.", null, near?.home ?? world.caveEntrance);
                }
            }
        }

        static readonly string[] stormNames = { "Ariadne", "Boreas", "Calypso", "Daphne", "Electra", "Phoebe", "Helios", "Iris", "Kallisto", "Leto", "Medea", "Nereus" };

        void YearlyExtremes()
        {
            // a hurricane in late summer, a few times a century
            if (rng.Chance(0.05f) && world.hurricaneUntil < world.minute)
            {
                int day = 180 + rng.Range(0, 50);
                long start = ((world.Year - 1) * (long)World.DaysPerYear + day) * World.MinutesPerDay + rng.Range(0, World.MinutesPerDay);
                if (start > world.minute) { world.hurricaneAt = start; }
            }
            // a heatwave in a hot summer
            if (rng.Chance(0.15f)) world.heatAt = ((world.Year - 1) * (long)World.DaysPerYear + 110 + rng.Range(0, 60)) * World.MinutesPerDay + 10 * 60;
            // a blizzard in deep winter
            if (rng.Chance(0.18f)) world.blizzardAt = ((world.Year - 1) * (long)World.DaysPerYear + 300 + rng.Range(0, 40)) * World.MinutesPerDay + rng.Range(0, World.MinutesPerDay);
        }

        void DailyExtremes()
        {
            long m = world.minute;
            if (world.hurricaneAt > 0 && m >= world.hurricaneAt) { world.hurricaneAt = 0; HurricaneBegins(); }
            if (world.heatAt > 0 && m >= world.heatAt) { world.heatAt = 0; HeatwaveBegins(); }
            if (world.blizzardAt > 0 && m >= world.blizzardAt) { world.blizzardAt = 0; BlizzardBegins(); }
        }

        public void HurricaneBegins()
        {
            Hurricanes++;
            world.hurricaneUntil = world.minute + 30 * 60;
            bool named = tribes.Any(t => !t.extinct && TribeHas(t.id, Idea.Radio));
            world.hurricaneName = named ? stormNames[(world.Year + Hurricanes) % stormNames.Length] : null;
            chronicle.Add(world, EventKind.Danger, named ? $"A hurricane is coming in from the sea. They have named it {world.hurricaneName}, and the radio tells everyone to stay indoors." : "A great storm is coming in from the sea. The sky has gone green-black and the trees are bending to the ground.");
            foreach (var p in alivePeople) { p.fear = Math.Max(p.fear, 0.5f); p.Think(world.minute, "The wind! Hold on to something, get inside!", "hurricane" + world.Day); }
        }

        void HurricaneEnds()
        {
            world.hurricaneUntil = 0;
            // damage along the coasts: homes, fields, the towns
            int fallen = 0;
            foreach (var n in world.nodes)
            {
                if (!n.alive || n.kind != NodeKind.Tree || !rng.Chance(0.04f)) continue;
                bool coast = false; for (int k = 0; k < 6 && !coast; k++) coast = world.IsWaterAt(n.pos + new Vec2((float)Math.Cos(k * 1.05f), (float)Math.Sin(k * 1.05f)) * 120f);
                if (!coast) continue;
                n.alive = false; fallen++;
            }
            foreach (var s in world.structures) if (rng.Chance(0.5f)) s.condition = Math.Max(0.15f, s.condition - rng.Range(0.1f, 0.4f));
            float total = 0f;
            foreach (var t in tribes)
            {
                if (t.extinct || t.townsfolk < 50f) continue;
                float lost = t.townsfolk * (TribeHas(t.id, Idea.Radio) ? 0.0005f : 0.003f); t.townsfolk -= lost; total += lost;
                MarkLoss(t, "storm", (int)lost);
            }
            chronicle.Add(world, EventKind.Nature, world.hurricaneName != null
                ? $"{world.hurricaneName} has passed. Roofs are gone, {fallen} trees lie across the land{(total >= 1f ? $", and about {(int)total:N0} people died" : "")}."
                : $"The great storm has passed. Roofs are gone and {fallen} trees lie across the land{(total >= 1f ? $"; about {(int)total:N0} people died" : "")}.");
            world.lastStormDay = world.Day;
        }

        public void HeatwaveBegins()
        {
            Heatwaves++;
            world.heatUntil = world.minute + 7L * World.MinutesPerDay;
            chronicle.Add(world, EventKind.Nature, "A heatwave: day after day the sun beats down and the nights bring no cool. The old and the little ones suffer most.");
            foreach (var t in tribes)
            {
                if (t.extinct || t.townsfolk < 50f) continue;
                float lost = t.townsfolk * (TribeHas(t.id, Idea.Electricity) ? 0.0003f : 0.0015f); t.townsfolk -= lost;
            }
            foreach (var p in alivePeople) p.Think(world.minute, "So hot. Even the shade is hot. Water, more water.", "heat" + world.Day);
        }

        public void BlizzardBegins()
        {
            Blizzards++;
            world.blizzardUntil = world.minute + 40 * 60;
            var roads = tribes.FirstOrDefault(t => !t.extinct && t.era >= Era.Industry);
            chronicle.Add(world, EventKind.Nature, roads != null
                ? $"A blizzard closed every road to {roads.name}. The trains stopped in the drifts and the town was cut off for days."
                : "A blizzard: the snow came sideways for two days and nights, and drifts rose to the roofs.");
            foreach (var p in alivePeople) p.Think(world.minute, "Snow everywhere, I can't see my hand. Stay by the fire.", "blizzard" + world.Day);
        }

        /// <summary>Extra warmth in a heatwave, extra cold in a blizzard (World.TemperatureAt adds it).</summary>
        public static float ExtremeTemperature(World w) => w.minute < w.heatUntil ? 7f : w.minute < w.blizzardUntil ? -6f : 0f;

        // ------------------------------------------------------------ the yearly and daily rounds

        void YearlyRound7()
        {
            YearlyMedicine();
            YearlyExtremes();
        }
    }
}
