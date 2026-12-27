using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eight: the world's timeline (one line from the first year to now: the ages as coloured bands, and a mark
    /// for every first, war, disaster, great mind and champion; click a mark to read it), and the family header in the
    /// family tree (how many came from the selected person, their champions and great minds).</summary>
    public partial class ObserverUI
    {
        bool historyAsLine = true;
        int lineFilter;      // 0 all, 1 firsts, 2 wars, 3 disasters, 4 great minds, 5 the games
        Vector2 lineScroll;
        string lineSelected; int lineSelectedYear = -1;

        struct Mark { public int year; public int kind; public string text; public int personId; }
        static readonly Color[] markCol = { new Color(1f, 0.82f, 0.35f), new Color(0.9f, 0.3f, 0.25f), new Color(1f, 0.55f, 0.2f), new Color(0.5f, 0.75f, 1f), new Color(0.45f, 0.85f, 0.45f) };
        static readonly Color[] eraCol = { new Color(0.45f, 0.36f, 0.28f), new Color(0.5f, 0.45f, 0.3f), new Color(0.62f, 0.45f, 0.25f), new Color(0.45f, 0.45f, 0.5f), new Color(0.55f, 0.4f, 0.35f), new Color(0.4f, 0.35f, 0.35f), new Color(0.35f, 0.4f, 0.5f), new Color(0.3f, 0.45f, 0.6f), new Color(0.25f, 0.5f, 0.55f), new Color(0.35f, 0.55f, 0.45f), new Color(0.4f, 0.4f, 0.65f), new Color(0.6f, 0.5f, 0.7f) };

        List<Mark> marksCache; int marksAt = -1; int marksYear = -1;

        List<Mark> Marks()
        {
            int n = Sim.chronicle.keep.Count + Sim.greats.Count + Sim.champions.Count;
            if (marksCache != null && marksAt == n && marksYear == Sim.world.Year) return marksCache;
            var l = new List<Mark>();
            foreach (var e in Sim.chronicle.keep)
            {
                int k = e.kind == EventKind.War ? 1 : e.kind == EventKind.Danger ? 2 : 0;
                if (k == 0 && (e.text.Contains("great minds") || e.text.Contains("games of"))) continue;      // they have marks of their own
                l.Add(new Mark { year = e.year, kind = k, text = e.text, personId = e.personId });
            }
            foreach (var g in Sim.greats) l.Add(new Mark { year = g.year, kind = 3, text = $"{g.name}: the first anywhere to master {Ideas.Name(g.ideas.Count > 0 ? g.ideas[0] : default)}.", personId = g.personId });
            foreach (var c in Sim.champions) l.Add(new Mark { year = c.year, kind = 4, text = $"{c.name} won the {c.sport} at the games of {(c.tribe >= 0 && c.tribe < Sim.tribes.Count ? Sim.tribes[c.tribe].name : "")}.", personId = c.personId });
            l.Sort((a, b) => a.year.CompareTo(b.year));
            marksCache = l; marksAt = n; marksYear = Sim.world.Year;
            return l;
        }

        bool Shows(Mark m) => lineFilter == 0 || (lineFilter == 1 && m.kind == 0) || (lineFilter == 2 && m.kind == 1) || (lineFilter == 3 && m.kind == 2) || (lineFilter == 4 && m.kind == 3) || (lineFilter == 5 && m.kind == 4);

        /// <summary>The timeline, drawn in the History window's area.</summary>
        void TimelineLine(Rect area)
        {
            int now = Mathf.Max(2, Sim.world.Year);
            var marks = Marks();
            float x0 = 10, w = area.width - 20, y = 6;
            // the ages as coloured bands, from the year the first idea of each age was found
            var starts = new List<(int era, int year)> { (0, 1) };
            for (int era = 1; era < Ideas.EraNames.Length; era++)
            {
                int first = -1;
                foreach (var kv in Sim.firstYear) if (Ideas.Get(kv.Key).era == era && (first < 0 || kv.Value < first)) first = kv.Value;
                if (first > 0) starts.Add((era, first));
            }
            starts.Sort((a, b) => a.year.CompareTo(b.year));
            float X(float yr) => x0 + (yr - 1f) / Mathf.Max(1f, now - 1f) * w;
            for (int i = 0; i < starts.Count; i++)
            {
                float a = X(starts[i].year), b = i + 1 < starts.Count ? X(starts[i + 1].year) : x0 + w;
                if (b - a < 1f) continue;
                var r = new Rect(area.x + a, area.y + y, b - a, 26);
                GUI.DrawTexture(r, Tex2(eraCol[starts[i].era % eraCol.Length]));
                if (b - a > 60) GUI.Label(new Rect(r.x + 4, r.y + 4, r.width - 6, 20), Loc.T(Ideas.EraNames[starts[i].era]), new GUIStyle(small) { normal = { textColor = Color.white }, clipping = TextClipping.Clip });
            }
            // year ticks
            int step = now <= 20 ? 1 : now <= 60 ? 5 : now <= 200 ? 10 : 50;
            for (int yr = step; yr <= now; yr += step) { float xx = X(yr); GUI.DrawTexture(new Rect(area.x + xx, area.y + y + 26, 1, 5), Tex2(new Color(0.8f, 0.8f, 0.8f, 0.6f))); if (yr % (step * 2) == 0 || step == 1 && yr % 5 == 0) GUI.Label(new Rect(area.x + xx - 15, area.y + y + 30, 40, 16), yr.ToString(), small); }
            y += 50;
            // the marks: one row per kind, so a crowded year stays readable
            string[] rows = { "Firsts", "Wars", "Disasters", "Great minds", "The games" };
            for (int k = 0; k < 5; k++)
            {
                GUI.DrawTexture(new Rect(area.x + x0, area.y + y + k * 18 + 7, w, 1), Tex2(new Color(1f, 1f, 1f, 0.12f)));
                GUI.Label(new Rect(area.x + x0 + w - 110, area.y + y + k * 18 - 2, 110, 18), Loc.T(rows[k]), new GUIStyle(small) { alignment = TextAnchor.UpperRight, normal = { textColor = markCol[k] } });
            }
            foreach (var m in marks)
            {
                if (!Shows(m)) continue;
                var r = new Rect(area.x + X(m.year) - 4, area.y + y + m.kind * 18 + 3, 9, 9);
                GUI.DrawTexture(r, Tex2(markCol[m.kind]));
                if (GUI.Button(new Rect(r.x - 2, r.y - 2, 13, 13), GUIContent.none, GUIStyle.none)) { lineSelected = m.text; lineSelectedYear = m.year; }
            }
            y += 5 * 18 + 8;
            if (lineSelected != null) { GUI.Label(new Rect(area.x + x0, area.y + y, w, 40), $"<b>{Loc.T($"Year {lineSelectedYear}")}</b>  {Loc.T(lineSelected)}", new GUIStyle(label) { richText = true, wordWrap = true }); y += 42; }
            // filters
            string[] fl = { "All", "Firsts", "Wars", "Disasters", "Great minds", "The games" };
            float fx = x0;
            for (int i = 0; i < fl.Length; i++)
            {
                string tt = Loc.T(fl[i]); float bw = Mathf.Max(70, button.CalcSize(new GUIContent(tt)).x + 12);
                if (GUI.Button(new Rect(area.x + fx, area.y + y, bw, 24), tt, lineFilter == i ? buttonOn : button)) lineFilter = i;
                fx += bw + 6;
            }
            y += 30;
            // and the list, newest first
            var list = new Rect(area.x, area.y + y, area.width, area.height - y);
            GUILayout.BeginArea(list);
            lineScroll = GUILayout.BeginScrollView(lineScroll);
            int shown = 0;
            for (int i = marks.Count - 1; i >= 0 && shown < 400; i--)
            {
                var m = marks[i]; if (!Shows(m)) continue; shown++;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"<color=#{ColorUtility.ToHtmlStringRGB(markCol[m.kind])}>●</color>", new GUIStyle(label) { richText = true }, GUILayout.Width(16));
                GUILayout.Label(Loc.T($"Year {m.year}"), bold, GUILayout.Width(80));
                GUILayout.Label(Loc.T(m.text), new GUIStyle(label) { wordWrap = true });
                var p = m.personId >= 0 ? Sim.Get(m.personId) : null;
                if (p != null && p.alive && GUILayout.Button(Loc.T("Watch them"), button, GUILayout.Width(110))) { Game.Selected = p; Game.Cam.Follow(true); window = Window.None; }
                GUILayout.EndHorizontal();
            }
            if (shown == 0) GUILayout.Label(Loc.T("Nothing of this kind has happened yet."), small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>A line above the family tree about the selected person's family.</summary>
        string famHead; int famHeadId = -1, famHeadDay = -1;
        string FamilyHeader(Person sel)
        {
            if (sel == null) return null;
            if (famHeadId == sel.id && famHeadDay == Sim.world.Day && famHead != null) return famHead;      // counting descendants walks everyone who ever lived
            famHeadId = sel.id; famHeadDay = Sim.world.Day;
            return famHead = MakeFamilyHeader(sel);
        }
        string MakeFamilyHeader(Person sel)
        {
            int desc = Sim.LivingDescendants(sel).Count;
            int kids = Sim.KidsOf(sel).Count();
            var parts = new List<string>();
            parts.Add(Loc.T($"{sel.name}: {kids} children, {desc} living descendants."));
            if (Sim.greats.Any(g => g.personId == sel.id)) parts.Add(Loc.T("One of the great minds."));
            int wins = Sim.champions.Count(c => c.personId == sel.id);
            if (wins > 0) parts.Add(Loc.T($"Champion at the games {wins} times."));
            var m = Sim.Get(sel.motherId); var f = Sim.Get(sel.fatherId);
            int grand = 0; foreach (var par in new[] { m, f }) if (par != null) { if (Sim.Get(par.motherId) != null) grand++; if (Sim.Get(par.fatherId) != null) grand++; }
            if (grand > 0) parts.Add(Loc.T($"{grand} grandparents known."));
            return string.Join("  ", parts);
        }
    }
}
