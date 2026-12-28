using System.Collections.Generic;

namespace SummerGemsAccess
{
    // What things look like, in the mod's own words, checked against pictures of the game.
    internal static class Texts
    {
        // The gems by the name of their model: a short name, and what a look shows.
        private static readonly Dictionary<string, string[]> Gems = new Dictionary<string, string[]>
        {
            { "Gems_01", new[] { "red and white striped shell", "A round, flattened seashell with red and white stripes running out from the middle, like a boiled sweet. Its opening is pale red." } },
            { "Gems_02", new[] { "spiky light blue shell", "A light blue shell with long, thin spikes sticking out all over, and a round pink opening." } },
            { "Gems_03", new[] { "tall blue shell", "A long, bright blue shell that winds up to a sharp point." } },
            { "Gems_04", new[] { "pink shell with orange dots", "A long pink shell that winds up to a sharp point, with orange polka dots all round it." } },
            { "Gems_06", new[] { "dark blue snail shell", "A plump, rounded snail shell, such a dark violet blue that it's nearly black." } },
            { "Gems_08", new[] { "dark green starfish", "A flat starfish with five arms, dark green, with little bumps all over." } },
            { "Gems_09", new[] { "pale pink disc full of holes", "A flat, rounded disc, pale pink, with rows of little square holes, like a sieve." } },
            { "Gems_11", new[] { "pale green bone", "A small, stubby bone with knobbly ends, pale green and smooth." } },
            { "Gems_14", new[] { "pale pink piece of coral", "A flat, pale pink piece with a dozen or so round holes side by side, like honeycomb." } },
            { "Gems_15", new[] { "dark brown pebble with a hole", "A flat, dark brown pebble, curved like a bean, with one round hole right through it." } },
            { "Gems_16", new[] { "puffy orange star", "A thick, puffy star with five short points, bright orange." } },
            { "Gems_21", new[] { "dark brown twig", "A straight piece of a twig, dark brown, with a short stub of a side branch near one end." } },
            { "Gems_23", new[] { "light blue marble", "A perfectly round marble, light blue, with a shiny white spot." } },
            { "Gems_24", new[] { "blue and green piece of tile", "A chunky piece of tile with pale pink sides. A straight line cuts its face in two: one half dark blue, the other bright green." } },
            { "Gems_25", new[] { "green piece of tile", "A chunky piece of tile with pale pink sides. Its face is bright green, with one dark blue corner." } },
            { "Gems_26", new[] { "six-sided tile with coloured rings", "A thick, six-sided piece of tile. On its face, one shape inside the other: orange outside, then a green ring, and dark blue in the middle." } },
            { "Gems_30", new[] { "pink glass heart", "A small, smooth piece of bright pink glass, shaped roughly like a heart, with a shiny spot." } },
            { "Gems_31", new[] { "dark blue sea glass", "A smooth, rounded piece of dark blue glass, a little like a triangle, with a shiny spot." } },
        };

        public static string GemName(string model) { return Gems.TryGetValue(model.Replace("(Clone)", ""), out string[] g) ? g[0] : "gem"; }
        // What matters first: a player who's running hears only the beginning.
        public static string InReach(string name) { return Controls.F("In reach: the " + name + ". {pick}: pick it up."); }
        public static string GemLook(string model) { return Gems.TryGetValue(model.Replace("(Clone)", ""), out string[] g) ? g[1] : ""; }

        // Pictures in speech bubbles and on the letters, by the name of the picture.
        private static readonly Dictionary<string, string> Pictures = new Dictionary<string, string>
        {
            { "Backpack", "a backpack" }, { "Bed", "a bed" }, { "Bernard", "a hermit crab" }, { "Book", "a book" }, { "Cat", "a cat" }, { "Cauldron", "a bubbling cauldron" }, { "Chair", "a chair" }, { "Clouds", "clouds" },
            { "Computer", "a computer" }, { "Controller", "a game controller" }, { "Coral", "coral" }, { "Cup", "a hot drink" }, { "Dog", "a dog" }, { "Drawing", "a child's drawing" }, { "Exclamation", "an exclamation mark" },
            { "Fart", "a green stink cloud" }, { "Feet", "feet" }, { "Fire", "a fire" }, { "Fish", "a fish" }, { "Fishes", "two fish" }, { "FloralHeart", "a heart made of flowers" }, { "Goose", "a goose" }, { "Hearts", "hearts" }, { "House", "a house" },
            { "Ink", "ink and a pen" }, { "Map", "a treasure map" }, { "Markers", "felt pens" }, { "Night", "a crescent moon" }, { "Paint", "tubes of paint" }, { "Paintbrush", "a paintbrush" }, { "Pee", "a puddle of pee" },
            { "Smile", "a smiling face" }, { "Seashell", "a seashell" }, { "Water", "a puddle of water" }, { "Rain", "a rain cloud" }, { "Poop", "a pile of poop" }, { "Rainbow", "a rainbow" }, { "Sun", "a smiling sun" }, { "Starfish", "a starfish" },
        };

