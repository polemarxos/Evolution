using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>
    /// Many copies of the same models, stored in 128 m chunks and drawn with GPU instancing.
    /// Each chunk picks the detailed or the light version of every model by its distance to the camera.
    /// </summary>
    public class InstanceField
    {
        const float ChunkSize = 128f;
        readonly int n;
        readonly Dictionary<VisualAsset, List<Matrix4x4>>[,] chunks;
        readonly Vector3[,] centers;
        public int Count { get; private set; }

        public InstanceField(float worldSize)
        {
            n = Mathf.CeilToInt(worldSize / ChunkSize);
            chunks = new Dictionary<VisualAsset, List<Matrix4x4>>[n, n];
            centers = new Vector3[n, n];
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    chunks[x, y] = new Dictionary<VisualAsset, List<Matrix4x4>>();
                    centers[x, y] = new Vector3((x + 0.5f) * ChunkSize, 0, (y + 0.5f) * ChunkSize);
                }
        }

        public void Clear()
        {
            for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) foreach (var l in chunks[x, y].Values) l.Clear();
            Count = 0;
        }

        /// <summary>Terrain height lookup, set by WorldView, so models can be seated on slopes.</summary>
        public static System.Func<float, float, float> GroundHeight;

        /// <summary>
        /// On a slope a model placed by its centre floats on the downhill side. Lower it to the lowest ground under its
        /// footprint so it rests on the hillside (the uphill side sinks in, as a real rock or plant does).
        /// </summary>
        public static Vector3 Seat(VisualAsset a, Vector3 pos, float scale)
        {
            if (GroundHeight == null || a == null) return pos;
            float r = a.tree ? 0.45f * scale : a.Footprint * scale * 0.8f;
            r = Mathf.Min(r, 7f);
            if (r < 0.12f) return pos;
            float hc = GroundHeight(pos.x, pos.z), m = hc;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                m = Mathf.Min(m, GroundHeight(pos.x + Mathf.Cos(ang) * r, pos.z + Mathf.Sin(ang) * r));
            }
            pos.y -= hc - m;
            return pos;
        }

        public void Add(VisualAsset a, Vector3 pos, float yaw, float scale, float tilt = 0f)
        {
            if (a == null || a.lods[0] == null) return;
            int cx = Mathf.Clamp((int)(pos.x / ChunkSize), 0, n - 1), cy = Mathf.Clamp((int)(pos.z / ChunkSize), 0, n - 1);
            var d = chunks[cx, cy];
            if (!d.TryGetValue(a, out var list)) { list = new List<Matrix4x4>(); d[a] = list; }
            pos = Seat(a, pos, scale);
            var rot = Quaternion.Euler(tilt, yaw, tilt * 0.5f);
            list.Add(Matrix4x4.TRS(pos, rot, Vector3.one * scale * a.baseScale) * a.offset);
            float h = centers[cx, cy].y;
            if (pos.y > h) centers[cx, cy].y = pos.y;
            Count++;
        }

        /// <summary>Adds this field's visible instances into per-asset, per-LOD lists for this frame.</summary>
        public void Collect(Vector3 cam, float viewDistance, float lodScale, Dictionary<(VisualAsset, int), List<Matrix4x4>> into)
        {
            float vd2 = (viewDistance + ChunkSize) * (viewDistance + ChunkSize);
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    var c = centers[x, y];
                    float dx = c.x - cam.x, dz = c.z - cam.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > vd2) continue;
                    float dist = Mathf.Sqrt(d2);
                    foreach (var kv in chunks[x, y])
                    {
                        if (kv.Value.Count == 0) continue;
                        var a = kv.Key;
                        // Chunks close to the camera are split per instance, others use one LOD for the whole chunk.
                        if (dist < a.lod0Distance * lodScale + ChunkSize * 0.75f)
                        {
                            float l2 = a.lod0Distance * lodScale; l2 *= l2;
                            foreach (var m in kv.Value)
                            {
                                float ix = m.m03 - cam.x, iz = m.m23 - cam.z;
                                float id2 = ix * ix + iz * iz;
                                if (id2 > viewDistance * viewDistance) continue;
                                Get(into, a, id2 < l2 ? 0 : 1).Add(m);
                            }
                        }
                        else Get(into, a, 1).AddRange(kv.Value);
                    }
                }
        }

        static List<Matrix4x4> Get(Dictionary<(VisualAsset, int), List<Matrix4x4>> d, VisualAsset a, int lod)
        {
            if (!d.TryGetValue((a, lod), out var l)) { l = new List<Matrix4x4>(256); d[(a, lod)] = l; }
            return l;
        }

        static MaterialPropertyBlock instancedProps;
        /// <summary>Tells the shaders to add the sky light themselves (instanced draws get no light probes).</summary>
        static MaterialPropertyBlock InstancedProps
        {
            get
            {
                if (instancedProps == null) { instancedProps = new MaterialPropertyBlock(); instancedProps.SetFloat("_InstAmbient", 1f); }
                return instancedProps;
            }
        }

        static readonly Bounds bigBounds = new Bounds(new Vector3(2048, 150, 2048), new Vector3(9000, 1200, 9000));

        public static void Draw(Dictionary<(VisualAsset, int), List<Matrix4x4>> lists, bool shadows, Vector3 cam, int layer = 0)
        {
            foreach (var kv in lists)
            {
                var list = kv.Value;
                if (list.Count == 0) continue;
                var (a, lod) = kv.Key;
                var mesh = a.lods[lod];
                var mats = a.materials[lod];
                if (mesh == null || mats == null) continue;
                bool cast = shadows && a.castShadows && (lod == 0 || a.lod0Distance > 60f);
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    var rp = new RenderParams(mats[s])
                    {
                        shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        worldBounds = bigBounds,
                        layer = layer,
                        // Without this, instanced plants and rocks get no sky light at all and turn black in shade.
                        lightProbeUsage = LightProbeUsage.Off,
                        reflectionProbeUsage = ReflectionProbeUsage.Off,
                        matProps = InstancedProps
                    };
                    for (int i = 0; i < list.Count; i += 1023)
                        Graphics.RenderMeshInstanced(rp, mesh, s, list, Mathf.Min(1023, list.Count - i), i);
                }
            }
        }
    }
}
