using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round nine: a documentary narrator. In documentary mode the big moments get a line of narration at the top
    /// of the frame, in the calm voice of a nature film ("Somewhere on this island, for the first time anywhere, an idea has
    /// been born."), separate from the people's own words at the bottom.</summary>
    public partial class ObserverUI
    {
        int narrSeen = -1;
        readonly Queue<string> narrQueue = new Queue<string>();
        string narrNow; float narrAge, narrGap;
        GUIStyle narrStyle, narrShadow;
        public static int NarrationsShown;

        static string Pick(string[] a, int k) => a[Mathf.Abs(k) % a.Length];

        static readonly string[] newAge = {
            "Generations after the first fire in the cave, {0} have stepped into a new age.",
            "Nobody alive remembers the old ways now. For {0}, a new age has begun.",
            "It happens slowly, then all at once: {0} have entered a new age." };
        static readonly string[] firstIdea = {
            "Somewhere on this island, for the first time anywhere, an idea has been born.",
            "One mind, one moment, and the world is a little different from now on.",
            "No one on Earth had done this before. Here, today, someone has." };
        static readonly string[] war = {
            "Not every meeting between peoples ends in trade. Today, it ends in war.",
            "The same hands that build can also destroy.",
            "Fear and pride are as old as fire. Today they win." };
        static readonly string[] danger = {
            "Nature has not finished testing them.",
            "On an island, there is nowhere to hide from the sky and the sea.",
            "Everything they have built is about to be tried." };
        static readonly string[] plague = {
            "Disease has walked beside humankind from the very beginning.",
            "An enemy no one can see has come to town." };
        static readonly string[] wedding = {
            "Life goes on, as it always has: two people choose each other.",
            "Through every age, the same promise, made in new words." };
        static readonly string[] games = {
            "Every four years, the strongest and the fastest are celebrated.",
            "Play is older than writing. Now it has crowds, and champions." };
        static readonly string[] greatDeath = {
            "A great mind has gone quiet. What they found will outlive them.",
            "People die. Ideas, if they are lucky, do not." };
        static readonly string[] outlaw = {
            "Where there are roads and riches, there are those who take them.",
            "Every age has its outlaws, and its songs about them." };

        /// <summary>Looks at the newest chronicle entries and queues a line of narration for the big ones.</summary>
        void NarrationFeed()
        {
            var es = Sim.chronicle.entries;
            if (narrSeen < 0 || narrSeen > es.Count) { narrSeen = es.Count; return; }
            for (int i = narrSeen; i < es.Count; i++)
            {
                var e = es[i]; string t = e.text ?? ""; string line = null; int k = e.year + i;
                if (e.kind == EventKind.Milestone && t.Contains(" enter a new age"))
                {
                    int cut = t.IndexOf(" enter a new age");
                    line = string.Format(Pick(newAge, k), t.Substring(0, cut));
                }
                else if (t.Contains("will be remembered among the great minds")) line = Pick(firstIdea, k);
                else if (e.kind == EventKind.War) line = Pick(war, k);
                else if (t.Contains("plague") && e.kind != EventKind.Death) line = Pick(plague, k);
                else if (t.StartsWith("The outlaw") || t.Contains("outlaw called") || t.Contains("A gang led by")) line = Pick(outlaw, k);
                else if (e.kind == EventKind.Danger) line = Pick(danger, k);
                else if (t.Contains("the games of")) line = Pick(games, k);
                else if (e.kind == EventKind.Bond && (t.Contains(" married") || t.Contains(" joined before"))) line = Pick(wedding, k);
                else if (e.kind == EventKind.Death && e.personId >= 0 && Sim.greats.Exists(g => g.personId == e.personId)) line = Pick(greatDeath, k);
                if (line != null && narrQueue.Count < 3 && !narrQueue.Contains(line) && line != narrNow) narrQueue.Enqueue(line);
            }
            narrSeen = es.Count;
        }

        void Narration(float W, float H)
        {
            if (Event.current.type == EventType.Layout) NarrationFeed();
            float dt = Event.current.type == EventType.Repaint ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 0f;      // (a hitch, or a slow test machine, must not skip the line)
            if (narrNow == null)
            {
                narrGap -= dt;
                if (narrGap <= 0f && narrQueue.Count > 0) { narrNow = narrQueue.Dequeue(); narrAge = 0f; NarrationsShown++; }
                if (narrNow == null) return;
            }
            narrAge += dt;
            if (narrAge > 8f) { narrNow = null; narrGap = 3f; return; }
            narrStyle ??= new GUIStyle(label) { fontSize = 22, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.BoldAndItalic, wordWrap = true, normal = { textColor = new Color(0.95f, 0.92f, 0.82f) } };
            narrShadow ??= new GUIStyle(narrStyle) { normal = { textColor = new Color(0, 0, 0, 0.85f) } };
            float barH = Mathf.Max(0f, (H - W / 2.39f) * 0.5f);
            float a = Mathf.Clamp01(narrAge * 1.5f) * Mathf.Clamp01((8f - narrAge) / 1.2f);
            var r = new Rect(W * 0.12f, barH + 26f, W * 0.76f, 90f);
            var c = GUI.color; GUI.color = new Color(1, 1, 1, a);
            string txt = Loc.T(narrNow);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), txt, narrShadow);
            GUI.Label(r, txt, narrStyle);
            GUI.color = c;
        }

        /// <summary>For the visual test: a line straight on screen.</summary>
        public void TestNarration(string line) { narrNow = line; narrAge = 1f; }
    }
}
