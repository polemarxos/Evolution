using System.Collections.Generic;
using UnityEngine;
using Evolution.Core;

namespace Evolution.Game
{
    /// <summary>The weather on animals: snow settles on their backs in a fall and melts off after, their breath smokes in
    /// the cold, and a herd standing out a storm under the trees turns its rumps to the wind.</summary>
    public partial class CreatureView
    {
        static Material snowCoverMat;
        static readonly int CoverId = Shader.PropertyToID("_Cover");
        public static int BeastsSnowy, BeastBreaths;      // for the visual test

        void BeastWeather(Animal a, Beast bst, float dt, bool moving, float t)
        {
            var rig = bst.rig;
            if (rig.model == null || !a.alive) return;
            float gm = dt * Mathf.Max(0f, EvolutionGame.Instance != null ? EvolutionGame.Instance.CurrentSpeed() : 0f);
            if (TestSnowfall) gm = Mathf.Max(gm, dt * 20f);
            float temp = world.TemperatureAt(a.pos);
            bool falling = (world.raining && temp < 0.5f) || TestSnowfall;
            if (falling) bst.snowy = Mathf.Min(1f, bst.snowy + gm / (moving ? 40f : 20f));       // builds up faster on a beast standing still
            else bst.snowy = Mathf.Max(0f, bst.snowy - gm / (temp > 1f ? 15f : 150f));
            SnowShell(bst);
            // rump to the wind while it stands out a storm
            if (!moving && (world.storm && a.mood == "huddled" || TestStormBeasts))
            {
                var down = Quaternion.LookRotation(new Vector3(Mathf.Cos(world.windDir), 0f, Mathf.Sin(world.windDir)));
                rig.facing = Quaternion.Slerp(rig.facing, down, Mathf.Clamp01(dt * 0.8f));
            }
            BeastBreath(a, bst, t, moving, temp);
            BeastTracks(a, bst);
            DigForGrass(a, bst, t, moving);
        }

        public static bool TestDig; public static int DigsMade; public static Vector3 FirstDig;
        ParticleSystem digHoles;
        /// <summary>Grazers in deep snow: head down, they paw and nose the snow away to get at the grass, throwing up
        /// a little powder and leaving dark craters of trodden grass and earth behind them.</summary>
        void DigForGrass(Animal a, Beast bst, float t, bool moving)
        {
            if ((moving && !TestDig) || !a.alive || (world.snow < 0.4f && !TestDig) || bst.rig.current != "Eating" && !TestDig) return;
            if (a.species == Species.Wolf || a.species == Species.Fox || a.species == Species.Dog || a.species == Species.Bear) return;
            if (Camera.main == null || (bst.rig.root.transform.position - Camera.main.transform.position).sqrMagnitude > 60f * 60f) return;
            float period = 2.6f + (a.id % 5) * 0.4f;
            float ph = (t + a.id * 0.77f) % period;
            if (ph > Time.deltaTime * 1.01f && !(TestDig && bst.lastDig < t - period)) return;
            bst.lastDig = t;
            var f = bst.rig.facing * Vector3.forward;
            Vector3 muzzle = bst.rig.root.transform.position + f * bst.height * 0.55f * (bst.rig.scale / Mathf.Max(1e-4f, bst.baseScale));
            muzzle.y = world.HeightAt(new Vec2(muzzle.x, muzzle.z)) + 0.1f;
            SnowBurst(muzzle);
            if (digHoles == null) MakeDigHoles();
            var at = muzzle; at.y = world.HeightAt(new Vec2(at.x, at.z)) + 0.035f;
            float sz = Mathf.Clamp(bst.height * 0.38f, 0.35f, 0.75f);
            var ep = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.15f, rotation3D = new Vector3(0f, Random.Range(0f, 360f), 0f), startSize3D = new Vector3(sz, 1f, sz * 1.3f), applyShapeToPosition = false };
            ep.position = new Vector3(ep.position.x, at.y, ep.position.z);
            digHoles.Emit(ep, 1);
            DigsMade++; FirstDig = at;
        }

