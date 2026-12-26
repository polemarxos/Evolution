using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Who leads, seen: a chief's feathers or bone band, a king's or queen's crown. And when someone has found
    /// something new, the thing itself in their hands: a wheel turning, a pot, a bow, sparks.</summary>
    public partial class CreatureView
    {
        readonly Dictionary<int, (GameObject go, int kind)> insignia = new Dictionary<int, (GameObject, int)>();
        public static int Crowns, ChiefBands, ShowProps;
        static Material gold, feather, boneMat, ochreMat;

        void Leaders()
        {
            Crowns = 0; ChiefBands = 0;
            foreach (var kv in bodies)
            {
                var b = kv.Value; var p = sim.Get(kv.Key);
                int kind = 0;
                if (p != null && p.tribe >= 0 && p.tribe < sim.tribes.Count && b.rig.root.activeSelf && b.head != null && b.babyMode == 0)
                {
                    var t = sim.tribes[p.tribe];
                    if (t.leaderId == p.id) kind = t.rule == Rule.Kingdom ? 2 : t.rule == Rule.Chiefdom ? 1 : 0;
                }
                insignia.TryGetValue(kv.Key, out var ins);
                if (kind == 0) { if (ins.go != null && ins.go.activeSelf) ins.go.SetActive(false); continue; }
                if (ins.go == null || ins.kind != kind) { if (ins.go != null) Destroy(ins.go); ins = (kind == 2 ? MakeCrown() : MakeChiefBand(), kind); insignia[kv.Key] = ins; }
                ins.go.SetActive(true);
                float k = b.pelvis != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
                var fwd = b.rig.facing * Vector3.forward;
                ins.go.transform.position = b.head.position + Vector3.up * (kind == 2 ? 0.165f : 0.13f) * k - fwd * 0.012f * k;      // on top of the hair (the head joint is low in the skull)
                ins.go.transform.rotation = b.rig.facing;
                ins.go.transform.localScale = Vector3.one * k;
                if (kind == 2) Crowns++; else ChiefBands++;
            }
        }

        static void InsigniaMats()
        {
            if (gold != null) return;
            gold = new Material(Shader.Find("Standard")) { color = new Color(0.95f, 0.72f, 0.25f) }; gold.SetFloat("_Metallic", 0.9f); gold.SetFloat("_Glossiness", 0.7f);
            feather = new Material(Shader.Find("Standard")) { color = new Color(0.85f, 0.82f, 0.74f) }; feather.SetFloat("_Glossiness", 0.1f);
            boneMat = new Material(Shader.Find("Standard")) { color = new Color(0.82f, 0.76f, 0.62f) }; boneMat.SetFloat("_Glossiness", 0.25f);
            ochreMat = new Material(Shader.Find("Standard")) { color = new Color(0.62f, 0.22f, 0.12f) }; ochreMat.SetFloat("_Glossiness", 0.1f);
        }

        GameObject Part(GameObject root, PrimitiveType t, Material m, Vector3 pos, Vector3 sc, Vector3 eu)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.transform.localRotation = Quaternion.Euler(eu);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        GameObject MakeCrown()
        {
            InsigniaMats();
            var root = new GameObject("Crown"); root.transform.SetParent(transform, false);
            const int n = 12; const float R = 0.108f;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Sin(a) * R, 0f, Mathf.Cos(a) * R);
                Part(root, PrimitiveType.Cube, gold, at, new Vector3(0.062f, 0.035f, 0.012f), new Vector3(0, a * Mathf.Rad2Deg, 0));      // the band
                if (i % 2 == 0) Part(root, PrimitiveType.Cube, gold, at + Vector3.up * 0.035f, new Vector3(0.018f, 0.05f, 0.01f), new Vector3(0, a * Mathf.Rad2Deg, 45f));      // points
            }
            Part(root, PrimitiveType.Sphere, ochreMat, new Vector3(0, 0.005f, R), Vector3.one * 0.018f, default);      // a red stone at the front
            return root;
        }

        GameObject MakeChiefBand()
        {
            InsigniaMats();
            var root = new GameObject("Chief band"); root.transform.SetParent(transform, false);
            const int n = 14; const float R = 0.114f;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Part(root, PrimitiveType.Cube, ochreMat, new Vector3(Mathf.Sin(a) * R, 0f, Mathf.Cos(a) * R), new Vector3(0.055f, 0.022f, 0.01f), new Vector3(0, a * Mathf.Rad2Deg, 0));
            }
            // three feathers standing up at the back, and bone beads on the band
            for (int i = -1; i <= 1; i++)
                Part(root, PrimitiveType.Cube, feather, new Vector3(i * 0.03f, 0.07f, -R + 0.01f), new Vector3(0.018f, 0.14f, 0.004f), new Vector3(-12f, 0, i * 14f));
            for (int i = 0; i < 6; i++) { float a = (i - 2.5f) * 0.35f; Part(root, PrimitiveType.Sphere, boneMat, new Vector3(Mathf.Sin(a) * (R + 0.006f), 0f, Mathf.Cos(a) * (R + 0.006f)), Vector3.one * 0.016f, default); }
            return root;
        }

        /// <summary>A figure in stone: a passer-by's body, held still in its standing pose, every part in the same stone.</summary>
        public GameObject MakeStatue(Transform parent, int seed, bool female, int era, Material stone)
        {
            // pick a seed that gives the wanted sex (MakeExtra chooses it from the seed)
            int s = seed; for (int k = 0; k < 8 && (new System.Random(s).Next(2) == 0) != female; k++) s++;
            var go = MakeExtra(s, Mathf.Min(era, 4), parent);
            if (go == null) return null;
            HoldExtra(go, "Idle_Loop");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.SetPropertyBlock(null);
                var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = stone; r.sharedMaterials = mats;
            }
            go.transform.localScale = Vector3.one * 1.15f;      // a little larger than life
            go.name = "Statue";
            return go;
        }

        // ------------------------------------------------------------ the new thing, shown

        GameObject showProp; Idea showIdea; int showWho = -1;
        void ShowingProps()
        {
            ShowProps = 0;
            Showing sh = null;
            foreach (var s in sim.showings) if (sim.world.minute <= s.until) { sh = s; break; }
            if (sh == null || !bodies.TryGetValue(sh.who, out var b) || !b.rig.root.activeSelf)
            {
                if (showProp != null) showProp.SetActive(false);
                return;
            }
            if (showProp == null || showIdea != sh.idea || showWho != sh.who) { if (showProp != null) Destroy(showProp); showProp = MakeShowProp(sh.idea); showIdea = sh.idea; showWho = sh.who; }
            if (showProp == null) return;
            showProp.SetActive(true);
            float k = b.pelvis != null && b.head != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
            var fwd = b.rig.facing * Vector3.forward;
            var foot = b.rig.root.transform.position;
            bool held = sh.idea == Idea.Bow || sh.idea == Idea.Pottery || sh.idea == Idea.FiredClay || sh.idea == Idea.Writing || sh.idea == Idea.Music || sh.idea == Idea.Baking;
            showProp.transform.position = held ? foot + Vector3.up * 1.0f * k + fwd * 0.35f * k : foot + fwd * 0.9f * k;
            showProp.transform.rotation = b.rig.facing;
            showProp.transform.localScale = Vector3.one * (held ? k : 1f);
            if (sh.idea == Idea.Wheel) showProp.transform.GetChild(0).localRotation = Quaternion.Euler(Time.time * 140f, 0, 90f);      // it rolls on its axle
            ShowProps++;
        }

        GameObject MakeShowProp(Idea i)
        {
            InsigniaMats();
            var wood = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.6f, 0.42f, 0.25f), 0.2f);
            var clay = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.7f, 0.42f, 0.28f), 0.1f);
            var root = new GameObject("Shown " + i); root.transform.SetParent(transform, false);
            switch (i)
            {
                case Idea.Wheel:
                    {
                        var w = Part(root, PrimitiveType.Cylinder, wood, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.05f, 0.9f), new Vector3(0, 0, 90f));
                        for (int s = 0; s < 4; s++) Part(w, PrimitiveType.Cube, wood, Vector3.zero, new Vector3(0.95f, 1.4f, 0.08f), new Vector3(0, s * 45f, 0));
                        Part(root, PrimitiveType.Cylinder, wood, new Vector3(0, 0.45f, 0), new Vector3(0.06f, 0.4f, 0.06f), new Vector3(0, 0, 90f));
                        break;
                    }
                case Idea.Pottery: case Idea.FiredClay:
                    Part(root, PrimitiveType.Sphere, clay, Vector3.zero, new Vector3(0.24f, 0.22f, 0.24f), default);
                    Part(root, PrimitiveType.Cylinder, clay, new Vector3(0, 0.11f, 0), new Vector3(0.14f, 0.04f, 0.14f), default);
                    break;
                case Idea.Bow:
                    for (int s = -3; s <= 3; s++) Part(root, PrimitiveType.Cube, wood, new Vector3(0, s * 0.13f, -Mathf.Abs(s) * Mathf.Abs(s) * 0.012f), new Vector3(0.025f, 0.14f, 0.025f), new Vector3(s * 6f, 0, 0));
                    Part(root, PrimitiveType.Cube, feather, new Vector3(0, 0, -0.11f), new Vector3(0.004f, 0.9f, 0.004f), default);
                    break;
                case Idea.Boats: case Idea.Sail:
                    Part(root, PrimitiveType.Capsule, wood, new Vector3(0, 0.2f, 0), new Vector3(0.6f, 1.6f, 0.45f), new Vector3(90f, 0, 0));
                    if (i == Idea.Sail) { Part(root, PrimitiveType.Cylinder, wood, new Vector3(0, 1.2f, 0), new Vector3(0.05f, 1f, 0.05f), default); Part(root, PrimitiveType.Cube, feather, new Vector3(0, 1.3f, -0.1f), new Vector3(0.02f, 1.3f, 1f), default); }
                    break;
                case Idea.FireByFriction: case Idea.FireBySparks:
                    {
                        for (int s = 0; s < 4; s++) Part(root, PrimitiveType.Cylinder, wood, new Vector3(0, 0.06f, 0), new Vector3(0.05f, 0.25f, 0.05f), new Vector3(70f, s * 45f, 0));
                        var l = new GameObject("Flame light").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = Vector3.up * 0.4f;
                        l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 6f; l.intensity = 2.2f; l.gameObject.AddComponent<Flicker>().baseIntensity = 2.2f;
                        VillageView.Puff(root.transform, new Vector3(0, 0.25f, 0), 0.25f, new Color(1f, 0.55f, 0.15f, 0.9f), 18f);
                        break;
                    }
                case Idea.Smelting: case Idea.Bronze: case Idea.Metalwork:
                    Part(root, PrimitiveType.Cube, gold, new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.06f, 0.12f), default);
                    break;
                case Idea.Plough:
                    Part(root, PrimitiveType.Cube, wood, new Vector3(0, 0.35f, -0.5f), new Vector3(0.06f, 0.06f, 1.4f), new Vector3(-20f, 0, 0));
                    Part(root, PrimitiveType.Cube, wood, new Vector3(0, 0.12f, 0.15f), new Vector3(0.05f, 0.35f, 0.05f), new Vector3(30f, 0, 0));
                    break;
                default:
                    Destroy(root); return null;
            }
            return root;
        }
    }
}
