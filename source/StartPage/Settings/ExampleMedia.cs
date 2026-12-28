using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace LandingPage.Settings
{
    // Step 25.16 (owner request): the ready-made intros and transition clips (examples/media in the repository).
    // After 1.0.0 they are no longer in the package: a clip is downloaded once, when it is first chosen, and kept in the
    // extension's data folder. Settings that still point into the package of 1.0.0 find the downloaded file (Resolve).
    public sealed class ExampleMedia
    {
        private const string Source = "https://raw.githubusercontent.com/Santodan/StartPage-for-Playnite-Enhance/v1.0.0/examples/media/";
        private const int TimeoutMs = 60000, RetryMs = 300000;

        public string Name { get; private set; }
        public string Text { get; private set; }
        public string Path { get; private set; }
        // Transition clips with a see-through background play over the page change; the others cover it.
        public TransitionMediaPlacement Placement { get; private set; }
        private string file, folder, hash;

        // For tests: where the clips are kept, and the folder or address they come from.
        internal static string FolderOverride { get; set; }
        internal static string SourceOverride { get; set; }

        private static ExampleMedia Item(string folder, string file, int size, string hash, string name, string text, bool seeThrough = false)
            => new ExampleMedia
            {
                folder = folder, file = file, hash = hash, Name = name,
                Text = text + " (" + (size / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture) + " MB, downloaded the first time)",
                Placement = seeThrough ? TransitionMediaPlacement.OverEffect : TransitionMediaPlacement.Instead
            };

        private static readonly ExampleMedia[] all =
        {
            Item("Intros", "neon-horizon.mp4", 946962, "D319A33301952E0B52553225E391C880B76AB5810A8E7CF2F255D1AADAFF4020", "Neon horizon", "A neon grid and a rising sun"),
            Item("Intros", "particle-ring.mp4", 896349, "E83E3CAB0AE773983B8601165C5708D18FE50EA931DE46AF9BC68D2A0FA3CE6B", "Particle ring", "Particles lock into a glowing ring"),
            Item("Intros", "curtain-reveal.mp4", 123983, "2784020BBB486EBE99FE4C96BE59AFBFDC773D6722F493C20D203CBF33C3616A", "Curtain", "Dark curtains slide apart"),
            Item("Intros", "neon-sign.gif", 487950, "2117B7BB855B76965BA1FE1AD7B9029710DC083EE3DC07A0904887D8E1C0712D", "Neon sign", "StartPage flickers on in neon"),
            Item("Intros", "glitch-title.gif", 251539, "F9C243CA37E96C567F38BBA7A00AD9475239214C4F32151BA39BBB62782F7E36", "Glitch title", "The title glitches in"),
            Item("Transitions", "stripes-sweep.gif", 92283, "2AFC21AC0E2DB8065676E02637AE0ECF6694C9C2151F177412577035F4F5B4B6", "Stripes", "Blue and gold stripes sweep across"),
            Item("Transitions", "diamonds.gif", 236643, "D856D7455EFC0FC3F253F75DF7BC354FFD528ECFE9C02CF810B3884E62368F0D", "Diamonds", "Diamonds fill the page"),
            Item("Transitions", "pixel-dissolve.mp4", 116810, "49BF0C6DC00042A3467ED302CF6EB3F7FBA9F571F2128F8837CCC7F5F8D1CEC2", "Pixels", "Retro squares fill and clear"),
            Item("Transitions", "lightning-flash.gif", 190443, "EE4CC6591F0CA737E7523D6CA179F1CC67812BA717F041CD568424EDFFEA7628", "Lightning", "A bolt and a bright flash"),
            Item("Transitions", "glitch.gif", 1306157, "C67A7F125591B28BA80A69FC1725EFEE367564F37EC17FF68D4BE18D619D9698", "Glitch", "Color slices and noise"),
            Item("Transitions", "burst-ring.gif", 208339, "18BBB03D746A0BDA907E7DD50996D3B03134B35098ABFB8B43C6F99A68A62397", "Gold burst", "A ring and rays over the pages", true),
            Item("Transitions", "comet-swoosh.gif", 536901, "B07C1090C0209C91612E9CBD6FEF8A26DD2451C83112C6BF7F4DE90E321E253B", "Comet", "Flies across the pages", true),
            Item("Transitions", "confetti.gif", 73563, "6A415FA2E2812881742347C81AFC3EC8452D8E2688B32480F0EE6D8374BB82D0", "Confetti", "Falls over the pages", true),
            Item("Transitions", "light-sweep.gif", 392535, "5C10ECC78579C33D9AF38448CCDAEA1FCC0BCFD6D71EB13C48C138E4E9CCAF22", "Light sweep", "A band of light crosses", true),
            Item("Transitions", "heartbeat-pulse.gif", 911580, "2B3C449A55D19F62FB191069D6ABB9E33CF421FC863E62C2060855A76927CB7B", "Heartbeat", "A heart beats over the pages", true)
        };

        public static IReadOnlyList<ExampleMedia> Intros() => List("Intros");
        public static IReadOnlyList<ExampleMedia> Transitions() => List("Transitions");

        private static IReadOnlyList<ExampleMedia> List(string folder)
        {
            var items = all.Where(item => item.folder == folder).ToList();
            foreach (var item in items) item.Path = item.Target;
            return items.Where(item => item.Path != null).ToList();
        }

        private static string Root
        {
            get
            {
                if (FolderOverride != null) return FolderOverride;
                try { return LandingPageExtension.Instance?.GetPluginUserDataPath(); }
                catch (Exception) { return null; }
            }
        }

        private string Target
        {
            get
            {
                var root = Root;
                return string.IsNullOrEmpty(root) ? null : System.IO.Path.Combine(root, "Examples", folder, file);
            }
        }

        // The example a saved path means: ...\Examples\<Intros or Transitions>\<file>, in the old package or in the data folder.
        private static ExampleMedia Find(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var parts = path.Split('\\', '/');
            if (parts.Length < 3 || !string.Equals(parts[parts.Length - 3], "Examples", StringComparison.OrdinalIgnoreCase)) return null;
            return all.FirstOrDefault(item => string.Equals(item.folder, parts[parts.Length - 2], StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.file, parts[parts.Length - 1], StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The file to play for a saved path. A missing example is fetched in the background, so it plays the next time.</summary>
        public static string Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || File.Exists(path)) return path;
            var item = Find(path); var target = item?.Target;
            if (target == null) return path;
            if (!File.Exists(target)) { var ignored = item.DownloadOnceAsync(false); }
            return target;
        }

        public static bool NeedsDownload(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || File.Exists(path)) return false;
            var target = Find(path)?.Target;
            return target != null && !File.Exists(target);
        }

        /// <summary>Downloads the example a path means, if it is not there yet. False when it could not be downloaded.</summary>
        public static Task<bool> DownloadAsync(string path) => NeedsDownload(path) ? Find(path).DownloadOnceAsync(true) : Task.FromResult(true);

        private static readonly object gate = new object();
        private Task<bool> download;
        private DateTime failedUtc;

        private Task<bool> DownloadOnceAsync(bool asked)
        {
            lock (gate)
            {
                if (download != null && !download.IsCompleted) return download;
                // Without a connection, a page change must not try again every time.
                if (!asked && (DateTime.UtcNow - failedUtc).TotalMilliseconds < RetryMs) return Task.FromResult(false);
                var target = Target;
                return download = Task.Run(() => DownloadFileAsync(target));
            }
        }

        private async Task<bool> DownloadFileAsync(string target)
        {
            var part = target + ".part";
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
                using (var client = new WebClient())
                {
                    var loading = client.DownloadFileTaskAsync(new Uri((SourceOverride ?? Source) + folder.ToLowerInvariant() + "/" + file), part);
                    if (await Task.WhenAny(loading, Task.Delay(TimeoutMs)).ConfigureAwait(false) != loading) client.CancelAsync();
                    await loading.ConfigureAwait(false);
                }
                if (!string.Equals(HashOf(part), hash, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The downloaded file is not the expected one.");
                if (File.Exists(target)) File.Delete(target);
                File.Move(part, target);
                return true;
            }
            catch (Exception ex)
            {
                lock (gate) failedUtc = DateTime.UtcNow;
                LandingPageExtension.logger?.Warn(ex, "The example clip " + file + " could not be downloaded.");
                try { File.Delete(part); } catch (Exception) { }
                return false;
            }
        }

        private static string HashOf(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }
    }
}
