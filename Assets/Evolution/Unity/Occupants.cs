using System.Collections.Generic;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// The people inside a home (a family at their meals, a child at homework, the evening on the sofa or by the stove,
    /// asleep in their beds at night), a school, clinic or works while the roof is lifted off: children at their desks and a teacher
    /// at the board in school hours, the sick in their beds and a nurse on the ward, smiths and fitters at the machines
    /// on a working day. They are town people (counted, not simulated), made only when someone is looking in.
    /// </summary>
    public class Occupants : MonoBehaviour
    {
        public enum When { School, Always, WorkDay, Market, Service, Meal, Afternoon, Evening, Night }
        /// <summary>For the visual test: the hour the people inside go by (below zero: the real hour).</summary>
        public static float TestHour = -1f;
        public struct Seat { public Vector3 pos; public float yaw; public string clip; public bool child; public When when; public float speed; }
        public readonly List<Seat> seats = new List<Seat>();
        public int era;
        readonly List<GameObject> bodies = new List<GameObject>();
        Transform holder;
        bool open;
        float next;

        public void Add(Vector3 pos, float yaw, string clip, bool child, When when, float speed = 1f) => seats.Add(new Seat { pos = pos, yaw = yaw, clip = clip, child = child, when = when, speed = speed });

        /// <summary>Called by RoofCutaway when the roof comes off or goes back on.</summary>
        public void SetOpen(bool o)
        {
            open = o;
            if (open && holder == null) Populate();
            if (holder != null) holder.gameObject.SetActive(open);
            next = 0f;
        }

        void Populate()
        {
            holder = new GameObject("Occupants").transform;
            holder.SetParent(transform, false);
            var rooms = transform.Find("Rooms");
            if (rooms != null) holder.localPosition = rooms.localPosition;
            var cv = EvolutionGame.Instance != null ? EvolutionGame.Instance.Creatures : null;
            if (cv == null) return;
            int seed = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 7f + transform.position.z * 13f));
            for (int i = 0; i < seats.Count; i++)
            {
                var s = seats[i];
                var go = cv.MakeExtra(seed + i * 31, era, holder);
                if (go == null) { bodies.Add(null); continue; }
                go.name = "Occupant";
                go.transform.localPosition = s.pos;
                go.transform.localRotation = Quaternion.Euler(0, s.yaw, 0);
                if (s.child) go.transform.localScale = Vector3.one * 0.68f;
                // a held clip shows its end (LayToIdle ends lying down)
                if (s.speed > 0f) cv.PlayExtra(go, s.clip, i * 0.37f, s.speed); else cv.HoldExtra(go, s.clip);
                bodies.Add(go);
            }
        }

        void Update()
        {
            if (!open || holder == null || Time.unscaledTime < next && TestHour < 0f) return;
            next = Time.unscaledTime + 1.5f;
            var sim = EvolutionGame.Instance != null ? EvolutionGame.Instance.Sim : null;
            if (sim == null) return;
            var w = sim.world;
            float h = TestHour >= 0f ? TestHour : w.HourOfDay; bool weekday = w.Day % 7 < 5;
            for (int i = 0; i < seats.Count && i < bodies.Count; i++)
            {
                if (bodies[i] == null) continue;
                bool here = seats[i].when switch
                {
                    When.School => weekday && h >= 8f && h < 14.5f,
                    When.WorkDay => weekday && h >= 8f && h < 17f,
                    When.Market => !weekday && h >= 7.5f && h < 13f,
                    When.Service => w.Day % 7 == 6 && h >= 9f && h < 11.5f,
                    When.Meal => (h >= 7f && h < 7.75f) || (h >= 18.5f && h < 19.5f),
                    When.Afternoon => weekday && h >= 15f && h < 18f,
                    When.Evening => h >= 19.5f && h < 23f,
                    When.Night => h >= 23f || h < 6.5f,
                    _ => true
                };
                if (bodies[i].activeSelf != here) bodies[i].SetActive(here);
            }
        }
    }
}
