using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Faces and bodies up close: every head a little its own shape, bodies that go thin in a hungry season and
    /// fill out in good years, beads and shells round the neck in the early ages and metal torcs later.</summary>
    public partial class CreatureView
    {
        readonly Dictionary<int, float> fedShown = new Dictionary<int, float>();
        readonly Dictionary<int, (GameObject go, int kind)> necklaces = new Dictionary<int, (GameObject, int)>();
        public static int Necklaces, HeadsShaped;

        /// <summary>How well fed someone looks (0.88 thin .. 1.06 well-fed), following their hunger slowly.</summary>
        float Nourished(Person p)
        {
            float want = p.AgeYears < 12f ? 1f : Mathf.Lerp(1.06f, 0.88f, Mathf.Clamp01((p.hunger - 0.25f) / 0.6f));
            if (!fedShown.TryGetValue(p.id, out var f)) f = want;
            f = Mathf.MoveTowards(f, want, Time.deltaTime * 0.004f);      // weeks of hunger show, a bad day does not
            fedShown[p.id] = f;
            return f;
        }

        static float Hash(int id, int salt) { uint h = (uint)(id * 73856093) ^ (uint)(salt * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffff) / 65535f; }

        void Looks(Vector3 camPos)
        {
            Necklaces = 0; HeadsShaped = 0;
            float now = Time.time;
            foreach (var kv in bodies)
            {
                var b = kv.Value; var p = sim.Get(kv.Key);
                if (p == null || b.head == null || b.babyMode != 0 || !b.rig.root.activeSelf) continue;
                float d2 = (b.rig.root.transform.position - camPos).sqrMagnitude;
                // each head its own shape: a little wider or narrower, longer or rounder (scaled bone, after the animation)
                if (d2 < 40f * 40f && p.AgeYears >= 6f)
                {
                    float w = 0.95f + Hash(p.id, 1) * 0.1f, h = 0.96f + Hash(p.id, 2) * 0.08f, dpt = 0.96f + Hash(p.id, 3) * 0.08f;
                    var rest = b.headRest != Vector3.zero ? b.headRest * (b.babyBody ? 1f : b.headScale) : Vector3.one;
                    b.head.localScale = Vector3.Scale(rest, new Vector3(w, h, dpt));
                    HeadsShaped++;
                }
                Necklace(b, p, d2);
            }
        }

        void Necklace(Body b, Person p, float d2)
        {
            int kind = 0;
            if (p.tribe >= 0 && p.tribe < sim.tribes.Count && p.AgeYears >= 12f && d2 < 30f * 30f && Hash(p.id, 7) < 0.55f)
            {
                var era = sim.tribes[p.tribe].era;
                kind = era <= Era.NewStoneAge ? (sim.TribeHas(p.tribe, Idea.Painting) || sim.TribeHas(p.tribe, Idea.BoneNeedles) ? 1 : 0) : era <= Era.IronAge ? 2 : 0;
            }
            necklaces.TryGetValue(p.id, out var nk);
            if (kind == 0) { if (nk.go != null && nk.go.activeSelf) nk.go.SetActive(false); return; }
            if (nk.go == null || nk.kind != kind) { if (nk.go != null) Destroy(nk.go); nk = (MakeNecklace(kind, p.id), kind); necklaces[p.id] = nk; }
            nk.go.SetActive(true);
            float k = b.pelvis != null ? Mathf.Clamp(Vector3.Distance(b.head.position, b.pelvis.position) / 0.62f, 0.35f, 1.3f) : 1f;
            var fwd = b.rig.facing * Vector3.forward;
            nk.go.transform.position = b.head.position - Vector3.up * 0.1f * k + fwd * 0.02f * k;
            nk.go.transform.rotation = b.rig.facing * Quaternion.Euler(18f, 0, 0);      // lying on the chest at the front
            nk.go.transform.localScale = Vector3.one * k;
            Necklaces++;
        }

        GameObject MakeNecklace(int kind, int id)
        {
            InsigniaMats();
            var root = new GameObject("Necklace"); root.transform.SetParent(transform, false);
            var shell = new Material(Shader.Find("Standard")) { color = Hash(id, 9) < 0.5f ? new Color(0.9f, 0.86f, 0.78f) : new Color(0.75f, 0.45f, 0.3f) }; shell.SetFloat("_Glossiness", 0.4f);
            const float R = 0.085f;
            if (kind == 1)
            {
                // beads and shells on a cord, the front ones hanging lower
                for (int i = 0; i < 14; i++)
                {
                    float a = (i / 14f - 0.5f) * Mathf.PI * 1.3f;
                    var at = new Vector3(Mathf.Sin(a) * R, -Mathf.Cos(a) * 0.02f - (1f - Mathf.Abs(a)) * 0.03f, Mathf.Cos(a) * R * 0.9f);
                    Part(root, PrimitiveType.Sphere, i % 3 == 0 ? shell : boneMat, at, Vector3.one * (i % 3 == 0 ? 0.02f : 0.013f), default);
                }
                Part(root, PrimitiveType.Sphere, ochreMat, new Vector3(0, -0.075f, R * 0.95f), new Vector3(0.03f, 0.04f, 0.012f), default);      // a pendant
            }
            else
            {
                // a twisted metal torc, open at the front
                for (int i = 0; i < 16; i++)
                {
                    float a = (i / 16f) * Mathf.PI * 1.8f + Mathf.PI * 0.1f;
                    Part(root, PrimitiveType.Cylinder, gold, new Vector3(Mathf.Sin(a) * R, 0f, -Mathf.Cos(a) * R), new Vector3(0.012f, 0.02f, 0.012f), new Vector3(90f, a * Mathf.Rad2Deg, 0));
                }
            }
            return root;
        }

    }
}
