using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Culture that lasts and changes: each band's feasts get names in its own words and come back every year; the old
    /// stories drift in the retelling (a new spirit, a new teller) and a band that splits off soon tells them its own
    /// way; a holy place on the high ground near home where the old ones greet the sun; and musicians who play for the
    /// dancers, on the instruments of their age.
    /// </summary>
    public partial class Simulation
    {
        /// <summary>The name a band gives a feast day, in its own words (empty if it has no feast that day).</summary>
        public string FeastName(Tribe t, int dayOfYear)
        {
            string key = dayOfYear == 45 ? "sun" : dayOfYear == 135 ? "fire" : dayOfYear == 225 ? "deer" : dayOfYear == 315 ? "moon" : dayOfYear == 262 ? "seed" : null;
            if (key == null) return "";
            var w = t.lexicon.SoundFor(key);
            return w != null ? $"\"{w}\"" : key == "sun" ? "the returning sun" : key == "fire" ? "the spring fire" : key == "deer" ? "the summer hunt" : key == "moon" ? "the long night" : "the harvest";
        }

        /// <summary>For the visual test: every band has its holy place.</summary>
        public static bool TestHoly;

        /// <summary>The high ground near home that a band with myths holds sacred (null if none yet).</summary>
        public Vec2? HolyPlace(Tribe t)
        {
            if (t.extinct || (!TestHoly && (t.era < Era.NewStoneAge || !TribeHas(t.id, Idea.Myths)))) return null;
            if (t.holySet && t.holyFor.x == t.home.x && t.holyFor.y == t.home.y) return t.holy;
            // the highest open ground 120-320 m from home, the same every time for the same home
            var r = new Rng(t.id * 7349 + (int)t.home.x * 13 + (int)t.home.y);
            Vec2 best = t.home; float bh = float.MinValue;
            for (int i = 0; i < 120; i++)
            {
                float a = (float)(r.Value() * Math.PI * 2), d = 120f + r.Value() * 200f;
                var q = t.home + new Vec2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                if (!world.IsWalkable(q) || world.InCave(q)) continue;
                float h = world.HeightAt(q);
                // high, but level enough to stand a ring of stones or a temple on (not a sharp peak)
                float slope = 0f;
                for (int k = 0; k < 4; k++) slope = Math.Max(slope, Math.Abs(world.HeightAt(q + new Vec2((float)Math.Cos(k * 1.571f), (float)Math.Sin(k * 1.571f)) * 6f) - h));
                h -= slope * 6f;
                if (h > bh) { bh = h; best = q; }
            }
            t.holy = best; t.holyFor = t.home; t.holySet = true;
            return best;
        }

        /// <summary>The story drifts: another spirit, the same tale. Returns the new text (null if nothing changed).</summary>
        string DriftMyth(Myth m)
        {
            foreach (var sp in spirits)
            {
                if (!m.text.Contains(sp)) continue;
                string other = sp;
                for (int k = 0; k < 6 && other == sp; k++) other = rng.Pick(spirits);
                if (other == sp) return null;
                m.text = m.text.Replace(sp, other);
                m.year = world.Year;
                return m.text;
            }
            return null;
        }

        void YearlyCulture()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.myths.Count == 0 || !rng.Chance(0.3f)) continue;
                var old = t.myths.Where(m => world.Year - m.year >= 25).ToList();
                if (old.Count == 0) continue;
                var m = rng.Pick(old);
                var text = DriftMyth(m);
                if (text != null) chronicle.Add(world, EventKind.Belief, $"In {t.name}, the story \"{m.title}\" is told differently now — {text}", Members(t.id).FirstOrDefault(p => p.alive));
            }
        }

        /// <summary>A band that has just split off tells one of the old stories its own way.</summary>
        void SplitBeliefs(Tribe from, Tribe nt)
        {
            if (nt.myths.Count == 0) return;
            // the new band gets its own copies, so the drift doesn't change the old band's stories too
            for (int i = 0; i < nt.myths.Count; i++) { var m = nt.myths[i]; nt.myths[i] = new Myth { title = m.title, text = m.text, year = m.year, tellerId = m.tellerId }; }
            var pick = rng.Pick(nt.myths);
            var text = DriftMyth(pick);
            if (text != null) chronicle.Add(world, EventKind.Belief, $"{nt.name} tell the story \"{pick.title}\" their own way — {text}", Members(nt.id).FirstOrDefault(p => p.alive));
        }

        /// <summary>What a musician thinks while playing, by the age.</summary>
        public static string MusicThought(Era e) => e <= Era.NewStoneAge ? "I play: the drum, and the bone flute after it." : e <= Era.IronAge ? "I play the lyre, and they dance to it." : e <= Era.MillsAndPrint ? "I play the fiddle, faster and faster." : e <= Era.EnginesAndWires ? "I play the accordion. Everyone knows this tune." : e <= Era.Information ? "I play the guitar. They sing along." : "I play the light-strings. The music is everywhere.";

        /// <summary>The two who play for the dancers at a feast: the first two grown-ups there who know music.</summary>
        public bool IsMusician(Person p)
        {
            if (p.festiveUntil <= world.minute || !p.IsAdult || !p.Knows(Idea.Music)) return false;
            int n = 0;
            foreach (var o in Members(p.tribe))
            {
                if (!o.alive || o.festiveUntil <= world.minute || !o.IsAdult || !o.Knows(Idea.Music) || Vec2.Dist(o.pos, TribeOf(p).home) > 80f) continue;
                if (o.id < p.id) n++;
            }
            return n < 2;
        }
    }
}
