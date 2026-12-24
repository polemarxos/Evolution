using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Things in the sky the weather and the season bring: the bolt itself when lightning flashes in a storm (a jagged,
    /// forking channel from the cloud base to the ground, visible for a fraction of a second), and on some clear,
    /// cold winter nights the northern lights rippling low over the north.
    /// </summary>
    public class SkyExtras : MonoBehaviour
    {
        World world;
        GameObject bolt; MeshFilter boltMesh; float boltUntil; int boltFrames, lastStrikes; float lastFlash;
        GameObject aurora; Material auroraMat;
        System.Random rnd = new System.Random(3);

        public void Init(World w) { world = w; }
        /// <summary>For the visual test: strike in front of the camera.</summary>
        public static bool AimAhead;

        void Update()
        {
            if (world == null) return;
            var cam = Camera.main; if (cam == null) return;
            Lightning(cam.transform.position);
            Aurora(cam.transform.position);
        }

        void Lightning(Vector3 cam)
        {
            float f = WorldView.FlashLevel;
            bool struck = WorldView.Strikes != lastStrikes; lastStrikes = WorldView.Strikes;
            if (struck && world.storm && !SpaceView.Active)
            {
                if (bolt == null)
                {
                    bolt = new GameObject("Lightning bolt"); bolt.transform.SetParent(transform, false);
                    boltMesh = bolt.AddComponent<MeshFilter>();
                    var r = bolt.AddComponent<MeshRenderer>();
                    var bsh = Shader.Find("Evolution/Bolt");
                    if (bsh != null) { var bm = new Material(bsh); bm.SetColor("_Color", new Color(5f, 5.2f, 6.5f)); r.sharedMaterial = bm; }
                    else r.sharedMaterial = CityView.Glow(new Color(2.6f, 2.7f, 3.2f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 350f + (float)rnd.NextDouble() * 900f;
                if (AimAhead) { var fw = Camera.main.transform.forward; a = Mathf.Atan2(fw.z, fw.x); d = 500f; }
                var ground = new Vec2(cam.x + Mathf.Cos(a) * d, cam.z + Mathf.Sin(a) * d);
                float gy = Mathf.Max(world.HeightAt(ground), World.SeaLevel);
                boltMesh.sharedMesh = BuildBolt(new Vector3(ground.x, gy, ground.y), 420f + (float)rnd.NextDouble() * 200f, cam);
                bolt.SetActive(true);
                boltUntil = Time.unscaledTime + 0.18f; boltFrames = 4;
            }
            lastFlash = f;
            if (bolt != null && bolt.activeSelf && --boltFrames < 0 && Time.unscaledTime > boltUntil) bolt.SetActive(false);
        }

        /// <summary>A jagged channel of camera-facing segments from the cloud base down to the strike point, with two forks.</summary>
        Mesh BuildBolt(Vector3 ground, float height, Vector3 cam)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            void Channel(Vector3 from, Vector3 to, float width, int segs)
            {
                Vector3 prev = from;
                for (int i = 1; i <= segs; i++)
                {
                    Vector3 next = Vector3.Lerp(from, to, i / (float)segs);
                    if (i < segs) next += new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * (height / segs) * 1.6f;
                    Vector3 dir = (next - prev).normalized, toCam = (cam - prev).normalized;
                    Vector3 side = Vector3.Cross(dir, toCam).normalized * width;
                    int b = v.Count;
                    v.Add(prev - side); v.Add(prev + side); v.Add(next + side); v.Add(next - side);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                    t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
                    prev = next;
                }
            }
            var top = ground + Vector3.up * height + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 80f;
            Channel(top, ground, 1.4f, 16);
            for (int k = 0; k < 2; k++)
            {
                var start = Vector3.Lerp(top, ground, 0.25f + k * 0.25f);
                Channel(start, start + new Vector3((float)rnd.NextDouble() - 0.5f, -0.6f, (float)rnd.NextDouble() - 0.5f) * height * 0.4f, 0.6f, 6);
            }
            var m = new Mesh { name = "Bolt" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        public static float AuroraLevel;
        void Aurora(Vector3 cam)
        {
            // some clear winter nights: one in three, decided per night
            int night = world.Day;
            bool clear = !world.raining && world.fog < 0.2f;
            // once the orbital ring is up, its charged wake lights an aurora every clear night, whatever the season
            bool ring = Shader.GetGlobalFloat("_EvoRing") > 0.5f;
            bool on = world.IsNight && clear && (ring || (world.Season == Season.Winter || world.DayOfYear > 255) && ((night * 2654435761u) % 3u == 0u)) && !SpaceView.Active;
            if (!on && aurora == null) return;
            if (aurora == null)
            {
                var sh = Shader.Find("Evolution/Aurora"); if (sh == null) return;
                auroraMat = new Material(sh);
                aurora = new GameObject("Aurora"); aurora.transform.SetParent(transform, false);
                aurora.AddComponent<MeshFilter>().sharedMesh = Curtain();
                var r = aurora.AddComponent<MeshRenderer>(); r.sharedMaterial = auroraMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            float target = on ? 1.2f : 0f;
            float cur = auroraMat.GetFloat("_Intensity");
            cur = Mathf.MoveTowards(cur, target, Time.unscaledDeltaTime * 0.1f);
            auroraMat.SetFloat("_Intensity", cur);
            AuroraLevel = cur;
            aurora.SetActive(cur > 0.001f);
            aurora.transform.position = new Vector3(cam.x, cam.y, cam.z);
        }

        /// <summary>A long, gently curved curtain 1.6 km away to the north, 250 to 950 m above the watcher.</summary>
        static Mesh Curtain()
        {
            const int N = 80;
            var v = new Vector3[(N + 1) * 2]; var uv = new Vector2[(N + 1) * 2]; var t = new int[N * 6];
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, a = Mathf.Lerp(-0.9f, 0.9f, u);
                var p = new Vector3(Mathf.Sin(a) * 1600f, 0f, Mathf.Cos(a) * 1600f);
                v[i * 2] = p + Vector3.up * 250f; v[i * 2 + 1] = p + Vector3.up * 950f;
                uv[i * 2] = new Vector2(u, 0f); uv[i * 2 + 1] = new Vector2(u, 1f);
                if (i < N) { int b = i * 2, k = i * 6; t[k] = b; t[k + 1] = b + 1; t[k + 2] = b + 2; t[k + 3] = b + 1; t[k + 4] = b + 3; t[k + 5] = b + 2; }
            }
            var m = new Mesh { name = "AuroraCurtain", vertices = v, uv = uv, triangles = t };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
            return m;
        }
    }
}
