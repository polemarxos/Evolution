using System.Collections.Generic;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The gallery of great minds: a painted portrait of each (skin, hair and the clothes of their age, in an old
    /// gilt frame), when they lived, what they first found and where. Click one to fly to them if they are alive.</summary>
    public partial class ObserverUI
    {
        Vector2 greatsScroll;
        readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();

        void GreatsWindow(float W, float H)
        {
            var area = CenterWindow(W, H, 760, H * 0.82f, "Great minds");
            GUILayout.BeginArea(area);
            var gs = Sim.greats;
            if (gs.Count == 0) { GUILayout.Label(Loc.T("No one has yet been the first anywhere to master something new. The first great minds appear once the people leave the old stone age behind."), small); GUILayout.EndArea(); return; }
            GUILayout.Label(Loc.T($"{gs.Count} great minds so far, newest first. Click a portrait to go to them."), small);
            greatsScroll = GUILayout.BeginScrollView(greatsScroll);
            for (int i = gs.Count - 1; i >= 0; i--)
            {
                var g = gs[i];
                GUILayout.BeginHorizontal();
                var tex = Portrait(g);
                var r = GUILayoutUtility.GetRect(96, 120, GUILayout.Width(96), GUILayout.Height(120));
                GUI.DrawTexture(r, tex);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    var p = Sim.Get(g.personId);
                    if (p != null && p.alive) { Game.Selected = p; Game.Cam.Follow(true); window = Window.None; }
                }
                GUILayout.BeginVertical();
                string tribe = g.tribe >= 0 && g.tribe < Sim.tribes.Count ? Sim.tribes[g.tribe].name : "";
                GUILayout.Label($"<b>{g.name}</b>  <color=#bbb>{Loc.T(tribe)}</color>", new GUIStyle(label) { richText = true, fontSize = label.fontSize + 2 });
                GUILayout.Label(Loc.T(g.died >= 0 ? $"Born about year {g.born}, died in year {g.died}." : $"Born about year {g.born}. Still alive."), small);
                string firsts = string.Join(", ", g.ideas.Select(x => Loc.T(Ideas.Name(x))));
                GUILayout.Label(Loc.T(g.ideas.Count == 1 ? "The first anywhere to master:" : "The first anywhere to master these:") + " " + firsts, new GUIStyle(small) { wordWrap = true });
                var p2 = Sim.Get(g.personId);
                if (p2 != null && p2.life != null && p2.life.Count > 0)
                {
                    var last = p2.life[p2.life.Count - 1];
                    GUILayout.Label($"<i>{Loc.T(last.text)}</i>", new GUIStyle(small) { richText = true, wordWrap = true });
                }
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.Space(8);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>A small painted portrait: a dark background with a warm light from one side, the head and shoulders in the
        /// person's own colouring and the clothes of their age, and a gilt frame.</summary>
        Texture2D Portrait(Great g)
        {
            if (portraits.TryGetValue(g.personId, out var t) && t != null) return t;
            const int W = 96, H = 120;
            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(g.personId * 7919 + 13);
            Color skin = Color.Lerp(new Color(0.96f, 0.82f, 0.72f), new Color(0.36f, 0.24f, 0.17f), g.skin);
            Color hair = g.hair < 0.25f ? Color.Lerp(new Color(0.06f, 0.05f, 0.05f), new Color(0.25f, 0.16f, 0.1f), g.hair * 4f) : g.hair < 0.7f ? Color.Lerp(new Color(0.3f, 0.2f, 0.12f), new Color(0.7f, 0.55f, 0.3f), (g.hair - 0.25f) / 0.45f) : Color.Lerp(new Color(0.75f, 0.6f, 0.35f), new Color(0.65f, 0.25f, 0.1f), (g.hair - 0.7f) / 0.3f);
            if (g.died >= 0 && g.died - g.born > 60) hair = Color.Lerp(hair, new Color(0.8f, 0.8f, 0.78f), 0.7f);
            Era era = g.tribe >= 0 && g.tribe < Sim.tribes.Count ? Sim.tribes[g.tribe].era : Era.BronzeAge;
            Color cloth = era <= Era.IronAge ? new Color(0.55f, 0.4f, 0.25f) : era <= Era.MillsAndPrint ? new Color(0.35f, 0.12f, 0.12f) : era <= Era.EnginesAndWires ? new Color(0.1f, 0.1f, 0.12f) : era <= Era.Information ? new Color(0.22f, 0.3f, 0.45f) : new Color(0.85f, 0.86f, 0.9f);
            Color collar = era >= Era.MillsAndPrint && era <= Era.EnginesAndWires ? new Color(0.95f, 0.93f, 0.88f) : cloth * 1.2f;
            Color bg0 = new Color(0.12f, 0.09f, 0.07f), bg1 = new Color(0.32f, 0.24f, 0.16f);
            float cx = W * 0.5f, headY = H * 0.6f, hr = W * 0.17f;
            bool longHair = g.female || rnd.NextDouble() < 0.2;
            bool beard = !g.female && rnd.NextDouble() < (era <= Era.Industry ? 0.5 : 0.15);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x, fy = y;
                    // background: warm light from the left
                    Color c = Color.Lerp(bg1, bg0, Mathf.Clamp01((fx / W) * 0.8f + Mathf.Abs(fy / H - 0.6f) * 0.6f));
                    // shoulders and body
                    float sh = headY - hr * 1.9f;
                    if (fy < sh && Mathf.Abs(fx - cx) < W * 0.42f - (sh - fy) * -0.1f) { c = cloth * (0.8f + 0.25f * (1f - fx / W)); if (Mathf.Abs(fx - cx) < hr * 0.55f && fy > sh - hr * 0.5f) c = collar * (0.85f + 0.2f * (1f - fx / W)); }
                    // neck
                    if (fy >= sh - 2 && fy < headY - hr * 0.8f && Mathf.Abs(fx - cx) < hr * 0.45f) c = skin * 0.8f;
                    // long hair behind the head
                    float dxh = (fx - cx) / (hr * 1.25f), dyh = (fy - (headY - hr * 0.3f)) / (hr * 1.7f);
                    if (longHair && dxh * dxh + dyh * dyh < 1f && fy < headY + hr) c = hair * (0.75f + 0.3f * (1f - fx / W));
                    // the face (an oval), lit from the left
                    float dx = (fx - cx) / hr, dy = (fy - headY) / (hr * 1.28f);
                    float d2 = dx * dx + dy * dy;
                    if (d2 < 1f)
                    {
                        float light = 0.75f + 0.35f * (1f - (dx + 1f) * 0.5f) - d2 * 0.12f;
                        c = skin * light;
                        // eyes, brows, mouth
                        if (Mathf.Abs(dy - 0.12f) < 0.07f && (Mathf.Abs(dx + 0.38f) < 0.12f || Mathf.Abs(dx - 0.38f) < 0.12f)) c = new Color(0.12f, 0.09f, 0.08f);
                        if (Mathf.Abs(dy - 0.3f) < 0.04f && (Mathf.Abs(dx + 0.38f) < 0.2f || Mathf.Abs(dx - 0.38f) < 0.2f)) c = hair * 0.7f;
                        if (Mathf.Abs(dy + 0.45f) < 0.04f && Mathf.Abs(dx) < 0.25f) c = new Color(0.5f, 0.25f, 0.22f) * light;
                        if (Mathf.Abs(dx) < 0.07f && dy < 0.05f && dy > -0.25f) c *= 0.92f;
                        if (beard && dy < -0.25f && d2 > 0.15f) c = hair * 0.85f;
                    }
                    // hair on top
                    float ht = (fy - (headY + hr * 0.45f)) / (hr * 0.9f);
                    if (ht > 0f && dx * dx + (dy - 0.2f) * (dy - 0.2f) < 1.25f && fy < headY + hr * 1.45f) c = hair * (0.8f + 0.3f * (1f - fx / W));
                    // brush strokes and canvas grain
                    float n = Mathf.PerlinNoise(fx * 0.35f + g.personId, fy * 0.12f) * 0.12f - 0.06f;
                    c = new Color(c.r + n, c.g + n, c.b + n * 0.8f);
                    // the gilt frame
                    int edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    if (edge < 7) { float gl = 0.75f + 0.25f * Mathf.Sin(edge * 0.9f + (x + y) * 0.05f); c = new Color(0.78f, 0.6f, 0.25f) * gl; }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            t.SetPixels(px); t.Apply();
            portraits[g.personId] = t;
            return t;
        }
    }
}
