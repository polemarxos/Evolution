using System.Collections.Generic;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Lifts the roof (and upper floor) off a home when the camera comes close and looks down into it,
    /// and only then builds the rooms into view, so a town of hundreds of houses costs nothing extra.</summary>
    public class RoofCutaway : MonoBehaviour
    {
        public float radius = 6f;
        /// <summary>Where the followed person is, set by the camera each frame while following.</summary>
        public static Vector3? Focus;
        /// <summary>True while the followed person is inside an opened home (the camera tilts to look in).</summary>
        public static bool FocusInside;
        static float focusInsideUntil;
        readonly List<Renderer> roof = new List<Renderer>();
        readonly List<GameObject> rooms = new List<GameObject>();
        bool open;
        float next;

        void Start()
        {
            foreach (Transform c in transform)
            {
                if (c.name == "Roof") roof.AddRange(c.GetComponentsInChildren<Renderer>(true));
                else if (c.name.StartsWith("Rooms")) rooms.Add(c.gameObject);
            }
            next = Time.unscaledTime + Random.value * 0.3f;
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            var cam = Camera.main;
            bool want = false;
            if (cam != null)
            {
                var c = cam.transform.position; var p = transform.position;
                float dx = c.x - p.x, dz = c.z - p.z, dy = c.y - p.y;
                float flat = Mathf.Sqrt(dx * dx + dz * dz);
                // close, above the eaves and looking down: open the house like a doll's house
                want = flat < radius + 10f && dy > 3.5f && dy < 40f && Vector3.Dot(cam.transform.forward, Vector3.down) > 0.35f;
                // the person we follow has gone indoors: open their home whatever the angle
                if (Focus.HasValue)
                {
                    var f = Focus.Value;
                    float fx = f.x - p.x, fz = f.z - p.z;
                    if (fx * fx + fz * fz < radius * radius && Mathf.Abs(f.y - p.y) < 6f && flat < 60f) { want = true; focusInsideUntil = Time.unscaledTime + 0.6f; }
                }
            }
            FocusInside = Time.unscaledTime < focusInsideUntil;
            if (want == open) return;
            open = want;
            foreach (var r in roof) if (r != null) r.enabled = !open;
            foreach (var g in rooms) if (g != null) g.SetActive(open);
            GetComponent<Occupants>()?.SetOpen(open);
        }

        void OnDisable()
        {
            if (!open) return;
            open = false;
            foreach (var r in roof) if (r != null) r.enabled = true;
            foreach (var g in rooms) if (g != null) g.SetActive(false);
            GetComponent<Occupants>()?.SetOpen(false);
        }
    }
}
