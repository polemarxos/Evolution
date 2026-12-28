using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>Round eleven: politics of each age (the elders' council, the king's court, campaigns before the vote, a
    /// parliament house, protests in the square), the news (the town crier, newspapers, radio, television, telling of
    /// what really happened), people moving between towns (arrivals, new quarters, homesickness), and the evening walk.</summary>
    public partial class Simulation
    {
        [NonSerialized] public int Councils, Courts, Campaigns, Parliaments, Protests, MediaSteps, Moves, NewQuarters, EveningWalks;
        public static bool TestVoteCampaign, TestProtest, TestArrivals;

        public static readonly string[] MediaNames = { "", "the town crier", "newspapers", "radio", "television" };

        /// <summary>0 none, 1 crier, 2 newspapers, 3 radio, 4 television.</summary>
        int MediaFor(Tribe t) =>
            TribeHas(t.id, Idea.Television) ? 4 : TribeHas(t.id, Idea.Radio) ? 3 : TribeHas(t.id, Idea.Printing) && t.townsfolk >= 200f ? 2
            : TribeHas(t.id, Idea.Writing) && t.era >= Era.BronzeAge && t.townsfolk >= 40f ? 1 : 0;

        // ------------------------------------------------------------ politics

        void YearlyPolitics11()
        {
            foreach (var t in tribes)
            {
                if (t.extinct) continue;
                var folk = Members(t.id);
                if (folk.Count == 0) continue;
                var l = Get(t.leaderId);
                // the elders' council of a chiefdom: the old sit together at the fire once a moon
                if (!t.council && t.rule == Rule.Chiefdom && folk.Count(p => p.AgeYears >= 40f) >= 3)
                {
                    t.council = true; Councils++;
                    chronicle.Add(world, EventKind.Tribe, $"The old ones of {t.name} now sit together as a council by the fire, and the chief listens to them before deciding.", l, t.home);
                }
                // the king's court: people bring their quarrels to the throne
                if (!t.court && t.rule == Rule.Kingdom && t.townsfolk >= 150f)
                {
                    t.court = true; Courts++;
                    chronicle.Add(world, EventKind.Tribe, $"The court of {t.name} opened its doors: once a week anyone may come before the throne and ask for justice.", l, t.home);
                }
                // a parliament house for the republic
                if (!t.parliament && t.rule == Rule.Republic && t.era >= Era.Industry && t.townsfolk >= 1500f && rng.Chance(0.4f))
                {
                    t.parliament = true; Parliaments++;
                    chronicle.Add(world, EventKind.Milestone, $"{t.name} built a parliament house with a great hall, where the people's representatives argue every law out loud.", l, t.home);
                }
                // the campaign before the vote (the vote itself is in ChooseLeader, every fourth year)
                if (t.rule == Rule.Republic && world.Year % 4 == 3)
                {
                    Campaigns++;
                    long start = ((long)(world.Year) * World.DaysPerYear - 30) * World.MinutesPerDay;      // the last month before the new year
                    t.campaignFrom = start; t.campaignUntil = start + 28L * World.MinutesPerDay;
                    if (t.campaigns++ == 0)
                        chronicle.Add(world, EventKind.Tribe, $"For the first time candidates in {t.name} stand on boxes in the square and ask for votes. Posters with their faces are on every wall.", l, t.home);
                }
                // protests: hard times under a crown or a republic in the towns
                if (t.rule >= Rule.Kingdom && t.era >= Era.MillsAndPrint && t.townsfolk >= 300f && world.minute > t.protestUntil)
                {
                    bool hard = t.price > 1.6f || (t.tributeUntil > world.Year && t.tributeTo >= 0) || world.minute < t.plagueUntil;
                    if (hard && rng.Chance(0.5f))
                    {
                        Protests++; t.protests++;
                        long day = world.minute / World.MinutesPerDay + 1 + rng.Range(0, 20);
                        t.protestUntil = day * World.MinutesPerDay + 13 * 60;
                        string why = t.price > 1.6f ? "the price of bread" : world.minute < t.plagueUntil ? "how the sickness was handled" : "the tribute paid to strangers";
                        chronicle.Add(world, EventKind.Tribe, $"Thousands marched in {t.name} against {why}. They filled the square, shouting and singing, until the {Title(t, l)} came out to speak.", l, t.home);
                    }
                }
            }
        }

        public bool InCampaign(Tribe t) => t != null && (TestVoteCampaign || (world.minute >= t.campaignFrom && world.minute < t.campaignUntil));
        public bool InProtest(Tribe t) => t != null && (TestProtest || (world.minute < t.protestUntil && world.minute > t.protestUntil - 4 * 60));

        void ProtestLife(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (!InProtest(tribe) || IsAsleep(p) || !p.IsAdult || distHome > 700f || p.hunger > 0.85f || (p.id % 3) == 0) return;
            float a = (p.id * 2.399f) % 6.283f;
            var spot = tribe.home + new Vec2(14f, -10f) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (2f + (p.id % 7) * 1.1f);
            Add(1.1f, ActionKind.Socialize, spot, tribe.price > 1.6f ? "Bread for all! We can't feed our children!" : "Listen to us! We are the people!", 40);
        }

        // ------------------------------------------------------------ the news

        void YearlyMedia()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || Members(t.id).Count == 0) continue;
                int m = MediaFor(t);
                if (m <= t.media) continue;
                t.media = m; MediaSteps++;
                chronicle.Add(world, m >= 3 ? EventKind.Milestone : EventKind.Tribe,
                    m == 1 ? $"{t.name} has a town crier now: every morning he rings his bell in the square and shouts the news."
                    : m == 2 ? $"The first newspaper of {t.name} came off the press. By noon everyone was arguing about it."
                    : m == 3 ? $"Radio came to {t.name}. In the evenings families gather round the set to hear the news and the music."
                    : $"Television came to {t.name}. Whole streets watch the same pictures at the same moment every night.", null, t.home);
            }
        }

        /// <summary>The latest big news: what the crier calls out, what the papers print.</summary>
        public string Headline(Tribe t)
        {
            var e = chronicle.keep.Count > 0 ? chronicle.keep[chronicle.keep.Count - 1] : null;
            if (e == null || world.minute - e.minute > 120L * World.MinutesPerDay) return null;
            return e.text;
        }

        /// <summary>Each morning a few grown-ups hear or read the news and think about it.</summary>
        void DailyNews()
        {
            foreach (var t in tribes)
            {
                if (t.extinct || t.media == 0) continue;
                var h = Headline(t); if (h == null) continue;
                var folk = Members(t.id);
                int n = Math.Min(3, folk.Count / 6 + 1);
                for (int i = 0; i < n; i++)
                {
                    var p = folk[(int)((world.Day * 7 + i * 13 + t.id) % folk.Count)];
                    if (!p.alive || !p.IsAdult) continue;
                    string lead = t.media == 1 ? "The crier called out:" : t.media == 2 ? "In the paper today:" : t.media == 3 ? "On the radio:" : "On the news tonight:";
                    p.Think(world.minute, $"{lead} {h}", "news" + world.Day);
                }
            }
        }

        // ------------------------------------------------------------ moving between towns

        /// <summary>Called when families move between towns (Travel.YearlyMigration): the arrivals at the gate or the
        /// port, a quarter of their own once there are many, and the homesick among the people we follow.</summary>
        void Arrived(Tribe from, Tribe to, int n)
        {
            to.arrivals += n; Moves++;
            to.arrivalsUntil = (world.minute / World.MinutesPerDay + 2 + rng.Range(0, 30)) * World.MinutesPerDay + 11 * 60;
            if (to.movedIn++ == 0)
                chronicle.Add(world, EventKind.Tribe, $"The first newcomers from {from.name} arrived in {to.name} with carts piled high, looking for work and cheaper bread.", null, to.home);
            if (!to.newQuarter && to.arrivals >= 800)
            {
                to.newQuarter = true; NewQuarters++;
                chronicle.Add(world, EventKind.Tribe, $"The newcomers in {to.name} have a whole quarter of their own now, with their own bakers, their own songs and their own way of talking.", null, to.home);
            }
        }

        /// <summary>Once a year the grown-ups who came from another people (their mother's) may miss it.</summary>
        void YearlyHomesick()
        {
            foreach (var p in people)
            {
                if (!p.alive || !p.IsAdult || (p.id + world.Year) % 4 != 0) continue;
                var mum = Get(p.motherId);
                if (mum != null && mum.tribe != p.tribe && mum.tribe >= 0)
                    p.Think(world.minute, $"I still dream of the place I grew up, with {TribeName(mum.tribe)}. The bread there tasted different.", "homesick" + world.Year);
            }
        }

        public bool InArrivals(Tribe t) => t != null && (TestArrivals || (world.minute < t.arrivalsUntil && world.minute > t.arrivalsUntil - 5 * 60));
        string TribeName(int id) => id >= 0 && id < tribes.Count ? tribes[id].name : "home";

        // ------------------------------------------------------------ the evening walk

        /// <summary>In the towns, from the Bronze Age, grown-ups with nothing pressing walk up and down the main street in
        /// the evening, talking (gated on a hash so the world's dice don't change).</summary>
        void EveningWalk(Person p, Tribe tribe, float distHome, Adder Add)
        {
            if (tribe.era < Era.BronzeAge || tribe.townsfolk < 60f || !p.IsAdult || IsAsleep(p) || distHome > 400f) return;
            float h = world.HourOfDay; if (h < 19.1f || h > 20.4f) return;
            if (p.hunger > 0.55f || p.fatigue > 0.7f || world.raining || world.TemperatureAt(tribe.home) < 4f) return;
            if (((p.id * 31 + world.Day * 17) & 3) != 0) return;
            float u = ((world.minute / 12 + p.id * 7) % 40) / 40f;      // up and down the street
            float s = u < 0.5f ? u * 2f : 2f - u * 2f;
            var spot = tribe.home + new Vec2(-30f + 60f * s, 4f + (p.id % 3) * 1.2f);
            if (h < 19.2f) EveningWalks++;
            Add(0.62f, ActionKind.Socialize, spot, p.AgeYears > 60f ? "In my day this street was all mud." : "What a lovely evening. Let's walk to the end and back.", 20);
        }

        void YearlyRound11()
        {
            YearlyPolitics11();
            YearlyMedia();
            YearlyHomesick();
        }

        void Round11Life(Person p, Tribe tribe, float distHome, Adder Add)
        {
            ProtestLife(p, tribe, distHome, Add);
            EveningWalk(p, tribe, distHome, Add);
        }
    }
}
