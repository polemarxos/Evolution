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
        // Era 6: Engines and wires
        Steel, Chemistry, Telegraph, Combustion, Oil, Telephone, Radio, Flight, Antibiotics,
        // Era 7: The modern world
        Cars, Concrete, Plastics, Television, Transistor, NuclearFission, Rocketry,
        // Era 8: The information age
        Computers, Internet, SolarPower, WindPower, Satellites, Genetics, MobilePhones,
        // Era 9: The near future
        ArtificialIntelligence, Robotics, FusionPower, GeneEditing, Superconductors, ReusableRockets,
        // Era 10: The space age
        SpaceStations, MoonBase, SpaceElevator, AsteroidMining, Starships,
        // Era 11: Far beyond
        Nanotechnology, MindUpload, OrbitalRing, DysonSwarm, Interstellar, Transcendence,
        Count
    }

    public enum Era { OldStoneAge, NewStoneAge, BronzeAge, IronAge, MillsAndPrint, Industry, EnginesAndWires, Modern, Information, NearFuture, SpaceAge, FarBeyond }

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
        public static readonly string[] EraNames = { "Old Stone Age", "New Stone Age", "Copper & Bronze Age", "Iron Age", "Age of Mills & Print", "Industrial Age",
            "Age of Engines & Wires", "Modern Age", "Information Age", "Near Future", "Space Age", "Far Beyond" };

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
            Add(Idea.Smelting, "Copper smelting", "Green-streaked rock in a hot kiln bleeds shining copper.", "Metal", 0.65f, 2, "≈7,000 years ago", Idea.Kiln, Idea.Charcoal).insight = true;
            Add(Idea.Metalwork, "Copper tools", "Hammer copper into a knife sharper than flint.", "Better tools", 0.6f, 2, "≈7,000 years ago", Idea.Smelting).insight = true;
            Add(Idea.Bronze, "Bronze", "Copper melted with grey tin stone becomes hard bronze.", "Strong tools and blades", 0.65f, 2, "≈5,300 years ago", Idea.Metalwork).insight = true;
            Add(Idea.Wheel, "The wheel", "A round slice of log turns on a stick: carts carry heavy loads.", "Carry much more", 0.75f, 2, "≈5,500 years ago", Idea.StoneAxe, Idea.Counting).insight = true;
            Add(Idea.Riding, "Riding horses", "A tamed horse carries a person faster than any runner.", "Travel and hunt far", 0.7f, 2, "≈5,500 years ago", Idea.Herding).insight = true;
            Add(Idea.Masonry, "Stone houses", "Cut stones stacked with mud make walls that last forever.", "Warm stone homes", 0.6f, 2, "≈9,000 years ago", Idea.Longhouse).insight = true;
            Add(Idea.Sail, "Sails", "Woven cloth on a pole lets the wind push the boat.", "Fast voyages", 0.6f, 2, "≈7,000 years ago", Idea.Boats, Idea.Weaving).insight = true;
            Add(Idea.Writing, "Writing", "Marks on clay that stand for words. Knowledge outlives people.", "Knowledge is never lost", 0.85f, 2, "≈5,200 years ago", Idea.Counting, Idea.Pottery).insight = true;
            Add(Idea.Irrigation, "Irrigation", "Ditches lead pond water to the fields in dry summers.", "Harvests even in drought", 0.6f, 2, "≈8,000 years ago", Idea.Planting, Idea.Calendar).insight = true;
            Add(Idea.Plough, "Plough", "An ox drags a sharp wood blade through the earth.", "Much bigger fields", 0.65f, 2, "≈6,000 years ago", Idea.Herding, Idea.Planting).insight = true;
            // ---- Iron Age
            Add(Idea.Ironworking, "Iron", "Rust-red stone in a very hot furnace gives iron, hammered while glowing.", "Hard, common metal", 0.7f, 3, "≈3,200 years ago", Idea.Bronze, Idea.Charcoal).insight = true;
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

            // ---- Engines and wires
            Add(Idea.Steel, "Steel", "Air blown through molten iron burns away the brittleness: steel, cheap and strong.", "Bridges, rails, towers", 0.85f, 6, "1856", Idea.SteamPower, Idea.Ironworking).insight = true;
            Add(Idea.Chemistry, "Chemistry", "Every substance is made of a few elements that join by fixed rules.", "Dyes, fertiliser, medicines", 0.85f, 6, "≈1790", Idea.Science, Idea.Glass).insight = true;
            Add(Idea.Telegraph, "Telegraph", "Pulses of current along a wire carry words across the land in an instant.", "News travels at once", 0.8f, 6, "1837", Idea.Electricity).insight = true;
            Add(Idea.Combustion, "Combustion engine", "Fuel exploding inside a cylinder pushes the piston: a small, strong engine.", "Engines everywhere", 0.88f, 6, "1876", Idea.SteamPower, Idea.Steel).insight = true;
            Add(Idea.Oil, "Oil", "Black rock oil, boiled and split, gives fuel that burns hotter than coal.", "Fuel for engines (and smoke)", 0.8f, 6, "1859", Idea.Chemistry).insight = true;
            Add(Idea.Telephone, "Telephone", "A voice turned into current and back again speaks across the island.", "People talk far apart", 0.8f, 6, "1876", Idea.Telegraph).insight = true;
            Add(Idea.Radio, "Radio", "Invisible waves through the air carry voices and music to every home.", "Broadcasts", 0.85f, 6, "1895", Idea.Telephone, Idea.Mathematics).insight = true;
            Add(Idea.Flight, "Powered flight", "A light engine and curved wings lift a machine into the air.", "Aeroplanes", 0.9f, 6, "1903", Idea.Combustion).insight = true;
            Add(Idea.Antibiotics, "Antibiotics", "A mould that kills the tiny living things which cause fever.", "Fevers and wounds rarely kill", 0.88f, 6, "1928", Idea.Chemistry, Idea.Vaccines).insight = true;
            // ---- Modern
            Add(Idea.Cars, "Motor cars", "A combustion engine on four rubber wheels: anyone can travel far and fast.", "Roads and cars", 0.8f, 7, "1886-1908", Idea.Combustion, Idea.Oil).insight = true;
            Add(Idea.Concrete, "Reinforced concrete", "Stone poured as a liquid around steel bars sets into any shape.", "Tall buildings, big bridges", 0.75f, 6, "1867-1900", Idea.Steel, Idea.Masonry).insight = true;
            Add(Idea.Plastics, "Plastics", "Oil chains reshaped into a material that can be anything.", "Cheap goods (and waste)", 0.8f, 7, "1907", Idea.Oil, Idea.Chemistry).insight = true;
            Add(Idea.Television, "Television", "Pictures sent through the air with the sound.", "Everyone sees the news", 0.85f, 7, "1927", Idea.Radio).insight = true;
            Add(Idea.Transistor, "Transistor", "A sliver of crystal switches current with no moving parts.", "Electronics", 0.9f, 7, "1947", Idea.Radio, Idea.Chemistry).insight = true;
            Add(Idea.NuclearFission, "Splitting the atom", "Heavy atoms split apart release unimaginable energy.", "Atomic power - and atomic bombs", 0.93f, 7, "1938-1945", Idea.Chemistry, Idea.Mathematics, Idea.Electricity).insight = true;
            Add(Idea.Rocketry, "Rockets", "Burning fuel thrown out behind pushes a vessel up through the sky.", "Launches into space", 0.9f, 7, "1926-1957", Idea.Combustion, Idea.Mathematics, Idea.Steel).insight = true;
            // ---- Information
            Add(Idea.Computers, "Computers", "Millions of tiny switches follow written instructions and calculate anything.", "Invention speeds up again", 0.9f, 8, "1945-1975", Idea.Transistor, Idea.Mathematics).insight = true;
            Add(Idea.Internet, "The internet", "Computers linked across the world share every page of knowledge.", "All knowledge shared", 0.85f, 8, "1969-1991", Idea.Computers, Idea.Telephone).insight = true;
            Add(Idea.SolarPower, "Solar power", "Sunlight on crystal panels turns straight into current.", "Clean power", 0.82f, 8, "1954-2010", Idea.Transistor).insight = true;
            Add(Idea.WindPower, "Wind turbines", "Tall blades turn generators in the sea wind.", "Clean power", 0.75f, 8, "1980-2000", Idea.Electricity, Idea.Steel, Idea.Plastics).insight = true;
            Add(Idea.Satellites, "Satellites", "A machine circling high above sees the whole island and carries messages.", "Weather forecasts, navigation", 0.88f, 8, "1957", Idea.Rocketry, Idea.Radio).insight = true;
            Add(Idea.Genetics, "Genetics", "Life is written in a long code inside every cell.", "Medicine of the code", 0.9f, 8, "1953-2003", Idea.Chemistry, Idea.Optics, Idea.Computers).insight = true;
            Add(Idea.MobilePhones, "Mobile phones", "A computer in every pocket that speaks to every other.", "Everyone connected", 0.82f, 8, "1973-2007", Idea.Internet, Idea.Satellites).insight = true;
            // ---- Near future
            Add(Idea.ArtificialIntelligence, "Artificial intelligence", "Machines that learn from everything ever written begin to think alongside people.", "Invention runs much faster", 0.94f, 9, "now and coming", Idea.Computers, Idea.Internet).insight = true;
            Add(Idea.Robotics, "Robots", "Machines with hands and eyes do the heavy and the dangerous work.", "Work without toil", 0.88f, 9, "coming", Idea.ArtificialIntelligence, Idea.Steel).insight = true;
            Add(Idea.FusionPower, "Fusion power", "Light atoms pressed together like in the sun: endless clean energy.", "Endless clean power", 0.95f, 9, "not yet", Idea.NuclearFission, Idea.Superconductors).insight = true;
            Add(Idea.GeneEditing, "Gene editing", "The code of life corrected letter by letter: inherited illness ends.", "Long healthy lives", 0.9f, 9, "2012 and coming", Idea.Genetics).insight = true;
            Add(Idea.Superconductors, "Superconductors", "Materials that carry current with no loss at all.", "Powerful magnets, maglev trains", 0.9f, 9, "not yet at room temperature", Idea.Chemistry, Idea.Computers).insight = true;
            Add(Idea.ReusableRockets, "Reusable rockets", "Rockets that land again and fly the next day make space cheap.", "Space for many", 0.88f, 9, "2015 and coming", Idea.Rocketry, Idea.Computers).insight = true;
            // ---- Space age
            Add(Idea.SpaceStations, "Space stations", "People live for years in a home circling high above the island.", "A home in orbit", 0.88f, 10, "1971 / 1998 (small ones)", Idea.ReusableRockets).insight = true;
            Add(Idea.MoonBase, "Moon base", "A settlement under the dust of the moon, built by robots.", "People on another world", 0.9f, 10, "not yet", Idea.SpaceStations, Idea.Robotics).insight = true;
            Add(Idea.SpaceElevator, "Space elevator", "A cable from the ground to beyond the sky: lifts ride up to orbit.", "Space as easy as a train ride", 0.95f, 10, "not yet", Idea.Superconductors, Idea.SpaceStations).insight = true;
            Add(Idea.AsteroidMining, "Asteroid mining", "Flying mountains of metal brought home: no more digging the island.", "Metals without mines", 0.9f, 10, "not yet", Idea.SpaceStations, Idea.Robotics).insight = true;
            Add(Idea.Starships, "Starships", "Great ships built in orbit cross between the planets.", "Voyages between worlds", 0.93f, 10, "not yet", Idea.MoonBase, Idea.FusionPower).insight = true;
            // ---- Far beyond
            Add(Idea.Nanotechnology, "Nanotechnology", "Machines the size of molecules build anything atom by atom.", "Matter shaped at will", 0.95f, 11, "not yet", Idea.Robotics, Idea.GeneEditing).insight = true;
            Add(Idea.MindUpload, "Minds in machines", "A whole mind copied into a machine lives on after the body.", "Death is no longer the end", 0.97f, 11, "not yet", Idea.ArtificialIntelligence, Idea.Genetics, Idea.Nanotechnology).insight = true;
            Add(Idea.OrbitalRing, "Orbital ring", "A ring of cities around the whole planet, high in the sky.", "Billions could live above", 0.96f, 11, "not yet", Idea.SpaceElevator, Idea.AsteroidMining).insight = true;
            Add(Idea.DysonSwarm, "Dyson swarm", "A cloud of mirrors and panels around the sun catches its light.", "The sun's whole power", 0.97f, 11, "not yet", Idea.OrbitalRing, Idea.Starships).insight = true;
            Add(Idea.Interstellar, "To the stars", "A ship that sails for centuries to another sun.", "A second home among the stars", 0.97f, 11, "not yet", Idea.Starships, Idea.FusionPower).insight = true;
            Add(Idea.Transcendence, "Transcendence", "Minds, machines and stars become one thought, wider than the sky.", "The end of the journey", 0.99f, 11, "never yet", Idea.MindUpload, Idea.DysonSwarm, Idea.Interstellar).insight = true;

            // Bands need enough people and words for complex ideas.
            foreach (var d in Defs)
            {
                if (d == null) continue;
                // later ages need whole towns and cities: the townsfolk count too (see Towns.cs)
                d.minPeople = d.era switch { 0 => 2, 1 => 8, 2 => 16, 3 => 28, 4 => 45, 5 => 70, 6 => 400, 7 => 2000, 8 => 10000, 9 => 40000, 10 => 100000, _ => 250000 };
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
