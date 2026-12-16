using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LandingPage.Settings;
using Newtonsoft.Json.Linq;

namespace LandingPage.Utils
{
    // Step 25.10: shared HTTP for the online music sources (test hook: Send).
    public static class MusicHttp
    {
        private static HttpClient client;
        public static Func<HttpRequestMessage,Task<HttpResponseMessage>> Send = request => Client().SendAsync(request);
        private static HttpClient Client()
        {
            if (client != null) return client;
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch (Exception) { }
            client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StartPage-Enhanced/" + typeof(MusicHttp).Assembly.GetName().Version.ToString(3));
            return client;
        }
    }

    // Step 25.10: Last.fm "now playing": the track the account is scrobbling now, from any device or player that scrobbles
    // (user.getRecentTracks; the playing track carries nowplaying="true"). Read-only: no buttons.
    public static class LastFmClient
    {
        public static async Task<NowPlayingState> ReadAsync(MusicSettings options)
        {
            var empty = new NowPlayingState { Kind = MusicSourceKind.LastFm, SourceName = "Last.fm", CanTogglePlay = false, CanNext = false };
            if (options == null || !options.HasLastFm) { empty.Status = "Set your Last.fm user name and API key in Extensions > Music."; return empty; }
            try
            {
                var url = "https://ws.audioscrobbler.com/2.0/?method=user.getrecenttracks&limit=1&format=json&user=" + Uri.EscapeDataString(options.LastFmUser) + "&api_key=" + Uri.EscapeDataString(options.LastFmApiKey);
                using (var response = await MusicHttp.Send(new HttpRequestMessage(HttpMethod.Get,url)).ConfigureAwait(false))
                {
                    var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var state = Parse(text,options.LastFmShowRecent);
                    if (!response.IsSuccessStatusCode && state.Status == null) state.Status = "Last.fm answered " + (int)response.StatusCode + ".";
                    return state;
                }
            }
            catch (Exception ex) { empty.Status = "Last.fm could not be reached (" + ex.Message + ")."; return empty; }
        }

        // Reads user.getRecentTracks JSON (a single track may come as an object instead of a list).
        public static NowPlayingState Parse(string json,bool showRecent)
        {
            var state = new NowPlayingState { Kind = MusicSourceKind.LastFm, SourceName = "Last.fm", CanTogglePlay = false, CanNext = false, Available = true };
            try
            {
                var root = JObject.Parse(json ?? "{}");
                if (root["error"] != null) { state.Available = false; state.Status = "Last.fm: " + (root.Value<string>("message") ?? "error " + root["error"]); return state; }
                var tracks = root["recenttracks"]?["track"];
                var list = tracks is JArray array ? array.OfType<JObject>().ToList() : tracks is JObject single ? new[] { single }.ToList() : new System.Collections.Generic.List<JObject>();
                var playing = list.FirstOrDefault(track => string.Equals((string)track["@attr"]?["nowplaying"] ?? (string)track["nowplaying"],"true",StringComparison.OrdinalIgnoreCase));
                var track0 = playing ?? (showRecent ? list.FirstOrDefault() : null);
                if (track0 == null) return state;
                state.Title = (string)track0["name"];
                state.Artist = Text(track0["artist"]); state.Album = Text(track0["album"]);
                var images = track0["image"] as JArray;
                state.ArtPath = images?.OfType<JObject>().Select(image => (string)image["#text"]).LastOrDefault(url => !string.IsNullOrWhiteSpace(url));
                state.IsPlaying = playing != null; state.IsRecent = playing == null;
                return state;
            }
            catch (Exception ex) { state.Available = false; state.Status = "Last.fm answer could not be read (" + ex.Message + ")."; return state; }
        }

        private static string Text(JToken token) => token == null ? null : token.Type == JTokenType.String ? (string)token : ((string)token["#text"] ?? (string)token["name"]);
    }

