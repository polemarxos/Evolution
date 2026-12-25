using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>The musicians at a feast: sitting by the fire with the instrument of their age, and the tune you hear.</summary>
    public partial class CreatureView
    {
        readonly Dictionary<int, (GameObject go, int kind)> instruments = new Dictionary<int, (GameObject, int)>();
        float nextTune; public static int Playing;

        static int InstrumentFor(string r) => r.Contains("drum") ? 0 : r.Contains("lyre") ? 1 : r.Contains("fiddle") ? 2 : r.Contains("accordion") ? 3 : r.Contains("guitar") ? 4 : 5;

        void Musicians(Vector3 camPos)
        {
            Playing = 0;
            Vector3 heard = Vector3.zero; int kindHeard = 0;
            foreach (var kv in bodies)
            {
                var b = kv.Value; var p = sim.Get(kv.Key);
                bool plays = p != null && b.rig.root.activeSelf && p.action.kind == ActionKind.Dance && p.action.arrived && p.action.reason != null && p.action.reason.StartsWith("I play");
                instruments.TryGetValue(kv.Key, out var ins);
                if (!plays) { if (ins.go != null && ins.go.activeSelf) ins.go.SetActive(false); continue; }
                int kind = InstrumentFor(p.action.reason);
                if (ins.go == null || ins.kind != kind) { if (ins.go != null) Destroy(ins.go); ins = (MakeInstrument(kind, b.rig.root.transform), kind); instruments[kv.Key] = ins; }
                ins.go.SetActive(true);
                // held in front of the chest, a little swaying
                float k = b.pelvis != null && b.head != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
                var chest = b.upperArmL != null && b.upperArmR != null ? (b.upperArmL.position + b.upperArmR.position) * 0.5f : b.rig.root.transform.position + Vector3.up * 1.0f;
                var fwd = b.rig.facing * Vector3.forward;
                ins.go.transform.position = chest + fwd * 0.28f * k - Vector3.up * (kind == 0 ? 0.42f : 0.18f) * k;
                ins.go.transform.rotation = b.rig.facing * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2.2f + p.id) * 4f);
                ins.go.transform.localScale = Vector3.one * k;
                Playing++;
                if ((b.rig.root.transform.position - camPos).sqrMagnitude < 60f * 60f) { heard = b.rig.root.transform.position; kindHeard = kind; }
            }
            if (heard != Vector3.zero && Time.time > nextTune)
            {
                nextTune = Time.time + 2.9f;
                AudioManager.Instance?.PlaySynthAt(SfxSynth.Tune(kindHeard, Random.Range(0, 3)), heard + Vector3.up, 0.45f, 1f, 70f);
            }
        }

        static Material insWood, insDark, insGlow;
        GameObject MakeInstrument(int kind, Transform parent)
        {
            if (insWood == null)
            {
                insWood = StructureVisuals.Mat("rough_wood", 0.6f, new Color(0.62f, 0.4f, 0.22f), 0.35f);
                insDark = StructureVisuals.Mat("clay_plaster", 2f, new Color(0.12f, 0.1f, 0.09f), 0.4f);
                insGlow = CityView.Glow(new Color(0.4f, 0.8f, 1f) * 3f);
            }
            var root = new GameObject("Instrument");
            root.transform.SetParent(transform, false);
            GameObject P(PrimitiveType t, Material m, Vector3 pos, Vector3 sc, Vector3 eu)
            {
                var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.transform.localRotation = Quaternion.Euler(eu);
                g.GetComponent<Renderer>().sharedMaterial = m; return g;
            }
            var skin = StructureVisuals.Mat("clay_plaster", 1f, new Color(0.85f, 0.75f, 0.58f));
            switch (kind)
            {
                case 0: P(PrimitiveType.Cylinder, insWood, Vector3.zero, new Vector3(0.32f, 0.14f, 0.32f), default); P(PrimitiveType.Cylinder, skin, new Vector3(0, 0.145f, 0), new Vector3(0.31f, 0.005f, 0.31f), default); break;      // a skin drum on the knees
                case 1: P(PrimitiveType.Cube, insWood, new Vector3(-0.1f, 0.1f, 0), new Vector3(0.03f, 0.32f, 0.03f), new Vector3(0, 0, 12)); P(PrimitiveType.Cube, insWood, new Vector3(0.1f, 0.1f, 0), new Vector3(0.03f, 0.32f, 0.03f), new Vector3(0, 0, -12)); P(PrimitiveType.Cube, insWood, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.03f, 0.03f), default); P(PrimitiveType.Sphere, insWood, new Vector3(0, -0.06f, 0), new Vector3(0.22f, 0.12f, 0.08f), default); break;      // lyre
                case 2: P(PrimitiveType.Sphere, insWood, new Vector3(0.05f, 0.1f, 0), new Vector3(0.2f, 0.3f, 0.07f), new Vector3(0, 0, 50)); P(PrimitiveType.Cube, insDark, new Vector3(0.2f, 0.25f, 0), new Vector3(0.03f, 0.25f, 0.02f), new Vector3(0, 0, 50)); P(PrimitiveType.Cylinder, insWood, new Vector3(-0.05f, 0.18f, 0.06f), new Vector3(0.01f, 0.3f, 0.01f), new Vector3(0, 0, -40)); break;      // fiddle and bow
                case 3: P(PrimitiveType.Cube, insDark, new Vector3(-0.17f, 0, 0), new Vector3(0.08f, 0.28f, 0.2f), default); P(PrimitiveType.Cube, insDark, new Vector3(0.17f, 0, 0), new Vector3(0.08f, 0.28f, 0.2f), default); P(PrimitiveType.Cube, StructureVisuals.Mat("clay_plaster", 2f, new Color(0.7f, 0.15f, 0.12f)), Vector3.zero, new Vector3(0.26f, 0.26f, 0.19f), default); break;      // accordion
                case 4: P(PrimitiveType.Sphere, insWood, new Vector3(-0.05f, 0, 0), new Vector3(0.34f, 0.12f, 0.26f), new Vector3(0, 0, 0)); P(PrimitiveType.Cube, insDark, new Vector3(0.3f, 0.02f, 0), new Vector3(0.42f, 0.03f, 0.05f), new Vector3(0, 0, 15)); break;      // guitar
                default: for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, insGlow, new Vector3(0, 0.1f, -0.12f + i * 0.06f), new Vector3(0.3f, 0.006f, 0.006f), default); P(PrimitiveType.Cube, insDark, new Vector3(0, 0.04f, 0), new Vector3(0.34f, 0.03f, 0.32f), default); break;      // light-strings
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }
    }
}
