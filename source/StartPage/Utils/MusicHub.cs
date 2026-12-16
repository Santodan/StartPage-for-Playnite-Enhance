using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Step 25.10: one place the Music now playing widgets ask "what is playing?". Each source is read in the background at
    // its own pace (Windows media and Winamp every second, Spotify and Last.fm at their poll times) only while a widget
    // asks for it, and the answers are cached; Updated tells the widgets when a background read finished.
    public static class MusicHub
    {
        public static readonly MusicSourceKind[] DefaultOrder = { MusicSourceKind.UniPlaySong, MusicSourceKind.WindowsMedia, MusicSourceKind.Winamp, MusicSourceKind.Spotify, MusicSourceKind.ListenBrainz, MusicSourceKind.LastFm };

        public static Func<MusicSettings> Options = () => LandingPageExtension.Instance?.Settings?.Music;
        // Test hooks.
        public static Func<NowPlayingState> UniPlaySongRead = UniPlaySongPlayer.Read;
        public static Func<NowPlayingState> WinampRead = WinampPlayer.Read;
        public static Func<List<NowPlayingState>> WindowsRead = () => WindowsMediaSessions.ReadAll();
        public static Func<MusicSettings,Task<NowPlayingState>> LastFmRead = LastFmClient.ReadAsync;
        public static Func<MusicSettings,Task<NowPlayingState>> SpotifyRead = SpotifyClient.ReadAsync;
        public static Func<MusicSettings,Task<NowPlayingState>> ListenBrainzRead = ListenBrainzClient.ReadAsync;
        public static Func<bool> SpotifySignedIn = () => SpotifyClient.IsSignedIn;
        public static event EventHandler Updated;

        private sealed class Slot { public object Value; public DateTime At = DateTime.MinValue; public bool Busy; }
        private static readonly Dictionary<MusicSourceKind,Slot> slots = DefaultOrder.ToDictionary(kind => kind,kind => new Slot());

        // What the widget shows: one source, or Automatic (whatever plays, the preferred source first; else a paused one).
        public static NowPlayingState Current(MusicSourceKind source,MusicSourceKind prefer,string windowsApp)
        {
            var options = Options?.Invoke() ?? new MusicSettings();
            if (source != MusicSourceKind.Automatic) return Pick(Read(source,options,windowsApp,false),source);
            var order = new[] { prefer }.Concat(DefaultOrder.Where(kind => kind != prefer)).Where(kind => kind != MusicSourceKind.Automatic).ToList();
            var states = order.Where(kind => Enabled(kind,options)).Select(kind => Read(kind,options,windowsApp,true)).Where(state => state != null).ToList();
            return states.FirstOrDefault(state => state.IsActive)
                ?? states.FirstOrDefault(state => state.HasSong && !state.IsRecent && state.IsPaused)
                ?? states.FirstOrDefault(state => state.HasSong && state.IsRecent)
                ?? new NowPlayingState { Available = states.Any(state => state.Available), Kind = MusicSourceKind.Automatic, SourceName = "Music" };
        }

        private static NowPlayingState Pick(NowPlayingState state,MusicSourceKind kind) => state ?? new NowPlayingState { Kind = kind, SourceName = Name(kind) };

        // Automatic looks at the local players and at the online ones that are set up.
        public static bool Enabled(MusicSourceKind kind,MusicSettings options)
        {
            switch (kind)
            {
                case MusicSourceKind.WindowsMedia: return options.UseWindowsMedia;
                case MusicSourceKind.Winamp: return options.UseWinamp;
                case MusicSourceKind.LastFm: return options.HasLastFm;
                case MusicSourceKind.ListenBrainz: return options.HasListenBrainz;
                case MusicSourceKind.Spotify: return options.HasSpotifyApp && SafeSignedIn();
                default: return true;
            }
        }

        private static bool SafeSignedIn() { try { return SpotifySignedIn?.Invoke() == true; } catch (Exception) { return false; } }

        private static NowPlayingState Read(MusicSourceKind kind,MusicSettings options,string windowsApp,bool automatic)
        {
            switch (kind)
            {
                case MusicSourceKind.UniPlaySong: return Safe(UniPlaySongRead) ?? new NowPlayingState();
                case MusicSourceKind.WindowsMedia:
                    Refresh(kind,TimeSpan.FromSeconds(1),() => Task.Run(() => (object)WindowsRead?.Invoke()));
                    var sessions = (Value(kind) as List<NowPlayingState> ?? new List<NowPlayingState>())
                        // UniPlaySong and Playnite's own sessions are read directly, not twice.
                        .Where(state => (state.Status ?? string.Empty).IndexOf("Playnite",StringComparison.OrdinalIgnoreCase) < 0).ToList();
                    if (!string.IsNullOrWhiteSpace(windowsApp))
                        sessions = sessions.Where(state => (state.Status ?? string.Empty).IndexOf(windowsApp.Trim(),StringComparison.OrdinalIgnoreCase) >= 0
                            || (state.SourceName ?? string.Empty).IndexOf(windowsApp.Trim(),StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                    var chosen = sessions.FirstOrDefault(state => state.IsActive) ?? sessions.FirstOrDefault();
                    // foobar2000 2.x gives Windows no song time: from beefweb, else counted (PlaybackTimeline).
                    if (chosen != null) { try { PlaybackTimeline.Fill(chosen,options); } catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Song time failed."); } }
                    return chosen
                        ?? new NowPlayingState { Kind = MusicSourceKind.WindowsMedia, SourceName = string.IsNullOrWhiteSpace(windowsApp) ? "Windows media" : windowsApp, Available = Value(kind) != null };
                case MusicSourceKind.Winamp:
                    Refresh(kind,TimeSpan.FromSeconds(1),() => Task.Run(() => (object)WinampRead?.Invoke()));
                    return Value(kind) as NowPlayingState ?? new NowPlayingState { Kind = kind, SourceName = "Winamp" };
                case MusicSourceKind.LastFm:
                    Refresh(kind,TimeSpan.FromSeconds(options.LastFmPollSeconds),async () => (object)await (LastFmRead?.Invoke(options) ?? Task.FromResult<NowPlayingState>(null)).ConfigureAwait(false));
                    return Value(kind) as NowPlayingState ?? new NowPlayingState { Kind = kind, SourceName = "Last.fm", CanTogglePlay = false, CanNext = false, Status = options.HasLastFm ? null : "Set your Last.fm user name and API key in Extensions > Music." };
                case MusicSourceKind.ListenBrainz:
                    Refresh(kind,TimeSpan.FromSeconds(options.ListenBrainzPollSeconds),async () => (object)await (ListenBrainzRead?.Invoke(options) ?? Task.FromResult<NowPlayingState>(null)).ConfigureAwait(false));
                    return Value(kind) as NowPlayingState ?? new NowPlayingState { Kind = kind, SourceName = "ListenBrainz", CanTogglePlay = false, CanNext = false, Status = options.HasListenBrainz ? null : "Set your ListenBrainz user name in Extensions > Music." };
                case MusicSourceKind.Spotify:
                    Refresh(kind,TimeSpan.FromSeconds(options.SpotifyPollSeconds),async () => (object)await (SpotifyRead?.Invoke(options) ?? Task.FromResult<NowPlayingState>(null)).ConfigureAwait(false));
                    return Value(kind) as NowPlayingState ?? new NowPlayingState { Kind = kind, SourceName = "Spotify" };
            }
            return null;
        }

        private static object Value(MusicSourceKind kind) { lock (slots) return slots[kind].Value; }

        // Starts a background read when the cached one is older than `every` (one at a time per source).
        private static void Refresh(MusicSourceKind kind,TimeSpan every,Func<Task<object>> read)
        {
            Slot slot;
            lock (slots) { slot = slots[kind]; if (slot.Busy || DateTime.UtcNow - slot.At < every) return; slot.Busy = true; }
            Task.Run(async () =>
            {
                object value = null;
                try { value = await read().ConfigureAwait(false); }
                catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading " + kind + " failed."); }
                lock (slots) { slot.Value = value ?? slot.Value; slot.At = DateTime.UtcNow; slot.Busy = false; }
                try { Updated?.Invoke(null,EventArgs.Empty); } catch (Exception) { }
            });
        }

        // The next read of `kind` happens at once (after a button press).
        public static void Invalidate(MusicSourceKind kind) { lock (slots) if (slots.TryGetValue(kind,out var slot)) slot.At = DateTime.MinValue; }
        public static void RaiseUpdated() { try { Updated?.Invoke(null,EventArgs.Empty); } catch (Exception) { } }
        public static void Reset() { PlaybackTimeline.Reset(); lock (slots) foreach (var slot in slots.Values) { slot.Value = null; slot.At = DateTime.MinValue; slot.Busy = false; } }

        // ---- buttons
        public static async Task<string> CommandAsync(NowPlayingState state,string command)
        {
            if (state == null) return null;
            var options = Options?.Invoke() ?? new MusicSettings();
            try
            {
                switch (state.Kind)
                {
                    case MusicSourceKind.UniPlaySong:
                        if (command == "next") UniPlaySongPlayer.Next(); else if (command == "toggle") UniPlaySongPlayer.TogglePlay();
                        return null;
                    case MusicSourceKind.WindowsMedia: await WindowsMediaSessions.CommandAsync(state.Status,command).ConfigureAwait(false); break;
                    case MusicSourceKind.Winamp:
                        await Task.Run(() => { if (command == "next") WinampPlayer.Next(); else if (command == "previous") WinampPlayer.Previous(); else WinampPlayer.TogglePlay(); }).ConfigureAwait(false); break;
                    case MusicSourceKind.Spotify:
                        var error = await SpotifyClient.CommandAsync(options,command == "toggle" ? (state.IsActive ? "pause" : "play") : command).ConfigureAwait(false);
                        Invalidate(state.Kind); return error;
                    default: return state.Kind == MusicSourceKind.ListenBrainz ? "ListenBrainz only shows what plays; it has no buttons." : "Last.fm only shows what plays; it has no buttons.";
                }
            }
            catch (Exception ex) { return ex.Message; }
            finally { Invalidate(state.Kind); }
            return null;
        }

        public static string Name(MusicSourceKind kind)
        {
            switch (kind)
            {
                case MusicSourceKind.WindowsMedia: return "Windows media";
                case MusicSourceKind.LastFm: return "Last.fm";
                case MusicSourceKind.ListenBrainz: return "ListenBrainz";
                case MusicSourceKind.Automatic: return "Music";
                default: return kind.ToString();
            }
        }

        private static NowPlayingState Safe(Func<NowPlayingState> read) { try { return read?.Invoke(); } catch (Exception) { return null; } }
    }
}
