using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-six: the sky over the town. After rain, sunbeams slant down through the breaking cloud into
    /// the streets near the camera (soft shafts of light, turned to the viewer, fading as the air dries). On cold days
    /// and evenings the chimney pots of the older towns smoke, the smoke leaning away downwind.</summary>
    public partial class AgeLife
    {
        GameObject moodBeams, moodChimneys; Vector3 beamsAt, chimAt; readonly List<(Transform t, MeshRenderer r)> beams = new List<(Transform, MeshRenderer)>();
        public static bool ForceChimneys; public static int MoodBeams, MoodChimneys, ChimneysSmoking;
        static Material beamMat;

        void SkyMoods(Vector3 camNow)
        {
            bool beam = WorldView.Beams > 0.05f;
            if (beam && (moodBeams == null || (camNow - beamsAt).sqrMagnitude > 120f * 120f)) { if (moodBeams != null) Destroy(moodBeams); BuildBeams(camNow); }
            if (moodBeams != null) moodBeams.SetActive(beam);
            bool cold = ForceChimneys || (Temp < 8f && (world.Season == Season.Winter || world.Season == Season.Autumn || H < 9f || H > 17f));
            bool chimneys = cold && CityView.Chimneys.TryGetValue(tribe.id, out var list) && list.Count > 0;
            if (chimneys && (moodChimneys == null || (camNow - chimAt).sqrMagnitude > 120f * 120f)) { if (moodChimneys != null) Destroy(moodChimneys); BuildChimneySmoke(camNow); }
            if (moodChimneys != null) moodChimneys.SetActive(chimneys);
        }

        static Material BeamMat
        {
            get
            {
                if (beamMat != null) return beamMat;
                const int W = 32, Hh = 128; var tex = new Texture2D(W, Hh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Sunbeam" };
                var px = new Color32[W * Hh];
                for (int y = 0; y < Hh; y++) for (int x = 0; x < W; x++)
                {
                    float across = 1f - Mathf.Abs((x + 0.5f) / W * 2f - 1f); across = across * across * (3f - 2f * across);
                    float along = Mathf.Clamp01((y + 0.5f) / Hh * 1.4f) * Mathf.Clamp01((1f - (y + 0.5f) / Hh) * 6f);      // fading in from the ground, out at the top
                    px[y * W + x] = new Color32(255, 246, 225, (byte)(across * along * 255));
                }
                tex.SetPixels32(px); tex.Apply(false, true);
                beamMat = new Material(Shader.Find("Evolution/Particle")) { name = "Sunbeam", renderQueue = 3100 };
                beamMat.mainTexture = tex; beamMat.SetColor("_Color", new Color(1f, 0.95f, 0.82f, 0.16f));
                beamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); beamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);      // adds light
                return beamMat;
            }
        }

        void BuildBeams(Vector3 camNow)
        {
            moodBeams = new GameObject("Sunbeams"); moodBeams.transform.SetParent(moodRoot.transform, false); beams.Clear(); beamsAt = camNow;
            var pts = NearStreet(22f, 24, 8); var rr = new System.Random(tribe.id * 13 + 26);
            int made = 0;
            for (int i = 0; i < pts.Count && made < 6; i++)
            {
                var q = pts[i]; if ((q - camNow).sqrMagnitude < 25f * 25f || rr.NextDouble() < 0.5) continue;
                var b = new GameObject("Sunbeam").transform; b.SetParent(moodBeams.transform, false);
                b.position = new Vector3(q.x, Mathf.Max(q.y, world.HeightAt(new Vec2(q.x, q.z))), q.z);
                var quad = new GameObject("Shaft"); quad.transform.SetParent(b, false);
                quad.AddComponent<MeshFilter>().sharedMesh = BeamQuad;
                var mr = quad.AddComponent<MeshRenderer>(); mr.sharedMaterial = BeamMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                float w = 4f + (float)rr.NextDouble() * 5f; quad.transform.localScale = new Vector3(w, 70f, 1f);
                beams.Add((b, mr)); made++;
            }
            MoodBeams++;
        }
        static Mesh beamQuad;
        static Mesh BeamQuad
        {
            get
            {
                if (beamQuad != null) return beamQuad;
                beamQuad = new Mesh { name = "BeamQuad" };
                beamQuad.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(-0.5f, 1, 0) };
                beamQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                beamQuad.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; beamQuad.RecalculateNormals(); beamQuad.RecalculateBounds();
                return beamQuad;
            }
        }
        /// <summary>Each beam leans along the sunlight and turns its face to the camera; they fade as the air dries.</summary>
        void BeamsTick()
        {
            if (moodBeams == null || !moodBeams.activeSelf) return;
            var cam = Camera.main; if (cam == null) return;
            Vector3 up = WorldView.SunDir.y > 0.05f ? WorldView.SunDir.normalized : Vector3.up;
            float a = 0.16f * Mathf.Clamp01(WorldView.Beams * 1.3f);
            if (beamMat != null) beamMat.SetColor("_Color", new Color(1f, 0.95f, 0.82f, a));
            foreach (var (t, _) in beams)
            {
                if (t == null) continue;
                var toCam = cam.transform.position - t.position; toCam -= up * Vector3.Dot(toCam, up);
                if (toCam.sqrMagnitude < 0.01f) toCam = Vector3.Cross(up, Vector3.right);
                t.rotation = Quaternion.LookRotation(-toCam.normalized, up);
            }
        }

        void BuildChimneySmoke(Vector3 camNow)
        {
            moodChimneys = new GameObject("Chimney smoke"); moodChimneys.transform.SetParent(moodRoot.transform, false); chimAt = camNow;
            var list = new List<Vector3>(CityView.Chimneys[tribe.id]);
            list.Sort((a, b) => (a - camNow).sqrMagnitude.CompareTo((b - camNow).sqrMagnitude));
            float wd = world.windDir; var wind = new Vector3(Mathf.Cos(wd), 0f, Mathf.Sin(wd)) * (0.6f + world.wind * 2.5f);
            int n = 0;
            foreach (var c in list)
            {
                if (n >= 18 || (c - camNow).sqrMagnitude > 300f * 300f) break;
                var ps = Smoke(moodChimneys.transform, moodChimneys.transform.InverseTransformPoint(c), 2.5f, 1.4f, new Color(0.78f, 0.78f, 0.8f, 0.45f), 7f, 0.7f);
                var main = ps.main; main.prewarm = true; main.loop = true; main.useUnscaledTime = true; main.maxParticles = 30;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(wind.x); vel.y = new ParticleSystem.MinMaxCurve(0.2f); vel.z = new ParticleSystem.MinMaxCurve(wind.z);
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 2.2f));
                n++;
            }
            ChimneysSmoking = n; MoodChimneys++;
        }
    }
}
