using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Translation of everything on screen. The game is written in English; each text is looked up when it is drawn:
    /// first as a whole, then against templates made from the game's own sentences with names and numbers left open
    /// ("{0} is born to {1}."), then piece by piece (sentences, " · " parts). Names and numbers inside a template are
    /// translated too when they are words the game knows (seasons, items, ideas). Results are cached.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Languages = { "el", "en" };
        public static readonly string[] LanguageNames = { "Ελληνικά", "English" };

        static string lang;
        public static string Lang
        {
            get { if (lang == null) { lang = PlayerPrefs.GetString("evo_lang", "el"); Load(); } return lang; }
            set { if (value == lang) return; lang = value; PlayerPrefs.SetString("evo_lang", value); PlayerPrefs.Save(); Load(); }
        }
        public static bool Greek => Lang == "el";

        class Template { public Regex re; public string literal; public string target; public int[] order; public int litLen; public bool quoted; }
        static readonly Dictionary<string, string> exact = new Dictionary<string, string>();
        static readonly List<Template> templates = new List<Template>();
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        static readonly Dictionary<string[], string[]> arrays = new Dictionary<string[], string[]>();
        static readonly Regex placeholder = new Regex(@"\{(\d+)\}");

        static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\\", "\\");

        static void Load()
        {
            exact.Clear(); templates.Clear(); cache.Clear(); arrays.Clear();
            if (lang == "en") return;
            var ta = Resources.Load<TextAsset>("Lang/" + lang);
            if (ta == null) return;
            foreach (var line in ta.text.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string en = Unescape(line.Substring(0, tab)), tr = Unescape(line.Substring(tab + 1).TrimEnd('\r'));
                if (tr.Length == 0) continue;
                if (!placeholder.IsMatch(en)) { exact[en] = tr; continue; }
                // template: literal parts must match, each {n} captures something
                var sb = new StringBuilder("^");
                var order = new List<int>();
                int last = 0; string longest = "";
                foreach (Match m in placeholder.Matches(en))
                {
                    string lit = en.Substring(last, m.Index - last);
                    if (lit.Length > longest.Length) longest = lit;
                    sb.Append(Regex.Escape(lit)).Append("(.+?)");
                    order.Add(int.Parse(m.Groups[1].Value));
                    last = m.Index + m.Length;
                }
                string tail = en.Substring(last);
                if (tail.Length > longest.Length) longest = tail;
                sb.Append(Regex.Escape(tail)).Append("$");
                int litLen = placeholder.Replace(en, "").Length;
                if (litLen == 0) continue;          // "{0}{1}" would match anything
                templates.Add(new Template { re = new Regex(sb.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant), literal = longest, target = tr, order = order.ToArray(), litLen = litLen, quoted = en.Contains("\"") });
            }
            templates.Sort((a, b) => b.litLen.CompareTo(a.litLen));
        }

        public static string T(string s) => Translate(s, 0);
        /// <summary>Width for a button: at least the designed width, wider if the translated text needs it.</summary>
        public static float W(string text, GUIStyle style, float min) => style == null ? min : Mathf.Max(min, style.CalcSize(new GUIContent(text)).x + 10f);
        public static float W(GUIContent c, GUIStyle style, float min) => style == null || c == null ? min : Mathf.Max(min, style.CalcSize(c).x + 10f);
        /// <summary>"Y3 D45" (year, day) in the current language.</summary>
        public static string YD(long year, long day) => Greek ? $"Έ{year} Μ{day}" : $"Y{year} D{day}";
        public static GUIContent T(GUIContent c) => c == null || c == GUIContent.none || Greek == false ? c : new GUIContent(T(c.text), c.image, T(c.tooltip));
        public static Texture T(Texture t) => t;
        public static string[] T(string[] a)
        {
            if (a == null || !Greek) return a;
            if (arrays.TryGetValue(a, out var r) && r.Length == a.Length) return r;
            r = new string[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = T(a[i]);
            arrays[a] = r;
            return r;
        }

        static string Translate(string s, int depth)
        {
            if (string.IsNullOrEmpty(s) || Lang == "en" || depth > 8) return s;
            if (cache.TryGetValue(s, out var hit)) return hit;
            string r = Lookup(s, depth);
            if (cache.Count > 40000) cache.Clear();
            cache[s] = r;
            return r;
        }

        static string Lookup(string s, int depth)
        {
            if (exact.TryGetValue(s, out var e)) return e;
            // a capitalised word at the start of a sentence: "Spring" when only "spring" is known, and the other way round
            if (s.Length > 1 && s.Length < 60)
            {
                string low = char.ToLowerInvariant(s[0]) + s.Substring(1), up = char.ToUpperInvariant(s[0]) + s.Substring(1);
                if (exact.TryGetValue(low, out e) && e.Length > 0) return char.IsUpper(s[0]) ? char.ToUpperInvariant(e[0]) + e.Substring(1) : e;
                if (exact.TryGetValue(up, out e) && e.Length > 0) return char.ToLowerInvariant(e[0]) + e.Substring(1);
            }
            foreach (var t in templates)
            {
                if (t.literal.Trim().Length >= 3 && s.IndexOf(t.literal, System.StringComparison.Ordinal) < 0) continue;
                var m = t.re.Match(s);
                if (!m.Success) continue;
                if (t.litLen < 12 && !t.quoted)
                {
                    // short, general templates ("{0} and {1}") must not swallow whole sentences
                    bool tooBig = false;
                    for (int g = 1; g < m.Groups.Count; g++) { string v = m.Groups[g].Value; if (v.Length > 60 || v.Contains(". ") || v.Contains(" · ")) { tooBig = true; break; } }
                    if (tooBig) continue;
                }
                string res = t.target;
                for (int g = 0; g < t.order.Length; g++)
                    res = res.Replace("{" + t.order[g] + "}", Translate(m.Groups[g + 1].Value, depth + 1));
                return res;
            }
            // pieces: " · "-separated parts, then sentences
            if (s.Contains(" · "))
            {
                var parts = s.Split(new[] { " · " }, System.StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Translate(parts[i], depth + 1);
                return string.Join(" · ", parts);
            }
            // lines: a help text or a list is translated line by line (a line's own key may keep its "\n")
            if (s.IndexOf('\n') >= 0 && s.IndexOf('\n') < s.Length - 1)
            {
                var lines = Regex.Split(s, @"(?<=\n)(?=[^\n])");
                if (lines.Length > 1)
                {
                    for (int i = 0; i < lines.Length; i++) lines[i] = Translate(lines[i], depth + 1);
                    return string.Concat(lines);
                }
            }
            var sentences = Regex.Split(s, @"(?<=[.!?…:;])\s+(?=[A-Z""(])");
            if (sentences.Length > 1)
            {
                for (int i = 0; i < sentences.Length; i++) sentences[i] = Translate(sentences[i], depth + 1);
                return string.Join(" ", sentences);
            }
            string trimmed = s.Trim();
            if (trimmed.Length != s.Length && trimmed.Length > 0)
            {
                string tt = Translate(trimmed, depth + 1);
                if (tt != trimmed) return s.Replace(trimmed, tt);
            }
            return s;
        }
    }
}
