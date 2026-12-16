using System;
using System.Net.Http;
using System.Threading.Tasks;
using LandingPage.Settings;
using Newtonsoft.Json.Linq;

namespace LandingPage.Utils
{
    // Step 25.10 (owner report: no progress bar for foobar2000): foobar2000 2.x tells Windows media controls the song but
    // no position or length (checked live: both empty). Two ways to still show the time:
    // - beefweb (foo_beefweb, foobar2000's web control component): GET http://127.0.0.1:<port>/api/player gives
    //   activeItem.position and activeItem.duration in seconds and playbackState; exact, with the song's length.
    // - otherwise, counting: the time since StartPage saw the song begin, stopping while paused (no length; a song that was
    //   already playing counts from when StartPage first saw it).
    public static class PlaybackTimeline
    {
        // Test hooks.
        public static Func<string,Task<string>> Get = GetAsync;
        public static Func<DateTime> Now = () => DateTime.UtcNow;
        // Owner request: the owner's own foobar2000 component, Remote Mirror (foo_remote_mirror 1.1.0+), publishes
        // foobar2000's playback state in shared memory while foobar2000 runs, so beefweb is not needed. Test hook: the JSON.
        public const string RemoteMirrorDefaultMapping = "Local\\foo_remote_mirror_nowplaying";
        // Test hook: the block's name (foobar2000's own block can exist while tests run).
        public static string RemoteMirrorMapping = RemoteMirrorDefaultMapping;
        public static Func<string> RemoteMirrorRead = ReadRemoteMirror;

        private sealed class Beefweb { public double Position, Duration; public bool Playing; public string Title; public DateTime At; }
        private static readonly object gate = new object();
        private static Beefweb beefweb; private static DateTime beefwebAsked = DateTime.MinValue, beefwebFailed = DateTime.MinValue; private static bool beefwebBusy;
        private static string countKey; private static TimeSpan counted; private static DateTime? countSince;

        public static bool IsFoobar(NowPlayingState state)
            => (state?.SourceName ?? string.Empty).IndexOf("foobar2000",StringComparison.OrdinalIgnoreCase) >= 0 || (state?.Status ?? string.Empty).IndexOf("foobar2000",StringComparison.OrdinalIgnoreCase) >= 0;

        // Fills Position/Duration of a Windows media song that came without them.
        public static void Fill(NowPlayingState state,MusicSettings options)
        {
            if (state == null || options == null || state.Kind != MusicSourceKind.WindowsMedia || !state.HasSong) return;
            // A time the player reported itself is kept; one filled here before is worked out again.
            if (state.TimeFrom == null && (state.Duration ?? TimeSpan.Zero) > TimeSpan.Zero) return;
            state.Duration = null; state.Position = null; state.TimeFrom = null;
            if (options.UseRemoteMirror && IsFoobar(state) && FromRemoteMirror(state)) return;
            if (options.UseBeefweb && IsFoobar(state))
            {
                Ask(options.BeefwebPort);
                Beefweb known; lock (gate) known = beefweb;
                if (known != null && known.Duration > 0 && Now() - known.At < TimeSpan.FromSeconds(4) && SameSong(known.Title,state.Title))
                {
                    var position = known.Position + (known.Playing ? (Now() - known.At).TotalSeconds : 0);
                    state.Duration = TimeSpan.FromSeconds(known.Duration);
                    state.Position = TimeSpan.FromSeconds(Math.Max(0,Math.Min(known.Duration,position)));
                    state.TimeFrom = "beefweb";
                    return;
                }
            }
            if (!options.CountUnknownTime) return;
            lock (gate)
            {
                var key = (state.Status ?? state.SourceName) + "|" + state.Title + "|" + state.Artist;
                var now = Now();
                if (key != countKey) { countKey = key; counted = TimeSpan.Zero; countSince = state.IsActive ? now : (DateTime?)null; }
                else if (state.IsActive && countSince == null) countSince = now;
                else if (!state.IsActive && countSince != null) { counted += now - countSince.Value; countSince = null; }
                state.Position = counted + (countSince.HasValue ? now - countSince.Value : TimeSpan.Zero);
                state.TimeFrom = "counted";
            }
        }

