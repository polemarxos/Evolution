using System.Collections.Generic;

namespace Evolution.Core
{
    /// <summary>
    /// Everything that can exist in the world or be carried: raw materials from nature and things people make.
    /// Discoveries come from these properties, not from hard-coded recipes shown to the player.
    /// </summary>
    public enum Item
    {
        None = 0,
        // Water
        FreshWater, SeaWater,
        // Stones and minerals
        Flint, Granite, Limestone, Obsidian, Pyrite, CopperOre, Sand, Clay,
        // Plants
        Stick, Log, DryGrass, PlantFiber, Reed, BlueBerries, RedBerries, Apples, Hazelnuts,
        Roots, Mushrooms, Toadstools, WildGrain, WillowBark,
        // Animal
        RawMeat, Fish, Shellfish, Hide, Bone,
        // Made by people
        SharpFlake, StoneAxe, Spear, Torch, CookedMeat, CookedFish, FiredClay, ClayPot,
        HideClothes, Charcoal, Copper, CopperKnife, Bread,
        TinOre, IronOre, Bronze, Iron, Salt, DriedMeat, Cloth, Ale, Milk, Wool, Bow, Net, Basket,
    }

    public class ItemDef
    {
        public Item id;
        public string name;
        public float weightKg = 0.5f;
        public float hardness;        // 0-10, Mohs-like
        public bool conchoidal;       // breaks into sharp edges when struck (flint, obsidian)
        public bool sparks;           // throws sparks when struck by a hard stone (pyrite)
        public float sharpness;       // 0-1 cutting ability
        public float flammability;    // 0-1 how easily it catches fire
        public bool tinder;           // catches a spark
        public float fuelMinutes;     // how long it feeds a fire
        public float kcal;            // food energy per unit
        public float toxicity;        // 0-1 chance/strength of poisoning when eaten
        public bool drinkable;
        public bool salty;
        public bool plastic;          // can be shaped while wet (clay)
        public bool fibrous;          // can tie things together
        public bool isFood;
        public bool cookable;
        public Item cooksInto;
        public float meltTempC;       // 0 = does not melt
        public bool medicinal;        // eases sickness and pain
        public bool spoils;
        public int spoilDays = 5;
        public bool tool;
    }

    public static class Items
    {
        static readonly Dictionary<Item, ItemDef> defs = new Dictionary<Item, ItemDef>();
        public static IEnumerable<ItemDef> All => defs.Values;

        static ItemDef Add(Item id, string name, float kg)
        {
            var d = new ItemDef { id = id, name = name, weightKg = kg };
            defs[id] = d;
            return d;
        }

        public static ItemDef Get(Item id) => defs.TryGetValue(id, out var d) ? d : defs[Item.None];
        public static string Name(Item id) => Get(id).name;

