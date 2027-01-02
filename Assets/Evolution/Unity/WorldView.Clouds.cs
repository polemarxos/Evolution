using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-six: clouds over the land. On days of broken cloud (about two days in five, and for a few
    /// hours after rain) the sun carries a cookie of soft cloud patches, so shadows of clouds drift over the fields and
    /// the streets with the wind; the sky itself is cloudier. For two hours after rain the light shafts round the sun are
    /// much stronger and the air a little moist, and the town gets sunbeams slanting down into its streets.</summary>
    public partial class WorldView
    {
        public static bool ForceClouds, ForceBeams;
        /// <summary>0..1: how broken the cloud is now; how strong the after-rain sunbeams are; the direction to the sun.</summary>
        public static float Broken, Beams; public static Vector3 SunDir = Vector3.up; public static int CloudDays;
        Texture2D cloudCookie; long lastRainMinute = -100000; bool wasBroken;

        void UpdateClouds(float day, float cloud)
        {
            SunDir = -sun.transform.forward;
            if (world.raining) lastRainMinute = world.minute;
            float since = world.minute - lastRainMinute;      // game minutes since it last rained
            bool brokenDay = (Hash(world.Day, 3, 77) % 5) < 2 || since < 300f;
            bool broken = ForceClouds || (brokenDay && !world.raining && day > 0.15f && !SpaceView.Active);
            Broken = Mathf.MoveTowards(Broken, broken ? 1f : 0f, Time.unscaledDeltaTime * 0.3f);
            if (broken && !wasBroken) CloudDays++;
            wasBroken = broken;
            if (Broken > 0.01f)
            {
                if (cloudCookie == null) cloudCookie = MakeCloudCookie();
                sun.cookie = cloudCookie; sun.cookieSize = 320f;
                // the clouds drift with the wind: moving the light moves its cookie over the ground
                float drift = Time.unscaledDeltaTime * Mathf.Min(EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 1f, 30f) * (3f + world.wind * 9f);
                var p = sun.transform.position + new Vector3(-0.8f, 0f, -0.6f) * drift;
                if (p.sqrMagnitude > 1e9f) p = Vector3.zero;
                sun.transform.position = p;
            }
            else if (sun.cookie != null) sun.cookie = null;
            float elev = Vector3.Angle(SunDir, Vector3.down) - 90f;
            Beams = ForceBeams ? 1f : (!world.raining && elev > 4f && since < 120f ? Mathf.Clamp01(1f - since / 120f) : 0f);
        }

        /// <summary>A tileable pattern of soft cloud patches: alpha 1 in sunlight, about a third in a cloud's shadow.</summary>
        static Texture2D MakeCloudCookie()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "CloudCookie", filterMode = FilterMode.Trilinear };
            var px = new Color32[S * S];
            float Noise(float x, float y, int per)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
                float H(int a, int b) => (Hash(((a % per) + per) % per, ((b % per) + per) % per, 911) & 0xFFFF) / 65535f;
                float u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
                return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), u), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), u), v);
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = 0f, amp = 0.55f; int per = 4;
                    for (int o = 0; o < 5; o++) { n += Noise(x / (float)S * per, y / (float)S * per, per) * amp; amp *= 0.5f; per *= 2; }
                    float cover = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((n - 0.5f) / 0.16f));      // about two fifths of the sky in cloud, soft edges
                    byte a = (byte)(Mathf.Lerp(1f, 0.32f, cover) * 255f);
                    px[y * S + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px); tex.Apply(true, false);
            return tex;
        }
    }
}
