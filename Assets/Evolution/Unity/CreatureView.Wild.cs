using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// A wolf howling lifts its muzzle to the sky and the pack near it joins in; in spring a vixen has cubs tumbling
    /// about her; cattle and horses at pasture carry a few small birds on their backs, picking at the flies.
    /// </summary>
    public partial class CreatureView
    {
        static readonly Dictionary<int, float> howlFrom = new Dictionary<int, float>();
        public static bool TestHowl, TestCubs, TestRiders; public static int Howling, Cubs, Riders;

        public static void Howl(Animal wolf, World w)
        {
            howlFrom[wolf.id] = Time.time;
            int n = 0;
            foreach (var a in w.animals)
                if (a.alive && a.species == Species.Wolf && a.id != wolf.id && a.herd == wolf.herd && Vec2.SqrDist(a.pos, wolf.pos) < 80f * 80f && n++ < 4)
                    howlFrom[a.id] = Time.time + 0.8f + n * 0.6f;
        }

        static Mesh cubBirdMesh;
        void WildLife(Beast b, float t, Vector3 camPos)
        {
            if (b.rig.model == null) return;
            float d2 = (b.rig.root.transform.position - camPos).sqrMagnitude;
            Vector3 fwd = b.rig.facing * Vector3.forward, right = Vector3.Cross(Vector3.up, fwd);
            // howling: neck and head swing up over a second, held, then down
            if (b.species == Species.Wolf && b.neck != null && b.head != null && d2 < 120f * 120f)
            {
                float since = howlFrom.TryGetValue(b.animalId, out var hf) ? t - hf : 99f;
                float want = TestHowl || since > 0f && since < 4.5f ? 1f : 0f;
                b.howl = Mathf.MoveTowards(b.howl, want, Time.deltaTime * 1.6f);
                if (b.howl > 0.01f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, b.howl);
                    b.neck.rotation = Quaternion.AngleAxis(-32f * k, right) * b.neck.rotation;
                    b.head.rotation = Quaternion.AngleAxis(-30f * k, right) * b.head.rotation;
                    Howling++;
                }
            }
            if (d2 > 50f * 50f) { if (b.cubs != null) foreach (var c in b.cubs) if (c != null) c.gameObject.SetActive(false); if (b.riders != null) foreach (var r in b.riders) if (r != null) r.gameObject.SetActive(false); return; }
            float doy = world.DayOfYear, hour = world.HourOfDay;
            // fox cubs: born in early spring, out playing at the den mouth from late April to midsummer, near dusk and dawn
            bool cubTime = TestCubs || (doy > 110f && doy < 185f && (hour > 17f || hour < 8f));
            // bear cubs: two, with the she-bear from late spring to autumn, by day
            bool bearCubs = b.species == Species.Bear && b.animalId % 2 == 0 && (TestCubs || doy > 110f && doy < 280f && hour > 7f && hour < 19f);
            if (b.species == Species.Bear && b.animalId % 2 == 0) { cubTime = bearCubs; }
            if ((b.species == Species.Fox || b.species == Species.Bear) && b.animalId % 2 == 0)
            {
                var cubPrefab = b.species == Species.Fox ? foxPrefab : b.prefab;
                int nCubs = b.species == Species.Fox ? 3 : 2;
                if (cubTime && b.cubs == null && cubPrefab != null)
                {
                    b.cubs = new List<Transform>();
                    for (int i = 0; i < nCubs; i++)
                    {
                        var c = Instantiate(cubPrefab, b.rig.root.transform.parent, false);
                        c.name = "FoxCub";
                        float s = b.rig.scale * (b.species == Species.Bear ? 0.36f : 0.42f);
                        c.transform.localScale = Vector3.one * s;
                        foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
                        foreach (var r in c.GetComponentsInChildren<Renderer>())
                        {
                            if (r.name.StartsWith("Icosphere")) { r.enabled = false; continue; }
                            // the mother's coat, without her fur shell layers (those need her shell mesh)
                            var mom = b.rig.model.GetComponentInChildren<SkinnedMeshRenderer>();
                            var sm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : null;
                            if (mom != null && sm != null) { var mats = new Material[sm.subMeshCount]; for (int m = 0; m < mats.Length; m++) mats[m] = mom.sharedMaterials[Mathf.Min(m, mom.sharedMaterials.Length - 1)]; r.sharedMaterials = mats; }
                        }
                        var an = c.GetComponentInChildren<Animation>();
                        b.cubs.Add(c.transform);
                    }
                }
                if (b.cubs != null)
                {
                    for (int i = 0; i < b.cubs.Count; i++)
                    {
                        var c = b.cubs[i]; if (c == null) continue;
                        c.gameObject.SetActive(cubTime);
                        if (!cubTime) continue;
                        // round and round their mother, pouncing on each other
                        float spread = b.species == Species.Bear ? 2.2f : 1f;
                        float a = t * (0.9f + i * 0.25f) / spread + i * 2.1f, r = (1.1f + 0.5f * Mathf.Sin(t * 0.7f + i)) * spread;
                        var at = b.rig.root.transform.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                        at.y = world.HeightAt(new Vec2(at.x, at.z)) + Mathf.Max(0f, Mathf.Sin(t * 5f + i * 1.7f)) * 0.12f;
                        c.position = at;
                        c.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
                        var an = c.GetComponentInChildren<Animation>();
                        if (an != null)
                        {
                            string want = null; foreach (AnimationState st in an) if (st.name.EndsWith("Gallop")) { want = st.name; break; }
                            if (want != null && !an.IsPlaying(want)) { an.Play(want); an[want].speed = 1.4f; }
                        }
                        Cubs++;
                    }
                }
            }
            // birds on the backs of grazing cattle and horses
            if ((b.species == Species.Aurochs || b.species == Species.Horse) && (b.owned || TestRiders) && b.animalId % 3 == 0)
            {
                bool day = TestRiders || hour > 7f && hour < 18f && world.Season != Season.Winter;
                if (day && b.riders == null)
                {
                    if (cubBirdMesh == null)
                    {
                        var v = new List<Vector3>(); var n = new List<Vector3>(); var cc = new List<Color>(); var tr = new List<int>();
                        Color w = new Color(0.95f, 0.94f, 0.9f), y = new Color(0.9f, 0.7f, 0.2f);
                        PondLife.Ellipsoid(v, n, cc, tr, Vector3.zero, new Vector3(0.05f, 0.05f, 0.11f), _ => w, 8, 5);
                        PondLife.Ellipsoid(v, n, cc, tr, new Vector3(0, 0.07f, 0.09f), new Vector3(0.03f, 0.035f, 0.04f), _ => w, 6, 4);
                        PondLife.Ellipsoid(v, n, cc, tr, new Vector3(0, 0.065f, 0.15f), new Vector3(0.008f, 0.008f, 0.035f), _ => y, 4, 3);
                        cubBirdMesh = new Mesh { name = "Egret" }; cubBirdMesh.SetVertices(v); cubBirdMesh.SetNormals(n); cubBirdMesh.SetColors(cc); cubBirdMesh.SetTriangles(tr, 0); cubBirdMesh.RecalculateBounds();
                    }
                    b.riders = new List<Transform>();
                    var mat = new Material(Shader.Find("Evolution/Lit")) { enableInstancing = true, name = "Egret" }; mat.SetFloat("_UseVertexColor", 1f); mat.SetColor("_Color", Color.white);
                    for (int i = 0; i < 2; i++)
                    {
                        var g = new GameObject("Egret"); g.transform.SetParent(b.rig.root.transform, false);
                        g.AddComponent<MeshFilter>().sharedMesh = cubBirdMesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
                        b.riders.Add(g.transform);
                    }
                }
                if (b.riders != null)
                {
                    float top = b.height * 0.92f;
                    for (int i = 0; i < b.riders.Count; i++)
                    {
                        var r = b.riders[i]; r.gameObject.SetActive(day && b.lie < 0.3f);
                        if (!r.gameObject.activeSelf) continue;
                        // standing along the spine, turning about, now and then pecking
                        float z = (i == 0 ? 0.15f : -0.35f) * b.height;
                        r.localPosition = new Vector3(0, top - Mathf.Abs(z) * 0.08f, z) / Mathf.Max(0.01f, b.rig.root.transform.lossyScale.y);
                        float peck = Mathf.Max(0f, Mathf.Sin(t * 2.3f + i * 3f));
                        r.localRotation = Quaternion.Euler(peck * 35f, Mathf.Sin(t * 0.4f + i) * 120f, 0);
                        Riders++;
                    }
                }
            }
        }
    }
}

namespace Evolution.Game
{
    public partial class CreatureView
    {
        /// <summary>For the visual test: an animal's drawn position.</summary>
        public bool BeastAt(int id, out Vector3 at)
        {
            at = default;
            if (!beasts.TryGetValue(id, out var b) || b.rig.root == null) return false;
            at = b.rig.root.transform.position; return true;
        }
    }
}
