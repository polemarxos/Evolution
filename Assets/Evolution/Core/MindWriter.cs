using System.Linq;
using System.Text;

namespace Evolution.Core
{
    /// <summary>One downloadable language model, picked by graphics card memory.</summary>
    public class ModelChoice
    {
        public string label;
        public string fileName;
        public string url;
        public long approxBytes;
        public int gpuLayers;     // 0 = run on the processor
    }

    /// <summary>Chooses the AI model for the player's PC and builds the prompts for inner thoughts.</summary>
    public static class MindWriter
    {
        const string Base = "https://huggingface.co/unsloth/";

        /// <summary>Leaves about 2 GB of video memory for the game's own graphics.</summary>
        public static ModelChoice ChooseModel(int vramMB, bool hasDedicatedGpu)
        {
            if (!hasDedicatedGpu || vramMB < 4000)
                return new ModelChoice { label = "Small (Qwen3 1.7B, runs on processor)", fileName = "Qwen3-1.7B-Q4_K_M.gguf", url = Base + "Qwen3-1.7B-GGUF/resolve/main/Qwen3-1.7B-Q4_K_M.gguf", approxBytes = 1_110_000_000, gpuLayers = vramMB >= 3000 && hasDedicatedGpu ? 99 : 0 };
            if (vramMB < 8000)
                return new ModelChoice { label = "Medium (Qwen3 4B)", fileName = "Qwen3-4B-Q4_K_M.gguf", url = Base + "Qwen3-4B-GGUF/resolve/main/Qwen3-4B-Q4_K_M.gguf", approxBytes = 2_500_000_000, gpuLayers = 99 };
            return new ModelChoice { label = "Large (Qwen3 8B)", fileName = "Qwen3-8B-Q4_K_M.gguf", url = Base + "Qwen3-8B-GGUF/resolve/main/Qwen3-8B-Q4_K_M.gguf", approxBytes = 5_030_000_000, gpuLayers = 99 };
        }

        public const string SystemPrompt =
            "You write the private inner thoughts of a prehistoric human in a survival simulation. " +
            "They have no language for modern things: no numbers above five, no names for tools they have not invented, no science. " +
            "Write in first person, present tense, short simple sentences, 1 to 3 sentences, max 45 words. " +
            "Feel: senses, body, fear, love, wonder, guesses about why things happen. Never mention games, AI or the future. Output only the thought.";

        /// <summary>The voice changes with the age: a stone-age mind, a worker in a smoky industrial town, a modern
        /// city-dweller, someone living among thinking machines and space stations.</summary>
        public static string SystemPromptFor(Era e)
        {
            if (e < Era.Industry) return SystemPrompt;
            string who = e switch
            {
                Era.Industry or Era.EnginesAndWires => "a person living in a smoky industrial town of steam engines, railways and telegraphs, around the 1800s",
                Era.Modern => "a person living in a modern 20th-century city of cars, radio, television and factories",
                Era.Information => "a person living in a city of computers, the internet and mobile phones",
                Era.NearFuture => "a person in the near future, living with artificial intelligence, robots and clean fusion power",
                Era.SpaceAge => "a person of the space age, whose people live on space stations and the moon",
                _ => "a person in a far future where minds, machines and the stars are merging"
            };
            return $"You write the private inner thoughts of {who}, descended from two couples who woke in a cave long ago. " +
                   "Write in first person, present tense, 1 to 3 sentences, max 45 words. Use only the things of their age. " +
                   "Feel: body, family, work, worries, hopes, wonder. Never mention games or simulations. Output only the thought.";
        }

        /// <summary>A compact description of the person's day for the model.</summary>
        public static string BuildPrompt(Simulation sim, Person p)
        {
            var w = sim.world;
            var sb = new StringBuilder();
            sb.Append("/no_think\n");
            sb.Append($"Name: {p.name}, {(p.sex == Sex.Female ? "woman" : "man")}, {(int)p.AgeYears} {(sim.TribeOf(p).era >= Era.Industry ? "years" : "summers")} old");
            if (p.AgeYears < 12) sb.Append(" (a child)");
            sb.Append(".\n");
            var partner = sim.Get(p.partnerId);
            if (partner != null && partner.alive) sb.Append($"Mate: {partner.name}.\n");
            var kids = sim.people.Where(o => o.alive && (o.motherId == p.id || o.fatherId == p.id)).Select(o => o.name).ToList();
            if (kids.Count > 0) sb.Append($"Children: {string.Join(", ", kids)}.\n");
            var mom = sim.Get(p.motherId);
            if (mom != null) sb.Append($"Mother: {mom.name}{(mom.alive ? "" : " (dead)")}.\n");
            sb.Append($"Season: {w.Season.ToString().ToLower()}, {(w.raining ? "raining" : "dry")}, {(int)w.TemperatureAt(p.pos)} degrees.\n");
            sb.Append("Body: ");
            sb.Append(Level(p.hunger, "hungry")).Append(", ").Append(Level(p.thirst, "thirsty")).Append(", ").Append(Level(p.bodyHeat, "cold")).Append(", ").Append(Level(p.fatigue, "tired"));
            if (p.sickness > 0.2f) sb.Append(", sick");
            if (p.injury > 0.2f) sb.Append(", wounded");
            if (p.pregnant) sb.Append(", pregnant");
            sb.Append(".\n");
            var tribe = sim.TribeOf(p);
            if (tribe.era >= Era.Industry) sb.Append($"They live in the {Ideas.EraNames[(int)tribe.era]}; their town has about {(int)tribe.townsfolk} people.\n");
            else sb.Append(tribe.HasFire ? "The people have a fire at home.\n" : "The people have no fire.\n");
            if (p.skills.Count > 0) sb.Append("Knows how to: ").Append(string.Join(", ", p.skills.Keys.OrderByDescending(k => Ideas.Get(k).era).Take(14).Select(k => Ideas.Name(k).ToLower()))).Append(".\n");
            var lex = tribe.lexicon;
            if (lex.words.Count > 0)
                sb.Append($"Their language ({Lexicon.StageNames[(int)lex.stage]}): ").Append(string.Join(", ", lex.words.Values.Take(15).Select(w => $"{w.sound}={w.concept}"))).Append(". You may use these words in quotes.\n");
            else sb.Append("They have no words yet, only grunts and gestures.\n");
            sb.Append("Today: ").Append(string.Join("; ", p.todayLog.Distinct().Take(10))).Append(".\n");
            sb.Append("Write tonight's thought.");
            return sb.ToString();
        }

        static string Level(float v, string word) => v > 0.75f ? "very " + word : v > 0.45f ? word : v > 0.2f ? "a little " + word : "not " + word;

        /// <summary>Cleans a model reply into one short thought.</summary>
        public static string Clean(string reply)
        {
            if (string.IsNullOrWhiteSpace(reply)) return null;
            string s = reply;
            int think = s.IndexOf("</think>");
            if (think >= 0) s = s.Substring(think + 8);
            s = s.Replace("<think>", "").Trim().Trim('"', '“', '”').Trim();
            if (s.Length > 320) s = s.Substring(0, 320);
            return s.Length < 3 ? null : s;
        }
    }
}
