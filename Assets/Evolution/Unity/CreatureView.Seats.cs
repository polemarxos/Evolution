using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// The sitting clips sit on a chair; out in the world there is no chair, so people sat on air. Anyone sitting near the
    /// camera now has something under them, sized to where their hips are: a log early on, a wooden stool from the
    /// industrial age, a folded fur for a baby put down on the ground.
    /// </summary>
    public partial class CreatureView
    {
        static Mesh logSeat, stoolSeat, furSeat;
        readonly Dictionary<int, GameObject> seats = new Dictionary<int, GameObject>();
        readonly Dictionary<int, int> seatKind = new Dictionary<int, int>();

        void Seats(Vector3 camPos)
        {
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                seats.TryGetValue(kv.Key, out var seat);
                string clip = b.rig.current;
                bool sitting = clip != null && clip.StartsWith("Sitting") && b.rig.root.activeSelf && !b.carried && b.pelvis != null
                               && (b.rig.root.transform.position - camPos).sqrMagnitude < 70f * 70f;
                var p = sitting ? sim.Get(kv.Key) : null;
                if (p == null || !p.alive || p.onBoat || p.driving) { if (seat != null && seat.activeSelf) seat.SetActive(false); continue; }

                float sc = b.rig.scale;
                Vector3 face = b.rig.facing * Vector3.forward;
                Vector3 under = b.pelvis.position - face * 0.04f * sc;
                float ground = world.HeightAt(new Vec2(under.x, under.z));
                float top = b.pelvis.position.y - (p.AgeYears < 1.5f ? 0.05f : 0.09f) * sc;
                float h = top - ground;
                if (h < 0.06f || h > 0.85f) { if (seat != null && seat.activeSelf) seat.SetActive(false); continue; }

                var tribe = sim.TribeOf(p);
                int kind = p.AgeYears < 1.5f ? 2 : tribe != null && tribe.era >= Era.Industry ? 1 : 0;
                if (seat == null || !seatKind.TryGetValue(kv.Key, out int k0) || k0 != kind)
                {
                    if (seat != null) Destroy(seat);
                    seat = new GameObject("Seat");
                    seat.transform.SetParent(transform, false);
                    seat.AddComponent<MeshFilter>().sharedMesh = kind == 0 ? LogSeat() : kind == 1 ? StoolSeat() : FurSeat();
                    var mr = seat.AddComponent<MeshRenderer>(); mr.sharedMaterial = WorldView.LitVertexMaterial;
                    seats[kv.Key] = seat; seatKind[kv.Key] = kind;
                }
                seat.SetActive(true);
                seat.transform.position = new Vector3(under.x, ground, under.z);
                seat.transform.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.z).sqrMagnitude > 0.001f ? new Vector3(face.x, 0, face.z) : Vector3.forward);
                // the meshes are one unit high: stretch them to the height of the hips
                seat.transform.localScale = kind == 0 ? new Vector3(0.8f * sc, h, h)
                                          : kind == 1 ? new Vector3(0.38f * sc, h, 0.38f * sc)
                                          : new Vector3(0.45f, h, 0.4f);
            }
            // seats of people who are gone
            List<int> gone = null;
            foreach (var id in seats.Keys) if (!bodies.ContainsKey(id)) (gone ??= new List<int>()).Add(id);
            if (gone != null) foreach (var id in gone) { Destroy(seats[id]); seats.Remove(id); seatKind.Remove(id); }
        }

        /// <summary>A short log lying across, one unit thick (scaled to the seat height).</summary>
        static Mesh LogSeat()
        {
            if (logSeat != null) return logSeat;
            var b = new MeshBuilder(61);
            var bark = new Color(0.4f, 0.31f, 0.22f).linear;
            b.Cylinder(new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), 0.5f, 0.47f, 10, bark);
            var cut = new Color(0.72f, 0.58f, 0.4f).linear;     // pale sawn ends
            for (int i = 0; i < 10; i++)
            {
                float a0 = i * Mathf.PI * 2f / 10f, a1 = (i + 1) * Mathf.PI * 2f / 10f;
                b.Tri(new Vector3(-0.501f, 0.5f, 0), new Vector3(-0.501f, 0.5f + Mathf.Sin(a1) * 0.5f, Mathf.Cos(a1) * 0.5f), new Vector3(-0.501f, 0.5f + Mathf.Sin(a0) * 0.5f, Mathf.Cos(a0) * 0.5f), cut, new Vector3(0, 0.5f, 0));
            }
            return logSeat = b.Build("LogSeat");
        }

        /// <summary>A three-legged wooden stool, one unit high and wide.</summary>
        static Mesh StoolSeat()
        {
            if (stoolSeat != null) return stoolSeat;
            var b = new MeshBuilder(62);
            var wood = new Color(0.5f, 0.36f, 0.24f).linear;
            b.Box(new Vector3(0, 0.95f, 0), new Vector3(1f, 0.1f, 1f), wood);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                var foot = new Vector3(Mathf.Cos(a) * 0.42f, 0f, Mathf.Sin(a) * 0.42f);
                b.Box(new Vector3(foot.x * 0.8f, 0.45f, foot.z * 0.8f), new Vector3(0.1f, 0.9f, 0.1f), wood * 0.85f);
            }
            return stoolSeat = b.Build("Stool");
        }

        /// <summary>A folded fur on the ground for a baby to sit on.</summary>
        static Mesh FurSeat()
        {
            if (furSeat != null) return furSeat;
            var b = new MeshBuilder(63);
            b.Blob(new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.5f, 0.5f), new Color(0.5f, 0.38f, 0.26f).linear, 0.12f, 3, 8);
            return furSeat = b.Build("FurSeat");
        }
    }
}