    // Step 25.10: ListenBrainz (listenbrainz.org, free and open): what the account is playing now (GET /1/user/<name>/playing-now),
    // else optionally its last listen. A free user token (listenbrainz.org/settings) is sent when set. Cover art comes from the
    // Cover Art Archive when ListenBrainz knows the release. Read-only: no buttons.
    public static class ListenBrainzClient
    {
        public static async Task<NowPlayingState> ReadAsync(MusicSettings options)
        {
            var empty = new NowPlayingState { Kind = MusicSourceKind.ListenBrainz, SourceName = "ListenBrainz", CanTogglePlay = false, CanNext = false };
            if (options == null || !options.HasListenBrainz) { empty.Status = "Set your ListenBrainz user name in Extensions > Music."; return empty; }
            try
            {
                var user = Uri.EscapeDataString(options.ListenBrainzUser); var token = options.ListenBrainzToken;
                var now = await GetAsync("https://api.listenbrainz.org/1/user/" + user + "/playing-now",token).ConfigureAwait(false);
                if (now.Item2 != null) { empty.Status = now.Item2; return empty; }
                var state = Parse(now.Item1,true);
                if (!state.HasSong && options.ListenBrainzShowRecent)
                {
                    var last = await GetAsync("https://api.listenbrainz.org/1/user/" + user + "/listens?count=1",token).ConfigureAwait(false);
                    if (last.Item2 == null) state = Parse(last.Item1,false);
                }
                return state;
            }
            catch (Exception ex) { empty.Status = "ListenBrainz could not be reached (" + ex.Message + ")."; return empty; }
        }

        // (body, error message)
        private static async Task<Tuple<string,string>> GetAsync(string url,string token)
        {
            var request = new HttpRequestMessage(HttpMethod.Get,url);
            if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Token",token);
            using (var response = await MusicHttp.Send(request).ConfigureAwait(false))
            {
                var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.NotFound) return Tuple.Create<string,string>(null,"ListenBrainz has no user with this name.");
                if (response.StatusCode == HttpStatusCode.Unauthorized) return Tuple.Create<string,string>(null,"ListenBrainz did not accept the user token.");
                if (!response.IsSuccessStatusCode) return Tuple.Create<string,string>(null,"ListenBrainz answered " + (int)response.StatusCode + ".");
                if (!(text ?? string.Empty).TrimStart().StartsWith("{",StringComparison.Ordinal)) return Tuple.Create<string,string>(null,"ListenBrainz asked for a browser check. Add your user token (listenbrainz.org/settings).");
                return Tuple.Create<string,string>(text,null);
            }
        }

