using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>How people perceive, decide and act. Utility AI: every option gets a score, the best wins.</summary>
    public partial class Simulation
    {
        const float SightRange = 55f;

        // ================================================================ perception

        void Perceive(Person p)
        {
            if (IsAsleep(p) || (world.minute + p.id) % 10 != 0) return;
            // Water glints from far away.
            foreach (var n in world.NodesNear(p.pos, 260f))
                if (n.IsWater && Vec2.SqrDist(n.pos, p.pos) > SightRange * SightRange) p.knownNodes.Add(n.id);
            foreach (var n in world.NodesNear(p.pos, SightRange))
            {
                if (p.knownNodes.Add(n.id))
                {
                    if (n.kind == NodeKind.Pond && !p.knownNodes.Any(id => id != n.id && IsKnownFresh(id)))
                    {
                        string w = Speak(p, "fresh water", true);
                        p.Think(world.minute, (w != null ? $"\"{w}!\" " : "") + "Water! Clear water that does not taste of the sea.", "pond");
                    }
                    // Volunteer plants near home are a clue that seeds grow.
                    if (n.plantedByTribe == -2 && !p.Knows(Idea.Planting) && Vec2.Dist(n.pos, TribeOf(p).home) < 120)
                        TryInsightPlanting(p, n);
                }
                // Curious hands pick up odd stones and soft clay.
                if (p.CanWork && n.Has && p.action.kind != ActionKind.Flee && rng.Chance(p.genes.curiosity * 0.06f))
                {
                    if (n.item == Item.Flint || n.item == Item.Pyrite || n.item == Item.Obsidian || n.item == Item.Clay || n.item == Item.CopperOre || n.item == Item.WillowBark)
                        if (p.Count(n.item) < 2 && p.Add(n.item)) { n.amount -= 1; p.Log($"picked up {Items.Name(n.item)}"); }
                }
            }
            // Wild fires are seen from afar.
            foreach (var f in world.fires)
                if (f.alive && f.kind == FireKind.Wild && Vec2.Dist(f.pos, p.pos) < 700)
                    p.Log("saw a fire burning in the wild");
            // Wolves
            foreach (var a in world.animals)
                if (a.alive && a.species == Species.Wolf && Vec2.SqrDist(a.pos, p.pos) < 40 * 40)
                {
                    p.fear = Math.Max(p.fear, 0.35f + p.genes.caution * 0.4f);
                    string w = Speak(p, "wolf", true);
                    p.Think(world.minute, w != null ? $"\"{w}! {w}!\" Grey hunters with yellow eyes. They watch me." : "Grey hunters with yellow eyes. They watch me.", "wolf");
                }
        }

        bool IsKnownFresh(int nodeId)
        {
            var n = NodeById(nodeId);
            return n != null && n.item == Item.FreshWater;
        }

        // ================================================================ deciding

        void RunBrain(Person p)
        {
            bool done = ExecuteAction(p);
            if (done) { p.action = new PersonAction { kind = ActionKind.Idle }; Decide(p); }
            else if (world.minute >= p.nextDecision)
            {
                // a sound sleeper with nothing pressing keeps sleeping: no need to weigh every choice of the day
                if (p.action.kind == ActionKind.Sleep && p.action.arrived && world.IsNight && p.thirst < 0.4f && p.hunger < 0.5f && p.fear < 0.3f && p.bodyHeat < 0.15f && p.cold < 0.2f && p.pain < 0.3f && p.sickness < 0.2f && world.flood < 0.15f)
                    p.nextDecision = (int)world.minute + 30;
                else Decide(p);
            }
        }

        struct Option { public float score; public PersonAction act; }
        readonly List<Option> optionBuffer = new List<Option>(64);

        void Decide(Person p)
        {
            bool busy = p.action.kind != ActionKind.Idle && p.action.kind != ActionKind.Sleep;
            p.nextDecision = (int)world.minute + (busy ? 30 : 15) + rng.Range(0, 10);
            var opts = optionBuffer; opts.Clear();
            var tribe = TribeOf(p);
            bool night = world.IsNight;
            bool dark = world.IsDark;
            float distHome = Vec2.Dist(p.pos, tribe.home);
            bool kid = p.AgeYears < 10;
            bool canWork = p.CanWork;

            void Add(float s, ActionKind k, Vec2 target, string reason, float work = 0, ResourceNode node = null, Fire fire = null, Item item = Item.None, Idea idea = default, Animal animal = null, Structure st = null, Person other = null)
            {
                if (s <= 0) return;
                if (k != ActionKind.Flee && world.flood > 0.15f && world.FloodDepthAt(target) > 0.3f) return;   // nobody walks into the flood
                target = OffFire(p, target);
                opts.Add(new Option { score = s + rng.Value() * 0.05f, act = new PersonAction { kind = k, target = target, reason = reason, workMinutes = work, node = node, fire = fire, item = item, idea = idea, animal = animal, structure = st, other = other } });
            }

            // ---- danger
            if (p.fear > 0.5f)
                Add(2f + p.fear, ActionKind.Flee, tribe.home, "Danger! Back to the others.");

            // ---- flood: the river is over its banks, get to high ground
            if (world.flood > 0.15f && world.FloodDepthAt(p.pos) > 0.05f)
                Add(3.2f, ActionKind.Flee, HighGround(p), "The river is rising! Up, up to high ground!");

            // ---- pain: a hurt body wants rest
            if (p.pain > 0.4f)
                Add(0.6f + p.pain * 1.4f, ActionKind.WarmUp, SleepSpot(p), p.burn > 0.3f ? "The burn throbs. Lie still, let it heal." : "It hurts too much. I rest.", 40);
            // ---- grief: sit by the grave or alone for a while
            if (p.grief > 0.5f && rng.Chance(0.3f))
                Add(0.5f + p.grief * 0.6f, ActionKind.Idle, p.pos + rng.InCircle(6), "My heart is heavy. I sit and remember.", 30);

            // ---- too hot: into the shade of trees or the shelter, or cool off in the water
            if (p.heat > 0.4f)
            {
                var shadeTree = FindNode(p, n => n.kind == NodeKind.Tree, 250);
                Vec2 cool = shadeTree != null ? shadeTree.pos + rng.InCircle(3) : SleepSpot(p);
                Add(0.5f + p.heat * 1.2f, ActionKind.WarmUp, cool, "Too hot. Into the shade until the sun goes lower.", 40);
            }

            // ---- body
            bool town = InTown(tribe);
            if (p.thirst > 0.3f && town)
                Add(p.thirst * 1.6f, ActionKind.Drink, p.pos, "A glass of water from the tap.", 3, item: Item.FreshWater);
            else if (p.thirst > 0.45f && (world.wet > 0.45f || world.raining || world.snow > 0.3f) && !p.onBoat && world.IsWalkable(p.pos))
                // rain pools in hollows and on leaves, and snow melts in the mouth: no need to walk to the stream
                Add(p.thirst * 1.6f + 0.2f + (p.thirst > 0.7f ? (p.thirst - 0.7f) * 5f : 0f), ActionKind.Drink, p.pos, world.snow > 0.3f ? "Snow in my hands... melt it in the mouth." : "Rain water in the hollow. Drink.", 4, item: Item.FreshWater);
            else if (p.thirst > 0.3f)
            {
                var water = FindWater(p);
                // past a point thirst beats everything, even the cold: three days without water kills
                float urgent = p.thirst > 0.7f ? (p.thirst - 0.7f) * 5f : 0f;
                if (water != null) Add(p.thirst * 1.6f + urgent, ActionKind.Drink, water.pos, p.thirst > 0.7f ? "My mouth is dry as sand." : "Thirsty.", 20, water);
                else Add(p.thirst * 1.7f + urgent, ActionKind.Explore, DownhillTarget(p), "Thirsty. Water runs down... go down.");
            }

            if (p.hunger > 0.3f)
            {
                float starving = p.hunger > 0.8f ? (p.hunger - 0.8f) * 4f : 0f;
                Item carried = BestCarriedFood(p);
                if (carried != Item.None) Add(p.hunger * 1.5f + starving, ActionKind.Eat, p.pos, "Hungry. I have food.", 5, item: carried);
                else if (distHome < 400 && BestStoreFood(p, tribe) != Item.None && p.hunger > 0.45f)
                    Add(p.hunger * 1.45f + starving, ActionKind.Eat, tribe.home, distHome < 60 && (world.HourOfDay is >= 7f and < 9f or >= 12f and < 14f or >= 18.5f and < 21f) ? MealOf(tribe.era, p.id + world.Day) : "Hungry. There is food at home.", 5);
                else if (town)
                    Add(p.hunger * 1.4f, ActionKind.Eat, tribe.home, "Hungry. Home to eat.", 5);
                else if (canWork && (!night || p.hunger > 0.85f))
                {
                    var food = FindFoodNode(p, kid ? 300f : 2500f);
                    if (food != null) Add(p.hunger * 1.3f + 0.1f + starving, ActionKind.Forage, food.pos, ForageThought(p, food), 20, food);
                    else Add(p.hunger * 1.2f, ActionKind.Explore, ExploreTarget(p, kid ? 250 : 900), "Belly empty. I must look further for food.");
                }
            }

            if (night && p.fatigue > 0.25f || p.fatigue > 0.85f)
            {
                Vec2 bed = SleepSpot(p);
                Add((night ? 1.1f : 0.6f) + p.fatigue, ActionKind.Sleep, bed, night ? "Dark. Sleep near the others." : "My eyes are heavy.", 0);
            }

            if (p.bodyHeat > 0.25f)
            {
                var fire = world.NearestFire(p.pos, 300);
                Vec2 warm = fire != null ? fire.pos + rng.InCircle(4) : SleepSpot(p);
                Add(p.bodyHeat * 1.8f, ActionKind.WarmUp, warm, fire != null ? "Cold. The fire bites the cold away." : "Cold... so cold. Into the cave, close to the others.", 30);
            }

            if (p.sickness > 0.25f)
            {
                if (p.Knows(Idea.Medicine) && (p.Count(Item.WillowBark) > 0 || tribe.Stock(Item.WillowBark) > 0))
                    Add(1.2f, ActionKind.Heal, tribe.home, "Sick. Chew the bitter bark.", 10);
                else if (p.contagious && p.AgeYears >= 8f && TribeHas(p.tribe, Idea.Medicine) && tribe.townsfolk < 50f && world.TemperatureAt(tribe.home) > 8f)
                    Add(p.sickness * 1.0f, ActionKind.Sleep, SickHut(tribe) + rng.InCircle(1.2f), "I lie down in the fever shelter, away from the little ones, so they don't catch it.");      // the healers keep the sick apart
                else
                    Add(p.sickness * 0.9f, ActionKind.Sleep, SleepSpot(p), "Belly hurts. Lie down.");
            }

            // ---- a healer tends the sick: bark for the fever, sitting with them, cleaning wounds
            if (p.IsAdult && p.Knows(Idea.Medicine) && p.sickness < 0.2f && p.thirst < 0.45f && p.hunger < 0.55f && (p.Count(Item.WillowBark) > 0 || tribe.Stock(Item.WillowBark) > 0))
            {
                Person worst = null; float need = 0.3f;
                foreach (var o in Members(p.tribe))
                    if (o != p && o.alive && Math.Max(o.sickness, o.injury * 0.8f) > need && Vec2.SqrDist(o.pos, p.pos) < 300f * 300f) { need = Math.Max(o.sickness, o.injury * 0.8f); worst = o; }
                if (worst != null)
                    Add(0.45f + need * 0.7f + p.Skill(Idea.Medicine) * 0.3f, ActionKind.Heal, worst.pos + rng.InCircle(1.2f), $"{worst.name} is burning with fever. I bring the bitter bark.", 25, other: worst);
            }

            // ---- a parent sits with a small child sick with fever: holding it, cooling it with water, getting it to drink
            if (p.IsAdult && p.sickness < 0.3f && p.thirst < 0.7f && p.hunger < 0.75f)
            {
                foreach (var c in Members(p.tribe))
                {
                    if (!c.alive || c.AgeYears >= 5f || c.sickness < 0.3f || (c.motherId != p.id && c.fatherId != p.id)) continue;
                    if (Vec2.SqrDist(c.pos, p.pos) > 500f * 500f) continue;
                    Add(0.85f + c.sickness * 0.7f, ActionKind.Heal, c.pos + rng.InCircle(0.7f),
                        rng.Chance(0.5f) ? $"{c.name} is so hot. I hold them and wet their forehead." : $"Drink, little one. Just a little.", 40, other: c);
                    break;
                }
            }

            // ---- market day: walk to the meeting place with the goods and spend the morning there
            {
                var fair = FairFor(p);
                if (fair != null && p.hunger < 0.8f && p.thirst < 0.8f && p.sickness < 0.4f)
                {
                    var mine = p.tribe == fair.a ? fair.goodsA : fair.goodsB;
                    Add(1.05f, ActionKind.Socialize, fair.spot + rng.InCircle(7f), mine != Item.None ? $"Market day. I bring our {Items.Name(mine)} to trade." : "Market day at the meeting place. News, and maybe a bargain.", 45);
                }
            }

            // ---- harvest: from late summer the ripe grain is cut and carried home, before the autumn rains spoil it
            if (p.IsAdult && world.DayOfYear >= 165 && world.DayOfYear < 260 && !night && p.hunger < 0.7f && p.thirst < 0.6f && p.sickness < 0.3f && TribeHas(p, Idea.Planting) && !InTown(tribe)
                && p.CarriedKg < p.CarryLimitKg * 0.6f)
            {
                ResourceNode ripe = null; float rb = 450f * 450f;
                foreach (var n in world.NodesNear(tribe.home, 450f))
                    if (n.alive && n.kind == NodeKind.Field && n.plantedByTribe == p.tribe && n.amount >= 8f) { float d = Vec2.SqrDist(n.pos, p.pos); if (d < rb) { rb = d; ripe = n; } }
                if (ripe != null)
                    Add(0.82f, ActionKind.Gather, ripe.pos + rng.InCircle(3f), rng.Chance(0.5f) ? "Harvest! Cut the grain while the weather holds." : "The ears are heavy and gold. Everyone to the field.", 60, node: ripe, item: Item.WildGrain);
            }

            // ---- the herd child: out to the pasture with the animals in the morning, back with them at dusk
            if (!night && world.Season != Season.Winter && !world.storm && p.AgeYears >= 8f && p.AgeYears < 16f && p.hunger < 0.6f && p.thirst < 0.6f && p.sickness < 0.3f
                && (TribeHas(p, Idea.Herding) || TribeHas(p, Idea.Taming)) && !InTown(tribe) && HerderOf(p.tribe) == p)
            {
                Vec2 hc = default; int hn = 0;
                foreach (var a in world.animals) if (a.alive && a.ownerTribe == p.tribe && a.species != Species.Dog) { hc = hc + a.pos; hn++; }
                if (hn > 0)
                    Add(0.75f, ActionKind.Wander, hc * (1f / hn) + rng.InCircle(8f), rng.Chance(0.5f) ? "I take the herd out to graze. I have my stick." : "Keep together! Don't stray into the crops.", 60);
            }

            if (night && distHome > 60 && !dark)
                Add(0.9f, ActionKind.GoHome, tribe.home, "The sun goes down. Home.");
            if (dark && distHome > 60)
                Add(1.3f, ActionKind.GoHome, tribe.home, "Night! Dangerous in the dark. Home!");

            // ---- town life: work, school, shops and evenings at home instead of foraging and hunting
            // the town's own days (holidays, processions, weddings, the evening walk, a night out, a fire...) come before the
            // working day, which otherwise returned before they were ever looked at
            bool townHooks = town && InTown(tribe);
            if (townHooks)
            {
                ReunionLife(p, tribe, distHome, Add); SportLife(p, tribe, distHome, Add);
                if (Round9Life(p, tribe, distHome, Add)) { Choose(p, opts); return; }
            }
            if (town && AddTownLife(p, tribe, Add)) { Choose(p, opts); return; }

            if (!canWork)
            {
                Add(0.2f, ActionKind.Idle, p.pos, null, 20);
                Choose(p, opts);
                return;
            }

            // ---- fire
            var wild = NearestWildFire(p, 900);
            if (!tribe.HasFire && wild != null && !dark && p.AgeYears >= 10)
            {
                float s = p.Knows(Idea.FireKeeping) ? 1.5f : 0.25f + p.genes.curiosity * 0.7f - p.genes.caution * 0.3f;
                Add(s, ActionKind.FetchFire, wild.pos, p.Knows(Idea.FireKeeping) ? "Fire in the trees! Bring a burning stick home." : "The burning tree... I want to look closer.", 20, fire: wild);
            }
            if (!tribe.HasFire && p.Count(Item.Torch) > 0)
                Add(3f, ActionKind.MakeFire, tribe.home, "Carry the fire home, quickly, before it dies.", 10);
            if (!tribe.HasFire && (p.Knows(Idea.FireBySparks) || p.Knows(Idea.FireByFriction)) && p.IsAdult)
                Add(world.Season == Season.Winter || world.HourOfDay > 16 ? 1.1f : 0.6f, ActionKind.MakeFire, tribe.home, "We need fire. I can wake it myself.", 40);
            if (tribe.HasFire && !night)
            {
                float fuelNeed = tribe.woodpile < 20 ? 0.8f : tribe.woodpile < 45 ? 0.4f : 0f;
                if (world.HourOfDay > 15 && tribe.woodpile < 30) fuelNeed += 0.4f;
                if (tribe.fire.fuelMinutes + tribe.woodpile * 20 < 240) fuelNeed += 0.6f;
                if (fuelNeed > 0)
                {
                    if (p.Count(Item.Stick) >= 1 || p.Count(Item.Log) > 0) Add(fuelNeed + 0.3f, ActionKind.FeedFire, tribe.fire.pos, "The fire is hungry. Wood for it.", 5, fire: tribe.fire);
                    else
                    {
                        var wood = FindNode(p, n => n.item == Item.Stick || n.extra == Item.Stick && n.extraAmount > 0, 800);
                        if (wood != null) Add(fuelNeed, ActionKind.Gather, wood.pos, "Dry sticks for the fire.", 25, wood, item: Item.Stick);
                    }
                }
            }

            // ---- work for the band
            if (!night)
            {
                AddProductionOptions(p, tribe, Add);

                // Gather food for the store when it runs low.
                int stored = StoredFoodKcal(tribe);
                int members = Members(tribe.id).Count;
                float need = MathUtil.Clamp01(1f - stored / (members * 6000f));
                if (world.Season == Season.Autumn) need = Math.Max(need, 0.5f);   // prepare for winter
                if (need > 0.1f && p.AgeYears >= 6)
                {
                    var food = FindFoodNode(p, kid ? 300f : 2000f);
                    if (food != null) Add(0.25f + need * 0.5f, ActionKind.Forage, food.pos, need > 0.6f ? "Little food at home. The small ones will cry." : ForageThought(p, food), 30, food);
                }
                if (p.Count(Item.Stick) < 3 && tribe.HasFire && rng.Chance(0.3f))
                {
                    var wood = FindNode(p, n => n.item == Item.Stick && n.Has, 400);
                    if (wood != null) Add(0.2f, ActionKind.Gather, wood.pos, "Sticks for the fire.", 15, wood, item: Item.Stick);
                }

                // Curiosity: play, try things, wander.
                float idle = 1f - Math.Max(p.hunger, Math.Max(p.thirst, p.bodyHeat));
                Add(idle * (0.12f + p.genes.curiosity * 0.45f) * (kid ? 1.3f : 1f), ActionKind.Experiment, distHome < 80 ? p.pos : tribe.home + rng.InCircle(10), "What happens if...", rng.Range(30f, 80f));
                if (p.IsAdult && TribeHas(p, Idea.Boats) && (world.Season == Season.Summer || world.Season == Season.Spring) && world.HourOfDay < 11 && !world.raining)
                {
                    var tr = TribeOf(p);
                    for (int k = 0; k < world.islets.Count; k++)
                        if (!tr.visitedIslets.Contains(k))
                        {
                            Add(idle * (0.05f + p.genes.curiosity * 0.25f) * (1f - p.genes.caution * 0.5f), ActionKind.Voyage, world.NearLand(world.islets[k].center, world.islets[k].radius * 0.5f), "Smoke-blue land across the water. I will take the boat.", 5);
                            break;
                        }
                }
                // Children stay close to their mother and play together near camp (but a thirsty or hungry child drinks and eats first).
                if (kid && p.AgeYears >= 2f)
                {
                    var mom = Get(p.motherId);
                    if (mom != null && mom.alive && Vec2.Dist(mom.pos, p.pos) > 20f && !IsAsleep(mom))
                        Add((0.9f + (p.AgeYears < 6 ? 0.6f : 0f)) * (1f - Math.Max(p.thirst, p.hunger) * 0.8f), ActionKind.Wander, mom.pos + rng.InCircle(4), p.AgeYears < 6 ? "Mama! Wait for me!" : "I go where mother goes.", 5);
                    else if (mom != null && mom.alive && p.AgeYears >= 5f && mom.action.arrived && mom.action.node != null && mom.action.node.alive
                             && (mom.action.kind == ActionKind.Forage || (mom.action.kind == ActionKind.Gather && mom.action.item != Item.Log)) && p.hunger < 0.6f && p.thirst < 0.6f)
                        // older children help: picking beside their mother, carrying what they can
                        Add(0.8f, mom.action.kind, mom.action.node.pos + rng.InCircle(1.5f), rng.Chance(0.5f) ? "I help mother. Look how many I found!" : "I pick too. Mine go in the basket.", 30, node: mom.action.node, item: mom.action.item);
                    else if (distHome < 60 && !world.IsDark)
                    {
                        Add(idle * 0.7f, ActionKind.Idle, p.pos + rng.InCircle(5), rng.Pick(playThoughts), 20);
                        // copying a grown-up at work, close by, with a pebble or a stick of their own
                        if (p.AgeYears >= 3f && p.AgeYears < 11f && p.hunger < 0.5f && p.thirst < 0.5f)
                        {
                            Person model = null; float bd2 = 30f * 30f;
                            foreach (var o in alivePeople)
                            {
                                if (o.tribe != p.tribe || !o.IsAdult || !o.action.arrived) continue;
                                var k2 = o.action.kind;
                                if (k2 != ActionKind.Craft && k2 != ActionKind.Build && k2 != ActionKind.Cook && k2 != ActionKind.Experiment) continue;
                                float dd = Vec2.SqrDist(o.pos, p.pos); if (dd < bd2) { bd2 = dd; model = o; }
                            }
                            if (model != null)
                            {
                                var mr = model.action.kind == ActionKind.Craft ? RecipeFor(model.action.item) : null;
                                string what = mr == null ? (model.action.kind == ActionKind.Build ? "builds" : "works") : mr.idea == Idea.Knapping || mr.idea == Idea.StoneAxe || model.action.kind == ActionKind.Experiment ? "knocks stones" : mr.idea == Idea.Weaving ? "weaves" : mr.idea == Idea.Pottery ? "shapes clay" : "works";
                                Add(idle * 0.65f, ActionKind.Wander, model.pos + rng.InCircle(1.2f) + new Vec2(1.3f, 0.6f),
                                    $"Like {model.name}: {model.Pronoun} {what}, I do it too.", rng.Range(20f, 45f), other: model);
                            }
                        }
                        // evening: the children sit round one of the old ones for a story before sleep
                        float hr = world.HourOfDay;
                        if (hr >= 19f && hr < 21.5f && p.AgeYears >= 3f && p.hunger < 0.6f && p.thirst < 0.6f)
                        {
                            Person elder = null; float ed = 45f * 45f;
                            foreach (var o in alivePeople)
                            {
                                if (o.tribe != p.tribe || o.AgeYears < 40f || IsAsleep(o) || Vec2.Dist(o.pos, tribe.home) > 50f) continue;
                                float dd = Vec2.SqrDist(o.pos, p.pos); if (dd < ed) { ed = dd; elder = o; }
                            }
                            if (elder != null)
                            {
                                // those who lived through the earthquake or the wave are asked for that story above all
                                bool wave = false, quake = false, comet = false, sun = false, moon = false;
                                foreach (var e in elder.life) { if (e.text == WaveLife) wave = true; else if (e.text == QuakeLife) quake = true; else if (e.text == CometLife) comet = true; else if (e.text == SolarLife) sun = true; else if (e.text == LunarLife) moon = true; }
                                string ask = wave && rng.Chance(0.5f) ? $"Tell us about the day the sea came, {elder.name}!" : quake && rng.Chance(0.4f) ? $"Tell us about the day the earth shook, {elder.name}!"
                                    : sun && rng.Chance(0.4f) ? $"Tell us about the day the sun went dark, {elder.name}!" : comet && rng.Chance(0.4f) ? $"Tell us about the star with the burning tail, {elder.name}!"
                                    : moon && rng.Chance(0.3f) ? $"Tell us about the night the moon bled, {elder.name}!" : $"Tell us the story again, {elder.name}!";
                                Add(idle * 0.95f, ActionKind.Socialize, elder.pos + rng.InCircle(2.2f), ask, rng.Range(25f, 45f), other: elder);
                            }
                        }
                        // tag: run after another child playing nearby
                        Person mate = null; float md = 25f * 25f;
                        foreach (var o in alivePeople) if (o != p && o.tribe == p.tribe && o.AgeYears >= 3f && o.AgeYears < 12f) { float dd = Vec2.SqrDist(o.pos, p.pos); if (dd < md) { md = dd; mate = o; } }
                        if (mate != null && p.hunger < 0.4f && p.thirst < 0.4f && p.cold < 0.2f && world.Season != Season.Winter) Add(idle * 0.5f, ActionKind.Wander, mate.pos + rng.InCircle(2f), rng.Chance(0.5f) ? "Tag! You're it!" : $"I'll catch you, {mate.name}!", 3);
                        KidsGames(p, tribe, mate, idle, distHome, Add);
                        // the tame goats (or other herded grazers) near camp: hold out a handful of greens to one
                        if (mate == null || rng.Chance(0.25f))
                        {
                            Animal pet = null; float pd = 40f * 40f;
                            foreach (var an in world.animals)
                                if (an.alive && an.ownerTribe == p.tribe && an.species != Species.Dog && an.species != Species.Horse) { float dd = Vec2.SqrDist(an.pos, p.pos); if (dd < pd) { pd = dd; pet = an; } }
                            if (pet != null && p.hunger < 0.5f && distHome < 150)
                                Add(idle * 0.4f, ActionKind.Wander, pet.pos + new Vec2(1.1f, 0.4f), pet.species == Species.Goat ? "Here, little goat, eat this!" : "Here, little one, eat this!", 6);
                        }
                        // snow on the ground: snowballs, and a snowman by the camp
                        else if (mate != null && world.snow >= 0.35f && p.hunger < 0.45f && p.thirst < 0.45f && p.cold < 0.5f && distHome < 120 && rng.Chance(0.35f) && SledHill(tribe, out var top, out var bottom))
                            Add(idle * 0.6f, ActionKind.Wander, Vec2.Dist(p.pos, top) < 5f ? bottom : top, "Wheee! Down the hill!", 6);
                        else if (mate != null && world.snow >= 0.35f && p.hunger < 0.45f && p.thirst < 0.45f && p.cold < 0.5f && distHome < 120)
                        {
                            if (rng.Chance(0.6f)) Add(idle * 0.55f, ActionKind.Wander, mate.pos + rng.InCircle(5f), rng.Chance(0.5f) ? "Snowball! Got you!" : $"Watch out, {mate.name}, a snowball!", 4);
                            else Add(idle * 0.5f, ActionKind.Wander, tribe.home + new Vec2(9f, 6f) + rng.InCircle(1.5f), "Let's make a snowman!", 8);
                        }
                    }
                }
                int knownFood = p.knownNodes.Count;
                Add(idle * (0.08f + p.genes.curiosity * 0.3f) * (knownFood < 15 ? 2f : 1f) * (kid ? 0.3f : 1f), ActionKind.Explore, ExploreTarget(p, kid ? 250 : 1200), "What is beyond those trees?", 10);
            }

            // ---- people
            float hrP = world.HourOfDay;
            // the seventh morning: the band goes up to its holy place and sings to its spirit (towns go to their temple)
            if (world.Day % 7 == 3 && hrP > 8f && hrP < 10.5f && tribe.townsfolk < 50f && p.AgeYears >= 5f && p.hunger < 0.8f && !IsAsleep(p))
            {
                var holy = HolyPlace(tribe); string spirit = Spirit(tribe);
                if (holy.HasValue && spirit != null && Vec2.Dist(holy.Value, p.pos) < 600f)
                {
                    bool leads = p.role == Role.Priest || (p.id == tribe.leaderId && !Members(p.tribe).Any(o => o.role == Role.Priest));
                    float a = (p.id * 2.399f) % 6.283f;
                    var spot = leads ? holy.Value : holy.Value + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (3.5f + (p.id % 3) * 1.2f);
                    Add(leads ? 1.0f : 0.8f, ActionKind.Socialize, spot, leads ? $"Hear us, {spirit}. We have kept the fire, and we thank you." : $"We sing to {spirit} at the holy stones.", 60);
                }
            }
            // an explorer out at the edge of the known land
            if (!world.IsDark && p.hunger < 0.75f && p.thirst < 0.7f && ExplorerTarget(p, out var eto, out var ewhy))
                Add(1.05f, ActionKind.Explore, eto, ewhy, 60);
            // a pilgrim on the long walk to another people's shrine
            if (!world.IsDark && p.hunger < 0.7f && p.thirst < 0.7f && PilgrimTarget(p, out var pto, out var pwhy))
                Add(Vec2.Dist(p.pos, pto) < 15f ? 0.9f : 1.0f, Vec2.Dist(p.pos, pto) < 15f ? ActionKind.Socialize : ActionKind.Explore, pto, pwhy, 60);
            // something new has been found: the finder shows it, and everyone near comes to see
            {
                var sh = ShowingOf(p.tribe);
                if (sh != null && !IsAsleep(p))
                {
                    var finder = Get(sh.who);
                    if (finder != null && finder.alive)
                    {
                        if (p.id == sh.who) Add(1.3f, ActionKind.Socialize, sh.at, $"Look, all of you! {ShowWords(sh.idea)}", 60);
                        else if (Vec2.Dist(p.pos, sh.at) < 450f && p.hunger < 0.85f && p.thirst < 0.85f && p.fear < 0.6f)
                        {
                            float a = (p.id * 2.399f) % 6.283f;
                            var spot = sh.at + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (2.2f + (p.id % 3) * 0.7f);
                            Add(1.15f, ActionKind.Socialize, spot, $"{finder.name} has found something new! Show us!", 50, other: finder);
                        }
                    }
                }
            }
            // round eight: grandparents, the family reunion, the young at their sport
            ElderLife(p, tribe, distHome, Add);
            if (!townHooks) { ReunionLife(p, tribe, distHome, Add); SportLife(p, tribe, distHome, Add); Round9Life(p, tribe, distHome, Add); }
            // a ceremony at home: a chief named, a crown, an election
            if (InCeremony(tribe) && !IsAsleep(p) && distHome < 600 && p.AgeYears >= 4f && p.hunger < 0.85f)
            {
                var lead = Get(tribe.leaderId);
                if (lead != null)
                {
                    if (p.id == lead.id) Add(1.25f, ActionKind.Socialize, tribe.home + new Vec2(0f, 3.5f), tribe.ceremony == "vote" ? "Thank you, all of you. I will not let you down." : tribe.ceremony == "crown" ? "Before you all, I take the crown." : "I will lead you as well as I can.", 60);
                    else
                    {
                        float a = (p.id * 2.399f) % 3.14f + 3.3f;      // a half-ring facing the leader
                        var spot = tribe.home + new Vec2(0f, 3.5f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (4f + (p.id % 4) * 1.1f);
                        Add(1.1f, ActionKind.Socialize, spot, tribe.ceremony == "vote" ? $"Let us hear what {lead.name} says." : tribe.ceremony == "crown" ? $"Long live {lead.name}!" : $"{lead.name} is our chief now.", 60, other: lead);
                    }
                }
            }
            // courting: an evening walk with the one they are courting
            if (p.courting >= 0 && hrP > 17f && hrP < 21.5f && distHome < 300 && p.hunger < 0.6f)
            {
                var c = Get(p.courting);
                if (c != null && c.alive && !IsAsleep(c) && Vec2.Dist(c.pos, p.pos) < 400f)
                    Add(0.6f + p.genes.sociability * 0.2f, ActionKind.Socialize, c.pos + rng.InCircle(1.4f), rng.Chance(0.5f) ? $"Walk with me a while, {c.name}?" : $"I saved the best seat by the fire for {c.name}.", rng.Range(30f, 60f), other: c);
            }
            // a best friend: sit together in the evening
            if (hrP > 17.5f && hrP < 21f && distHome < 200 && p.IsAdult && rng.Chance(0.3f))
            {
                var f = BestFriend(p);
                if (f != null && !IsAsleep(f) && Vec2.Dist(f.pos, p.pos) < 300f)
                    Add(0.35f + p.genes.sociability * 0.25f, ActionKind.Socialize, f.pos + rng.InCircle(1.5f), $"{f.name}! Sit with me a while.", rng.Range(25f, 45f), other: f);
            }
            // an apprentice works beside the master
            if (p.masterId >= 0 && !world.IsDark && p.hunger < 0.6f && p.thirst < 0.6f)
            {
                var m = Get(p.masterId);
                if (m != null && m.alive && m.action.arrived && Vec2.Dist(m.pos, p.pos) < 250f)
                {
                    var mk = m.action.kind;
                    if (mk == ActionKind.Craft || mk == ActionKind.Build || mk == ActionKind.Experiment || mk == ActionKind.Cook || mk == ActionKind.Heal || mk == ActionKind.Work)
                        Add(0.75f, ActionKind.Wander, m.pos + rng.InCircle(1.2f) + new Vec2(1.3f, 0.6f), $"Like {m.name} showed me, I try it myself.", rng.Range(30f, 60f), other: m);
                }
            }
            if ((world.HourOfDay > 17 || p.loneliness > 0.6f) && distHome < 200)
                Add(0.25f + p.genes.sociability * 0.35f + p.loneliness * 0.4f, ActionKind.Socialize, tribe.home + rng.InCircle(8), SocialThought(p), 40);

            Add(0.05f, ActionKind.Idle, p.pos, null, 20);
            // Roles tilt the choice: hunters hunt, healers heal, toolmakers make.
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                var k = o.act.kind;
                float bonus = p.role switch
                {
                    Role.Hunter => k == ActionKind.Hunt || k == ActionKind.Fish ? 0.2f : 0f,
                    Role.Gatherer => k == ActionKind.Forage || k == ActionKind.Gather ? 0.12f : 0f,
                    Role.Toolmaker => k == ActionKind.Craft || k == ActionKind.Experiment ? 0.15f : 0f,
                    Role.Builder => k == ActionKind.Build || k == ActionKind.Gather ? 0.12f : 0f,
                    Role.Elder => k == ActionKind.Socialize ? 0.15f : 0f,
                    Role.Farmer => k == ActionKind.Plant || k == ActionKind.Gather || k == ActionKind.Forage ? 0.18f : 0f,
                    Role.Smith => k == ActionKind.Craft || k == ActionKind.Experiment ? 0.2f : 0f,
                    Role.Priest => k == ActionKind.Socialize || k == ActionKind.Dance ? 0.2f : 0f,
                    Role.Trader => k == ActionKind.Socialize || k == ActionKind.Gather ? 0.1f : 0f,
                    _ => 0f
                };
                if (bonus > 0) { o.score += bonus; opts[i] = o; }
            }
            if (world.minute < p.festiveUntil && AtHome(p, 80))
            {
                // two of them play for the others: the instrument of the age
                if (IsMusician(p)) Add(1.1f, ActionKind.Dance, TribeOf(p).home + new Vec2(4.5f + (p.id % 2) * 1.4f, 1.5f), MusicThought(TribeOf(p).era), 60);
                else Add(1.0f, ActionKind.Dance, TribeOf(p).home + rng.InCircle(7), "We dance! The drums are in my chest.", 60);
            }
            // at dawn the old ones and the priests go up to the holy place to greet the sun
            {
                float hd = world.HourOfDay;
                if (hd > 5.5f && hd < 7.5f && (p.role == Role.Priest || p.AgeYears >= 45f) && p.hunger < 0.6f && rng.Chance(0.15f))
                {
                    var holy = HolyPlace(TribeOf(p));
                    if (holy.HasValue && Vec2.Dist(holy.Value, p.pos) < 450f)
                        Add(p.role == Role.Priest ? 0.7f : 0.35f, ActionKind.Wander, holy.Value + rng.InCircle(3f), "I go up to the stones to greet the sun.", 40);
                }
            }
            Choose(p, opts);
        }

        void Choose(Person p, List<Option> opts)
        {
            if (opts.Count == 0) return;
            var best = opts[0];
            foreach (var o in opts) if (o.score > best.score) best = o;
            if (DebugDeaths && p.thirst > 0.97f && world.minute % 60 == 0) Console.WriteLine($"   OPT {p.name} Y{world.Year} D{world.DayOfYear} h{world.HourOfDay:0}: " + string.Join(" | ", opts.OrderByDescending(o => o.score).Take(5).Select(o => $"{o.act.kind}:{o.score:0.00}")) + $" cur {p.action.kind}");
            var a = best.act;
            // Keep doing the same kind of thing instead of re-targeting every few minutes.
            if (p.action.kind == a.kind && p.action.kind != ActionKind.Idle) return;
            p.action = a;
            NoteDay(p, a);
            if (!string.IsNullOrEmpty(a.reason)) p.Think(world.minute, a.reason, a.kind + a.reason);
        }

        // ================================================================ acting

        /// <summary>Moves toward the target, then works. Returns true when the action is finished.</summary>
        bool ExecuteAction(Person p)
        {
            var a = p.action;
            if (a.kind == ActionKind.Idle) { a.workMinutes -= 1; return a.workMinutes <= 0; }

            if (!a.arrived)
            {
                if (a.kind == ActionKind.Hunt && a.animal != null && a.animal.alive) a.target = a.animal.pos;
                float reach = a.kind == ActionKind.Hunt ? 20f : a.kind == ActionKind.Drink && a.node == null ? 60f : a.kind == ActionKind.Drink || a.kind == ActionKind.Fish ? 3f : 2f;   // rain, snow or a tap: right here
                if (Vec2.Dist(p.pos, a.target) <= reach) { a.arrived = true; p.driving = false; p.riding = false; return OnArrive(p); }
                Walk(p, a.target);
                return false;
            }
            a.workMinutes -= 1;
            return Work(p) || a.workMinutes <= 0 && Finish(p);
        }

        // Everyday things people need words for, beyond food and skills.
        static readonly string[] CommonTopics =
        {
            "water", "tree", "stone", "moon", "star", "snow", "cold", "hot", "night", "day", "wind", "sea", "mountain", "island",
            "mother", "father", "child", "friend", "old one", "dead", "born", "happy", "sad", "afraid", "hurt", "love", "angry",
            "hunt", "run", "make", "give", "take", "sing", "dance", "dream", "spirit", "far", "near", "big", "small", "yes", "no",
            "where", "when", "why", "home", "path", "smoke", "blood", "bird", "fish", "wolf", "baby", "sick", "strong", "tired"
        };
        static readonly string[] NumberTopics = { "one", "two", "three", "many", "hand of", "season", "year" };

        [NonSerialized] readonly Dictionary<int, int> detourSide = new Dictionary<int, int>();
        [NonSerialized] readonly Dictionary<int, long> detourUntil = new Dictionary<int, long>();
        [NonSerialized] readonly Dictionary<int, (float best, long since, long last)> progress = new Dictionary<int, (float, long, long)>();

        void Walk(Person p, Vec2 target)
        {
            if (detourUntil.TryGetValue(p.id, out long du) && world.minute > du) { detourUntil.Remove(p.id); detourSide.Remove(p.id); }
            float step = TownTravelSpeed(p, Vec2.Dist(p.pos, target));
            if (world.IsDark && p.Count(Item.Torch) == 0 && !p.driving && !InTown(TribeOf(p))) step *= 0.5f;     // towns have street lights
            float fullDist = Vec2.Dist(p.pos, target);
            // round the water by a way worked out earlier, if there is one
            Vec2 aim = p.onBoat ? target : RouteAim(p, target);
            float dist = Vec2.Dist(p.pos, aim);
            Vec2 dir = (aim - p.pos).Normalized;
            if (!p.onBoat) step *= world.WalkFactor(p.pos, dir);        // uphill is slow, steep downhill too
            Vec2 next = p.pos + dir * Math.Min(step, dist);
            if (!p.onBoat) next = SkirtFires(p.pos, next);
            // a long stride must not hop over a deep channel: take a short one into it instead, and the water stops us
            if (!p.onBoat) { int l0 = LandOf(p.pos), l1 = LandOf(next); if (l0 >= 0 && l1 >= 0 && l0 != l1) next = p.pos + dir * Math.Min(4f, dist); }
            // Sea crossings: with dugouts, people push off from the shore and paddle; on reaching land the boat is pulled up.
            var nb = world.BiomeAt(next);
            bool seaAhead = !world.IsWalkable(next) && nb != Biome.Pond;
            if (seaAhead && !p.onBoat && p.IsAdult && TribeHas(p, Idea.Boats) && (p.action.kind == ActionKind.Voyage || p.action.kind == ActionKind.GoHome || !OnSameLand(p.pos, target)))
                p.onBoat = true;
            if (p.onBoat && seaAhead)
            {
                float boat = (TribeHas(p, Idea.Sail) ? 90f : 50f) * (world.IsDark ? 0.5f : 1f);
                p.pos = p.pos + dir * Math.Min(boat, dist);
                // children and babies ride along with their mother
                foreach (var c in alivePeople) if (c.alive && c.motherId == p.id && c.AgeYears < 12 && Vec2.SqrDist(c.pos, p.pos) < 60 * 60) c.pos = p.pos;
                return;
            }
            if (p.onBoat && world.IsWalkable(next)) p.onBoat = false;
            if (world.IsWalkable(next)) { p.pos = next; if (p.AgeYears >= 3f) world.Tread(next); return; }
            var ak = p.action.kind;
            if ((ak == ActionKind.Drink || ak == ActionKind.Fish) && fullDist < 70f) { p.action.arrived = true; p.action.workMinutes = Math.Max(p.action.workMinutes, 5); return; }
            if (fullDist < 60f && world.BiomeAt(next) != Biome.DeepSea) { p.pos = next; return; }
            // on a planned way, the shallows on it are meant to be waded
            if (!p.onBoat && OnRoute(p, target) && world.BiomeAt(next) != Biome.DeepSea) { p.pos = p.pos + dir * Math.Min(step * 0.5f, dist); return; }
            if (!p.onBoat && PlanRoute(p, target)) return;
            // Hemmed in on a spit or a pocket beach, going back and forth along the shore without getting any closer:
            // wade across the shallows instead.
            if (!progress.TryGetValue(p.id, out var pr) || dist < pr.best - 3f || dist > pr.best + 60f || world.minute - pr.last > 30)
                pr = (dist, world.minute, world.minute);
            pr.last = world.minute;
            progress[p.id] = pr;
            if (world.minute - pr.since > 90 && world.BiomeAt(next) != Biome.DeepSea)
            {
                p.pos = p.pos + dir * Math.Min(step * 0.4f, dist);
                return;
            }
            // Steer around water. Once someone has picked a side of a bay or lake, they keep to it and follow the shore
            // round, as people do, instead of turning back and forth at the water's edge.
            detourSide.TryGetValue(p.id, out int side);
            for (int i = 1; i <= 30; i++)
            {
                int sign = side != 0 ? side : (i % 2 == 0 ? 1 : -1);
                float ang = (side != 0 ? i : (i + 1) / 2) * 0.2f * sign;
                if (Math.Abs(ang) > 3f) break;
                float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang);
                Vec2 d2 = new Vec2(dir.x * c - dir.y * s, dir.x * s + dir.y * c);
                Vec2 n2 = p.pos + d2 * step;
                if (world.IsWalkable(n2)) { p.pos = n2; detourSide[p.id] = sign; detourUntil[p.id] = world.minute + 240; return; }
            }
            detourSide.Remove(p.id);
            // Wade through shallow water; never into the deep sea.
            if (world.BiomeAt(next) != Biome.DeepSea) p.pos = p.pos + dir * Math.Min(step * 0.4f, dist);
            else p.action.arrived = true;
        }

        /// <summary>True if both points are on the main island, or both on the same small island.</summary>
        public bool OnSameLand(Vec2 a, Vec2 b)
        {
            int la = LandOf(a), lb = LandOf(b);
            if (la >= 0 && lb >= 0) return la == lb;
            int Isle(Vec2 v) { for (int k = 0; k < world.islets.Count; k++) if (Vec2.Dist(world.islets[k].center, v) < world.islets[k].radius * 1.6f) return k; return -1; }
            return Isle(a) == Isle(b);
        }

        bool OnArrive(Person p)
        {
            var a = p.action;
            var tribe = TribeOf(p);
            switch (a.kind)
            {
                case ActionKind.GoHome:
                case ActionKind.Flee:
                    DepositAtHome(p);
                    if (AtHome(p, 60)) p.onBoat = false;
                    return true;
                case ActionKind.Voyage:
                    {
                        int idx = world.islets.FindIndex(il => Vec2.Dist(il.center, p.pos) < il.radius * 1.5f);
                        var tr = TribeOf(p);
                        if (idx >= 0 && tr.visitedIslets.Add(idx))
                        {
                            foreach (var n in world.NodesNear(p.pos, world.islets[idx].radius * 1.4f)) foreach (var m in Members(p.tribe)) m.knownNodes.Add(n.id);
                            var rare = world.NodesNear(p.pos, world.islets[idx].radius * 1.4f).FirstOrDefault(n => n.item == Item.TinOre || n.item == Item.IronOre || n.item == Item.Obsidian);
                            chronicle.Add(world, EventKind.Milestone, $"{p.name} paddled across the sea and set foot on an island" + (rare != null ? $" where {Items.Name(rare.item)} lies on the ground" : "") + ".", p);
                            p.Think(world.minute, "Land across the water! Nobody has walked here. " + (rare != null ? $"And {Items.Name(rare.item)}..." : ""), "island" + idx);
                            if (rare != null && p.Add(rare.item, 2)) rare.amount -= 2;
                        }
                        p.action = new PersonAction { kind = ActionKind.GoHome, target = TribeOf(p).home, reason = "Back across the water to the others." };
                        return false;
                    }
                case ActionKind.Explore:
                case ActionKind.Wander:
                    p.Log("explored new land");
                    return true;
                case ActionKind.Eat:
                    if (a.item == Item.None)
                    {
                        Item food = BestStoreFood(p, tribe);
                        if (food == Item.None) return true;
                        if (AtHome(p, 50) && tribe.Take(food)) Consume(p, food, true);
                        return true;
                    }
                    if (p.Remove(a.item)) Consume(p, a.item, false);
                    return true;
                case ActionKind.MakeFire:
                    if (!AtHome(p, 40)) { a.arrived = false; a.target = tribe.home; return false; }
                    if (tribe.HasFire) return true;
                    if (p.Remove(Item.Torch))
                    {
                        LightHomeFire(p, tribe, "carried the flame home");
                        return true;
                    }
                    return false;  // keep working (fire making by hand)
                case ActionKind.FeedFire:
                    if (tribe.fire == null || !tribe.fire.alive) return true;
                    int sticks = p.Count(Item.Stick); int logs = p.Count(Item.Log);
                    if (sticks > 0) { p.Remove(Item.Stick, sticks); tribe.woodpile += sticks; }
                    if (logs > 0) { p.Remove(Item.Log, logs); tribe.woodpile += logs * 6; }
                    p.Log("fed the fire");
                    return true;
                case ActionKind.Sleep:
                    p.Log(AtHome(p, 30) ? "slept at home" : "slept outside");
                    return false;
                default:
                    return false;
            }
        }

        bool Work(Person p)
        {
            var a = p.action;
            var tribe = TribeOf(p);
            switch (a.kind)
            {
                case ActionKind.Sleep:
                    if (p.fatigue <= 0.02f && !world.IsNight) return true;
                    if (p.fatigue <= 0.02f && world.HourOfDay > 5 && world.HourOfDay < 6) return true;
                    if (p.thirst > 0.85f || p.hunger > 0.9f || p.fear > 0.6f || p.bodyHeat > 0.6f && world.NearestFire(p.pos, 300) != null) return true;
                    a.workMinutes = 999;
                    return false;
                case ActionKind.Drink:
                    if (a.node == null) { if (a.item == Item.FreshWater) { p.thirst = 0f; p.Log("drank water from the tap"); } return true; }
                    if (a.node.item == Item.SeaWater)
                    {
                        if (p.Belief(Item.SeaWater) != FoodBelief.Harmful)
                        {
                            p.foodBeliefs[Item.SeaWater] = FoodBelief.Harmful;
                            p.thirst = Math.Min(1f, p.thirst + 0.1f);
                            p.sickness = Math.Min(1f, p.sickness + 0.15f);
                            p.Think(world.minute, "Salt! It burns my throat. This water makes thirst worse.", "salt");
                            p.Log("drank sea water and got sick");
                        }
                        return true;
                    }
                    p.thirst = Math.Max(0f, p.thirst - 0.08f);
                    if (p.thirst <= 0.02f)
                    {
                        p.foodBeliefs[Item.FreshWater] = FoodBelief.Safe;
                        if (p.Count(Item.ClayPot) > 0 && p.Count(Item.FreshWater) == 0) p.Add(Item.FreshWater, 3);
                        return true;
                    }
                    return false;
                case ActionKind.Forage:
                    return ForageTick(p);
                case ActionKind.Gather:
                    return GatherTick(p);
                case ActionKind.WarmUp:
                    return p.bodyHeat < 0.05f;
                case ActionKind.FetchFire:
                    return FetchFireTick(p);
                case ActionKind.MakeFire:
                    return MakeFireTick(p, tribe);
                case ActionKind.Experiment:
                    return ExperimentTick(p);
                case ActionKind.Craft:
                    return CraftTick(p);
                case ActionKind.Build:
                    return BuildTick(p);
                case ActionKind.Hunt:
                    return HuntTick(p);
                case ActionKind.Fish:
                    return FishTick(p);
                case ActionKind.Cook:
                    return CookTick(p);
                case ActionKind.Plant:
                    return PlantTick(p);
                case ActionKind.Heal:
                    if (a.workMinutes > 1) return false;
                    if (a.other != null && a.other != p && a.other.alive)
                    {
                        // tending someone else: the healer's hands and knowledge count, and they learn by doing
                        var sick = a.other;
                        if (p.Remove(Item.WillowBark) || tribe.Take(Item.WillowBark))
                        {
                            float skill = p.Skill(Idea.Medicine) + (p.Knows(Idea.Herbalism) ? 0.4f : 0f);
                            sick.sickness = Math.Max(0, sick.sickness - 0.3f * (0.6f + skill));
                            sick.injury = Math.Max(0, sick.injury - 0.12f * (0.5f + skill));
                            sick.AddAffinity(p.id, 0.15f);
                            p.heals++;
                            sick.Think(world.minute, $"{p.name} sat with me and gave me the bitter bark.", "tended");
                            p.skills[Idea.Medicine] = Math.Min(1f, p.Skill(Idea.Medicine) + 0.04f);
                            if (sick.contagious && rng.Chance(0.08f * (1f - p.immunity))) { p.sickness = Math.Min(1f, p.sickness + 0.4f); p.contagious = true; }
                            if (p.Skill(Idea.Medicine) >= 0.6f && !healerTold.Contains(p.id))
                            {
                                healerTold.Add(p.id);
                                chronicle.Add(world, EventKind.Milestone, $"{p.name} has become a healer: people come to them with fevers and wounds.", p);
                            }
                        }
                        else if (sick.AgeYears < 12f && (sick.motherId == p.id || sick.fatherId == p.id))
                        {
                            // no bark: a parent's care still helps: water, cool cloths, holding the child to sleep
                            sick.sickness = Math.Max(0, sick.sickness - 0.07f);
                            sick.thirst = Math.Max(0f, sick.thirst - 0.3f);
                            if (sick.hunger > 0.4f)
                                foreach (var it in new[] { Item.Bread, Item.CookedFish, Item.CookedMeat, Item.BlueBerries, Item.Apples })
                                    if (p.Remove(it) || tribe.Take(it)) { sick.hunger = Math.Max(0f, sick.hunger - Items.Get(it).kcal / 1200f); break; }
                            sick.AddAffinity(p.id, 0.08f);
                            if (rng.Chance(0.3f)) sick.Think(world.minute, $"{p.name} is here. The cool water is good.", "tended");
                        }
                        return true;
                    }
                    if (p.Remove(Item.WillowBark) || tribe.Take(Item.WillowBark))
                    {
                        p.sickness = Math.Max(0, p.sickness - 0.35f * (0.6f + p.Skill(Idea.Medicine)));
                        p.skills[Idea.Medicine] = Math.Min(1f, p.Skill(Idea.Medicine) + 0.03f);
                        p.Think(world.minute, "Bitter bark. The pain grows small.", "bark");
                    }
                    return true;
                case ActionKind.Socialize:
                    p.loneliness = Math.Max(0, p.loneliness - 0.003f);
                    if (rng.Chance(0.02f))
                    {
                        var other = Members(p.tribe).FirstOrDefault(o => o.alive && o != p && Vec2.SqrDist(o.pos, p.pos) < 100);
                        if (other != null)
                        {
                            p.AddAffinity(other.id, 0.02f); other.AddAffinity(p.id, 0.02f); WatchAndLearn(p, other);
                            // Talk about something they both know.
                            var topics = new List<string>();
                            foreach (var kv in p.foodBeliefs) if (kv.Value != FoodBelief.Unknown) topics.Add(Items.Name(kv.Key));
                            foreach (var k in p.skills.Keys) topics.Add(ConceptOf(k));
                            topics.Add("fire"); topics.Add("sun"); topics.Add("rain"); topics.Add("deer"); topics.Add("sleep"); topics.Add("eat"); topics.Add("good"); topics.Add("come");
                            topics.AddRange(CommonTopics);
                            if (p.Knows(Idea.Counting)) topics.AddRange(NumberTopics);
                            foreach (var kv in TribeOf(p).store) if (kv.Value > 0) topics.Add(Items.Name(kv.Key));
                            string said = Say(p, rng.Pick(topics), rng.Pick(new[] { "good", "come", "eat", "look" }));
                            if (said != null && rng.Chance(0.3f)) p.Think(world.minute, $"I tell {other.name}: \"{said}\"", "talk" + other.id);
                        }
                    }
                    return false;
                default:
                    return false;
            }
        }

        bool Finish(Person p)
        {
            if (p.action.kind == ActionKind.Experiment) p.Log("tried things that did nothing");
            if (p.action.kind == ActionKind.Work) { p.Log("worked in town"); p.joy = Math.Min(1f, p.joy + 0.02f); }
            if (p.action.kind == ActionKind.School) { p.Log("went to school"); p.nurture = Math.Min(15f, p.nurture + 0.05f); }
            return true;
        }

        // ================================================================ food

        public void Consume(Person p, Item food, bool atHome)
        {
            var d = Items.Get(food);
            if (atHome) MaybeVolunteerPlant(p, food);
            float kidScale = p.AgeYears < 10 ? 1.5f : 1f;
            p.hunger = Math.Max(0f, p.hunger - d.kcal / 2200f * kidScale);
            bool firstTime = p.Belief(food) == FoodBelief.Unknown;
            if (d.toxicity > 0 && rng.Chance(d.toxicity * (food == Item.RawMeat || food == Item.Fish ? 1f : 0.9f)))
            {
                float sick = d.toxicity * (0.5f + rng.Value() * 0.5f) * (1.3f - p.genes.resilience * 0.5f);
                p.sickness = Math.Min(1f, p.sickness + sick);
                p.hunger = Math.Min(1f, p.hunger + 0.15f);
                if (d.toxicity > 0.3f)
                {
                    p.foodBeliefs[food] = FoodBelief.Harmful;
                    p.Think(world.minute, $"The {d.name} twist my belly! Never again.", "poison" + food);
                    p.Log($"was poisoned by {d.name}");
                    if (sick > 0.6f) chronicle.Add(world, EventKind.Danger, $"{p.name} is very sick after eating {d.name}.", p);
                    // Others who saw it learn too.
                    foreach (var o in alivePeople)
                        if (o.alive && o != p && Vec2.SqrDist(o.pos, p.pos) < 400 && o.Belief(food) == FoodBelief.Unknown) o.foodBeliefs[food] = FoodBelief.Harmful;
                }
                else
                {
                    p.Think(world.minute, $"My belly aches after the {d.name}.", "ache" + food);
                    if (p.Knows(Idea.Cooking)) p.Think(world.minute, "Raw meat makes bellies ache. The fire makes it good.", "cookidea");
                }
            }
            else if (firstTime)
            {
                p.foodBeliefs[food] = FoodBelief.Safe;
                p.Think(world.minute, $"The {d.name} are good. My belly is happy.", "goodfood" + food);
                p.Log($"tried {d.name} for the first time");
                foreach (var o in alivePeople)
                    if (o.alive && o != p && Vec2.SqrDist(o.pos, p.pos) < 225 && o.Belief(food) == FoodBelief.Unknown && rng.Chance(0.5f)) o.foodBeliefs[food] = FoodBelief.Safe;
            }
            else if (food == Item.CookedMeat || food == Item.Bread)
                p.Log($"ate {d.name}");
        }

        Item BestCarriedFood(Person p)
        {
            Item best = Item.None; float bestK = 0;
            foreach (var kv in p.inventory)
            {
                var d = Items.Get(kv.Key);
                if (!d.isFood || p.Belief(kv.Key) == FoodBelief.Harmful) continue;
                if (p.Belief(kv.Key) == FoodBelief.Unknown && p.hunger < 0.6f) continue;
                if ((kv.Key == Item.RawMeat || kv.Key == Item.Fish) && p.Knows(Idea.Cooking) && p.hunger < 0.8f) continue;
                if (d.kcal > bestK) { bestK = d.kcal; best = kv.Key; }
            }
            return best;
        }

        int StoredFoodKcal(Tribe t)
        {
            float k = 0;
            foreach (var kv in t.store) { var d = Items.Get(kv.Key); if (d.isFood && d.toxicity < 0.3f) k += d.kcal * kv.Value; }
            return (int)k;
        }

        ResourceNode FindFoodNode(Person p, float range)
        {
            var c = p.cachedFood;
            if (world.minute - p.cachedFoodMinute < 90 && p.cachedFoodRange == (long)range && (c == null || c.Has && p.Belief(c.item) != FoodBelief.Harmful))
                return c;
            p.cachedFood = FindFoodNodeUncached(p, range);
            p.cachedFoodMinute = world.minute;
            p.cachedFoodRange = (long)range;
            return p.cachedFood;
        }

        ResourceNode FindFoodNodeUncached(Person p, float range)
        {
            Vec2 home = TribeOf(p).home;
            foreach (float r0 in rings)
            {
                float r = Math.Min(r0, range);
                ResourceNode best = null; float bestScore = float.MinValue;
                foreach (var n in world.NodesNear(p.pos, r))
                {
                    if (!n.Has || !p.knownNodes.Contains(n.id)) continue;
                    var d = Items.Get(n.item);
                    if (!d.isFood || n.kind == NodeKind.FishShoal) continue;   // fish need a spear
                    if (n.kind == NodeKind.Carcass && WolvesNear(n.pos, 60)) continue;
                    var belief = p.Belief(n.item);
                    if (belief == FoodBelief.Harmful) continue;
                    if (belief == FoodBelief.Unknown && p.hunger < 0.6f) continue;
                    if (Vec2.Dist(home, n.pos) > range * 1.2f) continue;
                    float dist = Vec2.Dist(p.pos, n.pos);
                    float score = d.kcal / 300f * Math.Min(n.amount, 10) / 10f - dist / 400f + (belief == FoodBelief.Safe ? 1.5f : 0.2f);
                    if (score > bestScore) { bestScore = score; best = n; }
                }
                if (best != null || r >= range) return best;
            }
            return null;
        }

        string ForageThought(Person p, ResourceNode n)
        {
            var b = p.Belief(n.item);
            string name = Items.Name(n.item);
            if (b == FoodBelief.Unknown) return $"Those {name}... can we eat them? I am hungry enough to try.";
            if (n.kind == NodeKind.Carcass) return "A dead deer. Meat, if the wolves let us.";
            return $"I remember {name} over there.";
        }

        bool ForageTick(Person p)
        {
            var n = p.action.node;
            if (n == null || !n.Has) return true;
            if ((world.minute % 6) != 0) return false;
            int per = n.kind == NodeKind.Carcass && (p.Count(Item.SharpFlake) > 0 || p.Count(Item.CopperKnife) > 0 || TribeOf(p).Stock(Item.SharpFlake) > 0) ? 2 : 1;
            for (int i = 0; i < per; i++)
            {
                if (!n.Has || !p.Add(n.item)) { GoHomeAfterWork(p); return false; }
                n.amount -= 1;
            }
            if (n.kind == NodeKind.Carcass && n.extraAmount > 0 && p.Count(Item.SharpFlake) + TribeOf(p).Stock(Item.SharpFlake) > 0 && rng.Chance(0.2f))
            {
                if (p.Add(n.extra)) n.extraAmount--;
                if (n.extraAmount <= 0 && n.extra == Item.Hide) { n.extra = Item.Bone; n.extraAmount = 3; }
            }
            if (n.amount < 1 && n.kind == NodeKind.Carcass) n.alive = false;
            // Eat a little on the spot if very hungry and it is known to be good.
            if (p.hunger > 0.6f && p.Belief(n.item) != FoodBelief.Harmful && !(n.item == Item.RawMeat && p.Knows(Idea.Cooking) && p.hunger < 0.85f))
            {
                if (p.Remove(n.item)) Consume(p, n.item, false);
            }
            if (p.CarriedKg > p.CarryLimitKg * 0.8f) { GoHomeAfterWork(p); return false; }
            return false;
        }

        void GoHomeAfterWork(Person p)
        {
            p.action = new PersonAction { kind = ActionKind.GoHome, target = TribeOf(p).home + rng.InCircle(6), reason = null };
        }

        void DepositAtHome(Person p)
        {
            var t = TribeOf(p);
            if (!AtHome(p, 40)) return;
            foreach (var it in p.inventory.Keys.ToList())
            {
                if (it == Item.Torch || it == Item.Spear && p.Count(Item.Spear) == 1 || it == Item.HideClothes || it == Item.SharpFlake && p.Count(it) == 1) continue;
                if (it == Item.Stick && t.HasFire) { t.woodpile += p.Count(it); p.inventory.Remove(it); continue; }
                t.Put(it, p.Count(it));
                p.inventory.Remove(it);
            }
        }

        // ================================================================ water

        ResourceNode FindWater(Person p)
        {
            var c = p.cachedWater;
            if (c != null && c.alive && (c.item == Item.FreshWater || p.Belief(Item.SeaWater) != FoodBelief.Harmful) && Vec2.Dist(c.pos, p.pos) < 300) return c;
            p.cachedWater = FindWaterUncached(p);
            return p.cachedWater;
        }

        ResourceNode FindWaterUncached(Person p)
        {
            var fresh = FindNode(p, n => n.item == Item.FreshWater, 4000);
            if (fresh != null) return fresh;
            if (p.Belief(Item.SeaWater) == FoodBelief.Harmful) return null;
            return FindNode(p, n => n.item == Item.SeaWater, 4000);
        }

        // ================================================================ helpers

        public ResourceNode NodeById(int id) => world.nodeById.TryGetValue(id, out var r) && r.alive ? r : null;

        static readonly float[] rings = { 200f, 600f, 1500f, 4000f };

        /// <summary>Nearest node the person knows about that matches, searching outward in rings.</summary>
        ResourceNode FindNode(Person p, Func<ResourceNode, bool> match, float range)
        {
            var known = p.knownNodes;
            // on foot, only what is on this piece of land can be reached
            int myLand = p.onBoat || (p.IsAdult && TribeHas(p, Idea.Boats)) ? -1 : LandOf(p.pos);
            if (myLand >= 0) { var m0 = match; match = n => { int nl = LandOf(n.pos); return (nl < 0 || nl == myLand) && m0(n); }; }
            // Most people know far fewer places than the island has: looking through what they know is much cheaper than
            // sweeping ever wider rings of the map (which costs the whole island whenever nothing matches). Same answer.
            if (known.Count < 1500)
            {
                ResourceNode best = null; float bd = range * range;
                foreach (int id in known)
                {
                    if (!world.nodeById.TryGetValue(id, out var n) || !n.alive) continue;
                    float d = Vec2.SqrDist(n.pos, p.pos);
                    if (d > bd || !match(n)) continue;
                    if (d == bd && best != null && n.id > best.id) continue;
                    bd = d; best = n;
                }
                return best;
            }
            foreach (float r0 in rings)
            {
                float r = Math.Min(r0, range);
                var best = world.NearestNode(p.pos, r, n => known.Contains(n.id) && match(n));
                if (best != null || r >= range) return best;
            }
            return null;
        }

        Vec2 ExploreTarget(Person p, float range)
        {
            Vec2 home = TribeOf(p).home;
            for (int i = 0; i < 30; i++)
            {
                Vec2 t = home + rng.InCircle(range);
                if (world.IsWalkable(t) && Vec2.Dist(t, p.pos) > 60) return t;
            }
            return home;
        }

        /// <summary>Instinct: water collects in low places.</summary>
        Vec2 DownhillTarget(Person p)
        {
            Vec2 best = ExploreTarget(p, 500); float bh = float.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                Vec2 t = p.pos + rng.InCircle(450);
                if (!world.IsWalkable(t) && !world.IsWaterAt(t)) continue;
                float h = world.HeightAt(t) + rng.Value() * 10f;
                if (h < bh) { bh = h; best = t; }
            }
            return best;
        }

        readonly HashSet<int> healerTold = new HashSet<int>();

        /// <summary>The nearest dry rise: the highest point a short run away in any direction.</summary>
        Vec2 HighGround(Person p)
        {
            Vec2 best = p.pos; float bestH = float.MinValue;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * (float)Math.PI * 2f;
                for (float r = 20f; r <= 80f; r += 20f)
                {
                    var q = p.pos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    if (!world.IsWalkable(q) || world.FloodDepthAt(q) > 0f) continue;
                    float h = world.HeightAt(q) - r * 0.05f;
                    if (h > bestH) { bestH = h; best = q; }
                }
            }
            return best;
        }

        /// <summary>Targets never sit inside a fire: people stand or lie in a ring around it, each in their own place.</summary>
        Vec2 OffFire(Person p, Vec2 t)
        {
            foreach (var f in world.fires)
            {
                if (!f.alive) continue;
                float r = f.kind == FireKind.Wild ? 9f : 1.4f + (p.id % 3) * 0.45f;
                if (Vec2.Dist(t, f.pos) >= r) continue;
                float ang = p.id * 2.39996f;
                return f.pos + new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang)) * r;
            }
            return t;
        }

        /// <summary>Walking past a fire means going around it, never through the flames.</summary>
        Vec2 SkirtFires(Vec2 from, Vec2 next)
        {
            foreach (var f in world.fires)
            {
                if (!f.alive) continue;
                float r = f.kind == FireKind.Wild ? 7f : 1.1f;
                if (Vec2.Dist(next, f.pos) >= r) continue;
                Vec2 out1 = (next - f.pos); float m = out1.Length;
                if (m < 0.01f) { out1 = new Vec2(from.y - f.pos.y, f.pos.x - from.x); m = Math.Max(0.01f, out1.Length); }
                return f.pos + out1 * (r / m);
            }
            return next;
        }

        static readonly string[] playThoughts = { "We chase each other! I am fast!", "I throw stones at a tree. One, two, three.", "Hide! Nobody finds me.", "I build a little hut of sticks.", "We dance like the grown ones." };

        Vec2 SleepSpot(Person p)
        {
            var t = TribeOf(p);
            if (p.explorer || p.pilgrim) return p.pos;      // out on the long road: sleep wherever night finds them
            if (p.jailed && p.exiledUntil > world.Day) return PrisonSpot(t);
            if (p.exiledUntil > world.Day)
            {
                // sent away: a lonely spot a long walk from the camp
                float ea = p.id * 2.399f;
                Vec2 spot = t.home + new Vec2((float)Math.Cos(ea), (float)Math.Sin(ea)) * 320f;
                if (world.IsWalkable(spot)) return spot;
            }
            foreach (var st in world.structures)
                if (st.tribe == t.id && st.Complete && (st.kind == StructureKind.Longhouse || st.kind == StructureKind.StoneHouse) && (p.id % 3 != 0 || t.homeStructure == null))
                    return st.pos + new Vec2((p.id % 4) - 1.5f, (p.id % 3) - 1f);
            var hut = world.structures.FirstOrDefault(s => s.kind == StructureKind.Hut && s.tribe == t.id && s.Complete);
            if (t.homeStructure != null && t.homeStructure.kind == StructureKind.Cave)
                return world.CaveSpot(((p.id * 37) % 11) / 5f - 1f, 0.45f + ((p.id * 13) % 5) * 0.11f);    // each in their own place inside the shelter
            if (t.homeStructure != null) return t.homeStructure.pos + new Vec2((p.id % 5) * 1.2f - 2.4f, (p.id / 5 % 4) * 1.2f - 2f);
            if (hut != null) return hut.pos + rng.InCircle(2);
            return t.home + rng.InCircle(5);
        }

        Fire NearestWildFire(Person p, float range)
        {
            Fire best = null; float bd = range * range;
            foreach (var f in world.fires)
            {
                if (!f.alive || f.kind != FireKind.Wild || f.fuelMinutes < 30) continue;
                float d = Vec2.SqrDist(f.pos, p.pos);
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        bool WolvesNear(Vec2 pos, float r)
        {
            foreach (var a in world.animals) if (a.alive && a.species == Species.Wolf && Vec2.SqrDist(a.pos, pos) < r * r) return true;
            return false;
        }

        string SocialThought(Person p)
        {
            var partner = Get(p.partnerId);
            if (partner != null && partner.alive && rng.Chance(0.4f)) return $"I sit close to {partner.name}. Warm.";
            var kids = Members(p.tribe).Where(o => o.alive && (o.motherId == p.id || o.fatherId == p.id) && o.AgeYears < 12).ToList();
            if (kids.Count > 0 && rng.Chance(0.5f)) return $"{rng.Pick(kids).name} laughs and runs around. Good.";
            return p.loneliness > 0.5f ? "I need the others' voices." : "We sit together as the sky turns red.";
        }
    }
}
