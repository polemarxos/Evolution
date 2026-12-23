using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Clothes of the age cut from the grown-up body mesh itself: a top (short or long sleeves), trousers and shoes are
    /// shells of the body's own triangles, picked by their bone weights and pushed out along the normals, so they bend
    /// with the body in every animation. Skirts, dresses, tunics and coat tails are a flared tube made here, skinned to
    /// the pelvis at the waist and more and more to each thigh towards the hem, so the hem swings with the stride.
    /// </summary>
    public static class Outfit
    {
        public enum Sleeves { Short, Long }
        /// <summary>0 none, 1 coat tails to mid-thigh, 2 tunic above the knee, 3 skirt to the knee, 4 long skirt to the ankle.</summary>
        public struct Style
        {
            public Sleeves sleeves; public bool trousers; public int skirt; public bool boots; public bool hide;
            public int Key => (int)sleeves + (trousers ? 2 : 0) + skirt * 4 + (boots ? 32 : 0) + (hide ? 64 : 0);
        }

        public class Pieces
        {
            public SkinnedMeshRenderer top, legs, skirt, shoes;
            public int key;
            public void SetActive(bool on)
            {
                if (top != null) top.gameObject.SetActive(on);
                if (legs != null) legs.gameObject.SetActive(on);
                if (skirt != null) skirt.gameObject.SetActive(on);
                if (shoes != null) shoes.gameObject.SetActive(on);
            }
            public void Destroy()
            {
                foreach (var r in new[] { top, legs, skirt, shoes }) if (r != null) Object.Destroy(r.gameObject);
            }
        }

        class Frame
        {
            public Vector3 up, left, fwd, pelvis; public float u, hPelvis, hKnee, hAnkle, hNeck;
            public float[] wFoot, wLeg, wPel, wTorso, wUA, wLA, wHand, wNeck, h;
            public int iPelvis = -1, iThighL = -1, iThighR = -1;
            public Vector3[] v, n; public Vector2[] uv; public BoneWeight[] bw; public int[] tris; public Matrix4x4[] bind;
        }

        static readonly Dictionary<Mesh, Frame> frames = new Dictionary<Mesh, Frame>();
        static readonly Dictionary<(Mesh, string), Mesh> shells = new Dictionary<(Mesh, string), Mesh>();
        public static int Made;

        static Frame FrameOf(SkinnedMeshRenderer body)
        {
            var mesh = body.sharedMesh;
            if (mesh == null || !mesh.isReadable) return null;
            if (frames.TryGetValue(mesh, out var f)) return f;
            f = new Frame();
            var bones = body.bones; f.bind = mesh.bindposes;
            if (bones == null || f.bind == null || bones.Length != f.bind.Length) { frames[mesh] = null; return null; }
            int Find(string name) { for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].name == name) return i; return -1; }
            Vector3 At(int i) => f.bind[i].inverse.MultiplyPoint3x4(Vector3.zero);
            int head = Find("Head"), footL = Find("foot_l"), footR = Find("foot_r"), calfL = Find("calf_l"), neck = Find("neck_01");
            f.iPelvis = Find("pelvis"); f.iThighL = Find("thigh_l"); f.iThighR = Find("thigh_r");
            if (head < 0 || footL < 0 || footR < 0 || calfL < 0 || neck < 0 || f.iPelvis < 0 || f.iThighL < 0 || f.iThighR < 0) { frames[mesh] = null; return null; }
            Vector3 feet = (At(footL) + At(footR)) * 0.5f;
            f.up = (At(head) - feet).normalized; f.u = (At(head) - feet).magnitude;
            Vector3 l = At(f.iThighL) - At(f.iThighR); f.left = (l - Vector3.Dot(l, f.up) * f.up).normalized;
            f.fwd = Vector3.Cross(f.up, f.left).normalized;
            f.pelvis = At(f.iPelvis);
            f.hPelvis = Vector3.Dot(f.pelvis, f.up); f.hKnee = Vector3.Dot(At(calfL), f.up);
            f.hAnkle = Vector3.Dot(At(footL), f.up); f.hNeck = Vector3.Dot(At(neck), f.up);
            // which kind of bone each bone is
            var kind = new int[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                string b = bones[i] != null ? bones[i].name : "";
                kind[i] = b.StartsWith("foot") || b.StartsWith("ball") ? 0 : b.StartsWith("thigh") || b.StartsWith("calf") ? 1 : b == "pelvis" ? 2
                    : b.StartsWith("spine") || b.StartsWith("clavicle") ? 3 : b.StartsWith("upperarm") ? 4 : b.StartsWith("lowerarm") ? 5
                    : b.StartsWith("hand") || b.StartsWith("thumb") || b.StartsWith("index") || b.StartsWith("middle") || b.StartsWith("ring") || b.StartsWith("pinky") ? 6
                    : b.StartsWith("neck") ? 7 : 8;
            }
            f.v = mesh.vertices; f.n = mesh.normals; f.uv = mesh.uv; f.bw = mesh.boneWeights; f.tris = mesh.triangles;
            int nv = f.v.Length;
            if (f.bw == null || f.bw.Length != nv || f.n == null || f.n.Length != nv) { frames[mesh] = null; return null; }
            if (f.uv == null || f.uv.Length != nv) f.uv = new Vector2[nv];
            f.wFoot = new float[nv]; f.wLeg = new float[nv]; f.wPel = new float[nv]; f.wTorso = new float[nv]; f.wUA = new float[nv];
            f.wLA = new float[nv]; f.wHand = new float[nv]; f.wNeck = new float[nv]; f.h = new float[nv];
            var arrays = new[] { f.wFoot, f.wLeg, f.wPel, f.wTorso, f.wUA, f.wLA, f.wHand, f.wNeck, null };
            for (int i = 0; i < nv; i++)
            {
                var w = f.bw[i];
                void Add(int bi, float ww) { if (ww <= 0f || bi < 0 || bi >= kind.Length) return; var a = arrays[kind[bi]]; if (a != null) a[i] += ww; }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                f.h[i] = Vector3.Dot(f.v[i], f.up);
            }
            frames[mesh] = f;
            return f;
        }

        public static int Flipped;
        /// <summary>Normals out from the body's axis and the triangles wound to match them. One body model (the tribe's
        /// women) came out lit from the inside, drawn pure black: whatever the model's convention, the shell faces out.</summary>
        static void Orient(Frame f, Mesh m)
        {
            var v = m.vertices; var n = m.normals; var t = m.triangles;
            if (n == null || n.Length != v.Length) return;
            int outN = 0, inN = 0;
            for (int i = 0; i < v.Length; i += 3)
            {
                var d = v[i] - f.pelvis; var radial = d - Vector3.Dot(d, f.up) * f.up;
                if (radial.sqrMagnitude < 1e-8f) continue;
                if (Vector3.Dot(radial, n[i]) >= 0f) outN++; else inN++;
            }
            if (inN > outN) { for (int i = 0; i < n.Length; i++) n[i] = -n[i]; m.normals = n; Flipped++; }
            int agree = 0, disagree = 0;
            for (int i = 0; i + 2 < t.Length; i += 9)
            {
                var c = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (c.sqrMagnitude < 1e-14f) continue;
                if (Vector3.Dot(c, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) >= 0f) agree++; else disagree++;
            }
            if (disagree > agree)
            {
                for (int i = 0; i + 2 < t.Length; i += 3) { int a = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = a; }
                m.SetTriangles(t, 0); Flipped += 100;
            }
        }

        /// <summary>A shell of the body's triangles whose three corners all pass the test, pushed out by thick × body size.</summary>
        static Mesh Shell(Frame f, Mesh body, string key, System.Func<int, bool> pick, float thick)
        {
            if (shells.TryGetValue((body, key), out var m)) return m;
            int nv = f.v.Length;
            var on = new bool[nv]; for (int i = 0; i < nv; i++) on[i] = pick(i);
            var map = new int[nv]; for (int i = 0; i < nv; i++) map[i] = -1;
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var uvs = new List<Vector2>(); var bws = new List<BoneWeight>(); var ts = new List<int>();
            for (int t = 0; t + 2 < f.tris.Length; t += 3)
            {
                int a = f.tris[t], b = f.tris[t + 1], c = f.tris[t + 2];
                if (!on[a] || !on[b] || !on[c]) continue;
                foreach (int k in new[] { a, b, c })
                {
                    if (map[k] < 0)
                    {
                        map[k] = vs.Count;
                        vs.Add(f.v[k] + f.n[k].normalized * thick * f.u); ns.Add(f.n[k]); uvs.Add(f.uv[k]); bws.Add(f.bw[k]);
                    }
                    ts.Add(map[k]);
                }
            }
            if (ts.Count == 0) { shells[(body, key)] = null; return null; }
            m = new Mesh { name = "Outfit_" + key, indexFormat = vs.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uvs); m.boneWeights = bws.ToArray(); m.bindposes = f.bind;
            m.SetTriangles(ts, 0); Orient(f, m); m.RecalculateBounds();
            shells[(body, key)] = m;
            return m;
        }

        /// <summary>The flared skirt tube: waist ring, hip ring, then out to the hem; double-sided.</summary>
        static Mesh Skirt(Frame f, Mesh body, int kind)
        {
            string key = "Skirt" + kind;
            if (shells.TryGetValue((body, key), out var m)) return m;
            // the body's girth at the waist and at the hips (arms and hands left out: they hang beside the hips)
            Vector2 Girth(float lo, float hi)
            {
                float rx = 0f, rz = 0f;
                for (int i = 0; i < f.v.Length; i++)
                {
                    if (f.h[i] < lo || f.h[i] > hi || f.wUA[i] + f.wLA[i] + f.wHand[i] > 0.2f) continue;
                    Vector3 d = f.v[i] - f.pelvis;
                    rx = Mathf.Max(rx, Mathf.Abs(Vector3.Dot(d, f.left))); rz = Mathf.Max(rz, Mathf.Abs(Vector3.Dot(d, f.fwd)));
                }
                return new Vector2(Mathf.Max(rx, 0.05f * f.u), Mathf.Max(rz, 0.04f * f.u));
            }
            float hWaist = f.hPelvis + 0.035f * f.u, hHip = f.hPelvis - 0.06f * f.u;
            Vector2 waist = Girth(f.hPelvis, f.hPelvis + 0.07f * f.u) * 1.07f;
            Vector2 hip = Girth(f.hPelvis - 0.12f * f.u, f.hPelvis - 0.02f * f.u) * 1.12f;
            waist = Vector2.Max(waist, hip * 0.82f);
            float hem = kind == 1 ? (f.hPelvis + f.hKnee) * 0.5f : kind == 2 ? f.hKnee + 0.07f * f.u : kind == 3 ? f.hKnee - 0.03f * f.u : f.hAnkle + 0.045f * f.u;
            float flare = kind == 1 ? 1.12f : kind == 2 ? 1.2f : kind == 3 ? 1.28f : 1.5f;
            const int S = 28; int R = 9;
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var uvs = new List<Vector2>(); var bws = new List<BoneWeight>(); var ts = new List<int>();
            Vector3 axis = f.pelvis - f.up * Vector3.Dot(f.pelvis, f.up);     // the pelvis, at height 0
            for (int side = 0; side < 2; side++)
            {
                int start = vs.Count;
                for (int r = 0; r <= R; r++)
                {
                    float hgt; Vector2 rad;
                    if (r == 0) { hgt = hWaist; rad = waist; }
                    else { float t = (r - 1) / (float)(R - 1); hgt = Mathf.Lerp(hHip, hem, t); rad = hip * Mathf.Lerp(1f, flare, t); }
                    float thigh = Mathf.Clamp01((hHip + 0.02f * f.u - hgt) / Mathf.Max(0.01f, hHip - hem)) * 0.78f;
                    for (int s = 0; s <= S; s++)
                    {
                        float a = s / (float)S * Mathf.PI * 2f;
                        float cx = Mathf.Sin(a), cz = Mathf.Cos(a);
                        Vector3 dir = (f.left * cx * rad.x + f.fwd * cz * rad.y);
                        vs.Add(axis + f.up * hgt + dir);
                        Vector3 nn = (f.left * cx / rad.x + f.fwd * cz / rad.y).normalized;
                        ns.Add(side == 0 ? nn : -nn);
                        uvs.Add(new Vector2(s / (float)S * 3f, r / (float)R * 2f));
                        float l = thigh * Mathf.Clamp01(0.5f + 0.75f * cx), rr = thigh - l;
                        bws.Add(Weights(f.iPelvis, 1f - thigh, f.iThighL, l, f.iThighR, rr));
                    }
                }
                for (int r = 0; r < R; r++)
                    for (int s = 0; s < S; s++)
                    {
                        int a = start + r * (S + 1) + s, b = a + 1, c = a + S + 1, d = c + 1;
                        if (side == 0) { ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(b); ts.Add(c); ts.Add(d); }
                        else { ts.Add(a); ts.Add(b); ts.Add(c); ts.Add(b); ts.Add(d); ts.Add(c); }
                    }
            }
            m = new Mesh { name = "Outfit_" + key };
            m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uvs); m.boneWeights = bws.ToArray(); m.bindposes = f.bind;
            m.SetTriangles(ts, 0);
            // Unity wants the triangle winding the other way round from the normals' side for a left-handed space: check one
            // face and flip both sides together if the outer face would point inwards.
            {
                Vector3 p0 = vs[ts[0]], p1 = vs[ts[1]], p2 = vs[ts[2]];
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), ns[ts[0]]) < 0f)
                {
                    for (int i = 0; i + 2 < ts.Count; i += 3) { int t = ts[i + 1]; ts[i + 1] = ts[i + 2]; ts[i + 2] = t; }
                    m.SetTriangles(ts, 0);
                }
            }
            m.RecalculateBounds();
            shells[(body, key)] = m;
            return m;
        }

        static BoneWeight Weights(int i0, float w0, int i1, float w1, int i2, float w2)
        {
            // sorted heaviest first, as Unity expects
            var l = new List<(int, float)> { (i0, w0), (i1, w1), (i2, w2) };
            l.Sort((x, y) => y.Item2.CompareTo(x.Item2));
            return new BoneWeight { boneIndex0 = l[0].Item1, weight0 = l[0].Item2, boneIndex1 = l[1].Item1, weight1 = l[1].Item2, boneIndex2 = l[2].Item1, weight2 = l[2].Item2 };
        }

        /// <summary>Dresses the body: returns the pieces (each its own renderer, so each can take its own colour), or null.</summary>
        public static Pieces Dress(SkinnedMeshRenderer body, Style s, Material cloth, Material shoe)
        {
            var f = FrameOf(body);
            if (f == null) return null;
            var mesh = body.sharedMesh;
            var p = new Pieces { key = s.Key };
            bool longSl = s.sleeves == Sleeves.Long;
            // the top: chest, back, belly down to just under the waist, the shoulders and arms to the elbow or wrist, the
            // base of the neck as a collar
            var top = Shell(f, mesh, longSl ? "TopLong" : "TopShort", i =>
                f.wTorso[i] + f.wUA[i] + (longSl ? f.wLA[i] : 0f) + (f.h[i] > f.hPelvis - 0.01f * f.u ? f.wPel[i] : 0f) >= 0.5f
                || (f.wNeck[i] >= 0.5f && f.h[i] < f.hNeck + 0.012f * f.u), 0.011f);
            p.top = Renderer(body, top, cloth, "OutfitTop");
            if (s.trousers)
            {
                var legs = Shell(f, mesh, "Trousers", i => f.wLeg[i] + f.wPel[i] >= 0.5f && f.wFoot[i] < 0.3f && f.h[i] < f.hPelvis + 0.05f * f.u && f.h[i] > f.hAnkle + 0.01f * f.u, 0.007f);
                p.legs = Renderer(body, legs, cloth, "OutfitLegs");
            }
            if (s.skirt > 0) p.skirt = Renderer(body, Skirt(f, mesh, s.skirt), cloth, "OutfitSkirt");
            var shoes = Shell(f, mesh, s.boots ? "Boots" : "Shoes", i => f.wFoot[i] >= 0.4f || (f.wLeg[i] >= 0.5f && f.h[i] < f.hAnkle + (s.boots ? 0.07f : 0.02f) * f.u), 0.013f);
            p.shoes = Renderer(body, shoes, shoe, "OutfitShoes");
            Made++;
            return p;
        }

        /// <summary>Swimming things: trunks, or a one-piece swimsuit.</summary>
        public static Pieces Swimwear(SkinnedMeshRenderer body, bool female, Material cloth)
        {
            var f = FrameOf(body);
            if (f == null) return null;
            var mesh = body.sharedMesh;
            var p = new Pieces { key = -1 };
            if (female)
                p.top = Renderer(body, Shell(f, mesh, "Swimsuit", i =>
                    (f.wTorso[i] + f.wPel[i] >= 0.5f && f.wUA[i] < 0.3f && f.h[i] < f.hNeck - 0.1f * f.u && f.h[i] > f.hPelvis - 0.1f * f.u)
                    || (f.wLeg[i] + f.wPel[i] >= 0.5f && f.h[i] > f.hPelvis - 0.09f * f.u && f.h[i] < f.hPelvis + 0.05f * f.u), 0.006f), cloth, "OutfitSwim");
            else
                p.legs = Renderer(body, Shell(f, mesh, "Trunks", i =>
                    f.wLeg[i] + f.wPel[i] >= 0.5f && f.h[i] > f.hPelvis - 0.11f * f.u && f.h[i] < f.hPelvis + 0.045f * f.u, 0.006f), cloth, "OutfitSwim");
            return p;
        }

        static SkinnedMeshRenderer Renderer(SkinnedMeshRenderer body, Mesh m, Material mat, string name)
        {
            if (m == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(body.transform.parent, false);
            go.transform.localPosition = body.transform.localPosition; go.transform.localRotation = body.transform.localRotation; go.transform.localScale = body.transform.localScale;
            var s = go.AddComponent<SkinnedMeshRenderer>();
            s.bones = body.bones; s.rootBone = body.rootBone; s.sharedMesh = m; s.sharedMaterial = mat; s.updateWhenOffscreen = false;
            var b = body.localBounds; b.Expand(b.size.magnitude * 0.15f); s.localBounds = b;
            s.shadowCastingMode = ShadowCastingMode.On;
            return s;
        }

        /// <summary>Stone Age skins: a hide tunic to above the knee (a woman's to the knee) with short sleeves, hide wrapped
        /// round the feet and up the ankle; some men wear hide leggings under it.</summary>
        public static Style Hide(bool female, float r1) =>
            new Style { sleeves = Sleeves.Short, trousers = !female && r1 < 0.35f, skirt = female ? 3 : 2, boots = true, hide = true };

        /// <summary>What people of an age wear. r01..r03 are the person's own fixed dice.</summary>
        public static Style For(int era, bool female, float r1, float r2)
        {
            var s = new Style { sleeves = Sleeves.Long, trousers = true, skirt = 0, boots = era <= 6 };
            if (era <= 4) { if (female) { s.trousers = false; s.skirt = 4; } else s.skirt = 2; }
            else if (era <= 6) { if (female) { s.trousers = false; s.skirt = 4; } else if (r1 < 0.5f) s.skirt = 1; }
            else if (era <= 8)
            {
                s.sleeves = r2 < 0.45f ? Sleeves.Short : Sleeves.Long;
                if (female && r1 < 0.45f) { s.trousers = false; s.skirt = 3; }
            }
            else if (female && r1 < 0.3f) { s.trousers = false; s.skirt = 3; }
            return s;
        }

        static Material shoeMat;
        public static Material ShoeMaterial()
        {
            if (shoeMat != null) return shoeMat;
            shoeMat = new Material(Shader.Find("Standard")) { name = "Shoes", enableInstancing = true };
            shoeMat.SetFloat("_Glossiness", 0.4f);
            return shoeMat;
        }

        public static Color ShoeColor(int era, int dice)
        {
            if (era <= 4) return new Color(0.3f, 0.2f, 0.13f);
            if (era <= 8) return new[] { new Color(0.06f, 0.06f, 0.06f), new Color(0.2f, 0.12f, 0.07f), new Color(0.06f, 0.06f, 0.06f), new Color(0.85f, 0.85f, 0.85f) }[Mathf.Abs(dice) % (era >= 7 ? 4 : 3)];
            return new[] { new Color(0.92f, 0.92f, 0.94f), new Color(0.5f, 0.52f, 0.56f) }[Mathf.Abs(dice) % 2];
        }

        public static Color LegsColor(int era, int dice)
        {
            Color[] legs = era <= 4 ? new[] { new Color(0.42f, 0.34f, 0.24f), new Color(0.3f, 0.26f, 0.2f), new Color(0.55f, 0.5f, 0.4f) }
                : era <= 6 ? new[] { new Color(0.2f, 0.19f, 0.18f), new Color(0.3f, 0.26f, 0.2f), new Color(0.22f, 0.24f, 0.3f) }
                : era <= 8 ? new[] { new Color(0.2f, 0.28f, 0.45f), new Color(0.15f, 0.2f, 0.35f), new Color(0.12f, 0.12f, 0.14f), new Color(0.18f, 0.22f, 0.3f), new Color(0.45f, 0.4f, 0.3f) }
                : new[] { new Color(0.7f, 0.72f, 0.78f), new Color(0.2f, 0.22f, 0.26f), new Color(0.45f, 0.6f, 0.7f) };
            return legs[Mathf.Abs(dice) % legs.Length];
        }

        public static Color TopColor(int era, int dice)
        {
            Color[] pal = era <= 4
                ? new[] { new Color(0.82f, 0.77f, 0.64f), new Color(0.55f, 0.32f, 0.22f), new Color(0.62f, 0.2f, 0.14f), new Color(0.22f, 0.3f, 0.5f), new Color(0.75f, 0.62f, 0.25f), new Color(0.35f, 0.24f, 0.15f), new Color(0.3f, 0.42f, 0.28f) }
                : era <= 6
                ? new[] { new Color(0.12f, 0.12f, 0.14f), new Color(0.25f, 0.24f, 0.26f), new Color(0.16f, 0.2f, 0.32f), new Color(0.32f, 0.24f, 0.17f), new Color(0.82f, 0.8f, 0.74f), new Color(0.35f, 0.12f, 0.14f), new Color(0.2f, 0.3f, 0.24f) }
                : era <= 8
                ? new[] { new Color(0.2f, 0.3f, 0.5f), new Color(0.9f, 0.9f, 0.9f), new Color(0.75f, 0.12f, 0.12f), new Color(0.1f, 0.1f, 0.12f), new Color(0.2f, 0.5f, 0.35f), new Color(0.95f, 0.75f, 0.2f), new Color(0.45f, 0.45f, 0.48f) }
                : new[] { new Color(0.92f, 0.93f, 0.95f), new Color(0.7f, 0.74f, 0.8f), new Color(0.15f, 0.17f, 0.2f), new Color(0.55f, 0.78f, 0.85f), new Color(0.85f, 0.82f, 0.9f) };
            return pal[Mathf.Abs(dice) % pal.Length];
        }
    }
}
