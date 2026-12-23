using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>
    /// Flying cars over the towns of the near future on: rounded pods with a glass canopy and glowing strips, keeping to
    /// circular lanes at three heights round the town centre, banking into the turn, lights brighter at night.
    /// </summary>
    public class Skycars : MonoBehaviour
    {
        class Pod { public Transform t; public float r, h, phase, speed; }
        readonly List<Pod> pods = new List<Pod>();
        public static int Flying;
        public static Transform First;

        public void Build(int count, float maxR, int seed)
        {
            var rnd = new System.Random(seed);
            var body = MakeMat(new Color(0.9f, 0.92f, 0.95f), 0.85f, 0.3f);
            var dark = MakeMat(new Color(0.05f, 0.07f, 0.1f), 0.95f, 0.2f);
            Color[] paint = { new Color(0.9f, 0.92f, 0.95f), new Color(0.15f, 0.2f, 0.3f), new Color(0.75f, 0.1f, 0.12f), new Color(0.95f, 0.7f, 0.15f), new Color(0.2f, 0.55f, 0.6f) };
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Skycar"); go.transform.SetParent(transform, false);
                var shell = i % 3 == 0 ? body : MakeMat(paint[rnd.Next(paint.Length)], 0.8f, 0.35f);
                Part(go.transform, PrimitiveType.Sphere, shell, new Vector3(0f, 0f, 0f), new Vector3(1.9f, 0.9f, 4.2f));
                Part(go.transform, PrimitiveType.Sphere, dark, new Vector3(0f, 0.38f, 0.35f), new Vector3(1.5f, 0.75f, 2.2f));
                var glow = CityView.Glow(i % 2 == 0 ? new Color(0.4f, 0.85f, 1f) * 2.2f : new Color(1f, 0.55f, 0.85f) * 2f);
                Part(go.transform, PrimitiveType.Cube, glow, new Vector3(0f, -0.42f, 0f), new Vector3(1.3f, 0.05f, 3.2f), false);
                foreach (float sx in new[] { -1f, 1f })
                    Part(go.transform, PrimitiveType.Cylinder, dark, new Vector3(sx * 1.15f, -0.1f, -1.2f), new Vector3(0.7f, 0.1f, 0.7f));
                int lane = i % 3;
                pods.Add(new Pod
                {
                    t = go.transform, r = Mathf.Lerp(maxR * 0.25f, maxR * 0.75f, (float)rnd.NextDouble()) + lane * 20f, h = 45f + lane * 18f,
                    phase = (float)rnd.NextDouble() * Mathf.PI * 2f, speed = (lane % 2 == 0 ? 1f : -1f) * (16f + (float)rnd.NextDouble() * 10f)
                });
                if (First == null) First = go.transform;
            }
            Flying += count;
        }

        static Material MakeMat(Color c, float gloss, float metal)
        {
            var m = new Material(Shader.Find("Standard")) { color = c, enableInstancing = true };
            m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
            return m;
        }

        static void Part(Transform p, PrimitiveType type, Material m, Vector3 pos, Vector3 scale, bool shadows = true)
        {
            var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f);
            Vector3 c = transform.position;
            foreach (var p in pods)
            {
                if (p.t == null) continue;
                p.phase += p.speed / p.r * dt;
                var pos = c + new Vector3(Mathf.Cos(p.phase) * p.r, p.h + Mathf.Sin(p.phase * 3f) * 1.5f, Mathf.Sin(p.phase) * p.r);
                var tangent = new Vector3(-Mathf.Sin(p.phase), 0f, Mathf.Cos(p.phase)) * Mathf.Sign(p.speed);
                float bank = Mathf.Sign(p.speed) * 14f;
                p.t.SetPositionAndRotation(pos, Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, bank));
            }
        }
    }

    /// <summary>
    /// A wedding on a Saturday late morning (11:00–13:00): the bride in white, the groom in a dark suit, arm in arm at the
    /// front, guests walking behind in their best clothes, along the town's longest street and back.
    /// </summary>
    public class WeddingParty : MonoBehaviour
    {
        public Vector3 a, b;
        public static bool TestOn;
        public static Transform Bride;
        readonly List<(Transform t, Vector2 slot)> walkers = new List<(Transform, Vector2)>();
        GameObject party; float u, dir = 1f, check;

        public void Build(CreatureView cv, int era, int seed)
        {
            party = new GameObject("Wedding party"); party.transform.SetParent(transform, false);
            // the couple: find seeds that give a woman and a man
            GameObject bride = null, groom = null;
            for (int s = 0; s < 40 && (bride == null || groom == null); s++)
            {
                var go = cv.MakeExtra(seed + s * 7, era, party.transform);
                if (go == null) continue;
                bool female = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.IndexOf("Female", System.StringComparison.OrdinalIgnoreCase) >= 0) female = true;
                if (female && bride == null) bride = go; else if (!female && groom == null) groom = go; else Destroy(go);
            }
            var blk = new MaterialPropertyBlock();
            void Paint(GameObject go, Color c, Color legs)
            {
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!r.name.StartsWith("Outfit") || r.name == "OutfitShoes") continue;
                    blk.Clear(); blk.SetColor("_Color", r.name == "OutfitLegs" ? legs : c); blk.SetFloat("_Glossiness", 0.3f); r.SetPropertyBlock(blk);
                }
            }
            if (bride != null) { Paint(bride, new Color(0.97f, 0.96f, 0.93f), new Color(0.97f, 0.96f, 0.93f)); walkers.Add((bride.transform, new Vector2(-0.35f, 0f))); Bride = bride.transform; }
            if (groom != null) { Paint(groom, new Color(0.08f, 0.08f, 0.1f), new Color(0.08f, 0.08f, 0.1f)); walkers.Add((groom.transform, new Vector2(0.35f, 0f))); }
            var rnd = new System.Random(seed);
            for (int i = 0; i < 10; i++)
            {
                var go = i % 4 == 3 ? cv.MakeChildExtra(seed + 300 + i, era, party.transform) : cv.MakeExtra(seed + 300 + i, era, party.transform);
                if (go == null) continue;
                walkers.Add((go.transform, new Vector2(((i % 3) - 1) * 0.9f + (float)rnd.NextDouble() * 0.2f, -1.6f - (i / 3) * 1.1f)));
            }
            foreach (var (t, _) in walkers) cv.PlayExtra(t.gameObject, "Walk_Loop", (float)rnd.NextDouble(), 0.85f);
            party.SetActive(false);
        }

        void Update()
        {
            check -= Time.unscaledDeltaTime;
            if (check <= 0f)
            {
                check = 2f;
                var w = EvolutionGame.Instance != null && EvolutionGame.Instance.Sim != null ? EvolutionGame.Instance.Sim.world : null;
                bool on = TestOn || w != null && w.Day % 7 == 5 && CityView.HourNow >= 11f && CityView.HourNow < 13f && !CityView.RainingNow;
                if (party != null && party.activeSelf != on) party.SetActive(on);
            }
            if (party == null || !party.activeSelf) return;
            float len = Vector3.Distance(a, b);
            if (len < 1f) return;
            u += dir * 0.95f * Mathf.Min(Time.deltaTime, 0.1f) * Mathf.Clamp(Time.timeScale, 0f, 1f) / len;
            if (u > 1f) { u = 1f; dir = -1f; } else if (u < 0f) { u = 0f; dir = 1f; }
            Vector3 fwd = (b - a).normalized * dir, side = Vector3.Cross(Vector3.up, fwd);
            Vector3 lead = Vector3.Lerp(a, b, u);
            var g = EvolutionGame.Instance;
            foreach (var (t, slot) in walkers)
            {
                if (t == null) continue;
                var p = lead + side * slot.x + fwd * slot.y;
                if (g != null && g.Sim != null) p.y = g.Sim.world.HeightAt(new Vec2(p.x, p.z)) + 0.16f;
                t.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));
            }
        }
    }
}
