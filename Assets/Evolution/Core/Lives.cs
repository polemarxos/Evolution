using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Lives as stories: every chronicle line about someone goes into their own life story; deeds earn a name the
    /// band calls them by ("the Hunter", "the Healer"); the remarkable are remembered when they die and children are
    /// named after them; old grudges can end in peace.
    /// </summary>
    public partial class Simulation
    {
        static readonly HashSet<EventKind> lifeKinds = new HashSet<EventKind>
        { EventKind.Birth, EventKind.Death, EventKind.Discovery, EventKind.Bond, EventKind.Danger, EventKind.Milestone, EventKind.Tribe, EventKind.Belief, EventKind.War };

        /// <summary>English name for a deed-name; Greek uses the "|f" key for women.</summary>
        public static string EpithetText(string key, bool female)
        {
            switch (key)
            {
                case "Hunter": return female ? "the Huntress" : "the Hunter";
                case "Healer": return "the Healer";
                case "Wise": return "the Wise";
                case "Fearless": return "the Fearless";
                case "Teacher": return "the Teacher";
                case "Many": return female ? "Mother of Many" : "Father of Many";
                case "Scarred": return "the Scarred";
                case "Old": return "the Old";
            }
            return key;
        }

        /// <summary>Puts a chronicle line into the life story of the person it is about and of anyone else it names.</summary>
        public void RecordLife(ChronicleEntry e)
        {
            if (!lifeKinds.Contains(e.kind) || e.personId < 0) return;
            var subject = Get(e.personId);
            if (subject == null) return;
            AddLifeTo(subject, e);
            if (e.kind == EventKind.Birth && subject.ageDays < 2)
            {
                var m = Get(subject.motherId); if (m != null) AddLifeTo(m, e);
                var f = Get(subject.fatherId); if (f != null) AddLifeTo(f, e);
            }
            foreach (var o in alivePeople)
            {
                if (o == subject || !o.alive || o.tribe != subject.tribe || o.motherId == subject.id && e.kind == EventKind.Birth) continue;
                if (NamesIn(e.text, o.name)) AddLifeTo(o, e);
            }
            // a death is part of the story of the closest family
            if (e.kind == EventKind.Death && !subject.alive)
                foreach (var o in alivePeople)
                    if (o.alive && (o.partnerId == subject.id || o.motherId == subject.id || o.fatherId == subject.id || subject.motherId == o.id || subject.fatherId == o.id)) AddLifeTo(o, e);
        }

        static bool NamesIn(string text, string name)
        {
            int i = 0;
            while ((i = text.IndexOf(name, i, StringComparison.Ordinal)) >= 0)
            {
                bool before = i == 0 || !char.IsLetter(text[i - 1]);
                int end = i + name.Length;
                bool after = end >= text.Length || !char.IsLetter(text[end]);
                if (before && after) return true;
                i = end;
            }
            return false;
        }

        void AddLifeTo(Person p, ChronicleEntry e)
        {
            // age at the time of the entry (the entry may be older when a save from before life stories is read)
            long nowMinute = p.alive ? world.minute : (long)p.diedDay * World.MinutesPerDay;
            float age = p.AgeYears - (nowMinute - e.minute) / (float)World.MinutesPerDay / World.DaysPerYear;
            if (age < -0.01f) return;
            if (p.life.Count > 0 && p.life[p.life.Count - 1].text == e.text) return;
            p.life.Add(new LifeEntry { year = e.year, age = Math.Max(0, (int)age), text = e.text });
            if (p.life.Count > 48) p.life.RemoveAt(3);
        }

        /// <summary>Old saves had no life stories: build them from the chronicle that was saved.</summary>
        public void RebuildLives()
        {
            foreach (var p in people) p.life.Clear();
            foreach (var e in chronicle.entries) RecordLife(e);
        }

        readonly HashSet<int> bigKillTold = new HashSet<int>();

        void BigKill(Person p, Species s)
        {
            if (!bigKillTold.Add(p.id * 16 + (int)s)) return;      // the first one is the story
            if (s == Species.Aurochs) chronicle.Add(world, EventKind.Danger, $"{p.name} brought down a great aurochs bull. There is meat for days.", p);
            else if (s == Species.Boar) chronicle.Add(world, EventKind.Danger, $"{p.name} killed a wild boar with the spear.", p);
        }

        int ChildrenOf(Person p) { int n = 0; foreach (var o in people) if (o.motherId == p.id || o.fatherId == p.id) n++; return n; }

        string EarnedEpithet(Person p, int children)
        {
            if (p.discoveries >= 5 && p.AgeYears >= 25) return "Wise";
            if (p.heals >= 12) return "Healer";
            if (p.bigKills >= 6) return "Fearless";
            if (p.kills >= 25) return "Hunter";
            if (p.taught >= 20) return "Teacher";
            if (children >= 7) return "Many";
            if (p.scars >= 3) return "Scarred";
            if (p.AgeYears >= 70) return "Old";
            return null;
        }

        /// <summary>Once in a while the band settles on what to call someone, and old enemies may make peace.</summary>
        void DailyCharacters()
        {
            if (world.Day % 5 != 0) return;
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var adults = new List<Person>();
                foreach (var p in alivePeople) if (p.alive && p.tribe == t.id && p.AgeYears >= 16) adults.Add(p);
                // coming of age: at fifteen a child is counted among the grown-ups (with a dance once the band has myths)
                foreach (var p in adults)
                {
                    if (p.AgeYears < 15f || p.AgeYears >= 15f + 5f / World.DaysPerYear) continue;
                    bool f = p.sex == Sex.Female, myths = TribeHas(t.id, Idea.Myths) && !InTown(t);
                    if (myths)
                    {
                        chronicle.Add(world, EventKind.Milestone, f ? $"{p.name} has come of age. Tonight the band dances for her." : $"{p.name} has come of age. Tonight the band dances for him.", p);
                        foreach (var o in adults) if (o != p && Vec2.Dist(o.pos, p.pos) < 60f) Rejoice(o, 0.3f);
                    }
                    else chronicle.Add(world, EventKind.Milestone, $"{p.name} is counted among the grown-ups now.", p);
                    Rejoice(p, 0.6f, f ? "They say I am a woman now. I can choose a mate, and they listen when I speak." : "They say I am a man now. I go with the hunters, and they listen when I speak.", "grown");
                }
                foreach (var p in adults)
                {
                    if (p.epithet != null) continue;
                    var key = EarnedEpithet(p, ChildrenOf(p));
                    if (key == null) continue;
                    p.epithet = key;
                    bool f = p.sex == Sex.Female;
                    chronicle.Add(world, EventKind.Milestone, $"People call {(f ? "her" : "him")} {p.name} {EpithetText(key, f)} now.", p);
                    p.Think(world.minute, key == "Old" ? "The young ones call me old. They are right, and they still come to me." : "They have a name for me now. I did not ask for it, but I like it.", "epithet");
                }

                // peace after a long quarrel: sociable people, or a hard winter that needs everyone
                for (int i = 0; i < adults.Count; i++)
                    for (int k = i + 1; k < adults.Count; k++)
                    {
                        var a = adults[i]; var b = adults[k];
                        if (a.Affinity(b.id) > -0.4f || b.Affinity(a.id) > -0.4f) continue;
                        float chance = 0.01f * (0.5f + a.genes.sociability + b.genes.sociability) * (world.Season == Season.Winter ? 1.5f : 1f);
                        if (!rng.Chance(chance)) continue;
                        a.affinity[b.id] = 0.15f; b.affinity[a.id] = 0.15f;
                        a.anger = Math.Max(0f, a.anger - 0.3f); b.anger = Math.Max(0f, b.anger - 0.3f);
                        toldPairs.Remove(Pair(a.id, b.id) * 2 + 1);
                        chronicle.Add(world, EventKind.Bond, $"{a.name} and {b.name} made peace after a long quarrel.", a);
                        a.Think(world.minute, $"{b.name} and I sat by the fire and shared the meat. Enough of the old anger.", "peace" + b.id);
                        b.Think(world.minute, $"{a.name} held out the meat to me. I took it.", "peace" + a.id);
                    }
            }
        }

        /// <summary>When someone who mattered dies, the band says what they leave behind.</summary>
        void Remember(Person p)
        {
            if (p.AgeYears < 30) return;
            var kids = people.Where(o => o.motherId == p.id || o.fatherId == p.id).ToList();
            int grand = people.Count(o => kids.Any(k => o.motherId == k.id || o.fatherId == k.id));
            bool led = tribes.Any(t => t.leaderId == p.id);
            if (p.epithet == null && !led && p.discoveries < 2 && kids.Count < 6) return;
            chronicle.Add(world, EventKind.Death, grand > 0 ? $"{p.name} will be remembered. {kids.Count} children and {grand} grandchildren live on."
                : kids.Count > 0 ? $"{p.name} will be remembered. {kids.Count} children live on." : $"{p.name} will be remembered.", p);
            foreach (var o in alivePeople)
                if (o.alive && o.tribe == p.tribe && o.Affinity(p.id) > 0.4f)
                    o.Think(world.minute, $"I will tell the little ones about {p.name}. They should know.", "remember" + p.id);
        }

        /// <summary>A newborn may carry the name of a grandparent or a remembered member of the band.</summary>
        (string name, bool grand)? NamedAfter(Person child, Person mother, Person father)
        {
            if (!rng.Chance(0.35f)) return null;
            var cands = new List<Person>();
            void Consider(Person o)
            {
                if (o == null || o.alive || o.sex != child.sex || cands.Contains(o)) return;
                if (alivePeople.Any(a => a.alive && a.name == o.name)) return;
                cands.Add(o);
            }
            foreach (var parent in new[] { mother, father })
            {
                if (parent == null) continue;
                Consider(Get(parent.motherId)); Consider(Get(parent.fatherId));
                foreach (var kv in parent.affinity) if (kv.Value > 0.5f) { var o = Get(kv.Key); if (o != null && o.epithet != null && o.tribe == child.tribe) Consider(o); }
            }
            if (cands.Count == 0) return null;
            var pick = cands.OrderByDescending(o => (o.epithet != null ? 2 : 0) + o.discoveries).First();
            usedNames.Remove(child.name);
            child.name = pick.name; child.nameMeaning = pick.nameMeaning;
            usedNames.Add(child.name);
            bool grand = mother != null && (mother.motherId == pick.id || mother.fatherId == pick.id) || father != null && (father.motherId == pick.id || father.fatherId == pick.id);
            return (pick.name, grand);
        }
    }
}
