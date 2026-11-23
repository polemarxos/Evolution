using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evolution.Game
{
    /// <summary>Marks a clickable person.</summary>
    public class PersonTag : MonoBehaviour { public int personId; }

    /// <summary>Simple primitive-built bodies for people and animals, animated from what the simulation says they do.</summary>
    public class CreatureView : MonoBehaviour
    {
        Simulation sim;
        World world;

        class Body
        {
            public GameObject root;
            public Transform model, torso, head, hair, legL, legR, armL, armR, belly, spear, torch;
            public Renderer[] skinParts, clothParts;
            public Renderer hairR;
            public Color skin, hairColor;
            public float phase;
            public Vector3 lastPos;
            public Quaternion facing = Quaternion.identity;
        }

        class Beast
        {
            public GameObject root;
            public Transform[] legs;
            public float phase;
            public Vector3 lastPos;
            public Quaternion facing = Quaternion.identity;
        }

        readonly Dictionary<int, Body> bodies = new Dictionary<int, Body>();
        readonly Dictionary<int, Beast> beasts = new Dictionary<int, Beast>();
        readonly Dictionary<int, Vec2> prevPos = new Dictionary<int, Vec2>();
        readonly Dictionary<int, Color> skinOf = new Dictionary<int, Color>();
        readonly Dictionary<int, Color> hairOf = new Dictionary<int, Color>();
        MaterialPropertyBlock mpb;

        static readonly Color HideColor = new Color(0.45f, 0.32f, 0.2f);

        public void Init(Simulation s)
        {
            sim = s; world = s.world;
            mpb = new MaterialPropertyBlock();
            WorldView.EnsureMaterials();
        }

        /// <summary>Remember positions before a simulation step so motion can be smoothed.</summary>
        public void BeforeStep()
        {
            foreach (var p in sim.people) if (p.alive) prevPos[p.id] = p.pos;
            foreach (var a in world.animals) if (a.alive) prevPos[-a.id] = a.pos;
        }

        Vec2 Smoothed(int key, Vec2 now)
        {
            var g = EvolutionGame.Instance;
            if (g.FastMode || !prevPos.TryGetValue(key, out var prev)) return now;
            if (Vec2.Dist(prev, now) > 40) return now;
            float t = g.Interp;
            return new Vec2(Mathf.Lerp(prev.x, now.x, t), Mathf.Lerp(prev.y, now.y, t));
        }

        // ------------------------------------------------------------ people

        Color SkinFor(Person p)
        {
            if (skinOf.TryGetValue(p.id, out var c)) return c;
            var m = sim.Get(p.motherId); var f = sim.Get(p.fatherId);
            if (m != null && f != null) c = Color.Lerp(SkinFor(m), SkinFor(f), 0.5f) * Random.Range(0.96f, 1.04f);
            else c = Color.Lerp(new Color(0.85f, 0.66f, 0.52f), new Color(0.42f, 0.28f, 0.18f), Random.Range(0f, 1f));
            c.a = 1;
            skinOf[p.id] = c;
            return c;
        }

        Color HairFor(Person p)
        {
            if (hairOf.TryGetValue(p.id, out var c)) return c;
            var m = sim.Get(p.motherId); var f = sim.Get(p.fatherId);
            if (m != null && f != null) c = Random.value < 0.5f ? HairFor(m) : HairFor(f);
            else c = Color.Lerp(new Color(0.08f, 0.06f, 0.05f), new Color(0.55f, 0.38f, 0.2f), Random.Range(0f, 1f));
            hairOf[p.id] = c;
            return c;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = WorldView.LitMaterial;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }

        static Transform Limb(Transform parent, Vector3 pivot, Vector3 scale, string name)
        {
            var pv = new GameObject(name).transform;
            pv.SetParent(parent, false);
            pv.localPosition = pivot;
            Part(PrimitiveType.Capsule, pv, new Vector3(0, -scale.y, 0), scale, name + "Mesh");
            return pv;
        }

        Body MakeBody(Person p)
        {
            var b = new Body { root = new GameObject(p.name) };
            b.root.transform.SetParent(transform);
            var tag = b.root.AddComponent<PersonTag>(); tag.personId = p.id;
            var col = b.root.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.9f, 0); col.height = 1.9f; col.radius = 0.45f;
            b.model = new GameObject("Model").transform; b.model.SetParent(b.root.transform, false);
            b.torso = Part(PrimitiveType.Capsule, b.model, new Vector3(0, 1.15f, 0), new Vector3(0.42f, 0.36f, 0.27f), "Torso");
            b.head = Part(PrimitiveType.Sphere, b.model, new Vector3(0, 1.66f, 0.02f), new Vector3(0.24f, 0.27f, 0.25f), "Head");
            b.hair = Part(PrimitiveType.Sphere, b.model, new Vector3(0, 1.72f, -0.03f), new Vector3(0.26f, 0.22f, 0.26f), "Hair");
            b.legL = Limb(b.model, new Vector3(-0.11f, 0.86f, 0), new Vector3(0.15f, 0.43f, 0.15f), "LegL");
            b.legR = Limb(b.model, new Vector3(0.11f, 0.86f, 0), new Vector3(0.15f, 0.43f, 0.15f), "LegR");
            b.armL = Limb(b.model, new Vector3(-0.27f, 1.45f, 0), new Vector3(0.1f, 0.33f, 0.1f), "ArmL");
            b.armR = Limb(b.model, new Vector3(0.27f, 1.45f, 0), new Vector3(0.1f, 0.33f, 0.1f), "ArmR");
            b.belly = Part(PrimitiveType.Sphere, b.model, new Vector3(0, 1.0f, 0.12f), new Vector3(0.34f, 0.32f, 0.3f), "Belly");
            b.spear = Part(PrimitiveType.Cylinder, b.armR, new Vector3(0, -0.6f, 0.05f), new Vector3(0.04f, 1.1f, 0.04f), "Spear");
            b.spear.localRotation = Quaternion.Euler(80, 0, 0);
            b.torch = Part(PrimitiveType.Cylinder, b.armL, new Vector3(0, -0.62f, 0.15f), new Vector3(0.05f, 0.3f, 0.05f), "Torch");
            var tl = new GameObject("Flame").AddComponent<Light>();
            tl.transform.SetParent(b.torch, false); tl.transform.localPosition = Vector3.up * 1.4f;
            tl.type = LightType.Point; tl.color = new Color(1f, 0.6f, 0.25f); tl.range = 12f; tl.intensity = 1.8f;
            var flame = Part(PrimitiveType.Sphere, b.torch, Vector3.up * 1.2f, new Vector3(2.5f, 1.2f, 2.5f), "FlameBall");
            var fr = flame.GetComponent<Renderer>();
            fr.shadowCastingMode = ShadowCastingMode.Off;
            mpb.Clear(); mpb.SetColor("_Color", new Color(1f, 0.55f, 0.15f)); fr.SetPropertyBlock(mpb);
            var fm = new Material(WorldView.LitMaterial); fm.SetColor("_Emission", new Color(1f, 0.5f, 0.1f) * 2f); fr.sharedMaterial = fm;

            b.skin = SkinFor(p); b.hairColor = HairFor(p);
            b.skinParts = new[] { b.head.GetComponent<Renderer>(), b.armL.GetComponentInChildren<Renderer>(), b.armR.GetComponentInChildren<Renderer>(), b.belly.GetComponent<Renderer>() };
            b.clothParts = new[] { b.torso.GetComponent<Renderer>(), b.legL.GetComponentInChildren<Renderer>(), b.legR.GetComponentInChildren<Renderer>() };
            b.hairR = b.hair.GetComponent<Renderer>();
            Paint(b.spear.GetComponent<Renderer>(), new Color(0.45f, 0.33f, 0.2f));
            Paint(b.torch.GetComponent<Renderer>(), new Color(0.3f, 0.2f, 0.12f));
            return b;
        }

        void Paint(Renderer r, Color c)
        {
            mpb.Clear(); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb);
        }

        void UpdateBody(Person p, Body b, float dt)
        {
            Vec2 sp = Smoothed(p.id, p.pos);
            Vector3 pos = WorldView.ToWorld(world, sp);
            float moved = new Vector2(pos.x - b.lastPos.x, pos.z - b.lastPos.z).magnitude;
            Vector3 dir = pos - b.lastPos; dir.y = 0;
            if (dir.sqrMagnitude > 0.0004f) b.facing = Quaternion.Slerp(b.facing, Quaternion.LookRotation(dir), Mathf.Clamp01(dt * 8f));
            b.lastPos = pos;

            // Size by age and sex
            float y = p.AgeYears;
            float scale = y < 3 ? 0.32f + y * 0.06f : y < 15 ? 0.5f + (y - 3) / 12f * 0.45f : 1f;
            if (p.sex == Sex.Female) scale *= 0.94f;
            b.model.localScale = new Vector3(scale * (p.sex == Sex.Male ? 1.06f : 1f), scale, scale);

            // Colours
            Color skin = b.skin;
            Color cloth = p.wearsClothes ? HideColor : skin * 0.97f;
            foreach (var r in b.skinParts) Paint(r, skin);
            foreach (var r in b.clothParts) Paint(r, cloth);
            Color hair = y > 50 ? Color.Lerp(b.hairColor, new Color(0.8f, 0.8f, 0.78f), Mathf.InverseLerp(50, 65, y)) : b.hairColor;
            Paint(b.hairR, hair);
            b.hair.localScale = p.sex == Sex.Female ? new Vector3(0.28f, 0.36f, 0.3f) : new Vector3(0.26f, 0.2f, 0.26f);
            b.hair.localPosition = p.sex == Sex.Female ? new Vector3(0, 1.64f, -0.05f) : new Vector3(0, 1.73f, -0.03f);
            b.belly.gameObject.SetActive(p.pregnant && sim.world.Day - p.conceivedDay > 90);
            b.spear.gameObject.SetActive(p.Count(Item.Spear) > 0);
            b.torch.gameObject.SetActive(p.Count(Item.Torch) > 0);

            // Pose
            var act = p.action;
            bool sleeping = sim.IsAsleep(p);
            bool baby = p.Stage == LifeStage.Baby;
            bool walking = moved > 0.005f && !sleeping && !baby;
            bool working = act.arrived && !sleeping && (act.kind == ActionKind.Gather || act.kind == ActionKind.Forage || act.kind == ActionKind.Craft || act.kind == ActionKind.Build || act.kind == ActionKind.Experiment || act.kind == ActionKind.MakeFire || act.kind == ActionKind.Cook || act.kind == ActionKind.Plant || act.kind == ActionKind.Fish);
            bool sitting = act.arrived && !sleeping && (act.kind == ActionKind.Socialize || act.kind == ActionKind.WarmUp || act.kind == ActionKind.Idle || act.kind == ActionKind.Eat);
            if (EvolutionGame.Instance.FastMode) walking = act.kind != ActionKind.Idle && !act.arrived && !sleeping && !baby;

            b.phase += dt * (walking ? 9f : working ? 6f : 1f);
            float swing = walking ? Mathf.Sin(b.phase) * 32f : 0f;
            b.legL.localRotation = Quaternion.Euler(sitting ? -85f : swing, 0, 0);
            b.legR.localRotation = Quaternion.Euler(sitting ? -85f : -swing, 0, 0);
            float armWork = working ? -40f + Mathf.Sin(b.phase) * 35f : 0f;
            b.armL.localRotation = Quaternion.Euler(-swing * 0.8f + (working ? armWork * 0.5f : 0f) + (p.Count(Item.Torch) > 0 ? -60f : 0f), 0, 6f);
            b.armR.localRotation = Quaternion.Euler(swing * 0.8f + armWork, 0, -6f);

            Quaternion lie = sleeping ? Quaternion.Euler(-88f, 0, 0) : Quaternion.identity;
            float drop = sleeping ? 0.15f * scale : sitting ? -0.55f * scale : 0f;
            if (baby)
            {
                var mom = sim.Get(p.motherId);
                drop = 0.75f; lie = Quaternion.Euler(-60, 0, 0);
                if (mom != null && mom.alive && bodies.TryGetValue(mom.id, out var mb)) { pos = mb.root.transform.position + mb.facing * new Vector3(0.18f, 0, 0.25f); b.facing = mb.facing; }
            }
            b.model.localPosition = new Vector3(0, drop, 0);
            b.model.localRotation = lie;
            b.root.transform.SetPositionAndRotation(pos, b.facing);
        }

        // ------------------------------------------------------------ animals

        Beast MakeBeast(Animal a)
        {
            var bst = new Beast { root = new GameObject(a.species.ToString()) };
            bst.root.transform.SetParent(transform);
            bool deer = a.species == Species.Deer;
            Color c = deer ? new Color(0.55f, 0.37f, 0.22f) : new Color(0.42f, 0.42f, 0.42f);
            float h = deer ? 1.0f : 0.65f, len = deer ? 0.65f : 0.55f;
            var body = Part(PrimitiveType.Capsule, bst.root.transform, new Vector3(0, h, 0), new Vector3(deer ? 0.42f : 0.36f, len, deer ? 0.42f : 0.34f), "Body");
            body.localRotation = Quaternion.Euler(90, 0, 0);
            var neck = Part(PrimitiveType.Capsule, bst.root.transform, new Vector3(0, h + (deer ? 0.4f : 0.15f), len * 0.9f), new Vector3(0.16f, deer ? 0.32f : 0.18f, 0.16f), "Neck");
            neck.localRotation = Quaternion.Euler(deer ? 30 : 70, 0, 0);
            var head = Part(PrimitiveType.Sphere, bst.root.transform, new Vector3(0, h + (deer ? 0.72f : 0.25f), len * 1.15f + (deer ? 0.05f : 0.15f)), new Vector3(0.2f, 0.2f, deer ? 0.32f : 0.36f), "Head");
            var parts = new List<Renderer> { body.GetComponent<Renderer>(), neck.GetComponent<Renderer>(), head.GetComponent<Renderer>() };
            bst.legs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.13f : 0.13f, z = i < 2 ? len * 0.6f : -len * 0.6f;
                bst.legs[i] = Limb(bst.root.transform, new Vector3(x, h - 0.1f, z), new Vector3(0.08f, (h - 0.1f) / 2f, 0.08f), "Leg" + i);
                parts.Add(bst.legs[i].GetComponentInChildren<Renderer>());
            }
            if (!deer)
            {
                var tail = Part(PrimitiveType.Capsule, bst.root.transform, new Vector3(0, h, -len * 1.1f), new Vector3(0.1f, 0.25f, 0.1f), "Tail");
                tail.localRotation = Quaternion.Euler(-120, 0, 0);
                parts.Add(tail.GetComponent<Renderer>());
            }
            else if (a.id % 2 == 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var antler = Part(PrimitiveType.Cylinder, bst.root.transform, new Vector3(0.09f * s, h + 1.0f, len * 1.15f), new Vector3(0.03f, 0.22f, 0.03f), "Antler");
                    antler.localRotation = Quaternion.Euler(-15, 0, 25 * s);
                    Paint(antler.GetComponent<Renderer>(), new Color(0.8f, 0.75f, 0.6f));
                }
            }
            foreach (var r in parts) Paint(r, c * Random.Range(0.9f, 1.1f));
            return bst;
        }

        void UpdateBeast(Animal a, Beast bst, float dt)
        {
            Vec2 sp = Smoothed(-a.id, a.pos);
            Vector3 pos = WorldView.ToWorld(world, sp);
            Vector3 dir = pos - bst.lastPos; dir.y = 0;
            float moved = dir.magnitude;
            if (dir.sqrMagnitude > 0.0004f) bst.facing = Quaternion.Slerp(bst.facing, Quaternion.LookRotation(dir), Mathf.Clamp01(dt * 6f));
            bst.lastPos = pos;
            bool walking = moved > 0.003f || EvolutionGame.Instance.FastMode;
            bst.phase += dt * (walking ? 10f : 0f);
            for (int i = 0; i < 4; i++)
                bst.legs[i].localRotation = Quaternion.Euler(walking ? Mathf.Sin(bst.phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 30f : 0, 0, 0);
            bst.root.transform.SetPositionAndRotation(pos, bst.facing);
        }

        // ------------------------------------------------------------ frame

        readonly List<int> remove = new List<int>();
        Vector3 camPos;

        void Update()
        {
            if (sim == null) return;
            float dt = Time.unscaledDeltaTime;
            var cam = Camera.main;
            camPos = cam != null ? cam.transform.position : Vector3.zero;
            float far2 = 900f * 900f;

            foreach (var p in sim.people)
            {
                if (!p.alive) continue;
                if (!bodies.TryGetValue(p.id, out var b)) { b = MakeBody(p); bodies[p.id] = b; b.lastPos = WorldView.ToWorld(world, p.pos); }
                bool near = (WorldView.ToWorld(world, p.pos) - camPos).sqrMagnitude < far2;
                if (b.root.activeSelf != near) b.root.SetActive(near);
                if (near) UpdateBody(p, b, dt);
            }
            remove.Clear();
            foreach (var kv in bodies) { var p = sim.Get(kv.Key); if (p == null || !p.alive) { Destroy(kv.Value.root); remove.Add(kv.Key); } }
            foreach (var id in remove) bodies.Remove(id);

            foreach (var a in world.animals)
            {
                if (!a.alive) continue;
                if (!beasts.TryGetValue(a.id, out var bst)) { bst = MakeBeast(a); beasts[a.id] = bst; bst.lastPos = WorldView.ToWorld(world, a.pos); }
                bool near = (WorldView.ToWorld(world, a.pos) - camPos).sqrMagnitude < far2;
                if (bst.root.activeSelf != near) bst.root.SetActive(near);
                if (near) UpdateBeast(a, bst, dt);
            }
            remove.Clear();
            foreach (var kv in beasts) { var a = world.animals.Find(x => x.id == kv.Key); if (a == null || !a.alive) { Destroy(kv.Value.root); remove.Add(kv.Key); } }
            foreach (var id in remove) beasts.Remove(id);
        }

        /// <summary>Head position of a person for labels.</summary>
        public bool HeadPosition(Person p, out Vector3 pos)
        {
            pos = default;
            if (!bodies.TryGetValue(p.id, out var b) || !b.root.activeSelf) return false;
            pos = b.root.transform.position + Vector3.up * (2.1f * b.model.localScale.y);
            return true;
        }
    }
}
