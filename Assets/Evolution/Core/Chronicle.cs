using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    public enum EventKind : byte { Info, Birth, Death, Discovery, Learned, Lost, Bond, Danger, Milestone, Nature, Tribe, Language, Belief, War }

    [Serializable]
    public class ChronicleEntry
    {
        public long minute;
        public int year, day;
        public EventKind kind;
        public string text;
        public int personId = -1;
        public Vec2 where;
    }

    /// <summary>The history of the people, as the observer sees it.</summary>
    public class Chronicle
    {
        public readonly List<ChronicleEntry> entries = new List<ChronicleEntry>();
        public readonly List<(int year, int population, int ideas)> census = new List<(int, int, int)>();
        public event Action<ChronicleEntry> OnEntry;
        /// <summary>The big events, kept for the whole game for the timeline (saved, v17; the chronicle itself drops its oldest).</summary>
        public readonly List<ChronicleEntry> keep = new List<ChronicleEntry>();
        public static bool Keeps(EventKind k) => k == EventKind.Milestone || k == EventKind.War || k == EventKind.Danger;

        public void Add(World w, EventKind kind, string text, Person p = null, Vec2? where = null)
        {
            var e = new ChronicleEntry
            {
                minute = w.minute, year = w.Year, day = w.DayOfYear + 1, kind = kind, text = text,
                personId = p?.id ?? -1, where = where ?? (p != null ? p.pos : w.caveEntrance)
            };
            entries.Add(e);
            if (entries.Count > 5000) entries.RemoveRange(0, 1000);
            if (Keeps(kind)) { keep.Add(e); if (keep.Count > 1500) keep.RemoveRange(0, 300); }
            OnEntry?.Invoke(e);
        }
    }

    public static class Names
    {
        static readonly string[] femaleA = { "A", "E", "I", "Na", "La", "Mi", "Sa", "Ka", "Ri", "Te", "Yu", "Ho", "Ma", "Ne", "Shi", "Lu", "Wa", "Ze" };
        static readonly string[] femaleB = { "na", "ra", "la", "ya", "sha", "mi", "ri", "ka", "lia", "wen", "a", "e" };
        static readonly string[] maleA = { "To", "Ka", "Bo", "Ru", "Da", "Go", "Ha", "Mo", "Tu", "O", "Ur", "Gar", "Bar", "Ko", "Te", "Zo", "Dra", "Vo" };
        static readonly string[] maleB = { "m", "k", "n", "rok", "dan", "mak", "tun", "gor", "l", "ro", "ko", "rak" };

        public static string Make(Sex s, Rng r, ICollection<string> taken)
        {
            for (int i = 0; i < 60; i++)
            {
                string n = s == Sex.Female ? r.Pick(femaleA) + r.Pick(femaleB) : r.Pick(maleA) + r.Pick(maleB);
                if (n.Length >= 3 && !taken.Contains(n)) return n;
            }
            return (s == Sex.Female ? "Ala" : "Tor") + r.Range(2, 999);
        }
    }
}
