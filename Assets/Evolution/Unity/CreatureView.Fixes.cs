using System.Collections.Generic;
using System.Text;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Body fixes found by looking closely: animals of a herd kept apart (they stood inside each other), grazers that
    /// bed down to rest instead of standing all night, a killed animal that stays lying where it fell for as long as
    /// its meat is there (instead of a second, made-up carcass beside it), babies wrapped in fur when it is cold, and
    /// a clipping audit for the visual test.
    /// </summary>
    public partial class CreatureView
    {
        /// <summary>Where killed animals lie this frame (the made-up carcass is not drawn there).</summary>
        public static readonly List<Vector3> DeadBodies = new List<Vector3>();

        static float BodyRadius(Species s) => s switch
        {
            Species.Aurochs => 1.1f, Species.Horse => 1.05f, Species.Bear => 0.85f, Species.Deer => 0.75f, Species.Alpaca => 0.6f,
            Species.Boar => 0.45f, Species.Goat => 0.38f, Species.Wolf => 0.42f, Species.Dog => 0.38f, _ => 0.25f
        };

        /// <summary>Metres a resting animal sinks to lie with its legs folded under it.</summary>
        static float LieDepth(Species s) => s switch
        {
            Species.Deer => 0.55f, Species.Aurochs => 0.6f, Species.Alpaca => 0.48f, Species.Goat => 0.3f, _ => 0f
        };

        readonly List<Beast> nearBeasts = new List<Beast>();
        readonly Dictionary<Beast, Vector3> beastSep = new Dictionary<Beast, Vector3>();

        readonly List<Vector3> beastBase = new List<Vector3>();

        /// <summary>Animals near the camera keep a body's width from each other and from people.</summary>
        void SeparateBeasts(float dt, Vector3 camPos)
        {
            nearBeasts.Clear(); beastBase.Clear();
            foreach (var b in beasts.Values)
                if (b.rig.root.activeSelf && b.diedAt < 0f && (b.rig.root.transform.position - camPos).sqrMagnitude < 90f * 90f) { nearBeasts.Add(b); beastBase.Add(b.rig.root.transform.position); }
            // first every push from where the animals stand this frame (before any offset), then apply them all
            var pushes = new Vector3[nearBeasts.Count];
            for (int i = 0; i < nearBeasts.Count; i++)
            {
                var a = nearBeasts[i];
                Vector3 pa = beastBase[i];
                float ra = BodyRadius(a.species) * Mathf.Max(0.5f, a.rig.scale / Mathf.Max(0.001f, a.baseScale));
                Vector3 push = Vector3.zero;
                for (int k = 0; k < nearBeasts.Count; k++)
                {
                    if (k == i) continue;
                    var o = nearBeasts[k];
                    Vector3 d = pa - beastBase[k]; d.y = 0;
                    float min = (ra + BodyRadius(o.species) * Mathf.Max(0.5f, o.rig.scale / Mathf.Max(0.001f, o.baseScale))) * 0.9f;
                    float m = d.magnitude;
                    if (m >= min) continue;
                    if (m < 1e-3f) d = Quaternion.Euler(0, (a.idleSeed * 997f) % 360f, 0) * Vector3.forward;
                    push += d.normalized * (min - m) * 0.5f;
                }
                foreach (var pb in bodies.Values)
                {
                    if (!pb.rig.root.activeSelf || pb.carried) continue;
                    Vector3 d = pa - pb.rig.root.transform.position; d.y = 0;
                    float min = ra + 0.3f, m = d.magnitude;
                    if (m >= min || m < 1e-3f) continue;
                    push += d.normalized * (min - m);         // the animal steps aside, not the person
                }
                pushes[i] = push;
            }
            for (int i = 0; i < nearBeasts.Count; i++)
            {
                var a = nearBeasts[i];
                beastSep.TryGetValue(a, out var off);
                off = Vector3.Lerp(off, pushes[i], Mathf.Clamp01(dt * 6f));
                beastSep[a] = off;
                if (off.sqrMagnitude > 1e-5f)
                {
                    var t = a.rig.root.transform;
                    Vector3 p = beastBase[i] + off;
                    p.y = world.HeightAt(new Vec2(p.x, p.z)) - a.lie * LieDepth(a.species) * (a.rig.scale / Mathf.Max(0.001f, a.baseScale));
                    t.position = p;
                }
            }
        }

        /// <summary>Grazers lie down to rest at night and in the summer midday heat.</summary>
        bool WantsToLie(Animal a, Beast b, string clip)
        {
            if (LieDepth(a.species) <= 0f || !a.alive || world.minute < a.fleeUntil || b.watching) return false;
            float hour = world.HourOfDay;
            bool night = hour > 21.5f || hour < 5f;
            // the midday rest: most of a herd lies down to chew the cud in the warm hours (not in winter, when they must graze)
            bool siesta = world.Season != Season.Winter && hour > 11.5f && hour < 15f && ((a.id * 7) % 10) < 6;
            return night || siesta;
        }

        /// <summary>A killed animal stays lying where it fell while its meat is still there.</summary>
        bool CarcassAt(Beast b)
        {
            if (Time.time < b.carcassCheckAt) return b.carcassHere;
            b.carcassCheckAt = Time.time + 1f;
            Vector3 p = b.rig.root.transform.position;
            b.carcassHere = false;
            foreach (var n in world.nodes)
                if (n.alive && n.kind == NodeKind.Carcass && (n.pos.x - p.x) * (n.pos.x - p.x) + (n.pos.y - p.z) * (n.pos.y - p.z) < 9f) { b.carcassHere = true; break; }
            return b.carcassHere;
        }

        static Mesh swaddleMesh;
        /// <summary>Babies are wrapped in a fur when it is cold or once the band makes clothes.</summary>
        void Swaddles()
        {
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (b.age >= 1.5f || b.spine == null || !b.rig.root.activeSelf)
                {
                    if (b.swaddle != null && b.swaddle.activeSelf) b.swaddle.SetActive(false);
                    continue;
                }
                var p = sim.Get(kv.Key);
                bool wrap = p != null && p.alive && (world.TemperatureAt(p.pos) < 16f || p.wearsClothes || (sim.TribeOf(p)?.era ?? Era.OldStoneAge) >= Era.NewStoneAge);
                // (at the breast: skin to skin, not wrapped)
                if (!wrap || b.crawling || b.cradled) { if (b.swaddle != null && b.swaddle.activeSelf) b.swaddle.SetActive(false); continue; }
                if (b.swaddle == null)
                {
                    if (swaddleMesh == null)
                    {
                        var mb = new MeshBuilder(64);
                        mb.Blob(Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), new Color(0.55f, 0.42f, 0.3f), 0.1f, 4, 9);
                        swaddleMesh = mb.Build("Swaddle");
                    }
                    b.swaddle = new GameObject("Swaddle");
                    b.swaddle.transform.SetParent(b.rig.root.transform, false);
                    b.swaddle.AddComponent<MeshFilter>().sharedMesh = swaddleMesh;
                    b.swaddle.AddComponent<MeshRenderer>().sharedMaterial = WorldView.LitVertexMaterial;
                }
                b.swaddle.SetActive(true);
                // round the body from the chest to the hips; the head stays out
                Vector3 hips = b.pelvis != null ? b.pelvis.position : b.spine.position - Vector3.up * 0.1f;
                Vector3 chest = b.spine.position;
                var t = b.swaddle.transform;
                t.position = Vector3.Lerp(hips, chest, 0.45f);
                Vector3 up = chest - hips; if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
                t.rotation = Quaternion.LookRotation(b.rig.facing * Vector3.forward, up.normalized);
                float len = Mathf.Max(0.12f, up.magnitude * 2.4f);
                Vector3 size = new Vector3(0.2f, len, 0.17f);
                Vector3 ls = b.rig.root.transform.lossyScale;
                t.localScale = new Vector3(size.x / Mathf.Max(0.001f, ls.x), size.y / Mathf.Max(0.001f, ls.y), size.z / Mathf.Max(0.001f, ls.z));
            }
        }

        /// <summary>For the visual test: where a person's body is drawn, and whether it uses the baby's body.</summary>
        public bool BodyAt(int id, out Vector3 pos, out bool baby)
        {
            pos = Vector3.zero; baby = false;
            if (!bodies.TryGetValue(id, out var b)) return false;
            pos = b.rig.root.transform.position; baby = b.babyBody;
            return true;
        }

        ParticleSystem ripples;
        public static int RipplesMade;
        /// <summary>An animal drinking, seen up close: small rings spread on the water where its muzzle touches it.</summary>
        void EnsureRipples()
        {
            if (ripples != null) return;
            {
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Ripple", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float r = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                        float ring = Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.07f, 2f)) + 0.4f * Mathf.Exp(-Mathf.Pow((r - 0.6f) / 0.05f, 2f));
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(ring) * 255f));
                    }
                tex.SetPixels32(px); tex.Apply(true);
                ripples = new GameObject("Ripples").AddComponent<ParticleSystem>();
                ripples.transform.SetParent(transform);
                var m = ripples.main; m.startLifetime = 1.8f; m.startSpeed = 0f; m.startSize = 0.12f; m.gravityModifier = 0f;
                m.startColor = new Color(0.85f, 0.9f, 0.95f, 0.55f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300;
                var e = ripples.emission; e.enabled = false;
                var sz = ripples.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 9f));
                var col = ripples.colorOverLifetime; col.enabled = true;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                var pr = ripples.GetComponent<ParticleSystemRenderer>();
                pr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                pr.sharedMaterial = new Material(WorldView.SmokeParticleMaterial) { name = "Ripple", mainTexture = tex };
            }
        }

        /// <summary>A ring spreading on the water at a point (a fish rising, a frog jumping in, a duck dabbling).</summary>
        public void RingAt(Vector3 at, float size = 1f)
        {
            EnsureRipples();
            var ep = new ParticleSystem.EmitParams { position = at, startSize = 0.12f * size, applyShapeToPosition = false };
            ripples.Emit(ep, 1);
        }

        void DrinkRipple(Beast bst, Vector3 pos, Vector3 toWater)
        {
            var cam = Camera.main;
            if (cam == null || (cam.transform.position - pos).sqrMagnitude > 45f * 45f || Time.time < bst.nextRipple) return;
            bst.nextRipple = Time.time + 0.9f + (bst.idleSeed % 1f) * 0.8f;
            // the water's edge in front of it
            Vec2 at = default; bool found = false;
            for (float d = 0.4f; d <= 3.6f; d += 0.3f)
            {
                var q = new Vec2(pos.x + toWater.x * d, pos.z + toWater.z * d);
                if (world.BiomeAt(q) == Biome.Pond) { at = q; found = true; break; }
            }
            if (!found) return;
            var wv = EvolutionGame.Instance != null ? EvolutionGame.Instance.WorldView : null;
            float level = wv != null ? wv.WaterLevelAt(at) : float.NaN;
            if (float.IsNaN(level)) return;
            EnsureRipples();
            var ep = new ParticleSystem.EmitParams { position = new Vector3(at.x, level + 0.03f, at.y), applyShapeToPosition = false };
            ripples.Emit(ep, 1);
            RipplesMade++;
        }

        /// <summary>For the visual test: where a person's head is and which way the body faces.</summary>
        public bool HeadOf(int id, out Vector3 head, out Vector3 fwd)
        {
            head = Vector3.zero; fwd = Vector3.forward;
            if (!bodies.TryGetValue(id, out var b) || b.head == null) return false;
            head = b.head.position; fwd = b.rig.facing * Vector3.forward;
            return true;
        }

        /// <summary>For the visual test: turn an animal to face a point.</summary>
        public void TestTurnPerson(int id, Vector3 dir)
        {
            if (!bodies.TryGetValue(id, out var b)) return;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) { b.rig.facing = Quaternion.LookRotation(dir); b.rig.root.transform.rotation = b.rig.facing; }
        }

        public string BeastClip(int animalId) => beasts.TryGetValue(animalId, out var b) ? (b.rig.current ?? "") + (b.drinking ? " (drinking)" : "") : "not drawn";

        public string SkinOf(int personId) => bodies.TryGetValue(personId, out var b) ? $"{b.skinVariant} heat {b.heat:0.00} sun {b.sun:0.00} tone {b.tone}" : "not drawn";
        public string PersonClip(int personId) => bodies.TryGetValue(personId, out var b) ? (b.rig.current ?? "") + $" at {b.rig.root.transform.position.x:0.0},{b.rig.root.transform.position.z:0.0}" : "not drawn";

        public void TestFace(int animalId, Vector3 toward)
        {
            if (!beasts.TryGetValue(animalId, out var b)) return;
            Vector3 d = toward - b.rig.root.transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) { b.rig.facing = Quaternion.LookRotation(d); b.rig.root.transform.rotation = b.rig.facing; }
        }

        /// <summary>For the visual test: what passes into what near the camera, counted by kind and clip.</summary>
        public string ClipAudit(Vector3 camPos, float radius)
        {
            var counts = new Dictionary<string, int>();
            void Count(string k) { counts.TryGetValue(k, out int n); counts[k] = n + 1; }
            int people = 0, animals = 0;
            foreach (var kv in bodies)
            {
                var b = kv.Value;
                if (!b.rig.root.activeSelf || b.carried || (b.rig.root.transform.position - camPos).sqrMagnitude > radius * radius) continue;
                people++;
                string clip = b.rig.current ?? "-";
                if (clip.StartsWith("Swim") || clip == "LayToIdle") continue;
                var bones = new (string n, Transform t)[] { ("handR", b.handR), ("handL", b.handL), ("head", b.head), ("pelvis", b.pelvis) };
                foreach (var (n, t) in bones)
                {
                    if (t == null) continue;
                    float g = world.HeightAt(new Vec2(t.position.x, t.position.z));
                    if (t.position.y < g - 0.06f) Count($"person {n} under the ground ({clip})");
                }
                if (ObstacleMap.Blocked(b.rig.root.transform.position, 0.12f)) Count($"person standing in a tree or rock ({clip})");
                foreach (var o in bodies.Values)
                {
                    if (o == b || o.carried || !o.rig.root.activeSelf) continue;
                    Vector3 d = b.rig.root.transform.position - o.rig.root.transform.position; d.y = 0;
                    if (d.sqrMagnitude < 0.2f * 0.2f) { Count("two people in one place"); break; }
                }
            }
            foreach (var bst in beasts.Values)
            {
                if (!bst.rig.root.activeSelf || bst.diedAt >= 0f || (bst.rig.root.transform.position - camPos).sqrMagnitude > radius * radius) continue;
                animals++;
                Vector3 p = bst.rig.root.transform.position;
                if (ObstacleMap.Blocked(p, 0.2f)) Count($"{bst.species} standing in a tree or rock");
                foreach (var o in beasts.Values)
                {
                    if (o == bst || !o.rig.root.activeSelf || o.diedAt >= 0f) continue;
                    Vector3 d = p - o.rig.root.transform.position; d.y = 0;
                    if (d.magnitude < (BodyRadius(bst.species) + BodyRadius(o.species)) * 0.6f) { Count($"{bst.species} inside another animal"); break; }
                }
                foreach (var pb in bodies.Values)
                {
                    if (!pb.rig.root.activeSelf || pb.carried) continue;
                    Vector3 d = p - pb.rig.root.transform.position; d.y = 0;
                    if (d.magnitude < BodyRadius(bst.species) * 0.7f) { Count($"{bst.species} inside a person"); break; }
                }
            }
            var sb = new StringBuilder($"clip audit within {radius:0} m: {people} people, {animals} animals");
            foreach (var kv in counts) sb.Append($"; {kv.Key} ×{kv.Value}");
            return sb.ToString();
        }

        /// <summary>
        /// Babies and small children have short arms and legs for their size: the limbs are shortened (gone by six),
        /// and a standing child is lowered by what its legs lost so its feet stay on the ground.
        /// </summary>
        void ChildLimbs(Body b)
        {
            if (b.thighL == null || b.thighR == null) return;
            if (b.limbRest == null)
            {
                b.limbRest = new Vector3[4];
                b.limbRest[0] = b.thighL.localScale; b.limbRest[1] = b.thighR.localScale;
                b.limbRest[2] = b.upperArmL != null ? b.upperArmL.localScale : Vector3.one; b.limbRest[3] = b.upperArmR != null ? b.upperArmR.localScale : Vector3.one;
            }
            float age = b.age;
            float legK = age >= 6f ? 1f : Mathf.Lerp(0.74f, 1f, age / 6f), armK = age >= 6f ? 1f : Mathf.Lerp(0.84f, 1f, age / 6f);
            if (legK >= 0.999f && b.thighL.localScale == b.limbRest[0]) return;
            // how high the hips stand over the feet in this pose: that height shrinks with the legs
            float legLen = b.footL != null && b.footR != null ? Mathf.Max(0f, b.thighL.position.y - Mathf.Min(b.footL.position.y, b.footR.position.y)) : 0f;
            b.thighL.localScale = b.limbRest[0] * legK; b.thighR.localScale = b.limbRest[1] * legK;
            if (b.upperArmL != null) b.upperArmL.localScale = b.limbRest[2] * armK;
            if (b.upperArmR != null) b.upperArmR.localScale = b.limbRest[3] * armK;
            string clip = b.rig.current ?? "";
            if (!b.carried && legLen > 0f && !clip.StartsWith("Sitting") && clip != "LayToIdle")
                b.rig.root.transform.position -= Vector3.up * (1f - legK) * legLen;
        }

        /// <summary>For the visual test: put-down babies hold the crawling pose even when still.</summary>
        public static bool TestCrawl;

        Transform[] crawlBones;     // scratch
        static Transform Bone(Body b, string n) => b.rig.model != null ? FindDeep(b.rig.model, n) : null;

        /// <summary>Turns a bone so the way it points (towards its child bone) becomes dir; children follow.</summary>
        static void Aim(Transform bone, Transform child, Vector3 dir)
        {
            if (bone == null || child == null || dir.sqrMagnitude < 1e-8f) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-10f) return;
            bone.rotation = Quaternion.FromToRotation(cur, dir) * bone.rotation;
        }

        /// <summary>
        /// A baby on hands and knees: the back level, arms straight down to the hands, thighs down to the knees and the
        /// shins flat behind, moving in the diagonal crawl (left hand with right knee). There is no crawling clip, so the
        /// baby body's bones are posed here after the clip, then the body is set down so the knees touch the ground.
        /// </summary>
        void CrawlPose(Body b, float t)
        {
            if (b.pelvis == null || b.thighL == null || b.calfL == null || b.footL == null || b.upperArmL == null || b.lowerArmL == null || b.handL == null) return;
            b.crawlRig ??= new[] { Bone(b, "spine_01"), Bone(b, "spine_02"), Bone(b, "spine_03"), Bone(b, "neck_01"), Bone(b, "Head"), Bone(b, "ball_l"), Bone(b, "ball_r"), Bone(b, "middle_01_l"), Bone(b, "middle_01_r") };
            var sp1 = b.crawlRig[0]; var sp2 = b.crawlRig[1]; var sp3 = b.crawlRig[2]; var neck = b.crawlRig[3]; var head = b.crawlRig[4];
            Vector3 F = b.rig.facing * Vector3.forward, U = Vector3.up;
            float thigh = Vector3.Distance(b.thighL.position, b.calfL.position);
            float arm = Vector3.Distance(b.upperArmL.position, b.lowerArmL.position) + Vector3.Distance(b.lowerArmL.position, b.handL.position);
            float torso = sp3 != null && neck != null ? Vector3.Distance(b.pelvis.position, neck.position) : thigh * 2f;
            // the back tilts so the shoulders stand an arm high while the hips stand a thigh high
            float tilt = Mathf.Asin(Mathf.Clamp((arm - thigh) / Mathf.Max(0.01f, torso), -0.5f, 0.5f));
            Vector3 back = F * Mathf.Cos(tilt) + U * Mathf.Sin(tilt);
            Aim(b.pelvis, sp1, back); Aim(sp1, sp2, back); Aim(sp2, sp3, back); Aim(sp3, neck, back);
            Aim(neck, head, (F * 0.55f + U * 0.85f).normalized);          // head up, looking where it is going
            float moving = b.crawling ? 1f : 0.15f;
            float ph = t * 5.2f;                                          // about 0.8 crawl cycles a second
            void Leg(Transform th, Transform ca, Transform fo, Transform ball, float phase)
            {
                if (th == null || ca == null || fo == null) return;
                float s = Mathf.Sin(phase) * moving, lift = Mathf.Max(0f, Mathf.Cos(phase)) * moving;
                Aim(th, ca, (-U + F * (0.2f * s) + U * 0.15f * lift).normalized);
                Aim(ca, fo, (-F + U * (0.08f + 0.25f * lift)).normalized);   // the shin flat on the ground behind
                if (ball != null) Aim(fo, ball, (-F * 0.6f - U * 0.8f).normalized);
            }
            void Arm(Transform up, Transform lo, Transform ha, Transform finger, float phase)
            {
                if (up == null || lo == null || ha == null) return;
                float s = Mathf.Sin(phase) * moving, lift = Mathf.Max(0f, Mathf.Cos(phase)) * moving;
                Aim(up, lo, (-U + F * (0.12f + 0.22f * s) + U * 0.2f * lift).normalized);
                Aim(lo, ha, (-U + F * (0.08f + 0.1f * s)).normalized);
                if (finger != null) Aim(ha, finger, (F + -U * 0.15f).normalized);    // palm flat, fingers ahead
            }
            Leg(b.thighL, b.calfL, b.footL, b.crawlRig[5], ph);
            Leg(b.thighR, b.calfR, b.footR, b.crawlRig[6], ph + Mathf.PI);
            Arm(b.upperArmR, b.lowerArmR, b.handR, b.crawlRig[8], ph);            // the right hand goes with the left knee
            Arm(b.upperArmL, b.lowerArmL, b.handL, b.crawlRig[7], ph + Mathf.PI);
            // set down so the lower knee (and the hands) rest on the ground
            float g = world.HeightAt(new Vec2(b.calfL.position.x, b.calfL.position.z));
            float low = Mathf.Min(b.calfL.position.y, b.calfR != null ? b.calfR.position.y : b.calfL.position.y);
            float hand = Mathf.Min(b.handL.position.y, b.handR != null ? b.handR.position.y : b.handL.position.y);
            float drop = Mathf.Min(low - g, hand - g) - 0.02f * b.rig.scale;
            b.rig.root.transform.position -= Vector3.up * drop;
        }
    }
}
