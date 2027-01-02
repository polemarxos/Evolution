using System;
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

        /// <summary>The street points nearest the camera (the moods follow the camera about the town; spread over every
        /// street of a big town, none was ever near enough to see).</summary>
        List<Vector3> NearStreet(float step, int n, int salt)
        {
            var all = StreetPoints(step, 4000, salt);
            var cam = Camera.main; if (cam == null) return all.Count > n ? all.GetRange(0, n) : all;
            var cp = cam.transform.position;
            all.Sort((a, b) => ((a - cp).sqrMagnitude).CompareTo((b - cp).sqrMagnitude));
            return all.Count > n ? all.GetRange(0, n) : all;
        }
        Vector3 moodBuiltAt = new Vector3(1e6f, 0, 0);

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
                var camNow = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                if ((camNow - moodBuiltAt).sqrMagnitude > 120f * 120f && (moodFog != null || moodPuddles != null || moodMirage != null))
                { if (moodFog != null) Destroy(moodFog); if (moodPuddles != null) Destroy(moodPuddles); if (moodMirage != null) Destroy(moodMirage); moodFog = moodPuddles = moodMirage = null; rings.Clear(); }
                if ((fog && moodFog == null) || (wet && moodPuddles == null) || (heat && moodMirage == null)) moodBuiltAt = camNow;
                if (fog && moodFog == null) BuildStreetFog();
                if (wet && moodPuddles == null) BuildPuddles();
                if (heat && moodMirage == null) BuildMirage();
                if (moodFog != null) moodFog.SetActive(fog);
                if (moodPuddles != null) moodPuddles.SetActive(wet);
                if (moodMirage != null) moodMirage.SetActive(heat);
                // round twenty-two: the golden hour on the town, with swifts screaming round the roofs and gold motes in the low sun
                bool gold = ForceGold || WorldView.Golden > 0.3f;
                if (gold && (moodGold == null || (camNow - goldAt).sqrMagnitude > 120f * 120f)) { if (moodGold != null) Destroy(moodGold); BuildGolden(camNow); }
                if (moodGold != null) moodGold.SetActive(gold);
                // round twenty-three: wind through the town: washing and flags flapping, dust and leaves blowing, crowns swaying
                bool windy = ForceWind || world.wind > 0.4f;
                if (windy && (moodWind == null || (camNow - windAt).sqrMagnitude > 120f * 120f)) { if (moodWind != null) Destroy(moodWind); BuildWind(camNow); }
                if (moodWind != null) moodWind.SetActive(windy);
                if (!windy) RestoreCrowns();
                // round twenty-four: rain changes the town: people hurry under umbrellas, shelter under awnings, water pours
                // from the drainpipes and runs in the gutters
                bool rainy = ForceRain || world.raining;
                if (rainy && (moodRain == null || (camNow - rainAt).sqrMagnitude > 120f * 120f)) { if (moodRain != null) Destroy(moodRain); BuildRain(camNow); }
                if (moodRain != null) moodRain.SetActive(rainy);
                // round twenty-five: on a wet night the lit windows, lamps and neon stretch out as reflections on the roads
                bool shine = ForceShine || ((h > 19.8f || h < 5.8f) && (world.wet > 0.3f || world.raining));
                if (shine && (moodShine == null || (camNow - shineAt).sqrMagnitude > 90f * 90f)) { if (moodShine != null) Destroy(moodShine); BuildShine(camNow); }
                if (moodShine != null) moodShine.SetActive(shine);
                SkyMoods(camNow);      // round twenty-six: sunbeams after rain, smoking chimneys on cold days
            }
            BeamsTick();
            if (moodShine != null && moodShine.activeSelf) ShineTick(Time.unscaledDeltaTime);
            if (moodWind != null && moodWind.activeSelf) WindTick(Time.unscaledDeltaTime);
            if (moodGold != null && moodGold.activeSelf) goldTick?.Invoke(Time.unscaledDeltaTime);
            // the mirage quivers: the sheets of "water" grow and shrink a little, out of step
            if (moodMirage != null && moodMirage.activeSelf)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < shimmer.Count; i++) { var sh = shimmer[i]; if (sh == null) continue; var sc = sh.localScale; sc.z = 14f * (0.75f + 0.25f * Mathf.Sin(t * 2.3f + i * 1.7f)); sh.localScale = sc; }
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
            foreach (var q in NearStreet(14f, 24, 1))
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
            foreach (var q in NearStreet(7f, 40, 2))
            {
                float side = ((float)rr.NextDouble() - 0.5f) * roadW * 0.8f;
                var at = new Vector3(q.x + side, Mathf.Max(q.y, world.HeightAt(new Vec2(q.x + side, q.z))) + 0.08f, q.z);      // on the road surface (it sits above the ground)
                var p = P(moodPuddles.transform, PrimitiveType.Cylinder, water, moodPuddles.transform.InverseTransformPoint(at), new Vector3(1.2f + (float)rr.NextDouble() * 1.6f, 0.004f, 0.8f + (float)rr.NextDouble() * 1.2f), new Vector3(0, (float)rr.NextDouble() * 180f, 0), false);
                if (rings.Count < 40) rings.Add(P(moodPuddles.transform, PrimitiveType.Cylinder, ring, moodPuddles.transform.InverseTransformPoint(at + Vector3.up * 0.005f), new Vector3(0.2f, 0.002f, 0.2f), default, false).transform);
            }
            MoodWet++;
        }

        GameObject moodShine; Vector3 shineAt; public static bool ForceShine; public static int MoodShine;
        readonly List<Transform> shines = new List<Transform>();

        void BuildShine(Vector3 camNow)
        {
            moodShine = new GameObject("Wet night reflections"); moodShine.transform.SetParent(moodRoot.transform, false); shineAt = camNow; shines.Clear();
            var rr = new System.Random(tribe.id * 41 + 9);
            Color[] warm = { new Color(1f, 0.78f, 0.45f), new Color(1f, 0.88f, 0.65f), new Color(0.95f, 0.7f, 0.4f) };
            Color[] neon = { new Color(1f, 0.3f, 0.75f), new Color(0.3f, 0.8f, 1f), new Color(1f, 0.45f, 0.2f) };
            foreach (var q in NearStreet(9f, 34, 7))
            {
                float g = Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z)));
                for (int k = 0; k < 2; k++)
                {
                    bool n = era >= 7 && rr.NextDouble() < 0.3;
                    var c = n ? neon[rr.Next(neon.Length)] : warm[rr.Next(warm.Length)];
                    float side = (k == 0 ? -1f : 1f) * roadW * (0.2f + (float)rr.NextDouble() * 0.2f);
                    var at = new Vector3(q.x + side * 0.7f, g + 0.07f, q.z + side * 0.7f);
                    var st = P(moodShine.transform, PrimitiveType.Cube, GlowMat(c * 0.7f, n ? 0.22f : 0.15f), moodShine.transform.InverseTransformPoint(at), new Vector3(0.25f + (float)rr.NextDouble() * 0.25f, 0.004f, 4f + (float)rr.NextDouble() * 4f), default, false);
                    shines.Add(st.transform);
                }
            }
            MoodShine++;
        }

        void ShineTick(float dt)
        {
            var cam = Camera.main; if (cam == null) return; var cp = cam.transform.position; float t = Time.unscaledTime;
            for (int i = 0; i < shines.Count; i++)
            {
                var s = shines[i]; if (s == null) continue;
                // reflections stretch towards whoever looks at them, and shiver as the rain hits the water
                var d = cp - s.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) s.rotation = Quaternion.LookRotation(d.normalized);
                bool far = d.sqrMagnitude > 10f * 10f; if (s.gameObject.activeSelf != far) s.gameObject.SetActive(far);      // at your feet they only glared
                var sc = s.localScale; sc.x = Mathf.Abs(sc.x) * (0.9f + 0.1f * Mathf.Sin(t * 9f + i * 1.3f)); s.localScale = sc;
            }
        }

        GameObject moodRain; Vector3 rainAt; public static bool ForceRain; public static int MoodRain, Sheltering, Hurrying;

        void BuildRain(Vector3 camNow)
        {
            moodRain = new GameObject("Rain in town"); moodRain.transform.SetParent(moodRoot.transform, false); rainAt = camNow;
            var rr = new System.Random(tribe.id * 29 + 3);
            // the street nearest the camera: people hurrying along it under umbrellas, some running with a coat over the head
            List<Vector3> near = null; float bd = float.MaxValue;
            foreach (var st in streets) foreach (var q in st) { float d = (q - camNow).sqrMagnitude; if (d < bd && st.Count >= 2) { bd = d; near = st; } }
            Color[] brolly = { new Color(0.1f, 0.1f, 0.12f), new Color(0.8f, 0.15f, 0.12f), new Color(0.2f, 0.35f, 0.75f), new Color(1.05f, 0.85f, 0.2f), new Color(0.2f, 0.5f, 0.3f) };
            if (near != null)
                for (int i = 0; i < 10; i++)
                {
                    var p = Person(moodRain.transform, i % 4 == 3 ? "Jog_Fwd_Loop" : "Walk_Loop", Vector3.zero, 0f, i % 5 == 4); if (p == null) continue;
                    if (i % 4 != 3)
                    {
                        P(p.transform, PrimitiveType.Cylinder, Wood, new Vector3(0.15f, 1.55f, 0.1f), new Vector3(0.02f, 0.4f, 0.02f), default, false);
                        P(p.transform, PrimitiveType.Sphere, Cloth(brolly[i % brolly.Length]), new Vector3(0.15f, 2.05f, 0.1f), new Vector3(1.1f, 0.35f, 1.1f), default, false);
                    }
                    else P(p.transform, PrimitiveType.Cube, Cloth(new Color(0.35f, 0.3f, 0.25f)), new Vector3(0, 1.75f, 0), new Vector3(0.6f, 0.08f, 0.45f), default, false);      // a coat held over the head
                    Walk(p, near, i % 4 == 3 ? 3.2f : 1.7f, roadW * 0.5f + 1.1f, (float)rr.NextDouble());
                    Hurrying++;
                }
            // people sheltering under awnings at shop fronts, water dripping off the edge; drainpipes pouring; the gutters running
            var water = Paint(new Color(0.35f, 0.42f, 0.5f), 0.98f);
            var pts = NearStreet(16f, 12, 6);
            for (int i = 0; i < pts.Count; i++)
            {
                var q = pts[i];
                Vector3 dir = Vector3.forward; float bd2 = float.MaxValue;
                foreach (var st in streets) for (int k = 0; k + 1 < st.Count; k++) { var m = (st[k] + st[k + 1]) * 0.5f; float d = (m - q).sqrMagnitude; if (d < bd2 && (st[k + 1] - st[k]).sqrMagnitude > 0.01f) { bd2 = d; dir = st[k + 1] - st[k]; } }
                dir.y = 0f; dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir) * (i % 2 == 0 ? 1f : -1f);
                float g = Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z)));
                var front = new Vector3(q.x, g, q.z) + side * (roadW * 0.5f + 3.2f);
                if (i % 3 != 2)
                {
                    var aw = new GameObject("Awning").transform; aw.SetParent(moodRain.transform, false); aw.position = front; aw.rotation = Quaternion.LookRotation(-side);
                    P(aw, PrimitiveType.Cube, Cloth(Banner[i % Banner.Length]), new Vector3(0, 2.7f, 0.5f), new Vector3(3f, 0.06f, 1.4f), new Vector3(-15f, 0, 0), false);
                    for (int k = 0; k < 3; k++) { Person(aw, k == 1 ? "Idle_Talking_Loop" : "Idle_FoldArms_Loop", new Vector3(-0.9f + k * 0.9f, 0, 0.2f), 0f, k == 2 && i % 2 == 0); Sheltering++; }
                    var drip = Smoke(aw, new Vector3(0, 2.45f, 1.2f), 25f, 0.04f, new Color(0.8f, 0.88f, 1f, 0.6f), 0.6f, 0.2f);
                    var dm = drip.main; dm.gravityModifier = 1.2f; dm.prewarm = true; dm.useUnscaledTime = true; var sh = drip.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(3f, 0.02f, 0.02f);
                }
                else
                {
                    // a drainpipe pouring onto the pavement, splashing
                    var dp = front + dir * 1.5f;
                    P(moodRain.transform, PrimitiveType.Cylinder, Metal(new Color(0.4f, 0.4f, 0.42f)), moodRain.transform.InverseTransformPoint(dp + Vector3.up * 3.5f), new Vector3(0.12f, 3.5f, 0.12f), default, false);
                    var pour = Smoke(moodRain.transform, moodRain.transform.InverseTransformPoint(dp + Vector3.up * 0.4f - side * 0.2f), 40f, 0.08f, new Color(0.8f, 0.88f, 1f, 0.75f), 0.4f, 1.2f);
                    var pm = pour.main; pm.gravityModifier = 1.5f; pm.prewarm = true; pm.useUnscaledTime = true;
                }
                // the gutter running along the kerb: a glossy strip of water
                var gut = new Vector3(q.x, g + 0.06f, q.z) + side * (roadW * 0.5f - 0.3f);
                P(moodRain.transform, PrimitiveType.Cube, water, moodRain.transform.InverseTransformPoint(gut), new Vector3(0.35f, 0.01f, 14f), new Vector3(0, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0), false);
            }
            MoodRain++;
        }

        GameObject moodWind; Vector3 windAt; public static bool ForceWind; public static int MoodWind, Swaying;
        readonly List<Transform> flaps = new List<Transform>(); readonly List<(Transform t, Quaternion rest)> crowns = new List<(Transform, Quaternion)>(); float windT;
        float WindNow => ForceWind ? Mathf.Max(world.wind, 0.8f) : world.wind;

        void BuildWind(Vector3 camNow)
        {
            moodWind = new GameObject("Wind"); moodWind.transform.SetParent(moodRoot.transform, false); windAt = camNow; flaps.Clear();
            var rr = new System.Random(tribe.id * 13 + 7);
            Color[] wash = { new Color(1.15f, 1.15f, 1.1f), new Color(0.35f, 0.5f, 0.85f), new Color(1.1f, 0.55f, 0.6f), new Color(1.1f, 1f, 0.55f), new Color(0.55f, 0.8f, 0.6f) };
            var pole = Metal(new Color(0.35f, 0.35f, 0.37f)); var line = Paint(new Color(0.9f, 0.9f, 0.88f), 0.3f);
            var pts = NearStreet(18f, 14, 5);
            for (int i = 0; i < pts.Count; i++)
            {
                var q = pts[i];
                // the way the street runs here
                Vector3 dir = Vector3.forward; float bd = float.MaxValue;
                foreach (var st in streets) for (int k = 0; k + 1 < st.Count; k++) { var m = (st[k] + st[k + 1]) * 0.5f; float d = (m - q).sqrMagnitude; if (d < bd && (st[k + 1] - st[k]).sqrMagnitude > 0.01f) { bd = d; dir = st[k + 1] - st[k]; } }
                dir.y = 0f; dir.Normalize(); var side = Vector3.Cross(Vector3.up, dir);
                float g = Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z)));
                if (i % 2 == 0)
                {
                    // a washing line across the street between two poles, the clothes pegged along it
                    var a = new Vector3(q.x, g, q.z) + side * (roadW * 0.5f + 1.6f); var b = new Vector3(q.x, g, q.z) - side * (roadW * 0.5f + 1.6f);
                    foreach (var f in new[] { a, b }) P(moodWind.transform, PrimitiveType.Cylinder, pole, moodWind.transform.InverseTransformPoint(f + Vector3.up * 2.6f), new Vector3(0.08f, 2.6f, 0.08f), default, false);
                    var top = (a + b) * 0.5f + Vector3.up * 5.1f; float len = Vector3.Distance(a, b);
                    P(moodWind.transform, PrimitiveType.Cube, line, moodWind.transform.InverseTransformPoint(top), new Vector3(0.02f, 0.02f, len), new Vector3(0, Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg, 0), false);
                    int n = Mathf.Clamp((int)(len / 1.1f), 3, 9);
                    for (int c = 0; c < n; c++)
                    {
                        var pin = new GameObject("Peg").transform; pin.SetParent(moodWind.transform, false);
                        pin.position = Vector3.Lerp(a, b, (c + 0.5f) / n) + Vector3.up * 5.1f; pin.rotation = Quaternion.LookRotation(side);
                        float w = 0.5f + (float)rr.NextDouble() * 0.5f, h = 0.5f + (float)rr.NextDouble() * 0.5f;
                        P(pin, PrimitiveType.Cube, Cloth(wash[rr.Next(wash.Length)]), new Vector3(0, -h * 0.5f, 0), new Vector3(0.02f, h, w), default, false);
                        flaps.Add(pin);
                    }
                }
                else
                {
                    // a flag on a pole at the kerb
                    var f = new Vector3(q.x, g, q.z) + side * (roadW * 0.5f + 1.2f);
                    P(moodWind.transform, PrimitiveType.Cylinder, pole, moodWind.transform.InverseTransformPoint(f + Vector3.up * 3.5f), new Vector3(0.07f, 3.5f, 0.07f), default, false);
                    var hinge = new GameObject("Flag").transform; hinge.SetParent(moodWind.transform, false); hinge.position = f + Vector3.up * 6.4f;
                    P(hinge, PrimitiveType.Cube, Cloth(Banner[i % Banner.Length]), new Vector3(0, 0, 0.6f), new Vector3(0.02f, 0.75f, 1.2f), default, false);
                    flaps.Add(hinge);
                }
                if (i % 4 == 1)
                {
                    // dust and dry leaves skittering down the street with the wind
                    var ps = Smoke(moodWind.transform, moodWind.transform.InverseTransformPoint(new Vector3(q.x, g + 0.4f, q.z)), 4f, 0.25f, new Color(0.75f, 0.6f, 0.4f, 0.8f), 3f, 0.2f);
                    var main = ps.main; main.prewarm = true; main.loop = true; main.useUnscaledTime = true; main.maxParticles = 30; main.gravityModifier = 0.05f;
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                    float wd = world.windDir; vel.x = Mathf.Cos(wd) * 5f; vel.y = 0.3f; vel.z = Mathf.Sin(wd) * 5f;
                }
            }
            // the leafy crowns of the shown scenes sway (found once, put back when the wind drops)
            RestoreCrowns();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
                if (r.sharedMaterial == LeafMat && crowns.Count < 200 && (r.transform.position - camNow).sqrMagnitude < 150f * 150f) crowns.Add((r.transform, r.transform.localRotation));
            Swaying = crowns.Count; MoodWind++;
        }

        void RestoreCrowns() { foreach (var (t, rest) in crowns) if (t != null) t.localRotation = rest; crowns.Clear(); }

        void WindTick(float dt)
        {
            windT += dt; float w = Mathf.Clamp01(WindNow);
            float wd = world.windDir; var wv = new Vector3(Mathf.Cos(wd), 0f, Mathf.Sin(wd));
            for (int i = 0; i < flaps.Count; i++)
            {
                var f = flaps[i]; if (f == null) continue;
                bool flag = f.name == "Flag";
                if (flag)
                {
                    // the flag streams downwind and ripples
                    var face = Quaternion.LookRotation(wv);
                    f.rotation = face * Quaternion.Euler(0, Mathf.Sin(windT * 6f + i) * 18f * w, 0);
                }
                else
                {
                    // the washing swings out on its peg and shivers
                    float swing = (25f + 45f * w) * w + Mathf.Sin(windT * (4f + w * 5f) + i * 1.3f) * 14f * w;
                    var along = f.forward; along.y = 0f; along.Normalize();      // the line's direction (the swing turns about it)
                    f.rotation = Quaternion.AngleAxis(swing * Mathf.Sign(Vector3.Dot(Vector3.Cross(along, Vector3.up), wv) + 0.001f), along) * Quaternion.LookRotation(along);
                }
            }
            for (int i = 0; i < crowns.Count; i++) { var (t, rest) = crowns[i]; if (t == null) continue; t.localRotation = rest * Quaternion.Euler(Mathf.Sin(windT * 1.7f + i) * 5f * w, 0, Mathf.Cos(windT * 1.3f + i * 0.7f) * 6f * w); }
        }

        GameObject moodGold; Action<float> goldTick; Vector3 goldAt; public static bool ForceGold; public static int MoodGold;
        void BuildGolden(Vector3 camNow)
        {
            moodGold = new GameObject("Golden hour"); moodGold.transform.SetParent(moodRoot.transform, false); goldAt = camNow;
            var pts = NearStreet(25f, 6, 4); Action<float> all = null;
            for (int i = 0; i < pts.Count; i++)
            {
                var q = pts[i]; var at = new Vector3(q.x, world.HeightAt(new Vec2(q.x, q.z)), q.z);
                var ps = Smoke(moodGold.transform, moodGold.transform.InverseTransformPoint(at + Vector3.up * 2f), 1f, 6f, new Color(1f, 0.78f, 0.45f, 0.14f), 8f, 0.2f);
                var main = ps.main; main.prewarm = true; main.loop = true; main.useUnscaledTime = true; main.maxParticles = 14; main.gravityModifier = 0f;
                if (i < 3) all += Gulls(moodGold.transform, moodGold.transform.InverseTransformPoint(at + Vector3.up * 16f), 7, 14f, true);
            }
            goldTick = all; MoodGold++;
        }
        readonly List<Transform> shimmer = new List<Transform>();
        void BuildMirage()
        {
            moodMirage = new GameObject("Mirage"); moodMirage.transform.SetParent(moodRoot.transform, false); shimmer.Clear();
            var sky = GlowMat(new Color(0.85f, 0.93f, 1.15f), 1.6f);      // the sky seen "in" the road: bright, so it reads from far off
            var camP = Camera.main != null ? Camera.main.transform.position : Vector3.zero; int mk = 0;
            foreach (var q in NearStreet(16f, 80, 3))
            {
                if ((q - camP).sqrMagnitude < 30f * 30f || mk >= 18) continue; mk++;      // a mirage lies further down the road, never at your feet
                // the way the street runs here, so the sheet lies along it
                Vector3 dir = Vector3.forward; float bd = float.MaxValue;
                foreach (var st in streets) for (int k = 0; k + 1 < st.Count; k++)
                {
                    var m = (st[k] + st[k + 1]) * 0.5f; float d = (m - q).sqrMagnitude;
                    if (d < bd && (st[k + 1] - st[k]).sqrMagnitude > 0.01f) { bd = d; dir = st[k + 1] - st[k]; }
                }
                dir.y = 0f; dir.Normalize();
                var at = new Vector3(q.x, Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z))) + 0.07f, q.z);
                var sheet = P(moodMirage.transform, PrimitiveType.Cube, sky, moodMirage.transform.InverseTransformPoint(at), new Vector3(Mathf.Max(3f, roadW * 0.9f), 0.004f, 14f), new Vector3(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f), false);
                shimmer.Add(sheet.transform);
                // the air above the road quivering: a faint warm haze low over it
                if (mk % 3 == 0)
                {
                    var ps = Smoke(moodMirage.transform, moodMirage.transform.InverseTransformPoint(at + Vector3.up * 0.6f), 0.5f, 5f, new Color(1f, 0.97f, 0.9f, 0.22f), 4f, 0.4f);
                    var main = ps.main; main.prewarm = true; main.loop = true; main.useUnscaledTime = true; main.maxParticles = 20; main.gravityModifier = -0.02f;
                }
            }
            MoodHeat++;
        }
    }
}
