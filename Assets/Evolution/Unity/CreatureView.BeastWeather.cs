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
            if (!moving && (world.storm && a.mood == "sheltering" || TestStormBeasts))
            {
                var down = Quaternion.LookRotation(new Vector3(Mathf.Cos(world.windDir), 0f, Mathf.Sin(world.windDir)));
                rig.facing = Quaternion.Slerp(rig.facing, down, Mathf.Clamp01(dt * 0.8f));
            }
            BeastBreath(a, bst, t, moving, temp);
        }

        public static bool TestStormBeasts;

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
            float cover = Mathf.SmoothStep(0f, 1f, bst.snowy);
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
            if (ph > Time.deltaTime * 1.01f) return;
            EnsureBreath();      // the same puffs as people's
            Vector3 face = bst.rig.facing * Vector3.forward;
            Vector3 muzzle = bst.head.position + face * bst.height * 0.16f - Vector3.up * bst.height * 0.04f;
            for (int i = 0; i < (hard ? 3 : 2); i++)
            {
                var ep = new ParticleSystem.EmitParams { position = muzzle, velocity = face * (hard ? 0.8f : 0.4f) + Vector3.down * 0.05f + Random.insideUnitSphere * 0.08f, startSize = 0.1f * big, applyShapeToPosition = false };
                breath.Emit(ep, 1);
            }
            BeastBreaths++;
        }
    }
}
