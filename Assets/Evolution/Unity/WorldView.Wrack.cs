using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>What a tsunami leaves behind: a line of wrack along the shore where the water reached and stood, driftwood
    /// logs and torn branches, heaps of seaweed, broken planks. It thins out over the next forty days as people gather
    /// the wood and the sea and weather take the rest.</summary>
    public partial class WorldView
    {
        GameObject wrack; int wrackDay = -1; Transform[] wrackParts;
        public static int WrackPieces;
        public void TestClearWrack() { if (wrack != null) Destroy(wrack); wrack = null; wrackParts = null; }

        void UpdateWrack()
        {
            if (world.lastWaveDay >= 0 && world.lastWaveDay != wrackDay) MakeWrack();
            if (wrack == null || wrackParts == null) return;
            float age = world.Day - wrackDay, keep = 1f - Mathf.Clamp01((age - 3f) / 40f);
            int shown = Mathf.CeilToInt(wrackParts.Length * keep);
            for (int i = 0; i < wrackParts.Length; i++) if (wrackParts[i] != null && wrackParts[i].gameObject.activeSelf != (i < shown)) wrackParts[i].gameObject.SetActive(i < shown);
            if (shown == 0) { Destroy(wrack); wrack = null; wrackParts = null; }
        }

        void MakeWrack()
        {
            wrackDay = world.lastWaveDay;
            if (wrack != null) Destroy(wrack);
            wrack = new GameObject("Wrack");
            var rnd = new System.Random(wrackDay * 31 + 7);
            var wood = ArtLibrary.ColorMat(new Color(0.42f, 0.36f, 0.29f), 0.08f);
            var pale = ArtLibrary.ColorMat(new Color(0.62f, 0.58f, 0.5f), 0.06f);       // bleached, barkless
            var weed = ArtLibrary.ColorMat(new Color(0.16f, 0.2f, 0.09f), 0.35f);
            var plank = ArtLibrary.ColorMat(new Color(0.5f, 0.38f, 0.24f), 0.1f);
            float lo = World.SeaLevel + world.seaRise + 0.3f, hi = World.SeaLevel + world.seaRise + Mathf.Max(1.5f, world.lastWavePeak * 0.85f);
            var parts = new System.Collections.Generic.List<Transform>();
            for (int tries = 0; tries < 6000 && parts.Count < 220; tries++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = (float)rnd.NextDouble() * 900f;
                var q = world.lastWave + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                float h = world.HeightAt(q);
                if (h < lo || h > hi || !world.IsWalkable(q)) continue;
                // most of it lies where the water stood longest, at the top of its reach
                if (rnd.NextDouble() < 0.6 && h < lo + (hi - lo) * 0.5f) continue;
                int kind = rnd.Next(10);
                PrimitiveType pt = kind < 4 ? PrimitiveType.Cylinder : kind < 7 ? PrimitiveType.Cylinder : kind < 9 ? PrimitiveType.Sphere : PrimitiveType.Cube;
                var go = GameObject.CreatePrimitive(pt); Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(wrack.transform, false);
                Vector3 at = new Vector3(q.x, h, q.y);
                float yaw = (float)rnd.NextDouble() * 360f;
                if (kind < 4)
                {   // a log, lying
                    float len = 1.5f + (float)rnd.NextDouble() * 4f, rad = 0.12f + (float)rnd.NextDouble() * 0.2f;
                    go.transform.SetPositionAndRotation(at + Vector3.up * rad * 0.7f, Quaternion.Euler(0f, yaw, 90f + (float)rnd.NextDouble() * 6f - 3f));
                    go.transform.localScale = new Vector3(rad * 2f, len * 0.5f, rad * 2f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = rnd.NextDouble() < 0.4 ? pale : wood;
                }
                else if (kind < 7)
                {   // a torn branch
                    float len = 0.8f + (float)rnd.NextDouble() * 1.6f;
                    go.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler((float)rnd.NextDouble() * 20f, yaw, 84f));
                    go.transform.localScale = new Vector3(0.06f, len * 0.5f, 0.06f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = wood;
                }
                else if (kind < 9)
                {   // a heap of seaweed
                    float w = 0.5f + (float)rnd.NextDouble() * 1.2f;
                    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                    go.transform.localScale = new Vector3(w, 0.12f, w * 0.6f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = weed;
                }
                else
                {   // a broken plank
                    go.transform.SetPositionAndRotation(at + Vector3.up * 0.03f, Quaternion.Euler((float)rnd.NextDouble() * 10f, yaw, 0f));
                    go.transform.localScale = new Vector3(0.22f, 0.04f, 0.8f + (float)rnd.NextDouble() * 1.4f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = plank;
                }
                parts.Add(go.transform);
            }
            // shuffle so that what goes first is spread along the shore
            for (int i = parts.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (parts[i], parts[j]) = (parts[j], parts[i]); }
            wrackParts = parts.ToArray();
            WrackPieces = wrackParts.Length;
        }
    }
}
