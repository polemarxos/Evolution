using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// "What's happening now": a list of the things worth watching at this moment (a birth coming, a sick child, a
    /// hunt, a healer at work, boats out, a fire, a wedding or a death in the last days), each with a button that takes
    /// the camera there. And the town-growth view: the camera circles high over the biggest town while the years fly.
    /// </summary>
    public partial class ObserverUI
    {
        struct NowItem { public string text; public Person who; public Vec2 where; public int rank; public Color color; }
        readonly List<NowItem> nowItems = new List<NowItem>();
        float nowRefresh;

        void BuildNow()
        {
            nowItems.Clear();
            var w = Sim.world;
            void Add(int rank, string text, Person p, Vec2 at, Color c) => nowItems.Add(new NowItem { rank = rank, text = text, who = p, where = at, color = c });
            var warm = new Color(1f, 0.85f, 0.55f); var bad = new Color(1f, 0.55f, 0.5f); var calm = new Color(0.75f, 0.9f, 1f); var green = new Color(0.65f, 0.95f, 0.6f);
            foreach (var p in Sim.AliveNow)
            {
                if (!p.alive) continue;
                var a = p.action;
                if (p.pregnant && w.Day - p.conceivedDay >= 255) Add(9, $"{p.name} will give birth any day now", p, p.pos, warm);
                if (p.AgeYears < 5f && p.sickness > 0.35f) Add(8, $"Little {p.name} has a fever", p, p.pos, bad);
                else if (p.sickness > 0.5f) Add(6, $"{p.name} is very sick", p, p.pos, bad);
                if (p.injury > 0.45f) Add(6, $"{p.name} is badly hurt", p, p.pos, bad);
                if (a == null) continue;
                switch (a.kind)
                {
                    case ActionKind.Hunt: if (a.arrived || Vec2.Dist(p.pos, a.target) < 60f) Add(7, $"{p.name} is hunting", p, p.pos, warm); break;
                    case ActionKind.Heal: if (a.other != null && a.other != p) Add(6, $"{p.name} is caring for {a.other.name}", p, p.pos, green); break;
                    case ActionKind.Experiment: if (a.arrived) Add(5, $"{p.name} is trying something new", p, p.pos, calm); break;
                    case ActionKind.Teach: if (a.arrived && a.other != null) Add(5, $"{p.name} is teaching {a.other.name}", p, p.pos, calm); break;
                    case ActionKind.Build: if (a.arrived) Add(4, $"{p.name} is building", p, p.pos, calm); break;
                    case ActionKind.Dance: Add(5, $"{p.name} is dancing", p, p.pos, warm); break;
                    case ActionKind.Bury: Add(7, $"{p.name} is burying the dead", p, p.pos, bad); break;
                    case ActionKind.Voyage: Add(6, $"{p.name} is at sea", p, p.pos, calm); break;
                    case ActionKind.Flee: Add(8, $"{p.name} is running for their life", p, p.pos, bad); break;
                    case ActionKind.Fish: if (a.arrived) Add(3, $"{p.name} is fishing", p, p.pos, calm); break;
                    case ActionKind.Plant: if (a.arrived) Add(3, $"{p.name} is working in the fields", p, p.pos, green); break;
                }
                if (p.onBoat && a.kind != ActionKind.Voyage) Add(5, $"{p.name} is out in a boat", p, p.pos, calm);
            }
            foreach (var f in w.fires) if (f.alive && f.kind == FireKind.Wild) { Add(8, "A wildfire is burning", null, f.pos, bad); break; }
            if (w.flood > 0.3f) Add(8, "The river is in flood", null, Sim.tribes.Count > 0 ? Sim.tribes[0].home : new Vec2(), bad);
            // the last few days of the chronicle: births, deaths, weddings, first discoveries
            int shownRecent = 0;
            for (int i = Sim.chronicle.entries.Count - 1; i >= 0 && shownRecent < 8; i--)
            {
                var e = Sim.chronicle.entries[i];
                if (w.minute - e.minute > World.MinutesPerDay * 3) break;
                if (e.kind != EventKind.Birth && e.kind != EventKind.Death && e.kind != EventKind.Bond && e.kind != EventKind.Discovery && e.kind != EventKind.Milestone && e.kind != EventKind.War) continue;
                var who = Sim.Get(e.personId);
                Add(2, e.text, who != null && who.alive ? who : null, e.where, KindColor(e.kind));
                shownRecent++;
            }
            // rarest and most dramatic first; then one line per person at most
            var seen = new HashSet<int>();
            var sorted = nowItems.OrderByDescending(n => n.rank).Where(n => n.who == null || seen.Add(n.who.id)).Take(40).ToList();
            nowItems.Clear(); nowItems.AddRange(sorted);
        }

        void NowWindow(float W, float H)
        {
            if (Time.unscaledTime > nowRefresh) { nowRefresh = Time.unscaledTime + 1f; BuildNow(); }
            var area = CenterWindow(W, H, 560, Mathf.Min(H - 120, 620), "What's happening now (I)");
            GUILayout.BeginArea(area);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.T(townWatch ? "Stop watching the town grow" : "Watch the town grow (years fly by)"), townWatch ? buttonOn : button)) SetTownWatch(!townWatch);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            windowScroll = GUILayout.BeginScrollView(windowScroll);
            if (nowItems.Count == 0) GUILayout.Label(Loc.T("All is quiet. Everyone is going about their day."), small);
            foreach (var n in nowItems)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Loc.T(n.text), new GUIStyle(label) { wordWrap = true, normal = { textColor = n.color } }, GUILayout.Width(area.width - 100));
                if (GUILayout.Button(Loc.T("Watch"), button, GUILayout.Width(70)))
                {
                    SetTownWatch(false);
                    if (n.who != null && n.who.alive) { Game.Selected = n.who; Game.Cam.Follow(true); }
                    else Game.Cam.FocusOn(n.where, Sim.world, false);
                    window = Window.None;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ watching the town grow

        bool townWatch;
        int townWatchSpeedBefore;
        float townAngle;

        void SetTownWatch(bool on)
        {
            if (on == townWatch) return;
            townWatch = on;
            var oc = Game.Cam;
            if (on)
            {
                townWatchSpeedBefore = Game.speedIndex;
                Game.speedIndex = EvolutionGame.SpeedNames.Length - 2;         // ten days a second: a year in half a minute
                oc.SetDirector(false); oc.Follow(false);
                oc.enabled = false;
                window = Window.None;
            }
            else
            {
                Game.speedIndex = townWatchSpeedBefore;
                oc.enabled = true;
            }
        }

        /// <summary>The camera circles the biggest town (or the band's home) slowly, high enough to see it all; the
        /// circle widens as the town spreads.</summary>
        void TownWatchCamera()
        {
            if (!townWatch || Game == null || Sim == null) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { SetTownWatch(false); return; }
            Tribe big = null;
            foreach (var t in Sim.tribes) if (!t.extinct && (big == null || t.townsfolk > big.townsfolk)) big = t;
            if (big == null) return;
            var cam = Camera.main; if (cam == null) return;
            float size = 120f + Mathf.Sqrt(Mathf.Max(0f, big.townsfolk)) * 2.2f;
            size = Mathf.Min(size, 900f);
            townAngle += Time.unscaledDeltaTime * 0.06f;
            var c = WorldView.ToWorld(Sim.world, big.home, 0f);
            var pos = c + new Vector3(Mathf.Cos(townAngle), 0f, Mathf.Sin(townAngle)) * size;
            pos.y = Mathf.Max(Sim.world.HeightAt(new Vec2(pos.x, pos.z)), c.y) + size * 0.55f;
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, Mathf.Clamp01(Time.unscaledDeltaTime * 2f));
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(c - cam.transform.position), Mathf.Clamp01(Time.unscaledDeltaTime * 3f));
        }

        void TownWatchOverlay(float W, float H)
        {
            if (!townWatch) return;
            Tribe big = null;
            foreach (var t in Sim.tribes) if (!t.extinct && (big == null || t.townsfolk > big.townsfolk)) big = t;
            string line = Loc.T($"Year {Sim.world.Year}") + (big != null && big.townsfolk >= 1f ? "  ·  " + Loc.T($"{big.name}: {FormatBig(big.townsfolk + Sim.Members(big.id).Count)} people") : "")
                + "  ·  " + Loc.T(Ideas.EraNames[big != null ? (int)big.era : 0]);
            var st = new GUIStyle(header) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(0, H - 90, W, 32), line, st);
            GUI.Label(new Rect(0, H - 60, W, 24), Loc.T("Esc or right-click to stop"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }
    }
}
