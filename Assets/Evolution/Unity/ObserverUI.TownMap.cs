using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round eighteen: the town map. The streets of the town in view seen from above, with every place where
    /// something is going on (the scenes of town life) marked by a dot in the colour of its kind. Point at a dot to read
    /// what it is; click it to fly there.</summary>
    public partial class ObserverUI
    {
        public static int MapDots;
        string mapHover;

        static Color KindOf(string name)
        {
            char c = name.Length > 0 ? name[0] : '0';
            return c switch
            {
                'X' or 'Q' => new Color(0.95f, 0.75f, 0.3f),      // work, trades, shops
                'T' or 'Y' or 'Z' => new Color(0.9f, 0.45f, 0.6f),      // food, feasts, music
                'U' or 'P' => new Color(0.55f, 0.65f, 1f),      // law, crime, the later ages
                'O' or 'W' => new Color(0.85f, 0.85f, 0.85f),      // war, politics, faith, visitors
                'N' or 'V' or 'S' => new Color(0.4f, 0.9f, 0.9f),      // science, schools, medicine
                _ => new Color(0.5f, 0.85f, 0.45f)      // everyday life
            };
        }

        void TownMapWindow(float W, float H)
        {
            float size = Mathf.Min(W * 0.6f, H * 0.78f);
            var area = CenterWindow(W, H, size + 40f, size + 90f, "Town map");
            GUILayout.BeginArea(area);
            var al = AgeLife.Instance; var t = al?.Town;
            if (al == null || t == null || al.Scenes.Count == 0) { GUILayout.Label(Loc.T("Fly close to a town of the bronze age or later to see its map."), small); GUILayout.EndArea(); return; }
            GUILayout.Label($"<b>{Loc.T(t.name)}</b>", new GUIStyle(label) { richText = true, fontSize = label.fontSize + 3 });
            var rect = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            GUI.color = new Color(0.12f, 0.16f, 0.11f, 1f); GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white;
            Vec2 c = CityView.Layout.TryGetValue(t.id, out var lay) ? lay.centre : t.home;
            float reach = 60f;
            foreach (var v in al.Scenes) if (v != null) reach = Mathf.Max(reach, Vector2.Distance(new Vector2(v.at.x, v.at.z), new Vector2(c.x, c.y)) + 20f);
            reach = Mathf.Min(reach, 900f);
            Vector2 ToMap(float x, float z) => new Vector2(rect.x + rect.width * 0.5f + (x - c.x) / reach * rect.width * 0.5f, rect.y + rect.height * 0.5f - (z - c.y) / reach * rect.height * 0.5f);
            // the streets
            if (lay.lines != null) foreach (var l in lay.lines) for (int i = 0; i + 1 < l.Count; i++) Line(ToMap(l[i].x, l[i].z), ToMap(l[i + 1].x, l[i + 1].z), new Color(0.75f, 0.72f, 0.62f, 0.8f), 2f);
            // the camera, as a small triangle of where we are
            var cp = Game.Cam.transform.position; var cm = ToMap(cp.x, cp.z);
            if (rect.Contains(cm)) { GUI.color = Color.white; GUI.DrawTexture(new Rect(cm.x - 4, cm.y - 4, 8, 8), Texture2D.whiteTexture); }
            // the places
            mapHover = null; int n = 0;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null) continue;
                var m = ToMap(v.at.x, v.at.z); if (!rect.Contains(m)) continue;
                bool on = v.go.activeInHierarchy;
                var r = new Rect(m.x - (on ? 6 : 4), m.y - (on ? 6 : 4), on ? 12 : 8, on ? 12 : 8);
                var col = KindOf(v.name); if (!on) col.a = 0.45f;
                GUI.color = col; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                n++;
                if (r.Contains(Event.current.mousePosition)) mapHover = ObserverCamera.Caption(v.name);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Game.Cam.SetTour(false); Game.Cam.SetDirector(false); Game.Cam.FocusOn(new Vec2(v.at.x, v.at.z), Sim.world, false); window = Window.None; }
            }
            MapDots = n;
            GUILayout.Label(mapHover ?? Loc.T("Point at a place to see what it is. Click to fly there. Big dots: going on now."), small);
            GUILayout.EndArea();
        }

        /// <summary>For the visual test.</summary>
        public void OpenTownMap() { window = Window.TownMap; }
    }
}
