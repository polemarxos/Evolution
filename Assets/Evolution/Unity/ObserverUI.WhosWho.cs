using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round seventeen: who's who in a town. The grown-ups of the town in view (or of the selected person's
    /// people), grouped by what they do there, the leader and champions first. Click a name to follow them.</summary>
    public partial class ObserverUI
    {
        Vector2 whoScroll; int whoTribe = -1; float whoBuilt = -99f;
        readonly List<(string trade, List<Person> folk)> whoList = new List<(string, List<Person>)>();
        public static int WhoRows;

        void WhosWhoWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 640, H * 0.8f, "Who's who");
            GUILayout.BeginArea(area);
            // the town: the selected person's, else the one whose scenes are built, else the biggest
            var t = Game.Selected != null ? Sim.TribeOf(Game.Selected) : AgeLife.Instance?.Town;
            // a town with nobody we follow in it (only its townsfolk count) has no one to list: take the people with most trades
            if (t == null || !Sim.Members(t.id).Any(p => Sim.TownTrade(p) != null))
                t = Sim.tribes.Where(x => !x.extinct).OrderByDescending(x => Sim.Members(x.id).Count(p => Sim.TownTrade(p) != null)).FirstOrDefault() ?? t;
            if (t == null) { GUILayout.EndArea(); return; }
            if (t.id != whoTribe || Time.unscaledTime - whoBuilt > 5f) Rebuild(t);
            GUILayout.Label($"<b>{Loc.T(t.name)}</b>", new GUIStyle(label) { richText = true, fontSize = label.fontSize + 3 });
            if (whoList.Count == 0) { GUILayout.Label(Loc.T("This people has no trades yet. Trades come once they live in a town of the bronze age or later."), small); GUILayout.EndArea(); return; }
            GUILayout.Label(Loc.T("What the grown-ups do in town. Click a name to go to them."), small);
            whoScroll = GUILayout.BeginScrollView(whoScroll);
            foreach (var (trade, folk) in whoList)
            {
                string head = Loc.T(trade); if (head.Length > 0) head = char.ToUpper(head[0]) + head.Substring(1);
                GUILayout.Label($"<b>{head}</b>  <color=#aaa>{folk.Count}</color>", new GUIStyle(label) { richText = true });
                GUILayout.BeginHorizontal();
                int n = 0;
                foreach (var p in folk)
                {
                    if (n > 0 && n % 5 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                    string nm = $"{Loc.T(p.name)} ({(int)p.AgeYears})";
                    if (GUILayout.Button(nm, button, GUILayout.Width(118))) { Game.Selected = p; Game.Cam.Follow(true); window = Window.None; }
                    n++;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void Rebuild(Tribe t)
        {
            whoTribe = t.id; whoBuilt = Time.unscaledTime; whoList.Clear();
            var groups = new Dictionary<string, List<Person>>();
            foreach (var p in Sim.Members(t.id))
            {
                var tr = Sim.TownTrade(p); if (tr == null) continue;
                if (!groups.TryGetValue(tr, out var l)) groups[tr] = l = new List<Person>();
                l.Add(p);
            }
            int Rank(string k) => k == "the mayor" || k == "the king" || k == "the chief" ? 0 : k == "the champion" ? 1 : 2;
            foreach (var kv in groups.OrderBy(kv => Rank(kv.Key)).ThenByDescending(kv => kv.Value.Count)) whoList.Add((kv.Key, kv.Value.OrderBy(p => p.name).ToList()));
            WhoRows = whoList.Count;
        }

        /// <summary>For the visual test.</summary>
        public void OpenWhosWho() { window = Window.WhosWho; }
    }
}
