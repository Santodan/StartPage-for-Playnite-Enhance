using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LandingPage.Settings
{
    // Step 25.16 (owner request): the intros and transition clips that come with the extension (from examples/media in the
    // repository, packed as Resources/Examples). Only files that are really there are offered.
    public sealed class ExampleMedia
    {
        public string Name { get; private set; }
        public string Text { get; private set; }
        public string Path { get; private set; }
        // Transition clips with a see-through background play over the page change; the others cover it.
        public TransitionMediaPlacement Placement { get; private set; }

        private static ExampleMedia Item(string file, string name, string text, bool seeThrough = false)
            => new ExampleMedia { Path = file, Name = name, Text = text, Placement = seeThrough ? TransitionMediaPlacement.OverEffect : TransitionMediaPlacement.Instead };

        public static IReadOnlyList<ExampleMedia> Intros() => Existing("Intros",
            Item("neon-horizon.mp4", "Neon horizon", "A neon grid and a rising sun"),
            Item("particle-ring.mp4", "Particle ring", "Particles lock into a glowing ring"),
            Item("curtain-reveal.mp4", "Curtain", "Dark curtains slide apart"),
            Item("neon-sign.gif", "Neon sign", "StartPage flickers on in neon"),
            Item("glitch-title.gif", "Glitch title", "The title glitches in"));

        public static IReadOnlyList<ExampleMedia> Transitions() => Existing("Transitions",
            Item("stripes-sweep.gif", "Stripes", "Blue and gold stripes sweep across"),
            Item("diamonds.gif", "Diamonds", "Diamonds fill the page"),
            Item("pixel-dissolve.mp4", "Pixels", "Retro squares fill and clear"),
            Item("lightning-flash.gif", "Lightning", "A bolt and a bright flash"),
            Item("glitch.gif", "Glitch", "Color slices and noise"),
            Item("burst-ring.gif", "Gold burst", "A ring and rays over the pages", true),
            Item("comet-swoosh.gif", "Comet", "Flies across the pages", true),
            Item("confetti.gif", "Confetti", "Falls over the pages", true),
            Item("light-sweep.gif", "Light sweep", "A band of light crosses", true),
            Item("heartbeat-pulse.gif", "Heartbeat", "A heart beats over the pages", true));

        private static IReadOnlyList<ExampleMedia> Existing(string folder, params ExampleMedia[] items)
        {
            try
            {
                var root = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(ExampleMedia).Assembly.Location) ?? string.Empty, "Resources", "Examples", folder);
                foreach (var item in items) item.Path = System.IO.Path.Combine(root, item.Path);
                return items.Where(item => File.Exists(item.Path)).ToList();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) { return new ExampleMedia[0]; }
        }
    }
}
