using System.Collections.Generic;

namespace Evolution.Core
{
    /// <summary>Ideas a person can hold. Nobody starts with any of them; the player never unlocks them.</summary>
    public enum Idea
    {
        FireKeeping,      // carry and feed a fire taken from nature
        FireByFriction,   // drill wood on wood with tinder
        FireBySparks,     // strike pyrite with flint over tinder
        Knapping,         // strike flint to get sharp flakes
        Hafting,          // tie a flake to a stick: spear
        StoneAxe,         // tie a stone head to a handle: axe for logs
        Hunting,          // group hunt with spears
        Fishing,          // spear fish in shallow water
        Cooking,          // food held over fire is safer and richer
        Clothing,         // cut and tie hides into clothes
        Shelter,          // lean branches together into a hut
        Medicine,         // willow bark eases sickness
        FiredClay,        // clay left in fire becomes hard
        Pottery,          // shape clay into pots before firing
        Kiln,             // enclosed fire burns much hotter
        Charcoal,         // smothered wood becomes better fuel
        Smelting,         // green rock in a kiln gives copper
        Metalwork,        // shape copper into knives
        Planting,         // seeds put in the ground grow
        Baking,           // grain over fire becomes bread
        Count
    }

    public class IdeaDef
    {
        public Idea id;
        public string name;
        public string description;
        public float difficulty;          // 0-1, higher = rarer insight
        public Idea[] needs = new Idea[0]; // ideas that must be known first to *use* it
        public int era;                   // 0 = earliest
    }

    public static class Ideas
    {
        public static readonly IdeaDef[] Defs = new IdeaDef[(int)Idea.Count];

        static void Add(Idea id, string name, string desc, float difficulty, int era, params Idea[] needs)
        {
            Defs[(int)id] = new IdeaDef { id = id, name = name, description = desc, difficulty = difficulty, era = era, needs = needs };
        }

        public static IdeaDef Get(Idea id) => Defs[(int)id];
        public static string Name(Idea id) => Defs[(int)id].name;

        static Ideas()
        {
            Add(Idea.FireKeeping, "Keeping fire", "Carry a burning branch from a wildfire and keep it alive with wood.", 0.25f, 0);
            Add(Idea.FireByFriction, "Fire by friction", "Spin a stick against wood over dry grass until it smokes and catches.", 0.85f, 0, Idea.FireKeeping);
            Add(Idea.FireBySparks, "Fire by sparks", "Strike pyrite with flint over dry grass.", 0.7f, 0);
            Add(Idea.Knapping, "Stone knapping", "Strike flint with another stone to break off sharp edges.", 0.35f, 0);
            Add(Idea.Hafting, "Spear making", "Tie a sharp flake to a stick with fiber.", 0.55f, 0, Idea.Knapping);
            Add(Idea.StoneAxe, "Stone axe", "Tie a stone head to a handle to chop logs.", 0.6f, 0, Idea.Knapping);
            Add(Idea.Hunting, "Hunting", "Spears thrown together can bring down a deer.", 0.4f, 0, Idea.Hafting);
            Add(Idea.Fishing, "Spear fishing", "Stand still in shallow water and strike fish.", 0.45f, 0, Idea.Hafting);
            Add(Idea.Cooking, "Cooking", "Meat held over fire is safer and gives more strength.", 0.3f, 0, Idea.FireKeeping);
            Add(Idea.Clothing, "Hide clothing", "Cut hides with a sharp flake and tie them on with fiber.", 0.55f, 0, Idea.Knapping);
            Add(Idea.Shelter, "Building huts", "Lean many branches together and tie them: a dry, warm place.", 0.5f, 0);
            Add(Idea.Medicine, "Willow medicine", "Chewing willow bark eases sickness and pain.", 0.6f, 0);
            Add(Idea.FiredClay, "Fired clay", "Clay left in a fire turns hard as stone.", 0.45f, 1, Idea.FireKeeping);
            Add(Idea.Pottery, "Pottery", "Shape clay into a bowl, then fire it: it holds water.", 0.55f, 1, Idea.FiredClay);
            Add(Idea.Kiln, "Kiln", "A fire closed in by clay walls burns far hotter.", 0.7f, 2, Idea.Pottery);
            Add(Idea.Charcoal, "Charcoal", "Wood smothered in a kiln becomes black fuel that burns hot.", 0.6f, 2, Idea.Kiln);
            Add(Idea.Smelting, "Copper smelting", "Green-streaked rock in a hot kiln bleeds shining copper.", 0.85f, 2, Idea.Kiln, Idea.Charcoal);
            Add(Idea.Metalwork, "Copper tools", "Hammer copper into a knife sharper than flint.", 0.6f, 2, Idea.Smelting);
            Add(Idea.Planting, "Planting", "Seeds pushed into earth near home grow into food.", 0.75f, 1);
            Add(Idea.Baking, "Bread", "Crushed grain on a hot stone becomes bread.", 0.5f, 1, Idea.Planting, Idea.FireKeeping);
        }

        public static bool CanUse(Person p, Idea id)
        {
            if (!p.Knows(id)) return false;
            foreach (var n in Get(id).needs)
            {
                // Fire making does not truly need fire keeping once you have it; others do.
                if (id == Idea.FireByFriction && n == Idea.FireKeeping) continue;
                if (!p.Knows(n)) return false;
            }
            return true;
        }
    }

    /// <summary>What a person believes about eating something.</summary>
    public enum FoodBelief : byte { Unknown = 0, Safe = 1, Harmful = 2 }
}
