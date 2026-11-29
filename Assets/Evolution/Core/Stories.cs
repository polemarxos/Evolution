using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// The small dramas of a band: close friendships and old grudges, quarrels that come to blows, jealousy between
    /// partners, challenges for the leadership, and marriages that join two bands.
    /// </summary>
    public partial class Simulation
    {
        readonly HashSet<long> toldPairs = new HashSet<long>();
        static long Pair(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        static readonly string[] quarrelOver = { "a share of the meat", "the warmest place by the fire", "who should go to fetch water", "a broken spear", "an insult", "a lost flint" };

        void DailyStories()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var adults = Members(t.id).Where(p => p.alive && p.AgeYears >= 14).ToList();
                if (adults.Count < 2) continue;

                // friendships and grudges that have grown over the months
                foreach (var a in adults)
                    foreach (var kv in a.affinity)
                    {
                        if (kv.Key <= a.id) continue;
                        var b = Get(kv.Key);
                        if (b == null || !b.alive || b.tribe != t.id || b.id == a.partnerId) continue;
                        float both = (kv.Value + b.Affinity(a.id)) * 0.5f;
                        long key = Pair(a.id, b.id);
                        if (both > 0.8f && world.Day > 150 && Kinship(a, b) < 0.2f && toldPairs.Add(key * 2))
                        {
                            chronicle.Add(world, EventKind.Bond, $"{a.name} and {b.name} have become close friends.", a);
                            a.Think(world.minute, $"{b.name} is like a brother to me. We hunt and laugh together.", "friend" + b.id);
                        }
                        else if (both < -0.5f && toldPairs.Add(key * 2 + 1))
                            chronicle.Add(world, EventKind.Tribe, $"{a.name} and {b.name} cannot stand each other.", a);
                    }

                // a quarrel: proud, short-tempered people clash; now and then it comes to blows
                if (rng.Chance(0.004f + adults.Count * 0.0004f))
                {
                    var a = rng.Pick(adults); var b = rng.Pick(adults);
                    if (a != b && a.genes.sociability + b.genes.sociability < 0.9f + rng.Value() * 0.4f)
                    {
                        string over = rng.Pick(quarrelOver);
                        a.AddAffinity(b.id, -0.25f); b.AddAffinity(a.id, -0.25f);
                        a.anger = Math.Min(1f, a.anger + 0.5f); b.anger = Math.Min(1f, b.anger + 0.5f);
                        a.React("anger"); b.React("anger");
                        bool blows = rng.Chance(0.12f + (a.genes.strength + b.genes.strength) * 0.06f);
                        if (blows)
                        {
                            var loser = a.genes.strength + rng.Value() * 0.4f < b.genes.strength + rng.Value() * 0.4f ? a : b;
                            loser.injury = Math.Min(1f, loser.injury + rng.Range(0.08f, 0.25f));
                            chronicle.Add(world, EventKind.Tribe, $"{a.name} and {b.name} came to blows over {over}.", a);
                            loser.Think(world.minute, "My face aches. I will not forget this.", "fight");
                            // with laws, the one who struck first answers for it before the others
                            if (TribeHas(t.id, Idea.Laws))
                            {
                                var culprit = loser == a ? b : a;
                                culprit.offences++;
                                if (culprit.offences >= 3 && adults.Count > 8)
                                {
                                    // the band sends a repeat offender away to live alone for a season
                                    culprit.exiledUntil = world.Day + 90;
                                    culprit.mood = Math.Max(0f, culprit.mood - 0.4f);
                                    chronicle.Add(world, EventKind.Tribe, $"By the law of {t.name}, {culprit.name} was sent away for a season for fighting again.", culprit);
                                    culprit.Think(world.minute, "They sent me away. Alone in the wild... I must change.", "exiled");
                                    culprit.offences = 0;
                                }
                                else
                                {
                                    // a fine: food or a tool given to the one who was hurt
                                    foreach (var it in new[] { Item.CookedMeat, Item.RawMeat, Item.Bread, Item.Fish, Item.SharpFlake, Item.Spear })
                                        if (culprit.Remove(it)) { loser.Add(it); break; }
                                    chronicle.Add(world, EventKind.Tribe, $"By the law of {t.name}, {culprit.name} had to make amends to {loser.name}.", culprit);
                                }
                            }
                        }
                        else a.Think(world.minute, $"{b.name} and I shouted at each other over {over}.", "quarrel");
                    }
                }

                // jealousy: a partner seen laughing too often with someone else
                foreach (var p in adults)
                {
                    if (p.partnerId < 0 || !rng.Chance(0.02f)) continue;
                    var q = Get(p.partnerId);
                    if (q == null || !q.alive) continue;
                    Person rival = null; float best = 0.65f;
                    foreach (var kv in q.affinity)
                    {
                        var r = Get(kv.Key);
                        if (r == null || !r.alive || r == p || r.tribe != q.tribe || r.sex == q.sex || r.AgeYears < 15 || kv.Value <= best || kv.Value <= q.Affinity(p.id) || Kinship(q, r) > 0.1f) continue;
                        best = kv.Value; rival = r;
                    }
                    if (rival == null || Vec2.SqrDist(q.pos, rival.pos) > 20f * 20f) continue;
                    p.AddAffinity(rival.id, -0.3f); p.anger = Math.Min(1f, p.anger + 0.4f);
                    p.Think(world.minute, $"Why does {q.name} laugh with {rival.name} like that?", "jealous" + rival.id);
                    if (!toldPairs.Add(Pair(p.id, rival.id) * 4 + 3)) continue;
                    chronicle.Add(world, EventKind.Bond, $"{p.name} is jealous of {rival.name}.", p);
                    // a couple that has grown cold can break apart
                    if (q.Affinity(p.id) < 0.15f && rival.partnerId < 0 && rng.Chance(0.4f))
                    {
                        p.partnerId = -1; q.partnerId = -1;
                        p.grief = Math.Min(1f, p.grief + 0.5f);
                        Bond(q, rival, false);
                        chronicle.Add(world, EventKind.Bond, $"{q.name} left {p.name} and now lives with {rival.name}.", q);
                    }
                }

                // a challenge for the leadership, once in a while
                var leader = Get(t.leaderId);
                if (leader != null && leader.alive && adults.Count >= 6 && rng.Chance(0.004f))
                {
                    var challenger = adults.Where(p => p != leader && p.AgeYears >= 20 && p.AgeYears <= 50)
                                           .OrderByDescending(p => p.genes.strength + (1f - p.genes.sociability) * 0.5f + p.discoveries * 0.1f + rng.Value() * 0.3f).FirstOrDefault();
                    if (challenger != null)
                    {
                        float Support(Person who) { float s = 0f; foreach (var o in adults) if (o != who) s += o.Affinity(who.id); return s + who.genes.strength * 0.8f + rng.Value() * 0.8f; }
                        float sc = Support(challenger), sl = Support(leader) + 0.3f;
                        if (sc > sl)
                        {
                            t.leaderId = challenger.id;
                            leader.anger = Math.Min(1f, leader.anger + 0.6f); leader.AddAffinity(challenger.id, -0.4f);
                            chronicle.Add(world, EventKind.Tribe, $"{challenger.name} challenged {leader.name} and now leads {t.name}.", challenger);
                            challenger.Think(world.minute, "They chose me. Now I must lead them well.", "leader");
                        }
                        else
                        {
                            challenger.AddAffinity(leader.id, -0.3f); challenger.anger = Math.Min(1f, challenger.anger + 0.5f);
                            chronicle.Add(world, EventKind.Tribe, $"{challenger.name} challenged {leader.name} for the leadership of {t.name}, but the others stood by {leader.name}.", challenger);
                        }
                    }
                }
            }
        }

        /// <summary>When two friendly bands meet, a young man and woman may choose each other; one goes to live with the other's people.</summary>
        void MaybeMarryAcross(Tribe a, Tribe b)
        {
            if (Attitude(a.id, b.id) < 0.25f || !rng.Chance(0.35f)) return;
            Person Single(Tribe t, Sex s) => Members(t.id).Where(p => p.alive && p.sex == s && p.partnerId < 0 && p.AgeYears >= 16 && p.AgeYears <= 35).OrderBy(_ => rng.Value()).FirstOrDefault();
            bool womanFromA = rng.Chance(0.5f);
            var w = Single(womanFromA ? a : b, Sex.Female);
            var m = Single(womanFromA ? b : a, Sex.Male);
            if (w == null || m == null) return;
            // most often the one from the smaller band moves to the bigger one
            Person mover = Members(w.tribe).Count < Members(m.tribe).Count ? w : m;
            Person stay = mover == w ? m : w;
            var from = TribeOf(mover); var to = TribeOf(stay);
            if (Members(from.id).Count <= 2) return;      // never empty a band
            mover.tribe = to.id;
            mover.pos = to.home;
            mover.action = new PersonAction { kind = ActionKind.Idle, target = to.home };
            foreach (var n in stay.knownNodes) mover.knownNodes.Add(n);
            membersMinute = -1;
            Bond(w, m, false);
            ChangeAttitude(a.id, b.id, 0.15f);
            chronicle.Add(world, EventKind.Bond, $"{mover.name} of {from.name} married {stay.name} of {to.name} and went to live with {to.name}.", mover);
            mover.Think(world.minute, $"New faces, new words. But {stay.name} is here.", "married");
        }
    }
}
