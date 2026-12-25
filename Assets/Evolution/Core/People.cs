using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Lives in more depth: courting before a couple forms (walks in the evening, small gifts, and sometimes a no and a
    /// broken heart), grudges that pass to the children as family feuds and are now and then made up, apprentices who
    /// attach themselves to a master of a craft and learn at their side, and best friends who seek each other out.
    /// </summary>
    public partial class Simulation
    {
        static readonly (Idea idea, string title)[] crafts =
        {
            (Idea.Knapping, "flint-knapper"), (Idea.Pottery, "potter"), (Idea.Weaving, "weaver"), (Idea.Metalwork, "metalworker"),
            (Idea.Ironworking, "smith"), (Idea.Masonry, "mason"), (Idea.Medicine, "healer"), (Idea.Herbalism, "herbalist"),
            (Idea.Hunting, "hunter"), (Idea.Boats, "boat-builder"), (Idea.Baking, "baker"), (Idea.Writing, "scribe"),
        };
        public static string CraftTitle(Idea i) { foreach (var c in crafts) if (c.idea == i) return c.title; return "master"; }

        // ---------------------------------------------------------------- courting

        /// <summary>Starts or carries on a courtship; true when a couple was formed.</summary>
        bool Court(Person a, List<Person> single)
        {
            if (world.Day < a.courtCool) return false;
            if (a.courting >= 0)
            {
                var b = Get(a.courting);
                if (b == null || !b.alive || b.partnerId >= 0) { a.courting = -1; return false; }
                // a little closer each day they spend near each other; a gift now and then
                if (Vec2.Dist(a.pos, b.pos) < 300f) { a.AddAffinity(b.id, 0.04f); b.AddAffinity(a.id, 0.03f + a.genes.sociability * 0.02f); }
                if (rng.Chance(0.12f))
                {
                    foreach (var it in new[] { Item.RedBerries, Item.BlueBerries, Item.Apples, Item.Hazelnuts, Item.CookedFish, Item.CookedMeat, Item.Bread })
                        if (a.Remove(it))
                        {
                            b.Add(it); b.AddAffinity(a.id, 0.1f);
                            b.Think(world.minute, $"{a.name} brought me something to eat. Just for me.", "gift" + a.id);
                            break;
                        }
                }
                if (world.Day - a.courtFrom < a.courtDays) return false;
                // the answer
                float yes = MathUtil.Clamp(0.5f + b.Affinity(a.id) * 0.6f + (b.loneliness - 0.3f) * 0.2f, 0.15f, 0.95f);
                a.courting = -1;
                if (rng.Chance(yes)) return true;
                a.courtCool = world.Day + 40 + rng.Range(0, 40);
                a.grief = Math.Min(1f, a.grief + 0.35f); a.mood = Math.Max(0f, a.mood - 0.2f);
                a.AddAffinity(b.id, -0.1f);
                chronicle.Add(world, EventKind.Bond, $"{b.name} turned {a.name} away.", a);
                a.Think(world.minute, $"{b.name} said no. Something in my chest hurts.", "refused" + b.id);
                b.Think(world.minute, $"I could not say yes to {a.name}. I hope {a.Pronoun} finds someone.", "refusing" + a.id);
                return false;
            }
            return false;
        }

        void BeginCourting(Person a, Person b)
        {
            a.courting = b.id; a.courtFrom = world.Day; a.courtDays = 5 + rng.Range(0, 14);
            a.Think(world.minute, $"I keep finding reasons to be near {b.name}.", "courting" + b.id);
            b.Think(world.minute, $"{a.name} keeps turning up wherever I am.", "courted" + a.id);
            if (toldPairs.Add(Pair(a.id, b.id) * 8 + 5)) chronicle.Add(world, EventKind.Bond, $"{a.name} has been courting {b.name}.", a);
        }

        // ---------------------------------------------------------------- the rest, once a day

        void DailyPeople()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var members = Members(t.id);
                // family feuds: a bitter grudge between two grown-ups sours their children on each other
                foreach (var a in members)
                {
                    if (!a.alive || !a.IsAdult) continue;
                    foreach (var kv in a.affinity)
                    {
                        if (kv.Key <= a.id || kv.Value > -0.55f) continue;
                        var b = Get(kv.Key);
                        if (b == null || !b.alive || b.Affinity(a.id) > -0.4f) continue;
                        long key = Pair(a.id, b.id) * 8 + 6;
                        // now and then, the old ones make it up: a shared hard time, or simply age
                        if ((a.AgeYears > 40f && b.AgeYears > 40f && rng.Chance(0.004f)) || (a.grief > 0.5f && b.grief > 0.5f && rng.Chance(0.03f)))
                        {
                            a.affinity[b.id] = 0.1f; b.affinity[a.id] = 0.1f;
                            chronicle.Add(world, EventKind.Bond, $"{a.name} and {b.name} made peace after years of bad blood.", a);
                            a.Think(world.minute, $"{b.name} and I sat together and spoke at last. It is over.", "peace" + b.id);
                            foreach (var k1 in members) if (k1.alive && (k1.motherId == a.id || k1.fatherId == a.id)) foreach (var k2 in members) if (k2.alive && (k2.motherId == b.id || k2.fatherId == b.id)) { k1.affinity[k2.id] = Math.Max(k1.Affinity(k2.id), 0f); k2.affinity[k1.id] = Math.Max(k2.Affinity(k1.id), 0f); }
                            continue;
                        }
                        if (!rng.Chance(0.05f) || HasLaw(TribeOf(a), "nofeud")) continue;      // the law sends quarrels to the elders
                        bool told = false;
                        foreach (var k1 in members)
                        {
                            if (!k1.alive || k1.AgeYears < 6f || (k1.motherId != a.id && k1.fatherId != a.id)) continue;
                            foreach (var k2 in members)
                            {
                                if (!k2.alive || k2.AgeYears < 6f || (k2.motherId != b.id && k2.fatherId != b.id)) continue;
                                k1.AddAffinity(k2.id, -0.15f); k2.AddAffinity(k1.id, -0.15f);
                                if (!told && toldPairs.Add(key)) { told = true; chronicle.Add(world, EventKind.Tribe, $"The families of {a.name} and {b.name} are feuding now.", a); }
                                if (rng.Chance(0.2f)) k1.Think(world.minute, $"Mother says {k2.name}'s family cannot be trusted.", "feud" + k2.id);
                            }
                        }
                    }
                }
                // apprentices: a youth attaches to the best at a craft they don't have yet
                foreach (var y in members)
                {
                    if (!y.alive || y.AgeYears < 11f || y.AgeYears >= 19f) continue;
                    if (y.masterId >= 0)
                    {
                        var m = Get(y.masterId);
                        if (m == null || !m.alive || m.tribe != y.tribe) { y.masterId = -1; continue; }
                        // a day at the master's side
                        float gain = 0.012f + m.Skill(y.masterCraft) * 0.02f;
                        if (!y.Knows(y.masterCraft)) Learn(y, y.masterCraft, 0.1f, $"as {m.name}'s apprentice");
                        else y.skills[y.masterCraft] = Math.Min(1f, y.skills[y.masterCraft] + gain);
                        y.AddAffinity(m.id, 0.01f); m.AddAffinity(y.id, 0.01f);
                        if (y.Skill(y.masterCraft) >= 0.6f)
                        {
                            string title = CraftTitle(y.masterCraft);
                            chronicle.Add(world, EventKind.Milestone, $"{y.name} is a {title} now, taught by {m.name}.", y);
                            m.Think(world.minute, $"{y.name} works as well as I do now. I am proud.", "apprentice-done" + y.id);
                            y.Think(world.minute, $"{m.name} says I have nothing more to learn from {(m.sex == Sex.Female ? "her" : "him")}. Not true... but I am ready.", "master-done");
                            y.masterId = -1; y.wasApprentice = true; m.masterOf = -1;
                        }
                        continue;
                    }
                    if (y.wasApprentice || !rng.Chance(0.03f)) continue;      // one apprenticeship in a life
                    Person best = null; Idea bestIdea = default; float bs = 0.55f;
                    foreach (var c in crafts)
                    {
                        if (y.Skill(c.idea) >= 0.3f) continue;
                        foreach (var m in members)
                        {
                            if (!m.alive || m == y || m.AgeYears < 22f || (m.masterOf >= 0 && Get(m.masterOf) != null && Get(m.masterOf).alive)) continue;
                            float s = m.Skill(c.idea) + y.Affinity(m.id) * 0.2f + (y.genes.curiosity - 0.5f) * 0.1f;
                            if (s > bs) { bs = s; best = m; bestIdea = c.idea; }
                        }
                    }
                    if (best == null) continue;
                    y.masterId = best.id; y.masterCraft = bestIdea; best.masterOf = y.id;
                    chronicle.Add(world, EventKind.Info, $"{y.name} became apprentice to {best.name}.", y);
                    y.Think(world.minute, $"{best.name} will teach me. I will watch every move of {(best.sex == Sex.Female ? "her" : "his")} hands.", "apprentice");
                }
            }
        }

        /// <summary>A grown-up's closest friend outside the family (null if none is that close).</summary>
        public Person BestFriend(Person p)
        {
            Person best = null; float bv = 0.75f;
            foreach (var kv in p.affinity)
            {
                if (kv.Value <= bv || kv.Key == p.partnerId) continue;
                var o = Get(kv.Key);
                if (o == null || !o.alive || o.tribe != p.tribe || o.AgeYears < 12f || Kinship(p, o) >= 0.2f) continue;
                bv = kv.Value; best = o;
            }
            return best;
        }
    }
}
