using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Free-flying documentary camera.
    /// WASD/arrows move, Q/E down/up, hold right mouse to look, wheel changes speed,
    /// Shift = faster, left click selects a person, F follows the selected person.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ObserverCamera : MonoBehaviour
    {
        Camera cam;
        float yaw, pitch = 25f;
        float moveSpeed = 40f;
        bool following;
        Vector3 flyTarget;
        bool flying;
        float followDistance = 9f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 2500f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            gameObject.AddComponent<AudioListener>();
        }

        public void FocusOn(Vec2 p, World w, bool instant)
        {
            Vector3 target = new Vector3(p.x, w.HeightAt(p), p.y);
            Vector3 pos = target + new Vector3(-30f, 22f, -30f);
            float ground = w.HeightAt(new Vec2(pos.x, pos.z));
            if (pos.y < ground + 5f) pos.y = ground + 5f;
            if (instant)
            {
                transform.position = pos;
                transform.rotation = Quaternion.LookRotation(target - pos);
                yaw = transform.eulerAngles.y; pitch = transform.eulerAngles.x;
            }
            else { flyTarget = pos; flying = true; yaw = Quaternion.LookRotation(target - pos).eulerAngles.y; pitch = 30f; }
            following = false;
        }

        public void Follow(bool on) { following = on; flying = false; }
        public bool Following => following;

        void LateUpdate()
        {
            var game = EvolutionGame.Instance;
            if (game == null || game.Sim == null) return;
            var world = game.Sim.world;
            float dt = Time.unscaledDeltaTime;
            bool ui = game.UI != null && (game.UI.MouseOverUI || game.UI.TypingText);

            // Look
            if (Input.GetMouseButton(1) && !ui)
            {
                yaw += Input.GetAxisRaw("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 3f, -85f, 89f);
                Cursor.lockState = CursorLockMode.Locked;
            }
            else Cursor.lockState = CursorLockMode.None;

            if (!ui)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (following) followDistance = Mathf.Clamp(followDistance * (1f - wheel * 0.1f), 3f, 80f);
                else if (wheel != 0) moveSpeed = Mathf.Clamp(moveSpeed * (1f + wheel * 0.15f), 5f, 800f);
            }

            Vector3 move = Vector3.zero;
            if (game.UI == null || !game.UI.TypingText)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move += Vector3.forward;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move += Vector3.back;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move += Vector3.left;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move += Vector3.right;
                if (Input.GetKey(KeyCode.E)) move += Vector3.up;
                if (Input.GetKey(KeyCode.Q)) move += Vector3.down;
                if (Input.GetKeyDown(KeyCode.F) && game.Selected != null) following = !following;
                if (Input.GetKeyDown(KeyCode.C)) FocusOn(game.Sim.TribeOf(game.Selected ?? FirstAlive(game.Sim) ?? game.Sim.people[0]).home, world, false);
            }
            if (move != Vector3.zero) { following = false; flying = false; }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            var sel = game.Selected;
            if (following && sel != null && sel.alive && game.Creatures.HeadPosition(sel, out var head))
            {
                Vector3 want = head - rot * Vector3.forward * followDistance;
                float g = world.HeightAt(new Vec2(want.x, want.z)) + 1.5f;
                if (want.y < g) want.y = g;
                transform.position = Vector3.Lerp(transform.position, want, Mathf.Clamp01(dt * 6f));
                transform.rotation = rot;
            }
            else
            {
                if (following) following = false;
                float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 4f : 1f);
                Vector3 pos = transform.position + rot * move * speed * dt;
                if (flying)
                {
                    pos = Vector3.Lerp(transform.position, flyTarget, Mathf.Clamp01(dt * 2.5f));
                    if ((pos - flyTarget).sqrMagnitude < 1f) flying = false;
                }
                float ground = world.HeightAt(new Vec2(pos.x, pos.z));
                float floor = Mathf.Max(ground, World.SeaLevel) + 1.5f;
                if (pos.y < floor) pos.y = floor;
                pos.x = Mathf.Clamp(pos.x, -2000f, World.Size + 2000f);
                pos.z = Mathf.Clamp(pos.z, -2000f, World.Size + 2000f);
                pos.y = Mathf.Min(pos.y, 1500f);
                transform.position = pos;
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, flying ? dt * 3f : 1f);
            }

            // Select a person by clicking
            if (Input.GetMouseButtonDown(0) && !ui)
            {
                var ray = cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit, 2000f))
                {
                    var tag = hit.collider.GetComponentInParent<PersonTag>();
                    if (tag != null) game.Selected = game.Sim.Get(tag.personId);
                }
            }
        }

        static Person FirstAlive(Simulation s) { foreach (var p in s.people) if (p.alive) return p; return null; }
    }
}
