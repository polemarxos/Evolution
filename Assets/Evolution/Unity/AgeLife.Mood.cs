using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-one: weather moods on the whole town in view, not just on its scenes. Mist creeping along the
    /// streets on foggy mornings, puddles shining in the roads after rain (rings spreading on them while it still rains),
    /// and on hot still afternoons the shimmer of a mirage lying on the roads further off.</summary>
    public partial class AgeLife
    {
        GameObject moodRoot, moodFog, moodPuddles, moodMirage; float moodCheck; readonly List<Transform> rings = new List<Transform>();
        public static bool ForceFog, ForceWet, ForceHeat; public static int MoodFog, MoodWet, MoodHeat;

        void UpdateMood()
        {
            moodCheck -= Time.unscaledDeltaTime;
            if (moodCheck <= 0f)
            {
                moodCheck = 2f;
                if (root == null || streets == null || streets.Count == 0) return;
                if (moodRoot == null || moodRoot.transform.parent != root.transform) { moodRoot = new GameObject("Mood"); moodRoot.transform.SetParent(root.transform, false); moodFog = moodPuddles = moodMirage = null; rings.Clear(); }
                float h = H;
                bool fog = ForceFog || world.fog > 0.25f || (h > 4.5f && h < 9f && (world.Season == Season.Autumn || world.Season == Season.Winter) && world.wind < 0.3f && !world.raining);
                bool wet = ForceWet || world.wet > 0.35f;
                bool heat = ForceHeat || (h > 12f && h < 17.5f && !world.raining && world.wind < 0.5f && Temp >= 30f);
                if (fog && moodFog == null) BuildStreetFog();
                if (wet && moodPuddles == null) BuildPuddles();
                if (heat && moodMirage == null) BuildMirage();
                if (moodFog != null) moodFog.SetActive(fog);
                if (moodPuddles != null) moodPuddles.SetActive(wet);
                if (moodMirage != null) moodMirage.SetActive(heat);
            }
            // rain rings spreading on the puddles while it rains
            if (moodPuddles != null && moodPuddles.activeSelf && (world.raining || ForceWet))
            {
                float t = Time.time;
                for (int i = 0; i < rings.Count; i++) { if (rings[i] == null) continue; float k = Mathf.Repeat(t * 0.9f + i * 0.37f, 1f); rings[i].localScale = new Vector3(0.1f + k * 0.6f, 0.002f, 0.1f + k * 0.6f); }
            }
        }

        /// <summary>Points spread along the town's streets, every <paramref name="step"/> metres, at most <paramref name="max"/>.</summary>
        List<Vector3> StreetPoints(float step, int max, int salt)
        {
            var pts = new List<Vector3>(); var r = new System.Random(tribe.id * 31 + salt);
            foreach (var st in streets)
            {
                for (int k = 0; k + 1 < st.Count && pts.Count < max * 3; k++)
                {
                    float len = Vector3.Distance(st[k], st[k + 1]);
                    for (float d = (float)r.NextDouble() * step; d < len; d += step) pts.Add(Vector3.Lerp(st[k], st[k + 1], d / len));
                }
            }
            // keep a spread: every n-th one
            if (pts.Count > max) { var keep = new List<Vector3>(); float every = pts.Count / (float)max; for (float i = 0; i < pts.Count && keep.Count < max; i += every) keep.Add(pts[(int)i]); pts = keep; }
            return pts;
        }

        void BuildStreetFog()
        {
            moodFog = new GameObject("Street fog"); moodFog.transform.SetParent(moodRoot.transform, false);
            foreach (var q in StreetPoints(25f, 48, 1))
            {
                var at = new Vector3(q.x, world.HeightAt(new Vec2(q.x, q.z)) + 0.8f, q.z);
                var ps = Smoke(moodFog.transform, moodFog.transform.InverseTransformPoint(at), 2f, 11f, new Color(0.95f, 0.96f, 0.98f, 0.8f), 14f, 0.15f);
                var sh = ps.shape; sh.angle = 80f; sh.radius = 4f;
                var main = ps.main; main.gravityModifier = 0f; main.maxParticles = 30; main.prewarm = true; main.loop = true; main.useUnscaledTime = true;      // there at once, and drifting even while the game is paused
            }
            MoodFog++;
        }

        void BuildPuddles()
        {
            moodPuddles = new GameObject("Puddles"); moodPuddles.transform.SetParent(moodRoot.transform, false);
            var water = Paint(new Color(0.12f, 0.14f, 0.17f), 0.98f); var ring = Paint(new Color(0.9f, 0.92f, 0.95f), 0.9f);      // dark, glassy water against the grey road, pale rings
            var rr = new System.Random(tribe.id * 17 + 5);
            foreach (var q in StreetPoints(22f, 40, 2))
            {
                float side = ((float)rr.NextDouble() - 0.5f) * roadW * 0.8f;
                var at = new Vector3(q.x + side, Mathf.Max(q.y, world.HeightAt(new Vec2(q.x + side, q.z))) + 0.08f, q.z);      // on the road surface (it sits above the ground)
                var p = P(moodPuddles.transform, PrimitiveType.Cylinder, water, moodPuddles.transform.InverseTransformPoint(at), new Vector3(1.2f + (float)rr.NextDouble() * 1.6f, 0.004f, 0.8f + (float)rr.NextDouble() * 1.2f), new Vector3(0, (float)rr.NextDouble() * 180f, 0), false);
                if (rings.Count < 40) rings.Add(P(moodPuddles.transform, PrimitiveType.Cylinder, ring, moodPuddles.transform.InverseTransformPoint(at + Vector3.up * 0.005f), new Vector3(0.2f, 0.002f, 0.2f), default, false).transform);
            }
            MoodWet++;
        }

        void BuildMirage()
        {
            moodMirage = new GameObject("Mirage"); moodMirage.transform.SetParent(moodRoot.transform, false);
            var sky = GlowMat(new Color(0.78f, 0.88f, 1f), 0.9f);      // the sky seen "in" the road: bright, so it reads from far off
            foreach (var q in StreetPoints(60f, 14, 3))
            {
                var at = new Vector3(q.x, Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z))) + 0.07f, q.z);
                P(moodMirage.transform, PrimitiveType.Cube, sky, moodMirage.transform.InverseTransformPoint(at), new Vector3(Mathf.Max(2f, roadW * 0.8f), 0.004f, 7f), default, false);      // a sheet of "water" on the hot road, the sky in it
            }
            MoodHeat++;
        }
    }
}
