using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

namespace LandingPage.Models
{
    // A game the store suggests as similar; it may or may not be in the library.
    public sealed class StoreSuggestion
    {
        public string Store { get; set; }
        public string Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public string FallbackImageUrl { get; set; }
        public string StoreUrl { get; set; }
    }

    // Step 25.3 follow-up: "similar games" from the stores for games imported by Playnite's Steam and GOG libraries.
    // Steam: the public "More like this" page (HTML, first block of similar games). GOG: the public recommendations API (JSON).
    // Results are kept for the Playnite session; failures are not kept, so a later refresh tries again.
    public static class StoreSimilarGames
    {
        public static readonly Guid SteamPluginId = new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab");
        public static readonly Guid GogPluginId = new Guid("aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e");
        private static readonly ConcurrentDictionary<string, Task<List<StoreSuggestion>>> cache = new ConcurrentDictionary<string, Task<List<StoreSuggestion>>>();
        private static readonly Lazy<HttpClient> client = new Lazy<HttpClient>(() =>
        {
            var http = new HttpClient(new HttpClientHandler { UseCookies = false, AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("StartPage-Enhanced/" + typeof(StoreSimilarGames).Assembly.GetName().Version.ToString(3));
            http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
            return http;
        });
        // Test hook: replaces the download (url -> body).
        internal static Func<string, Task<string>> Download = url => client.Value.GetStringAsync(url);
        internal static HttpClient Client => client.Value;

        public static string StoreFor(Game game) => StoreId(game, out var _);
        // The store and the game's id in it: from Playnite's Steam or GOG library, or, for any other game (manually added,
        // other stores), the Steam app that Extra Metadata Loader matched to it (its cached <game id>_SteamAppDetails.json).
        public static string StoreId(Game game, out string id)
        {
            id = null;
            if (game == null) return null;
            if (!string.IsNullOrWhiteSpace(game.GameId) && game.GameId.All(char.IsDigit))
            {
                if (game.PluginId == SteamPluginId) { id = game.GameId; return "Steam"; }
                if (game.PluginId == GogPluginId) { id = game.GameId; return "GOG"; }
            }
            id = ExtraMetadataSteamId(game.Id);
            return id == null ? null : "Steam";
        }
        private static readonly ConcurrentDictionary<Guid, string> extraMetadataIds = new ConcurrentDictionary<Guid, string>();
        // Test hook and override: the folder holding Extra Metadata Loader's data.
        public static string ExtraMetadataFolderOverride { get; set; }
        public static string ExtraMetadataSteamId(Guid gameId)
        {
            if (gameId == Guid.Empty) return null;
            return extraMetadataIds.GetOrAdd(gameId, id =>
            {
                try
                {
                    var folder = ExtraMetadataFolderOverride;
                    if (string.IsNullOrEmpty(folder))
                    {
                        var api = LandingPageExtension.Instance?.PlayniteApi;
                        if (api == null) return null;
                        folder = System.IO.Path.Combine(api.Paths.ExtensionsDataPath, "705fdbca-e1fc-4004-b839-1d040b8b4429");
                    }
                    var file = System.IO.Path.Combine(folder, id + "_SteamAppDetails.json");
                    if (!System.IO.File.Exists(file)) return null;
                    var key = (JObject.Parse(System.IO.File.ReadAllText(file)).Properties().FirstOrDefault())?.Name;
                    return !string.IsNullOrEmpty(key) && key.All(char.IsDigit) ? key : null;
                }
                catch (Exception) { return null; }
            });
        }

        public static Task<List<StoreSuggestion>> GetAsync(Game game)
        {
            var store = StoreId(game, out var storeId);
            if (store == null) return Task.FromResult(new List<StoreSuggestion>());
            var key = store + ":" + storeId;
            var task = cache.GetOrAdd(key, _ => Fetch(store, storeId));
            Trim(key);
            task.ContinueWith(done => { if (done.IsFaulted || done.IsCanceled) cache.TryRemove(key, out var _); }, TaskScheduler.Default);
            return task;
        }

        // Step 26.2: only the results used last stay in memory.
        internal const int MostResults = 50;
        internal static int ResultCount => cache.Count;
        private static readonly LinkedList<string> recent = new LinkedList<string>();
        private static void Trim(string key)
        {
            lock (recent)
            {
                recent.Remove(key); recent.AddFirst(key);
                while (recent.Count > MostResults) { cache.TryRemove(recent.Last.Value, out var _); recent.RemoveLast(); }
            }
        }

        private static async Task<List<StoreSuggestion>> Fetch(string store, string id)
        {
            if (store == "Steam") return ParseSteam(await Download("https://store.steampowered.com/recommended/morelike/app/" + id + "/").ConfigureAwait(false), id);
            return ParseGog(await Download("https://recommendations-api.gog.com/v1/recommendations/similar/" + id).ConfigureAwait(false), id);
        }

        private static readonly Regex steamCapsule = new Regex(@"<a\b[^>]*class=""similar_grid_capsule""[^>]*>", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2));
        private static readonly Regex steamAttribute = new Regex(@"\b(?<name>data-ds-appid|href)=""(?<value>[^""]*)""", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2));
        private static readonly Regex steamLink = new Regex(@"/app/(?<id>\d+)/(?<slug>[^/?""]*)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2));

        // The page lists several blocks (similar, upcoming, top sellers...); only the first ("released") is the similar list.
        public static List<StoreSuggestion> ParseSteam(string html, string ownId = null)
        {
            var result = new List<StoreSuggestion>();
            if (string.IsNullOrEmpty(html)) return result;
            var start = html.IndexOf("id=\"released\"", StringComparison.OrdinalIgnoreCase);
            if (start < 0) return result;
            var end = html.Length;
            foreach (var marker in new[] { "id=\"comingsoon\"", "id=\"newreleases\"", "id=\"topselling\"" })
            {
                var index = html.IndexOf(marker, start + 1, StringComparison.OrdinalIgnoreCase);
                if (index > start && index < end) end = index;
            }
            var section = html.Substring(start, end - start);
            foreach (Match capsule in steamCapsule.Matches(section))
            {
                string appId = null, href = null;
                foreach (Match attribute in steamAttribute.Matches(capsule.Value))
                    if (attribute.Groups["name"].Value.Equals("href", StringComparison.OrdinalIgnoreCase)) href = WebUtility.HtmlDecode(attribute.Groups["value"].Value);
                    else appId = attribute.Groups["value"].Value;
                var link = href == null ? null : steamLink.Match(href);
                // The link's id is the real game (a capsule image can belong to another app).
                var id = link != null && link.Success ? link.Groups["id"].Value : appId;
                if (string.IsNullOrEmpty(id) || id == ownId || result.Any(item => item.Id == id)) continue;
                var slug = link != null && link.Success ? Uri.UnescapeDataString(link.Groups["slug"].Value) : string.Empty;
                result.Add(new StoreSuggestion
                {
                    Store = "Steam", Id = id, Name = string.IsNullOrWhiteSpace(slug) ? "Steam app " + id : slug.Replace('_', ' ').Trim(),
                    ImageUrl = "https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/" + id + "/library_600x900.jpg",
                    FallbackImageUrl = "https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/" + id + "/header.jpg",
                    StoreUrl = "https://store.steampowered.com/app/" + id + "/"
                });
            }
            return result;
        }

        public static List<StoreSuggestion> ParseGog(string json, string ownId = null)
        {
            var result = new List<StoreSuggestion>();
            if (string.IsNullOrWhiteSpace(json)) return result;
            if (!(JObject.Parse(json)["products"] is JArray products)) return result;
            foreach (var product in products.OfType<JObject>())
            {
                var id = (string)product["product_id"];
                var details = product["details"] as JObject;
                if (string.IsNullOrEmpty(id) || details == null || id == ownId || result.Any(item => item.Id == id)) continue;
                result.Add(new StoreSuggestion
                {
                    Store = "GOG", Id = id, Name = (string)details["title"] ?? ("GOG product " + id),
                    ImageUrl = (string)details["image_url"], FallbackImageUrl = (string)details["image_horizontal_url"],
                    StoreUrl = (string)details["store_url"] ?? "https://www.gog.com/"
                });
            }
            return result;
        }

        // The library game a store suggestion points to, when it is already owned.
        public static Dictionary<string, Game> OwnedIndex(IEnumerable<Game> library)
        {
            var index = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase);
            foreach (var game in library)
            {
                var store = StoreId(game, out var storeId);
                if (store != null && !index.ContainsKey(store + ":" + storeId)) index[store + ":" + storeId] = game;
            }
            return index;
        }
    }

