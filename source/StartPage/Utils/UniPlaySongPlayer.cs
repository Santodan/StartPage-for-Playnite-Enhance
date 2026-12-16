using System;
using System.IO;
using System.Reflection;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    // Step 25.10: what UniPlaySong is playing.
    public sealed class NowPlayingState
    {
        public bool Available { get; set; }
        public bool HasSong => !string.IsNullOrEmpty(SongPath) || !string.IsNullOrEmpty(title);
        public string SongPath { get; set; }
        // A player's own title (Windows media, Winamp, online); UniPlaySong songs use the file name.
        private string title;
        public string Title { get => !string.IsNullOrEmpty(title) ? title : !string.IsNullOrEmpty(SongPath) ? CleanTitle(SongPath) : null; set => title = value; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public Game Game { get; set; }
        public bool IsPlaying { get; set; }
        public bool IsPaused { get; set; }
        public TimeSpan? Position { get; set; }
        public TimeSpan? Duration { get; set; }
        // Step 25.10: where it plays (UniPlaySong, foobar2000, Spotify...), its cover art (a file or web address, or image
        // bytes) and which buttons the player supports.
        public LandingPage.Settings.MusicSourceKind Kind { get; set; } = LandingPage.Settings.MusicSourceKind.UniPlaySong;
        public string SourceName { get; set; }
        public string ArtPath { get; set; }
        public byte[] ArtBytes { get; set; }
        public bool CanTogglePlay { get; set; } = true;
        public bool CanNext { get; set; } = true;
        public bool CanPrevious { get; set; }
        // Last.fm: the last scrobbled track, not one playing now.
        public bool IsRecent { get; set; }
        public string Status { get; set; }
        public bool IsActive => HasSong && IsPlaying && !IsPaused;
        // Step 25.10: where Position/Duration came from when the player gave none: "beefweb" (foobar2000's web
        // component, exact) or "counted" (the time since the song began, no length); null = the player's own.
        public string TimeFrom { get; set; }

        // "03 - Main Theme (Remastered).mp3" -> "Main Theme (Remastered)".
        public static string CleanTitle(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path ?? string.Empty) ?? string.Empty;
            var trimmed = System.Text.RegularExpressions.Regex.Replace(name,@"^\s*\d{1,3}\s*[-._)]\s*","");
            return string.IsNullOrWhiteSpace(trimmed) ? name : trimmed.Replace('_',' ').Trim();
        }
    }

    // Step 25.10: reads UniPlaySong's player through its public GetPlaybackService() (IMusicPlaybackService: CurrentSongPath,
    // CurrentGame, IsPlaying, IsPaused, GetCurrentSongCurrentTime/TotalTime, Pause, Resume, SkipToNextSong). Everything is
    // looked up by name and guarded: a UniPlaySong version without these members just reads as not available.
    public static class UniPlaySongPlayer
    {
        // Test hook: the playback service object (null when UniPlaySong is missing).
        public static Func<object> ServiceSource = () =>
        {
            var plugin = ExtensionCatalog.Plugin(ExtensionCatalog.UniPlaySongId); if (plugin == null) return null;
            return plugin.GetType().GetMethod("GetPlaybackService",BindingFlags.Public | BindingFlags.Instance,null,Type.EmptyTypes,null)?.Invoke(plugin,null);
        };

        public static NowPlayingState Read()
        {
            try
            {
                var service = ServiceSource?.Invoke(); if (service == null) return new NowPlayingState();
                return new NowPlayingState
                {
                    Available = true, SourceName = "UniPlaySong", Kind = LandingPage.Settings.MusicSourceKind.UniPlaySong,
                    SongPath = Get(service,"CurrentSongPath") as string,
                    Game = Get(service,"CurrentGame") as Game,
                    IsPlaying = Get(service,"IsPlaying") as bool? ?? false,
                    IsPaused = Get(service,"IsPaused") as bool? ?? false,
                    Position = Call(service,"GetCurrentSongCurrentTime") as TimeSpan?,
                    Duration = Call(service,"GetCurrentSongTotalTime") as TimeSpan?,
                };
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading UniPlaySong failed."); return new NowPlayingState(); }
        }

        public static bool TogglePlay()
        {
            var state = Read(); if (!state.Available || !state.HasSong) return false;
            return Invoke(state.IsPaused || !state.IsPlaying ? "Resume" : "Pause");
        }

        public static bool Next() => Invoke("SkipToNextSong");

        private static bool Invoke(string method)
        {
            try { var service = ServiceSource?.Invoke(); if (service == null) return false; Call(service,method); return true; }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"UniPlaySong " + method + " failed."); return false; }
        }

        private static object Get(object target,string name) => target.GetType().GetProperty(name,BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);
        private static object Call(object target,string name) => target.GetType().GetMethod(name,BindingFlags.Public | BindingFlags.Instance,null,Type.EmptyTypes,null)?.Invoke(target,null);
    }
}