        // Reads a playing-now or listens answer: payload.listens[0].track_metadata.
        public static NowPlayingState Parse(string json,bool playingNow)
        {
            var state = new NowPlayingState { Kind = MusicSourceKind.ListenBrainz, SourceName = "ListenBrainz", CanTogglePlay = false, CanNext = false, Available = true };
            var root = JObject.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            var listen = (root["payload"]?["listens"] as JArray)?.OfType<JObject>().FirstOrDefault(); if (listen == null) return state;
            var meta = listen["track_metadata"] as JObject; if (meta == null) return state;
            state.Title = (string)meta["track_name"]; state.Artist = (string)meta["artist_name"]; state.Album = (string)meta["release_name"];
            var release = (string)meta["mbid_mapping"]?["release_mbid"] ?? (string)meta["additional_info"]?["release_mbid"];
            if (!string.IsNullOrEmpty(release)) state.ArtPath = "https://coverartarchive.org/release/" + release + "/front-250";
            var player = (string)meta["additional_info"]?["media_player"] ?? (string)meta["additional_info"]?["music_service_name"] ?? (string)meta["additional_info"]?["submission_client"];
            if (!string.IsNullOrEmpty(player)) state.SourceName = "ListenBrainz \u00B7 " + player;
            var duration = (long?)meta["additional_info"]?["duration_ms"] ?? ((long?)meta["additional_info"]?["duration"] * 1000);
            if (duration > 0) state.Duration = TimeSpan.FromMilliseconds(duration.Value);
            state.IsPlaying = playingNow; state.IsRecent = !playingNow;
            return state;
        }
    }

    // Step 25.10: Spotify Web API with the user's own Spotify app (Authorization Code with PKCE, no secret): what plays on any
    // of the account's devices, and play/pause, next and previous (Spotify Premium). Sign-in opens the browser; Spotify sends
    // the code back to http://127.0.0.1:PORT/callback, where StartPage listens once. The tokens are stored encrypted for this
    // Windows user (DPAPI) next to StartPage's settings, never in config.json.
    public static class SpotifyClient
    {
        private const string Scopes = "user-read-playback-state user-modify-playback-state user-read-currently-playing";
        public static Func<string> TokenFile = () => { var api = LandingPageExtension.Instance?.PlayniteApi; return api == null ? null : Path.Combine(api.Paths.ExtensionsDataPath,"a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5","spotify.token"); };
        public static Action<string> OpenBrowser = url => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        private static string accessToken; private static DateTime accessExpires;

        public static bool IsSignedIn => !string.IsNullOrEmpty(LoadRefreshToken());
        public static string LastError { get; private set; }

        // ---- sign-in
        public static string NewVerifier() { var bytes = new byte[48]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes); return Base64Url(bytes); }
        public static string Challenge(string verifier) { using (var sha = SHA256.Create()) return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier))); }
        private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');

        public static string AuthorizeUrl(MusicSettings options,string challenge,string state)
            => "https://accounts.spotify.com/authorize?response_type=code&client_id=" + Uri.EscapeDataString(options.SpotifyClientId) + "&scope=" + Uri.EscapeDataString(Scopes)
               + "&redirect_uri=" + Uri.EscapeDataString(options.SpotifyRedirectUri) + "&code_challenge_method=S256&code_challenge=" + challenge + "&state=" + state;

        // Opens the browser, waits (at most 3 minutes) for Spotify to send the code to the loopback address, then trades it
        // for tokens. Returns null when signed in, else what went wrong.
        public static async Task<string> SignInAsync(MusicSettings options,CancellationToken cancel = default(CancellationToken))
        {
            if (options == null || !options.HasSpotifyApp) return "Enter the Client ID of your Spotify app first.";
            var verifier = NewVerifier(); var state = NewVerifier().Substring(0,16);
            TcpListener listener;
            try { listener = new TcpListener(IPAddress.Loopback,options.SpotifyPort); listener.Start(); }
            catch (Exception ex) { return "Port " + options.SpotifyPort + " is in use (" + ex.Message + "). Choose another port and update the redirect URI of your Spotify app."; }
            try
            {
                OpenBrowser?.Invoke(AuthorizeUrl(options,Challenge(verifier),state));
                var query = await WaitForCallbackAsync(listener,TimeSpan.FromMinutes(3),cancel).ConfigureAwait(false);
                if (query == null) return "No answer from Spotify within 3 minutes.";
                var values = ParseQuery(query);
                if (values.TryGetValue("error",out var error)) return "Spotify: " + error + ".";
                if (!values.TryGetValue("state",out var returned) || returned != state) return "Spotify's answer did not match this sign-in. Try again.";
                if (!values.TryGetValue("code",out var code)) return "Spotify sent no code.";
                return await TokenAsync(options,new[] { "grant_type","authorization_code","code",code,"redirect_uri",options.SpotifyRedirectUri,"client_id",options.SpotifyClientId,"code_verifier",verifier }).ConfigureAwait(false);
            }
            finally { try { listener.Stop(); } catch (Exception) { } }
        }

        // Reads one HTTP request on the loopback listener and answers it with a short page.
        public static async Task<string> WaitForCallbackAsync(TcpListener listener,TimeSpan timeout,CancellationToken cancel)
        {
            var accept = listener.AcceptTcpClientAsync();
            if (await Task.WhenAny(accept,Task.Delay(timeout,cancel)).ConfigureAwait(false) != accept) return null;
            using (var tcp = await accept.ConfigureAwait(false))
            using (var stream = tcp.GetStream())
            {
                var buffer = new byte[8192]; var read = await stream.ReadAsync(buffer,0,buffer.Length,cancel).ConfigureAwait(false);
                var request = Encoding.ASCII.GetString(buffer,0,read);
                var line = request.Split('\n').FirstOrDefault() ?? string.Empty; var parts = line.Split(' ');
                var target = parts.Length > 1 ? parts[1] : string.Empty; var q = target.IndexOf('?');
                var body = "<html><body style='font-family:Segoe UI;background:#1C2436;color:#fff;padding:40px'><h2>StartPage</h2><p>Spotify is connected. You can close this tab and go back to Playnite.</p></body></html>";
                var reply = Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + Encoding.UTF8.GetByteCount(body) + "\r\nConnection: close\r\n\r\n" + body);
                await stream.WriteAsync(reply,0,reply.Length,cancel).ConfigureAwait(false);
                return q >= 0 ? target.Substring(q + 1) : string.Empty;
            }
        }

        public static System.Collections.Generic.Dictionary<string,string> ParseQuery(string query)
        {
            var result = new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in (query ?? string.Empty).TrimStart('?').Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                var eq = pair.IndexOf('='); var key = Uri.UnescapeDataString(eq < 0 ? pair : pair.Substring(0,eq)); var value = eq < 0 ? string.Empty : Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+',' '));
                result[key] = value;
            }
            return result;
        }

        private static async Task<string> TokenAsync(MusicSettings options,string[] form)
        {
            try
            {
                var fields = Enumerable.Range(0,form.Length / 2).Select(i => new System.Collections.Generic.KeyValuePair<string,string>(form[i * 2],form[i * 2 + 1]));
                var request = new HttpRequestMessage(HttpMethod.Post,"https://accounts.spotify.com/api/token") { Content = new FormUrlEncodedContent(fields) };
                using (var response = await MusicHttp.Send(request).ConfigureAwait(false))
                {
                    var json = JObject.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                    if (!response.IsSuccessStatusCode)
                    {
                        var error = (string)json["error_description"] ?? (string)json["error"] ?? ((int)response.StatusCode).ToString();
                        if ((string)json["error"] == "invalid_grant") SignOut();
                        return LastError = "Spotify sign-in failed: " + error + ".";
                    }
                    accessToken = (string)json["access_token"]; accessExpires = DateTime.UtcNow.AddSeconds(((int?)json["expires_in"] ?? 3600) - 60);
                    var refresh = (string)json["refresh_token"]; if (!string.IsNullOrEmpty(refresh)) SaveRefreshToken(refresh);
                    LastError = null; return null;
                }
            }
            catch (Exception ex) { return LastError = "Spotify could not be reached (" + ex.Message + ")."; }
        }

        private static async Task<string> AccessTokenAsync(MusicSettings options)
        {
            if (!string.IsNullOrEmpty(accessToken) && DateTime.UtcNow < accessExpires) return accessToken;
            var refresh = LoadRefreshToken(); if (string.IsNullOrEmpty(refresh) || options == null || !options.HasSpotifyApp) return null;
            var error = await TokenAsync(options,new[] { "grant_type","refresh_token","refresh_token",refresh,"client_id",options.SpotifyClientId }).ConfigureAwait(false);
            return error == null ? accessToken : null;
        }

        public static void SignOut()
        {
            accessToken = null;
            try { var file = TokenFile?.Invoke(); if (!string.IsNullOrEmpty(file) && File.Exists(file)) File.Delete(file); } catch (Exception) { }
        }

        private static void SaveRefreshToken(string token)
        {
            try
            {
                var file = TokenFile?.Invoke(); if (string.IsNullOrEmpty(file)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file,ProtectedData.Protect(Encoding.UTF8.GetBytes(token),Encoding.UTF8.GetBytes("StartPage.Spotify"),DataProtectionScope.CurrentUser));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Saving the Spotify sign-in failed."); }
        }

        private static string LoadRefreshToken()
        {
            try
            {
                var file = TokenFile?.Invoke(); if (string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),Encoding.UTF8.GetBytes("StartPage.Spotify"),DataProtectionScope.CurrentUser));
            }
            catch (Exception) { return null; }
        }

        // ---- playback
        public static async Task<NowPlayingState> ReadAsync(MusicSettings options)
        {
            var empty = new NowPlayingState { Kind = MusicSourceKind.Spotify, SourceName = "Spotify", CanPrevious = true };
            if (options == null || !options.HasSpotifyApp) { empty.Status = "Connect Spotify in Extensions > Music."; return empty; }
            var token = await AccessTokenAsync(options).ConfigureAwait(false);
            if (token == null) { empty.Status = LastError ?? "Sign in to Spotify in Extensions > Music."; return empty; }
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Get,"https://api.spotify.com/v1/me/player?additional_types=episode");
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
                using (var response = await MusicHttp.Send(request).ConfigureAwait(false))
                {
                    if (response.StatusCode == HttpStatusCode.NoContent) { empty.Available = true; return empty; }
                    if (response.StatusCode == HttpStatusCode.Unauthorized) { accessToken = null; empty.Status = "Spotify asked to sign in again."; return empty; }
                    var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode) { empty.Status = "Spotify answered " + (int)response.StatusCode + "."; return empty; }
                    return Parse(text);
                }
            }
            catch (Exception ex) { empty.Status = "Spotify could not be reached (" + ex.Message + ")."; return empty; }
        }

        // Reads GET /v1/me/player (tracks and podcast episodes).
        public static NowPlayingState Parse(string json)
        {
            var state = new NowPlayingState { Kind = MusicSourceKind.Spotify, SourceName = "Spotify", Available = true, CanPrevious = true };
            var root = JObject.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            var item = root["item"] as JObject; if (item == null) return state;
            state.Title = (string)item["name"];
            var artists = (item["artists"] as JArray)?.Select(artist => (string)artist["name"]).Where(name => !string.IsNullOrEmpty(name)).ToList();
            state.Artist = artists != null && artists.Count > 0 ? string.Join(", ",artists) : (string)item["show"]?["name"];
            state.Album = (string)item["album"]?["name"];
            var images = (item["album"]?["images"] ?? item["images"] ?? item["show"]?["images"]) as JArray;
            state.ArtPath = images?.OfType<JObject>().OrderByDescending(image => (int?)image["width"] ?? 0).Select(image => (string)image["url"]).FirstOrDefault();
            state.IsPlaying = (bool?)root["is_playing"] ?? false; state.IsPaused = !state.IsPlaying;
            var duration = (long?)item["duration_ms"] ?? 0; var progress = (long?)root["progress_ms"] ?? 0;
            if (duration > 0) { state.Duration = TimeSpan.FromMilliseconds(duration); state.Position = TimeSpan.FromMilliseconds(Math.Min(progress,duration)); }
            var device = (string)root["device"]?["name"]; if (!string.IsNullOrEmpty(device)) state.SourceName = "Spotify · " + device;
            return state;
        }

        // play, pause, next, previous. Spotify Premium is required for these.
        public static async Task<string> CommandAsync(MusicSettings options,string command)
        {
            var token = await AccessTokenAsync(options).ConfigureAwait(false); if (token == null) return "Sign in to Spotify first.";
            var method = command == "next" || command == "previous" ? HttpMethod.Post : HttpMethod.Put;
            var request = new HttpRequestMessage(method,"https://api.spotify.com/v1/me/player/" + command) { Content = new StringContent(string.Empty) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
            try
            {
                using (var response = await MusicHttp.Send(request).ConfigureAwait(false))
                    return response.IsSuccessStatusCode ? null : response.StatusCode == HttpStatusCode.Forbidden ? "Spotify Premium is needed to control playback." : "Spotify answered " + (int)response.StatusCode + ".";
            }
            catch (Exception ex) { return "Spotify could not be reached (" + ex.Message + ")."; }
        }

        public static void ResetForTests() { accessToken = null; accessExpires = DateTime.MinValue; LastError = null; }
    }
}
