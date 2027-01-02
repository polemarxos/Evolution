using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-six: the people in the scenes stand on what is under them, show what they feel on their
    /// faces, and move their lips when they speak.
    /// Standing: after a town's scenes are built, anyone standing (not sitting, lying or walking a route) whose feet are
    /// below the ground under them (a slope) or below a floor, rug, slab or step they stand on is lifted onto it.
    /// Faces: each scene person gets the mouth shapes of the simulated people and brows that lift, tilt and knit. The
    /// scene says the feeling: a wedding, a feast or a dance smiles, a funeral or a sickbed is sad, a first car or a
    /// rocket is watched in wonder, a protest or a lost count is angry. Talkers chat with a moving jaw and a little smile.
    /// Lips: when a Greek line is said in a scene, the person saying it (a man, a woman or a child, as the line is
    /// written for) moves their lips with the loudness of the voice, frame by frame.</summary>
    public partial class AgeLife
    {
        public static int Grounded, Faced, LipSynced; public static float GroundLift;

        void Grounding()
        {
            var flats = new List<Bounds>();
            foreach (var v in vigs)
            {
                if (v == null || v.go == null) continue;
                flats.Clear();
                foreach (var mr in v.go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.GetComponentInParent<ExtraClip>() != null) continue;      // a person's own bits (shadow, hat)
                    var b = mr.bounds; if (b.size.y > 0.6f || b.size.x * b.size.z < 0.4f) continue;
                    var m = mr.sharedMaterial; if (m != null && m.HasProperty("_Glossiness") && m.GetFloat("_Glossiness") >= 0.88f) continue;      // water: people wade in it
                    flats.Add(b);
                }
                foreach (var ec in v.go.GetComponentsInChildren<ExtraClip>(true))
                {
                    string c = ec.clip ?? "";
                    if (c.StartsWith("Sitting") || c.Contains("Lay") || c.Contains("Lying") || c.Contains("Swim")) continue;
                    if (ec.GetComponentInParent<Driver>() != null) continue;      // walkers follow their path
                    var t = ec.transform;
                    if (t.localPosition.y < -0.05f || t.localPosition.y > 0.5f) continue;      // put low (wading) or high (on a cart) on purpose
                    var p = t.position;
                    float target = Mathf.Max(p.y, world.HeightAt(new Vec2(p.x, p.z)) + 0.01f);
                    foreach (var b in flats)
                    {
                        if (p.x < b.min.x + 0.05f || p.x > b.max.x - 0.05f || p.z < b.min.z + 0.05f || p.z > b.max.z - 0.05f) continue;
                        if (b.max.y > p.y - 0.05f && b.max.y < p.y + 0.32f) target = Mathf.Max(target, b.max.y);
                    }
                    if (target - p.y > 0.01f) { t.position = new Vector3(p.x, target, p.z); Grounded++; GroundLift += target - p.y; }
                }
            }
        }

        /// <summary>A scene's feeling from its name: (cheer, mourn, wonder, anger).</summary>
        static Vector4 FeelingOf(string name)
        {
            string n = name.ToLowerInvariant();
            bool Any(params string[] w) { foreach (var x in w) if (n.Contains(x)) return true; return false; }
            if (Any("funeral", "epitaphios", "memorial", "flu", "sickbed", "grave", "mourn", "plague", "quarantine", "rubble", "flood", "air-raid", "shelter", "trench", "goodbye", "cupping", "ward")) return new Vector4(0, 1, 0, 0);
            if (Any("protest", "robbed", "detective", "trial", "strike", "riot", "quarrel", "jailbreak", "lost the count")) return new Vector4(0, 0, 0, 1);
            if (Any("first car", "steam carriage", "flying machine", "radio", "rocket", "astronaut", "science fair", "museum", "comet", "eclipse", "launch", "looking up")) return new Vector4(0, 0, 1, 0);
            if (Any("wedding", "feast", "dance", "party", "parade", "cup", "firework", "new year", "carnival", "risen", "spit", "kite", "bouzouki", "beach bar", "jetty", "fair", "festival", "concert", "disco", "victory", "baby", "newborn", "reunion", "picnic", "snowball", "carol", "sandcastle", "playground", "break", "sports day", "marbles", "bikes", "skate", "rally", "winner", "harvest", "vintage", "grape", "olive")) return new Vector4(1, 0, 0, 0);
            return Vector4.zero;
        }

        void Feelings()
        {
            if (cv == null) return;
            foreach (var v in vigs)
            {
                if (v == null || v.go == null) continue;
                var f = FeelingOf(v.name);
                foreach (var ec in v.go.GetComponentsInChildren<ExtraClip>(true))
                {
                    // round twenty-six: the face meshes (with their shapes) go on only near the camera: on every scene person
                    // at once they filled the test machine's memory
                    var sf = ec.GetComponent<SceneFace>();
                    if (sf == null) { sf = ec.gameObject.AddComponent<SceneFace>(); Faced++; }
                    sf.cv = cv;
                    if (!sf.preset) sf.feel = f;
                    sf.talky = (ec.clip ?? "").Contains("Talking");
                    sf.child = ec.child;
                }
            }
        }

        /// <summary>For a builder: how this person feels, whatever the scene's name says (the two sides of a count).</summary>
        static void Feel(GameObject person, float cheer, float mourn, float wonder, float anger)
        {
            if (person == null) return;
            var sf = person.GetComponent<SceneFace>() ?? person.AddComponent<SceneFace>();
            sf.feel = new Vector4(cheer, mourn, wonder, anger); sf.preset = true;
        }

        /// <summary>The person in a scene who says a line for this voice (0 man, 1 woman, 2 child): a talker first.</summary>
        public static SceneFace Speaker(Vig v, int voice)
        {
            if (v == null || v.go == null) return null;
            SceneFace best = null; int bs = -1;
            foreach (var sf in v.go.GetComponentsInChildren<SceneFace>())
            {
                var sx = sf.GetComponent<ExtraSex>();
                bool female = sx != null && sx.female;
                int score = (voice == 2 ? (sf.child ? 4 : 0) : (!sf.child && female == (voice == 1) ? 4 : 0)) + (sf.talky ? 2 : 0) + (sf.Speaking ? -5 : 0);
                if (score > bs) { bs = score; best = sf; }
            }
            return best;
        }
    }

    /// <summary>A scene person's face: brows and mouth following the scene's feeling, chatter, and lips moving with a line.</summary>
    public class SceneFace : MonoBehaviour
    {
        public SkinnedMeshRenderer mouth, brows; public int shape0 = -1;
        public Vector4 feel; public bool preset, talky, child;
        public CreatureView cv; public static int On;
        Mesh mouthSrc, browSrc; bool faced;
        /// <summary>Puts the face meshes on (near the camera) or gives the plain ones back (far off).</summary>
        void SetFaced(bool on)
        {
            if (on == faced) return;
            if (on)
            {
                if (cv == null) return;
                var keep = new System.Collections.Generic.Dictionary<SkinnedMeshRenderer, Mesh>();
                foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true)) keep[smr] = smr.sharedMesh;
                if (!cv.GiveFace(gameObject, out mouth, out shape0, out brows) && brows == null) { mouth = null; brows = null; return; }
                mouthSrc = mouth != null ? keep[mouth] : null; browSrc = brows != null ? keep[brows] : null;
                faced = true; On++;
            }
            else
            {
                if (mouth != null && mouthSrc != null) mouth.sharedMesh = mouthSrc;
                if (brows != null && browSrc != null) brows.sharedMesh = browSrc;
                mouth = brows = null; shape0 = -1; faced = false; On--;
            }
        }
        void OnDestroy() { if (faced) On--; }
        float[] env; float envStart; float jaw, smile, frown; Vector3 brow; int seed; bool ready;
        Transform head;
        public bool Speaking => env != null && (Time.unscaledTime - envStart) * 100f < env.Length;
        public Vector3 Mouth => head != null ? head.position + Vector3.up * 0.02f : transform.position + Vector3.up * (child ? 1.1f : 1.6f);

        public void Speak(float[] envelope) { SetFaced(true); env = envelope; envStart = Time.unscaledTime; if (mouth != null) AgeLife.LipSynced++; }
        static Transform Find(Transform t, string n) { if (t.name == n) return t; for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), n); if (r != null) return r; } return null; }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            if (!ready) { ready = true; seed = GetInstanceID(); head = Find(transform, "Head"); }
            float d2 = (cam.transform.position - transform.position).sqrMagnitude;
            if (d2 > 45f * 45f && !Speaking) { SetFaced(false); return; }
            if (d2 < 30f * 30f) SetFaced(true);
            if (!faced) return;
            float t = Time.unscaledTime + (seed & 255) * 0.13f;
            float target = 0f;
            // chatter: in phrases, the jaw moving quickly while a point is made
            if (talky) { float phrase = Mathf.Sin(t * 0.9f + seed) ; target = phrase > -0.2f ? Mathf.Abs(Mathf.Sin(t * 13f)) * (0.35f + 0.25f * Mathf.Abs(Mathf.Sin(t * 4.1f))) : 0f; }
            if (Speaking) { int i = Mathf.Clamp((int)((Time.unscaledTime - envStart) * 100f), 0, env.Length - 1); target = Mathf.Clamp01(env[i] * 1.15f); }
            target = Mathf.Max(target, feel.z * 0.3f);      // wonder: the mouth a little open
            float k = Mathf.Clamp01(Time.unscaledDeltaTime * 22f);
            jaw = Mathf.Lerp(jaw, target, k);
            float e = Mathf.Clamp01(Time.unscaledDeltaTime * 3f);
            smile = Mathf.Lerp(smile, Mathf.Clamp01(feel.x * 0.9f + (talky ? 0.18f : 0f)) * (1f - feel.y), e);
            frown = Mathf.Lerp(frown, Mathf.Clamp01(feel.y * 0.85f + feel.w * 0.55f), e);
            brow = Vector3.Lerp(brow, new Vector3(Mathf.Clamp01(feel.x * 0.45f + feel.z * 0.95f), feel.y, feel.w), e);
            if (mouth != null && shape0 >= 0 && mouth.sharedMesh != null && mouth.sharedMesh.blendShapeCount >= shape0 + 3)
            {
                mouth.SetBlendShapeWeight(shape0, jaw * 100f);
                mouth.SetBlendShapeWeight(shape0 + 1, smile * 100f);
                mouth.SetBlendShapeWeight(shape0 + 2, frown * 100f);
            }
            if (brows != null && brows.sharedMesh != null && brows.sharedMesh.blendShapeCount >= 3)
            {
                brows.SetBlendShapeWeight(0, brow.x * 100f); brows.SetBlendShapeWeight(1, brow.y * 100f); brows.SetBlendShapeWeight(2, brow.z * 100f);
            }
        }
    }
}
