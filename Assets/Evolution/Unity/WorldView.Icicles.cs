using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Icicles along the eaves of the buildings near the watcher in a hard frost with snow lying: they grow
    /// from the lowest edge of each roof, longer where the snow melts by day and freezes again at night, and drop
    /// away in the thaw.</summary>
    public partial class WorldView
    {
        readonly Dictionary<int, GameObject> icicles = new Dictionary<int, GameObject>();
        Material iceMat; Mesh icicleMesh;
        float icicleScan, iceGrow;
        public static bool TestIcicles; public static int IcicleHouses; public static Vector3 FirstIcicles;

        void UpdateIcicles()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float temp = world.TemperatureAt(new Vec2(cam.transform.position.x, cam.transform.position.z));
            bool cold = TestIcicles || (world.snow > 0.3f && temp < -1f);
            iceGrow = Mathf.MoveTowards(iceGrow, cold ? 1f : 0f, Time.deltaTime * (cold ? 0.02f : 0.05f) * Mathf.Max(0.1f, EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 1f));
            if (TestIcicles) iceGrow = 1f;
            if (TestIcicles && IcicleHouses == 0) icicleScan = 0f;
            icicleScan -= Time.deltaTime;
            if (icicleScan > 0f) { Scale(); return; }
            icicleScan = 2f;
            IcicleHouses = 0; IcicleNear = 0; IcicleWhy = "";
            var gone = new List<int>();
            foreach (var kv in icicles) if (kv.Value == null || !structureObjects.ContainsKey(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone) { if (icicles[id] != null) Destroy(icicles[id]); icicles.Remove(id); }
            if (iceGrow <= 0.01f) { foreach (var kv in icicles) if (kv.Value != null) kv.Value.SetActive(false); return; }
            foreach (var kv in structureObjects)
            {
                var go = kv.Value;
                if (go == null) continue;
                bool near = (go.transform.position - cam.transform.position).sqrMagnitude < 70f * 70f;
                icicles.TryGetValue(kv.Key, out var ic);
                if (!near) { if (ic != null) ic.SetActive(false); continue; }
                IcicleNear++;
                if (ic == null) { ic = MakeIcicles(go, kv.Key); icicles[kv.Key] = ic; }
                if (ic == null) continue;
                if (!ic.activeSelf) ic.SetActive(true);
                IcicleHouses++; FirstIcicles = ic.transform.position;
            }
            Scale();
        }

        void Scale()
        {
            foreach (var kv in icicles) if (kv.Value != null && kv.Value.activeSelf) kv.Value.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, iceGrow), 1f);
        }

        /// <summary>One mesh of icicles under the lowest edge of every roof part of a building (null if it has none).</summary>
        public static int IcicleNear; public static string IcicleWhy = "";
        /// <summary>For the visual test: the nearest building with a pitched roof part.</summary>
        public bool NearestRoofed(Vector3 from, out Vector3 at)
        {
            at = default; float best = float.MaxValue;
            foreach (var kv in structureObjects)
            {
                var go = kv.Value; if (go == null) continue;
                bool roofed = false;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) if (mf.gameObject.name == "Roof") { roofed = true; break; }
                if (!roofed) continue;
                float d = (go.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; at = go.transform.position; }
            }
            return best < float.MaxValue;
        }
        GameObject MakeIcicles(GameObject building, int seed)
        {
            return MakeIciclesInner(building, seed);
        }
        GameObject MakeIciclesInner(GameObject building, int seed)
        {
            if (iceMat == null)
            {
                iceMat = new Material(Shader.Find("Standard")) { name = "Ice", color = new Color(0.82f, 0.9f, 0.97f, 1f) };
                iceMat.SetFloat("_Glossiness", 0.92f); iceMat.SetFloat("_Metallic", 0.1f);
                icicleMesh = Cone();
            }
            var rnd = new System.Random(seed * 13 + 5);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            var cv = icicleMesh.vertices; var cn = icicleMesh.normals; var ct = icicleMesh.triangles;
            Transform bt = building.transform;
            Vector3 hang = Vector3.zero; int hangs = 0; int roofs = 0, flat = 0, big = 0, parts = 0;
            foreach (var mf in building.GetComponentsInChildren<MeshFilter>())
            {
                parts++;
                if (mf.gameObject.name != "Roof" || mf.sharedMesh == null) continue;
                roofs++;
                var mv = mf.sharedMesh.vertices;
                if (mv.Length == 0 || mv.Length > 4000) { big++; continue; }
                // the roof's lowest edge, in the building's frame
                var pts = new List<Vector3>();
                float minY = float.MaxValue;
                var world = new Vector3[mv.Length];
                for (int i = 0; i < mv.Length; i++) { world[i] = bt.InverseTransformPoint(mf.transform.TransformPoint(mv[i])); minY = Mathf.Min(minY, world[i].y); }
                foreach (var p in world) if (p.y < minY + 0.06f) pts.Add(p);
                if (pts.Count < 2 || pts.Count == world.Length || pts.Count > 200) { flat++; continue; }      // a flat roof has no eave to drip from
                // along each pair of neighbouring eave points, icicles every 15-30 cm
                pts.Sort((a, b) => Mathf.Atan2(a.z, a.x).CompareTo(Mathf.Atan2(b.z, b.x)));
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
                    float len = Vector3.Distance(a, b);
                    if (len > 25f) continue;
                    for (float s = 0.1f; s < len; s += 0.15f + (float)rnd.NextDouble() * 0.15f)
                    {
                        if (v.Count > 60000) break;
                        Vector3 at = Vector3.Lerp(a, b, s / len) + Vector3.down * 0.01f;
                        float L = 0.08f + Mathf.Pow((float)rnd.NextDouble(), 2.2f) * 0.55f, R = 0.018f + L * 0.06f;
                        int i0 = v.Count;
                        for (int k = 0; k < cv.Length; k++) { v.Add(at + new Vector3(cv[k].x * R, cv[k].y * L, cv[k].z * R)); n.Add(cn[k]); }
                        foreach (int k in ct) tr.Add(i0 + k);
                        hang += at; hangs++;
                    }
                }
            }
            if (IcicleWhy.Length < 300) IcicleWhy += $"[{building.name}: parts {parts} roofs {roofs} flat {flat} big {big} hangs {hangs}] ";
            if (hangs == 0) return null;
            var mesh = new Mesh { name = "Icicles", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tr, 0); mesh.RecalculateBounds();
            // the icicles hang from the eave line; scaling y from there shrinks them up into it
            float eaveY = hang.y / hangs;
            var go = new GameObject("Icicles");
            go.transform.SetParent(bt, false);
            go.transform.localPosition = new Vector3(0f, eaveY, 0f);
            var vs = mesh.vertices; for (int i = 0; i < vs.Length; i++) vs[i].y -= eaveY; mesh.vertices = vs; mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = iceMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A unit icicle: a thin six-sided cone hanging down, base at y = 0, tip at y = -1.</summary>
        static Mesh Cone()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            const int S = 6;
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2f / S, a1 = (i + 1) * Mathf.PI * 2f / S;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)), tip = new Vector3(0f, -1f, 0f);
                Vector3 nn = ((p0 + p1) * 0.5f + Vector3.up * 0.05f).normalized;
                int b = v.Count; v.Add(p0); v.Add(tip); v.Add(p1); n.Add(nn); n.Add(nn); n.Add(nn);
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 1);      // both faces
            }
            var m = new Mesh { name = "Icicle" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            return m;
        }
    }
}
