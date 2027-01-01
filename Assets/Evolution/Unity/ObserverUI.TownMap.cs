using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eighteen: the town map. The streets of the town in view seen from above, with every place where
    /// something is going on (the scenes of town life) marked by a dot in the colour of its kind. Point at a dot to read
    /// what it is; click it to fly there. Round nineteen: a legend that is also a set of filters (click a kind to hide or
    /// show it), "only what's on now", and the names of the town's landmarks written on the map.</summary>
    public partial class ObserverUI
    {
        public static int MapDots, MapLandmarks;
        string mapHover;
        readonly bool[] mapShow = { true, true, true, true, true, true, true, true };
        bool mapOnlyNow;

        static readonly string[] KindNames = { "Everyday life", "Work, trades and shops", "Food, feasts and music", "Law and crime, the later ages", "War, politics, faith, visitors", "Science, schools, medicine", "Births, weddings, funerals", "Markets and trade" };
        static readonly Color[] KindColours =
        {
            new Color(0.5f, 0.85f, 0.45f), new Color(0.95f, 0.75f, 0.3f), new Color(0.9f, 0.45f, 0.6f), new Color(0.55f, 0.65f, 1f),
            new Color(0.85f, 0.85f, 0.85f), new Color(0.4f, 0.9f, 0.9f), new Color(1f, 0.55f, 0.85f), new Color(1f, 0.55f, 0.25f)
        };

        static int KindIndex(string name)
        {
            char c = name.Length > 0 ? name[0] : '0';
            if (c == 'M' && name.Length > 1)
            {
                int k = 0; for (int i = 1; i < name.Length && char.IsDigit(name[i]); i++) k = k * 10 + (name[i] - '0');
                return k <= 4 ? 6 : k <= 8 ? 7 : 5;      // M1–M4 lives, M5–M8 markets, M9–M12 school
            }
            return c switch
            {
                'X' or 'Q' => 1, 'T' or 'Y' or 'Z' => 2, 'U' or 'P' => 3, 'O' or 'W' => 4, 'N' or 'V' or 'S' => 5, _ => 0
            };
        }
        static Color KindOf(string name) => KindColours[KindIndex(name)];

        void TownMapWindow(float W, float H)
        {
            float size = Mathf.Min(W * 0.55f, H * 0.74f), side = 250f;
            var area = CenterWindow(W, H, size + side + 50f, size + 90f, "Town map");
            GUILayout.BeginArea(area);
            var al = AgeLife.Instance; var t = al?.Town;
            if (al == null || t == null || al.Scenes.Count == 0) { GUILayout.Label(Loc.T("Fly close to a town of the bronze age or later to see its map."), small); GUILayout.EndArea(); return; }
            GUILayout.Label($"<b>{Loc.T(t.name)}</b>", new GUIStyle(label) { richText = true, fontSize = label.fontSize + 3 });
            GUILayout.BeginHorizontal();
            var rect = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            GUI.color = new Color(0.12f, 0.16f, 0.11f, 1f); GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white;
            Vec2 c = CityView.Layout.TryGetValue(t.id, out var lay) ? lay.centre : t.home;
            float reach = 60f;
            foreach (var v in al.Scenes) if (v != null) reach = Mathf.Max(reach, Vector2.Distance(new Vector2(v.at.x, v.at.z), new Vector2(c.x, c.y)) + 20f);
            reach = Mathf.Min(reach, 900f);
            Vector2 ToMap(float x, float z) => new Vector2(rect.x + rect.width * 0.5f + (x - c.x) / reach * rect.width * 0.5f, rect.y + rect.height * 0.5f - (z - c.y) / reach * rect.height * 0.5f);
            // the streets
            if (lay.lines != null) foreach (var l in lay.lines) for (int i = 0; i + 1 < l.Count; i++) Line(ToMap(l[i].x, l[i].z), ToMap(l[i + 1].x, l[i + 1].z), new Color(0.75f, 0.72f, 0.62f, 0.8f), 2f);
            // the camera, as a small square of where we are
            var cp = Game.Cam.transform.position; var cm = ToMap(cp.x, cp.z);
            if (rect.Contains(cm)) { GUI.color = Color.white; GUI.DrawTexture(new Rect(cm.x - 4, cm.y - 4, 8, 8), Texture2D.whiteTexture); }
            // the places
            mapHover = null; int n = 0;
            var landmarks = new List<AgeLife.Vig>();
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null) continue;
                int kind = KindIndex(v.name); if (!mapShow[kind]) continue;
                bool on = v.go.activeInHierarchy; if (mapOnlyNow && !on) continue;
                var m = ToMap(v.at.x, v.at.z); if (!rect.Contains(m)) continue;
                var r = new Rect(m.x - (on ? 6 : 4), m.y - (on ? 6 : 4), on ? 12 : 8, on ? 12 : 8);
                var col = KindColours[kind]; if (!on) col.a = 0.45f;
                GUI.color = col; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                n++;
                if (v.view >= 16f) landmarks.Add(v);
                if (r.Contains(Event.current.mousePosition)) mapHover = ObserverCamera.Caption(v.name);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Game.Cam.SetTour(false); Game.Cam.SetDirector(false); Game.Cam.FocusOn(new Vec2(v.at.x, v.at.z), Sim.world, false); window = Window.None; }
            }
            MapDots = n;
            // the landmarks (the big places: the stadium, the cathedral, the airport...) named on the map, the biggest first
            landmarks.Sort((a, b) => b.view.CompareTo(a.view));
            var tag = new GUIStyle(small) { fontSize = Mathf.Max(10, small.fontSize - 1), wordWrap = false };
            var placed = new List<Rect>(); int lm = 0;
            foreach (var v in landmarks)
            {
                if (lm >= 10) break;
                var m = ToMap(v.at.x, v.at.z); string cap = ObserverCamera.Caption(v.name);
                var sz = tag.CalcSize(new GUIContent(cap));
                var r = new Rect(Mathf.Clamp(m.x + 8, rect.x, rect.xMax - sz.x), Mathf.Clamp(m.y - sz.y * 0.5f, rect.y, rect.yMax - sz.y), sz.x, sz.y);
                bool clash = false; foreach (var q in placed) if (q.Overlaps(r)) { clash = true; break; }
                if (clash) continue;
                placed.Add(r); lm++;
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(r.x - 2, r.y, r.width + 4, r.height), Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(r, cap, tag);
            }
            MapLandmarks = lm;
            // the legend: click a kind to hide or show it
            GUILayout.Space(10);
            GUILayout.BeginVertical(GUILayout.Width(side));
            GUILayout.Label(Loc.T("Kinds of places (click to hide or show)"), small);
            for (int k = 0; k < KindNames.Length; k++)
            {
                GUILayout.BeginHorizontal();
                var chip = GUILayoutUtility.GetRect(14, 14, GUILayout.Width(14), GUILayout.Height(14));
                var col = KindColours[k]; if (!mapShow[k]) col.a = 0.25f;
                GUI.color = col; GUI.DrawTexture(new Rect(chip.x, chip.y + 3, 12, 12), Texture2D.whiteTexture); GUI.color = Color.white;
                if (GUILayout.Button((mapShow[k] ? "" : "<color=#888>") + Loc.T(KindNames[k]) + (mapShow[k] ? "" : "</color>"), new GUIStyle(small) { richText = true, alignment = TextAnchor.MiddleLeft })) mapShow[k] = !mapShow[k];
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(6);
            mapOnlyNow = GUILayout.Toggle(mapOnlyNow, " " + Loc.T("Only what's going on now"));
            if (GUILayout.Button(Loc.T("Show all"), button)) { for (int k = 0; k < mapShow.Length; k++) mapShow[k] = true; mapOnlyNow = false; }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label(mapHover ?? Loc.T("Point at a place to see what it is. Click to fly there. Big dots: going on now."), small);
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------ round twenty-one: what's on now
        public static int OnNowRows;
        Vector2 onNowScroll;
        /// <summary>The scenes of the town in view that are happening right now (their own hour, day or event has come,
        /// not just "always there"), nearest first. Click one to fly there.</summary>
        void OnNowWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 440f, Mathf.Min(560f, H * 0.8f), "On now");
            GUILayout.BeginArea(area);
            var al = AgeLife.Instance; var t = al?.Town;
            if (al == null || t == null) { GUILayout.Label(Loc.T("Fly close to a town of the bronze age or later to see what's on in it."), small); GUILayout.EndArea(); return; }
            GUILayout.Label($"<b>{Loc.T(t.name)}</b> · " + Loc.T(Sim.world.HourOfDay < 12f ? "morning" : Sim.world.HourOfDay < 18f ? "afternoon" : "evening") + $" {(int)Sim.world.HourOfDay:00}:{(int)(Sim.world.HourOfDay * 60f) % 60:00}", new GUIStyle(label) { richText = true });
            var cp = Game.Cam.transform.position;
            var on = new List<AgeLife.Vig>();
            foreach (var v in al.Scenes) if (v != null && v.go != null && al.Happening(v) && !al.AlwaysThere(v)) on.Add(v);
            on.Sort((a, b) => (a.at - cp).sqrMagnitude.CompareTo((b.at - cp).sqrMagnitude));
            OnNowRows = on.Count;
            if (on.Count == 0) GUILayout.Label(Loc.T("Nothing special is going on right now. Try another hour."), small);
            onNowScroll = GUILayout.BeginScrollView(onNowScroll);
            foreach (var v in on)
            {
                GUILayout.BeginHorizontal();
                var chip = GUILayoutUtility.GetRect(12, 12, GUILayout.Width(12), GUILayout.Height(18));
                GUI.color = KindOf(v.name); GUI.DrawTexture(new Rect(chip.x, chip.y + 4, 10, 10), Texture2D.whiteTexture); GUI.color = Color.white;
                int m = Mathf.RoundToInt(Vector3.Distance(v.at, cp));
                if (GUILayout.Button(ObserverCamera.Caption(v.name) + $"  <color=#999>{m} m</color>", new GUIStyle(button) { richText = true, alignment = TextAnchor.MiddleLeft }))
                { Game.Cam.SetTour(false); Game.Cam.SetDirector(false); Game.Cam.FocusOn(new Vec2(v.at.x, v.at.z), Sim.world, false); window = Window.None; }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        /// <summary>For the visual test.</summary>
        public void OpenOnNow() { window = Window.OnNow; }

        // ------------------------------------------------------------ round twenty-four: the town's calendar
        public static int CalendarRows; Vector2 calScroll;
        long skipTo = -1; int skipFrom = 3;
        /// <summary>The feasts, fairs and holidays coming up in the town in view over the next 60 days (what the town keeps,
        /// by its age and what it has), soonest first. Click one to run the days on quickly to it.</summary>
        void CalendarWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 460f, Mathf.Min(580f, H * 0.82f), "Calendar");
            GUILayout.BeginArea(area);
            var al = AgeLife.Instance; var t = al?.Town;
            if (t == null) { GUILayout.Label(Loc.T("Fly close to a town of the bronze age or later to see its calendar."), small); GUILayout.EndArea(); return; }
            GUILayout.Label($"<b>{Loc.T(t.name)}</b> · " + Loc.T("the coming days"), new GUIStyle(label) { richText = true });
            var rows = CalendarFor(t, 60);
            CalendarRows = rows.Count;
            calScroll = GUILayout.BeginScrollView(calScroll);
            foreach (var (days, hour, what) in rows)
            {
                string when = days == 0 ? Loc.T("today") : days == 1 ? Loc.T("tomorrow") : string.Format(Loc.T("in {0} days"), days);
                if (GUILayout.Button($"{Loc.T(what)}  <color=#999>{when} · {(int)hour:00}:{(int)(hour * 60f) % 60:00}</color>", new GUIStyle(button) { richText = true, alignment = TextAnchor.MiddleLeft }))
                {
                    long target = (long)(Sim.world.Day + days) * World.MinutesPerDay + (long)(hour * 60f);
                    if (target > Sim.world.minute) { skipTo = target; skipFrom = Game.speedIndex == 0 ? 3 : Game.speedIndex; Game.started = true; }
                    window = Window.None;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label(Loc.T("Click one to run the days on quickly to it."), small);
            GUILayout.EndArea();
        }

        /// <summary>Called every frame: while running on to a day from the calendar, fast until the day before, then
        /// slower, then back to the speed you had.</summary>
        void CalendarSkip()
        {
            if (skipTo < 0 || Sim == null) return;
            long left = skipTo - Sim.world.minute;
            if (left <= 0) { Game.speedIndex = skipFrom; skipTo = -1; return; }
            Game.speedIndex = left > World.MinutesPerDay * 2 ? 6 : left > 120 ? 5 : 4;
        }

        /// <summary>The town's coming events: (days from now, hour, name).</summary>
        public List<(int days, float hour, string what)> CalendarFor(Tribe t, int ahead)
        {
            var list = new List<(int, float, string)>();
            int era = (int)t.era, today = Sim.world.DayOfYear; float now = Sim.world.HourOfDay;
            void Add(int dayOfYear, float hour, string what, bool ok)
            {
                if (!ok) return;
                int d = ((dayOfYear - today) % World.DaysPerYear + World.DaysPerYear) % World.DaysPerYear;
                if (d == 0 && hour < now) d = World.DaysPerYear;
                if (d <= ahead) list.Add((d, hour, what));
            }
            Add(World.DaysPerYear - 1, 23f, "the New Year at midnight", era >= 2);
            Add(5, 10f, "the blessing of the waters at Epiphany", era >= 3);
            Add(25, 10f, "the national day parade", era >= 5 && t.rule >= Rule.Kingdom);
            Add(40, 21f, "the spring candles", era >= 2);
            Add(54, 10f, "kites on Clean Monday", era >= 3);
            Add(100, 9f, "dyeing the red eggs", era >= 3);
            Add(101, 20f, "the Epitaphios carried through the streets", era >= 3);
            Add(102, 23.5f, "Christ is risen at midnight", era >= 3);
            Add(103, 10f, "lambs on the spit on Easter Sunday", era >= 3);
            Add(120, 9f, "the science fair", era >= 5 && t.school >= 2);
            Add(120, 8f, "the flock going up to the summer pastures", era >= 2 && era <= 6);
            Add(165, 10f, "sports day", t.school >= 2);
            Add(225, 19f, "the saint's-day feast", era >= 3 && era <= 8);
            Add(255, 9f, "the trade fair", t.market >= 1);
            Add(280, 8f, "the flock coming down from the mountain", era >= 2 && era <= 6);
            Add(340, 15f, "carnival in the street", era >= 3);
            Add(340, 16f, "the Christmas market opens", era >= 5);
            Add(352, 11f, "carol singers at the doors", era >= 3);
            // the weekly ones: the next market day and auction
            for (int k = 0; k < 7; k++) { int dd = Sim.world.Day + k; if (dd % 7 == 2 && era >= 3 && (k > 0 || now < 13f)) { list.Add((k, 6.5f, "market day")); break; } }
            for (int k = 0; k < 7; k++) { int dd = Sim.world.Day + k; if (dd % 7 == 4 && era >= 4 && era <= 6 && (k > 0 || now < 12f)) { list.Add((k, 9f, "the livestock auction")); break; } }
            list.Sort((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : a.Item2.CompareTo(b.Item2));
            return list;
        }
        /// <summary>For the visual test.</summary>
        public void OpenCalendar() { window = Window.Calendar; }

        /// <summary>For the visual test.</summary>
        public void OpenTownMap() { window = Window.TownMap; }
        /// <summary>For the visual test: hide one kind of place on the map.</summary>
        public void MapHideKind(int k) { if (k >= 0 && k < mapShow.Length) mapShow[k] = false; }
    }
}
