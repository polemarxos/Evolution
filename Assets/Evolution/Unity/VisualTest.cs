using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Automatic visual check, used by CI: start the game with "-evoshots &lt;folder&gt;" and it creates a world,
    /// flies the camera to a set of places (cave, people up close, forest, grassland, beach, aerial, with UI),
    /// saves a screenshot of each, writes a report of what is being drawn, and quits.
    /// </summary>
    public partial class VisualTest : MonoBehaviour
    {
        string dir;
        readonly StringBuilder log = new StringBuilder();

        /// <summary>"-evofocus": only the shots up to the newest ones (the run is cut off at 100 minutes otherwise).</summary>
        static bool focus;
        /// <summary>"-evolate": the other half, run in parallel on another machine. Everything up to the newest shots
        /// still runs (the later shots build on that world), but nothing is drawn and no shot is taken until then.</summary>
        static bool late;
        /// <summary>"-evopart a" / "-evopart b": the early half split in two at the children's shots, on two machines.
        /// Part a stops there; part b runs everything before it without drawing.</summary>
        static char part;
        /// <summary>"-evolatepart 1|2": the late half split again at <see cref="LateMid"/>, on two machines.
        /// "-evonobig": part a without the big-list shots (those run on their own machine with -evoquick).</summary>
        static int latePart; static bool noBig, holdSkip;
        const string LateMid = "21_industrial_town", LateMid3 = "22_modern_city", EarlyMid = "59r_bee";
        bool skipping;
        int keepMask; Rect keepRect;
        void BeginSkip(Camera cam) { skipping = true; keepMask = cam.cullingMask; keepRect = cam.rect; cam.cullingMask = 0; cam.rect = new Rect(0, 0, 0.02f, 0.02f); log.AppendLine("the shots before this part are run without drawing"); }
        void DrawFor(Camera cam, bool on) { if (on) { skipping = false; cam.cullingMask = keepMask; cam.rect = keepRect; } else { skipping = true; cam.cullingMask = 0; cam.rect = new Rect(0, 0, 0.02f, 0.02f); } }
        void EndSkip(Camera cam) { if (!skipping || holdSkip) return; skipping = false; cam.cullingMask = keepMask; cam.rect = keepRect; log.AppendLine("drawing from here"); }

        public static bool TryStart(GameObject host)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-evoshots")
                {
                    var t = host.AddComponent<VisualTest>();
                    t.dir = args[i + 1];
                    focus = System.Array.IndexOf(args, "-evofocus") >= 0;
                    late = System.Array.IndexOf(args, "-evolate") >= 0;
                    int pi = System.Array.IndexOf(args, "-evopart");
                    if (pi >= 0 && pi + 1 < args.Length && args[pi + 1].Length > 0) part = char.ToLowerInvariant(args[pi + 1][0]);
                    int li = System.Array.IndexOf(args, "-evolatepart");
                    if (li >= 0 && li + 1 < args.Length) latePart = args[li + 1] == "5" ? 5 : args[li + 1] == "4" ? 4 : args[li + 1] == "3" ? 3 : args[li + 1] == "2" ? 2 : 1;
                    noBig = System.Array.IndexOf(args, "-evonobig") >= 0;
                    return true;
                }
            return false;
        }

        void Awake()
        {
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Warning)
                    log.AppendLine($"[{type}] {msg}" + (type == LogType.Exception ? "\n" + stack : ""));
            };
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            var g = EvolutionGame.Instance;
            // Software rendering in CI is slow: keep everything, but cheaper anti-aliasing and shadow cascades.
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowCascades = 2;
            Debug.Log("[VT] start");
            yield return null;
            g.started = true;
            g.speedIndex = 3;
            g.WorldView.viewDistance = 900f;      // software rendering in CI is very slow
            for (int i = 0; i < 6; i++) { yield return null; Debug.Log($"[VT] frame {i} t={Time.realtimeSinceStartup:0.0}"); }
            var sim = g.Sim; var world = sim.world;
            g.speedIndex = 0;
            Report(g);

            Vec2 home = sim.tribes[0].home;
            var cam = Camera.main;
            if (late || part == 'b' || part == 'c') BeginSkip(cam);
            if (!late && part == 'c') holdSkip = true;      // the third early machine draws only from the middle of part b on
            if (late && latePart >= 2) holdSkip = true;      // the second late machine draws only from the middle on, the third only the modern town's scene grids

            // 1: the cave from outside
            g.UI.SetHidden(true);
            // the big list first (sky wonders, sea and small life, the fire at night, faces): the newest shots go first,
            // so a slow runner that hits the time limit loses only the old ones
            if (!late && part == 'a' && !noBig)
            {
                Person first = null; foreach (var q in sim.people) if (q.alive && q.IsAdult) { first = q; break; }
                if (first != null) yield return BigListShots(g, cam, first);
                // "-evoquick": only the newest shots (a commit with [quick])
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-evoquick") >= 0)
                {
                    File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                    Application.Quit(0);
                    yield break;
                }
            }
            Place(cam, world, home + new Vec2(-22, -18), 6f, home, 1.5f);
            yield return Shot("01_cave");
            {
                Vec2 inside = world.caveEntrance - world.caveDir * 2.5f;
                Place(cam, world, inside, 1.6f, world.caveEntrance + world.caveDir * 6f, 1.2f);
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("01b_cave_inside");
            }

            // 2: a person up close
            // the person farthest from the cave, so the shot is outdoors
            Person p = null; float far = -1;
            foreach (var o in sim.people) if (o.alive && o.Stage != LifeStage.Baby) { float d = Vec2.Dist(o.pos, home); if (d > far) { far = d; p = o; } }
            if (p != null)
            {
                g.Creatures.BeforeStep();     // paused: draw everyone exactly at their simulated position
                var at = new Vec2(p.pos.x + 3f, p.pos.y + 3f);
                Place(cam, world, at, 1.7f, p.pos, 1.0f);
                for (int i = 0; i < 2; i++) yield return null;
                if (g.Creatures.HeadPosition(p, out var head)) log.AppendLine($"person {p.name} head at {head}, ground {world.HeightAt(p.pos):0.0}");
                yield return Shot("02_person");
                // the same person up close: eye colour, scars and body paint
                p.scars = 3; p.skills[Idea.Painting] = 0.5f; p.genes.eyeColor = 0.95f;
                g.Creatures.RefreshLooks(p);
                for (int i = 0; i < 2; i++) yield return null;
                if (g.Creatures.FaceView(p, out var face, out var fwd))
                {
                    Vector3 cp = face + fwd * 0.75f + Vector3.up * 0.02f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(face - cp));
                    float fov = cam.fieldOfView; cam.fieldOfView = 40f;
                    yield return Shot("02b_face");
                    cam.fieldOfView = fov;
                }
                // a face with the sun on it, talking and smiling: whoever faces the sun most
                {
                    Person best = null; float bestDot = -2f; Vector3 bf = default, bfw = default;
                    Vector3 toSun = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up;
                    foreach (var q in sim.people)
                    {
                        if (!q.alive || q.AgeYears < 14 || !g.Creatures.FaceView(q, out var fq2, out var w2)) continue;
                        // nothing (a rock, a tree, the ground) between the face and where the camera would be
                        bool clear = true;
                        for (int k2 = 1; k2 <= 4; k2++) { Vector3 sp2 = fq2 + w2 * (0.25f * k2); if (ObstacleMap.Blocked(sp2, 0.3f) || sp2.y < world.HeightAt(new Vec2(sp2.x, sp2.z)) + 0.3f) clear = false; }
                        if (!clear) continue;
                        float dd = Vector3.Dot(w2, new Vector3(toSun.x, 0, toSun.z).normalized);
                        if (dd > bestDot) { bestDot = dd; best = q; bf = fq2; bfw = w2; }
                    }
                    if (best != null)
                    {
                        g.Creatures.TestTalk(best);
                        // go near first, so the body is drawn and up to date, then frame the face
                        cam.transform.SetPositionAndRotation(bf + bfw * 3f + Vector3.up * 0.5f, Quaternion.LookRotation(-bfw));
                        for (int i = 0; i < 3; i++) yield return null;
                        g.Creatures.TestTalk(best);
                        g.Creatures.FaceView(best, out bf, out bfw);
                        Vector3 cp = bf + bfw * 0.8f + Vector3.up * 0.03f;
                        cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(bf - cp));
                        float fov2 = cam.fieldOfView; cam.fieldOfView = 38f;
                        log.AppendLine($"lit face: {best.name}, facing the sun {bestDot:0.00}");
                        yield return Shot("02c_face_lit");
                        // 02d-f: the same face in joy, grief and awe
                        string[] moods = { "02d_face_joy", "02e_face_grief", "02f_face_awe" };
                        for (int e = 0; e < 3; e++)
                        {
                            CreatureView.TestExpression = e + 1;
                            for (int i = 0; i < 6; i++) yield return null;
                            g.Creatures.FaceView(best, out bf, out bfw);
                            cp = bf + bfw * 0.5f + Vector3.up * 0.03f;
                            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(bf - cp));
                            yield return Shot(moods[e]);
                        }
                        CreatureView.TestExpression = 0;
                        // 02g/02h: the follow camera over the shoulder and looking at what they see
                        cam.fieldOfView = fov2;
                        var prevSel = g.Selected; g.Selected = best; g.Cam.enabled = true; g.Cam.Follow(true);
                        log.AppendLine($"follow: camera is the observer's {cam == g.Cam.GetComponent<Camera>()}, space {SpaceView.Active}");
                        for (int v2 = 1; v2 <= 2; v2++)
                        {
                            g.Cam.FollowView = v2;
                            var before = cam.transform.position;
                            for (int i = 0; i < 12; i++) yield return null;
                            log.AppendLine($"follow view {v2}: moved {(cam.transform.position - before).magnitude:0.0} m, {Vector3.Distance(cam.transform.position, bf):0.0} m from the face");
                            yield return Shot(v2 == 1 ? "02g_follow_shoulder" : "02h_follow_sees");
                        }
                        g.Cam.FollowView = 0; g.Cam.Follow(false); g.Cam.enabled = false; g.Selected = prevSel;
                        cam.fieldOfView = fov2;
                    }
                }
            }

            // 3-5: forest, grassland, hills, beach at eye height
            int k = 3;
            foreach (var b in new[] { Biome.Forest, Biome.Grassland, Biome.Hills, Biome.Beach })
            {
                Vec2 spot = FindBiome(world, b, home);
                Place(cam, world, spot, 1.8f, spot + new Vec2(30, 20), 2f);
                yield return Shot($"0{k++}_{b.ToString().ToLower()}");
            }
            // river
            if (world.rivers.Count > 0)
            {
                var rv = world.rivers[0];
                int mid = rv.path.Count / 2;
                Vec2 rp = rv.path[mid], rn = rv.path[Mathf.Min(rv.path.Count - 1, mid + 6)];
                Vec2 side = new Vec2(rn.y - rp.y, rp.x - rn.x).Normalized;
                Place(cam, world, rp + side * (rv.width[mid] * 0.5f + 10f), 3f, rn, 0f);
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("06b_river");
                // 40: the shore up close: the swash running up the sand, gulls down on the beach
                {
                    Vec2 bs = FindBiome(world, Biome.Beach, home);
                    // walk towards the sea until the water's edge
                    Vec2 sea = bs;
                    for (int s2 = 0; s2 < 60 && !world.IsWaterAt(sea); s2++)
                    {
                        Vec2 best2 = sea; float lo = world.HeightAt(sea);
                        for (int a2 = 0; a2 < 8; a2++) { var q2 = sea + new Vec2(Mathf.Cos(a2 * 0.785f), Mathf.Sin(a2 * 0.785f)) * 4f; float h2 = world.HeightAt(q2); if (h2 < lo) { lo = h2; best2 = q2; } }
                        if (best2.x == sea.x && best2.y == sea.y) break;
                        sea = best2;
                    }
                    Vec2 inland = sea + (bs - sea).Normalized * 14f;
                    var birds = g.WorldView.GetComponent<Birds>();
                    Vec2 toSea = (sea - inland).Normalized; Vec2 gullAt = inland + toSea * 12f + new Vec2(-toSea.y, toSea.x) * 4f;     // far enough that the camera does not put them up
                    birds?.TestLand(new Vector3(gullAt.x, world.HeightAt(gullAt), gullAt.y), true);
                    Place(cam, world, inland, 1.6f, sea + (sea - inland).Normalized * 10f, 0f);
                    for (int i = 0; i < 3; i++) yield return null;
                    log.AppendLine($"shore shot: sea edge at {sea.x:0},{sea.y:0}");
                    yield return Shot("40_shore_gulls");
                }
                // 41: a spring meadow with wild flowers
                {
                    long keep = world.minute;
                    world.minute = (world.minute / (World.MinutesPerDay * World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear + 75L * World.MinutesPerDay + 11 * 60;
                    Vec2 gm = FindBiome(world, Biome.Grassland, home + new Vec2(120f, -80f));
                    // stand in a drift of flowers (the same noise the ground cover uses)
                    float bestDrift = -1f; Vec2 bestAt = gm;
                    for (int dx2 = -20; dx2 <= 20; dx2++)
                        for (int dy2 = -20; dy2 <= 20; dy2++)
                        {
                            var q3 = gm + new Vec2(dx2 * 6f, dy2 * 6f);
                            if (world.BiomeAt(q3) != Biome.Grassland) continue;
                            float dr = Mathf.PerlinNoise(q3.x * 0.06f + 31.7f, q3.y * 0.06f + 4.3f);
                            if (dr > bestDrift) { bestDrift = dr; bestAt = q3; }
                        }
                    gm = bestAt;
                    Place(cam, world, gm, 1.1f, gm + new Vec2(9f, 4f), -0.2f);
                    for (int i = 0; i < 4; i++) yield return null;
                    log.AppendLine($"meadow: day of year {world.DayOfYear}, biome {world.BiomeAt(gm)}, {g.WorldView.GroundInfo()}");
                    yield return Shot("41_meadow_flowers");
                    // 42/43: a field of the band's at harvest time, ripe and then reaped with stooks
                    {
                        Vec2 fp = FlatSpot(world, FindBiome(world, Biome.Grassland, home + new Vec2(60f, 40f)));
                        log.AppendLine($"field at {fp.x:0},{fp.y:0}, ground {world.HeightAt(fp):0.0}");
                        var field = world.AddNode(NodeKind.Field, Item.WildGrain, fp, 30, 0);
                        field.amount = 30; field.plantedByTribe = 0;
                        long yearStart = (world.minute / (World.MinutesPerDay * World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear;
                        world.minute = yearStart + 172L * World.MinutesPerDay + 10 * 60;
                        g.GetComponentInChildren<VillageView>(true)?.ForceUpdate();
                        if (g.WorldView.GetComponent<VillageView>() != null) g.WorldView.GetComponent<VillageView>().ForceUpdate();
                        g.WorldView.ForceNodes();
                        Place(cam, world, fp + new Vec2(-7f, -4.5f), 1.7f, fp, 0f);
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("42_field_ripe");
                        field.amount = 0;
                        world.minute = yearStart + 230L * World.MinutesPerDay + 10 * 60;
                        g.WorldView.ForceNodes();
                        Place(cam, world, fp + new Vec2(-7f, -4.5f), 1.5f, fp, 0.3f);
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("43_field_stubble");
                        // ploughing: two oxen and the ploughman working the stubble field furrow by furrow
                        PloughTeam.TestPlough = true;
                        for (int i = 0; i < 12; i++) yield return null;
                        if (PloughTeam.Ploughing > 0)
                        {
                            Vector3 tm = PloughTeam.TeamAt;
                            Vector3 from = tm + new Vector3(5.5f, 0f, -5f); from.y = world.HeightAt(new Vec2(from.x, from.z)) + 2.2f;
                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(tm + Vector3.up * 0.6f - from));
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("43b_ploughing");
                        }
                        log.AppendLine($"ploughing team {PloughTeam.Ploughing}");
                        PloughTeam.TestPlough = false;
                        // 44: a market day between two villages
                        var fair = new Simulation.Fair { spot = fp + new Vec2(25f, 0f), start = world.minute - 60, end = world.minute + 600, a = 0, b = 0 };
                        sim.fairs.Add(fair);
                        g.WorldView.GetComponent<VillageView>()?.ForceUpdate();
                        Place(cam, world, fair.spot + new Vec2(-7f, -5f), 1.8f, fair.spot, 0f);
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("44_market_day");
                        sim.fairs.Remove(fair);
                        // 45: the "happening now" list
                        g.UI.SetHidden(false);
                        g.UI.ShowNow();
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("45_now_window");
                        g.UI.CloseWindow();
                        g.UI.SetHidden(true);

                        // 46-50: crafts up close: knapping, copper on the anvil stone, a loom, a hide on its frame, a pot
                        var crafters = new List<Person>();
                        foreach (var o in sim.people) if (o.alive && o.AgeYears >= 14 && crafters.Count < 4) crafters.Add(o);
                        Vec2 cs = FlatSpot(world, FindBiome(world, Biome.Grassland, home + new Vec2(-30f, 25f)));
                        g.WorldView.ClearArea(cs + new Vec2(2f, 2.5f), 14f);
                        GrassField.Pave(cs.x + 2f, cs.y + 2.5f, 12f);
                        var crafts = new[] { Item.SharpFlake, Item.CopperKnife, Item.Cloth, Item.HideClothes };
                        var offs = new[] { new Vec2(0, 0), new Vec2(4f, 0), new Vec2(0, 5f), new Vec2(4.5f, 5f) };
                        for (int i = 0; i < crafters.Count; i++)
                        {
                            var cp2 = crafters[i]; cp2.pos = cs + offs[i];
                            var rec = Simulation.RecipeFor(crafts[i]);
                            cp2.action = new PersonAction { kind = ActionKind.Craft, target = cp2.pos, item = crafts[i], idea = rec.idea, arrived = true, workMinutes = rec.minutes * 0.45f };
                        }
                        g.Creatures.BeforeStep();
                        for (int i = 0; i < 8; i++) yield return null;
                        string[] craftShots = { "46_craft_knap", "47_craft_copper", "48_craft_loom", "49_craft_hide" };
                        for (int i = 0; i < crafters.Count; i++)
                        {
                            var cp2 = crafters[i];
                            // from the side, between the worker and the work place
                            var site = g.Creatures.SiteOf(cp2.id);
                            Vec2 look = cp2.pos; Vec2 from = cp2.pos + new Vec2(2.0f, -1.6f);
                            if (site != null)
                            {
                                Vec2 sp = new Vec2(site.position.x, site.position.z);
                                look = (sp + cp2.pos) * 0.5f;
                                Vec2 right = new Vec2(site.right.x, site.right.z).Normalized, back = new Vec2(site.forward.x, site.forward.z).Normalized;
                                from = look + right * (i == 2 ? 2.6f : 1.9f) + back * 0.9f;
                            }
                            Place(cam, world, from, i == 2 ? 1.4f : 1.1f, look, i == 2 ? 0.9f : 0.4f);
                            for (int kf = 0; kf < 2; kf++) yield return null;
                            g.Creatures.TestCraftBurst();        // strikes in this frame's LateUpdate, before the shot is read back
                            log.AppendLine($"{craftShots[i]}: {cp2.name} {Simulation.RecipeFor(cp2.action.item)?.doing} sites {g.Creatures.CraftSites}, {g.Creatures.ParticleInfo}");
                            yield return Shot(craftShots[i]);
                        }
                        if (crafters.Count > 0)
                        {
                            var pp = crafters[0]; var rec = Simulation.RecipeFor(Item.ClayPot);
                            pp.action = new PersonAction { kind = ActionKind.Craft, target = pp.pos, item = Item.ClayPot, idea = rec.idea, arrived = true, workMinutes = rec.minutes * 0.3f };
                            g.Creatures.BeforeStep();
                            Place(cam, world, pp.pos + new Vec2(1.6f, -1.3f), 1.0f, pp.pos, 0.3f);
                            for (int kf = 0; kf < 3; kf++) yield return null;
                            yield return Shot("49b_craft_pot");
                            foreach (var c3 in crafters) c3.action = new PersonAction { kind = ActionKind.Idle, target = c3.pos, workMinutes = 30 };
                        }
                        // 50: a life story in the person panel
                        Person storied = null;
                        foreach (var o in sim.people) if (storied == null || o.life.Count > storied.life.Count) storied = o;
                        if (storied != null)
                        {
                            if (storied.life.Count < 3)
                            {
                                // a young test world has no history yet: write a few chapters of a life
                                storied.epithet = "Healer"; storied.kills = 7; storied.heals = 14; storied.taught = 5;
                                sim.chronicle.Add(world, EventKind.Bond, $"{storied.name} and Toro have become close friends.", storied);
                                sim.chronicle.Add(world, EventKind.Danger, $"{storied.name} killed a wild boar with the spear.", storied);
                                sim.chronicle.Add(world, EventKind.Milestone, $"{storied.name} has become a healer: people come to them with fevers and wounds.", storied);
                                sim.chronicle.Add(world, EventKind.Milestone, storied.sex == Sex.Female ? $"People call her {storied.name} the Healer now." : $"People call him {storied.name} the Healer now.", storied);
                            }
                            log.AppendLine($"life story: {storied.name} {storied.life.Count} entries, epithet {storied.epithet}");
                            g.UI.SetHidden(false); g.Selected = storied;
                            for (int i = 0; i < 3; i++) yield return null;
                            yield return Shot("50_life_story");
                            g.Selected = null; g.UI.SetHidden(true);
                        }

                        // 51-55: cooking at the fire, a child copying, a toddler and a crawling baby, butchering, wolves' eyes at night
                        if (crafters.Count >= 3)
                        {
                            var cook = crafters[0]; var potter = crafters[1]; var mother = crafters[2];
                            Vec2 hearth = cs + new Vec2(-3f, 6f);
                            var testFire = world.StartFire(FireKind.Camp, hearth, 600f, cook.tribe);
                            cook.pos = hearth + new Vec2(1.3f, 0.4f);
                            var rmeat = Simulation.RecipeFor(Item.CookedMeat);
                            cook.action = new PersonAction { kind = ActionKind.Craft, target = cook.pos, item = Item.CookedMeat, idea = rmeat.idea, arrived = true, workMinutes = 6f };
                            // a child (made for the test) kneels beside the knapper with a pebble of its own
                            var rk = Simulation.RecipeFor(Item.SharpFlake);
                            potter.action = new PersonAction { kind = ActionKind.Craft, target = potter.pos, item = Item.SharpFlake, idea = rk.idea, arrived = true, workMinutes = 20f };
                            var kid = sim.SpawnForTest(Sex.Male, 6f, potter.tribe);
                            kid.motherId = potter.id; kid.pos = potter.pos + new Vec2(1.3f, 0.6f);
                            kid.action = new PersonAction { kind = ActionKind.Wander, target = kid.pos, arrived = true, workMinutes = 30f, other = potter,
                                reason = $"Like {potter.name}: {potter.Pronoun} knocks stones, I do it too." };
                            // a toddler and a baby with a mother sitting at home
                            Vec2 mhome = sim.TribeOf(mother).home;
                            mother.pos = cs + new Vec2(-4f, -6f);        // open, cleared ground away from rocks
                            GrassField.Pave(mother.pos.x, mother.pos.y, 6f); g.WorldView.ClearArea(mother.pos, 6f);
                            mother.action = new PersonAction { kind = ActionKind.WarmUp, target = mother.pos, arrived = true, workMinutes = 60f };
                            var tod = sim.SpawnForTest(Sex.Female, 2.2f, mother.tribe); tod.motherId = mother.id; tod.pos = mother.pos + new Vec2(0.4f, 0.2f);
                            var tbaby = sim.SpawnForTest(Sex.Male, 0.9f, mother.tribe); tbaby.motherId = mother.id; tbaby.pos = mother.pos + new Vec2(0.4f, 0.2f);
                            CreatureView.TestBabyDown = true; CreatureView.TestCrawl = true;
                            long keep2 = world.minute;
                            world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 13 * 60;
                            g.Creatures.BeforeStep();
                            g.WorldView.ForceSync();
                            for (int i = 0; i < 6; i++) yield return null;
                            Place(cam, world, hearth + new Vec2(-1.8f, -2.2f), 1.3f, hearth, 0.5f);
                            for (int i = 0; i < 3; i++) yield return null;
                            yield return Shot("51_cooking_spit");
                            CreatureView.TestStew = true;
                            for (int i = 0; i < 3; i++) yield return null;
                            Place(cam, world, hearth + new Vec2(-1.3f, -1.5f), 1.2f, hearth, 0.45f);
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("51b_cooking_stew");
                            CreatureView.TestStew = false;
                            Place(cam, world, kid.pos + new Vec2(1.8f, -1.6f), 1.0f, (kid.pos + potter.pos) * 0.5f, 0.4f);
                            for (int i = 0; i < 10; i++) yield return null;
                            log.AppendLine($"52: teaching looks {CreatureView.Teaching}");
                            yield return Shot("52_child_copying");
                            // spectacles on a townsman's face (made here: the town shots come much later in the test)
                            {
                                CreatureView.TestGlasses = true;
                                var gx = g.Creatures.MakeExtra(9117, (int)Era.Modern, null);
                                CreatureView.TestGlasses = false;
                                if (gx != null)
                                {
                                    var gp = WorldView.ToWorld(world, kid.pos + new Vec2(-2.5f, -2.5f));
                                    gx.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(Vector3.back));
                                    g.Creatures.PlayExtra(gx, "Idle_Loop", 0f);
                                    for (int i = 0; i < 2; i++) yield return null;
                                    Transform hd = null; foreach (var tr in gx.GetComponentsInChildren<Transform>()) if (tr.name == "Head") hd = tr;
                                    if (hd != null)
                                    {
                                        log.AppendLine("52b: " + CreatureView.GlassesLog);
                                        int glassParts = 0; Vector3 gsum = Vector3.zero;
                                        foreach (var tr in gx.GetComponentsInChildren<Transform>()) if (tr.name == "Glasses") { glassParts++; gsum += tr.position; }
                                        if (glassParts > 0) log.AppendLine($"52b: {glassParts} glasses parts, centre {gsum / glassParts}, head now {hd.position}, root fwd {gx.transform.forward}");
                                        float fov0 = cam.fieldOfView; cam.fieldOfView = 40f;
                                        foreach (float fs in new[] { -1f, 1f })
                                        {
                                            var from = hd.position + Vector3.forward * fs * 0.8f + Vector3.right * 0.25f + Vector3.up * 0.05f;
                                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(hd.position + Vector3.up * 0.08f - from));
                                            for (int i = 0; i < 1; i++) yield return null;
                                            yield return Shot(fs < 0 ? "52b_spectacles" : "52b_spectacles_2");
                                        }
                                        // the hillside above the camp soon after sunrise, as a player saw it (dark, with bright specks)
                                        {
                                            long keepDawn = world.minute;
                                            world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 6 * 60 + 34;
                                            world.raining = false;
                                            Vec2 hm = sim.tribes[0].home, hi = hm; float hh = float.MinValue;
                                            for (int kd = 0; kd < 16; kd++) { var q = hm + new Vec2(Mathf.Cos(kd * 0.3927f), Mathf.Sin(kd * 0.3927f)) * 140f; float y = world.HeightAt(q); if (y > hh) { hh = y; hi = q; } }
                                            for (int i = 0; i < 3; i++) yield return null;
                                            Place(cam, world, hm + (hm - hi).Normalized * 25f, 7f, hi, 0f);
                                            for (int i = 0; i < 2; i++) yield return null;
                                            log.AppendLine($"52c dawn: ambient sky {RenderSettings.ambientSkyColor} eq {RenderSettings.ambientEquatorColor} ground {RenderSettings.ambientGroundColor}, sun {RenderSettings.sun?.intensity} {RenderSettings.sun?.transform.forward}");
                                            yield return Shot("52c_dawn_hillside");
                                            world.minute = keepDawn;
                                            // where a river meets the sea
                                            world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 11 * 60;
                                            var rm = g.WorldView.riverMouths.Count > 0 ? g.WorldView.riverMouths[0] : null;
                                            log.AppendLine($"52d: river mouths {g.WorldView.riverMouths.Count}");
                                            if (rm != null)
                                            {
                                                var mp = rm.transform.position; var mf = rm.transform.forward;
                                                Vector3 fromM = mp - mf * 30f + Vector3.Cross(Vector3.up, mf) * 22f + Vector3.up * 18f;
                                                cam.transform.SetPositionAndRotation(fromM, Quaternion.LookRotation(mp + mf * 8f - fromM));
                                                for (int i = 0; i < 3; i++) yield return null;
                                                yield return Shot("52d_river_mouth");
                                            }
                                            world.minute = keepDawn;
                                            // a story by the fire: an old one sitting, children round, evening
                                            {
                                                var elder = sim.SpawnForTest(Sex.Female, 58f, potter.tribe);
                                                elder.pos = hearth + new Vec2(1.6f, 0.2f);
                                                elder.action = new PersonAction { kind = ActionKind.WarmUp, target = elder.pos, arrived = true, workMinutes = 120f };
                                                var kidsS = new List<Person>();
                                                for (int ki = 0; ki < 3; ki++)
                                                {
                                                    var kk = sim.SpawnForTest(ki % 2 == 0 ? Sex.Male : Sex.Female, 5f + ki * 2f, potter.tribe);
                                                    float an = 2.4f + ki * 0.7f;
                                                    kk.pos = elder.pos + new Vec2(Mathf.Cos(an), Mathf.Sin(an)) * 1.6f;
                                                    kk.action = new PersonAction { kind = ActionKind.Socialize, target = kk.pos, arrived = true, workMinutes = 120f, other = elder, reason = $"Tell us the story again, {elder.name}!" };
                                                    kidsS.Add(kk);
                                                }
                                                world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 20 * 60;
                                                g.Creatures.BeforeStep();
                                                for (int i = 0; i < 6; i++) yield return null;
                                                Place(cam, world, elder.pos + new Vec2(-2.6f, -2.2f), 1.3f, elder.pos + new Vec2(-0.6f, 0.3f), 0.5f);
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("52e_story_by_fire");
                                                // a funeral: the grave dug, those close to the dead standing round it, heads bowed
                                                world.minute = keepDawn;
                                                Vec2 gpos = hearth + new Vec2(-8f, 6f);
                                                var grave = new Structure { id = world.NewId(), kind = StructureKind.Grave, pos = gpos, tribe = potter.tribe, label = "Test", year = world.Year };
                                                world.structures.Add(grave);
                                                var mourners = new List<Person> { elder }; mourners.AddRange(kidsS);
                                                for (int mi = 0; mi < mourners.Count; mi++)
                                                {
                                                    float an = mi * 2.39996f;
                                                    mourners[mi].pos = gpos + new Vec2(Mathf.Cos(an), Mathf.Sin(an)) * 2.4f;
                                                    mourners[mi].action = new PersonAction { kind = ActionKind.Bury, target = mourners[mi].pos, arrived = true, workMinutes = 60f, structure = grave, reason = "Goodbye, Test. We lay you in the earth." };
                                                }
                                                g.WorldView.ForceSync(); g.Creatures.BeforeStep();
                                                for (int i = 0; i < 6; i++) yield return null;
                                                Place(cam, world, gpos + new Vec2(-4.5f, -3.5f), 2.2f, gpos, 0.6f);
                                                CreatureView.Mourners = 0;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                log.AppendLine($"52f: mourners {CreatureView.Mourners}");
                                                yield return Shot("52f_funeral");
                                                // town things made here for a quick look: the football ground, the works shift, flying cars
                                                {
                                                    var testRoot = new GameObject("Town test").transform;
                                                    world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 15 * 60 + 30;
                                                    var sd = Stadium.Build(testRoot, world, sim.tribes[0].home, 60f, (int)Era.Modern, 77);
                                                    log.AppendLine($"52g: stadium {(sd != null)}");
                                                    if (sd != null)
                                                    {
                                                        Stadium.TestMatch = true;
                                                        for (int i = 0; i < 4; i++) yield return null;
                                                        var fromSt = sd.transform.TransformPoint(new Vector3(-52f, 18f, -34f));
                                                        cam.transform.SetPositionAndRotation(fromSt, Quaternion.LookRotation(sd.transform.position + Vector3.up * 2f - fromSt));
                                                        for (int i = 0; i < 1; i++) yield return null;
                                                        yield return Shot("52g_stadium");
                                                        Stadium.TestMatch = false;
                                                    }
                                                    var shGo = new GameObject("Shift test"); shGo.transform.SetParent(testRoot, false);
                                                    var shw = shGo.AddComponent<ShiftWorkers>();
                                                    shw.gate = WorldView.ToWorld(world, hearth + new Vec2(14f, -10f)); shw.town = WorldView.ToWorld(world, hearth + new Vec2(-40f, -10f));
                                                    shw.Build(g.Creatures, (int)Era.Industry, 4242);
                                                    ShiftWorkers.TestMorning = true;
                                                    for (int i = 0; i < 3; i++) yield return null;
                                                    var fw3 = ShiftWorkers.FirstWalker;
                                                    log.AppendLine($"52h: shift walker {(fw3 != null && fw3.gameObject.activeInHierarchy)}");
                                                    if (fw3 != null && fw3.gameObject.activeInHierarchy)
                                                    {
                                                        var fromW = fw3.position + fw3.forward * 9f + fw3.right * 3f + Vector3.up * 2.2f;
                                                        cam.transform.SetPositionAndRotation(fromW, Quaternion.LookRotation(fw3.position + Vector3.up * 1.1f - fw3.forward * 3f - fromW));
                                                        for (int i = 0; i < 1; i++) yield return null;
                                                        yield return Shot("52h_shift_workers");
                                                    }
                                                    ShiftWorkers.TestMorning = false;
                                                    var skyGo = new GameObject("Sky test"); skyGo.transform.SetParent(testRoot, false); skyGo.transform.position = WorldView.ToWorld(world, hearth);
                                                    skyGo.AddComponent<Skycars>().Build(12, 120f, 99);
                                                    for (int i = 0; i < 3; i++) yield return null;
                                                    var sc0 = Skycars.First;
                                                    if (sc0 != null)
                                                    {
                                                        var fromC = sc0.position - sc0.forward * 14f + sc0.right * 6f + Vector3.up * 3f;
                                                        cam.transform.SetPositionAndRotation(fromC, Quaternion.LookRotation(sc0.position - fromC));
                                                        for (int i = 0; i < 1; i++) yield return null;
                                                        yield return Shot("52i_skycars");
                                                    }
                                                    Object.Destroy(testRoot.gameObject);
                                                    world.minute = keepDawn;
                                                    // every kind of animal in a row next to a grown-up, to check they are drawn at their real size
                                                    {
                                                        world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 11 * 60;
                                                        var lineup = new List<Animal>();
                                                        Vec2 l0 = hearth + new Vec2(22f, 18f);
                                                        var kinds = (Species[])System.Enum.GetValues(typeof(Species));
                                                        for (int li = 0; li < kinds.Length; li++)
                                                        {
                                                            var an = new Animal { id = world.NewId(), species = kinds[li], pos = l0 + new Vec2(li * 2.6f, 0f), herd = 990 + li, ageDays = 3000f, ownerTribe = mourners[0].tribe };
                                                            an.target = an.pos; world.animals.Add(an); lineup.Add(an);
                                                        }
                                                        g.WorldView.ClearArea(l0 + new Vec2(12f, -3f), 24f);     // in the open, not behind trees
                                                        var standIn = mourners[0]; var keepPos = standIn.pos;
                                                        standIn.pos = l0 + new Vec2(-2.6f, 0f);
                                                        standIn.action = new PersonAction { kind = ActionKind.Idle, target = standIn.pos, arrived = true, workMinutes = 120 };
                                                        g.Creatures.BeforeStep();
                                                        for (int i = 0; i < 4; i++) yield return null;
                                                        foreach (var an in lineup) { an.pos = an.target; }
                                                        g.Creatures.BeforeStep();
                                                        for (int i = 0; i < 2; i++) yield return null;
                                                        foreach (var an in lineup) log.AppendLine($"62: {an.species} drawn {g.Creatures.TestBeastHeight(an.id):F2} m");
                                                        log.Append(CreatureView.SizeLog.ToString());
                                                        Vec2 lmid = l0 + new Vec2(kinds.Length * 1.3f - 2f, 0f);
                                                        Place(cam, world, lmid + new Vec2(0f, -15f), 1.6f, lmid, 0.9f);
                                                        for (int i = 0; i < 1; i++) yield return null;
                                                        yield return Shot("62_animal_lineup");
                                                        log.AppendLine($"62: fur shells shown {CreatureView.FurShellsShown}");
                                                        log.AppendLine($"62: rounded meshes {CreatureView.Subdivided}");
                                                        foreach (var an in lineup) log.AppendLine("62r: " + g.Creatures.TestBeastReport(an.id));
                                                        foreach (var sp in new[] { Species.Fox, Species.Wolf, Species.Deer })
                                                        {
                                                            var an = lineup.Find(x => x.species == sp);
                                                            Place(cam, world, an.pos + new Vec2(1.2f, -2.3f), sp == Species.Deer ? 1.1f : 0.6f, an.pos, sp == Species.Deer ? 0.9f : 0.35f);
                                                            for (int i = 0; i < 1; i++) yield return null;
                                                            yield return Shot("62_" + sp.ToString().ToLower() + "_close");
                                                        }
                                                        {
                                                            var dr = lineup.Find(x => x.species == Species.Deer);
                                                            CreatureView.TestGroom = true; CreatureView.Grooming = 0;
                                                            Place(cam, world, dr.pos + new Vec2(-2.4f, -1.2f), 1.2f, dr.pos, 0.9f);
                                                            for (int i = 0; i < 2; i++) yield return null;
                                                            log.AppendLine($"62e: grooming {CreatureView.Grooming}, young playing {CreatureView.YoungPlaying}");
                                                            yield return Shot("62e_grooming");
                                                            CreatureView.TestGroom = false;
                                                        }
                                                        // Stone Age skins on a man and a woman (hide tunics, foot wraps), close up
                                                        {
                                                            Person hMan = null, hf = null;
                                                            foreach (var q in sim.people) if (q.alive && q.AgeYears >= 16f && q.tribe == mourners[0].tribe) { if (q.sex == Sex.Female && hf == null) hf = q; else if (q.sex == Sex.Male && hMan == null) hMan = q; }
                                                            var dressed = new List<(Person, bool, bool, Vec2)>();
                                                            int hk = 0;
                                                            foreach (var q in new[] { hMan, hf })
                                                            {
                                                                if (q == null) continue;
                                                                dressed.Add((q, q.wearsClothes, q.clothesCloth, q.pos));
                                                                q.wearsClothes = true; q.clothesCloth = false;
                                                                q.pos = l0 + new Vec2(hk * 1.3f, -6f); hk++;
                                                                q.action = new PersonAction { kind = ActionKind.Idle, target = q.pos, arrived = true, workMinutes = 120 };
                                                            }
                                                            g.Creatures.BeforeStep();
                                                            for (int i = 0; i < 3; i++) yield return null;
                                                            Vec2 hc = l0 + new Vec2(0.65f, -6f);
                                                            Place(cam, world, hc + new Vec2(0.4f, -3.4f), 1.3f, hc, 0.95f);
                                                            for (int i = 0; i < 1; i++) yield return null;
                                                            log.AppendLine($"62d: dressed in hides {dressed.Count}");
                                                            foreach (var (q, _, _, _) in dressed) log.AppendLine($"62d: {q.sex} at {WorldView.ToWorld(world, q.pos)}: " + g.Creatures.TestOutfitReport(q.id));
                                                            log.AppendLine($"62d: shells turned round {Outfit.Flipped}");
                                                            yield return Shot("62d_hide_clothes");
                                                            foreach (var (q, wc, cc, pp) in dressed) { q.wearsClothes = wc; q.clothesCloth = cc; q.pos = pp; }
                                                        }
                                                        // an earthquake by the camp and the wave after it (everything it breaks is put back afterwards)
                                                        {
                                                            var keepCond = new Dictionary<int, float>(); foreach (var st in world.structures) keepCond[st.id] = st.condition;
                                                            var keepP = new Dictionary<int, (float, float, PersonAction)>(); foreach (var q in sim.people) keepP[q.id] = (q.injury, q.health, q.action);
                                                            long q0 = world.minute;
                                                            sim.ScheduleQuake(hearth, 0.95f, world.minute, true);
                                                            g.Creatures.BeforeStep(); sim.Step();
                                                            int bolting = 0; foreach (var an in world.animals) if (an.alive && an.boltedAt >= world.quakeStruck - 1) bolting++;
                                                            log.AppendLine($"63: quake struck {world.quakeStruck}, wave at {world.surgeStart} peak {world.surgePeak:F1} m, animals bolting {bolting}");
                                                            foreach (var e in sim.chronicle.entries.Skip(Mathf.Max(0, sim.chronicle.entries.Count - 2))) log.AppendLine("63: " + e.text);
                                                            if (world.surgeStart >= 0)
                                                            {
                                                                Vec2 shore = FindBiome(world, Biome.Beach, hearth);
                                                                Vec2 seaDir = new Vec2(1, 0); float lowH = float.MaxValue;
                                                                for (int a2 = 0; a2 < 16; a2++) { var dv = new Vec2(Mathf.Cos(a2 * Mathf.PI / 8f), Mathf.Sin(a2 * Mathf.PI / 8f)); float hgt2 = world.HeightAt(shore + dv * 60f); if (hgt2 < lowH) { lowH = hgt2; seaDir = dv; } }
                                                                foreach (var (tag, at) in new[] { ("63a_sea_drawn_back", world.surgeStart + 8), ("63b_tsunami", world.surgeStart + 24) })
                                                                {
                                                                    world.minute = at; WorldView.shownSurge = world.SurgeAt(world.minute);
                                                                    for (int i = 0; i < 2; i++) yield return null;
                                                                    Place(cam, world, shore - seaDir * 45f, 14f, shore + seaDir * 25f, 0f);
                                                                    for (int i = 0; i < 1; i++) yield return null;
                                                                    log.AppendLine($"{tag}: sea {WorldView.shownSurge:F1} m");
                                                                    yield return Shot(tag);
                                                                }
                                                                // the morning after: the wrack along the shore where the wave stood
                                                                world.lastWave = world.quakeCentre; world.lastWaveDay = world.Day; world.lastWavePeak = world.surgePeak;
                                                                world.minute = world.surgeStart + 130; WorldView.shownSurge = 0f;
                                                                for (int i = 0; i < 3; i++) yield return null;
                                                                Place(cam, world, shore - seaDir * 30f, 3.5f, shore + seaDir * 8f, 0f);
                                                                for (int i = 0; i < 1; i++) yield return null;
                                                                log.AppendLine($"63c: wrack pieces {WorldView.WrackPieces}");
                                                                yield return Shot("63c_wrack");
                                                            }
                                                            g.WorldView.TestClearWrack(); world.lastWaveDay = -1;
                                                            world.surgeStart = -1; WorldView.shownSurge = 0f; world.minute = q0;
                                                            foreach (var st in world.structures) if (keepCond.TryGetValue(st.id, out var cv0)) st.condition = cv0;
                                                            foreach (var q in sim.people) if (keepP.TryGetValue(q.id, out var kp)) { q.injury = kp.Item1; q.health = kp.Item2; q.action = kp.Item3; }
                                                            for (int i = 0; i < 2; i++) yield return null;
                                                        }
                                                        foreach (var an in lineup) world.animals.Remove(an);
                                                        standIn.pos = keepPos;
                                                        world.minute = keepDawn;
                                                    }
                                                }
                                                foreach (var m in mourners) m.action = new PersonAction { kind = ActionKind.Idle, target = m.pos, workMinutes = 30 };
                                            }
                                        }
                                        cam.fieldOfView = fov0;
                                    }
                                    Object.Destroy(gx);
                                }
                            }
                            Vec2 away = new Vec2(0.6f, -0.8f);
                            var girl = sim.SpawnForTest(Sex.Female, 4.5f, mother.tribe); girl.motherId = mother.id; girl.pos = mother.pos + new Vec2(1.6f, -0.4f);
                            girl.action = new PersonAction { kind = ActionKind.Idle, target = girl.pos, workMinutes = 120 };
                            g.Creatures.BeforeStep();
                            Place(cam, world, mother.pos + away * 3.6f + new Vec2(-away.y, away.x) * 1.5f, 1.4f, mother.pos, 0.3f);
                            mother.wearsClothes = true;           // a band with clothes wraps its babies
                            for (int i = 0; i < 12; i++) yield return null;
                            log.AppendLine($"toddler at {Vec2.Dist(tod.pos, mother.pos):0.0} m (sim), baby {tbaby.name}");
                            yield return Shot("53_toddler_baby");
                            Place(cam, world, mother.pos + away * 2.4f + new Vec2(-away.y, away.x) * 0.8f, 1.0f, mother.pos + new Vec2(0.5f, -0.2f), 0.45f);
                            for (int i = 0; i < 3; i++) yield return null;
                            yield return Shot("53b_baby_close");
                            // the split between the two early parts
                            if (part == 'a')
                            {
                                log.AppendLine("part a: stops here, part b takes the rest");
                                Report(g);
                                File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                                Application.Quit(0);
                                yield break;
                            }
                            if (part == 'b' || part == 'c') EndSkip(cam);
                            // the baby's own body, close up (and the toddler's)
                            foreach (var who in new[] { tbaby, tod })
                            {
                                if (!g.Creatures.BodyAt(who.id, out var bpos, out bool babyBody)) continue;
                                Vec2 bp2 = new Vec2(bpos.x, bpos.z);
                                Vec2 side2 = (bp2 - mother.pos).Normalized;
                                Vec2 from2 = bp2 + new Vec2(-side2.y, side2.x) * 1.4f + side2 * 0.5f;      // from the side, low
                                Place(cam, world, from2, 0.6f, bp2, 0.2f);
                                for (int i = 0; i < 3; i++) yield return null;
                                log.AppendLine($"{(who == tbaby ? "baby" : "toddler")} {who.name} age {who.AgeYears:0.0}: baby body {babyBody}");
                                yield return Shot(who == tbaby ? "57_baby_body" : "57b_toddler_body");
                            }
                            // a crying toddler, close: hungry, mouth open, eyes squeezed
                            // (held still: a frame here can take a minute, and a toddling child walks out of the picture)
                            tod.hunger = 0.97f; CreatureView.TestCry = true; CreatureView.TestHold = tod.id;
                            tod.pos = mother.pos + new Vec2(2.6f, -2.2f);       // a few steps from her, so no one stands between her and the camera
                            GrassField.Pave(tod.pos.x, tod.pos.y, 2f); g.WorldView.ClearArea(tod.pos, 3f);
                            for (int i = 0; i < 8; i++) yield return null;
                            // turned to the sun, so the face is lit (it was in its own shadow)
                            if (RenderSettings.sun != null) { var ts = -RenderSettings.sun.transform.forward; g.Creatures.TestTurnPerson(tod.id, new Vector3(ts.x, 0f, ts.z)); }
                            for (int i = 0; i < 2; i++) yield return null;
                            if (g.Creatures.HeadOf(tod.id, out var hpos, out var hfwd))
                            {
                                g.WorldView.ClearArea(new Vec2(hpos.x, hpos.z), 2.5f);
                                log.AppendLine($"toddler crying {CreatureView.Crying(sim, tod, Time.time)}");
                                cam.transform.position = hpos + hfwd * 1.0f + Vector3.up * 0.08f + Vector3.Cross(Vector3.up, hfwd) * 0.3f;
                                cam.transform.LookAt(hpos - Vector3.up * 0.05f);
                                float fovC = cam.fieldOfView; cam.fieldOfView = 26f;      // the face fills the picture
                                for (int i = 0; i < 2; i++) yield return null;
                                yield return Shot("58b_toddler_crying");
                                cam.fieldOfView = fovC;
                            }
                            tod.hunger = 0.2f; CreatureView.TestCry = false; CreatureView.TestHold = -1;
                            CreatureView.TestBabyDown = false; CreatureView.TestCrawl = false;
                            // the baby at the breast: cradled across the sitting mother's lap
                            CreatureView.TestNurse = true;
                            for (int i = 0; i < 6; i++) yield return null;
                            if (g.Creatures.HeadOf(mother.id, out var mh, out var mfw))
                            {
                                Vector3 nside = Vector3.Cross(Vector3.up, mfw);
                                cam.transform.position = mh + mfw * 1.5f + nside * 0.7f - Vector3.up * 0.15f;
                                cam.transform.LookAt(mh - Vector3.up * 0.35f);
                                for (int i = 0; i < 2; i++) yield return null;
                                yield return Shot("58j_nursing");
                            }
                            CreatureView.TestNurse = false;
                            // a toddler holding its mother's hand (standing here; walking uses the same hold)
                            {
                                var keepAct = mother.action;
                                int keepMom = tbaby.motherId; tbaby.motherId = -1;      // her arms free: the baby is held by someone else for this one
                                mother.action = new PersonAction { kind = ActionKind.Idle, target = mother.pos, arrived = true, workMinutes = 60 };
                                CreatureView.TestHandInHand = true;
                                tod.pos = mother.pos + new Vec2(0.4f, 0.2f);
                                g.Creatures.BeforeStep();
                                for (int i = 0; i < 6; i++) yield return null;
                                if (g.Creatures.HeadOf(mother.id, out var mh2, out var mf2))
                                {
                                    Vector3 hside = Vector3.Cross(Vector3.up, mf2);
                                    Vector3 feet = new Vector3(mh2.x, world.HeightAt(new Vec2(mh2.x, mh2.z)), mh2.z);
                                    cam.transform.position = feet + mf2 * 3.2f - hside * 0.8f + Vector3.up * 1.1f;
                                    cam.transform.LookAt(feet + Vector3.up * 0.7f - hside * 0.2f);
                                    for (int i = 0; i < 2; i++) yield return null;
                                    yield return Shot("58l_hand_in_hand");
                                    // the same two caught in a downpour: soaked hair and clothes, heads down, a hand up against it
                                    CreatureView.TestRain = true; g.Creatures.BeforeStep();
                                    for (int i = 0; i < 6; i++) yield return null;
                                    yield return Shot("58m_rain_storm");
                                    CreatureView.TestRain = false;
                                    // and in falling snow, walking off through it: snow on them, footprints behind
                                    CreatureView.TestSnowfall = true; float keepSnow = world.snow; world.snow = 1f;
                                    Vector3 walkDir = mf2; walkDir.y = 0; walkDir.Normalize();
                                    // she walks a few metres: the game held still and her place moved a little each frame, so the
                                    // body walks after it at its own pace (CI frames can be many seconds long)
                                    Vec2 walkFrom = mother.pos;
                                    Vec2 wstep = new Vec2(-walkDir.x, -walkDir.z);
                                    int keepSp = g.speedIndex; g.speedIndex = 0;
                                    for (int i = 0; i < 14; i++)
                                    {
                                        mother.pos = walkFrom + wstep * Mathf.Min(8f, 0.6f * (i + 1));
                                        mother.action = new PersonAction { kind = ActionKind.Wander, target = walkFrom + wstep * 9f, arrived = false, workMinutes = 30 };
                                        yield return null;
                                        if (i % 4 == 1) log.AppendLine($"  walking: {g.Creatures.PersonClip(mother.id)}, prints {CreatureView.FootprintsMade}");
                                    }
                                    g.speedIndex = keepSp;
                                    // from behind where she set off, looking along her trail to her
                                    Vector3 mnow = WorldView.ToWorld(world, mother.pos), mfrom = WorldView.ToWorld(world, walkFrom);
                                    Vector3 trail = mnow - mfrom; trail.y = 0; if (trail.sqrMagnitude < 0.01f) trail = -walkDir; trail.Normalize();
                                    // low beside the start of the trail, looking down it to her: the prints in front, her at the end
                                    Vector3 tside = Vector3.Cross(Vector3.up, trail);
                                    Vector3 cpos = mfrom - trail * 1.8f + tside * 0.9f; cpos.y = world.HeightAt(new Vec2(cpos.x, cpos.z)) + 1.5f;
                                    cam.transform.position = cpos;
                                    Vector3 look = mfrom + trail * 3.5f; look.y = world.HeightAt(new Vec2(look.x, look.z)) + 0.2f;
                                    cam.transform.LookAt(look);
                                    float fovP = cam.fieldOfView; cam.fieldOfView = 50f;
                                    log.AppendLine($"walked {Vec2.Dist(walkFrom, mother.pos):0.0} m");
                                    for (int i = 0; i < 2; i++) yield return null;
                                    log.AppendLine($"footprints made {CreatureView.FootprintsMade}");
                                    yield return Shot("58n_snow_footprints");
                                    cam.fieldOfView = fovP;
                                    CreatureView.TestSnowfall = false; world.snow = keepSnow;
                                }
                                CreatureView.TestHandInHand = false;
                                mother.action = keepAct; tbaby.motherId = keepMom;
                            }
                            // children of four, six, eight and ten in a row: their own bodies, hair, a loincloth or a tunic
                            {
                                Vec2 row = mother.pos + new Vec2(-3.5f, 2.5f);
                                GrassField.Pave(row.x, row.y, 5f); g.WorldView.ClearArea(row, 5f);
                                var kids = new List<Person>();
                                (Sex s, float a, bool dressed)[] spec = { (Sex.Male, 4f, false), (Sex.Female, 6f, false), (Sex.Male, 8.5f, true), (Sex.Female, 10f, true) };
                                for (int kk = 0; kk < spec.Length; kk++)
                                {
                                    var ch = sim.SpawnForTest(spec[kk].s, spec[kk].a, mother.tribe);
                                    ch.pos = row + new Vec2((kk - 1.5f) * 0.9f, 0f);
                                    ch.wearsClothes = spec[kk].dressed;
                                    ch.action = new PersonAction { kind = ActionKind.Idle, target = ch.pos, arrived = true, workMinutes = 120 };
                                    kids.Add(ch);
                                }
                                g.Creatures.BeforeStep();
                                for (int i = 0; i < 12; i++) yield return null;
                                Place(cam, world, row + new Vec2(0f, -4.2f), 1.0f, row, 0.6f);
                                for (int i = 0; i < 3; i++) yield return null;
                                yield return Shot("58_children");
                                Place(cam, world, row + new Vec2(0f, 4.2f), 1.0f, row, 0.6f);      // and from the other side, the sun on them
                                for (int i = 0; i < 3; i++) yield return null;
                                yield return Shot("58e_children_front");
                                foreach (var (who, nm) in new[] { (kids[1], "58c_child_face"), (kids[3], "58d_girl_face") })
                                    if (g.Creatures.HeadOf(who.id, out var kh, out var kf2))
                                    {
                                        cam.transform.position = kh + kf2 * 0.75f + Vector3.Cross(Vector3.up, kf2) * 0.35f;
                                        cam.transform.LookAt(kh - Vector3.up * 0.08f);
                                        for (int i = 0; i < 2; i++) yield return null;
                                        yield return Shot(nm);
                                    }
                                // eyes straight on, very close
                                if (g.Creatures.HeadOf(kids[1].id, out var eh, out var ef))
                                {
                                    cam.transform.position = eh + ef * 0.4f;
                                    cam.transform.LookAt(eh);
                                    for (int i = 0; i < 2; i++) yield return null;
                                    yield return Shot("58h_eyes_front");
                                }
                                // from behind: the hair
                                if (g.Creatures.HeadOf(kids[3].id, out var bh, out var bf))
                                {
                                    cam.transform.position = bh - bf * 0.8f + Vector3.up * 0.1f;
                                    cam.transform.LookAt(bh - Vector3.up * 0.15f);
                                    for (int i = 0; i < 2; i++) yield return null;
                                    yield return Shot("58f_hair_back");
                                }
                                // the same children in a later age: dyed cloth, then trousers
                                var tribeK = sim.tribes[mother.tribe]; var keepEra = tribeK.era;
                                foreach (var ch in kids) { ch.wearsClothes = true; ch.clothesCloth = true; }
                                tribeK.era = (Era)7;
                                g.Creatures.BeforeStep();
                                for (int i = 0; i < 4; i++) yield return null;
                                Place(cam, world, row + new Vec2(0f, 4.2f), 1.0f, row, 0.6f);
                                for (int i = 0; i < 3; i++) yield return null;
                                yield return Shot("58g_modern_children");
                                tribeK.era = keepEra;
                                foreach (var ch in kids) { ch.clothesCloth = false; }
                                // winter: cloaks over the shoulders, cut to each child
                                CreatureView.TestCold = true;
                                g.Creatures.BeforeStep();
                                for (int i = 0; i < 3; i++) yield return null;
                                Place(cam, world, row + new Vec2(1.5f, 3.6f), 1.1f, row, 0.6f);
                                for (int i = 0; i < 3; i++) yield return null;
                                log.AppendLine($"cloak shoulders ratio {CreatureView.WrapShouldersNow:0.000}");
                                yield return Shot("58i_children_cloaks");
                                CreatureView.TestCold = false;
                                // children in the snow: a snowball fight, and the snowman by the camp
                                {
                                    float keepSnowK = world.snow; world.snow = 1f; CreatureView.TestSnowfall = true; CreatureView.TestCold = true; CreatureView.TestSnowPlay = true;
                                    int keepSpK = g.speedIndex; g.speedIndex = 0;
                                    for (int kk = 0; kk < kids.Count; kk++)
                                    {
                                        kids[kk].pos = row + new Vec2((kk % 2) * 3.2f - 1.6f, (kk / 2) * 2.6f - 1.3f);
                                        kids[kk].action = new PersonAction { kind = ActionKind.Wander, target = kids[kk].pos, arrived = true, workMinutes = 120, reason = kk % 2 == 0 ? "Snowball! Got you!" : "Watch out, " + kids[(kk + 1) % kids.Count].name + ", a snowball!" };
                                    }
                                    g.Creatures.BeforeStep();
                                    for (int i = 0; i < 10; i++) yield return null;
                                    Place(cam, world, row + new Vec2(2.6f, -2.8f), 1.2f, row, 0.7f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"snowballs thrown {CreatureView.SnowballsThrown}, snowmen {CreatureView.SnowmenBuilt}");
                                    yield return Shot("60d_snowball_fight");
                                    // a snowball caught in the air
                                    CreatureView.TestFreezeSnowballs = true;
                                    for (int i = 0; i < 8 && CreatureView.SnowballsInAir == 0; i++) yield return null;
                                    if (CreatureView.SnowballsInAir > 0)
                                    {
                                        Vector3 sb = CreatureView.FirstSnowball;
                                        cam.transform.position = sb + new Vector3(1.1f, 0.15f, -0.9f); cam.transform.LookAt(sb);
                                        for (int i = 0; i < 1; i++) yield return null;
                                        sb = CreatureView.FirstSnowball; cam.transform.LookAt(sb);
                                        yield return Shot("60d2_snowball_flying");
                                    }
                                    log.AppendLine($"snowballs in the air {CreatureView.SnowballsInAir}");
                                    CreatureView.TestFreezeSnowballs = false;
                                    Vec2 sm = sim.tribes[mother.tribe].home + new Vec2(9f, 6f);
                                    Place(cam, world, sm + new Vec2(2.2f, -2.4f), 1.2f, sm, 0.8f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    yield return Shot("60e_snowman");
                                    foreach (var ch in kids) ch.action = new PersonAction { kind = ActionKind.Idle, target = ch.pos, arrived = true, workMinutes = 120 };
                                    // sledging down the nearest slope, and icicles on the huts
                                    {
                                        Vec2 c0 = kids[0].pos, down = c0; float drop = 0f;
                                        for (int kd = 0; kd < 16; kd++)
                                        {
                                            var q = c0 + new Vec2(Mathf.Cos(kd * 0.3927f), Mathf.Sin(kd * 0.3927f)) * 18f;
                                            float dd = world.HeightAt(c0) - world.HeightAt(q);
                                            if (dd > drop && world.IsWalkable(q)) { drop = dd; down = q; }
                                        }
                                        kids[0].action = new PersonAction { kind = ActionKind.Wander, target = down, arrived = false, workMinutes = 60, reason = "Wheee! Down the hill!" };
                                        for (int i = 0; i < 8; i++) { kids[0].pos = c0 + (down - c0) * Mathf.Min(0.5f, 0.05f * (i + 1)); yield return null; }
                                        if (g.Creatures.HeadOf(kids[0].id, out var sh2, out var sf2))
                                        {
                                            Vector3 sd2 = Vector3.Cross(Vector3.up, sf2).normalized;
                                            Vector3 from = sh2 + sd2 * 2.6f + sf2 * 2.2f; from.y = Mathf.Max(from.y + 0.4f, world.HeightAt(new Vec2(from.x, from.z)) + 1.2f);
                                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(sh2 - Vector3.up * 0.4f - from));
                                            for (int i = 0; i < 1; i++) yield return null;
                                            log.AppendLine($"sledging: drop {drop:0.0} m, sledges {CreatureView.Sledders}");
                                            yield return Shot("60d3_sledging");
                                        }
                                        kids[0].action = new PersonAction { kind = ActionKind.Idle, target = kids[0].pos, arrived = true, workMinutes = 120 };
                                        {
                                            // beside the nearest hut with a pitched roof
                                            var ht = sim.tribes[kids[0].tribe].home;
                                            // a stone house with a pitched roof by the camp, for the eaves
                                            Vec2 sh = ht + new Vec2(-14f, 10f);
                                            for (int fk = 0; fk < 8 && !world.IsWalkable(sh); fk++) sh = ht + new Vec2(Mathf.Cos(fk + 0.5f) * 14f, Mathf.Sin(fk + 0.5f) * 14f);
                                            world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.StoneHouse, pos = sh, tribe = kids[0].tribe, capacity = 8, progress = 1f });
                                            g.WorldView.ForceSync();
                                            Vec2 hp = ht;
                                            if (g.WorldView.NearestRoofed(new Vector3(ht.x, 0f, ht.y), out var roofAt)) hp = new Vec2(roofAt.x, roofAt.z);
                                            Place(cam, world, hp + new Vec2(6f, -6f), 2.2f, hp, 1.5f);
                                        }
                                        WorldView.TestIcicles = true;
                                        for (int i = 0; i < 6; i++) yield return null;
                                        log.AppendLine($"icicles: near {WorldView.IcicleNear}, {WorldView.IcicleWhy}");
                                        if (WorldView.IcicleHouses > 0)
                                        {
                                            Vector3 ic = WorldView.FirstIcicles;
                                            Vector3 from = ic + new Vector3(3.2f, -0.6f, -3.6f); from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.5f);
                                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(ic + Vector3.up * 0.8f - from));
                                            for (int i = 0; i < 2; i++) yield return null;
                                            yield return Shot("60d4_icicles");
                                        }
                                        log.AppendLine($"icicles on {WorldView.IcicleHouses} buildings");
                                        WorldView.TestIcicles = false;
                                    }
                                    CreatureView.TestSnowPlay = false; CreatureView.TestSnowfall = false; CreatureView.TestCold = false; world.snow = keepSnowK; g.speedIndex = keepSpK;
                                }
                                // summer heat on a grown-up's face: flushed, shining with sweat, and fair skin sunburnt
                                {
                                    long keepMh = world.minute;
                                    world.minute = (world.minute / (World.MinutesPerDay * 360L)) * World.MinutesPerDay * 360L + 120L * World.MinutesPerDay + 13 * 60;
                                    CreatureView.TestHeat = true; CreatureView.TestSunburn = true;
                                    for (int i = 0; i < 4; i++) yield return null;
                                    if (g.Creatures.HeadOf(mother.id, out var hh, out var hf2))
                                    {
                                        cam.transform.position = hh + hf2 * 0.8f + Vector3.Cross(Vector3.up, hf2) * 0.3f;
                                        cam.transform.LookAt(hh - Vector3.up * 0.05f);
                                        for (int i = 0; i < 2; i++) yield return null;
                                        log.AppendLine($"heat look: {g.Creatures.SkinOf(mother.id)}");
                                        yield return Shot("60f_summer_heat_face");
                                    }
                                    CreatureView.TestHeat = false; CreatureView.TestSunburn = false; world.minute = keepMh;
                                }
                                // the children with the tame goats, then all looking up at geese going over
                                {
                                    long keepMg = world.minute;
                                    world.minute = (world.minute / (World.MinutesPerDay * (long)World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear + 200L * World.MinutesPerDay + 11 * 60;
                                    var goats = new List<Animal>();
                                    for (int gi = 0; gi < 2; gi++)
                                    {
                                        var goat = new Animal { id = world.NewId(), species = Species.Goat, pos = row + new Vec2(-1.2f + gi * 2.6f, 1.8f), herd = 870 + mother.tribe, ownerTribe = mother.tribe, ageDays = 900f };
                                        goat.target = goat.pos; world.animals.Add(goat); goats.Add(goat);
                                    }
                                    for (int kk = 0; kk < 2; kk++)
                                    {
                                        kids[kk].pos = goats[kk].pos + new Vec2(1.1f, -0.6f);
                                        kids[kk].action = new PersonAction { kind = ActionKind.Wander, target = kids[kk].pos, arrived = true, workMinutes = 120, reason = "Here, little goat, eat this!" };
                                    }
                                    int keepSpG = g.speedIndex; g.speedIndex = 0;
                                    g.Creatures.BeforeStep();
                                    for (int i = 0; i < 10; i++) yield return null;
                                    Place(cam, world, goats[0].pos + new Vec2(2.2f, -2.6f), 1.2f, goats[0].pos + new Vec2(0.6f, -0.3f), 0.6f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"feeding the goats: {CreatureView.FeedersNow}");
                                    yield return Shot("61a_feeding_goats");
                                    foreach (var ch in kids) ch.action = new PersonAction { kind = ActionKind.Idle, target = ch.pos, arrived = true, workMinutes = 120 };
                                    foreach (var gt in goats) world.animals.Remove(gt);
                                    // a rider: one of the grown-ups on a horse, walking out across the grass
                                    {
                                        CreatureView.TestRiding = true;
                                        // a grown-up with no baby in arms: a mother carrying hers walks
                                        var rider = sim.people.Find(q => q.alive && q.IsAdult && q.tribe == mother.tribe && q.id != mother.id && !q.onBoat && q.sex == Sex.Male) ?? mother;
                                        Vec2 r0 = rider.pos; Vec2 rdir = new Vec2(1f, 0.3f).Normalized;
                                        var keepActR = rider.action;
                                        for (int i = 0; i < 8; i++)
                                        {
                                            rider.pos = r0 + rdir * (0.9f * (i + 1));
                                            rider.action = new PersonAction { kind = ActionKind.Wander, target = r0 + rdir * 30f, arrived = false, workMinutes = 30 };
                                            yield return null;
                                        }
                                        if (g.Creatures.HeadOf(rider.id, out var rh, out var rf))
                                        {
                                            Vector3 rs = Vector3.Cross(Vector3.up, rf).normalized;
                                            Vector3 from = rh + rs * 4.5f + rf * 2.5f; from.y = world.HeightAt(new Vec2(from.x, from.z)) + 1.7f;
                                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(rh - Vector3.up * 0.9f - from));
                                            for (int i = 0; i < 2; i++) yield return null;
                                            log.AppendLine($"riders {CreatureView.RidersNow}, {g.Creatures.SteedInfo(rider.id)}");
                                            yield return Shot("61f_riding");
                                        }
                                        CreatureView.TestRiding = false; mother.action = keepActR; mother.pos = r0;
                                    }
                                    // geese going over: everyone looks up, the little ones point
                                    Place(cam, world, row + new Vec2(0f, -5f), 1.0f, row, 1.4f);
                                    Birds.TestSkeinOverhead = true;
                                    for (int i = 0; i < 4; i++) yield return null;
                                    log.AppendLine($"watching the geese: {CreatureView.Watchers}, pointing {CreatureView.Pointers}");
                                    yield return Shot("61b_watching_geese");
                                    Birds.TestSkeinOverhead = false; g.speedIndex = keepSpG; world.minute = keepMg;
                                }
                            }
                            // by the water: a deer drinking (rings on the water), a plover's nest with eggs, then chicks
                            {
                                Vec2 land = default, toW = default; bool shore = false;
                                // a real pond first (the nearest with an open bank), so the water is in the picture
                                {
                                    float best = float.MaxValue;
                                    foreach (var pd in world.ponds)
                                        for (int kq = 0; kq < 16; kq++)
                                        {
                                            var dir = new Vec2(Mathf.Cos(kq * Mathf.PI / 8f), Mathf.Sin(kq * Mathf.PI / 8f));
                                            // out from the middle to the first dry ground: the bank, wherever the water really ends
                                            float rr = 0.5f;
                                            while (rr < pd.radius * 2.5f + 6f && g.WorldView.FreshWaterAt(pd.center + dir * rr)) rr += 0.4f;
                                            if (rr < 1.5f || rr >= pd.radius * 2.5f + 6f) continue;
                                            var q = pd.center + dir * (rr + 0.7f);
                                            if (world.IsWaterAt(q) || !world.IsWalkable(q) || Vec2.Dist(q, cs) > best) continue;
                                            bool treeNear = false;
                                            foreach (var tn in world.nodes) if (tn.alive && tn.kind == NodeKind.Tree && Vec2.SqrDist(tn.pos, q) < 10f * 10f) { treeNear = true; break; }
                                            if (treeNear) continue;
                                            best = Vec2.Dist(q, cs); land = q; toW = dir * -1f; shore = true;
                                        }
                                    log.AppendLine($"ponds {world.ponds.Count}, open bank {shore}");
                                }
                                for (float r = 20f; r < 2000f && !shore; r += r < 600f ? 15f : 30f)      // else any fresh water (a river), out to 2 km
                                    for (int kq = 0; kq < 24 && !shore; kq++)
                                    {
                                        float a = kq * Mathf.PI / 12f;
                                        var q = cs + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                                        if (world.IsWaterAt(q) || !world.IsWalkable(q)) continue;
                                        bool treeNear = false;      // open shore: no tree between the camera and the deer
                                        foreach (var tn in world.nodes) if (tn.alive && tn.kind == NodeKind.Tree && Vec2.SqrDist(tn.pos, q) < 14f * 14f) { treeNear = true; break; }
                                        if (treeNear) continue;
                                        for (int j = 0; j < 8; j++)
                                        {
                                            var dj = new Vec2(Mathf.Cos(j * Mathf.PI / 4f), Mathf.Sin(j * Mathf.PI / 4f));
                                            if (g.WorldView.FreshWaterAt(q + dj * 1.6f) && !float.IsNaN(g.WorldView.WaterLevelAt(q + dj * 1.6f))) { land = q; toW = dj; shore = true; break; }      // a pond: deer drink fresh water
                                        }
                                    }
                                log.AppendLine($"shore for the water shots: {shore} at {land.x:0},{land.y:0}");
                                if (shore)
                                {
                                    Animal deer = null;
                                    foreach (var an in world.animals) if (an.alive && an.species == Species.Deer && an.ownerTribe < 0) { deer = an; break; }
                                    if (deer != null) { deer.pos = land; deer.target = land; deer.fleeUntil = 0; }
                                    GrassField.Pave(land.x, land.y, 3f); g.WorldView.ClearArea(land, 9f);      // the camera stands in the clearing too
                                    Vec2 wside = new Vec2(-toW.y, toW.x);
                                    // from over the water, looking back at the deer on the bank: the water in front, its head down to it
                                    // from the bank beside it and a little behind, looking down past its head onto the water
                                    g.WorldView.ClearArea(land + wside * 3f, 3f);
                                    Place(cam, world, land + wside * 4.5f - toW * 1.5f, 2.2f, land + toW * 1.0f, 0.2f);
                                    for (int i = 0; i < 16; i++) { if (deer != null) { deer.pos = land; deer.target = land; deer.fleeUntil = 0; g.Creatures.TestFace(deer.id, WorldView.ToWorld(world, land + toW * 3f)); } yield return null; }
                                    log.AppendLine($"deer clip {(deer != null ? g.Creatures.BeastClip(deer.id) : "none")}");
                                    log.AppendLine($"ripples made {CreatureView.RipplesMade}");
                                    yield return Shot("59_deer_drinking");
                                    // the pond itself: still water, lilies near the edge
                                    WorldView.TestLilies = true;
                                    for (int i = 0; i < 2; i++) yield return null;
                                    // from the bank behind the nearest lily patch, looking out over it
                                    {
                                        float bestL = float.MaxValue; Vec2 la = land + toW * 8f, lb = land - toW * 1.5f;
                                        foreach (var lp in g.WorldView.lilyPatches)
                                        {
                                            float dl = Vec2.SqrDist(lp.at, land);
                                            if (dl < bestL) { bestL = dl; la = lp.at; lb = lp.bank + lp.outward * 2.5f; }
                                        }
                                        log.AppendLine($"lily patches {g.WorldView.lilyPatches.Count}, nearest {Mathf.Sqrt(bestL):0} m");
                                        GrassField.Pave(lb.x, lb.y, 2.5f); g.WorldView.ClearArea(lb, 4f);
                                        Place(cam, world, lb, 2.4f, la, 0f);
                                    }
                                    for (int i = 0; i < 2; i++) yield return null;
                                    Birds.TestDragonflies = true;
                                    // ducks gathered out on the water in front, frogs on the pads
                                    PondLife.Test = true;
                                    {
                                        Vector3 fw = cam.transform.forward; fw.y = 0f; fw.Normalize();
                                        Vector3 tc = cam.transform.position + fw * 9f;
                                        float lv = g.WorldView.WaterLevelAt(new Vec2(tc.x, tc.z));
                                        PondLife.TestCentre = float.IsNaN(lv) ? Vector3.zero : new Vector3(tc.x, lv, tc.z);
                                    }
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"dragonflies {Birds.DragonfliesShown}, ducks {PondLife.DucksShown}, frogs {PondLife.FrogsShown}, rises {PondLife.Rises}");
                                    yield return Shot("59e_pond_still");
                                    // a frog on a lily pad, close
                                    Vector3 keepCamP = cam.transform.position; Quaternion keepCamR = cam.transform.rotation;
                                    if (PondLife.FrogsShown > 0)
                                    {
                                        Vector3 fr = PondLife.FirstFrog;
                                        Vector3 fromL = cam.transform.position - fr; fromL.y = 0f; fromL = fromL.normalized;
                                        cam.transform.position = fr + fromL * 1.1f + Vector3.up * 0.45f;
                                        cam.transform.LookAt(fr);
                                        float fovF = cam.fieldOfView; cam.fieldOfView = 35f;
                                        for (int i = 0; i < 2; i++) yield return null;
                                        yield return Shot("59h_frog_on_pad");
                                        cam.fieldOfView = fovF;
                                    }
                                    // a dragonfly, close
                                    if (Birds.DragonfliesShown > 0)
                                    {
                                        Vector3 df = Birds.FirstDragonfly;
                                        Vector3 dsd = cam.transform.right;
                                        cam.transform.position = df + dsd * 0.9f + Vector3.up * 0.25f;
                                        cam.transform.LookAt(df);
                                        float fovD = cam.fieldOfView; cam.fieldOfView = 35f;
                                        for (int i = 0; i < 2; i++) yield return null;
                                        yield return Shot("59i_dragonfly");
                                        cam.fieldOfView = fovD;
                                    }
                                    // the pond's heron, close
                                    if (PondLife.HeronsShown > 0)
                                    {
                                        Vector3 hp = PondLife.FirstHeron;
                                        Vector3 fromH = keepCamP - hp; fromH.y = 0f; fromH = fromH.normalized;
                                        cam.transform.position = hp + fromH * 4f + Vector3.up * 1.3f;
                                        cam.transform.LookAt(hp + Vector3.up * 0.6f);
                                        for (int i = 0; i < 2; i++) yield return null;
                                        yield return Shot("59j_heron");
                                    }
                                    // fireflies over the bank on a summer night
                                    {
                                        long keepM = world.minute;
                                        long y0 = (world.minute / (World.MinutesPerDay * World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear;
                                        world.minute = y0 + 130L * World.MinutesPerDay + 23 * 60;
                                        PondLife.TestFireflies = true;
                                        cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                        for (int i = 0; i < 4; i++) yield return null;
                                        log.AppendLine($"fireflies lit {PondLife.FirefliesLit}, moon {Shader.GetGlobalVector("_EvoMoonDir")}");
                                        yield return Shot("59k_fireflies_night");
                                        PondLife.TestFireflies = false;
                                        world.minute = keepM;
                                        for (int i = 0; i < 2; i++) yield return null;
                                    }
                                    // a river: the otter, the stones on its bed, maybe a fish in the air
                                    if (world.rivers.Count > 0)
                                    {
                                        float rb = float.MaxValue; int rr = 0, ri = 1;
                                        for (int r2 = 0; r2 < world.rivers.Count; r2++)
                                        {
                                            var rv2 = world.rivers[r2];
                                            for (int i2 = 2; i2 < rv2.path.Count - 2; i2++) { if (rv2.width[i2] < 3f) continue; float dd = Vec2.SqrDist(rv2.path[i2], cs); if (dd < rb) { rb = dd; rr = r2; ri = i2; } }
                                        }
                                        var rvx = world.rivers[rr];
                                        Vec2 rdir = (rvx.path[ri + 1] - rvx.path[ri - 1]).Normalized, rside = new Vec2(rdir.y, -rdir.x);
                                        Vec2 bank = rvx.path[ri] + rside * (rvx.width[ri] * 0.5f + 3f) - rdir * 4f;
                                        g.WorldView.ClearArea(bank, 3f); GrassField.Pave(bank.x, bank.y, 2f);
                                        cam.transform.position = new Vector3(bank.x, rvx.level[ri] + 2.2f, bank.y);
                                        cam.transform.LookAt(new Vector3(rvx.path[ri].x, rvx.level[ri], rvx.path[ri].y) + new Vector3(rdir.x, 0f, rdir.y) * 3f);
                                        for (int i = 0; i < 5; i++) yield return null;
                                        log.AppendLine($"river life: otters {PondLife.OttersShown}, herons {PondLife.HeronsShown}, leaps {PondLife.Leaps}");
                                        log.AppendLine($"river bank: grass under water skipped {(g.WorldView.UnderWater(rvx.path[ri].x, rvx.path[ri].y) ? "yes" : "no")}");
                                        yield return Shot("59l_river_life");
                                        if (PondLife.OttersShown > 0)
                                        {
                                            Vector3 op = PondLife.FirstOtter;
                                            Vector3 fromO = cam.transform.position - op; fromO.y = 0f; fromO = fromO.normalized;
                                            cam.transform.position = op + fromO * 3.2f + Vector3.up * 1.1f;
                                            cam.transform.LookAt(op);
                                            for (int i = 0; i < 2; i++) yield return null;
                                            yield return Shot("59m_otter");
                                        }
                                    }
                                    // the full moon's path on the pond
                                    {
                                        long keepM2 = world.minute;
                                        long mpd = World.MinutesPerDay;
                                        long dBase = world.minute / mpd + 120;
                                        long dMoon = dBase;
                                        for (long dd = dBase; dd < dBase + 40; dd++) { double ph = (dd % 29.53) / 29.53; if (System.Math.Abs(ph - 0.5) < 0.02) { dMoon = dd; break; } }
                                        world.minute = dMoon * mpd + 23 * 60;
                                        for (int i = 0; i < 3; i++) yield return null;
                                        Vector4 md = Shader.GetGlobalVector("_EvoMoonDir");
                                        Vector3 mxz = new Vector3(md.x, 0f, md.z); if (mxz.sqrMagnitude < 1e-4f) mxz = Vector3.forward; mxz.Normalize();
                                        // the pond nearest the camera spot: stand on its far side from the moon, looking across at the glint
                                        Vec2 pc0 = land; float pr0 = 8f; float pbest = float.MaxValue;
                                        foreach (var pd in world.ponds) { float dd2 = Vec2.SqrDist(pd.center, land); if (dd2 < pbest) { pbest = dd2; pc0 = pd.center; pr0 = pd.radius; } }
                                        float lvl0 = g.WorldView.WaterLevelAt(pc0);
                                        Vector3 pcw = new Vector3(pc0.x, float.IsNaN(lvl0) ? world.HeightAt(pc0) : lvl0, pc0.y);
                                        Vector3 camAt = pcw - mxz * pr0 * 0.95f + Vector3.up * 1.8f;
                                        cam.transform.position = camAt;
                                        cam.transform.rotation = Quaternion.LookRotation(new Vector3(md.x, -md.y, md.z).normalized * 0.7f + mxz * 0.3f);
                                        for (int i = 0; i < 2; i++) yield return null;
                                        log.AppendLine($"moon: dir {md}, phase day {dMoon % 29.53:0.0}");
                                        yield return Shot("59n_moon_on_water");
                                        world.minute = keepM2;
                                        for (int i = 0; i < 2; i++) yield return null;
                                    }
                                    // the forest floor through the seasons: mushrooms and blowing leaves in autumn, bluebells in spring
                                    {
                                        long keepM3 = world.minute;
                                        long yS = (world.minute / (World.MinutesPerDay * World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear;
                                        Vec2 wood = FindBiome(world, Biome.Forest, cs + new Vec2(40f, -30f));
                                        WorldView.TestForestFloor = true;
                                        foreach (var (dayN, name) in new[] { (225L, "59o_forest_autumn"), (60L, "59p_forest_spring") })
                                        {
                                            world.minute = yS + dayN * World.MinutesPerDay + 11 * 60;
                                            WorldView.TestBlowingLeaves = dayN == 225L;
                                            Place(cam, world, wood, 1.1f, wood + new Vec2(4f, 2.5f), 0f);
                                            for (int i = 0; i < 3; i++) yield return null;
                                            g.WorldView.TestRebuildGround();
                                            for (int i = 0; i < 3; i++) yield return null;
                                            yield return Shot(name);
                                        }
                                        log.AppendLine($"forest floor at {wood.x:0},{wood.y:0}, biome {world.BiomeAt(wood)}");
                                        // autumn leaves skittering along the ground, from low down
                                        {
                                            world.minute = yS + 225L * World.MinutesPerDay + 11 * 60;
                                            WorldView.TestBlowingLeaves = true;
                                            Place(cam, world, wood + new Vec2(-2f, -1f), 0.45f, wood + new Vec2(4f, 2f), 0.1f);
                                            for (int i = 0; i < 12; i++) yield return null;
                                            yield return Shot("59q_leaves_blowing");
                                            WorldView.TestBlowingLeaves = false;
                                        }
                                        // small life: a bee at the flowers, a hedgehog at dusk, a squirrel on a trunk
                                        SmallLife.Test = true;
                                        {
                                            Vec2 mead = FindBiome(world, Biome.Grassland, cs + new Vec2(-30f, 30f));
                                            world.minute = yS + 120L * World.MinutesPerDay + 13 * 60;
                                            Place(cam, world, mead, 1.4f, mead + new Vec2(3f, 0f), 0f);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (SmallLife.BeesShown > 0)
                                            {
                                                Vector3 bp = SmallLife.FirstBee;
                                                cam.transform.position = bp + new Vector3(0.45f, 0.35f, -0.4f); cam.transform.LookAt(bp);      // from above the grass tops, so no blade is in front
                                                float fovS = cam.fieldOfView; cam.fieldOfView = 18f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("59r_bee");
                                                cam.fieldOfView = fovS;
                                            }
                                            world.minute = yS + 150L * World.MinutesPerDay + 16 * 60 + 30;      // afternoon light (the test lets it out before dusk)
                                            Place(cam, world, mead, 1.2f, mead + new Vec2(3f, 0f), 0f);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (SmallLife.HogsShown > 0)
                                            {
                                                Vector3 hp2 = SmallLife.FirstHog;
                                                cam.transform.position = hp2 + new Vector3(0.55f, 0.75f, -0.5f); cam.transform.LookAt(hp2 + Vector3.up * 0.05f);      // from above the grass
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("59s_hedgehog");
                                            }
                                            world.minute = yS + 160L * World.MinutesPerDay + 10 * 60;
                                            Place(cam, world, wood, 1.6f, wood + new Vec2(4f, 0f), 1.5f);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (SmallLife.SquirrelsShown > 0)
                                            {
                                                Vector3 sq = SmallLife.FirstSquirrel;
                                                cam.transform.position = sq + new Vector3(1.1f, -0.25f, 0.15f); cam.transform.LookAt(sq);      // square on to the side of the trunk it clings to
                                                float fovQ = cam.fieldOfView; cam.fieldOfView = 32f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("59t_squirrel");
                                                cam.fieldOfView = fovQ;
                                            }
                                            // the squirrel down on the ground, dashing between trunks
                                            SmallLife.TestSquirrelGround = true;
                                            for (int i = 0; i < 3; i++) yield return null;
                                            if (SmallLife.SquirrelsShown > 0)
                                            {
                                                Vector3 sq2 = SmallLife.FirstSquirrel;
                                                cam.transform.position = sq2 + new Vector3(0.9f, 0.45f, -0.7f); cam.transform.LookAt(sq2 + Vector3.up * 0.06f);
                                                float fovQ2 = cam.fieldOfView; cam.fieldOfView = 30f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("59t2_squirrel_ground");
                                                cam.fieldOfView = fovQ2;
                                            }
                                            SmallLife.TestSquirrelGround = false;
                                            // the hedgehog close up, in daylight
                                            world.minute = yS + 150L * World.MinutesPerDay + 16 * 60 + 30;
                                            Place(cam, world, mead, 1.2f, mead + new Vec2(3f, 0f), 0f);
                                            for (int i = 0; i < 3; i++) yield return null;
                                            if (SmallLife.HogsShown > 0)
                                            {
                                                Vector3 hp3 = SmallLife.FirstHog;
                                                cam.transform.position = hp3 + new Vector3(0.3f, 0.6f, -0.25f); cam.transform.LookAt(hp3 + Vector3.up * 0.05f);
                                                float fovH = cam.fieldOfView; cam.fieldOfView = 24f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("59s2_hedgehog_close");
                                                cam.fieldOfView = fovH;
                                            }
                                            log.AppendLine($"small life: bees {SmallLife.BeesShown}, hedgehogs {SmallLife.HogsShown}, squirrels {SmallLife.SquirrelsShown}");
                                            // animals of the night: bats over the water at dusk, the badger, moths at a camp fire
                                            SmallLife.TestNight = true; SmallLife.TestHold = true;      // held still for the shots: bats fly 2 m in one CI frame
                                            world.minute = yS + 150L * World.MinutesPerDay + 17 * 60 + 45;      // the last light: sunset is at six
                                            cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (SmallLife.BatsShown > 0)
                                            {
                                                Vector3 bt = SmallLife.FirstBat;
                                                cam.transform.position = bt + new Vector3(1.8f, -1.1f, -1.3f); cam.transform.LookAt(bt);      // from below, against the evening sky
                                                float fovB = cam.fieldOfView; cam.fieldOfView = 30f;
                                                for (int i = 0; i < 1; i++) yield return null;
                                                bt = SmallLife.FirstBat; cam.transform.LookAt(bt);
                                                yield return Shot("60a_bats_dusk");
                                                cam.fieldOfView = fovB;
                                            }
                                            Place(cam, world, mead, 1.4f, mead + new Vec2(3f, 0f), 0f);
                                            for (int i = 0; i < 3; i++) yield return null;
                                            if (SmallLife.BadgersShown > 0)
                                            {
                                                Vector3 bd2 = SmallLife.FirstBadger;
                                                cam.transform.position = bd2 + new Vector3(1.0f, 1.3f, -0.9f); cam.transform.LookAt(bd2 + Vector3.up * 0.15f);      // from above the grass
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("60b_badger");
                                            }
                                            Fire campFire = null;
                                            foreach (var fz in world.fires) if (fz.alive && fz.kind == FireKind.Camp) { campFire = fz; break; }
                                            if (campFire != null)
                                            {
                                                world.minute = yS + 150L * World.MinutesPerDay + 22 * 60;
                                                Place(cam, world, campFire.pos + new Vec2(1.4f, -1.1f), 1.1f, campFire.pos, 0.7f);
                                                for (int i = 0; i < 4; i++) yield return null;
                                                if (SmallLife.MothsShown > 0) { cam.transform.position = SmallLife.FirstMoth + new Vector3(0.3f, 0.08f, -0.25f); cam.transform.LookAt(SmallLife.FirstMoth); cam.fieldOfView = 30f; for (int i = 0; i < 1; i++) yield return null; cam.transform.LookAt(SmallLife.FirstMoth); }
                                                yield return Shot("60c_moths_at_fire");
                                                cam.fieldOfView = 60f;
                                            }
                                            log.AppendLine($"night: bats {SmallLife.BatsShown}, badgers {SmallLife.BadgersShown}, moths {SmallLife.MothsShown}, camp fire {(campFire != null)}");
                                            SmallLife.TestNight = false; SmallLife.TestHold = false;
                                            // spring: blossom at the wood's edge, frog spawn in the pond
                                            WorldView.TestBlossom = true; WorldView.SnapWeather = true;
                                            world.minute = yS + 40L * World.MinutesPerDay + 12 * 60;
                                            Place(cam, world, mead, 1.7f, mead + new Vec2(14f, 6f), 3f);
                                            for (int i = 0; i < 6; i++) yield return null;
                                            yield return Shot("60g_blossom");
                                            Place(cam, world, wood + new Vec2(-8f, 12f), 1.7f, wood, 4f);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            yield return Shot("60g2_blossom_wood");
                                            WorldView.TestBlossom = false; WorldView.SnapWeather = false;
                                            PondLife.TestSpawn = true;
                                            cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                            for (int i = 0; i < 3; i++) yield return null;
                                            if (PondLife.SpawnShown > 0)
                                            {
                                                Vector3 fs = PondLife.FirstSpawn;
                                                cam.transform.position = fs + new Vector3(0.5f, 0.6f, -0.45f); cam.transform.LookAt(fs);
                                                float fovF = cam.fieldOfView; cam.fieldOfView = 35f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("60h_frog_spawn");
                                                cam.fieldOfView = fovF;
                                            }
                                            log.AppendLine($"frog spawn clumps {PondLife.SpawnShown}");
                                            PondLife.TestSpawn = false;
                                            // autumn: geese on the pond, a squirrel burying a nut, dewy webs in the morning sun
                                            world.minute = yS + 215L * World.MinutesPerDay + 8 * 60;
                                            PondLife.TestGeese = true;
                                            cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (PondLife.GeeseShown > 0)
                                            {
                                                Vector3 gz = PondLife.FirstGoose;
                                                cam.transform.position = gz + new Vector3(5f, 1.6f, -4f); cam.transform.LookAt(gz + Vector3.up * 0.3f);
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("61c_geese_on_pond");
                                            }
                                            log.AppendLine($"geese on the pond {PondLife.GeeseShown}");
                                            PondLife.TestGeese = false;
                                            SmallLife.Test = true; SmallLife.TestCache = true; SmallLife.TestSquirrelGround = true;
                                            Place(cam, world, wood, 1.6f, wood + new Vec2(4f, 0f), 1.5f);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            if (SmallLife.NutsCached > 0)
                                            {
                                                Vector3 sq3 = SmallLife.FirstSquirrel;
                                                GrassField.Pave(sq3.x, sq3.z, 2.5f); g.WorldView.ClearArea(new Vec2(sq3.x, sq3.z), 2.5f);
                                                for (int i = 0; i < 2; i++) yield return null;
                                                sq3 = SmallLife.FirstSquirrel;
                                                // stand on the open side, away from the squirrel's tree and its low branches
                                                Vector3 sqAway = sq3 - SmallLife.FirstSquirrelTree; sqAway.y = 0f;
                                                sqAway = sqAway.sqrMagnitude > 0.01f ? sqAway.normalized : Vector3.right;
                                                cam.transform.position = sq3 + sqAway * 0.85f + Vector3.up * 0.35f; cam.transform.LookAt(sq3 + Vector3.up * 0.05f);
                                                float fovN = cam.fieldOfView; cam.fieldOfView = 30f;
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("61d_squirrel_burying_nut");
                                                cam.fieldOfView = fovN;
                                            }
                                            log.AppendLine($"nuts cached {SmallLife.NutsCached}");
                                            SmallLife.TestCache = false; SmallLife.TestSquirrelGround = false; SmallLife.Test = false;
                                            SmallLife.TestWebs = true;
                                            GrassField.Pave(mead.x, mead.y, 6f); g.WorldView.ClearArea(mead, 6f);      // no grass blade between the camera and the web
                                            Place(cam, world, mead, 1.2f, mead + new Vec2(3f, 0f), 0.4f);
                                            for (int i = 0; i < 3; i++) yield return null;
                                            if (SmallLife.WebsShown > 0)
                                            {
                                                Vector3 wb = SmallLife.FirstWeb;
                                                cam.transform.position = wb + new Vector3(0.38f, 0.08f, -0.3f); cam.transform.LookAt(wb);
                                                for (int i = 0; i < 2; i++) yield return null;
                                                yield return Shot("61e_dewy_web");
                                            }
                                            log.AppendLine($"webs {SmallLife.WebsShown}");
                                            SmallLife.TestWebs = false;
                                        }
                                        SmallLife.Test = false;
                                        // weather on the land and water: morning mist on the pond, rain in the puddles and on the water, frozen puddles
                                        {
                                            world.minute = yS + 170L * World.MinutesPerDay + 7 * 60 + 30;
                                            PondLife.TestMist = true;
                                            cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                            for (int i = 0; i < 12; i++) yield return null;
                                            yield return Shot("59u_morning_mist");
                                            PondLife.TestMist = false;
                                            world.minute = yS + 150L * World.MinutesPerDay + 14 * 60;
                                            bool keepRain = world.raining; float keepWet = world.wet; WorldView.SnapWeather = true;
                                            world.raining = true; world.wet = 1f;
                                            PondLife.TestRainRings = true; WorldView.TestPuddleRain = true;
                                            Vec2 flat = FlatSpot(world, FindBiome(world, Biome.Grassland, cs + new Vec2(20f, -25f)));
                                            Vec2 pud = PuddleSpot(world, flat, out float pudM, out float pudNy);
                                            log.AppendLine($"puddle spot mask {pudM:0.00}, ground normal y {pudNy:0.000}");
                                            Place(cam, world, pud + new Vec2(-3.5f, -1.5f), 1.6f, pud, 0f);
                                            cam.transform.LookAt(new Vector3(pud.x, world.HeightAt(pud), pud.y));
                                            for (int i = 0; i < 6; i++) yield return null;
                                            yield return Shot("59v_rain_puddles");
                                            cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                            for (int i = 0; i < 4; i++) yield return null;
                                            log.AppendLine($"rain rings on water {PondLife.RainRings}, wet shown {Shader.GetGlobalFloat("_EvoWet"):0.00}");
                                            yield return Shot("59w_rain_on_pond");
                                            PondLife.TestRainRings = false; WorldView.TestPuddleRain = false;
                                            world.raining = false; world.wet = 1f;
                                            world.minute = yS + 300L * World.MinutesPerDay + 8 * 60;
                                            float keepSnowF = world.snow; world.snow = 0f;
                                            WorldView.TestFrost = true;
                                            Place(cam, world, pud + new Vec2(-3.5f, -1.5f), 1.6f, pud, 0f);
                                            cam.transform.LookAt(new Vector3(pud.x, world.HeightAt(pud), pud.y));
                                            for (int i = 0; i < 6; i++) yield return null;
                                            yield return Shot("59x_frozen_puddles");
                                            log.AppendLine($"frost shown {Shader.GetGlobalFloat("_EvoFrost"):0.00}, snow {Shader.GetGlobalFloat("_EvoSnow"):0.00}");
                                            WorldView.TestFrost = false; world.snow = keepSnowF; WorldView.SnapWeather = false;
                                            world.raining = keepRain; world.wet = keepWet;
                                        }
                                        WorldView.TestForestFloor = false; WorldView.TestBlowingLeaves = false;
                                        world.minute = keepM3;
                                        g.WorldView.TestRebuildGround();
                                        for (int i = 0; i < 2; i++) yield return null;
                                    }
                                    cam.transform.SetPositionAndRotation(keepCamP, keepCamR);
                                    PondLife.Test = false; PondLife.TestCentre = Vector3.zero;
                                    Birds.TestDragonflies = false;
                                    WorldView.TestLilies = false;
                                    // the same pond freezing over: plates of thin ice with dark water between, then a frozen sheet under snow
                                    {
                                        float keepIce = world.pondIce, keepSnowP = world.snow;
                                        world.pondIce = 0.55f; world.snow = 0f;
                                        for (int i = 0; i < 4; i++) yield return null;
                                        yield return Shot("59f_pond_ice_forming");
                                        world.pondIce = 1f; world.snow = 0.7f;
                                        for (int i = 0; i < 4; i++) yield return null;
                                        yield return Shot("59g_pond_frozen");
                                        world.pondIce = keepIce; world.snow = keepSnowP;
                                        for (int i = 0; i < 2; i++) yield return null;
                                    }
                                    if (deer != null) deer.pos = land + wside * 60f;
                                }
                                // a nest on grass (by the water if there is a shore, else near camp)
                                Vec2 nb = shore ? land : cs + new Vec2(25f, 25f);
                                Birds.TestNests = true; Birds.TestNestStage = 1;
                                Vector3 nestAt = default; bool nest = false;
                                var birdsT = g.WorldView.GetComponent<Birds>();
                                for (int pass = 0; pass < 2 && !nest && birdsT != null; pass++)
                                {
                                    if (pass == 1) nb = cs;      // nothing on grass by the water: near camp then
                                    for (int cx = Mathf.FloorToInt(nb.x / 10f) - 8; cx <= Mathf.FloorToInt(nb.x / 10f) + 8 && !nest; cx++)
                                        for (int cz = Mathf.FloorToInt(nb.y / 10f) - 8; cz <= Mathf.FloorToInt(nb.y / 10f) + 8 && !nest; cz++)
                                            if (birdsT.NestSpot(cx, cz, out nestAt)) nest = true;
                                }
                                log.AppendLine($"nest found {nest}");
                                if (nest)
                                {
                                    Vec2 n2 = new Vec2(nestAt.x, nestAt.z);
                                    g.WorldView.ClearArea(n2, 2.5f);       // no ferns between the camera and the nest
                                    // first the nest being built: a parent flying in with a twig
                                    Birds.TestNestStage = 0; Birds.TestTwigPhase = 1.6f;      // flying in with the twig      // on the last stretch in, the twig in its bill
                                    Place(cam, world, n2 + new Vec2(2.6f, -2.2f), 1.0f, n2, 0.5f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    if (Birds.TwigsCarried > 0)
                                    {
                                        Vector3 tb = Birds.FirstTwigBird;
                                        cam.transform.position = tb + new Vector3(0.9f, 0.1f, -0.7f); cam.transform.LookAt(tb);
                                        float fovT = cam.fieldOfView; cam.fieldOfView = 30f;
                                        for (int i = 0; i < 1; i++) yield return null;
                                        yield return Shot("60i2_bird_with_twig");
                                        cam.fieldOfView = fovT;
                                    }
                                    log.AppendLine($"nest building: twigs carried {Birds.TwigsCarried}");
                                    yield return Shot("60i_nest_building");
                                    Birds.TestTwigPhase = -1f;
                                    Birds.TestNestStage = 1;
                                    Place(cam, world, n2 + new Vec2(0.7f, -0.4f), 1.3f, n2, 0.02f);      // close and from above, over the grass
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"nests shown {Birds.NestsShown}");
                                    yield return Shot("59b_nest_eggs");
                                    Birds.TestNestStage = 2;
                                    Place(cam, world, n2 + new Vec2(0.9f, -0.5f), 1.4f, n2, 0.02f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"chicks shown {Birds.ChicksShown}");
                                    yield return Shot("59c_nest_chicks");
                                }
                                Birds.TestNests = false;
                            }
                            // butchering a deer at the kill
                            var kill = world.AddNode(NodeKind.Carcass, Item.RawMeat, cs + new Vec2(7f, -3f), 20, 0, Item.Hide, 1);
                            kill.expiresDay = world.Day + 4;
                            cook.pos = kill.pos + new Vec2(0.8f, 0.3f);
                            cook.action = new PersonAction { kind = ActionKind.Forage, target = kill.pos, node = kill, arrived = true, workMinutes = 60f };
                            g.Creatures.BeforeStep(); g.WorldView.ForceNodes();
                            for (int i = 0; i < 10; i++) yield return null;
                            Place(cam, world, kill.pos + new Vec2(2.2f, -2f), 1.2f, kill.pos, 0.3f);
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("54_butchering");
                            // a deer brought down: it lies where it fell and is the carcass (no second, made-up one)
                            Animal prey = null;
                            foreach (var an in world.animals) if (an.alive && an.species == Species.Deer && an.ownerTribe < 0) { prey = an; break; }
                            if (prey != null)
                            {
                                Vec2 kp = cs + new Vec2(-6f, -4f);
                                prey.pos = kp; prey.target = kp;
                                g.Creatures.BeforeStep();
                                Place(cam, world, kp + new Vec2(3f, -2.5f), 1.4f, kp, 0.3f);
                                for (int i = 0; i < 4; i++) yield return null;
                                prey.alive = false;
                                var meat = world.AddNode(NodeKind.Carcass, Item.RawMeat, kp, 22, 0, Item.Hide, 1);
                                meat.expiresDay = world.Day + 4;
                                for (int i = 0; i < 6; i++) yield return null;
                                g.WorldView.ForceNodes();
                                for (int i = 0; i < 2; i++) yield return null;
                                log.AppendLine($"kill: dead bodies drawn {CreatureView.DeadBodies.Count}");
                                yield return Shot("54b_deer_kill");
                            }
                            // resting herd at midday in summer: grazers lie down
                            {
                                long keep3 = world.minute;
                                long ys = (world.minute / (World.MinutesPerDay * World.DaysPerYear)) * World.MinutesPerDay * World.DaysPerYear;
                                world.minute = ys + 140L * World.MinutesPerDay + 13 * 60;       // summer midday
                                Vec2 herdAt = FlatSpot(world, FindBiome(world, Biome.Grassland, cs + new Vec2(60f, -40f)));
                                GrassField.Pave(herdAt.x, herdAt.y, 10f); g.WorldView.ClearArea(herdAt, 10f);
                                int placed = 0;
                                foreach (var an in world.animals)
                                {
                                    if (!an.alive || (an.species != Species.Deer && an.species != Species.Aurochs && an.species != Species.Goat && an.species != Species.Alpaca)) continue;
                                    an.pos = herdAt + new Vec2((placed % 3) * 0.9f, (placed / 3) * 0.9f);       // packed close: they must spread out, not stand inside each other
                                    an.target = an.pos;
                                    if (++placed >= 6) break;
                                }
                                foreach (var pp in sim.people) if (pp.alive && Vec2.Dist(pp.pos, herdAt) < 35f) pp.pos = pp.pos + (pp.pos - herdAt).Normalized * 40f;
                                g.Creatures.BeforeStep();
                                Place(cam, world, herdAt + new Vec2(7f, -6f), 2.0f, herdAt + new Vec2(1f, 1f), 0.4f);
                                for (int i = 0; i < 10; i++) yield return null;
                                log.AppendLine($"herd at rest: {placed} animals; " + g.Creatures.ClipAudit(cam.transform.position, 25f));
                                yield return Shot("56_herd_resting");
                                // spring: a young one feeding from its mother
                                {
                                    Animal mom = null, calf = null;
                                    foreach (var an in world.animals)
                                    {
                                        if (!an.alive || Vec2.Dist(an.pos, herdAt) > 6f) continue;
                                        if (mom == null) { mom = an; continue; }
                                        if (an.species == mom.species) { calf = an; break; }
                                    }
                                    if (mom != null && calf != null)
                                    {
                                        world.minute = ys + 40L * World.MinutesPerDay + 9 * 60;
                                        float keepAge = calf.ageDays, keepMomAge = mom.ageDays; calf.ageDays = 40f; mom.ageDays = Mathf.Max(mom.ageDays, 900f);
                                        calf.followCache = mom; calf.followMinute = world.minute; calf.pos = mom.pos + new Vec2(1f, 0.5f); calf.target = calf.pos;
                                        CreatureView.TestSuckle = true;
                                        for (int i = 0; i < 10; i++) yield return null;
                                        Vector3 sk = CreatureView.FirstSuckle;
                                        if (sk == Vector3.zero) sk = WorldView.ToWorld(world, mom.pos);
                                        cam.transform.position = sk + new Vector3(2.4f, 0.9f, -1.6f); cam.transform.LookAt(sk + Vector3.up * 0.5f);
                                        for (int i = 0; i < 2; i++) yield return null;
                                        log.AppendLine($"suckling {CreatureView.Suckling_Shown} ({mom.species})");
                                        yield return Shot("60j_young_feeding");
                                        CreatureView.TestSuckle = false; calf.ageDays = keepAge; mom.ageDays = keepMomAge;
                                    }
                                }
                                // the same herd in a winter storm: snow settling on their backs, breath smoking, rumps to the wind
                                {
                                    world.minute = ys + 300L * World.MinutesPerDay + 11 * 60;      // midwinter morning
                                    float keepSnowH = world.snow; world.snow = 1f;
                                    CreatureView.TestSnowfall = true; CreatureView.TestStormBeasts = true;
                                    // they walk a few metres through the snow first (tracks behind them), then stand
                                    var herdNow = new List<Animal>();
                                    foreach (var an in world.animals) if (an.alive && Vec2.Dist(an.pos, herdAt) < 8f) herdNow.Add(an);
                                    for (int i = 0; i < 8; i++)
                                    {
                                        foreach (var an in herdNow) { an.pos = an.pos + new Vec2(-0.5f, 0.35f); an.target = an.pos; }
                                        yield return null;
                                    }
                                    for (int i = 0; i < 6; i++) yield return null;
                                    log.AppendLine($"animal tracks made {CreatureView.TracksMade - CreatureView.FootprintsMade}");
                                    Place(cam, world, herdAt + new Vec2(5.5f, -4.5f), 1.8f, herdAt + new Vec2(1f, 1f), 0.7f);
                                    for (int i = 0; i < 3; i++) yield return null;
                                    log.AppendLine($"herd in snow: snowy beasts {CreatureView.BeastsSnowy}, breaths {CreatureView.BeastBreaths}");
                                    yield return Shot("56b_herd_snow");
                                    // grazing through the snow: pawing it away, dark craters of grass left behind
                                    {
                                        CreatureView.TestDig = true; bool keepStorm = CreatureView.TestStormBeasts; CreatureView.TestStormBeasts = false; CreatureView.TestSnowfall = false;
                                        for (int i = 0; i < 24 && CreatureView.DigsMade == 0; i++) yield return null;
                                        if (CreatureView.DigsMade > 0)
                                        {
                                            Vector3 dg = CreatureView.FirstDig;
                                            Vector3 from = dg + new Vector3(2.4f, 0f, -2.2f); from.y = world.HeightAt(new Vec2(from.x, from.z)) + 1.5f;
                                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dg + Vector3.up * 0.3f - from));
                                            for (int i = 0; i < 1; i++) yield return null;
                                            yield return Shot("56f_grazing_in_snow");
                                        }
                                        log.AppendLine($"grazing holes dug {CreatureView.DigsMade}");
                                        CreatureView.TestDig = false; CreatureView.TestStormBeasts = keepStorm; CreatureView.TestSnowfall = true;
                                    }
                                    // close on one of them: breath smoking from the muzzle, snow on its back
                                    {
                                        Animal near1 = null; float nb1 = float.MaxValue;
                                        foreach (var an in world.animals) if (an.alive && an.species != Species.Wolf && Vec2.Dist(an.pos, herdAt) < 8f) { float dd = Vec2.Dist(an.pos, herdAt); if (dd < nb1) { nb1 = dd; near1 = an; } }
                                        if (near1 != null && g.Creatures.BeastHead(near1.id, out var bh, out var bf))
                                        {
                                            CreatureView.TestBreath = true;
                                            Vector3 bside = Vector3.Cross(Vector3.up, bf);
                                            cam.transform.position = bh + bf * 1.3f + bside * 0.9f - Vector3.up * 0.25f;
                                            cam.transform.LookAt(bh + bf * 0.35f);
                                            float fovB = cam.fieldOfView; cam.fieldOfView = 40f;
                                            for (int i = 0; i < 3; i++) yield return null;
                                            log.AppendLine($"breath close-up: breaths {CreatureView.BeastBreaths}");
                                            yield return Shot("56c_breath_close");
                                            cam.fieldOfView = fovB; CreatureView.TestBreath = false;
                                        }
                                    }
                                    // a fox mousing: mid-leap, nose down at the snow
                                    {
                                        Animal fox = null;
                                        foreach (var an in world.animals) if (an.alive && an.species == Species.Fox) { fox = an; break; }
                                        if (fox != null)
                                        {
                                            Vec2 foxAt = herdAt + new Vec2(-16f, 12f);
                                            foreach (var an in herdNow) an.pos = an.pos + new Vec2(12f, -12f);      // the herd out of the way
                                            fox.pos = foxAt; fox.target = foxAt; fox.fleeUntil = 0;
                                            CreatureView.TestFoxPounce = true;
                                            g.Creatures.BeforeStep();
                                            for (int i = 0; i < 4; i++) yield return null;
                                            Place(cam, world, foxAt + new Vec2(3.4f, -2.4f), 0.9f, foxAt, 0.6f);
                                            for (int i = 0; i < 3; i++) { fox.pos = foxAt; fox.target = foxAt; yield return null; }
                                            log.AppendLine($"fox pounces {CreatureView.FoxPounces}");
                                            yield return Shot("56d_fox_mousing");
                                            CreatureView.TestFoxPounce = false;
                                        }
                                    }
                                    // robins and tits round the camp in the snow
                                    {
                                        Birds.TestWinterBirds = true;
                                        Vec2 campAt = sim.tribes[0].home;
                                        Place(cam, world, campAt + new Vec2(4f, -4f), 1.6f, campAt + new Vec2(0f, 0f), 0f);
                                        for (int i = 0; i < 4; i++) yield return null;
                                        if (Birds.HoppersShown > 0)
                                        {
                                            Vector3 hb = Birds.FirstHopper;
                                            cam.transform.position = hb + new Vector3(1.2f, 0.45f, -1.0f);
                                            cam.transform.LookAt(hb + Vector3.up * 0.05f);
                                            float fovH = cam.fieldOfView; cam.fieldOfView = 40f;
                                            for (int i = 0; i < 2; i++) yield return null;
                                            log.AppendLine($"winter birds {Birds.HoppersShown}");
                                            yield return Shot("56e_winter_birds");
                                            cam.fieldOfView = fovH;
                                        }
                                        else log.AppendLine("winter birds: none");
                                        Birds.TestWinterBirds = false;
                                    }
                                    CreatureView.TestSnowfall = false; CreatureView.TestStormBeasts = false; world.snow = keepSnowH;
                                }
                                world.minute = keep3;
                            }
                            // wolves' eyes in the dark beyond the fire
                            Animal wolf = null;
                            foreach (var an in world.animals) if (an.alive && an.species == Species.Wolf) { wolf = an; break; }
                            if (wolf != null)
                            {
                                world.minute = (world.minute / World.MinutesPerDay) * World.MinutesPerDay + 23 * 60;
                                Vec2 wp2 = FlatSpot(world, FindBiome(world, Biome.Grassland, cs + new Vec2(-50f, 40f)));
                                GrassField.Pave(wp2.x, wp2.y, 4f); g.WorldView.ClearArea(wp2, 4f);
                                wolf.pos = wp2 + new Vec2(-1.5f, 1.2f); wolf.target = wp2;      // a step towards the watcher, so it faces this way
                                Vec2 camAt = wp2 + new Vec2(4.5f, -3.5f);
                                foreach (var an in world.animals) if (an != wolf && an.alive && Vec2.Dist(an.pos, wp2) < 30f) an.pos = an.pos + (an.pos - wp2).Normalized * 40f;
                                g.Creatures.BeforeStep();
                                for (int i = 0; i < 4; i++) yield return null;
                                Place(cam, world, camAt, 0.9f, wp2, 0.55f);
                                g.Creatures.TestFace(wolf.id, cam.transform.position);
                                for (int i = 0; i < 3; i++) yield return null;
                                CreatureView.EyesShown = 0; yield return null;
                                log.AppendLine($"wolf {wolf.id} at {Vec2.Dist(wp2, camAt):0} m from the camera, dark {world.IsDark}, eyes drawn {CreatureView.EyesShown} at {CreatureView.EyeAt}, wolf body at {WorldView.ToWorld(world, wp2)}");
                                yield return Shot("55_wolf_eyes");
                            }
                            else log.AppendLine("no wolf for the night shot");
                            world.minute = keep2;
                            testFire.alive = false;
                            foreach (var c3 in crafters) c3.action = new PersonAction { kind = ActionKind.Idle, target = c3.pos, workMinutes = 1 };
                            {
                                // the band going about its day, the simulation running: count bodies passing into things
                                Vec2 bandAt = sim.TribeOf(cook).home;
                                Place(cam, world, bandAt + new Vec2(14f, -12f), 10f, bandAt, 0f);
                                int keepSpeed = g.speedIndex; g.speedIndex = 2;
                                for (int round = 0; round < 4; round++)
                                {
                                    for (int i = 0; i < 6; i++) yield return null;
                                    log.AppendLine($"audit {round}: " + g.Creatures.ClipAudit(cam.transform.position, 60f));
                                }
                                g.speedIndex = keepSpeed;
                            }
                            foreach (var c3 in crafters) c3.action = new PersonAction { kind = ActionKind.Idle, target = c3.pos, workMinutes = 30 };
                        }
                    }
                    world.minute = keep;
                    for (int i = 0; i < 2; i++) yield return null;
                }
                EndSkip(cam);
                if (focus)
                {
                    log.AppendLine("focus run: the later shots are left out");
                    Report(g);
                    File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                    Application.Quit(0);
                    yield break;
                }
                // the same river in flood
                world.flood = 1f;
                g.WorldView.SnapFlood();
                Place(cam, world, rp + side * (rv.width[mid] * 0.5f + 45f), 16f, rp, 0f);
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"flood depth beside the river {world.FloodDepthAt(rp + side * (rv.width[mid] * 0.5f + 4f)):0.00}");
                yield return Shot("06c_flood");
                world.flood = 0f;
                g.WorldView.SnapFlood();
            }
            else log.AppendLine("no rivers");
            EndSkip(cam);
            // a rockfall rolling down a steep slope near home
            {
                var rf = g.Sim.Rockfalls(true);
                if (rf != null)
                {
                    Vec2 a = rf.path[0], e = rf.path[rf.path.Count - 1];
                    Vec2 mid = rf.path[rf.path.Count / 2];
                    Vec2 side = new Vec2(e.y - a.y, a.x - e.x).Normalized;
                    Place(cam, world, mid + side * 25f + (e - a).Normalized * 10f, 4f, mid, 3f);
                    yield return null;          // the view picks the new rockfall up
                    g.WorldView.AdvanceRockfalls(3f);
                    if (g.WorldView.LastRock(out var rock))
                    {
                        Vec2 rk = new Vec2(rock.x, rock.z);
                        Place(cam, world, rk + side * 9f, 2.5f, rk, 0.4f);
                        log.AppendLine($"rolling stone at {rock}, ground {world.HeightAt(rk):0.0}");
                    }
                    yield return null;
                    log.AppendLine($"rockfall {rf.path.Count} steps from {a} to {e}, drop {world.HeightAt(a) - world.HeightAt(e):0.0} m");
                    yield return Shot("06d_rockfall");
                }
                else log.AppendLine("no steep slope for a rockfall");
            }
            // 7: aerial
            Place(cam, world, home + new Vec2(-250, -250), 180f, home, 0f);
            yield return Shot("07_aerial");
            // 8: with the interface and a selected person
            g.UI.SetHidden(false);
            g.Creatures.BeforeStep();
            if (p != null) { g.Selected = p; Place(cam, world, new Vec2(p.pos.x + 5, p.pos.y + 5), 2.5f, p.pos, 1f); }
            yield return Shot("08_ui");
            // 12: a storm: soaked ground, puddles, slanting rain, plants bent by the wind
            g.UI.SetHidden(true);
            world.raining = true; world.storm = true; world.rainHours = 20; world.wet = 1f; world.wind = 1f;
            Vec2 gl = FindBiome(world, Biome.Grassland, home);
            Place(cam, world, gl, 2.5f, gl + new Vec2(30, 10), 0f);
            for (int i = 0; i < 4; i++) yield return null;      // let the shader values catch up
            yield return Shot("12_storm");
            // 12b: the bolt itself
            {
                SkyExtras.AimAhead = true;
                Place(cam, world, gl, 4f, gl + new Vec2(300, 100), 110f);
                yield return null;
                WorldView.Lightning();
                yield return null;
                yield return Shot("12b_lightning");
                SkyExtras.AimAhead = false;
            }
            log.AppendLine(g.WorldView.DebugInfo().Split('\n')[1]);
            world.raining = false; world.storm = false; world.wet = 0f; world.wind = 0.2f;
            // 13: forest after a wildfire (fresh scar with a fire still burning at its edge)
            Vec2 fo = FindBiome(world, Biome.Forest, home + new Vec2(300, 300));
            world.scars.Add(new Scar { pos = fo, radius = 45f, day = world.Day - 20 });
            world.StartFire(FireKind.Wild, fo + new Vec2(40, 0), 600f, -1);
            Place(cam, world, fo + new Vec2(-70, -55), 22f, fo, 0f);
            for (int i = 0; i < 4; i++) yield return null;
            yield return Shot("13_wildfire_scar");
            log.AppendLine(g.WorldView.DebugInfo().Split('\n')[1]);
            world.scars.Clear();

            // 10: the camp at night, people asleep around the fire (checks lying bodies and the fire on a slope)
            g.UI.SetHidden(true);
            var tribe = sim.tribes[0];
            long limit = world.minute + 150L * World.MinutesPerDay;
            while ((!tribe.HasFire || world.HourOfDay < 22.5f) && world.minute < limit) { g.Creatures.BeforeStep(); sim.Step(); }
            g.Creatures.BeforeStep();
            if (tribe.HasFire)
            {
                Vec2 fp = tribe.fire.pos;
                Place(cam, world, fp - world.caveDir * 9f + new Vec2(world.caveDir.y, -world.caveDir.x) * 2f, 3.2f, fp, 0.3f);
                for (int i = 0; i < 4; i++) yield return null;
                yield return Shot("10_camp_night");
            }
            else log.AppendLine("no fire after 150 days");
            // 11: a baby with its mother
            Person baby = null;
            limit = world.minute + 5L * 360 * World.MinutesPerDay;
            while (world.minute < limit && sim.Population > 0)
            {
                g.Creatures.BeforeStep(); sim.Step();
                if (world.minute % 600 == 0)
                {
                    baby = null;
                    foreach (var o in sim.people) if (o.alive && o.Stage == LifeStage.Baby && o.AgeYears > 0.3f && sim.Get(o.motherId) is Person m && m.alive && !sim.IsAsleep(m)) { baby = o; break; }
                    if (baby != null && world.HourOfDay > 10 && world.HourOfDay < 15) break;
                }
            }
            if (baby != null)
            {
                var mom = sim.Get(baby.motherId);
                g.Creatures.BeforeStep();
                for (int i = 0; i < 3; i++) yield return null;
                // stand on the downhill side so the hillside does not block the view
                Vec2 best = mom.pos + new Vec2(2.6f, 0); float low = float.MaxValue;
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var c = mom.pos + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * 2.6f; float h = world.HeightAt(c); if (h < low) { low = h; best = c; } }
                Place(cam, world, best, 1.4f + (world.HeightAt(mom.pos) - low) * 0.6f, mom.pos, 1.0f);
                for (int i = 0; i < 3; i++) yield return null;
                yield return Shot("11_baby");
                log.AppendLine($"baby {baby.name} age {baby.AgeYears:0.00}, mother {mom.name} action {mom.action.kind}");
            }
            else log.AppendLine("no baby within 5 years");
            log.AppendLine("chronicle: " + sim.chronicle.entries.Count + " entries");

            // 14: a grown village: fields with fences, a pen, racks, jars, carts, a well, boats and a mill
            {
                var t0 = sim.tribes[0];
                Person elder = null;
                foreach (var o in sim.people) if (o.alive && o.tribe == t0.id && o.IsAdult) { elder = o; break; }
                if (elder != null)
                {
                    foreach (var idea in new[] { Idea.Pottery, Idea.Drying, Idea.Fishing, Idea.Clothing, Idea.Herding, Idea.Boats, Idea.Wheel, Idea.Masonry, Idea.Sail, Idea.Watermill, Idea.Plough, Idea.Planting, Idea.SteamPower, Idea.Electricity })
                        elder.skills[idea] = 0.5f;
                    for (int i = 0; i < 2; i++)
                    {
                        Vec2 fp2 = t0.home + new Vec2(-30f - i * 15f, 18f);
                        if (world.IsWalkable(fp2)) { var fld = world.AddNode(NodeKind.Field, Item.WildGrain, fp2, 30, 0); fld.amount = 20; fld.plantedByTribe = t0.id; }
                    }
                    int tamed = 0;
                    foreach (var a in world.animals) if (a.alive && a.ownerTribe < 0 && (a.species == Species.Horse || a.species == Species.Aurochs) && tamed < 3) { a.ownerTribe = t0.id; a.pos = t0.home + new Vec2(40, 25); tamed++; }
                    g.WorldView.RefreshVillage();
                    g.Creatures.BeforeStep();
                    for (int i = 0; i < 3; i++) yield return null;
                    world.raining = false; world.storm = false; world.wet = 0f;
                    Vec2 fieldAt = t0.home + new Vec2(-30f, 18f);
                    Place(cam, world, fieldAt + new Vec2(-12f, -14f), 13f, fieldAt, 0f);
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot("14_village");
                    // the village at work: boats out fishing under sail, the smith at his anvil
                    {
                        FishingBoat.TestOut = true; SmithWork.TestWork = true;
                        // a finished forge by the village, if it has none yet
                        if (!world.structures.Exists(st => st.tribe == t0.id && st.kind == StructureKind.Forge))
                        {
                            Vec2 fpos = t0.home + new Vec2(16f, -12f);
                            for (int fk = 0; fk < 8 && !world.IsWalkable(fpos); fk++) fpos = t0.home + new Vec2(Mathf.Cos(fk) * 16f, Mathf.Sin(fk) * 16f);
                            world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Forge, pos = fpos, tribe = t0.id, capacity = 0, progress = 1f });
                            g.WorldView.ForceSync();
                            Place(cam, world, fpos + new Vec2(8f, 8f), 3f, fpos, 1f);
                        }
                        for (int i = 0; i < 6; i++) yield return null;
                        log.AppendLine($"village work: boats out {FishingBoat.Out}, smiths {SmithWork.Working}");
                        if (FishingBoat.FirstOut != null)
                        {
                            var bt = FishingBoat.FirstOut;
                            Vector3 from = bt.position + bt.right * 11f + bt.forward * 7f + Vector3.up * 2.2f;
                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(bt.position + Vector3.up * 1.8f - from));
                            for (int i = 0; i < 1; i++) yield return null;
                            yield return Shot("14b_boat_fishing");
                        }
                        if (SmithWork.FirstSmith != Vector3.zero)
                        {
                            var sm = SmithWork.FirstSmith;
                            // the smith himself, from under the eaves at head height
                            Vector3 from = sm + new Vector3(3.0f, 1.5f, 2.6f);
                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(sm + new Vector3(0f, 1.0f, 0f) - from));
                            for (int i = 0; i < 1; i++) yield return null;
                            yield return Shot("14c_smith");
                        }
                        if (VillageView.MillAt != null)
                        {
                            var mt = VillageView.MillAt;
                            Vector3 from = mt.position - mt.right * 7f + mt.forward * 6f + Vector3.up * 2.5f;
                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(mt.position + mt.right * 1.5f + Vector3.up * 1.2f - from));
                            for (int i = 0; i < 4; i++) yield return null;
                            yield return Shot("14d_water_mill");
                            // round by the mill door, where the miller carries the sacks out
                            Vector3 door = mt.position - mt.right * 3.2f - mt.forward * 3.5f;
                            Vector3 from2 = door - mt.right * 7f - mt.forward * 7f + Vector3.up * 2.2f;
                            cam.transform.SetPositionAndRotation(from2, Quaternion.LookRotation(door + Vector3.up * 1f - from2));
                            for (int i = 0; i < 4; i++) yield return null;
                            log.AppendLine($"miller working {(MillerWork.Working > 0 && Time.frameCount - MillerWork.Working < 3)}");
                            yield return Shot("14e_miller");
                        }
                        else log.AppendLine("no water mill (no river near)");
                        FishingBoat.TestOut = false; SmithWork.TestWork = false;
                    }
                    // 16: the steam age: the locomotive on its line
                    var loco = GameObject.Find("Locomotive");
                    if (loco != null)
                    {
                        Vector3 lp = loco.transform.position;
                        Vector3 from = lp + loco.transform.right * 11f + Vector3.up * 3f - loco.transform.forward * 4f;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lp + Vector3.up * 1.2f - from));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("16_steam");
                    }
                    else log.AppendLine("no locomotive (no shore within reach?)");
                    // 17: ruins of a band that died out
                    var dead = new Tribe { id = sim.tribes.Count, name = "The Old Ones", home = FlatSpot(world, FindBiome(world, Biome.Grassland, t0.home + new Vec2(70f, -50f))), extinct = true };
                    sim.tribes.Add(dead);
                    Vec2 rp2 = dead.home;
                    if (world.IsWalkable(rp2))
                    {
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Hut, pos = rp2, tribe = dead.id, progress = 1f, condition = 0.5f });
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.StoneHouse, pos = rp2 + new Vec2(9f, 4f), tribe = dead.id, progress = 1f, condition = 0.5f });
                        g.WorldView.ForceSync();
                        for (int i = 0; i < 3; i++) yield return null;
                        Vec2 low = rp2 + new Vec2(-12f, -10f); float lowH = float.MaxValue;
                        for (int k2 = 0; k2 < 12; k2++)
                        {
                            Vec2 q2 = rp2 + new Vec2(4f, 2f) + new Vec2(Mathf.Cos(k2 * 0.5236f), Mathf.Sin(k2 * 0.5236f)) * 11f;
                            float hq = world.HeightAt(q2);
                            if (world.IsWalkable(q2) && hq < lowH) { lowH = hq; low = q2; }
                        }
                        g.WorldView.ClearArea(rp2 + new Vec2(4f, 2f), 14f);        // the old village clearing, not regrown yet
                        Place(cam, world, low, 5f, rp2 + new Vec2(4f, 2f), 0.8f);
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("17_ruins");
                    }
                    // 18: a longhouse going up in its scaffold beside an old mossy hut
                    Vec2 bp2 = FindBiome(world, Biome.Grassland, t0.home + new Vec2(-45f, -30f));
                    if (world.IsWalkable(bp2))
                    {
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Longhouse, pos = bp2, tribe = t0.id, progress = 0.45f, condition = 1f });
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Hut, pos = bp2 + new Vec2(11f, 3f), tribe = t0.id, progress = 1f, condition = 0.15f });
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Hut, pos = bp2 + new Vec2(-11f, 4f), tribe = t0.id, progress = 1f, condition = 1f });
                        g.WorldView.ForceSync();
                        for (int i = 0; i < 3; i++) yield return null;
                        g.WorldView.ClearArea(bp2, 22f);
                        Place(cam, world, bp2 + new Vec2(-12f, -14f), 22f, bp2 + new Vec2(0f, 2f), 1f);
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("18_building");
                        foreach (var st in world.structures) if (st.kind == StructureKind.Hut && Vec2.Dist(st.pos, bp2) < 15f) log.AppendLine($"hut cond {st.condition:0.00}: " + g.WorldView.DescribeStructure(st.id));
                    }
                    // 30: a finished home opened like a doll's house: the roof lifted off, the rooms inside
                    Vec2 hp2 = FlatSpot(world, FindBiome(world, Biome.Grassland, t0.home + new Vec2(-60f, 20f)));
                    if (world.IsWalkable(hp2))
                    {
                        world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.StoneHouse, pos = hp2, tribe = t0.id, progress = 1f, condition = 1f });
                        g.WorldView.ForceSync();
                        for (int i = 0; i < 3; i++) yield return null;
                        g.WorldView.ClearArea(hp2, 12f);
                        Place(cam, world, hp2 + new Vec2(-3f, -7f), 10f, hp2, 0f);
                        yield return new WaitForSecondsRealtime(0.6f);
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("30_house_inside");
                        // the family at dinner, then asleep in their beds
                        Occupants.TestHour = 18.8f;
                        for (int i = 0; i < 3; i++) yield return null;
                        Place(cam, world, hp2 + new Vec2(-2f, -4.5f), 6.5f, hp2, 0.4f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot("30b_house_dinner");
                        Occupants.TestHour = 2f;
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("30c_house_night");
                        Occupants.TestHour = -1f;
                    }
                }
            }
            // 15: birds over the shore
            {
                Vec2 sh = FindBiome(world, Biome.Beach, home);
                Place(cam, world, sh, 3f, sh + new Vec2(60f, 40f), 25f);
                for (int i = 0; i < 3; i++) yield return null;
                // look at the nearest flock
                if (Birds.Flying > 0)
                {
                    Vector3 bp = Birds.NearestFlock, from = bp + new Vector3(-14f, -5f, -14f);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(bp - from));
                }
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"birds flying {Birds.Flying}, nearest {Birds.NearestFlock}");
                yield return Shot("15_birds");
            }



            // 19: a fog bank, then 20: a rainbow after rain
            {
                world.fog = 1f; world.fogHours = 5f;
                Vec2 fp = FindBiome(world, Biome.Grassland, home);
                Place(cam, world, fp, 2f, fp + new Vec2(40, 30), 3f);
                for (int i = 0; i < 4; i++) yield return null;
                yield return Shot("19_fog");
                world.fog = 0f; world.fogHours = 0f;
                world.minute += (long)(((17.3f - world.HourOfDay) + 24f) % 24f * 60f);   // a low evening sun behind the watcher
                g.WorldView.TestRainbow();
                Place(cam, world, fp, 3f, fp + new Vec2(-40, -30), 25f);
                if (RenderSettings.sun != null)
                {
                    Vector3 away = RenderSettings.sun.transform.forward; away.y = 0f;
                    if (away.sqrMagnitude > 0.01f) cam.transform.rotation = Quaternion.LookRotation(away.normalized + Vector3.up * 0.3f);
                }
                cam.fieldOfView = 75f;
                for (int i = 0; i < 4; i++) yield return null;
                yield return Shot("20_rainbow");
            }

            // 21-27: the later ages: towns, cities, launches, the far future
            {
                var tA = sim.tribes[0];
                IEnumerator CityShot(string name, Era era, float folk, float smoke, float hour, float height, float back)
                {
                    sim.GrantAge(tA, era, folk);
                    tA.townsfolk = folk; tA.smoke = smoke;
                    world.minute += (long)(((hour - world.HourOfDay) + 24f) % 24f * 60f);
                    world.raining = false; world.storm = false; world.fog = 0f; world.ash = 0f;
                    g.WorldView.ForceSync();
                    g.WorldView.RefreshVillage();
                    CityView.Instance.ForceUpdate();
                    for (int i = 0; i < 3; i++) yield return null;
                    if (CityView.Instance.TryCentre(tA.id, out var c))
                    {
                        Vector3 from = c + new Vector3(-back, height, -back * 0.7f);
                        float gy = world.HeightAt(new Vec2(from.x, from.z)) + 5f; if (from.y < gy) from.y = gy;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c + Vector3.up * 10f - from));
                        log.AppendLine($"{name}: city centre {c}, townsfolk {tA.townsfolk:0}, renderers {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}, lights {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}, animations {Object.FindObjectsByType<Animation>(FindObjectsSortMode.None).Length}");
                    }
                    else log.AppendLine($"{name}: no city");
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot(name);
                }
                // a street at eye level: the nearest car on the move, from the pavement
                IEnumerator StreetShot(string name)
                {
                    TrafficNet.TestRush = true;
                    for (int i = 0; i < 6; i++) yield return null;
                    TrafficNet.TestHold = true;      // everything stands still while the camera finds its car
                    var net = TrafficNet.For(tA.id);
                    if (net != null && CityView.Instance.TryCentre(tA.id, out var sc) && net.NearestMoving(sc, out var va, out var vf, out var vgo))
                    {
                        var rs = vgo.GetComponentsInChildren<Renderer>();
                        Bounds vb = rs.Length > 0 ? rs[0].bounds : new Bounds(va, Vector3.zero); foreach (var r0 in rs) vb.Encapsulate(r0.bounds);
                        log.AppendLine($"{name}: nearest vehicle {vgo.name} active {vgo.activeInHierarchy} at {va} ground {world.HeightAt(new Vec2(va.x, va.z)):0.00}, renderers {rs.Length}, bounds {vb.center} size {vb.size}, parent {(vgo.transform.parent != null ? vgo.transform.parent.name : "-")}");
                        // from above first, to see the traffic in the streets
                        Vector3 over = va + Vector3.up * 28f - vf * 18f;
                        cam.transform.SetPositionAndRotation(over, Quaternion.LookRotation(va - over));
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(name + "_above");
                        Vector3 side = Vector3.Cross(Vector3.up, vf).normalized;
                        // down the street behind the car, a little to the kerb side: the street itself is clear of buildings
                        Vector3 from = va + side * 1.2f - vf * 8f; from.y = Mathf.Max(world.HeightAt(new Vec2(from.x, from.z)), va.y) + 2.4f;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(va + Vector3.up * 0.6f + vf * 6f - from));
                        for (int i = 0; i < 1; i++) yield return null;
                        log.AppendLine($"{name}: traffic moving {TrafficNet.Moving}, parked {TrafficNet.Parked}, stops {TrafficNet.Stops}, walkers held up {Driver.Passing}");
                        yield return Shot(name);
                    }
                    else log.AppendLine($"{name}: no traffic");
                    TrafficNet.TestRush = false; TrafficNet.TestHold = false;
                }
                // the town's railway, airfield, harbour and building sites, each from close by
                IEnumerator TransportShots(string tag)
                {
                    void Look(Vector3 from, Vector3 at)
                    {
                        float gy = world.HeightAt(new Vec2(from.x, from.z)) + 1.6f; if (from.y < gy) from.y = gy;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                    }
                    var rw = Railway.For(tA.id);
                    var mySite = BuildingSite.All.Find(b => b != null && b.Tribe == tA.id);
                    log.AppendLine($"{tag}: railway {(rw != null)}, airfield {(Airfield.For(tA.id) != null)}, harbour {(Harbour.For(tA.id) != null)}, building sites {BuildingSite.All.Count}, ours {(mySite != null)}");
                    if (rw != null && rw.Engine != null)
                    {
                        rw.Snap(70f, false);
                        for (int i = 0; i < 2; i++) yield return null;
                        var e = rw.Engine; var f = e.forward; var sd = Vector3.Cross(Vector3.up, f).normalized;
                        Look(e.position + f * 28f + sd * 8f + Vector3.up * 2.5f, e.position + Vector3.up * 2f - f * 6f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_train");
                        rw.Snap(0f, true);
                        for (int i = 0; i < 2; i++) yield return null;
                        e = rw.Engine; f = e.forward; sd = Vector3.Cross(Vector3.up, f).normalized;
                        Look(e.position - sd * 6f + f * 24f + Vector3.up * 2.6f, e.position - f * 10f + Vector3.up * 1.8f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_station");
                    }
                    var af = Airfield.For(tA.id);
                    if (af != null && af.Plane != null)
                    {
                        af.Snap("liftoff");
                        for (int i = 0; i < 1; i++) yield return null;
                        var pl = af.Plane; var pf = pl.forward; pf.y = 0f; pf.Normalize(); var ps = Vector3.Cross(Vector3.up, pf);
                        Look(pl.position - ps * 85f + pf * 40f - Vector3.up * 4f, pl.position);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_takeoff");
                        af.Snap("final");
                        for (int i = 0; i < 1; i++) yield return null;
                        pl = af.Plane; pf = pl.forward; pf.y = 0f; pf.Normalize(); ps = Vector3.Cross(Vector3.up, pf);
                        Look(pl.position + pf * 70f + ps * 18f - Vector3.up * 6f, pl.position);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_landing");
                    }
                    var hb = Harbour.For(tA.id);
                    if (hb != null)
                    {
                        hb.Snap(0.42f);
                        for (int i = 0; i < 1; i++) yield return null;
                        var ht = hb.transform;
                        // from out on the water, looking back at the quay, the ship and the crane
                        Look(ht.position + ht.forward * 110f + ht.right * 55f + Vector3.up * 16f, ht.position + ht.forward * 20f + Vector3.up * 8f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_harbour");
                    }
                    if (mySite != null)
                    {
                        var bs = mySite; bs.Snap(0.45f);
                        for (int i = 0; i < 1; i++) yield return null;
                        g.WorldView.ClearArea(new Vec2(bs.Centre.x - 22f, bs.Centre.z - 26f), 14f);
                        Look(bs.Centre + new Vector3(-26f, 24f, -30f), bs.Centre + Vector3.up * 8f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_building_site");
                    }
                }
                // the street furniture: bus stop, traffic lights, tram, a cyclist
                IEnumerator StreetExtras(string tag)
                {
                    var net = TrafficNet.For(tA.id);
                    var tram = Tramway.For(tA.id);
                    log.AppendLine($"{tag}: signals {(net != null && net.MySignal != Vector3.zero)}, bus stop {(net != null && net.MyStop != Vector3.zero)}, tram {(tram != null)}, buses at stops {TrafficNet.BusesAtStops}, signal stops {TrafficNet.SignalStops}");
                    void Look(Vector3 from, Vector3 at2) { float gy = world.HeightAt(new Vec2(from.x, from.z)) + 1.6f; if (from.y < gy) from.y = gy; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at2 - from)); }
                    if (net == null) yield break;
                    TrafficNet.TestRush = true;
                    for (int i = 0; i < 4; i++) yield return null;
                    if (net.MyStop != Vector3.zero)
                    {
                        var st = net.MyStop; var toC = (net.Middle - st); toC.y = 0f; toC.Normalize();
                        Look(st + toC * 9f + Vector3.Cross(Vector3.up, toC) * 4f + Vector3.up * 1.7f, st + Vector3.up * 1.2f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_bus_stop");
                    }
                    if (net.MySignal != Vector3.zero)
                    {
                        var sg = net.MySignal;
                        Look(sg + new Vector3(14f, 4.5f, -11f), sg + Vector3.up * 1.5f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_traffic_lights");
                    }
                    if (tram != null && tram.Tram != null)
                    {
                        tram.Snap();
                        for (int i = 0; i < 1; i++) yield return null;
                        var tt = tram.Tram; var tr = tt.right;
                        Look(tt.position + tr * 7f + tt.forward * 12f + Vector3.up * 1.8f, tt.position + Vector3.up * 2f - tt.forward * 4f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_tram");
                    }
                    TrafficNet.TestHold = true;
                    if (net.NearestBike(net.Middle, out var ba, out var bf))
                    {
                        var bs2 = Vector3.Cross(Vector3.up, bf).normalized;
                        Look(ba + bf * 5f + bs2 * 2.2f + Vector3.up * 1.4f, ba + Vector3.up * 0.9f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_cyclist");
                    }
                    TrafficNet.TestHold = false; TrafficNet.TestRush = false;
                    var sky = Skyway.For(tA.id);
                    if (sky != null && sky.Lead != null)
                    {
                        sky.Snap();
                        for (int i = 0; i < 1; i++) yield return null;
                        var ld = sky.Lead;
                        Look(ld.position + ld.right * 22f + ld.forward * 18f - Vector3.up * 6f, ld.position);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_maglev");
                    }
                    if (net != null)
                    {
                        // from high over the roofs: gardens, solar panels, screens
                        var mc = net.Middle;
                        Look(mc + new Vector3(-60f, 70f, -50f), mc + Vector3.up * 20f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_rooftops");
                    }
                    if (CityView.PlaygroundAt != Vector3.zero)
                    {
                        var pl = CityView.PlaygroundAt;
                        Look(pl + new Vector3(6f, 2.6f, -7f), pl + Vector3.up * 1f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_playground");
                    }
                    // people up close on the pavement: hats, bags, children
                    {
                        var crowd = GameObject.Find("Crowd");
                        if (crowd != null && crowd.transform.childCount > 3)
                        {
                            Transform who = null;
                            foreach (Transform c in crowd.transform) if (c.gameObject.activeInHierarchy) { who = c; break; }
                            if (who != null)
                            {
                                TrafficNet.TestHold = true;
                                Look(who.position + who.forward * 3.2f + who.right * 1.2f + Vector3.up * 1.6f, who.position + Vector3.up * 1.2f);
                                for (int i = 0; i < 1; i++) yield return null;
                                yield return Shot(tag + "_people");
                                // and in the rain: umbrellas up, the street dark and shining
                                bool keepRain = world.raining; float keepWet = world.wet;
                                world.raining = true; world.wet = 1f; CreatureView.TestUmbrellas = true;
                                for (int i = 0; i < 3; i++) yield return null;
                                log.AppendLine($"{tag}: umbrellas up {CreatureView.UmbrellasUp}");
                                Look(who.position + who.forward * 6f + who.right * 2f + Vector3.up * 2.2f, who.position + Vector3.up * 1.2f);
                                for (int i = 0; i < 1; i++) yield return null;
                                yield return Shot(tag + "_rain");
                                world.raining = keepRain; world.wet = keepWet; CreatureView.TestUmbrellas = false;
                                TrafficNet.TestHold = false;
                            }
                        }
                    }
                    TrafficNet.TestPloughs = true;
                    for (int i = 0; i < 3; i++) yield return null;
                    log.AppendLine($"{tag}: snow ploughs {TrafficNet.Ploughs}");
                    TrafficNet.TestPloughs = false;
                    if (CityView.ParkAt != Vector3.zero)
                    {
                        var pa = CityView.ParkAt;
                        Look(pa + new Vector3(9f, 3.2f, -8f), pa + Vector3.up * 0.8f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_park");
                    }
                    if (CityView.CafeAt != Vector3.zero)
                    {
                        var ca = CityView.CafeAt;
                        Look(ca + new Vector3(5f, 2.2f, 6f), ca + new Vector3(0f, 0.9f, 0f));
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_cafe");
                    }
                    log.AppendLine($"{tag}: outfits made {Outfit.Made}");
                    // faces up close: three townsfolk made for the test on a clear bit of street, one in spectacles
                    if (tag == "67")
                    {
                        var cvF = g.Creatures; var mid0 = net.Middle;
                        var faces = new List<GameObject>();
                        Vector3 fwd0 = Vector3.forward, side0 = Vector3.right;
                        for (int fi = 0; fi < 3; fi++)
                        {
                            CreatureView.TestGlasses = fi == 1;
                            var fx = cvF.MakeExtra(9100 + fi * 17, (int)Era.Modern, null);
                            CreatureView.TestGlasses = false;
                            if (fx == null) continue;
                            fx.transform.SetPositionAndRotation(mid0 + side0 * (fi - 1) * 0.75f + Vector3.up * 0.3f, Quaternion.LookRotation(-fwd0));
                            cvF.PlayExtra(fx, "Idle_Loop", fi * 0.3f);
                            faces.Add(fx);
                        }
                        for (int i = 0; i < 2; i++) yield return null;
                        Look(mid0 - fwd0 * 1.7f + Vector3.up * 1.95f, mid0 + Vector3.up * 1.8f);
                        cam.fieldOfView = 42f;
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_faces");
                        cam.fieldOfView = 60f;
                        foreach (var fx in faces) Object.Destroy(fx);
                    }
                    if (tag == "66" && ShiftWorkers.FirstWalker != null)
                    {
                        ShiftWorkers.TestMorning = true;
                        for (int i = 0; i < 2; i++) yield return null;
                        var fw2 = ShiftWorkers.FirstWalker;
                        log.AppendLine($"66: shift walker {(fw2 != null && fw2.gameObject.activeInHierarchy)}");
                        if (fw2 != null && fw2.gameObject.activeInHierarchy)
                        {
                            Look(fw2.position + fw2.forward * 9f + fw2.right * 3f + Vector3.up * 2.2f, fw2.position + Vector3.up * 1.1f - fw2.forward * 3f);
                            for (int i = 0; i < 1; i++) yield return null;
                            yield return Shot(tag + "_shift_workers");
                        }
                        ShiftWorkers.TestMorning = false;
                    }
                    if (tag == "67" && Stadium.Any != null)
                    {
                        Stadium.TestMatch = true;
                        for (int i = 0; i < 3; i++) yield return null;
                        var stt = Stadium.Any.transform;
                        var fromSt = stt.TransformPoint(new Vector3(-48f, 16f, -30f));
                        cam.transform.SetPositionAndRotation(fromSt, Quaternion.LookRotation(stt.position + Vector3.up * 2f - fromSt));
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_stadium");
                        Stadium.TestMatch = false;
                    }
                    else if (tag == "67") log.AppendLine("67: no stadium");
                    if (tag == "67")
                    {
                        WeddingParty.TestOn = true;
                        for (int i = 0; i < 3; i++) yield return null;
                        var bride = WeddingParty.Bride;
                        log.AppendLine($"67: wedding {(bride != null && bride.gameObject.activeInHierarchy)}");
                        if (bride != null && bride.gameObject.activeInHierarchy)
                        {
                            Look(bride.position + bride.forward * 7f + bride.right * 2.5f + Vector3.up * 1.8f, bride.position + Vector3.up * 1.1f - bride.forward * 1.5f);
                            for (int i = 0; i < 1; i++) yield return null;
                            yield return Shot(tag + "_wedding");
                        }
                        WeddingParty.TestOn = false;
                    }
                    if (tag == "67" && CityView.LeavesAt != Vector3.zero)
                    {
                        SeasonalShow.TestAutumn = true;
                        for (int i = 0; i < 2; i++) yield return null;
                        var la = CityView.LeavesAt;
                        Look(la + new Vector3(4f, 1.7f, -4f), la + Vector3.up * 0.2f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_autumn_leaves");
                        SeasonalShow.TestAutumn = false;
                    }
                    if (tag == "67" && CityView.BeachAt != Vector3.zero)
                    {
                        BeachHours.TestOpen = true;
                        for (int i = 0; i < 2; i++) yield return null;
                        var bch = CityView.BeachAt; var bdir = CityView.BeachDir; var bside = Vector3.Cross(Vector3.up, bdir);
                        Look(bch - bdir * 9f + bside * 7f + Vector3.up * 3f, bch + bdir * 6f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_beach");
                        BeachHours.TestOpen = false;
                    }
                    else if (tag == "67") log.AppendLine($"{tag}: no beach");
                    // the market stalls by day and the night market; lit windows with people in them; fireworks
                    if (tag == "67" && CityView.MarketAt != Vector3.zero)
                    {
                        var ma = CityView.MarketAt;
                        MarketHours.TestOpen = true;
                        for (int i = 0; i < 2; i++) yield return null;
                        Look(ma + new Vector3(2.5f, 2.3f, -9.5f), ma + Vector3.up * 1.0f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_market_stalls");
                        long keepMk = world.minute;
                        world.minute += (long)(((21.5f - world.HourOfDay) + 24f) % 24f * 60f);
                        MarketHours.TestNight = true;
                        for (int i = 0; i < 3; i++) yield return null;
                        Look(ma + new Vector3(-2f, 2.4f, -9f), ma + Vector3.up * 1.4f);
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_night_market");
                        var mid = net.Middle;
                        Look(mid + new Vector3(10f, 3f, -16f), mid + new Vector3(0f, 9f, 0f));
                        for (int i = 0; i < 1; i++) yield return null;
                        yield return Shot(tag + "_windows_night");
                        if (CityView.ChristmasTreeAt != Vector3.zero)
                        {
                            SeasonalShow.TestMidwinter = true;
                            for (int i = 0; i < 2; i++) yield return null;
                            var xa = CityView.ChristmasTreeAt;
                            var toM = CityView.MarketAt - xa; toM.y = 0f; toM = toM.sqrMagnitude > 0.01f ? toM.normalized : Vector3.forward;
                            Look(xa + toM * 9f + Vector3.Cross(Vector3.up, toM) * 2f + Vector3.up * 2.2f, xa + Vector3.up * 3f);
                            for (int i = 0; i < 1; i++) yield return null;
                            yield return Shot(tag + "_christmas_tree");
                            SeasonalShow.TestMidwinter = false;
                        }
                        Fireworks fw = null; float fd = float.MaxValue;
                        foreach (var f2 in CityView.Instance.fireworks) if (f2 != null) { float d2 = (f2.transform.position - ma).sqrMagnitude; if (d2 < fd) { fd = d2; fw = f2; } }
                        if (fw != null)
                        {
                            fw.TestBurst(new Vector3(-25f, 95f, 10f), 0); fw.TestBurst(new Vector3(20f, 120f, -5f), 1); fw.TestBurst(new Vector3(0f, 80f, -20f), 2);
                            fw.TestAdvance(0.7f);
                            var fp = fw.transform.position;
                            Look(fp + new Vector3(-95f, 25f, -80f), fp + Vector3.up * 85f);
                            for (int i = 0; i < 1; i++) yield return null;
                            log.AppendLine($"{tag}: firework bursts {Fireworks.Bursts}");
                            yield return Shot(tag + "_fireworks");
                        }
                        MarketHours.TestOpen = false; MarketHours.TestNight = false;
                        world.minute = keepMk;
                        for (int i = 0; i < 2; i++) yield return null;
                    }
                }
                // the everyday scenes of the later ages, before the first city: a Bronze Age town and one of the age of mills
                foreach (var (era0, tag0) in new[] { (Era.BronzeAge, "bronze"), (Era.MillsAndPrint, "mills") })
                {
                    sim.GrantAge(tA, era0, 200f); tA.townsfolk = 200f;
                    SetHour(world, 11f); world.raining = false;
                    g.WorldView.ForceSync(); g.WorldView.RefreshVillage(); CityView.Instance.ForceUpdate();
                    Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return AgeGrid(g, cam, tag0, era0 == Era.BronzeAge ? 2 : 3, era0 == Era.BronzeAge ? 2 : 4);
                    if (era0 == Era.MillsAndPrint) { tA.coins = true; tA.library = true; tA.plays = 3; Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(3f); yield return AgeGrid(g, cam, "mills_round6", 2, 5, 12, "R"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); Simulation.TestPlague = true; tA.hospital = true; yield return AgeGrid(g, cam, "mills_round7", 2, 6, 12, "S"); Simulation.TestPlague = false; Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); Simulation.TestGames = true; tA.bakery = tA.tavern = tA.streetFood = true; yield return AgeGrid(g, cam, "mills_round8", 1, 10, 15, "T"); Simulation.TestGames = false; Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); Simulation.TestProcession = true; tA.greatTemple = true; yield return AgeGrid(g, cam, "mills_round9", 1, 10, 15, "U"); Simulation.TestProcession = false; Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round10", 1, 10, 15, "V"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round11", 1, 10, 16, "W"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round12", 1, 10, 18, "X"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round13", 1, 10, 25, "Y"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); tA.music = 2; tA.works = 2; yield return AgeGrid(g, cam, "mills_round14", 1, 10, 15, "Z"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round15", 1, 10, 15, "Q"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); Simulation.TestCrime16 = true; yield return AgeGrid(g, cam, "mills_round16", 1, 10, 15, "P"); Simulation.TestCrime16 = false; Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "mills_round17", 1, 10, 15, "O"); Place(cam, world, tA.home + new Vec2(-20f, -20f), 12f, tA.home, 0f); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow18 = true; yield return AgeGrid(g, cam, "mills_round18", 1, 10, 15, "N"); Simulation.TestShow18 = false; Simulation.TestShow19 = true; yield return AgeGrid(g, cam, "mills_round19", 1, 10, 15, "M"); Simulation.TestShow19 = false; Simulation.TestShow20 = true; yield return AgeGrid(g, cam, "mills_round20", 1, 10, 15, "L"); yield return AgeGrid(g, cam, "mills_round21", 1, 10, 15, "K"); yield return AgeGrid(g, cam, "mills_round22", 1, 10, 15, "J"); yield return AgeGrid(g, cam, "mills_round23", 1, 10, 15, "I"); yield return AgeGrid(g, cam, "mills_round24", 1, 10, 15, "H"); yield return AgeGrid(g, cam, "mills_round25", 1, 10, 15, "G"); yield return AgeGrid(g, cam, "mills_round26", 1, 10, 15, "F"); Simulation.TestShow20 = false; }
                }
                yield return CityShot("21b_steam_town", Era.Industry, 20000f, 0.9f, 11f, 70f, 170f);
                { var keepI = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "industry", 5, 5); cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); yield return new WaitForSecondsRealtime(3f); yield return AgeGrid(g, cam, "industry_round15", 5, 6, 10, "Q"); cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestWar17 = true; yield return AgeGrid(g, cam, "industry_round17", 5, 6, 12, "O"); Simulation.TestWar17 = false; cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow18 = true; yield return AgeGrid(g, cam, "industry_round18", 5, 6, 12, "N"); Simulation.TestShow18 = false; Simulation.TestShow19 = true; yield return AgeGrid(g, cam, "industry_round19", 5, 6, 12, "M"); Simulation.TestShow19 = false; Simulation.TestShow20 = true; yield return AgeGrid(g, cam, "industry_round20", 5, 6, 12, "L"); yield return AgeGrid(g, cam, "industry_round21", 5, 6, 12, "K"); yield return AgeGrid(g, cam, "industry_round22", 5, 6, 12, "J"); yield return AgeGrid(g, cam, "industry_round23", 5, 6, 12, "I"); yield return AgeGrid(g, cam, "industry_round24", 5, 6, 14, "H"); yield return AgeGrid(g, cam, "industry_round25", 5, 6, 14, "G"); yield return AgeGrid(g, cam, "industry_round26", 5, 6, 14, "F"); if (latePart != 1) yield return ChimneyShot(cam, "81k"); Simulation.TestShow20 = false; cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); yield return new WaitForSecondsRealtime(2f);
                  yield return AgeGrid(g, cam, "industry_round6", 4, 6, 12, "R"); cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); yield return new WaitForSecondsRealtime(2f); world.heatUntil = world.minute + 600; yield return AgeGrid(g, cam, "industry_round7", 4, 6, 12, "S"); world.heatUntil = 0; cam.transform.SetPositionAndRotation(keepI.Item1, keepI.Item2); }
                yield return CityShot("21_industrial_town", Era.EnginesAndWires, 20000f, 0.8f, 11f, 70f, 170f);
                { var keepC = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "engines", 6, 6); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); }
                yield return StreetExtras("66");
                yield return TransportShots("64");
                yield return StreetShot("63a_horse_traffic");
                // 32/33: into the school and the works with the roof lifted off
                // a weekday morning, so the school and the works are full
                if (world.Day % 7 >= 5) world.minute += (7 - world.Day % 7) * World.MinutesPerDay;
                foreach (var (nm, shot) in new[] { ("School", "32_school_inside"), ("Works", "33_works_inside"), ("Clinic", "35_clinic_inside") })
                {
                    var b = GameObject.Find(nm);
                    if (b == null) { log.AppendLine("no " + nm + " in the town: " + CityView.CivicLog); continue; }
                    var bp = b.transform.position;
                    var from = bp + new Vector3(-9f, 17f, -13f);
                    var oc2 = cam.GetComponent<ObserverCamera>(); if (oc2 != null) oc2.enabled = false;
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(bp + Vector3.up * 0.5f - from));
                    yield return new WaitForSecondsRealtime(0.6f);
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot(shot);
                }
                // 38: the market square on a Saturday morning
                {
                    world.minute += ((5 - world.Day % 7 + 7) % 7) * (long)World.MinutesPerDay;
                    world.minute += (long)(((10f - world.HourOfDay) + 24f) % 24f * 60f);
                    var mk = GameObject.Find("Market");
                    if (mk != null)
                    {
                        var mp = mk.transform.position;
                        var from = mp + new Vector3(-14f, 13f, -16f);
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(mp + Vector3.up * 1f - from));
                        yield return new WaitForSecondsRealtime(1.7f);
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("38_market");
                    }
                    else log.AppendLine("no market: " + CityView.CivicLog);
                }
                // 39: the temple on the morning of the day of rest, roof off
                {
                    world.minute += ((6 - world.Day % 7 + 7) % 7) * (long)World.MinutesPerDay;
                    world.minute += (long)(((10f - world.HourOfDay) + 24f) % 24f * 60f);
                    var tp = GameObject.Find("Temple");
                    if (tp != null)
                    {
                        var pp = tp.transform.position;
                        var from = pp + new Vector3(-10f, 20f, -16f);
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(pp - from));
                        yield return new WaitForSecondsRealtime(1.7f);
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("39_temple");
                    }
                    else log.AppendLine("no temple: " + CityView.CivicLog);
                }
                // 36: ships on the trade road to a second town along the coast
                {
                    Vec2 port = FindBiome(world, Biome.Beach, tA.home + new Vec2(900f, 700f));
                    var tB = sim.FoundTown(port, "Port Test", Era.EnginesAndWires, 5000f);
                    sim.AddTradeRoute(tA.id, tB.id);
                    SeaTrade.Instance?.ForceUpdate();
                    for (int i = 0; i < 3; i++) yield return null;
                    var ship = GameObject.Find("Steamer");
                    if (ship != null)
                    {
                        var sp = ship.transform.position;
                        var from = sp + ship.transform.right * 70f + ship.transform.forward * 30f + Vector3.up * 28f;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(sp + Vector3.up * 4f - from));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("36_sea_trade");
                    }
                    else log.AppendLine("no steamer on the trade road");
                }
                yield return CityShot("22_modern_city", Era.Modern, 150000f, 0.5f, 15f, 110f, 260f);
                { var keepC = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "modern", 7, 7); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); 
                    // the modern town's round scene grids and the night, tour, weather and window shots: on late machine 3 only (late 2 ran out of time with them)
                    if (latePart != 2) { yield return new WaitForSecondsRealtime(3f); yield return AgeGrid(g, cam, "modern_round6", 4, 9, 12, "R"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round7", 7, 10, 12, "S"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestGames = true; yield return AgeGrid(g, cam, "modern_round8", 1, 10, 15, "T"); Simulation.TestGames = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round9", 1, 10, 15, "U"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round10", 1, 10, 15, "V"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round11", 1, 10, 16, "W"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round12", 1, 10, 18, "X"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round13", 1, 10, 25, "Y"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round14", 1, 10, 15, "Z"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round15", 1, 10, 15, "Q"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestCrime16 = true; yield return AgeGrid(g, cam, "modern_round16", 1, 10, 15, "P"); Simulation.TestCrime16 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestWar17 = true; yield return AgeGrid(g, cam, "modern_round17", 1, 10, 15, "O"); Simulation.TestWar17 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow18 = true; yield return AgeGrid(g, cam, "modern_round18", 1, 10, 15, "N"); Simulation.TestShow18 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow19 = true; yield return AgeGrid(g, cam, "modern_round19", 1, 10, 15, "M"); Simulation.TestShow19 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow20 = true; yield return AgeGrid(g, cam, "modern_round20", 1, 10, 15, "L"); Simulation.TestShow20 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round21", 1, 10, 15, "K"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round22", 1, 10, 15, "J"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round23", 1, 10, 15, "I"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round24", 1, 10, 15, "H"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "modern_round25", 1, 10, 15, "G"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow20 = true; yield return AgeGrid(g, cam, "modern_round26", 1, 10, 15, "F"); Simulation.TestShow20 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); if (latePart == 5) { log.AppendLine("late part 5: done (the modern town's grids of rounds 6-15)"); File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString()); Application.Quit(0); yield break; } yield return NewYearNight(g, cam); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); }
                    if (latePart == 3) { log.AppendLine("late part 3: done"); File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString()); Application.Quit(0); yield break; }
                }
                yield return StreetExtras("67");
                yield return TransportShots("65");
                yield return StreetShot("62a_street_modern");
                // a sickness going round: the streets nearly empty, the few out wear masks
                {
                    long keepQ = tA.quietUntil; tA.quietUntil = world.minute + 2L * World.MinutesPerDay;
                    for (int i = 0; i < 4; i++) yield return null;
                    TrafficNet.TestRush = true;
                    for (int i = 0; i < 8; i++) yield return null;
                    TrafficNet.TestHold = true;
                    if (CityView.FirstMasked != null)
                    {
                        var who = CityView.FirstMasked.GetComponentInParent<MaskHolder>() != null ? CityView.FirstMasked.GetComponentInParent<MaskHolder>().transform : CityView.FirstMasked.parent; var root = who.position; var fw = who.forward; fw.y = 0f; fw.Normalize();
                        log.AppendLine($"62m: mask at {CityView.FirstMasked.position - root} from the walker");
                        var from = root + fw * 9f + Vector3.Cross(Vector3.up, fw) * 3f + Vector3.up * 4f;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(root + Vector3.up * 1.2f - from));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("62m_masked_street");
                    }
                    // a close look: two masked passers-by standing on the open square
                    {
                        var cvx = g.Creatures; var sq = CityView.MarketAt != Vector3.zero ? CityView.MarketAt : new Vector3(tA.home.x, world.HeightAt(tA.home), tA.home.y);
                        var tmp = new GameObject("MaskTest");
                        for (int mk2 = 0; mk2 < 2; mk2++)
                        {
                            var e = cvx.MakeExtra(9100 + mk2, (int)Era.Modern, tmp.transform);
                            if (e == null) continue;
                            var at = new Vec2(sq.x + mk2 * 0.9f, sq.z + 3f);
                            e.transform.position = new Vector3(at.x, world.HeightAt(at), at.y); e.transform.rotation = Quaternion.Euler(0, 180f, 0);
                            CityView.AddMask(e, false, mk2);
                            cvx.PlayExtra(e, "Idle_Loop", 0f);
                        }
                        var fc = new Vector3(sq.x + 0.45f, world.HeightAt(new Vec2(sq.x, sq.z + 3f)) + 1.55f, sq.z + 3f);
                        var from = fc + new Vector3(0.3f, 0.05f, -2.2f);
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(fc - from));
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("62n_mask_close");
                        Object.Destroy(tmp);
                    }
                    TrafficNet.TestRush = false;
                    TrafficNet.TestHold = false;
                    log.AppendLine($"62c: masked {CityView.Masked}");
                    tA.quietUntil = keepQ;
                    for (int i = 0; i < 2; i++) yield return null;
                }
                // a townsperson at the wheel of their own car
                {
                    Person drv = null;
                    foreach (var pp in sim.AliveNow) if (pp.tribe == tA.id && pp.IsAdult) { drv = pp; break; }
                    var dnet = TrafficNet.For(tA.id);
                    if (drv != null && CityView.Instance.TryCentre(tA.id, out var dc) && dnet != null && dnet.StreetPoint(dc, out var sp0, out var sdir))
                    {
                        int keepSpD = g.speedIndex; g.speedIndex = 0;
                        // in the right-hand lane of a street near the middle of town, driving along it
                        Vector3 lanep = sp0 + Vector3.Cross(Vector3.up, sdir).normalized * 2f;
                        drv.pos = new Vec2(lanep.x, lanep.z); drv.driving = true;
                        drv.action = new PersonAction { kind = ActionKind.Wander, target = drv.pos + new Vec2(sdir.x, sdir.z) * 40f, arrived = false, workMinutes = 60 };
                        for (int i = 0; i < 4; i++) { drv.pos = drv.pos + new Vec2(sdir.x, sdir.z) * 0.8f; yield return null; }
                        g.Creatures.BeforeStep();
                        for (int i = 0; i < 6; i++) yield return null;
                        if (g.Creatures.HeadOf(drv.id, out var dh, out var df))
                        {
                            Vector3 sd = Vector3.Cross(Vector3.up, df).normalized;
                            Vector3 from = dh - sd * 3.2f + df * 2.5f; from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.4f);
                            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dh - Vector3.up * 0.3f - from));
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("62b_driving_own_car");
                        }
                        drv.driving = false; g.speedIndex = keepSpD;
                    }
                }
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var bc = r.bounds.center;
                    if (Vector3.Distance(bc, cam.transform.position) > 250f) continue;
                    float above = bc.y - Mathf.Max(world.HeightAt(new Vec2(bc.x, bc.z)), World.SeaLevel);
                    if (above > 25f && r.bounds.size.magnitude > 1f) log.AppendLine($"floating: {r.GetType().Name} {r.gameObject.name} (parent {(r.transform.parent != null ? r.transform.parent.name : "-")}, root {r.transform.root.name}) at {bc} size {r.bounds.size} above {above:0} mat {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")}");
                }
                yield return CityShot("23_city_night", Era.Information, 400000f, 0.2f, 21.5f, 140f, 300f);
                { var keepC = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "information_night", 8, 8); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "information_round16", 8, 8, 15, "P"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "information_round15", 8, 8, 10, "Q"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "information_round17", 8, 8, 10, "O"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); }
                yield return StreetShot("62c_street_night");
                // 37: a winter evening in the festive weeks: lights over the streets, snow on the roofs
                {
                    int doy = world.DayOfYear;
                    world.minute += (long)(((352 - doy) + World.DaysPerYear) % World.DaysPerYear) * World.MinutesPerDay;
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return CityShot("37_festive_winter", Era.Information, 400000f, 0.2f, 19.5f, 75f, 70f);
                    log.AppendLine(CityView.Instance.FestiveInfo);
                    { var lw = GameObject.Find("Lawns"); var lm = lw != null ? lw.GetComponent<MeshRenderer>().sharedMaterial : null; log.AppendLine("lawns: " + (lm == null ? "none" : $"{lm.name} tex={(lm.mainTexture != null ? lm.mainTexture.name : "NONE")} col={lm.GetColor("_Color")}")); }
                    if (CityView.Instance.FestiveCentre(out var fc))
                    {
                        var from = fc + new Vector3(-16f, 30f, -16f);
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(fc - from));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("37b_festive_street");
                    }
                }
                yield return CityShot("24_future_city", Era.SpaceAge, 2000000f, 0f, 10f, 140f, 320f);
                { var keepC = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "space", 9, 10); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); yield return AgeGrid(g, cam, "space_round16", 9, 10, 10, "P"); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); yield return new WaitForSecondsRealtime(2f); Simulation.TestShow18 = true; yield return AgeGrid(g, cam, "space_round18", 9, 10, 10, "N"); Simulation.TestShow18 = false; cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); }
                if (Skycars.First != null)
                {
                    var scf = Skycars.First;
                    for (int i = 0; i < 3; i++) yield return null;
                    var fromS = scf.position - scf.forward * 16f + scf.right * 7f + Vector3.up * 4f;
                    cam.transform.SetPositionAndRotation(fromS, Quaternion.LookRotation(scf.position - fromS));
                    log.AppendLine($"24b: skycars {Skycars.Flying}");
                    for (int i = 0; i < 1; i++) yield return null;
                    yield return Shot("24b_skycars");
                }
                yield return StreetExtras("68");
                yield return StreetShot("62d_street_future");
                // a launch, 12 seconds after lift-off, seen from the ground
                if (CityView.Instance.Launchpad(tA.id, out var pad, out var rocket))
                {
                    var l = rocket.GetComponentInParent<Launcher>();
                    if (l != null) l.SnapLaunch(12f);
                    // stand back on open ground, looking up at the rocket and its column of smoke
                    Vector3 from = pad;
                    for (int kk = 0; kk < 16; kk++)
                    {
                        float a = kk / 16f * Mathf.PI * 2f;
                        Vector3 q = pad + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 420f;
                        if (world.IsWalkable(new Vec2(q.x, q.z))) { from = q; break; }
                    }
                    from.y = world.HeightAt(new Vec2(from.x, from.z)) + 12f;
                    Vector3 target = rocket.position + Vector3.down * 200f;
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
                    cam.fieldOfView = 45f;
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot("25_launch");
                    // the tower and the rocket on the pad, then the stages parting high up
                    if (l != null)
                    {
                        Launcher.TestHold = true;
                        l.SnapSeparation(1.5f);
                        for (int i = 0; i < 1; i++) yield return null;
                        // frame what is actually drawn: the upper stage and the booster falling away
                        var rrs = l.GetComponentsInChildren<Renderer>();
                        Bounds rb = new Bounds(rocket.position, Vector3.one); int rn = 0;
                        foreach (var r0 in rrs) if (r0.enabled && r0.gameObject.activeInHierarchy && !(r0 is ParticleSystemRenderer) && r0.bounds.center.y > l.transform.position.y + 300f) { if (rn == 0) rb = r0.bounds; else rb.Encapsulate(r0.bounds); rn++; }
                        log.AppendLine($"rocket parts aloft {rn}, bounds {rb.center} size {rb.size}");
                        var rp = rb.center;
                        float rd = Mathf.Max(60f, rb.size.magnitude * 1.3f);
                        Vector3 rfrom = rp + new Vector3(0.75f, -0.25f, 0.6f).normalized * rd;
                        cam.transform.SetPositionAndRotation(rfrom, Quaternion.LookRotation(rp - rfrom));
                        for (int i = 0; i < 1; i++) yield return null;
                        log.AppendLine($"stages parted {l.Parted} at {rp}");
                        yield return Shot("25b_stage_separation");
                        Launcher.TestHold = false;
                    }
                }
                else log.AppendLine("no launch pad");
                yield return CityShot("26_far_beyond", Era.FarBeyond, 20000000f, 0f, 19.6f, 160f, 380f);
                { var keepC = (cam.transform.position, cam.transform.rotation); yield return AgeGrid(g, cam, "far_beyond", 11, 11); cam.transform.SetPositionAndRotation(keepC.Item1, keepC.Item2); }
                if (CityView.SkyIslandAt != null)
                {
                    world.minute += (long)(((11f - world.HourOfDay) + 24f) % 24f * 60f);
                    for (int i = 0; i < 2; i++) yield return null;
                    var si = CityView.SkyIslandAt.position;
                    var sfrom = si + new Vector3(-75f, 35f, -65f);
                    cam.transform.SetPositionAndRotation(sfrom, Quaternion.LookRotation(si - sfrom));
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot("26b_sky_islands");
                }
                // space: the station over the planet, then the moon base
                if (SpaceView.Instance != null)
                {
                    world.minute += (long)(((10.5f - world.HourOfDay) + 24f) % 24f * 60f);     // the sun up, so the station is lit
                    SpaceView.Instance.Go(SpaceView.Place.Station);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Shot("28_space_station");
                    if (SpaceView.EvaAt != null)
                    {
                        var ev = SpaceView.EvaAt;
                        if (SpaceView.DockingShip != null) SpaceView.DockingShip.GetComponent<Docking>().Snap(50f);
                        SpaceView.TestFreeCamera = true;
                        cam.transform.SetPositionAndRotation(ev.position + new Vector3(6f, 3f, -8f), Quaternion.LookRotation(ev.position + Vector3.up - (ev.position + new Vector3(6f, 3f, -8f))));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("28b_spacewalk");
                        if (SpaceView.HabitatAt != null)
                        {
                            var hb = SpaceView.HabitatAt.position;
                            cam.transform.SetPositionAndRotation(hb + new Vector3(55f, 18f, -60f), Quaternion.LookRotation(hb - (hb + new Vector3(55f, 18f, -60f))));
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("28c_habitat_ring");
                        }
                        SpaceView.TestFreeCamera = false;
                    }
                    SpaceView.Instance.Go(SpaceView.Place.Moon);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Shot("29_moon_base");
                    if (SpaceView.MoonWalkerAt != null)
                    {
                        var mw = SpaceView.MoonWalkerAt;
                        SpaceView.TestFreeCamera = true;
                        cam.transform.SetPositionAndRotation(mw.position + new Vector3(5f, 2f, -6f), Quaternion.LookRotation(mw.position + Vector3.up - (mw.position + new Vector3(5f, 2f, -6f))));
                        for (int i = 0; i < 2; i++) yield return null;
                        yield return Shot("29b_moon_walk");
                        if (SpaceView.GreenhouseAt != null)
                        {
                            var gw = SpaceView.GreenhouseAt.position;
                            var fromG = gw + new Vector3(7f, 3.5f, -9f);
                            cam.transform.SetPositionAndRotation(fromG, Quaternion.LookRotation(gw + Vector3.up - fromG));
                            for (int i = 0; i < 2; i++) yield return null;
                            yield return Shot("29c_moon_greenhouse");
                        }
                        SpaceView.TestFreeCamera = false;
                    }
                    SpaceView.Instance.Go(SpaceView.Place.None);
                    for (int i = 0; i < 2; i++) yield return null;
                }
                // the interface of a late game: map, bookmarks
                g.UI.SetHidden(false);
                var someone = sim.people.FirstOrDefault(p => p.alive && p.IsAdult);
                if (someone != null) { g.UI.ToggleBookmark(someone); g.Selected = someone; }
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("27_ui_late");
                // 31: the world window with its graphs over the centuries
                if (sim.worldHistory.Count < 2)
                    for (int y = 0; y < 300; y++)
                        sim.worldHistory.Add((world.Year - 300 + y, Mathf.Pow(1.035f, y) * 10f, y < 150 ? 0f : (y - 150) * 1.4f, y < 200 ? 0f : (y - 200) * 0.004f, 2 + y / 60));
                g.UI.ShowWorld();
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("31_world_window");
                // 31b: the gallery of great minds (a few made up if the test world has none yet)
                if (sim.greats.Count == 0)
                {
                    int gi = 0;
                    foreach (var gp in sim.people.Where(p => p.alive && p.IsAdult).Take(4))
                    {
                        var gr = new Great { personId = gp.id, name = gp.name, female = gp.sex == Sex.Female, tribe = gp.tribe, year = world.Year - 10 * gi, born = world.Year - (int)gp.AgeYears, skin = gp.genes.skinTone, hair = gp.genes.hairColor, died = gi == 3 ? world.Year - 2 : -1 };
                        gr.ideas.Add(new[] { Idea.Wheel, Idea.Printing, Idea.SteamPower, Idea.Vaccines }[gi]); if (gi == 1) gr.ideas.Add(Idea.Paper);
                        sim.greats.Add(gr); gi++;
                    }
                }
                g.UI.ShowGreats();
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"31b: greats {sim.greats.Count}");
                yield return Shot("31b_great_minds");
                // 31c: settings with the graphics presets, 31d: saves with their pictures
                g.UI.ShowSettings();
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("31c_settings");
                g.SaveTo("Test save");
                g.UI.ShowSaves();
                for (int i = 0; i < 3; i++) yield return null;
                log.AppendLine($"31d: thumbnail {System.IO.File.Exists(System.IO.Path.Combine(g.SaveDir, "Test save.evo.jpg"))}");
                yield return Shot("31d_saves");
                // 31e: the timeline (a champion made up if there are none), 31f: the family tree with its header
                if (sim.champions.Count == 0) { var cp = sim.people.FirstOrDefault(p => p.alive && p.IsAdult); if (cp != null) sim.champions.Add(new Champion { personId = cp.id, name = cp.name, tribe = cp.tribe, year = Mathf.Max(1, world.Year - 3), sport = "foot race" }); }
                g.UI.ShowTimeline();
                for (int i = 0; i < 3; i++) yield return null;
                log.AppendLine($"31e: timeline marks {sim.chronicle.keep.Count} kept, {sim.champions.Count} champions");
                yield return Shot("31e_timeline");
                g.Selected = sim.people.Where(p => p.alive && p.IsAdult).OrderByDescending(p => p.ageDays).FirstOrDefault();
                g.UI.ShowFamily();
                for (int i = 0; i < 3; i++) yield return null;
                yield return Shot("31f_family");
                // 31g: a line of narration over the documentary frame
                g.UI.SetHidden(false);
                g.Cam.SetDirector(true); g.UI.TestNarration("Somewhere on this island, for the first time anywhere, an idea has been born.");
                for (int i = 0; i < 3; i++) yield return null;
                yield return Shot("31g_narration");
                g.Cam.SetDirector(false);
                // 31h: the statistics window (figures for some years, then the ages and the deaths)
                if (sim.yearStats.Count < 2)
                    for (int y = 1; y <= 30; y++) sim.yearStats.Add(new YearStat { year = y, people = 10 + y, births = y % 4, deaths = y % 3, thefts = (y * 7) % 5, trials = (y * 3) % 3, townsfolk = 20f * y * y, price = 1f + y * 0.03f, literacy = Mathf.Clamp01(y / 30f), ships = y / 3, schools = 1 });
                g.UI.SetHidden(false); g.UI.ShowStats(4);
                for (int i = 0; i < 3; i++) yield return null;
                yield return Shot("31h_stats_wealth");
                g.UI.ShowStats(1);
                for (int i = 0; i < 3; i++) yield return null;
                yield return Shot("31i_stats_ages");

                g.UI.SetHidden(true); g.Selected = null;
            }

            // 9: winter with snow
            g.UI.SetHidden(true);
            world.minute += (long)((300 - world.DayOfYear + 360) % 360) * World.MinutesPerDay;   // jump to mid-winter
            world.snow = 1f; world.pondIce = 1f;
            Vec2 f2 = FindBiome(world, Biome.Forest, home);
            Place(cam, world, f2, 2f, f2 + new Vec2(30, 20), 2f);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Shot("09_winter");
            // 9b: someone out in the winter cold, wrapped in a fur cloak
            {
                Person wp = null;
                foreach (var o in sim.people) if (o.alive && o.IsAdult && world.IsWalkable(o.pos)) { wp = o; break; }
                if (wp != null)
                {
                    world.minute += (long)(((12f - world.HourOfDay) + 24f) % 24f * 60f);     // midday, to see the fur
                    wp.wearsClothes = true;
                    g.Creatures.BeforeStep();
                    Place(cam, world, new Vec2(wp.pos.x + 2.6f, wp.pos.y + 2.2f), 1.6f, wp.pos, 1.1f);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Shot("09b_winter_cloak");
                    // 9d: carrying firewood home: a log over the shoulder, a pot of water at the hip
                    Person lp = null;
                    foreach (var o in sim.people) if (o.alive && o.IsAdult && o != wp && world.IsWalkable(o.pos)) { lp = o; break; }
                    if (lp != null)
                    {
                        lp.Add(Item.Log); lp.Add(Item.ClayPot); lp.Add(Item.FreshWater);
                        lp.action = new PersonAction { kind = ActionKind.GoHome, target = sim.TribeOf(lp).home, reason = null };
                        g.Creatures.BeforeStep();
                        Place(cam, world, new Vec2(lp.pos.x + 2.4f, lp.pos.y - 2.0f), 1.5f, lp.pos, 1.2f);
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return Shot("09d_carry_log");
                    }
                }
            }

            // 9c: northern lights on a clear winter night, looking north
            {
                world.raining = false; world.storm = false; world.fog = 0f;
                // a winter day whose night has the lights (one in three), then 23:00
                for (int dd = 0; dd < 4 && ((world.Day * 2654435761u) % 3u) != 0u; dd++) world.minute += World.MinutesPerDay;
                world.minute += (long)(((23f - world.HourOfDay) + 24f) % 24f * 60f);
                Vec2 hill = FindBiome(world, Biome.Hills, home);
                Place(cam, world, hill, 6f, hill + new Vec2(0f, 400f), 220f);
                yield return new WaitForSecondsRealtime(14f);         // the lights fade in
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"aurora level {SkyExtras.AuroraLevel:0.00}, night {world.IsNight}, season {world.Season}, day {world.DayOfYear}, fog {world.fog:0.00}, render fog {(RenderSettings.fog ? RenderSettings.fogDensity : 0f):0.0000}, smog {CityView.Smog:0.00}");
                yield return Shot("09c_aurora");
            }
            Report(g);
            File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
            Application.Quit(0);
        }

        static Vec2 FindBiome(World w, Biome b, Vec2 near)
        {
            for (int r = 50; r < 2500; r += 50)
                for (int a = 0; a < 24; a++)
                {
                    float ang = a / 24f * Mathf.PI * 2;
                    Vec2 p = near + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (w.BiomeAt(p) == b) return p;
                }
            return near;
        }

        /// <summary>The flattest walkable ground within 60 m (for set pieces that must not sit on a steep hillside).</summary>
        // the terrain shader's puddle mask, worked out on the CPU, so the test can look where water would stand
        static float ShHash(float x, float y) { double v = System.Math.Sin(x * 127.1 + y * 311.7) * 43758.5453; return (float)(v - System.Math.Floor(v)); }
        static float ShNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy, ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(ShHash(ix, iy), ShHash(ix + 1, iy), ux), Mathf.Lerp(ShHash(ix, iy + 1), ShHash(ix + 1, iy + 1), ux), uy);
        }
        static Vec2 PuddleSpot(World w, Vec2 near, out float best, out float bestNy)
        {
            Vec2 at = near; best = -1f; bestNy = 0f;
            for (int i = 0; i < 900; i++)
            {
                float a = i * 2.39996f, r = 2f + i * 0.09f;
                var q = near + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (!w.IsWalkable(q) || w.BiomeAt(q) == Biome.Beach) continue;
                float dx = w.HeightAt(q + new Vec2(0.5f, 0f)) - w.HeightAt(q - new Vec2(0.5f, 0f)), dz = w.HeightAt(q + new Vec2(0f, 0.5f)) - w.HeightAt(q - new Vec2(0f, 0.5f));
                float ny = 1f / Mathf.Sqrt(1f + dx * dx + dz * dz);
                float m = Mathf.Clamp01((ShNoise(q.x * 0.11f, q.y * 0.11f) * 0.6f + ShNoise(q.x * 0.43f, q.y * 0.43f) * 0.4f - 0.5f) * 8f) * Mathf.Clamp01((ny - 0.978f) * 70f);
                if (m > best) { best = m; at = q; bestNy = ny; }
            }
            return at;
        }

        static Vec2 FlatSpot(World w, Vec2 near)
        {
            Vec2 best = near; float bestSlope = float.MaxValue;
            for (int i = 0; i < 80; i++)
            {
                float a = i * 2.39996f, r = 4f + i * 0.7f;
                var q = near + new Vec2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (!w.IsWalkable(q)) continue;
                float h = w.HeightAt(q), slope = 0f;
                for (int k = 0; k < 6; k++) { float b = k * 1.047f; slope = Mathf.Max(slope, Mathf.Abs(w.HeightAt(q + new Vec2(Mathf.Cos(b) * 12f, Mathf.Sin(b) * 12f)) - h)); }
                if (slope < bestSlope) { bestSlope = slope; best = q; }
            }
            return best;
        }

        static void Place(Camera cam, World w, Vec2 at, float height, Vec2 lookAt, float lookHeight)
        {
            var oc = cam.GetComponent<ObserverCamera>();
            if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            Vector3 pos = new Vector3(at.x, Mathf.Max(w.HeightAt(at), World.SeaLevel) + height, at.y);
            Vector3 target = new Vector3(lookAt.x, w.HeightAt(lookAt) + lookHeight, lookAt.y);
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
        }

        IEnumerator Shot(string name)
        {
            if (late && name == LateMid && latePart == 1)
            {
                log.AppendLine("late part 1: stops here, late part 2 takes the rest");
                File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                Application.Quit(0);
                yield break;
            }
            if (late && name == LateMid && latePart == 2) { holdSkip = false; var c = Camera.main; if (c != null) EndSkip(c); }
            if (late && name == LateMid3 && (latePart == 3 || latePart == 5)) { holdSkip = false; var c3 = Camera.main; if (c3 != null) EndSkip(c3); }
            if (late && name == LateMid3 && latePart == 4)
            {
                log.AppendLine("late part 4: done (the mills and industry towns' newer scene grids)");
                File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                Application.Quit(0);
                yield break;
            }
            if (!late && name == EarlyMid && part == 'b')
            {
                log.AppendLine("part b: stops here, part c takes the rest");
                File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
                Application.Quit(0);
                yield break;
            }
            if (!late && name == EarlyMid && part == 'c') { holdSkip = false; var c2 = Camera.main; if (c2 != null) EndSkip(c2); }
            if (skipping) { log.AppendLine($"shot {name}: left to the other half"); yield break; }
            for (int i = 0; i < 2; i++) yield return null;     // let ground cover and LODs settle
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            log.AppendLine($"shot {name} at {Camera.main.transform.position}");
            Debug.Log($"[VT] shot {name} t={Time.realtimeSinceStartup:0.0}");
            File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
        }

        void Report(EvolutionGame g)
        {
            log.AppendLine($"--- report at {Time.realtimeSinceStartup:0.0}s, screen {Screen.width}x{Screen.height}, gfx {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}");
            foreach (var n in new[] { "Evolution/Lit", "Evolution/Foliage", "Evolution/Textured", "Evolution/Triplanar", "Evolution/Terrain", "Evolution/Water", "Evolution/Sky", "Evolution/Particle", "Hidden/Evolution/Post", "Standard" })
            {
                var s = Shader.Find(n);
                log.AppendLine($"shader {n}: {(s == null ? "MISSING" : s.isSupported ? "ok" : "NOT SUPPORTED")}");
            }
            log.AppendLine(g.WorldView.DebugInfo());
            log.AppendLine(g.Creatures.DebugInfo());
        }
    }
}
