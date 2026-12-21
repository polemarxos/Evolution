using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Crafts seen up close (within 30 m of the camera): flint chips fly from the hammerstone, sparks from copper on the
    /// anvil stone, the kiln spits sparks while someone works it, a pot grows between the potter's hands, a hide is
    /// scraped on its frame and cloth grows down a loom; each with its own sound.
    /// </summary>
    public partial class CreatureView
    {
        enum CraftKind { None, Stone, Metal, Kiln, Pottery, Hide, Loom, Spit, Fish, Bake, Stew }

        class Site { public GameObject go; public CraftKind kind; public Transform grow, extra; public bool used; }

        readonly Dictionary<int, Site> sites = new Dictionary<int, Site>();
        readonly Dictionary<int, float> nextStrike = new Dictionary<int, float>();
        ParticleSystem chips, sparks;
        static Mesh anvilMesh, frameMesh, hideMesh, loomMesh, clothMesh, debrisMesh, spitMesh, fishSpitMesh, bakeMesh;
        Light flash; float flashUntil;

        static CraftKind CraftOf(Person p)
        {
            var a = p.action;
            if (!a.arrived) return CraftKind.None;
            if (a.kind == ActionKind.Experiment) return CraftKind.Stone;
            if (a.kind != ActionKind.Craft) return CraftKind.None;
            var r = Simulation.RecipeFor(a.item);
            if (r == null) return CraftKind.None;
            switch (r.idea)
            {
                case Idea.Knapping: case Idea.StoneAxe: case Idea.Hafting: return CraftKind.Stone;
                case Idea.Metalwork: return CraftKind.Metal;
                case Idea.Charcoal: case Idea.Smelting: return CraftKind.Kiln;
                case Idea.Pottery: return CraftKind.Pottery;
                case Idea.Clothing: return CraftKind.Hide;
                case Idea.Weaving: return CraftKind.Loom;
                case Idea.Baking: return CraftKind.Bake;
                // once there are pots, every other cook stews the meat in a clay pot on three stones instead of roasting it
                case Idea.Cooking: return a.item == Item.CookedMeat ? (p.Knows(Idea.Pottery) && (p.id & 1) == 0 || TestStew ? CraftKind.Stew : CraftKind.Spit) : CraftKind.Fish;
            }
            return CraftKind.None;
        }

        static float Progress(Person p)
        {
            var r = Simulation.RecipeFor(p.action.item);
            if (r == null || r.minutes <= 0) return 0.5f;
            return Mathf.Clamp01(1f - p.action.workMinutes / r.minutes);
        }

        /// <summary>Called for people near the camera after the clips have posed them.</summary>
        void CraftWork(Person p, Body b, float t)
        {
            var kind = CraftOf(p);
            if (kind == CraftKind.None) return;
            Vector3 root = b.rig.root.transform.position;
            Vector3 face = b.rig.facing * Vector3.forward;
            Vector3 hand = b.handR != null ? b.handR.position : root + Vector3.up * 0.6f * b.rig.scale + face * 0.3f;

            // the work place in front of them: anvil stone, hide frame, pot, loom
            bool cooking = kind == CraftKind.Spit || kind == CraftKind.Fish || kind == CraftKind.Bake || kind == CraftKind.Stew;
            Fire hearth = cooking ? world.NearestFire(p.pos, 8f) : null;
            if (kind != CraftKind.Kiln && (!cooking || hearth != null))
            {
                float ahead = kind == CraftKind.Loom ? 0.75f : kind == CraftKind.Hide ? 0.7f : 0.42f;
                sites.TryGetValue(p.id, out var s);
                // made again when the work changes, or when the worker has moved away from it (or never stood at it)
                bool far = s != null && !cooking && Vector3.Distance(new Vector3(root.x, 0, root.z), new Vector3(s.go.transform.position.x, 0, s.go.transform.position.z)) > ahead * b.rig.scale + 0.7f;
                if (s == null || s.kind != kind || far)
                {
                    if (s != null) Destroy(s.go);
                    s = MakeSite(kind);
                    Vector3 at = cooking ? WorldView.ToWorld(world, hearth.pos) : root + face * ahead * b.rig.scale;
                    at.y = world.HeightAt(new Vec2(at.x, at.z));
                    s.go.transform.position = at;
                    Vector3 toward = cooking ? root - at : -face; toward.y = 0;
                    s.go.transform.rotation = Quaternion.LookRotation(toward.sqrMagnitude > 0.01f ? toward.normalized : Vector3.forward, Vector3.up);
                    sites[p.id] = s;
                }
                s.used = true;
                if (s.grow != null)
                {
                    float pr = Progress(p);
                    if (kind == CraftKind.Pottery) s.grow.localScale = new Vector3(1.4f, 0.4f + pr * 1.0f, 1.4f);
                    else if (kind == CraftKind.Loom) s.grow.localScale = new Vector3(1f, 0.08f + pr * 0.92f, 1f);
                    else if (kind == CraftKind.Stew) s.grow.localRotation = Quaternion.Euler(0f, t * 70f % 360f, 0f);      // the ladle goes round
                }
                if (kind == CraftKind.Stew && s.extra != null)
                    s.extra.localPosition = new Vector3(0f, 0.535f + Mathf.Sin(t * 9f + p.id) * 0.004f, 0f);      // the stew simmers
            }

            if (!nextStrike.TryGetValue(p.id, out float due)) due = t + Random.Range(0f, 0.6f);
            if (t < due) { nextStrike[p.id] = due; return; }
            var am = AudioManager.Instance;
            switch (kind)
            {
                case CraftKind.Stone:
                    nextStrike[p.id] = t + Random.Range(0.55f, 0.95f);
                    EmitChips(hand, face, 4 + Random.Range(0, 4));
                    am?.PlayWork(SfxSynth.Knap(Random.Range(0, 3)), hand, 0.55f, Random.Range(0.9f, 1.1f));
                    break;
                case CraftKind.Metal:
                {
                    nextStrike[p.id] = t + Random.Range(0.6f, 0.85f);
                    Vector3 at = sites.TryGetValue(p.id, out var an) ? an.go.transform.position + Vector3.up * 0.24f : hand;
                    EmitSparks(at, 18 + Random.Range(0, 12), false);
                    Flash(at, new Color(1f, 0.6f, 0.25f), 2.2f, 0.12f);
                    am?.PlayWork(SfxSynth.Anvil(Random.Range(0, 3)), hand, 0.5f, Random.Range(0.95f, 1.05f), 45f);
                    break;
                }
                case CraftKind.Kiln:
                {
                    nextStrike[p.id] = t + Random.Range(0.25f, 0.45f);
                    var k = world.NearestStructure(p.pos, StructureKind.Kiln, 15f, p.tribe);
                    if (k != null)
                    {
                        EmitSparks(WorldView.ToWorld(world, k.pos, 2.35f), 2 + Random.Range(0, 3), true);
                        // the fire mouth flares as it is fed and blown
                        Flash(WorldView.ToWorld(world, k.pos, 0.9f), new Color(1f, 0.45f, 0.15f), Random.Range(1.2f, 2.2f), 0.4f);
                    }
                    if (Random.value < 0.25f) am?.PlayWork(SfxSynth.Whoosh(Random.Range(0, 3)), hand, 0.45f, Random.Range(0.9f, 1.1f));
                    break;
                }
                case CraftKind.Pottery:
                    nextStrike[p.id] = t + Random.Range(0.9f, 1.6f);
                    am?.PlayWork(SfxSynth.Pat(Random.Range(0, 3)), hand, 0.45f, Random.Range(0.9f, 1.1f), 20f);
                    break;
                case CraftKind.Hide:
                    nextStrike[p.id] = t + Random.Range(0.8f, 1.3f);
                    am?.PlayWork(SfxSynth.Scrape(Random.Range(0, 3)), hand, 0.4f, Random.Range(0.9f, 1.1f), 20f);
                    break;
                case CraftKind.Spit: case CraftKind.Fish: case CraftKind.Bake:
                    nextStrike[p.id] = t + Random.Range(1.2f, 2.4f);
                    if (hearth != null) am?.PlayWork(SfxSynth.Sizzle(Random.Range(0, 3)), WorldView.ToWorld(world, hearth.pos, 0.5f), 0.4f, Random.Range(0.9f, 1.1f), 18f);
                    break;
                case CraftKind.Stew:
                    nextStrike[p.id] = t + Random.Range(0.6f, 1.4f);
                    if (hearth != null) am?.PlayWork(SfxSynth.Plip(Random.Range(0, 3)), WorldView.ToWorld(world, hearth.pos, 0.5f), 0.22f, Random.Range(0.5f, 0.7f), 14f);
                    break;
                case CraftKind.Loom:
                    nextStrike[p.id] = t + Random.Range(1.8f, 2.8f);
                    am?.PlayWork(SfxSynth.Beat(Random.Range(0, 3)), hand, 0.4f, Random.Range(0.9f, 1.1f), 20f);
                    break;
            }
        }

        /// <summary>Test helper: every crafter strikes on the next frame.</summary>
        public void TestCraftBurst() { var keys = new List<int>(nextStrike.Keys); foreach (var k in keys) nextStrike[k] = 0f; }
        public int CraftSites => sites.Count;
        public string ParticleInfo => $"chips {(chips != null ? chips.particleCount : 0)}, sparks {(sparks != null ? sparks.particleCount : 0)}";
        public Transform SiteOf(int id) => sites.TryGetValue(id, out var s) ? s.go.transform : null;

        /// <summary>Work places of people who stopped are taken away.</summary>
        void SweepSites()
        {
            FadeFlash();

            List<int> gone = null;
            foreach (var kv in sites)
            {
                if (kv.Value.used) { kv.Value.used = false; continue; }
                Destroy(kv.Value.go);
                (gone ??= new List<int>()).Add(kv.Key);
            }
            if (gone != null) foreach (var id in gone) { sites.Remove(id); nextStrike.Remove(id); }
        }

        Site MakeSite(CraftKind kind)
        {
            var s = new Site { kind = kind, go = new GameObject("Craft " + kind) };
            s.go.transform.SetParent(transform, false);
            void Piece(Mesh m, Transform parent, Vector3 pos, Vector3 scale, out Transform tr)
            {
                var g = new GameObject("piece");
                g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = WorldView.LitVertexMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                tr = g.transform;
            }
            Transform dummy;
            switch (kind)
            {
                case CraftKind.Stone:
                    Piece(Debris(), s.go.transform, Vector3.zero, Vector3.one, out dummy);
                    break;
                case CraftKind.Metal:
                    Piece(Anvil(), s.go.transform, Vector3.zero, Vector3.one, out dummy);
                    break;
                case CraftKind.Hide:
                    Piece(Frame(), s.go.transform, Vector3.zero, Vector3.one, out dummy);
                    break;
                case CraftKind.Pottery:
                    Piece(ToolMeshes.Pot(), s.go.transform, new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.4f, 1.4f), out s.grow);
                    break;
                case CraftKind.Spit:
                    Piece(Spit(false), s.go.transform, Vector3.zero, Vector3.one, out s.grow);
                    break;
                case CraftKind.Fish:
                    Piece(Spit(true), s.go.transform, Vector3.zero, Vector3.one, out s.grow);
                    break;
                case CraftKind.Bake:
                    Piece(Bake(), s.go.transform, Vector3.zero, Vector3.one, out dummy);
                    break;
                case CraftKind.Stew:
                {
                    Piece(StewPot(), s.go.transform, Vector3.zero, Vector3.one, out dummy);
                    Piece(StewSurface(), s.go.transform, new Vector3(0f, 0.535f, 0f), Vector3.one, out s.extra);
                    var pivot = new GameObject("ladle").transform; pivot.SetParent(s.go.transform, false);
                    Piece(Ladle(), pivot, Vector3.zero, Vector3.one, out dummy);
                    s.grow = pivot;
                    var steam = VillageView.Puff(s.go.transform, new Vector3(0f, 0.6f, 0f), 0.22f, new Color(0.92f, 0.92f, 0.92f, 0.32f), 7f);
                    var sm = steam.main; sm.startLifetime = 2.6f; sm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); sm.maxParticles = 60;
                    break;
                }
                case CraftKind.Loom:
                {
                    var tilt = new GameObject("loom").transform; tilt.SetParent(s.go.transform, false);
                    tilt.localRotation = Quaternion.Euler(-10f, 0, 0);
                    Piece(Loom(), tilt, Vector3.zero, Vector3.one, out dummy);
                    // the woven cloth hangs from the top beam and grows downwards
                    var hang = new GameObject("cloth").transform; hang.SetParent(tilt, false); hang.localPosition = new Vector3(0, 1.62f, 0.005f);
                    Piece(Cloth(), hang, Vector3.zero, Vector3.one, out dummy);
                    s.grow = hang; hang.localScale = new Vector3(1f, 0.08f, 1f);
                    break;
                }
            }
            return s;
        }

        // gamma colours, as on screen: MeshBuilder converts them for Evolution/Lit
        static readonly Color Wood = new Color(0.62f, 0.5f, 0.38f), StoneGrey = new Color(0.46f, 0.43f, 0.4f), Flax = new Color(0.74f, 0.66f, 0.5f);
        static Color G(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Two forked sticks over the fire with a cross stick: a joint of meat, or fish split and skewered.</summary>
        static Mesh Spit(bool fish)
        {
            if (!fish && spitMesh != null) return spitMesh;
            if (fish && fishSpitMesh != null) return fishSpitMesh;
            var b = new MeshBuilder(fish ? 57 : 56);
            var stick = G(0.45f, 0.33f, 0.22f);
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                b.Box(new Vector3(x, 0.32f, 0), new Vector3(0.035f, 0.64f, 0.035f), stick);
                b.Box(new Vector3(x - 0.04f, 0.68f, 0), new Vector3(0.025f, 0.12f, 0.025f), stick);
                b.Box(new Vector3(x + 0.04f, 0.68f, 0), new Vector3(0.025f, 0.12f, 0.025f), stick);
            }
            b.Box(new Vector3(0, 0.65f, 0), new Vector3(1.3f, 0.025f, 0.025f), stick * 0.9f);
            if (fish)
                for (int i = 0; i < 3; i++)
                    b.Blob(new Vector3(-0.25f + i * 0.25f, 0.62f, 0), new Vector3(0.1f, 0.05f, 0.02f), G(0.7f, 0.55f, 0.35f), 0.1f, 3, 7);
            else
                b.Blob(new Vector3(0, 0.63f, 0), new Vector3(0.14f, 0.09f, 0.09f), G(0.45f, 0.22f, 0.13f), 0.2f, 4, 8);
            var m = b.Build(fish ? "FishSpit" : "MeatSpit");
            if (fish) fishSpitMesh = m; else spitMesh = m;
            return m;
        }

        /// <summary>A flat baking stone at the edge of the fire with flat loaves on it.</summary>
        static Mesh Bake()
        {
            if (bakeMesh != null) return bakeMesh;
            var b = new MeshBuilder(58);
            b.Blob(new Vector3(0.45f, 0.04f, 0.1f), new Vector3(0.26f, 0.04f, 0.2f), StoneGrey * 0.8f, 0.08f, 3, 9);
            for (int i = 0; i < 3; i++)
                b.Blob(new Vector3(0.36f + i * 0.09f, 0.09f, 0.05f + (i % 2) * 0.1f), new Vector3(0.07f, 0.018f, 0.07f), G(0.78f, 0.6f, 0.36f), 0.1f, 3, 8);
            return bakeMesh = b.Build("BakingStone");
        }

        public static bool TestStew;
        static Mesh stewPotMesh, stewTopMesh, ladleMesh;
        /// <summary>A round-bellied clay pot sitting in the fire on three stones, sooty at the bottom.</summary>
        static Mesh StewPot()
        {
            if (stewPotMesh != null) return stewPotMesh;
            var b = new MeshBuilder(59);
            var clay = G(0.55f, 0.33f, 0.21f);
            for (int i = 0; i < 3; i++) { float a = i * 2.094f + 0.4f; b.Blob(new Vector3(Mathf.Cos(a) * 0.27f, 0.07f, Mathf.Sin(a) * 0.27f), new Vector3(0.1f, 0.08f, 0.09f), StoneGrey * 0.75f, 0.1f, 3, 8); }
            b.Blob(new Vector3(0f, 0.2f, 0f), new Vector3(0.2f, 0.12f, 0.2f), G(0.16f, 0.12f, 0.1f), 0.03f, 4, 10);       // soot
            b.Blob(new Vector3(0f, 0.32f, 0f), new Vector3(0.25f, 0.2f, 0.25f), clay, 0.03f, 4, 10);
            b.Cylinder(new Vector3(0f, 0.45f, 0f), new Vector3(0f, 0.56f, 0f), 0.17f, 0.19f, 14, clay * 0.92f, false);
            return stewPotMesh = b.Build("StewPot");
        }
        static Mesh StewSurface()
        {
            if (stewTopMesh != null) return stewTopMesh;
            var b = new MeshBuilder(60);
            b.Blob(Vector3.zero, new Vector3(0.165f, 0.012f, 0.165f), G(0.42f, 0.27f, 0.14f), 0.15f, 3, 12);
            for (int i = 0; i < 6; i++) b.Blob(new Vector3(Mathf.Cos(i * 1.3f) * 0.08f, 0.01f, Mathf.Sin(i * 1.7f) * 0.08f), new Vector3(0.025f, 0.012f, 0.025f), i % 2 == 0 ? G(0.75f, 0.45f, 0.2f) : G(0.35f, 0.45f, 0.2f), 0.2f, 2, 6);
            return stewTopMesh = b.Build("Stew");
        }
        static Mesh Ladle()
        {
            if (ladleMesh != null) return ladleMesh;
            var b = new MeshBuilder(61);
            b.Cylinder(new Vector3(0.07f, 0.5f, 0f), new Vector3(0.2f, 0.92f, 0.02f), 0.014f, 0.012f, 6, Wood * 0.8f);
            return ladleMesh = b.Build("Ladle");
        }

        /// <summary>A short glow of light (a hammer blow, the kiln flaring).</summary>
        void Flash(Vector3 at, Color c, float intensity, float seconds)
        {
            if (flash == null)
            {
                flash = new GameObject("CraftFlash").AddComponent<Light>();
                flash.transform.SetParent(transform);
                flash.type = LightType.Point; flash.range = 4f; flash.shadows = LightShadows.None;
            }
            flash.transform.position = at + Vector3.up * 0.15f;
            flash.color = c; flash.intensity = intensity; flash.enabled = true;
            flashUntil = Time.time + seconds;
        }

        void FadeFlash()
        {
            if (flash == null || !flash.enabled) return;
            if (Time.time > flashUntil) flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, Time.deltaTime * 20f);
            if (flash.intensity <= 0.01f) flash.enabled = false;
        }

        static Mesh Debris()
        {
            if (debrisMesh != null) return debrisMesh;
            var b = new MeshBuilder(51);
            for (int i = 0; i < 16; i++)
            {
                float a = b.R(0, 6.283f), r = b.R(0.05f, 0.35f);
                var c = new Vector3(Mathf.Cos(a) * r, 0.012f, Mathf.Sin(a) * r);
                float s = b.R(0.015f, 0.035f), rot = b.R(0, 6.283f);
                var col = Color.Lerp(G(0.42f, 0.4f, 0.38f), G(0.68f, 0.64f, 0.58f), b.R(0, 1));
                b.Tri(c + new Vector3(Mathf.Cos(rot), 0, Mathf.Sin(rot)) * s, c + new Vector3(Mathf.Cos(rot + 2.2f), 0.004f, Mathf.Sin(rot + 2.2f)) * s,
                      c + new Vector3(Mathf.Cos(rot + 4.1f), 0, Mathf.Sin(rot + 4.1f)) * s * 1.4f, col, c - Vector3.up);
            }
            b.Blob(new Vector3(-0.24f, 0.05f, 0.12f), new Vector3(0.14f, 0.08f, 0.11f), StoneGrey, 0.18f, 3, 7);     // a nodule still to be worked
            return debrisMesh = b.Build("KnapDebris");
        }

        static Mesh Anvil()
        {
            if (anvilMesh != null) return anvilMesh;
            var b = new MeshBuilder(52);
            // a flat-topped boulder for an anvil, half sunk in the ground
            b.Blob(new Vector3(0, 0.08f, 0), new Vector3(0.26f, 0.14f, 0.2f), StoneGrey, 0.12f, 4, 9);
            b.Box(new Vector3(0.02f, 0.215f, 0), new Vector3(0.15f, 0.018f, 0.035f), G(0.78f, 0.45f, 0.24f));   // the copper being beaten
            b.Blob(new Vector3(-0.34f, 0.03f, 0.1f), new Vector3(0.1f, 0.05f, 0.08f), G(0.12f, 0.1f, 0.09f), 0.3f, 3, 6); // charcoal heap
            return anvilMesh = b.Build("AnvilStone");
        }

        static Mesh Frame()
        {
            if (frameMesh != null) return frameMesh;
            var b = new MeshBuilder(53);
            b.Box(new Vector3(-0.6f, 0.65f, 0), new Vector3(0.05f, 1.3f, 0.05f), Wood);
            b.Box(new Vector3(0.6f, 0.65f, 0), new Vector3(0.05f, 1.3f, 0.05f), Wood);
            b.Box(new Vector3(0, 1.22f, 0), new Vector3(1.3f, 0.045f, 0.045f), Wood);
            b.Box(new Vector3(0, 0.22f, 0), new Vector3(1.3f, 0.045f, 0.045f), Wood);
            // the hide, laced to the frame, a little uneven at the edges
            var hide = G(0.8f, 0.66f, 0.5f);
            Vector3 front = new Vector3(0, 0.7f, 2f);
            Vector3 tl = new Vector3(-0.5f, 1.15f, 0.02f), tr = new Vector3(0.52f, 1.13f, 0.02f), br = new Vector3(0.48f, 0.3f, 0.02f), bl = new Vector3(-0.53f, 0.28f, 0.02f);
            Vector3 mid = new Vector3(0, 0.72f, 0.04f);
            b.Tri(tl, tr, mid, hide, -front); b.Tri(tr, br, mid, hide * 0.95f, -front); b.Tri(br, bl, mid, hide, -front); b.Tri(bl, tl, mid, hide * 0.97f, -front);
            b.Tri(tl, mid, tr, hide * 0.8f, front); b.Tri(tr, mid, br, hide * 0.78f, front); b.Tri(br, mid, bl, hide * 0.8f, front); b.Tri(bl, mid, tl, hide * 0.79f, front);
            return frameMesh = b.Build("HideFrame");
        }

        static Mesh Loom()
        {
            if (loomMesh != null) return loomMesh;
            var b = new MeshBuilder(54);
            b.Box(new Vector3(-0.62f, 0.85f, 0), new Vector3(0.07f, 1.75f, 0.07f), Wood);
            b.Box(new Vector3(0.62f, 0.85f, 0), new Vector3(0.07f, 1.75f, 0.07f), Wood);
            b.Box(new Vector3(0, 1.66f, 0), new Vector3(1.36f, 0.07f, 0.07f), Wood);
            b.Box(new Vector3(0, 0.62f, 0.01f), new Vector3(1.2f, 0.03f, 0.03f), Wood * 0.9f);    // shed rod
            Vector3 front = new Vector3(0, 0.8f, 2f);
            for (int i = 0; i < 18; i++)
            {
                float x = -0.54f + i * (1.08f / 17f);
                b.Quad(new Vector3(x - 0.004f, 1.62f, 0), new Vector3(x + 0.004f, 1.62f, 0), new Vector3(x + 0.004f, 0.32f, 0), new Vector3(x - 0.004f, 0.32f, 0), Flax, -front);
                b.Quad(new Vector3(x - 0.004f, 1.62f, 0), new Vector3(x - 0.004f, 0.32f, 0), new Vector3(x + 0.004f, 0.32f, 0), new Vector3(x + 0.004f, 1.62f, 0), Flax * 0.85f, front);
            }
            for (int i = 0; i < 9; i++)
                b.Blob(new Vector3(-0.5f + i * 0.125f, 0.27f, 0), new Vector3(0.04f, 0.05f, 0.035f), G(0.55f, 0.35f, 0.24f), 0.1f, 3, 6);   // clay loom weights
            return loomMesh = b.Build("Loom");
        }

        static Mesh Cloth()
        {
            if (clothMesh != null) return clothMesh;
            var b = new MeshBuilder(55);
            var c = G(0.74f, 0.66f, 0.5f);
            Vector3 front = new Vector3(0, -0.5f, 2f);
            // one metre of cloth below the beam (scaled down to what is woven so far), striped a little by the weft
            for (int i = 0; i < 10; i++)
            {
                float y0 = -i * 0.1f, y1 = -(i + 1) * 0.1f;
                var col = c * (i % 2 == 0 ? 1f : 0.94f);
                b.Quad(new Vector3(-0.55f, y0, 0), new Vector3(0.55f, y0, 0), new Vector3(0.55f, y1, 0), new Vector3(-0.55f, y1, 0), col, -front);
                b.Quad(new Vector3(-0.55f, y0, 0), new Vector3(-0.55f, y1, 0), new Vector3(0.55f, y1, 0), new Vector3(0.55f, y0, 0), col * 0.85f, front);
            }
            return clothMesh = b.Build("LoomCloth");
        }

        void EmitChips(Vector3 at, Vector3 face, int n)
        {
            if (chips == null)
            {
                chips = new GameObject("Chips").AddComponent<ParticleSystem>();
                chips.transform.SetParent(transform);
                var m = chips.main; m.startLifetime = 0.7f; m.startSpeed = 0f; m.startSize = 0.018f; m.gravityModifier = 1f;
                m.startColor = new Color(0.62f, 0.6f, 0.56f, 1f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
                var e = chips.emission; e.enabled = false;
                var col = chips.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.bounce = 0.2f; col.dampen = 0.6f; col.lifetimeLoss = 0.3f;
                var r = chips.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.SmokeParticleMaterial;
            }
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = at, velocity = (face * 0.4f + Random.insideUnitSphere * 0.9f + Vector3.up * 0.8f) * Random.Range(0.6f, 1.4f),
                    startSize = Random.Range(0.01f, 0.025f), applyShapeToPosition = false
                };
                chips.Emit(ep, 1);
            }
        }

        void EmitSparks(Vector3 at, int n, bool rising)
        {
            if (sparks == null)
            {
                sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
                sparks.transform.SetParent(transform);
                var m = sparks.main; m.startLifetime = 0.45f; m.startSpeed = 0f; m.startSize = 0.025f; m.gravityModifier = 0.5f;
                m.startColor = new Color(1f, 0.62f, 0.22f, 1f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600;
                var e = sparks.emission; e.enabled = false;
                var col = sparks.colorOverLifetime; col.enabled = true;
                var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 1f) },
                           new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                var r = sparks.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = WorldView.FireParticleMaterial;
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 2.5f;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 v = rising ? new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2.6f), Random.Range(-0.3f, 0.3f))
                                   : (Random.onUnitSphere * 2.2f + Vector3.up * 1.4f) * Random.Range(0.5f, 1.2f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = at, velocity = v, startLifetime = rising ? Random.Range(0.8f, 1.6f) : Random.Range(0.25f, 0.55f),
                    startSize = Random.Range(0.03f, 0.05f), applyShapeToPosition = false
                };
                sparks.Emit(ep, 1);
            }
        }
    }
}
