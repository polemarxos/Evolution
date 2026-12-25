using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    public enum Role : byte { Child, Gatherer, Hunter, Toolmaker, Healer, Builder, Elder, Leader, Farmer, Smith, Priest, Trader }

    [Serializable]
    public class Myth
    {
        public string title;
        public string text;
        public int year;
        public int tellerId;
    }

    /// <summary>Roles, leaders, beliefs, rituals, art, feelings, dreams, names and animals living with people.</summary>
    public partial class Simulation
    {
        public static string RoleName(Role r) => r switch
        {
            Role.Child => "child", Role.Gatherer => "gatherer", Role.Hunter => "hunter", Role.Toolmaker => "toolmaker", Role.Healer => "healer",
            Role.Builder => "builder", Role.Elder => "elder", Role.Leader => "leader",
            Role.Farmer => "farmer", Role.Smith => "smith", Role.Priest => "priest", Role.Trader => "trader", _ => r.ToString()
        };

        // ------------------------------------------------------------ roles and leaders

        void AssignRoles(Tribe t)
        {
            var members = Members(t.id);
            foreach (var p in members)
            {
                if (p.AgeYears < 13) { p.role = Role.Child; continue; }
                if (p.id == t.leaderId) { p.role = Role.Leader; continue; }
                if (p.AgeYears > 50) { p.role = Role.Elder; continue; }
                float hunt = p.Skill(Idea.Hunting) + p.genes.strength * 0.6f + (p.Count(Item.Spear) > 0 ? 0.3f : 0);
                float tool = p.Skill(Idea.Knapping) + p.Skill(Idea.Pottery) + p.Skill(Idea.Metalwork) + p.genes.intelligence * 0.4f;
                float heal = p.Skill(Idea.Medicine) * 1.5f + p.genes.sociability * 0.3f;
                float build = p.Skill(Idea.Shelter) + p.genes.strength * 0.3f;
                float gather = 0.5f + p.genes.caution * 0.3f;
                // in farming villages and towns people specialise further
                float farm = p.Skill(Idea.Planting) * 1.2f + p.Skill(Idea.Plough) + p.Skill(Idea.Irrigation) + p.genes.caution * 0.2f;
                float smith = (p.Skill(Idea.Metalwork) + p.Skill(Idea.Bronze) + p.Skill(Idea.Ironworking)) * 1.2f + p.genes.strength * 0.3f;
                float priest = members.Count >= 12 ? (p.Skill(Idea.Myths) + p.Skill(Idea.Burial) + p.Skill(Idea.Astronomy)) * 0.9f + p.genes.sociability * 0.3f + (p.AgeYears > 35 ? 0.3f : 0f) : 0f;
                float trade = members.Count >= 15 && tribes.Count(o => !o.extinct) > 1 ? (p.Skill(Idea.Counting) + p.Skill(Idea.Writing) + p.Skill(Idea.Boats)) * 0.8f + p.genes.sociability * 0.6f : 0f;
                var best = new[] { (Role.Hunter, hunt), (Role.Toolmaker, tool), (Role.Healer, heal), (Role.Builder, build), (Role.Gatherer, gather), (Role.Farmer, farm), (Role.Smith, smith), (Role.Priest, priest), (Role.Trader, trade) }.OrderByDescending(x => x.Item2).First();
                // at most one priest for every twelve people
                if (best.Item1 == Role.Priest && members.Count(o => o.role == Role.Priest && o != p) >= Math.Max(1, members.Count / 12)) best = (Role.Gatherer, gather);
                p.role = best.Item1;
            }
        }

        void ChooseLeader(Tribe t)
        {
            var members = Members(t.id).Where(p => p.AgeYears >= 20).ToList();
            if (members.Count < 4) return;
            if (KingdomSuccession(t)) return;
            Person best = null; float bestScore = float.MinValue;
            foreach (var p in members)
            {
                float respect = Math.Min(p.AgeYears, 55) * 0.02f + p.skills.Count * 0.08f + p.discoveries * 0.15f + p.genes.sociability * 0.5f + p.genes.strength * 0.3f + p.IQ * 0.006f;
                foreach (var o in members) respect += o.Affinity(p.id) * 0.1f;
                if (p.id == t.leaderId) respect += 0.5f;      // a leader keeps the role unless someone clearly stands out
                if (respect > bestScore) { bestScore = respect; best = p; }
            }
            // once a town has laws, printing and a parliament of sorts, the leader is chosen by vote every four years
            if (best != null && t.rule == Rule.Republic)
            {
                if (world.Year % 4 != 0) return;
                var rival = members.Where(p => p != best && p.IsAdult).OrderByDescending(p => p.genes.sociability + p.IQ * 0.01f).FirstOrDefault();
                float share = 50f + rng.Range(-12f, 18f);
                if (rival != null && rng.Chance(0.4f)) { var tmp = best; best = rival; rival = tmp; }
                chronicle.Add(world, EventKind.Tribe, rival != null
                    ? $"{t.name} voted. {best.name} won with {share:0}% against {rival.name}."
                    : $"{t.name} voted. {best.name} was chosen to lead them.", best);
                if (best.id != t.leaderId) { best.Think(world.minute, "They voted for me. Now I have to keep my promises.", "elected"); Ceremony(t, "vote", $"{best.name} won the vote. We go to hear the speech."); }
                t.leaderId = best.id;
                return;
            }
            if (best != null && best.id != t.leaderId)
            {
                var old = Get(t.leaderId);
                t.leaderId = best.id;
                if (t.rule == Rule.Kingdom)
                {
                    t.dynastyId = best.id;
                    chronicle.Add(world, EventKind.Tribe, $"The old royal line of {t.name} has died out. {best.name} was crowned, and a new house rules.", best);
                    Ceremony(t, "crown", $"Today {best.name} is crowned. We all go to see it.");
                    return;
                }
                chronicle.Add(world, EventKind.Tribe, old != null && old.alive ? $"{best.name} is now the leader of {t.name} instead of {old.name}." : $"The people of {t.name} now follow {best.name}.", best);
                best.Think(world.minute, "The others look to me when we must decide. I must choose well for all of us.", "leader");
            }
        }

        // ------------------------------------------------------------ beliefs and myths

        static readonly string[] spirits = { "Sky Father", "Fire Mother", "the Old Wolf", "the Deer Spirit", "the Sun Woman", "the Moon Man", "the Earth Mother", "the Rain Grandmother" };

        public void TellMyth(Person teller, string about)
        {
            var t = TribeOf(teller);
            string Word(string c) { var w = t.lexicon.SoundFor(c); return w != null ? $"\"{w}\"" : c; }
            string spirit = rng.Pick(spirits);
            string title, text;
            about ??= rng.Pick(new[] { "lightning", "death", "sun", "fire", "first people", "seasons", "animals" });
            switch (about)
            {
                case "lightning": title = "Why fire falls from the sky"; text = $"{spirit} throws {Word("fire")} into the trees when the people forget to share. That is how the first fire came to us."; break;
                case "death": title = "Where the dead go"; text = $"When someone sleeps and does not wake, {spirit} carries them to the stars. At night they look down and keep the fire warm."; break;
                case "sun": title = "Why the sun goes away"; text = $"The sun is {spirit}'s eye. Each night it closes to rest, and the people must keep the fire so it wants to open again."; break;
                case "fire": title = "The gift of fire"; text = $"{spirit} gave {Word("fire")} to the first mother and said: feed it, and it will never let your children freeze."; break;
                case "first people": title = "The first four"; text = $"In the beginning there were only two men and two women in a cave of stone. {spirit} taught them which berries kill and which give life."; break;
                case "seasons": title = "Why winter comes"; text = $"Each autumn {spirit} grows old and the trees cry their leaves. In spring the spirit is born again, and so is the green."; break;
                default: title = "The animals' agreement"; text = $"{spirit} let the people hunt the {Word("deer")} if they thank it and waste nothing."; break;
            }
            if (t.myths.Any(m => m.title == title)) return;
            t.myths.Add(new Myth { title = title, text = text, year = world.Year, tellerId = teller.id });
            teller.Think(world.minute, text, "myth" + title);
            chronicle.Add(world, EventKind.Belief, $"{teller.name} told a story: \"{title}\" — {text}", teller);
        }

        // ------------------------------------------------------------ rituals and art

        void OnDeathRituals(Person dead)
        {
            var t = TribeOf(dead);
            if (!TribeHas(t.id, Idea.Burial) || Members(t.id).Count == 0) return;
            var spot = FreeSpot(t, 60, 2.5f);
            var grave = new Structure { id = world.NewId(), kind = StructureKind.Grave, pos = spot, tribe = t.id, label = dead.name, subject = dead.id, year = world.Year };
            world.structures.Add(grave);
            int ring = 0;
            foreach (var p in Members(t.id))
            {
                p.grief = Math.Max(0, p.grief - 0.2f);
                // the ones who were close come to the grave and stand round it for a while
                bool close = p.Affinity(dead.id) > 0.3f || p.motherId == dead.id || p.fatherId == dead.id || dead.motherId == p.id || dead.fatherId == p.id;
                if (close && p.AgeYears >= 4f && !IsAsleep(p) && p.fear < 0.4f && Vec2.Dist(p.pos, spot) < 400f && !p.onBoat)
                {
                    float ang = ring++ * 2.39996f;
                    p.action = new PersonAction { kind = ActionKind.Bury, target = spot + new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang)) * 2.4f, workMinutes = 50, structure = grave,
                        reason = $"Goodbye, {dead.name}. We lay you in the earth." };
                    p.nextDecision = (int)world.minute + 80;
                    p.Think(world.minute, p.action.reason, "funeral" + dead.id);
                }
                if (p.Affinity(dead.id) > 0.3f || p.motherId == dead.id || p.fatherId == dead.id)
                    p.Think(world.minute, $"We put {dead.name} in the earth with a spear and red earth. {dead.Pronoun} will not be cold.", "burial" + dead.id);
            }
            chronicle.Add(world, EventKind.Belief, $"{dead.name} was buried near {t.name}'s home with gifts.", dead, spot);
        }

        static readonly string[] paintSubjects = { "deer", "hunt", "fire", "hands", "sun", "wolf", "horse", "people dancing", "stars" };

        void MaybePaint(Tribe t)
        {
            if (!TribeHas(t.id, Idea.Painting) || t.homeStructure == null) return;
            int existing = world.structures.Count(s => s.tribe == t.id && s.kind == StructureKind.Painting);
            if (existing > 14 || !rng.Chance(0.02f)) return;
            var painter = Members(t.id).Where(p => p.Knows(Idea.Painting) && p.IsAdult).OrderBy(_ => rng.Value()).FirstOrDefault();
            if (painter == null) return;
            string subject = rng.Pick(paintSubjects);
            world.structures.Add(new Structure { id = world.NewId(), kind = StructureKind.Painting, pos = t.homeStructure.pos, tribe = t.id, label = subject, subject = existing, year = world.Year });
            painter.Think(world.minute, $"I paint the {subject} on the stone with red earth and charcoal. It will stay when I am gone.", "paint" + subject);
            if (existing == 0) chronicle.Add(world, EventKind.Belief, $"{painter.name} painted a {subject} on the cave wall: the first art.", painter);
        }

        void EveningFestival(Tribe t, List<Person> here)
        {
            bool music = TribeHas(t.id, Idea.Music), ale = t.Stock(Item.Ale) > 0;
            bool special = world.DayOfYear == 135 || world.DayOfYear == 315 || world.DayOfYear == 45 || world.DayOfYear == 225;
            // when the last field is reaped, the harvest home: everyone eats their fill, sings and dances, with or without drums
            bool harvestHome = world.DayOfYear == 262 && TribeHas(t.id, Idea.Planting) && world.nodes.Any(n => n.alive && n.kind == NodeKind.Field && n.plantedByTribe == t.id);
            if (harvestHome)
            {
                foreach (var p in here)
                    foreach (var it in new[] { Item.Bread, Item.CookedMeat, Item.CookedFish, Item.Apples, Item.WildGrain })
                        if (t.Take(it)) { p.hunger = Math.Max(0, p.hunger - Items.Get(it).kcal / 2000f); break; }
                special = true;
            }
            if (!harvestHome && !(music && (special || rng.Chance(0.05f))) && !(ale && rng.Chance(0.1f))) return;
            foreach (var p in here)
            {
                p.mood = Math.Min(1f, p.mood + 0.3f);
                p.joy = Math.Min(1f, p.joy + 0.4f); p.React("joy");
                p.loneliness = 0;
                if (ale && t.Take(Item.Ale)) p.hunger = Math.Max(0, p.hunger - 0.1f);
                p.festiveUntil = world.minute + 180;
            }
            if (harvestHome) chronicle.Add(world, EventKind.Belief, $"The harvest is in. {t.name} feasted and danced around the fire" + (music ? " to drums and flutes" : "") + (ale ? ", with ale" : "") + " late into the night.", here[0]);
            else if (special)
            {
                // the feast days have names in the band's own words, and come round every year
                string feast = FeastName(t, (int)world.DayOfYear);
                if (feast.Length > 0) chronicle.Add(world, EventKind.Belief, music ? $"{t.name} kept the feast of {feast}, dancing to drums and flutes." : $"{t.name} kept the feast of {feast}, dancing round the fire.", here[0]);
                else chronicle.Add(world, EventKind.Belief, $"{t.name} danced around the fire" + (music ? " to drums and bone flutes" : "") + (ale ? ", drinking sour ale" : "") + ".", here[0]);
            }
        }

        // ------------------------------------------------------------ feelings and dreams

        void DailyFeelings(Person p)
        {
            float comfort = 1f - Math.Max(p.hunger, Math.Max(p.thirst, p.bodyHeat));
            p.mood = MathUtil.Clamp01(p.mood * 0.9f + comfort * 0.1f - p.grief * 0.05f - p.loneliness * 0.03f - p.pain * 0.06f - p.anger * 0.03f - p.heat * 0.03f + p.joy * 0.05f + p.love * 0.03f + (p.partnerId >= 0 ? 0.01f : 0f));
            p.grief = Math.Max(0, p.grief - 0.01f);
        }

        static readonly string[] dreamStarts = { "I dreamed", "In my sleep I saw", "A dream came:" };

        void MaybeDream(Person p)
        {
            if (p.AgeYears < 4 || !rng.Chance(0.03f)) return;
            string text;
            if (p.grief > 0.3f)
            {
                var lost = people.Where(o => !o.alive && (o.id == p.partnerId || o.id == p.motherId || o.id == p.fatherId || o.motherId == p.id || o.fatherId == p.id)).OrderByDescending(o => o.diedDay).FirstOrDefault();
                text = lost != null ? $"{rng.Pick(dreamStarts)} {lost.name} by the fire, smiling. When I woke the place was empty." : $"{rng.Pick(dreamStarts)} someone I lost, calling my name.";
            }
            else
            {
                var cands = InsightCandidates(p).ToList();
                if (cands.Count > 0 && rng.Chance(0.5f))
                {
                    var d = rng.Pick(cands);
                    p.inspiredBy = d.id; p.inspiredUntil = world.Day + 3;
                    text = $"{rng.Pick(dreamStarts)} something strange... {d.description.Split('.')[0].ToLower()}. Was it real?";
                    p.Story(d.id, $"{When}: dreamed of it");
                }
                else text = rng.Pick(new[] { "I dreamed I was a bird over the water.", "A wolf with my mother's eyes walked beside me in my dream.", "I dreamed the sun did not come back. I woke cold and afraid.", "I dreamed of a land across the sea with smoke rising." });
            }
            p.Think(world.minute, text, "dream" + world.Day);
            p.Log("had a dream");
        }

        // ------------------------------------------------------------ names in their own words

        string NameInLanguage(Tribe t, Person child)
        {
            var words = t.lexicon.words.Values.Where(w => w.sound.Length <= 6).ToList();
            if (words.Count < 8) return null;
            for (int i = 0; i < 20; i++)
            {
                var w = rng.Pick(words);
                string name = w.sound + rng.Pick(new[] { "", "a", "o", "ek", "in", "u" });
                name = char.ToUpper(name[0]) + name.Substring(1).ToLower();
                if (!usedNames.Contains(name)) { child.nameMeaning = w.concept; return name; }
            }
            return null;
        }

        // ------------------------------------------------------------ dogs and herds

        void SpawnDog(Person owner, Vec2 at)
        {
            world.animals.Add(new Animal { id = world.NewId(), species = Species.Dog, pos = at, target = owner.pos, herd = 900 + owner.tribe, ownerTribe = owner.tribe, ownerId = owner.id, ageDays = 60 });
        }

        void TameHerd(Tribe t, Species s, int n)
        {
            var wild = world.animals.Where(a => a.alive && a.species == s && a.ownerTribe < 0).OrderBy(a => Vec2.SqrDist(a.pos, t.home)).Take(n).ToList();
            foreach (var a in wild) { a.ownerTribe = t.id; a.herd = 800 + t.id; a.target = t.home + rng.InCircle(60); }
            while (wild.Count < n) { var a = new Animal { id = world.NewId(), species = s, pos = t.home + rng.InCircle(60), herd = 800 + t.id, ownerTribe = t.id }; a.target = a.pos; world.animals.Add(a); wild.Add(a); }
        }

        void TickDog(Animal d)
        {
            var owner = Get(d.ownerId);
            if (owner == null || !owner.alive)
            {
                var newOwner = Members(d.ownerTribe).FirstOrDefault(p => p.IsAdult);
                if (newOwner == null) { d.ownerTribe = -1; d.species = Species.Wolf; return; }
                d.ownerId = newOwner.id; owner = newOwner;
            }
            float dist = Vec2.Dist(d.pos, owner.pos);
            // children chasing each other near by: the dog joins in and runs with them
            Person playmate = null; float pmd = 30f * 30f;
            foreach (var k in alivePeople)
            {
                if (k.tribe != d.ownerTribe || k.AgeYears < 3f || k.AgeYears >= 12f || k.action == null || k.action.kind != ActionKind.Wander || k.action.reason == null) continue;
                string r = k.action.reason;
                if (!(r.StartsWith("Tag") || r.StartsWith("I'll catch") || r.StartsWith("Snowball") || r.StartsWith("Watch out"))) continue;
                float kd = Vec2.SqrDist(k.pos, d.pos); if (kd < pmd) { pmd = kd; playmate = k; }
            }
            if (playmate != null && dist < 120)
            {
                d.target = playmate.pos + new Vec2(((d.id + world.minute / 3) % 5) - 2, ((d.id + world.minute / 2) % 3) - 1);
                Vec2 run = Vec2.MoveTowards(d.pos, d.target, 70f);
                if (world.IsWalkable(run)) d.pos = run;
            }
            else if (IsAsleep(owner) && d.ownerTribe >= 0 && d.ownerTribe < tribes.Count && tribes[d.ownerTribe].HasFire && Vec2.Dist(owner.pos, tribes[d.ownerTribe].fire.pos) < 30f)
            {
                // the night by the fire: curled up a couple of paces from the embers, each dog in its own place
                var fp = tribes[d.ownerTribe].fire.pos; float ang = (d.id % 7) * 0.9f;
                d.target = fp + new Vec2((float)System.Math.Cos(ang), (float)System.Math.Sin(ang)) * 2.3f;
                Vec2 next = Vec2.MoveTowards(d.pos, d.target, 40f);
                if (world.IsWalkable(next)) d.pos = next;
            }
            else
            {
                if (dist > 6) d.target = owner.pos + new Vec2((d.id % 5) - 2, (d.id % 3) - 1);
                float speed = dist > 30 ? 90f : 40f;
                if (dist > 400) d.pos = owner.pos;   // caught up while out of sight
                Vec2 next = Vec2.MoveTowards(d.pos, d.target, speed);
                if (world.IsWalkable(next) || dist > 30) d.pos = next;
            }
            if (d.ageDays > 13 * World.DaysPerYear) { d.alive = false; return; }     // old age
            if (world.minute % 1440 == 0 && world.Season == Season.Spring && rng.Chance(0.01f) &&
                world.animals.Count(x => x.alive && x.species == Species.Dog && x.ownerTribe == d.ownerTribe) < Members(d.ownerTribe).Count / 3 + 2)
            {
                world.animals.Add(new Animal { id = world.NewId(), species = Species.Dog, pos = d.pos, target = d.pos, herd = d.herd, ownerTribe = d.ownerTribe, ownerId = Members(d.ownerTribe).OrderBy(_ => rng.Value()).FirstOrDefault()?.id ?? d.ownerId });
            }
        }

        /// <summary>How many times a wild horse has broken into a run for no reason but the morning.</summary>
        [NonSerialized] public int HorseRuns;

        /// <summary>Grazing animals: wild herds wander (and migrate with the seasons); tame herds stay near home.</summary>
        void TickGrazer(Animal a)
        {
            float speed = a.species == Species.Horse ? 30f : 18f;
            if (a.ownerTribe < 0 && world.minute % 3 == 0)
                foreach (var p in alivePeople)
                    if (p.alive && p.Stage != LifeStage.Baby && Vec2.SqrDist(p.pos, a.pos) < 30 * 30 && p.action.kind != ActionKind.Hunt)
                    { if (world.minute >= a.fleeUntil) Bolt(a, a.pos - p.pos); else { a.target = a.pos + (a.pos - p.pos).Normalized * 140; a.fleeUntil = (int)world.minute + 10; } break; }
            if (world.minute % 2 == 0 && a.species != Species.Aurochs) FleeWolves(a);      // aurochs stand their ground
            // wild horses run for the joy of it, the whole herd together, on some mornings of the warm months
            if (a.species == Species.Horse && a.ownerTribe < 0 && world.minute % 1440 == 390 + a.herd % 40 && world.minute >= a.fleeUntil && world.Season != Season.Winter)
            {
                int day = (int)(world.minute / 1440);
                uint h = (uint)(day * 73856093) ^ (uint)(a.herd * 19349663);
                if (h % 100 < 18)
                {
                    float ang = (h >> 8) % 628 / 100f;
                    var dir = new Vec2((float)Math.Cos(ang), (float)Math.Sin(ang));
                    var to = a.pos + dir * 260f;
                    if (world.IsWalkable(to)) { a.target = to; a.fleeUntil = (int)world.minute + 3; HorseRuns++; }
                }
            }
            if (world.minute < a.fleeUntil) speed = a.species == Species.Horse ? 140f : 100f;
            else if (Sheltering(a)) { }      // stays in under the trees till the storm passes
            else if (Vec2.SqrDist(a.pos, a.target) < 9 || world.minute % 300 == a.id % 300)
            {
                // Tame herds graze by the camp; wild ones migrate with the seasons and keep away from people.
                Vec2 t = a.ownerTribe >= 0 && a.ownerTribe < tribes.Count ? tribes[a.ownerTribe].home + new Vec2(40, 25) + rng.InCircle(35) : WildGrazeTarget(a, 70f);
                t = YoungFollow(a, t);
                t = MaybeDrink(a, t);
                if (world.IsWalkable(t)) a.target = t;
            }
            Vec2 next = Vec2.MoveTowards(a.pos, a.target, stepMul * (world.minute < a.fleeUntil ? speed : speed * 0.3f));
            if (world.IsWalkable(next)) a.pos = next; else a.target = a.pos + rng.InCircle(40);
        }
    }
}
