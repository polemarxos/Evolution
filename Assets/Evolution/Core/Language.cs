using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    public enum SpeechStage { Gestures, FirstWords, Phrases, Sentences, Stories }

    [Serializable]
    public class Word
    {
        public string concept;     // what it means, in the observer's language
        public string sound;       // the invented word
        public int coinedBy = -1;
        public int coinedDay;
        public int uses;
    }

    /// <summary>
    /// A band's shared words. Words are invented when someone needs to point at a thing that has none,
    /// and spread through use. A bigger vocabulary (and smarter speakers) unlocks phrases, sentences and stories,
    /// which make teaching and sharing much more effective.
    /// </summary>
    [Serializable]
    public class Lexicon
    {
        public readonly Dictionary<string, Word> words = new Dictionary<string, Word>();
        public SpeechStage stage = SpeechStage.Gestures;
        /// <summary>How often the band has needed a word it does not have.</summary>
        public readonly Dictionary<string, int> need = new Dictionary<string, int>();

        public static readonly string[] StageNames = { "Gestures and grunts", "First words", "Simple phrases", "Sentences", "Stories and songs" };

        public float TeachBonus => stage switch { SpeechStage.Gestures => 1f, SpeechStage.FirstWords => 1.25f, SpeechStage.Phrases => 1.55f, SpeechStage.Sentences => 1.9f, _ => 2.3f };

        public bool Has(string concept) => words.ContainsKey(concept);
        public string SoundFor(string concept) => words.TryGetValue(concept, out var w) ? w.sound : null;
    }

    public partial class Simulation
    {
        static readonly string[] onsets = { "", "k", "t", "m", "n", "b", "g", "r", "s", "h", "w", "d", "l", "y", "p", "z", "sh", "ch" };
        static readonly string[] vowels = { "a", "o", "u", "e", "i", "aa", "oo" };
        static readonly string[] codas = { "", "", "", "n", "k", "m", "r", "sh", "t" };

        string InventSound(Lexicon lex, int syllables)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                string s = "";
                for (int i = 0; i < syllables; i++) s += rng.Pick(onsets) + rng.Pick(vowels) + (i == syllables - 1 ? rng.Pick(codas) : "");
                if (s.Length >= 2 && !lex.words.Values.Any(w => w.sound == s)) return char.ToUpper(s[0]) + s.Substring(1);
            }
            return "Ba" + rng.Range(1, 99);
        }

        /// <summary>
        /// A person tries to talk about a concept. If the band has no word, a clever enough speaker may invent one.
        /// Returns the word if one exists (or was just invented), otherwise null (they point and grunt).
        /// </summary>
        /// <summary>Called whenever someone speaks: the word they used, or null for a grunt and gesture. For sound.</summary>
        [NonSerialized] public Action<Person, string> OnSpeech;

        public string Speak(Person p, string concept, bool important)
        {
            string said = SpeakInner(p, concept, important);
            OnSpeech?.Invoke(p, said);
            return said;
        }

        string SpeakInner(Person p, string concept, bool important)
        {
            var t = TribeOf(p);
            var lex = t.lexicon;
            if (lex.words.TryGetValue(concept, out var w)) { w.uses++; return w.sound; }
            if (p.AgeYears < 3) return null;
            lex.need[concept] = (lex.need.TryGetValue(concept, out var nd) ? nd : 0) + 1;
            if (lex.need[concept] < (important ? 15 : 60)) return null;      // a word only appears after many grunting attempts
            float iq = p.IQ;
            float chance = (important ? 0.02f : 0.004f) * MathUtil.Clamp01((iq - 60f) / 60f) * (0.6f + p.genes.sociability * 0.8f);
            if (!rng.Chance(chance)) return null;
            int syl = concept.Length > 10 || lex.words.Count > 40 ? 2 : 1;
            w = new Word { concept = concept, sound = InventSound(lex, syl), coinedBy = p.id, coinedDay = world.Day, uses = 1 };
            lex.words[concept] = w;
            p.wordsCoined++;
            p.Think(world.minute, $"I make a sound for {concept}: \"{w.sound}!\" The others look... then they say it too.", "word" + concept);
            p.Log($"invented the word \"{w.sound}\" for {concept}");
            if (lex.words.Count <= 3 || important)
                chronicle.Add(world, EventKind.Language, $"{p.name} invented a word: \"{w.sound}\" means {concept}.", p);
            UpdateSpeechStage(t);
            return w.sound;
        }

        void UpdateSpeechStage(Tribe t)
        {
            var lex = t.lexicon;
            int n = lex.words.Count;
            var members = people.Where(x => x.alive && x.tribe == t.id && x.AgeYears >= 6).ToList();
            float avgIq = members.Count > 0 ? members.Average(x => x.IQ) : 0;
            SpeechStage s = SpeechStage.Gestures;
            if (n >= 5) s = SpeechStage.FirstWords;
            if (n >= 40 && avgIq >= 90) s = SpeechStage.Phrases;
            if (n >= 90 && avgIq >= 98) s = SpeechStage.Sentences;
            if (n >= 150 && avgIq >= 104) s = SpeechStage.Stories;
            if (s > lex.stage)
            {
                lex.stage = s;
                string what = s switch
                {
                    SpeechStage.FirstWords => "The people now use their first words instead of only pointing and grunting.",
                    SpeechStage.Phrases => "The people now put words together: \"Fire good\", \"Red berry bad\".",
                    SpeechStage.Sentences => "The people now speak in sentences. Teaching becomes much easier.",
                    _ => "The people now tell stories by the fire. Memories outlive those who made them."
                };
                chronicle.Add(world, EventKind.Language, $"{t.name}: {what}");
            }
        }

        /// <summary>A short spoken line in the band's own words, shown in thoughts and the log.</summary>
        public string Say(Person p, params string[] concepts)
        {
            var parts = new List<string>();
            foreach (var c in concepts)
            {
                string s = Speak(p, c, false);
                if (s != null) parts.Add(s);
            }
            if (parts.Count == 0) return null;
            var lex = TribeOf(p).lexicon;
            if (lex.stage <= SpeechStage.FirstWords) return parts[0] + "!";
            return string.Join(" ", parts) + (lex.stage >= SpeechStage.Sentences ? "." : "!");
        }

        public static string ConceptOf(Item i) => Items.Name(i);
        public static string ConceptOf(Idea i) => Ideas.Name(i).ToLower();
    }
}
