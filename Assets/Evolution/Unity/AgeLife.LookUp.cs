using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round twenty-three: the town looks up. When fireworks burst, a rocket goes up, a plane flies over low or a
    /// comet hangs in the night sky, the people of the town's scenes near the camera tilt their heads (and a little of
    /// their backs) up and round towards it, over whatever they were doing.</summary>
    public partial class AgeLife
    {
        public static Vector3? SkyTarget; public static string SkyWhat; public static Vector3? ForceSky; public static int LookingUp;
        float lookCheck; readonly List<(Transform head, Transform spine, Transform body)> lookers = new List<(Transform, Transform, Transform)>();
        float lookW;

        void UpdateSky()
        {
            lookCheck -= Time.unscaledDeltaTime; if (lookCheck > 0f) return; lookCheck = 0.5f;
            var cam = Camera.main; if (cam == null) return; var cp = cam.transform.position;
            Vector3? tgt = null; string what = null;
            if (ForceSky.HasValue) { tgt = ForceSky; what = "test"; }
            if (tgt == null && Time.unscaledTime - Fireworks.LastBurstTime < 4f && (Fireworks.LastBurst - cp).sqrMagnitude < 1200f * 1200f) { tgt = Fireworks.LastBurst; what = "fireworks"; }
            if (tgt == null) foreach (var l in Launcher.All) if (l != null && l.Aloft && (l.transform.position - cp).sqrMagnitude < 4000f * 4000f) { tgt = l.RocketAt; what = "rocket"; break; }
            if (tgt == null) foreach (var f in Flyover.All) if (f != null && f.isActiveAndEnabled) { var p = f.transform.position; var d = p - cp; d.y = 0f; if (d.sqrMagnitude < 700f * 700f && p.y - world.HeightAt(new Vec2(p.x, p.z)) < 700f) { tgt = p; what = "plane"; break; } }
            if (tgt == null && (world.CometNow || WorldView.TestComet) && Night && !world.raining)
            { var cd = Quaternion.Euler(-world.cometEl, world.cometAz, 0f) * Vector3.forward; tgt = cp + cd * 2000f; what = "comet"; }
            SkyTarget = tgt; SkyWhat = what;
            // who can look: the people of the shown scenes within 90 m of the camera (at most 120)
            lookers.Clear();
            if (tgt == null || root == null) return;
            foreach (var ec in root.GetComponentsInChildren<ExtraClip>(false))
            {
                if (lookers.Count >= 120) break;
                if ((ec.transform.position - cp).sqrMagnitude > 90f * 90f) continue;
                var head = FindBone(ec.transform, "Head"); if (head == null) continue;
                lookers.Add((head, FindBone(ec.transform, "spine_03"), ec.transform));
            }
        }

        static Transform FindBone(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindBone(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        /// <summary>After the animation has posed them: turn heads towards the thing in the sky (eased in and out).</summary>
        void HeadsUp()
        {
            lookW = Mathf.MoveTowards(lookW, SkyTarget.HasValue ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            if (lookW <= 0.001f || !SkyTarget.HasValue) { LookingUp = 0; return; }
            var tgt = SkyTarget.Value; int n = 0;
            foreach (var (head, spine, body) in lookers)
            {
                if (head == null || body == null || !body.gameObject.activeInHierarchy) continue;
                var to = tgt - head.position; var flat = new Vector3(to.x, 0f, to.z); if (flat.sqrMagnitude < 0.01f) flat = body.forward;
                float pitch = Mathf.Clamp(Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, 0f, 60f);
                float yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(body.forward, Vector3.up), flat, Vector3.up), -75f, 75f);
                // whatever the bone's own axes, turn it about the world's up and the body's right: that is looking up and round
                var right = Vector3.Cross(Vector3.up, Quaternion.Euler(0, yaw, 0) * Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized);
                if (spine != null) spine.rotation = Quaternion.AngleAxis(-pitch * 0.3f * lookW, right) * Quaternion.AngleAxis(yaw * 0.35f * lookW, Vector3.up) * spine.rotation;
                head.rotation = Quaternion.AngleAxis(-pitch * 0.75f * lookW, right) * Quaternion.AngleAxis(yaw * 0.6f * lookW, Vector3.up) * head.rotation;
                n++;
            }
            LookingUp = n;
        }
    }
}
