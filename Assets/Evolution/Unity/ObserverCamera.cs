using System.Linq;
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
    public partial class ObserverCamera : MonoBehaviour
    {
        Camera cam;
        float yaw, pitch = 25f;
        float moveSpeed = 40f;
        bool following;
        Vector3 flyTarget;
        bool flying;
        float followDistance = 9f;
        /// <summary>How the camera follows: 0 around the person (mouse turns), 1 over the shoulder, 2 looking at what they look at.</summary>
        public int FollowView;
        public static readonly string[] FollowViews = { "Around them", "Over the shoulder", "What they see" };
        Vector3 smoothHead, headVel, lastHead; float heading; bool haveHead;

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
            Director = on; if (on) Tour = false;
            following = false; flying = false;
            shotTime = 999f;
            if (on) lastEntrySeen = Mathf.Max(0, EvolutionGame.Instance.Sim.chronicle.entries.Count - 6);
        }

        void Say(string text) { Subtitle = text; SubtitleAge = 0f; }

        static bool Interesting(Person p) => p.alive && p.Stage != LifeStage.Baby && p.action.arrived &&
            (p.action.kind == ActionKind.Craft || p.action.kind == ActionKind.Experiment || p.action.kind == ActionKind.Hunt || p.action.kind == ActionKind.Fish ||
             p.action.kind == ActionKind.Build || p.action.kind == ActionKind.Dance || p.action.kind == ActionKind.MakeFire || p.action.kind == ActionKind.Plant ||
             p.action.kind == ActionKind.Socialize || p.action.kind == ActionKind.Cook);

        /// <summary>How much an event deserves the camera: births, deaths, weddings, wars, discoveries and disasters first.</summary>
        static int EventWeight(ChronicleEntry e) => e.kind switch
        {
            EventKind.War => 10, EventKind.Death => 8, EventKind.Birth => 8, EventKind.Milestone => 9, EventKind.Discovery => 8,
            EventKind.Danger => 7, EventKind.Bond => 6, EventKind.Belief => 6, EventKind.Tribe => 5, EventKind.Nature => 4, EventKind.Language => 3,
            _ => 0
        };

        int shotOther = -1;          // the second person in a two-shot
        Transform shotTrack;         // a moving thing to keep in frame (a rocket)
        bool bigPending; Vector3 bigAt; Transform bigTrack; string bigText;

        /// <summary>Asks the director for a big moment next: a wide shot of the place, or of a launch following the rocket.</summary>
        public void BigMoment(Vector3 at, Transform track, string text)
        {
            bigPending = true; bigAt = at; bigTrack = track; bigText = text;
            if (Director) shotTime = shotLength + 1f;       // cut to it now
        }
        Vector3 shotFrom;            // fixed camera for a crane or pull-back
        float shotFov = 50f;

        void NextShot(EvolutionGame game)
        {
            var sim = game.Sim;
            var world = sim.world;
            shotTime = 0f;
            shotLength = Random.Range(8f, 13f);
            shotSpin = Random.Range(-6f, 6f);
            shotPerson = -1; shotOther = -1;
            var entries = sim.chronicle.entries;

            // 0. A big moment (the first flight, a launch, the end of the journey) beats everything.
            if (bigPending)
            {
                bigPending = false;
                shotCenter = bigAt; shotTrack = bigTrack;
                if (bigTrack != null)
                {
                    // a launch: the camera stands well back and tilts up after the rocket
                    shotKind = 8; shotRadius = 420f; shotHeight = 25f; shotFov = 38f; shotLength = 45f;
                }
                else { shotKind = 7; shotRadius = 120f; shotHeight = 45f; shotFov = 55f; shotLength = 22f; }
                shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
                Say(bigText);
                return;
            }
            // 1. Something just happened: the most important of the recent events gets the camera.
            ChronicleEntry best = null; int bestW = 0;
            for (int i = entries.Count - 1; i >= lastEntrySeen && i >= 0 && i >= entries.Count - 40; i--)
            {
                var e = entries[i];
                if (e.kind == EventKind.Learned || (e.kind == EventKind.Nature && e.text.StartsWith("Lightning"))) continue;
                int w = EventWeight(e);
                if (w > bestW) { bestW = w; best = e; }
            }
            lastEntrySeen = entries.Count;
            if (best != null)
            {
                var who = sim.Get(best.personId);
                bool disaster = best.kind == EventKind.Danger && (best.text.Contains("river") || best.text.Contains("ildfire") || best.text.Contains("storm") || best.text.Contains("Rocks"));
                if (who != null && who.alive && !disaster)
                {
                    shotPerson = who.id;
                    // big personal moments: a slow push in to the face; the rest: a gentle orbit
                    if (best.kind == EventKind.Birth || best.kind == EventKind.Death || best.kind == EventKind.Discovery || best.kind == EventKind.Bond) { shotKind = 4; shotRadius = 3.2f; shotHeight = 0.15f; shotFov = 34f; }
                    else { shotKind = 1; shotRadius = Random.Range(3.5f, 6f); shotHeight = Random.Range(1.2f, 2.2f); shotFov = 40f; }
                    shotLength = 9f + bestW * 0.6f;
                }
                else
                {
                    // a place: rise up and pull back over it (floods, fires, wars, the founding of something)
                    shotCenter = WorldView.ToWorld(world, best.where); shotKind = 7;
                    shotRadius = 30f; shotHeight = 10f; shotFov = 55f; shotLength = 14f;
                }
                shotAngle = BestAngle(game, shotKind == 7 ? shotCenter : HeadOr(game, shotPerson, shotCenter), shotRadius, shotHeight);
                Say(best.text);
                return;
            }

            // 1b. Something big going on right now that no single entry points at: an army on the march or at the walls,
            // explorers far from home, a play on the stone stage, a town burning, a hurricane on the coast.
            if (Time.unscaledTime - lastSpectacle > 70f && Spectacle(game)) { lastSpectacle = Time.unscaledTime; return; }

            // 1c. Town life (round seventeen): now and then a scene of the nearest town, with its name as the subtitle.
            if (Time.unscaledTime - lastTownShot > 45f && Random.value < 0.35f && TownShot(game)) { lastTownShot = Time.unscaledTime; return; }

            // 2. Two people together: an over-the-shoulder two-shot of a talk, a quarrel or lovers.
            var busy = new List<Person>();
            foreach (var p in sim.people) if (Interesting(p)) busy.Add(p);
            float roll = Random.value;
            if (roll < 0.2f)
                foreach (var p in busy)
                {
                    if (p.action.kind != ActionKind.Socialize) continue;
                    Person o = null;
                    foreach (var q in sim.people) if (q != p && q.alive && q.tribe == p.tribe && Vec2.SqrDist(q.pos, p.pos) < 16f) { o = q; break; }
                    if (o == null) continue;
                    shotPerson = p.id; shotOther = o.id; shotKind = 6; shotFov = 36f; shotLength = 10f;
                    string t1 = p.thoughts.Count > 0 ? p.thoughts[p.thoughts.Count - 1].text : null;
                    Say(t1 != null ? $"{p.name}: \"{t1}\"" : $"{p.name} and {o.name}.");
                    return;
                }

            // 3. Someone walking: a tracking shot alongside them.
            if (roll < 0.35f)
                foreach (var p in sim.people)
                {
                    if (!p.alive || p.Stage == LifeStage.Baby || p.action.arrived || Vec2.SqrDist(p.pos, p.action.target) < 30f * 30f) continue;
                    shotPerson = p.id; shotKind = 5; shotFov = 42f; shotLength = 11f; shotRadius = 5f; shotHeight = 0.6f;
                    Say(string.IsNullOrEmpty(p.action.reason) ? $"{p.name} sets out." : $"{p.name}: \"{p.action.reason}\"");
                    return;
                }

            // 4. Someone doing something worth watching, with their thoughts as narration.
            if (busy.Count > 0 && roll < 0.7f)
            {
                var p = busy[Random.Range(0, busy.Count)];
                shotPerson = p.id; shotKind = Random.value < 0.35f ? 4 : 1; shotFov = shotKind == 4 ? 34f : 40f;
                shotRadius = shotKind == 4 ? 3.4f : Random.Range(2.8f, 7f); shotHeight = shotKind == 4 ? 0.15f : Random.Range(0.9f, 2.5f);
                shotAngle = BestAngle(game, HeadOr(game, p.id, Vector3.zero), shotRadius, shotHeight);
                string thought = p.thoughts.Count > 0 ? p.thoughts[p.thoughts.Count - 1].text : null;
                Say(thought != null ? $"{p.name}: \"{thought}\"" : $"{p.name}, {(int)p.AgeYears} years old.");
                return;
            }

            // 5. Animals in the wild.
            if (roll < 0.85f && world.animals.Count > 0)
            {
                var a = world.animals[Random.Range(0, world.animals.Count)];
                if (a.alive)
                {
                    shotCenter = WorldView.ToWorld(world, a.pos); shotKind = 2; shotRadius = Random.Range(10f, 18f); shotHeight = Random.Range(1.5f, 4f); shotFov = 32f;
                    shotAngle = BestAngle(game, shotCenter + Vector3.up, shotRadius, shotHeight);
                    string what = a.ownerTribe >= 0 && a.ownerTribe < sim.tribes.Count ? $"A tame {a.species.ToString().ToLower()} of {sim.tribes[a.ownerTribe].name}." : a.species switch
                    {
                        Species.Wolf => "Wolves range across the island, hunting deer, and sometimes watching the people.",
                        Species.Deer => "Red deer graze in the clearings, always ready to run.",
                        Species.Aurochs => "Wild aurochs: huge, strong, and dangerous to hunt.",
                        Species.Horse => "Wild horses move together across the grassland.",
                        Species.Fox => "A fox searches for mice and scraps.",
                        Species.Bear => "A brown bear, heavy and slow, turning over stones for grubs.",
                        Species.Boar => "Wild boar root through the leaf litter. Their tusks are sharp.",
                        Species.Goat => "Wild goats climb where nothing else can follow.",
                        _ => "Life goes on in the wild."
                    };
                    Say(what);
                    return;
                }
            }

            // 6. Establishing shot: a crane up and over a home, with the state of the world.
            var tribe = sim.tribes[Random.Range(0, sim.tribes.Count)];
            if (tribe.extinct) tribe = sim.tribes[0];
            shotCenter = WorldView.ToWorld(world, tribe.home); shotKind = 3; shotRadius = Random.Range(70f, 140f); shotHeight = Random.Range(25f, 50f); shotFov = 55f;
            shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
            int members = 0; foreach (var p in sim.people) if (p.alive && p.tribe == tribe.id) members++;
            string summary = sim.yearSummaries.Count > 0 && Random.value < 0.5f ? sim.yearSummaries[sim.yearSummaries.Count - 1] : null;
            Say(summary ?? $"Year {world.Year}. {tribe.name}: {members} people in the {Ideas.EraNames[(int)tribe.era]}.");
        }

        float lastSpectacle = -999f; int spectacleTurn;
        public static int Spectacles;
        bool Spectacle(EvolutionGame game)
        {
            var sim = game.Sim; var world = sim.world;
            var options = new List<System.Func<bool>>();
            // an army: marching, before the walls, or fighting
            foreach (var c in sim.campaigns)
            {
                if (world.minute > c.home) continue;
                var cc = c;
                options.Add(() =>
                {
                    var at = sim.CampaignPos(cc, out int phase);
                    shotCenter = WorldView.ToWorld(world, at); shotKind = 7; shotRadius = cc.siege && phase == 1 ? 45f : 28f; shotHeight = cc.siege && phase == 1 ? 22f : 10f; shotFov = 50f; shotLength = 16f;
                    shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
                    string a = sim.tribes[cc.attacker].name, d = sim.tribes[cc.defender].name;
                    Say(phase == 0 ? $"The soldiers of {a} are on the march to {d}." : phase == 1 ? (cc.siege ? $"{a} have camped before the walls of {d}." : $"{a} and {d} meet in battle.") : $"The soldiers of {a} walk home.");
                    return true;
                });
            }
            // explorers far from home
            foreach (var p in sim.people)
            {
                if (!p.alive || !p.explorer) continue;
                var pp = p;
                options.Add(() =>
                {
                    shotPerson = pp.id; shotKind = 5; shotFov = 42f; shotLength = 12f; shotRadius = 5f; shotHeight = 0.8f;
                    var t = sim.TribeOf(pp);
                    Say($"{pp.name} of {(t != null ? t.name : "")}, far from home: \"{pp.action.reason}\"");
                    return true;
                });
                break;
            }
            // a town burning after its walls fell
            foreach (var t in sim.tribes)
            {
                if (t.extinct || world.Day - t.fallenDay > 2) continue;
                var tt = t;
                options.Add(() =>
                {
                    shotCenter = WorldView.ToWorld(world, tt.home); shotKind = 7; shotRadius = 40f; shotHeight = 20f; shotFov = 55f; shotLength = 14f;
                    shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
                    Say($"{tt.name} burns. Its walls did not hold.");
                    return true;
                });
            }
            // a play on the stone stage
            var al = AgeLife.Instance;
            if (al != null)
                foreach (var v in al.Scenes)
                {
                    if (v == null || v.go == null || !v.go.activeSelf || !v.name.StartsWith("R4 ")) continue;
                    var vv = v;
                    options.Add(() =>
                    {
                        shotCenter = vv.look; shotKind = 3; shotRadius = 16f; shotHeight = 7f; shotFov = 45f; shotLength = 14f;
                        shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
                        Say("A play tonight: masked actors tell the old story, and the whole town has come to watch.");
                        return true;
                    });
                }
            // a hurricane on the coast
            if (world.minute < world.hurricaneUntil)
            {
                var home = sim.tribes.FirstOrDefault(t => !t.extinct);
                if (home != null)
                    options.Add(() =>
                    {
                        shotCenter = WorldView.ToWorld(world, home.home); shotKind = 3; shotRadius = 90f; shotHeight = 30f; shotFov = 55f; shotLength = 14f;
                        shotAngle = BestAngle(game, shotCenter, shotRadius, shotHeight);
                        Say(world.hurricaneName != null ? $"{world.hurricaneName} tears across the island." : "The great storm tears across the island.");
                        return true;
                    });
            }
            if (options.Count == 0) return false;
            Spectacles++;
            return options[(spectacleTurn++) % options.Count]();
        }

        Vector3 HeadOr(EvolutionGame game, int personId, Vector3 fallback)
        {
            var p = personId >= 0 ? game.Sim.Get(personId) : null;
            return p != null && game.Creatures.HeadPosition(p, out var h) ? h - Vector3.up * 0.4f : fallback;
        }

        /// <summary>An angle from which the subject is not hidden behind a hill (sampled along the line of sight).</summary>
        float BestAngle(EvolutionGame game, Vector3 subject, float radius, float height)
        {
            var world = game.Sim.world;
            float bestA = Random.Range(0f, 360f), bestScore = float.MinValue;
            for (int k = 0; k < 10; k++)
            {
                float ang = bestA + k * 36f;
                float a = ang * Mathf.Deg2Rad;
                Vector3 c = subject + new Vector3(Mathf.Cos(a) * radius, height, Mathf.Sin(a) * radius);
                float score = 0f;
                for (int i = 1; i < 8; i++)
                {
                    Vector3 q = Vector3.Lerp(c, subject, i / 8f);
                    float g = Mathf.Max(world.HeightAt(new Vec2(q.x, q.z)), World.SeaLevel);
                    if (q.y < g + 0.3f) score -= 2f;
                }
                // prefer the light behind the camera (faces lit, not silhouettes)
                if (RenderSettings.sun != null) score += Vector3.Dot((subject - c).normalized, RenderSettings.sun.transform.forward) * 0.5f;
                if (score > bestScore) { bestScore = score; shotAngleCandidate = ang; }
            }
            return shotAngleCandidate;
        }
        float shotAngleCandidate;

        void DirectorUpdate(EvolutionGame game, float dt)
        {
            var world = game.Sim.world;
            shotTime += dt;
            SubtitleAge += dt;
            if (shotTime > shotLength) NextShot(game);
            float k = shotTime / Mathf.Max(1f, shotLength);
            float ease = k * k * (3f - 2f * k);
            Vector3 center = shotCenter, pos;
            Person p = null;
            if (shotKind == 1 || shotKind == 4 || shotKind == 5 || shotKind == 6)
            {
                p = game.Sim.Get(shotPerson);
                if (p == null || !p.alive || !game.Creatures.HeadPosition(p, out var head)) { NextShot(game); return; }
                center = head - Vector3.up * (shotKind == 4 ? 0.37f : 0.5f);
            }
            switch (shotKind)
            {
                case 4:     // slow push in to a face, slightly from the side
                {
                    float a = shotAngle * Mathf.Deg2Rad;
                    if (game.Creatures.FaceView(p, out var face, out var fwd))
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
                        Vector3 dir = (fwd + side * 0.45f).normalized;
                        center = face;
                        pos = face + dir * Mathf.Lerp(shotRadius, shotRadius * 0.55f, ease) + Vector3.up * shotHeight;
                    }
                    else pos = center + new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * shotRadius;
                    break;
                }
                case 5:     // tracking beside a walker, a little ahead
                {
                    Vector3 to = WorldView.ToWorld(world, p.action.target) - center; to.y = 0;
                    Vector3 fwd = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, fwd);
                    pos = center + side * shotRadius + fwd * 2.5f + Vector3.up * shotHeight;
                    center += fwd * 1.5f;
                    break;
                }
                case 6:     // over the shoulder of the other person
                {
                    var o = game.Sim.Get(shotOther);
                    if (o != null && game.Creatures.HeadPosition(o, out var oh))
                    {
                        Vector3 back = (oh - center); back.y = 0; back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward;
                        Vector3 side = Vector3.Cross(Vector3.up, back);
                        pos = oh - Vector3.up * 0.45f + back * 1.1f + side * 0.45f + Vector3.up * 0.05f;
                    }
                    else pos = center + new Vector3(2f, 0.2f, 2f);
                    break;
                }
                case 8:     // a launch: stand back on the ground and look up after the rocket
                {
                    float a = shotAngle * Mathf.Deg2Rad;
                    pos = shotCenter + new Vector3(Mathf.Cos(a) * shotRadius, shotHeight, Mathf.Sin(a) * shotRadius);
                    if (shotTrack != null && shotTrack.position.y > -1000f) center = Vector3.Lerp(shotCenter + Vector3.up * 40f, shotTrack.position + Vector3.up * 30f, 0.85f);
                    else center = shotCenter + Vector3.up * 40f;
                    shotFov = Mathf.Lerp(38f, 20f, Mathf.Clamp01(Vector3.Distance(pos, center) / 4000f));
                    break;
                }
                case 7:     // rise and pull back over a place
                {
                    float a = shotAngle * Mathf.Deg2Rad;
                    float r = Mathf.Lerp(shotRadius, shotRadius * 3.2f, ease);
                    pos = center + new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(shotHeight, shotHeight * 5f, ease), Mathf.Sin(a) * r);
                    break;
                }
                default:    // orbits (people, animals) and the establishing crane
                {
                    float a = (shotAngle + shotTime * shotSpin) * Mathf.Deg2Rad;
                    float r = shotRadius * (shotKind == 3 ? 1f - ease * 0.3f : 1f);
                    pos = center + new Vector3(Mathf.Cos(a) * r, shotHeight + (shotKind == 3 ? ease * 25f : 0f), Mathf.Sin(a) * r);
                    break;
                }
            }
            float floor = Mathf.Max(world.HeightAt(new Vec2(pos.x, pos.z)), World.SeaLevel) + 0.6f;
            if (pos.y < floor) pos.y = floor;
            bool cut = shotTime < 0.05f;
            if (cut) CutFade = 1f;      // a moment of black between shots, as in a film
            transform.position = cut ? pos : Vector3.Lerp(transform.position, pos, Mathf.Clamp01(dt * (shotKind == 5 ? 5f : 2.5f)));
            var look = Quaternion.LookRotation(center - transform.position);
            transform.rotation = cut ? look : Quaternion.Slerp(transform.rotation, look, Mathf.Clamp01(dt * 3f));
            cam.fieldOfView = cut ? shotFov : Mathf.Lerp(cam.fieldOfView, shotFov, dt * 1.5f);
            yaw = transform.eulerAngles.y; pitch = transform.eulerAngles.x;
        }
        /// <summary>1 right after a documentary cut, fading to 0 (the UI dips the screen through black).</summary>
        public static float CutFade;
        public bool Following => following;
        /// <summary>The one the camera was following when they died (the UI hands on to the family line).</summary>
        public Person DiedWhileFollowed;

        void LateUpdate()
        {
            if (Updater.Blocking) return;
            if (SpaceView.Active) return;           // the space view moves the camera itself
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
                if (Input.GetKeyDown(KeyCode.V) && following) FollowView = (FollowView + 1) % 3;
                if (Input.GetKeyDown(KeyCode.C)) FocusOn(game.Sim.TribeOf(game.Selected ?? FirstAlive(game.Sim) ?? game.Sim.people[0]).home, world, false);
            }
            if (move != Vector3.zero) { following = false; flying = false; Director = false; Tour = false; }
            if (Director) { DirectorUpdate(game, dt); goto click; }
            if (Tour) { TourUpdate(game, dt); goto click; }
            if (cam.fieldOfView != 60f) cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, 60f, dt * 40f);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            var sel = game.Selected;
            Vector3 head = default;
            // keep following even while the body is not drawn (far away, fading into the cave): aim at where the person is
            bool canFollow = following && sel != null && sel.alive;
            if (canFollow && !game.Creatures.HeadPosition(sel, out head)) head = WorldView.ToWorld(world, sel.pos, 1.6f);
            RoofCutaway.Focus = canFollow ? head : (Vector3?)null;
            // animals near what we're looking at always move minute by minute (far ones step every third minute)
            var lookAt = canFollow ? head : transform.position + transform.forward * Mathf.Clamp(transform.position.y - world.HeightAt(new Vec2(transform.position.x, transform.position.z)), 20f, 250f);
            Simulation.WatchPoint = new Vec2(lookAt.x, lookAt.z);
            if (canFollow && RoofCutaway.FocusInside && pitch < 55f)
            {
                // indoors: tilt to look down over the walls into the opened house
                pitch = Mathf.MoveTowards(pitch, 55f, dt * 40f);
                rot = Quaternion.Euler(pitch, yaw, 0);
            }
            if (canFollow)
            {
                // a smoothed head: no jitter from the walk cycle, no jumps when the body is redrawn
                if (!haveHead || (head - smoothHead).sqrMagnitude > 400f) { smoothHead = head; lastHead = head; headVel = Vector3.zero; haveHead = true; }
                smoothHead = Vector3.SmoothDamp(smoothHead, head, ref headVel, 0.18f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
                var step = head - lastHead; step.y = 0; lastHead = head;
                if (step.sqrMagnitude > 1e-5f) heading = Mathf.LerpAngle(heading, Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 2.5f));
                Vector3 want; Quaternion look;
                if (FollowView == 1)
                {
                    // over the shoulder: behind and a little to the right, turning with them
                    var hr = Quaternion.Euler(0, heading, 0);
                    want = smoothHead + hr * new Vector3(0.55f, 0.25f, -2.4f);
                    look = Quaternion.LookRotation(smoothHead + hr * new Vector3(0.2f, -0.1f, 6f) - want);
                }
                else if (FollowView == 2)
                {
                    // what they see: from behind their head towards what they are doing (or where they walk)
                    var tg = sel.action != null ? WorldView.ToWorld(world, sel.action.target, 1.2f) : smoothHead + Quaternion.Euler(0, heading, 0) * Vector3.forward * 8f;
                    var d = tg - smoothHead; d.y = 0;
                    if (d.sqrMagnitude < 1f) d = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                    d.Normalize();
                    want = smoothHead - d * 1.6f + Vector3.up * 0.35f;
                    var aim = (tg - want); if ((tg - smoothHead).sqrMagnitude < 1f) aim = d * 8f - Vector3.up * 0.5f;
                    look = Quaternion.LookRotation(aim);
                }
                else { want = smoothHead - rot * Vector3.forward * followDistance; look = rot; }
                float g = world.HeightAt(new Vec2(want.x, want.z)) + (FollowView == 0 ? 1.5f : 0.6f);
                if (want.y < g) want.y = g;
                transform.position = Vector3.Lerp(transform.position, want, Mathf.Clamp01(dt * (FollowView == 0 ? 5f : 3.5f)));
                transform.rotation = FollowView == 0 ? look : Quaternion.Slerp(transform.rotation, look, Mathf.Clamp01(dt * 3f));
                if (FollowView != 0) { var e = transform.rotation.eulerAngles; yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x; }
            }
            else
            {
                haveHead = false;
                if (following) { if (sel != null && !sel.alive) DiedWhileFollowed = sel; following = false; }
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
