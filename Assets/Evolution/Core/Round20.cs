using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    /// <summary>Round twenty: a person's day in town written down as it happens (school, work, the market, home), and
    /// the clock for the new town scenes: the doctor's rounds and the hospital, holidays at the seaside, the old folk
    /// of the town. No dice.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int DayNotes;
        /// <summary>For the visual test: every round-20 scene shows whatever the hour.</summary>
        public static bool TestShow20;

        bool Summer => world.DayOfYear >= 150 && world.DayOfYear <= 250;
        public bool SeasideDay(Tribe t) => TestShow20 || (t != null && t.era >= Era.MillsAndPrint && t.townsfolk >= 200f && Summer && world.HourOfDay > 9.5f && world.HourOfDay < 18.5f && !world.raining);
        public bool PierOpen(Tribe t) => TestShow20 || (t != null && t.era >= Era.Industry && t.townsfolk >= 500f && Summer && world.HourOfDay > 10f && world.HourOfDay < 22f);
        public bool DoctorRounds(Tribe t) => TestShow20 || (t != null && t.medicine >= 1 && world.Day % 7 < 6 && world.HourOfDay > 8.5f && world.HourOfDay < 12.5f);
        public bool WardOpen(Tribe t) => TestShow20 || (t != null && t.medicine >= 3);
        public bool CardGame(Tribe t) => TestShow20 || (t != null && t.townsfolk >= 80f && world.HourOfDay > 10f && world.HourOfDay < 20f);
        public bool TeaDance(Tribe t) => TestShow20 || (t != null && t.townsfolk >= 500f && world.Day % 7 == 3 && world.HourOfDay > 14.5f && world.HourOfDay < 17.5f);

        /// <summary>Where a person is going, in a few words, for their day in town.</summary>
        static string DayPlace(Person p, PersonAction a)
        {
            string why = a.reason ?? "";
            switch (a.kind)
            {
                case ActionKind.Work:
                    return p.role switch
                    {
                        Role.Healer => "the clinic", Role.Smith or Role.Builder or Role.Toolmaker => "the works", Role.Farmer => "the fields",
                        Role.Elder => "teaching at the school", Role.Trader => "the shop", _ => "work"
                    };
                case ActionKind.School: return p.AgeYears < 6 ? "kindergarten" : "school";
                case ActionKind.Shop: return why.Contains("Market") ? "the market" : "the shops";
                case ActionKind.Leisure:
                    return why.Contains("park") || why.Contains("Park") ? "the park" : why.Contains("café") || why.Contains("coffee") ? "the café"
                        : why.Contains("beach") || why.Contains("sea") ? "the beach" : why.Contains("walk") ? "a walk" : "out with friends";
                case ActionKind.Sleep: return "home, asleep";
                case ActionKind.Eat: case ActionKind.Cook: return "home, a meal";
                case ActionKind.GoHome: return "home";
                case ActionKind.Socialize: return "with friends";
                case ActionKind.Dance: return "dancing";
                case ActionKind.Heal: return "looking after the sick";
                case ActionKind.CareForChild: return "with the children";
                default: return null;
            }
        }

        /// <summary>Called when someone in a town takes up something new: their day so far gets a line.</summary>
        void NoteDay(Person p, PersonAction a)
        {
            var t = TribeOf(p); if (!InTown(t)) return;
            string where = DayPlace(p, a); if (where == null) return;
            int day = (int)world.Day;
            p.dayLog ??= new List<(int, string)>();
            if (p.dayOf != day) { p.dayOf = day; p.dayLog.Clear(); }
            if (p.dayLog.Count > 0 && p.dayLog[p.dayLog.Count - 1].where == where) return;
            if (p.dayLog.Count >= 16) p.dayLog.RemoveAt(0);
            p.dayLog.Add(((int)(world.minute % World.MinutesPerDay), where)); DayNotes++;
        }

        /// <summary>Today in town for this person: "08:02 school · 14:31 home …", or null when there is nothing yet.</summary>
        public string DayInTown(Person p)
        {
            if (p == null || p.dayLog == null || p.dayOf != (int)world.Day || p.dayLog.Count == 0) return null;
            var parts = new List<string>();
            foreach (var (m, w) in p.dayLog) parts.Add($"{m / 60:00}:{m % 60:00} {w}");
            return string.Join(" · ", parts);
        }
    }
}
