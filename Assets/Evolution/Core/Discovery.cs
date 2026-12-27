using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A way of making something, usable only once the idea is known.</summary>
    public class Recipe
    {
        public Idea idea;
        public (Item item, int n)[] inputs;
        public Item[] tools = new Item[0];
        public Item output;
        public int outCount = 1;
        public bool needsFire, needsKiln;
        public float minutes;
        public StructureKind? builds;
        public string doing;
    }

    /// <summary>Trying things with materials. Ideas come from properties meeting chance, curiosity and intelligence.</summary>
    class Experiment
    {
        public Idea idea;
        public Func<Simulation, Person, bool> possible;
        public string attempt;      // what the person thinks while trying
        public string[] fails;      // thoughts when nothing happens
        public string eureka;       // the moment of discovery (person's voice)
        public string story;        // chronicle text, {0} = name
        public Action<Simulation, Person> reward;
    }

    public partial class Simulation
    {
        public static readonly List<Recipe> Recipes = new List<Recipe>
        {
            new Recipe { idea = Idea.Knapping, inputs = new[] { (Item.Flint, 1) }, tools = new[] { Item.Granite }, output = Item.SharpFlake, outCount = 2, minutes = 25, doing = "knapping flint" },
            new Recipe { idea = Idea.Hafting, inputs = new[] { (Item.SharpFlake, 1), (Item.Stick, 1), (Item.PlantFiber, 1) }, output = Item.Spear, minutes = 45, doing = "making a spear" },
            new Recipe { idea = Idea.StoneAxe, inputs = new[] { (Item.Flint, 1), (Item.Stick, 1), (Item.PlantFiber, 1) }, tools = new[] { Item.Granite }, output = Item.StoneAxe, minutes = 60, doing = "making a stone axe" },
            new Recipe { idea = Idea.Clothing, inputs = new[] { (Item.Hide, 1), (Item.PlantFiber, 2) }, tools = new[] { Item.SharpFlake }, output = Item.HideClothes, minutes = 150, doing = "sewing hide clothes" },
            new Recipe { idea = Idea.Cooking, inputs = new[] { (Item.RawMeat, 1) }, output = Item.CookedMeat, needsFire = true, minutes = 12, doing = "cooking meat" },
            new Recipe { idea = Idea.Cooking, inputs = new[] { (Item.Fish, 1) }, output = Item.CookedFish, needsFire = true, minutes = 10, doing = "cooking fish" },
            new Recipe { idea = Idea.Cooking, inputs = new[] { (Item.Shellfish, 2) }, output = Item.CookedFish, needsFire = true, minutes = 10, doing = "cooking shellfish" },
            new Recipe { idea = Idea.Pottery, inputs = new[] { (Item.Clay, 2) }, output = Item.ClayPot, needsFire = true, minutes = 100, doing = "making a clay pot" },
            new Recipe { idea = Idea.Baking, inputs = new[] { (Item.WildGrain, 2) }, output = Item.Bread, needsFire = true, minutes = 30, doing = "baking bread" },
            new Recipe { idea = Idea.Charcoal, inputs = new[] { (Item.Stick, 6) }, output = Item.Charcoal, outCount = 2, needsKiln = true, minutes = 120, doing = "making charcoal" },
            new Recipe { idea = Idea.Smelting, inputs = new[] { (Item.CopperOre, 2), (Item.Charcoal, 2) }, output = Item.Copper, needsKiln = true, minutes = 180, doing = "smelting copper" },
            new Recipe { idea = Idea.Weaving, inputs = new[] { (Item.PlantFiber, 3) }, output = Item.Cloth, minutes = 110, doing = "weaving cloth" },
            new Recipe { idea = Idea.Metalwork, inputs = new[] { (Item.Copper, 1) }, tools = new[] { Item.Granite }, output = Item.CopperKnife, minutes = 120, doing = "hammering a copper knife" },
            new Recipe { idea = Idea.Shelter, inputs = new[] { (Item.Stick, 14), (Item.PlantFiber, 4) }, output = Item.None, minutes = 300, builds = StructureKind.Hut, doing = "building a hut" },
            new Recipe { idea = Idea.Kiln, inputs = new[] { (Item.Clay, 8), (Item.Granite, 3) }, output = Item.None, minutes = 360, builds = StructureKind.Kiln, doing = "building a kiln" },
        };

        public static Recipe RecipeFor(Item output) => Recipes.FirstOrDefault(r => r.output == output);

        // ================================================================ what to make

        void AddProductionOptions(Person p, Tribe t, Action<float, ActionKind, Vec2, string, float, ResourceNode, Fire, Item, Idea, Animal, Structure, Person> add)
        {
            if (!p.IsAdult && p.AgeYears < 12) return;
            var members = Members(t.id);
            int adults = members.Count(o => o.IsAdult);
            Vec2 home = t.home;

            int Owned(Item i) => t.Stock(i) + MembersCarry(t.id, members, i);

            void Craft(Item output, float score, string why)
            {
                var r = RecipeFor(output);
                if (r == null || !Ideas.CanUse(p, r.idea)) return;
                if (r.needsFire && !t.HasFire) return;
                if (r.needsKiln && (!t.HasFire || world.NearestStructure(home, StructureKind.Kiln, 80, t.id) is not Structure k || !k.Complete)) return;
                var missing = MissingFor(p, t, r);
                if (missing == Item.None) add(score, ActionKind.Craft, home + rng.InCircle(4), why, r.minutes, null, null, output, r.idea, null, null, null);
                else
                {
                    bool canFell = missing != Item.Log || Owned(Item.StoneAxe) > 0;     // once, not for every node looked at
                    var node = FindNode(p, n => (n.item == missing && n.Has) || (n.extra == missing && n.extraAmount > 0 && canFell), 1500);
                    if (node != null) add(score * 0.85f, ActionKind.Gather, node.pos, $"I need {Items.Name(missing)} for {r.doing}.", 40, node, null, missing, default, null, null, null);
                }
            }

            if (p.Knows(Idea.Knapping) && Owned(Item.SharpFlake) < Math.Max(2, adults / 2 + 1)) Craft(Item.SharpFlake, 0.45f, "Sharp stones. Everyone needs a cutting edge.");
            if (p.Knows(Idea.Hafting) && Owned(Item.Spear) < Math.Max(1, adults / 2)) Craft(Item.Spear, 0.5f, "A long stick with a sharp tooth.");
            if (p.Knows(Idea.StoneAxe) && Owned(Item.StoneAxe) < 1 + adults / 4) Craft(Item.StoneAxe, 0.3f, "An axe to cut big wood.");
            if (p.Knows(Idea.Clothing) && members.Any(o => !o.wearsClothes && o.Stage != LifeStage.Baby) && Owned(Item.HideClothes) == 0)
                Craft(Item.HideClothes, world.Season == Season.Autumn || world.Season == Season.Winter ? 0.75f : 0.35f, "Skins to wrap us against the cold.");
            if (p.Knows(Idea.Cooking) && t.HasFire)
            {
                if (Owned(Item.RawMeat) > 0) Craft(Item.CookedMeat, 0.6f, "Meat over the fire. It smells good.");
                else if (Owned(Item.Fish) > 0) Craft(Item.CookedFish, 0.55f, "Fish on hot stones.");
                else if (Owned(Item.Shellfish) >= 2) Craft(Item.CookedFish, 0.4f, "Shells open in the heat.");
            }
            if (p.Knows(Idea.Pottery) && Owned(Item.ClayPot) < 2 + members.Count / 4) Craft(Item.ClayPot, 0.35f, "A pot to keep grain and carry water.");
            if (p.Knows(Idea.Baking) && Owned(Item.WildGrain) >= 2) Craft(Item.Bread, 0.35f, "Grain on the hot stone becomes bread.");
            if (p.Knows(Idea.Charcoal) && Owned(Item.Charcoal) < 6) Craft(Item.Charcoal, 0.3f, "Black wood that burns hotter.");
            if (p.Knows(Idea.Smelting) && Owned(Item.Copper) < 3) Craft(Item.Copper, 0.4f, "Feed the green rock to the kiln.");
            if (p.Knows(Idea.Weaving) && !world.IsNight && !InTown(t) && Owned(Item.Cloth) < members.Count / 2 + 1 && Owned(Item.PlantFiber) >= 3) Craft(Item.Cloth, 0.28f, "Over, under, over, under. The cloth grows a finger at a time.");
            if (p.Knows(Idea.Metalwork) && Owned(Item.Copper) > 0 && Owned(Item.CopperKnife) < adults / 2 + 1) Craft(Item.CopperKnife, 0.4f, "Beat the shining stone into a blade.");

            int huts = world.structures.Count(s => s.kind == StructureKind.Hut && s.tribe == t.id);
            int beds = (t.homeStructure?.capacity ?? 0) + huts * 4;
            if (p.Knows(Idea.Shelter) && beds < members.Count && !world.structures.Any(s => s.tribe == t.id && !s.Complete))
                Craft(Item.None, 0.5f, "Too many of us. We need another dry place.");
            // a hut or kiln left half-built (the builder got hungry, fell ill or died) is finished by whoever can:
            // it used to stand unfinished for ever, and as long as it did no new hut was begun and no charcoal made
            foreach (var half in world.structures)
            {
                if (half.tribe != t.id || half.Complete || (half.kind != StructureKind.Hut && half.kind != StructureKind.Kiln)) continue;
                var hid = half.kind == StructureKind.Kiln ? Idea.Kiln : Idea.Shelter;
                if (!p.Knows(hid) || Vec2.Dist(half.pos, home) > 200f) continue;
                add(half.kind == StructureKind.Kiln ? 0.45f : 0.55f, ActionKind.Build, half.pos, $"Finish the {(half.kind == StructureKind.Kiln ? "kiln" : "hut")}.", 360f, null, null, Item.None, hid, null, half, null);
                break;
            }
            if (p.Knows(Idea.Kiln) && world.NearestStructure(home, StructureKind.Kiln, 80, t.id) == null)
                CraftBuild(p, t, StructureKind.Kiln, 0.4f, "A clay oven for a hotter fire.", add);
            if (p.Knows(Idea.Shelter) && beds < members.Count && !world.structures.Any(s => s.tribe == t.id && !s.Complete))
                CraftBuild(p, t, StructureKind.Hut, 0.5f, "Too many of us for one place. A new hut.", add);

            // Hunting and fishing.
            bool hasSpear = p.Count(Item.Spear) > 0 || t.Stock(Item.Spear) > 0;
            if (hasSpear && p.IsAdult && !world.IsNight)
            {
                float meatNeed = MathUtil.Clamp01(1f - (Owned(Item.RawMeat) + Owned(Item.CookedMeat)) / (float)(members.Count * 2));
                var deer = NearestPrey(p.pos, p.Knows(Idea.Hunting) ? 1500 : 600);
                // a day's hunt goes out from the camp and comes back: no chasing a herd for days across the island
                if (deer != null && Vec2.Dist(deer.pos, home) > (p.Knows(Idea.Hunting) ? 1400f : 600f) && !InTown(t)) deer = null;
                // a kill in the last few days is still being eaten (and the rest smoked or dried): no hunting yet
                if (deer != null && world.Day - t.lastKillDay < (meatNeed > 0.8f ? 2 : 4)) deer = null;
                // the law: no mother deer in spring (the hunters let the hinds with fawns go by)
                if (deer != null && deer.species == Species.Deer && world.Season == Season.Spring && HasLaw(t, "spring") && deer.id % 2 == 0 && meatNeed < 0.9f) deer = null;
                if (deer != null)
                {
                    // a full meat store keeps the hunters at home: they go out when the meat runs low, not every day
                    float s = p.Knows(Idea.Hunting) ? 0.14f + meatNeed * 0.56f : 0.15f + p.genes.curiosity * 0.25f;
                    add(s, ActionKind.Hunt, deer.pos, p.Knows(Idea.Hunting) ? "Deer! Quietly, with the spear." : "The deer are fast... but my spear is long.", 90, null, null, Item.None, Idea.Hunting, deer, null, null);
                }
                var shoal = FindNode(p, n => n.kind == NodeKind.FishShoal && n.Has, 1500);
                if (shoal != null)
                    add(p.Knows(Idea.Fishing) ? 0.25f + meatNeed * 0.3f : 0.1f + p.genes.curiosity * 0.2f, ActionKind.Fish, shoal.pos, p.Knows(Idea.Fishing) ? "Fish in the shallows." : "Silver fish move in the water. Could the spear catch one?", 90, shoal, null, Item.None, Idea.Fishing, null, null, null);
            }

            // Planting
            if (p.Knows(Idea.Planting) && (world.Season == Season.Spring) && Owned(Item.WildGrain) >= 3 && FieldCount(t.id) < 2 + members.Count / 4)
                add(0.45f, ActionKind.Plant, world.NearLand(home, 70), "Push the seeds into the earth near home.", 60, null, null, Item.WildGrain, Idea.Planting, null, null, null);

            // Put on clothes from the store.
            if (!p.wearsClothes && t.Stock(Item.HideClothes) > 0 && AtHome(p, 40)) { t.Take(Item.HideClothes); p.wearsClothes = true; p.Think(world.minute, "Wrapped in skins. The wind cannot reach me.", "clothes"); }
        }

        readonly Dictionary<int, int> fieldCount = new Dictionary<int, int>();
        long fieldCountHour = -1;
        /// <summary>How many fields a band has planted (counted once an hour for all bands, not per decision).</summary>
        int FieldCount(int tribe)
        {
            if (world.minute / 60 != fieldCountHour)
            {
                fieldCountHour = world.minute / 60; fieldCount.Clear();
                foreach (var n in world.nodes) if (n.alive && n.kind == NodeKind.Field) fieldCount[n.plantedByTribe] = (fieldCount.TryGetValue(n.plantedByTribe, out var c) ? c : 0) + 1;
            }
            return fieldCount.TryGetValue(tribe, out var r) ? r : 0;
        }

        void CraftBuild(Person p, Tribe t, StructureKind kind, float score, string why, Action<float, ActionKind, Vec2, string, float, ResourceNode, Fire, Item, Idea, Animal, Structure, Person> add)
        {
            var r = Recipes.First(x => x.builds == kind);
            if (!Ideas.CanUse(p, r.idea)) return;
            var missing = MissingFor(p, t, r);
            if (missing == Item.None)
            {
                Vec2 spot = FreeSpot(t, kind == StructureKind.Kiln ? 25 : 40, 6f);
                add(score, ActionKind.Build, spot, why, r.minutes, null, null, Item.None, r.idea, null, null, null);
            }
            else
            {
                var node = FindNode(p, n => n.item == missing && n.Has || n.extra == missing && n.extraAmount > 0 && missing == Item.Stick, 1500);
                if (node != null) add(score * 0.85f, ActionKind.Gather, node.pos, $"{Items.Name(missing)} for the {kind.ToString().ToLower()}.", 40, node, null, missing, default, null, null, null);
            }
        }

        Item MissingFor(Person p, Tribe t, Recipe r)
        {
            // sticks brought home go on the woodpile by the fire; charcoal may be made from it (leaving the fire its share)
            foreach (var (item, n) in r.inputs) if (p.Count(item) + t.Stock(item) + (item == Item.Stick && r.idea == Idea.Charcoal ? Math.Max(0, t.woodpile - 10) : 0) < n) return item;
            foreach (var tool in r.tools)
            {
                if (tool == Item.Granite && (p.Count(Item.Granite) + t.Stock(Item.Granite) > 0 || p.Count(Item.Flint) + t.Stock(Item.Flint) > 1)) continue;
                if (p.Count(tool) + t.Stock(tool) < 1) return tool;
            }
            return Item.None;
        }

        bool TakeInputs(Person p, Tribe t, Recipe r)
        {
            if (MissingFor(p, t, r) != Item.None) return false;
            foreach (var (item, n) in r.inputs)
                for (int i = 0; i < n; i++) if (!p.Remove(item) && !t.Take(item) && item == Item.Stick && r.idea == Idea.Charcoal && t.woodpile > 0) t.woodpile--;
            return true;
        }

        // ================================================================ gathering

        bool GatherTick(Person p)
        {
            var a = p.action;
            var n = a.node;
            if (n == null || !n.alive) { GoHomeAfterWork(p); return false; }
            if (world.minute % 5 != 0) return false;
            Item want = a.item == Item.None ? n.item : a.item;
            bool fromExtra = n.extra == want && n.item != want;
            if (fromExtra)
            {
                if (n.extraAmount <= 0) { GoHomeAfterWork(p); return false; }
                if (want == Item.Log && p.Count(Item.StoneAxe) == 0 && TribeOf(p).Stock(Item.StoneAxe) == 0) { GoHomeAfterWork(p); return false; }
                if (!p.Add(want)) { GoHomeAfterWork(p); return false; }
                n.extraAmount--;
            }
            else
            {
                if (!n.Has)
                {
                    // Move on to the next patch of the same thing nearby.
                    var next = FindNode(p, x => x != n && x.item == want && x.Has, 250);
                    if (next != null && p.CarriedKg < p.CarryLimitKg * 0.7f) { a.node = next; a.target = next.pos; a.arrived = false; a.workMinutes = 40; return false; }
                    GoHomeAfterWork(p); return false;
                }
                int per = want == Item.Stick || want == Item.DryGrass || want == Item.PlantFiber ? 2 : 1;
                for (int i = 0; i < per && n.Has; i++)
                {
                    if (!p.Add(want)) { GoHomeAfterWork(p); return false; }
                    n.amount -= 1;
                }
            }
            int target = want == Item.Stick ? 20 : want == Item.Clay ? 8 : want == Item.DryGrass || want == Item.PlantFiber ? 6 : 4;
            if (p.Count(want) >= target || p.CarriedKg > p.CarryLimitKg * 0.85f) { GoHomeAfterWork(p); return false; }
            return false;
        }

        // ================================================================ crafting

        bool CraftTick(Person p)
        {
            var a = p.action;
            var t = TribeOf(p);
            if (a.workMinutes > 1) { if (world.minute % 20 == 0) p.Log(RecipeFor(a.item)?.doing ?? "working"); return false; }
            var r = Recipes.FirstOrDefault(x => x.output == a.item && x.idea == a.idea && MissingFor(p, t, x) == Item.None) ?? RecipeFor(a.item);
            if (r == null || !TakeInputs(p, t, r)) return true;
            float success = 0.5f + 0.45f * p.Skill(r.idea) + p.genes.intelligence * 0.1f;
            p.skills[r.idea] = Math.Min(1f, p.Skill(r.idea) + 0.04f * p.LearnRate);
            if (!rng.Chance(success))
            {
                p.Think(world.minute, $"Spoiled it. {Fail(r.idea)}", "fail" + r.idea);
                p.Log($"failed at {r.doing}");
                return true;
            }
            for (int i = 0; i < r.outCount; i++)
            {
                if (r.output == Item.HideClothes && !p.wearsClothes) { p.wearsClothes = true; p.Think(world.minute, "Warm skins around me.", "clothes"); continue; }
                if (r.output == Item.Spear && p.Count(Item.Spear) == 0) { p.Add(Item.Spear); continue; }
                t.Put(r.output, 1);
            }
            p.Log($"made {Items.Name(r.output)}");
            if (Items.Get(r.output).tool || r.output == Item.ClayPot || r.output == Item.Copper)
                RecordTool(p, r.output, string.Join(" + ", r.inputs.Select(x => (x.n > 1 ? x.n + " × " : "") + Items.Name(x.item))) + (r.tools.Length > 0 ? " (using " + string.Join(", ", r.tools.Select(Items.Name)) + ")" : ""), r.doing);
            ShowOthers(p, r.idea);
            return true;
        }

        static string Fail(Idea idea) => idea switch
        {
            Idea.Knapping => "The stone broke the wrong way.",
            Idea.Pottery => "The pot cracked in the fire.",
            Idea.Cooking => "Burned black.",
            Idea.Smelting => "Only dark slag.",
            _ => "My hands were clumsy."
        };

        bool BuildTick(Person p)
        {
            var a = p.action;
            var t = TribeOf(p);
            var kind = a.idea == Idea.Kiln ? StructureKind.Kiln : StructureKind.Hut;
            if (a.structure == null)
            {
                var r = Recipes.First(x => x.builds == kind);
                if (!TakeInputs(p, t, r)) return true;
                a.structure = new Structure { id = world.NewId(), kind = kind, pos = p.pos, tribe = t.id, capacity = kind == StructureKind.Hut ? 4 : 0, progress = 0f };
                world.structures.Add(a.structure);
            }
            a.structure.progress += 1f / Recipes.First(x => x.builds == kind).minutes * (0.7f + p.Skill(a.idea));
            if (a.structure.progress >= 1f)
            {
                a.structure.progress = 1f;
                p.skills[a.idea] = Math.Min(1f, p.Skill(a.idea) + 0.05f);
                bool first = !world.structures.Any(s => s != a.structure && s.kind == kind);
                chronicle.Add(world, first ? EventKind.Milestone : EventKind.Info, first ? $"{p.name} built the first {(kind == StructureKind.Hut ? "hut" : "kiln")} ever made." : $"{p.name} built a {(kind == StructureKind.Hut ? "hut" : "kiln")}.", p, a.structure.pos);
                p.Log($"finished building a {kind.ToString().ToLower()}");
                ShowOthers(p, a.idea);
                return true;
            }
            a.workMinutes = 10;
            return false;
        }

        // ================================================================ fire

        bool FetchFireTick(Person p)
        {
            var a = p.action;
            var f = a.fire;
            if (f == null || !f.alive) { p.Think(world.minute, "The fire is gone. Only smoke and black wood.", "firegone"); return true; }
            if (Vec2.Dist(p.pos, f.pos) > 15) { a.arrived = false; a.target = f.pos; return false; }
            if (p.Knows(Idea.FireKeeping))
            {
                p.Add(Item.Torch);
                p.skills[Idea.FireKeeping] = Math.Min(1f, p.Skill(Idea.FireKeeping) + 0.05f);
                p.action = new PersonAction { kind = ActionKind.MakeFire, target = TribeOf(p).home, reason = "Run home with the flame!", workMinutes = 10 };
                p.Think(world.minute, "I hold the fire on a stick. Run home with it!", "torch");
                p.Log("took a burning branch from a wild fire");
                return false;
            }
            if (world.minute % 5 != 0) return false;
            float chance = 0.012f * (0.4f + p.genes.curiosity) * (0.4f + p.genes.intelligence) * (1.2f - p.genes.caution * 0.5f);
            if (rng.Chance(chance))
            {
                p.Story(Idea.FireKeeping, $"{When}: saw fire fall from the sky into a tree");
                Discover(p, Idea.FireKeeping, "The fire does not bite if I hold the cold end of the stick! I can carry it.", "{0} pulled a burning branch from the wildfire and carried the fire away.");
                p.Add(Item.Torch);
                p.action = new PersonAction { kind = ActionKind.MakeFire, target = TribeOf(p).home, reason = "Bring the fire to the cave!", workMinutes = 10 };
                return false;
            }
            if (rng.Chance(0.08f))
            {
                p.injury = Math.Min(1f, p.injury + 0.05f);
                p.Think(world.minute, "It bit me! Hot, red, angry. But it is warm...", "burn");
                p.Story(Idea.FireKeeping, $"{When}: touched the fire and got burned");
                p.Log("got burned by fire");
            }
            else p.Think(world.minute, rng.Pick(new[] { "It dances. It eats the wood. It is warm on my face.", "I am afraid of it. And I want it." }), "watchfire");
            return false;
        }

        bool MakeFireTick(Person p, Tribe t)
        {
            if (t.HasFire) return true;
            if (p.Remove(Item.Torch)) { LightHomeFire(p, t, "carried the flame home"); return true; }
            if (world.minute % 10 != 0) return false;
            bool sparks = p.Knows(Idea.FireBySparks) && Have(p, t, Item.Pyrite) && Have(p, t, Item.Flint);
            bool friction = p.Knows(Idea.FireByFriction) && (p.Count(Item.Stick) + t.Stock(Item.Stick) + t.woodpile >= 2);
            if (!Have(p, t, Item.DryGrass))
            {
                var grass = FindNode(p, n => n.item == Item.DryGrass && n.Has, 800);
                if (grass != null) p.action = new PersonAction { kind = ActionKind.Gather, target = grass.pos, node = grass, item = Item.DryGrass, workMinutes = 20, reason = "Dry grass to catch the spark." };
                return grass == null;
            }
            if (!sparks && !friction) return true;
            Idea how = sparks ? Idea.FireBySparks : Idea.FireByFriction;
            float chance = (sparks ? 0.12f : 0.05f) + p.Skill(how) * (sparks ? 0.5f : 0.35f);
            if (world.raining && t.homeStructure == null) chance *= 0.3f;
            p.skills[how] = Math.Min(1f, p.Skill(how) + 0.01f);
            if (rng.Chance(chance))
            {
                if (!p.Remove(Item.DryGrass)) t.Take(Item.DryGrass);
                LightHomeFire(p, t, sparks ? "struck sparks into dry grass" : "spun a stick until the grass caught");
                ShowOthers(p, how);
                return true;
            }
            p.Log(sparks ? "struck sparks without luck" : "drilled wood without luck");
            return p.action.workMinutes <= 1;
        }

        bool Have(Person p, Tribe t, Item i) => p.Count(i) > 0 || t.Stock(i) > 0;

        void LightHomeFire(Person p, Tribe t, string how)
        {
            Vec2 spot = t.homeStructure != null ? (t.homeStructure.kind == StructureKind.Cave ? world.CaveSpot(0f, 0.12f) : t.homeStructure.pos + new Vec2(0, -3)) : t.home;   // in a rock shelter the hearth is just inside the mouth
            t.fire = world.StartFire(FireKind.Camp, spot, 90, t.id);
            int sticks = p.Count(Item.Stick);
            if (sticks > 0) { p.Remove(Item.Stick, sticks); t.woodpile += sticks; }
            int stored = t.Stock(Item.Stick);
            if (stored > 0) { t.Take(Item.Stick, stored); t.woodpile += stored; }
            p.Log($"{how} and lit our fire");
            bool first = !everLitHomeFire;
            everLitHomeFire = true;
            if (first) chronicle.Add(world, EventKind.Milestone, $"{p.name} {how}. For the first time, people have a fire of their own.", p, spot);
            else if (world.Day - t.fireLostDay > 3) chronicle.Add(world, EventKind.Info, $"{p.name} {how}. {t.name} have fire again.", p, spot);
            t.fireLitMinute = world.minute;
            string fw = Speak(p, "fire", true);
            foreach (var o in alivePeople)
                if (o.alive && o.tribe == t.id && Vec2.Dist(o.pos, spot) < 100)
                    o.Think(world.minute, (fw != null ? $"\"{fw}!\" " : "") + (o == p ? "Our own fire! It must never die. Feed it wood." : $"{p.name} brought fire! Warm light in our home."), "homefire");
        }

        bool everLitHomeFire;

        // ================================================================ experiments

        static readonly List<Experiment> experiments = BuildExperiments();

        static List<Experiment> BuildExperiments()
        {
            bool Near(Simulation s, Person p, float r) => s.world.NearestFire(p.pos, r) != null;
            bool H(Simulation s, Person p, Item i, int n = 1) => p.Count(i) + s.TribeOf(p).Stock(i) >= n && (s.AtHome(p, 60) || p.Count(i) >= n);

            return new List<Experiment>
            {
                new Experiment
                {
                    idea = Idea.Knapping,
                    possible = (s, p) => H(s, p, Item.Flint) && (H(s, p, Item.Granite) || H(s, p, Item.Flint, 2) || H(s, p, Item.Obsidian)),
                    attempt = "I bang the stones together. Crack!",
                    fails = new[] { "Just dust and small pieces.", "My finger hurts. The stone is stubborn." },
                    eureka = "The stone broke and the edge is sharp, sharper than teeth! It cuts.",
                    story = "{0} struck flint with another stone and found a sharp edge.",
                    reward = (s, p) => p.Add(Item.SharpFlake, 2)
                },
                new Experiment
                {
                    idea = Idea.FireBySparks,
                    possible = (s, p) => H(s, p, Item.Pyrite) && H(s, p, Item.Flint) && H(s, p, Item.DryGrass),
                    attempt = "The yellow stone makes tiny stars when I hit it...",
                    fails = new[] { "Little stars, then nothing.", "The stars die in the grass." },
                    eureka = "The stars fell into the dry grass and it smoked... FIRE! From my hands!",
                    story = "{0} struck pyrite with flint over dry grass and made fire from stone.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (!t.HasFire && s.AtHome(p, 60)) s.LightHomeFire(p, t, "struck sparks into dry grass"); }
                },
                new Experiment
                {
                    idea = Idea.FireByFriction,
                    possible = (s, p) => H(s, p, Item.Stick, 2) && H(s, p, Item.DryGrass) && (p.Knows(Idea.FireKeeping) || p.thoughts.Any(t => t.text.Contains("Fire"))),
                    attempt = "Rubbing sticks makes them warm. Warmer... like fire is hiding inside the wood?",
                    fails = new[] { "My hands are raw. Only warm wood.", "A little smoke... then nothing." },
                    eureka = "Smoke! Blow on it... it lives! I called fire out of the wood!",
                    story = "{0} spun a stick against wood until the grass caught: fire made by hand.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (!t.HasFire && s.AtHome(p, 60)) s.LightHomeFire(p, t, "spun a stick until the grass caught"); }
                },
                new Experiment
                {
                    idea = Idea.Hafting,
                    possible = (s, p) => p.Knows(Idea.Knapping) && H(s, p, Item.SharpFlake) && H(s, p, Item.Stick) && (H(s, p, Item.PlantFiber) || H(s, p, Item.Reed)),
                    attempt = "If the sharp stone sat on a long stick...",
                    fails = new[] { "It falls off. The binding is loose.", "The stick split." },
                    eureka = "Tied tight! A sharp tooth on a long arm. I can strike from far away.",
                    story = "{0} tied a stone flake to a stick: the first spear.",
                    reward = (s, p) => p.Add(Item.Spear)
                },
                new Experiment
                {
                    idea = Idea.StoneAxe,
                    possible = (s, p) => p.Knows(Idea.Knapping) && (H(s, p, Item.Flint) || H(s, p, Item.Granite)) && H(s, p, Item.Stick) && H(s, p, Item.PlantFiber),
                    attempt = "A heavy stone on a handle would hit harder...",
                    fails = new[] { "The stone flew off the handle.", "Too heavy, too clumsy." },
                    eureka = "With the handle the stone bites deep into the tree! Big wood for the fire.",
                    story = "{0} hafted a stone head onto a handle: the first axe.",
                    reward = (s, p) => s.TribeOf(p).Put(Item.StoneAxe, 1)
                },
                new Experiment
                {
                    idea = Idea.Cooking,
                    possible = (s, p) => Near(s, p, 8) && (H(s, p, Item.RawMeat) || H(s, p, Item.Fish) || H(s, p, Item.Shellfish)),
                    attempt = "The meat fell near the fire. It smells... different. Good?",
                    fails = new[] { "Burned to black.", "Still raw inside." },
                    eureka = "Meat from the fire is soft and sweet. My belly does not hurt after!",
                    story = "{0} held meat over the fire and discovered cooking.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (p.Remove(Item.RawMeat) || t.Take(Item.RawMeat)) t.Put(Item.CookedMeat, 1); }
                },
                new Experiment
                {
                    idea = Idea.Clothing,
                    possible = (s, p) => p.Knows(Idea.Knapping) && H(s, p, Item.Hide) && H(s, p, Item.SharpFlake) && H(s, p, Item.PlantFiber) && (s.world.Season == Season.Autumn || s.world.Season == Season.Winter || p.bodyHeat > 0.2f),
                    attempt = "The deer is warm in its skin. Could I be?",
                    fails = new[] { "The skin slips off my shoulders.", "Too stiff, it will not wrap." },
                    eureka = "Cut and tied around me... the wind cannot reach me. Warm as a deer!",
                    story = "{0} cut and tied a hide around their body: the first clothes.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (p.Remove(Item.Hide) || t.Take(Item.Hide)) p.wearsClothes = true; }
                },
                new Experiment
                {
                    idea = Idea.Shelter,
                    possible = (s, p) => H(s, p, Item.Stick, 6) && H(s, p, Item.PlantFiber) && p.AgeYears >= 8,
                    attempt = "Branches leaning on each other... like a tiny cave?",
                    fails = new[] { "It fell down.", "The wind knocked it over." },
                    eureka = "The branches stand! Rain cannot get inside. A cave we can build anywhere!",
                    story = "{0} leaned branches together and tied them: the idea of a hut.",
                    reward = (s, p) => { }
                },
                new Experiment
                {
                    idea = Idea.Medicine,
                    possible = (s, p) => H(s, p, Item.WillowBark) && (p.sickness > 0.1f || p.injury > 0.1f),
                    attempt = "The bark is bitter. I chew it anyway...",
                    fails = new[] { "Bitter. Nothing changes." },
                    eureka = "After the bitter bark, the pain grows small. The willow helps!",
                    story = "{0} chewed willow bark while sick and felt the pain ease: the first medicine.",
                    reward = (s, p) => { p.sickness = Math.Max(0, p.sickness - 0.3f); p.injury = Math.Max(0, p.injury - 0.1f); }
                },
                new Experiment
                {
                    idea = Idea.FiredClay,
                    possible = (s, p) => Near(s, p, 8) && H(s, p, Item.Clay) && s.TribeOf(p).HasFire,
                    attempt = "Soft mud near the fire...",
                    fails = new[] { "It only dried and crumbled." },
                    eureka = "The clay from the fire is hard as stone! Soft became hard!",
                    story = "{0} noticed clay left in the fire turned hard as stone.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (p.Remove(Item.Clay) || t.Take(Item.Clay)) t.Put(Item.FiredClay, 1); }
                },
                new Experiment
                {
                    idea = Idea.Pottery,
                    possible = (s, p) => p.Knows(Idea.FiredClay) && Near(s, p, 8) && H(s, p, Item.Clay, 2),
                    attempt = "If I shape the clay like cupped hands before the fire takes it...",
                    fails = new[] { "It cracked in the heat.", "The walls fell in." },
                    eureka = "A hard bowl! It holds water and does not leak!",
                    story = "{0} shaped clay into a bowl and fired it: the first pot.",
                    reward = (s, p) => s.TribeOf(p).Put(Item.ClayPot, 1)
                },
                new Experiment
                {
                    idea = Idea.Kiln,
                    possible = (s, p) => p.Knows(Idea.Pottery) && Near(s, p, 8) && H(s, p, Item.Clay, 4),
                    attempt = "The fire is hotter where the stones close around it...",
                    fails = new[] { "The walls collapsed.", "The fire choked and died." },
                    eureka = "Closed in clay, the fire roars white-hot! Much hotter than an open fire.",
                    story = "{0} closed a fire inside clay walls and made it burn far hotter.",
                    reward = (s, p) => { }
                },
                new Experiment
                {
                    idea = Idea.Charcoal,
                    possible = (s, p) => p.Knows(Idea.Kiln) && s.world.NearestStructure(p.pos, StructureKind.Kiln, 80) is Structure k && k.Complete && (H(s, p, Item.Stick, 4) || s.TribeOf(p).woodpile >= 14),     // (sticks brought home go on the woodpile)
                    attempt = "Wood in the kiln with little air...",
                    fails = new[] { "All burned to ash." },
                    eureka = "Black light wood that burns without smoke and very hot!",
                    story = "{0} smothered wood in the kiln and found charcoal.",
                    reward = (s, p) => s.TribeOf(p).Put(Item.Charcoal, 2)
                },
                new Experiment
                {
                    idea = Idea.Smelting,
                    possible = (s, p) => p.Knows(Idea.Charcoal) && s.world.NearestStructure(p.pos, StructureKind.Kiln, 40) is Structure k && k.Complete && H(s, p, Item.CopperOre) && H(s, p, Item.Charcoal),
                    attempt = "The green-streaked rock... what does the hottest fire do to it?",
                    fails = new[] { "Only black slag.", "The rock cracked, nothing more." },
                    eureka = "The rock bled shining drops! They cool into a new kind of stone that bends!",
                    story = "{0} heated green-streaked rock in the kiln and saw copper flow. Metal has come into the world.",
                    reward = (s, p) => s.TribeOf(p).Put(Item.Copper, 1)
                },
                new Experiment
                {
                    idea = Idea.Metalwork,
                    possible = (s, p) => p.Knows(Idea.Smelting) && H(s, p, Item.Copper),
                    attempt = "The shining stone bends when I hit it. It does not break like flint...",
                    fails = new[] { "Bent and lumpy." },
                    eureka = "Beaten thin, the edge is sharp and does not shatter. A metal blade!",
                    story = "{0} hammered copper into a knife.",
                    reward = (s, p) => { var t = s.TribeOf(p); if (p.Remove(Item.Copper) || t.Take(Item.Copper)) t.Put(Item.CopperKnife, 1); }
                },
                new Experiment
                {
                    idea = Idea.Planting,
                    possible = (s, p) => s.world.volunteers.Any(n => n.alive && Vec2.Dist(n.pos, s.TribeOf(p).home) < 120) && (H(s, p, Item.WildGrain) || H(s, p, Item.BlueBerries)),
                    attempt = "A food plant grows where we threw the seeds... is that a reason?",
                    fails = new[] { "Plants come from nowhere. Strange." },
                    eureka = "Seeds in the earth become plants! We can make food grow next to home!",
                    story = "{0} understood that seeds pushed into the earth grow into food.",
                    reward = (s, p) => { }
                },
                new Experiment
                {
                    idea = Idea.Baking,
                    possible = (s, p) => p.Knows(Idea.Planting) && Near(s, p, 8) && H(s, p, Item.WildGrain, 2),
                    attempt = "Crushed grain and water on the hot stone...",
                    fails = new[] { "A burned paste." },
                    eureka = "A flat cake of grain! It keeps for days and fills the belly.",
                    story = "{0} baked crushed grain on a hot stone: the first bread.",
                    reward = (s, p) => s.TribeOf(p).Put(Item.Bread, 1)
                },
            };
        }

        bool ExperimentTick(Person p)
        {
            var a = p.action;
            if (a.workMinutes > 1 && world.minute % 15 != 0) return false;
            var options = experiments.Where(e => !p.Knows(e.idea) && e.possible(this, p)).ToList();
            // Thinking instead of handling things
            if (a.workMinutes <= 1 && p.AgeYears >= 12 && (options.Count == 0 || rng.Chance(0.35f)) && TryInsight(p)) return true;
            if (options.Count == 0)
            {
                // Nothing to try with: go collect curious things instead.
                if (a.workMinutes > 1 && rng.Chance(0.5f))
                {
                    var interesting = new[] { Item.Flint, Item.Pyrite, Item.Clay, Item.DryGrass, Item.PlantFiber, Item.Stick, Item.WillowBark, Item.Obsidian, Item.CopperOre, Item.Granite };
                    var node = FindNode(p, n => n.Has && interesting.Contains(n.item) && p.Count(n.item) < 2 && TribeOf(p).Stock(n.item) < 6, 700);
                    if (node != null)
                    {
                        p.action = new PersonAction { kind = ActionKind.Gather, target = node.pos, node = node, item = node.item, workMinutes = 15, reason = $"I want to hold the {Items.Name(node.item)}. What can it do?" };
                        p.Think(world.minute, p.action.reason, "curious" + node.item);
                        return false;
                    }
                }
                if (a.workMinutes <= 1) return true;
                if (world.minute % 30 == 0) p.Think(world.minute, rng.Pick(new[] { "I throw stones at a tree. One, two, three.", "I draw lines in the dirt with a stick.", "Clouds look like animals.", "Why does the sun go away every day?" }), "play");
                return false;
            }
            var e = a.node == null && p.action.idea == default ? options[rng.Range(0, options.Count)] : options[rng.Range(0, options.Count)];
            if (world.minute % 15 == 0) p.Think(world.minute, e.attempt, "try" + e.idea);
            if (a.workMinutes > 1) return false;

            var def = Ideas.Get(e.idea);
            float boost = 1f;
            foreach (var o in alivePeople) if (o.alive && o != p && o.action.kind == ActionKind.Experiment && Vec2.SqrDist(o.pos, p.pos) < 100) boost += 0.25f;
            float ease = 1f - def.difficulty;
            // the metal ages hang on a few hands-on firsts (charcoal, smelting): rare, but not so rare that a people never gets there
            float eraFactor = def.era == 0 ? 1f : def.era == 1 ? 0.12f : 0.09f;
            float chance = 0.006f * this.options.discovery * eraFactor * ease * ease * (0.3f + p.genes.intelligence * 1.2f) * (0.5f + p.genes.curiosity) * boost;
            if (p.AgeYears < 12) chance *= 0.6f;
            if (rng.Chance(chance))
            {
                p.Story(e.idea, $"{When}: {e.attempt}");
                Discover(p, e.idea, e.eureka, e.story);
                e.reward(this, p);
                var made = ToolFromIdea(e.idea);
                if (made != Item.None) RecordTool(p, made, MaterialsForIdea(e.idea), "found by accident while experimenting");
            }
            else
            {
                string fail = rng.Pick(e.fails);
                p.Story(e.idea, $"{When}: tried — {fail}");
                if (chronicledFirsts.Add("try" + e.idea))
                    chronicle.Add(world, EventKind.Info, $"{p.name} tried something nobody had tried before ({def.name.ToLower()}). {fail}", p);
                p.Think(world.minute, rng.Pick(e.fails), "fail" + e.idea);
                p.anger = Math.Min(1f, p.anger + 0.04f * (1.2f - p.genes.caution));     // frustration
                if (p.anger > 0.3f && rng.Chance(0.3f)) p.React("anger");
                p.Log($"tried something new but it did not work ({def.name.ToLower()})");
            }
            return true;
        }

        static Item ToolFromIdea(Idea i) => i switch
        {
            Idea.Knapping => Item.SharpFlake, Idea.Hafting => Item.Spear, Idea.StoneAxe => Item.StoneAxe, Idea.Clothing => Item.HideClothes,
            Idea.Pottery => Item.ClayPot, Idea.Metalwork => Item.CopperKnife, Idea.Smelting => Item.Copper, _ => Item.None
        };

        static string MaterialsForIdea(Idea i) => i switch
        {
            Idea.Knapping => "flint struck with a hammer stone",
            Idea.Hafting => "sharp flint flake + straight stick + plant fiber",
            Idea.StoneAxe => "flint head + stick handle + plant fiber",
            Idea.Clothing => "deer hide cut with a flake, tied with fiber",
            Idea.Pottery => "wet clay shaped by hand, fired",
            Idea.Metalwork => "copper hammered on stone",
            Idea.Smelting => "green-streaked rock + charcoal in a kiln",
            _ => ""
        };

        void TryInsightPlanting(Person p, ResourceNode n)
        {
            p.Think(world.minute, $"New {Items.Name(n.item)} growing by our home... where we dropped the seeds?", "volunteer");
        }

        public void Discover(Person p, Idea idea, string eureka, string story)
        {
            bool firstEver = everDiscovered.Add(idea);
            if (firstEver) firstYear[idea] = world.Year;
            bool tribeKnew = people.Any(o => o.alive && o != p && o.tribe == p.tribe && o.Knows(idea));
            Learn(p, idea, 0.2f, "discovered");
            p.discoveries++;
            p.Think(world.minute, eureka, "eureka" + idea);
            Rejoice(p, 0.6f);
            string text = string.Format(story, p.name);
            if (firstEver) chronicle.Add(world, EventKind.Discovery, $"{text} ({Ideas.Name(idea)} discovered)", p);
            if (firstEver) { NoteGreat(p, idea); SkyWatchFor(p, idea); }
            else if (!tribeKnew) chronicle.Add(world, EventKind.Discovery, $"{text} ({Ideas.Name(idea)} rediscovered)", p);
            if ((firstEver || !tribeKnew) && TribeOf(p) != null && TribeOf(p).townsfolk < 50f) StartShowing(p, idea, firstEver);
            ShowOthers(p, idea);
        }

        /// <summary>People nearby who watch someone do a thing may pick it up.</summary>
        void ShowOthers(Person doer, Idea idea)
        {
            foreach (var o in alivePeople)
            {
                if (!o.alive || o == doer || o.Knows(idea) || o.AgeYears < 4 || IsAsleep(o)) continue;
                if (Vec2.SqrDist(o.pos, doer.pos) > 25 * 25) continue;
                if (rng.Chance(0.3f * o.LearnRate * (0.5f + o.genes.sociability)))
                {
                    o.Story(idea, $"{When}: watched {doer.name} do it");
                    Learn(o, idea, 0.08f, $"watching {doer.name}");
                    o.Think(world.minute, $"I watched {doer.name}. I think I can do it too.", "watched" + idea);
                }
            }
        }

        void WatchAndLearn(Person p, Person other)
        {
            if (other.skills.Count == 0) return;
            var idea = other.skills.Keys.ElementAt(rng.Range(0, other.skills.Count));
            if (!p.Knows(idea) && rng.Chance(0.02f * p.LearnRate)) Learn(p, idea, 0.05f, $"talking with {other.name}");
        }

        // What a band's members carry between them, counted once a minute per band and item (big bands asked this
        // dozens of times per decision, each time adding up every member).
        readonly Dictionary<long, int> carryCache = new Dictionary<long, int>();
        long carryMinute = -1;
        int MembersCarry(int tribe, List<Person> members, Item i)
        {
            if (carryMinute != world.minute) { carryMinute = world.minute; carryCache.Clear(); }
            long key = ((long)tribe << 32) | (uint)(int)i;
            if (carryCache.TryGetValue(key, out var c)) return c;
            c = 0; foreach (var o in members) c += o.Count(i);
            carryCache[key] = c;
            return c;
        }

        // ================================================================ cooking, planting

        bool CookTick(Person p) => CraftTick(p);

        bool PlantTick(Person p)
        {
            var t = TribeOf(p);
            if (p.action.workMinutes > 1) return false;
            int have = p.Count(Item.WildGrain) + t.Stock(Item.WildGrain);
            if (have < 3) return true;
            for (int i = 0; i < 3; i++) if (!p.Remove(Item.WildGrain)) t.Take(Item.WildGrain);
            var field = world.AddNode(NodeKind.Field, Item.WildGrain, p.pos, 30, 0);
            field.amount = 0; field.plantedByTribe = t.id;
            // the ground is cleared first: bushes grubbed up, small trees cut, the wood taken home
            foreach (var n in world.NodesNear(p.pos, 7.5f).ToList())
                if (n.kind == NodeKind.Tree || n.kind == NodeKind.HazelBush || n.kind == NodeKind.BerryBush || n.kind == NodeKind.PoisonBerryBush || n.kind == NodeKind.GrassPatch || n.kind == NodeKind.FiberPlants)
                { n.alive = false; if (n.kind == NodeKind.Tree) t.Put(Item.Stick, 4); }
            foreach (var o in alivePeople) if (o.alive && o.tribe == t.id) o.knownNodes.Add(field.id);
            p.skills[Idea.Planting] = Math.Min(1f, p.Skill(Idea.Planting) + 0.05f);
            bool first = world.nodes.Count(n => n.kind == NodeKind.Field) == 1;
            chronicle.Add(world, first ? EventKind.Milestone : EventKind.Info, first ? $"{p.name} sowed the first field." : $"{p.name} sowed a field.", p, p.pos);
            p.Log("planted a field");
            return true;
        }

        /// <summary>Seeds from food eaten at home sometimes sprout by themselves.</summary>
        void MaybeVolunteerPlant(Person p, Item food)
        {
            if (!(food == Item.WildGrain || food == Item.BlueBerries || food == Item.Apples)) return;
            if (!rng.Chance(0.015f)) return;
            var t = TribeOf(p);
            if (world.volunteers.Count(n => n.alive && Vec2.Dist(n.pos, t.home) < 150) > 3) return;
            var kind = food == Item.WildGrain ? NodeKind.GrainPatch : NodeKind.BerryBush;
            var item = food == Item.WildGrain ? Item.WildGrain : Item.BlueBerries;
            var n2 = world.AddNode(kind, item, world.NearLand(t.home, 60), 15, 0);
            n2.amount = 0; n2.plantedByTribe = -2;
            world.volunteers.Add(n2);
        }

        // ================================================================ hunting & fishing

        readonly int[] wildCount = new int[16];
        long wildCountMinute = -1;

        Animal NearestPrey(Vec2 p, float range)
        {
            // Rare animals are wary and hard to find: a species with only a few left is left alone, so it can recover.
            if (wildCountMinute != world.minute / 60)
            {
                wildCountMinute = world.minute / 60;
                Array.Clear(wildCount, 0, wildCount.Length);
                foreach (var a in world.animals) if (a.alive && a.ownerTribe < 0) wildCount[(int)a.species]++;
            }
            Animal best = null; float bd = range * range;
            foreach (var a in world.animals)
            {
                if (!a.alive || a.ownerTribe >= 0) continue;
                if (wildCount[(int)a.species] < (a.species == Species.Deer ? 25 : 9)) continue;
                if (a.species != Species.Deer && a.species != Species.Alpaca && a.species != Species.Horse && a.species != Species.Aurochs && a.species != Species.Goat && a.species != Species.Boar) continue;
                float d = Vec2.SqrDist(a.pos, p);
                if (a.species == Species.Aurochs) d *= 6f;        // hunters prefer smaller, safer prey when there is a choice
                if (a.species == Species.Boar) d *= 3f;
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        Animal NearestAnimal(Vec2 p, Species s, float range)
        {
            Animal best = null; float bd = range * range;
            foreach (var a in world.animals)
            {
                if (!a.alive || a.species != s) continue;
                float d = Vec2.SqrDist(a.pos, p);
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        bool HuntTick(Person p)
        {
            var a = p.action;
            var deer = a.animal;
            if (deer == null || !deer.alive)
            {
                deer = NearestPrey(p.pos, 300);
                if (deer == null) return true;
                a.animal = deer; a.arrived = false; a.target = deer.pos;
                return false;
            }
            if (Vec2.Dist(p.pos, deer.pos) > 30) { a.arrived = false; a.target = deer.pos; return false; }
            if (world.minute % 10 != 0) return false;
            if (p.Count(Item.Spear) == 0 && !TribeOf(p).Take(Item.Spear)) return true;
            if (p.Count(Item.Spear) == 0) p.Add(Item.Spear);

            int hunters = Members(p.tribe).Count(o => o.alive && o != p && o.action.kind == ActionKind.Hunt && Vec2.SqrDist(o.pos, p.pos) < 80 * 80);
            float chance = (0.04f + 0.12f * p.Skill(Idea.Hunting) + 0.06f * p.genes.strength) * (1f + hunters * 0.6f) * HuntBonus(p) * (deer.species == Species.Aurochs ? 0.5f : 1f);
            if (deer.species == Species.Boar && rng.Chance(TribeHas(p, Idea.Bow) ? 0.002f : 0.005f)) { p.injury = Math.Min(1f, p.injury + 0.3f); p.Think(world.minute, "The boar turned and ran at me. Its tusks!", "tusked"); chronicle.Add(world, EventKind.Danger, $"{p.name} was gashed by a wild boar.", p); }
            if (deer.species == Species.Goat && rng.Chance(0.5f)) chance *= 0.6f;      // goats leap away up the rocks
            if (deer.species == Species.Aurochs && rng.Chance(TribeHas(p, Idea.Bow) ? 0.0015f : 0.004f)) { p.injury = Math.Min(1f, p.injury + 0.4f); p.Think(world.minute, "The great bull turned on me! Its horns...", "gored"); chronicle.Add(world, EventKind.Danger, $"{p.name} was gored by an aurochs.", p); }
            if (rng.Chance(chance))
            {
                deer.alive = false; HuntKills[(int)deer.species]++; TribeOf(p).lastKillDay = world.Day;
                float meat = deer.species == Species.Aurochs ? 60 : deer.species == Species.Horse ? 45 : deer.species == Species.Boar ? 30 : deer.species == Species.Goat ? 14 : deer.species == Species.Alpaca ? 18 : 22;
                var carcass = world.AddNode(NodeKind.Carcass, Item.RawMeat, deer.pos, meat, 0, Item.Hide, 1);
                carcass.expiresDay = world.Day + 4;
                foreach (var o in alivePeople) if (o.alive && o.tribe == p.tribe) o.knownNodes.Add(carcass.id);
                if (!p.Knows(Idea.Hunting))
                    Discover(p, Idea.Hunting, "The spear flew and the deer fell! Meat for everyone!", "{0} brought down a deer with a spear: the first hunt.");
                else
                {
                    p.skills[Idea.Hunting] = Math.Min(1f, p.Skill(Idea.Hunting) + 0.05f);
                    string dw = Speak(p, "deer", true);
                    p.Think(world.minute, (dw != null ? $"\"{dw}!\" " : "") + "The deer is down. Call the others to carry the meat.", "kill");
                }
                p.Log("killed a deer");
                p.kills++;
                if (deer.species == Species.Aurochs || deer.species == Species.Boar) { p.bigKills++; BigKill(p, deer.species); }
                ShowOthers(p, Idea.Hunting);
                p.action = new PersonAction { kind = ActionKind.Forage, target = carcass.pos, node = carcass, workMinutes = 120 };
                return false;
            }
            if (rng.Chance(0.25f))
            {
                // The herd bolts.
                foreach (var d in world.animals) if (d.alive && d.herd == deer.herd) { Vec2 away = (d.pos - p.pos).Normalized; d.target = d.pos + away * 200; d.fleeUntil = (int)world.minute + 20; }
                p.Think(world.minute, "They smelled me and ran. Too fast!", "deerfled");
                if (p.Count(Item.Spear) > 0 && rng.Chance(0.05f)) { p.Remove(Item.Spear); p.Think(world.minute, "My spear broke on a rock.", "spearbroke"); return true; }
            }
            return false;
        }

        bool FishTick(Person p)
        {
            var a = p.action;
            var n = a.node;
            if (n == null || !n.Has) return true;
            if (world.minute % 15 != 0) return false;
            bool nets = TribeHas(p, Idea.Nets);
            if (!nets && p.Count(Item.Spear) == 0 && !TribeOf(p).Take(Item.Spear)) return true;
            if (!nets && p.Count(Item.Spear) == 0) p.Add(Item.Spear);
            float chance = (0.08f + 0.35f * p.Skill(Idea.Fishing) + p.genes.intelligence * 0.05f) * (nets ? 2.2f : 1f);
            if (rng.Chance(chance))
            {
                n.amount -= 1;
                if (!p.Add(Item.Fish)) { GoHomeAfterWork(p); return false; }
                if (!p.Knows(Idea.Fishing)) Discover(p, Idea.Fishing, "Stand still... strike! A fish on my spear!", "{0} speared a fish in the shallows.");
                else p.skills[Idea.Fishing] = Math.Min(1f, p.Skill(Idea.Fishing) + 0.03f);
                ShowOthers(p, Idea.Fishing);
                if (p.Count(Item.Fish) >= 4) { GoHomeAfterWork(p); return false; }
            }
            return false;
        }
    }
}
