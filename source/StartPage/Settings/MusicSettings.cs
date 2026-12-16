using System;

namespace LandingPage.Settings
{
    // Step 25.10: where the Music now playing widget looks. Automatic takes whichever plays (preferring one), the others a
    // single place. Saved as numbers: append new values at the end.
    public enum MusicSourceKind { Automatic, UniPlaySong, WindowsMedia, Winamp, LastFm, Spotify, ListenBrainz }

    // Step 25.10: music players and online accounts for the Music now playing widget (extension settings > Extensions >
    // Music). The Spotify sign-in is not stored here: it is kept encrypted for this Windows user (SpotifyClient).
    public sealed class MusicSettings : ObservableObjectExt
    {
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));

        // Windows media sessions (foobar2000 2.x, MusicBee, Spotify app, browsers, VLC...) and Winamp: used by Automatic.
        private bool useWindowsMedia = true, useWinamp = true;
        public bool UseWindowsMedia { get => useWindowsMedia; set => SetValue(ref useWindowsMedia,value); }
        public bool UseWinamp { get => useWinamp; set => SetValue(ref useWinamp,value); }
        // Owner report: foobar2000 2.x tells Windows no song position or length. With the beefweb component
        // (foo_beefweb) StartPage reads foobar2000's own time from it; without it, it counts the time since the song began.
        private bool useBeefweb = true, countUnknownTime = true, useRemoteMirror = true;
        // The owner's Remote Mirror component (foo_remote_mirror 1.1.0+) publishes foobar2000's time locally; read first.
        public bool UseRemoteMirror { get => useRemoteMirror; set => SetValue(ref useRemoteMirror,value); }
        public bool UseBeefweb { get => useBeefweb; set => SetValue(ref useBeefweb,value); }
        private int beefwebPort = 8880;
        public int BeefwebPort { get => beefwebPort; set => SetValue(ref beefwebPort,Limit(value,1,65535)); }
        public bool CountUnknownTime { get => countUnknownTime; set => SetValue(ref countUnknownTime,value); }

        // Last.fm: what the account is scrobbling now (any device). Read-only.
        private string lastFmUser = string.Empty, lastFmApiKey = string.Empty;
        public string LastFmUser { get => lastFmUser; set => SetValue(ref lastFmUser,(value ?? string.Empty).Trim()); }
        public string LastFmApiKey { get => lastFmApiKey; set => SetValue(ref lastFmApiKey,(value ?? string.Empty).Trim()); }
        private int lastFmPollSeconds = 15;
        public int LastFmPollSeconds { get => lastFmPollSeconds; set => SetValue(ref lastFmPollSeconds,Limit(value,5,300)); }
        // Also show the last scrobbled track (marked as last played) when nothing is playing now.
        private bool lastFmShowRecent;
        public bool LastFmShowRecent { get => lastFmShowRecent; set => SetValue(ref lastFmShowRecent,value); }

        // Spotify Web API: the Client ID of the user's own Spotify app (developer.spotify.com) and the loopback port of its
        // redirect URI (http://127.0.0.1:PORT/callback).
        private string spotifyClientId = string.Empty;
        public string SpotifyClientId { get => spotifyClientId; set => SetValue(ref spotifyClientId,(value ?? string.Empty).Trim()); }
        private int spotifyPort = 8890;
        public int SpotifyPort { get => spotifyPort; set => SetValue(ref spotifyPort,Limit(value,1024,65535),nameof(SpotifyPort),nameof(SpotifyRedirectUri)); }
        [Newtonsoft.Json.JsonIgnore] public string SpotifyRedirectUri => "http://127.0.0.1:" + spotifyPort + "/callback";
        private int spotifyPollSeconds = 5;
        public int SpotifyPollSeconds { get => spotifyPollSeconds; set => SetValue(ref spotifyPollSeconds,Limit(value,2,120)); }

        // ListenBrainz (free, open source scrobbling; step 25.10 owner request: Last.fm API keys need Last.fm Pro since
        // 1 December 2026): what the account plays now, from any player that scrobbles to it. The user token (free, from
        // listenbrainz.org/settings) is optional and kept encrypted for this Windows user.
        private string listenBrainzUser = string.Empty;
        public string ListenBrainzUser { get => listenBrainzUser; set => SetValue(ref listenBrainzUser,(value ?? string.Empty).Trim()); }
        private string listenBrainzTokenProtected = string.Empty;
        public string ListenBrainzTokenProtected { get => listenBrainzTokenProtected; set => SetValue(ref listenBrainzTokenProtected,value ?? string.Empty,nameof(ListenBrainzTokenProtected),nameof(HasListenBrainzToken)); }
        [Newtonsoft.Json.JsonIgnore] public bool HasListenBrainzToken => !string.IsNullOrEmpty(listenBrainzTokenProtected);
        [Newtonsoft.Json.JsonIgnore] public string ListenBrainzToken
        {
            get { try { return string.IsNullOrEmpty(listenBrainzTokenProtected) ? null : System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(listenBrainzTokenProtected),Entropy,System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch (Exception) { return null; } }
            set { ListenBrainzTokenProtected = string.IsNullOrWhiteSpace(value) ? string.Empty : Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(value.Trim()),Entropy,System.Security.Cryptography.DataProtectionScope.CurrentUser)); }
        }
        private static readonly byte[] Entropy = System.Text.Encoding.UTF8.GetBytes("StartPage.ListenBrainz");
        private int listenBrainzPollSeconds = 15;
        public int ListenBrainzPollSeconds { get => listenBrainzPollSeconds; set => SetValue(ref listenBrainzPollSeconds,Limit(value,5,300)); }
        private bool listenBrainzShowRecent;
        public bool ListenBrainzShowRecent { get => listenBrainzShowRecent; set => SetValue(ref listenBrainzShowRecent,value); }
        [Newtonsoft.Json.JsonIgnore] public bool HasListenBrainz => !string.IsNullOrEmpty(listenBrainzUser);

        [Newtonsoft.Json.JsonIgnore] public bool HasLastFm => !string.IsNullOrEmpty(lastFmUser) && !string.IsNullOrEmpty(lastFmApiKey);
        [Newtonsoft.Json.JsonIgnore] public bool HasSpotifyApp => !string.IsNullOrEmpty(spotifyClientId);
    }
}
