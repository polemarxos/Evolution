using System.Collections.Generic;
using Evolution.Core;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// Everything you hear: birds by day and crickets by night, wind, rain, the sea and ponds, crackling fires,
    /// wolves howling in the dark, music, and the people themselves: grunts at first, then the words they invented,
    /// spoken by a small voice synthesiser.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public float master = 1f, musicVolume = 0.45f, ambienceVolume = 0.8f, voiceVolume = 0.9f;

        Simulation sim;
        World world;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource birds, night, wind, rain, sea, water, fire, music, insects, river, frogs;
        AudioSource traffic, factory, crowd, leaves, oldTown, trams;
        float animalTimer = 6f, crowTimer = 8f;
        /// <summary>The player's ambience volume (master × ambience), for sounds that live on moving things.</summary>
        public float AmbienceLevel => ambienceVolume * master;

        /// <summary>A looping 3D sound on a moving thing (a jet, a train, a rocket); its volume is set by the owner.</summary>
        public static AudioSource Spatial(GameObject host, AudioClip clip, float minDist, float maxDist)
        {
            var a = host.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.playOnAwake = false; a.volume = 0f;
            a.spatialBlend = 1f; a.minDistance = minDist; a.maxDistance = maxDist; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0.6f;
            a.Play();
            return a;
        }
        public static float Level => Instance != null ? Instance.AmbienceLevel * (SpaceView.Active ? 0f : 1f) : 0f;
        readonly List<AudioSource> stepPool = new List<AudioSource>();
        int stepNext; float stepBudget, thunderTimer = 20f, workTimer, gullTimer = 5f;
        readonly List<AudioSource> pool = new List<AudioSource>();
        float fireTalk = 5f, babyTimer = 2f, oneShotTimer = 3f, musicGap = 8f, eventCheck;
        string nextMood;

        static readonly string[] Music = { "music_forest", "music_meadow", "music_contemplation", "music_cave", "music_krakatoa" };

        public static void Ensure(GameObject host)
        {
            if (Instance != null) return;
            Instance = host.AddComponent<AudioManager>();
        }

        void Awake()
        {
            master = PlayerPrefs.GetFloat("evo_vol_master", 1f);
            musicVolume = PlayerPrefs.GetFloat("evo_vol_music", 0.45f);
            ambienceVolume = PlayerPrefs.GetFloat("evo_vol_amb", 0.8f);
            voiceVolume = PlayerPrefs.GetFloat("evo_vol_voice", 0.9f);
            birds = Loop("amb_birds"); night = Loop("amb_night"); wind = Loop("amb_wind"); rain = Loop("amb_rain");
            sea = Loop("amb_sea"); water = Loop("amb_water");
            fire = Loop("fire_loop"); fire.spatialBlend = 1f; fire.minDistance = 3f; fire.maxDistance = 45f; fire.rolloffMode = AudioRolloffMode.Linear;
            insects = gameObject.AddComponent<AudioSource>(); insects.clip = SfxSynth.Insects(); insects.loop = true; insects.volume = 0f; insects.playOnAwake = false; insects.Play();
            frogs = gameObject.AddComponent<AudioSource>(); frogs.clip = SfxSynth.FrogChorus(); frogs.loop = true; frogs.volume = 0f; frogs.playOnAwake = false; frogs.Play();
            AudioSource Synth(AudioClip c) { var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = 0f; a.playOnAwake = false; a.Play(); return a; }
            traffic = Synth(SfxSynth.Traffic()); factory = Synth(SfxSynth.Factory()); crowd = Synth(SfxSynth.Crowd()); leaves = Synth(SfxSynth.Leaves()); oldTown = Synth(SfxSynth.OldTown()); trams = Synth(SfxSynth.Trams());
            river = Loop("amb_water"); river.spatialBlend = 0.6f; river.minDistance = 6f; river.maxDistance = 120f; river.rolloffMode = AudioRolloffMode.Linear;
            for (int i = 0; i < 8; i++)
            {
                var st = new GameObject("Step").AddComponent<AudioSource>();
                st.transform.SetParent(transform);
                st.spatialBlend = 1f; st.minDistance = 1.5f; st.maxDistance = 24f; st.rolloffMode = AudioRolloffMode.Linear; st.playOnAwake = false; st.dopplerLevel = 0;
                stepPool.Add(st);
            }
            music = gameObject.AddComponent<AudioSource>(); music.loop = false; music.playOnAwake = false; music.volume = 0f;
            for (int i = 0; i < 10; i++)
            {
                var s = new GameObject("Voice").AddComponent<AudioSource>();
                s.transform.SetParent(transform);
                s.spatialBlend = 1f; s.minDistance = 2f; s.maxDistance = 40f; s.rolloffMode = AudioRolloffMode.Linear; s.playOnAwake = false; s.dopplerLevel = 0;
                pool.Add(s);
            }
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetFloat("evo_vol_master", master); PlayerPrefs.SetFloat("evo_vol_music", musicVolume);
            PlayerPrefs.SetFloat("evo_vol_amb", ambienceVolume); PlayerPrefs.SetFloat("evo_vol_voice", voiceVolume);
        }

        AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Art/Sound/" + name);
            clips[name] = c;
            return c;
        }

        AudioSource Loop(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var s = go.AddComponent<AudioSource>();
            s.clip = Clip(name); s.loop = true; s.volume = 0f; s.playOnAwake = false; s.spatialBlend = 0f;
            if (s.clip != null) { s.Play(); s.time = Random.Range(0f, s.clip.length * 0.9f); }
            return s;
        }

        public void Attach(Simulation s)
        {
            if (sim != null) { sim.OnSpeech -= OnSpeech; sim.chronicle.OnEntry -= OnEvent; }
            sim = s; world = s.world;
            sim.OnSpeech += OnSpeech;
            sim.chronicle.OnEntry += OnEvent;
            nextMood = "music_cave";
            musicGap = 6f;
        }

        // ------------------------------------------------------------ voices

        readonly Dictionary<int, float> lastSpoke = new Dictionary<int, float>();

        AudioSource FreeVoice()
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            return null;
        }

        void OnSpeech(Person p, string word)
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.speedIndex > 4 || g.speedIndex == 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 at = WorldView.ToWorld(world, p.pos, 1.6f);
            if ((at - cam.transform.position).sqrMagnitude > 38f * 38f) return;
            if (lastSpoke.TryGetValue(p.id, out var t) && Time.unscaledTime - t < 2.5f) return;
            var src = FreeVoice();
            if (src == null) return;
            lastSpoke[p.id] = Time.unscaledTime;
            float pitch = p.AgeYears < 12 ? 1.5f : p.sex == Sex.Female ? 1.25f : 0.9f;
            pitch *= 0.92f + (p.id % 7) * 0.025f;
            src.transform.position = at;
            src.volume = voiceVolume * master;
            if (string.IsNullOrEmpty(word))
            {
                src.pitch = pitch * Random.Range(0.95f, 1.05f);
                src.clip = Clip("sfx_grunt_0" + (1 + Random.Range(0, 5)));
                if (src.clip != null) src.Play();
            }
            else
            {
                src.pitch = 1f;
                src.clip = VoiceSynth.Word(word, p.AgeYears < 12 ? 2 : p.sex == Sex.Female ? 1 : 0, p.id % 5);
                src.Play();
            }
        }

        /// <summary>A footfall at a place: the sound of what is underfoot (grass, earth, sand, snow, rock, shallow water),
        /// heavier for big bodies, only near the listener and never more than a dozen a second.</summary>
        public void Footstep(Vector3 pos, float weight, bool running)
        {
            if (world == null) return;
            var g = EvolutionGame.Instance;
            if (g == null || g.speedIndex == 0) return;
            var cam = Camera.main;
            if (cam == null || (pos - cam.transform.position).sqrMagnitude > 24f * 24f || stepBudget <= 0f) return;
            stepBudget -= 1f;
            var at = new Vec2(pos.x, pos.z);
            var b = world.BiomeAt(at);
            bool paved = GrassField.Paved.Count > 0 && GrassField.Paved.Contains((Mathf.FloorToInt(pos.x / GrassField.PaveCell), Mathf.FloorToInt(pos.z / GrassField.PaveCell)));
            bool wading = g.WorldView != null && g.WorldView.UnderWater(pos.x, pos.z);
            bool puddly = world.wet > 0.75f && Random.value < 0.35f;      // after heavy rain some steps land in puddles
            SfxSynth.Surface surf = world.snow > 0.3f && b != Biome.Beach && !paved ? SfxSynth.Surface.Snow
                : world.IsWaterAt(at) || world.FloodDepthAt(at) > 0.05f || wading || puddly ? SfxSynth.Surface.Water
                : paved ? SfxSynth.Surface.Stone
                : b == Biome.Beach ? SfxSynth.Surface.Sand
                : b == Biome.Hills ? SfxSynth.Surface.Stone
                : world.wet > 0.5f || b == Biome.Forest ? SfxSynth.Surface.Earth : SfxSynth.Surface.Grass;
            var src = stepPool[stepNext]; stepNext = (stepNext + 1) % stepPool.Count;
            src.transform.position = pos;
            src.clip = SfxSynth.Step(surf, Random.Range(0, 4));
            src.pitch = Random.Range(0.92f, 1.08f) / Mathf.Clamp(weight, 0.6f, 1.6f);
            src.volume = ambienceVolume * master * Mathf.Clamp(weight, 0.4f, 1.4f) * (running ? 0.55f : 0.32f);
            src.Play();
        }

        /// <summary>The beasts near the listener call now and then: cattle low, goats and sheep bleat, horses whinny,
        /// boars grunt as they root, deer bark when people come close and stags roar in the autumn rut.</summary>
        void AnimalCalls(Vector3 cp, float day, float paused)
        {
            animalTimer -= Time.unscaledDeltaTime;
            if (animalTimer > 0f || paused < 0.9f) return;
            animalTimer = Random.Range(3f, 9f);
            var sim = EvolutionGame.Instance?.Sim;
            Animal pick = null; int seen = 0;
            foreach (var a in world.animals)
            {
                if (!a.alive || a.species == Species.Wolf || a.species == Species.Dog || a.species == Species.Fox) continue;
                if ((WorldView.ToWorld(world, a.pos) - cp).sqrMagnitude > 140f * 140f) continue;
                seen++;
                if (Random.Range(0, seen) == 0) pick = a;
            }
            if (pick == null) return;
            bool autumn = world.Season == Season.Autumn;
            int v = Random.Range(0, 3);
            AudioClip clip = null; float vol = 0.6f, range = 160f;
            switch (pick.species)
            {
                case Species.Aurochs: clip = SfxSynth.Low(v); vol = 0.75f; range = 400f; break;
                case Species.Goat:
                case Species.Alpaca: clip = SfxSynth.Bleat(v); vol = 0.55f; break;
                case Species.Horse: if (Random.value < 0.5f) { clip = SfxSynth.Whinny(v); vol = 0.6f; range = 300f; } break;
                case Species.Boar: clip = SfxSynth.BoarGrunt(v); vol = 0.5f; range = 70f; break;
                case Species.Bear: if (Random.value < 0.3f) { PlayAt("sfx_roar_01", WorldView.ToWorld(world, pick.pos, 1.2f), 0.6f, Random.Range(0.75f, 0.9f), 200f); return; } break;
                case Species.Deer:
                    if (autumn && day < 0.6f && Random.value < 0.6f) { clip = SfxSynth.StagRoar(v); vol = 0.85f; range = 700f; }
                    else if (sim != null && PeopleNear(sim, pick.pos, 40f)) { clip = SfxSynth.DeerBark(v); vol = 0.7f; range = 300f; }
                    break;
            }
            if (clip != null) PlaySynth(clip, WorldView.ToWorld(world, pick.pos, 1.2f), vol, Random.Range(0.92f, 1.08f), range);
        }

        static bool PeopleNear(Simulation sim, Vec2 at, float r)
        {
            foreach (var p in sim.AliveNow) if (p.alive && Vec2.SqrDist(p.pos, at) < r * r) return true;
            return false;
        }

        /// <summary>A one-off synthesized sound at a place.</summary>
        /// <summary>A synthesised one-shot at a place (used by the pond life).</summary>
        public void PlaySynthAt(AudioClip c, Vector3 pos, float volume, float pitch = 1f, float maxDist = 60f) => PlaySynth(c, pos, volume, pitch, maxDist);

        void PlaySynth(AudioClip c, Vector3 pos, float volume, float pitch = 1f, float maxDist = 60f)
        {
            var src = FreeVoice();
            if (src == null || c == null) return;
            src.transform.position = pos; src.clip = c; src.pitch = pitch; src.volume = volume * ambienceVolume * master; src.maxDistance = maxDist;
            src.Play();
        }

        /// <summary>A synthesised work sound at a place (crafts seen up close).</summary>
        public void PlayWork(AudioClip c, Vector3 pos, float volume, float pitch = 1f, float maxDist = 30f)
        {
            var g = EvolutionGame.Instance;
            if (g == null || g.speedIndex == 0 || g.speedIndex > 3) return;
            PlaySynth(c, pos, volume, pitch, maxDist);
        }

        /// <summary>A one-off sound at a place in the world (a scream, a howl, an animal).</summary>
        public void PlayAt(string clip, Vector3 pos, float volume = 1f, float pitch = 1f, float maxDist = 60f)
        {
            var src = FreeVoice();
            var c = Clip(clip);
            if (src == null || c == null) return;
            src.transform.position = pos; src.clip = c; src.pitch = pitch; src.volume = volume * ambienceVolume * master; src.maxDistance = maxDist;
            src.Play();
        }

        void OnEvent(ChronicleEntry e)
        {
            if (e.kind == EventKind.War || (e.kind == EventKind.Nature && (e.text.Contains("volcano") || e.text.Contains("Volcano") || e.text.Contains("flood") || e.text.Contains("sickness")))) nextMood = "music_krakatoa";
            else if (e.kind == EventKind.Death && Random.value < 0.4f) nextMood = "music_contemplation";
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 at = WorldView.ToWorld(world, e.where, 1.5f);
            if ((at - cam.transform.position).sqrMagnitude > 50f * 50f) return;
            if (e.text.StartsWith("Rocks crashed") || e.text.StartsWith("A falling rock")) PlaySynth(SfxSynth.Rumble(0), at, 1f, Random.Range(0.85f, 1.1f), 400f);
            if (e.kind == EventKind.Danger) PlayAt(Random.value < 0.5f ? "sfx_scream_01" : "sfx_hurt_0" + (1 + Random.Range(0, 3)), at, 1f, Random.Range(0.9f, 1.1f));
            else if (e.kind == EventKind.Birth) PlayAt("sfx_cute_0" + (Random.value < 0.5f ? 1 : 3), at, 0.8f, 1.3f);
            else if (e.kind == EventKind.Discovery) PlayAt("sfx_ooh", at, 0.9f);
        }

        // ------------------------------------------------------------ frame

        void Update()
        {
            if (sim == null) { var g0 = EvolutionGame.Instance; if (g0 != null && g0.Sim != null) Attach(g0.Sim); else return; }
            var g = EvolutionGame.Instance;
            if (g.Sim != sim) Attach(g.Sim);
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            Vec2 c2 = new Vec2(cp.x, cp.z);
            float ground = world.HeightAt(c2);
            float altitude = Mathf.Clamp01((cp.y - ground) / 250f);
            float hour = world.HourOfDay;
            float day = Mathf.Clamp01(Mathf.Min(hour - 4.5f, 20.5f - hour) / 1.5f);
            bool winter = world.Season == Season.Winter;
            bool snow = world.raining && world.TemperatureAt(world.caveEntrance) < 1f;
            float paused = g.speedIndex == 0 || !g.started ? 0.6f : 1f;

            // What is around the listener
            int green = 0, seaCells = 0, total = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                for (int r = 1; r <= 3; r++)
                {
                    var b = world.BiomeAt(c2 + new Vec2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 90f));
                    total++;
                    if (b == Biome.Forest || b == Biome.Grassland) green++;
                    if (b == Biome.Sea || b == Biome.DeepSea) seaCells++;
                }
            }
            float greenF = green / (float)total, seaF = Mathf.Clamp01(seaCells / (float)total * 2.5f);
            float pondF = 0f;
            foreach (var pd in world.ponds) pondF = Mathf.Max(pondF, Mathf.Clamp01(1f - (Vec2.Dist(pd.center, c2) - pd.radius) / 90f));
            float pondNear = pondF;
            pondF *= 1f - world.pondIce;
            // ice on a pond near by sings and cracks now and then in the cold
            iceTimer -= Time.unscaledDeltaTime;
            if (iceTimer <= 0f)
            {
                iceTimer = Random.Range(12f, 45f);
                if (pondNear > 0.2f && world.pondIce > 0.3f && paused > 0.9f)
                {
                    Vector3 at = cp;
                    float bd = float.MaxValue;
                    foreach (var pd in world.ponds) { float d = Vec2.SqrDist(pd.center, c2); if (d < bd) { bd = d; at = WorldView.ToWorld(world, pd.center + new Vec2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * pd.radius * 0.6f); } }
                    PlaySynth(SfxSynth.IceCrack(Random.Range(0, 3)), at, 0.6f, Random.Range(0.9f, 1.1f), 120f);
                }
            }

            float amb = ambienceVolume * master * paused;
            // the town: traffic in the motor age, the works while they burn coal, a crowd on the streets by day
            float townNear = 0f, works = 0f, cars = 0f, electric = 0f, oldNear = 0f, tramNear = 0f;
            var cv = CityView.Instance;
            if (cv != null)
                foreach (var t in sim.tribes)
                {
                    if (!t.extinct && t.era >= Era.BronzeAge && t.townsfolk >= 40f)
                    {
                        // round fifteen: the sound of a town in each age (hooves and voices before engines, trams later)
                        if (!cv.TryCentre(t.id, out var oc)) oc = WorldView.ToWorld(sim.world, t.home, 0f);
                        float n0 = Mathf.Clamp01(1f - Vector3.Distance(oc, cp) / (350f + Mathf.Sqrt(t.townsfolk) * 1.5f));
                        if (t.era <= Era.MillsAndPrint || (t.era <= Era.EnginesAndWires && !sim.TribeHas(t.id, Idea.Cars))) oldNear = Mathf.Max(oldNear, n0 * (t.era <= Era.IronAge ? 0.7f : 1f));
                        if (t.transport >= 4 && t.era <= Era.Modern) tramNear = Mathf.Max(tramNear, n0);
                    }
                    if (t.extinct || t.townsfolk < 300f || t.era < Era.Industry || !cv.TryCentre(t.id, out var tc)) continue;
                    float near = Mathf.Clamp01(1f - Vector3.Distance(tc, cp) / (600f + Mathf.Sqrt(t.townsfolk) * 1.5f));
                    townNear = Mathf.Max(townNear, near);
                    works = Mathf.Max(works, near * t.dirtyPower * (t.era <= Era.Modern ? 1f : 0.4f));
                    if (sim.TribeHas(t.id, Idea.Cars)) cars = Mathf.Max(cars, near);
                    if (t.era >= Era.NearFuture) electric = Mathf.Max(electric, near);
                }
            float spaceMute = SpaceView.Active ? 0f : 1f;
            float streets = hour > 6.5f && hour < 23f ? 1f : 0.25f;
            // electric traffic of the near future: a soft whine and tyre hiss, much quieter than engines
            Fade(traffic, amb * spaceMute * cars * 0.55f * streets * (1f - altitude * 0.7f) * (1f - electric * 0.7f));
            if (traffic != null) traffic.pitch = Mathf.Lerp(1f, 1.6f, electric);
            Fade(factory, amb * spaceMute * works * 0.4f * (day > 0.2f ? 1f : 0.5f));
            Fade(crowd, amb * spaceMute * townNear * 0.35f * day * (1f - altitude));
            Fade(oldTown, amb * spaceMute * oldNear * 0.45f * (hour > 6f && hour < 21.5f ? 1f : 0.15f) * (1f - altitude));
            Fade(trams, amb * spaceMute * tramNear * 0.35f * streets * (1f - altitude));
            OldTownLevel = oldNear; TramLevel = tramNear;
            amb *= spaceMute;                    // no birds, wind or surf in space
            amb *= 1f - Mathf.Max(townNear * 0.6f, oldNear * 0.3f);         // the city drowns out the countryside
            // the birds' day: a full dawn chorus, quieter in the midday heat, a little evensong
            float chorus = hour > 4.3f && hour < 8f ? 1f + 0.8f * Mathf.Sin(Mathf.Clamp01((hour - 4.3f) / 3.7f) * Mathf.PI) : hour > 11.5f && hour < 15.5f ? 0.5f : hour > 18f && hour < 20.5f ? 1.15f : 1f;
            Fade(birds, amb * day * greenF * chorus * (winter ? 0.25f : 1f) * (world.raining ? 0.2f : 1f) * (1f - altitude) * 0.7f);
            Fade(night, amb * (1f - day) * (winter ? 0.1f : 0.8f) * (1f - altitude) * (world.raining ? 0.3f : 1f));
            Fade(wind, amb * (0.12f + altitude * 0.6f + (world.storm ? 0.5f : 0f) + (snow ? 0.25f : 0f)));
            Fade(rain, amb * (world.raining && !snow ? (world.storm ? 1f : 0.7f) : 0f));
            Fade(sea, amb * seaF * (0.5f + (world.storm ? 0.4f : 0f)));
            Fade(water, amb * pondF * 0.6f);
            // wind in the leaves under trees: louder with the wind, gone when the branches are bare
            int treesNear = 0;
            for (int i = 0; i < 8; i++) { var b = world.BiomeAt(c2 + new Vec2(Mathf.Cos(i * 0.785f), Mathf.Sin(i * 0.785f)) * 35f); if (b == Biome.Forest) treesNear++; }
            if (world.BiomeAt(c2) == Biome.Forest) treesNear += 3;
            float leafy = winter ? 0.25f : 1f;
            Fade(leaves, amb * Mathf.Clamp01(treesNear / 8f) * leafy * (0.15f + world.wind * 0.85f) * (1f - altitude) * 0.55f);

            // summer insects in warm, green, dry daylight
            float warm = Mathf.Clamp01((world.TemperatureAt(c2) - 14f) / 10f);
            Fade(insects, amb * day * greenF * warm * (world.raining ? 0f : 1f) * (1f - altitude) * 0.35f);
            // a frog chorus from a pond near by on warm spring and summer nights (and a little at dusk)
            float frogSeason = world.DayOfYear > 30f && world.DayOfYear < 200f ? 1f : 0f;
            float frogWarm = Mathf.Clamp01((world.TemperatureAt(c2) - 9f) / 8f);
            Fade(frogs, amb * (1f - day * 0.85f) * pondF * frogSeason * frogWarm * (1f - altitude) * 0.4f);
            // the nearest river: its rush grows with a flood
            float rbest = float.MaxValue; Vector3 rpos = cp;
            foreach (var rv in world.rivers)
                for (int i = 0; i < rv.path.Count; i += 2)
                {
                    float d = Vec2.SqrDist(rv.path[i], c2);
                    if (d < rbest) { rbest = d; rpos = new Vector3(rv.path[i].x, rv.level[i], rv.path[i].y); }
                }
            river.transform.position = rpos;
            Fade(river, amb * (rbest < 160f * 160f ? 0.75f + world.flood * 0.6f : 0f));
            stepBudget = Mathf.Min(12f, stepBudget + Time.unscaledDeltaTime * 12f);

            // thunder rolls in storms, sometimes close, sometimes far
            if (world.storm && paused > 0.9f)
            {
                thunderTimer -= Time.unscaledDeltaTime;
                if (thunderTimer <= 0f)
                {
                    thunderTimer = Random.Range(12f, 45f);
                    int v = Random.Range(0, 4);
                    var ts = FreeVoice();
                    if (ts != null)
                    {
                        ts.transform.position = cp; ts.clip = SfxSynth.Thunder(v); ts.pitch = Random.Range(0.85f, 1.05f);
                        ts.volume = amb * (v % 2 == 0 ? 1f : 0.6f); ts.maxDistance = 1000f; ts.Play();
                        if (v % 2 == 0) WorldView.Lightning();
                    }
                }
            }
            // work you can hear: stone being knapped, wood being chopped, building
            workTimer -= Time.unscaledDeltaTime;
            if (workTimer <= 0f && paused > 0.9f && g.speedIndex <= 3)
            {
                workTimer = Random.Range(0.35f, 0.9f);
                foreach (var p in sim.people)
                {
                    if (!p.alive || !p.action.arrived) continue;
                    Vector3 at = WorldView.ToWorld(world, p.pos, 1f);
                    if ((at - cp).sqrMagnitude > 28f * 28f) continue;
                    var k = p.action.kind;
                    if (k == ActionKind.Build || (k == ActionKind.Gather && p.action.node != null && p.action.node.kind == NodeKind.Tree)) { PlaySynth(SfxSynth.Chop(Random.Range(0, 3)), at, 0.6f, Random.Range(0.9f, 1.1f), 40f); break; }
                    if (k == ActionKind.Plant || (k == ActionKind.Gather && p.action.node != null && p.action.node.kind == NodeKind.RootPatch)) { if (Random.value < 0.6f) { PlaySynth(SfxSynth.Dig(Random.Range(0, 3)), WorldView.ToWorld(world, p.pos, 0.1f), 0.45f, Random.Range(0.9f, 1.1f), 25f); break; } }
                    if (k == ActionKind.MakeFire && Random.value < 0.5f) { PlaySynth(SfxSynth.FireMaking(sim.TribeHas(p.tribe, Idea.FireBySparks) && Random.value < 0.5f ? 1 : 0), WorldView.ToWorld(world, p.pos, 0.4f), 0.45f, Random.Range(0.92f, 1.08f), 22f); break; }
                }
            }
            // gulls crying over the shore, crows cawing over the fields
            gullTimer -= Time.unscaledDeltaTime;
            if (gullTimer <= 0f && paused > 0.9f && day > 0.4f)
            {
                gullTimer = Random.Range(3f, 10f);
                if ((Birds.NearestGull - cp).sqrMagnitude < 250f * 250f)
                    PlaySynth(SfxSynth.Gull(Random.Range(0, 3)), Birds.NearestGull, 0.6f, Random.Range(0.9f, 1.15f), 260f);
            }
            crowTimer -= Time.unscaledDeltaTime;
            if (crowTimer <= 0f && paused > 0.9f && day > 0.3f)
            {
                crowTimer = Random.Range(5f, 16f);
                if ((Birds.NearestCrow - cp).sqrMagnitude < 220f * 220f)
                    PlaySynth(SfxSynth.Caw(Random.Range(0, 4)), Birds.NearestCrow, 0.55f, Random.Range(0.92f, 1.08f), 220f);
            }
            AnimalCalls(cp, day, paused);

            // Nearest fire crackles
            Fire nearest = null; float best = 60f * 60f;
            foreach (var f in world.fires)
            {
                if (!f.alive) continue;
                float d = (WorldView.ToWorld(world, f.pos) - cp).sqrMagnitude;
                if (d < best) { best = d; nearest = f; }
            }
            if (nearest != null) { fire.transform.position = WorldView.ToWorld(world, nearest.pos, 0.5f); Fade(fire, amb * (nearest.kind == FireKind.Wild ? 1f : 0.8f)); }
            else Fade(fire, 0f);

            // talk and laughter round the evening fire
            fireTalk -= Time.unscaledDeltaTime;
            if (fireTalk <= 0f && nearest != null && nearest.kind != FireKind.Wild && best < 30f * 30f && paused > 0.9f)
            {
                fireTalk = Random.Range(3f, 9f);
                Person who = null; int n = 0;
                foreach (var p in sim.people)
                {
                    if (!p.alive || p.Stage == LifeStage.Baby || sim.IsAsleep(p) || (p.pos - nearest.pos).Length > 5f) continue;
                    n++;
                    if (Random.Range(0, n) == 0) who = p;
                }
                if (who != null && n >= 2)
                {
                    int voice = who.AgeYears < 12 ? 2 : who.sex == Sex.Female ? 1 : 0;
                    string[] laughs = { "hahaha", "hahah", "hehehe", "haha" };
                    var c = Random.value < 0.45f ? VoiceSynth.Word(laughs[Random.Range(0, laughs.Length)], voice, who.id % 5) : null;
                    if (c != null) PlaySynth(c, WorldView.ToWorld(world, who.pos, 1.5f), 0.7f * voiceVolume / Mathf.Max(0.01f, ambienceVolume), Random.Range(0.95f, 1.1f), 35f);
                    else
                    {
                        string w = null; int k = 0;
                        foreach (var wd in sim.TribeOf(who).lexicon.words.Values) { k++; if (Random.Range(0, k) == 0) w = wd.sound; }
                        lastSpoke.Remove(who.id);
                        OnSpeech(who, w);
                    }
                }
            }

            // children at play: shrieks and laughter while they chase each other
            playTimer -= Time.unscaledDeltaTime;
            if (playTimer <= 0f && paused > 0.9f)
            {
                playTimer = Random.Range(1.8f, 5f);
                Person kid = null; float kd = 30f * 30f;
                foreach (var p in sim.people)
                {
                    if (!p.alive || p.AgeYears < 3f || p.AgeYears >= 12f || p.action.kind != ActionKind.Wander || p.action.reason == null) continue;
                    string rr = p.action.reason;
                    if (!(rr.StartsWith("Tag") || rr.StartsWith("I'll catch") || rr.StartsWith("Snowball") || rr.StartsWith("Watch out") || rr.StartsWith("Let's make a snowman") || rr.StartsWith("Wheee"))) continue;
                    float d = (WorldView.ToWorld(world, p.pos) - cp).sqrMagnitude;
                    if (d < kd) { kd = d; kid = p; }
                }
                if (kid != null)
                {
                    string[] calls = { "hahaha", "aaah", "wheee", "heehee", "hahah", "eee" };
                    var c = VoiceSynth.Word(calls[Random.Range(0, calls.Length)], 2, kid.id % 5);
                    if (c != null) PlaySynth(c, WorldView.ToWorld(world, kid.pos, 1.1f), 0.6f * voiceVolume / Mathf.Max(0.01f, ambienceVolume), Random.Range(1.05f, 1.3f), 40f);
                }
            }
            // people sitting together by day talk among themselves
            chatTimer -= Time.unscaledDeltaTime;
            if (chatTimer <= 0f && paused > 0.9f && day > 0.3f)
            {
                chatTimer = Random.Range(4f, 10f);
                Person who = null; int n = 0;
                foreach (var p in sim.people)
                {
                    if (!p.alive || p.AgeYears < 6f || p.action.kind != ActionKind.Socialize || !p.action.arrived) continue;
                    if ((WorldView.ToWorld(world, p.pos) - cp).sqrMagnitude > 25f * 25f) continue;
                    n++;
                    if (Random.Range(0, n) == 0) who = p;
                }
                if (who != null && n >= 2)
                {
                    string w = null; int k = 0;
                    foreach (var wd in sim.TribeOf(who).lexicon.words.Values) { k++; if (Random.Range(0, k) == 0) w = wd.sound; }
                    lastSpoke.Remove(who.id);
                    OnSpeech(who, w);
                }
            }

            // small children near the camera: a baby crying for its mother, or a toddler's giggle
            babyTimer -= Time.unscaledDeltaTime;
            if (babyTimer <= 0f && paused > 0.9f)
            {
                babyTimer = Random.Range(1.5f, 3.5f);
                Person cry = null, laugh = null; float bc = 25f * 25f, bl = 20f * 20f;
                float tt = Time.time;
                foreach (var p in sim.people)
                {
                    if (!p.alive || p.AgeYears >= 6f) continue;
                    float d = (WorldView.ToWorld(world, p.pos) - cp).sqrMagnitude;
                    if (d < bc && CreatureView.Crying(sim, p, tt)) { bc = d; cry = p; }
                    else if (d < bl && CreatureView.Giggling(sim, p, tt)) { bl = d; laugh = p; }
                }
                if (cry != null) { PlaySynth(SfxSynth.BabyCry(cry.id % 3), WorldView.ToWorld(world, cry.pos, 0.8f), 0.55f * voiceVolume / Mathf.Max(0.01f, ambienceVolume), Random.Range(0.94f, 1.08f), 30f); babyTimer = 2.6f; }
                else if (laugh != null && Random.value < 0.5f) PlaySynth(SfxSynth.BabyLaugh(laugh.id % 3), WorldView.ToWorld(world, laugh.pos, 0.8f), 0.5f * voiceVolume / Mathf.Max(0.01f, ambienceVolume), Random.Range(0.95f, 1.12f), 22f);
            }

            // Occasional calls
            oneShotTimer -= Time.unscaledDeltaTime;
            if (oneShotTimer <= 0 && paused > 0.9f)
            {
                oneShotTimer = Random.Range(4f, 14f);
                Vector3 near = cp + new Vector3(Random.Range(-40f, 40f), 0, Random.Range(-40f, 40f));
                near.y = world.HeightAt(new Vec2(near.x, near.z)) + 4f;
                if (day > 0.5f && greenF > 0.2f && !winter && !world.raining) PlayAt(Random.value < 0.5f ? "sfx_bird" : "sfx_bird2", near, 0.5f, Random.Range(0.9f, 1.15f), 80f);
                else if (day < 0.3f)
                {
                    Animal wolf = null; float wb = 700f * 700f;
                    foreach (var a in world.animals) if (a.alive && a.species == Species.Wolf) { float d = (WorldView.ToWorld(world, a.pos) - cp).sqrMagnitude; if (d < wb) { wb = d; wolf = a; } }
                    if (wolf != null && Random.value < 0.35f) { PlayAt("sfx_howl", WorldView.ToWorld(world, wolf.pos, 1f), 1f, Random.Range(0.9f, 1.1f), 700f); CreatureView.Howl(wolf, world); }
                    else if (pondF > 0.1f && !winter) PlayAt("sfx_frog", near, 0.5f, Random.Range(0.9f, 1.1f), 60f);
                    else PlayAt(Random.value < 0.5f ? "sfx_birdNight" : "sfx_cricket", near, 0.45f, 1f, 70f);
                }
                foreach (var a in world.animals)
                    if (a.alive && a.species == Species.Dog && Random.value < 0.15f && (WorldView.ToWorld(world, a.pos) - cp).sqrMagnitude < 40f * 40f) { PlayAt("sfx_barking_01", WorldView.ToWorld(world, a.pos, 0.6f), 0.7f); break; }
            }

            NightAndSpringCalls(cp, c2, hour, day, paused, greenF, altitude);
            SoundsOfLife(cp, c2, hour, paused, greenF, altitude);
            UpdateMusic(day);
        }

        float iceTimer = 20f, owlTimer = 15f, cuckooTimer = 20f, playTimer = 3f, chatTimer = 6f;

        /// <summary>Tawny owls calling from the woods at night (all year, most in autumn), a cuckoo by day in spring.</summary>
        void NightAndSpringCalls(Vector3 cp, Vec2 c2, float hour, float day, float paused, float greenF, float altitude)
        {
            if (paused < 0.9f || altitude > 0.6f) return;
            int woods = 0;
            for (int i = 0; i < 8; i++) if (world.BiomeAt(c2 + new Vec2(Mathf.Cos(i * 0.785f), Mathf.Sin(i * 0.785f)) * 60f) == Biome.Forest) woods++;
            owlTimer -= Time.unscaledDeltaTime;
            if (owlTimer <= 0f)
            {
                owlTimer = Random.Range(18f, 55f);
                bool night = hour > 20.5f || hour < 5f;
                if (night && woods >= 2 && !world.storm)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(40f, 120f);
                    var at = new Vector3(cp.x + Mathf.Cos(a) * d, 0f, cp.z + Mathf.Sin(a) * d); at.y = world.HeightAt(new Vec2(at.x, at.z)) + 10f;
                    PlaySynth(SfxSynth.Owl(Random.value < 0.3f ? 1 : 0), at, world.Season == Season.Autumn ? 0.5f : 0.38f, Random.Range(0.94f, 1.05f), 200f);
                }
            }
            cuckooTimer -= Time.unscaledDeltaTime;
            if (cuckooTimer <= 0f)
            {
                cuckooTimer = Random.Range(30f, 90f);
                float doy = world.DayOfYear;
                if (doy > 40f && doy < 125f && day > 0.6f && !world.raining && (woods >= 1 || greenF > 0.3f))
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(60f, 160f);
                    var at = new Vector3(cp.x + Mathf.Cos(a) * d, 0f, cp.z + Mathf.Sin(a) * d); at.y = world.HeightAt(new Vec2(at.x, at.z)) + 8f;
                    PlaySynth(SfxSynth.Cuckoo(Random.Range(0, 2)), at, 0.4f, Random.Range(0.97f, 1.03f), 250f);
                }
            }
        }

        // ------------------------------------------------------------ birdsong, feasts, crowds and hooves

        float songTimer, clapTimer, hoofTimer; int lastCeremony = -1, lastShowing = -1;
        public static int Songs, Claps, Cheers;
        /// <summary>Songbirds in the trees by season and hour (a dawn chorus in spring, a robin alone in winter), clapping
        /// at a feast, a cheer when a chief is named or a crown put on, and hooves on the trade roads.</summary>
        void SoundsOfLife(Vector3 cp, Vec2 c2, float hour, float paused, float greenF, float altitude)
        {
            if (paused < 0.9f || altitude > 0.5f || SpaceView.Active) return;
            float dt = Time.unscaledDeltaTime;
            float doy = world.DayOfYear;
            songTimer -= dt;
            if (songTimer <= 0f)
            {
                bool spring = doy > 35f && doy < 170f, winter = world.Season == Season.Winter;
                bool dawn = hour > 4.8f && hour < 8.5f, dusk = hour > 18.5f && hour < 21f, dayT = hour > 8.5f && hour < 18.5f;
                float rate = (dawn ? (spring ? 3.5f : 1.6f) : dusk ? 1.2f : dayT ? 0.6f : 0f) * (winter ? 0.3f : 1f) * (world.raining ? 0.2f : 1f) * Mathf.Clamp01(greenF * 1.6f);
                songTimer = rate > 0.01f ? Random.Range(1.5f, 6f) / rate : 8f;
                if (rate > 0.01f)
                {
                    int kind = winter ? 1 : Random.Range(0, 4);
                    float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(12f, 70f);
                    var at = new Vector3(cp.x + Mathf.Cos(a) * d, 0f, cp.z + Mathf.Sin(a) * d); at.y = world.HeightAt(new Vec2(at.x, at.z)) + Random.Range(3f, 9f);
                    PlaySynth(SfxSynth.Songbird(kind, Random.Range(0, 4)), at, kind == 3 ? 0.22f : 0.3f, Random.Range(0.96f, 1.04f), 110f);
                    Songs++;
                }
            }
            // the tribe nearest the camera
            Tribe near = null; float nd = 140f * 140f;
            foreach (var t in sim.tribes) { if (t.extinct) continue; float d = Vec2.SqrDist(t.home, c2); if (d < nd) { nd = d; near = t; } }
            // round twenty: the town scenes' own sounds and voices follow the town in view, not the tribe's home (in a big
            // town most scenes are hundreds of metres from it, and they were silent)
            var townNear = AgeLife.Instance != null ? AgeLife.Instance.Town : null;
            if (townNear != null) { RoundTwelveSounds(cp, townNear, dt, hour); RoundNineteenSounds(cp, townNear, dt, hour); RoundTwentyFourSounds(cp, townNear, dt); TownVoices(cp, townNear, dt); }
            if (near == null) return;
            var home = WorldView.ToWorld(world, near.home, 1.5f);
            // a feast: hands clapping to the music
            clapTimer -= dt;
            if (clapTimer <= 0f)
            {
                clapTimer = 3.6f;
                int dancing = 0;
                foreach (var p in sim.Members(near.id)) if (p.action.kind == ActionKind.Dance && p.action.arrived) dancing++;
                if (dancing >= 3) { PlaySynth(SfxSynth.Clapping(near.id % 3), home, Mathf.Clamp01(0.15f + dancing * 0.04f), 1f, 90f); Claps++; }
            }
            // a ceremony or a showing begins: the crowd cheers
            int cer = sim.InCeremony(near) ? (int)(near.ceremonyUntil / 60) : -1;
            if (cer >= 0 && cer != lastCeremony && Mathf.Repeat(hour, 24f) > 9.5f) { lastCeremony = cer; PlaySynth(SfxSynth.Cheer(Random.Range(0, 3)), home, 0.6f, 1f, 150f); Cheers++; }
            var sh = sim.ShowingOf(near.id);
            int shk = sh != null ? sh.who * 100 + (int)sh.idea : -1;
            if (sh != null && shk != lastShowing && sim.world.minute > sh.until - 70) { lastShowing = shk; PlaySynth(SfxSynth.Cheer(2), WorldView.ToWorld(world, sh.at, 1.5f), 0.35f, 1.15f, 90f); Cheers++; }
            RoundEightSounds(cp, near, home, dt, hour);
            // hooves on the road
            hoofTimer -= dt;
            if (hoofTimer <= 0f)
            {
                hoofTimer = 2.4f;
                if (Caravans.Shown > 0 && Caravans.FirstHooves && Caravans.FirstCaravan != Vector3.zero && (Caravans.FirstCaravan - cp).sqrMagnitude < 60f * 60f)
                    PlaySynth(SfxSynth.Hooves(near.era >= Era.MillsAndPrint), Caravans.FirstCaravan, 0.45f, Random.Range(0.95f, 1.05f), 60f);
            }
        }

        float gustTimer, tollTimer, coughTimer, engineTimer, festTimer;
        public static int Gusts, Tolls, Coughs, Engines, FestSounds;
        /// <summary>Round seven and eight: hurricane gusts, the plague bell and coughing, tractor and combine engines, music
        /// and cheers at the taverna, the harvest festival and the games.</summary>
        void RoundEightSounds(Vector3 cp, Tribe near, Vector3 home, float dt, float hour)
        {
            if (world.minute < world.hurricaneUntil)
            {
                gustTimer -= dt;
                if (gustTimer <= 0f) { gustTimer = Random.Range(2.5f, 4.5f); var a = Random.Range(0f, 6.283f); PlaySynth(SfxSynth.StormGust(Random.Range(0, 3)), cp + new Vector3(Mathf.Cos(a) * 15f, 4f, Mathf.Sin(a) * 15f), 0.75f, Random.Range(0.9f, 1.1f), 200f); Gusts++; }
            }
            bool plague = sim.Plague(near);
            tollTimer -= dt;
            if (plague && tollTimer <= 0f && hour > 7f && hour < 20f) { tollTimer = 9f; PlaySynth(SfxSynth.Bell(), home + Vector3.up * 8f, 0.3f, 0.62f, 220f); Tolls++; }
            coughTimer -= dt;
            if (coughTimer <= 0f)
            {
                coughTimer = Random.Range(4f, 9f);
                Person sick = null; float sd = 40f * 40f;
                foreach (var p in sim.Members(near.id))
                {
                    if (p.sickness < 0.25f && !plague) continue;
                    var pw = WorldView.ToWorld(world, p.pos, 1.5f); float d = (pw - cp).sqrMagnitude;
                    if (d < sd) { sd = d; sick = p; }
                }
                if (sick != null) { PlaySynth(SfxSynth.Cough(Random.Range(0, 3)), WorldView.ToWorld(world, sick.pos, 1.5f), 0.3f, sick.AgeYears < 12 ? 1.35f : sick.sex == Sex.Female ? 1.15f : 0.95f, 35f); Coughs++; }
            }
            // the town's scenes near the camera: engines in the fields, music at the taverna, cheers at the festival and the games
            var al = AgeLife.Instance; if (al == null) return;
            engineTimer -= dt; festTimer -= dt;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null || !v.go.activeInHierarchy) continue;
                float d2 = (v.look - cp).sqrMagnitude;
                if (d2 > 90f * 90f) continue;
                bool tractor = v.name.StartsWith("S28"), combine = v.name.StartsWith("S29");
                if ((tractor || combine) && engineTimer <= 0f)
                {
                    var mover = v.go.transform.Find(tractor ? "Tractor" : "Combine");
                    PlaySynth(SfxSynth.Engine(combine), mover != null ? mover.position : v.look, 0.55f, Random.Range(0.97f, 1.03f), 80f); engineTimer = 1.95f; Engines++;
                }
                if (festTimer <= 0f && (v.name.StartsWith("T2 ") || v.name.StartsWith("S27") || v.name.StartsWith("T15") || v.name.StartsWith("T11") || v.name.StartsWith("T12")))
                {
                    festTimer = Random.Range(3.5f, 6f);
                    int inst = near.era <= Era.NewStoneAge ? 0 : near.era <= Era.IronAge ? 1 : near.era <= Era.MillsAndPrint ? 2 : near.era <= Era.EnginesAndWires ? 3 : near.era <= Era.Information ? 4 : 5;
                    if (v.name.StartsWith("T2 ") || v.name.StartsWith("S27")) PlaySynth(SfxSynth.Tune(inst, Random.Range(0, 3)), v.look, 0.35f, 1f, 60f);
                    else PlaySynth(SfxSynth.Cheer(Random.Range(0, 3)), v.look, 0.5f, Random.Range(0.95f, 1.05f), 120f);
                    FestSounds++;
                }
            }
        }

        float bellTimer, crierTimer, radioTimer, chantTimer, hornTimer, blazeTimer, sirenTimer, anvilTimer, nightTimer, busTimer;
        public static int RoundTwelve;
        /// <summary>Round twelve: sounds for the scenes of rounds ten to twelve near the camera: the school bell, the crier's
        /// handbell, a radio playing, chants at a rally or a march, cheers at graduation, the lighthouse horn in fog or at
        /// night, a house fire with its sirens, the ambulance, the smith's anvil, music from the café and the cinema, the
        /// night bus.</summary>
        void RoundTwelveSounds(Vector3 cp, Tribe near, float dt, float hour)
        {
            var al = AgeLife.Instance; if (al == null) return;
            bellTimer -= dt; crierTimer -= dt; radioTimer -= dt; chantTimer -= dt; hornTimer -= dt; blazeTimer -= dt; sirenTimer -= dt; anvilTimer -= dt; nightTimer -= dt; busTimer -= dt;
            int inst = near.era <= Era.IronAge ? 1 : near.era <= Era.MillsAndPrint ? 2 : near.era <= Era.EnginesAndWires ? 3 : near.era <= Era.Information ? 4 : 5;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null || !v.go.activeInHierarchy) continue;
                float d2 = (v.look - cp).sqrMagnitude;
                if (d2 > 110f * 110f) continue;
                string n = v.name;
                if (n.StartsWith("V2 ") && bellTimer <= 0f && hour > 7.7f && hour < 8.2f) { bellTimer = 1.2f; PlaySynth(SfxSynth.Bell(), v.look + Vector3.up * 5f, 0.3f, 2.1f, 120f); RoundTwelve++; }
                else if (n.StartsWith("W6 ") && crierTimer <= 0f) { crierTimer = Random.Range(2.5f, 4f); PlaySynth(SfxSynth.Bell(), v.look + Vector3.up, 0.25f, 2.6f, 70f); RoundTwelve++; }
                else if ((n.StartsWith("W8 ") || n.StartsWith("W9 ")) && radioTimer <= 0f) { radioTimer = Random.Range(4f, 6f); PlaySynth(SfxSynth.Tune(n.StartsWith("W8 ") ? 3 : 4, Random.Range(0, 3)), v.look, 0.22f, 1f, 30f); RoundTwelve++; }
                else if ((n.StartsWith("W3 ") || n.StartsWith("W5 ")) && chantTimer <= 0f) { chantTimer = Random.Range(3f, 5f); PlaySynth(Random.value < 0.5f ? SfxSynth.Crowd() : SfxSynth.Cheer(Random.Range(0, 3)), v.look, 0.45f, Random.Range(0.95f, 1.05f), 110f); RoundTwelve++; }
                else if (n.StartsWith("V3 ") && sim.Graduation(near) && chantTimer <= 0f) { chantTimer = 4f; PlaySynth(SfxSynth.Cheer(Random.Range(0, 3)), v.look, 0.5f, 1.05f, 120f); RoundTwelve++; }
                else if ((n.StartsWith("V4 ") || n.StartsWith("X17")) && hornTimer <= 0f && (world.fog > 0.3f || sim.world.IsNight)) { hornTimer = 30f; PlaySynth(SfxSynth.ShipHorn(), v.look, 0.5f, 0.7f, 600f); RoundTwelve++; }
                else if (n.StartsWith("X4 ") && sim.InTownFire(near))
                {
                    if (blazeTimer <= 0f) { blazeTimer = 4.6f; PlaySynth(SfxSynth.Blaze(), v.look, 0.6f, Random.Range(0.95f, 1.05f), 120f); RoundTwelve++; }
                    if (sirenTimer <= 0f && near.brigade >= 2) { sirenTimer = 9f; PlaySynth(near.brigade >= 3 ? SfxSynth.Siren(near.era >= Era.Modern ? 1 : 0) : SfxSynth.Bell(), v.look, 0.4f, near.brigade >= 3 ? 1f : 2.3f, 250f); RoundTwelve++; }
                }
                else if (n.StartsWith("X3 ") && sirenTimer <= 0f) { sirenTimer = Random.Range(20f, 40f); PlaySynth(SfxSynth.Siren(1), v.look, 0.3f, 1f, 250f); RoundTwelve++; }
                else if (n.StartsWith("X6 ") && anvilTimer <= 0f) { anvilTimer = 0.8f; PlaySynth(SfxSynth.Anvil(Random.Range(0, 3)), v.look, 0.4f, Random.Range(0.97f, 1.03f), 60f); RoundTwelve++; }
                else if ((n.StartsWith("X11") || n.StartsWith("X12")) && nightTimer <= 0f) { nightTimer = Random.Range(4f, 7f); PlaySynth(SfxSynth.Tune(inst, Random.Range(0, 3)), v.look, 0.25f, 1f, 50f); RoundTwelve++; }
                else if (n.StartsWith("Y6 ") && nightTimer <= 0f && sim.Holiday(near) == "new year") { nightTimer = Random.Range(1f, 2.5f); PlaySynth(near.era >= Era.Industry ? SfxSynth.Firework(Random.Range(0, 3)) : SfxSynth.Cheer(Random.Range(0, 3)), v.look + Vector3.up * 20f, 0.5f, Random.Range(0.9f, 1.1f), 300f); RoundTwelve++; }
                else if ((n.StartsWith("Y7 ") || n.StartsWith("Y9 ")) && nightTimer <= 0f && sim.Holiday(near) != null) { nightTimer = Random.Range(3f, 5f); PlaySynth(SfxSynth.Tune(inst, Random.Range(0, 3)), v.look, 0.4f, 1f, 90f); RoundTwelve++; }
                else if (n.StartsWith("Y13") && chantTimer <= 0f && hour < 10f) { chantTimer = Random.Range(4f, 6f); PlaySynth(SfxSynth.Crowd(), v.look, 0.4f, 1.1f, 70f); RoundTwelve++; }
                else if ((n.StartsWith("Z6 ") || n.StartsWith("Z7 ") || n.StartsWith("Z8 ") || n.StartsWith("Z9 ")) && nightTimer <= 0f) { nightTimer = Random.Range(3f, 5f); int ins = n.StartsWith("Z6 ") ? Mathf.Min(inst, 2) : n.StartsWith("Z7 ") ? 3 : 5; PlaySynth(SfxSynth.Tune(ins, Random.Range(0, 3)), v.look, n.StartsWith("Z7 ") ? 0.35f : 0.45f, 1f, 60f); RoundTwelve++; }
                else if ((n.StartsWith("Z1 ") || n.StartsWith("Z2 ")) && anvilTimer <= 0f) { anvilTimer = Random.Range(0.5f, 0.9f); PlaySynth(SfxSynth.Knap(Random.Range(0, 3)), v.look, 0.3f, Random.Range(0.9f, 1.1f), 45f); RoundTwelve++; }
                else if ((n.StartsWith("Z3 ") || n.StartsWith("Z5 ")) && busTimer <= 0f) { busTimer = 2f; PlaySynth(SfxSynth.Engine(true), v.look, 0.3f, 0.7f, 70f); RoundTwelve++; }
                else if (n.StartsWith("Z10") && chantTimer <= 0f) { chantTimer = Random.Range(3f, 7f); PlaySynth(SfxSynth.Bark(Random.Range(0, 4)), v.look, 0.4f, Random.Range(0.9f, 1.15f), 60f); RoundTwelve++; }
                else if (n.StartsWith("Z11") && chantTimer <= 0f) { chantTimer = Random.Range(2f, 4f); PlaySynth(SfxSynth.Coo(Random.Range(0, 3)), v.look, 0.25f, 1f, 30f); RoundTwelve++; }
                else if (n.StartsWith("Z12") && chantTimer <= 0f) { chantTimer = Random.Range(3f, 6f); PlaySynth(SfxSynth.Bleat(Random.Range(0, 3)), v.look, 0.35f, 1.1f, 50f); RoundTwelve++; }
                else if (n.StartsWith("Z13") && hornTimer <= 0f) { hornTimer = Random.Range(8f, 15f); PlaySynth(SfxSynth.Whinny(Random.Range(0, 3)), v.look, 0.35f, 1f, 80f); RoundTwelve++; }
                else if (n.StartsWith("X13") && busTimer <= 0f) { busTimer = 2f; var bus = v.go.transform.Find("Bus"); PlaySynth(SfxSynth.Engine(true), bus != null ? bus.position : v.look, 0.35f, 0.8f, 80f); RoundTwelve++; }
            }
        }

        float steamTimer, crackleTimer, cheerTimer, yardTimer, auctionTimer, quakeTimer;
        public static int RoundNineteen;
        /// <summary>Round nineteen: sounds for the scenes of rounds eighteen and nineteen near the camera: the steam
        /// carriage puffing, the first car's engine, the crackle of the first radio, cheers at the fair, the parade and sports
        /// day, sirens at the flood and in the rubble, children at break, the school bell, the wedding bells, the auctioneer's
        /// gavel, the noise of the exchange floor.</summary>
        void RoundNineteenSounds(Vector3 cp, Tribe near, float dt, float hour)
        {
            var al = AgeLife.Instance; if (al == null) return;
            steamTimer -= dt; crackleTimer -= dt; cheerTimer -= dt; yardTimer -= dt; auctionTimer -= dt; quakeTimer -= dt;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null || !v.go.activeInHierarchy) continue;
                if ((v.look - cp).sqrMagnitude > 110f * 110f) continue;
                string n = v.name;
                if (n.StartsWith("N1 ") && steamTimer <= 0f) { steamTimer = 1.9f; var d = v.go.GetComponentInChildren<Driver>(); PlaySynth(SfxSynth.Chuff(), d != null ? d.transform.position : v.look, 0.4f, 1f, 70f); RoundNineteen++; }
                else if ((n.StartsWith("N2 ") || n.StartsWith("M2 ")) && steamTimer <= 0f) { steamTimer = 2f; var d = v.go.GetComponentInChildren<Driver>(); PlaySynth(SfxSynth.Engine(false), d != null ? d.transform.position : v.look, 0.3f, n.StartsWith("N2 ") ? 0.8f : 1.1f, 60f); RoundNineteen++; }
                else if (n.StartsWith("N4 ") && crackleTimer <= 0f) { crackleTimer = 2.9f; PlaySynth(SfxSynth.RadioCrackle(), v.look + Vector3.up * 3f, 0.35f, 1f, 50f); RoundNineteen++; }
                else if ((n.StartsWith("N5 ") || n.StartsWith("N9 ") || n.StartsWith("M6 ") || n.StartsWith("M12")) && cheerTimer <= 0f) { cheerTimer = Random.Range(4f, 7f); PlaySynth(n.StartsWith("M6 ") ? SfxSynth.Crowd() : SfxSynth.Cheer(Random.Range(0, 3)), v.look, 0.4f, Random.Range(0.95f, 1.1f), 110f); RoundNineteen++; }
                else if ((n.StartsWith("N6 ") || n.StartsWith("N7 ")) && quakeTimer <= 0f && near.era >= Era.EnginesAndWires) { quakeTimer = Random.Range(15f, 30f); PlaySynth(SfxSynth.Siren(near.era >= Era.Modern ? 1 : 0), v.look, 0.3f, 1f, 250f); RoundNineteen++; }
                else if (n.StartsWith("M10") && yardTimer <= 0f) { yardTimer = 5.5f; PlaySynth(SfxSynth.Playground(), v.look, 0.35f, 1.45f, 90f); RoundNineteen++; }
                else if (n.StartsWith("M9 ") && yardTimer <= 0f && hour < 9f) { yardTimer = 30f; PlaySynth(SfxSynth.Bell(), v.look + Vector3.up * 5f, 0.25f, 2.4f, 140f); RoundNineteen++; }
                else if (n.StartsWith("M1 ") && cheerTimer <= 0f) { cheerTimer = 6f; PlaySynth(SfxSynth.Bell(), v.look + Vector3.up * 8f, 0.35f, Random.Range(1f, 1.3f), 250f); RoundNineteen++; }
                else if (n.StartsWith("M7 ") && auctionTimer <= 0f) { auctionTimer = Random.Range(3f, 6f); PlaySynth(SfxSynth.Knap(Random.Range(0, 3)), v.look + Vector3.up, 0.35f, 0.6f, 50f); RoundNineteen++; }
                else if ((n.StartsWith("M8 ") || n.StartsWith("M5 ")) && auctionTimer <= 0f) { auctionTimer = 5.8f; PlaySynth(SfxSynth.Crowd(), v.look, n.StartsWith("M8 ") ? 0.45f : 0.3f, n.StartsWith("M8 ") ? 1.1f : 1f, 80f); RoundNineteen++; }
            }
        }

        // ------------------------------------------------------------ round twenty-four: sounds for the scenes of rounds 22-24
        float musicTimer, bleatTimer, gullTimer24, workTimer24, bangTimer, beastTimer, windTimer;
        public static int RoundTwentyFour;
        void RoundTwentyFourSounds(Vector3 cp, Tribe near, float dt)
        {
            var al = AgeLife.Instance; if (al == null) return;
            musicTimer -= dt; bleatTimer -= dt; gullTimer24 -= dt; workTimer24 -= dt; bangTimer -= dt; beastTimer -= dt; windTimer -= dt;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null || !v.go.activeInHierarchy) continue;
                if ((v.look - cp).sqrMagnitude > 110f * 110f) continue;
                string n = v.name; int sp = n.IndexOf(' '); if (sp < 2) continue; string k = n.Substring(0, sp);
                switch (k)
                {
                    case "J3": case "I9": case "H4":      // music for the feast, the bouzouki night, the Easter dance
                        if (musicTimer <= 0f) { musicTimer = 3.2f; PlaySynth(SfxSynth.Tune(k == "I9" ? 2 : 1, Random.Range(0, 3)), v.look + Vector3.up, 0.35f, 1f, 90f); RoundTwentyFour++; }
                        if (k == "I9" && bangTimer <= 0f) { bangTimer = Random.Range(2f, 4f); PlaySynth(SfxSynth.Knap(Random.Range(0, 3)), v.look, 0.4f, 1.6f, 60f); RoundTwentyFour++; }      // plates breaking
                        break;
                    case "I1":      // the carols and the triangle
                        if (musicTimer <= 0f) { musicTimer = 2.8f; PlaySynth(SfxSynth.Tune(0, Random.Range(0, 3)), v.look, 0.3f, 1.2f, 60f); PlaySynth(SfxSynth.Bell(), v.look + Vector3.up, 0.12f, 3.2f, 40f); RoundTwentyFour++; }
                        break;
                    case "I2": case "I10": case "I12":      // the market crowd, the cinema audience, the club queue
                        if (musicTimer <= 0f) { musicTimer = 5.5f; PlaySynth(SfxSynth.Crowd(), v.look, 0.25f, k == "I10" ? 0.85f : 1f, 80f); RoundTwentyFour++; }
                        break;
                    case "I6": case "I7": case "I8":      // sheep bleating and their bells
                        if (bleatTimer <= 0f) { bleatTimer = Random.Range(1.5f, 3.5f); PlaySynth(SfxSynth.Bleat(Random.Range(0, 3)), v.look, 0.35f, Random.Range(0.9f, 1.2f), 80f); PlaySynth(SfxSynth.Bell(), v.look, 0.08f, Random.Range(2.6f, 3.4f), 60f); RoundTwentyFour++; }
                        break;
                    case "J5": case "J9": case "J6":      // gulls over the boats, the trawler's engine
                        if (gullTimer24 <= 0f) { gullTimer24 = Random.Range(2f, 4.5f); PlaySynth(SfxSynth.Gull(Random.Range(0, 3)), v.look + Vector3.up * 8f, 0.35f, 1f, 120f); if (k == "J9") PlaySynth(SfxSynth.Engine(true), v.look, 0.25f, 0.7f, 90f); RoundTwentyFour++; }
                        break;
                    case "J12":      // the skateboard's wheels
                        if (workTimer24 <= 0f) { workTimer24 = 1.6f; PlaySynth(SfxSynth.Scrape(Random.Range(0, 3)), v.look, 0.3f, 0.8f, 50f); RoundTwentyFour++; }
                        break;
                    case "I4": case "J10": case "J11":      // children playing
                        if (workTimer24 <= 0f) { workTimer24 = 5.5f; PlaySynth(SfxSynth.Playground(), v.look, 0.3f, 1.45f, 70f); RoundTwentyFour++; }
                        break;
                    case "H3":      // the bells and the firecrackers at midnight
                        if (bangTimer <= 0f) { bangTimer = Random.Range(0.8f, 2f); PlaySynth(SfxSynth.Firework(Random.Range(0, 3)), v.look + new Vector3(Random.Range(-5f, 5f), 0.5f, Random.Range(-3f, 3f)), 0.45f, Random.Range(1.2f, 1.6f), 150f); RoundTwentyFour++; }
                        if (musicTimer <= 0f) { musicTimer = 2.5f; PlaySynth(SfxSynth.Bell(), v.look + Vector3.up * 9f, 0.4f, 1f, 250f); }
                        break;
                    case "H6": case "H7": case "H8": case "H9":      // building: trowels, hammers, the mixer
                        if (workTimer24 <= 0f) { workTimer24 = Random.Range(1.2f, 2.5f); PlaySynth(k == "H8" ? SfxSynth.Engine(true) : k == "H9" ? SfxSynth.Scrape(Random.Range(0, 3)) : SfxSynth.Chop(Random.Range(0, 3)), v.look, 0.3f, k == "H8" ? 0.6f : 1f, 70f); RoundTwentyFour++; }
                        break;
                    case "H10": case "H13":      // the cart horse, the horses at the trough
                        if (beastTimer <= 0f) { beastTimer = Random.Range(4f, 8f); PlaySynth(k == "H10" ? SfxSynth.Hooves(true) : SfxSynth.Whinny(Random.Range(0, 3)), v.look, 0.3f, 1f, 70f); RoundTwentyFour++; }
                        break;
                    case "H11":      // the hens clucking
                        if (beastTimer <= 0f) { beastTimer = Random.Range(1.5f, 3f); PlaySynth(SfxSynth.Coo(Random.Range(0, 3)), v.look, 0.3f, 1.7f, 40f); RoundTwentyFour++; }
                        break;
                    case "G2":      // the ferry's horn as it comes in
                        if (beastTimer <= 0f) { beastTimer = Random.Range(18f, 30f); PlaySynth(SfxSynth.ShipHorn(), v.look + Vector3.up * 8f, 0.45f, 0.9f, 500f); RoundTwentyFour++; }
                        break;
                    case "G3":      // music at the beach bar
                        if (musicTimer <= 0f) { musicTimer = 3f; PlaySynth(SfxSynth.Tune(4, Random.Range(0, 3)), v.look, 0.3f, 1.1f, 80f); RoundTwentyFour++; }
                        break;
                    case "G4":      // children and splashes
                        if (workTimer24 <= 0f) { workTimer24 = Random.Range(1.5f, 3f); PlaySynth(Random.value < 0.5f ? SfxSynth.Plip(Random.Range(0, 3)) : SfxSynth.Playground(), v.look, 0.35f, Random.value < 0.5f ? 0.5f : 1.45f, 70f); RoundTwentyFour++; }
                        break;
                    case "G6": case "G7":      // the cleaver, the grinding wheel
                        if (workTimer24 <= 0f) { workTimer24 = k == "G6" ? 0.9f : 1.2f; PlaySynth(k == "G6" ? SfxSynth.Chop(Random.Range(0, 3)) : SfxSynth.Scrape(Random.Range(0, 3)), v.look, 0.3f, k == "G6" ? 1f : 2.2f, 45f); RoundTwentyFour++; }
                        break;
                    case "G10": case "G12":      // coughs on sick days
                        if (beastTimer <= 0f) { beastTimer = Random.Range(4f, 8f); PlaySynth(SfxSynth.Cough(Random.Range(0, 3)), v.look, 0.3f, k == "G12" ? 1.4f : 1f, 30f); RoundTwentyFour++; }
                        break;
                    // round twenty-six
                    case "F1": case "F8":      // the mill horse's hooves, the depot's workshop
                        if (beastTimer <= 0f) { beastTimer = Random.Range(3f, 6f); PlaySynth(k == "F1" && near.era <= Era.Industry ? SfxSynth.Hooves(false) : SfxSynth.Chop(Random.Range(0, 3)), v.look, 0.25f, k == "F8" ? 1.6f : 1f, 50f); RoundTwentyFour++; }
                        break;
                    case "F2": case "F4":      // the brazier and the fire crackling
                        if (workTimer24 <= 0f) { workTimer24 = 1.4f; PlaySynth(SfxSynth.Knap(Random.Range(0, 3)), v.look, 0.15f, 2.6f, 30f); RoundTwentyFour++; }
                        break;
                    case "F5":      // stones broken with hammers, the steam roller
                        if (workTimer24 <= 0f) { workTimer24 = 0.8f; PlaySynth(SfxSynth.Knap(Random.Range(0, 3)), v.look, 0.3f, 1.2f, 60f); RoundTwentyFour++; }
                        if (beastTimer <= 0f && near.era >= Era.Industry) { beastTimer = 2f; PlaySynth(SfxSynth.Chuff(), v.look, 0.3f, 0.7f, 70f); }
                        break;
                    case "F6": case "F7":      // the crossing bell and the train going by; the signal box levers
                        if (bangTimer <= 0f) { bangTimer = k == "F6" ? 1.1f : Random.Range(6f, 10f); PlaySynth(SfxSynth.Bell(), v.look + Vector3.up * 2f, k == "F6" ? 0.2f : 0.15f, k == "F6" ? 3f : 0.9f, 80f); RoundTwentyFour++; }
                        if (k == "F6" && beastTimer <= 0f) { beastTimer = 2f; PlaySynth(near.era <= Era.EnginesAndWires ? SfxSynth.Chuff() : SfxSynth.Engine(true), v.look, 0.35f, 0.8f, 120f); }
                        break;
                    case "F9":      // the roller's engine and the rakes
                        if (workTimer24 <= 0f) { workTimer24 = 2f; PlaySynth(SfxSynth.Engine(true), v.look, 0.3f, 0.65f, 70f); PlaySynth(SfxSynth.Scrape(Random.Range(0, 3)), v.look, 0.2f, 0.9f, 40f); RoundTwentyFour++; }
                        break;
                    case "F11": case "F13":      // the rally and the count: the crowd cheering
                        if (musicTimer <= 0f) { musicTimer = Random.Range(3.5f, 6f); PlaySynth(SfxSynth.Cheer(Random.Range(0, 3)), v.look, 0.4f, Random.Range(0.95f, 1.1f), 120f); RoundTwentyFour++; }
                        break;
                    case "F10": case "F12":      // people talking by the posters, the queue
                        if (musicTimer <= 0f) { musicTimer = 5.5f; PlaySynth(SfxSynth.Crowd(), v.look, 0.2f, 1f, 60f); RoundTwentyFour++; }
                        break;
                    case "H12":      // a dog at the vet's
                        if (beastTimer <= 0f) { beastTimer = Random.Range(5f, 9f); PlaySynth(SfxSynth.Bark(Random.Range(0, 3)), v.look, 0.25f, 1.1f, 50f); RoundTwentyFour++; }
                        break;
                }
            }
            // the wind whistling round the town on windy days
            if (windTimer <= 0f && (EvolutionGame.Instance?.Sim?.world?.wind ?? 0f) > 0.45f) { windTimer = Random.Range(5f, 9f); PlaySynth(SfxSynth.StormGust(Random.Range(0, 3)), cp + Random.onUnitSphere * 20f, 0.18f, 1.2f, 80f); RoundTwentyFour++; }
        }

        // ------------------------------------------------------------ round twenty: Greek voices in the town scenes
        /// <summary>Short lines people say in the town scenes: the Greek text (shown under the tour's caption), how it
        /// sounds (for the voice), and who says it (0 man, 1 woman, 2 child).</summary>
        static readonly Dictionary<string, (string greek, string sound, int voice)[]> townLines = new Dictionary<string, (string, string, int)[]>
        {
            ["M1"] = new[] { ("Να ζήσετε!", "na zisete", 1), ("Να ζήσετε, να γεράσετε!", "na zisete na gerasete", 0), ("Βίβα οι νεόνυμφοι!", "viva i neonimfi", 0) },
            ["M2"] = new[] { ("Να ζήσετε!", "na zisete", 1), ("Καλό ταξίδι!", "kalo taksidi", 0) },
            ["M3"] = new[] { ("Να σας ζήσει!", "na sas zisi", 1), ("Τι όμορφο μωρό!", "ti omorfo moro", 1) },
            ["M4"] = new[] { ("Θεός σχωρέσ' τον.", "theos sxoreston", 0), ("Καλό του ταξίδι.", "kalo tu taksidi", 1) },
            ["M5"] = new[] { ("Ντομάτες, φρέσκες ντομάτες!", "domates freskes domates", 0), ("Ελάτε, ελάτε!", "elate elate", 0), ("Φρέσκο ψάρι!", "fresko psari", 0), ("Πόσο το κιλό;", "poso to kilo", 1) },
            ["M6"] = new[] { ("Καλή τιμή, κυρία μου!", "kali timi kiria mu", 0), ("Από μακριά ήρθαμε!", "apo makria irthame", 0) },
            ["M7"] = new[] { ("Ποιος δίνει περισσότερα;", "pios dini perisotera", 0), ("Πουλήθηκε!", "pulithike", 0) },
            ["M8"] = new[] { ("Αγοράζω!", "agorazo", 0), ("Πουλάω!", "pulao", 0) },
            ["M9"] = new[] { ("Περίμενε με!", "perimene me", 2), ("Άργησα!", "argisa", 2) },
            ["M10"] = new[] { ("Πάσα, πάσα!", "pasa pasa", 2), ("Δεν με πιάνεις!", "den me pianis", 2), ("Τρέξε!", "trekse", 2) },
            ["M11"] = new[] { ("Ησυχία, παιδιά!", "isixia pedia", 1), ("Κυρία, κυρία!", "kiria kiria", 2) },
            ["M12"] = new[] { ("Μπράβο!", "bravo", 1), ("Τρέξε, τρέξε!", "trekse trekse", 0) },
            ["L2"] = new[] { ("Καλημέρα, γιατρέ!", "kalimera giatre", 1) },
            ["L3"] = new[] { ("Πώς είστε σήμερα;", "pos iste simera", 1) },
            ["L4"] = new[] { ("Αυτός είναι ο δικός μου!", "aftos ine o dikos mu", 0) },
            ["L6"] = new[] { ("Πίσω σου!", "piso su", 2), ("Μπράβο!", "bravo", 2) },
            ["L7"] = new[] { ("Πάμε στη ρόδα!", "pame sti roda", 2), ("Ένα μαλλί της γριάς!", "ena mali tis grias", 2) },
            ["L8"] = new[] { ("Μαμά, κοίτα!", "mama kita", 2), ("Κι άλλη άμμο!", "ki ali amo", 2) },
            ["L9"] = new[] { ("Πόρτες!", "portes", 0), ("Σου 'πα!", "supa", 0), ("Ένα κάφε, Γιώργο!", "ena kafe giorgo", 0) },
            ["L11"] = new[] { ("Καλησπέρα, κυρά Μαρία!", "kalispera kira maria", 1), ("Τι κάνουν τα παιδιά;", "ti kanun ta pedia", 1) },
            ["L12"] = new[] { ("Πάμε ένα βαλς;", "pame ena vals", 0) },
            ["J3"] = new[] { ("Χρόνια πολλά!", "xronia pola", 0), ("Γεια μας!", "gia mas", 0), ("Ώπα!", "opa", 1) },
            ["J5"] = new[] { ("Έρχονται οι βάρκες!", "erxonte i varkes", 1), ("Τι έπιασες σήμερα;", "ti epiases simera", 0) },
            ["J11"] = new[] { ("Κράτα με!", "krata me", 2), ("Κοίτα, χωρίς χέρια!", "kita xoris xeria", 2) },
            ["I1"] = new[] { ("Καλήν εσπέραν άρχοντες!", "kalin esperan arxontes", 2), ("Να τα πούμε;", "na ta pume", 2) },
            ["I2"] = new[] { ("Ζεστά κάστανα!", "zesta kastana", 0), ("Καλά Χριστούγεννα!", "kala xristugena", 1) },
            ["I3"] = new[] { ("Το φλουρί!", "to fluri", 2), ("Καλή χρονιά!", "kali xronia", 0) },
            ["I9"] = new[] { ("Ώπα!", "opa", 0), ("Για σένα!", "gia sena", 0) },
            ["I11"] = new[] { ("Ένα νερό, παρακαλώ.", "ena nero parakalo", 0), ("Καληνύχτα!", "kalinixta", 0) },
            ["H3"] = new[] { ("Χριστός Ανέστη!", "xristos anesti", 0), ("Αληθώς Ανέστη!", "alithos anesti", 1) },
            ["H4"] = new[] { ("Χρόνια πολλά!", "xronia pola", 0), ("Γύρνα τη σούβλα!", "girna ti suvla", 0) },
            ["H5"] = new[] { ("Ψηλά, ψηλά!", "psila psila", 2), ("Άσε κι άλλο σπάγκο!", "ase ki alo spago", 0) },
            ["H10"] = new[] { ("Παλιατζής! Παλιά πράγματα αγοράζω!", "paliatzis palia pragmata agorazo", 0) },
            ["G3"] = new[] { ("Ένα φραπέ, παρακαλώ!", "ena frape parakalo", 1), ("Φέρε κι άλλη ομπρέλα!", "fere ki ali obrela", 0) },
            ["G4"] = new[] { ("Βουτιά!", "vutia", 2), ("Κοίτα με, μαμά!", "kita me mama", 2) },
            ["G5"] = new[] { ("Ντομάτες, φρέσκες ντομάτες!", "domates freskes domates", 0), ("Δυο κιλά, παρακαλώ.", "dio kila parakalo", 1) },
            ["G7"] = new[] { ("Ακονίζω μαχαίρια, ψαλίδια!", "akonizo maxeria psalidia", 0) },
            ["G8"] = new[] { ("Κουλούρια, ζεστά κουλούρια!", "kuluria zesta kuluria", 0) },
            ["G11"] = new[] { ("Κάτι για τον βήχα;", "kati gia ton vixa", 1), ("Περαστικά!", "perastika", 0) },
            ["G12"] = new[] { ("Πού πονάει;", "pu ponai", 0), ("Πιες τη σουπίτσα σου.", "pies ti supitsa su", 1) },
            ["F1"] = new[] { ("Πόσο λάδι βγάζει φέτος;", "poso ladi vgazi fetos", 0), ("Πράσινο, πικάντικο!", "prasino pikantiko", 0) },
            ["F2"] = new[] { ("Ζεστά κάστανα!", "zesta kastana", 0), ("Ένα χωνάκι, παρακαλώ.", "ena xonaki parakalo", 1) },
            ["F3"] = new[] { ("Μαμά, θέλω αυτή την τσάντα!", "mama thelo afti tin tsanta", 2), ("Τετράδια και μολύβια.", "tetradia ke molivia", 1) },
            ["F4"] = new[] { ("Ανακάτευε, μην κολλήσει!", "anakateve min kolisi", 1), ("Μπορώ να δοκιμάσω;", "boro na dokimaso", 2) },
            ["F5"] = new[] { ("Πέτρα πέτρα!", "petra petra", 0) },
            ["F10"] = new[] { ("Αυτός θα βγει, λέω.", "aftos tha vgi leo", 0), ("Πάλι τα ίδια μας τάζουν.", "pali ta idia mas tazun", 1) },
            ["F11"] = new[] { ("Συμπολίτες!", "simbolites", 0), ("Ζήτω!", "zito", 0) },
            ["F12"] = new[] { ("Ποιος είναι ο τελευταίος;", "pios ine o teleftaios", 1), ("Την ταυτότητά σας, παρακαλώ.", "tin taftotita sas parakalo", 0) },
            ["F13"] = new[] { ("Νίκη!", "niki", 0), ("Βγήκαμε!", "vgikame", 0) },
        };
        float voiceTimer;
        public static int TownSaid; public static string LastLine; public static float LastLineAt = -99f;
        void TownVoices(Vector3 cp, Tribe near, float dt)
        {
            voiceTimer -= dt; if (voiceTimer > 0f) return;
            var al = AgeLife.Instance; if (al == null) return;
            AgeLife.Vig best = null; float bd = 45f * 45f;
            foreach (var v in al.Scenes)
            {
                if (v == null || v.go == null || !v.go.activeInHierarchy) continue;
                float d2 = (v.look - cp).sqrMagnitude; if (d2 > bd) continue;
                int sp = v.name.IndexOf(' '); if (sp < 2 || !townLines.ContainsKey(v.name.Substring(0, sp))) continue;
                bd = d2; best = v;
            }
            if (best == null) { voiceTimer = 1f; return; }
            var lines = townLines[best.name.Substring(0, best.name.IndexOf(' '))];
            var l = lines[Random.Range(0, lines.Length)];
            var said = VoiceSynth.Say(l.sound, l.voice, Random.Range(0, 5), l.greek.EndsWith(";") || l.greek.EndsWith("?"), l.greek.EndsWith("!"));
            // round twenty-six: the line comes from someone in the scene, whose lips move with it
            var speaker = AgeLife.Speaker(best, l.voice);
            if (speaker != null) speaker.Speak(VoiceSynth.Envelope(said));
            PlaySynth(said, speaker != null ? speaker.Mouth : best.look, 0.6f, 1f, 45f);
            LastLine = l.greek; LastLineAt = Time.unscaledTime; TownSaid++;
            voiceTimer = Random.Range(5f, 9f);
        }

        public static float OldTownLevel, TramLevel;
        void Fade(AudioSource s, float target)
        {
            if (s == null || s.clip == null) return;
            s.volume = Mathf.MoveTowards(s.volume, Mathf.Clamp01(target), Time.unscaledDeltaTime * 0.35f);
        }

        float[] synthReady; string synthName; volatile bool synthBusy;
        public static int SynthPlayed;
        /// <summary>Starts building the next piece for the age most advanced now, in the mood the world is in.</summary>
        void StartSynth(string mood)
        {
            if (synthBusy || sim == null) return;
            Era top = Era.OldStoneAge; foreach (var t in sim.tribes) if (!t.extinct && t.era > top) top = t.era;
            var m = mood == "music_krakatoa" ? MusicSynth.Mood.Tense : mood == "music_contemplation" || sim.world.IsNight ? MusicSynth.Mood.Sad : MusicSynth.Mood.Calm;
            int era = (int)top, seed = Random.Range(0, 1 << 30);
            synthBusy = true;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { var d = MusicSynth.Make(era, m, seed, out var nm); synthName = nm; synthReady = d; }
                catch (System.Exception) { }
                finally { synthBusy = false; }
            });
        }

        void UpdateMusic(float day)
        {
            float target = musicVolume * master;
            if (music.isPlaying) { music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.1f); return; }
            musicGap -= Time.unscaledDeltaTime;
            if (musicGap > 0) return;
            string pick = nextMood;
            // most of the time, a piece made for this age and mood (built on a worker thread while the last one played)
            if (synthReady != null && (pick == null || Random.value < 0.5f))
            {
                var data = synthReady; synthReady = null;
                var clip = AudioClip.Create(synthName, data.Length, 1, MusicSynth.Rate, false);
                clip.SetData(data, 0);
                if (music.clip != null && music.clip.name.StartsWith("synth_")) Destroy(music.clip);
                nextMood = null;
                music.clip = clip; music.volume = 0f; music.Play();
                musicGap = Random.Range(45f, 140f);
                SynthPlayed++;
                StartSynth(pick);
                return;
            }
            if (synthReady == null && !synthBusy) StartSynth(pick);
            if (pick == null)
            {
                // the age sets the mood: drums and caves early on, open fields later
                Era top = Era.OldStoneAge;
                foreach (var t in sim.tribes) if (!t.extinct && t.era > top) top = t.era;
                if (day < 0.3f) pick = "music_contemplation";
                else if (top <= Era.NewStoneAge) pick = Random.value < 0.35f ? "music_cave" : Random.value < 0.5f ? "music_forest" : "music_meadow";
                else if (top <= Era.IronAge) pick = Random.value < 0.6f ? "music_forest" : "music_meadow";
                else pick = Random.value < 0.75f ? "music_meadow" : "music_contemplation";
            }
            nextMood = null;
            music.clip = Clip(pick);
            if (music.clip == null) { musicGap = 30f; return; }
            music.volume = 0f;
            music.Play();
            musicGap = Random.Range(45f, 140f);     // silence between pieces, as in a documentary
        }
    }

    /// <summary>
    /// A tiny formant voice: turns an invented word like "Husik" into a sound with vowels, nasals and hisses,
    /// in a man's, woman's or child's voice. Real enough to hear that people are talking, strange enough to be their own language.
    /// </summary>
    public static class VoiceSynth
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        /// <summary>The round twenty-five speech engine for single words too (the old buzzing one stays as a fallback).</summary>
        public static bool UseEngine = true;

        struct Res
        {
            float b1, b2, a0, y1, y2;
            public void Set(float f, float bw) { float r = Mathf.Exp(-Mathf.PI * bw / Rate); b1 = 2 * r * Mathf.Cos(2 * Mathf.PI * f / Rate); b2 = -r * r; a0 = 1 - r; }
            public float Run(float x) { float y = a0 * x + b1 * y1 + b2 * y2; y2 = y1; y1 = y; return y; }
        }

        static (float f1, float f2, float f3) Vowel(char c) => c switch
        {
            'a' => (800, 1250, 2600), 'e' => (480, 1850, 2550), 'i' => (300, 2300, 3000),
            'o' => (500, 900, 2500), 'u' => (330, 800, 2300), 'y' => (300, 2000, 2800), _ => (500, 1500, 2500)
        };

        /// <summary>Round twenty: a short spoken line, word after word with little breaths between, the last word
        /// falling. The words are written in Latin letters the way they sound (Greek "na zisete" for "Να ζήσετε").</summary>
        public static AudioClip Phrase(string line, int voice, int variant) => Say(line, voice, variant, false, false);

        /// <summary>Round twenty-five: a whole line spoken as one breath by the formant synthesizer (`VoiceEngine`):
        /// gliding sounds, stress on each word, the voice falling, or rising at a question, livelier when exclaimed.</summary>
        public static AudioClip Say(string line, int voice, int variant, bool question, bool exclaim)
        {
            string key = "say|" + line + voice + variant + question + exclaim;
            if (cache.TryGetValue(key, out var clip)) return clip;
            var data = VoiceEngine.Speak(line, voice, variant, question, exclaim);
            clip = AudioClip.Create("Say_" + line, data.Length, 1, VoiceEngine.Rate, false); clip.SetData(data, 0);
            cache[key] = clip; return clip;
        }

        static readonly Dictionary<AudioClip, float[]> envelopes = new Dictionary<AudioClip, float[]>();
        /// <summary>Round twenty-six: how loud a spoken clip is, a hundred times a second (0..1), for the lips.</summary>
        public static float[] Envelope(AudioClip c)
        {
            if (c == null) return null;
            if (envelopes.TryGetValue(c, out var e)) return e;
            var d = new float[c.samples * c.channels]; c.GetData(d, 0);
            int step = Mathf.Max(1, c.frequency / 100), n = d.Length / step;
            e = new float[Mathf.Max(1, n)]; float top = 1e-4f;
            for (int i = 0; i < n; i++) { float s2 = 0f; for (int k = 0; k < step; k++) { float x = d[i * step + k]; s2 += x * x; } e[i] = Mathf.Sqrt(s2 / step); top = Mathf.Max(top, e[i]); }
            for (int i = 0; i < e.Length; i++) { float v = e[i] / top; e[i] = v < 0.12f ? 0f : Mathf.Pow(v, 0.7f); }      // quiet gaps shut the mouth
            envelopes[c] = e; return e;
        }

        /// <param name="voice">0 man, 1 woman, 2 child</param>
        public static AudioClip Word(string word, int voice, int variant)
        {
            string key = word + voice + variant;
            if (cache.TryGetValue(key, out var clip)) return clip;
            if (UseEngine)
            {
                var d = VoiceEngine.Speak(word, voice, variant, false, false);
                clip = AudioClip.Create("Word_" + word, d.Length, 1, VoiceEngine.Rate, false); clip.SetData(d, 0);
                cache[key] = clip; return clip;
            }
            var buf = new List<float>(Rate);
            var rnd = new System.Random(word.GetHashCode() ^ variant);
            float f0 = (voice == 0 ? 115f : voice == 1 ? 205f : 290f) * (0.94f + variant * 0.03f);
            float formantScale = voice == 0 ? 1f : voice == 1 ? 1.15f : 1.3f;
            Res r1 = default, r2 = default, r3 = default, rn = default;
            float phase = 0;
            string w = word.ToLowerInvariant();
            int n = w.Length;
            for (int ci = 0; ci < n; ci++)
            {
                char c = w[ci];
                float progress = ci / (float)Mathf.Max(1, n - 1);
                float pitch = f0 * (1.12f - progress * 0.22f);       // falling tone, as in a statement
                bool vowel = "aeiouy".IndexOf(c) >= 0;
                bool nasal = c == 'm' || c == 'n';
                bool liquid = c == 'l' || c == 'r' || c == 'w';
                bool plosive = "pbtdkgq".IndexOf(c) >= 0;
                bool fric = "sfhzvxjc".IndexOf(c) >= 0;
                if (!vowel && !nasal && !liquid && !plosive && !fric) continue;

                float dur = vowel ? (ci == n - 1 ? 0.2f : 0.12f) : nasal || liquid ? 0.07f : plosive ? 0.05f : 0.09f;
                int len = (int)(dur * Rate);
                var v = Vowel(c);
                if (nasal) v = (260, c == 'm' ? 1000 : 1600, 2500);
                if (liquid) v = (360, c == 'r' ? 1250 : c == 'w' ? 700 : 1100, 2400);
                r1.Set(v.f1 * formantScale, 90); r2.Set(v.f2 * formantScale, 120); r3.Set(v.f3 * formantScale, 180);
                float noiseF = c == 's' || c == 'z' || c == 'c' ? 5500 : c == 'f' || c == 'v' ? 3500 : c == 'h' ? 1500 : 2500;
                rn.Set(plosive ? 2200 : noiseF, plosive ? 2000 : 1200);
                bool voiced = vowel || nasal || liquid || "bdgzvj".IndexOf(c) >= 0;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    float env = Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (1 - t) * 6f);
                    float vib = 1f + Mathf.Sin(buf.Count * 2 * Mathf.PI * 5.5f / Rate) * 0.012f;
                    phase += pitch * vib / Rate;
                    if (phase > 1) phase -= 1;
                    float glottal = phase < 0.4f ? Mathf.Sin(phase / 0.4f * Mathf.PI) : 0f;      // a soft pulse each period
                    float noise = (float)rnd.NextDouble() * 2 - 1;
                    float s = 0;
                    if (voiced) { float src = glottal - 0.3f + noise * 0.03f; s += r1.Run(src) * 1.0f + r2.Run(src) * 0.6f + r3.Run(src) * 0.25f; }
                    if (nasal) s *= 0.55f;
                    if (plosive) s += (t < 0.35f ? 0f : rn.Run(noise) * (1 - t) * 1.8f);
                    else if (fric) s += rn.Run(noise) * (c == 'h' ? 0.6f : 1.1f);
                    buf.Add(s * env);
                }
            }
            if (buf.Count == 0) for (int i = 0; i < Rate / 10; i++) buf.Add(0);
            float peak = 0.0001f;
            foreach (var x in buf) peak = Mathf.Max(peak, Mathf.Abs(x));
            var data = new float[buf.Count + Rate / 20];
            for (int i = 0; i < buf.Count; i++) data[i] = buf[i] / peak * 0.7f;
            clip = AudioClip.Create("Word_" + word, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            cache[key] = clip;
            return clip;
        }
    }
}
