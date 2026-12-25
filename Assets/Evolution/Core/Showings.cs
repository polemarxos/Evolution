using System;
using System.Collections.Generic;
using System.Linq;

namespace Evolution.Core
{
    /// <summary>A new thing found: the one who found it shows it off, and the others come running to see.</summary>
    public class Showing { public int who, tribe; public Idea idea; public long until; public Vec2 at; public bool firstEver; }

    public partial class Simulation
    {
        [NonSerialized] public readonly List<Showing> showings = new List<Showing>();
        public event Action<Showing> OnShowing;
        [NonSerialized] public int ShowingsHeld;

        void StartShowing(Person p, Idea idea, bool firstEver)
        {
            if (p == null || p.tribe < 0 || p.AgeYears < 6f) return;
            showings.RemoveAll(s => world.minute > s.until);
            if (showings.Any(s => s.tribe == p.tribe)) return;      // one at a time
            var s = new Showing { who = p.id, tribe = p.tribe, idea = idea, until = world.minute + 100, at = p.pos, firstEver = firstEver };
            showings.Add(s); ShowingsHeld++;
            OnShowing?.Invoke(s);
        }

        /// <summary>What the finder says while showing it.</summary>
        public static string ShowWords(Idea i) => i switch
        {
            Idea.Wheel => "See how it rolls? Round and round!",
            Idea.Pottery or Idea.FiredClay => "Clay that the fire made hard. It holds water!",
            Idea.Bow => "Pull the string back... and let go!",
            Idea.FireByFriction or Idea.FireBySparks => "Watch: I make fire with my own hands!",
            Idea.Boats => "It floats, and it carries me!",
            Idea.Sail => "The wind pushes it. No paddling!",
            Idea.Weaving => "Threads over and under, and it is cloth!",
            Idea.Baking => "Bread! Taste it!",
            Idea.Music => "Listen to the sound it makes!",
            Idea.Painting => "Look at the wall: it is the deer we hunted!",
            Idea.Smelting or Idea.Bronze or Idea.Metalwork => "Metal from stone! See how it shines!",
            Idea.Writing => "These marks say what I said. They will say it after I am gone.",
            Idea.Plough => "It cuts the earth so the seed goes in deep.",
            _ => "I found a new way. Come and see!"
        };

        public Showing ShowingOf(int tribe)
        {
            foreach (var s in showings) if (s.tribe == tribe && world.minute <= s.until) return s;
            return null;
        }

        /// <summary>For the visual test: a showing now, by this person.</summary>
        public Showing TestShowing(Person p, Idea idea)
        {
            showings.RemoveAll(x => x.tribe == p.tribe);
            StartShowing(p, idea, true);
            return ShowingOf(p.tribe);
        }
    }
}
