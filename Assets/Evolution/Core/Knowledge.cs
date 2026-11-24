using System.Collections.Generic;

namespace Evolution.Core
{
    /// <summary>
    /// Ideas a person can hold. Nobody starts with any of them and the player never unlocks them.
    /// Early ideas come from handling materials; later ones need earlier ideas, enough people to specialise,
    /// a language able to carry them, and clever minds with spare time.
    /// </summary>
    public enum Idea
    {
        // Era 0: Old Stone Age
        FireKeeping, FireByFriction, FireBySparks, Knapping, Hafting, StoneAxe, Hunting, Fishing, Cooking, Clothing,
        Shelter, Medicine, BoneNeedles, Baskets, Nets, Bow, Drying, Burial, Painting, Music, Myths, Taming,
        // Era 1: New Stone Age
        FiredClay, Pottery, Planting, Baking, Weaving, Herding, Granary, Longhouse, Boats, Salt, Fermentation, Counting, Calendar,
        // Era 2: Copper and Bronze
        Kiln, Charcoal, Smelting, Metalwork, Bronze, Wheel, Riding, Masonry, Sail, Writing, Irrigation, Plough,
        // Era 3: Iron and early science
        Ironworking, Mathematics, Astronomy, Glass, Mapmaking, Herbalism, Laws,
        // Era 4: Mills, paper and print
        Watermill, Paper, Printing, Compass, Optics, Science,
        // Era 5: Industry
        SteamPower, Electricity, Vaccines,
        Count
    }

    public enum Era { OldStoneAge, NewStoneAge, BronzeAge, IronAge, MillsAndPrint, Industry }

    public class IdeaDef
    {
        public Idea id;
        public string name;
        public string description;
        public string effect;
        public float difficulty;           // 0-1, higher = rarer insight
        public Idea[] needs = new Idea[0]; // ideas that must be known first
        public int era;
        public int minPeople;              // band size needed to make it worthwhile / possible
        public SpeechStage minSpeech;      // abstract ideas need words
        public string realWorld;           // when real humans reached it
        public bool insight;               // discovered by thinking/tinkering rather than a specific material experiment
    }

    public static class Ideas
    {
        public static readonly IdeaDef[] Defs = new IdeaDef[(int)Idea.Count];
        public static readonly string[] EraNames = { "Old Stone Age", "New Stone Age", "Copper & Bronze Age", "Iron Age", "Age of Mills & Print", "Industrial Age" };

        static IdeaDef Add(Idea id, string name, string desc, string effect, float difficulty, int era, string real, params Idea[] needs)
        {
            var d = new IdeaDef { id = id, name = name, description = desc, effect = effect, difficulty = difficulty, era = era, needs = needs, realWorld = real };
            Defs[(int)id] = d;
            return d;
        }

        public static IdeaDef Get(Idea id) => Defs[(int)id];
        public static string Name(Idea id) => Defs[(int)id].name;

