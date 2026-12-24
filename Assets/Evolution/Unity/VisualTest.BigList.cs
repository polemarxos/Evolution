using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Shots for the big list (December 2026): sky wonders, sea life, small life, the fire at night, faces, and a grid of
    /// the everyday scenes of each later age.
    /// </summary>
    public partial class VisualTest
    {
        void LookDir(Camera cam, Vector3 from, Vector3 dir) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir)); }
        void LookAt(Camera cam, World world, Vector3 at, Vector3 from)
        {
            float gy = Mathf.Max(world.HeightAt(new Vec2(from.x, from.z)), World.SeaLevel) + 0.6f; if (from.y < gy) from.y = gy;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        }
        void SetHour(World world, float hour) { world.minute += (long)(((hour - world.HourOfDay) + 24f) % 24f * 60f); }

        IEnumerator BigListShots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            long keepMin = world.minute; bool keepRain = world.raining; float keepWet = world.wet, keepFog = world.fog;
            world.raining = false; world.storm = false; world.fog = 0f;
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            Vec2 home = anchor.pos;
            Vector3 eye = new Vector3(home.x, world.HeightAt(home) + 30f, home.y);      // above the trees for the sky

            // ---- 64: sky wonders
            SetHour(world, 23f);
            world.cometAz = 120f; world.cometEl = 28f; WorldView.TestComet = true;
            for (int i = 0; i < 3; i++) yield return null;
            LookDir(cam, eye, Quaternion.Euler(-28f, 120f, 0f) * Vector3.forward);
            yield return Shot("64a_comet");
            WorldView.TestComet = false;
            WorldView.TestMeteors = true;
            for (int i = 0; i < 2; i++) yield return null;
            LookDir(cam, eye, Quaternion.Euler(-40f, 40f, 0f) * Vector3.forward);
            yield return Shot("64d_meteors");
            WorldView.TestMeteors = false;
            // the blood moon: a lunar eclipse at the next full moon
            for (int dd = 0; dd < 30 && Mathf.Abs(world.MoonPhase - 0.5f) > 0.04f; dd++) world.minute += World.MinutesPerDay;
            sim.SetLunarEclipse(world.minute);
            for (int i = 0; i < 3; i++) yield return null;
            var md = (Vector3)WorldView.SkyMaterial.GetVector("_MoonDir");
            if (md.y < 0.05f) md = new Vector3(md.x, 0.35f, md.z);
            LookDir(cam, eye, md.normalized);
            log.AppendLine($"64c: lunar now {world.LunarNow(world.minute):0.00}, moon dir {md}");
            yield return Shot("64c_blood_moon");
            world.lunarAt = -1;
            // the far future's sky: moon base lights, a second moon, Mars turned blue, orbital mirrors, flares, miners
            AgeLife.TestSky = true;
            for (int i = 0; i < 4; i++) yield return null;
            yield return new WaitForSecondsRealtime(3.5f);
            LookDir(cam, eye, md.normalized);
            yield return Shot("64e_future_sky_moon");
            LookDir(cam, eye, new Vector3(0.55f, 0.42f, -0.72f));
            yield return Shot("64f_future_sky_mars");
            { float a2 = Time.timeSinceLevelLoad * 0.004f + 1.3f; var m2 = new Vector3(Mathf.Cos(a2), 0.3f + 0.22f * Mathf.Sin(a2 * 0.7f), Mathf.Sin(a2)); if (m2.y > 0f) { LookDir(cam, eye, m2.normalized); yield return Shot("64g_second_moon"); } }
            AgeLife.TestSky = false;
            yield return new WaitForSecondsRealtime(3.5f);
            // the solar eclipse at midday
            SetHour(world, 12.5f);
            sim.SetSolarEclipse(world.minute);
            for (int i = 0; i < 3; i++) yield return null;
            var sd = (Vector3)WorldView.SkyMaterial.GetVector("_SunDir");
            LookDir(cam, eye, sd.normalized);
            log.AppendLine($"64b: solar now {world.SolarNow(world.minute):0.00}, sun dir {sd}");
            yield return Shot("64b_solar_eclipse");
            LookDir(cam, eye + Vector3.up * 6f, (new Vector3(sd.x, 0, sd.z).normalized * -1f + Vector3.down * 0.25f));
            yield return Shot("64b2_eclipse_landscape");
            world.solarAt = -1;
            for (int i = 0; i < 2; i++) yield return null;

            // ---- 65: sea life
            SetHour(world, 11f);
            Vec2 shore = FindBiome(world, Biome.Beach, home);
            Wonders.TestSea = true;
            var shoreEye = new Vector3(shore.x, world.HeightAt(shore) + 6f, shore.y);
            cam.transform.position = shoreEye;
            yield return new WaitForSecondsRealtime(4.5f);
            log.AppendLine($"65: whales {Wonders.Whales} dolphins {Wonders.Dolphins} seals {Wonders.Seals} shoals {Wonders.Shoals} gulls {Wonders.Gulls}");
            if (Wonders.FirstWhale != null) { var w = Wonders.FirstWhale.position; LookAt(cam, world, w, w + new Vector3(30f, 8f, 20f)); yield return Shot("65a_whale"); }
            if (Wonders.FirstDolphin != null) { var d = Wonders.FirstDolphin.position; LookAt(cam, world, d, d + new Vector3(8f, 3f, 9f)); yield return Shot("65b_dolphins"); }
            if (Wonders.FirstSeal != null) { var s = Wonders.FirstSeal.position; LookAt(cam, world, s, s + new Vector3(5f, 2f, 5f)); yield return Shot("65c_seals"); }
            Wonders.TestSea = false;
            // small life on a summer day
            Wonders.TestDay = true;
            Vec2 meadow = FindBiome(world, Biome.Grassland, home + new Vec2(30f, 30f));
            cam.transform.position = new Vector3(meadow.x, world.HeightAt(meadow) + 1.6f, meadow.y);
            yield return new WaitForSecondsRealtime(2.5f);
            log.AppendLine($"65e: butterflies {Wonders.Butterflies}, kingfishers {Wonders.Kingfishers}, toads {Wonders.Toads}");
            Wonders.Hold = true;
            if (Wonders.FirstButterfly != null) { var b = Wonders.FirstButterfly.position; LookAt(cam, world, b, b + new Vector3(0.9f, 0.3f, 0.8f)); yield return Shot("65e_butterflies"); }
            // flies at a carcass
            var carcass = world.AddNode(NodeKind.Carcass, Item.RawMeat, meadow + new Vec2(4f, 0f), 30, 0, Item.Hide, 1);
            g.WorldView.ForceSync();
            yield return new WaitForSecondsRealtime(5f);
            { var c = new Vector3(carcass.pos.x, world.HeightAt(carcass.pos) + 0.3f, carcass.pos.y); LookAt(cam, world, c, c + new Vector3(1.4f, 0.8f, 1.2f)); log.AppendLine($"65h: flies {Wonders.Flies}"); yield return Shot("65h_flies_at_carcass"); }
            world.nodes.Remove(carcass); g.WorldView.ForceSync();
            // toads crossing (shown at any hour while TestDay)
            {
                var tp = (Vector3)cam.transform.position;
                if (Wonders.FirstToad != null) { var tq = Wonders.FirstToad.position; LookAt(cam, world, tq, tq + new Vector3(0.6f, 0.35f, 0.5f)); }
                else LookAt(cam, world, tp + new Vector3(5f, -1.4f, 5f), tp);
                yield return Shot("65g_toads");
            }
            // a kingfisher over the river
            if (world.rivers.Count > 0)
            {
                var rv = world.rivers[0]; var rp = rv.path[rv.path.Count / 2];
                cam.transform.position = new Vector3(rp.x + 8f, world.HeightAt(rp) + 3f, rp.y + 8f);
                yield return new WaitForSecondsRealtime(2.5f);
                if (Wonders.FirstKing != null) { var kq = Wonders.FirstKing.position; LookAt(cam, world, kq, kq + new Vector3(1.4f, 0.9f, 1.1f)); for (int i = 0; i < 1; i++) yield return null; }
                log.AppendLine($"65f: kingfishers {Wonders.Kingfishers}");
                yield return Shot("65f_river_kingfisher");
            }
            Wonders.TestDay = false; Wonders.Hold = false;
            // birds on cattle, fox cubs, a wolf howling, tracks in mud
            CreatureView.TestRiders = CreatureView.TestCubs = CreatureView.TestHowl = true;
            CreatureView.Riders = CreatureView.Cubs = CreatureView.Howling = 0;
            foreach (var (sp, tag, dist) in new[] { (Species.Aurochs, "65j_egrets_on_cattle", 5f), (Species.Horse, "65j2_egrets_on_horse", 5f), (Species.Fox, "65k_fox_cubs", 3f), (Species.Wolf, "65l_wolf_howling", 4f) })
            {
                Animal an = null;
                foreach (var a in world.animals) if (a.alive && a.species == sp && (sp != Species.Fox || a.id % 2 == 0) && (sp == Species.Fox || sp == Species.Wolf || a.id % 3 == 0)) { an = a; break; }
                if (an == null) { log.AppendLine($"{tag}: no animal"); continue; }
                bool keepOwned = an.ownerTribe >= 0;
                var ap = WorldView.ToWorld(world, an.pos, 0f);
                cam.transform.position = ap + new Vector3(dist, 2.5f, dist);
                for (int i = 0; i < 4; i++) yield return null;
                yield return new WaitForSecondsRealtime(1.5f);
                if (g.Creatures.BeastAt(an.id, out var bp)) ap = bp;
                LookAt(cam, world, ap + Vector3.up * 0.8f, ap + new Vector3(dist, 2.6f, dist * 0.8f));
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"{tag}: riders {CreatureView.Riders} cubs {CreatureView.Cubs} howling {CreatureView.Howling}");
                yield return Shot(tag);
            }
            CreatureView.TestRiders = CreatureView.TestCubs = CreatureView.TestHowl = false;
            // mud: a wet day, people walking about
            world.wet = 0.9f; CreatureView.TestMud = true; CreatureView.MudPrints = 0;
            g.speedIndex = 2;
            yield return new WaitForSecondsRealtime(6f);
            g.speedIndex = 0;
            {
                Person walker = null; foreach (var q in sim.people) if (q.alive && q.IsAdult && Vec2.Dist(q.pos, home) < 80f) { walker = q; break; }
                if (walker != null) { var wp = WorldView.ToWorld(world, walker.pos, 0f); LookAt(cam, world, wp, wp + new Vector3(3f, 2.2f, 3f)); }
                log.AppendLine($"65m: mud prints {CreatureView.MudPrints}");
                yield return Shot("65m_mud_tracks");
            }
            CreatureView.TestMud = false; world.wet = keepWet;

            // ---- 66: the fire at night
            var t0 = sim.tribes[anchor.tribe];
            if (!t0.HasFire) { var fq = t0.home + new Vec2(3f, 2f); for (int k = 0; k < 8 && !world.IsWalkable(fq); k++) fq = t0.home + new Vec2(Mathf.Cos(k) * 5f, Mathf.Sin(k) * 5f); t0.fire = world.StartFire(FireKind.Camp, fq, 600f, t0.id); g.WorldView.ForceSync(); for (int i = 0; i < 3; i++) yield return null; }
            if (t0.HasFire)
            {
                SetHour(world, 22.5f);
                var fp = t0.fire.pos;
                var members = sim.Members(t0.id);
                var keepAct = new Dictionary<int, (PersonAction a, Vec2 p)>();
                int n = 0;
                foreach (var q in members)
                {
                    if (!q.alive) continue;
                    keepAct[q.id] = (q.action, q.pos);
                    float ang = n * 0.9f; var at = fp + new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * (q.AgeYears < 9f ? 2.2f : 2.6f + (n % 3) * 1.6f);
                    if (!world.IsWalkable(at)) at = fp + new Vec2(2.5f, 0f);
                    q.pos = at;
                    if (q.AgeYears >= 2f && q.AgeYears < 9f) q.action = new PersonAction { kind = ActionKind.WarmUp, target = at, arrived = true, workMinutes = 120 };
                    else if (n % 3 == 1 && q.IsAdult) q.action = new PersonAction { kind = ActionKind.Sleep, target = at, arrived = true, workMinutes = 300 };
                    else q.action = new PersonAction { kind = ActionKind.WarmUp, target = at, arrived = true, workMinutes = 120 };
                    n++;
                }
                foreach (var a in world.animals) if (a.alive && a.species == Species.Dog && a.ownerTribe == t0.id) a.pos = fp + new Vec2(2.3f, 0.6f);
                g.Creatures.BeforeStep();
                for (int i = 0; i < 6; i++) yield return null;
                yield return new WaitForSecondsRealtime(1.5f);
                var f3 = new Vector3(fp.x, world.HeightAt(fp), fp.y);
                LookAt(cam, world, f3 + Vector3.up * 0.6f, f3 + new Vector3(5.5f, 2.4f, 4.5f));
                log.AppendLine($"66a: warm hands {CreatureView.WarmHands}, watchers {CreatureView.NightWatchers}, dozers {CreatureView.Dozers}");
                yield return Shot("66a_hands_to_fire");
                LookAt(cam, world, f3 + Vector3.up * 0.4f, f3 + new Vector3(-2.2f, 1.1f, 2.4f));
                yield return Shot("66a2_hands_close");
                // late: coals, and a shower of sparks as it is fed
                WorldView.TestCoals = true;
                for (int i = 0; i < 2; i++) yield return null;
                t0.fire.fuelMinutes += 60f;
                for (int i = 0; i < 8; i++) yield return null;
                LookAt(cam, world, f3 + Vector3.up * 0.4f, f3 + new Vector3(2.2f, 1.2f, 1.8f));
                log.AppendLine($"66b: coal beds {WorldView.CoalBeds}, spark bursts {WorldView.SparkBursts}");
                yield return Shot("66b_coals_and_sparks");
                WorldView.TestCoals = false;
                // the watch and the dozing children and the dogs, from a little way off
                LookAt(cam, world, f3 + Vector3.up * 0.5f, f3 + new Vector3(-7f, 3.2f, -6f));
                yield return Shot("66d_night_watch");
                // a damp morning: smoke creeping low
                SetHour(world, 7f);
                WorldView.TestLowSmoke = true;
                g.speedIndex = 1;
                yield return new WaitForSecondsRealtime(5f);
                g.speedIndex = 0;
                LookAt(cam, world, f3 + Vector3.up * 0.5f, f3 + new Vector3(9f, 2f, 7f));
                log.AppendLine($"66c: low smoke {WorldView.LowSmoke}");
                yield return Shot("66c_low_smoke_morning");
                WorldView.TestLowSmoke = false;
                foreach (var q in members) if (keepAct.TryGetValue(q.id, out var ka)) { q.action = ka.a; q.pos = ka.p; }
            }
            else log.AppendLine("66: no fire");

            // ---- 67: faces close up
            SetHour(world, 11f);
            Person adult = null, elder = null, child = null;
            foreach (var q in sim.people)
            {
                if (!q.alive) continue;
                if (adult == null && q.AgeYears >= 18f && q.AgeYears < 35f) adult = q;
                if (elder == null && q.AgeYears >= 40f) elder = q;
                if (child == null && q.AgeYears >= 4f && q.AgeYears < 10f) child = q;
            }
            elder ??= adult;
            var faces = new List<(Person p, string tag, Vector4 a, Vector4 b, Vector4 c)>
            {
                (adult, "67a_face_freckles_cold", new Vector4(1f, 0f, 0f, 0f), new Vector4(1f, 0.3f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f)),
                (adult, "67b_face_ochre_tattoo", new Vector4(0f, 0f, 1f, 1f), new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f)),
                (elder, "67c_face_age_grey", new Vector4(0f, 1f, 0f, 0f), new Vector4(0.2f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 0f)),
                (child, "67d_child_dirty_cheeks", new Vector4(0.5f, 0f, 0f, 0f), new Vector4(0.2f, 0f, 1f, 0f), new Vector4(0f, 0f, 0f, 0f)),
                (adult, "67e_sweat_dust_hands", new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 1f), new Vector4(1f, 0f, 1f, 0f)),
                (adult, "67f_face_plain", new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f)),
            };
            foreach (var (p, tag, A, B, C) in faces)
            {
                if (p == null) { log.AppendLine($"{tag}: nobody"); continue; }
                var keep = p.action;
                p.action = new PersonAction { kind = ActionKind.Idle, target = p.pos, arrived = true, workMinutes = 60 };
                CreatureView.TestFaceA = A; CreatureView.TestFaceB = B; CreatureView.TestFaceC = C;
                var pw = WorldView.ToWorld(world, p.pos, 0f);
                cam.transform.position = pw + new Vector3(2f, 1.6f, 2f);
                for (int i = 0; i < 4; i++) yield return null;
                if (g.Creatures.HeadOf(p.id, out var hp, out var hf))
                {
                    hp += Vector3.up * 0.06f;
                    bool body = tag.StartsWith("67e");
                    var side = Vector3.Cross(Vector3.up, hf).normalized;
                    var from = body ? hp + hf * 1.9f + side * 0.6f - Vector3.up * 0.4f : hp + hf * 0.62f + side * 0.18f;
                    LookAt(cam, world, body ? hp - Vector3.up * 0.7f : hp, from);
                    float fov = cam.fieldOfView; cam.fieldOfView = body ? 50f : 40f;
                    for (int i = 0; i < 2; i++) yield return null;
                    log.AppendLine($"{tag}: {g.Creatures.FaceReport(p.id)}");
                    yield return Shot(tag);
                    cam.fieldOfView = fov;
                }
                p.action = keep;
            }
            CreatureView.TestFaceA = CreatureView.TestFaceB = CreatureView.TestFaceC = -Vector4.one;

            world.minute = keepMin; world.raining = keepRain; world.wet = keepWet; world.fog = keepFog;
            for (int i = 0; i < 2; i++) yield return null;
        }

        /// <summary>Every everyday scene AgeLife built for the town of this age, each from close by, in one grid image.</summary>
        IEnumerator AgeGrid(EvolutionGame g, Camera cam, string tag, int lo, int hi, int maxTiles = 12)
        {
            var world = g.Sim.world;
            AgeLife.TestAll = true;
            // wait for AgeLife to rebuild for this age (it checks once a second)
            for (int w = 0; w < 30; w++)
            {
                yield return new WaitForSecondsRealtime(1f);
                var al0 = AgeLife.Instance;
                if (al0 != null && al0.Scenes.Any(v => v != null && v.go != null && v.lo >= lo && v.lo <= hi)) break;
            }
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            float fov0 = cam.fieldOfView; cam.fieldOfView = 55f;
            var al = AgeLife.Instance;
            if (al == null || al.Scenes.Count == 0) { log.AppendLine($"agelife {tag}: no scenes (built {AgeLife.Built})"); AgeLife.TestAll = false; yield break; }
            // only the scenes new in this age (the older ones were seen in the grids before)
            var scenes = al.Scenes.Where(v => v.lo >= lo && v.lo <= hi && !v.name.Contains("oil lamps ") && !v.name.Contains("chimney smoke ")).ToList();
            if (scenes.Count > maxTiles) scenes = scenes.GetRange(0, maxTiles);
            if (scenes.Count == 0) { log.AppendLine($"agelife {tag}: no scenes of ages {lo}-{hi} (built {AgeLife.Built})"); AgeLife.TestAll = false; cam.fieldOfView = fov0; yield break; }
            const int tw = 480, th = 270, cols = 5;
            int rows = (scenes.Count + cols - 1) / cols;
            var grid = new Texture2D(tw * cols, th * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(tw, th, 24);
            var names = new System.Text.StringBuilder();
            for (int i = 0; i < scenes.Count; i++)
            {
                var v = scenes[i];
                if (v == null || v.go == null) { names.AppendLine($"  [{i / cols},{i % cols}] (rebuilt away)"); continue; }
                // from the south-east, at the scene's own viewing distance
                Vector3 look = v.look, dir = new Vector3(-0.62f, 0f, -0.78f);
                // things that move along a street: look at where they are now
                var dr = v.go.GetComponentInChildren<Driver>(); if (dr != null) look = dr.transform.position + Vector3.up * 1.2f;
                if (float.IsNaN(look.x + look.y + look.z) || Mathf.Abs(look.x) > 1e5f || Mathf.Abs(look.z) > 1e5f) { names.AppendLine($"  {v.name}: bad position {look}"); continue; }
                Vector3 from = look - dir * v.view * 0.6f + Vector3.up * v.view * 0.25f;
                LookAt(cam, world, look, from);
                Debug.Log($"[VT] tile {tag} {v.name} look {look} from {cam.transform.position}");
                v.go.SetActive(true);
                yield return null;
                v.go.SetActive(true);
                if (!skipping)
                {
                    yield return new WaitForEndOfFrame();
                    var full = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(full, rt);
                    Destroy(full);
                    var keep = RenderTexture.active; RenderTexture.active = rt;
                    grid.ReadPixels(new Rect(0, 0, tw, th), (i % cols) * tw, (rows - 1 - i / cols) * th);
                    RenderTexture.active = keep;
                }
                if (v.go == null) continue;
                names.AppendLine($"  [{i / cols},{i % cols}] {v.name} active {v.go.activeInHierarchy} at {v.at} renderers {v.go.GetComponentsInChildren<Renderer>().Length}");
            }
            if (!skipping)
            {
                grid.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"70_agelife_{tag}.png"), grid.EncodeToPNG());
            }
            Destroy(grid); rt.Release();
            log.AppendLine($"agelife {tag}: {scenes.Count} scenes of {AgeLife.Built} built, shown {AgeLife.Shown}\n{names}");
            File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
            AgeLife.TestAll = false; cam.fieldOfView = fov0;
        }
    }
}
