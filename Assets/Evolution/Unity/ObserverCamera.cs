using System.Collections.Generic;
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
            gameObject.AddComponent<PostEffects>();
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

        public void Follow(bool on) { following = on; flying = false; if (on) Director = false; }

        // ------------------------------------------------------------ documentary director

        /// <summary>When on, the camera picks its own shots like a nature documentary and the UI shows subtitles.</summary>
        public bool Director;
        public string Subtitle { get; private set; }
        public float SubtitleAge { get; private set; }
        float shotTime, shotLength;
        int shotPerson = -1;
        Vector3 shotCenter;
        float shotAngle, shotRadius, shotHeight, shotSpin;
        int shotKind;
        int lastEntrySeen;

        public void SetDirector(bool on)
        {
            Director = on;
            following = false; flying = false;
            shotTime = 999f;
            if (on) lastEntrySeen = Mathf.Max(0, EvolutionGame.Instance.Sim.chronicle.entries.Count - 6);
        }

        void Say(string text) { Subtitle = text; SubtitleAge = 0f; }

        static bool Interesting(Person p) => p.alive && p.Stage != LifeStage.Baby && p.action.arrived &&
            (p.action.kind == ActionKind.Craft || p.action.kind == ActionKind.Experiment || p.action.kind == ActionKind.Hunt || p.action.kind == ActionKind.Fish ||
             p.action.kind == ActionKind.Build || p.action.kind == ActionKind.Dance || p.action.kind == ActionKind.MakeFire || p.action.kind == ActionKind.Plant ||
             p.action.kind == ActionKind.Socialize || p.action.kind == ActionKind.Cook);

        void NextShot(EvolutionGame game)
        {
            var sim = game.Sim;
            var world = sim.world;
            shotTime = 0f;
            shotLength = Random.Range(9f, 15f);
            shotSpin = Random.Range(-6f, 6f);
            shotPerson = -1;
            var entries = sim.chronicle.entries;

            // 1. Something just happened: go there.
            for (int i = entries.Count - 1; i >= lastEntrySeen && i >= 0; i--)
            {
                var e = entries[i];
                if (e.kind == EventKind.Learned || (e.kind == EventKind.Nature && e.text.StartsWith("Lightning"))) continue;
                lastEntrySeen = entries.Count;
                var who = sim.Get(e.personId);
                if (who != null && who.alive) { shotPerson = who.id; shotKind = 1; shotRadius = Random.Range(3.5f, 6f); shotHeight = Random.Range(1.2f, 2.2f); }
                else { shotCenter = WorldView.ToWorld(world, e.where); shotKind = 2; shotRadius = 40f; shotHeight = 18f; }
                shotAngle = Random.Range(0f, 360f);
                Say(e.text);
                return;
            }
            lastEntrySeen = entries.Count;

            // 2. Someone doing something worth watching, with their thoughts as narration.
            var busy = new List<Person>();
            foreach (var p in sim.people) if (Interesting(p)) busy.Add(p);
            float roll = Random.value;
            if (busy.Count > 0 && roll < 0.65f)
            {
                var p = busy[Random.Range(0, busy.Count)];
                shotPerson = p.id; shotKind = 1;
                shotRadius = Random.Range(2.8f, 7f); shotHeight = Random.Range(0.9f, 2.5f); shotAngle = Random.Range(0f, 360f);
                string thought = p.thoughts.Count > 0 ? p.thoughts[p.thoughts.Count - 1].text : null;
                Say(thought != null ? $"{p.name}: \"{thought}\"" : $"{p.name}, {(int)p.AgeYears} years old.");
                return;
            }

            // 3. Animals in the wild.
            if (roll < 0.8f && world.animals.Count > 0)
            {
                var a = world.animals[Random.Range(0, world.animals.Count)];
                if (a.alive)
                {
                    shotCenter = WorldView.ToWorld(world, a.pos); shotKind = 2; shotRadius = Random.Range(10f, 18f); shotHeight = Random.Range(2f, 5f); shotAngle = Random.Range(0f, 360f);
                    string what = a.ownerTribe >= 0 ? $"A tame {a.species.ToString().ToLower()} of {sim.tribes[a.ownerTribe].name}." : a.species switch
                    {
                        Species.Wolf => "Wolves range across the island, hunting deer, and sometimes watching the people.",
                        Species.Deer => "Red deer graze in the clearings, always ready to run.",
                        Species.Aurochs => "Wild aurochs: huge, strong, and dangerous to hunt.",
                        Species.Horse => "Wild horses move together across the grassland.",
                        Species.Fox => "A fox searches for mice and scraps.",
                        _ => "Life goes on in the wild."
                    };
                    Say(what);
                    return;
                }
            }

            // 4. A wide view of a home, with the state of the world.
            var tribe = sim.tribes[Random.Range(0, sim.tribes.Count)];
            if (tribe.extinct) tribe = sim.tribes[0];
            shotCenter = WorldView.ToWorld(world, tribe.home); shotKind = 3; shotRadius = Random.Range(70f, 140f); shotHeight = Random.Range(35f, 70f); shotAngle = Random.Range(0f, 360f);
            int members = 0; foreach (var p in sim.people) if (p.alive && p.tribe == tribe.id) members++;
            string summary = sim.yearSummaries.Count > 0 && Random.value < 0.5f ? sim.yearSummaries[sim.yearSummaries.Count - 1] : null;
            Say(summary ?? $"Year {world.Year}. {tribe.name}: {members} people in the {Ideas.EraNames[(int)tribe.era]}.");
        }

        void DirectorUpdate(EvolutionGame game, float dt)
        {
            var world = game.Sim.world;
            shotTime += dt;
            SubtitleAge += dt;
            if (shotTime > shotLength) NextShot(game);
            Vector3 center = shotCenter;
            if (shotKind == 1)
            {
                var p = game.Sim.Get(shotPerson);
                if (p == null || !p.alive || !game.Creatures.HeadPosition(p, out var head)) { NextShot(game); return; }
                center = head - Vector3.up * 0.5f;
            }
            float a = (shotAngle + shotTime * shotSpin) * Mathf.Deg2Rad;
            float r = shotRadius * (shotKind == 3 ? 1f - shotTime / shotLength * 0.25f : 1f);
            Vector3 pos = center + new Vector3(Mathf.Cos(a) * r, shotHeight + (shotKind == 3 ? shotTime * 0.8f : 0f), Mathf.Sin(a) * r);
            float floor = Mathf.Max(world.HeightAt(new Vec2(pos.x, pos.z)), World.SeaLevel) + 0.8f;
            if (pos.y < floor) pos.y = floor;
            transform.position = shotTime < 0.05f ? pos : Vector3.Lerp(transform.position, pos, Mathf.Clamp01(dt * 3f));
            var look = Quaternion.LookRotation(center - transform.position);
            transform.rotation = shotTime < 0.05f ? look : Quaternion.Slerp(transform.rotation, look, Mathf.Clamp01(dt * 4f));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, shotKind == 1 ? 38f : 55f, dt * 2f);
            yaw = transform.eulerAngles.y; pitch = transform.eulerAngles.x;
        }
        public bool Following => following;

        void LateUpdate()
        {
            if (Updater.Blocking) return;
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
            if (move != Vector3.zero) { following = false; flying = false; Director = false; }
            if (Director) { DirectorUpdate(game, dt); goto click; }
            if (cam.fieldOfView != 60f) cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, 60f, dt * 40f);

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

            click:
            // Select a person by clicking
            if (Input.GetMouseButtonDown(0) && !ui)
            {
                var ray = cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit, 2000f))
                {
                    var tag = hit.collider.GetComponentInParent<PersonTag>();
                    if (tag != null) { game.Selected = game.Sim.Get(tag.personId); game.SelectedAnimal = null; }
                    var atag = hit.collider.GetComponentInParent<AnimalTag>();
                    if (atag != null) { game.Selected = null; foreach (var an in game.Sim.world.animals) if (an.id == atag.animalId) game.SelectedAnimal = an; }
                }
            }
        }

        static Person FirstAlive(Simulation s) { foreach (var p in s.people) if (p.alive) return p; return null; }
    }
}
