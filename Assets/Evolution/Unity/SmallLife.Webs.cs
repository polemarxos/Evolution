using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Autumn mornings: orb webs strung between the grass tufts and bushes, beaded with dew so they show
    /// silver in the low sun, gone once the day warms and dries them out.</summary>
    public partial class SmallLife
    {
        Material webMat; Mesh webQuad;
        readonly List<Matrix4x4> webs = new List<Matrix4x4>();
        readonly List<Matrix4x4> websPlaced = new List<Matrix4x4>();
        Vector3 webCentre; bool websOut;
        public static bool TestWebs; public static int WebsShown; public static Vector3 FirstWeb;

        void Webs(Vector3 cp, float h, float d)
        {
            WebsShown = 0;
            bool webTime = TestWebs || (d > 195f && d < 275f && h > 5.5f && h < 10.5f && !world.raining && world.wind < 0.6f && world.snow < 0.2f);
            if (!webTime) { websOut = false; return; }
            if (webMat == null) MakeWebs();
            if (!websOut || (new Vector2(webCentre.x - cp.x, webCentre.z - cp.z)).sqrMagnitude > 10f * 10f)
            {
                websPlaced.Clear(); websOut = true; webCentre = cp;
                var sr = new System.Random((int)(cp.x * 3f) ^ (int)(cp.z * 7f));
                for (int k = 0; k < 40 && websPlaced.Count < 9; k++)
                {
                    float a = (float)sr.NextDouble() * Mathf.PI * 2f, r = TestWebs ? 1.5f + (float)sr.NextDouble() * 3f : 3f + (float)sr.NextDouble() * 11f;
                    var q = new Vec2(cp.x + Mathf.Cos(a) * r, cp.z + Mathf.Sin(a) * r);
                    var bi = world.BiomeAt(q);
                    if ((bi != Biome.Grassland && bi != Biome.Forest) || world.IsWaterAt(q) || Wet(q.x, q.y)) continue;
                    float size = 0.28f + (float)sr.NextDouble() * 0.2f;
                    var at = GroundAt(q, 0.16f + size * 0.5f + (float)sr.NextDouble() * 0.15f);
                    websPlaced.Add(Matrix4x4.TRS(at, Quaternion.Euler((float)sr.NextDouble() * 16f - 8f, (float)sr.NextDouble() * 360f, (float)sr.NextDouble() * 20f - 10f), new Vector3(size, size, 1f)));
                }
            }
            foreach (var m in websPlaced)
            {
                // a breath of air makes the web belly and tremble
                webs.Add(m * Matrix4x4.Rotate(Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + m.m03) * 4f * (0.3f + world.wind), 0f, 0f)));
                if (WebsShown == 0) FirstWeb = m.GetColumn(3);
                WebsShown++;
            }
            if (webs.Count > 0)
            {
                var rp = new RenderParams(webMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = props, worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f) };
                Graphics.RenderMeshInstanced(rp, webQuad, 0, webs);
                webs.Clear();
            }
        }

        void MakeWebs()
        {
            const int N = 512;
            var px = new Color32[N * N];
            var sr = new System.Random(11);
            float cx = N * 0.5f, cy = N * 0.47f;
            void Dot(float x, float y, float rad, byte a, byte w)
            {
                int x0 = Mathf.FloorToInt(x - rad - 1), x1 = Mathf.CeilToInt(x + rad + 1), y0 = Mathf.FloorToInt(y - rad - 1), y1 = Mathf.CeilToInt(y + rad + 1);
                for (int yy = Mathf.Max(0, y0); yy <= Mathf.Min(N - 1, y1); yy++)
                    for (int xx = Mathf.Max(0, x0); xx <= Mathf.Min(N - 1, x1); xx++)
                    {
                        float dd = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y));
                        if (dd > rad) continue;
                        int i = yy * N + xx;
                        if (px[i].a < a) px[i] = new Color32(w, w, (byte)Mathf.Min(255, w + 8), a);
                    }
            }
            void Line(float x0, float y0, float x1, float y1, float width, bool beads)
            {
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                int steps = Mathf.CeilToInt(len * 1.5f);
                for (int k = 0; k <= steps; k++)
                {
                    float u = k / (float)steps;
                    Dot(Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, u), width, 120, 190);
                }
                if (!beads) return;
                // dew: beads strung along the silk, bigger and brighter ones here and there
                for (float u = (float)sr.NextDouble() * 0.05f; u < 1f; u += 0.05f + (float)sr.NextDouble() * 0.09f)
                    Dot(Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, u), 1.6f + (float)sr.NextDouble() * (sr.NextDouble() < 0.1 ? 1.6f : 0.6f), 230, 245);
            }
            // the frame threads and spokes out from the hub
            int spokes = 18;
            float[] reach = new float[spokes];
            for (int s = 0; s < spokes; s++)
            {
                float a = s / (float)spokes * Mathf.PI * 2f + (float)sr.NextDouble() * 0.1f;
                reach[s] = N * (0.4f + (float)sr.NextDouble() * 0.06f);
                Line(cx, cy, cx + Mathf.Cos(a) * reach[s], cy + Mathf.Sin(a) * reach[s], 0.9f, true);
            }
            for (int s = 0; s < spokes; s++)
            {
                float a0 = s / (float)spokes * Mathf.PI * 2f, a1 = (s + 1) / (float)spokes * Mathf.PI * 2f;
                Line(cx + Mathf.Cos(a0) * reach[s], cy + Mathf.Sin(a0) * reach[s], cx + Mathf.Cos(a1) * reach[(s + 1) % spokes], cy + Mathf.Sin(a1) * reach[(s + 1) % spokes], 1.1f, false);
            }
            // the sticky spiral, from near the hub out to the frame, in straight runs between the spokes
            for (float ring = N * 0.06f; ring < N * 0.38f; ring += N * 0.019f)
                for (int s = 0; s < spokes; s++)
                {
                    float a0 = s / (float)spokes * Mathf.PI * 2f, a1 = (s + 1) / (float)spokes * Mathf.PI * 2f;
                    float r0 = ring + s * N * 0.019f / spokes, r1 = ring + (s + 1) * N * 0.019f / spokes;
                    Line(cx + Mathf.Cos(a0) * r0, cy + Mathf.Sin(a0) * r0, cx + Mathf.Cos(a1) * r1, cy + Mathf.Sin(a1) * r1, 0.7f, true);
                }
            Dot(cx, cy, 5f, 200, 200);      // the hub
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "OrbWeb", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(true);
            // silk is a hair's width: from further off the web all but vanishes, it doesn't merge into a white disc
            for (int mip = 1; mip < tex.mipmapCount; mip++)
            {
                var mp = tex.GetPixels32(mip);
                float fade = Mathf.Pow(0.5f, mip);
                for (int i = 0; i < mp.Length; i++) mp[i].a = (byte)(mp[i].a * fade);
                tex.SetPixels32(mp, mip);
            }
            tex.Apply(false);
            webMat = new Material(Shader.Find("Evolution/Foliage")) { name = "Web", mainTexture = tex, enableInstancing = true };
            webMat.SetFloat("_Cutoff", 0.35f); webMat.SetFloat("_Outdoor", 0f); webMat.SetFloat("_Wind", 0f); webMat.SetFloat("_Translucency", 0.2f);
            webMat.SetColor("_Color", new Color(0.72f, 0.72f, 0.74f, 1f));
            webQuad = new Mesh { name = "WebQuad" };
            webQuad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            webQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            webQuad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            webQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            webQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            webQuad.RecalculateBounds();
        }
    }
}
