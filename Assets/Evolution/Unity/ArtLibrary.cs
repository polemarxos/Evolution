using System.Collections.Generic;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>A model with two levels of detail and its materials, ready for instanced drawing.</summary>
    public class VisualAsset
    {
        public string key;
        public Mesh[] lods = new Mesh[2];
        public Material[][] materials = new Material[2][];
        public float lod0Distance = 70f;
        public bool castShadows = true;
        public float baseScale = 1f;
        /// <summary>The model's own node rotation and scale inside the imported file (Blender files are Z-up and often in centimetres).</summary>
        public Matrix4x4 offset = Matrix4x4.identity;
        /// <summary>Trees stand on a thin trunk: only the trunk needs to touch the ground.</summary>
        public bool tree;
        /// <summary>Rocks, logs and stumps lie along the slope; plants and trees grow upright.</summary>
        public bool liesOnGround;
        float footprint = -1f;
        /// <summary>Half the width of the model on the ground at scale 1, in metres.</summary>
        public float Footprint
        {
            get
            {
                if (footprint >= 0f || lods[0] == null) return Mathf.Max(0f, footprint);
                var b = lods[0].bounds;
                var m = Matrix4x4.Scale(Vector3.one * baseScale) * offset;
                float x = 0f, z = 0f;
                for (int i = 0; i < 8; i++)
                {
                    var c = m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    x = Mathf.Max(x, Mathf.Abs(c.x)); z = Mathf.Max(z, Mathf.Abs(c.z));
                }
                footprint = Mathf.Min(x, z) * 0.5f + Mathf.Max(x, z) * 0.35f;
                return footprint;
            }
        }
    }

    /// <summary>
    /// Loads the downloaded art (Resources/Art) and builds materials with the game's own shaders.
    /// Trees and bushes were generated from scanned bark/leaf textures; rocks, logs and plants are decimated Poly Haven scans;
    /// people and animals come from Quaternius (CC0) with motion-captured animations.
    /// </summary>
    public static class ArtLibrary
    {
        static readonly Dictionary<string, VisualAsset> assets = new Dictionary<string, VisualAsset>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static Shader foliage, textured, lit;
        public static bool Loaded { get; private set; }

        public static Texture2D Tex(string path)
        {
            if (textures.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>(path);
            textures[path] = t;
            return t;
        }

        public static Material FoliageMat(string tex, Color tint, float wind = 1f, float windHeight = 0.25f, float cutoff = 0.4f, bool deciduous = false, bool grassy = false)
        {
            string key = $"F:{tex}:{tint}:{wind}:{windHeight}";
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(foliage) { enableInstancing = true, name = key };
            m.SetTexture("_MainTex", Tex(tex));
            m.SetColor("_Color", tint);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_WindHeight", windHeight);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Deciduous", deciduous ? 1f : 0f);
            m.SetFloat("_Grassy", grassy ? 1f : 0f);
            materials[key] = m;
            return m;
        }

        /// <summary>A lit, alpha-tested material for a generated picture (cave paintings).</summary>
        public static Material CutoutMat(Texture2D tex)
        {
            var m = new Material(foliage) { name = "Cutout_" + tex.name };
            m.SetTexture("_MainTex", tex);
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Wind", 0f);
            m.SetFloat("_Cutoff", 0.3f);
            m.SetFloat("_Deciduous", 0f);
            m.SetFloat("_Grassy", 0f);
            m.SetFloat("_Outdoor", 0f);      // its own colour: the person's snow and wet looks are set by its tint
            return m;
        }

        public static Material TexturedMat(string diff, string nor, Color tint, float smooth = 0.12f, bool twoSided = false)
        {
            string key = $"T:{diff}:{tint}:{smooth}:{twoSided}";
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(textured) { enableInstancing = true, name = key };
            m.SetTexture("_MainTex", Tex(diff));
            var n = nor != null ? Tex(nor) : null;
            if (n != null) m.SetTexture("_BumpMap", n);
            m.SetColor("_Color", tint);
            m.SetFloat("_Glossiness", smooth);
            // Generated branches are open tubes whose winding is not always consistent: draw both sides so no trunk vanishes.
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            materials[key] = m;
            return m;
        }

        public static Material ColorMat(Color c, float smooth = 0.12f)
        {
            string key = $"C:{c}:{smooth}";
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(lit) { enableInstancing = true, name = key };
            m.SetFloat("_UseVertexColor", 0f);
            m.SetColor("_Color", c);
            m.SetFloat("_Glossiness", smooth);
            materials[key] = m;
            return m;
        }

        // The leaf photos are a little yellow: pull them towards a deeper summer green.
        static readonly Color LeafGreen = new Color(0.8f, 0.9f, 0.68f, 1f);

        /// <summary>Material for one sub-mesh of a model, chosen by the material name Blender gave it.</summary>
        static Material MaterialFor(string matName, Color importedColor, Color tint, bool plant, float windHeight)
        {
            string n = matName.Replace(" (Instance)", "");
            int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);
            switch (n)
            {
                case "Bark": return TexturedMat("Art/Textures/bark_broad_diff", "Art/Textures/bark_broad_nor", tint, 0.05f, true);
                case "BarkFir": return TexturedMat("Art/Textures/bark_fir_diff", "Art/Textures/bark_fir_nor", tint, 0.05f, true);
                case "Leaves": return FoliageMat("Art/Textures/leafcard_broad", tint * LeafGreen, 1f, windHeight, 0.5f, true);
                case "Leaves2": return FoliageMat("Art/Textures/leafcard_broad2", tint * LeafGreen, 1f, windHeight, 0.5f, true);
                case "LeavesSmall": return FoliageMat("Art/Textures/leafcard_small", tint * LeafGreen, 0.8f, windHeight, 0.4f, true);
                case "Twig": return FoliageMat("Art/Textures/twig_fir", tint, 0.7f, windHeight * 0.8f);
                case "Berry": return ColorMat(new Color(0.42f, 0.04f, 0.06f), 0.45f);
                case "Apple": return ColorMat(importedColor * new Color(0.75f, 0.7f, 0.65f, 1f), 0.45f);
            }
            if (plant) return FoliageMat($"Art/Textures/{n}_diff", tint, 1f, windHeight, 0.35f, false, n.Contains("grass") || n.Contains("weed") || n.Contains("nettle") || n.Contains("fern"));
            return TexturedMat($"Art/Textures/{n}_diff", $"Art/Textures/{n}_nor", tint);
        }

        /// <summary>Loads a model (with _LOD0/_LOD1 children) once and caches it under a key.</summary>
        public static VisualAsset Get(string key, string resourcePath, Color tint, bool plant = false, float windHeight = 0.25f, float lod0Distance = 70f, bool shadows = true, float scale = 1f)
        {
            if (assets.TryGetValue(key, out var a)) return a;
            var prefab = Resources.Load<GameObject>(resourcePath);
            a = new VisualAsset { key = key, lod0Distance = lod0Distance, castShadows = shadows, baseScale = scale };
            if (prefab != null)
            {
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    int lod = mf.name.EndsWith("LOD1") ? 1 : 0;
                    if (a.lods[lod] != null) continue;
                    a.lods[lod] = mf.sharedMesh;
                    if (lod == 0 || a.lods[0] == null) a.offset = NodeMatrix(prefab.transform, mf.transform);
                    var mr = mf.GetComponent<MeshRenderer>();
                    var src = mr != null ? mr.sharedMaterials : new Material[0];
                    var mats = new Material[mf.sharedMesh.subMeshCount];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var sm = i < src.Length ? src[i] : null;
                        mats[i] = MaterialFor(sm != null ? sm.name : "x", sm != null && sm.HasProperty("_Color") ? sm.color : Color.gray, tint, plant, windHeight);
                    }
                    a.materials[lod] = mats;
                }
                if (a.lods[1] == null) { a.lods[1] = a.lods[0]; a.materials[1] = a.materials[0]; }
                if (a.lods[0] == null) { a.lods[0] = a.lods[1]; a.materials[0] = a.materials[1]; }
            }
            if (a.lods[0] == null) Debug.LogWarning("[Evolution] Missing art: " + resourcePath);
            assets[key] = a;
            return a;
        }

        /// <summary>Rotation and scale from the file's root down to a mesh node (position dropped: models sit on their own origin).</summary>
        public static Matrix4x4 NodeMatrix(Transform root, Transform node)
        {
            Matrix4x4 m = Matrix4x4.identity;
            for (var t = node; t != null && t != root; t = t.parent)
                m = Matrix4x4.TRS(t == node ? Vector3.zero : t.localPosition, t.localRotation, t.localScale) * m;
            m = Matrix4x4.TRS(Vector3.zero, root.localRotation, root.localScale) * m;
            return m;
        }

        public static void Init()
        {
            if (Loaded) return;
            foliage = Shader.Find("Evolution/Foliage");
            textured = Shader.Find("Evolution/Textured");
            lit = Shader.Find("Evolution/Lit");
            Loaded = true;
        }

        // ------------------------------------------------------------ catalogue

        static readonly Color White = Color.white;

        public static VisualAsset Broadleaf(int v) => TreeAsset(Get("broadleaf" + v, "Art/Trees/broadleaf" + v, White, false, 0.12f, 90f));
        public static VisualAsset Conifer(int v) => TreeAsset(Get("conifer" + v, "Art/Trees/conifer" + v, White, false, 0.08f, 90f));
        public static VisualAsset AppleTree(int v) => TreeAsset(Get("appletree" + v, "Art/Trees/appletree" + v, new Color(0.95f, 1f, 0.9f), false, 0.12f, 90f));
        static VisualAsset TreeAsset(VisualAsset a) { if (a != null) a.tree = true; return a; }
        public static VisualAsset Bush(string kind, int v) => Get(kind + v, $"Art/Trees/{kind}{v}", White, false, 0.6f, 45f);
        public static VisualAsset Plant(string name, float lod0 = 35f, bool shadows = false, Color? tint = null) => Get(name, "Art/Nature/" + name, tint ?? White, true, 1.5f, lod0, shadows);
        public static VisualAsset Rock(string name, Color tint, string keySuffix = "", float lod0 = 60f) { var a = Get(name + keySuffix, "Art/Nature/" + name, tint, false, 0f, lod0, true); if (a != null) a.liesOnGround = true; return a; }
    }
}
