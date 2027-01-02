using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Marks a clickable person.</summary>
    public class PersonTag : MonoBehaviour { public int personId; }
    public class AnimalTag : MonoBehaviour { public int animalId; }

    /// <summary>
    /// People, animals and fish. People and animals are rigged models with motion-captured animations
    /// (Quaternius Universal Animation Library and Ultimate Animated Animals, CC0), chosen from what the
    /// simulation says they are doing. People hold the actual tools they made.
    /// </summary>
    public partial class CreatureView : MonoBehaviour
    {
        Simulation sim;
        World world;

        // ------------------------------------------------------------ animation helper

        class Rig
        {
            public GameObject root;
            public Transform model;
            public Animation anim;
            public readonly Dictionary<string, string> clips = new Dictionary<string, string>();
            public string current;
            public float cycleTimer;
            public Vector3 lastPos;
            public float stepAcc;     // distance walked since the last footfall
            /// <summary>Where the body is drawn. It follows the simulated position smoothly and never jumps.</summary>
            public Vector3 vis;
            public bool hasVis;
            public float visSpeed;
            public Vector3 lastTarget;
            public float stillTime, alpha = 1f;
            public bool hiding;
            public List<FadeState> fades;
            public Vector3 sleepOff, sepOff;
            public Quaternion facing = Quaternion.identity;
            public float scale = 1f;
            /// <summary>Joints whose rest scale is not 1 (unit conversion inside the file). Some clips key them to 1,
            /// which shrinks the whole skeleton to a dot on the ground, so they are put back after animation.</summary>
            public readonly List<(Transform t, Vector3 rest)> fixedScales = new List<(Transform, Vector3)>();
            public string restDump;

            public void RestoreScales()
            {
                foreach (var (t, rest) in fixedScales)
                {
                    var s = t.localScale;
                    if (Mathf.Abs(s.x - rest.x) > rest.x * 0.05f || Mathf.Abs(s.y - rest.y) > rest.y * 0.05f) t.localScale = rest;
                }
            }

            public void Play(string baseName, float speed = 1f, float fade = 0.25f, float atTime = -1f)
            {
                if (anim == null || !clips.TryGetValue(baseName, out var real)) return;
                var st = anim[real];
                if (current != baseName)
                {
                    anim.CrossFade(real, fade);
                    current = baseName;
                    if (atTime >= 0) st.time = atTime;
                }
                st.speed = speed;
            }

            public bool Has(string baseName) => clips.ContainsKey(baseName);
            public float Length(string baseName) => anim != null && clips.TryGetValue(baseName, out var real) && anim[real] != null ? anim[real].length : 1f;
        }

        readonly List<Rig> extras = new List<Rig>();

        /// <summary>A passer-by for the town streets: a real body with clothes of the age, walking. Not a simulated person.</summary>
        public GameObject MakeExtra(int seed, int era, Transform parent)
        {
            var rnd = new System.Random(seed);
            bool female = rnd.Next(2) == 0;
            var rig = MakeRig(female ? femalePrefab : malePrefab, parent, "Passer-by");
            if (rig.model == null) { Destroy(rig.root); return null; }
            AddExtraClips(rig);
            // passers-by and people in the rooms only animate while they can be seen (a city has dozens)
            if (rig.anim != null) rig.anim.cullingType = AnimationCullingType.BasedOnRenderers;
            int tone = rnd.Next(3);
            Color[] pal = era <= 6
                ? new[] { new Color(0.12f, 0.12f, 0.14f), new Color(0.25f, 0.24f, 0.26f), new Color(0.16f, 0.2f, 0.32f), new Color(0.32f, 0.24f, 0.17f), new Color(0.82f, 0.8f, 0.74f) }
                : era <= 8
                ? new[] { new Color(0.2f, 0.3f, 0.5f), new Color(0.9f, 0.9f, 0.9f), new Color(0.75f, 0.12f, 0.12f), new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.5f, 0.35f), new Color(0.95f, 0.75f, 0.2f) }
                : new[] { new Color(0.92f, 0.93f, 0.95f), new Color(0.7f, 0.74f, 0.8f), new Color(0.15f, 0.17f, 0.2f), new Color(0.55f, 0.78f, 0.85f) };
            var block = new MaterialPropertyBlock();
            var hairs = new List<SkinnedMeshRenderer>();
            // one hair colour for hair, brows and beard; about one in five is older, greying, with an older face
            bool old = rnd.NextDouble() < 0.22;
            Color hairCol = new[] { new Color(0.15f, 0.1f, 0.07f), new Color(0.4f, 0.28f, 0.15f), new Color(0.05f, 0.05f, 0.05f), new Color(0.7f, 0.55f, 0.3f), new Color(0.32f, 0.14f, 0.07f) }[rnd.Next(5)];
            if (old) hairCol = Color.Lerp(hairCol, new Color(0.72f, 0.71f, 0.69f), 0.55f + (float)rnd.NextDouble() * 0.4f);
            // beards: common up to the steam towns, rarer after
            bool beard = !female && rnd.NextDouble() < (era <= 6 ? 0.45 : 0.18) + (old ? 0.15 : 0.0);
            foreach (var smr in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = smr.name; Material m;
                if (n.StartsWith("Eyes")) m = EyeMaterial(rnd.Next(2) == 0 ? "Brown" : "Dark");
                else if (n.StartsWith("Hide_Clothes")) { m = era >= 5 ? ClothMaterial() : HideMaterial(); block.Clear(); block.SetColor(ColorId, pal[rnd.Next(pal.Length)]); smr.SetPropertyBlock(block); }
                else if (n.StartsWith("Hair_") || n.StartsWith("Eyebrows"))
                {
                    m = HairMaterial(); block.Clear(); block.SetColor(ColorId, hairCol * 1.9f); smr.SetPropertyBlock(block);
                    if (n.StartsWith("Hair_Beard")) smr.gameObject.SetActive(beard);
                    else if (n.StartsWith("Hair_")) hairs.Add(smr);
                }
                else m = SkinMaterial(female, tone, old ? "Aged" : "");
                var mats = new Material[Mathf.Max(1, smr.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                smr.sharedMaterials = mats;
            }
            if (hairs.Count > 0) { int keep = rnd.Next(hairs.Count); for (int i = 0; i < hairs.Count; i++) hairs[i].gameObject.SetActive(i == keep); }
            // from the Bronze Age villages on: real clothes of the age (top, trousers or a skirt, shoes) instead of the hide tunic
            if (era >= 2) DressExtra(rig, era, female, rnd);
            rig.scale = (female ? 1.64f : 1.77f) * (0.94f + (float)rnd.NextDouble() * 0.1f) / humanBaseHeight;
            float girth = 0.92f + (float)rnd.NextDouble() * 0.2f;      // slighter and stouter builds
            rig.model.localScale = new Vector3(rig.scale * girth, rig.scale, rig.scale * girth);
            rig.Play("Walk_Loop", 1f, 0f, (float)rnd.NextDouble());
            rig.root.AddComponent<ExtraSex>().female = female;      // round twenty-six: so a woman's line is spoken by a woman
            extras.Add(rig);
            Accessorise(rig, era, female, rnd);
            return rig.root;
        }

        /// <summary>A child for the town streets and the parks: a passer-by at a child's height, with a school bag.</summary>
        public GameObject MakeChildExtra(int seed, int era, Transform parent)
        {
            var go = MakeExtra(seed, era, parent);
            if (go == null) return null;
            foreach (var r in extras)
                if (r.root == go)
                {
                    var rnd = new System.Random(seed * 3 + 1);
                    float h = 1.12f + (float)rnd.NextDouble() * 0.3f;
                    r.scale *= h / 1.7f;
                    r.model.localScale = Vector3.one * r.scale * 1.05f;
                    // hats off: a grown-up's hat on a child looks wrong; a satchel or backpack instead
                    foreach (Transform t in r.model.GetComponentsInChildren<Transform>(true)) if (t.name == "Hat" || t.name == "Bag") t.gameObject.SetActive(false);
                    var spine = FindDeep(r.model, "spine_03");
                    if (spine != null) Attach(spine, PrimitiveType.Cube, new Color(0.15f + (float)rnd.NextDouble() * 0.6f, 0.2f, 0.4f + (float)rnd.NextDouble() * 0.4f), r.root.transform.position + Vector3.up * h * 0.72f - r.root.transform.forward * 0.15f, new Vector3(0.28f, 0.34f, 0.14f) * (h / 1.3f), "Bag");
                    break;
                }
            return go;
        }

        static SkinnedMeshRenderer BodyMesh(Transform model)
        {
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.name.StartsWith("SuperHero", System.StringComparison.OrdinalIgnoreCase)) return smr;
            return null;
        }

        void DressExtra(Rig rig, int era, bool female, System.Random rnd)
        {
            var body = BodyMesh(rig.model); if (body == null) return;
            var style = Outfit.For(era, female, (float)rnd.NextDouble(), (float)rnd.NextDouble());
            var o = Outfit.Dress(body, style, ClothMaterial(), Outfit.ShoeMaterial());
            if (o == null) return;
            foreach (var smr in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (smr.name.StartsWith("Hide_Clothes")) smr.gameObject.SetActive(false);
            ColourOutfit(o, era, rnd.Next(1000), rnd.Next(1000), rnd.Next(1000), rnd.NextDouble() < (era >= 9 ? 0.6 : 0.15), 0f, 0f);
        }

        static readonly MaterialPropertyBlock outfitBlock = new MaterialPropertyBlock();
        /// <summary>Colours the pieces of an outfit: a dress or a suit (one colour) now and then, wet and snowy like the rest.</summary>
        static void ColourOutfit(Outfit.Pieces o, int era, int dTop, int dLegs, int dShoe, bool matching, float wet, float snow)
        {
            Color top = Outfit.TopColor(era, dTop);
            Color legs = matching ? top : Outfit.LegsColor(era, dLegs);
            float gloss = era >= 9 ? 0.55f : era >= 7 ? 0.2f : 0.1f;
            void Set(Renderer r, Color c, float g)
            {
                if (r == null) return;
                outfitBlock.Clear(); outfitBlock.SetColor(ColorId, Weathered(c, wet, snow)); outfitBlock.SetFloat("_Glossiness", Mathf.Min(0.9f, g + wet * 0.35f));
                r.SetPropertyBlock(outfitBlock);
            }
            Set(o.top, top, gloss); Set(o.legs, legs, gloss * 0.6f);
            // a long dress is all one cloth; a knee skirt can differ from the blouse
            Set(o.skirt, era <= 6 || matching ? top : Outfit.TopColor(era, dLegs + 3), gloss);
            Set(o.shoes, Outfit.ShoeColor(era, dShoe), 0.4f);
        }

        /// <summary>Skins of different beasts: deer tan, darker cattle hide, pale goat; foot wraps darker and worn.</summary>
        static void ColourHides(Outfit.Pieces o, int id, float wet, float snow)
        {
            Color[] hides = { new Color(0.64f, 0.47f, 0.32f), new Color(0.54f, 0.39f, 0.26f), new Color(0.72f, 0.62f, 0.48f), new Color(0.6f, 0.45f, 0.31f) };
            Color top = hides[Mathf.Abs(id) % hides.Length], low = hides[Mathf.Abs(id * 3 + 1) % hides.Length] * 0.92f;
            void Set(Renderer r, Color c)
            {
                if (r == null) return;
                outfitBlock.Clear(); outfitBlock.SetColor(ColorId, Weathered(c, wet, snow)); outfitBlock.SetFloat("_Glossiness", Mathf.Min(0.8f, 0.14f + wet * 0.4f));
                r.SetPropertyBlock(outfitBlock);
            }
            Set(o.top, top); Set(o.skirt, top * 0.96f); Set(o.legs, low); Set(o.shoes, low * 0.85f);
        }

        /// <summary>Someone at the beach: no clothes of the age, no hat or bag, trunks or a swimsuit.</summary>
        public GameObject MakeBather(int seed, int era, Transform parent)
        {
            var go = MakeExtra(seed, 1, parent);
            if (go == null) return null;
            foreach (var r in extras)
                if (r.root == go)
                {
                    foreach (Transform t in r.model.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Hat" || t.name == "Bag" || t.name == "Glasses" || t.name == "Umbrella" || t.name.StartsWith("Hide_Clothes")) t.gameObject.SetActive(false);
                    var body = BodyMesh(r.model);
                    if (body == null) break;
                    bool female = body.name.IndexOf("Female", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    var o = Outfit.Swimwear(body, female, ClothMaterial());
                    if (o != null)
                    {
                        var rnd = new System.Random(seed * 5 + 3);
                        Color c = new[] { new Color(0.1f, 0.15f, 0.4f), new Color(0.8f, 0.15f, 0.15f), new Color(0.1f, 0.1f, 0.1f), new Color(0.2f, 0.6f, 0.65f), new Color(0.95f, 0.75f, 0.2f) }[rnd.Next(era >= 7 ? 5 : 3)];
                        outfitBlock.Clear(); outfitBlock.SetColor(ColorId, c); outfitBlock.SetFloat("_Glossiness", 0.3f);
                        if (o.top != null) o.top.SetPropertyBlock(outfitBlock);
                        if (o.legs != null) o.legs.SetPropertyBlock(outfitBlock);
                    }
                    break;
                }
            return go;
        }

        static readonly Dictionary<Color, Material> accMats = new Dictionary<Color, Material>();
        static Material AccMat(Color c)
        {
            if (accMats.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Shader.Find("Standard")) { color = c, enableInstancing = true }; m.SetFloat("_Glossiness", 0.2f);
            accMats[c] = m; return m;
        }

        /// <summary>A part fixed to a bone: placed in the world as the body stands now, then parented so it moves with it.</summary>
        static GameObject Attach(Transform bone, PrimitiveType type, Color c, Vector3 worldPos, Vector3 worldSize, string name, Quaternion? rot = null)
        {
            var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetPositionAndRotation(worldPos, rot ?? bone.root.rotation);
            g.transform.localScale = worldSize;
            g.transform.SetParent(bone, true);
            var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = AccMat(c); mr.shadowCastingMode = ShadowCastingMode.On;
            return g;
        }

        /// <summary>Hats of the age, bags and baskets, and an umbrella that opens when it rains.</summary>
        void Accessorise(Rig rig, int era, bool female, System.Random rnd)
        {
            var head = FindDeep(rig.model, "Head"); var hand = FindDeep(rig.model, "hand_r"); var spine = FindDeep(rig.model, "spine_03");
            if (head == null) return;
            // pose the body first: the bones still lie as in the file until the animation is sampled, and parts placed
            // then (spectacles at the temple) ended up beside the face once it moved
            if (rig.anim != null) rig.anim.Sample();
            var root = rig.root.transform;
            Vector3 top = head.position + Vector3.up * 0.13f * (rig.scale * humanBaseHeight / 1.7f);
            float k = rig.scale * humanBaseHeight / 1.7f;
            Color dark = new[] { new Color(0.1f, 0.1f, 0.11f), new Color(0.25f, 0.2f, 0.15f), new Color(0.3f, 0.3f, 0.32f) }[rnd.Next(3)];
            if (era <= 6 && rnd.NextDouble() < (female ? 0.4 : 0.55))
            {
                if (!female)
                {
                    int kind = rnd.Next(3);
                    if (kind == 0) { var cap = Attach(head, PrimitiveType.Sphere, dark, top + root.forward * 0.03f * k, new Vector3(0.22f, 0.07f, 0.25f) * k, "Hat"); }
                    else if (kind == 1) { Attach(head, PrimitiveType.Sphere, dark, top + Vector3.up * 0.02f * k, new Vector3(0.2f, 0.12f, 0.22f) * k, "Hat"); Attach(head, PrimitiveType.Cylinder, dark, top - Vector3.up * 0.02f * k, new Vector3(0.3f, 0.008f, 0.3f) * k, "Hat"); }
                    else { Attach(head, PrimitiveType.Cylinder, new Color(0.06f, 0.06f, 0.06f), top + Vector3.up * 0.08f * k, new Vector3(0.18f, 0.1f, 0.18f) * k, "Hat"); Attach(head, PrimitiveType.Cylinder, new Color(0.06f, 0.06f, 0.06f), top - Vector3.up * 0.02f * k, new Vector3(0.3f, 0.006f, 0.3f) * k, "Hat"); }
                }
                else
                {
                    var c = new[] { new Color(0.6f, 0.5f, 0.35f), new Color(0.35f, 0.2f, 0.25f), new Color(0.2f, 0.25f, 0.35f) }[rnd.Next(3)];
                    Attach(head, PrimitiveType.Sphere, c, top - root.forward * 0.02f * k, new Vector3(0.24f, 0.1f, 0.24f) * k, "Hat");
                    Attach(head, PrimitiveType.Cylinder, c, top - Vector3.up * 0.03f * k + root.forward * 0.02f * k, new Vector3(0.36f, 0.006f, 0.36f) * k, "Hat");
                }
            }
            else if (era >= 7 && era <= 8 && !female && rnd.NextDouble() < 0.15) Attach(head, PrimitiveType.Sphere, dark, top + root.forward * 0.03f * k, new Vector3(0.21f, 0.08f, 0.24f) * k, "Hat");
            // bags: a basket in the older towns, backpacks and shoulder bags later
            if (era <= 6 && hand != null && female && rnd.NextDouble() < 0.2)
                Attach(hand, PrimitiveType.Cylinder, new Color(0.55f, 0.42f, 0.26f), hand.position - Vector3.up * 0.14f * k, new Vector3(0.3f, 0.1f, 0.22f) * k, "Bag");
            else if (era >= 7 && spine != null && rnd.NextDouble() < 0.3)
                Attach(spine, PrimitiveType.Cube, new[] { new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.3f, 0.5f), new Color(0.5f, 0.15f, 0.12f) }[rnd.Next(3)], spine.position - root.forward * 0.17f * k, new Vector3(0.3f, 0.4f, 0.15f) * k, "Bag");
            // spectacles from the steam age on (wire rims early, dark frames later), dark glasses now and then in modern towns
            var neck = FindDeep(rig.model, "neck_01");
            double specs = rnd.NextDouble();
            if (era >= 5 && neck != null && (TestGlasses || specs < (era <= 6 ? 0.1 : 0.2)))
            {
                float n = Vector3.Distance(neck.position, head.position);
                Vector3 fwd = root.forward, side = root.right, up = Vector3.up;
                // where the eyes really are: the eye mesh baked in the current pose (guesses from the head joint put the
                // frames beside the face, then inside the head)
                Vector3 eye = head.position + up * 0.088f * k + fwd * 0.16f * k;
                foreach (var es in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!es.name.StartsWith("Eyes")) continue;
                    var baked = new Mesh(); es.BakeMesh(baked, false);
                    var bakedS = new Mesh(); es.BakeMesh(bakedS, true);
                    if (baked.vertexCount > 0)
                    {
                        // Which space BakeMesh answers in has differed by model (centimetre meshes, scaled renderers): try
                        // each reading and keep the one that lands in the head, a hand's breadth above the head joint.
                        var et = es.transform; Vector3 want = head.position + up * 0.07f * k; float bestD = float.MaxValue; int pick = -1;
                        var cands = new[] { et.position + et.rotation * bakedS.bounds.center, et.position + et.rotation * baked.bounds.center,
                                            et.localToWorldMatrix.MultiplyPoint3x4(baked.bounds.center), et.localToWorldMatrix.MultiplyPoint3x4(bakedS.bounds.center) };
                        for (int ci = 0; ci < cands.Length; ci++) { float d = Vector3.Distance(cands[ci], want); if (d < bestD) { bestD = d; pick = ci; } }
                        GlassesPick = pick;
                        if (bestD < 0.25f * k) eye = cands[pick];
                        // which way the face looks: from the head joint out to the eyes (the root's forward was not it)
                        var look = eye - head.position; look.y = 0f;
                        if (look.magnitude > 0.02f * k) { fwd = look.normalized; side = Vector3.Cross(up, fwd); }
                        eye += fwd * 0.024f * k;
                    }
                    Destroy(baked); Destroy(bakedS);
                    break;
                }
                GlassesLog = $"pick {GlassesPick} head {head.position} eye {eye} fwd {fwd} root.fwd {root.forward} k {k:F3}";
                bool shades = era >= 7 && rnd.NextDouble() < 0.4;
                Color fc = era <= 6 ? new Color(0.55f, 0.48f, 0.3f) : new[] { new Color(0.05f, 0.05f, 0.05f), new Color(0.3f, 0.18f, 0.1f), new Color(0.5f, 0.5f, 0.52f) }[rnd.Next(3)];
                float w = 0.048f * k, hgt = (era <= 6 ? 0.036f : 0.034f) * k, t2 = 0.0048f * k;
                foreach (float sx in new[] { -1f, 1f })
                {
                    Vector3 c = eye + side * sx * 0.033f * k;
                    if (shades) { Attach(head, PrimitiveType.Cube, new Color(0.03f, 0.03f, 0.04f), c, new Vector3(w, hgt, t2), "Glasses", Quaternion.LookRotation(fwd, up)); continue; }
                    Attach(head, PrimitiveType.Cube, fc, c + up * hgt * 0.5f, new Vector3(w, t2, t2), "Glasses", Quaternion.LookRotation(fwd, up));
                    Attach(head, PrimitiveType.Cube, fc, c - up * hgt * 0.5f, new Vector3(w, t2, t2), "Glasses", Quaternion.LookRotation(fwd, up));
                    Attach(head, PrimitiveType.Cube, fc, c + side * w * 0.5f, new Vector3(t2, hgt, t2), "Glasses", Quaternion.LookRotation(fwd, up));
                    Attach(head, PrimitiveType.Cube, fc, c - side * w * 0.5f, new Vector3(t2, hgt, t2), "Glasses", Quaternion.LookRotation(fwd, up));
                    // the arm back over the ear
                    Attach(head, PrimitiveType.Cube, fc, c + side * sx * (w * 0.5f + 0.012f * k) - fwd * 0.05f * k + up * hgt * 0.35f, new Vector3(t2, t2, 0.1f * k), "Glasses", Quaternion.LookRotation(fwd, up));
                }
                Attach(head, PrimitiveType.Cube, fc, eye + up * hgt * 0.25f, new Vector3(0.02f * k, t2, t2), "Glasses", Quaternion.LookRotation(fwd, up));
            }
            // an umbrella, furled away until it rains
            if (era >= 5 && hand != null && rnd.NextDouble() < 0.7)
            {
                var u = new GameObject("Umbrella"); u.transform.SetPositionAndRotation(hand.position, root.rotation); u.transform.SetParent(hand, true);
                var col = new[] { new Color(0.08f, 0.08f, 0.09f), new Color(0.6f, 0.1f, 0.12f), new Color(0.15f, 0.25f, 0.5f), new Color(0.85f, 0.75f, 0.2f) }[rnd.Next(era >= 7 ? 4 : 1)];
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(u.transform, false); shaft.transform.position = hand.position + Vector3.up * 0.45f * k; shaft.transform.localScale = Vector3.one; shaft.transform.SetParent(u.transform, true);
                SetWorldScale(shaft.transform, new Vector3(0.02f, 0.45f, 0.02f) * k);
                shaft.GetComponent<MeshRenderer>().sharedMaterial = AccMat(new Color(0.1f, 0.1f, 0.1f));
                var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(dome.GetComponent<Collider>());
                dome.transform.SetParent(u.transform, false); dome.transform.position = hand.position + Vector3.up * 0.92f * k - root.right * 0.1f * k;
                SetWorldScale(dome.transform, new Vector3(1.0f, 0.28f, 1.0f) * k);
                dome.GetComponent<MeshRenderer>().sharedMaterial = AccMat(col);
                u.SetActive(false);
                umbrellas.Add(u);
            }
        }

        static void SetWorldScale(Transform t, Vector3 world)
        {
            var p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(world.x / Mathf.Max(1e-5f, p.x), world.y / Mathf.Max(1e-5f, p.y), world.z / Mathf.Max(1e-5f, p.z));
        }

        readonly List<GameObject> umbrellas = new List<GameObject>();
        bool umbrellasUp; float umbrellaCheck;
        public static int UmbrellasUp;
        /// <summary>Umbrellas go up when it rains (not in snow), and down again after.</summary>
        void UpdateUmbrellas()
        {
            umbrellaCheck -= Time.unscaledDeltaTime;
            if (umbrellaCheck > 0f) return;
            umbrellaCheck = 1f;
            bool up = world.raining && world.TemperatureAt(new Vec2(0, 0)) > 0.5f || TestUmbrellas;
            umbrellas.RemoveAll(u => u == null);
            if (up == umbrellasUp) return;
            umbrellasUp = up; UmbrellasUp = 0;
            foreach (var u in umbrellas) { u.SetActive(up); if (up) UmbrellasUp++; }
        }
        /// <summary>Test: what a person's clothes pieces are drawn with.</summary>
        public string TestOutfitReport(int personId)
        {
            if (!bodies.TryGetValue(personId, out var b) || b.rig?.root == null) return "no body";
            var sb = new System.Text.StringBuilder($"female {b.female} fades {(b.rig.fades != null)} alpha {b.rig.alpha:F2} outfit {(b.outfit != null)}; ");
            var blk = new MaterialPropertyBlock();
            foreach (var r in b.rig.root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Outfit") && !r.name.Contains("Clothes") && !r.name.Contains("Wrap")) continue;
                r.GetPropertyBlock(blk);
                var mesh = (r as SkinnedMeshRenderer)?.sharedMesh;
                int badN = 0; if (mesh != null) foreach (var n in mesh.normals) if (float.IsNaN(n.x) || n.sqrMagnitude < 0.01f) badN++;
                sb.Append($"{r.name} bounds {r.bounds.center} size {r.bounds.size} det {r.transform.localToWorldMatrix.determinant:F4} probes {r.lightProbeUsage} on {r.gameObject.activeInHierarchy}/{r.enabled} mat {r.sharedMaterial?.name} shader {r.sharedMaterial?.shader?.name} col {(blk.HasColor(ColorId) ? blk.GetColor(ColorId).ToString() : "-")} badNormals {badN}/{mesh?.vertexCount}; ");
            }
            return sb.ToString();
        }

        public static bool TestUmbrellas, TestGlasses; public static string GlassesLog = ""; static int GlassesPick = -1;

        readonly Dictionary<int, float> storyHeard = new Dictionary<int, float>();
        public static int Mourners, StoryListeners;
        /// <summary>An old one with children sitting round them, listening: they tell the story with their hands.</summary>
        bool StoryTeller(Person p) => storyHeard.TryGetValue(p.id, out float t) && Time.time - t < 3f;

        /// <summary>Holds a passer-by still in the first frame of a clip (LayToIdle: lying down), sampled at once. Done
        /// again whenever the body is shown, as a legacy Animation starts its default clip when it is switched back on.</summary>
        public void HoldExtra(GameObject root, string clip)
        {
            foreach (var r in extras)
            {
                if (r.root != root) continue;
                if (r.anim == null || !r.clips.TryGetValue(clip, out var real)) return;
                r.anim.Stop();
                r.anim.Play(real);
                var st = r.anim[real]; st.time = 0f; st.speed = 0f; st.weight = 1f; st.enabled = true;
                r.anim.Sample();
                r.current = clip;
                if (root.GetComponent<HeldPose>() == null) root.AddComponent<HeldPose>().clip = clip;
                return;
            }
        }

        /// <summary>A face mask on a passer-by, over the nose and mouth wherever the face really is (the build and the
        /// height differ from one passer-by to the next, so a fixed height put it on some chests).</summary>
        public GameObject MaskOn(GameObject root, Material mat)
        {
            Rig rig = null; foreach (var r in extras) if (r.root == root) { rig = r; break; }
            if (rig == null || rig.model == null) return null;
            var head = FindDeep(rig.model, "Head"); if (head == null) return null;
            if (rig.anim != null) rig.anim.Sample();
            float k = rig.scale * humanBaseHeight / 1.7f;
            Vector3 up = Vector3.up, fwd = rig.root.transform.forward;
            Vector3 eye = head.position + up * 0.088f * k + fwd * 0.16f * k;
            foreach (var es in rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!es.name.StartsWith("Eyes")) continue;
                var baked = new Mesh(); es.BakeMesh(baked, false); var bakedS = new Mesh(); es.BakeMesh(bakedS, true);
                if (baked.vertexCount == 0) continue;
                var et = es.transform; Vector3 want = head.position + up * 0.07f * k; float bestD = float.MaxValue; int pick = -1;
                var cands = new[] { et.position + et.rotation * bakedS.bounds.center, et.position + et.rotation * baked.bounds.center,
                                    et.localToWorldMatrix.MultiplyPoint3x4(baked.bounds.center), et.localToWorldMatrix.MultiplyPoint3x4(bakedS.bounds.center) };
                for (int ci = 0; ci < cands.Length; ci++) { float d = Vector3.Distance(cands[ci], want); if (d < bestD) { bestD = d; pick = ci; } }
                if (bestD < 0.25f * k) eye = cands[pick];
                var look = eye - head.position; look.y = 0f;
                if (look.magnitude > 0.02f * k) fwd = look.normalized;
                Destroy(baked); Destroy(bakedS);
                break;
            }
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>());
            g.name = "Mask";
            g.transform.SetPositionAndRotation(eye - up * 0.075f * k + fwd * 0.035f * k, Quaternion.LookRotation(fwd));
            g.transform.localScale = new Vector3(0.13f, 0.08f, 0.035f) * k;
            g.transform.SetParent(head, true);
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        /// <summary>Sets what a passer-by made by <see cref="MakeExtra"/> is doing (sitting, talking, working...).</summary>
        public void PlayExtra(GameObject root, string clip, float phase, float speed = 1f)
        {
            foreach (var r in extras) if (r.root == root) { r.Play(clip, speed, 0f, phase); return; }
        }
        /// <summary>Plays the clip again from scratch: a legacy Animation that was switched off forgets what it played and
        /// starts its default clip when switched on, so the people of a town scene stood up whenever the scene came back.</summary>
        public void ReplayExtra(GameObject root, string clip, float phase)
        {
            foreach (var r in extras) if (r.root == root) { r.current = null; r.Play(clip, 1f, 0f, phase); return; }
        }

        static Rig MakeRig(GameObject prefab, Transform parent, string name)
        {
            var r = new Rig { root = new GameObject(name) };
            r.root.transform.SetParent(parent, false);
            if (prefab == null) return r;
            var m = Instantiate(prefab, r.root.transform, false);
            m.name = "Model";
            r.model = m.transform;
            r.anim = m.GetComponentInChildren<Animation>();
            if (r.anim != null)
            {
                foreach (AnimationState st in r.anim)
                {
                    string n = st.name;
                    int bar = n.LastIndexOf('|');
                    string b = bar >= 0 ? n.Substring(bar + 1) : n;
                    r.clips[b] = n;
                    bool once = b.Contains("Death") || b.Contains("Throw") || b.Contains("Attack") || b.Contains("LayToIdle") || b.Contains("PickUp") || b.Contains("Interact") || b.Contains("Punch");
                    st.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
                }
                r.anim.cullingType = AnimationCullingType.BasedOnRenderers;
            }
            foreach (var smr in m.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = false;
                smr.shadowCastingMode = ShadowCastingMode.On;
            }
            var dump = new System.Text.StringBuilder();
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                if (t == m.transform) continue;
                var s = t.localScale;
                if (Mathf.Abs(s.x - 1f) > 0.01f || Mathf.Abs(s.y - 1f) > 0.01f || Mathf.Abs(s.z - 1f) > 0.01f) r.fixedScales.Add((t, s));
                if (t.name == "Armature" || t.name == "root" || t.name == "pelvis" || t.name == "Head" || t.name.StartsWith("AnimalArmature") || t.name == "Body")
                    dump.Append($"{t.name} pos {t.localPosition} scale {t.localScale} world {t.position}; ");
            }
            r.restDump = dump.ToString();
            return r;
        }

        static float ModelHeight(GameObject go)
        {
            // Measure the posed mesh itself: renderer bounds of a fresh skinned body are stale (often in centimetres) and
            // the animal models carry a hidden "Icosphere" helper that made them measure tall, so they were drawn small.
            var root = go.transform; var inv = root.worldToLocalMatrix;
            var anim = go.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                AnimationClip pick = null;   // stand it up in its idle pose: the default clip can be lying down or dying
                foreach (AnimationState st in anim) { if (st.clip == null) continue; if (st.name == "Idle") { pick = st.clip; break; } if (pick == null && st.name.Contains("Idle") && !st.name.Contains("Lay") && !st.name.Contains("Sit")) pick = st.clip; }
                if (pick == null) pick = anim.clip;
                if (pick != null) pick.SampleAnimation(go, 0f);
            }
            float lo = float.MaxValue, hi = float.MinValue; var baked = new Mesh();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("Icosphere")) continue;
                Mesh m = null; Matrix4x4 toLocal;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    smr.BakeMesh(baked, false); m = baked;      // in the renderer's own space, unscaled: its full matrix places it
                    toLocal = inv * smr.transform.localToWorldMatrix;
                }
                else { var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; m = mf.sharedMesh; toLocal = inv * r.transform.localToWorldMatrix; }
                var vs = m.vertices;
                for (int i = 0; i < vs.Length; i++) { float y = toLocal.MultiplyPoint3x4(vs[i]).y; if (y < lo) lo = y; if (y > hi) hi = y; }
            }
            Object.Destroy(baked);
            if (hi > lo) return Mathf.Max(0.01f, hi - lo);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return 1f;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return Mathf.Max(0.01f, b.size.y);
        }

        /// <summary>Days for a young animal to reach full size: foxes are grown in half a year, cattle and horses take years.</summary>
        static float GrowDays(Species s) => s switch
        {
            Species.Fox => 180f, Species.Wolf => 330f, Species.Dog => 330f, Species.Goat => 300f, Species.Boar => 400f,
            Species.Deer => 480f, Species.Alpaca => 600f, Species.Horse => 900f, Species.Aurochs => 900f, Species.Bear => 1100f,
            _ => 500f
        };

        // ------------------------------------------------------------ people

        class Body
        {
            public float lag;      // time not yet stepped (far bodies are stepped every third frame)
            public Rig rig;
            public Outfit.Pieces outfit;      // clothes of the age cut from the body (Bronze Age on, woven cloth)
            public GameObject wrap; public int wrapMode;
            public Transform handR, handL, lowerArmR, spine, head;
            public Transform upperArmR, upperArmL, lowerArmL, pelvis, neck;
            public Vector3 seat;              // carried babies: where the bottom should sit
            public bool carried, onBack;
            public int babyMode;              // 0 none, 1 in arms, 2 on back, 3 on lap
            public bool toddling, crawling;   // small children moving about by themselves near their mother
            public bool cradled;              // a baby held across the mother's lap, at the breast
            public bool rocking;              // a mother rocking a crying child
            public int handWith = -1;         // a toddler walking hand in hand with this grown-up
            public float wet, snowy, hunch;   // the weather on them (see CreatureView.Weather)
            public float heat, sun, lastThrow = -99f;
            public Steed steed; public bool riding, mountWant; public float rideSpeed;
            public GameObject sled; public bool sledDown;      // sledging (CreatureView.Seasons)      // on horseback (CreatureView.Riding)      // summer heat and sunburn, the last snowball (CreatureView.Seasons)
            public Vector3 printLast; public bool printSide;
            public GameObject swaddle;        // a fur round a baby
            public Vector3[] limbRest;        // rest scales of thighs and upper arms (children's limbs are shortened)
            public bool babyBody;             // drawn with a real child's body (under eleven)
            public string childKind;          // which: Baby, Child3, Child6, Child9
            public SkinnedMeshRenderer loincloth, trousers, childEyes, hairFringe; public bool childShut;
            public Transform[] crawlRig;      // spine, neck, head, toes, fingers for the crawling pose
            public List<(Transform t, Vector3 p)> babyBones; public float pelvisK = 1f; public Vector3 pelvisLast;
            public Vector3 crawlPos;
            public string gesture;            // procedural extra: "eat", "drink"
            public Vector3 lookAt; public bool hasLook;
            public string transitionTo; public float transitionUntil;
            public Dictionary<string, GameObject> props = new Dictionary<string, GameObject>();
            public bool female;
            public int tone;
            public float deathTime = -1;
            public SkinnedMeshRenderer beard, clothes, hair;
            public bool faceOn;      // the face numbers are set on the skin (CreatureView.Faces)
            public readonly List<SkinnedMeshRenderer> skin = new List<SkinnedMeshRenderer>();
            public string skinVariant = "";
            public readonly List<SkinnedMeshRenderer> eyes = new List<SkinnedMeshRenderer>();
            public readonly List<Renderer> hairExtras = new List<Renderer>();
            public int hairPick; public bool noBeard, browShapes, eyesShut;
            public Vector3 brow; public float nextBlink, blinkUntil;
            public SkinnedMeshRenderer mouth; public int mouthShape = -1; public float speakUntil, jaw, smile, frown, nextTear, yawnAt, nextYawn;
            public readonly List<SkinnedMeshRenderer> hairStyles = new List<SkinnedMeshRenderer>();
            public Renderer eyebrows;
            public int lookKey = -1;
            public GameObject canoe, car;
            public Transform[] carWheels; public Renderer[] carLamps; public float carWheelR, carSpin; public Vector3 carLast; public Era carEra = (Era)(-1);      // the car someone drives in town
            public Vector3 headRest;
            public float throwAt = -1f;
            public int seenReact;
            public float reactUntil;
            public string reactClip;
            public float pain, grief, cold, fear, age;
            public float headScale = 1f;
            public Transform thighL, calfL, footL, thighR, calfR, footR;
            public float pelvisDrop, lastYaw, yawRate, lean;
        }

        static readonly int ColorId = Shader.PropertyToID("_Color");
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        /// <summary>Hair colour from the genes (black, brown, auburn, blond), going grey and white with age.</summary>
        static Color HairColor(Person p)
        {
            float h = p.genes.hairColor;
            Color c = h < 0.45f ? Color.Lerp(new Color(0.03f, 0.025f, 0.02f), new Color(0.16f, 0.09f, 0.05f), h / 0.45f)
                    : h < 0.8f ? Color.Lerp(new Color(0.16f, 0.09f, 0.05f), new Color(0.45f, 0.18f, 0.07f), (h - 0.45f) / 0.35f)
                    : Color.Lerp(new Color(0.45f, 0.3f, 0.14f), new Color(0.75f, 0.6f, 0.36f), (h - 0.8f) / 0.2f);
            float grey = Mathf.Clamp01((p.AgeYears - 38f) / 30f);
            return Color.Lerp(c, new Color(0.72f, 0.72f, 0.7f), grey * grey * 0.9f);
        }

        readonly Dictionary<int, Body> bodies = new Dictionary<int, Body>();
        readonly Dictionary<int, Body> dying = new Dictionary<int, Body>();
        readonly Dictionary<string, Material> skinMats = new Dictionary<string, Material>();
        GameObject malePrefab, femalePrefab;
        float humanBaseHeight = 1.8f;

        readonly Dictionary<int, Vec2> prevPos = new Dictionary<int, Vec2>();

        public void Init(Simulation s)
        {
            if (sim != null) sim.OnSpeech -= HeardSpeech;
            sim = s; world = s.world;
            sim.OnSpeech += HeardSpeech;
            WorldView.EnsureMaterials();
            malePrefab = Resources.Load<GameObject>("Art/Humans/Male");
            femalePrefab = Resources.Load<GameObject>("Art/Humans/Female");
            LoadAnimalPrefabs();
            LoadExtraHumanClips();
        }

        /// <summary>
        /// More motion-captured clips from Quaternius' Universal Animation Library 1 and 2 (CC0), same skeleton as the
        /// people: standing idle, sitting down and getting up, watering, jumping, leaning, opening, climbing...
        /// </summary>
        static readonly List<AnimationClip> extraHumanClips = new List<AnimationClip>();
        static void LoadExtraHumanClips()
        {
            if (extraHumanClips.Count > 0) return;
            foreach (var c in Resources.LoadAll<AnimationClip>("Art/Humans/Anim/Clips")) if (c != null && c.legacy) extraHumanClips.Add(c);
        }

        static void AddExtraClips(Rig r)
        {
            if (r.anim == null) return;
            foreach (var c in extraHumanClips)
            {
                string n = c.name; int bar = n.LastIndexOf('|');
                string b = bar >= 0 ? n.Substring(bar + 1) : n;
                if (r.clips.ContainsKey(b)) continue;
                r.anim.AddClip(c, "x|" + b);
                r.clips[b] = "x|" + b;
                var st = r.anim["x|" + b];
                bool once = b.Contains("Enter") || b.Contains("Exit") || b.Contains("Jump_Start") || b.Contains("Jump_Land") || b.Contains("Roll") || b.Contains("Hit") || b.Contains("Chest_Open") || b.Contains("ClimbUp");
                if (st != null) st.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
            }
        }

        public void BeforeStep()
        {
            foreach (var p in sim.people) if (p.alive) prevPos[p.id] = p.pos;
            foreach (var a in world.animals) if (a.alive) prevPos[-a.id] = a.pos;
        }

        Vec2 Smoothed(int key, Vec2 now)
        {
            var g = EvolutionGame.Instance;
            if (g.FastMode || !prevPos.TryGetValue(key, out var prev)) return now;
            if (Vec2.Dist(prev, now) > 250) return now;   // a real jump (boat landing, carried child): no sliding across the map
            float t = g.Interp;
            return new Vec2(Mathf.Lerp(prev.x, now.x, t), Mathf.Lerp(prev.y, now.y, t));
        }

        /// <summary>
        /// Moves the drawn body towards where the simulation says it is. Slow speeds use the exact interpolated path; in the
        /// fast speeds (whole days per second) the body walks or runs there visibly instead of jumping, and only snaps if it
        /// has fallen very far behind.
        /// </summary>
        static Vector3 Follow(Rig rig, Vector3 target, float dt, float walkSpeed, float fastSpeed, float fadeGap)
        {
            if (!rig.hasVis) { rig.vis = target; rig.lastTarget = target; rig.hasVis = true; rig.visSpeed = 0; rig.alpha = 1f; return target; }
            // Bodies never move faster than a real person or animal can. When the simulation (in fast-forward) is further
            // ahead than that allows, the body fades out, and fades back in where the simulation has it once it stops there.
            Vector3 tm = target - rig.lastTarget; tm.y = 0;
            rig.lastTarget = target;
            rig.stillTime = tm.sqrMagnitude < 0.0004f ? rig.stillTime + dt : 0f;
            Vector3 d = target - rig.vis; d.y = 0;
            float gap = d.magnitude;
            if (!rig.hiding && gap > fadeGap) rig.hiding = true;
            if (rig.hiding)
            {
                rig.alpha = Mathf.MoveTowards(rig.alpha, 0f, dt / 0.35f);
                if (rig.alpha <= 0f)
                {
                    if (rig.stillTime > 0.3f || gap < 1.5f) { rig.vis = target; rig.hiding = false; rig.visSpeed = 0f; }
                    return rig.vis;
                }
            }
            else rig.alpha = Mathf.MoveTowards(rig.alpha, 1f, dt / 0.35f);
            float v = gap > 2.5f ? fastSpeed : walkSpeed;
            Vector3 next = gap <= v * dt ? target : rig.vis + d / gap * v * dt;
            next.y = target.y;
            Vector3 flat = next - rig.vis; flat.y = 0;
            float inst = dt > 0 ? flat.magnitude / dt : 0f;
            rig.visSpeed = Mathf.Lerp(rig.visSpeed, inst, Mathf.Clamp01(dt * 6f));
            rig.vis = next;
            return next;
        }

        /// <summary>Going into or out of the rock shelter means going through its mouth, not through the rock.</summary>
        Vector3 CaveRoute(Rig rig, Vector3 target)
        {
            if (!rig.hasVis) return target;
            Vec2 v = new Vec2(rig.vis.x, rig.vis.z), t = new Vec2(target.x, target.z);
            Vec2 centre = world.caveEntrance + world.caveDir * CaveShelter.CentreZ;
            if (Vec2.Dist(v, centre) > 14f) return target;
            bool vin = world.InCave(v), tin = world.InCave(t);
            if (vin == tin) return target;
            Vec2 mouth = world.caveEntrance - world.caveDir * 1.2f;
            if (Vec2.Dist(v, mouth) < 1.5f) return target;
            // outside: walk round to the mouth first (keeping off the shell); inside: walk out to the mouth
            return WorldView.ToWorld(world, mouth);
        }

        // ------------------------------------------------------------ fading a body in and out

        static readonly Dictionary<Material, Material> fadeMats = new Dictionary<Material, Material>();
        static Material FadeVariant(Material m)
        {
            if (m == null) return null;
            if (fadeMats.TryGetValue(m, out var f)) return f;
            if (m.shader == null || m.shader.name != "Standard") { fadeMats[m] = null; return null; }
            f = new Material(m) { name = m.name + " (fade)" };
            f.SetFloat("_Mode", 2f);
            f.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            f.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            f.SetInt("_ZWrite", 0);
            f.DisableKeyword("_ALPHATEST_ON"); f.EnableKeyword("_ALPHABLEND_ON"); f.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            f.renderQueue = 3000;
            fadeMats[m] = f;
            return f;
        }

        class FadeState { public Renderer r; public Material[] orig; public bool hadColor; public Color color; }

        /// <summary>Shows the rig at its current alpha: normal materials when fully visible, see-through copies while fading, nothing when gone.</summary>
        static void ApplyAlpha(Rig rig)
        {
            bool full = rig.alpha >= 0.999f;
            if (full && rig.fades == null) return;
            if (rig.fades == null)
            {
                rig.fades = new List<FadeState>();
                foreach (var r in rig.root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r.name == "SnowCover" || r.name == "FurShell") continue;      // the snow on its back fades by itself (SnowShell)
                    var fs = new FadeState { r = r, orig = r.sharedMaterials };
                    var blk = new MaterialPropertyBlock(); r.GetPropertyBlock(blk);
                    if (blk.HasColor(ColorId)) { fs.hadColor = true; fs.color = blk.GetColor(ColorId); }
                    rig.fades.Add(fs);
                }
            }
            var mb = new MaterialPropertyBlock();
            foreach (var fs in rig.fades)
            {
                if (fs.r == null) continue;
                if (full)
                {
                    fs.r.sharedMaterials = fs.orig;
                    mb.Clear(); if (fs.hadColor) mb.SetColor(ColorId, fs.color);
                    fs.r.SetPropertyBlock(mb);
                    fs.r.forceRenderingOff = false;
                    fs.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    continue;
                }
                fs.r.forceRenderingOff = rig.alpha <= 0.01f;
                fs.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mats = new Material[fs.orig.Length];
                bool any = false;
                for (int i = 0; i < mats.Length; i++) { mats[i] = FadeVariant(fs.orig[i]); if (mats[i] == null) mats[i] = fs.orig[i]; else any = true; }
                if (!any && rig.alpha < 0.5f) fs.r.forceRenderingOff = true;
                fs.r.sharedMaterials = mats;
                Color c = fs.hadColor ? fs.color : Color.white; c.a = rig.alpha;
                mb.Clear(); mb.SetColor(ColorId, c);
                fs.r.SetPropertyBlock(mb);
            }
            if (full) rig.fades = null;
        }

        /// <summary>
        /// Ground speed (m/s, for a body at scale 1) at which a clip's feet stay planted, measured from the clip itself:
        /// while a foot carries the weight (lowest), it slides backwards under the body exactly as fast as the body must
        /// move forwards. Keyed by prefab and clip.
        /// </summary>
        static readonly Dictionary<(GameObject, string), float> strideSpeed = new Dictionary<(GameObject, string), float>();

        public static string StrideReport = "";

        static float MeasureStride(GameObject prefab, string clipBase, IList<AnimationClip> extra = null)
        {
            if (prefab == null) return 0f;
            if (strideSpeed.TryGetValue((prefab, clipBase), out var known)) return known;
            float result = 0f;
            var go = Instantiate(prefab);
            go.SetActive(true);
            try
            {
                var an = go.GetComponentInChildren<Animation>();
                AnimationClip clip = null;
                if (an != null) foreach (AnimationState st in an) { string n = st.name; int bar = n.LastIndexOf('|'); if ((bar >= 0 ? n.Substring(bar + 1) : n) == clipBase) clip = st.clip; }
                if (clip == null && extra != null) foreach (var c in extra) { string n = c.name; int bar = n.LastIndexOf('|'); if ((bar >= 0 ? n.Substring(bar + 1) : n) == clipBase) clip = c; }
                if (clip != null && an != null)
                {
                    // feet: named foot bones for people, otherwise the lowest bones at rest (hooves and paws)
                    var bones = new List<Transform>();
                    foreach (var t in go.GetComponentsInChildren<Transform>()) { string ln = t.name.ToLowerInvariant(); if (ln == "foot_l" || ln == "foot_r") bones.Add(t); }
                    if (bones.Count == 0)
                    {
                        var all = new List<Transform>(go.GetComponentsInChildren<Transform>());
                        all.RemoveAll(t => t.childCount > 0 || t.GetComponent<Renderer>() != null);
                        clip.SampleAnimation(an.gameObject, 0f);
                        all.Sort((x, y) => x.position.y.CompareTo(y.position.y));
                        for (int i = 0; i < Mathf.Min(4, all.Count); i++) bones.Add(all[i]);
                    }
                    if (bones.Count > 0)
                    {
                        const int N = 48;
                        float len = Mathf.Max(0.1f, clip.length);
                        var pos = new Vector3[bones.Count, N + 1];
                        var root = go.transform;
                        for (int k = 0; k <= N; k++)
                        {
                            clip.SampleAnimation(an.gameObject, len * k / N);
                            for (int b = 0; b < bones.Count; b++) pos[b, k] = root.InverseTransformPoint(bones[b].position);
                        }
                        float sum = 0f; int cnt = 0;
                        for (int b = 0; b < bones.Count; b++)
                        {
                            float minY = float.MaxValue, maxY = float.MinValue;
                            for (int k = 0; k <= N; k++) { minY = Mathf.Min(minY, pos[b, k].y); maxY = Mathf.Max(maxY, pos[b, k].y); }
                            float stance = minY + (maxY - minY) * 0.15f;
                            for (int k = 0; k < N; k++)
                                if (pos[b, k].y <= stance && pos[b, k + 1].y <= stance)
                                {
                                    Vector3 d = pos[b, k + 1] - pos[b, k]; d.y = 0;
                                    sum += d.magnitude / (len / N); cnt++;
                                }
                        }
                        if (cnt > 0) result = sum / cnt;
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("stride " + clipBase + ": " + e.Message); }
            DestroyImmediate(go);
            strideSpeed[(prefab, clipBase)] = result;
            StrideReport += $"{(prefab != null ? prefab.name : "-")}/{clipBase}={result:0.00} ";
            return result;
        }

        /// <summary>The ground speed (m/s) at which each locomotion clip's feet do not slide (fallback guesses).</summary>
        static float NaturalSpeed(string clip)
        {
            switch (clip)
            {
                case "Walk_Loop": return 1.35f;
                case "Walk_Carry_Loop": return 1.2f;
                case "Jog_Fwd_Loop": return 3.2f;
                case "Sprint_Loop": return 6f;
                case "Crouch_Fwd_Loop": return 0.9f;
                case "Swim_Fwd_Loop": return 0.9f;
                default: return 0f;
            }
        }

        public static Vector3 TerrainNormal(World w, Vector3 pos, float r = 0.9f)
        {
            float hx = w.HeightAt(new Vec2(pos.x + r, pos.z)) - w.HeightAt(new Vec2(pos.x - r, pos.z));
            float hz = w.HeightAt(new Vec2(pos.x, pos.z + r)) - w.HeightAt(new Vec2(pos.x, pos.z - r));
            return new Vector3(-hx, 2f * r, -hz).normalized;
        }

        /// <summary>Mother id -> her youngest baby that still has to be carried.</summary>
        readonly Dictionary<int, int> carriedBy = new Dictionary<int, int>();

        /// <summary>For the visual test: babies are always put down to crawl.</summary>
        public static bool TestBabyDown;

        static bool IsHandWork(ActionKind k) => k == ActionKind.Gather || k == ActionKind.Forage || k == ActionKind.Craft || k == ActionKind.Experiment ||
            k == ActionKind.Build || k == ActionKind.Plant || k == ActionKind.Fish || k == ActionKind.Hunt || k == ActionKind.Cook || k == ActionKind.MakeFire ||
            k == ActionKind.FeedFire || k == ActionKind.Heal || k == ActionKind.Drink;

        Person mb2(Person baby) { var m = sim.Get(baby.motherId); return m != null && m.alive && bodies.ContainsKey(m.id) ? m : null; }

        static int ToneFor(Person p) => p.genes.skinTone < 0.36f ? 0 : p.genes.skinTone < 0.68f ? 1 : 2;   // inherited from the parents

        Material SkinMaterial(bool female, int tone, string variant = "")
        {
            string key = "skin" + female + tone + variant;
            if (skinMats.TryGetValue(key, out var m)) return m;
            string look = "";
            int hash = variant.IndexOf('#');
            if (hash >= 0) { look = variant.Substring(hash + 1); variant = variant.Substring(0, hash); }
            m = new Material(Shader.Find("Evolution/Skin") ?? Shader.Find("Standard")) { name = key };
            string toneName = tone == 0 ? "Light" : tone == 1 ? "Medium" : "Dark";
            bool baby = variant == "Baby";
            var tex = ArtLibrary.Tex($"Art/HumanTex/{(female ? "Female" : "Male")}_{toneName}{(variant.Length > 0 && !baby ? "_" + variant : "")}")
                      ?? ArtLibrary.Tex($"Art/HumanTex/{(female ? "Female" : "Male")}_{toneName}");
            if (tex != null) m.mainTexture = tex;
            if (variant.StartsWith("Aged")) m.SetFloat("_Glossiness", 0.22f);
            var nor = ArtLibrary.Tex($"Art/HumanTex/{(female ? "Female" : "Male")}_Normal");
            if (nor != null && !baby) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            if (!variant.StartsWith("Aged")) m.SetFloat("_Glossiness", baby ? 0.24f : 0.32f);
            if (baby) m.color = new Color(1.04f, 0.95f, 0.94f);        // a little rosier
            if (look.Length > 0) SkinWeatherTint(m, look);
            skinMats[key] = m;
            return m;
        }

        static readonly Dictionary<string, Material> eyeMats = new Dictionary<string, Material>();
        /// <summary>Eye colour from the genes: dark brown, brown, hazel, green, grey or blue.</summary>
        static string EyeName(Person p)
        {
            float e = p.genes.eyeColor;
            return e < 0.35f ? "Dark" : e < 0.55f ? "Brown" : e < 0.68f ? "Hazel" : e < 0.8f ? "Green" : e < 0.9f ? "Grey" : "Blue";
        }
        static Material EyeMaterial(string colour = "Brown")
        {
            if (eyeMats.TryGetValue(colour, out var em)) return em;
            em = new Material(Shader.Find("Standard")) { name = "Eyes" + colour };
            var t = ArtLibrary.Tex("Art/HumanTex/Eye_" + colour) ?? ArtLibrary.Tex("Art/HumanTex/Eye_Brown");
            if (t != null) em.mainTexture = t;
            em.SetFloat("_Glossiness", 0.9f);
            em.color = new Color(0.9f, 0.88f, 0.86f);      // the whites are never pure white, and stark white reads as a cartoon
            eyeMats[colour] = em;
            return em;
        }

        /// <summary>Which skin the person shows: wrinkles and age spots when old, healed scars, and body paint once
        /// the tribe paints (most adults; elders who know the myths wear white clay).</summary>
        /// <summary>The body model: a woman's from eleven; babies and young girls use the flat-chested one.</summary>
        static bool BuiltFemale(Person p) => p.sex == Sex.Female && p.AgeYears >= 11f;
        /// <summary>Under eleven, a real child's body (MakeHuman, see BabyBody) instead of the adult one scaled down:
        /// a baby's to three, then a small child's, a six-year-old's and a nine-year-old's.</summary>
        static string ChildKind(Person p) => p.AgeYears < 3f ? "Baby" : p.AgeYears < 4.5f ? "Child3" : p.AgeYears < 7.5f ? "Child6" : p.AgeYears < 11f ? "Child9" : null;
        static bool BuiltBaby(Person p) => ChildKind(p) != null;

        static readonly Dictionary<int, Material> babySkins = new Dictionary<int, Material>();
        static Material babyEyes;
        Material BabySkin(int tone)
        {
            if (babySkins.TryGetValue(tone, out var m)) return m;
            m = new Material(Shader.Find("Standard")) { name = "BabySkin" + tone };
            // the same tones as the grown-ups' skin textures (a plain colour came out chalk-white when it was paler)
            m.color = tone == 0 ? new Color(0.8f, 0.6f, 0.5f) : tone == 1 ? new Color(0.68f, 0.48f, 0.34f) : new Color(0.38f, 0.25f, 0.18f);
            m.SetFloat("_Glossiness", 0.28f);
            babySkins[tone] = m;
            return m;
        }

        /// <summary>Swaps the adult mesh for the child's, moves the bones to the child's joints, hides everything grown-up,
        /// and dresses the body in shells cut from its own skin: hair, a tunic and a loincloth.</summary>
        void UseBabyBody(Person p, Body b)
        {
            string kind = ChildKind(p);
            SkinnedMeshRenderer body = null;
            foreach (var smr in b.skin) if (smr != null && smr.sharedMesh != null && (body == null || smr.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = smr;
            BabyBody.Fit fit = null;
            try { fit = BabyBody.For(body, p.sex == Sex.Female, kind); } catch (System.Exception e) { Debug.LogWarning("baby body: " + e.Message); }
            if (fit == null) return;
            foreach (var smr in b.rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (smr != body) smr.gameObject.SetActive(false);
            foreach (var hx in b.hairExtras) if (hx != null) hx.gameObject.SetActive(false);
            body.sharedMesh = fit.mesh;
            babyEyes ??= WorldView.LitVertexMaterial;
            body.sharedMaterials = new[] { BabySkin(b.tone) };
            body.updateWhenOffscreen = false;
            b.eyes.Clear(); b.hairStyles.Clear(); b.hair = null; b.beard = null; b.eyebrows = null; b.clothes = null; b.mouth = null; b.browShapes = false;
            b.skin.Clear();
            b.babyBody = true; b.childKind = kind;
            if (fit.mouth) { b.mouth = body; b.mouthShape = 0; }
            SkinnedMeshRenderer Shell(Mesh m, Material mat, string name)
            {
                if (m == null) return null;
                var go = new GameObject(name);
                go.transform.SetParent(body.transform.parent, false);
                go.transform.localPosition = body.transform.localPosition; go.transform.localRotation = body.transform.localRotation; go.transform.localScale = body.transform.localScale;
                var s = go.AddComponent<SkinnedMeshRenderer>();
                s.bones = body.bones; s.rootBone = body.rootBone; s.sharedMesh = m; s.sharedMaterial = mat; s.updateWhenOffscreen = false;
                s.localBounds = body.localBounds;
                return s;
            }
            b.childEyes = Shell(fit.eyes, babyEyes, "ChildEyes");
            b.eyebrows = Shell(fit.brows, ChildHairMaterial(), "ChildBrows");
            // girls from five often tie their hair back in a ponytail or two braids; otherwise most girls and some boys
            // wear it long down the back, the rest a short crop
            int tie = p.sex == Sex.Female && kind != "Baby" ? Mathf.Abs(p.id * 7 + 1) % 3 : 2;      // 0 ponytail, 1 braids, 2 loose
            bool longHair = kind != "Baby" && tie == 2 && (p.sex == Sex.Female ? p.id % 5 != 0 : p.id % 4 == 0);
            b.hair = Shell(longHair ? fit.longHair : fit.hair, ChildHairMaterial(), "ChildHair");
            b.hairFringe = Shell(longHair ? fit.longFringe : fit.hairFringe, ChildHairWisps(), "ChildHairWisps");
            b.clothes = Shell(fit.tunic, HideMaterial(), "ChildTunic");
            b.loincloth = Shell(fit.loincloth, HideMaterial(), "ChildLoincloth");
            b.trousers = Shell(fit.trousers, HideMaterial(), "ChildTrousers");
            if (tie < 2 && b.head != null && fit.headSp > 0f)
            {
                EnsureHairMeshes();
                float u = fit.headEye.magnitude;
                Vector3 F = fit.headFwd, U = fit.headUp, L = fit.headLeft;
                Vector3 centre = fit.headEye - F * 0.85f * u + U * 0.25f * u;
                var face = Quaternion.LookRotation(F, U);
                void Piece(Mesh m, Vector3 at, float size, Quaternion r)
                {
                    var go = new GameObject("ChildHairExtra");
                    go.transform.SetParent(b.head, false);
                    go.transform.localPosition = at; go.transform.localRotation = r; go.transform.localScale = Vector3.one * size;
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var rr = go.AddComponent<MeshRenderer>(); rr.sharedMaterial = ChildHairMaterial();
                    b.hairExtras.Add(rr);
                }
                if (tie == 0) Piece(tailMesh, centre - F * 0.9f * u + U * 0.2f * u, 2.5f * u, face * Quaternion.Euler(-12f, 0f, 0f));
                else for (int s = -1; s <= 1; s += 2) Piece(braidMesh, centre - L * s * 0.72f * u - F * 0.15f * u - U * 0.1f * u, 2.4f * u, face * Quaternion.Euler(8f, 0f, s * 6f));
            }
            b.lookKey = -1;
            b.babyBones = new List<(Transform, Vector3)>();
            foreach (var t in body.bones)
            {
                if (t == null || !fit.localPos.TryGetValue(t.name, out var lp)) continue;
                if (t.name == "pelvis") continue;
                b.babyBones.Add((t, lp));
            }
            b.pelvisK = fit.pelvisK;
        }

        static string SkinVariant(Person p)
        {
            if (p.AgeYears < 5f) return "Baby";          // soft, smooth skin: no grown-up muscle relief
            bool aged = p.AgeYears >= 52f;
            bool scar = p.scars > 0 && p.AgeYears >= 12f;
            bool paint = p.IsAdult && p.Knows(Idea.Painting) && (p.id % 5) < 3;
            if (aged && paint && p.Knows(Idea.Myths)) return "AgedPaint";
            if (aged && scar) return "AgedScar";
            if (aged) return "Aged";
            if (paint && scar) return "PaintScar";
            if (paint) return "Paint";
            if (scar) return "Scar";
            return "";
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        Body MakeBody(Person p)
        {
            bool female = BuiltFemale(p);
            var b = new Body { female = female, tone = ToneFor(p) };
            b.rig = MakeRig(female ? femalePrefab : malePrefab, transform, p.name);
            AddExtraClips(b.rig);
            var root = b.rig.root;
            root.AddComponent<PersonTag>().personId = p.id;
            var col = root.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.9f, 0); col.height = 1.9f; col.radius = 0.4f;
            if (b.rig.model != null)
            {
                // Our own opaque materials for every part: the materials inside the file are unreliable
                // (no textures, and Blender's alpha settings can make the whole body invisible).
                foreach (var smr in b.rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    string n = smr.name;
                    Material m;
                    if (n.Contains("Superhero")) { m = SkinMaterial(female, b.tone); b.skin.Add(smr); }
                    else if (n.StartsWith("Eyes")) { m = EyeMaterial(EyeName(p)); b.eyes.Add(smr); }
                    else if (n.StartsWith("Hide_Clothes")) { m = HideMaterial(); b.clothes = smr; }
                    else if (n.StartsWith("Hair_Beard")) { m = HairMaterial(); b.beard = smr; }
                    else if (n.StartsWith("Hair_")) { m = HairMaterial(); b.hairStyles.Add(smr); }
                    else if (n.StartsWith("Eyebrows")) { m = HairMaterial(); b.eyebrows = smr; }
                    else { m = SkinMaterial(female, b.tone); b.skin.Add(smr); }
                    var mats = new Material[Mathf.Max(1, smr.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = m;
                    smr.sharedMaterials = mats;
                }
                b.hairStyles.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
                // Each person keeps one hairstyle for life, picked from their id.
                if (b.hairStyles.Count > 0) b.hair = b.hairStyles[Mathf.Abs(p.id * 7 + 3) % b.hairStyles.Count];
                foreach (var hs in b.hairStyles) hs.gameObject.SetActive(hs == b.hair);
                b.handR = FindDeep(b.rig.model, "hand_r");
                b.handL = FindDeep(b.rig.model, "hand_l");
                b.lowerArmR = FindDeep(b.rig.model, "lowerarm_r");
                b.spine = FindDeep(b.rig.model, "spine_03");
                b.upperArmR = FindDeep(b.rig.model, "upperarm_r");
                b.upperArmL = FindDeep(b.rig.model, "upperarm_l");
                b.lowerArmL = FindDeep(b.rig.model, "lowerarm_l");
                b.pelvis = FindDeep(b.rig.model, "pelvis");
                b.neck = FindDeep(b.rig.model, "neck_01");
                b.thighL = FindDeep(b.rig.model, "thigh_l"); b.calfL = FindDeep(b.rig.model, "calf_l"); b.footL = FindDeep(b.rig.model, "foot_l");
                b.thighR = FindDeep(b.rig.model, "thigh_r"); b.calfR = FindDeep(b.rig.model, "calf_r"); b.footR = FindDeep(b.rig.model, "foot_r");
                // Real height from the skeleton (renderer bounds are in the file's centimetres): the head bone sits
                // about 12 cm below the top of the head.
                var headBone = FindDeep(b.rig.model, "Head");
                if (headBone != null)
                {
                    float h = headBone.position.y - b.rig.model.position.y + 0.12f;
                    if (h > 0.5f && h < 5f) humanBaseHeight = h;
                }
                b.head = FindDeep(b.rig.model, "Head");
                if (b.head != null) b.headRest = b.head.localScale;
                if (b.head != null)
                {
                    try { BuildHairExtras(p, b); } catch (System.Exception e) { Debug.LogWarning("hair extras: " + e.Message); }
                    try { BuildBrowShapes(b); } catch (System.Exception e) { Debug.LogWarning("brow shapes: " + e.Message); }
                    try { BuildMouthShapes(b); } catch (System.Exception e) { Debug.LogWarning("mouth shapes: " + e.Message); }
                }
                // not every man grows a full beard
                if (!female && b.beard != null && Mathf.Abs(p.id * 31 + 7) % 5 == 0) b.noBeard = true;
                if (BuiltBaby(p)) UseBabyBody(p, b);
            }
            return b;
        }

        // ------------------------------------------------------------ hair and faces

        static Mesh bunMesh, tailMesh, braidMesh;

        /// <summary>A rounded lump of hair (bun or topknot) and a tapering hanging lock (ponytail, braid), built once.</summary>
        static void EnsureHairMeshes()
        {
            if (bunMesh != null) return;
            bunMesh = Lump(1f, 0.8f, 0.9f, 9, 7);
            tailMesh = Lock(1f, 0.38f, 0.12f, 10, 7, false);
            braidMesh = Lock(1f, 0.2f, 0.12f, 14, 6, true);
        }

        static Mesh Lump(float rx, float ry, float rz, int seg, int rings)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float th = j / (float)rings * Mathf.PI, ph = i / (float)seg * Mathf.PI * 2f;
                    float bump = 1f + 0.08f * Mathf.Sin(ph * 5f + th * 3f);
                    v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * rx, Mathf.Cos(th) * ry, Mathf.Sin(th) * Mathf.Sin(ph) * rz) * bump * 0.5f);
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + seg + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            var m = new Mesh { name = "HairLump" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            if (Vector3.Dot(m.normals[seg + 2], v[seg + 2]) < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            var uv = new List<Vector2>(); foreach (var p in v) uv.Add(new Vector2(Mathf.Atan2(p.z, p.x) * 0.5f, p.y * 2f)); m.SetUVs(0, uv);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A lock of hair hanging down -Y from the origin, wide at the top and narrow at the end; braided ones bulge in a twist.</summary>
        static Mesh Lock(float length, float top, float end, int rings, int seg, bool braided)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int j = 0; j <= rings; j++)
            {
                float k = j / (float)rings;
                float r = Mathf.Lerp(top, end, k) * 0.5f * (braided ? 0.85f + 0.25f * Mathf.Abs(Mathf.Sin(k * rings * Mathf.PI * 0.5f)) : 1f);
                float sway = Mathf.Sin(k * 2.2f) * 0.06f * k;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f + (braided ? k * 6f : 0f);
                    v.Add(new Vector3(Mathf.Cos(a) * r, -k * length, Mathf.Sin(a) * r * 0.8f - sway));
                    uv.Add(new Vector2(i / (float)seg, k * 4f));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + seg + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh { name = braided ? "Braid" : "Ponytail" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals();
            var c = new Vector3(0, -length * 0.3f, 0);
            if (Vector3.Dot(m.normals[seg * 3], v[seg * 3] - new Vector3(0, v[seg * 3].y, 0)) < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>More hairstyles than the files have: a bun or topknot on the crown, a ponytail, or two braids, worn over the
        /// short hair of the model and following the head. Chosen once per person.</summary>
        /// <summary>Where the eyes are, from the skeleton. A skinned mesh's bounds are stale (and in the file's centimetres)
        /// for a body made off screen, which once sent hair buns flying fifty metres wide over the island.</summary>
        bool EyeEstimate(Body b, out Vector3 eye, out float u)
        {
            eye = default; u = 0f;
            if (b.head == null) return false;
            Vector3 fwd = b.rig.model.forward;
            float n = b.neck != null ? Vector3.Distance(b.neck.position, b.head.position) : 0f;
            Vector3 boundsEye = Vector3.zero; foreach (var e in b.eyes) boundsEye += e.bounds.center;
            if (b.eyes.Count > 0) boundsEye /= b.eyes.Count;
            float ub = b.eyes.Count > 0 ? Vector3.Distance(boundsEye, b.head.position) : 0f;
            if (n > 0.001f && ub > 0.4f * n && ub < 3f * n) { eye = boundsEye; u = ub; return true; }
            if (n <= 0.001f) return false;
            eye = b.head.position + Vector3.up * 0.75f * n + fwd * 0.9f * n; u = 1.2f * n;
            return true;
        }

        void BuildHairExtras(Person p, Body b)
        {
            EnsureHairMeshes();
            int pick = Mathf.Abs(p.id * 2654435 + 11) % 7;       // 0-2 nothing extra, 3 bun, 4 topknot, 5 ponytail, 6 braids
            if (pick < 3) return;
            if (!EyeEstimate(b, out var eye, out float u) || u < 0.001f) return;
            Vector3 fwd = b.rig.model.forward, up = Vector3.up, right = b.rig.model.right;
            Vector3 centre = eye - fwd * 0.85f * u + up * 0.25f * u;
            var mat = HairMaterial();
            GameObject Piece(Mesh m, Vector3 at, Vector3 size, Quaternion rot)
            {
                var go = new GameObject("HairExtra");
                go.transform.SetPositionAndRotation(at, rot);
                go.transform.localScale = size;
                go.transform.SetParent(b.head, true);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                b.hairExtras.Add(r);
                return go;
            }
            var face = Quaternion.LookRotation(fwd, up);
            switch (pick)
            {
                case 3: Piece(bunMesh, centre - fwd * 0.75f * u + up * 0.35f * u, Vector3.one * 0.75f * u, face); break;          // bun at the back
                case 4: Piece(bunMesh, centre + up * 0.95f * u - fwd * 0.2f * u, new Vector3(0.6f, 0.75f, 0.6f) * u, face); break;   // topknot
                case 5: Piece(tailMesh, centre - fwd * 0.95f * u + up * 0.2f * u, Vector3.one * (p.sex == Sex.Female ? 3.2f : 2.2f) * u, face * Quaternion.Euler(-12f, 0, 0)); break;
                case 6:
                    for (int s = -1; s <= 1; s += 2)
                        Piece(braidMesh, centre + right * s * 0.75f * u - fwd * 0.2f * u - up * 0.1f * u, Vector3.one * 3.0f * u, face * Quaternion.Euler(8f, 0, s * 6f));
                    break;
            }
            b.hairPick = pick;
        }

        /// <summary>Gives each person's eyebrows three shapes (raised, sad, angry) so feelings show on the face.</summary>
        void BuildBrowShapes(Body b)
        {
            if (b.eyebrows is not SkinnedMeshRenderer brows || brows.sharedMesh == null || brows.bones == null || brows.bones.Length == 0) return;
            var src = brows.sharedMesh;
            if (src.blendShapeCount > 0 || !src.isReadable) return;
            var m = Instantiate(src); m.name = src.name + "_face";
            var verts = m.vertices;
            if (verts.Length == 0 || verts.Length != m.vertexCount) return;
            var bw = m.boneWeights; var bind = m.bindposes;
            // world up and right at bind time, carried into mesh space through the bone that holds the brows
            int bone = bw.Length > 0 ? bw[0].boneIndex0 : 0;
            if (bone >= brows.bones.Length || brows.bones[bone] == null) return;
            var toMesh = bind[bone].inverse * brows.bones[bone].worldToLocalMatrix;
            Vector3 mUp = toMesh.MultiplyVector(Vector3.up * 0.0045f);              // 4.5 mm
            Vector3 mRight = toMesh.MultiplyVector(b.rig.model.right).normalized;
            float cx = 0f; foreach (var v in verts) cx += Vector3.Dot(v, mRight); cx /= Mathf.Max(1, verts.Length);
            float span = 0.0001f; foreach (var v in verts) span = Mathf.Max(span, Mathf.Abs(Vector3.Dot(v, mRight) - cx));
            var raise = new Vector3[verts.Length]; var sad = new Vector3[verts.Length]; var angry = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                float inner = 1f - Mathf.Clamp01(Mathf.Abs(Vector3.Dot(verts[i], mRight) - cx) / span);     // 1 at the nose, 0 at the temples
                raise[i] = mUp * 1f;
                sad[i] = mUp * (inner * 1.1f - (1f - inner) * 0.3f);
                angry[i] = mUp * (-inner * 1.2f + (1f - inner) * 0.25f);
            }
            m.AddBlendShapeFrame("raise", 100f, raise, null, null);
            m.AddBlendShapeFrame("sad", 100f, sad, null, null);
            m.AddBlendShapeFrame("angry", 100f, angry, null, null);
            brows.sharedMesh = m;
            b.browShapes = true;
        }

        // ---- round twenty-six: faces for the people in the scenes (passers-by bodies)
        static readonly Dictionary<Mesh, Mesh> extraBrows = new Dictionary<Mesh, Mesh>();
        public static int FacesGiven;
        /// <summary>Gives a scene person (a passer-by body) the same mouth shapes as the simulated people (shared per body
        /// model) and brows that can lift, tilt and knit. False when no simulated body of that model has been built yet.</summary>
        public bool GiveFace(GameObject extra, out SkinnedMeshRenderer mouth, out int shape0, out SkinnedMeshRenderer brows)
        {
            mouth = null; shape0 = -1; brows = null;
            if (extra == null) return false;
            foreach (var smr in extra.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var src = smr.sharedMesh; if (src == null) continue;
                if (smr.name.StartsWith("Eyebrows"))
                {
                    if (!extraBrows.TryGetValue(src, out var bm))
                    {
                        bm = null;
                        try { bm = BrowMesh(smr, extra.transform.right); } catch (System.Exception) { }
                        extraBrows[src] = bm;
                    }
                    if (bm != null) { smr.sharedMesh = bm; brows = smr; }
                    continue;
                }
                if (mouthMeshes.TryGetValue(src, out var mm) && (mouth == null || src.vertexCount > mouth.sharedMesh.vertexCount)) { smr.sharedMesh = mm; mouth = smr; shape0 = mouthShape0[src]; }
                else if (mouthShape0.TryGetValue(src, out _) == false && MouthFor(src, out var done, out int first)) { smr.sharedMesh = done; mouth = smr; shape0 = first; }
            }
            if (mouth != null || brows != null) FacesGiven++;
            return mouth != null;
        }
        /// <summary>A source mesh already swapped for its mouth mesh (the body was made after the swap).</summary>
        static bool MouthFor(Mesh m, out Mesh done, out int first)
        {
            done = null; first = -1;
            foreach (var kv in mouthMeshes) if (kv.Value == m) { done = m; first = mouthShape0[kv.Key]; return true; }
            return false;
        }
        /// <summary>The brow shapes (raise, sad, angry) for a brows mesh, in its own mesh space.</summary>
        static Mesh BrowMesh(SkinnedMeshRenderer brows, Vector3 modelRight)
        {
            var src = brows.sharedMesh;
            if (src == null || src.blendShapeCount > 0 || !src.isReadable || brows.bones == null || brows.bones.Length == 0) return null;
            var m = Instantiate(src); m.name = src.name + "_face";
            var verts = m.vertices; if (verts.Length == 0 || verts.Length != m.vertexCount) return null;
            var bw = m.boneWeights; var bind = m.bindposes;
            int bone = bw.Length > 0 ? bw[0].boneIndex0 : 0;
            if (bone >= brows.bones.Length || brows.bones[bone] == null) return null;
            var toMesh = bind[bone].inverse * brows.bones[bone].worldToLocalMatrix;
            Vector3 mUp = toMesh.MultiplyVector(Vector3.up * 0.0045f);
            Vector3 mRight = toMesh.MultiplyVector(modelRight).normalized;
            float cx = 0f; foreach (var v in verts) cx += Vector3.Dot(v, mRight); cx /= Mathf.Max(1, verts.Length);
            float span = 0.0001f; foreach (var v in verts) span = Mathf.Max(span, Mathf.Abs(Vector3.Dot(v, mRight) - cx));
            var raise = new Vector3[verts.Length]; var sad = new Vector3[verts.Length]; var angry = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                float inner = 1f - Mathf.Clamp01(Mathf.Abs(Vector3.Dot(verts[i], mRight) - cx) / span);
                raise[i] = mUp; sad[i] = mUp * (inner * 1.1f - (1f - inner) * 0.3f); angry[i] = mUp * (-inner * 1.2f + (1f - inner) * 0.25f);
            }
            m.AddBlendShapeFrame("raise", 100f, raise, null, null);
            m.AddBlendShapeFrame("sad", 100f, sad, null, null);
            m.AddBlendShapeFrame("angry", 100f, angry, null, null);
            return m;
        }

        // ---- the mouth: shapes added once per body model (male, female) to the head of the body mesh

        static readonly Dictionary<Mesh, Mesh> mouthMeshes = new Dictionary<Mesh, Mesh>();
        static readonly Dictionary<Mesh, int> mouthShape0 = new Dictionary<Mesh, int>();

        /// <summary>For the visual test: the person talks (mouth moving) and smiles for a few seconds.</summary>
        public void TestTalk(Person p) { if (bodies.TryGetValue(p.id, out var b)) b.speakUntil = Time.time + 5f; p.joy = 0.8f; }

        void HeardSpeech(Person p, string word)
        {
            if (bodies.TryGetValue(p.id, out var b)) b.speakUntil = Time.time + 0.35f + (string.IsNullOrEmpty(word) ? 0.3f : word.Length * 0.09f);
        }

        /// <summary>Gives the face a jaw that opens, and lip corners that lift in a smile or pull down in sorrow. Built from the
        /// head's own vertices around the mouth (found from the eyes), so it fits the model.</summary>
        void BuildMouthShapes(Body b)
        {
            SkinnedMeshRenderer body = null;
            foreach (var smr in b.skin) if (smr != null && smr.sharedMesh != null && (body == null || smr.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = smr;
            if (body == null || b.eyes.Count == 0) return;
            var src = body.sharedMesh;
            if (mouthMeshes.TryGetValue(src, out var done)) { body.sharedMesh = done; b.mouth = body; b.mouthShape = mouthShape0[src]; return; }
            if (!src.isReadable) return;
            int hi = -1;
            for (int i = 0; i < body.bones.Length; i++) if (body.bones[i] == b.head) { hi = i; break; }
            if (hi < 0) return;
            var verts = src.vertices; var bw = src.boneWeights; var bind = src.bindposes;
            if (verts.Length != src.vertexCount || bw.Length != verts.Length) return;
            var toWorld = b.head.localToWorldMatrix * bind[hi];
            var toMesh = toWorld.inverse;
            if (!EyeEstimate(b, out var eye, out float u)) return;
            Vector3 fwd = b.rig.model.forward, up = Vector3.up, right = b.rig.model.right;
            // the lips: the most forward head vertices a little below the eyes, near the middle
            Vector3 lips = eye - up * 0.62f * u; float bestF = float.MinValue;
            var wpos = new Vector3[verts.Length]; var onHead = new bool[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                if (bw[i].boneIndex0 != hi || bw[i].weight0 < 0.5f) continue;
                onHead[i] = true;
                var w = toWorld.MultiplyPoint3x4(verts[i]); wpos[i] = w;
                Vector3 d = w - eye;
                float dy = Vector3.Dot(d, up), dx = Vector3.Dot(d, right), df = Vector3.Dot(d, fwd);
                if (dy < -0.45f * u && dy > -0.85f * u && Mathf.Abs(dx) < 0.12f * u && df > bestF) { bestF = df; lips = w; }
            }
            if (bestF == float.MinValue) return;
            var open = new Vector3[verts.Length]; var smile = new Vector3[verts.Length]; var frown = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                if (!onHead[i]) continue;
                Vector3 d = wpos[i] - lips;
                float dy = Vector3.Dot(d, up), dx = Vector3.Dot(d, right), df = Vector3.Dot(d, fwd);
                if (df < -0.55f * u) continue;                                   // only the front of the face
                float lateral = Mathf.Abs(dx);
                // jaw: the lower lip and the chin drop, most at the middle front
                if (dy < -0.01f * u && dy > -0.75f * u && lateral < 0.45f * u)
                {
                    float k = Mathf.Clamp01(1f - lateral / (0.45f * u)) * Mathf.Clamp01((dy + 0.75f * u) / (0.35f * u));
                    open[i] = toMesh.MultiplyVector(-up * 0.09f * u * k + fwd * -0.01f * u * k);
                }
                // corners of the mouth
                float corner = Mathf.Clamp01(1f - Mathf.Abs(lateral - 0.25f * u) / (0.14f * u)) * Mathf.Clamp01(1f - Mathf.Abs(dy) / (0.16f * u));
                if (corner > 0f)
                {
                    smile[i] = toMesh.MultiplyVector((up * 0.05f + right * Mathf.Sign(dx) * 0.025f - fwd * 0.02f) * u * corner);
                    frown[i] = toMesh.MultiplyVector((-up * 0.045f) * u * corner);
                }
            }
            var m = Instantiate(src); m.name = src.name + "_mouth";
            int first = m.blendShapeCount;
            m.AddBlendShapeFrame("open", 100f, open, null, null);
            m.AddBlendShapeFrame("smile", 100f, smile, null, null);
            m.AddBlendShapeFrame("frown", 100f, frown, null, null);
            mouthMeshes[src] = m; mouthShape0[src] = first;
            // every body of this model shares the new mesh
            foreach (var kv in bodies) foreach (var smr in kv.Value.skin) if (smr != null && smr.sharedMesh == src) { smr.sharedMesh = m; kv.Value.mouth = smr; kv.Value.mouthShape = first; }
            body.sharedMesh = m; b.mouth = body; b.mouthShape = first;
        }

        ParticleSystem breath;
        /// <summary>On cold days each breath shows: a small white cloud from the mouth that drifts and fades, quicker and
        /// bigger when running.</summary>
        void EnsureBreath()
        {
            if (breath != null) return;
            {
                breath = new GameObject("Breath").AddComponent<ParticleSystem>();
                breath.transform.SetParent(transform);
                var m = breath.main; m.startLifetime = 1.3f; m.startSpeed = 0f; m.startSize = 0.07f; m.gravityModifier = -0.02f;
                m.startColor = new Color(0.95f, 0.96f, 1f, 0.22f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600;
                var e = breath.emission; e.enabled = false;
                var sz = breath.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 4f));
                var col = breath.colorOverLifetime; col.enabled = true;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                breath.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            }
        }

        void Breath(int id, Body b, float t)
        {
            if (b.head == null || b.rig.current == null) return;
            var hp = b.head.position;
            if (world.TemperatureAt(new Vec2(hp.x, hp.z)) > 4f) return;
            bool hard = b.rig.current == "Sprint_Loop" || b.rig.current == "Jog_Fwd_Loop" || b.rig.current == "TreeChopping_Loop";
            float period = hard ? 1.4f : b.rig.current == "LayToIdle" ? 4.8f : 3.4f;
            float ph = (t + id * 0.913f) % period;
            if (ph > Time.deltaTime * 1.01f) return;       // once per breath
            EnsureBreath();
            Vector3 fwd = b.head.forward;
            Vector3 face = b.rig.facing * Vector3.forward;
            if (Vector3.Dot(fwd, face) < 0.3f) fwd = face;          // bones of this rig may point elsewhere: use the body's facing
            Vector3 mouth = hp + face * 0.11f * b.rig.scale - Vector3.up * 0.05f * b.rig.scale;
            int n = hard ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams { position = mouth, velocity = face * (hard ? 0.7f : 0.45f) + Vector3.up * 0.05f + Random.insideUnitSphere * 0.08f, applyShapeToPosition = false };
                breath.Emit(ep, 1);
            }
        }

        ParticleSystem tearDrops;
        /// <summary>Tears: a few bright drops falling from the eyes of someone deep in grief, seen close up.</summary>
        void Tears(Body b, float t)
        {
            if (b.grief < 0.65f || b.eyes.Count == 0 || b.rig.current == "LayToIdle") return;
            if (tearDrops == null)
            {
                tearDrops = new GameObject("Tears").AddComponent<ParticleSystem>();
                tearDrops.transform.SetParent(transform);
                var m = tearDrops.main; m.startLifetime = 0.9f; m.startSpeed = 0.02f; m.startSize = 0.012f; m.gravityModifier = 0.12f;
                m.startColor = new Color(0.85f, 0.9f, 1f, 0.9f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 200;
                var e = tearDrops.emission; e.enabled = false;
                tearDrops.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.SmokeParticleMaterial;
            }
            if (t < b.nextTear) return;
            b.nextTear = t + 0.6f + Mathf.Abs(Mathf.Sin(t * 3.7f)) * 0.8f;
            var e0 = b.eyes[Mathf.Abs((int)(t * 10f)) % b.eyes.Count];
            var ep = new ParticleSystem.EmitParams { position = e0.bounds.center - Vector3.up * 0.012f * b.rig.scale + b.rig.model.forward * 0.012f * b.rig.scale, applyShapeToPosition = false };
            tearDrops.Emit(ep, 1);
        }

        /// <summary>Feelings on the face: brows lift with joy and surprise, knit with anger and pain, tilt up inside with grief;
        /// eyes blink every few seconds and stay shut in sleep.</summary>
        /// <summary>A small child crying: hungry, cold, hurt or sick, and awake. Babies cry in bouts, with quiet spells between.</summary>
        public static bool TestCry;
        public static bool Crying(Simulation s, Person p, float t)
        {
            if (!p.alive || p.AgeYears >= 4f || s.IsAsleep(p)) return false;
            float need = Mathf.Max(Mathf.Max((p.hunger - 0.55f) * 2.2f, (p.cold - 0.45f) * 2f), Mathf.Max((p.pain - 0.3f) * 2f, (p.sickness - 0.35f) * 1.6f));
            if (need <= 0f) return false;
            if (TestCry) return true;
            return Mathf.Sin(t * 0.37f + p.id * 1.7f) + Mathf.Sin(t * 0.11f + p.id) * 0.5f > 1.2f - need * 1.6f;
        }
        /// <summary>A small child laughing: happy, awake and not in need, now and then.</summary>
        public static bool Giggling(Simulation s, Person p, float t)
        {
            if (!p.alive || p.AgeYears >= 6f || p.AgeYears < 0.3f || s.IsAsleep(p) || Crying(s, p, t)) return false;
            return p.joy > 0.3f || (p.mood > 0.7f && Mathf.Sin(t * 0.23f + p.id * 2.3f) > 0.85f);
        }

        /// <summary>For the visual test: 1 joy (a wedding), 2 grief (a funeral), 3 awe (something new shown).</summary>
        public static int TestExpression;
        /// <summary>What the moment asks of the face: a wedding, a crowning, a feast, a family come home (cheer); standing at
        /// a grave (mourning); watching something never seen before, the sky or a find (wonder).</summary>
        static void Moment(Person p, out float cheer, out float mourn, out float wonder)
        {
            cheer = mourn = wonder = 0f;
            if (TestExpression == 1) { cheer = 1f; return; } if (TestExpression == 2) { mourn = 1f; return; } if (TestExpression == 3) { wonder = 1f; return; }
            var a = p.action; if (a == null) return;
            string r = a.reason ?? "";
            if (a.kind == ActionKind.Bury) mourn = 1f;
            else if (r.Contains("wedding") || r.Contains("married") || r.StartsWith("Today, before everyone") || r.Contains("Long live") || r.Contains("whole family") || r.Contains("happy") || r.Contains("champion") || r.Contains("olive crown") || r.Contains("gold medal")) cheer = 1f;
            else if (r.Contains("found something new") || r.StartsWith("Look, all of you") || r.Contains("star with") || r.Contains("Look up") || r.Contains("the sky")) wonder = 1f;
        }

        void UpdateFace(Person p, Body b, float t)
        {
            if (b.browShapes && b.eyebrows is SkinnedMeshRenderer brows)
            {
                Moment(p, out float mCheer, out float mMourn, out float mWonder);
                float joy = TestExpression != 0 ? Mathf.Clamp01(mCheer * 0.7f + mWonder) : Mathf.Clamp01(p.joy * 1.4f + (p.fear > 0.5f ? 0.6f : 0f) + mCheer * 0.4f + mWonder * 0.9f);
                float sad = TestExpression != 0 ? mMourn : Mathf.Clamp01(p.grief * 1.3f + p.loneliness * 0.3f + mMourn * 0.9f);
                float ang = Mathf.Clamp01(p.anger * 1.3f + p.pain * 0.8f);
                b.brow = Vector3.Lerp(b.brow, new Vector3(joy, sad, ang), TestExpression != 0 ? 1f : Mathf.Clamp01(Time.deltaTime * 3f));
                brows.SetBlendShapeWeight(0, b.brow.x * 100f);
                brows.SetBlendShapeWeight(1, b.brow.y * 100f);
                brows.SetBlendShapeWeight(2, b.brow.z * 100f);
            }
            // the mouth: talking moves the jaw; joy smiles; grief, pain and anger pull the corners down
            if (b.mouth != null && b.mouthShape >= 0 && b.mouth.sharedMesh != null && b.mouth.sharedMesh.blendShapeCount >= b.mouthShape + 3)
            {
                float talk = t < b.speakUntil ? Mathf.Abs(Mathf.Sin(t * 15f + p.id)) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 5.3f))) : 0f;
                bool crying = Crying(sim, p, t), giggling = !crying && Giggling(sim, p, t);
                // a crying child's mouth stays wide open, catching breath now and then; laughter comes in little bursts
                if (crying) talk = Mathf.Max(talk, 0.75f + 0.25f * Mathf.Sin(t * 2.2f + p.id) - (Mathf.Sin(t * 0.9f + p.id) > 0.8f ? 0.6f : 0f));
                else if (giggling) talk = Mathf.Max(talk, 0.4f * Mathf.Abs(Mathf.Sin(t * 11f + p.id)));
                // a yawn when tired: the jaw opens wide and slowly, for a couple of seconds
                bool awake = b.rig.current != "LayToIdle";
                if (awake && p.fatigue > 0.7f && !crying && t > b.nextYawn) { b.yawnAt = t; b.nextYawn = t + 14f + Mathf.Abs(Mathf.Sin(t * 1.3f + p.id)) * 25f; }
                float ya = t - b.yawnAt;
                if (b.yawnAt > 0f && ya < 2.6f) talk = Mathf.Max(talk, Mathf.Sin(Mathf.PI * ya / 2.6f) * 1.1f);
                // round ten: the big moments show on the face. Awe (mouth a little open, brows up), a gasp of fear
                Moment(p, out float mc, out float mm, out float mw);
                talk = Mathf.Max(talk, mw * 0.32f + Mathf.Clamp01((p.fear - 0.55f) * 2f) * 0.35f);
                b.jaw = Mathf.Lerp(b.jaw, talk, Mathf.Clamp01(Time.deltaTime * (crying || ya < 2.6f ? 6f : 18f)));
                // contentment shows as a faint smile; a happy child beams
                float smile = Mathf.Clamp01(p.joy * 1.3f + Mathf.Max(0f, p.mood - 0.7f) * 1.2f + (giggling ? 0.8f : 0f) + (p.action.kind == ActionKind.Dance ? 0.6f : 0f) + (p.action.kind == ActionKind.Socialize ? 0.25f : 0f));
                smile = Mathf.Clamp01(smile + mc * 0.8f);
                float frown = Mathf.Clamp01(p.grief * 1.2f + p.pain * 0.8f + p.anger * 0.6f + (crying ? 1f : 0f) + Mathf.Max(0f, p.hunger - 0.75f) * 1.5f + mm * 0.7f);
                float ease = TestExpression != 0 ? 1f : Mathf.Clamp01(Time.deltaTime * 2f);
                if (TestExpression != 0) { talk = mw * 0.45f; b.jaw = talk; frown = mm; smile = mc; }
                b.smile = Mathf.Lerp(b.smile, smile * (1f - frown), ease);
                b.frown = Mathf.Lerp(b.frown, frown, ease);
                b.mouth.SetBlendShapeWeight(b.mouthShape, b.jaw * 100f);
                b.mouth.SetBlendShapeWeight(b.mouthShape + 1, b.smile * 100f);
                b.mouth.SetBlendShapeWeight(b.mouthShape + 2, b.frown * 100f);
            }
            Tears(b, t);
            if (b.childEyes != null)
            {
                // a child's eyes close in sleep, in a blink, and squeeze shut in the worst of a cry
                bool sleepy0 = p.fatigue > 0.75f;
                if (t > b.nextBlink) { b.blinkUntil = t + (sleepy0 ? 0.45f : 0.12f); b.nextBlink = t + (sleepy0 ? 1.2f : 2.5f) + Mathf.Abs(Mathf.Sin(t * 7.3f + p.id)) * (sleepy0 ? 2f : 4f); }
                bool shut0 = b.rig.current == "LayToIdle" || sim.IsAsleep(p) || t < b.blinkUntil || (Crying(sim, p, t) && Mathf.Sin(t * 1.7f + p.id) > 0.1f);
                if (shut0 != b.childShut) { b.childShut = shut0; b.childEyes.sharedMaterial = shut0 ? BabySkin(b.tone) : babyEyes; }
                return;
            }
            // blinking: the eye takes the colour of the lid for a moment
            if (b.eyes.Count == 0 || b.rig.fades != null) return;
            bool asleep = b.rig.current == "LayToIdle";
            bool sleepy = p.fatigue > 0.75f;      // worn out: slow, heavy blinks, more often
            if (t > b.nextBlink) { b.blinkUntil = t + (sleepy ? 0.45f : 0.12f); b.nextBlink = t + (sleepy ? 1.2f : 2.5f) + Mathf.Abs(Mathf.Sin(t * 7.3f + p.id)) * (sleepy ? 2f : 4f); }
            bool shut = asleep || t < b.blinkUntil;
            if (shut == b.eyesShut) return;
            b.eyesShut = shut;
            mpb.Clear();
            if (shut) mpb.SetColor(ColorId, LidColour[b.tone] * 0.35f);       // the eye texture is mostly white: dark-tint it to skin
            foreach (var e in b.eyes) if (e != null) e.SetPropertyBlock(mpb);
        }
        static readonly Color[] LidColour = { new Color(2.4f, 1.85f, 1.6f), new Color(2.0f, 1.45f, 1.1f), new Color(1.1f, 0.75f, 0.55f) };

        readonly List<Body> nearBodies = new List<Body>();
        /// <summary>Two people never stand inside each other: bodies closer than ~0.65 m are eased apart.</summary>
        void SeparateBodies(float dt)
        {
            nearBodies.Clear();
            foreach (var b in bodies.Values) if (b.rig.root.activeSelf && !b.carried && b.rig.current != "LayToIdle" && b.rig.alpha > 0.5f) nearBodies.Add(b);
            foreach (var a in nearBodies)
            {
                Vector3 push = Vector3.zero;
                Vector3 pa = a.rig.root.transform.position - a.rig.sepOff;
                foreach (var o in nearBodies)
                {
                    if (o == a) continue;
                    Vector3 d = pa - (o.rig.root.transform.position - o.rig.sepOff); d.y = 0;
                    float m = d.magnitude, min = 0.32f * (a.rig.scale + o.rig.scale) * 1.1f;
                    if (m >= min) continue;
                    if (m < 1e-3f) d = Quaternion.Euler(0, (a.GetHashCode() % 360), 0) * Vector3.forward * 0.01f;
                    push += d.normalized * (min - m) * 0.5f;
                }
                a.rig.sepOff = Vector3.Lerp(a.rig.sepOff, push, Mathf.Clamp01(dt * 4f));
            }
        }

        // ------------------------------------------------------------ thrown spears (real ballistics)

        class Projectile { public GameObject go; public Vector3 pos, vel; public float landedAt = -1f; }
        readonly List<Projectile> projectiles = new List<Projectile>();

        /// <summary>
        /// A spear thrown at an animal flies on a real ballistic arc (gravity 9.81 m/s², about 15 m/s release speed),
        /// turns to follow its path, and sticks in the ground where it lands.
        /// </summary>
        void ThrowSpear(Vector3 from, Vector3 target)
        {
            const float g = 9.81f;
            Vector3 d = target - from; Vector3 flat = new Vector3(d.x, 0, d.z);
            float dist = flat.magnitude;
            if (dist < 1f) return;
            float t = Mathf.Clamp(dist / 15f, 0.25f, 2.5f);         // time of flight
            Vector3 v = flat / t; v.y = (d.y + 0.5f * g * t * t) / t;
            var go = new GameObject("Thrown spear");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToolMeshes.Spear();
            go.AddComponent<MeshRenderer>().sharedMaterial = WorldView.LitVertexMaterial;
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(v);
            projectiles.Add(new Projectile { go = go, pos = from, vel = v });
        }

        void UpdateProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var pr = projectiles[i];
                if (pr.landedAt >= 0f) { if (Time.time - pr.landedAt > 12f) { Destroy(pr.go); projectiles.RemoveAt(i); } continue; }
                float step = Mathf.Min(dt, 0.05f);
                for (float tt = 0; tt < dt; tt += step)
                {
                    pr.vel += new Vector3(0f, -9.81f, 0f) * step;   // gravity
                    pr.pos += pr.vel * step;
                    float ground = world.HeightAt(new Vec2(pr.pos.x, pr.pos.z));
                    // the tip is 2.25 m ahead of the pivot along the shaft
                    Vector3 tip = pr.pos + pr.vel.normalized * 2.25f;
                    if (tip.y <= world.HeightAt(new Vec2(tip.x, tip.z)) || pr.pos.y < ground)
                    {
                        pr.pos += pr.vel.normalized * 0.25f;     // the point digs in a little
                        pr.landedAt = Time.time;
                        break;
                    }
                }
                pr.go.transform.SetPositionAndRotation(pr.pos, Quaternion.LookRotation(pr.vel.sqrMagnitude > 0.01f ? pr.vel : Vector3.forward));
            }
        }

        // ------------------------------------------------------------ tool props

        GameObject Prop(Body b, string kind)
        {
            if (b.props.TryGetValue(kind, out var go)) return go;
            go = new GameObject(kind);
            go.transform.SetParent(b.rig.root.transform, false);
            Mesh mesh = null;
            switch (kind)
            {
                case "spear": mesh = ToolMeshes.Spear(); break;
                case "axe": mesh = ToolMeshes.Axe(); break;
                case "flake": mesh = ToolMeshes.Flake(); break;
                case "hammer": mesh = ToolMeshes.Hammerstone(); break;
                case "torch": mesh = ToolMeshes.Torch(); break;
                case "pot": mesh = ToolMeshes.Pot(); break;
                case "sticks": mesh = ToolMeshes.Sticks(); break;
                case "stick": mesh = ToolMeshes.Stick(); break;
                case "log": mesh = ToolMeshes.Log(); break;
                case "waterpot": mesh = ToolMeshes.Pot(); break;
                case "cane": mesh = ToolMeshes.Cane(); break;
                case "knife": mesh = ToolMeshes.CopperKnife(); break;
                case "food": mesh = ToolMeshes.FoodBundle(); break;
                case "fish":
                    var koi = koiPrefab != null ? Instantiate(koiPrefab, go.transform, false) : null;
                    if (koi != null) { koi.transform.localScale = Vector3.one * fishScale * 0.9f; var an = koi.GetComponentInChildren<Animation>(); if (an != null) an.enabled = false; }
                    break;
            }
            if (mesh != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = WorldView.LitVertexMaterial;
            }
            if (kind == "torch")
            {
                var l = new GameObject("Flame").AddComponent<Light>();
                l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0, 0, 0.65f);
                l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 14f; l.intensity = 2f; l.shadows = LightShadows.None;
                var ps = new GameObject("Fire").AddComponent<ParticleSystem>();
                ps.transform.SetParent(go.transform, false); ps.transform.localPosition = new Vector3(0, 0, 0.6f); ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var main = ps.main; main.startLifetime = 0.4f; main.startSpeed = 0.8f; main.startSize = 0.22f; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(1f, 0.6f, 0.15f, 0.9f);
                var em = ps.emission; em.rateOverTime = 35;
                var sh = ps.shape; sh.angle = 8; sh.radius = 0.04f;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = WorldView.FireParticleMaterial;
            }
            b.props[kind] = go;
            return go;
        }

        /// <summary>Which tools are in which hand right now, from the person's action and belongings.</summary>
        void UpdateProps(Person p, Body b, string clip)
        {
            var a = p.action;
            string right = null, left = null, back = null;
            bool working = a.arrived;
            Recipe r = a.kind == ActionKind.Craft ? Simulation.RecipeFor(a.item) : null;

            if ((a.kind == ActionKind.Hunt || a.kind == ActionKind.Fish) && (p.Count(Item.Spear) > 0 || sim.TribeOf(p).Stock(Item.Spear) > 0)) right = "spear";
            else if (a.kind == ActionKind.Gather && a.item == Item.Log) right = "axe";
            else if (a.kind == ActionKind.Craft && working && r != null)
            {
                if (r.idea == Idea.Knapping) { right = "hammer"; left = "flake"; }
                else if (r.idea == Idea.Hafting) { right = "flake"; left = "stick"; }
                else if (r.idea == Idea.StoneAxe) { right = "hammer"; left = "axe"; }
                else if (r.idea == Idea.Metalwork) { right = "hammer"; left = "knife"; }
                else if (r.idea == Idea.Clothing) right = "flake";
                else if (r.idea == Idea.Cooking || r.idea == Idea.Baking || r.idea == Idea.Charcoal || r.idea == Idea.Smelting) right = "stick";   // turning the meat, feeding the kiln
            }
            else if (a.kind == ActionKind.Experiment && working) { right = "hammer"; left = "flake"; }
            else if (a.kind == ActionKind.Wander && working && a.reason != null && a.reason.StartsWith("Like "))
            {
                if (a.reason.Contains("knocks stones")) { right = "hammer"; left = "flake"; } else right = "stick";     // a pebble and a flake, or a little stick
            }
            else if (a.kind == ActionKind.Forage && working && a.node != null && a.node.kind == NodeKind.Carcass) right = "flake";   // butchering with a flint blade
            else if (a.kind == ActionKind.Wander && a.reason != null && (a.reason.StartsWith("I take the herd") || a.reason.StartsWith("Keep together"))) right = "stick";   // the herd child's staff
            else if ((a.kind == ActionKind.Cook || a.kind == ActionKind.FeedFire) && working) right = "stick";       // turning the meat, poking the embers
            else if (a.kind == ActionKind.Build && working && !sim.InTown(sim.TribeOf(p))) right = "hammer";           // a stone maul for the posts
            else if ((a.kind == ActionKind.Plant || (a.kind == ActionKind.Forage && a.node != null && a.node.kind == NodeKind.RootPatch)) && working) right = "stick";   // a digging stick
            else if (a.kind == ActionKind.MakeFire && working)
            {
                if (p.Knows(Idea.FireBySparks)) { right = "hammer"; left = "flake"; } else right = "stick";
            }
            if (p.Count(Item.Torch) > 0) left = "torch";
            if (right == null && p.Count(Item.Spear) > 0 && a.kind != ActionKind.Sleep && a.kind != ActionKind.Craft) right = "spear";
            if (p.Count(Item.Fish) > 0 && left == null) left = "fish";
            // the old lean on a stick when they walk and stand
            if (right == null && p.AgeYears >= 66 && a.kind != ActionKind.Sleep && !clip.StartsWith("Sitting") && clip != "LayToIdle") right = "cane";
            // water fetched from the stream comes home in a pot held against the hip
            if (left == null && p.Count(Item.FreshWater) > 0 && p.Count(Item.ClayPot) > 0 && a.kind != ActionKind.Drink && !working) left = "waterpot";
            string shoulder = p.Count(Item.Log) > 0 && !working && p.AgeYears >= 12 ? "log" : null;
            if (p.Count(Item.Stick) >= 6 && !working) back = "sticks";
            else if (CarriedFood(p) >= 3 && !working && left == null) left = "food";

            bool sleeping = clip == "LayToIdle";
            foreach (var kv in b.props) kv.Value.SetActive(false);
            if (sleeping) return;
            Quaternion face = b.rig.root.transform.rotation;
            if (right != null && b.handR != null) PlaceInHand(b, Prop(b, right), b.handR, right, face, clip, true);
            if (left != null && b.handL != null) PlaceInHand(b, Prop(b, left), b.handL, left, face, clip, false);
            if (shoulder != null && b.upperArmR != null && b.neck != null)
            {
                // a trunk over the right shoulder, steadied by the hand
                var go = Prop(b, shoulder); go.SetActive(true);
                float sc = b.rig.scale;
                Vector3 sh = Vector3.Lerp(b.neck.position, b.upperArmR.position, 0.75f) + Vector3.up * 0.07f * sc;
                go.transform.rotation = face * Quaternion.Euler(-12f, 8f, 0f);
                go.transform.position = sh + face * Vector3.forward * 0.15f;
                go.transform.localScale = Vector3.one;
            }
            if (back != null && b.spine != null)
            {
                var go = Prop(b, back); go.SetActive(true);
                go.transform.position = b.spine.position - face * Vector3.forward * 0.22f * b.rig.scale;
                go.transform.rotation = face * Quaternion.Euler(0, 90, 70);
                go.transform.localScale = Vector3.one;
            }
        }

        static int CarriedFood(Person p)
        {
            int n = 0;
            foreach (var kv in p.inventory) if (Items.Get(kv.Key).isFood) n += kv.Value;
            return n;
        }

        void PlaceInHand(Body b, GameObject go, Transform hand, string kind, Quaternion face, string clip, bool right)
        {
            go.SetActive(true);
            go.transform.localScale = Vector3.one;
            Vector3 forearm = b.lowerArmR != null && right ? (hand.position - b.lowerArmR.position).normalized : face * Vector3.forward;
            Quaternion rot;
            Vector3 grip = Vector3.zero;   // point of the prop held in the hand (prop space)
            switch (kind)
            {
                case "spear":
                    if (clip == "Sword_Attack") rot = face * Quaternion.Euler(38, 0, 0);                       // thrusting down into the water
                    else if (clip == "OverhandThrow") rot = Quaternion.LookRotation(forearm, face * Vector3.up);
                    else rot = face * Quaternion.Euler(-72, 8, 0);                                             // carried upright
                    grip = new Vector3(0, 0, 0.75f);
                    break;
                case "axe":
                    rot = Quaternion.LookRotation(forearm, face * Vector3.up) * Quaternion.Euler(0, 0, 90);
                    grip = new Vector3(0, 0, 0.08f);
                    break;
                case "torch":
                    rot = face * Quaternion.Euler(-60, 0, 0);
                    grip = new Vector3(0, 0, 0.12f);
                    break;
                case "stick":
                    rot = Quaternion.LookRotation(forearm, face * Vector3.up);
                    grip = new Vector3(0, 0, 0.2f);
                    break;
                case "fish":
                    rot = face * Quaternion.Euler(90, 0, 0);
                    break;
                case "cane":
                    // from the hand down to the ground a little ahead of the foot
                    rot = Quaternion.LookRotation(Vector3.down * 0.96f + face * Vector3.forward * 0.2f, face * Vector3.forward);
                    grip = Vector3.zero;
                    break;
                default:
                    rot = Quaternion.LookRotation(forearm, face * Vector3.up);
                    break;
            }
            go.transform.rotation = rot;
            go.transform.position = hand.position - rot * grip + (right ? face * Vector3.right * 0.03f : face * Vector3.left * 0.03f);
        }

        // ------------------------------------------------------------ choosing animations

        static readonly HashSet<ActionKind> walkingKinds = new HashSet<ActionKind>();

        string ClipFor(Person p, Body b, bool moving, float speedMs, out float animSpeed)
        {
            animSpeed = 1f;
            var a = p.action;
            if (sim.IsAsleep(p)) return NightWatch(p) ? "Sitting_Idle_Loop" : "LayToIdle";
            if (Dozing(p)) return "LayToIdle";
            // a toddler picked up because it cries sits in her arms, not walking in the air
            if (p.AgeYears >= 1.5f && p.motherId >= 0 && carriedBy.TryGetValue(p.motherId, out int held) && held == p.id
                && bodies.TryGetValue(p.motherId, out var hm) && hm.babyMode > 0) return "Sitting_Idle_Loop";
            // A fresh feeling shows in the whole body for a moment: flinching, cheering, a shake of the head...
            if (Time.time < b.reactUntil && b.reactClip != null && !moving && p.AgeYears >= 1.5f) return b.reactClip;
            if (p.AgeYears < 1.5f)
            {
                // put down: under about a year on hands and knees (posed in CrawlPose), then first wobbly steps
                if (b.crawling) { if (p.AgeYears >= 1.1f) { animSpeed = 0.6f; return "Walk_Loop"; } animSpeed = 1f; return b.babyBody ? "Idle_Loop" : "Crouch_Fwd_Loop"; }
                return p.AgeYears < 0.4f && !b.carried ? "LayToIdle" : "Sitting_Idle_Loop";
            }
            if (b.toddling && !moving) { animSpeed = 0.75f; return "Walk_Loop"; }
            if (p.onBoat) return moving ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop";
            if (p.driving) return "Sitting_Idle_Loop";
            if (a.kind == ActionKind.Dance && a.arrived) return a.reason != null && a.reason.StartsWith("I play") ? "Sitting_Idle_Loop" : "Dance_Loop";      // the musicians sit and play
            if (moving)
            {
                bool inWater = world.IsWaterAt(p.pos) && world.HeightAt(p.pos) < World.SeaLevel - 0.6f;
                if (inWater) { animSpeed = 1f; return "Swim_Fwd_Loop"; }
                if (a.kind == ActionKind.Flee || p.fear > 0.6f) { animSpeed = Mathf.Clamp(speedMs / 6f, 0.8f, 1.6f); return "Sprint_Loop"; }
                if (a.kind == ActionKind.Hunt && a.animal != null && Vec2.Dist(p.pos, a.animal.pos) < 60) { animSpeed = 1f; return "Crouch_Fwd_Loop"; }
                if (p.Count(Item.Stick) >= 6 || p.CarriedKg > p.CarryLimitKg * 0.6f) { animSpeed = Mathf.Clamp(speedMs / 1.3f, 0.7f, 2.2f); return "Walk_Carry_Loop"; }
                if (speedMs > 2.6f) { animSpeed = Mathf.Clamp(speedMs / 3.2f, 0.8f, 1.8f); return "Jog_Fwd_Loop"; }
                animSpeed = Mathf.Clamp(speedMs / 1.35f, 0.6f, 1.8f);
                return "Walk_Loop";
            }
            if (!a.arrived) return p.Count(Item.Torch) > 0 ? "Idle_Torch_Loop" : p.cold > 0.35f ? "Idle_FoldArms_Loop" : "Idle_Loop";
            // Hurt or grieving people sit down when they can.
            if ((p.pain > 0.5f || p.grief > 0.6f) && (a.kind == ActionKind.Idle || a.kind == ActionKind.WarmUp || a.kind == ActionKind.Socialize)) return "Sitting_Idle_Loop";
            switch (a.kind)
            {
                case ActionKind.Drink:
                    // at the stream, after drinking, grown-ups splash water on their face and arms now and then
                    b.gesture = p.AgeYears >= 8 && a.workMinutes < 10 && (world.Day + p.id) % 3 == 0 && a.node != null ? "wash" : "drink";
                    return "Crouch_Idle_Loop";
                case ActionKind.Eat:
                    // At camp people sit down to eat; out in the open they eat standing, from the hand.
                    if (sim.AtHome(p, 25f) || (a.fire != null)) { b.gesture = "eat"; return "Sitting_Idle_Loop"; }
                    return "Consume";
                case ActionKind.Forage:
                    if (a.arrived && a.node != null && a.node.kind == NodeKind.Carcass) return "Fixing_Kneeling";     // kneeling at the kill, cutting
                    return a.node != null && (a.node.kind == NodeKind.RootPatch || a.node.kind == NodeKind.MushroomPatch || a.node.kind == NodeKind.ShellfishBed || a.node.kind == NodeKind.Carcass || a.node.kind == NodeKind.GrainPatch || a.node.kind == NodeKind.Field)
                        ? "Farm_Harvest" : "Interact";
                case ActionKind.Gather:
                    if (a.item == Item.Log) return "TreeChopping_Loop";
                    if (a.item == Item.Clay || a.item == Item.DryGrass || a.item == Item.PlantFiber || a.item == Item.Reed) return "Farm_Harvest";
                    return "Farm_Harvest";
                case ActionKind.Wander when a.arrived && a.reason != null && a.reason.StartsWith("Like "):
                    return "Fixing_Kneeling";
                case ActionKind.Craft: case ActionKind.Experiment: case ActionKind.MakeFire: case ActionKind.Cook: case ActionKind.Heal:
                    if (a.kind == ActionKind.Craft && a.arrived && a.item == Item.Cloth) return "Interact";     // standing at the loom
                    return "Fixing_Kneeling";
                case ActionKind.Build: return (Time.time + p.id) % 8f < 4f ? "Push_Loop" : "Fixing_Kneeling";
                case ActionKind.Plant: return b.rig.Has("Farm_Watering") && (Time.time * 0.1f + p.id) % 3f > 2f ? "Farm_Watering" : "Farm_PlantSeed";
                case ActionKind.FeedFire: return "Farm_Harvest";
                case ActionKind.FetchFire: return p.Knows(Idea.FireKeeping) ? "Interact" : "Idle_No_Loop";
                case ActionKind.Fish:
                    b.rig.cycleTimer += Time.unscaledDeltaTime;
                    return b.rig.cycleTimer % 4.5f < 1.3f ? "Sword_Attack" : "Crouch_Idle_Loop";
                case ActionKind.Hunt:
                    b.rig.cycleTimer += Time.unscaledDeltaTime;
                    return b.rig.cycleTimer % 6f < 1.6f ? "OverhandThrow" : "Crouch_Idle_Loop";
                case ActionKind.Socialize:
                    if (a.other != null) { b.lookAt = WorldView.ToWorld(world, a.other.pos, 1.5f); b.hasLook = true; }
                    // children round an old one for a story: sitting quiet, eyes on the teller, who talks with their hands
                    if (a.arrived && a.other != null && a.reason != null && a.reason.StartsWith("Tell us ")) { storyHeard[a.other.id] = Time.time; return "Sitting_Idle_Loop"; }
                    return p.id % 3 == 0 ? "Idle_Talking_Loop" : "Sitting_Talking_Loop";
                case ActionKind.Bury:
                    // at the graveside, standing still, looking down at the grave
                    if (a.arrived && a.structure != null)
                    {
                        b.lookAt = WorldView.ToWorld(world, a.structure.pos, 0.2f); b.hasLook = true;
                        var toG = WorldView.ToWorld(world, a.structure.pos) - b.rig.root.transform.position; toG.y = 0f;
                        if (toG.sqrMagnitude > 0.04f) b.rig.facing = Quaternion.Slerp(b.rig.facing, Quaternion.LookRotation(toG), Mathf.Clamp01(Time.deltaTime * 3f));
                        Mourners++;
                    }
                    return "Idle_Loop";
                case ActionKind.WarmUp: return StoryTeller(p) ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop";
                case ActionKind.Work:
                    if (p.role == Role.Farmer) return "Farm_Harvest";
                    if (p.role == Role.Smith || p.role == Role.Builder || p.role == Role.Toolmaker) return (Time.time * 0.1f + p.id) % 3f < 2f ? "Fixing_Kneeling" : "Push_Loop";
                    return (Time.time * 0.03f + p.id) % 3f < 1f ? "Idle_Talking_Loop" : "Sitting_Talking_Loop";
                case ActionKind.School: return (Time.time * 0.05f + p.id) % 4f < 1f ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop";
                case ActionKind.Shop: return (Time.time * 0.1f + p.id) % 3f < 1f ? "Interact" : "Idle_Loop";
                case ActionKind.Leisure: return p.AgeYears < 12 ? "Dance_Loop" : p.id % 2 == 0 ? "Sitting_Idle_Loop" : "Idle_Talking_Loop";
                case ActionKind.Idle: if (StoryTeller(p)) return "Sitting_Talking_Loop"; if (p.cold > 0.35f) return "Idle_FoldArms_Loop"; if (p.joy > 0.6f && p.AgeYears < 14) return "Dance_Loop"; return p.AgeYears < 10 && p.id % 2 == 0 ? "Dance_Loop" : (Time.time * 0.05f + p.id) % 4f < 1f ? "Idle_FoldArms_Loop" : "Idle_Loop";
                default: return p.Count(Item.Torch) > 0 ? "Idle_Torch_Loop" : "Idle_Loop";
            }
        }

        void UpdateBody(Person p, Body b, float dt)
        {
            Vec2 sp = Smoothed(p.id, p.pos);
            var rig = b.rig;
            // Real human speeds: walking about 1.1-1.4 m/s (slower in the dark, for children and the old), a jog to catch up,
            // a sprint only when fleeing or chasing.
            float walkV = p.Speed / 60f * (world.IsDark && p.Count(Item.Torch) == 0 ? 0.6f : 1.1f);
            float fastV = p.action.kind == ActionKind.Flee || p.fear > 0.6f ? 6f : p.action.kind == ActionKind.Hunt ? 4.5f : 3f;
            if (p.AgeYears < 10) fastV = Mathf.Min(fastV, 2.5f);
            if (p.driving) { walkV = 7f; fastV = 14f; }
            Vector3 fw = rig.facing * Vector3.forward;
            float hill = world.WalkFactor(p.pos, new Vec2(fw.x, fw.z).Normalized);
            walkV *= hill; fastV *= Mathf.Lerp(1f, hill, 0.6f);
            Vector3 pos = Follow(rig, CaveRoute(rig, WorldView.ToWorld(world, sp)), dt, walkV, fastV, 9f);
            pos = ObstacleMap.Resolve(pos, 0.28f * rig.scale); rig.vis = pos;
            pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
            Vector3 delta = pos - rig.lastPos; delta.y = 0;
            float realSpeed = rig.visSpeed;          // metres per real second, as drawn
            bool asleep = sim.IsAsleep(p);
            // The simulation lets the whole band sleep on one spot; on screen each lies in its own place around the fire.
            Vector3 wantOff = Vector3.zero;
            if (asleep && p.Stage != LifeStage.Baby)
            {
                var tr = sim.TribeOf(p);
                Vec2 centre = p.pos; float r = 0.8f + (p.id % 4) * 0.55f;
                if (tr != null && tr.HasFire && Vec2.Dist(tr.fire.pos, p.pos) < 25f) { centre = tr.fire.pos; r = 2.2f + (p.id % 3) * 0.75f; }
                float ang = p.id * 2.39996f;
                Vec2 spot = centre + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                wantOff = new Vector3(spot.x - p.pos.x, 0, spot.y - p.pos.y);
                rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang))), Mathf.Clamp01(dt * 3f));
            }
            bool toddler = !asleep && p.AgeYears >= 1.5f && p.AgeYears < 3.2f && !world.IsDark && p.id != TestHold;
            if (toddler)
            {
                var tmom = sim.Get(p.motherId);
                if (tmom != null && tmom.alive && !sim.IsAsleep(tmom) && bodies.TryGetValue(tmom.id, out var tmb) && tmb.rig.visSpeed < 0.15f)
                {
                    // a slow wandering about the mother, never more than a few steps away
                    float tt = Time.time * 0.06f;
                    wantOff = new Vector3((Mathf.PerlinNoise(tt, p.id * 0.37f) - 0.5f) * 5.5f, 0, (Mathf.PerlinNoise(p.id * 0.53f, tt + 7.1f) - 0.5f) * 5.5f);
                }
            }
            Vector3 offBefore = rig.sleepOff;
            rig.sleepOff = Vector3.MoveTowards(rig.sleepOff, wantOff, dt * (toddler ? 0.5f : 2.5f));
            Vector3 toddleStep = rig.sleepOff - offBefore;
            b.toddling = toddler && dt > 0f && toddleStep.magnitude / dt > 0.12f;
            if (b.toddling) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(new Vector3(toddleStep.x, 0, toddleStep.z)), Mathf.Clamp01(dt * 4f));
            if (!asleep && rig.sepOff.sqrMagnitude > 0.0001f) { pos += rig.sepOff; pos.y = world.HeightAt(new Vec2(pos.x, pos.z)); }
            if (rig.sleepOff.sqrMagnitude > 0.0001f) { pos += rig.sleepOff; pos.y = world.HeightAt(new Vec2(pos.x, pos.z)); }
            if (p.action.arrived && p.action.kind == ActionKind.Forage && p.action.node != null && p.action.node.kind == NodeKind.Carcass)
            {
                // kneeling at the side of the kill, close enough to reach it with the blade
                Vector3 c = WorldView.ToWorld(world, p.action.node.pos);
                Vector3 d = pos - c; d.y = 0;
                if (d.sqrMagnitude < 0.0001f) d = Quaternion.Euler(0, p.id * 97f, 0) * Vector3.forward;
                float want = 0.85f * rig.scale;
                if (d.magnitude < want) { pos = c + d.normalized * want; pos.y = world.HeightAt(new Vec2(pos.x, pos.z)); rig.vis = pos; }
            }
            bool moving = realSpeed > 0.18f && !asleep && p.AgeYears >= 1.5f;
            if (delta.sqrMagnitude > 0.000025f && !asleep) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(delta), Mathf.Clamp01(dt * 8f));
            rig.lastPos = pos;
            // footfalls: one per half stride, heard only close to the camera
            if (moving && rig.alpha > 0.5f)
            {
                rig.stepAcc += delta.magnitude;
                float half = (realSpeed > 2.2f ? 0.75f : 0.42f) * rig.scale;
                if (rig.stepAcc > half) { rig.stepAcc = 0f; AudioManager.Instance?.Footstep(pos, rig.scale, realSpeed > 2.2f); }
            }
            // Face the work when arrived.
            if (p.action.arrived && !moving)
            {
                Vector3 look = Vector3.zero;
                if (p.action.node != null) look = WorldView.ToWorld(world, p.action.node.pos) - pos;
                else if (p.action.fire != null) look = WorldView.ToWorld(world, p.action.fire.pos) - pos;
                else if (p.action.animal != null) look = WorldView.ToWorld(world, p.action.animal.pos) - pos;
                else if (sites.TryGetValue(p.id, out var site)) look = site.go.transform.position - pos;
                else if (p.action.other != null && p.action.other.alive) look = WorldView.ToWorld(world, p.action.other.pos) - pos;    // the loom, the hide frame, the anvil stone
                look.y = 0;
                if (look.sqrMagnitude > 0.25f) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(look), Mathf.Clamp01(dt * 4f));
            }

            // Size by age and sex (model is about 1.8 m)
            float y = p.AgeYears;
            float height = y < 1 ? 0.55f : y < 3 ? 0.55f + (y - 1) * 0.17f : y < 16 ? 0.9f + (y - 3) / 13f * 0.82f : 1.72f;
            if (p.sex == Sex.Female) height *= 0.95f;
            height *= 0.92f + p.genes.height * 0.16f;
            if (y > 60f) height *= 1f - Mathf.Min(0.04f, (y - 60f) * 0.002f);     // the old shrink a little
            rig.scale = height / humanBaseHeight;
            // build: slender to stocky, growing into it with age
            float width = 1f + (p.genes.build - 0.5f) * 0.2f * Mathf.Clamp01((y - 8f) / 10f);
            width *= Nourished(p);      // thin after a hungry season, filled out in good years
            if (rig.model != null) rig.model.localScale = new Vector3(rig.scale * width, rig.scale, rig.scale * width);

            // The clip is chosen from how fast the person really goes (in game time: walk, jog, sprint); its playback rate
            // from how fast the body moves on screen, so feet stay planted instead of running on the spot or skating.
            float gameMs = realSpeed / Mathf.Max(0.0001f, EvolutionGame.Instance.CurrentSpeed() * 60f);
            b.gesture = null; b.hasLook = false;
            b.age = p.AgeYears; b.pain = p.pain; b.grief = p.grief; b.cold = asleep ? 0f : p.cold; b.fear = p.fear;
            if (p.reactSerial != b.seenReact)
            {
                b.seenReact = p.reactSerial;
                string rc = p.reaction == "pain" ? "Hit_Chest" : p.reaction == "joy" ? (rig.Has("Yes") && p.id % 2 == 0 ? "Yes" : "Dance_Loop")
                          : p.reaction == "anger" ? "Idle_No_Loop" : p.reaction == "fear" ? "Crouch_Idle_Loop" : p.reaction == "grief" ? "Sitting_Idle_Loop" : null;
                if (rc != null && rig.Has(rc)) { b.reactClip = rc; b.reactUntil = Time.time + (p.reaction == "grief" ? 8f : p.reaction == "pain" ? 1.6f : 3f); }
            }
            string clip = ClipFor(p, b, moving, gameMs, out float animSpeed);
            b.mountWant = Mounted(p, b, moving);
            if (b.mountWant && rig.Has("Sitting_Idle_Loop")) { clip = "Sitting_Idle_Loop"; animSpeed = 1f; }      // astride a horse
            b.rideSpeed = realSpeed;
            b.sledDown = SledDown(p);
            if (b.sledDown && rig.Has("Sitting_Idle_Loop")) { clip = "Sitting_Idle_Loop"; animSpeed = 1f; }      // on the sledge, going down
            // A mother with a small baby carries it in her arms while walking or standing, on her back while she works.
            b.babyMode = 0;
            if (carriedBy.TryGetValue(p.id, out int babyId) && !asleep)
            {
                bool working = p.action.arrived && IsHandWork(p.action.kind);
                b.babyMode = working ? 2 : clip.StartsWith("Sitting") ? 3 : 1;
                var bb = sim.Get(babyId);
                if (b.babyMode == 3 && bb != null && bb.AgeYears >= 0.6f && !world.IsDark && world.TemperatureAt(p.pos) > 8f && (TestBabyDown || sim.AtHome(p, 40f)) && !Crying(sim, bb, Time.time)
                    && (TestBabyDown || Mathf.PerlinNoise(Time.time * 0.012f, babyId * 0.71f) > 0.45f)) b.babyMode = 0;       // down on the ground beside her
                if (b.babyMode == 1 && (clip == "Walk_Loop" || clip == "Jog_Fwd_Loop")) clip = "Walk_Carry_Loop";
                b.rocking = bb != null && b.babyMode != 2 && !moving && Crying(sim, bb, Time.time);
                if (b.babyMode == 1 && (clip == "Idle_FoldArms_Loop" || clip == "Idle_Talking_Loop" || clip == "Idle_Torch_Loop")) clip = "Idle_Loop";
            }
            // Sit down and stand up instead of snapping between poses.
            bool wasSitting = rig.current != null && rig.current.StartsWith("Sitting") && !rig.current.Contains("Enter") && !rig.current.Contains("Exit");
            bool sitting = clip.StartsWith("Sitting");
            if (Time.time < b.transitionUntil && b.transitionTo == clip) clip = rig.current;
            else if (sitting && !wasSitting && rig.current != null && rig.current != "Sitting_Enter" && rig.Has("Sitting_Enter") && p.AgeYears >= 1.5f && !moving)
            { b.transitionTo = clip; b.transitionUntil = Time.time + rig.Length("Sitting_Enter") * 0.95f; clip = "Sitting_Enter"; }
            else if (!sitting && wasSitting && !moving && clip != "LayToIdle" && rig.Has("Sitting_Exit"))
            { b.transitionTo = clip; b.transitionUntil = Time.time + rig.Length("Sitting_Exit") * 0.95f; clip = "Sitting_Exit"; }
            float natural = NaturalSpeed(clip);
            if (natural > 0f)
            {
                float measured = MeasureStride(b.female ? femalePrefab : malePrefab, clip, extraHumanClips);
                if (measured > 0.2f && measured < 9f) natural = measured;
                animSpeed = Mathf.Clamp(realSpeed / (natural * rig.scale), 0.2f, 3.5f);
            }
            if (clip == "OverhandThrow" && rig.current != "OverhandThrow") b.throwAt = Time.time + 0.45f;   // release point of the clip
            if (clip == "LayToIdle") rig.Play(clip, 0f, 0.4f, 0f);
            else rig.Play(clip, animSpeed);
            if (b.throwAt > 0f && Time.time >= b.throwAt)
            {
                b.throwAt = -1f;
                var prey = p.action.animal;
                int spd = EvolutionGame.Instance.speedIndex;
                if (prey != null && b.handR != null && rig.alpha > 0.5f && spd >= 1 && spd <= 4)   // no spears hanging in the air while paused or in fast-forward
                {
                    Vector3 aim = WorldView.ToWorld(world, prey.pos, 0.6f);
                    // hunters are not perfect: a miss lands a little short or wide
                    aim += new Vector3(Mathf.Sin(p.id + Time.time) * 1.5f, 0, Mathf.Cos(p.id * 3 + Time.time) * 1.5f);
                    ThrowSpear(b.handR.position + Vector3.up * 0.1f, aim);
                }
            }

            // Babies have baby proportions: a big head on a small body.
            float age = p.AgeYears;
            b.headScale = age < 1 ? 1.75f : age < 4 ? Mathf.Lerp(1.75f, 1.4f, (age - 1) / 3f) : age < 14 ? Mathf.Lerp(1.4f, 1f, (age - 4) / 10f) : 1f;

            b.carried = false; b.crawling = false; b.cradled = false; b.handWith = -1;
            if (p.AgeYears < 1.5f || (carriedBy.TryGetValue(p.motherId, out int heldId) && heldId == p.id))
            {
                var mom = sim.Get(p.motherId);
                Body mb = null;
                if (mom != null && mom.alive) bodies.TryGetValue(mom.id, out mb);
                if (mb != null && mb.spine != null && mb.babyMode > 0)
                {
                    float ms = mb.rig.scale;
                    Quaternion mf = mb.rig.facing;
                    // a crying child is rocked: side to side in her arms, to and fro on her lap
                    float rockT = Time.time * 2.4f + p.id;
                    Vector3 rock = mb.rocking ? mf * (mb.babyMode == 1 ? new Vector3(Mathf.Sin(rockT) * 0.05f, Mathf.Abs(Mathf.Sin(rockT)) * 0.015f, 0f) : new Vector3(0f, 0f, Mathf.Sin(rockT) * 0.04f)) * ms : Vector3.zero;
                    // at the breast: a hungry baby under one and a half, on the lap of its sitting mother, in feeds that come and go
                    bool nurse = mb.babyMode == 3 && p.AgeYears < 1.5f && !mb.rocking && (p.hunger > 0.28f || Mathf.PerlinNoise(Time.time * 0.02f, p.id * 0.37f) > 0.6f || TestNurse);
                    switch (mb.babyMode)
                    {
                        case 1:   // in her arms, sitting on her forearm against her chest
                            b.seat = mb.spine.position + mf * new Vector3(-0.06f * ms, -0.24f * ms, 0.2f * ms) + rock;
                            rig.facing = mf * Quaternion.Euler(0, 100f, 0);
                            break;
                        case 2:   // on her back while she works
                            b.seat = mb.spine.position + mf * new Vector3(0f, -0.08f * ms, -0.3f * ms);
                            rig.facing = mf;
                            break;
                        default:  // on her lap while she sits
                            if (nurse)
                            {
                                // cradled across her lap, lying on its side with its face to her breast, head in the crook of her left arm
                                b.seat = (mb.pelvis != null ? mb.pelvis.position : mb.spine.position) + mf * new Vector3(0.12f * ms, 0.3f * ms, 0.22f * ms);
                                rig.facing = Quaternion.LookRotation(mf * Vector3.back, mf * Vector3.left);
                                b.cradled = true;
                            }
                            else
                            {
                                b.seat = (mb.pelvis != null ? mb.pelvis.position : mb.spine.position) + mf * new Vector3(0f, 0.08f * ms, 0.3f * ms) + rock;
                                rig.facing = mf;
                            }
                            break;
                    }
                    pos = b.seat;
                    b.carried = true;
                    rig.vis = pos; rig.lastPos = pos; rig.lastTarget = pos;
                    rig.alpha = mb.rig.alpha; rig.hiding = false;
                }
                else if (mb != null && mb.spine != null && !sim.IsAsleep(mom) && p.AgeYears >= 0.6f && mb.rig.current != null && mb.rig.current.StartsWith("Sitting"))
                {
                    float tt = Time.time * 0.05f;
                    Vector3 mroot = mb.rig.root.transform.position;
                    Vector3 off = new Vector3(Mathf.PerlinNoise(tt, p.id * 0.29f) - 0.5f, 0, Mathf.PerlinNoise(p.id * 0.41f, tt + 3.3f) - 0.5f) * 3.6f;
                    if (off.magnitude < 0.6f) off = (off.sqrMagnitude > 0.0001f ? off.normalized : Vector3.forward) * 0.6f;   // not on her lap
                    Vector3 want = mroot + off;
                    if (b.crawlPos == Vector3.zero || (b.crawlPos - want).sqrMagnitude > 9f) b.crawlPos = want;
                    Vector3 step = Vector3.MoveTowards(b.crawlPos, want, dt * 0.25f) - b.crawlPos;
                    b.crawlPos += step;
                    b.crawling = dt > 0f && step.magnitude / dt > 0.05f;
                    if (b.crawling) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(new Vector3(step.x, 0, step.z)), Mathf.Clamp01(dt * 3f));
                    pos = b.crawlPos; pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
                    rig.vis = pos; rig.lastPos = pos;
                }
                else if (mb != null && mb.spine != null && sim.IsAsleep(mom))
                {
                    // Asleep in the crook of the sleeping mother's arm (or curled up beside her).
                    pos = mb.rig.root.transform.position + mb.rig.facing * new Vector3(0.45f, 0f, 0.2f);
                    pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
                    rig.facing = mb.rig.facing;
                    rig.vis = pos; rig.lastPos = pos;
                }
            }
            // A toddler walks hand in hand with its mother (or father) on her left, its right hand up in hers.
            if (!b.carried && p.AgeYears >= 1.5f && p.AgeYears < 3.2f && !asleep && p.id != TestHold)
            {
                Body gb = null;
                foreach (int gid in new[] { p.motherId, p.fatherId })
                {
                    var g = gid >= 0 ? sim.Get(gid) : null;
                    if (g == null || !g.alive || !bodies.TryGetValue(g.id, out var cand) || cand.babyMode == 1 || cand.rig.current == null) continue;
                    if (!(cand.rig.current.StartsWith("Walk") || TestHandInHand) || !cand.rig.root.activeSelf) continue;
                    if ((cand.rig.root.transform.position - pos).sqrMagnitude > 4f * 4f) continue;
                    gb = cand; b.handWith = g.id; break;
                }
                if (gb != null)
                {
                    float gs = gb.rig.scale;
                    pos = gb.rig.root.transform.position + gb.rig.facing * new Vector3(-0.42f * gs, 0f, 0.04f * gs);
                    pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
                    rig.facing = gb.rig.facing;
                    rig.vis = pos; rig.lastPos = pos;
                }
            }
            // Bodies keep out of the flames on screen too (the smoothing could otherwise cut through a camp fire).
            if (!b.carried)
                foreach (var f in world.fires)
                {
                    if (!f.alive || f.kind == FireKind.Wild) continue;
                    Vector3 fp = WorldView.ToWorld(world, f.pos);
                    Vector3 off = pos - fp; off.y = 0;
                    float m = off.magnitude, min = 0.95f;
                    if (m >= min) continue;
                    off = m > 0.01f ? off / m : Quaternion.Euler(0, p.id * 137f, 0) * Vector3.forward;
                    pos = fp + off * min; pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
                    rig.vis = pos;
                }
            if (p.onBoat) pos.y = World.SeaLevel - 0.15f;
            Quaternion rot = rig.facing;
            // Lying down follows the hillside, so a sleeper is not half in the ground and half in the air.
            if (!b.carried && (clip == "LayToIdle" || (p.AgeYears < 1.5f && mb2(p) == null)))
                rot = Quaternion.FromToRotation(Vector3.up, TerrainNormal(world, pos)) * rig.facing;
            else if (!b.carried && (clip.StartsWith("Sitting") || clip.StartsWith("Crouch") || clip == "Fixing_Kneeling" || clip == "Farm_Harvest"))
                rot = Quaternion.Slerp(rig.facing, Quaternion.FromToRotation(Vector3.up, TerrainNormal(world, pos)) * rig.facing, 0.5f);
            if (b.crawling && clip == "Crouch_Fwd_Loop" && !b.babyBody) rot = rot * Quaternion.Euler(38f, 0f, 0f);
            if (b.cradled) rot = rig.facing;      // lying on its side across her lap (facing set with its head to her left)     // on hands and knees: the crouching walk tipped forward
            UpdateRiding(p, b, ref pos, b.mountWant, b.rideSpeed);
            if (b.riding) rot = rig.facing;
            if (b.sledDown) pos.y += 0.2f * rig.scale;      // sat on the slats
            rig.root.transform.SetPositionAndRotation(pos, rot);
            UpdateSled(p, b);
            Weather(p, b, dt);
            if (Camera.main != null) Footprints(p, b, Camera.main.transform.position);
            UpdateLooks(p, b);
            ApplyAlpha(rig);
            UpdateProps(p, b, clip);
            UpdateCanoe(p, b);
            UpdateCar(p, b);
        }

        static Material carPaint0, carGlass;
        /// <summary>In the motor age a long trip through town is driven: the body sits inside a small car.</summary>
        /// <summary>Someone driving in town sits in a car of the age (driver's seat on the left), its wheels turning
        /// with the way covered and its lamps lit after dark.</summary>
        void UpdateCar(Person p, Body b)
        {
            if (!p.driving) { if (b.car != null && b.car.activeSelf) b.car.SetActive(false); return; }
            var era = p.tribe >= 0 && p.tribe < sim.tribes.Count ? sim.tribes[p.tribe].era : Era.Modern;
            if (b.car == null || b.carEra != era)
            {
                if (b.car != null) Destroy(b.car);
                var kind = era >= Era.SpaceAge ? VehicleMaker.Kind.Pod : era >= Era.Information ? VehicleMaker.Kind.Hatch : era >= Era.Modern ? VehicleMaker.Kind.Saloon : VehicleMaker.Kind.Vintage;
                b.car = VehicleMaker.Make(kind, era, p.id, out b.carWheels, out b.carLamps, out _, out b.carWheelR, out _);
                b.car.name = "Car";
                b.car.transform.SetParent(b.rig.root.transform, false);
                float inv = 1f / Mathf.Max(0.01f, b.rig.root.transform.lossyScale.y);
                b.car.transform.localScale = Vector3.one * inv;
                // the driver sits on the left, a little behind the middle of the car
                b.car.transform.localPosition = new Vector3(0.4f, 0f, 0.25f) * inv;
                b.carEra = era; b.carLast = b.rig.root.transform.position;
            }
            if (!b.car.activeSelf) { b.car.SetActive(true); b.carLast = b.rig.root.transform.position; }
            Vector3 now = b.rig.root.transform.position;
            float moved = Vector3.Dot(now - b.carLast, b.rig.facing * Vector3.forward);
            b.carLast = now;
            if (b.carWheels != null && b.carWheelR > 0f && Mathf.Abs(moved) < 50f)
            {
                b.carSpin = (b.carSpin + moved / b.carWheelR * Mathf.Rad2Deg) % 360f;
                foreach (var w in b.carWheels) if (w != null) w.localRotation = Quaternion.Euler(b.carSpin, 0f, 0f);
            }
            bool lit = CityView.NightNow > 0.3f;
            if (b.carLamps != null) foreach (var l in b.carLamps) if (l != null && l.enabled != lit) l.enabled = lit;
        }

        /// <summary>Beard, hair colour, greying and clothes follow age, genes and what the tribe has invented.</summary>
        void UpdateLooks(Person p, Body b)
        {
            string sv = SkinVariant(p) + SkinWeather(p, b);
            if (sv != b.skinVariant && b.rig.fades == null && !b.babyBody)      // not while fading: the fade keeps a copy of the materials
            {
                b.skinVariant = sv;
                var sm = SkinMaterial(b.female, b.tone, sv);
                foreach (var smr in b.skin)
                {
                    if (smr == null) continue;
                    var mats = smr.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = sm;
                    smr.sharedMaterials = mats;
                }
            }
            int era = p.tribe >= 0 && p.tribe < sim.tribes.Count ? (int)sim.tribes[p.tribe].era : 0;
            int wetB = Mathf.RoundToInt(b.wet * 3f), snowB = Mathf.RoundToInt(b.snowy * 3f);
            int key = (((int)(p.AgeYears * 2f) * 8 + (p.wearsClothes ? 1 : 0) + (p.clothesCloth ? 2 : 0) + (p.Stage == LifeStage.Baby ? 4 : 0)) * 16 + era) * 16 + wetB * 4 + snowB;
            float wetL = wetB / 3f, snowL = snowB / 3f;
            if (key == b.lookKey) return;
            b.lookKey = key;
            Color hc = HairColor(p) * 1.9f;     // the strand texture is mid-grey
            hc.a = 1f;
            if (b.babyBody) hc = new Color(Mathf.Max(hc.r, 0.42f), Mathf.Max(hc.g, 0.31f), Mathf.Max(hc.b, 0.22f), 1f);      // black hair is dark brown in the light, not a black helmet
            hc = Weathered(hc, wetL, snowL);
            mpb.Clear(); mpb.SetColor(ColorId, hc);
            if (wetL > 0f) mpb.SetFloat(GlossId, Mathf.Lerp(0.3f, b.babyBody ? 0.5f : 0.75f, wetL));      // soaked hair shines (a child's short cap less, or it reads as a helmet)
            if (b.hair != null) { b.hair.gameObject.SetActive(p.AgeYears >= 1.5f); b.hair.SetPropertyBlock(mpb); }
            if (b.hairFringe != null) { b.hairFringe.gameObject.SetActive(p.AgeYears >= 1.5f); b.hairFringe.SetPropertyBlock(mpb); }
            foreach (var hx in b.hairExtras) if (hx != null) { hx.gameObject.SetActive(p.AgeYears >= 6f); hx.SetPropertyBlock(mpb); }
            if (b.eyebrows != null) { b.eyebrows.gameObject.SetActive(p.AgeYears >= 3f); b.eyebrows.SetPropertyBlock(mpb); }     // a baby's brows are faint
            if (b.beard != null)
            {
                // most men of the modern ages shave
                b.beard.gameObject.SetActive(!b.female && !b.noBeard && p.AgeYears >= 17f && !(era >= 5 && p.id % 10 < 7));
                b.beard.SetPropertyBlock(mpb);
            }
            // a child going without clothes still wears a hide loincloth from about two
            if (b.loincloth != null)
            {
                b.loincloth.gameObject.SetActive(!p.wearsClothes && p.AgeYears >= 2f);
                mpb.Clear(); mpb.SetColor(ColorId, Leather * (0.75f + (p.id % 4) * 0.1f)); b.loincloth.SetPropertyBlock(mpb);
            }
            bool clothDress = b.clothes != null && !b.babyBody && p.wearsClothes && p.clothesCloth && era >= 2 && p.Stage != LifeStage.Baby && b.rig.model != null;
            // before woven cloth: skins cut and sewn to the body (tunic, foot wraps), not the stiff model tunic
            bool hideDress = b.clothes != null && !b.babyBody && p.wearsClothes && !p.clothesCloth && p.Stage != LifeStage.Baby && b.rig.model != null;
            bool dress = clothDress || hideDress;
            if (dress)
            {
                float d1 = (Mathf.Abs(p.id * 7919 + 13) % 1000) / 1000f, d2 = (Mathf.Abs(p.id * 104729 + 7) % 1000) / 1000f;
                var st = hideDress ? Outfit.Hide(b.female, d1) : Outfit.For(era, b.female, d1, d2);
                if (b.outfit == null || b.outfit.top == null || b.outfit.key != st.Key)
                {
                    b.outfit?.Destroy();
                    var bodyMesh = BodyMesh(b.rig.model);
                    b.outfit = bodyMesh != null ? Outfit.Dress(bodyMesh, st, hideDress ? HideOutfitMaterial() : ClothMaterial(), hideDress ? HideOutfitMaterial() : Outfit.ShoeMaterial()) : null;
                }
            }
            if (b.outfit != null)
            {
                b.outfit.SetActive(dress);
                if (clothDress) ColourOutfit(b.outfit, era, p.id * 7 + p.bornDay, p.id * 5 + p.bornDay, p.id * 3, p.id % 7 == 0 || era >= 9 && p.id % 3 != 0, wetL, snowL);
                else if (hideDress) ColourHides(b.outfit, p.id, wetL, snowL);
            }
            if (b.clothes != null)
            {
                b.clothes.gameObject.SetActive(p.wearsClothes && p.Stage != LifeStage.Baby && p.AgeYears >= 1f && !(dress && b.outfit != null));
                mpb.Clear();
                // Hide is brown leather; woven cloth is pale linen or wool, each person's a little different.
                Color cloth = p.clothesCloth ? Color.Lerp(new Color(0.85f, 0.8f, 0.68f), new Color(0.55f, 0.32f, 0.22f), (p.id % 5) / 5f) : Leather * (0.8f + (p.id % 5) * 0.1f);
                // from the Bronze Age on, cloth is dyed: madder red, woad blue, weld yellow, walnut brown; richer with each age
                if (p.clothesCloth && era >= 2 && (p.id % 7) < 2 + era)
                {
                    Color[] dyes = { new Color(0.62f, 0.2f, 0.14f), new Color(0.22f, 0.3f, 0.5f), new Color(0.75f, 0.62f, 0.25f), new Color(0.35f, 0.24f, 0.15f), new Color(0.3f, 0.42f, 0.28f) };
                    cloth = dyes[(p.id * 3 + era) % (era >= 3 ? 5 : 4)];
                }
                // after steam: dark wool and cotton; then denim, bright synthetics; then the pale smart fabrics of the future
                float gloss = -1f;
                if (p.clothesCloth && era >= 5)
                {
                    Color[] pal = era <= 6
                        ? new[] { new Color(0.12f, 0.12f, 0.14f), new Color(0.25f, 0.24f, 0.26f), new Color(0.16f, 0.2f, 0.32f), new Color(0.32f, 0.24f, 0.17f), new Color(0.82f, 0.8f, 0.74f) }
                        : era <= 8
                        ? new[] { new Color(0.2f, 0.3f, 0.5f), new Color(0.9f, 0.9f, 0.9f), new Color(0.75f, 0.12f, 0.12f), new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.5f, 0.35f), new Color(0.95f, 0.75f, 0.2f), new Color(0.45f, 0.45f, 0.48f) }
                        : new[] { new Color(0.92f, 0.93f, 0.95f), new Color(0.7f, 0.74f, 0.8f), new Color(0.15f, 0.17f, 0.2f), new Color(0.55f, 0.78f, 0.85f), new Color(0.85f, 0.82f, 0.9f) };
                    cloth = pal[(p.id * 7 + p.bornDay) % pal.Length < 0 ? 0 : (p.id * 7 + p.bornDay) % pal.Length];
                    gloss = era >= 9 ? 0.6f : era >= 7 ? 0.25f : 0.1f;
                }
                mpb.SetColor(ColorId, Weathered(cloth, wetL, snowL));
                if (gloss >= 0f || wetL > 0f) mpb.SetFloat("_Glossiness", Mathf.Max(gloss, 0.15f) + wetL * 0.35f);
                b.clothes.SetPropertyBlock(mpb);
            }
            // children of the steam age on wear trousers or shorts under the top: dark wool, later denim and bright colours
            if (b.trousers != null)
            {
                bool on = p.wearsClothes && p.clothesCloth && era >= 5 && p.AgeYears >= 1.5f;
                b.trousers.gameObject.SetActive(on);
                if (on)
                {
                    Color[] legs = era <= 6 ? new[] { new Color(0.2f, 0.19f, 0.18f), new Color(0.3f, 0.26f, 0.2f), new Color(0.22f, 0.24f, 0.3f) }
                        : era <= 8 ? new[] { new Color(0.2f, 0.28f, 0.45f), new Color(0.15f, 0.2f, 0.35f), new Color(0.12f, 0.12f, 0.14f), new Color(0.18f, 0.22f, 0.3f) }       // no khaki: it clashed with the blue and red tops
                        : new[] { new Color(0.7f, 0.72f, 0.78f), new Color(0.2f, 0.22f, 0.26f), new Color(0.45f, 0.6f, 0.7f) };
                    mpb.Clear(); mpb.SetColor(ColorId, Weathered(legs[Mathf.Abs(p.id * 5 + p.bornDay) % legs.Length], wetL, snowL * 0.4f));
                    mpb.SetFloat("_Glossiness", 0.08f + wetL * 0.3f);
                    b.trousers.SetPropertyBlock(mpb);
                }
            }
        }

        static Material childHairMat;
        /// <summary>Children's hair: fine strands running from the crown down (a texture made here; the grown-ups' hair
        /// texture is laid out for their own hair meshes and turned to patches on a child's head).</summary>
        static Material ChildHairMaterial()
        {
            if (childHairMat != null) return childHairMat;
            const int W = 256, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "ChildHairStrands", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[W * H];
            var rnd = new System.Random(17);
            var col = new float[W];
            for (int x = 0; x < W; x++) col[x] = 0.55f + 0.3f * (float)rnd.NextDouble();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // strands: bright and dark lines along v, wandering a little, with a soft sheen band
                    float wob = Mathf.Sin(y * 0.05f + x * 0.31f) * 1.2f;
                    int xs = ((int)(x + wob) % W + W) % W;
                    float v = col[xs] * (0.85f + 0.15f * Mathf.Sin(y * 0.02f + xs));
                    float sheen = 1f + 0.25f * Mathf.Exp(-Mathf.Pow((y % 128 - 40) / 18f, 2f));
                    byte g = (byte)Mathf.Clamp(v * sheen * 200f, 0f, 255f);
                    px[y * W + x] = new Color32(g, g, g, 255);
                }
            tex.SetPixels32(px); tex.Apply(true);
            childHairMat = new Material(Shader.Find("Standard")) { name = "ChildHair", mainTexture = tex };
            childHairMat.SetFloat("_Glossiness", 0.32f);
            return childHairMat;
        }

        static Material childWispMat;
        /// <summary>Loose wisps at the edge of a child's hair: fine strands of different lengths, cut out by their alpha,
        /// so the hairline is soft instead of the hard rim of a cap.</summary>
        static Material ChildHairWisps()
        {
            if (childWispMat != null) return childWispMat;
            const int W = 256, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "ChildHairWisps", wrapMode = TextureWrapMode.Repeat };
            tex.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color32[W * H];
            var rnd = new System.Random(29);
            var len = new float[W]; var tone = new float[W];
            for (int x = 0; x < W; x++) { len[x] = 0.35f + 0.65f * (float)rnd.NextDouble(); tone[x] = 0.55f + 0.3f * (float)rnd.NextDouble(); }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)(H - 1);
                    // near the root every strand is there; further out only the longer ones, each ending in a fine point
                    int xs = ((int)(x + Mathf.Sin(v * 3f + x * 0.4f) * 1.5f * v) % W + W) % W;
                    float a = v < 0.25f ? 1f : Mathf.Clamp01((len[xs] - v) * 8f);
                    byte g = (byte)Mathf.Clamp(tone[xs] * 255f, 0f, 255f);      // the foliage shader lights them darker than the cap
                    px[y * W + x] = new Color32(g, g, g, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(true);
            childWispMat = ArtLibrary.CutoutMat(tex);
            childWispMat.name = "ChildHairWisps";
            childWispMat.SetFloat("_Cutoff", 0.45f);
            return childWispMat;
        }

        static Material hairMat;
        /// <summary>Solid hair meshes with a grey strand texture; each person's colour is applied as a tint.</summary>
        static Material HairMaterial()
        {
            if (hairMat != null) return hairMat;
            hairMat = new Material(Shader.Find("Evolution/Hair") ?? Shader.Find("Standard")) { name = "Hair" };
            var t = ArtLibrary.Tex("Art/HumanTex/Hair_Base");
            if (t != null) hairMat.mainTexture = t;
            hairMat.SetFloat("_Glossiness", 0.35f);
            return hairMat;
        }

        static Material hideMat;
        static readonly Color Leather = new Color(0.5f, 0.36f, 0.25f);
        static Material clothMat;
        /// <summary>Woven cloth for town clothes: a fine twill weave, no fur, tinted per person.</summary>
        static Material ClothMaterial()
        {
            if (clothMat != null) return clothMat;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Cloth", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[N * N]; var r = new System.Random(5);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float twill = ((x + y) % 4 < 2) ? 0.06f : -0.06f;
                    float slub = Mathf.PerlinNoise(x * 0.11f, y * 0.37f) * 0.12f - 0.06f;
                    float v = 0.88f + twill + slub + (float)r.NextDouble() * 0.04f;
                    px[y * N + x] = new Color(v, v, v, 1f);
                }
            tex.SetPixels(px); tex.Apply(true);
            clothMat = new Material(Shader.Find("Standard")) { name = "Cloth", mainTexture = tex, mainTextureScale = new Vector2(6f, 6f), enableInstancing = true };
            clothMat.SetFloat("_Glossiness", 0.12f);
            return clothMat;
        }

        static Material hideOutfitMat;
        /// <summary>Sewn skins: plain leather, its colour from the outfit block.</summary>
        static Material HideOutfitMaterial()
        {
            if (hideOutfitMat != null) return hideOutfitMat;
            // no normal map: the women's body mesh has no tangents, and a normal map on it gives NaN (drawn pure black)
            hideOutfitMat = new Material(Shader.Find("Evolution/Cloth") ?? Shader.Find("Standard")) { name = "HideOutfit", color = Leather };
            hideOutfitMat.SetFloat("_Glossiness", 0.16f);
            return hideOutfitMat;
        }

        static Material HideMaterial()
        {
            if (hideMat != null) return hideMat;
            hideMat = new Material(Shader.Find("Standard")) { name = "Hide" };
            var d = ArtLibrary.Tex("Art/Textures/hide_diff");
            if (d != null) hideMat.mainTexture = d;
            var n = ArtLibrary.Tex("Art/Textures/hide_nor");
            if (n != null) { hideMat.SetTexture("_BumpMap", n); hideMat.EnableKeyword("_NORMALMAP"); }
            hideMat.SetFloat("_Glossiness", 0.18f);
            hideMat.color = Leather;      // the texture is a light grey grain (it used to be almost black: every hide came out black)
            hideMat.mainTextureScale = new Vector2(2f, 2f);
            return hideMat;
        }

        static Mesh canoeMesh;
        static Material canoeMat;

        void UpdateCanoe(Person p, Body b)
        {
            if (!p.onBoat) { if (b.canoe != null) b.canoe.SetActive(false); return; }
            if (b.canoe == null)
            {
                canoeMesh ??= ToolMeshes.Canoe();
                canoeMat ??= StructureVisuals.Mat("rough_wood", 1.2f, new Color(0.75f, 0.6f, 0.45f));
                b.canoe = new GameObject("Canoe");
                b.canoe.transform.SetParent(b.rig.root.transform, false);
                b.canoe.AddComponent<MeshFilter>().sharedMesh = canoeMesh;
                b.canoe.AddComponent<MeshRenderer>().sharedMaterial = canoeMat;
            }
            b.canoe.SetActive(true);
            b.canoe.transform.localPosition = new Vector3(0, -0.05f + Mathf.Sin(Time.time * 1.3f + p.id) * 0.04f, 0.3f);
            b.canoe.transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.9f + p.id) * 3f, 0, Mathf.Sin(Time.time * 1.1f + p.id) * 4f);
        }

        // ------------------------------------------------------------ animals

        class Beast
        {
            public float lag;
            public Rig rig; public Species species; public bool owned; public float idleSeed; public GameObject prefab; public float diedAt = -1f; public float baseScale;
            public List<SkinnedMeshRenderer> furShells; public bool furOn; public Color? furTint; public bool furTintAll;
            public Transform head, neck, tail; public bool bonesFound; public Vector3 watch; public bool watching; public float watchLevel;
            public GameObject eyes;           // eyeshine in the dark
            public float lie, suckle, lastDig = -99f;               // 0 standing, 1 bedded down
            public float carcassCheckAt; public bool carcassHere;
            public float nextRipple;          // drinking: rings spreading on the water
            public bool drinking;             // head down at the water (it doesn't look up to watch people then)
            public float height;              // standing height in metres when grown
            public float snowy, snowShown;    // snow on its back (0-1) and what the shell shows
            public List<SkinnedMeshRenderer> snowShells;
            public Vector3 printLast; public bool printSide;      // tracks in snow
            public float pounceStart = -1f, nextPounce; public bool pounceHit;      // a fox mousing in snow
            public int animalId; public float howl;      // a wolf howling, muzzle to the sky (CreatureView.Wild)
            public List<Transform> cubs, riders;         // fox cubs at play by their mother in spring; birds on a cow's back
        }

        /// <summary>What a standing animal does: grazes and looks up, drinks at the water's edge, rests with its head low at
        /// night, the young leap and play, and in autumn rival stags clash heads.</summary>
        string IdleClip(Animal a, Beast bst, Vector3 pos)
        {
            var rig = bst.rig;
            float hour = world.HourOfDay;
            Vector3 fwd = rig.facing * Vector3.forward;
            bst.drinking = false;
            // at fresh water: head down to drink, facing it
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                var q = new Vec2(pos.x + Mathf.Cos(ang) * 3.5f, pos.z + Mathf.Sin(ang) * 3.5f);
                var wvw = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
                if (wvw == null ? world.BiomeAt(q) != Biome.Pond : !wvw.FreshWaterAt(q)) continue;      // fresh water you can see: ponds and rivers, not the sea
                rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang))), Mathf.Clamp01(Time.deltaTime * 2f));
                DrinkRipple(bst, pos, new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)));
                bst.drinking = true;
                return "Eating";
            }
            // rutting stags
            if (a.species == Species.Deer && a.id % 3 == 0 && world.Season == Season.Autumn && rig.Has("Attack_Headbutt"))
                foreach (var o in world.animals)
                    if (o != a && o.alive && o.species == Species.Deer && o.id % 3 == 0 && Vec2.SqrDist(o.pos, a.pos) < 25f)
                    {
                        Vector3 to = WorldView.ToWorld(world, o.pos) - pos; to.y = 0;
                        if (to.sqrMagnitude > 0.01f) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(to), Mathf.Clamp01(Time.deltaTime * 3f));
                        return "Attack_Headbutt";
                    }
            // the young play
            if (a.ageDays < 260 && ((Time.time * 0.11f + bst.idleSeed) % 4f) < 1.1f)
                return rig.Has("Gallop_Jump") ? "Gallop_Jump" : rig.Has("Jump_toIdle") ? "Jump_toIdle" : "Idle";
            // night: resting, head low
            if ((hour > 21.5f || hour < 5f) && rig.Has("Idle_Headlow")) return "Idle_Headlow";
            float cyc = (Time.time * 0.05f + bst.idleSeed) % 3f;
            if (bst.watching) return "Idle";          // head up, watching the people near
            return cyc < 1.8f ? "Eating" : cyc < 2.5f || !rig.Has("Idle_2") ? "Idle" : "Idle_2";
        }

        float IdleSpeed(Animal a)
        {
            float hour = world.HourOfDay;
            return hour > 21.5f || hour < 5f ? 0.45f : 1f;
        }

        /// <summary>After the clip: the head turns to watch someone near, the tail swishes at summer flies.</summary>
        static Material eyeshineWolf, eyeshineDeer;
        /// <summary>For the visual test: how many animals had shining eyes drawn.</summary>
        public static int EyesShown;
        public static Vector3 EyeAt;
        static Mesh eyeQuad;

        /// <summary>At night the eyes of wolves, foxes, dogs and deer catch the firelight and shine back.</summary>
        void Eyeshine(Beast b, Vector3 camPos)
        {
            bool shine = world.IsDark && b.rig.root.activeSelf && b.diedAt < 0f &&
                         (b.species == Species.Wolf || b.species == Species.Fox || b.species == Species.Dog || b.species == Species.Deer);
            // only eyes turned towards the light (the watcher) shine back
            if (shine) { Vector3 toCam = camPos - b.rig.root.transform.position; toCam.y = 0; shine = Vector3.Dot((b.rig.facing * Vector3.forward), toCam.normalized) > 0.25f; }
            if (!shine) { if (b.eyes != null && b.eyes.activeSelf) b.eyes.SetActive(false); return; }
            if (b.eyes == null)
            {
                eyeshineWolf ??= CityView.Glow(new Color(0.85f, 1f, 0.55f) * 1.3f);      // bright enough to catch, not so bright the bloom merges the pair
                eyeshineDeer ??= CityView.Glow(new Color(0.75f, 0.9f, 1f) * 1.1f);
                if (eyeQuad == null)
                {
                    eyeQuad = new Mesh { name = "EyeQuad" };
                    eyeQuad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
                    eyeQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                    eyeQuad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                    eyeQuad.RecalculateNormals();
                }
                b.eyes = new GameObject("Eyes");
                b.eyes.transform.SetParent(b.rig.root.transform, false);     // goes with the animal's body
                for (int i = 0; i < 2; i++)
                {
                    var e = new GameObject("eye" + i);
                    e.transform.SetParent(b.eyes.transform, false);
                    e.AddComponent<MeshFilter>().sharedMesh = eyeQuad;
                    var mr = e.AddComponent<MeshRenderer>(); mr.sharedMaterial = b.species == Species.Deer ? eyeshineDeer : eyeshineWolf;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                }
            }
            b.eyes.SetActive(true);
            float sc = (b.species == Species.Deer ? 1.25f : b.species == Species.Fox ? 0.7f : 1f) * Mathf.Clamp(b.rig.scale / Mathf.Max(0.001f, b.baseScale), 0.5f, 1.2f);
            Vector3 fwd = b.rig.facing * Vector3.forward, right = b.rig.facing * Vector3.right;
            Vector3 c = b.head != null ? b.head.position + fwd * 0.08f * sc + Vector3.up * 0.03f * sc
                                       : b.rig.root.transform.position + Vector3.up * 0.6f * sc + fwd * 0.55f * sc;     // no head bone found: about where the eyes are
            EyeAt = c;
            EyesShown++;
            Quaternion face = Quaternion.LookRotation(c - camPos);
            for (int i = 0; i < 2; i++)
            {
                var e = b.eyes.transform.GetChild(i);
                e.position = c + right * (i == 0 ? -0.05f : 0.05f) * sc - (c - camPos).normalized * 0.06f;      // just in front of the head
                e.rotation = face;
                e.localScale = Vector3.one * 0.03f * sc / Mathf.Max(0.001f, b.rig.root.transform.lossyScale.x);
            }
        }

        void BeastLife(Beast b, float t, Vector3 camPos)
        {
            if (b.rig.model == null || (b.rig.root.transform.position - camPos).sqrMagnitude > 60f * 60f) { if (b.eyes != null && b.eyes.activeSelf) b.eyes.SetActive(false); return; }
            if (!b.bonesFound)
            {
                b.bonesFound = true;
                b.head = FindDeep(b.rig.model, "Head"); b.neck = FindDeep(b.rig.model, "Neck2") ?? FindDeep(b.rig.model, "Neck1");
                b.tail = FindDeep(b.rig.model, "Tail1");
            }
            Eyeshine(b, camPos);
            string clip = b.rig.current;
            bool still = clip == "Idle" || clip == "Idle_2" || clip == "Eating" || clip == "Idle_Headlow";
            if (!still) b.drinking = false;
            b.watchLevel = Mathf.MoveTowards(b.watchLevel, b.watching && still && !b.drinking ? 1f : 0f, Time.deltaTime * 1.5f);
            if (b.watchLevel > 0.01f && b.head != null)
            {
                Vector3 fwd = b.rig.facing * Vector3.forward;
                Vector3 to = b.watch - b.head.position; to.y *= 0.4f;
                if (to.sqrMagnitude > 0.1f)
                {
                    float ang = Vector3.SignedAngle(new Vector3(fwd.x, 0, fwd.z), new Vector3(to.x, 0, to.z), Vector3.up);
                    ang = Mathf.Clamp(ang, -80f, 80f) * b.watchLevel;
                    if (b.neck != null) b.neck.rotation = Quaternion.AngleAxis(ang * 0.55f, Vector3.up) * b.neck.rotation;
                    b.head.rotation = Quaternion.AngleAxis(ang * 0.45f, Vector3.up) * b.head.rotation;
                }
            }
            // grooming and shaking off flies: every so often a standing animal turns its head back to nibble its flank,
            // or gives its head a quick shake
            if (still && !b.drinking && b.watchLevel < 0.05f && b.neck != null && b.head != null)
            {
                float gp = (t + b.idleSeed * 13f) % (31f + (b.idleSeed % 1f) * 20f);
                Vector3 up = b.rig.facing * Vector3.up, right = b.rig.facing * Vector3.right;
                if (gp < 2.6f || TestGroom)
                {
                    float k = TestGroom ? 1f : Mathf.Sin(Mathf.Clamp01(gp / 2.6f) * Mathf.PI);
                    float sideSign = ((int)(b.idleSeed * 10f) & 1) == 0 ? 1f : -1f;
                    b.neck.rotation = Quaternion.AngleAxis(70f * k * sideSign, up) * Quaternion.AngleAxis(18f * k, right) * b.neck.rotation;
                    b.head.rotation = Quaternion.AngleAxis(45f * k * sideSign, up) * Quaternion.AngleAxis(20f * k + Mathf.Sin(t * 14f) * 4f * k, right) * b.head.rotation;
                    Grooming++;
                }
                else if (gp > 14f && gp < 14.7f && b.species != Species.Fox)
                {
                    float k = 1f - (gp - 14f) / 0.7f;
                    b.head.rotation = Quaternion.AngleAxis(Mathf.Sin((gp - 14f) * 70f) * 22f * k, b.rig.facing * Vector3.forward) * b.head.rotation;
                    HeadShakes++;
                }
            }
            if (b.tail != null && world.Season != Season.Winter && (b.species == Species.Horse || b.species == Species.Aurochs || b.species == Species.Deer || b.species == Species.Goat))
            {
                float swish = Mathf.PerlinNoise(t * 0.4f, b.idleSeed * 5f);
                if (swish > 0.6f) b.tail.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 7f + b.idleSeed) * 35f * Mathf.Clamp01((swish - 0.6f) * 5f), b.rig.facing * Vector3.up) * b.tail.rotation;
            }
        }

        static float StrideOr(GameObject prefab, string clip, float fallback)
        {
            float m = MeasureStride(prefab, clip);
            return m > 0.15f && m < 30f ? m : fallback;
        }
        readonly Dictionary<int, Beast> beasts = new Dictionary<int, Beast>();

        /// <summary>Test: what an animal is drawn with (meshes, materials, rounding).</summary>
        public string TestBeastReport(int animalId)
        {
            if (!beasts.TryGetValue(animalId, out var b) || b.rig?.model == null) return "no beast";
            var sb = new System.Text.StringBuilder($"{b.species} prefab {b.prefab?.name} fades {(b.rig.fades != null)}; ");
            foreach (var r in b.rig.model.GetComponentsInChildren<Renderer>(true))
            {
                var m = (r as SkinnedMeshRenderer)?.sharedMesh;
                sb.Append($"{r.name} [{r.enabled}] mesh {m?.name} v{m?.vertexCount} sub{m?.subMeshCount} bs{m?.blendShapeCount} read {m?.isReadable} mats ");
                foreach (var mt in r.sharedMaterials) sb.Append($"{mt?.name}/{mt?.shader?.name} ");
                sb.Append("; ");
            }
            return sb.ToString();
        }

        /// <summary>Test: the drawn height of an animal in metres, measured from its posed mesh.</summary>
        public float TestBeastHeight(int animalId)
        {
            if (!beasts.TryGetValue(animalId, out var b) || b.rig?.root == null) return -1f;
            var root = b.rig.root.transform;
            return ModelHeight(b.rig.root) * root.lossyScale.y;      // ModelHeight works in the root's space, scales included
        }
        GameObject deerPrefab, stagPrefab, wolfPrefab, foxPrefab, koiPrefab, cardinalPrefab, parrotPrefab, alpacaPrefab, horsePrefab, bullPrefab, cowPrefab, dogPrefab;
        readonly Dictionary<GameObject, float> prefabScale = new Dictionary<GameObject, float>();
        float fishScale = 1f;

        void LoadAnimalPrefabs()
        {
            deerPrefab = Resources.Load<GameObject>("Art/Animals/Deer");
            stagPrefab = Resources.Load<GameObject>("Art/Animals/Stag");
            wolfPrefab = Resources.Load<GameObject>("Art/Animals/Wolf");
            foxPrefab = Resources.Load<GameObject>("Art/Animals/Fox");
            alpacaPrefab = Resources.Load<GameObject>("Art/Animals/Alpaca");
            horsePrefab = Resources.Load<GameObject>("Art/Animals/Horse");
            bullPrefab = Resources.Load<GameObject>("Art/Animals/Bull");
            cowPrefab = Resources.Load<GameObject>("Art/Animals/Cow");
            dogPrefab = Resources.Load<GameObject>("Art/Animals/Husky");
            koiPrefab = Resources.Load<GameObject>("Art/Fish/koi");
            cardinalPrefab = Resources.Load<GameObject>("Art/Fish/cardinal_fish");
            parrotPrefab = Resources.Load<GameObject>("Art/Fish/parrot_fish");
            if (koiPrefab != null)
            {
                var tmp = Instantiate(koiPrefab);
                var rs = tmp.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); fishScale = 0.45f / Mathf.Max(0.01f, Mathf.Max(bb.size.x, bb.size.z)); }
                Destroy(tmp);
            }
        }

        public static readonly System.Text.StringBuilder SizeLog = new System.Text.StringBuilder();

        float ScaleFor(GameObject prefab, float targetHeight)
        {
            if (prefab == null) return 1f;
            if (prefabScale.TryGetValue(prefab, out var s)) return s;
            var tmp = Instantiate(prefab);
            float mh = ModelHeight(tmp);
            s = targetHeight / mh;
            SizeLog.AppendLine($"{prefab.name}: model {mh:F3} -> scale {s:F4} for {targetHeight:F2} m");
            Destroy(tmp);
            prefabScale[prefab] = s;
            return s;
        }

        Beast MakeBeast(Animal a)
        {
            GameObject prefab; float h;
            switch (a.species)
            {
                case Species.Wolf: prefab = wolfPrefab; h = 0.95f; break;
                case Species.Fox: prefab = foxPrefab; h = 0.55f; break;
                case Species.Alpaca: prefab = alpacaPrefab; h = 1.75f; break;
                case Species.Horse: prefab = horsePrefab; h = 1.75f; break;
                case Species.Aurochs: { bool bull = a.id % 2 == 0; prefab = bull ? bullPrefab : cowPrefab; h = bull ? 1.85f : 1.6f; break; }
                case Species.Dog: prefab = dogPrefab; h = 0.7f; break;
                // the art set has no bear, boar or goat: they are drawn on the closest bodies we have, resized and recoloured
                case Species.Bear: prefab = dogPrefab; h = 1.35f; break;
                case Species.Boar: prefab = cowPrefab; h = 0.95f; break;
                case Species.Goat: prefab = deerPrefab; h = 0.95f; break;
                default:
                    bool stag = a.id % 3 == 0;
                    prefab = stag ? stagPrefab : deerPrefab; h = stag ? 1.95f : 1.55f; break;
            }
            var bst = new Beast { species = a.species, owned = a.ownerTribe >= 0, idleSeed = (a.id * 0.37f) % 7f, prefab = prefab, height = h };
            bst.rig = MakeRig(prefab, transform, a.species.ToString());
            bst.rig.root.AddComponent<AnimalTag>().animalId = a.id;
            { var col = bst.rig.root.AddComponent<BoxCollider>(); float hh = h; col.center = new Vector3(0, hh * 0.55f, 0); col.size = new Vector3(hh * 0.45f, hh * 0.8f, hh * 1.1f); }
            float protoH = prefab == dogPrefab ? 0.7f : prefab == cowPrefab ? 1.6f : prefab == deerPrefab ? 1.55f : h;
            bst.rig.scale = ScaleFor(prefab, protoH) * (h / protoH) * (0.9f + (a.id % 10) * 0.02f);
            bst.baseScale = bst.rig.scale;
            if (bst.rig.model != null)
            {
                bst.rig.model.localScale = Vector3.one * bst.rig.scale;
                DressInFur(bst);
                foreach (var r in bst.rig.model.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("Icosphere")) { r.enabled = false; continue; }
                    // Wild aurochs are dark brown-black; wild horses dun; herded cattle keep their patchy colours.
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        bool newKind = a.species == Species.Bear || a.species == Species.Boar || a.species == Species.Goat || a.species == Species.Deer;
                        if (mats[i] == null || (!newKind && !mats[i].name.StartsWith("Main"))) continue;
                        if (newKind && (mats[i].name.Contains("Eye") || mats[i].name.Contains("Black"))) continue;
                        Color? tint = null;
                        if (a.species == Species.Aurochs && a.ownerTribe < 0) tint = new Color(0.16f, 0.11f, 0.08f);
                        else if (a.species == Species.Horse && a.ownerTribe < 0) tint = new Color(0.62f, 0.5f, 0.34f);
                        else if (a.species == Species.Horse && sim.Bred(a) > 0.3f) tint = new[] { new Color(0.42f, 0.24f, 0.13f), new Color(0.6f, 0.34f, 0.16f), new Color(0.66f, 0.64f, 0.6f), new Color(0.13f, 0.11f, 0.1f) }[a.id % 4];      // bred horses: bay, chestnut, grey, black
                        else if (a.species == Species.Goat && sim.Bred(a) > 0.3f) tint = a.id % 2 == 0 ? new Color(0.92f, 0.9f, 0.86f) : new Color(0.35f, 0.27f, 0.2f);
                        else if (a.species == Species.Bear) tint = new Color(0.3f, 0.2f, 0.12f);
                        else if (a.species == Species.Boar) tint = new Color(0.18f, 0.14f, 0.11f);
                        else if (a.species == Species.Deer) tint = a.id % 4 == 0 ? new Color(0.5f, 0.36f, 0.24f) : new Color(0.6f, 0.4f, 0.24f);
                        else if (a.species == Species.Goat) tint = a.id % 3 == 0 ? new Color(0.85f, 0.83f, 0.78f) : new Color(0.55f, 0.45f, 0.35f);
                        else if (a.species == Species.Fox && mats[i].name == "Main") tint = new Color(0.78f, 0.4f, 0.16f);     // rufous, not the model's pillar-box red
                        else if (a.species == Species.Wolf) tint = a.id % 3 == 0 ? new Color(0.36f, 0.33f, 0.3f) : new Color(0.48f, 0.43f, 0.36f);   // grey with tan, not the model's near-white
                        if (a.species == Species.Fox && mats[i].name == "Grey") { var tpb = new MaterialPropertyBlock(); r.GetPropertyBlock(tpb, i); tpb.SetColor(ColorId, new Color(0.62f, 0.33f, 0.14f)); r.SetPropertyBlock(tpb, i); continue; }   // the brush is a fox's colour too
                        if (tint == null) continue;
                        bst.furTint = tint; bst.furTintAll = newKind;
                        var pb = new MaterialPropertyBlock(); r.GetPropertyBlock(pb, i);
                        pb.SetColor(ColorId, tint.Value * (mats[i].name == "Main_Light" ? 1.6f : 1f));
                        r.SetPropertyBlock(pb, i);
                    }
                }
            }
            return bst;
        }

        public static bool TestSuckle; public static int Suckling_Shown; public static Vector3 FirstSuckle;
        /// <summary>A young one in its first months goes to its mother now and then when both stand still: at her flank,
        /// turned the other way, head up under her belly to feed, tail flicking.</summary>
        void Suckling(Animal a, Beast bst, ref Vector3 pos, bool moving)
        {
            if (!a.alive || a.ageDays > 120f || moving || a.ownerTribe >= 0 && a.species != Species.Goat) { bst.suckle = Mathf.MoveTowards(bst.suckle, 0f, Time.deltaTime * 1.5f); return; }
            var mom = a.followCache;
            bool want = mom != null && mom.alive && beasts.TryGetValue(mom.id, out var mb) && mb.rig.visSpeed < 0.18f && mb.lie < 0.1f
                        && (TestSuckle || ((Time.time * 0.05f + bst.idleSeed) % 4f) < 1.3f) && world.HourOfDay > 5f && world.HourOfDay < 21.5f;
            Beast m2 = want ? beasts[mom.id] : null;
            if (m2 != null && (m2.rig.root.transform.position - pos).sqrMagnitude > 3f * 3f && !TestSuckle) { m2 = null; want = false; }
            bst.suckle = Mathf.MoveTowards(bst.suckle, want ? 1f : 0f, Time.deltaTime * 0.8f);
            if (bst.suckle < 0.01f || m2 == null) return;
            var mf = m2.rig.facing;
            float ms = m2.rig.scale / Mathf.Max(0.001f, m2.baseScale);
            float len = a.species == Species.Goat ? 0.5f : 0.85f;       // the mother's half length, roughly
            Quaternion yf = mf * Quaternion.Euler(0f, 165f, 0f);
            Vector3 udder = m2.rig.root.transform.position + mf * new Vector3(0.12f, 0f, -len * 0.45f) * ms;
            Vector3 at = udder - yf * Vector3.forward * len * 0.55f + mf * Vector3.right * 0.18f * ms;
            at.y = world.HeightAt(new Vec2(at.x, at.z));
            pos = Vector3.Lerp(pos, at, bst.suckle);
            bst.rig.facing = Quaternion.Slerp(bst.rig.facing, yf, bst.suckle);
            if (bst.suckle > 0.6f && bst.rig.Has("Idle")) bst.rig.Play("Idle", 1f);
            Suckling_Shown++; FirstSuckle = pos;
        }

        void UpdateBeast(Animal a, Beast bst, float dt)
        {
            Vec2 sp = Smoothed(-a.id, a.pos);
            var rig = bst.rig;
            bool runs = world.minute < a.fleeUntil || a.species == Species.Wolf;
            float aw = a.species == Species.Dog || a.species == Species.Wolf ? 1.6f : a.species == Species.Horse ? 1.7f : 1.3f;
            float af = runs ? (a.species == Species.Horse ? 14f : a.species == Species.Deer ? 12f : 9f) : 3.5f;
            Vector3 pos = Follow(rig, CaveRoute(rig, WorldView.ToWorld(world, sp)), dt, aw, af, 25f);
            pos = ObstacleMap.Resolve(pos, a.species == Species.Fox || a.species == Species.Dog ? 0.25f : 0.5f); rig.vis = pos;
            pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
            Vector3 delta = pos - rig.lastPos; delta.y = 0;
            float simSpeed = EvolutionGame.Instance.CurrentSpeed();
            float metersPerGameMinute = dt > 0 && simSpeed > 0 ? delta.magnitude / (dt * simSpeed) : 0f;
            if (delta.sqrMagnitude > 0.0004f) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(delta), Mathf.Clamp01(dt * 6f));
            rig.lastPos = pos;
            if (rig.visSpeed > 0.18f && rig.alpha > 0.5f && a.species != Species.Fox)
            {
                rig.stepAcc += delta.magnitude;
                float big = a.species == Species.Horse || a.species == Species.Aurochs ? 1f : 0.6f;
                if (rig.stepAcc > 0.5f * big) { rig.stepAcc = 0f; AudioManager.Instance?.Footstep(pos, big * 1.4f, rig.visSpeed > 3f); }
            }
            bool fleeing = world.minute < a.fleeUntil;
            bool moving = rig.visSpeed > 0.18f;
            float vs = rig.visSpeed;
            if (!a.alive) rig.Play("Death", 1f);
            else if (moving && (fleeing || metersPerGameMinute > (a.species == Species.Dog ? 120f : 50f) || vs > 3.2f)) rig.Play("Gallop", Mathf.Clamp(vs / (StrideOr(bst.prefab, "Gallop", 7f) * rig.scale), 0.3f, 3f));
            else if (moving) rig.Play("Walk", Mathf.Clamp(vs / (StrideOr(bst.prefab, "Walk", 1.4f) * rig.scale), 0.25f, 3f));
            else if (WantsToLie(a, bst, "Idle") && (rig.Has("Idle_Headlow") || rig.Has("HeadLow"))) rig.Play(rig.Has("Idle_Headlow") ? "Idle_Headlow" : "HeadLow", 0.4f);   // bedded down, chewing
            else rig.Play(IdleClip(a, bst, pos), IdleSpeed(a));
            BeastWeather(a, bst, dt, moving, Time.time);
            FurShells(a, bst);
            // the young are small and grow into their size over their first two years
            float grown = Mathf.Clamp01(a.ageDays / GrowDays(a.species));
            float young = 0.45f + 0.55f * Mathf.Sqrt(grown);
            if (a.ownerTribe >= 0) young *= 1f - sim.Bred(a) * (a.species == Species.Aurochs ? 0.18f : 0.07f);      // generations of breeding: smaller, gentler stock
            if (rig.model != null && Mathf.Abs(rig.scale - bst.baseScale * young) > 0.001f) { rig.scale = bst.baseScale * young; rig.model.localScale = Vector3.one * rig.scale; }
            // Follow the slope a little.
            Vector3 fwd = rig.facing * Vector3.forward;
            float hf = world.HeightAt(new Vec2(pos.x + fwd.x, pos.z + fwd.z)) - world.HeightAt(new Vec2(pos.x - fwd.x, pos.z - fwd.z));
            Vector3 side = rig.facing * Vector3.right;
            float hs = world.HeightAt(new Vec2(pos.x + side.x * 0.5f, pos.z + side.z * 0.5f)) - world.HeightAt(new Vec2(pos.x - side.x * 0.5f, pos.z - side.z * 0.5f));
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan2(hf, 2f) * Mathf.Rad2Deg * 0.7f, 0, -Mathf.Atan2(hs, 1f) * Mathf.Rad2Deg * 0.5f);
            // who is near: grazing animals lift their heads and watch people who come within 30 m (not their own herders)
            bst.watching = false;
            if (a.alive && a.ownerTribe < 0 && a.species != Species.Wolf && (pos - (Camera.main != null ? Camera.main.transform.position : pos)).sqrMagnitude < 70f * 70f)
            {
                float best = 30f * 30f;
                foreach (var op in sim.AliveNow)
                {
                    float d = Vec2.SqrDist(op.pos, a.pos);
                    if (d < best) { best = d; bst.watch = WorldView.ToWorld(world, op.pos, 1.4f); bst.watching = true; }
                }
            }
            bst.lie = Mathf.MoveTowards(bst.lie, !moving && WantsToLie(a, bst, rig.current) ? 1f : 0f, dt * 0.6f);
            if (bst.lie > 0.001f) { pos.y -= bst.lie * LieDepth(a.species) * (rig.scale / Mathf.Max(0.001f, bst.baseScale)); tilt = Quaternion.identity; }
            if (a.species == Species.Fox) FoxPounce(a, bst, ref pos, ref tilt, moving);
            Suckling(a, bst, ref pos, moving);
            if (!moving && a.alive && FedBy(a, pos, out var feeder))
            {
                // a child holding out food: turn to the hand and reach for it
                Vector3 tf = feeder - pos; tf.y = 0f;
                if (tf.sqrMagnitude > 0.01f) rig.facing = Quaternion.Slerp(rig.facing, Quaternion.LookRotation(tf), Mathf.Clamp01(dt * 3f));
                if (rig.Has("Idle")) rig.Play("Idle", 1f);
            }
            // the young at play: now and then they tear round in loops near where they stand, bucking as they go
            if (a.alive && a.ageDays < 260 && !moving && !fleeing && bst.lie < 0.01f && world.HourOfDay > 6.5f && world.HourOfDay < 19.5f
                && ((Time.time * 0.07f + bst.idleSeed) % 5f) < 1.6f && rig.Has("Gallop"))
            {
                float r = 3.2f + (a.id % 3) * 0.6f, w = 1.7f / r * 2.2f, ang = Time.time * w + bst.idleSeed * 3f;
                Vector3 off = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                Vector3 tang = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                pos += off; pos.y = world.HeightAt(new Vec2(pos.x, pos.z));
                rig.facing = Quaternion.LookRotation(tang);
                rig.Play("Gallop", 0.9f);
                YoungPlaying++;
            }
            rig.root.transform.SetPositionAndRotation(pos, rig.facing * tilt);
            ApplyAlpha(rig);
        }
        public static int YoungPlaying, Grooming, HeadShakes; public static bool TestGroom;

        // ------------------------------------------------------------ fish

        class FishGroup { public ResourceNode node; public List<(GameObject go, float phase, float radius, float speed)> fish = new List<(GameObject, float, float, float)>(); }
        readonly Dictionary<int, FishGroup> fishGroups = new Dictionary<int, FishGroup>();

        void UpdateFish(Vector3 cam)
        {
            var wv = EvolutionGame.Instance.WorldView;
            foreach (var n in world.nodes)
            {
                if (n.kind != NodeKind.FishShoal) continue;
                bool near = n.alive && n.amount >= 1 && (WorldView.ToWorld(world, n.pos) - cam).sqrMagnitude < 160f * 160f;
                if (!fishGroups.TryGetValue(n.id, out var g))
                {
                    if (!near) continue;
                    g = new FishGroup { node = n };
                    float level = wv.WaterLevelAt(n.pos);
                    if (float.IsNaN(level)) level = World.SeaLevel - 0.3f;
                    int count = Mathf.Clamp((int)(n.amount / 3) + 1, 1, 5);
                    for (int i = 0; i < count; i++)
                    {
                        var prefab = i % 3 == 0 ? koiPrefab : i % 3 == 1 ? cardinalPrefab : parrotPrefab;
                        if (prefab == null) continue;
                        var go = Instantiate(prefab, transform, false);
                        go.transform.localScale = Vector3.one * fishScale * Random.Range(0.8f, 1.3f);
                        var an = go.GetComponentInChildren<Animation>();
                        if (an != null) foreach (AnimationState st in an) if (st.name.EndsWith("Swimming_Normal")) { st.wrapMode = WrapMode.Loop; an.Play(st.name); }
                        go.transform.position = new Vector3(n.pos.x, level - 0.45f, n.pos.y);
                        g.fish.Add((go, Random.Range(0f, 6.28f), Random.Range(1.5f, 4f), Random.Range(0.4f, 0.9f)));
                    }
                    fishGroups[n.id] = g;
                }
                bool show = near;
                for (int i = 0; i < g.fish.Count; i++)
                {
                    var f = g.fish[i];
                    if (f.go.activeSelf != show) f.go.SetActive(show);
                    if (!show) continue;
                    float t = Time.time * f.speed + f.phase;
                    Vector3 c = new Vector3(n.pos.x, f.go.transform.position.y, n.pos.y);
                    Vector3 p = c + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * f.radius;
                    Vector3 dir = new Vector3(-Mathf.Sin(t), 0, Mathf.Cos(t));
                    f.go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                }
            }
        }

        // ------------------------------------------------------------ frame

        readonly List<int> remove = new List<int>();
        readonly HashSet<int> aliveAnimals = new HashSet<int>();
        Vector3 camPos;

        static readonly int DirtId = Shader.PropertyToID("_EvoDirt");

        public static long FarSkips;
        void Update()
        {
            if (sim == null) return;
            float dt = Time.unscaledDeltaTime;
            UpdateUmbrellas();
            var cam = Camera.main;
            camPos = cam != null ? cam.transform.position : Vector3.zero;
            float far2 = 1100f * 1100f;      // animals are drawn this far out (at 700 m a player saw none from the camp)
            {
                // earth on bare feet in the early ages: by the age of the people nearest the camera (towns are paved)
                float best = float.MaxValue; int eraNear = 0; var w = sim.world;
                foreach (var p in sim.people)
                {
                    if (!p.alive) continue;
                    var wp = new Vector3(p.pos.x, 0f, p.pos.y); float d = (wp.x - camPos.x) * (wp.x - camPos.x) + (wp.z - camPos.z) * (wp.z - camPos.z);
                    if (d < best && p.tribe >= 0 && p.tribe < sim.tribes.Count) { best = d; eraNear = (int)sim.tribes[p.tribe].era; }
                }
                Shader.SetGlobalFloat(DirtId, eraNear <= 0 ? 0.6f : eraNear == 1 ? 0.5f : eraNear == 2 ? 0.35f : eraNear == 3 ? 0.2f : eraNear == 4 ? 0.1f : 0f);
            }

            carriedBy.Clear();
            foreach (var p in sim.people)
                if (p.alive && p.AgeYears < 1.5f && p.motherId >= 0 && (!carriedBy.TryGetValue(p.motherId, out int other) || sim.Get(other).AgeYears > p.AgeYears))
                    carriedBy[p.motherId] = p.id;
            // a toddler crying for her is picked up, unless she already has a baby in her arms
            float tc = Time.time;
            foreach (var p in sim.people)
                if (p.alive && p.AgeYears >= 1.5f && p.AgeYears < 3.2f && p.motherId >= 0 && !carriedBy.ContainsKey(p.motherId) && p.id != TestHold && Crying(sim, p, tc))
                    carriedBy[p.motherId] = p.id;
            foreach (var p in sim.people)
            {
                if (!p.alive) continue;
                if (bodies.TryGetValue(p.id, out var grown) && (grown.female != BuiltFemale(p) || (grown.childKind != ChildKind(p))))
                {
                    // a girl of eleven gets the grown woman's body (until then the child's body has no breasts)
                    Vector3 keepPos = grown.rig.root.transform.position;
                    foreach (var pr in grown.props.Values) if (pr != null) Destroy(pr);
                    if (grown.swaddle != null) Destroy(grown.swaddle);
                    if (grown.steed != null) Destroy(grown.steed.Root);
                    if (grown.sled != null) Destroy(grown.sled);
                    Destroy(grown.rig.root); bodies.Remove(p.id);
                    var nb = MakeBody(p); bodies[p.id] = nb; nb.rig.lastPos = keepPos;
                }
                if (!bodies.TryGetValue(p.id, out var b)) { b = MakeBody(p); bodies[p.id] = b; b.rig.lastPos = WorldView.ToWorld(world, p.pos); }
                bool near = (WorldView.ToWorld(world, p.pos) - camPos).sqrMagnitude < far2;
                if (b.rig.root.activeSelf != near) b.rig.root.SetActive(near);
                if (!near && b.steed != null && b.steed.Root.activeSelf) b.steed.Root.SetActive(false);
                if (!near && b.sled != null && b.sled.activeSelf) b.sled.SetActive(false);
                if (near)
                {
                    // far off (over 300 m) a body is stepped every third frame only: nobody sees the difference there,
                    // and in the big ages there are thousands of them
                    float d2 = (b.rig.root.transform.position - camPos).sqrMagnitude;
                    if (d2 > 300f * 300f && ((Time.frameCount + p.id) % 3) != 0 && b.lag < 0.25f) { b.lag += dt; FarSkips++; }
                    else { UpdateBody(p, b, dt + b.lag); b.lag = 0f; }
                }
            }
            SeparateBodies(dt);
            remove.Clear();
            foreach (var kv in bodies)
            {
                var p = sim.Get(kv.Key);
                if (p == null || !p.alive)
                {
                    // Show the death, then leave the body for a short while.
                    kv.Value.rig.Play("Death01", 1f, 0.2f);
                    foreach (var pr in kv.Value.props.Values) pr.SetActive(false);
                    if (kv.Value.steed != null) kv.Value.steed.Root.SetActive(false);
                    kv.Value.deathTime = Time.time;
                    dying[kv.Key] = kv.Value;
                    remove.Add(kv.Key);
                }
            }
            foreach (var id in remove) bodies.Remove(id);
            remove.Clear();
            foreach (var kv in dying) if (Time.time - kv.Value.deathTime > 25f) { if (kv.Value.steed != null) Destroy(kv.Value.steed.Root); if (kv.Value.sled != null) Destroy(kv.Value.sled); Destroy(kv.Value.rig.root); remove.Add(kv.Key); }
            foreach (var id in remove) dying.Remove(id);

            foreach (var a in world.animals)
            {
                if (!a.alive) continue;
                if (beasts.TryGetValue(a.id, out var bst) && (bst.species != a.species || bst.owned != (a.ownerTribe >= 0))) { Destroy(bst.rig.root); beasts.Remove(a.id); bst = null; }   // a dog gone wild, a tamed herd
                if (bst == null) { bst = MakeBeast(a); bst.animalId = a.id; beasts[a.id] = bst; bst.rig.lastPos = WorldView.ToWorld(world, a.pos); }
                bool near = (WorldView.ToWorld(world, a.pos) - camPos).sqrMagnitude < far2;
                if (bst.rig.root.activeSelf != near) bst.rig.root.SetActive(near);
                if (near)
                {
                    float d2 = (bst.rig.root.transform.position - camPos).sqrMagnitude;
                    if (d2 > 300f * 300f && ((Time.frameCount + a.id) % 3) != 0 && bst.lag < 0.25f) { bst.lag += dt; FarSkips++; }
                    else { UpdateBeast(a, bst, dt + bst.lag); bst.lag = 0f; }
                }
            }
            SeparateBeasts(dt, camPos);
            remove.Clear();
            DeadBodies.Clear();
            aliveAnimals.Clear();
            foreach (var a in world.animals) if (a.alive) aliveAnimals.Add(a.id);
            foreach (var kv in beasts)
                if (!aliveAnimals.Contains(kv.Key))
                {
                    // A killed animal falls and lies where it died for a while (until it is cut up and carried home).
                    var bb = kv.Value;
                    if (bb.diedAt < 0f && bb.rig.root.activeSelf && (bb.rig.root.transform.position - camPos).sqrMagnitude < 300f * 300f)
                    {
                        bb.diedAt = Time.time;
                        bb.rig.Play("Death", 1f, 0.15f);
                        ApplyAlpha(bb.rig);
                        continue;
                    }
                    if (bb.diedAt >= 0f && (Time.time - bb.diedAt < 40f || CarcassAt(bb))) { DeadBodies.Add(bb.rig.root.transform.position); continue; }
                    Destroy(bb.rig.root); remove.Add(kv.Key);
                }
            foreach (var id in remove) beasts.Remove(id);

            UpdateFish(camPos);
            if (EvolutionGame.Instance.speedIndex != 0) UpdateProjectiles(dt);
        }

        public string DebugInfo()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"humanBaseHeight {humanBaseHeight:0.00}, bodies {bodies.Count}, beasts {beasts.Count}, extra clips {extraHumanClips.Count}");
            sb.AppendLine("strides: " + StrideReport);
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                sb.AppendLine($"  body {b.rig.root.name} pos {b.rig.root.transform.position} scale {b.rig.scale:0.000} clip {b.rig.current} active {b.rig.root.activeInHierarchy}");
                if (b.rig.model == null) { sb.AppendLine("    NO MODEL"); continue; }
                sb.AppendLine($"    rest: {b.rig.restDump}");
                sb.AppendLine($"    fixed scales: {b.rig.fixedScales.Count}; now: " + string.Join("; ", b.rig.fixedScales.ConvertAll(x => $"{x.t.name} {x.t.localScale}")));
                if (b.head != null) sb.AppendLine($"    head now {b.head.position} (root {b.rig.root.transform.position})");
                foreach (var r in b.rig.model.GetComponentsInChildren<Renderer>(true))
                    sb.AppendLine($"    {r.name} on={r.enabled && r.gameObject.activeInHierarchy} bounds {r.bounds.center} {r.bounds.size} mat {(r.sharedMaterial != null ? r.sharedMaterial.shader.name + "/" + (r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "notex") : "null")}");
            }
            int n = 0;
            foreach (var kv in beasts) { if (n++ > 3) break; sb.AppendLine($"  beast {kv.Value.species} pos {kv.Value.rig.root.transform.position} scale {kv.Value.rig.scale:0.000}"); }
            return sb.ToString();
        }

        void LateUpdate()
        {
            float t = Time.time;
            Vector3 camPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            // 1. after the clips: joint scales, baby proportions, breathing
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf) continue;
                b.rig.RestoreScales();
                if (b.babyBody)
                {
                    foreach (var (bt, lp) in b.babyBones) bt.localPosition = lp;
                    // the hips' height from the clip, scaled to the baby's (only when the clip wrote it this frame)
                    if (b.pelvis != null && b.pelvis.localPosition != b.pelvisLast) { b.pelvisLast = b.pelvis.localPosition * b.pelvisK; b.pelvis.localPosition = b.pelvisLast; }
                }
                if (b.head != null && b.headRest != Vector3.zero) b.head.localScale = b.headRest * (b.babyBody ? 1f : b.headScale);
                if (!b.babyBody) ChildLimbs(b);
                else if ((b.crawling || TestCrawl) && b.age < 1.1f && !b.carried) CrawlPose(b, t);
                var fp = sim.Get(kv.Key);
                if (fp != null && (b.rig.root.transform.position - camPos).sqrMagnitude < 30f * 30f) { UpdateFace(fp, b, t); Breath(kv.Key, b, t); if (fp.alive) CraftWork(fp, b, t); }
                if (b.spine != null)
                {
                    // Chest rises and falls: slow and deep in sleep, quicker when awake.
                    bool sleeping = b.rig.current == "LayToIdle";
                    float br = Mathf.Sin(t * (sleeping ? 1.3f : 1.9f) + kv.Key) * (sleeping ? 2.2f : 1.1f);
                    b.spine.rotation = Quaternion.AngleAxis(br, b.rig.facing * Vector3.right) * b.spine.rotation;
                }
            }
            SweepSites();
            Seats(camPos);
            Swaddles();
            // 2. carried babies sit exactly where the mother holds them (whatever the sitting clip does with the hips)
            foreach (var b in bodies.Values)
            {
                if (!b.carried || b.pelvis == null || !b.rig.root.activeSelf) continue;
                b.rig.root.transform.position += b.seat - b.pelvis.position;
            }
            // 2b. into the storm: heads down, a hand up against it
            foreach (var kv in bodies)
            {
                if (!kv.Value.rig.root.activeSelf) continue;
                var sp = sim.Get(kv.Key);
                if (sp != null && sp.alive) { StormPose(kv.Value, sp, t); if ((kv.Value.rig.root.transform.position - camPos).sqrMagnitude < 60f * 60f) { SnowPlay(sp, kv.Value, t); FeedAnimal(sp, kv.Value); } }
            }
            SwapFeeders();
            UpdateSnowballs();
            // 3. arms and heads: holding the baby, hand to mouth when eating and drinking, looking at the person talked to
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf || b.rig.current == "LayToIdle") continue;
                float sc = b.rig.scale;
                Quaternion f = b.rig.facing;
                if (b.babyMode == 3 && carriedBy.TryGetValue(kv.Key, out int cid) && bodies.TryGetValue(cid, out var cb) && cb.carried && cb.cradled)
                {
                    // nursing: her left hand under the baby's head, her right under its bottom
                    Vector3 headAt = cb.head != null ? cb.head.position : cb.seat + f * Vector3.left * 0.2f * sc;
                    TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, headAt - Vector3.up * 0.05f * sc + f * Vector3.forward * 0.02f * sc, f * Vector3.left + Vector3.down, 1f);
                    TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, cb.seat - Vector3.up * 0.04f * sc, f * Vector3.right + Vector3.down, 1f);
                    if (b.neck != null) b.neck.rotation = Quaternion.AngleAxis(20f, f * Vector3.right) * b.neck.rotation;      // looking down at it
                }
                else if (b.babyMode == 1 && carriedBy.TryGetValue(kv.Key, out int bid) && bodies.TryGetValue(bid, out var baby) && baby.carried)
                {
                    Vector3 under = baby.seat + f * new Vector3(0.02f, -0.03f, 0.02f) * sc;
                    Vector3 back = (baby.spine != null ? baby.spine.position : baby.seat + Vector3.up * 0.15f * sc) + f * new Vector3(0.06f, 0f, 0.05f) * sc;
                    TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, under, f * Vector3.left + Vector3.down, 1f);
                    TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, back, f * Vector3.right + Vector3.down, 1f);
                }
                else if (b.pain > 0.35f && b.spine != null && b.handL != null && b.rig.current != null && !b.rig.current.StartsWith("Sitting") && b.babyMode == 0)
                {
                    // holding the place that hurts
                    Vector3 hurt = b.spine.position + f * new Vector3(0.05f, -0.12f, 0.16f) * sc;
                    TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, hurt, f * Vector3.left + Vector3.down, Mathf.Clamp01((b.pain - 0.35f) * 3f));
                }
                else if (b.gesture == "wash" && b.head != null && b.handR != null && b.handL != null)
                {
                    // both hands cup water and bring it up to the face
                    float cyc = (t * 0.45f + kv.Key * 0.37f) % 1f;
                    float w = Mathf.Clamp01(Mathf.Sin(cyc * Mathf.PI * 2f) * 1.8f);
                    Vector3 face = b.head.position + f * Vector3.forward * 0.12f * sc - Vector3.up * 0.03f * sc;
                    Vector3 water = b.rig.root.transform.position + f * Vector3.forward * 0.5f * sc + Vector3.up * 0.05f;
                    TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, Vector3.Lerp(water, face, w) + f * Vector3.right * 0.05f * sc, f * Vector3.right + Vector3.down, 1f);
                    TwoBoneIK(b.upperArmL, b.lowerArmL, b.handL, Vector3.Lerp(water, face, w) + f * Vector3.left * 0.05f * sc, f * Vector3.left + Vector3.down, 1f);
                    if (b.neck != null) b.neck.rotation = Quaternion.AngleAxis(12f * w, f * Vector3.right) * b.neck.rotation;
                }
                else if ((b.gesture == "eat" || b.gesture == "drink") && b.head != null && b.handR != null)
                {
                    // Every few seconds the hand goes to the mouth (with food, or water scooped from the stream).
                    float cyc = (t * 0.33f + kv.Key * 0.37f) % 1f;
                    float w = Mathf.Clamp01(Mathf.Sin(cyc * Mathf.PI * 2f) * 1.6f);
                    Vector3 mouth = b.head.position + f * Vector3.forward * 0.11f * sc - Vector3.up * 0.06f * sc;
                    if (b.gesture == "drink")
                    {
                        Vector3 water = b.rig.root.transform.position + f * Vector3.forward * 0.45f * sc + Vector3.up * 0.05f;
                        TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, Vector3.Lerp(water, mouth, w), f * Vector3.right + Vector3.down, 1f);
                    }
                    else if (w > 0.01f) TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, mouth, f * Vector3.right + Vector3.down, w);
                    if (b.gesture == "drink" && b.neck != null) b.neck.rotation = Quaternion.AngleAxis(18f * (1f - w), f * Vector3.right) * b.neck.rotation;
                }
                // a mother rocking a crying child sways with it
                if (b.rocking && b.spine != null)
                {
                    float rk = Mathf.Sin(t * 2.4f + kv.Key) * (b.babyMode == 1 ? 6f : 4f);
                    b.spine.rotation = Quaternion.AngleAxis(rk, b.babyMode == 1 ? f * Vector3.forward : f * Vector3.right) * b.spine.rotation;
                }
                // a toddler's hand in a grown-up's: both arms reach to a point between them, at the toddler's head height
                if (b.handWith >= 0 && bodies.TryGetValue(b.handWith, out var gr) && gr.handL != null && b.handR != null && b.upperArmR != null && gr.upperArmL != null)
                {
                    Vector3 meet = Vector3.Lerp(b.upperArmR.position, gr.upperArmL.position, 0.5f);
                    meet.y = Mathf.Lerp(b.upperArmR.position.y, gr.upperArmL.position.y, 0.35f);
                    TwoBoneIK(gr.upperArmL, gr.lowerArmL, gr.handL, meet, gr.rig.facing * Vector3.left + Vector3.down, 1f);
                    TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, meet, b.rig.facing * Vector3.right + Vector3.down, 1f);
                }
                // a log on the shoulder: the right hand holds it
                if (b.props.TryGetValue("log", out var lg) && lg.activeSelf && b.babyMode == 0)
                    TwoBoneIK(b.upperArmR, b.lowerArmR, b.handR, lg.transform.position + lg.transform.forward * 0.2f + f * Vector3.right * 0.02f - Vector3.up * 0.06f, f * Vector3.right + Vector3.down, 1f);
                // old age: a stooped back and a forward-tilted head
                if (b.spine != null && b.age > 52f) b.spine.rotation = Quaternion.AngleAxis(Mathf.Clamp01((b.age - 52f) / 20f) * 14f, f * Vector3.right) * b.spine.rotation;
                // grief bows the head; cold makes the body shiver; fear hunches the shoulders
                var pb = sim.Get(kv.Key);
                if (b.neck != null && pb != null && pb.action != null && pb.action.kind == ActionKind.Bury && pb.action.arrived) b.neck.rotation = Quaternion.AngleAxis(24f, f * Vector3.right) * b.neck.rotation;
                if (b.neck != null && b.grief > 0.4f) b.neck.rotation = Quaternion.AngleAxis(22f * Mathf.Clamp01((b.grief - 0.4f) * 2.5f), f * Vector3.right) * b.neck.rotation;
                if (b.spine != null && b.cold > 0.35f) b.spine.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 38f + kv.Key) * 1.6f * Mathf.Clamp01((b.cold - 0.35f) * 3f), f * Vector3.forward) * b.spine.rotation;
                if (b.spine != null && b.fear > 0.5f) b.spine.rotation = Quaternion.AngleAxis(10f * Mathf.Clamp01((b.fear - 0.5f) * 2f), f * Vector3.right) * b.spine.rotation;
                TeachLook(sim.Get(kv.Key), b, t);
                WatchBirds(sim.Get(kv.Key), b, t);
                if (b.hasLook && b.head != null)
                {
                    Vector3 to = b.lookAt - b.head.position; to.y *= 0.5f;
                    Vector3 fwd = f * Vector3.forward;
                    if (to.sqrMagnitude > 0.05f && Vector3.Angle(fwd, to) < 75f)
                    {
                        var turn = Quaternion.FromToRotation(fwd, to.normalized);
                        b.head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.7f) * b.head.rotation;
                    }
                }
            }
            // 3b. the body on uneven ground: feet planted on the slope, hips lowered to the lower foot, leaning into
            // hills and turns, idle glances around
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf || b.carried) continue;
                if ((b.rig.root.transform.position - camPos).sqrMagnitude > 45f * 45f) continue;
                GroundBody(kv.Key, b, t);
            }
            // 4. warm clothes for the cold: a fur cloak over the shoulders in the early ages, a long wool coat in towns
            foreach (var kv in bodies) WinterWrap(kv.Key, kv.Value);
            HandsToFire(camPos);
            Musicians(camPos);
            Leaders();
            ShowingProps();
            Looks(camPos);
            Faces(camPos, Time.deltaTime);
            foreach (var b in beasts.Values) if (b.rig.root.activeSelf) { b.rig.RestoreScales(); BeastLife(b, t, camPos); WildLife(b, t, camPos); }
            for (int i = extras.Count - 1; i >= 0; i--) { if (extras[i].root == null) extras.RemoveAt(i); else if (extras[i].root.activeInHierarchy) extras[i].RestoreScales(); }
        }

        static bool Grounded(string clip) => clip != null && !clip.StartsWith("Sitting") && clip != "LayToIdle" && !clip.StartsWith("Swim")
            && clip != "Driving_Loop" && clip != "Death01" && clip != "Fixing_Kneeling" && !clip.StartsWith("Crouch") && clip != "Farm_Harvest" && clip != "Farm_PlantSeed";

        void GroundBody(int id, Body b, float t)
        {
            var rig = b.rig;
            float sc = rig.scale;
            Quaternion f = rig.facing;
            Vector3 root = rig.root.transform.position;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            // how fast the body is turning, for leaning into the turn
            float yaw = f.eulerAngles.y;
            float dyaw = Mathf.DeltaAngle(b.lastYaw, yaw); b.lastYaw = yaw;
            b.yawRate = Mathf.Lerp(b.yawRate, dt > 0f ? dyaw / dt : 0f, Mathf.Clamp01(dt * 6f));
            string clip = rig.current;
            bool upright = Grounded(clip);
            bool walking = clip == "Walk_Loop" || clip == "Walk_Carry_Loop" || clip == "Jog_Fwd_Loop" || clip == "Sprint_Loop" || clip == "Walk_Formal_Loop";

            // feet on the slope
            if (upright && b.pelvis != null && b.footL != null && b.footR != null)
            {
                float baseY = root.y;
                float oL = world.HeightAt(new Vec2(b.footL.position.x, b.footL.position.z)) - baseY;
                float oR = world.HeightAt(new Vec2(b.footR.position.x, b.footR.position.z)) - baseY;
                float lim = 0.32f * sc;
                oL = Mathf.Clamp(oL, -lim, lim); oR = Mathf.Clamp(oR, -lim, lim);
                float want = Mathf.Min(0f, Mathf.Min(oL, oR));
                b.pelvisDrop = Mathf.MoveTowards(b.pelvisDrop, want, dt * 0.8f);
                b.pelvis.position += Vector3.up * b.pelvisDrop;
                Vector3 knee = f * Vector3.forward;
                PlantFoot(b.thighL, b.calfL, b.footL, oL - b.pelvisDrop, knee);
                PlantFoot(b.thighR, b.calfR, b.footR, oR - b.pelvisDrop, knee);
            }
            else b.pelvisDrop = Mathf.MoveTowards(b.pelvisDrop, 0f, dt);

            // lean: forward going uphill and when running, back a little going down, into the turn
            if (b.spine != null && upright)
            {
                Vector3 fw = f * Vector3.forward;
                float slope = (world.HeightAt(new Vec2(root.x + fw.x * 0.7f, root.z + fw.z * 0.7f)) - world.HeightAt(new Vec2(root.x - fw.x * 0.7f, root.z - fw.z * 0.7f))) / 1.4f;
                float lean = walking ? Mathf.Clamp(slope * 28f, -6f, 12f) : 0f;
                if (clip == "Sprint_Loop") lean += 9f; else if (clip == "Jog_Fwd_Loop") lean += 4f;
                b.lean = Mathf.Lerp(b.lean, lean, Mathf.Clamp01(dt * 3f));
                float roll = walking ? Mathf.Clamp(-b.yawRate * (clip == "Sprint_Loop" ? 0.09f : 0.04f), -10f, 10f) : 0f;
                b.spine.rotation = Quaternion.AngleAxis(b.lean, f * Vector3.right) * Quaternion.AngleAxis(roll, f * Vector3.forward) * b.spine.rotation;
            }

            // standing about, people look around now and then
            if (!b.hasLook && b.head != null && (clip == "Idle_Loop" || clip == "Idle_FoldArms_Loop" || clip == "Idle_Torch_Loop" || clip == "Sitting_Idle_Loop"))
            {
                float n = Mathf.PerlinNoise(t * 0.12f, id * 0.731f);
                float glance = Mathf.Sign(n - 0.5f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(n - 0.5f) - 0.12f) * 4f)) * 40f;
                float nod = (Mathf.PerlinNoise(id * 0.37f, t * 0.09f) - 0.5f) * 14f;
                b.head.rotation = Quaternion.AngleAxis(glance, Vector3.up) * Quaternion.AngleAxis(nod, f * Vector3.right) * b.head.rotation;
            }
        }

        /// <summary>Raises one foot by <paramref name="up"/> metres with the leg bending at the knee, and tips it to lie on the slope.</summary>
        void PlantFoot(Transform thigh, Transform calf, Transform foot, float up, Vector3 kneeDir)
        {
            if (thigh == null || calf == null || foot == null) return;
            if (up > 0.003f) TwoBoneIK(thigh, calf, foot, foot.position + Vector3.up * up, kneeDir, 1f);
            // ground normal under the foot
            Vector3 fp = foot.position;
            float h0 = world.HeightAt(new Vec2(fp.x - 0.3f, fp.z)), h1 = world.HeightAt(new Vec2(fp.x + 0.3f, fp.z));
            float h2 = world.HeightAt(new Vec2(fp.x, fp.z - 0.3f)), h3 = world.HeightAt(new Vec2(fp.x, fp.z + 0.3f));
            Vector3 nrm = new Vector3(h0 - h1, 0.6f, h2 - h3).normalized;
            float onGround = Mathf.Clamp01(1f - (fp.y - world.HeightAt(new Vec2(fp.x, fp.z))) / 0.15f);    // only while the foot is down
            if (onGround > 0f) foot.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, nrm), 0.8f * onGround) * foot.rotation;
        }

        static Mesh wrapMesh;
        static Material coatMat;
        readonly MaterialPropertyBlock wrapProps = new MaterialPropertyBlock();

        /// <summary>A cloak shape hanging from the neck: narrow at the collar, over the shoulders (an oval, wider than
        /// deep) and flaring to the knees; both sides drawn. Origin at the neck, hanging down -y, front +z.</summary>
        static Mesh WrapMesh()
        {
            if (wrapMesh != null) return wrapMesh;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            // rings: (height, half width, half depth)
            var rings = new (float y, float w, float d)[] { (0.03f, 0.075f, 0.065f), (-0.05f, 0.2f, 0.12f), (-0.12f, 0.275f, 0.155f), (-0.35f, 0.285f, 0.17f), (-0.62f, 0.3f, 0.19f), (-0.92f, 0.33f, 0.22f) };
            const int SEG = 20;
            for (int side = 0; side < 2; side++)
            {
                int start = v.Count;
                for (int r = 0; r < rings.Length; r++)
                    for (int i = 0; i <= SEG; i++)
                    {
                        // leave the front open a little below the collar (a cloak, not a sack)
                        float a = Mathf.Lerp(0.28f, Mathf.PI * 2f - 0.28f, i / (float)SEG) + Mathf.PI * 0.5f;
                        var pnt = new Vector3(Mathf.Cos(a) * rings[r].w, rings[r].y, Mathf.Sin(a) * rings[r].d);
                        v.Add(pnt);
                        var nn = new Vector3(Mathf.Cos(a) / rings[r].w, 0.25f, Mathf.Sin(a) / rings[r].d).normalized;
                        n.Add(side == 0 ? nn : -nn);
                        uv.Add(new Vector2(i / (float)SEG * 2f, r / (float)(rings.Length - 1) * 1.5f));
                    }
                for (int r = 0; r < rings.Length - 1; r++)
                    for (int i = 0; i < SEG; i++)
                    {
                        int a0 = start + r * (SEG + 1) + i, b0 = a0 + SEG + 1;
                        if (side == 0) { tri.Add(a0); tri.Add(a0 + 1); tri.Add(b0); tri.Add(a0 + 1); tri.Add(b0 + 1); tri.Add(b0); }
                        else { tri.Add(a0); tri.Add(b0); tri.Add(a0 + 1); tri.Add(a0 + 1); tri.Add(b0); tri.Add(b0 + 1); }
                    }
            }
            wrapMesh = new Mesh { name = "Wrap" };
            wrapMesh.SetVertices(v); wrapMesh.SetNormals(n); wrapMesh.SetUVs(0, uv); wrapMesh.SetTriangles(tri, 0);
            wrapMesh.RecalculateBounds(); wrapMesh.RecalculateTangents();
            return wrapMesh;
        }

        /// <summary>Puts a warm wrap on someone outdoors in the cold (below 6 °C, or in winter) once their band makes
        /// clothes: hide and fur before the age of mills, a dark wool coat after. It hangs from the neck and turns with
        /// the body; off when lying down, sitting by the fire, or for babies.</summary>
        /// <summary>Shoulder joints apart, as a share of the height, on the grown-up body the cloak was made for.</summary>
        /// Measured on the first grown-up who wears it (0.2 until then).
        static float WrapShoulders = 0.2f; static bool wrapMeasured;
        public static float WrapShouldersNow => WrapShoulders;
        public static bool TestCold;      // for the visual test: everyone outside counts as cold
        public static int TestHold = -1;  // for the visual test: this toddler stands still
        public static bool TestNurse, TestHandInHand;     // for the visual test: a feed now; hand in hand even standing

        void WinterWrap(int id, Body b)
        {
            var p = sim.Get(id);
            int mode = 0;
            if (p != null && b.rig.root.activeSelf && b.neck != null && p.wearsClothes && p.Stage != LifeStage.Baby && !b.carried
                && b.rig.current != "LayToIdle" && !(b.rig.current ?? "").StartsWith("Sitting"))
            {
                bool cold = TestCold || world.Season == Season.Winter || world.TemperatureAt(p.pos) < 6f;
                if (cold)
                {
                    var tr = sim.TribeOf(p);
                    mode = tr != null && tr.era >= Era.MillsAndPrint ? 2 : 1;
                }
            }
            if (mode == 0) { if (b.wrap != null && b.wrap.activeSelf) b.wrap.SetActive(false); return; }
            if (b.wrap == null)
            {
                b.wrap = new GameObject("Wrap");
                b.wrap.transform.SetParent(b.rig.root.transform, true);
                b.wrap.AddComponent<MeshFilter>().sharedMesh = WrapMesh();
                b.wrap.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                b.wrapMode = -1;
            }
            if (b.wrapMode != mode)
            {
                b.wrapMode = mode;
                var r = b.wrap.GetComponent<MeshRenderer>();
                if (mode == 1) r.sharedMaterial = HideMaterial();
                else
                {
                    if (coatMat == null) { coatMat = new Material(Shader.Find("Standard")) { name = "Coat" }; coatMat.SetFloat("_Glossiness", 0.08f); }
                    r.sharedMaterial = coatMat;
                }
                wrapProps.Clear();
                Color[] coats = { new Color(0.12f, 0.12f, 0.14f), new Color(0.24f, 0.18f, 0.13f), new Color(0.16f, 0.19f, 0.28f), new Color(0.32f, 0.3f, 0.28f), new Color(0.35f, 0.12f, 0.1f) };
                wrapProps.SetColor(ColorId, mode == 1 ? new Color(0.62f, 0.5f, 0.38f) * (0.8f + (id % 4) * 0.08f) : coats[id % coats.Length]);
                r.SetPropertyBlock(wrapProps);
            }
            if (!b.wrap.activeSelf) b.wrap.SetActive(true);
            float h = b.rig.scale * humanBaseHeight / 1.75f;
            var f = b.rig.facing;
            b.wrap.transform.SetPositionAndRotation(b.neck.position - Vector3.up * 0.02f * h - f * Vector3.forward * 0.015f * h, Quaternion.Euler(0, f.eulerAngles.y, 0));
            if (b.babyBody && b.upperArmL != null && b.upperArmR != null)
            {
                // a child's own body: the cloak is cut to the shoulders and ends at the knee, the head being a bigger share
                float shoulders = Vector3.Distance(b.upperArmL.position, b.upperArmR.position);
                float neckH = b.neck.position.y - b.rig.root.transform.position.y;
                float wide = Mathf.Clamp(shoulders / (WrapShoulders * h), 0.55f, 1.15f);
                float tall = Mathf.Clamp(neckH / (0.85f * h) * 0.82f, 0.45f, 1f);
                b.wrap.transform.localScale = new Vector3(h * wide, h * tall, h * Mathf.Lerp(wide, 1f, 0.3f));
            }
            else
            {
                b.wrap.transform.localScale = Vector3.one * h * (p.AgeYears < 14 ? 0.9f : 1f);
                if (!wrapMeasured && p.AgeYears >= 20f && b.upperArmL != null && b.upperArmR != null && h > 0.5f)
                { WrapShoulders = Vector3.Distance(b.upperArmL.position, b.upperArmR.position) / h; wrapMeasured = true; }
            }
        }

        /// <summary>
        /// Analytic two-bone IK (shoulder-elbow-hand), independent of how the bones' axes are set up: the elbow bends
        /// towards the pole direction and the hand reaches the target (or as close as the arm allows).
        /// </summary>
        static void TwoBoneIK(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole, float weight)
        {
            if (upper == null || lower == null || hand == null || weight <= 0f) return;
            Vector3 a = upper.position, bpos = lower.position, c = hand.position;
            float la = Vector3.Distance(a, bpos), lb = Vector3.Distance(bpos, c);
            if (la < 1e-4f || lb < 1e-4f) return;
            target = Vector3.Lerp(c, target, weight);
            Vector3 d = target - a;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
            Vector3 dir = d.normalized;
            Vector3 p = Vector3.ProjectOnPlane(pole, dir);
            if (p.sqrMagnitude < 1e-6f) p = Vector3.ProjectOnPlane(bpos - a, dir);
            p.Normalize();
            float cosA = Mathf.Clamp((la * la + dist * dist - lb * lb) / (2f * la * dist), -1f, 1f);
            Vector3 elbow = a + (dir * cosA + p * Mathf.Sqrt(1f - cosA * cosA)) * la;
            upper.rotation = Quaternion.FromToRotation(bpos - a, elbow - a) * upper.rotation;
            Vector3 c2 = hand.position, b2 = lower.position;
            lower.rotation = Quaternion.FromToRotation(c2 - b2, a + dir * dist - b2) * lower.rotation;
        }

        /// <summary>Head position of a person for labels.</summary>
        public bool HeadPosition(Person p, out Vector3 pos)
        {
            pos = default;
            if (!bodies.TryGetValue(p.id, out var b) || !b.rig.root.activeSelf || b.rig.alpha < 0.5f) return false;
            pos = b.head != null ? b.head.position + Vector3.up * 0.35f : b.rig.root.transform.position + Vector3.up * 2f * b.rig.scale;
            return true;
        }

        /// <summary>Re-applies eye colour, skin, hair and clothes at once (after genes or marks changed).</summary>
        public void RefreshLooks(Person p)
        {
            if (!bodies.TryGetValue(p.id, out var b)) return;
            var em = EyeMaterial(EyeName(p));
            foreach (var e in b.eyes) { if (e == null) continue; var ms = e.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = em; e.sharedMaterials = ms; }
            b.lookKey = -1; b.skinVariant = "?";
            UpdateLooks(p, b);
        }

        /// <summary>Where the face is and which way the body faces (for close-up shots).</summary>
        public bool FaceView(Person p, out Vector3 face, out Vector3 forward)
        {
            face = default; forward = Vector3.forward;
            if (!bodies.TryGetValue(p.id, out var b) || b.head == null) return false;
            face = b.head.position + Vector3.up * 0.08f;
            forward = b.rig.root.transform.forward;
            return true;
        }
    }

    /// <summary>Re-applies a held pose each time the body is switched back on.</summary>
    /// <summary>Keeps a town-scene person in their clip (sitting, kneeling, dancing) each time the scene is shown again.</summary>
    public class ExtraClip : MonoBehaviour
    {
        public string clip; public float phase; public bool child;
        bool pending;
        void OnEnable() { pending = true; }      // (the Animation below starts its default clip as it wakes: play ours after it)
        void LateUpdate()
        {
            if (!pending) return;
            pending = false;
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv != null && !string.IsNullOrEmpty(clip)) cv.ReplayExtra(gameObject, clip, phase);
        }
    }

    public class HeldPose : MonoBehaviour
    {
        public string clip;
        bool started;
        void Start() { started = true; }
        void OnEnable()
        {
            if (!started) return;
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            cv?.HoldExtra(gameObject, clip);
        }
    }
}

namespace Evolution.Game
{
    /// <summary>Round twenty-six: whether a passer-by body is a woman (a woman's line is spoken by a woman).</summary>
    public class ExtraSex : MonoBehaviour { public bool female; }
}
