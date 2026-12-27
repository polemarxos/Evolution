using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>Working animals: a horse (or an ox) model that other parts of the world can use — wagons in the
    /// towns, the plough team in the fields — and people riding out on the tribe's horses once they know riding.</summary>
    public partial class CreatureView
    {
        /// <summary>An animated animal model owned by someone else (a wagon, a plough team).</summary>
        public class Steed
        {
            private Rig rigF; internal void SetRig(object r) { rigF = (Rig)r; }
            Rig rig => rigF;
            public GameObject Root => rig.root;
            public void Play(string clip, float speed) { if (rig.Has(clip)) rig.Play(clip, speed); else if (rig.Has("Idle")) rig.Play("Idle", 1f); }
            public bool Has(string clip) => rig.Has(clip);
            public float Scale => rig.scale;
            /// <summary>Plays again from scratch, and keeps playing it each time the animal's scene is shown again.</summary>
            public void Keep(string clip, float speed) { var k = Root.GetComponent<SteedClip>() ?? Root.AddComponent<SteedClip>(); k.steed = this; k.clip = clip; k.speed = speed; Play(clip, speed); }
            internal void Replay(string clip, float speed) { rig.current = null; Play(clip, speed); }
        }

        public class SteedClip : MonoBehaviour
        {
            public Steed steed; public string clip; public float speed = 1f; bool pending;
            void OnEnable() { pending = true; }
            void LateUpdate() { if (!pending || steed == null) return; pending = false; steed.Replay(clip, speed); }
        }

        /// <summary>A horse (bay, chestnut or grey by seed) or, with ox = true, a dark draught ox.</summary>
        public Steed MakeSteed(Transform parent, int seed, bool ox = false)
        {
            if (horsePrefab == null) LoadAnimalPrefabs();
            var prefab = ox ? bullPrefab : horsePrefab;
            if (prefab == null) return null;
            float h = ox ? 1.55f : 1.62f;
            var s = new Steed(); var sr = MakeRig(prefab, parent, ox ? "Ox" : "Horse"); s.SetRig(sr);
            if (sr.model == null) return null;
            sr.scale = ScaleFor(prefab, ox ? 1.85f : 1.75f) * (h / (ox ? 1.85f : 1.75f));
            sr.model.localScale = Vector3.one * sr.scale;
            Color[] coats = ox ? new[] { new Color(0.22f, 0.15f, 0.1f), new Color(0.35f, 0.25f, 0.17f) }
                               : new[] { new Color(0.42f, 0.24f, 0.13f), new Color(0.55f, 0.32f, 0.16f), new Color(0.2f, 0.14f, 0.1f), new Color(0.62f, 0.6f, 0.57f) };
            Color tint = coats[Mathf.Abs(seed) % coats.Length];
            foreach (var r in sr.model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Icosphere")) { r.enabled = false; continue; }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("Main")) continue;
                    var pb = new MaterialPropertyBlock();
                    pb.SetColor(ColorId, tint * (mats[i].name == "Main_Light" ? 1.6f : 1f));
                    r.SetPropertyBlock(pb, i);
                }
            }
            if (sr.anim != null) sr.anim.cullingType = AnimationCullingType.BasedOnRenderers;
            s.Play("Idle", 1f);
            return s;
        }

        /// <summary>Round nine: any of the island's animal models for a town scene (a dog on a lead, the zoo): "dog", "wolf",
        /// "stag", "deer", "fox", "alpaca", "cow", "bull", at a height in metres, with the coat tint given (or its own).</summary>
        public Steed MakeBeast(Transform parent, string kind, float h, Color? tint = null)
        {
            if (horsePrefab == null) LoadAnimalPrefabs();
            var prefab = kind == "dog" ? dogPrefab : kind == "wolf" ? wolfPrefab : kind == "stag" ? stagPrefab : kind == "deer" ? deerPrefab : kind == "fox" ? foxPrefab : kind == "alpaca" ? alpacaPrefab : kind == "cow" ? cowPrefab : kind == "bull" ? bullPrefab : horsePrefab;
            if (prefab == null) return null;
            var s = new Steed(); var sr = MakeRig(prefab, parent, kind); s.SetRig(sr);
            if (sr.model == null) return null;
            sr.scale = ScaleFor(prefab, h);
            sr.model.localScale = Vector3.one * sr.scale;
            foreach (var r in sr.model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Icosphere")) { r.enabled = false; continue; }
                if (tint == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("Main")) continue;
                    var pb = new MaterialPropertyBlock(); pb.SetColor(ColorId, tint.Value * (mats[i].name == "Main_Light" ? 1.6f : 1f)); r.SetPropertyBlock(pb, i);
                }
            }
            if (sr.anim != null) sr.anim.cullingType = AnimationCullingType.BasedOnRenderers;
            s.Play("Idle", 1f);
            return s;
        }

        /// <summary>How far a horse walks in one Walk clip cycle at scale 1 (for matching legs to ground speed).</summary>
        public float SteedStride(Steed s, string clip) => StrideOr(horsePrefab, clip, clip == "Gallop" ? 7f : 1.4f) * s.Scale;

        // ---------------------------------------------------------------- riding

        public static bool TestRiding; public static int RidersNow;
        /// <summary>For the visual test: where a person's horse is and whether it shows.</summary>
        public string SteedInfo(int id)
        {
            if (!bodies.TryGetValue(id, out var b)) return "no body";
            if (b.steed == null) return $"no steed (mountWant {b.mountWant}, baby {b.babyMode})";
            var root = b.steed.Root; var rs = root.GetComponentsInChildren<Renderer>(true);
            int on = 0; Bounds bb = default; bool first = true;
            foreach (var r in rs) if (r.enabled && r.gameObject.activeInHierarchy) { on++; if (first) { bb = r.bounds; first = false; } else bb.Encapsulate(r.bounds); }
            return $"steed active {root.activeInHierarchy} at {root.transform.position} scale {b.steed.Scale:0.###} lossy {root.transform.lossyScale.x:0.###}, renderers {on}/{rs.Length} bounds {bb.center} size {bb.size}, rider at {b.rig.root.transform.position}";
        }
        readonly Dictionary<int, (bool has, float t)> tribeHorses = new Dictionary<int, (bool, float)>();

        bool TribeHasHorses(int tribe)
        {
            if (tribeHorses.TryGetValue(tribe, out var c) && Time.time - c.t < 5f) return c.has;
            bool has = false;
            foreach (var a in world.animals) if (a.alive && a.species == Species.Horse && a.ownerTribe == tribe) { has = true; break; }
            tribeHorses[tribe] = (has, Time.time);
            return has;
        }

        /// <summary>Out on a long way from home (hunting, exploring, travelling) a grown-up of a riding people goes
        /// on horseback: the horse walks or gallops with the pace, the rider sits astride.</summary>
        bool Mounted(Person p, Body b, bool moving)
        {
            if (p == null || !p.alive || !p.IsAdult || p.onBoat || p.driving || b.babyMode != 0 || b.carried) return false;
            if (p.tribe < 0 || p.tribe >= sim.tribes.Count) return false;
            // the simulation decides (a long way out, a riding people with horses): see TownLife.TownTravelSpeed
            if (!TestRiding && !p.riding) return false;
            return moving || TestRiding;
        }

        /// <summary>Puts the horse under a mounted rider and lifts the rider into the saddle; hides it otherwise.</summary>
        void UpdateRiding(Person p, Body b, ref Vector3 pos, bool mounted, float speedMs)
        {
            if (!mounted)
            {
                if (b.steed != null && b.steed.Root.activeSelf) b.steed.Root.SetActive(false);
                b.riding = false;
                return;
            }
            if (b.steed == null) b.steed = MakeSteed(transform, p.id * 7 + 3);
            if (b.steed == null) return;
            if (!b.steed.Root.activeSelf) b.steed.Root.SetActive(true);
            b.riding = true; RidersNow++;
            b.steed.Root.transform.SetPositionAndRotation(pos, b.rig.facing);
            if (speedMs < 0.3f) b.steed.Play("Idle", 1f);
            else if (speedMs < 3.2f) b.steed.Play("Walk", Mathf.Clamp(speedMs / Mathf.Max(0.3f, SteedStride(b.steed, "Walk")), 0.3f, 2.5f));
            else b.steed.Play("Gallop", Mathf.Clamp(speedMs / Mathf.Max(1f, SteedStride(b.steed, "Gallop")), 0.4f, 2.5f));
            // astride: the seated rider's hips at the horse's back, a little behind the withers
            float back = 1.18f * (b.steed.Scale / Mathf.Max(0.001f, ScaleFor(horsePrefab, 1.75f))) * (1.62f / 1.75f);
            pos += Vector3.up * (back - 0.42f * b.rig.scale) - b.rig.facing * Vector3.forward * 0.15f;
        }
    }
}
