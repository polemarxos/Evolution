using System.Collections.Generic;
using System;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>
    /// Daily life once a band lives inside a town: grown-ups go to work on weekdays (an office, a workshop, the
    /// fields, a school or the clinic), children go to school, food and water come from the kitchen tap and the shop,
    /// evenings are for family, friends and (later) the television, weekends for the park and the beach. Nobody digs
    /// roots or hunts deer for supper any more. With motor cars, longer trips are driven.
    /// </summary>
    public partial class Simulation
    {
        /// <summary>The band lives a town life once its town is big and past steam.</summary>
        public bool InTown(Tribe t) => t != null && !t.extinct && t.townsfolk >= 200f && t.era >= Era.Industry;

        /// <summary>The middle of the town: the flattest open land a little way from the old camp (the city is drawn around it).</summary>
        public Vec2 TownCentre(Tribe t)
        {
            if (t.townCentreSet) return t.townCentre;
            Vec2 best = t.home; float bestScore = float.MaxValue;
            // Towns grow on wide, gentle, low ground (a valley floor, a coastal plain), not on a hilltop: judge each
            // spot by the steepness between neighbouring points over 280 m, how much of it is dry land, and its height.
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * (float)Math.PI * 2f;
                for (float d = 110f; d <= 550f; d += 110f)
                {
                    Vec2 c = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                    int ok = 0; float steep = 0f;
                    var hs = new float[49];
                    for (int k = 0; k < 49; k++)
                    {
                        Vec2 q = c + new Vec2((k % 7 - 3) * 40f, (k / 7 - 3) * 40f);
                        hs[k] = world.HeightAt(q);
                        if (world.IsWalkable(q) && !world.IsWaterAt(q)) ok++;
                    }
                    for (int k = 0; k < 49; k++)
                    {
                        if (k % 7 < 6) steep += Math.Abs(hs[k + 1] - hs[k]);
                        if (k / 7 < 6) steep += Math.Abs(hs[k + 7] - hs[k]);
                    }
                    float score = (49 - ok) * 40f + steep / 84f * 12f + (world.HeightAt(c) - World.SeaLevel) * 0.08f + d * 0.04f;
                    if (score < bestScore) { bestScore = score; best = c; }
                }
            }
            t.townCentre = best; t.townCentreSet = true;
            return best;
        }

        static bool Weekday(World w) => w.Day % 7 < 5;

        /// <summary>The city is laid out on a grid of 28 m blocks round the town centre (CityView uses the same grid).</summary>
        public const float CityCell = 28f;
        public enum Civic { School, Clinic, Works, Market, Temple }
        static readonly (int x, int y)[] civicCells = { (2, -1), (-2, 1), (3, 2), (-1, -2), (1, 3) };
        /// <summary>The block where the town's school, clinic or works stands; people go inside it for the day.</summary>
        public (int x, int y) CivicCell(Civic c) => civicCells[(int)c];
        public Vec2 CivicSpot(Tribe t, Civic c)
        {
            if (civicOverride.TryGetValue((t.id, c), out var o)) return o;
            var cc = civicCells[(int)c]; return TownCentre(t) + new Vec2(cc.x * CityCell, cc.y * CityCell);
        }
        readonly Dictionary<(int, Civic), Vec2> civicOverride = new Dictionary<(int, Civic), Vec2>();
        /// <summary>The city view could not use the planned block (a slope, a field) and put the building here instead.</summary>
        public void SetCivicSpot(Tribe t, Civic c, Vec2 at) => civicOverride[(t.id, c)] = at;

        /// <summary>A fixed spot in town for someone (their office, workshop or school), so they go to the same place each day.</summary>
        Vec2 TownSpot(Tribe t, int seed, float radius)
        {
            var c = TownCentre(t);
            for (int k = 0; k < 6; k++)
            {
                float a = ((seed * 7919 + k * 131) % 360) * (float)Math.PI / 180f;
                float r = radius * (0.3f + ((seed * 31 + k * 17) % 70) / 100f);
                Vec2 q = c + new Vec2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                if (world.IsWalkable(q)) return q;
            }
            return c;
        }

        static readonly string[] workThoughts = { "Another day at work. The hours are long but the pay feeds the children.", "I am good at my work. People ask me how.", "The machine is loud today. I keep my fingers away.", "A meeting, then another meeting.", "Back to work. I think about the weekend." };
        static readonly string[] schoolThoughts = { "School. Letters, numbers, and the story of our people.", "The teacher says the first people lived in a cave. Imagine!", "I want to sit next to my friend.", "I learned how the planets move today." };
        static readonly string[] eveningThoughts = { "Home. Supper with everyone around the table.", "The children tell me about their day.", "Friends came over. We laughed until late." };

        /// <summary>Adds the town-life choices for one person. Returns true if the old village work should be skipped.</summary>
        bool AddTownLife(Person p, Tribe t, Action<float, ActionKind, Vec2, string, float, ResourceNode, Fire, Item, Idea, Animal, Structure, Person> add)
        {
            if (!InTown(t)) return false;
            float h = world.HourOfDay;
            bool weekday = Weekday(world);
            bool night = world.IsNight;
            var c = TownCentre(t);
            if (p.IsAdult && p.AgeYears < 66 && weekday && h >= 8f && h < 17f && !p.pregnant)
            {
                // the job follows the role: farmers in the fields, smiths and builders in the works, healers at the clinic
                Vec2 job = p.role switch
                {
                    Role.Farmer => t.home + new Vec2(-40f + p.id % 5 * 12f, 30f),
                    Role.Healer => CivicSpot(t, Civic.Clinic),
                    Role.Smith or Role.Builder or Role.Toolmaker => CivicSpot(t, Civic.Works),
                    Role.Elder => CivicSpot(t, Civic.School),
                    _ => TownSpot(t, p.id, 170f)
                };
                string why = p.role switch
                {
                    Role.Healer => "To the clinic. People are waiting.",
                    Role.Smith or Role.Builder or Role.Toolmaker => "To the works. Steel and noise all day.",
                    Role.Farmer => "Out to the fields with the machines.",
                    Role.Elder => "I teach at the school now.",
                    Role.Trader => "The shop opens at eight.",
                    _ => rng.Pick(workThoughts)
                };
                if (p.Count(Item.Bread) == 0 && t.Take(Item.Bread)) p.Add(Item.Bread, 1);      // a packed lunch
                add(1.05f, ActionKind.Work, job + rng.InCircle(p.role == Role.Farmer ? 3f : 4.5f), why, 120f, null, null, Item.None, default, null, null, null);
            }
            else if (p.AgeYears >= 3f && p.AgeYears < 18f && weekday && h >= 8f && h < 14.5f)
            {
                Vec2 school = CivicSpot(t, Civic.School) + (p.AgeYears < 6 ? new Vec2(-4f, 3f) : new Vec2(1.5f, -1f));
                add(1.1f, ActionKind.School, school + rng.InCircle(3.5f), p.AgeYears < 6 ? "Kindergarten! We paint and sing." : rng.Pick(schoolThoughts), 120f, null, null, Item.None, default, null, null, null);
            }
            else if (!night)
            {
                // free time: the shops, a café, the park, the beach on a summer weekend, or home
                float idle = 1f - Math.Max(p.hunger, p.thirst);
                bool marketDay = !weekday && h >= 7.5f && h < 13f;
                if (p.IsAdult && rng.Chance(0.4f))
                    add(marketDay ? 0.45f * idle : 0.35f * idle, ActionKind.Shop, marketDay ? CivicSpot(t, Civic.Market) + rng.InCircle(7f) : TownSpot(t, p.id + 101, 60f),
                        marketDay ? "Market day. Fresh bread, fish, and everyone you know." : "Off to the shops.", 40f, null, null, Item.None, default, null, null, null);
                if (!weekday || h > 15f)
                {
                    var beach = world.Season == Season.Summer && !world.raining ? NearestBeach(c) : (Vec2?)null;
                    if (beach.HasValue) add(0.5f * idle, ActionKind.Leisure, beach.Value + rng.InCircle(15f), "Sun, sand and the sea. The whole family at the beach.", 120f, null, null, Item.None, default, null, null, null);
                    add(0.3f * idle, ActionKind.Leisure, TownSpot(t, p.id + 307, 220f), p.AgeYears < 14 ? "To the park! The swings!" : "A walk in the park.", 60f, null, null, Item.None, default, null, null, null);
                }
            }
            // the day of rest: a morning service at the temple for those who keep the old faith
            if (world.Day % 7 == 6 && h >= 9f && h < 11.5f && t.myths.Count > 0 && (p.id * 7 + world.Day) % 3 != 0)
                add(0.6f, ActionKind.Socialize, CivicSpot(t, Civic.Temple) + rng.InCircle(4f), "To the temple. Songs, and the old story of " + t.myths[0].title + ".", 120f, null, null, Item.None, default, null, null, null);
            // evenings at home
            if (h >= 18f && h < 23f)
                add(0.45f, ActionKind.Socialize, t.home + rng.InCircle(8f), t.era >= Era.Modern && rng.Chance(0.4f) ? "We watch the television together." : rng.Pick(eveningThoughts), 60f, null, null, Item.None, default, null, null, null);
            add(0.08f, ActionKind.Idle, p.pos, null, 20f, null, null, Item.None, default, null, null, null);
            return true;
        }

        Vec2? beachCache; int beachCacheTribe = -1;
        Vec2? NearestBeach(Vec2 from)
        {
            if (beachCache.HasValue && beachCacheTribe == (int)(from.x + from.y)) return beachCache;
            Vec2? best = null; float bd = float.MaxValue;
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * (float)Math.PI * 2f;
                for (float d = 40f; d < 1500f; d += 20f)
                {
                    Vec2 q = from + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                    if (world.BiomeAt(q) == Biome.Beach) { if (d < bd) { bd = d; best = q; } break; }
                    if (world.IsWaterAt(q)) break;
                }
            }
            beachCache = best; beachCacheTribe = (int)(from.x + from.y);
            return best;
        }

        readonly Dictionary<int, (bool ok, Vec2 top, Vec2 bottom, long minute)> sledHills = new Dictionary<int, (bool, Vec2, Vec2, long)>();
        /// <summary>A snowy slope near the camp for sledging: a rise within 60 m whose side drops at least 4 m over 25 m.</summary>
        bool SledHill(Tribe t, out Vec2 top, out Vec2 bottom)
        {
            if (sledHills.TryGetValue(t.id, out var c) && world.minute - c.minute < 1440) { top = c.top; bottom = c.bottom; return c.ok; }
            top = bottom = t.home; float bestDrop = 4f; bool ok = false;
            for (int r = 20; r <= 60; r += 20)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * (float)Math.PI / 6f;
                    var q = t.home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    if (!world.IsWalkable(q)) continue;
                    float hq = world.HeightAt(q);
                    for (int m = 0; m < 8; m++)
                    {
                        float b = m * (float)Math.PI / 4f;
                        var e = q + new Vec2((float)Math.Cos(b), (float)Math.Sin(b)) * 25f;
                        if (!world.IsWalkable(e)) continue;
                        float drop = hq - world.HeightAt(e);
                        if (drop > bestDrop && drop < 14f) { bestDrop = drop; top = q; bottom = e; ok = true; }
                    }
                }
            sledHills[t.id] = (ok, top, bottom, world.minute);
            return ok;
        }

        readonly Dictionary<int, (bool has, long minute)> horsesOwned = new Dictionary<int, (bool, long)>();
        bool HasHorses(int tribe)
        {
            if (horsesOwned.TryGetValue(tribe, out var c) && world.minute - c.minute < 60) return c.has;
            bool has = false;
            foreach (var a in world.animals) if (a.alive && a.species == Species.Horse && a.ownerTribe == tribe) { has = true; break; }
            horsesOwned[tribe] = (has, world.minute);
            return has;
        }

        /// <summary>Drives (in the car age) when the way is long; walks otherwise.</summary>
        float TownTravelSpeed(Person p, float dist)
        {
            p.driving = false; p.riding = false;
            if (p.tribe < 0 || p.tribe >= tribes.Count) return p.Speed;
            var t = tribes[p.tribe];
            // children on a sledge: down the snowy slope three times as fast as they trudge back up
            if (p.action != null && p.action.reason != null && p.action.reason.StartsWith("Wheee") && world.HeightAt(p.action.target) < world.HeightAt(p.pos) - 0.5f) return p.Speed * 3f;
            // a long way out on the tribe's horses, once they know riding (and before the motor car)
            if (p.IsAdult && dist > 150f && !InTown(t) && TribeHas(t.id, Idea.Riding) && !TribeHas(t.id, Idea.Cars) && HasHorses(t.id))
            {
                p.riding = true;
                return Math.Max(p.Speed, 260f);      // a steady trot, about 4.3 m/s
            }
            if (!InTown(t) || dist < 180f || !TribeHas(t.id, Idea.Cars) || p.AgeYears < 5f) return p.Speed;
            p.driving = true;
            return 420f;        // about 7 m/s through town streets, counted in metres per game minute
        }
    }
}
