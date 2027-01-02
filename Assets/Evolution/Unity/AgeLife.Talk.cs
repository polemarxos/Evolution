using System.Collections.Generic;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-five: people in the scenes talk to each other and sit on the ground properly. After a town's
    /// scenes are built, everyone playing a talking clip turns to face the nearest person within reach (a standing
    /// listener turns back to them), and while the camera is near they gesture: the forearm lifts and turns, the hand
    /// opens out, the head nods and tilts, each on their own rhythm. Every person and animal in a scene also gets a soft
    /// contact shadow on the ground under them, so they stand on it rather than float.</summary>
    public partial class AgeLife
    {
        public static int Talkers, Shadows;

        void Conversations()
        {
            var people = new List<(GameObject go, string clip, Transform parent)>();
            foreach (var v in vigs)
            {
                if (v == null || v.go == null) continue;
                people.Clear();
                foreach (var ec in v.go.GetComponentsInChildren<ExtraClip>(true)) people.Add((ec.gameObject, ec.clip ?? "", ec.transform.parent));
                for (int i = 0; i < people.Count; i++)
                {
                    var (go, clip, _) = people[i];
                    if (!clip.Contains("Talking")) continue;
                    if (go.GetComponent<Driver>() != null || go.GetComponentInParent<Driver>() != null) continue;      // walkers look where they go
                    // the nearest other person: turn to them (seated people only turn their head and hands)
                    GameObject best = null; float bd = 2.6f * 2.6f;
                    for (int j = 0; j < people.Count; j++) { if (j == i) continue; float d = (people[j].go.transform.position - go.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = people[j].go; } }
                    bool seated = clip.StartsWith("Sitting");
                    if (best != null && !seated) Face(go.transform, best.transform.position);
                    if (best != null) { var bc = best.GetComponent<ExtraClip>(); if (bc != null && (bc.clip == "Idle_Loop" || bc.clip == "Idle_FoldArms_Loop") && best.GetComponentInParent<Driver>() == null) Face(best.transform, go.transform.position); }
                    if (go.GetComponent<Gestures>() == null) { var g = go.AddComponent<Gestures>(); g.seed = i * 17 + v.name.GetHashCode(); g.seated = seated; Talkers++; }
                }
            }
        }

        static void Face(Transform t, Vector3 at)
        {
            var d = at - t.position; d.y = 0f; if (d.sqrMagnitude < 0.01f) return;
            t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        // ------------------------------------------------------------ contact shadows
        static Material shadowMat; static Mesh shadowQuad;
        static Material ShadowMat
        {
            get
            {
                if (shadowMat != null) return shadowMat;
                const int S = 64; var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ContactShadow" };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);      // soft edge, darker middle
                    px[y * S + x] = new Color32(0, 0, 0, (byte)(a * 255));
                }
                tex.SetPixels32(px); tex.Apply(false, true);
                shadowMat = new Material(Shader.Find("Evolution/Particle")) { name = "ContactShadow", renderQueue = 2990 };
                shadowMat.mainTexture = tex; shadowMat.SetColor("_Color", new Color(1f, 1f, 1f, 0.55f));
                shadowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); shadowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                return shadowMat;
            }
        }
        static Mesh ShadowQuad
        {
            get
            {
                if (shadowQuad != null) return shadowQuad;
                shadowQuad = new Mesh { name = "ShadowQuad" };
                shadowQuad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
                shadowQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                shadowQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; shadowQuad.RecalculateNormals(); shadowQuad.RecalculateBounds();
                return shadowQuad;
            }
        }
        /// <summary>A soft dark patch on the ground under a person or animal (width in metres).</summary>
        static void ContactShadow(Transform owner, float width, float length = -1f)
        {
            if (owner == null || ShadowMat.shader == null) return;
            var s = new GameObject("Contact shadow"); s.transform.SetParent(owner, false); s.transform.localPosition = new Vector3(0, 0.025f, 0);
            s.transform.localScale = new Vector3(width, 1f, length > 0f ? length : width);
            s.AddComponent<MeshFilter>().sharedMesh = ShadowQuad;
            var mr = s.AddComponent<MeshRenderer>(); mr.sharedMaterial = ShadowMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            Shadows++;
        }
    }

    /// <summary>Talking hands and nods, laid over the animation after it has posed the body (only near the camera).</summary>
    public class Gestures : MonoBehaviour
    {
        public int seed; public bool seated;
        Transform upperR, lowerR, handR, lowerL, head; bool found; float t0;
        static Transform Find(Transform t, string n) { if (t.name == n) return t; for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), n); if (r != null) return r; } return null; }
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            if ((cam.transform.position - transform.position).sqrMagnitude > 70f * 70f) return;
            if (!found) { found = true; upperR = Find(transform, "upperarm_r"); lowerR = Find(transform, "lowerarm_r"); handR = Find(transform, "hand_r"); lowerL = Find(transform, "lowerarm_l"); head = Find(transform, "Head"); t0 = (seed & 1023) * 0.37f; }
            float t = Time.time + t0;
            // a phrase every few seconds: the hand comes up and moves while the point is made, then rests
            float phrase = Mathf.Repeat(t / (2.6f + (seed % 5) * 0.4f), 1f);
            float on = Mathf.Clamp01(Mathf.Sin(phrase * Mathf.PI) * 1.6f);
            var up = transform.up; var right = transform.right; var fwd = transform.forward;
            if (lowerR != null) lowerR.rotation = Quaternion.AngleAxis(-(35f + 20f * Mathf.Sin(t * 2.3f)) * on, right) * Quaternion.AngleAxis(15f * Mathf.Sin(t * 1.7f) * on, up) * lowerR.rotation;
            if (upperR != null) upperR.rotation = Quaternion.AngleAxis(-12f * on, right) * Quaternion.AngleAxis(-10f * on, fwd) * upperR.rotation;
            if (handR != null) handR.rotation = Quaternion.AngleAxis(25f * Mathf.Sin(t * 3.1f) * on, fwd) * handR.rotation;
            if (lowerL != null && (seed % 3) == 0) lowerL.rotation = Quaternion.AngleAxis(-20f * on * Mathf.Abs(Mathf.Sin(t * 1.9f)), right) * lowerL.rotation;      // some use both hands
            if (head != null) head.rotation = Quaternion.AngleAxis(6f * Mathf.Sin(t * 2.7f) * (0.4f + on), right) * Quaternion.AngleAxis(5f * Mathf.Sin(t * 0.9f), fwd) * head.rotation;
        }
    }
}
