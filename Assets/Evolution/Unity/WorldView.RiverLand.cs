using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Rivers that change the land: each flood leaves mud bars along the banks and uprooted trees lying where the
    /// water dropped them, and over many floods the river builds new land at its mouth — sandbanks with reeds that
    /// grow out into the sea.</summary>
    public partial class WorldView
    {
        GameObject deltas, silt; int deltaKey = -1, siltDay = -1;
        public static int DeltaBanks, SiltPieces; public static Vector3 FirstSilt;
        public static int TestFloods = -1;

        void UpdateRiverLand()
        {
            int floods = TestFloods >= 0 ? TestFloods : world.floodCount;
            int key = Mathf.Min(floods, 9) * 1000 + Mathf.RoundToInt(world.seaRise * 10f);
            if (key != deltaKey) { deltaKey = key; MakeDeltas(floods); }
            if (world.lastFloodDay >= 0 && world.lastFloodDay != siltDay && world.Day - world.lastFloodDay < 60) MakeSilt();
            if (silt != null && world.Day - siltDay > 60) { Destroy(silt); silt = null; }
        }

        void MakeDeltas(int floods)
        {
            if (deltas != null) Destroy(deltas);
            DeltaBanks = 0;
            if (floods <= 0 || world.rivers.Count == 0) return;
            deltas = new GameObject("River deltas");
            var sand = ArtLibrary.ColorMat(new Color(0.58f, 0.52f, 0.4f), 0.25f);
            var mud = ArtLibrary.ColorMat(new Color(0.42f, 0.36f, 0.27f), 0.2f);
            var reed = ArtLibrary.ColorMat(new Color(0.45f, 0.5f, 0.25f), 0.05f);
            float sea = World.SeaLevel + world.seaRise;
            int banks = Mathf.Min(floods, 9);
            foreach (var rv in world.rivers)
            {
                int n = rv.path.Count; if (n < 4 || rv.still) continue;
                var mouth = rv.path[n - 1]; var dir = (rv.path[n - 1] - rv.path[n - 4]).Normalized;
                var side = new Vec2(-dir.y, dir.x);
                var rnd = new System.Random(n * 17 + (int)mouth.x);
                for (int i = 0; i < banks * 2; i++)
                {
                    // fan out from the mouth into the sea: older banks nearer, newer further out
                    float along = 6f + (i / 2) * 9f + (float)rnd.NextDouble() * 5f, across = ((float)rnd.NextDouble() - 0.5f) * (12f + i * 5f);
                    var q = mouth + dir * along + side * across;
                    if (world.HeightAt(q) > sea + 0.5f) continue;      // only out in the water
                    float sz = 5f + (float)rnd.NextDouble() * 7f;
                    var bank = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bank.GetComponent<Collider>());
                    bank.transform.SetParent(deltas.transform, false);
                    bank.transform.SetPositionAndRotation(new Vector3(q.x, sea - 0.26f, q.y), Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0));
                    bank.transform.localScale = new Vector3(sz * 0.8f, 0.6f, sz * 1.5f);      // just breaking the surface
                    bank.GetComponent<MeshRenderer>().sharedMaterial = i % 3 == 0 ? mud : sand;
                    // reeds on the older banks
                    if (i < banks)
                        for (int k = 0; k < 10; k++)
                        {
                            var rq = q + new Vec2(((float)rnd.NextDouble() - 0.5f) * sz * 0.6f, ((float)rnd.NextDouble() - 0.5f) * sz * 1.1f);
                            var rd = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(rd.GetComponent<Collider>());
                            rd.transform.SetParent(deltas.transform, false);
                            float h = 0.8f + (float)rnd.NextDouble() * 0.9f;
                            rd.transform.SetPositionAndRotation(new Vector3(rq.x, sea + 0.15f + h * 0.5f, rq.y), Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 14f, 0, ((float)rnd.NextDouble() - 0.5f) * 14f));
                            rd.transform.localScale = new Vector3(0.05f, h * 0.5f, 0.05f);
                            rd.GetComponent<MeshRenderer>().sharedMaterial = reed;
                        }
                    DeltaBanks++;
                }
            }
        }

        void MakeSilt()
        {
            siltDay = world.lastFloodDay;
            if (silt != null) Destroy(silt);
            silt = new GameObject("Flood silt");
            SiltPieces = 0;
            var mud = ArtLibrary.ColorMat(new Color(0.4f, 0.33f, 0.24f), 0.35f);
            var wood = ArtLibrary.ColorMat(new Color(0.38f, 0.3f, 0.22f), 0.08f);
            var rnd = new System.Random(siltDay * 13 + 5);
            foreach (var rv in world.rivers)
                for (int i = 2; i < (rv.still ? 0 : rv.path.Count - 2); i += 3)
                {
                    var a = rv.path[i]; var d = (rv.path[i + 1] - rv.path[i - 1]).Normalized; var side = new Vec2(-d.y, d.x);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (rnd.NextDouble() < 0.45) continue;
                        var q = a + side * (s * (rv.width[i] * 0.5f + 2f + (float)rnd.NextDouble() * 6f));
                        if (world.IsWaterAt(q)) continue;
                        float h = world.HeightAt(q);
                        if (h > rv.level[i] + 2.5f) continue;      // only where the flood reached
                        bool log = rnd.NextDouble() < 0.25;
                        var go = GameObject.CreatePrimitive(log ? PrimitiveType.Cylinder : PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>());
                        go.transform.SetParent(silt.transform, false);
                        if (log)
                        {
                            float len = 2f + (float)rnd.NextDouble() * 5f;
                            go.transform.SetPositionAndRotation(new Vector3(q.x, h + 0.2f, q.y), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 88f));
                            go.transform.localScale = new Vector3(0.35f, len * 0.5f, 0.35f);
                            go.GetComponent<MeshRenderer>().sharedMaterial = wood;
                        }
                        else
                        {
                            float sz = 2f + (float)rnd.NextDouble() * 4f;
                            go.transform.SetPositionAndRotation(new Vector3(q.x, h - 0.05f, q.y), Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0));
                            go.transform.localScale = new Vector3(sz * 0.6f, 0.18f, sz * 1.4f);
                            go.GetComponent<MeshRenderer>().sharedMaterial = mud;
                        }
                        if (SiltPieces == 0) FirstSilt = go.transform.position;
                        SiltPieces++;
                    }
                }
        }
    }
}