        void MakeDigHoles()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "GrazingHole", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v) + (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.35f;
                    float a = Mathf.Clamp01((1f - d) * 3f);
                    // trodden grass in the middle, churned snow and earth at the rim
                    float grass = Mathf.Clamp01((0.75f - d) * 3f);
                    Color c = Color.Lerp(new Color(0.42f, 0.38f, 0.3f), new Color(0.32f, 0.4f, 0.2f), grass);
                    px[y * N + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(true);
            digHoles = new GameObject("Grazing holes").AddComponent<ParticleSystem>();
            digHoles.transform.SetParent(transform);
            var m = digHoles.main; m.startLifetime = 400f; m.startSpeed = 0f; m.gravityModifier = 0f; m.maxParticles = 600;
            m.startColor = Color.white; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startRotation3D = true; m.startSize3D = true;
            var e = digHoles.emission; e.enabled = false;
            var col = digHoles.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var pr = digHoles.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = FootQuad(); pr.alignment = ParticleSystemRenderSpace.World;
            pr.sharedMaterial = new Material(WorldView.SmokeParticleMaterial) { name = "GrazingHole", mainTexture = tex };
        }

        public static bool TestFoxPounce;
        public static int FoxPounces;

        /// <summary>A fox mousing in snow: it stands listening, then leaps high and comes down nose first into the snow,
        /// with a burst of powder where it lands.</summary>
        void FoxPounce(Animal a, Beast bst, ref Vector3 pos, ref Quaternion tilt, bool moving)
        {
            if (!a.alive || ((world.snow < 0.3f || moving) && !TestFoxPounce)) { bst.pounceStart = -1f; return; }
            float now = Time.time;
            if (bst.pounceStart < 0f && TestFoxPounce) bst.pounceStart = now;
            if (bst.pounceStart < 0f)
            {
                if (bst.nextPounce == 0f) bst.nextPounce = now + 3f + (bst.idleSeed % 1f) * 6f;
                if (now < bst.nextPounce) return;
                bst.pounceStart = now;
            }
            float k = (now - bst.pounceStart) / 1.1f;
            if (TestFoxPounce) { k = 0.62f; if (!bst.pounceHit) { bst.pounceHit = true; SnowBurst(pos + bst.rig.facing * Vector3.forward * 0.9f); FoxPounces++; } }
            if (k >= 1.6f) { bst.pounceStart = -1f; bst.nextPounce = now + (TestFoxPounce ? 1.5f : 8f + (bst.idleSeed % 1f) * 20f); return; }
            if (k <= 1f)
            {
                float up = 4f * k * (1f - k);
                pos += Vector3.up * up * 0.9f + bst.rig.facing * Vector3.forward * k * 0.8f;
                tilt = Quaternion.Euler(Mathf.Lerp(-35f, 80f, k), 0f, 0f);      // nose up off the ground, nose down into the snow
                if (k > 0.92f && !bst.pounceHit) { bst.pounceHit = true; SnowBurst(pos + bst.rig.facing * Vector3.forward * 0.25f); FoxPounces++; }
            }
            else
            {
                // head in the snow for a moment, then up again
                pos += bst.rig.facing * Vector3.forward * 0.8f - Vector3.up * 0.08f * (1.6f - k) / 0.6f;
                tilt = Quaternion.Euler(Mathf.Lerp(70f, 0f, (k - 1f) / 0.6f), 0f, 0f);
                bst.pounceHit = false;
            }
        }

        void SnowBurst(Vector3 at)
        {
            EnsureBreath();
            for (int i = 0; i < 14; i++)
            {
                var ep = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.1f, velocity = Random.insideUnitSphere * 0.9f + Vector3.up * 1.2f, startSize = 0.12f, startColor = new Color(0.95f, 0.96f, 1f, 0.7f), applyShapeToPosition = false };
                breath.Emit(ep, 1);
            }
        }

        /// <summary>Tracks in lying snow: hoof or paw prints in pairs along the way an animal walks, within 45 m.</summary>
        void BeastTracks(Animal a, Beast bst)
        {
            bool mud = world.snow < 0.35f && !TestSnowfall && (world.wet > 0.45f || TestMud) && MuddyAt(a.pos, -1);
            if ((world.snow < 0.35f && !TestSnowfall && !mud) || !a.alive || bst.lie > 0.3f || Camera.main == null) { bst.printLast = Vector3.zero; return; }
            Vector3 at = bst.rig.root.transform.position;
            if ((at - Camera.main.transform.position).sqrMagnitude > 45f * 45f) { bst.printLast = Vector3.zero; return; }
            if (bst.printLast == Vector3.zero) { bst.printLast = at; return; }
            float stride = bst.height * 0.45f * (bst.rig.scale / Mathf.Max(1e-4f, bst.baseScale));
            Vector3 dir = at - bst.printLast; dir.y = 0f;
            float run = dir.magnitude;
            if (run < stride) return;
            Vector3 from = bst.printLast; bst.printLast = at;
            if (run > 60f) return;
            dir /= run;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            bool hoof = a.species != Species.Wolf && a.species != Species.Fox && a.species != Species.Dog && a.species != Species.Bear;
            float w = Mathf.Clamp(bst.height * 0.05f, 0.04f, 0.1f);
            Vector3 size = hoof ? new Vector3(w, 1f, w * 1.3f) : new Vector3(w * 1.1f, 1f, w * 1.2f);
            float gauge = bst.height * 0.1f;
            int steps = Mathf.Max(1, Mathf.FloorToInt(run / stride));
            for (int k = 1; k <= steps; k++)
            {
                Vector3 p = Vector3.Lerp(from, at, k / (float)steps);
                bst.printSide = !bst.printSide;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (bst.printSide ? gauge : -gauge);
                // fore and hind feet land close together on each side: two prints a hand apart
                EmitPrint(p + side, yaw, size, mud);
                EmitPrint(p + side - dir * w * 1.8f, yaw, size, mud);
            }
        }

        public static bool TestStormBeasts, TestBreath;

        /// <summary>For the visual test: where an animal's head is and which way it faces.</summary>
        public bool BeastHead(int animalId, out Vector3 head, out Vector3 fwd)
        {
            head = Vector3.zero; fwd = Vector3.forward;
            if (!beasts.TryGetValue(animalId, out var b) || b.head == null) return false;
            head = b.head.position; fwd = b.rig.facing * Vector3.forward;
            return true;
        }

        void SnowShell(Beast bst)
        {
            bool show = bst.snowy > 0.04f;
            if (show && bst.snowShells == null)
            {
                if (snowCoverMat == null)
                {
                    var sh = Shader.Find("Evolution/SnowCover");
                    if (sh == null) return;
                    snowCoverMat = new Material(sh) { name = "SnowCover" };
                }
                bst.snowShells = new List<SkinnedMeshRenderer>();
                foreach (var smr in bst.rig.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.name.StartsWith("Icosphere") || smr.sharedMesh == null) continue;
                    var go = new GameObject("SnowCover");
                    go.transform.SetParent(smr.transform.parent, false);
                    go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
                    var s2 = go.AddComponent<SkinnedMeshRenderer>();
                    s2.sharedMesh = smr.sharedMesh; s2.bones = smr.bones; s2.rootBone = smr.rootBone; s2.localBounds = smr.localBounds;
                    var mats = new Material[smr.sharedMesh.subMeshCount]; for (int i = 0; i < mats.Length; i++) mats[i] = snowCoverMat;
                    s2.sharedMaterials = mats;
                    s2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bst.snowShells.Add(s2);
                }
                BeastsSnowy++;
            }
            if (bst.snowShells == null) return;
            // fading in or out with the animal: the patches shrink away rather than blink off
            float cover = Mathf.SmoothStep(0f, 1f, bst.snowy) * Mathf.Clamp01(bst.rig.alpha);
            show = show && bst.rig.alpha > 0.02f;
            if (Mathf.Abs(cover - bst.snowShown) < 0.02f && (show == (bst.snowShown > 0f))) return;
            bst.snowShown = show ? cover : 0f;
            foreach (var s2 in bst.snowShells)
            {
                if (s2 == null) continue;
                s2.enabled = show;
                if (!show) continue;
                var pb = new MaterialPropertyBlock(); s2.GetPropertyBlock(pb); pb.SetFloat(CoverId, cover); s2.SetPropertyBlock(pb);
            }
        }

        /// <summary>A puff from the muzzle each breath below 4 °C, bigger for big animals, quicker when running.</summary>
        void BeastBreath(Animal a, Beast bst, float t, bool moving, float temp)
        {
            if (temp > 4f && !TestSnowfall) return;
            if (bst.head == null || a.species == Species.Fox) return;
            if (Camera.main == null || (bst.head.position - Camera.main.transform.position).sqrMagnitude > 35f * 35f) return;
            bool hard = moving && bst.rig.visSpeed > 3f;
            float big = Mathf.Clamp(bst.height / 1.6f, 0.5f, 1.3f);
            float period = (hard ? 1.1f : 3.8f) * (0.8f + big * 0.3f);
            float ph = (t + a.id * 0.613f) % period;
            if (ph > Time.deltaTime * 1.01f && !TestBreath) return;
            EnsureBreath();      // the same puffs as people's
            Vector3 face = bst.rig.facing * Vector3.forward;
            Vector3 muzzle = bst.head.position + face * bst.height * 0.16f - Vector3.up * bst.height * 0.04f;
            for (int i = 0; i < (hard ? 3 : 2); i++)
            {
                var ep = new ParticleSystem.EmitParams { position = muzzle, velocity = face * (hard ? 0.8f : 0.4f) + Vector3.down * 0.05f + Random.insideUnitSphere * 0.08f, startSize = 0.09f * big, startColor = new Color(0.95f, 0.96f, 1f, 0.14f), applyShapeToPosition = false };
                breath.Emit(ep, 1);
            }
            BeastBreaths++;
        }
    }
}