    // Step 25.3 follow-up: a trailer for Steam games that have no downloaded (Extra Metadata Loader) trailer.
    // Steam's store API (appdetails) lists the game's trailers. WPF's video player cannot open https addresses (MediaPlayer.Open
    // throws), but plays http ones, and Steam's video servers answer on http, so trailers are streamed over http:
    //  1. the trailer's MP4 (store_trailers/<id>/movie480.mp4 or movie_max.mp4, with sound; most trailers have one),
    //  2. the older address of that MP4 (store_item_assets/steam/apps/<id>/...),
    //  3. the short microtrailer next to the trailer's streaming playlist (the newest trailers only have this),
    //  4. optionally (off by default) the newest trailers' full video: their DASH video segments are downloaded once and joined
    //     into a local MP4 in StartPage's cache (video only: Steam keeps the sound separately).
    public sealed class SteamMovie { public string Id; public bool Highlight; public string DashUrl; }
    public sealed class DashPlan { public string InitUrl; public List<string> SegmentUrls = new List<string>(); public int Height; }
    public sealed class SteamTrailerOptions { public bool AllowDownload; public bool PreferMicro; public bool HighQuality; public string Key => AllowDownload + "|" + PreferMicro + "|" + HighQuality; }
    public static class SteamTrailers
    {
        private static readonly ConcurrentDictionary<string, Task<Uri>> cache = new ConcurrentDictionary<string, Task<Uri>>();
        internal static Func<string, Task<bool>> Exists = async url =>
        {
            using (var request = new HttpRequestMessage(HttpMethod.Head, url))
            using (var response = await StoreSimilarGames.Client.SendAsync(request).ConfigureAwait(false))
                return response.IsSuccessStatusCode && (response.Content.Headers.ContentType?.MediaType ?? "video/mp4").StartsWith("video", StringComparison.OrdinalIgnoreCase);
        };
        internal static Func<string, Task<byte[]>> DownloadBytes = url => StoreSimilarGames.Client.GetByteArrayAsync(url);
        // Set by tests; otherwise ExtensionsData/<plugin>/cache/steam-trailers.
        public static string CacheFolderOverride { get; set; }
        private static string CacheFolder
        {
            get
            {
                if (!string.IsNullOrEmpty(CacheFolderOverride)) return CacheFolderOverride;
                var plugin = LandingPageExtension.Instance;
                return plugin == null ? System.IO.Path.Combine(System.IO.Path.GetTempPath(), "StartPage-steam-trailers")
                    : System.IO.Path.Combine(plugin.PlayniteApi.Paths.ExtensionsDataPath, plugin.Id.ToString(), "cache", "steam-trailers");
            }
        }
        // The address WPF can play: Steam's video servers also answer on http.
        public static Uri Playable(string url) => new Uri(url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? "http://" + url.Substring(8) : url);