        public static string Picture(string name) { return Pictures.TryGetValue(name, out string p) ? p : Speech.Tell.Words(name); }

        // Lines for a scene that plays by itself: from which second each is true.
        public static readonly Dictionary<string, KeyValuePair<float, string>[]> Scenes = new Dictionary<string, KeyValuePair<float, string>[]>
        {
            { "cutsceneDay1", new[] {
                At(0.6f, "The beach in the sun, painted in warm colours. Someone has drawn a spiral and a heart in the sand."),
                At(6.4f, "Mara and Leo stand waist-deep in the sea in front of the village, splashing. Mara holds out her arms; Leo throws his up, his eyes shut, laughing.") } },
            { "cutsceneDay2", new[] {
                At(0.6f, "Leo, seen from behind, throws a juice box over his shoulder. It lands in the sand. At the side, one of Mara's red tentacles curls into view."),
                At(6f, "The view follows a line of footprints past a second juice box, bright pink, with its straw still in."),
                At(12.5f, "Then Mara's face, close up. Her eyes are shut and the corners of her mouth turn down."),
                At(24f, "Later, by an old wooden rowing boat on the shore, Mara and Leo stand side by side, hand in hand."),
                At(29.5f, "Beside them a seagull holds a plastic bottle in its beak.") } },
            { "cutsceneDay3", new[] {
                At(0.6f, "The shore on a bright day, the village behind it."),
                At(4.2f, "Leo and Mara stand on either side of the old wooden rowing boat, smiling. Mara points at its planks."),
                At(12f, "On the wood, two little faces are now drawn side by side: a frog and an octopus girl.") } },
        };

        // The nights are alike: a long look across the water, then from behind.
        public static readonly KeyValuePair<float, string>[] Night =
        {
            At(0.4f, "Night. Across the dark water, the village windows glow, and a small motor boat floats by the shore. Mara and Leo sit side by side on the big rock at the water's edge, talking in picture bubbles."),
            At(15.8f, "Now from behind them: they look out over the sea to the lighthouse, its lamp lit, under the last orange light in the sky."),
        };

        private static KeyValuePair<float, string> At(float t, string s) { return new KeyValuePair<float, string>(t, s); }

        public const string Mara = "Mara, an octopus girl. Your red hair is a cap of tentacles whose tips curl out at the shoulders. You have pink skin, a top with cream and yellow stripes, and purple trousers.";
        public const string Leo = "Leo, a frog boy, sitting on top of the big rock at the water's edge with his feet dangling. He's green, with large round eyes, red cheeks and a light blue shirt, and he looks out over the bay.";
        public const string Beach = "A sandy bay in bright sun. Colourful houses with green shutters stand in a curve along the sand, red, yellow, turquoise, purple, green, pink and pale blue, with washing hung between them. The sea is turquoise, with a white edge of foam. On the far side of the water stands a lighthouse, striped blue and white.";
        // Mara starts at the same place each day. The sea is nearest, and a sighted player sees all this at once.
        public const string Start = "You stand on the sand, facing houses. The wreck of a wooden boat is close on your left, and the water is on your right.";
        // Measured: the view swings about 80 degrees a second. The rule that sight gives away at once.
        public const string Turning = "The view turns after you: hold left or right for about a second, or back for two, and that way has become forward. ";
        public const string Title = "The title picture: a blurred beach with a curved row of colourful houses under a blue sky with round clouds, and Summer Gems in big golden letters.";
        public const string Book = "An open notebook on a wooden table. The left page is covered in crayon drawings: a sun, a cloud, waves and hearts. Coloured pencils, a pink eraser and a red envelope lie around it. The letter is written on the right page.";
        public const string Ending = "A painting of the shore: the colourful village, rocks, foaming water and the old wooden rowing boat on the sand. In front of it lies a letter on brown paper with four numbered tabs down its side, and next to it a panel with the gems you chose.";
        public const string Credits = "The title picture again, dark and blue as if at dusk. Above the names is the game's logo, and below them the logo of the makers, 3 of Cups: three little cups in a triangle, each with a heart on it.";
    }
}
