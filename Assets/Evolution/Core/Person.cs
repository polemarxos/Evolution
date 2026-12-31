using System;
using System.Collections.Generic;

namespace Evolution.Core
{
    public enum Sex : byte { Female, Male }

    public enum LifeStage : byte { Baby, Child, Youth, Adult, Elder }

    /// <summary>Inherited traits, 0-1. Children get the parents' average plus a small mutation.</summary>
    [Serializable]
    public class Genome
    {
        public float intelligence, curiosity, strength, caution, sociability, fertility, longevity, resilience;
        // Visible traits (0-1): skin from light to dark, hair from black to blond/red, body height
        public float skinTone, hairColor, height;
        // Eye colour (0 dark brown .. 1 blue; brown wins over light colours) and build (0 slender .. 1 stocky)
        public float eyeColor, build;

        public static readonly string[] TraitNames = { "Intelligence", "Curiosity", "Strength", "Caution", "Sociability", "Fertility", "Longevity", "Resilience" };

        public float this[int i]
        {
            get => i switch { 0 => intelligence, 1 => curiosity, 2 => strength, 3 => caution, 4 => sociability, 5 => fertility, 6 => longevity, _ => resilience };
            set
            {
                switch (i)
                {
                    case 0: intelligence = value; break; case 1: curiosity = value; break; case 2: strength = value; break;
                    case 3: caution = value; break; case 4: sociability = value; break; case 5: fertility = value; break;
                    case 6: longevity = value; break; default: resilience = value; break;
                }
            }
        }

        public static Genome Random(Rng r)
        {
            var g = new Genome();
            for (int i = 0; i < 8; i++) g[i] = MathUtil.Clamp01(0.5f + r.Gaussian() * 0.15f);
            g.skinTone = r.Value(); g.hairColor = r.Value() * r.Value(); g.height = MathUtil.Clamp01(0.5f + r.Gaussian() * 0.18f);
            g.eyeColor = MathUtil.Clamp01(r.Value() * (1.05f - g.skinTone * 0.85f));
            g.build = MathUtil.Clamp01(0.5f + r.Gaussian() * 0.2f);
            return g;
        }

        public static Genome Inherit(Genome a, Genome b, float inbreeding, Rng r)
        {
            var g = new Genome();
            for (int i = 0; i < 8; i++)
            {
                float mid = (a[i] + b[i]) * 0.5f;
                g[i] = MathUtil.Clamp01(mid + r.Gaussian() * 0.07f);
            }
            g.skinTone = MathUtil.Clamp01((a.skinTone + b.skinTone) * 0.5f + r.Gaussian() * 0.06f);
            g.hairColor = MathUtil.Clamp01((r.Chance(0.5f) ? a.hairColor : b.hairColor) + r.Gaussian() * 0.08f);
            g.height = MathUtil.Clamp01((a.height + b.height) * 0.5f + r.Gaussian() * 0.08f);
            // Dark eyes are dominant: light eyes show when both parents carry them, now and then they skip a generation.
            float lo = Math.Min(a.eyeColor, b.eyeColor), hi = Math.Max(a.eyeColor, b.eyeColor);
            g.eyeColor = MathUtil.Clamp01((r.Chance(0.7f) ? lo : r.Chance(0.5f) ? hi : (lo + hi) * 0.5f) + r.Gaussian() * 0.05f);
            g.build = MathUtil.Clamp01((a.build + b.build) * 0.5f + r.Gaussian() * 0.1f);
            // Inbreeding depression: harmful recessive traits show up more often.
            if (inbreeding > 0.01f)
            {
                g.resilience = MathUtil.Clamp01(g.resilience - inbreeding * r.Range(0.3f, 1.2f));
                g.fertility = MathUtil.Clamp01(g.fertility - inbreeding * r.Range(0.2f, 0.8f));
                g.intelligence = MathUtil.Clamp01(g.intelligence - inbreeding * r.Range(0f, 0.5f));
            }
            return g;
        }
    }

    [Serializable]
    public class Thought
    {
        public long minute;
        public string text;
        public bool fromAI;
    }

    public enum ActionKind : byte
    {
        Idle, Wander, Drink, Eat, Forage, Gather, Sleep, WarmUp, FeedFire, FetchFire, MakeFire,
        Experiment, Craft, Build, Hunt, Fish, Flee, Socialize, Teach, CareForChild, Explore, GoHome, Cook, Heal, Plant, Bury, Voyage, Dance,
        // town life
        Work, School, Shop, Leisure
    }

    [Serializable]
    public struct LifeEntry { public int year; public int age; public string text; }

    [Serializable]
    public class PersonAction
    {
        public ActionKind kind;
        public Vec2 target;
        public ResourceNode node;
        public Fire fire;
        public Person other;
        public Animal animal;
        public Structure structure;
        public Item item;
        public Idea idea;
        public float workMinutes;   // time to spend once arrived
        public bool arrived;
        public string reason;
    }