        static Ideas()
        {
            // ---- Old Stone Age (found by handling things)
            Add(Idea.FireKeeping, "Keeping fire", "Carry a burning branch from a wildfire and keep it alive with wood.", "Warmth, light, safety from wolves", 0.25f, 0, "≈1,000,000 years ago");
            Add(Idea.FireByFriction, "Fire by friction", "Spin a stick against wood over dry grass until it smokes and catches.", "Fire whenever needed", 0.85f, 0, "≈400,000 years ago", Idea.FireKeeping);
            Add(Idea.FireBySparks, "Fire by sparks", "Strike pyrite with flint over dry grass.", "Fire whenever needed", 0.7f, 0, "≈50,000 years ago");
            Add(Idea.Knapping, "Stone knapping", "Strike flint with another stone to break off sharp edges.", "Cutting edges", 0.35f, 0, "≈3,300,000 years ago");
            Add(Idea.Hafting, "Spear making", "Tie a sharp flake to a stick with fiber.", "Hunting and fishing", 0.55f, 0, "≈500,000 years ago", Idea.Knapping);
            Add(Idea.StoneAxe, "Stone axe", "Tie a stone head to a handle to chop logs.", "Logs: long-burning fires, huts", 0.6f, 0, "≈300,000 years ago", Idea.Knapping);
            Add(Idea.Hunting, "Hunting", "Spears thrown together can bring down a deer.", "Meat and hides", 0.4f, 0, "≈500,000 years ago", Idea.Hafting);
            Add(Idea.Fishing, "Spear fishing", "Stand still in shallow water and strike fish.", "Fish", 0.45f, 0, "≈100,000 years ago", Idea.Hafting);
            Add(Idea.Cooking, "Cooking", "Meat held over fire is safer and gives more strength.", "More energy, less sickness", 0.3f, 0, "≈800,000 years ago", Idea.FireKeeping);
            Add(Idea.Clothing, "Hide clothing", "Cut hides with a sharp flake and tie them on with fiber.", "Warmth in winter", 0.55f, 0, "≈170,000 years ago", Idea.Knapping);
            Add(Idea.Shelter, "Building huts", "Lean many branches together and tie them: a dry, warm place.", "Homes anywhere", 0.5f, 0, "≈400,000 years ago");
            Add(Idea.Medicine, "Willow medicine", "Chewing willow bark eases sickness and pain.", "Faster recovery", 0.6f, 0, "≈60,000 years ago");
            // ---- Old Stone Age (insights)
            Add(Idea.BoneNeedles, "Bone needles", "A sharpened bone splinter with a hole pulls fiber through hide.", "Fitted clothes: much warmer", 0.6f, 0, "≈45,000 years ago", Idea.Clothing).insight = true;
            Add(Idea.Baskets, "Baskets", "Reeds and fibers woven over and under hold berries.", "Carry far more food", 0.5f, 0, "≈30,000 years ago").insight = true;
            Add(Idea.Nets, "Nets", "Knotted fiber in a mesh catches many fish at once.", "Fishing twice as good", 0.6f, 0, "≈29,000 years ago", Idea.Baskets).insight = true;
            Add(Idea.Bow, "Bow and arrow", "A bent stick and a string throw a tiny spear far and fast.", "Hunting from far away", 0.7f, 0, "≈60,000 years ago", Idea.Hafting, Idea.Hunting).insight = true;
            Add(Idea.Drying, "Drying meat", "Meat cut thin and hung near the fire smoke keeps for months.", "Food lasts through winter", 0.45f, 0, "≈30,000 years ago", Idea.FireKeeping, Idea.Hunting).insight = true;
            Add(Idea.Burial, "Burying the dead", "The dead are laid in the earth with gifts, so they rest.", "Graves; grief eases", 0.4f, 0, "≈100,000 years ago", Idea.Myths).insight = true;
            Add(Idea.Painting, "Cave painting", "Red earth and charcoal mixed with fat leave pictures on stone.", "Memories on cave walls", 0.55f, 0, "≈45,000 years ago", Idea.FireKeeping).insight = true;
            Add(Idea.Music, "Music", "Hollow bones and drums make sounds that move the heart.", "Happier evenings", 0.5f, 0, "≈40,000 years ago").insight = true;
            Add(Idea.Myths, "Myths", "Stories explain the sky's fire, the sun and death.", "Shared beliefs, stronger band", 0.5f, 0, "≈50,000 years ago").insight = true;
            Add(Idea.Taming, "Taming dogs", "Wolf pups raised by the fire become companions that hunt and guard.", "Dogs: better hunts, wolves stay away", 0.75f, 0, "≈15,000 years ago", Idea.Hunting).insight = true;
            // ---- New Stone Age
            Add(Idea.FiredClay, "Fired clay", "Clay left in a fire turns hard as stone.", "Hard clay", 0.45f, 1, "≈26,000 years ago", Idea.FireKeeping);
            Add(Idea.Pottery, "Pottery", "Shape clay into a bowl, then fire it: it holds water.", "Storage, cooking pots", 0.55f, 1, "≈20,000 years ago", Idea.FiredClay);
            Add(Idea.Planting, "Planting", "Seeds pushed into earth near home grow into food.", "Fields of grain", 0.75f, 1, "≈11,500 years ago").insight = true;
            Add(Idea.Baking, "Bread", "Crushed grain on a hot stone becomes bread.", "Food that keeps", 0.5f, 1, "≈14,000 years ago", Idea.Planting, Idea.FireKeeping);
            Add(Idea.Weaving, "Weaving cloth", "Twisted fibers crossed on a frame become soft cloth.", "Light clothes from plants", 0.6f, 1, "≈9,000 years ago", Idea.Baskets).insight = true;
            Add(Idea.Herding, "Herding", "Wild sheep kept and bred near home give milk, wool and meat.", "Living food store", 0.7f, 1, "≈11,000 years ago", Idea.Taming).insight = true;
            Add(Idea.Granary, "Granary", "A raised, sealed store keeps grain dry and safe from mice.", "Grain lasts for years", 0.5f, 1, "≈11,000 years ago", Idea.Planting, Idea.Pottery).insight = true;
            Add(Idea.Longhouse, "Longhouses", "Big timber houses where many families live under one roof.", "Homes for 10", 0.55f, 1, "≈7,500 years ago", Idea.StoneAxe, Idea.Shelter).insight = true;
            Add(Idea.Boats, "Dugout boats", "A hollowed log floats and carries people over water.", "Reach other islands", 0.65f, 1, "≈10,000 years ago", Idea.StoneAxe).insight = true;
            Add(Idea.Salt, "Salt", "Boiling sea water leaves white crystals that keep meat from rotting.", "Food lasts much longer", 0.55f, 1, "≈8,000 years ago", Idea.Pottery).insight = true;
            Add(Idea.Fermentation, "Fermentation", "Grain and fruit left in water turn sour and joyful.", "Festivals and feasts", 0.55f, 1, "≈9,000 years ago", Idea.Pottery, Idea.Planting).insight = true;
            Add(Idea.Counting, "Counting", "Marks on a stick stand for things: one, two, many more.", "Better planning", 0.6f, 1, "≈20,000 years ago").insight = true;
            Add(Idea.Calendar, "Calendar", "The moon and the sun come back in counted days: when to plant.", "Bigger harvests", 0.65f, 1, "≈10,000 years ago", Idea.Counting, Idea.Planting).insight = true;
            // ---- Copper & Bronze
            Add(Idea.Kiln, "Kiln", "A fire closed in by clay walls burns far hotter.", "Hot fires for metal", 0.7f, 2, "≈8,000 years ago", Idea.Pottery);
            Add(Idea.Charcoal, "Charcoal", "Wood smothered in a kiln becomes black fuel that burns hot.", "Fuel for metal", 0.6f, 2, "≈8,000 years ago", Idea.Kiln);
            Add(Idea.Smelting, "Copper smelting", "Green-streaked rock in a hot kiln bleeds shining copper.", "Metal", 0.85f, 2, "≈7,000 years ago", Idea.Kiln, Idea.Charcoal);
            Add(Idea.Metalwork, "Copper tools", "Hammer copper into a knife sharper than flint.", "Better tools", 0.6f, 2, "≈7,000 years ago", Idea.Smelting);
            Add(Idea.Bronze, "Bronze", "Copper melted with grey tin stone becomes hard bronze.", "Strong tools and blades", 0.75f, 2, "≈5,300 years ago", Idea.Metalwork).insight = true;
            Add(Idea.Wheel, "The wheel", "A round slice of log turns on a stick: carts carry heavy loads.", "Carry much more", 0.75f, 2, "≈5,500 years ago", Idea.StoneAxe, Idea.Counting).insight = true;
            Add(Idea.Riding, "Riding horses", "A tamed horse carries a person faster than any runner.", "Travel and hunt far", 0.7f, 2, "≈5,500 years ago", Idea.Herding).insight = true;
            Add(Idea.Masonry, "Stone houses", "Cut stones stacked with mud make walls that last forever.", "Warm stone homes", 0.6f, 2, "≈9,000 years ago", Idea.Longhouse).insight = true;
            Add(Idea.Sail, "Sails", "Woven cloth on a pole lets the wind push the boat.", "Fast voyages", 0.6f, 2, "≈7,000 years ago", Idea.Boats, Idea.Weaving).insight = true;
            Add(Idea.Writing, "Writing", "Marks on clay that stand for words. Knowledge outlives people.", "Knowledge is never lost", 0.85f, 2, "≈5,200 years ago", Idea.Counting, Idea.Pottery).insight = true;
            Add(Idea.Irrigation, "Irrigation", "Ditches lead pond water to the fields in dry summers.", "Harvests even in drought", 0.6f, 2, "≈8,000 years ago", Idea.Planting, Idea.Calendar).insight = true;
            Add(Idea.Plough, "Plough", "An ox drags a sharp wood blade through the earth.", "Much bigger fields", 0.65f, 2, "≈6,000 years ago", Idea.Herding, Idea.Planting).insight = true;
            // ---- Iron Age
            Add(Idea.Ironworking, "Iron", "Rust-red stone in a very hot furnace gives iron, hammered while glowing.", "Hard, common metal", 0.8f, 3, "≈3,200 years ago", Idea.Bronze, Idea.Charcoal).insight = true;
            Add(Idea.Mathematics, "Mathematics", "Numbers follow rules: shapes, areas, how much grain for how many.", "Faster invention", 0.8f, 3, "≈4,000 years ago", Idea.Writing).insight = true;
            Add(Idea.Astronomy, "Astronomy", "The stars wheel in patterns that tell seasons and directions.", "Navigation, calendars", 0.75f, 3, "≈4,000 years ago", Idea.Mathematics, Idea.Calendar).insight = true;
            Add(Idea.Glass, "Glass", "Sand melted very hot becomes clear like water and hard like stone.", "Vessels and lenses", 0.7f, 3, "≈4,500 years ago", Idea.Kiln, Idea.Bronze).insight = true;
            Add(Idea.Mapmaking, "Maps", "Drawn lines show where land, water and other people are.", "Exploration", 0.65f, 3, "≈2,600 years ago", Idea.Writing, Idea.Boats).insight = true;
            Add(Idea.Herbalism, "Herbal medicine", "Written knowledge of many plants that heal.", "Fewer deaths from sickness", 0.7f, 3, "≈4,000 years ago", Idea.Medicine, Idea.Writing).insight = true;
            Add(Idea.Laws, "Laws", "Agreed rules settle quarrels without blood.", "Fewer fights", 0.7f, 3, "≈3,800 years ago", Idea.Writing).insight = true;
            // ---- Mills & Print
            Add(Idea.Watermill, "Water mills", "Running water turns a wheel that grinds grain without hands.", "Food for many more", 0.75f, 4, "≈2,300 years ago", Idea.Wheel, Idea.Ironworking).insight = true;
            Add(Idea.Paper, "Paper", "Plant fibers pressed thin make a light page to write on.", "Cheap writing", 0.7f, 4, "≈2,100 years ago", Idea.Writing, Idea.Weaving).insight = true;
            Add(Idea.Printing, "Printing", "Carved letters inked and pressed copy a page a thousand times.", "Everyone can learn", 0.85f, 4, "≈580 years ago", Idea.Paper, Idea.Ironworking).insight = true;
            Add(Idea.Compass, "Compass", "A magnetised iron needle always points the same way.", "Safe voyages", 0.75f, 4, "≈1,000 years ago", Idea.Ironworking, Idea.Astronomy).insight = true;
            Add(Idea.Optics, "Lenses", "Curved glass makes small things big and far things near.", "Seeing the very small and far", 0.8f, 4, "≈700 years ago", Idea.Glass, Idea.Mathematics).insight = true;
            Add(Idea.Science, "The scientific method", "Guess, test, write down, test again: knowledge grows by itself.", "Inventions come much faster", 0.9f, 4, "≈400 years ago", Idea.Printing, Idea.Mathematics, Idea.Optics).insight = true;
            // ---- Industry
            Add(Idea.SteamPower, "Steam power", "Boiling water in iron pushes a piston harder than a hundred people.", "Machines", 0.92f, 5, "≈300 years ago", Idea.Science, Idea.Ironworking).insight = true;
            Add(Idea.Electricity, "Electricity", "A spark that flows in copper wire: light and power anywhere.", "The modern world begins", 0.95f, 5, "≈150 years ago", Idea.SteamPower, Idea.Metalwork).insight = true;
            Add(Idea.Vaccines, "Vaccines", "A little of a weak sickness protects against the strong one.", "Childhood deaths fall", 0.9f, 5, "≈230 years ago", Idea.Science, Idea.Herbalism).insight = true;

            // Bands need enough people and words for complex ideas.
            foreach (var d in Defs)
            {
                if (d == null) continue;
                d.minPeople = d.era switch { 0 => 2, 1 => 8, 2 => 16, 3 => 28, 4 => 45, _ => 70 };
                d.minSpeech = d.era switch { 0 => SpeechStage.Gestures, 1 => SpeechStage.FirstWords, 2 => SpeechStage.Phrases, 3 => SpeechStage.Sentences, _ => SpeechStage.Stories };
            }
            Get(Idea.Myths).minSpeech = SpeechStage.Phrases; Get(Idea.Myths).minPeople = 6;
            Get(Idea.Burial).minSpeech = SpeechStage.FirstWords;
            Get(Idea.Music).minPeople = 4;
            Get(Idea.Counting).minSpeech = SpeechStage.Phrases;
            Get(Idea.Writing).minSpeech = SpeechStage.Sentences;
        }

        public static bool CanUse(Person p, Idea id)
        {
            if (!p.Knows(id)) return false;
            foreach (var n in Get(id).needs)
            {
                if (id == Idea.FireByFriction && n == Idea.FireKeeping) continue;
                if (!p.Knows(n)) return false;
            }
            return true;
        }
    }

    /// <summary>What a person believes about eating something.</summary>
    public enum FoodBelief : byte { Unknown = 0, Safe = 1, Harmful = 2 }
}
