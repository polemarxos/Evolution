using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A figure in stone of someone remembered, or a monument to a great day.</summary>
    public class Statue { public Vec2 pos; public int year; public string name, title; public bool female, monument; public int personId = -1; }

    /// <summary>Round four: the faith of each people and its pilgrims and quarrels, statues of the remembered dead and
    /// monuments to great days, what a fever teaches the healers, and the rising sea against the low towns.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int Pilgrims, StatuesRaised, Schisms, SeaMoves;

        // ------------------------------------------------------------ faith

        /// <summary>The spirit the people pray to most: the one in their oldest story.</summary>
        public string Spirit(Tribe t)
        {
            if (t?.myths == null) return null;
            foreach (var m in t.myths) foreach (var sp in spirits) if (m.text.Contains(sp)) return sp;
            return null;
        }

        /// <summary>The shrine at the holy place grows with the age: 0 the stones alone, 1 a shrine, 2 a temple of columns.</summary>
        public static int TestShrine = -1;
        public int ShrineStage(Tribe t) => t == null || HolyPlace(t) == null ? -1 : TestShrine >= 0 ? TestShrine : t.era >= Era.IronAge ? 2 : t.era >= Era.BronzeAge ? 1 : 0;

        void YearlyFaith()
        {
            var live = tribes.Where(t => !t.extinct && Members(t.id).Count > 0).ToList();
            // a quarrel over the right way to worship the same spirit
            for (int i = 0; i < live.Count; i++)
                for (int j = i + 1; j < live.Count; j++)
                {
                    var a = live[i]; var b = live[j];
                    string sa = Spirit(a), sb = Spirit(b);
                    if (sa == null || sa != sb || a.faithWay != b.faithWay || Attitude(a.id, b.id) > -0.3f || !rng.Chance(0.15f)) continue;
                    b.faithWay = a.faithWay + 1 + rng.Range(0, 3);
                    Schisms++;
                    chronicle.Add(world, EventKind.Belief, $"{a.name} and {b.name} both pray to {sa}, but now each says the other does it wrong. Their ways have parted.", null, b.home);
                    ChangeAttitude(a.id, b.id, -0.1f);
                }
            // pilgrims: a few walk to the greatest shrine of their faith on the spring feast
            foreach (var t in live)
            {
                if (t.townsfolk > 50f || Spirit(t) == null) continue;
                var target = live.Where(o => o != t && Spirit(o) == Spirit(t) && o.faithWay == t.faithWay && ShrineStage(o) > Math.Max(0, ShrineStage(t)) && OnSameLand(t.home, o.home) && Vec2.Dist(t.home, o.home) < 3500f)
                                 .OrderByDescending(o => ShrineStage(o)).FirstOrDefault();
                if (target == null || !rng.Chance(0.6f)) continue;
                var holy = HolyPlace(target); if (holy == null) continue;
                t.pilgrimTo = holy.Value; t.pilgrimFrom = target.id; t.pilgrimUntil = world.minute + 5L * World.MinutesPerDay;
                int n = 0;
                foreach (var p in Members(t.id).Where(p => p.IsAdult && p.AgeYears < 60f && p.id != t.leaderId).OrderBy(_ => rng.Value()).Take(3)) { p.pilgrim = true; n++; p.Think(world.minute, $"I go on the long walk to the {(ShrineStage(target) == 2 ? "temple" : "shrine")} of {target.name}, to pray to {Spirit(t)}.", "pilgrim" + world.Year); }
                if (n == 0) continue;
                Pilgrims += n;
                chronicle.Add(world, EventKind.Belief, $"{n} pilgrims set out from {t.name} for the {(ShrineStage(target) == 2 ? "temple" : "shrine")} of {target.name}.", null, t.home);
            }
        }

        /// <summary>A pilgrim's day: walk to the far shrine, pray there, come home.</summary>
        public bool PilgrimTarget(Person p, out Vec2 to, out string why)
        {
            to = default; why = null;
            if (!p.pilgrim) return false;
            var t = TribeOf(p);
            if (t == null || world.minute > t.pilgrimUntil) { p.pilgrim = false; return false; }
            to = t.pilgrimTo + new Vec2((p.id % 5) - 2f, (p.id % 3) - 1f) * 1.5f;
            var far = t.pilgrimFrom >= 0 && t.pilgrimFrom < tribes.Count ? tribes[t.pilgrimFrom].name : "them";
            why = Vec2.Dist(p.pos, to) < 15f ? $"At the holy place of {far} at last. I pray for all of us at home." : "The long road to the holy place. My feet hurt, but I go on.";
            return true;
        }

        // ------------------------------------------------------------ statues and monuments

        /// <summary>When someone the people called by a great name dies — a healer, a teacher, the wise — and the people
        /// know how to work stone, they raise a statue of them by the home.</summary>
        void MaybeStatue(Person p)
        {
            var t = TribeOf(p);
            if (t == null || t.extinct || t.era < Era.BronzeAge || !TribeHas(t.id, Idea.Masonry)) return;
            bool ruler = t.rule == Rule.Kingdom && (t.dynastyId == p.id || p.id == t.leaderId);
            if (string.IsNullOrEmpty(p.epithet) && !ruler) return;
            if (!ruler && p.epithet == "Old") return;
            t.statues ??= new List<Statue>();
            if (t.statues.Count(s => !s.monument) >= 6) return;
            string title = !string.IsNullOrEmpty(p.epithet) ? EpithetText(p.epithet, p.sex == Sex.Female) : Title(t, p);
            var at = StatueSpot(t, t.statues.Count);
            t.statues.Add(new Statue { pos = at, year = world.Year, name = p.name, title = title, female = p.sex == Sex.Female, personId = p.id });
            StatuesRaised++;
            chronicle.Add(world, EventKind.Tribe, $"{t.name} raised a statue of {p.name} {title}.", null, at);
        }

        /// <summary>A monument to a great day: the first flight, the first ones into space, the end of a war.</summary>
        public void RaiseMonument(Tribe t, string what)
        {
            if (t == null || t.extinct) return;
            t.statues ??= new List<Statue>();
            if (t.statues.Count(s => s.monument) >= 4 || t.statues.Any(s => s.monument && s.title == what)) return;
            var at = StatueSpot(t, t.statues.Count + 3);
            t.statues.Add(new Statue { pos = at, year = world.Year, title = what, monument = true });
            StatuesRaised++;
            chronicle.Add(world, EventKind.Tribe, $"{t.name} raised a monument to {what}.", null, at);
        }

        Vec2 StatueSpot(Tribe t, int i)
        {
            float r = t.townsfolk > 200f ? 60f + i * 9f : 16f + i * 2.5f;
            for (int k = 0; k < 24; k++)
            {
                float a = (i * 2.4f + k * 0.7f) % 6.283f;
                var q = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                if (world.IsWalkable(q) && !world.InCave(q)) return q;
            }
            return t.home + new Vec2(r, 0f);
        }

        // ------------------------------------------------------------ what a fever teaches

        /// <summary>Where a band that knows medicine keeps its fever-sick: a shelter a little way from the camp.</summary>
        public Vec2 SickHut(Tribe t)
        {
            var q = t.home + new Vec2(24f, -18f);
            for (int k = 0; k < 8 && (!world.IsWalkable(q) || world.InCave(q)); k++) q = t.home + new Vec2((float)Math.Cos(k * 0.8f), (float)Math.Sin(k * 0.8f)) * 24f;
            return q;
        }
        public static bool TestFever;
        public bool FeverShelter(Tribe t) => t != null && (TestFever || (epidemic && world.TemperatureAt(t.home) > 8f && t.townsfolk < 50f && TribeHas(t.id, Idea.Medicine))) && (TestFever || Members(t.id).Any(p => p.contagious && p.AgeYears >= 8f));

        void AfterFever()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                foreach (var h in Members(t.id).Where(p => p.alive && p.IsAdult && (p.role == Role.Healer || p.Knows(Idea.Medicine))))
                {
                    h.skills[Idea.Medicine] = Math.Min(1f, h.Skill(Idea.Medicine) + 0.08f);
                    if (!TribeHas(t.id, Idea.Herbalism) && t.era >= Era.BronzeAge && rng.Chance(0.25f))
                        Discover(h, Idea.Herbalism, "The ones who drank the yarrow and the willow lived. I will grow them by my door.", "{0} watched who lived through the fever and who did not, and learned which herbs heal");
                    h.Think(world.minute, "So many sick, and I could do so little. Next time I will know more.", "after-fever" + world.Year);
                }
            }
        }

        // ------------------------------------------------------------ the sea against the low towns

        void YearlySea()
        {
            float sea = World.SeaLevel + world.seaRise;
            foreach (var t in tribes)
            {
                if (t.extinct || world.seaRise < 0.25f) continue;
                if (world.HeightAt(t.home) > sea + 3f) continue;
                if (t.era >= Era.Industry && TribeHas(t.id, Idea.Concrete) || t.era >= Era.Modern)
                {
                    if (t.seawall) continue;
                    t.seawall = true;
                    chronicle.Add(world, EventKind.Nature, $"{t.name} built a sea wall of concrete to hold back the rising sea.", null, t.home);
                }
                else
                {
                    // move up: the nearest higher dry ground within a walk
                    Vec2 best = t.home; float bh = world.HeightAt(t.home);
                    for (int k = 0; k < 60; k++)
                    {
                        float a = k * 0.42f, d = 120f + (k % 6) * 90f;
                        var q = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                        if (!world.IsWalkable(q)) continue;
                        float h = world.HeightAt(q);
                        if (h > bh + 4f && h > sea + 6f) { bh = h; best = q; break; }
                    }
                    if (best.x == t.home.x && best.y == t.home.y) continue;
                    t.home = best; t.holySet = false; SeaMoves++;
                    chronicle.Add(world, EventKind.Nature, $"The sea took the lowest houses of {t.name}. They rebuilt on higher ground.", null, best);
                }
            }
        }
    }
}