        static Items()
        {
            Add(Item.None, "nothing", 0);

            var w = Add(Item.FreshWater, "fresh water", 1); w.drinkable = true;
            w = Add(Item.SeaWater, "sea water", 1); w.drinkable = true; w.salty = true;

            var s = Add(Item.Flint, "flint", 0.8f); s.hardness = 7; s.conchoidal = true;
            s = Add(Item.Granite, "granite stone", 1.5f); s.hardness = 6;
            s = Add(Item.Limestone, "limestone", 1.2f); s.hardness = 3;
            s = Add(Item.Obsidian, "obsidian", 0.7f); s.hardness = 5.5f; s.conchoidal = true;
            s = Add(Item.Pyrite, "pyrite", 0.6f); s.hardness = 6.3f; s.sparks = true;
            s = Add(Item.CopperOre, "green-streaked rock", 1.5f); s.hardness = 3.5f; s.meltTempC = 1085;
            s = Add(Item.Sand, "sand", 1);
            s = Add(Item.Clay, "clay", 1.5f); s.plastic = true;

            var p = Add(Item.Stick, "dry stick", 0.4f); p.flammability = 0.6f; p.fuelMinutes = 20; p.hardness = 2;
            p = Add(Item.Log, "log", 6); p.flammability = 0.3f; p.fuelMinutes = 120;
            p = Add(Item.DryGrass, "dry grass", 0.1f); p.flammability = 1f; p.tinder = true; p.fuelMinutes = 2;
            p = Add(Item.PlantFiber, "plant fiber", 0.1f); p.fibrous = true; p.flammability = 0.7f; p.fuelMinutes = 2;
            p = Add(Item.Reed, "reeds", 0.2f); p.fibrous = true; p.flammability = 0.5f; p.fuelMinutes = 3;
            p = Add(Item.BlueBerries, "blue berries", 0.2f); p.isFood = true; p.kcal = 250; p.spoils = true; p.spoilDays = 4;
            p = Add(Item.RedBerries, "red berries", 0.2f); p.isFood = true; p.kcal = 120; p.toxicity = 0.7f; p.spoils = true;
            p = Add(Item.Apples, "wild apples", 0.3f); p.isFood = true; p.kcal = 300; p.spoils = true; p.spoilDays = 12;
            p = Add(Item.Hazelnuts, "hazelnuts", 0.2f); p.isFood = true; p.kcal = 600; p.spoilDays = 120;
            p = Add(Item.Roots, "roots", 0.4f); p.isFood = true; p.kcal = 300; p.spoilDays = 30;
            p = Add(Item.Mushrooms, "brown mushrooms", 0.2f); p.isFood = true; p.kcal = 100; p.spoils = true; p.spoilDays = 3;
            p = Add(Item.Toadstools, "spotted mushrooms", 0.2f); p.isFood = true; p.kcal = 50; p.toxicity = 0.95f; p.spoils = true; p.spoilDays = 3;
            p = Add(Item.WildGrain, "wild grain", 0.3f); p.isFood = true; p.kcal = 350; p.spoilDays = 200; p.cookable = true; p.cooksInto = Item.Bread;
            p = Add(Item.WillowBark, "willow bark", 0.1f); p.medicinal = true; p.fibrous = true;

            var a = Add(Item.RawMeat, "raw meat", 1); a.isFood = true; a.kcal = 900; a.toxicity = 0.12f; a.cookable = true; a.cooksInto = Item.CookedMeat; a.spoils = true; a.spoilDays = 3;
            a = Add(Item.Fish, "raw fish", 0.6f); a.isFood = true; a.kcal = 450; a.toxicity = 0.08f; a.cookable = true; a.cooksInto = Item.CookedFish; a.spoils = true; a.spoilDays = 2;
            a = Add(Item.Shellfish, "shellfish", 0.3f); a.isFood = true; a.kcal = 200; a.toxicity = 0.05f; a.cookable = true; a.cooksInto = Item.CookedFish; a.spoils = true; a.spoilDays = 2;
            a = Add(Item.Hide, "animal hide", 3); a.spoilDays = 40;
            a = Add(Item.Bone, "bone", 0.5f); a.hardness = 3; a.sharpness = 0.2f;

            var m = Add(Item.SharpFlake, "sharp stone flake", 0.2f); m.sharpness = 0.8f; m.tool = true; m.hardness = 7;
            m = Add(Item.StoneAxe, "stone axe", 1.5f); m.sharpness = 0.6f; m.tool = true;
            m = Add(Item.Spear, "spear", 1.2f); m.sharpness = 0.8f; m.tool = true;
            m = Add(Item.Torch, "burning branch", 0.5f); m.tool = true;
            m = Add(Item.CookedMeat, "cooked meat", 0.8f); m.isFood = true; m.kcal = 1100; m.spoils = true; m.spoilDays = 5;
            m = Add(Item.CookedFish, "cooked fish", 0.5f); m.isFood = true; m.kcal = 500; m.spoils = true; m.spoilDays = 4;
            m = Add(Item.FiredClay, "hardened clay", 1); m.hardness = 4;
            m = Add(Item.ClayPot, "clay pot", 1.5f); m.tool = true;
            m = Add(Item.HideClothes, "hide clothes", 3); m.tool = true;
            m = Add(Item.Charcoal, "charcoal", 0.3f); m.flammability = 0.5f; m.fuelMinutes = 90;
            m = Add(Item.Copper, "copper", 1); m.hardness = 3; m.tool = false;
            m = Add(Item.CopperKnife, "copper knife", 0.4f); m.sharpness = 0.9f; m.tool = true;
            m = Add(Item.Bread, "flat bread", 0.3f); m.isFood = true; m.kcal = 450; m.spoilDays = 10;
            m = Add(Item.TinOre, "grey tin stone", 1.2f); m.hardness = 6.5f; m.meltTempC = 232;
            m = Add(Item.IronOre, "rust-red stone", 1.6f); m.hardness = 5.5f; m.meltTempC = 1538;
            m = Add(Item.Bronze, "bronze", 1f); m.hardness = 4;
            m = Add(Item.Iron, "iron", 1f); m.hardness = 5;
            m = Add(Item.Salt, "salt", 0.2f);
            m = Add(Item.DriedMeat, "dried meat", 0.4f); m.isFood = true; m.kcal = 1000; m.spoilDays = 120;
            m = Add(Item.Cloth, "woven cloth", 0.5f);
            m = Add(Item.Ale, "sour ale", 1f); m.isFood = true; m.kcal = 300; m.spoilDays = 30;
            m = Add(Item.Milk, "milk", 1f); m.isFood = true; m.kcal = 600; m.spoils = true; m.spoilDays = 2;
            m = Add(Item.Wool, "wool", 0.3f); m.fibrous = true;
            m = Add(Item.Bow, "bow and arrows", 0.8f); m.tool = true; m.sharpness = 0.8f;
            m = Add(Item.Net, "fishing net", 1f); m.tool = true;
            m = Add(Item.Basket, "basket", 0.4f); m.tool = true;
        }

        public static bool IsStone(Item i) { var d = Get(i); return d.hardness >= 5 && !d.tool && i != Item.FiredClay; }
    }
}
