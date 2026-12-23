using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LandingPage.Utils;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

namespace LandingPage.Models
{
    // Step 25.10: which HowLongToBeat figures: the ones HowLongToBeat itself is set to show, or a fixed kind.
    public enum HltbTimeKind { FollowHowLongToBeat, Classic, Median, Average, Rushed, Leisure }

    // HowLongToBeat times of one game, in seconds (0 = unknown).
    public sealed class HltbTimes
    {
        public string Name { get; set; }
        public string Url { get; set; }
        public long MainStory { get; set; }
        public long MainExtra { get; set; }
        public long Completionist { get; set; }
        public long Solo { get; set; }
        public long CoOp { get; set; }
        public long Vs { get; set; }
        public HltbTimeKind Kind { get; set; }
        public bool IsEmpty => MainStory == 0 && MainExtra == 0 && Completionist == 0 && Solo == 0 && CoOp == 0 && Vs == 0;
    }

    public enum ScreenshotOrigin { ScreenshotUtilities, SteamStore }

    public sealed class ScreenshotItem
    {
        public string Full { get; set; }
        public string Thumbnail { get; set; }
        public ScreenshotOrigin Origin { get; set; }
        public string Provider { get; set; }
        public override string ToString() => Full;
    }

    public enum ImageRotaterKind { Backgrounds, Covers, Logos }

    // Step 25.10: reads what other extensions store on disk, for StartPage's own widgets. Every reader returns empty
    // results (never throws) when the extension, its folder or a file is missing or has another shape.
    public static class ExtensionData
    {
        public static readonly Guid SteamLibraryId = Guid.Parse("cb91dfc9-b977-43bf-8e70-55f46e410fab");
        private static readonly string[] imageExtensions = { ".png",".jpg",".jpeg",".webp",".bmp",".gif",".tif",".tiff" };

        // Test hooks: Playnite's ExtensionsData folder and its configuration folder (ExtraMetadata lives there).
        public static Func<string> ExtensionsDataRoot = () => LandingPageExtension.Instance?.PlayniteApi?.Paths?.ExtensionsDataPath;
        public static Func<string> ConfigurationRoot = () => LandingPageExtension.Instance?.PlayniteApi?.Paths?.ConfigurationPath;

        private static string DataFolder(Guid extension) { var root = Safe(ExtensionsDataRoot); return string.IsNullOrEmpty(root) ? null : Path.Combine(root,extension.ToString()); }
        private static string Safe(Func<string> source) { try { return source?.Invoke(); } catch (Exception) { return null; } }

        // ---------------------------------------------------------------- HowLongToBeat