    [Serializable]
    public class Person
    {
        public int id;
        public string name;
        public Sex sex;
        public float ageDays;
        public int bornDay;
        public int generation;
        public int motherId = -1, fatherId = -1;
        public int partnerId = -1;
        /// <summary>Courting (People.cs): whom, since when, for how many days, and no new courtship before this day. A youth's master and craft, a master's apprentice. Not saved: they start again after a load.</summary>
        [NonSerialized] public int courting = -1, courtFrom, courtDays, courtCool, masterId = -1, masterOf = -1;
        [NonSerialized] public Idea masterCraft; [NonSerialized] public bool wasApprentice, pilgrim, explorer;
        public int tribe;
        public bool alive = true;
        public string causeOfDeath;
        public int diedDay = -1;
        public Genome genes;
        public float inbreeding;

        public Vec2 pos;
        public PersonAction action = new PersonAction { kind = ActionKind.Idle };
        public int nextDecision;    // minute

        // Needs: 0 = fully satisfied, 1 = desperate
        public float hunger = 0.2f, thirst = 0.2f, fatigue = 0.1f, cold, loneliness, fear;
        public float health = 1f;      // 0 = dead
        public float sickness;         // 0-1
        public float injury;           // 0-1
        /// <summary>Healed wounds that left a scar (bad hunts, falls, fights), visible on the skin.</summary>
        public int scars;
        /// <summary>Protection from the fevers after living through one (0-1); fades over the years. Babies get some from their mother's milk.</summary>
        public float immunity;
        /// <summary>Fights started under the band's laws, and until when a repeat offender lives away from the camp.</summary>
        public int offences, exiledUntil;
        [NonSerialized] public bool jailed;      // in prison (round nine; a save brings them back as exiled)
        [NonSerialized] public float lastInjury;
        /// <summary>Round twenty: today's places in town (minute of the day, where), not saved.</summary>
        [NonSerialized] public System.Collections.Generic.List<(int minute, string where)> dayLog;
        [NonSerialized] public int dayOf = -1;
        public float bodyHeat = 0f;    // accumulated chill 0-1

        // Pregnancy
        public bool pregnant;
        public int conceivedDay;
        public int pregnantById = -1;
        public int lastBirthDay = -9999;

        // Possessions (carried)
        public readonly Dictionary<Item, int> inventory = new Dictionary<Item, int>();
        public bool wearsClothes;

        // Mind
        public readonly Dictionary<Idea, float> skills = new Dictionary<Idea, float>();   // idea -> proficiency 0-1
        public readonly Dictionary<Item, FoodBelief> foodBeliefs = new Dictionary<Item, FoodBelief>();
        public readonly HashSet<int> knownNodes = new HashSet<int>();
        public readonly Dictionary<int, float> affinity = new Dictionary<int, float>();
        public readonly List<Thought> thoughts = new List<Thought>();
        public readonly List<string> todayLog = new List<string>();
        public readonly Dictionary<Idea, int> learnedDay = new Dictionary<Idea, int>();
        public readonly Dictionary<Idea, string> learnedFrom = new Dictionary<Idea, string>();
        public int discoveries;
        public int wordsCoined;
        /// <summary>Deeds the band talks about: animals brought down, the big and dangerous ones, the sick tended, lessons given.</summary>
        public int kills, bigKills, heals, taught;
        /// <summary>The name the band gives for those deeds ("Hunter", "Healer", ...), or null.</summary>
        public string epithet;
        /// <summary>The story of a life as it happened: the chronicle lines about this person, with year and age.</summary>
        public readonly List<LifeEntry> life = new List<LifeEntry>();
        /// <summary>What growing up among skilled, talking people added to the mind (0-15).</summary>
        public float nurture;
        /// <summary>How each idea took shape in this mind: what was seen, tried, failed and finally understood.</summary>
        public readonly Dictionary<Idea, List<string>> ideaStory = new Dictionary<Idea, List<string>>();
        [NonSerialized] public Action<Person, Thought> onThought;

        /// <summary>A rough intelligence score: inherited potential plus what childhood added.</summary>
        public float IQ => 55f + genes.intelligence * 60f + nurture;
        public string lastThoughtKey;
        [NonSerialized] public ResourceNode cachedFood, cachedWater;
        [NonSerialized] public long cachedFoodMinute = -9999, cachedFoodRange;

        public float AgeYears => ageDays / World.DaysPerYear;

        public LifeStage Stage
        {
            get
            {
                float y = AgeYears;
                if (y < 3) return LifeStage.Baby;
                if (y < 10) return LifeStage.Child;
                if (y < 15) return LifeStage.Youth;
                if (y < 45) return LifeStage.Adult;
                return LifeStage.Elder;
            }
        }

