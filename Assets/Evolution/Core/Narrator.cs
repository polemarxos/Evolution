using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace Evolution.Core
{
    /// <summary>Year summaries in a documentary voice, and the whole history as a readable book.</summary>
    public partial class Simulation
    {
        public string SummariseYear(int year)
        {
            var e = chronicle.entries.Where(x => x.year == year).ToList();
            int born = e.Count(x => x.kind == EventKind.Birth), died = e.Count(x => x.kind == EventKind.Death);
            var ideas = e.Where(x => x.kind == EventKind.Discovery).Select(x => x.text).ToList();
            var sb = new StringBuilder();
            sb.Append($"Year {year}. ");
            int pop = Population;
            sb.Append(pop == 0 ? "No one remains. " : $"{pop} people live on the island" + (tribes.Count(t => !t.extinct) > 1 ? $", in {tribes.Count(t => !t.extinct)} bands. " : ". "));
            if (born > 0 || died > 0) sb.Append($"{born} {(born == 1 ? "child was" : "children were")} born and {died} {(died == 1 ? "person" : "people")} died. ");
            foreach (var i in ideas.Take(3)) sb.Append(i.Split('(')[0].Trim().TrimEnd('.') + ". ");
            var big = e.FirstOrDefault(x => x.kind == EventKind.War || x.kind == EventKind.Milestone || x.kind == EventKind.Belief);
            if (big != null && !ideas.Contains(big.text)) sb.Append(big.text + " ");
            var t0 = tribes.FirstOrDefault(t => !t.extinct);
            if (t0 != null) sb.Append($"They live in the {Ideas.EraNames[(int)t0.era]} and know {t0.lexicon.words.Count} words.");
            return sb.ToString().Trim();
        }

        /// <summary>The facts of a year for the AI narrator: the plain summary plus its notable moments.</summary>
        public string NarrationFacts(int year)
        {
            var sb = new StringBuilder();
            sb.Append(SummariseYear(year)).Append("\nMoments of the year:\n");
            foreach (var e in chronicle.entries.Where(x => x.year == year && x.kind != EventKind.Learned && x.kind != EventKind.Info).Take(14))
                sb.Append("- ").Append(e.text).Append('\n');
            return sb.ToString();
        }

        static string H(string s) => WebUtility.HtmlEncode(s ?? "");

        /// <summary>The whole history as a self-contained HTML book.</summary>
        public string HistoryBookHtml(string title)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>").Append(H(title)).Append("</title><style>")
              .Append("body{font-family:Georgia,serif;max-width:860px;margin:40px auto;padding:0 20px;background:#f6f1e7;color:#2b241c;line-height:1.55}")
              .Append("h1{font-size:2.4em;margin-bottom:0}h2{border-bottom:1px solid #c9b99a;padding-bottom:4px;margin-top:2em}")
              .Append(".muted{color:#7a6a55}.e{margin:2px 0}.Discovery,.Milestone{color:#8a5a00;font-weight:bold}.Death{color:#8b2b22}.Birth{color:#2f6b2f}.War{color:#9b1d1d;font-weight:bold}.Belief{color:#5a3d8a}")
              .Append("table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #ddd;padding:4px 6px;text-align:left;font-size:.92em}</style></head><body>");
            sb.Append("<h1>").Append(H(title)).Append("</h1>");
            sb.Append($"<p class='muted'>An island history in {world.Year} years · world seed {world.seed} · {people.Count} people ever lived · {everDiscovered.Count} ideas discovered</p>");

            sb.Append("<h2>The years</h2>");
            foreach (var s in yearSummaries) sb.Append("<p>").Append(H(s)).Append("</p>");
            sb.Append("<p>").Append(H(SummariseYear(world.Year))).Append(" (this year so far)</p>");

            sb.Append("<h2>Discoveries, and when real humans made them</h2><table><tr><th>Idea</th><th>First understood</th><th>By</th><th>Real world</th></tr>");
            foreach (var e in chronicle.entries.Where(x => x.kind == EventKind.Discovery && x.text.Contains("discovered)")))
            {
                var p = Get(e.personId);
                string ideaName = e.text.Substring(e.text.LastIndexOf('(') + 1).Replace(" discovered)", "");
                var def = Ideas.Defs.FirstOrDefault(d => d != null && d.name == ideaName);
                sb.Append($"<tr><td>{H(ideaName)}</td><td>Year {e.year}</td><td>{H(p?.name)}</td><td>{H(def?.realWorld)}</td></tr>");
            }
            sb.Append("</table>");

            foreach (var t in tribes)
            {
                sb.Append($"<h2>{H(t.name)}</h2><p class='muted'>{Ideas.EraNames[(int)t.era]} · {Lexicon.StageNames[(int)t.lexicon.stage]} · {(t.extinct ? "gone" : Members(t.id).Count + " living")}</p>");
                if (t.myths.Count > 0)
                {
                    sb.Append("<h3>Their stories</h3>");
                    foreach (var m in t.myths) sb.Append($"<p><b>{H(m.title)}</b> (year {m.year}): {H(m.text)}</p>");
                }
                if (t.lexicon.words.Count > 0)
                {
                    sb.Append("<h3>Their words</h3><p>");
                    sb.Append(string.Join(" · ", t.lexicon.words.Values.OrderBy(w => w.coinedDay).Select(w => $"<b>{H(w.sound)}</b> = {H(w.concept)}")));
                    sb.Append("</p>");
                }
                if (t.tools.Count > 0)
                {
                    sb.Append("<h3>First tools</h3><ul>");
                    foreach (var r in t.tools.Where(r => r.firstEver)) sb.Append($"<li>{H(Items.Name(r.item))}: {H(r.maker)}, year {r.year}, from {H(r.materials)}</li>");
                    sb.Append("</ul>");
                }
            }

            sb.Append("<h2>Everyone who lived</h2><table><tr><th>Name</th><th>Born</th><th>Parents</th><th>Life</th><th>Known for</th></tr>");
            foreach (var p in people.OrderBy(x => x.bornDay))
            {
                var m = Get(p.motherId); var f = Get(p.fatherId);
                string life = p.alive ? $"alive, {(int)p.AgeYears} years" : $"died aged {(int)p.AgeYears} of {p.causeOfDeath}";
                string known = p.discoveries > 0 ? $"{p.discoveries} discoveries" : p.wordsCoined > 0 ? $"{p.wordsCoined} words" : "";
                sb.Append($"<tr><td>{H(p.name)}{(p.nameMeaning != null ? $" <span class='muted'>(\"{H(p.nameMeaning)}\")</span>" : "")}</td><td>Year {p.bornDay / World.DaysPerYear + 1}</td><td>{H(m?.name)} {(f != null ? "& " + H(f.name) : "")}</td><td>{H(life)}</td><td>{H(known)}</td></tr>");
            }
            sb.Append("</table>");

            sb.Append("<h2>Chronicle</h2>");
            foreach (var e in chronicle.entries.Where(x => x.kind != EventKind.Learned))
                sb.Append($"<div class='e {e.kind}'>Year {e.year}, day {e.day}: {H(e.text)}</div>");
            sb.Append("</body></html>");
            return sb.ToString();
        }
    }
}
