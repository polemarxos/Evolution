using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Evolution.EditorTools
{
    /// <summary>
    /// Copies the extra clips of Quaternius' Universal Animation Library 1 and 2 into legacy clips for the people.
    /// The libraries store bone positions in other units than the people's own file, so every position curve is
    /// scaled by the measured ratio of the pelvis height in a clip both files share (Walk_Loop); the top "Armature"
    /// node is left to the model's own rest transform.
    /// </summary>
    public static class AnimRetarget
    {
        const string OutDir = "Assets/Evolution/Resources/Art/Humans/Anim/Clips";
        static readonly string[] Sources = { "Assets/Evolution/ArtSource/Anim/UAL1.fbx", "Assets/Evolution/ArtSource/Anim/UAL2.fbx" };
        const string Target = "Assets/Evolution/Resources/Art/Humans/Male.fbx";

        static string Base(string n) { int bar = n.LastIndexOf('|'); return bar >= 0 ? n.Substring(bar + 1) : n; }

        static List<AnimationClip> Clips(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();

        static Vector3 PelvisAt0(AnimationClip c, out string path)
        {
            path = null;
            var v = Vector3.zero;
            foreach (var b in AnimationUtility.GetCurveBindings(c))
            {
                if (!b.path.EndsWith("/pelvis") || !b.propertyName.StartsWith("m_LocalPosition")) continue;
                path = b.path;
                float x = AnimationUtility.GetEditorCurve(c, b).Evaluate(0f);
                if (b.propertyName.EndsWith(".x")) v.x = x; else if (b.propertyName.EndsWith(".y")) v.y = x; else v.z = x;
            }
            return v;
        }

        [MenuItem("Evolution/Rebuild extra animations")]
        public static void Run() => Ensure(true);

        public static void Ensure(bool force = false)
        {
            if (!force && Directory.Exists(OutDir) && Directory.GetFiles(OutDir, "*.anim").Length > 20) return;
            var mine = Clips(Target);
            if (mine.Count == 0) { Debug.LogWarning("[AnimRetarget] people's clips not found"); return; }
            var have = new HashSet<string>(mine.Select(c => Base(c.name)));
            Directory.CreateDirectory(OutDir);
            float lastK = 0.01f;
            int made = 0;
            foreach (var src in Sources)
            {
                var clips = Clips(src);
                // Measure the unit ratio on a clip both files have (Walk_Loop in UAL1; Walk_Carry_Loop, Consume... in UAL2).
                float k = -1f; string via = "";
                foreach (var shared in new[] { "Walk_Loop", "Walk_Carry_Loop", "Consume", "Idle_FoldArms_Loop", "Yes", "TreeChopping_Loop" })
                {
                    var theirs = clips.FirstOrDefault(c => Base(c.name) == shared);
                    var mineC = mine.FirstOrDefault(c => Base(c.name) == shared);
                    if (theirs == null || mineC == null) continue;
                    Vector3 tp = PelvisAt0(theirs, out _), mp = PelvisAt0(mineC, out _);
                    if (tp.magnitude < 1e-5f || mp.magnitude < 1e-5f) continue;
                    k = mp.magnitude / tp.magnitude; via = shared; break;
                }
                if (k <= 0f) { k = lastK; via = "previous library"; }
                lastK = k;
                Debug.Log($"[AnimRetarget] {Path.GetFileName(src)}: {clips.Count} clips, position scale {k} (measured on {via})");
                foreach (var c in clips)
                {
                    string b = Base(c.name);
                    if (have.Contains(b) || b.Contains("TPose") || b.StartsWith("Pistol") || b.StartsWith("Spell") || b.StartsWith("Zombie") || b.StartsWith("Shield") || b.StartsWith("Ninja") || b.StartsWith("Slide") || b.StartsWith("Melee") || b.StartsWith("Sword_") || b.Contains("Phone") || b.StartsWith("Driving")) continue;
                    var nc = new AnimationClip { name = b, legacy = true, frameRate = c.frameRate };
                    foreach (var bind in AnimationUtility.GetCurveBindings(c))
                    {
                        if (bind.path == "Armature" || bind.path == "") continue;
                        if (bind.propertyName.StartsWith("m_LocalScale")) continue;
                        var curve = AnimationUtility.GetEditorCurve(c, bind);
                        if (bind.propertyName.StartsWith("m_LocalPosition") && Mathf.Abs(k - 1f) > 1e-3f)
                        {
                            var keys = curve.keys;
                            for (int i = 0; i < keys.Length; i++) { keys[i].value *= k; keys[i].inTangent *= k; keys[i].outTangent *= k; }
                            curve.keys = keys;
                        }
                        AnimationUtility.SetEditorCurve(nc, bind, curve);
                    }
                    string outPath = $"{OutDir}/{b}.anim";
                    AssetDatabase.DeleteAsset(outPath);
                    AssetDatabase.CreateAsset(nc, outPath);
                    have.Add(b);
                    made++;
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AnimRetarget] made {made} clips");
        }
    }
}
