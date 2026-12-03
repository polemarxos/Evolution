using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// A real baby's body for children under three, made from the CC0 MakeHuman base mesh with its baby shape
    /// (tools/baby/babygen.py writes Resources/Art/Humans/Baby_M/F.bytes: vertices, UVs, triangles, skin weights per bone
    /// of our skeleton, and where each of those bones sits in the baby). Here the baby is turned from MakeHuman's A pose
    /// into our skeleton's rest pose, scaled to the adult mesh's height (the game scales bodies by age as before), and
    /// bound to the adult rig's bones moved to the baby's joints, so all the existing animations play on it.
    /// </summary>
    public static class BabyBody
    {
        class Data
        {
            public string[] names; public Vector3[] heads; public Vector3[] verts; public Vector2[] uvs;
            public int[] bi; public float[] bw;    // 4 per vertex
            public int[] tris;
            public byte[] mask;      // 1 scalp, 2 longer hair at the back, 4 tunic, 8 loincloth
        }

        public class Fit
        {
            public Mesh mesh;
            public Matrix4x4[] bindposes;
            public Dictionary<string, Vector3> localPos = new Dictionary<string, Vector3>();
            public float pelvisK = 1f;
            public Mesh hair, longHair, tunic, loincloth;
            public bool mouth;      // blend shapes 0 open, 1 smile, 2 frown     // shells over the body: hair, a hide tunic, a loincloth
        }

        static readonly Dictionary<(string, bool), Data> data = new Dictionary<(string, bool), Data>();
        static readonly Dictionary<(string, bool, Mesh), Fit> fits = new Dictionary<(string, bool, Mesh), Fit>();

        static Data Load(string kind, bool female)
        {
            if (data.TryGetValue((kind, female), out var d)) return d;
            var ta = Resources.Load<TextAsset>($"Art/Humans/{kind}_{(female ? "F" : "M")}");
            if (ta == null) { data[(kind, female)] = null; return null; }
            using var r = new BinaryReader(new MemoryStream(ta.bytes));
            string magic = new string(r.ReadChars(8));
            if (magic != "EVOBABY1" && magic != "EVOBABY2") { data[(kind, female)] = null; return null; }
            bool v2 = magic == "EVOBABY2";
            d = new Data();
            int nb = r.ReadInt32();
            d.names = new string[nb]; d.heads = new Vector3[nb];
            for (int i = 0; i < nb; i++)
            {
                int l = r.ReadInt32(); d.names[i] = System.Text.Encoding.UTF8.GetString(r.ReadBytes(l));
                d.heads[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
            int nv = r.ReadInt32();
            d.verts = new Vector3[nv]; d.uvs = new Vector2[nv]; d.bi = new int[nv * 4]; d.bw = new float[nv * 4]; d.mask = new byte[nv];
            for (int i = 0; i < nv; i++)
            {
                d.verts[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                d.uvs[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                for (int k = 0; k < 4; k++) { d.bi[i * 4 + k] = r.ReadInt16(); d.bw[i * 4 + k] = r.ReadSingle(); }
                if (v2) d.mask[i] = r.ReadByte();
            }
            int nt = r.ReadInt32();
            d.tris = new int[nt];
            for (int i = 0; i < nt; i++) d.tris[i] = r.ReadInt32();
            data[(kind, female)] = d;
            return d;
        }

        // which of our bones points to which: the direction each segment is turned to
        static readonly Dictionary<string, string> childOf = new Dictionary<string, string>
        {
            { "pelvis", "spine_01" }, { "spine_01", "spine_02" }, { "spine_02", "spine_03" }, { "spine_03", "neck_01" }, { "neck_01", "Head" }, { "Head", "Head_end" },
            { "clavicle_l", "upperarm_l" }, { "upperarm_l", "lowerarm_l" }, { "lowerarm_l", "hand_l" }, { "hand_l", "middle_01_l" },
            { "clavicle_r", "upperarm_r" }, { "upperarm_r", "lowerarm_r" }, { "lowerarm_r", "hand_r" }, { "hand_r", "middle_01_r" },
            { "thigh_l", "calf_l" }, { "calf_l", "foot_l" }, { "foot_l", "ball_l" }, { "ball_l", "ball_leaf_l" },
            { "thigh_r", "calf_r" }, { "calf_r", "foot_r" }, { "foot_r", "ball_r" }, { "ball_r", "ball_leaf_r" },
        };

        /// <summary>The baby mesh fitted to this adult body (its bones and rest pose); null if the data is missing.</summary>
        public static Fit For(SkinnedMeshRenderer adult, bool female, string kind = "Baby")
        {
            if (adult == null || adult.sharedMesh == null) return null;
            var key = (kind, female, adult.sharedMesh);
            if (fits.TryGetValue(key, out var f)) return f;
            f = Build(adult, female, kind);
            fits[key] = f;
            return f;
        }

        /// <summary>A jaw that opens and lip corners that lift or fall, found from the eyes (the same shapes the grown-ups get).</summary>
        static bool MouthShapes(Mesh mesh, List<Vector3> verts, List<BoneWeight> bws, int nv, int head, Vector3 eyeA, Vector3 eyeB, Vector3 up, Vector3 left, Vector3 fwd)
        {
            Vector3 eye = (eyeA + eyeB) * 0.5f, right = -left;
            float u = Vector3.Distance(eyeA, eyeB) * 1.5f;
            if (u < 1e-5f) return false;
            Vector3 lips = eye; float bestF = float.MinValue;
            for (int i = 0; i < nv; i++)
            {
                if (bws[i].boneIndex0 != head || bws[i].weight0 < 0.5f) continue;
                Vector3 d = verts[i] - eye;
                float dy = Vector3.Dot(d, up), dx = Vector3.Dot(d, right), df = Vector3.Dot(d, fwd);
                if (dy < -0.4f * u && dy > -0.9f * u && Mathf.Abs(dx) < 0.12f * u && df > bestF) { bestF = df; lips = verts[i]; }
            }
            if (bestF == float.MinValue) return false;
            int n = verts.Count;
            var open = new Vector3[n]; var smile = new Vector3[n]; var frown = new Vector3[n];
            for (int i = 0; i < nv; i++)
            {
                if (bws[i].boneIndex0 != head || bws[i].weight0 < 0.5f) continue;
                Vector3 d = verts[i] - lips;
                float dy = Vector3.Dot(d, up), dx = Vector3.Dot(d, right), df = Vector3.Dot(d, fwd);
                if (df < -0.55f * u) continue;
                float lateral = Mathf.Abs(dx);
                if (dy < -0.01f * u && dy > -0.75f * u && lateral < 0.45f * u)
                {
                    float k = Mathf.Clamp01(1f - lateral / (0.45f * u)) * Mathf.Clamp01((dy + 0.75f * u) / (0.35f * u));
                    open[i] = -up * 0.09f * u * k - fwd * 0.01f * u * k;
                }
                float corner = Mathf.Clamp01(1f - Mathf.Abs(lateral - 0.25f * u) / (0.14f * u)) * Mathf.Clamp01(1f - Mathf.Abs(dy) / (0.16f * u));
                if (corner > 0f)
                {
                    smile[i] = (up * 0.05f + right * Mathf.Sign(dx) * 0.025f - fwd * 0.02f) * u * corner;
                    frown[i] = -up * 0.045f * u * corner;
                }
            }
            mesh.AddBlendShapeFrame("open", 100f, open, null, null);
            mesh.AddBlendShapeFrame("smile", 100f, smile, null, null);
            mesh.AddBlendShapeFrame("frown", 100f, frown, null, null);
            return true;
        }

        static Fit Build(SkinnedMeshRenderer adult, bool female, string kind)
        {
            var d = Load(kind, female);
            if (d == null) return null;
            var bones = adult.bones; var bp = adult.sharedMesh.bindposes;
            if (bones == null || bp == null || bones.Length != bp.Length) return null;
            var boneIndex = new Dictionary<string, int>();
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) boneIndex[bones[i].name] = i;
            // where the adult's bones are at rest, in the mesh's own space
            var rest = new Dictionary<string, Matrix4x4>();
            foreach (var kv in boneIndex) rest[kv.Key] = bp[kv.Value].inverse;
            Vector3 A(string n) => rest.TryGetValue(n, out var m) ? (Vector3)m.GetColumn(3) : Vector3.zero;
            var mh = new Dictionary<string, Vector3>();
            for (int i = 0; i < d.names.Length; i++) if (!float.IsNaN(d.heads[i].x)) mh[d.names[i]] = d.heads[i];
            foreach (var need in new[] { "pelvis", "Head", "thigh_l", "thigh_r", "foot_l", "ball_l", "foot_r" })
                if (!rest.ContainsKey(need) || !mh.ContainsKey(need)) { Debug.LogWarning("baby body: missing " + need); return null; }

            // the adult's axes in mesh space: up the spine, to the left hip, forward along the foot
            Vector3 upA = (A("Head") - A("pelvis")).normalized;
            Vector3 leftA = Vector3.ProjectOnPlane(A("thigh_l") - A("thigh_r"), upA).normalized;
            Vector3 fwdA = Vector3.ProjectOnPlane(A("ball_l") - A("foot_l"), upA).normalized;
            fwdA = Vector3.ProjectOnPlane(fwdA, leftA).normalized;
            // MakeHuman: +x is the left side, +y up, +z forward (metres ×10); scaled to the adult's height, standing where the adult stands
            Vector3 footA = (A("foot_l") + A("foot_r")) * 0.5f, footM = (mh["foot_l"] + mh["foot_r"]) * 0.5f;
            float scale = Vector3.Distance(A("Head"), footA) / Mathf.Max(1e-4f, Vector3.Distance(mh["Head"], footM));
            Vector3 Map(Vector3 v) { v -= footM; return footA + (leftA * v.x + upA * v.y + fwdA * v.z) * scale; }
            bool mirrored = Vector3.Dot(Vector3.Cross(leftA, upA), fwdA) < 0f;

            // bones in tree order, each turned so its segment points where the adult's does
            var order = new List<string>();
            foreach (var kv in boneIndex) if (mh.ContainsKey(kv.Key)) order.Add(kv.Key);
            int Depth(Transform t) { int n = 0; while (t != null) { n++; t = t.parent; } return n; }
            order.Sort((x, y) => Depth(bones[boneIndex[x]]).CompareTo(Depth(bones[boneIndex[y]])));
            string ParentIn(string n)
            {
                var t = bones[boneIndex[n]].parent;
                while (t != null) { if (mh.ContainsKey(t.name) && boneIndex.ContainsKey(t.name)) return t.name; t = t.parent; }
                return null;
            }
            var newHead = new Dictionary<string, Vector3>();
            var rot = new Dictionary<string, Quaternion>();
            foreach (var n in order)
            {
                string p = ParentIn(n);
                Quaternion rp = p != null ? rot[p] : Quaternion.identity;
                newHead[n] = p != null ? newHead[p] + rp * (Map(mh[n]) - Map(mh[p])) : Map(mh[n]);
                Quaternion r = rp;
                if (childOf.TryGetValue(n, out var c) && mh.ContainsKey(c))
                {
                    Vector3 dirM = rp * (Map(mh[c]) - Map(mh[n]));
                    Vector3 dirA = (rest.ContainsKey(c) ? A(c) : A(n) + (A(n) - A(ParentIn(n) ?? n))) - A(n);
                    if (dirM.sqrMagnitude > 1e-8f && dirA.sqrMagnitude > 1e-8f) r = Quaternion.FromToRotation(dirM, dirA) * rp;
                }
                rot[n] = r;
            }
            int nameToBone(int dataIndex) => boneIndex.TryGetValue(d.names[dataIndex], out int bi) ? bi : boneIndex["pelvis"];

            // the body, posed like the adult at rest
            int nv = d.verts.Length;
            var verts = new List<Vector3>(nv + 400); var uvs = new List<Vector2>(nv + 400); var bws = new List<BoneWeight>(nv + 400);
            for (int i = 0; i < nv; i++)
            {
                Vector3 m = Map(d.verts[i]), sum = Vector3.zero; float tw = 0f;
                var w = new BoneWeight();
                for (int k = 0; k < 4; k++)
                {
                    float wt = d.bw[i * 4 + k]; string bn = d.names[d.bi[i * 4 + k]];
                    if (wt <= 0f) continue;
                    string use = newHead.ContainsKey(bn) ? bn : "pelvis";
                    sum += (newHead[use] + rot[use] * (m - Map(mh[use]))) * wt; tw += wt;
                    int bi = nameToBone(d.bi[i * 4 + k]);
                    switch (k) { case 0: w.boneIndex0 = bi; w.weight0 = wt; break; case 1: w.boneIndex1 = bi; w.weight1 = wt; break; case 2: w.boneIndex2 = bi; w.weight2 = wt; break; default: w.boneIndex3 = bi; w.weight3 = wt; break; }
                }
                verts.Add(tw > 0f ? sum / tw : m); uvs.Add(d.uvs[i]); bws.Add(w);
            }
            var tris = new List<int>(d.tris);
            if (mirrored) for (int i = 0; i < tris.Count; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }

            // eyes: small balls in the sockets, white with a dark iris looking forward (second submesh, vertex colours)
            var eyeTris = new List<int>(); var cols = new List<Color>(); for (int i = 0; i < verts.Count; i++) cols.Add(Color.white);
            int head = boneIndex["Head"];
            var eyeC = new List<Vector3>();
            foreach (var s in new[] { "l", "r" })
            {
                if (!mh.ContainsKey("eye_" + s)) continue;
                Vector3 c = newHead["Head"] + rot["Head"] * (Map(mh["eye_" + s]) - Map(mh["Head"]));
                Vector3 look = rot["Head"] * fwdA;
                eyeC.Add(c);
                float rad = 0.105f * scale;
                int baseIdx = verts.Count, rings = 8, seg = 12;
                for (int y = 0; y <= rings; y++)
                    for (int x = 0; x <= seg; x++)
                    {
                        float th = Mathf.PI * y / rings, ph = 2f * Mathf.PI * x / seg;
                        Vector3 nrm = Quaternion.FromToRotation(Vector3.forward, look) * new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th));
                        verts.Add(c + nrm * rad); uvs.Add(Vector2.zero);
                        bws.Add(new BoneWeight { boneIndex0 = head, weight0 = 1f });
                        float front = Mathf.Cos(th);      // 1 straight ahead
                        Color col = front > 0.93f ? new Color(0.02f, 0.015f, 0.012f) : front > 0.8f ? new Color(0.16f, 0.1f, 0.07f) : new Color(0.86f, 0.84f, 0.8f);
                        cols.Add(col.linear);
                    }
                for (int y = 0; y < rings; y++)
                    for (int x = 0; x < seg; x++)
                    {
                        int a = baseIdx + y * (seg + 1) + x, b2 = a + seg + 1;
                        if (mirrored) eyeTris.AddRange(new[] { a, a + 1, b2, a + 1, b2 + 1, b2 }); else eyeTris.AddRange(new[] { a, b2, a + 1, a + 1, b2, b2 + 1 });
                    }
            }

            var mesh = new Mesh { name = kind + (female ? "F" : "M"), indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols);
            mesh.subMeshCount = 2; mesh.SetTriangles(tris, 0); mesh.SetTriangles(eyeTris, 1);
            mesh.boneWeights = bws.ToArray();
            bool hasMouth = eyeC.Count == 2 && MouthShapes(mesh, verts, bws, nv, head, eyeC[0], eyeC[1], rot["Head"] * upA, rot["Head"] * leftA, rot["Head"] * fwdA);
            // bones moved to the baby's joints, keeping their rest turn
            var nbp = new Matrix4x4[bp.Length];
            var newRest = new Dictionary<string, Matrix4x4>();
            for (int i = 0; i < bp.Length; i++)
            {
                var m = bp[i].inverse;
                string n = bones[i] != null ? bones[i].name : null;
                if (n != null && newHead.TryGetValue(n, out var nh)) m.SetColumn(3, new Vector4(nh.x, nh.y, nh.z, 1f));
                if (n != null) newRest[n] = m;
                nbp[i] = m.inverse;
            }
            mesh.bindposes = nbp;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();

            var fit = new Fit { mesh = mesh, bindposes = nbp, mouth = hasMouth };
            // shells: the body's own triangles over a region, pushed out along the normals
            var bodyN = mesh.normals;
            // the normals are split along the texture seams: average them per point, or the shells crack open along a seam
            {
                var sum = new Dictionary<Vector3Int, Vector3>();
                float q = 1f / Mathf.Max(1e-6f, 0.002f * scale);
                Vector3Int K(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * q), Mathf.RoundToInt(v.y * q), Mathf.RoundToInt(v.z * q));
                for (int i = 0; i < nv; i++) { var k = K(verts[i]); sum[k] = (sum.TryGetValue(k, out var s0) ? s0 : Vector3.zero) + bodyN[i]; }
                for (int i = 0; i < nv; i++) bodyN[i] = sum[K(verts[i])].normalized;
            }
            Mesh Shell(int bits, float thickDm, string name)
            {
                var map = new Dictionary<int, int>(); var sv = new List<Vector3>(); var suv = new List<Vector2>(); var sw = new List<BoneWeight>(); var st = new List<int>();
                bool In(int i) => i < nv && (d.mask[i] & bits) != 0;
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b2 = tris[i + 1], c = tris[i + 2];
                    if (!In(a) || !In(b2) || !In(c)) continue;
                    foreach (int v in new[] { a, b2, c })
                    {
                        if (!map.TryGetValue(v, out int k)) { k = sv.Count; map[v] = k; sv.Add(verts[v] + bodyN[v] * thickDm * scale); suv.Add(uvs[v]); sw.Add(bws[v]); }
                        st.Add(k);
                    }
                }
                if (st.Count == 0) return null;
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(sv); m.SetUVs(0, suv); m.SetTriangles(st, 0); m.boneWeights = sw.ToArray(); m.bindposes = nbp;
                var sn = new Vector3[sv.Count];
                foreach (var kv in map) sn[kv.Value] = bodyN[kv.Key];
                m.normals = sn; m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
            fit.hair = Shell(1, 0.09f, "HairCap");
            fit.longHair = Shell(1 | 2, 0.12f, "HairLong");
            fit.tunic = Shell(4, 0.07f, "Tunic");
            fit.loincloth = Shell(8, 0.085f, "Loincloth");
            // the local positions the bones must hold (the clips key positions for adult lengths)
            var smrW2L = adult.transform.worldToLocalMatrix;
            foreach (var n in order)
            {
                var t = bones[boneIndex[n]];
                if (t.parent == null) continue;
                Matrix4x4 parentMesh = newRest.TryGetValue(t.parent.name, out var pm) ? pm : smrW2L * t.parent.localToWorldMatrix;
                Vector3 lp = parentMesh.inverse.MultiplyPoint3x4(newHead[n]);
                fit.localPos[n] = lp;
                if (n == "pelvis") { float a0 = t.localPosition.magnitude; fit.pelvisK = a0 > 1e-5f ? lp.magnitude / a0 : 1f; }
            }
            return fit;
        }
    }
}