        public static Task<Uri> GetAsync(Game game, SteamTrailerOptions options = null)
        {
            options = options ?? new SteamTrailerOptions();
            if (StoreSimilarGames.StoreId(game, out var appId) != "Steam") return Task.FromResult<Uri>(null);
            var key = appId + "|" + options.Key;
            var task = cache.GetOrAdd(key, _ => Fetch(appId, options));
            task.ContinueWith(done => { if (done.IsFaulted || done.IsCanceled) cache.TryRemove(key, out var _); }, TaskScheduler.Default);
            return task;
        }

        // The addresses tried for one trailer, in order (https; turned into http to play).
        public static List<string> FullTrailerUrls(SteamMovie movie, bool highQuality)
        {
            var names = highQuality ? new[] { "movie_max.mp4", "movie480.mp4" } : new[] { "movie480.mp4", "movie_max.mp4" };
            return names.Select(name => "https://video.akamai.steamstatic.com/store_trailers/" + movie.Id + "/" + name)
                .Concat(names.Select(name => "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/" + movie.Id + "/" + name)).ToList();
        }
        public static string MicrotrailerUrl(SteamMovie movie)
        {
            if (string.IsNullOrEmpty(movie.DashUrl)) return null;
            var path = movie.DashUrl.Split('?')[0];
            return path.Substring(0, path.LastIndexOf('/') + 1) + "microtrailer.mp4";
        }