        public bool IsAdult => AgeYears >= 15;
        public bool CanWork => AgeYears >= 4;
        public float Speed
        {
            get
            {
                float s = 65f;   // meters per minute, walking
                if (AgeYears < 3) s = 20f; else if (AgeYears < 10) s = 45f; else if (AgeYears > 55) s = 45f;
                if (pregnant) s *= 0.85f;
                s *= 1f - 0.5f * pain;          // hurt people limp and go slowly
                s *= 1f - 0.25f * Math.Max(0f, fatigue - 0.6f) / 0.4f;
                s *= speedBonus;
                s *= 0.6f + 0.4f * health;
                s *= 1f - injury * 0.5f;
                return s;
            }
        }

        public float LearnRate
        {
            get
            {
                float y = AgeYears;
                float age = y < 15 ? 1.8f : (y < 35 ? 1f : 0.7f);
                return age * (0.4f + genes.intelligence * 1.2f);
            }
        }

        public bool Knows(Idea idea) => skills.ContainsKey(idea);
        public float Skill(Idea idea) => skills.TryGetValue(idea, out var s) ? s : 0f;

        public int Count(Item i) => inventory.TryGetValue(i, out var c) ? c : 0;

        public float CarriedKg
        {
            get { float kg = 0; foreach (var kv in inventory) kg += Items.Get(kv.Key).weightKg * kv.Value; return kg; }
        }

        public float CarryLimitKg => (AgeYears < 10 ? 3f : 10f) + genes.strength * 8f + carryBonus;
        public float carryBonus, speedBonus = 1f;
        public Role role = Role.Gatherer;
        public float mood = 0.6f, grief;
        /// <summary>More feelings, 0-1: burns from fire, anger (raids, theft, failure), joy (births, discoveries, feasts),
        /// and pain, which is worked out every minute from wounds, burns, sickness, hunger and cold.</summary>
        public float burn, anger, joy, pain;
        /// <summary>Overheating (hot sun, hard work in summer) and love: the warmth of being near the people one loves, 0-1.</summary>
        [NonSerialized] public float heat, love;
        [NonSerialized] public string lovedName;
        /// <summary>The latest visible reaction ("pain", "joy", "anger", "fear", "grief"); the serial changes each time.</summary>
        [NonSerialized] public string reaction;
        [NonSerialized] public int reactSerial;
        public void React(string what) { reaction = what; reactSerial++; }
        public long festiveUntil;
        public string nameMeaning;
        public Idea inspiredBy;
        public int inspiredUntil = -1;
        public bool clothesCloth, contagious, onBoat;
        /// <summary>In a car right now (town life in the motor age).</summary>
        [NonSerialized] public bool driving;
        [NonSerialized] public bool riding;      // on one of the tribe's horses (set with the travel speed)

        public bool Add(Item i, int n = 1)
        {
            if (n <= 0) return false;
            if (CarriedKg + Items.Get(i).weightKg * n > CarryLimitKg + 0.01f) return false;
            inventory[i] = Count(i) + n;
            return true;
        }

        public bool Remove(Item i, int n = 1)
        {
            int c = Count(i);
            if (c < n) return false;
            if (c == n) inventory.Remove(i); else inventory[i] = c - n;
            return true;
        }

        public FoodBelief Belief(Item i) => foodBeliefs.TryGetValue(i, out var b) ? b : FoodBelief.Unknown;

        public float Affinity(int otherId) => affinity.TryGetValue(otherId, out var a) ? a : 0f;
        public void AddAffinity(int otherId, float delta) => affinity[otherId] = MathUtil.Clamp(Affinity(otherId) + delta, -1f, 1f);

        public void Think(long minute, string text, string key = null)
        {
            if (key != null && key == lastThoughtKey) return;
            lastThoughtKey = key;
            var t = new Thought { minute = minute, text = text };
            thoughts.Add(t);
            if (thoughts.Count > 60) thoughts.RemoveAt(0);
            onThought?.Invoke(this, t);
        }

        public void Story(Idea idea, string line)
        {
            if (!ideaStory.TryGetValue(idea, out var list)) { list = new List<string>(); ideaStory[idea] = list; }
            if (list.Count > 0 && list[list.Count - 1].EndsWith(line)) return;
            // One failed try per day is enough to remember.
            if (line.Contains("tried —") && list.Count > 0 && list[list.Count - 1].Contains("tried —") && line.Split(':')[0] == list[list.Count - 1].Split(':')[0]) return;
            list.Add(line);
            if (list.Count > 12) list.RemoveAt(1);   // keep the first memory
        }

        public void AddLife(int year, string text)
        {
            if (life.Count > 0 && life[life.Count - 1].text == text) return;
            life.Add(new LifeEntry { year = year, age = (int)AgeYears, text = text });
            if (life.Count > 48) life.RemoveAt(3);    // keep the beginning of the story
        }

        public void Log(string line)
        {
            todayLog.Add(line);
            if (todayLog.Count > 30) todayLog.RemoveAt(0);
        }

        public string Pronoun => sex == Sex.Female ? "she" : "he";
        public string Possessive => sex == Sex.Female ? "her" : "his";

        public override string ToString() => name;
    }
}
