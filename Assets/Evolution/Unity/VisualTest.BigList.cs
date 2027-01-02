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

        /// <summary>"-evobigpart 1|2": which half of the big list this machine takes (0: all).</summary>
        static int BigPart => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-evobigpart") is int i && i >= 0 && i + 1 < System.Environment.GetCommandLineArgs().Length ? int.Parse(System.Environment.GetCommandLineArgs()[i + 1]) : 0;

        IEnumerator BigListShots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            long keepMin = world.minute; bool keepRain = world.raining; float keepWet = world.wet, keepFog = world.fog;
            world.raining = false; world.storm = false; world.fog = 0f;
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            Vec2 home = anchor.pos;
            Vector3 eye = new Vector3(home.x, world.HeightAt(home) + 30f, home.y);      // above the trees for the sky

            if (BigPart != 2) {      // (the big list is split over two machines: 1 = the sky to the faces, 2 = the later rounds)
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
            { var c = new Vector3(carcass.pos.x, world.HeightAt(carcass.pos) + 0.3f, carcass.pos.y); LookAt(cam, world, c, c + new Vector3(1.4f, 0.8f, 1.2f)); yield return new WaitForSecondsRealtime(3f); log.AppendLine($"65h: flies {Wonders.Flies}"); yield return Shot("65h_flies_at_carcass"); }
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
                if (Wonders.FirstKing != null) { var kq = Wonders.FirstKing.position; LookAt(cam, world, kq, kq + new Vector3(2.6f, 0.5f, 2.1f)); for (int i = 0; i < 2; i++) yield return null; kq = Wonders.FirstKing.position; LookAt(cam, world, kq, kq + new Vector3(2.6f, 0.5f, 2.1f)); }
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
                if (walker != null) { var wp = WorldView.ToWorld(world, walker.pos, 0f); LookAt(cam, world, wp, wp + new Vector3(3.5f, 5.5f, 3f)); }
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
                for (int i = 0; i < 3; i++) yield return null;
                log.AppendLine($"66a: warm hands {CreatureView.WarmHands} ({CreatureView.WarmWhy}), watchers {CreatureView.NightWatchers}, dozers {CreatureView.Dozers}, fires {world.fires.Count}");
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
            }

            if (BigPart != 1)
            {
                yield return Round2Shots(g, cam, anchor);
                yield return Round3Shots(g, cam, anchor);
                yield return Round4Shots(g, cam, anchor);
                yield return Round5Shots(g, cam, anchor);
                yield return Round6Shots(g, cam, anchor);
                yield return Round7Shots(g, cam, anchor);
            }

            world.minute = keepMin; world.raining = keepRain; world.wet = keepWet; world.fog = keepFog;
            for (int i = 0; i < 2; i++) yield return null;
        }


        /// <summary>Round 2: musicians at the feast, the holy stones, a memorial and a raided camp, an eagle's stoop,
        /// a she-bear with cubs, wild horses running, and the watcher's big-moments jump.</summary>
        IEnumerator Round2Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            var village = g.WorldView.GetComponent<VillageView>();
            // ---- 68a: musicians at the feast
            SetHour(world, 17.3f);
            Vec2 fp = t0.HasFire ? t0.fire.pos : t0.home;
            var folk = sim.Members(t0.id).Where(q => q.alive && q.AgeYears >= 12f).ToList();
            var keep = folk.ToDictionary(q => q.id, q => (q.action, q.pos));
            for (int i = 0; i < folk.Count; i++)
            {
                var q = folk[i]; bool plays = i < 2;
                float ang = i * 1.1f;
                var at = fp + (plays ? new Vec2(4.5f + i * 1.4f, 1.5f) : new Vec2(Mathf.Cos(ang), Mathf.Sin(ang)) * 3f);
                if (!world.IsWalkable(at)) at = fp + new Vec2(3f, 0f);
                q.pos = at;
                q.action = new PersonAction { kind = ActionKind.Dance, target = at, arrived = true, workMinutes = 120, reason = plays ? Simulation.MusicThought(i == 0 ? Era.OldStoneAge : t0.era) : "Dance!" };
            }
            g.Creatures.BeforeStep();
            for (int i = 0; i < 6; i++) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            var fw = new Vector3(fp.x, world.HeightAt(fp), fp.y);
            LookAt(cam, world, fw + new Vector3(4.5f, 0.8f, 1.5f), fw + new Vector3(9f, 2.2f, 6f));
            log.AppendLine($"68a: musicians playing {CreatureView.Playing}");
            yield return Shot("68a_musicians_feast");
            foreach (var q in folk) if (keep.TryGetValue(q.id, out var k)) { q.action = k.action; q.pos = k.pos; }

            // ---- 68b: the holy stones on the high ground
            SetHour(world, 7.5f);
            Simulation.TestHoly = true;
            var holy = sim.HolyPlace(t0);
            village?.ForceUpdate();
            for (int i = 0; i < 3; i++) yield return null;
            if (holy.HasValue)
            {
                var h = new Vector3(holy.Value.x, world.HeightAt(holy.Value), holy.Value.y);
                LookAt(cam, world, h + Vector3.up * 1.2f, h + new Vector3(12f, 5f, 9f));
                log.AppendLine($"68b: holy place at {holy.Value.x:0},{holy.Value.y:0}");
                yield return Shot("68b_holy_stones_dawn");
            }
            else log.AppendLine("68b: no holy place");
            Simulation.TestHoly = false;

            // ---- 68c: a memorial stone, and a camp still smoking after a raid
            SetHour(world, 14f);
            if (t0.memorials == null) t0.memorials = new List<Memorial>();
            var mem = new Memorial { pos = t0.home + new Vec2(-9f, 8f), year = world.Year, what = "the war" };
            if (!world.IsWalkable(mem.pos)) mem.pos = t0.home + new Vec2(8f, 9f);
            t0.memorials.Add(mem);
            int keepRaid = t0.raidedDay; t0.raidedDay = world.Day;
            village?.ForceUpdate();
            for (int i = 0; i < 4; i++) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            var mw = new Vector3(mem.pos.x, world.HeightAt(mem.pos), mem.pos.y);
            LookAt(cam, world, mw + Vector3.up * 1f, mw + new Vector3(3.5f, 1.8f, -4f));
            log.AppendLine($"68c: memorials {VillageView.MemorialsShown}, raid fires {VillageView.RaidFires}");
            yield return Shot("68c_memorial_stone");
            var rp = t0.home + new Vec2(7f + t0.id % 3, -5f);
            var rw = new Vector3(rp.x, world.HeightAt(rp), rp.y);
            LookAt(cam, world, rw + Vector3.up * 1.5f, rw + new Vector3(8f, 4f, 7f));
            yield return Shot("68d_after_the_raid");
            t0.memorials.Remove(mem); t0.raidedDay = keepRaid;
            village?.ForceUpdate();

            // ---- 68e: an eagle stooping
            SetHour(world, 12f);
            Birds.TestStoop = true; Birds.StoopAt = Vector3.zero;
            g.speedIndex = 1;
            float until = Time.realtimeSinceStartup + 14f;
            while (Time.realtimeSinceStartup < until && (Birds.StoopAt == Vector3.zero || Birds.StoopAt.y - world.HeightAt(new Vec2(Birds.StoopAt.x, Birds.StoopAt.z)) > 10f)) yield return null;
            g.speedIndex = 0;
            if (Birds.StoopAt != Vector3.zero) { var e = Birds.StoopAt; LookAt(cam, world, e, e + new Vector3(5f, -0.5f, 4f)); for (int i = 0; i < 2; i++) yield return null; yield return Shot("68e_eagle_stoop"); }
            log.AppendLine($"68e: stoop frames {Birds.Stoops}");

            // ---- 68f: a she-bear and her cubs
            CreatureView.TestCubs = true;
            var bear = world.animals.FirstOrDefault(a => a.alive && a.species == Species.Bear && a.id % 2 == 0);
            if (bear != null)
            {
                var bw = new Vector3(bear.pos.x, world.HeightAt(bear.pos), bear.pos.y);
                cam.transform.position = bw + new Vector3(10f, 4f, 8f);
                for (int i = 0; i < 4; i++) yield return null;
                g.speedIndex = 1; yield return new WaitForSecondsRealtime(1.5f); g.speedIndex = 0;
                if (g.Creatures.BeastAt(bear.id, out var ba)) bw = ba;
                LookAt(cam, world, bw + Vector3.up * 0.6f, bw + new Vector3(4.5f, 3.2f, 4f));
                log.AppendLine($"68f: cubs {CreatureView.Cubs}");
                yield return Shot("68f_bear_cubs");
            }
            else log.AppendLine("68f: no she-bear");
            CreatureView.TestCubs = false;

            // ---- 68g: wild horses running
            var horse = world.animals.FirstOrDefault(a => a.alive && a.species == Species.Horse && a.ownerTribe < 0);
            if (horse != null)
            {
                var dir = new Vec2(1f, 0.3f).Normalized;
                foreach (var a in world.animals) if (a.alive && a.herd == horse.herd) { a.target = a.pos + dir * 260f; a.fleeUntil = (int)world.minute + 30; }
                var hw0 = new Vector3(horse.pos.x, world.HeightAt(horse.pos), horse.pos.y);
                cam.transform.position = hw0 + new Vector3(0f, 8f, 20f);
                for (int i = 0; i < 4; i++) yield return null;
                g.speedIndex = 1; yield return new WaitForSecondsRealtime(0.8f); g.speedIndex = 0;
                log.AppendLine($"68g: horse drawn {g.Creatures.BeastAt(horse.id, out _)}, runs {sim.HorseRuns}");
                var hw = new Vector3(horse.pos.x, world.HeightAt(horse.pos), horse.pos.y);
                if (g.Creatures.BeastAt(horse.id, out var ha)) hw = ha;
                LookAt(cam, world, hw + Vector3.up * 0.8f, hw + new Vector3(8f, 2.5f, 8f));
                yield return Shot("68g_wild_horses_run");
            }
            else log.AppendLine("68g: no wild horses");

            // ---- 68h: the watcher's jump to big moments
            g.UI.NextMoment();
            log.AppendLine($"68h: moment jumps {ObserverUI.MomentJumps}, chronicle {sim.chronicle.entries.Count}");
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; }
        }


        /// <summary>Round 3: a chief's band and a crown, a coronation crowd, someone showing the wheel, the caravans
        /// of each age on their roads.</summary>
        IEnumerator Round3Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            var keepRule = t0.rule; int keepLeader = t0.leaderId;
            var folk = sim.Members(t0.id).Where(q => q.alive && q.AgeYears >= 6f).ToList();
            var leader = folk.FirstOrDefault(q => q.IsAdult) ?? anchor;
            var keep = folk.ToDictionary(q => q.id, q => (q.action, q.pos));
            SetHour(world, 11f);
            // ---- 69a/b: insignia close up
            foreach (var (rule, tag) in new[] { (Rule.Chiefdom, "69a_chief_band"), (Rule.Kingdom, "69b_crown") })
            {
                t0.rule = rule; t0.leaderId = leader.id;
                leader.action = new PersonAction { kind = ActionKind.Idle, target = leader.pos, arrived = true, workMinutes = 60 };
                for (int i = 0; i < 4; i++) yield return null;
                if (g.Creatures.HeadOf(leader.id, out var hp, out var hf))
                {
                    var side = Vector3.Cross(Vector3.up, hf).normalized;
                    LookAt(cam, world, hp + Vector3.up * 0.05f, hp + hf * 0.9f + side * 0.35f + Vector3.up * 0.15f);
                    for (int i = 0; i < 2; i++) yield return null;
                    log.AppendLine($"{tag}: crowns {CreatureView.Crowns}, chief bands {CreatureView.ChiefBands}");
                    yield return Shot(tag);
                }
            }
            // ---- 69c: the crowd at a coronation
            var centre = t0.home + new Vec2(0f, 3.5f);
            if (!world.IsWalkable(centre)) centre = leader.pos;
            for (int i = 0; i < folk.Count; i++)
            {
                var q = folk[i];
                if (q == leader) { q.pos = centre; q.action = new PersonAction { kind = ActionKind.Socialize, target = centre, arrived = true, workMinutes = 60, reason = "Before you all, I take the crown." }; continue; }
                float a = (i * 2.399f) % 3.14f + 3.3f;
                var at = centre + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (4f + (i % 4) * 1.1f);
                if (!world.IsWalkable(at)) at = centre + new Vec2(3f, -3f);
                q.pos = at; q.action = new PersonAction { kind = ActionKind.Socialize, target = at, arrived = true, workMinutes = 60, other = leader, reason = $"Long live {leader.name}!" };
            }
            g.Creatures.BeforeStep();
            for (int i = 0; i < 6; i++) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            var cw = new Vector3(centre.x, world.HeightAt(centre), centre.y);
            // from the side away from the cave rock: the first direction with open ground all the way to the camera
            Vector3 from = cw + new Vector3(0f, 3.5f, -11f);
            var cave = world.caveEntrance;
            for (int k = 0; k < 12; k++)
            {
                float ang = k * 0.5236f; var d = new Vec2(Mathf.Cos(ang), Mathf.Sin(ang));
                bool open = Vec2.Dist(centre + d * 11f, cave) > 14f;
                for (float x = 2f; x <= 11f && open; x += 1f) open = world.HeightAt(centre + d * x) < cw.y + 0.8f + x * 0.25f;
                if (open) { from = new Vector3(centre.x + d.x * 11f, cw.y + 3.5f, centre.y + d.y * 11f); break; }
            }
            LookAt(cam, world, cw + Vector3.up * 1.2f, from);
            yield return Shot("69c_coronation");
            // ---- 69d: showing the wheel
            t0.rule = keepRule; t0.leaderId = keepLeader;
            var finder = folk.FirstOrDefault(q => q.IsAdult && q != leader) ?? leader;
            var sh = sim.TestShowing(finder, Idea.Wheel);
            var spot = finder.pos;
            for (int i = 0; i < folk.Count; i++)
            {
                var q = folk[i];
                if (q == finder) { q.action = new PersonAction { kind = ActionKind.Socialize, target = spot, arrived = true, workMinutes = 60, reason = "Look, all of you! See how it rolls? Round and round!" }; continue; }
                float a = i * 1.3f;
                var at = spot + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (2.4f + (i % 3) * 0.7f);
                if (!world.IsWalkable(at)) at = spot + new Vec2(2.5f, 0f);
                q.pos = at; q.action = new PersonAction { kind = ActionKind.Socialize, target = at, arrived = true, workMinutes = 60, other = finder, reason = $"{finder.name} has found something new! Show us!" };
            }
            g.Creatures.BeforeStep();
            for (int i = 0; i < 6; i++) yield return null;
            var sw = new Vector3(spot.x, world.HeightAt(spot), spot.y);
            LookAt(cam, world, sw + Vector3.up * 0.8f, sw + new Vector3(4.5f, 2.2f, 4f));
            for (int i = 0; i < 2; i++) yield return null;
            log.AppendLine($"69d: showing {(sh != null)}, props {CreatureView.ShowProps}, held {sim.ShowingsHeld}");
            yield return Shot("69d_showing_the_wheel");
            sim.showings.Clear();
            foreach (var q in folk) if (keep.TryGetValue(q.id, out var k)) { q.action = k.action; q.pos = k.pos; }
            // ---- 69e-h: caravans of each age on their roads, on open ground near the camp
            var cvs = Caravans.Instance;
            if (cvs != null)
            {
                // open dry ground for 400 m in some direction from near the camp
                Vec2 a0 = t0.home, b0 = t0.home;
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * 0.3927f; var d = new Vec2(Mathf.Cos(ang), Mathf.Sin(ang));
                    var s0 = t0.home + d * 50f; bool dry = true;
                    for (float x = 0f; x <= 420f && dry; x += 8f) dry = !world.IsWaterAt(s0 + d * x);
                    if (dry) { a0 = s0; b0 = s0 + d * 420f; break; }
                }
                string[] tags = { "69e_porters_track", "69f_pack_horses", "69g_wagon_cobbles", "69h_lorry_asphalt" };
                Era[] eras = { Era.NewStoneAge, Era.BronzeAge, Era.Industry, Era.Modern };
                for (int st = 0; st < 4; st++)
                {
                    var cpos = cvs.TestCaravan(a0, b0, eras[st], st);
                    for (int i = 0; i < 4; i++) yield return null;
                    if (cpos == Vector3.zero) { log.AppendLine($"{tags[st]}: no road (water?)"); continue; }
                    LookAt(cam, world, cpos + Vector3.up * 1.2f, cpos + new Vector3(st == 3 ? 12f : 7f, st == 3 ? 4f : 2.6f, st == 3 ? 9f : 6f));
                    for (int i = 0; i < 2; i++) yield return null;
                    log.AppendLine($"{tags[st]}: caravans {Caravans.Shown}");
                    yield return Shot(tags[st]);
                    cvs.TestClear();
                }
            }
            log.AppendLine($"69: songs {AudioManager.Songs}, claps {AudioManager.Claps}, cheers {AudioManager.Cheers}");
        }


        /// <summary>Round 4: the shrine and the temple at the holy place, in rain; a statue and a monument; the fever
        /// shelter; a sea wall; new land at a river mouth and mud after a flood; faces and necklaces; rain splashing.</summary>
        IEnumerator Round4Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            var village = g.WorldView.GetComponent<VillageView>();
            SetHour(world, 10.5f);
            Simulation.TestHoly = true;
            var holy = sim.HolyPlace(t0);
            if (holy.HasValue)
            {
                var hw = new Vector3(holy.Value.x, world.HeightAt(holy.Value), holy.Value.y);
                foreach (var (stage, tag) in new[] { (1, "70a_shrine"), (2, "70b_temple") })
                {
                    Simulation.TestShrine = stage;
                    village?.ForceUpdate();
                    for (int i = 0; i < 3; i++) yield return null;
                    LookAt(cam, world, hw + Vector3.up * 2f, hw + new Vector3(13f, 5f, 10f));
                    for (int i = 0; i < 2; i++) yield return null;
                    log.AppendLine($"{tag}: shrines {VillageView.ShrinesShown}");
                    yield return Shot(tag);
                }
                // the temple in the rain: wet stone, splashes on the ground
                world.raining = true; world.wet = 1f; WorldView.TestSplash = true;
                for (int i = 0; i < 20; i++) yield return null;
                LookAt(cam, world, hw + Vector3.up * 2f, hw + new Vector3(9f, 2.2f, 7f));
                for (int i = 0; i < 4; i++) yield return null;
                log.AppendLine($"70c: splashes {WorldView.Splashes}, wet {Shader.GetGlobalFloat("_EvoWet"):0.00}");
                yield return Shot("70c_temple_in_rain");
                world.raining = false; world.wet = 0f; WorldView.TestSplash = false;
                Simulation.TestShrine = -1;
            }
            Simulation.TestHoly = false;
            // a statue and a monument by the camp
            t0.statues ??= new System.Collections.Generic.List<Statue>();
            var keepStatues = new System.Collections.Generic.List<Statue>(t0.statues);
            var sp = t0.home + new Vec2(-10f, -8f); if (!world.IsWalkable(sp)) sp = t0.home + new Vec2(10f, 8f);
            var mp = sp + new Vec2(5f, 2f);
            t0.statues.Add(new Statue { pos = sp, year = world.Year, name = anchor.name, title = "the Wise", female = anchor.sex == Sex.Female, personId = anchor.id });
            t0.statues.Add(new Statue { pos = mp, year = world.Year, title = "the first flight", monument = true });
            village?.ForceUpdate();
            for (int i = 0; i < 4; i++) yield return null;
            var sw = new Vector3(sp.x, world.HeightAt(sp), sp.y);
            LookAt(cam, world, sw + Vector3.up * 2f, sw + new Vector3(4f, 2.4f, -5f));
            for (int i = 0; i < 2; i++) yield return null;
            log.AppendLine($"70d: statues {VillageView.StatuesShown}");
            yield return Shot("70d_statue_and_monument");
            t0.statues = keepStatues;
            // the fever shelter
            Simulation.TestFever = true;
            village?.ForceUpdate();
            for (int i = 0; i < 3; i++) yield return null;
            var hut = sim.SickHut(t0); var huw = new Vector3(hut.x, world.HeightAt(hut), hut.y);
            LookAt(cam, world, huw + Vector3.up * 0.8f, huw + new Vector3(5f, 2.2f, -5.5f));
            for (int i = 0; i < 2; i++) yield return null;
            log.AppendLine($"70e: fever shelters {VillageView.FeverShelters}");
            yield return Shot("70e_fever_shelter");
            Simulation.TestFever = false;
            // a sea wall
            t0.seawall = true;
            village?.ForceUpdate();
            for (int i = 0; i < 3; i++) yield return null;
            log.AppendLine($"70f: sea wall pieces {VillageView.SeaWallPieces}");
            if (VillageView.SeaWallPieces > 0)
            {
                // the nearest shore from home
                Vec2 shore = t0.home;
                for (int k = 0; k < 36 && shore.x == t0.home.x; k++) { var d = new Vec2(Mathf.Cos(k * 0.1745f), Mathf.Sin(k * 0.1745f)); for (float r = 20f; r < 700f; r += 6f) if (world.IsWaterAt(t0.home + d * r)) { shore = t0.home + d * (r - 5f); break; } }
                var shw = new Vector3(shore.x, world.HeightAt(shore), shore.y);
                LookAt(cam, world, shw + Vector3.up * 1.5f, shw + new Vector3(-14f, 7f, -10f));
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("70f_sea_wall");
            }
            t0.seawall = false;
            village?.ForceUpdate();
            // new land at a river mouth, and mud and logs after a flood
            if (world.rivers.Count > 0)
            {
                WorldView.TestFloods = 7;
                int keepFloodDay = world.lastFloodDay; world.lastFloodDay = world.Day;
                for (int i = 0; i < 3; i++) yield return null;
                var rv = world.rivers[0]; var m = rv.path[rv.path.Count - 1];
                var mw = new Vector3(m.x, World.SeaLevel, m.y);
                var dir3 = new Vector3(m.x - rv.path[rv.path.Count - 4].x, 0, m.y - rv.path[rv.path.Count - 4].y).normalized;
                LookAt(cam, world, mw + dir3 * 30f, mw - dir3 * 10f + Vector3.up * 14f + Vector3.Cross(Vector3.up, dir3) * 20f);
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"70g: delta banks {WorldView.DeltaBanks}, silt {WorldView.SiltPieces}");
                yield return Shot("70g_river_delta");
                var mm = WorldView.SiltPieces > 0 ? WorldView.FirstSilt : new Vector3(rv.path[rv.path.Count / 2].x, 0f, rv.path[rv.path.Count / 2].y);
                if (WorldView.SiltPieces == 0) mm.y = world.HeightAt(new Vec2(mm.x, mm.z));
                LookAt(cam, world, mm, mm + new Vector3(9f, 4.5f, 7f));
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("70h_after_the_flood");
                WorldView.TestFloods = -1; world.lastFloodDay = keepFloodDay;
            }
            // faces side by side, and necklaces
            SetHour(world, 11f);
            var folk = sim.Members(t0.id).Where(q => q.alive && q.AgeYears >= 12f).Take(4).ToList();
            var keep = folk.ToDictionary(q => q.id, q => (q.action, q.pos));
            var c0 = anchor.pos;
            for (int i = 0; i < folk.Count; i++)
            {
                var at = c0 + new Vec2(i * 0.9f - folk.Count * 0.45f, 0f);
                folk[i].pos = at; folk[i].action = new PersonAction { kind = ActionKind.Idle, target = at, arrived = true, workMinutes = 60 };
            }
            g.Creatures.BeforeStep();
            for (int i = 0; i < 4; i++) yield return null;
            foreach (var q in folk) g.Creatures.TestTurnPerson(q.id, new Vector3(0, 0, -1));
            for (int i = 0; i < 3; i++) yield return null;
            var fw = new Vector3(c0.x, world.HeightAt(c0) + 1.5f, c0.y);
            LookAt(cam, world, fw, fw + new Vector3(0f, 0.1f, -2.6f));
            for (int i = 0; i < 2; i++) yield return null;
            log.AppendLine($"70i: heads shaped {CreatureView.HeadsShaped}, necklaces {CreatureView.Necklaces}");
            yield return Shot("70i_faces_and_necklaces");
            foreach (var q in folk) if (keep.TryGetValue(q.id, out var k)) { q.action = k.action; q.pos = k.pos; }
        }

        IEnumerator Round5Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            var village = g.WorldView.GetComponent<VillageView>();
            SetHour(world, 10f);
            // a river that cut through its bend in a flood: the old loop is a still lake now
            {
                bool cut = false; var rng = new Rng(77);
                foreach (float lim in new[] { 0.72f, 0.85f, 0.93f }) for (int r = 0; r < world.rivers.Count && !cut; r++) if (!world.rivers[r].still) cut = world.CutMeander(r, rng, lim);
                log.AppendLine($"71a: river cut {cut}, cuts {world.riverCuts.Count}");
                if (cut)
                {
                    for (int i = 0; i < 6; i++) yield return null;
                    var lc = world.lastCut; var lw = new Vector3(lc.x, world.HeightAt(lc), lc.y);
                    LookAt(cam, world, lw, lw + new Vector3(60f, 75f, -70f));
                    for (int i = 0; i < 3; i++) yield return null;
                    log.AppendLine($"71a: land rebuilds {WorldView.LandRebuilds}");
                    yield return Shot("71a_river_cut_oxbow");
                }
            }
            // an army on the march, then the battle
            {
                Vec2 from = t0.home + new Vec2(-40f, 0f), to = t0.home + new Vec2(120f, 0f);
                for (int k = 0; k < 16; k++)
                {
                    var d = new Vec2(Mathf.Cos(k * 0.3927f), Mathf.Sin(k * 0.3927f));
                    bool dry = true; for (float r = 0f; r <= 200f && dry; r += 10f) dry = world.IsWalkable(t0.home + d * (r - 40f));
                    if (dry) { from = t0.home - d * 40f; to = t0.home + d * 160f; break; }
                }
                foreach (var (phase, tag, era) in new[] { (0, "71b_army_marching", Era.BronzeAge), (1, "71c_battle", Era.IronAge) })
                {
                    var c = sim.TestCampaign(from, to, era, phase);
                    for (int i = 0; i < 6; i++) yield return null;
                    var p = sim.CampaignPos(c); var pw = new Vector3(p.x, world.HeightAt(p), p.y);
                    var dir = new Vector3(to.x - from.x, 0, to.y - from.y).normalized;
                    var side = Vector3.Cross(Vector3.up, dir);
                    LookAt(cam, world, pw + Vector3.up * 1.2f, pw + side * 14f + dir * 6f + Vector3.up * 5f);
                    for (int i = 0; i < 6; i++) yield return null;
                    log.AppendLine($"{tag}: marching {Armies.Marching}, fighting {Armies.Fighting}");
                    yield return Shot(tag);
                }
                sim.campaigns.Clear();
                for (int i = 0; i < 3; i++) yield return null;
            }
            // walls: first a palisade, then stone walls and towers
            foreach (var (w, tag) in new[] { (1, "71d_palisade"), (2, "71e_stone_walls") })
            {
                Simulation.TestWalls = w;
                village?.ForceUpdate();
                for (int i = 0; i < 4; i++) yield return null;
                var hw = new Vector3(t0.home.x, world.HeightAt(t0.home), t0.home.y);
                LookAt(cam, world, hw + Vector3.up * 2f, hw + new Vector3(30f, 48f, -28f));
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"{tag}: wall pieces {VillageView.WallPieces}");
                yield return Shot(tag);
            }
            Simulation.TestWalls = -1;
            // a castle on the high ground
            Simulation.TestCastle = true;
            village?.ForceUpdate();
            for (int i = 0; i < 4; i++) yield return null;
            log.AppendLine($"71f: castles {VillageView.Castles}");
            if (VillageView.Castles > 0)
            {
                var ca = VillageView.CastleAt;
                LookAt(cam, world, ca + Vector3.up * 6f, ca + new Vector3(45f, 20f, -40f));
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("71f_castle");
            }
            Simulation.TestCastle = false;
            // the farmyard: hens about the huts, a stable by the pen
            VillageView.TestYard = true;
            village?.ForceUpdate();
            for (int i = 0; i < 30; i++) yield return null;
            {
                var hen0 = Object.FindFirstObjectByType<Pecker>();
                var yw = hen0 != null ? hen0.transform.position : VillageView.HenAt;      // where a hen is now (they wander)
                LookAt(cam, world, yw + Vector3.up * 0.25f, yw + new Vector3(0.9f, 1.4f, -1.1f));
                for (int i = 0; i < 4; i++) yield return null;
                log.AppendLine($"71g: hens {VillageView.Hens}, stables {VillageView.Stables}");
                yield return Shot("71g_hens");
                var st = t0.home + new Vec2(30f, 30f); var stw = new Vector3(st.x, world.HeightAt(st), st.y);
                LookAt(cam, world, stw + Vector3.up * 1.5f, stw + new Vector3(3f, 5f, -10f));
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot("71h_stable");
            }
            VillageView.TestYard = false;
            village?.ForceUpdate();
            // long-bred herds: smaller, many-coloured
            {
                int keepBreed = t0.breedYears; t0.breedYears = 40;
                var herd = world.animals.FirstOrDefault(a => a.alive && a.ownerTribe == t0.id && a.species != Species.Dog);
                // no herd of their own yet: lend them the nearest wild horses for the picture
                var lent = new System.Collections.Generic.List<Animal>();
                if (herd == null)
                {
                    foreach (var a in world.animals.Where(a => a.alive && a.species == Species.Horse && a.ownerTribe < 0).OrderBy(a => Vec2.SqrDist(a.pos, t0.home)).Take(5)) { a.ownerTribe = t0.id; lent.Add(a); }
                    herd = lent.FirstOrDefault();
                    if (herd != null) foreach (var a in lent) a.pos = herd.pos + new Vec2(Random.Range(-4f, 4f), Random.Range(-4f, 4f));
                }
                log.AppendLine($"71i: bred herd {(herd != null ? herd.species.ToString() : "none")}");
                if (herd != null)
                {
                    for (int i = 0; i < 6; i++) yield return null;
                    var aw = new Vector3(herd.pos.x, world.HeightAt(herd.pos), herd.pos.y);
                    LookAt(cam, world, aw + Vector3.up * 0.8f, aw + new Vector3(7f, 9f, -7f));
                    for (int i = 0; i < 2; i++) yield return null;
                    yield return Shot("71i_bred_herd");
                }
                foreach (var a in lent) a.ownerTribe = -1;
                t0.breedYears = keepBreed;
            }
            for (int i = 0; i < 2; i++) yield return null;
        }

        IEnumerator Round6Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            var village = g.WorldView.GetComponent<VillageView>();
            SetHour(world, 15f);
            // a siege: the camp before the stone walls, then the assault with ladders and the ram
            Simulation.TestWalls = 2;
            village?.ForceUpdate();
            for (int i = 0; i < 4; i++) yield return null;
            Vec2 from = t0.home + new Vec2(-300f, 0f);
            for (int k = 0; k < 16; k++)
            {
                var d = new Vec2(Mathf.Cos(k * 0.3927f), Mathf.Sin(k * 0.3927f));
                bool dry = true; for (float r = 20f; r <= 120f && dry; r += 10f) dry = world.IsWalkable(t0.home + d * r);
                if (dry) { from = t0.home + d * 300f; break; }
            }
            foreach (var (assault, tag) in new[] { (false, "72a_siege_camp"), (true, "72b_siege_assault") })
            {
                var c = sim.TestSiege(t0, from, Era.IronAge, assault);
                for (int i = 0; i < 8; i++) yield return null;
                var dir = (t0.home - from).Normalized; var side = new Vec2(-dir.y, dir.x);
                var wall = t0.home - dir * sim.WallRadius(t0);
                var look = assault ? wall - dir * 2f : c.to - dir * 6f;
                var lw = new Vector3(look.x, world.HeightAt(look) + 1.5f, look.y);
                var eye = assault ? look - dir * 12f + side * 8f : look - dir * 22f + side * 14f;
                LookAt(cam, world, lw, new Vector3(eye.x, Mathf.Max(world.HeightAt(eye), lw.y) + (assault ? 6f : 10f), eye.y));
                for (int i = 0; i < 4; i++) yield return null;
                log.AppendLine($"{tag}: besieging {Armies.Besieging}, fighting {Armies.Fighting}, tents {Armies.Tents}, ladders {Armies.Ladders}, rams {Armies.Rams}");
                yield return Shot(tag);
            }
            sim.campaigns.Clear();
            // the town that fell: burning at dusk
            SetHour(world, 19.3f);
            VillageView.TestFallen = true;
            village?.ForceUpdate();
            for (int i = 0; i < 6; i++) yield return null;
            {
                var hw = new Vector3(t0.home.x, world.HeightAt(t0.home), t0.home.y);
                var ce = t0.home + new Vec2(30f, -28f);
                LookAt(cam, world, hw + Vector3.up * 3f, new Vector3(ce.x, Mathf.Max(world.HeightAt(ce), hw.y) + 20f, ce.y));
                for (int i = 0; i < 4; i++) yield return null;
                log.AppendLine($"72c: burning {VillageView.Burning}");
                yield return Shot("72c_town_burning");
            }
            VillageView.TestFallen = false; Simulation.TestWalls = -1;
            village?.ForceUpdate();
            SetHour(world, 11f);
            for (int i = 0; i < 2; i++) yield return null;
        }

        IEnumerator Round7Shots(EvolutionGame g, Camera cam, Person anchor)
        {
            var sim = g.Sim; var world = sim.world;
            var t0 = sim.tribes[anchor.tribe];
            // a river shrunk by a long drought
            if (world.rivers.Count > 0)
            {
                SetHour(world, 13f);
                WorldView.TestDroughtDays = 60; world.raining = false; world.wet = 0f;
                for (int i = 0; i < 4; i++) yield return null;
                var rv = world.rivers[0]; var m = rv.path[rv.path.Count / 2];
                var mw = new Vector3(m.x, world.HeightAt(m), m.y);
                var dir = rv.path[rv.path.Count / 2 + 1] - rv.path[rv.path.Count / 2 - 1]; var side = new Vec2(-dir.y, dir.x).Normalized;
                var eye = m + side * 22f;
                g.WorldView.ClearDecor(eye, 8f); g.WorldView.ClearDecor(m + side * 11f, 6f);
                LookAt(cam, world, mw, new Vector3(eye.x, Mathf.Max(world.HeightAt(eye), mw.y) + 11f, eye.y));
                for (int i = 0; i < 2; i++) yield return null;
                log.AppendLine($"73a: river low {WorldView.RiverLow:0.00}");
                yield return Shot("73a_drought_river");
                WorldView.TestDroughtDays = -1;
            }
            // a hurricane over the camp
            SetHour(world, 15f);
            sim.HurricaneBegins();
            world.storm = true; world.raining = true; world.wind = 1f; world.wet = 1f; world.rainHours = 5f;
            for (int i = 0; i < 12; i++) yield return null;
            {
                var hw = new Vector3(t0.home.x, world.HeightAt(t0.home), t0.home.y);
                var ce = t0.home + new Vec2(40f, -30f);
                LookAt(cam, world, hw + Vector3.up * 4f, new Vector3(ce.x, Mathf.Max(world.HeightAt(ce), hw.y) + 14f, ce.y));
                for (int i = 0; i < 4; i++) yield return null;
                log.AppendLine($"73b: storm {world.storm}, wind {world.wind:0.00}, rain {world.raining}");
                yield return Shot("73b_hurricane");
                log.AppendLine($"73b sounds: gusts {AudioManager.Gusts}, coughs {AudioManager.Coughs}, tolls {AudioManager.Tolls}");
            }
            world.hurricaneUntil = 0; world.storm = false; world.raining = false; world.wind = 0.2f;
            for (int i = 0; i < 4; i++) yield return null;
        }

        /// <summary>Every everyday scene AgeLife built for the town of this age, each from close by, in one grid image.</summary>
        IEnumerator AgeGrid(EvolutionGame g, Camera cam, string tag, int lo, int hi, int maxTiles = 12, string only = null)
        {
            // round twenty: the mills and industry towns' grids of round seventeen on are drawn by the fourth late machine
            // (the first ran out of its three hours before reaching them)
            bool recent = false;
            { int ri = tag.IndexOf("_round"); if (ri > 0 && (tag.StartsWith("mills") || tag.StartsWith("industry")) && int.TryParse(tag.Substring(ri + 6), out int rn)) recent = rn >= 17; }
            // round twenty-six: late-3 was near its three hours; the modern town's grids of rounds 6-15 went to a fifth machine
            if (late && (latePart == 3 || latePart == 5) && tag.StartsWith("modern_round") && int.TryParse(tag.Substring(12), out int mr) && ((latePart == 3 && mr <= 15) || (latePart == 5 && mr > 15))) { log.AppendLine($"agelife {tag}: left to late part {(latePart == 3 ? 5 : 3)}"); yield break; }
            if (late && latePart == 1 && recent) { log.AppendLine($"agelife {tag}: left to late part 4"); yield break; }
            bool drawOnce = late && latePart == 4 && recent && skipping;
            if (drawOnce) DrawFor(cam, true);
            yield return AgeGridBody(g, cam, tag, lo, hi, maxTiles, only);
            if (drawOnce) DrawFor(cam, false);
        }

        IEnumerator AgeGridBody(EvolutionGame g, Camera cam, string tag, int lo, int hi, int maxTiles , string only)
        {
            var world = g.Sim.world;
            if (skipping) { log.AppendLine($"agelife {tag}: left to the other machine"); yield break; }      // nothing to draw: don't spend minutes going round the scenes
            AgeLife.TestAll = true;
            // wait for AgeLife to rebuild for this age (it checks once a second)
            for (int w = 0; w < 30; w++)
            {
                yield return new WaitForSecondsRealtime(1f);
                var al0 = AgeLife.Instance;
                if (al0 != null && !AgeLife.Building && al0.Scenes.Any(v => v != null && v.go != null && v.lo >= lo && v.lo <= hi)) break;
            }
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            // late morning, dry and clear: the light the game is graded for (early or late light washed the grids out)
            bool keepRain = world.raining; float keepFog = world.fog;
            SetHour(world, 10.5f); world.raining = false; world.fog = 0f;
            yield return null;
            float fov0 = cam.fieldOfView; cam.fieldOfView = 55f;
            var al = AgeLife.Instance;
            if (al == null || al.Scenes.Count == 0) { log.AppendLine($"agelife {tag}: no scenes (built {AgeLife.Built})"); AgeLife.TestAll = false; yield break; }
            // only the scenes new in this age (the older ones were seen in the grids before)
            var scenes = al.Scenes.Where(v => ((v.lo >= lo && v.lo <= hi) || (only == "S" && lo >= 7 && v.name.StartsWith("S22")) || ((only == "T" || only == "U" || only == "V" || only == "W" || only == "X" || only == "Y" || only == "Z" || only == "Q" || only == "P" || only == "O" || only == "N" || only == "M" || only == "L" || only == "K" || only == "J" || only == "I" || only == "H" || only == "G" || only == "F") && v.hi >= lo && v.lo <= hi)) && !v.name.Contains("oil lamps ") && !v.name.Contains("chimney smoke ") && (only == null ? !v.name.StartsWith("R") && !v.name.StartsWith("S") && !v.name.StartsWith("T") && !v.name.StartsWith("U") && !v.name.StartsWith("V") && !v.name.StartsWith("W") && !v.name.StartsWith("X") && !v.name.StartsWith("Y") && !v.name.StartsWith("Z") && !v.name.StartsWith("Q") && !(v.name.Length > 1 && (v.name[0] == 'P' || v.name[0] == 'O' || v.name[0] == 'N' || v.name[0] == 'M' || v.name[0] == 'L' || v.name[0] == 'K' || v.name[0] == 'J' || v.name[0] == 'I' || v.name[0] == 'H' || v.name[0] == 'G' || v.name[0] == 'F') && char.IsDigit(v.name[1])) : v.name.StartsWith(only))).ToList();
            if (scenes.Count > maxTiles) scenes = scenes.GetRange(0, maxTiles);
            if (scenes.Count == 0) { log.AppendLine($"agelife {tag}: no scenes of ages {lo}-{hi} (built {AgeLife.Built})"); AgeLife.TestAll = false; cam.fieldOfView = fov0; yield break; }
            const int tw = 480, th = 270, cols = 5;
            int rows = (scenes.Count + cols - 1) / cols;
            var grid = new Texture2D(tw * cols, th * rows, TextureFormat.RGB24, false);
            // linear target: the captured screen is already gamma-encoded; an sRGB target encoded it a second time and every grid
            // came out washed-out and too bright (round twenty-six)
            var rt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var names = new System.Text.StringBuilder();
            for (int i = 0; i < scenes.Count; i++)
            {
                var v = scenes[i];
                if (v == null || v.go == null)
                {
                    // the town's scenes were rebuilt while we went round: take the same scene from the new set
                    string nm = v != null ? v.name : null;
                    for (int w = 0; w < 40 && AgeLife.Building; w++) yield return new WaitForSecondsRealtime(0.1f);
                    var fresh = AgeLife.Instance != null && nm != null ? AgeLife.Instance.Scenes.FirstOrDefault(x => x != null && x.go != null && x.name == nm) : null;
                    if (fresh == null) { names.AppendLine($"  [{i / cols},{i % cols}] (rebuilt away)"); continue; }
                    v = fresh;
                }
                // from the south-east, at the scene's own viewing distance
                Vector3 look = v.look, dir = new Vector3(-0.62f, 0f, -0.78f);
                if (v.camDir.sqrMagnitude > 0.01f) dir = v.camDir.normalized;      // sea scenes: from the land, out to sea
                // things that move along a street: look at where they are now
                var dr = v.go.GetComponentInChildren<Driver>(); if (dr != null) { look = dr.transform.position + Vector3.up * 1.2f; var fw = dr.transform.forward; fw.y = 0f; if (fw.sqrMagnitude > 0.01f) dir = fw.normalized; }      // street scenes: from behind, along the street (from the side we saw walls)
                if (float.IsNaN(look.x + look.y + look.z) || Mathf.Abs(look.x) > 1e5f || Mathf.Abs(look.z) > 1e5f) { names.AppendLine($"  {v.name}: bad position {look}"); continue; }
                // in the tall cities of the later ages, look down from higher up (lower, the scenes were hidden behind towers)
                float upK = AgeLife.Instance != null && AgeLife.Instance.Town != null && AgeLife.Instance.Town.era >= Era.Information ? 0.6f : 0.25f;
                if (v.low) upK = 0.12f;
                if (dr != null) upK = Mathf.Max(upK, 0.5f);      // round twenty: street scenes from higher up, over the houses on a bend      // tall things (the museum's rocket): from lower down, or we only see a roof
                Vector3 from = look - dir * v.view * 0.6f + Vector3.up * v.view * upK;
                if (dr != null && dr.points != null && dr.points.Count >= 2)
                {
                    // round twenty-five: from the pavement, a dozen metres back along the street itself (following its
                    // bends), at head-and-a-half height looking along it at the walker: from above or from a straight line
                    // back the camera kept ending up inside a block or a tree
                    var pts = dr.points; int ni = 0; float nd = float.MaxValue;
                    for (int k = 0; k < pts.Count; k++) { float d2 = (new Vector2(pts[k].x - look.x, pts[k].z - look.z)).sqrMagnitude; if (d2 < nd) { nd = d2; ni = k; } }
                    float want = Mathf.Clamp(v.view * 0.9f, 9f, 16f); Vector3 cur = new Vector3(look.x, pts[ni].y, look.z); int k2 = ni;
                    int stepDir = ni > 0 ? -1 : 1;
                    while (want > 0f && k2 + stepDir >= 0 && k2 + stepDir < pts.Count) { var nxt = pts[k2 + stepDir]; float seg = Vector3.Distance(cur, nxt); if (seg >= want) { cur = Vector3.Lerp(cur, nxt, want / seg); want = 0f; break; } want -= seg; cur = nxt; k2 += stepDir; }
                    var along = look - cur; along.y = 0f; if (along.sqrMagnitude < 0.01f) along = dir; along.Normalize();
                    var sideV = Vector3.Cross(Vector3.up, along);
                    from = cur + sideV * 2.2f + Vector3.up * 3.2f;
                    dir = along;
                }
                // up out of the grass, and over any rise of the ground between the camera and the scene
                from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.8f);
                for (int up = 0; up < 10; up++)
                {
                    bool hidden = false;
                    for (int k = 1; k < 6 && !hidden; k++) { var q = Vector3.Lerp(from, look, k / 6f); hidden = world.HeightAt(new Vec2(q.x, q.z)) + 0.9f > q.y; }
                    if (!hidden) break;
                    from.y += 1.5f;
                }
                LookAt(cam, world, look, from);
                Debug.Log($"[VT] tile {tag} {v.name} look {look} from {cam.transform.position}");
                AgeLife.TestOnly = v.name;      // round twenty-one: only this scene shown (with every scene of every round alive at once the test machine ran out of memory)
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
                if (v.go == null) { names.AppendLine($"  [{i / cols},{i % cols}] {v.name} (rebuilt after the shot)"); continue; }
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
            AgeLife.TestAll = false; AgeLife.TestOnly = null; cam.fieldOfView = fov0;
            world.raining = keepRain; world.fog = keepFog;
            Resources.UnloadUnusedAssets(); System.GC.Collect();
        }

        /// <summary>Round fourteen: the night scenes seen at night at last (the New Year fireworks were only ever shot at 10:30).</summary>
        /// <summary>The same scene again if the town's scenes were rebuilt (its old object is gone); null if it's no longer there.</summary>
        static AgeLife.Vig Refind(AgeLife.Vig v)
        {
            if (v == null || v.go != null) return v;
            var al = AgeLife.Instance; if (al == null) return null;
            foreach (var x in al.Scenes) if (x != null && x.go != null && x.name == v.name) { if (AgeLife.TestOnly == v.name) x.go.SetActive(true); return x; }
            return null;
        }

        /// <summary>Round twenty-six: the chimney pots of an older town smoking on a cold day (none in the modern towns).</summary>
        IEnumerator ChimneyShot(Camera cam, string tag)
        {
            var al = AgeLife.Instance; var g = EvolutionGame.Instance; if (al == null || g == null) yield break;
            var world = g.Sim.world;
            bool drawNow = late && latePart == 4 && skipping; if (drawNow) DrawFor(cam, true);      // late-4 draws the older towns' newer shots
            AgeLife.ForceChimneys = true; for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
            Vector3 best = Vector3.zero; bool any = false;
            foreach (var kv in CityView.Chimneys) foreach (var c in kv.Value) { float d = (c - cam.transform.position).sqrMagnitude; if (!any || d < (best - cam.transform.position).sqrMagnitude) { best = c; any = true; } }
            if (any)
            {
                Vector3 eye = best + new Vector3(-30f, 14f, -26f);
                LookAt(cam, world, best + Vector3.up * 3f, eye); for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                log.AppendLine($"{tag}: chimneys smoking {AgeLife.ChimneysSmoking} built {AgeLife.MoodChimneys}"); yield return Shot(tag + "_chimney_smoke");
            }
            else log.AppendLine($"{tag}: no chimney pots in this town");
            AgeLife.ForceChimneys = false; if (drawNow) DrawFor(cam, false);
        }

        IEnumerator NewYearNight(EvolutionGame g, Camera cam)
        {
            var world = g.Sim.world;
            Simulation.TestHoliday = "new year"; AgeLife.TestAll = true;
            SetHour(world, 23.5f); world.raining = false; world.fog = 0f;
            for (int w = 0; w < 4; w++) yield return new WaitForSecondsRealtime(1f);
            var oc = cam.GetComponent<ObserverCamera>(); if (oc != null) { oc.Follow(false); oc.Director = false; oc.enabled = false; }
            float fov0 = cam.fieldOfView; cam.fieldOfView = 55f;
            string[] want = { "Y6 ", "Z8 ", "Z14", "Z15" }; string[] shot = { "74a_new_year_fireworks", "74b_disco_night", "74c_windows_night", "74d_neon_night" };
            for (int k = 0; k < want.Length; k++)
            {
                var al = AgeLife.Instance; var v = al == null ? null : System.Linq.Enumerable.FirstOrDefault(al.Scenes, x => x != null && x.go != null && x.name.StartsWith(want[k]));
                if (v == null) { log.AppendLine($"{shot[k]}: scene {want[k]} not built"); continue; }
                AgeLife.TestOnly = want[k]; v.go.SetActive(true);
                Vector3 look = v.look, dir = new Vector3(-0.62f, 0f, -0.78f);
                Vector3 from = look - dir * v.view * 0.7f + Vector3.up * v.view * (k == 0 ? 0.05f : 0.25f);
                from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.8f);
                if (k == 0) { look = v.go.transform.TransformPoint(new Vector3(0, 18f, 6f)); from = look - dir * 42f + Vector3.down * 10f; from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.8f); }
                LookAt(cam, world, look, from);
                yield return new WaitForSecondsRealtime(1.2f); for (int f = 0; f < (k == 0 ? 40 : 6); f++) yield return null;      // let the bursts go off
                log.AppendLine($"{shot[k]}: {v.name} hour {world.HourOfDay:0.0} holiday {g.Sim.Holiday(g.Sim.tribes[0])}");
                yield return Shot(shot[k]);
            }
            Simulation.TestHoliday = null; AgeLife.TestAll = false; AgeLife.TestOnly = null; cam.fieldOfView = fov0;
            SetHour(world, 10.5f);
            // round fifteen: the town tour drifts from scene to scene by itself
            if (oc != null)
            {
                AgeLife.TestAll = true; oc.enabled = true; oc.SetTour(true);
                for (int f = 0; f < 30; f++) yield return null;
                log.AppendLine($"75a: tour {oc.Tour} stop {oc.TourStop} stops {ObserverCamera.TourStops}");
                yield return Shot("75a_town_tour");
                oc.SetTour(false); oc.enabled = false; AgeLife.TestAll = false;
            }
            log.AppendLine($"75b: old town sound {AudioManager.OldTownLevel:0.00}, trams {AudioManager.TramLevel:0.00}");
            // round sixteen: who's who, and weather on a town scene (snow on its roofs, then puddles and umbrellas)
            { var tw = g.Sim.tribes[0]; int nn = 0; foreach (var p in g.Sim.Members(tw.id)) { var tr16 = g.Sim.TownTrade(p); if (tr16 == null) continue; log.AppendLine($"76: {p.name} is {tr16}"); if (++nn >= 4) break; } }
            {
                AgeLife.TestAll = true;
                var al = AgeLife.Instance; AgeLife.Vig sv = null;
                if (al != null) foreach (var pick in new[] { "Q12", "Q10", "Z1 ", "Z14", "Q7 ", "Y19", "P2 " }) { foreach (var v in al.Scenes) if (v != null && v.go != null && v.name.StartsWith(pick)) { sv = v; break; } if (sv != null) break; }
                if (sv != null) { AgeLife.TestOnly = sv.name; sv.go.SetActive(true); if (sv.go.GetComponent<TownWeather>() == null) log.AppendLine("76: no TownWeather on " + sv.name); }
                if (sv != null)
                {
                    Vector3 dir = new Vector3(-0.62f, 0f, -0.78f), from = sv.look - dir * sv.view * 0.6f + Vector3.up * sv.view * 0.3f;
                    from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.8f);
                    LookAt(cam, world, sv.look, from);
                    world.snow = 1f; for (int f = 0; f < 4; f++) { world.snow = 1f; yield return new WaitForSecondsRealtime(1f); }
                    log.AppendLine($"76a: {sv.name} snow {world.snow:0.0} snowed {TownWeather.Snowed}"); yield return Shot("76a_snow_on_scene");
                    world.snow = 0f; world.raining = true; world.wet = 1f; for (int f = 0; f < 4; f++) { world.snow = 0f; world.raining = true; yield return new WaitForSecondsRealtime(1f); }
                    log.AppendLine($"76b: {sv.name} rain {world.raining} rained {TownWeather.Rained}"); yield return Shot("76b_rain_on_scene");
                    world.raining = false;
                }
                else log.AppendLine("76: no scene for the weather shots");
                AgeLife.TestAll = false; AgeLife.TestOnly = null;
            }
            // round seventeen: lamps after dark on a scene, who's who, and the documentary cutting to town life
            {
                AgeLife.TestAll = true; var al = AgeLife.Instance; AgeLife.Vig nv = null;
                if (al != null) foreach (var pick in new[] { "Q12", "Q10", "O8 ", "Q7 ", "Z11", "O5 " }) { foreach (var v in al.Scenes) if (v != null && v.go != null && v.name.StartsWith(pick)) { nv = v; break; } if (nv != null) break; }
                if (nv != null)
                {
                    AgeLife.TestOnly = nv.name; nv.go.SetActive(true); SetHour(world, 22.5f); world.raining = false; world.snow = 0f;
                    Vector3 dir = new Vector3(-0.62f, 0f, -0.78f), from = nv.look - dir * nv.view * 0.7f + Vector3.up * nv.view * 0.3f;
                    from.y = Mathf.Max(from.y, world.HeightAt(new Vec2(from.x, from.z)) + 1.8f);
                    LookAt(cam, world, nv.look, from);
                    for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                    nv = Refind(nv);      // the town's scenes can be rebuilt while we wait (round twenty-two: the test once stopped here)
                    // round nineteen: look at the lamps themselves, from a few metres off (from far away the shot was all dark)
                    var nightT = nv != null && nv.go != null ? nv.go.transform.Find("Night") : null;
                    if (nightT != null && nightT.childCount >= 6)
                    {
                        Vector3 l1 = nightT.GetChild(0).position, l2 = nightT.GetChild(3).position, mid = (l1 + l2) * 0.5f;
                        Vector3 outDir = mid - nv.go.transform.position; outDir.y = 0f; outDir = outDir.sqrMagnitude > 0.01f ? outDir.normalized : -dir;
                        Vector3 lfrom = mid + outDir * 7f + Vector3.up * 2.2f; lfrom.y = Mathf.Max(lfrom.y, world.HeightAt(new Vec2(lfrom.x, lfrom.z)) + 1.8f);
                        LookAt(cam, world, mid + Vector3.up * 0.4f, lfrom);
                        for (int f = 0; f < 2; f++) yield return new WaitForSecondsRealtime(1f);
                    }
                    log.AppendLine($"77: {nv?.name} hour {world.HourOfDay:0.0} lit {TownWeather.Lit}"); yield return Shot("77_lamps_at_night");
                    SetHour(world, 10.5f);
                }
                g.UI.SetHidden(false); g.UI.OpenWhosWho(); for (int f = 0; f < 3; f++) yield return null;
                log.AppendLine($"77a: who's who rows {ObserverUI.WhoRows}"); yield return Shot("77a_whos_who");
                // round eighteen: the town map, then autumn and spring on a scene
                g.UI.CloseWindow(); g.UI.OpenTownMap(); for (int f = 0; f < 3; f++) yield return null;
                log.AppendLine($"78a: town map dots {ObserverUI.MapDots}"); yield return Shot("78a_town_map");
                g.UI.CloseWindow(); g.UI.SetHidden(true);
                nv = Refind(nv);
                if (nv != null)
                {
                    Vector3 dir2 = new Vector3(-0.62f, 0f, -0.78f), from2 = nv.look - dir2 * nv.view * 0.8f + Vector3.up * nv.view * 0.45f;
                    from2.y = Mathf.Max(from2.y, world.HeightAt(new Vec2(from2.x, from2.z)) + 1.8f);
                    LookAt(cam, world, nv.look, from2);
                    TownWeather.ForceAutumn = true; for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                    var twc = nv.go != null ? nv.go.GetComponent<TownWeather>() : null;
                    log.AppendLine($"78b: {nv.name} leafed {TownWeather.Leafed}"); yield return Shot("78b_autumn_on_scene");
                    TownWeather.ForceAutumn = false; { var fs = nv.look - dir2 * nv.view * 1.3f + Vector3.up * nv.view * 0.55f; fs.y = Mathf.Max(fs.y, world.HeightAt(new Vec2(fs.x, fs.z)) + 1.8f); LookAt(cam, world, nv.look, fs); } TownWeather.ForceSpring = true; for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                    log.AppendLine($"78c: {nv.name} blossomed {TownWeather.Blossomed}"); yield return Shot("78c_spring_on_scene");
                    TownWeather.ForceSpring = false;
                    // round nineteen: a hot summer afternoon on the same scene
                    TownWeather.ForceSummer = true; for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                    log.AppendLine($"78d: {nv.name} summered {TownWeather.Summered}"); yield return Shot("78d_summer_on_scene");
                    TownWeather.ForceSummer = false;
                }
                // round nineteen: the town map with its legend, one kind hidden
                g.UI.SetHidden(false); g.UI.OpenTownMap(); g.UI.MapHideKind(0); for (int f = 0; f < 3; f++) yield return null;
                log.AppendLine($"78e: town map dots {ObserverUI.MapDots} landmarks {ObserverUI.MapLandmarks} (everyday life hidden)"); yield return Shot("78e_town_map_filtered");
                g.UI.CloseWindow(); g.UI.SetHidden(true);
                // round twenty: a cut-open room at night (lights inside, windows lit), and a person's day in town
                {
                    AgeLife.Vig iv = null;
                    if (al != null) foreach (var pick in new[] { "L3 ", "M11", "M8 ", "L12", "Q10", "Z7 " }) { foreach (var v in al.Scenes) if (v != null && v.go != null && v.name.StartsWith(pick)) { iv = v; break; } if (iv != null) break; }
                    if (iv != null)
                    {
                        AgeLife.TestOnly = iv.name; iv.go.SetActive(true); SetHour(world, 22.5f);
                        Vector3 d3 = new Vector3(-0.62f, 0f, -0.78f), f3 = iv.look - d3 * iv.view * 0.6f + Vector3.up * iv.view * 0.3f;
                        f3.y = Mathf.Max(f3.y, world.HeightAt(new Vec2(f3.x, f3.z)) + 1.8f);
                        LookAt(cam, world, iv.look, f3);
                        for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"79a: {iv.name} inside lit {TownWeather.InsideLit} windows {TownWeather.WindowsLit}"); yield return Shot("79a_room_at_night");
                        SetHour(world, 10.5f);
                    }
                    else log.AppendLine("79a: no room scene");
                    var tw = g.Sim.tribes[0]; Person who = null; int bestN = 0;
                    foreach (var p in g.Sim.Members(tw.id)) { int n = p.dayLog != null && p.dayOf == g.Sim.world.Day ? p.dayLog.Count : 0; if (n > bestN) { bestN = n; who = p; } }
                    if (who == null) foreach (var p in g.Sim.Members(tw.id)) { who = p; break; }
                    log.AppendLine($"79b: {(who != null ? who.name : "nobody")} day {g.Sim.DayInTown(who) ?? "(nothing yet)"}; notes {g.Sim.DayNotes}; town voices said {AudioManager.TownSaid}");
                    if (who != null) { g.Selected = who; g.UI.SetHidden(false); for (int f = 0; f < 3; f++) yield return null; yield return Shot("79b_day_in_town"); g.UI.SetHidden(true); g.Selected = null; }
                }
                AgeLife.TestOnly = null;
                // round twenty-one: run the game unpaused for a few seconds beside a scene with voices, to see that the town's
                // sounds, voices and the day log really happen (everything else in the test runs paused)
                {
                    AgeLife.Vig sv = null;
                    if (al != null) foreach (var v in al.Scenes) if (v != null && v.go != null && (v.name.StartsWith("M5 ") || v.name.StartsWith("M10") || v.name.StartsWith("L9 ") || v.name.StartsWith("M1 "))) { sv = v; break; }
                    if (sv != null)
                    {
                        sv.go.SetActive(true);
                        Vector3 d4 = new Vector3(-0.62f, 0f, -0.78f), f4 = sv.look - d4 * 9f + Vector3.up * 4f; f4.y = Mathf.Max(f4.y, world.HeightAt(new Vec2(f4.x, f4.z)) + 1.8f);
                        LookAt(cam, world, sv.look, f4);
                        int said0 = AudioManager.TownSaid, r19 = AudioManager.RoundNineteen, r12 = AudioManager.RoundTwelve, notes0 = g.Sim.DayNotes;
                        bool st0 = g.started; int sp0 = g.speedIndex; g.started = true; g.speedIndex = 2;
                        for (int f = 0; f < 10; f++) yield return new WaitForSecondsRealtime(1f);
                        g.speedIndex = sp0; g.started = st0;
                        log.AppendLine($"80a: unpaused 10 s by {sv.name}: voices said {AudioManager.TownSaid - said0} (last «{AudioManager.LastLine}»), scene sounds {AudioManager.RoundNineteen - r19 + AudioManager.RoundTwelve - r12} (rounds 22-24: {AudioManager.RoundTwentyFour}), day notes {g.Sim.DayNotes - notes0}");
                    }
                    else log.AppendLine("80a: no scene with voices");
                    // round twenty-five: a second unpaused stretch by one of the newer scenes with their own sounds
                    {
                        AgeLife.Vig nv2 = null;
                        if (al != null) foreach (var pick in new[] { "F13 ", "F11 ", "H3 ", "I9 ", "J3 ", "H4 ", "G5 ", "I2 ", "G8 " }) { foreach (var v in al.Scenes) if (v != null && v.go != null && v.name.StartsWith(pick)) { nv2 = v; break; } if (nv2 != null) break; }
                        if (nv2 != null)
                        {
                            AgeLife.TestOnly = nv2.name; nv2.go.SetActive(true);
                            Vector3 d4 = new Vector3(-0.62f, 0f, -0.78f), f4 = nv2.look - d4 * 9f + Vector3.up * 4f; f4.y = Mathf.Max(f4.y, world.HeightAt(new Vec2(f4.x, f4.z)) + 1.8f);
                            LookAt(cam, world, nv2.look, f4);
                            int s24 = AudioManager.RoundTwentyFour, said1 = AudioManager.TownSaid, lips1 = AgeLife.LipSynced;
                            bool st1 = g.started; int sp1 = g.speedIndex; g.started = true; g.speedIndex = 2;
                            for (int f = 0; f < 8; f++) yield return new WaitForSecondsRealtime(1f);
                            g.speedIndex = sp1; g.started = st1; AgeLife.TestOnly = null;
                            log.AppendLine($"80a2: unpaused 8 s by {nv2.name}: newer scene sounds {AudioManager.RoundTwentyFour - s24}, voices said {AudioManager.TownSaid - said1} (last «{AudioManager.LastLine}»), lips moving with the line {AgeLife.LipSynced - lips1}");
                        }
                        else log.AppendLine("80a2: no newer scene with sounds");
                    }
                    g.UI.SetHidden(false); g.UI.OpenOnNow(); for (int f = 0; f < 3; f++) yield return null;
                    log.AppendLine($"80b: on now rows {ObserverUI.OnNowRows}"); yield return Shot("80b_on_now"); g.UI.CloseWindow(); g.UI.SetHidden(true);
                    // the weather moods on the town: fog in the streets, wet roads, a mirage on a hot afternoon
                    var sts = al != null ? al.Streets : null;
                    if (sts != null && sts.Count > 0)
                    {
                        List<Vector3> longest = sts[0]; foreach (var st in sts) if (st.Count >= 2 && Vector3.Distance(st[0], st[st.Count - 1]) > Vector3.Distance(longest[0], longest[longest.Count - 1])) longest = st;
                        Vector3 a0 = longest[0], a1 = longest[longest.Count - 1], mid = Vector3.Lerp(a0, a1, 0.35f), along = (a1 - a0).normalized;
                        Vector3 eye = mid - along * 6f + Vector3.up * 7f; eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 6f);
                        Vector3 at5 = mid + along * 30f; at5.y = world.HeightAt(new Vec2(at5.x, at5.z)) + 1f;
                        LookAt(cam, world, at5, eye);
                        AgeLife.ForceFog = true; SetHour(world, 7f); for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"80c: street fog built {AgeLife.MoodFog}"); yield return Shot("80c_street_fog"); AgeLife.ForceFog = false;
                        AgeLife.ForceWet = true; world.raining = true; world.wet = 1f; SetHour(world, 11f); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"80d: puddles built {AgeLife.MoodWet}"); yield return Shot("80d_wet_streets"); AgeLife.ForceWet = false; world.raining = false; world.wet = 0f;
                        AgeLife.ForceHeat = true; SetHour(world, 14.5f); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"80e: mirage built {AgeLife.MoodHeat}"); yield return Shot("80e_hot_road"); AgeLife.ForceHeat = false;
                        // round twenty-two: the low gold light of sunset and dawn along the same street
                        AgeLife.ForceGold = true; SetHour(world, 17.6f); for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"80f: sunset golden {WorldView.Golden:0.00} built {AgeLife.MoodGold}"); yield return Shot("80f_sunset_street");
                        SetHour(world, 6.5f); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"80g: dawn golden {WorldView.Golden:0.00}"); yield return Shot("80g_dawn_street");
                        AgeLife.ForceGold = false; SetHour(world, 10.5f);
                    }
                    else log.AppendLine("80c: no streets");
                    // onlookers stopping to watch something go by (a wedding car, a parade, a funeral)
                    AgeLife.Vig pv = null;
                    if (al != null) foreach (var v in al.Scenes) if (v != null && v.go != null && (v.name.StartsWith("M2 ") || v.name.StartsWith("P8 ") || v.name.StartsWith("Y9 ") || v.name.StartsWith("M4 ") || v.name.StartsWith("N9 ") || v.name.StartsWith("O2 ")) && v.go.GetComponentInChildren<Driver>(true) != null) { pv = v; break; }
                    if (pv != null)
                    {
                        AgeLife.TestOnly = pv.name; pv.go.SetActive(true); for (int f = 0; f < 3; f++) yield return null;
                        // bring the parade to the middle of its route, where the onlookers stand, and look along the pavement
                        var drv0 = pv.go.GetComponentInChildren<Driver>(true); var rp = drv0.points;
                        float tot = 0f; for (int i = 1; i < rp.Count; i++) tot += Vector3.Distance(rp[i - 1], rp[i]);
                        Vector3 dv = rp[0], dirR = rp[rp.Count - 1] - rp[0]; float run = 0f;
                        for (int i = 1; i < rp.Count; i++) { float L = Vector3.Distance(rp[i - 1], rp[i]); if (run + L >= tot * 0.5f) { dv = Vector3.Lerp(rp[i - 1], rp[i], L > 0.01f ? (tot * 0.5f - run) / L : 0f); dirR = rp[i] - rp[i - 1]; break; } run += L; }
                        dirR.y = 0f; dirR.Normalize();
                        // round twenty-four: bring it beside the first onlooker instead, so both are in the frame
                        if (AgeLife.OnlookersOf.TryGetValue(pv.name, out var ol)) foreach (var o in ol) if (o != null) { var op = o.transform.position; float bestD = float.MaxValue; foreach (var rq in rp) { float dq = (rq - op).sqrMagnitude; if (dq < bestD) { bestD = dq; dv = rq; } } break; }
                        drv0.transform.position = dv; drv0.transform.rotation = Quaternion.LookRotation(dirR);
                        // round twenty-six: hold the parade there (it had driven 40 m on while the camera waited) and frame the
                        // first onlooker and the parade together, from the pavement a few metres along
                        bool drvWas = drv0.enabled; drv0.enabled = false;
                        for (int f = 0; f < 3; f++) yield return null;
                        var sideR = Vector3.Cross(Vector3.up, dirR);
                        Vector3 eye = dv - dirR * 12f + sideR * 2.2f + Vector3.up * 3f;
                        Vector3 aim = dv + Vector3.up;
                        if (AgeLife.OnlookersOf.TryGetValue(pv.name, out var ol2)) foreach (var o in ol2) if (o != null)
                        {
                            var op = o.transform.position; var toRoad = dv - op; toRoad.y = 0f;
                            aim = Vector3.Lerp(op, dv, 0.5f) + Vector3.up * 1.2f;
                            eye = op - dirR * 7f + toRoad.normalized * 1.5f + Vector3.up * 2.2f;
                            eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 1.8f);
                            break;
                        }
                        LookAt(cam, world, aim, eye);
                        for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        drv0.transform.position = dv;
                        pv = Refind(pv) ?? pv;
                        log.AppendLine($"80h: {pv.name} onlookers {AgeLife.Onlookers} turned to watch {AgeLife.Watching}"); yield return Shot("80h_onlookers");
                        if (drv0 != null) drv0.enabled = drvWas;
                        AgeLife.TestOnly = null;
                    }
                    else log.AppendLine($"80h: no moving parade scene (onlookers {AgeLife.Onlookers})");
                    // round twenty-three: wind along the street, then the town looking up at something in the sky
                    if (sts != null && sts.Count > 0)
                    {
                        List<Vector3> lg = sts[0]; foreach (var st in sts) if (st.Count >= 2 && Vector3.Distance(st[0], st[st.Count - 1]) > Vector3.Distance(lg[0], lg[lg.Count - 1])) lg = st;
                        Vector3 a0 = lg[0], a1 = lg[lg.Count - 1], mid = Vector3.Lerp(a0, a1, 0.35f), along = (a1 - a0).normalized;
                        Vector3 eye = mid - along * 4f + Vector3.up * 6f; eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 5f);
                        Vector3 at5 = mid + along * 18f; at5.y = world.HeightAt(new Vec2(at5.x, at5.z)) + 3f;
                        LookAt(cam, world, at5, eye); AgeLife.ForceWind = true; for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81a: wind built {AgeLife.MoodWind} crowns swaying {AgeLife.Swaying}"); yield return Shot("81a_wind_in_the_street"); AgeLife.ForceWind = false;
                    }
                    AgeLife.Vig lv = null;
                    if (al != null) foreach (var v in al.Scenes) if (v != null && v.go != null && (v.name.StartsWith("I2 ") || v.name.StartsWith("J3 ") || v.name.StartsWith("M1 ") || v.name.StartsWith("L12"))) { lv = v; break; }
                    if (lv != null)
                    {
                        AgeLife.TestOnly = lv.name; lv.go.SetActive(true);
                        Vector3 dirL = new Vector3(-0.62f, 0f, -0.78f), fromL = lv.look - dirL * lv.view * 0.5f + Vector3.up * 2.5f; fromL.y = Mathf.Max(fromL.y, world.HeightAt(new Vec2(fromL.x, fromL.z)) + 1.8f);
                        LookAt(cam, world, lv.look + Vector3.up * 0.5f, fromL);
                        AgeLife.ForceSky = lv.look + dirL * 60f + Vector3.up * 90f;      // something high up behind the camera
                        for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81b: {lv.name} looking up {AgeLife.LookingUp} at {AgeLife.SkyWhat}"); yield return Shot("81b_looking_up");
                        AgeLife.ForceSky = null; AgeLife.TestOnly = null;
                    }
                    else log.AppendLine("81b: no scene to look up from");
                    // round twenty-four: rain along the street, then the calendar
                    if (sts != null && sts.Count > 0)
                    {
                        List<Vector3> lg = sts[0]; foreach (var st in sts) if (st.Count >= 2 && Vector3.Distance(st[0], st[st.Count - 1]) > Vector3.Distance(lg[0], lg[lg.Count - 1])) lg = st;
                        Vector3 a0 = lg[0], a1 = lg[lg.Count - 1], mid = Vector3.Lerp(a0, a1, 0.35f), along = (a1 - a0).normalized;
                        AgeLife.ForceRain = true; world.raining = true; world.wet = 1f; SetHour(world, 12f);
                        for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        Vector3 eye = mid - along * 3f + Vector3.up * 4.5f; eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 4f);
                        Vector3 at5 = mid + along * 14f; at5.y = world.HeightAt(new Vec2(at5.x, at5.z)) + 1.5f;
                        LookAt(cam, world, at5, eye); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81c: rain built {AgeLife.MoodRain} sheltering {AgeLife.Sheltering} hurrying {AgeLife.Hurrying}"); yield return Shot("81c_rain_in_the_street");
                        AgeLife.ForceRain = false; world.raining = false; world.wet = 0f; SetHour(world, 10.5f);
                    }
                    // round twenty-five: a wet night in the street (reflections of the lights, the stars over the roofs)
                    if (sts != null && sts.Count > 0)
                    {
                        List<Vector3> lg = sts[0]; foreach (var st in sts) if (st.Count >= 2 && Vector3.Distance(st[0], st[st.Count - 1]) > Vector3.Distance(lg[0], lg[lg.Count - 1])) lg = st;
                        Vector3 a0 = lg[0], a1 = lg[lg.Count - 1], mid = Vector3.Lerp(a0, a1, 0.4f), along = (a1 - a0).normalized;
                        AgeLife.ForceShine = true; world.wet = 1f; SetHour(world, 22.5f);
                        Vector3 eye = mid - along * 3f + Vector3.up * 2.6f; eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 2.2f);
                        Vector3 at5 = mid + along * 30f + Vector3.up * 6f;
                        LookAt(cam, world, at5, eye); for (int f = 0; f < 4; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81e: wet night reflections built {AgeLife.MoodShine}"); yield return Shot("81e_wet_night_street");
                        AgeLife.ForceShine = false; world.wet = 0f; SetHour(world, 10.5f);
                    }
                    // the people talking and the contact shadows: close on a scene with talkers
                    AgeLife.Vig tv = null;
                    if (al != null) foreach (var v in al.Scenes) if (v != null && v.go != null && v.go.GetComponentInChildren<Gestures>(true) != null && (v.name.StartsWith("G5") || v.name.StartsWith("L9") || v.name.StartsWith("M5") || v.name.StartsWith("G11"))) { tv = v; break; }
                    if (tv == null && al != null) foreach (var v in al.Scenes) if (v != null && v.go != null && v.go.GetComponentInChildren<Gestures>(true) != null && v.view < 12f) { tv = v; break; }
                    if (tv != null)
                    {
                        AgeLife.TestOnly = tv.name; tv.go.SetActive(true);
                        Vector3 dT = new Vector3(-0.62f, 0f, -0.78f), fT = tv.look - dT * Mathf.Min(tv.view * 0.6f, 6f) + Vector3.up * 1.6f; fT.y = Mathf.Max(fT.y, world.HeightAt(new Vec2(fT.x, fT.z)) + 1.5f);
                        LookAt(cam, world, tv.look, fT); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81f: {tv.name} talkers {AgeLife.Talkers} contact shadows {AgeLife.Shadows}"); yield return Shot("81f_people_talking");
                        AgeLife.TestOnly = null;
                    }
                    else log.AppendLine($"81f: no scene with talkers (talkers {AgeLife.Talkers})");
                    // round twenty-six: faces that show feelings, close on the count (or the rally); feet on the ground
                    log.AppendLine($"81g: faces given {CreatureView.FacesGiven} scene faces {AgeLife.Faced}; people lifted onto the ground or floor {AgeLife.Grounded} (average {(AgeLife.Grounded > 0 ? AgeLife.GroundLift / AgeLife.Grounded * 100f : 0f):0} cm)");
                    AgeLife.Vig fv = null;
                    if (al != null) foreach (var pick in new[] { "F13 ", "F11 ", "M1 ", "G12" }) { foreach (var v in al.Scenes) if (v != null && v.go != null && v.name.StartsWith(pick) && v.go.GetComponentInChildren<SceneFace>(true) != null) { fv = v; break; } if (fv != null) break; }
                    if (fv != null)
                    {
                        AgeLife.TestOnly = fv.name; fv.go.SetActive(true); for (int f = 0; f < 2; f++) yield return null;
                        SceneFace face = null; foreach (var sf in fv.go.GetComponentsInChildren<SceneFace>()) if (face == null || sf.feel.x > face.feel.x) face = sf;
                        if (face != null)
                        {
                            var mp = face.Mouth; var fw = face.transform.forward;
                            LookAt(cam, world, mp - Vector3.up * 0.1f, mp + fw * 1.6f + face.transform.right * 0.5f + Vector3.up * 0.1f);
                            for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                            log.AppendLine($"81g: {fv.name} face feel {face.feel} face mesh on {face.mouth != null}, faces on now {SceneFace.On}"); yield return Shot("81g_faces");
                        }
                        var fT = fv.look + new Vector3(0.62f, 0f, 0.78f) * -Mathf.Min(fv.view * 0.7f, 8f) + Vector3.up * 2f;
                        LookAt(cam, world, fv.look, fT); for (int f = 0; f < 2; f++) yield return new WaitForSecondsRealtime(1f);
                        yield return Shot("81g2_feelings_scene");
                        AgeLife.TestOnly = null;
                    }
                    else log.AppendLine("81g: no scene with faces");
                    // round twenty-six: broken cloud: the shadows of clouds over the town from high up
                    if (sts != null && sts.Count > 0)
                    {
                        var cc = sts[0][sts[0].Count / 2]; WorldView.ForceClouds = true; SetHour(world, 11f);
                        Vector3 eye = cc + new Vector3(-140f, 120f, -120f);
                        LookAt(cam, world, cc, eye); for (int f = 0; f < 6; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81h: cloud shadows broken {WorldView.Broken:0.00} cloudy days {WorldView.CloudDays}"); yield return Shot("81h_cloud_shadows");
                        WorldView.ForceClouds = false;
                        // the sunbeams after rain, looking along the street towards the sun in the afternoon
                        WorldView.ForceBeams = true; SetHour(world, 16.5f); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        List<Vector3> lg = sts[0]; foreach (var st in sts) if (st.Count >= 2 && Vector3.Distance(st[0], st[st.Count - 1]) > Vector3.Distance(lg[0], lg[lg.Count - 1])) lg = st;
                        Vector3 m2 = Vector3.Lerp(lg[0], lg[lg.Count - 1], 0.4f); var sd = WorldView.SunDir; sd.y = 0f; if (sd.sqrMagnitude < 0.01f) sd = Vector3.forward; sd.Normalize();
                        Vector3 e2 = m2 - sd * 30f + Vector3.up * 4f; e2.y = Mathf.Max(e2.y, world.HeightAt(new Vec2(e2.x, e2.z)) + 3f);
                        LookAt(cam, world, m2 + sd * 40f + Vector3.up * 10f, e2); for (int f = 0; f < 3; f++) yield return new WaitForSecondsRealtime(1f);
                        log.AppendLine($"81i: sunbeams built {AgeLife.MoodBeams} strength {WorldView.Beams:0.00}"); yield return Shot("81i_sunbeams_after_rain");
                        WorldView.ForceBeams = false; SetHour(world, 10.5f);
                    }
                    yield return ChimneyShot(cam, "81j");
                    g.UI.SetHidden(false); g.UI.OpenCalendar(); for (int f = 0; f < 3; f++) yield return null;
                    log.AppendLine($"81d: calendar rows {ObserverUI.CalendarRows}"); yield return Shot("81d_calendar"); g.UI.CloseWindow(); g.UI.SetHidden(true);
                    // the railway kept off the houses: how far it was moved, where it goes under ground
                    var rw0 = Railway.For(g.Sim.tribes[0].id);
                    log.AppendLine($"80i: railway {(rw0 != null ? "yes" : "none")} moved round things {Railway.Bumped} points, under ground {(rw0 != null ? rw0.UnderPoints : 0)}, portals {Railway.Portals}, old houses hidden on the line {WorldView.HiddenOnRails}; tour stops chosen for what's on {ObserverCamera.TourNowPicks}");
                    GameObject portal = GameObject.Find("Tunnel portal");
                    if (portal != null)
                    {
                        var pp = portal.transform.position; var pf = portal.transform.forward;
                        Vector3 eye = pp - pf * 22f + portal.transform.right * 8f + Vector3.up * 7f; eye.y = Mathf.Max(eye.y, world.HeightAt(new Vec2(eye.x, eye.z)) + 4f);
                        LookAt(cam, world, pp + Vector3.up * 3f, eye); for (int f = 0; f < 2; f++) yield return new WaitForSecondsRealtime(1f);
                        yield return Shot("80i_tunnel_portal");
                    }
                }
                var oc2 = cam.GetComponent<ObserverCamera>();
                if (oc2 != null)
                {
                    oc2.enabled = true; bool ok = oc2.ForceTownShot(g);
                    for (int f = 0; f < 2; f++) yield return null;
                    log.AppendLine($"77b: town shot {ok} subtitle {oc2.Subtitle}"); g.UI.SetHidden(false); yield return Shot("77b_documentary_town"); g.UI.SetHidden(true);
                    oc2.SetDirector(false); oc2.enabled = false;
                }
                AgeLife.TestAll = false;
            }
        }
    }
}