        public static HltbTimes HowLongToBeat(Guid gameId,HltbTimeKind kind = HltbTimeKind.FollowHowLongToBeat)
        {
            try
            {
                var folder = DataFolder(ExtensionCatalog.HowLongToBeatId); if (folder == null || gameId == Guid.Empty) return null;
                var file = Path.Combine(folder,"HowLongToBeat",gameId + ".json"); if (!File.Exists(file)) return null;
                var root = JObject.Parse(File.ReadAllText(file));
                var item = (root["Items"] as JArray)?.FirstOrDefault() as JObject; if (item == null) return null;
                var data = item["GameHltbData"] as JObject; if (data == null) return null;
                if (kind == HltbTimeKind.FollowHowLongToBeat) kind = HowLongToBeatKind();
                long Read(string field)
                {
                    long value = data.Value<long?>(field + kind) ?? 0;
                    return value > 0 ? value : data.Value<long?>(field + "Classic") ?? data.Value<long?>(field) ?? 0;
                }
                return new HltbTimes { Name = item.Value<string>("Name"), Url = item.Value<string>("Url"), Kind = kind,
                    MainStory = Read("MainStory"), MainExtra = Read("MainExtra"), Completionist = Read("Completionist"), Solo = Read("Solo"), CoOp = Read("CoOp"), Vs = Read("Vs") };
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading HowLongToBeat data failed."); return null; }
        }

        // The figures HowLongToBeat is set to show (its UseHtltb* options, first one on wins as in HowLongToBeat).
        public static HltbTimeKind HowLongToBeatKind()
        {
            try
            {
                var folder = DataFolder(ExtensionCatalog.HowLongToBeatId); var file = folder == null ? null : Path.Combine(folder,"config.json");
                if (file == null || !File.Exists(file)) return HltbTimeKind.Classic;
                var config = JObject.Parse(File.ReadAllText(file));
                foreach (var kind in new[] { HltbTimeKind.Median,HltbTimeKind.Average,HltbTimeKind.Rushed,HltbTimeKind.Leisure })
                    if (config.Value<bool?>("UseHtltb" + kind) == true) return kind;
            }
            catch (Exception) { }
            return HltbTimeKind.Classic;
        }

        // ---------------------------------------------------------------- GameActivity

        // Every session GameActivity has stored: GameActivity\<game id>.json.
        public static List<PeriodSession> GameActivitySessions()
        {
            var result = new List<PeriodSession>();
            try
            {
                var folder = DataFolder(GuideParts.GameActivityId); folder = folder == null ? null : Path.Combine(folder,"GameActivity");
                if (folder == null || !Directory.Exists(folder)) return result;
                foreach (var file in Directory.EnumerateFiles(folder,"*.json"))
                {
                    if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file),out var game)) continue;
                    try
                    {
                        foreach (var item in (JObject.Parse(File.ReadAllText(file))["Items"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                            if (item.Value<DateTime?>("DateSession") is DateTime start) result.Add(new PeriodSession { GameId = game, DateSession = start, ElapsedSeconds = item.Value<ulong?>("ElapsedSeconds") ?? 0 });
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading GameActivity data failed."); }
            return result;
        }

        // ---------------------------------------------------------------- screenshots

        // Screenshot Utilities: one JSON per provider in ExtensionsData\<id>\<game id>\<provider id>\<provider id>.json.
        public static List<ScreenshotItem> ScreenshotUtilities(Guid gameId)
        {
            var result = new List<ScreenshotItem>();
            try
            {
                var folder = DataFolder(ExtensionCatalog.ScreenshotUtilitiesId); if (folder == null || gameId == Guid.Empty) return result;
                var game = Path.Combine(folder,gameId.ToString()); if (!Directory.Exists(game)) return result;
                foreach (var file in Directory.EnumerateFiles(game,"*.json",SearchOption.AllDirectories).OrderBy(path => path,StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var root = JObject.Parse(File.ReadAllText(file));
                        if (root.Value<bool?>("IgnoreGame") == true) continue;
                        var provider = root.Value<string>("name") ?? (root["provider"] as JObject)?.Value<string>("name");
                        var shots = (root["screenshots"] as JArray)?.OfType<JObject>().OrderBy(shot => shot.Value<int?>("sortOrder") ?? 0) ?? Enumerable.Empty<JObject>();
                        foreach (var shot in shots)
                        {
                            var full = Resolve(shot.Value<string>("path"),Path.GetDirectoryName(file)); if (full == null) continue;
                            result.Add(new ScreenshotItem { Full = full, Thumbnail = Resolve(shot.Value<string>("thumbnailPath"),Path.GetDirectoryName(file)) ?? full, Origin = ScreenshotOrigin.ScreenshotUtilities, Provider = provider });
                        }
                    }
                    catch (Exception) { }
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading Screenshot Utilities data failed."); }
            return result;
        }

        // Steam Store Screenshots Viewer: appdetails\<steam id>_appdetails.json, with local thumbnails in ScreenshotsCache.
        public static List<ScreenshotItem> SteamStore(Game game)
        {
            var result = new List<ScreenshotItem>();
            try
            {
                var steamId = SteamId(game); var folder = DataFolder(ExtensionCatalog.SteamScreenshotsId); if (steamId == null || folder == null) return result;
                var file = Path.Combine(folder,"appdetails",steamId + "_appdetails.json"); if (!File.Exists(file)) return result;
                var root = JObject.Parse(File.ReadAllText(file));
                var data = (root["data"] as JObject) ?? (root[steamId]?["data"] as JObject); if (data == null) return result;
                var cache = Path.Combine(folder,"ScreenshotsCache");
                foreach (var shot in (data["screenshots"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var full = shot.Value<string>("path_full"); if (string.IsNullOrEmpty(full)) continue;
                    var thumb = shot.Value<string>("path_thumbnail") ?? full;
                    var local = LocalCopy(cache,thumb);
                    result.Add(new ScreenshotItem { Full = full, Thumbnail = local ?? thumb, Origin = ScreenshotOrigin.SteamStore, Provider = "Steam store" });
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading Steam store screenshots failed."); }
            return result;
        }

        private static string LocalCopy(string cache,string url)
        {
            try
            {
                if (!Directory.Exists(cache) || !Uri.TryCreate(url,UriKind.Absolute,out var uri)) return null;
                var path = Path.Combine(cache,Path.GetFileName(uri.AbsolutePath));
                return File.Exists(path) ? path : null;
            }
            catch (Exception) { return null; }
        }

        // A web address, an absolute file, or a file relative to the JSON's folder.
        private static string Resolve(string value,string folder)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (Uri.TryCreate(value,UriKind.Absolute,out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)) return value;
            try { var path = Path.IsPathRooted(value) ? value : Path.Combine(folder,value); return File.Exists(path) ? path : null; }
            catch (Exception) { return null; }
        }

        private static readonly Regex steamLink = new Regex(@"store\.steampowered\.com/app/(\d+)",RegexOptions.IgnoreCase | RegexOptions.Compiled);
        // The Steam app id of a game: Steam library games, Extra Metadata Loader's Steam match, or a Steam store link.
        public static string SteamId(Game game)
        {
            if (game == null) return null;
            if (game.PluginId == SteamLibraryId && !string.IsNullOrEmpty(game.GameId) && game.GameId.All(char.IsDigit)) return game.GameId;
            try { var id = StoreSimilarGames.ExtraMetadataSteamId(game.Id); if (!string.IsNullOrEmpty(id)) return id; } catch (Exception) { }
            var link = game.Links?.Select(item => steamLink.Match(item?.Url ?? string.Empty)).FirstOrDefault(match => match.Success);
            return link?.Groups[1].Value;
        }

        // ---------------------------------------------------------------- Extra Metadata Loader and ImageRotater

        private static string ExtraMetadataFile(Guid gameId,string name)
        {
            var root = Safe(ConfigurationRoot); if (string.IsNullOrEmpty(root) || gameId == Guid.Empty) return null;
            try { var path = Path.Combine(root,"ExtraMetadata","games",gameId.ToString(),name); return File.Exists(path) ? path : null; }
            catch (Exception) { return null; }
        }

        public static string Logo(Guid gameId) => ExtraMetadataFile(gameId,"Logo.png");
        public static string Trailer(Guid gameId,bool preferMicro)
            => preferMicro ? ExtraMetadataFile(gameId,"VideoMicrotrailer.mp4") ?? ExtraMetadataFile(gameId,"VideoTrailer.mp4")
                           : ExtraMetadataFile(gameId,"VideoTrailer.mp4") ?? ExtraMetadataFile(gameId,"VideoMicrotrailer.mp4");

        // ImageRotater: ExtensionsData\<id>\Images\<game id>\backgrounds|covers|logos.
        public static List<string> ImageRotater(Guid gameId,ImageRotaterKind kind)
        {
            try
            {
                var folder = DataFolder(ExtensionCatalog.ImageRotaterId); if (folder == null || gameId == Guid.Empty) return new List<string>();
                var path = Path.Combine(folder,"Images",gameId.ToString(),kind.ToString().ToLowerInvariant());
                if (!Directory.Exists(path)) return new List<string>();
                return Directory.EnumerateFiles(path).Where(file => imageExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .OrderBy(file => file,StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception) { return new List<string>(); }
        }

        private static readonly ConcurrentDictionary<string,int> rotation = new ConcurrentDictionary<string,int>();
        // One ImageRotater image: the first, or the next one each time (per game and kind).
        public static string ImageRotaterPick(Guid gameId,ImageRotaterKind kind,bool rotate)
        {
            var files = ImageRotater(gameId,kind); if (files.Count == 0) return null;
            if (!rotate) return files[0];
            var key = gameId + "/" + kind;
            var index = rotation.AddOrUpdate(key,0,(k,value) => value + 1);
            return files[index % files.Count];
        }
    }
}