        // Remote Mirror's block: magic 'RMNP', layout 1, a write counter (odd while foobar2000 writes) and the JSON length at
        // 12, the UTF-8 JSON at 64: state, position, length, title, artist, album, path, updated (unix ms).
        private static bool FromRemoteMirror(NowPlayingState state)
        {
            string json;
            try { json = RemoteMirrorRead?.Invoke(); } catch (Exception) { json = null; }
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var root = JObject.Parse(json);
                var playing = (string)root["state"]; var length = (double?)root["length"] ?? 0; var position = (double?)root["position"] ?? 0;
                if (playing == "stopped" || !SameSong((string)root["title"],state.Title)) return false;
                // Owner report: no album for foobar2000 - it sends Windows media controls no album; Remote Mirror has it.
                if (string.IsNullOrWhiteSpace(state.Album)) state.Album = (string)root["album"];
                if (string.IsNullOrWhiteSpace(state.Artist)) state.Artist = (string)root["artist"];
                if (length <= 0) return false;
                if (playing == "playing")
                {
                    var updated = (long?)root["updated"] ?? 0;
                    var since = (Now() - new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(updated)).TotalSeconds;
                    if (since > 0 && since < 5) position += since;
                }
                state.Duration = TimeSpan.FromSeconds(length);
                state.Position = TimeSpan.FromSeconds(Math.Max(0,Math.Min(length,position)));
                state.TimeFrom = "remote-mirror";
                return true;
            }
            catch (Exception) { return false; }
        }

        private static string ReadRemoteMirror()
        {
            System.IO.MemoryMappedFiles.MemoryMappedFile file;
            try { file = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(RemoteMirrorMapping,System.IO.MemoryMappedFiles.MemoryMappedFileRights.Read); }
            catch (Exception) { return null; } // foobar2000 or the component is not running
            using (file)
            using (var view = file.CreateViewAccessor(0,0,System.IO.MemoryMappedFiles.MemoryMappedFileAccess.Read))
            {
                if (view.ReadUInt32(0) != 0x504E4D52 || view.ReadUInt32(4) != 1) return null;
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    var before = view.ReadInt32(8); if ((before & 1) != 0) { System.Threading.Thread.Sleep(1); continue; }
                    var length = (int)Math.Min(view.ReadUInt32(12),(uint)Math.Max(0,view.Capacity - 64));
                    var bytes = new byte[length]; view.ReadArray(64,bytes,0,length);
                    if (view.ReadInt32(8) == before) return System.Text.Encoding.UTF8.GetString(bytes);
                }
                return null;
            }
        }

        private static bool SameSong(string beefwebTitle,string title)
            => string.IsNullOrWhiteSpace(beefwebTitle) || string.IsNullOrWhiteSpace(title) || string.Equals(beefwebTitle.Trim(),title.Trim(),StringComparison.OrdinalIgnoreCase);

        // One background read at a time, once a second; after a failure (beefweb not installed) again after 15 seconds.
        private static void Ask(int port)
        {
            lock (gate)
            {
                var now = Now();
                if (beefwebBusy || now - beefwebAsked < TimeSpan.FromSeconds(1) || now - beefwebFailed < TimeSpan.FromSeconds(15)) return;
                beefwebBusy = true; beefwebAsked = now;
            }
            Task.Run(async () =>
            {
                Beefweb read = null;
                try { read = Parse(await (Get?.Invoke("http://127.0.0.1:" + port + "/api/player?columns=%25title%25") ?? Task.FromResult<string>(null)).ConfigureAwait(false),Now()); }
                catch (Exception) { }
                lock (gate)
                {
                    beefwebBusy = false;
                    if (read != null) beefweb = read; else { beefweb = null; beefwebFailed = Now(); }
                }
                if (read != null) MusicHub.RaiseUpdated();
            });
        }

        private static Beefweb Parse(string json,DateTime at)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            var player = JObject.Parse(json)["player"] as JObject; if (player == null) return null;
            var item = player["activeItem"] as JObject;
            var state = (string)player["playbackState"] ?? string.Empty;
            return new Beefweb
            {
                Position = (double?)item?["position"] ?? 0, Duration = (double?)item?["duration"] ?? 0,
                Playing = state.Equals("playing",StringComparison.OrdinalIgnoreCase), Title = (string)(item?["columns"] as JArray)?[0], At = at,
            };
        }

        private static HttpClient client;
        private static async Task<string> GetAsync(string url)
        {
            if (client == null) client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using (var response = await client.GetAsync(url).ConfigureAwait(false))
                return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync().ConfigureAwait(false) : null;
        }

        public static void Reset() { lock (gate) { beefweb = null; beefwebAsked = beefwebFailed = DateTime.MinValue; beefwebBusy = false; countKey = null; counted = TimeSpan.Zero; countSince = null; } }
    }
}
