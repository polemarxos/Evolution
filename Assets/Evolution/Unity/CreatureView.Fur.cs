using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Animal coats: every animal is drawn with the fur shader (hair streaks along the body, a lighter belly,
    /// sheen at the edges) and, close to the camera, with layered fur shells so its outline is soft and hairy.</summary>
    public partial class CreatureView
    {
        const int FurLayers = 8;
        const float FurShellRange = 30f;
        static Shader furShader, shellShader;
        static readonly Dictionary<Material, Material> furMats = new Dictionary<Material, Material>();
        static readonly Dictionary<Mesh, Mesh> furBase = new Dictionary<Mesh, Mesh>();
        static readonly Dictionary<Mesh, Mesh> furShellMesh = new Dictionary<Mesh, Mesh>();
        static Material[] shellMats;
        static readonly int LenId = Shader.PropertyToID("_Len"), TintId = Shader.PropertyToID("_Tint"), HairId = Shader.PropertyToID("_HairScale"),
            BellyId = Shader.PropertyToID("_Belly"), TintAllId = Shader.PropertyToID("_TintAll"), TintLightId = Shader.PropertyToID("_TintLight");
        public static int FurShellsShown;

        static void FurLook(Species s, out float len, out float belly, out float hairs)
        {
            switch (s)
            {
                case Species.Fox: len = 0.03f; belly = 0.55f; hairs = 320f; break;
                case Species.Wolf: len = 0.04f; belly = 0.5f; hairs = 280f; break;
                case Species.Dog: len = 0.03f; belly = 0.45f; hairs = 300f; break;
                case Species.Bear: len = 0.06f; belly = 0f; hairs = 220f; break;
                case Species.Boar: len = 0.03f; belly = 0f; hairs = 200f; break;
                case Species.Goat: len = 0.035f; belly = 0.2f; hairs = 260f; break;
                case Species.Alpaca: len = 0.06f; belly = 0.1f; hairs = 240f; break;
                case Species.Deer: len = 0.012f; belly = 0.6f; hairs = 380f; break;
                case Species.Horse: len = 0.008f; belly = 0.15f; hairs = 420f; break;
                default: len = 0.015f; belly = 0.1f; hairs = 340f; break;   // aurochs
            }
        }

        static bool Bare(string matName) => matName.Contains("Eye") || matName.Contains("Black") || matName.Contains("Horn") || matName.Contains("Nose");

        /// <summary>Swap the coat materials for fur ones and give the meshes their bind-pose positions in uv3.</summary>
        void DressInFur(Beast bst)
        {
            if (bst.rig?.model == null) return;
            if (furShader == null) furShader = Shader.Find("Evolution/Fur");
            if (furShader == null) return;
            FurLook(bst.species, out _, out float belly, out float hairs);
            foreach (var smr in bst.rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name.StartsWith("Icosphere") || smr.sharedMesh == null) continue;
                var orig = smr.sharedMesh;
                if (!furBase.TryGetValue(orig, out var copy))
                {
                    copy = Instantiate(orig); copy.name = orig.name + " fur";
                    copy.SetUVs(3, new List<Vector3>(orig.vertices));
                    SmoothNormals(copy);
                    furBase[orig] = copy; furBase[copy] = copy;
                    furShellMesh[copy] = BuildShellMesh(copy, smr.sharedMaterials);
                }
                smr.sharedMesh = copy;
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || Bare(m.name) || m.shader == furShader) continue;
                    if (!furMats.TryGetValue(m, out var fm))
                    {
                        fm = new Material(furShader) { name = m.name, color = m.HasProperty("_Color") ? m.color : Color.white };
                        furMats[m] = fm;
                    }
                    mats[i] = fm;
                }
                smr.sharedMaterials = mats;
                var pb = new MaterialPropertyBlock();
                for (int i = 0; i < mats.Length; i++) { smr.GetPropertyBlock(pb, i); pb.SetFloat(BellyId, belly); pb.SetFloat(HairId, hairs); smr.SetPropertyBlock(pb, i); }
            }
        }

        /// <summary>The models are flat-shaded (every face its own normals), which reads as carved wood under a coat and
        /// splits the fur shells apart at every edge. Normals are averaged over vertices that share a position.</summary>
        static void SmoothNormals(Mesh m)
        {
            var v = m.vertices; var n = m.normals;
            if (n == null || n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; }
            float q = 1f / Mathf.Max(1e-6f, m.bounds.size.magnitude * 1e-4f);
            var sum = new Dictionary<Vector3Int, Vector3>();
            var key = new Vector3Int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                key[i] = new Vector3Int(Mathf.RoundToInt(v[i].x * q), Mathf.RoundToInt(v[i].y * q), Mathf.RoundToInt(v[i].z * q));
                sum.TryGetValue(key[i], out var acc); sum[key[i]] = acc + n[i];
            }
            var outN = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { var s2 = sum[key[i]]; outN[i] = s2.sqrMagnitude > 1e-12f ? s2.normalized : n[i]; }
            m.normals = outN;
        }

        /// <summary>One submesh of every furry part of the body, the coat colour in the vertex colours.</summary>
        static Mesh BuildShellMesh(Mesh src, Material[] mats)
        {
            var m = Instantiate(src); m.name = src.name + " shell";
            var cols = new Color[src.vertexCount];
            var tris = new List<int>();
            for (int sm = 0; sm < src.subMeshCount && sm < mats.Length; sm++)
            {
                var mat = mats[sm];
                if (mat == null || Bare(mat.name)) continue;
                var c = (mat.HasProperty("_Color") ? mat.color : Color.white).linear;
                c.a = mat.name == "Main" ? 1f : mat.name.StartsWith("Main_Light") ? 0.5f : 0.25f;
                var t = src.GetTriangles(sm);
                foreach (var vi in t) cols[vi] = c;
                tris.AddRange(t);
            }
            m.colors = cols;
            m.subMeshCount = 1;
            m.SetTriangles(tris, 0);
            return m;
        }

        /// <summary>The fur shells, made the first time the animal comes near the camera and shown only near it.</summary>
        void FurShells(Animal a, Beast bst)
        {
            var cam = Camera.main;
            bool near = cam != null && bst.rig?.root != null && bst.rig.alpha >= 0.999f && a.alive
                        && (bst.rig.root.transform.position - cam.transform.position).sqrMagnitude < FurShellRange * FurShellRange;
            if (near && bst.furShells == null)
            {
                if (shellShader == null) shellShader = Shader.Find("Evolution/FurShell");
                if (shellShader == null) return;
                if (shellMats == null)
                {
                    shellMats = new Material[FurLayers];
                    for (int i = 0; i < FurLayers; i++) { shellMats[i] = new Material(shellShader) { name = "FurShell" + i }; shellMats[i].SetFloat("_Layer", (i + 1f) / FurLayers); }
                }
                bst.furShells = new List<SkinnedMeshRenderer>();
                FurLook(bst.species, out float len, out _, out float hairs);
                foreach (var smr in bst.rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.name.StartsWith("Icosphere") || smr.sharedMesh == null || !furShellMesh.TryGetValue(smr.sharedMesh, out var shell)) continue;
                    var go = new GameObject("FurShell");
                    go.transform.SetParent(smr.transform.parent, false);
                    go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
                    var s2 = go.AddComponent<SkinnedMeshRenderer>();
                    s2.sharedMesh = shell; s2.bones = smr.bones; s2.rootBone = smr.rootBone; s2.localBounds = smr.localBounds;
                    s2.sharedMaterials = shellMats;      // more materials than submeshes: the one submesh is drawn once per layer
                    s2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var pb = new MaterialPropertyBlock();
                    pb.SetFloat(LenId, len); pb.SetFloat(HairId, hairs);
                    var tint = bst.furTint;
                    pb.SetColor(TintId, tint.HasValue ? new Color(tint.Value.r, tint.Value.g, tint.Value.b, 1f) : new Color(1, 1, 1, 0));
                    pb.SetFloat(TintAllId, bst.furTintAll || bst.species == Species.Fox ? 1f : 0f);     // the fox's grey brush is tinted like its coat
                    pb.SetFloat(TintLightId, bst.species == Species.Fox ? 0f : 1f);                        // its white chest stays white
                    s2.SetPropertyBlock(pb);
                    bst.furShells.Add(s2);
                }
            }
            if (bst.furShells == null || bst.furOn == near) return;
            bst.furOn = near;
            foreach (var s2 in bst.furShells) if (s2 != null) s2.enabled = near;
            FurShellsShown += near ? 1 : -1;
        }
    }
}
