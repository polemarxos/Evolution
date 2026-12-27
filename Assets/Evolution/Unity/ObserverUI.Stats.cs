using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The statistics window (the Graph button, G): population and ideas, the ages of the living, deaths by
    /// cause, crime and the courts, and wealth and learning, year by year.</summary>
    public partial class ObserverUI
    {
        int statTab;
        static readonly string[] StatTabs = { "Population and ideas", "Ages", "Deaths by cause", "Crime", "Wealth and learning" };

        void PopulationWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 860, 520, "Statistics");
            float x = area.x;
            for (int i = 0; i < StatTabs.Length; i++)
            {
                var lab = Loc.T(StatTabs[i]); float w = Mathf.Max(90, GUI.skin.button.CalcSize(new GUIContent(lab)).x + 28);
                if (GUI.Toggle(new Rect(x, area.y, w, 24), statTab == i, lab, "Button")) statTab = i;
                x += w + 4;
            }
            var body = new Rect(area.x, area.y + 34, area.width, area.height - 34);
            switch (statTab)
            {
                case 0: PopulationGraph(body); break;
                case 1: AgesChart(body); break;
                case 2: DeathsChart(body); break;
                case 3: YearLines(body, new[] { ("Thefts", new Color(0.95f, 0.5f, 0.4f)), ("Trials", new Color(0.6f, 0.7f, 1f)) }, y => new float[] { y.thefts, y.trials }); break;
                case 4: YearLines(body, new[] { ("Townsfolk", new Color(0.5f, 0.9f, 0.5f)), ("Ships", new Color(0.4f, 0.75f, 1f)), ("Price of bread", new Color(1f, 0.8f, 0.35f)), ("Can read", new Color(0.9f, 0.6f, 1f)) },
                    y => new float[] { y.townsfolk, y.ships, y.price, y.literacy }); break;
            }
        }

        void AgesChart(Rect area)
        {
            var r = new Rect(area.x + 40, area.y + 10, area.width - 60, area.height - 60);
            GUI.DrawTexture(r, Tex2(new Color(0.1f, 0.1f, 0.1f, 0.8f)));
            var alive = Sim.people.Where(p => p.alive).ToList();
            if (alive.Count == 0) { GUI.Label(r, Loc.T("Nobody is alive."), centered); return; }
            int[] men = new int[10], women = new int[10];
            foreach (var p in alive) { int b = Mathf.Clamp((int)(p.AgeYears / 10f), 0, 9); if (p.sex == Sex.Male) men[b]++; else women[b]++; }
            int max = Mathf.Max(1, Mathf.Max(men.Max(), women.Max()));
            float rowH = r.height / 10f, mid = r.x + r.width / 2f;
            for (int b = 0; b < 10; b++)
            {
                float y = r.yMax - (b + 1) * rowH + 3;
                float wm = (r.width / 2f - 50) * men[b] / max, ww = (r.width / 2f - 50) * women[b] / max;
                GUI.DrawTexture(new Rect(mid - 30 - wm, y, wm, rowH - 6), Tex2(new Color(0.4f, 0.65f, 0.95f)));
                GUI.DrawTexture(new Rect(mid + 30, y, ww, rowH - 6), Tex2(new Color(0.95f, 0.55f, 0.6f)));
                GUI.Label(new Rect(mid - 30, y, 60, rowH - 6), Loc.T($"{b * 10}–{b * 10 + 9}"), centered);
                if (men[b] > 0) GUI.Label(new Rect(mid - 70 - wm, y, 40, rowH - 6), men[b].ToString(), small);
                if (women[b] > 0) GUI.Label(new Rect(mid + 34 + ww, y, 40, rowH - 6), women[b].ToString(), small);
            }
            GUI.Label(new Rect(r.x, r.yMax + 6, 700, 20), Loc.T($"<color=#66a6f2>■ Men</color>    <color=#f28c99>■ Women</color>    {alive.Count} alive, average age {alive.Average(p => p.AgeYears):0}"), new GUIStyle(label) { richText = true });
        }

        void DeathsChart(Rect area)
        {
            var r = new Rect(area.x + 20, area.y + 10, area.width - 40, area.height - 40);
            GUI.DrawTexture(r, Tex2(new Color(0.1f, 0.1f, 0.1f, 0.8f)));
            var d = Sim.DeathsByCause();
            if (d.Count == 0) { GUI.Label(r, Loc.T("Nobody has died yet."), centered); return; }
            int max = d.Max(c => c.count), total = d.Sum(c => c.count);
            float rowH = Mathf.Min(36, r.height / d.Count);
            for (int i = 0; i < d.Count; i++)
            {
                float y = r.y + 8 + i * rowH, w = (r.width - 260) * d[i].count / max;
                GUI.Label(new Rect(r.x + 10, y, 160, rowH - 4), Loc.T(d[i].cause), label);
                GUI.DrawTexture(new Rect(r.x + 170, y + 4, w, rowH - 10), Tex2(Color.Lerp(new Color(0.85f, 0.4f, 0.35f), new Color(0.55f, 0.55f, 0.6f), i / (float)d.Count)));
                GUI.Label(new Rect(r.x + 176 + w, y, 90, rowH - 4), $"{d[i].count} ({100f * d[i].count / total:0}%)", small);
            }
        }

        /// <summary>Lines of the yearly figures, each scaled to its own top.</summary>
        void YearLines(Rect area, (string name, Color c)[] series, System.Func<YearStat, float[]> pick)
        {
            var r = new Rect(area.x + 40, area.y + 10, area.width - 60, area.height - 60);
            GUI.DrawTexture(r, Tex2(new Color(0.1f, 0.1f, 0.1f, 0.8f)));
            var ys = Sim.yearStats;
            if (ys.Count < 2) { GUI.Label(r, Loc.T("Not enough history yet."), centered); return; }
            var vals = ys.Select(pick).ToList();
            var legend = new System.Text.StringBuilder();
            for (int s = 0; s < series.Length; s++)
            {
                float max = Mathf.Max(0.001f, vals.Max(v => v[s]));
                for (int i = 1; i < vals.Count; i++)
                {
                    float x0 = r.x + r.width * (i - 1) / (vals.Count - 1), x1 = r.x + r.width * i / (vals.Count - 1);
                    Line(new Vector2(x0, r.yMax - r.height * vals[i - 1][s] / max), new Vector2(x1, r.yMax - r.height * vals[i][s] / max), series[s].c, 2f);
                }
                var last = vals[vals.Count - 1][s];
                string now = series[s].name == "Can read" ? $"{last * 100f:0}%" : series[s].name == "Price of bread" ? $"{last:0.00}" : $"{last:0}";
                legend.Append($"<color=#{ColorUtility.ToHtmlStringRGB(series[s].c)}>■ {Loc.T(series[s].name)}</color> {now}    ");
            }
            GUI.Label(new Rect(r.x, r.yMax + 4, 200, 20), Loc.T($"Year {ys[0].year}"), small);
            GUI.Label(new Rect(r.xMax - 80, r.yMax + 4, 80, 20), Loc.T($"Year {ys[ys.Count - 1].year}"), small);
            GUI.Label(new Rect(r.x, r.yMax + 22, 800, 20), legend.ToString(), new GUIStyle(label) { richText = true });
        }
    }
}
