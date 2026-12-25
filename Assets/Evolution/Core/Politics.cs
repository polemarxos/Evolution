using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>How a people is ruled: a band follows whoever it trusts, then a chief, a crowned king or queen whose
    /// children rule after them, and in the end an assembly and a president chosen by vote.</summary>
    public enum Rule : byte { Band, Chiefdom, Kingdom, Republic }

    public partial class Simulation
    {
        /// <summary>What the people call their leader.</summary>
        public string Title(Tribe t, Person p)
        {
            if (t == null) return "leader";
            bool f = p != null && p.sex == Sex.Female;
            return t.rule switch
            {
                Rule.Chiefdom => "chief",
                Rule.Kingdom => f ? "queen" : "king",
                Rule.Republic => t.era >= Era.Industry ? "president" : "first of the assembly",
                _ => "leader"
            };
        }

        /// <summary>The leader's nature, which tilts what the tribe does: "warlike", "wise", "generous" or "steady".</summary>
        public string LeaderTrait(Tribe t)
        {
            var l = Get(t.leaderId);
            if (l == null || !l.alive) return "steady";
            if (l.genes.strength > 0.65f && l.genes.sociability < 0.45f) return "warlike";
            if (l.IQ > 112f) return "wise";
            if (l.genes.sociability > 0.7f) return "generous";
            return "steady";
        }

        /// <summary>The rule that fits a people's age and knowledge (new towns, old saves).</summary>
        public Rule RuleForAge(Tribe t) =>
            t.era >= Era.MillsAndPrint && TribeHas(t.id, Idea.Laws) && TribeHas(t.id, Idea.Printing) ? Rule.Republic
            : t.era >= Era.BronzeAge && TribeHas(t.id, Idea.Writing) ? Rule.Kingdom : t.era >= Era.NewStoneAge ? Rule.Chiefdom : Rule.Band;

        public bool HasLaw(Tribe t, string key) => t != null && t.laws != null && t.laws.Contains(key);

        static readonly (string key, string text, Era era, Rule rule)[] lawBook =
        {
            ("share", "in hard years the store is shared by all, and no family goes hungry alone", Era.NewStoneAge, Rule.Chiefdom),
            ("spring", "no one may kill a mother deer in spring", Era.NewStoneAge, Rule.Chiefdom),
            ("nofeud", "blood feuds are forbidden; quarrels go before the elders", Era.BronzeAge, Rule.Chiefdom),
            ("roads", "every family gives ten days a year to mend the roads", Era.IronAge, Rule.Kingdom),
            ("school", "every child must learn to read and count", Era.MillsAndPrint, Rule.Kingdom),
            ("vote", "every grown woman and man has a vote", Era.Industry, Rule.Republic),
            ("peace", "no war may be made without the vote of the assembly", Era.Industry, Rule.Republic),
            ("rest", "no one may be made to work more than six days in seven", Era.Industry, Rule.Republic),
        };

        /// <summary>Once a year: chiefs, crowns, revolutions and laws.</summary>
        void YearlyPolitics()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var folk = Members(t.id);
                var l = Get(t.leaderId);
                if (l == null || !l.alive || folk.Count == 0) continue;
                t.laws ??= new List<string>();
                switch (t.rule)
                {
                    case Rule.Band:
                        if (t.era >= Era.NewStoneAge && folk.Count >= 8)
                        {
                            t.rule = Rule.Chiefdom; t.ruleSince = world.Year;
                            chronicle.Add(world, EventKind.Tribe, $"{l.name} became the first chief of {t.name}.", l, t.home);
                            Ceremony(t, "chief", $"Today {l.name} becomes our chief. I will stand with the others.");
                            l.Think(world.minute, "They gave me the chief's staff. Their lives are in my hands now.", "chief");
                        }
                        break;
                    case Rule.Chiefdom:
                        if (t.era >= Era.BronzeAge && (TribeHas(t.id, Idea.Writing) || t.townsfolk > 300f))
                        {
                            t.rule = Rule.Kingdom; t.ruleSince = world.Year; t.dynastyId = l.id;
                            chronicle.Add(world, EventKind.Tribe, $"{l.name} was crowned {Title(t, l)} of {t.name}. Their children will rule after them.", l, t.home);
                            Ceremony(t, "crown", $"Today {l.name} is crowned. We all go to see it.");
                            l.Think(world.minute, "A crown is heavy. My children will wear it after me.", "crowned");
                        }
                        break;
                    case Rule.Kingdom:
                        if (t.era >= Era.MillsAndPrint && TribeHas(t.id, Idea.Laws) && TribeHas(t.id, Idea.Printing) && rng.Chance(0.12f))
                        {
                            float liked = folk.Where(p => p != l && p.IsAdult).Select(p => p.Affinity(l.id)).DefaultIfEmpty(0f).Average();
                            string who = Title(t, l);
                            t.rule = Rule.Republic; t.ruleSince = world.Year; t.dynastyId = -1;
                            if (liked < 0.15f)
                            {
                                chronicle.Add(world, EventKind.War, $"The people of {t.name} rose against {who} {l.name}. The crown was taken away, and an assembly chosen by the people rules now.", l, t.home);
                                foreach (var p in folk) if (p.IsAdult) p.Think(world.minute, p == l ? "They took my crown. Was I so hard on them?" : "No more kings! From now on we choose who leads us.", "revolution");
                            }
                            else
                            {
                                chronicle.Add(world, EventKind.Tribe, $"{who} {l.name} gave up the power of the crown to an assembly chosen by the people of {t.name}.", l, t.home);
                                foreach (var p in folk) if (p.IsAdult) p.Think(world.minute, p == l ? "Let them choose for themselves now. It is time." : $"{l.name} gave the power to all of us. We will vote.", "reform");
                            }
                        }
                        break;
                }
                // now and then a new law
                if (t.rule >= Rule.Chiefdom && rng.Chance(0.12f))
                {
                    var can = lawBook.Where(x => x.era <= t.era && x.rule <= t.rule && !t.laws.Contains(x.key)).ToList();
                    if (can.Count > 0)
                    {
                        var law = can[rng.Range(0, can.Count)];
                        t.laws.Add(law.key);
                        chronicle.Add(world, EventKind.Tribe, $"{l.name} of {t.name} made a law: {law.text}.", l, t.home);
                    }
                }
            }
        }

        /// <summary>A day when everyone gathers at home: a chief named, a crown, an election won.</summary>
        void Ceremony(Tribe t, string kind, string thought)
        {
            t.ceremony = kind;
            long day = world.minute / World.MinutesPerDay;
            t.ceremonyUntil = (day + (world.HourOfDay > 15f ? 1 : 0)) * World.MinutesPerDay + 15 * 60;
            foreach (var p in Members(t.id)) if (p.id != t.leaderId && p.AgeYears >= 6) p.Think(world.minute, thought, "ceremony" + world.Year);
        }

        public bool InCeremony(Tribe t) => t != null && t.ceremony != null && world.minute < t.ceremonyUntil && world.minute > t.ceremonyUntil - 7 * 60;

        /// <summary>The heir of a kingdom: the eldest grown child of the dead ruler, then a brother or sister.</summary>
        Person Heir(Tribe t, Person old)
        {
            if (old == null) return null;
            var folk = Members(t.id);
            var kid = folk.Where(p => p.alive && p.AgeYears >= 16f && (p.motherId == old.id || p.fatherId == old.id)).OrderByDescending(p => p.AgeYears).FirstOrDefault();
            if (kid != null) return kid;
            return folk.Where(p => p.alive && p.AgeYears >= 16f && p != old && ((p.motherId >= 0 && p.motherId == old.motherId) || (p.fatherId >= 0 && p.fatherId == old.fatherId))).OrderByDescending(p => p.AgeYears).FirstOrDefault();
        }

        /// <summary>In a kingdom the crown passes in the family; returns true if this decided the leader.</summary>
        bool KingdomSuccession(Tribe t)
        {
            if (t.rule != Rule.Kingdom) return false;
            var old = Get(t.leaderId);
            if (old != null && old.alive && old.tribe == t.id && old.AgeYears < 78f) return true;      // the crown is for life
            var heir = Heir(t, old);
            string oldName = old?.name ?? "the old ruler";
            if (heir != null)
            {
                t.leaderId = heir.id;
                chronicle.Add(world, EventKind.Tribe, old != null && old.alive
                    ? $"{oldName}, too old to rule, gave the crown of {t.name} to {heir.name}."
                    : $"{oldName} is dead. {heir.name} was crowned {Title(t, heir)} of {t.name}.", heir, t.home);
                Ceremony(t, "crown", $"Today {heir.name} is crowned. We all go to see it.");
                heir.Think(world.minute, $"I wear my {(heir.motherId == old?.id || heir.fatherId == old?.id ? "parent's" : "family's")} crown now. I must be worthy of it.", "crowned");
                return true;
            }
            return false;      // no heir: the people choose, and a new house begins
        }
    }
}