        private static async Task<string> FirstExisting(IEnumerable<string> urls)
        {
            foreach (var url in urls.Where(item => item != null))
                if (await Exists(url).ConfigureAwait(false)) return url;
            return null;
        }
        private static async Task<Uri> Fetch(string appId, SteamTrailerOptions options)
        {
            var movies = Movies(await StoreSimilarGames.Download("https://store.steampowered.com/api/appdetails?appids=" + appId + "&filters=movies").ConfigureAwait(false), appId);
            if (movies.Count == 0) return null;
            if (options.PreferMicro)
            {
                var micro = await FirstExisting(movies.Take(4).Select(MicrotrailerUrl)).ConfigureAwait(false);
                if (micro != null) return Playable(micro);
            }
            foreach (var movie in movies.Take(6))
            {
                var full = await FirstExisting(FullTrailerUrls(movie, options.HighQuality)).ConfigureAwait(false);
                if (full != null) return Playable(full);
            }
            // The newest trailers: a full trailer downloaded earlier, a new download (option), or the short microtrailer.
            foreach (var movie in movies)
            {
                var saved = System.IO.Path.Combine(CacheFolder, appId + "-" + movie.Id + ".mp4");
                if (System.IO.File.Exists(saved) && new System.IO.FileInfo(saved).Length > 0) return new Uri(saved);
            }
            var dash = movies.FirstOrDefault(movie => !string.IsNullOrEmpty(movie.DashUrl));
            if (dash != null && options.AllowDownload) return await DashToFile(appId, dash).ConfigureAwait(false);
            var microtrailer = await FirstExisting(movies.Take(4).Select(MicrotrailerUrl)).ConfigureAwait(false);
            return microtrailer == null ? null : Playable(microtrailer);
        }

