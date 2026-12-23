using System;
using System.Collections.Generic;
using System.Linq;
using Playnite.SDK.Plugins;

namespace LandingPage.Utils
{
    // Step 25.10: an extension StartPage knows how to work with. Elements are the theme custom elements it registers
    // (AddCustomElementSupport): StartPage's Extension element widget hosts them for a game.
    public sealed class KnownExtension
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string Url { get; set; }
        // Prefix the extension registers its elements under (themes write Source_Element).
        public string ElementSource { get; set; }
        public IReadOnlyList<ExtensionElementInfo> Elements { get; set; } = new ExtensionElementInfo[0];
        // What StartPage uses from it and known conflicts (settings page text).
        public string Uses { get; set; }
        public string Notes { get; set; }
        public override string ToString() => Name;
    }

    public sealed class ExtensionElementInfo
    {
        public string Name { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        // Needs a game (most elements show data for one game).
        public bool PerGame { get; set; } = true;
        public override string ToString() => Title ?? Name;
    }

    public static class ExtensionCatalog
    {
        public static readonly Guid ExtraMetadataLoaderId = Guid.Parse("705fdbca-e1fc-4004-b839-1d040b8b4429");
        public static readonly Guid HowLongToBeatId = Guid.Parse("e08cd51f-9c9a-4ee3-a094-fde03b55492f");
        public static readonly Guid NewsViewerId = Guid.Parse("15e03ffe-90f6-4e8e-bd4d-94514777481d");
        public static readonly Guid ScreenshotUtilitiesId = Guid.Parse("485d682f-73e9-4d54-b16f-b8dd49e88f90");
        public static readonly Guid SteamScreenshotsId = Guid.Parse("8e77fe31-5e62-41e2-8fa2-64844cfd5b6b");
        public static readonly Guid SplashPlusId = GameLaunchCoordinator.SplashPlusId;
        public static readonly Guid ImageRotaterId = Guid.Parse("72b7d457-0621-429b-8368-665bc53ff896");
        public static readonly Guid UniPlaySongId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
        public static readonly Guid PlayniteWrappedId = Guid.Parse("0b7ea4b2-c613-48ea-bb16-097ab51a69ba");

        private static ExtensionElementInfo E(string name,string title,string description,bool perGame = true) => new ExtensionElementInfo { Name = name, Title = title, Description = description, PerGame = perGame };

        public static IReadOnlyList<KnownExtension> Known { get; } = new List<KnownExtension>
        {
            new KnownExtension { Id = SplashPlusId, Name = "Splash Plus", Author = "Ad1Bb", Url = "https://github.com/Ad1Bb/Splash-Plus",
                Uses = "Recognises its splash screen while a game starts: pauses StartPage media, ends intros and transitions, shows the running game's background early and plays the StartPage launch effect.",
                Notes = "No theme elements. Its splash screen window is always on top; StartPage never takes the focus during a launch." },
            new KnownExtension { Id = ExtraMetadataLoaderId, Name = "Extra Metadata Loader", Author = "darklinkpower", Url = "https://github.com/darklinkpower/PlayniteExtensionsCollection", ElementSource = "ExtraMetadataLoader",
                Uses = "Logos (Featured game, game detail widgets, shelves), trailers and micro trailers (Featured game, Most Played hover) from Playnite's ExtraMetadata folder. StartPage's Trailer and Game logo widgets use them too. Its video and logo players can be placed with the Extension element widget.",
                Notes = "Files are read from ExtraMetadata\\games\\<game id>; the same fixed folder Extra Metadata Loader itself uses (it has no setting to move it). A game without a logo or trailer shows StartPage's own fallback.",
                Elements = new[] {
                    E("VideoLoaderControl","Video player","The game's trailer or micro trailer, with Extra Metadata Loader's own settings."),
                    E("VideoLoaderControl_Controls_Sound","Video player (controls, sound)","Trailer with playback controls and sound."),
                    E("VideoLoaderControl_Controls_NoSound","Video player (controls, muted)","Trailer with playback controls, muted."),
                    E("VideoLoaderControl_NoControls_Sound","Video player (no controls, sound)","Trailer without controls, with sound."),
                    E("VideoLoaderControl_NoControls_NoSound","Video player (no controls, muted)","Trailer without controls, muted."),
                    E("VideoLoaderControlAlternative","Video player (alternative)","The alternative video player."),
                    E("LogoLoaderControl","Logo","The game's logo."),
                    E("LogoLoaderControl_DisableOpacityAnimation","Logo (no fade)","The game's logo without the fade-in.") } },
            new KnownExtension { Id = HowLongToBeatId, Name = "HowLongToBeat", Author = "Lacro59", Url = "https://github.com/Lacro59/playnite-howlongtobeat-plugin", ElementSource = "HowLongToBeat",
                Uses = "StartPage's HowLongToBeat times widget (figures, layouts, your playtime as bars), its own StartPage widget (Add view > HowLongToBeat), and its progress bar, times and button through the Extension element widget.",
                Notes = "Times appear after HowLongToBeat has fetched data for the game (its menu: Get data).",
                Elements = new[] {
                    E("PluginProgressBar","Progress bar","Your playtime against the main story, main + extras and completionist times."),
                    E("PluginViewItem","Times","The game's HowLongToBeat times."),
                    E("PluginButton","Button","Opens the game's HowLongToBeat details.") } },
            new KnownExtension { Id = NewsViewerId, Name = "Steam News and Players Viewer", Author = "darklinkpower", Url = "https://github.com/darklinkpower/PlayniteExtensionsCollection", ElementSource = "NewsViewer",
                Uses = "StartPage's Steam news widget (the same Steam feed, with each news picture like the Steam News Hub), and Steam news and the current player count through the Extension element widget; its Steam News sidebar button can be added to the StartPage toolbar (Sidebar: Steam News).",
                Notes = "Steam games only; it downloads the news when the element is shown.",
                Elements = new[] {
                    E("NewsViewerControl","News","The game's latest Steam news."),
                    E("PlayersInGameViewerControl","Players in game","How many people are playing the game on Steam right now.") } },
            new KnownExtension { Id = ScreenshotUtilitiesId, Name = "Screenshot Utilities", Author = "HerrKnarz", Url = "https://github.com/HerrKnarz/Playnite-Extension-LinkUtilities", ElementSource = "ScreenshotUtilities",
                Uses = "StartPage's Screenshots widget (slideshow, strip or grid, opened large on a click) reads every provider's list; its screenshot viewer and button through the Extension element widget.",
                Notes = "Screenshots are stored as a list per game and provider in its extension data; download them from the game menu (Screenshot Utilities).",
                Elements = new[] {
                    E("ScreenshotViewerControl","Screenshot viewer","Browse the game's screenshots."),
                    E("ButtonControl","Button","Opens the game's screenshots.") } },
            new KnownExtension { Id = SteamScreenshotsId, Name = "Steam Store Screenshots Viewer", Author = "darklinkpower", Url = "https://github.com/darklinkpower/PlayniteExtensionsCollection", ElementSource = "SteamScreenshots",
                Uses = "StartPage's Screenshots widget reads its Steam store screenshots (and its cached thumbnails); its viewer through the Extension element widget.",
                Notes = "Steam games only; screenshots are cached in its extension data.",
                Elements = new[] { E("SteamScreenshotsViewControl","Screenshots","The game's Steam store screenshots.") } },
            new KnownExtension { Id = ImageRotaterId, Name = "ImageRotater", Author = "Huddini x Mike Aniki", Url = "https://github.com/Mike-Aniki/ImageRotater", ElementSource = "ImageRotater",
                Uses = "StartPage's Game logo widget (its logos first, optionally rotating) and Trailer widget (a background when there is no trailer); its rotating background, cover and logo through the Extension element widget. Since version 1.6 it no longer rewrites the game's images in Playnite's database, so StartPage's own artwork and ImageRotater never change the same file.",
                Notes = "It draws into Playnite's own background, cover and logo. With StartPage's shared background shown outside StartPage, StartPage's background is drawn over Playnite's (and so over ImageRotater's) in the library.",
                Elements = new[] {
                    E("Background","Background","The game's rotating background."),
                    E("Cover","Cover","The game's rotating cover."),
                    E("Logo","Logo","The game's rotating logo.") } },
            new KnownExtension { Id = UniPlaySongId, Name = "UniPlaySong", Author = "Huddini", Url = "https://github.com/aHuddini/UniPlaySong", ElementSource = "UPS",
                Uses = "Pauses UniPlaySong's music while a StartPage video with sound plays (background, Image widget, intro, transition, trailer), StartPage's Music now playing widget (song, game, progress, play/pause/next), and its music player and visualizers through the Extension element widget.",
                Notes = "UniPlaySong pauses itself for trailers it can see (Playnite's MediaElements); StartPage plays its videos another way, so StartPage tells it directly.",
                Elements = new[] {
                    E("MusicControl","Music control","Play/pause for the game's music."),
                    E("NowPlayingMiniPlayer","Now playing","The song that is playing.",false),
                    E("NowPlayingMiniPlayerCompact","Now playing (compact)","The song that is playing, compact.",false),
                    E("MediaControllerBar","Media controller bar","Playback controls.",false),
                    E("MediaControllerCompact","Media controller (compact)","Compact playback controls.",false),
                    E("MediaControllerTransport","Transport buttons","Previous, play/pause and next.",false),
                    E("SpectrumVisualizer","Spectrum visualizer","An audio spectrum of the music.",false),
                    E("MusicVisualStrip","Visual strip","A strip visualizer of the music.",false),
                    E("SeekDisc","Seek disc","A disc to seek through the song.",false),
                    E("GameRecentTracks","Recent tracks of the game","The game's recently played tracks."),
                    E("SpotifyRecentTracks","Spotify recent tracks","Recently played Spotify tracks.",false),
                    E("RadioUpNext","Radio up next","The next radio songs.",false) } },
            new KnownExtension { Id = PlayniteWrappedId, Name = "Playnite Wrapped", Author = "MatisAgr", Url = "https://github.com/MatisAgr/Playnite-Wrapped", ElementSource = "Wrapped",
                Uses = "StartPage's Playnite Wrapped widget (Add view > Extensions > Playnite Wrapped: your week, month or year with the top games, opens Wrapped's story); its game button and panel through the Extension element widget; its Wrapped sidebar button can be added to the StartPage toolbar (Sidebar: Wrapped), next to the Library statistics widgets.",
                Notes = "Wrapped builds its own yearly summary from Playnite's library; StartPage's statistics read the same data.",
                Elements = new[] {
                    E("PluginButton","Button","Opens the game's Wrapped summary."),
                    E("PluginPanel","Panel","The game's Wrapped panel.") } },
        };

        public static KnownExtension Find(Guid id) => Known.FirstOrDefault(item => item.Id == id);

        // Test hook: the installed plugins (Playnite's loaded extensions by default).
        public static Func<IEnumerable<Plugin>> InstalledPlugins = () => LandingPageExtension.Instance?.PlayniteApi?.Addons?.Plugins ?? Enumerable.Empty<Plugin>();

        public static Plugin Plugin(Guid id)
        {
            try { return InstalledPlugins?.Invoke()?.FirstOrDefault(plugin => plugin.Id == id); }
            catch (Exception) { return null; }
        }

        public static bool IsInstalled(Guid id) => Plugin(id) != null;

        // Owner request: only extensions that have elements are offered. Playnite keeps the elements every plugin registered
        // (AddCustomElementSupport) in its extension factory: PlayniteApi.RootApi.extensions.CustomElementList, items with Source
        // (the plugin), SourceName and ElementList. Read by reflection; null when this Playnite does not have them (then the
        // list falls back to every installed extension). Test hook.
        public static Func<Dictionary<Guid,List<string>>> RegisteredElements = () => ReadRegisteredElements(LandingPageExtension.Instance?.PlayniteApi);

        internal static Dictionary<Guid,List<string>> ReadRegisteredElements(object api)
        {
            try
            {
                if (api == null) return null;
                var all = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                // Every plugin gets its own API object; what they share, like the extensions, is in its root.
                api = api.GetType().GetProperty("RootApi",all)?.GetValue(api) ?? api;
                object factory = null;
                for (var type = api.GetType(); type != null && factory == null; type = type.BaseType) factory = type.GetField("extensions",all)?.GetValue(api);
                if (!(factory?.GetType().GetField("CustomElementList",all)?.GetValue(factory) is System.Collections.IEnumerable list)) return null;
                var result = new Dictionary<Guid,List<string>>();
                foreach (var item in list)
                {
                    var plugin = item.GetType().GetProperty("Source",all)?.GetValue(item) as Plugin;
                    var names = item.GetType().GetProperty("ElementList",all)?.GetValue(item) as IEnumerable<string>;
                    if (plugin == null || names == null) continue;
                    if (!result.TryGetValue(plugin.Id,out var known)) result[plugin.Id] = known = new List<string>();
                    known.AddRange(names.Where(name => !string.IsNullOrWhiteSpace(name) && !known.Contains(name)));
                }
                return result;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading the extensions' elements failed."); return null; }
        }

        public static string Version(Guid id)
        {
            try { var version = Plugin(id)?.GetType().Assembly.GetName().Version; return version == null ? null : version.Build > 0 ? version.ToString(3) : version.ToString(2); }
            catch (Exception) { return null; }
        }

        public static string Status(Guid id)
        {
            var known = Find(id); var name = known?.Name ?? "This extension";
            if (!IsInstalled(id)) return name + " is not installed (or is turned off). StartPage works the same without it.";
            var version = Version(id);
            return name + (version != null ? " " + version : string.Empty) + " is installed.";
        }
    }
}
