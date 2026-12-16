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
        /// <summary>When set (non-zero), trees and boulders added here also become obstacles under this owner id.</summary>
        public int obstacleOwner;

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
            if (obstacleOwner != 0) ObstacleMap.ClearOwner(obstacleOwner);
        }

        /// <summary>Terrain height lookup, set by WorldView, so models can be seated on slopes.</summary>
        public static System.Func<float, float, float> GroundHeight;

        static readonly Vector3[] faceDirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>
        /// Rests a model on the terrain the way gravity would: rocks, logs and stumps lie along the slope, plants lean a
        /// little, trees stay upright. Then the model is lowered (or raised) until the lowest part of its underside
        /// touches the ground, measured at 25 points spread over its real underside, so no edge hangs in the air.
        /// </summary>
        public static Matrix4x4 Settle(VisualAsset a, Vector3 pos, Quaternion rot, float scale, bool lie)
        {
            var m = Matrix4x4.TRS(pos, rot, Vector3.one * scale * a.baseScale) * a.offset;
            if (GroundHeight == null || a.lods[0] == null) return m;
            var b = a.lods[0].bounds;
            if (lie)
            {
                // lean onto the slope under the model
                float r = Mathf.Clamp(Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * scale * a.baseScale * Mathf.Max(a.offset.lossyScale.x, 0.0001f), 0.4f, 6f);
                float hx = GroundHeight(pos.x + r, pos.z) - GroundHeight(pos.x - r, pos.z);
                float hz = GroundHeight(pos.x, pos.z + r) - GroundHeight(pos.x, pos.z - r);
                var n = new Vector3(-hx, 2f * r, -hz).normalized;
                rot = Quaternion.FromToRotation(Vector3.up, n) * rot;
                m = Matrix4x4.TRS(pos, rot, Vector3.one * scale * a.baseScale) * a.offset;
            }
            return DropToGround(a, m);
        }

        /// <summary>Moves a placed model up or down so its underside rests on the terrain (returns the new matrix).</summary>
        public static Matrix4x4 DropToGround(VisualAsset a, Matrix4x4 m, float embed = 0.04f)
        {
            if (GroundHeight == null || a == null || a.lods[0] == null) return m;
            var b = a.lods[0].bounds;
            // which face of the mesh's box points down in the world
            int best = 0; float low = float.MaxValue;
            for (int i = 0; i < 6; i++) { float y = m.MultiplyVector(faceDirs[i]).normalized.y; if (y < low) { low = y; best = i; } }
            Vector3 fd = faceDirs[best];
            Vector3 u = Mathf.Abs(fd.x) > 0.5f ? Vector3.up : Vector3.right;
            Vector3 v = Vector3.Cross(fd, u);
            u = Vector3.Scale(u, b.extents); v = Vector3.Scale(new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)), b.extents);
            Vector3 face = b.center + Vector3.Scale(fd, b.extents);
            float gap = float.MinValue, minGap = float.MaxValue;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    // rounded shapes: corner points come in towards the middle (an ellipse inside the box)
                    float fi = i / 2f * 0.75f, fj = j / 2f * 0.75f;
                    if (fi * fi + fj * fj > 0.6f) { float k = Mathf.Sqrt(0.6f / (fi * fi + fj * fj)); fi *= k; fj *= k; }
                    Vector3 w = m.MultiplyPoint3x4(face + u * fi + v * fj);
                    float g = w.y - GroundHeight(w.x, w.z);
                    if (g > gap) gap = g;
                    if (g < minGap) minGap = g;
                }
            if (gap == float.MinValue) return m;
            float height = (m.MultiplyPoint3x4(b.center) - m.MultiplyPoint3x4(face)).magnitude * 2f;
            float drop = gap + embed * height;
            m.m13 -= drop;
            return m;
        }

        /// <summary>Takes away every instance standing within a circle (trees and bushes cleared for a field).</summary>
        public int RemoveWithin(float x, float z, float radius)
        {
            int removed = 0; float r2 = radius * radius;
            int cx0 = Mathf.Clamp((int)((x - radius) / ChunkSize), 0, n - 1), cx1 = Mathf.Clamp((int)((x + radius) / ChunkSize), 0, n - 1);
            int cy0 = Mathf.Clamp((int)((z - radius) / ChunkSize), 0, n - 1), cy1 = Mathf.Clamp((int)((z + radius) / ChunkSize), 0, n - 1);
            for (int cx = cx0; cx <= cx1; cx++)
                for (int cy = cy0; cy <= cy1; cy++)
                    foreach (var list in chunks[cx, cy].Values)
                    {
                        int before = list.Count;
                        list.RemoveAll(m => (m.m03 - x) * (m.m03 - x) + (m.m23 - z) * (m.m23 - z) < r2);
                        removed += before - list.Count;
                    }
            Count -= removed;
            if (obstacleOwner != 0 && removed > 0) ObstacleMap.RemoveWithin(x, z, radius, obstacleOwner);
            return removed;
        }

        public int CountOf(VisualAsset a)
        {
            int c = 0;
            foreach (var d in chunks) if (d != null && d.TryGetValue(a, out var l)) c += l.Count;
            return c;
        }

        public void Add(VisualAsset a, Vector3 pos, float yaw, float scale, float tilt = 0f)
        {
            if (a == null || a.lods[0] == null) return;
            int cx = Mathf.Clamp((int)(pos.x / ChunkSize), 0, n - 1), cy = Mathf.Clamp((int)(pos.z / ChunkSize), 0, n - 1);
            var d = chunks[cx, cy];
            if (!d.TryGetValue(a, out var list)) { list = new List<Matrix4x4>(); d[a] = list; }
            var rot = Quaternion.Euler(tilt, yaw, tilt * 0.5f);
            Matrix4x4 m;
            if (a.tree) { pos.y -= 0.15f * scale; m = Matrix4x4.TRS(pos, rot, Vector3.one * scale * a.baseScale) * a.offset; }  // trunks stand upright, roots a little in the soil
            else m = Settle(a, pos, rot, scale, a.liesOnGround);
            pos = m.GetColumn(3);
            list.Add(m);
            if (obstacleOwner != 0)
            {
                // trunks and boulders are solid; plants and pebbles are not
                if (a.tree) ObstacleMap.Add(pos.x, pos.z, Mathf.Clamp(0.22f * scale, 0.15f, 0.6f), obstacleOwner);
                else if (a.liesOnGround) { float r = a.Footprint * scale * 0.75f; if (r > 0.45f) ObstacleMap.Add(pos.x, pos.z, Mathf.Min(r, 6f), obstacleOwner); }
            }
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

namespace Evolution.Game
{
    /// <summary>
    /// Solid things people and animals must walk around: tree trunks, boulders, the cave walls, huts. Kept as circles
    /// (x, z, radius) in a coarse grid; each owner (a vegetation field, a building) can be cleared and refilled.
    /// </summary>
    public static class ObstacleMap
    {
        const float Cell = 8f;
        static readonly Dictionary<long, List<(Vector3 c, int owner)>> grid = new Dictionary<long, List<(Vector3, int)>>();
        static readonly Dictionary<int, List<long>> byOwner = new Dictionary<int, List<long>>();
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        public static void Clear() { grid.Clear(); byOwner.Clear(); }

        public static void ClearOwner(int owner)
        {
            if (!byOwner.TryGetValue(owner, out var keys)) return;
            foreach (var k in keys) if (grid.TryGetValue(k, out var l)) l.RemoveAll(e => e.owner == owner);
            keys.Clear();
        }

        /// <summary>Removes one owner's obstacles whose centre lies within a circle (a cleared field).</summary>
        public static void RemoveWithin(float x, float z, float radius, int owner)
        {
            int x0 = Mathf.FloorToInt((x - radius) / Cell), x1 = Mathf.FloorToInt((x + radius) / Cell), z0 = Mathf.FloorToInt((z - radius) / Cell), z1 = Mathf.FloorToInt((z + radius) / Cell);
            float r2 = radius * radius;
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                    if (grid.TryGetValue(Key(i, j), out var l)) l.RemoveAll(e => e.owner == owner && (e.c.x - x) * (e.c.x - x) + (e.c.y - z) * (e.c.y - z) < r2);
        }

        /// <summary>Obstacles (trunks, rocks) whose centres lie within a radius: (x, z, their radius) each, no duplicates.</summary>
        public static void Near(float x, float z, float radius, List<Vector3> into)
        {
            into.Clear();
            int x0 = Mathf.FloorToInt((x - radius) / Cell), x1 = Mathf.FloorToInt((x + radius) / Cell), z0 = Mathf.FloorToInt((z - radius) / Cell), z1 = Mathf.FloorToInt((z + radius) / Cell);
            var seen = new HashSet<Vector3>();
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                    if (grid.TryGetValue(Key(i, j), out var l))
                        foreach (var e in l)
                            if ((e.c.x - x) * (e.c.x - x) + (e.c.y - z) * (e.c.y - z) < radius * radius && seen.Add(e.c)) into.Add(e.c);
        }

        public static void Add(float x, float z, float r, int owner)
        {
            if (r < 0.12f) return;
            int x0 = Mathf.FloorToInt((x - r) / Cell), x1 = Mathf.FloorToInt((x + r) / Cell), z0 = Mathf.FloorToInt((z - r) / Cell), z1 = Mathf.FloorToInt((z + r) / Cell);
            if (!byOwner.TryGetValue(owner, out var keys)) { keys = new List<long>(); byOwner[owner] = keys; }
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                {
                    long k = Key(i, j);
                    if (!grid.TryGetValue(k, out var l)) { l = new List<(Vector3, int)>(); grid[k] = l; }
                    l.Add((new Vector3(x, z, r), owner));
                    keys.Add(k);
                }
        }

        /// <summary>
        /// Moves a point out of every obstacle it is inside (by its own body radius). Repeated a few times, so a body
        /// slides along a row of rocks instead of passing through them.
        /// </summary>
        public static Vector3 Resolve(Vector3 p, float bodyRadius)
        {
            for (int iter = 0; iter < 3; iter++)
            {
                bool moved = false;
                int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell);
                if (!grid.TryGetValue(Key(cx, cz), out var l)) return p;
                foreach (var e in l)
                {
                    float dx = p.x - e.c.x, dz = p.z - e.c.y, R = e.c.z + bodyRadius;
                    float d2 = dx * dx + dz * dz;
                    if (d2 >= R * R) continue;
                    float d = Mathf.Sqrt(d2);
                    if (d < 1e-3f) { dx = 1f; dz = 0f; d = 1f; }
                    p.x = e.c.x + dx / d * R; p.z = e.c.y + dz / d * R;
                    moved = true;
                }
                if (!moved) break;
            }
            return p;
        }

        public static bool Blocked(Vector3 p, float bodyRadius)
        {
            int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell);
            if (!grid.TryGetValue(Key(cx, cz), out var l)) return false;
            foreach (var e in l) { float dx = p.x - e.c.x, dz = p.z - e.c.y, R = e.c.z + bodyRadius; if (dx * dx + dz * dz < R * R) return true; }
            return false;
        }
    }
}