        // Highlighted trailers first. Steam sends "data": [] for games without store data.
        public static List<SteamMovie> Movies(string json, string appId)
        {
            var result = new List<SteamMovie>();
            if (string.IsNullOrWhiteSpace(json)) return result;
            var data = JObject.Parse(json)[appId]?["data"] as JObject;
            if (!(data?["movies"] is JArray movies)) return result;
            foreach (var movie in movies.OfType<JObject>().OrderByDescending(item => (bool?)item["highlight"] == true))
            {
                var id = (string)movie["id"];
                if (!string.IsNullOrEmpty(id)) result.Add(new SteamMovie { Id = id, Highlight = (bool?)movie["highlight"] == true, DashUrl = (string)movie["dash_h264"] });
            }
            return result;
        }
        // The video stream closest to (not above) the wanted height, with its init segment and every media segment.
        public static DashPlan ParseDash(string mpd, string mpdUrl, int wantedHeight = 720)
        {
            var document = System.Xml.Linq.XDocument.Parse(mpd);
            var root = document.Root; var ns = root.Name.Namespace;
            var total = System.Xml.XmlConvert.ToTimeSpan((string)root.Attribute("mediaPresentationDuration") ?? "PT0S");
            var video = root.Descendants(ns + "AdaptationSet").FirstOrDefault(set => (string)set.Attribute("contentType") == "video"
                || ((string)set.Attribute("mimeType") ?? string.Empty).StartsWith("video") || set.Elements(ns + "Representation").Any(rep => ((string)rep.Attribute("mimeType") ?? string.Empty).StartsWith("video")));
            if (video == null) return null;
            var representations = video.Elements(ns + "Representation").Select(rep => new { Element = rep, Height = (int?)rep.Attribute("height") ?? 0 }).ToList();
            if (representations.Count == 0) return null;
            var chosen = representations.Where(rep => rep.Height <= wantedHeight).OrderByDescending(rep => rep.Height).FirstOrDefault()
                ?? representations.OrderBy(rep => rep.Height).First();
            var template = chosen.Element.Element(ns + "SegmentTemplate") ?? video.Element(ns + "SegmentTemplate");
            if (template == null) return null;
            var id = (string)chosen.Element.Attribute("id") ?? string.Empty;
            var timescale = (double?)template.Attribute("timescale") ?? 1;
            var start = (int?)template.Attribute("startNumber") ?? 1;
            int count;
            var timeline = template.Element(ns + "SegmentTimeline");
            if (timeline != null) count = timeline.Elements(ns + "S").Sum(item => 1 + ((int?)item.Attribute("r") ?? 0));
            else
            {
                var duration = ((double?)template.Attribute("duration") ?? 0) / timescale;
                if (duration <= 0) return null;
                count = (int)Math.Ceiling(total.TotalSeconds / duration - 1e-6);
            }
            var queryless = mpdUrl.Split('?')[0];
            var baseUrl = queryless.Substring(0, queryless.LastIndexOf('/') + 1);
            string Expand(string pattern, int? number)
            {
                var text = (pattern ?? string.Empty).Replace("$RepresentationID$", id);
                text = Regex.Replace(text, @"\$Number(%0(?<width>\d+)d)?\$", match => number.HasValue
                    ? number.Value.ToString().PadLeft(match.Groups["width"].Success ? int.Parse(match.Groups["width"].Value) : 0, '0') : match.Value);
                return baseUrl + text;
            }
            var plan = new DashPlan { InitUrl = Expand((string)template.Attribute("initialization"), null), Height = chosen.Height };
            for (var number = start; number < start + count; number++) plan.SegmentUrls.Add(Expand((string)template.Attribute("media"), number));
            return plan;
        }

        private static async Task<Uri> DashToFile(string appId, SteamMovie movie)
        {
            var folder = CacheFolder; System.IO.Directory.CreateDirectory(folder);
            var file = System.IO.Path.Combine(folder, appId + "-" + movie.Id + ".mp4");
            var plan = ParseDash(await StoreSimilarGames.Download(movie.DashUrl).ConfigureAwait(false), movie.DashUrl);
            if (plan == null || plan.SegmentUrls.Count == 0) return null;
            var part = file + ".part";
            using (var stream = new System.IO.FileStream(part, System.IO.FileMode.Create, System.IO.FileAccess.Write))
                foreach (var url in new[] { plan.InitUrl }.Concat(plan.SegmentUrls))
                {
                    var bytes = await DownloadBytes(url).ConfigureAwait(false);
                    await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                }
            if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            System.IO.File.Move(part, file);
            // Keep the cache small: the newest 40 trailers.
            try { foreach (var old in new System.IO.DirectoryInfo(folder).GetFiles("*.mp4").OrderByDescending(item => item.LastWriteTimeUtc).Skip(40)) old.Delete(); }
            catch (Exception) { }
            return new Uri(file);
        }
    }
}
