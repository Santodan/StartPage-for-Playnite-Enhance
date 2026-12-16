# Run -STA. Step 25.10: the Music now playing sources: Windows media controls (live check when something plays), Winamp
# captions, Last.fm and Spotify answers, Spotify's PKCE sign-in through the loopback address (a stand-in Spotify),
# the encrypted sign-in file, and MusicHub's Automatic choice (preferred source, playing before paused, app filter).
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Net.Http
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
function Pump($milliseconds = 30) {
    $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
    do { $frame = [Windows.Threading.DispatcherFrame]::new(); [void][Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue = $false }); [Windows.Threading.Dispatcher]::PushFrame($frame); Start-Sleep -Milliseconds 5 } while ([datetime]::UtcNow -lt $until)
}
$S = [LandingPage.Utils.SpotifyClient]; $Hub = [LandingPage.Utils.MusicHub]
$root = Join-Path ([IO.Path]::GetTempPath()) ('sp-music-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($root)

# A stand-in Spotify/Last.fm: answers MusicHttp requests from C# (PowerShell script blocks cannot run on the HTTP threads).
$refs = @('System.dll','System.Net.Http.dll','System.Core.dll')
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System; using System.Collections.Generic; using System.Net; using System.Net.Http; using System.Threading.Tasks;
public static class FakeWeb {
    public static List<string> Requests = new List<string>(); public static List<string> Bodies = new List<string>();
    public static string PlayerJson = "{}"; public static HttpStatusCode CommandStatus = HttpStatusCode.NoContent; public static string LastFmJson = "{}";
    public static string LbNow = "{}", LbListens = "{}"; public static HttpStatusCode LbStatus = HttpStatusCode.OK; public static List<string> Auth = new List<string>();
    public static Task<HttpResponseMessage> Send(HttpRequestMessage request) {
        var url = request.RequestUri.ToString(); Requests.Add(request.Method + " " + url);
        if (request.Content != null) Bodies.Add(request.Content.ReadAsStringAsync().Result);
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        if (url.StartsWith("https://accounts.spotify.com/api/token")) response.Content = new StringContent("{\"access_token\":\"AT\",\"expires_in\":3600,\"refresh_token\":\"RT-secret\"}");
        else if (url.StartsWith("https://api.spotify.com/v1/me/player?")) response.Content = new StringContent(PlayerJson);
        else if (url.StartsWith("https://api.spotify.com/v1/me/player/")) { response.StatusCode = CommandStatus; response.Content = new StringContent(""); }
        else if (url.StartsWith("https://ws.audioscrobbler.com/")) response.Content = new StringContent(LastFmJson);
        else if (url.StartsWith("https://api.listenbrainz.org/")) { Auth.Add(request.Headers.Authorization == null ? "" : request.Headers.Authorization.ToString()); response.StatusCode = LbStatus; response.Content = new StringContent(url.Contains("playing-now") ? LbNow : LbListens); }
        else response.StatusCode = HttpStatusCode.NotFound;
        return Task.FromResult(response);
    }
    public static Func<HttpRequestMessage,Task<HttpResponseMessage>> Delegate() { return Send; }
    public static string TokenPath; public static Func<string> TokenFunc() { return () => TokenPath; }
    public static Func<T> Const<T>(T value) { return () => value; }
    public static Func<A,R> Const1<A,R>(R value) { return a => value; }
    public static string Beefweb; public static List<string> BeefwebAsked = new List<string>();
    public static Task<string> BeefwebGet(string url) { BeefwebAsked.Add(url); return Task.FromResult(Beefweb); }
    public static Func<string,Task<string>> BeefwebDelegate() { return BeefwebGet; }
    public static DateTime Clock = new DateTime(2026,12,15,10,0,0,DateTimeKind.Utc); public static Func<DateTime> ClockFunc() { return () => Clock; }
}
"@
try {
    # ---------------------------------------------------------------- Winamp captions and app names
    $W = [LandingPage.Utils.WinampPlayer]
    $cases = @(@('12. Lordi - Hard Rock Hallelujah - Winamp','Lordi','Hard Rock Hallelujah'),@('3. Song Only - Winamp [Paused]',$null,'Song Only'),@('Winamp',$null,$null),@('1. A - B - C - Winamp','A','B - C'))
    foreach ($case in $cases) { $parsed = $W::ParseCaption($case[0]); if ($parsed.Item1 -ne $case[1] -or $parsed.Item2 -ne $case[2]) { throw "Winamp caption '$($case[0])' read as '$($parsed.Item1)' / '$($parsed.Item2)'" } }
    $W::FindWindowHook = [Func[IntPtr]]{ [IntPtr]::Zero }
    if ($W::Read().Available -or $W::TogglePlay()) { throw 'A missing Winamp was read' }
    $M = [LandingPage.Utils.WindowsMediaSessions]
    foreach ($pair in @(@('foobar2000.exe','foobar2000'),@('Spotify.exe','Spotify'),@('Microsoft.ZuneMusic_8wekyb3d8bbwe!Microsoft.ZuneMusic','Media Player'),@('308046B0AF4A39CB','Firefox'),@('MusicBee.exe','MusicBee'),@('Chrome','Chrome'))) {
        if ($M::AppName($pair[0]) -ne $pair[1]) { throw "App name of $($pair[0]) is $($M::AppName($pair[0]))" }
    }
    'PASS: Winamp captions, a missing Winamp, and player names from Windows app ids.'

    # Live: whatever Windows reports now (skipped when nothing plays).
    $live = @($M::ReadAll($true))
    if ($live.Count -eq 0) { 'NOTE: no app plays in Windows media controls; live check skipped.' }
    else {
        $first = $live[0]
        if (!$first.Available -or !$first.SourceName -or !$first.Title -or $first.Kind -ne 'WindowsMedia') { throw "A live Windows media session was not read: $($first.SourceName) $($first.Title)" }
        "PASS: live Windows media session: $($first.SourceName) - $($first.Title) (art: $([bool]$first.ArtBytes), next: $($first.CanNext))."
    }

    # ---------------------------------------------------------------- Last.fm
    $L = [LandingPage.Utils.LastFmClient]
    $now = $L::Parse('{"recenttracks":{"track":[{"artist":{"#text":"Lordi"},"name":"Would You Love a Monsterman?","album":{"#text":"The Monsterican Dream"},"image":[{"size":"small","#text":"https://img/s.jpg"},{"size":"extralarge","#text":"https://img/xl.jpg"}],"@attr":{"nowplaying":"true"}},{"artist":{"#text":"Old"},"name":"Older"}]}}',$false)
    if (!$now.IsPlaying -or $now.Title -ne 'Would You Love a Monsterman?' -or $now.Artist -ne 'Lordi' -or $now.Album -ne 'The Monsterican Dream' -or $now.ArtPath -ne 'https://img/xl.jpg' -or $now.CanTogglePlay -or $now.CanNext) { throw 'Last.fm now playing was not read' }
    $single = $L::Parse('{"recenttracks":{"track":{"artist":{"#text":"Solo"},"name":"Last One"}}}',$true)
    if ($single.Title -ne 'Last One' -or !$single.IsRecent -or $single.IsPlaying) { throw 'A single (object) last scrobble was not read as recent' }
    if ($L::Parse('{"recenttracks":{"track":{"artist":{"#text":"Solo"},"name":"Last One"}}}',$false).HasSong) { throw 'A recent track showed with Show recent off' }
    $err = $L::Parse('{"error":10,"message":"Invalid API key"}',$false); if ($err.Available -or $err.Status -notmatch 'Invalid API key') { throw 'A Last.fm error was not reported' }
    'PASS: Last.fm now playing (largest image), a single last scrobble, show recent off, and errors.'

    # ---------------------------------------------------------------- ListenBrainz (free; Last.fm API keys need Pro)
    $LB = [LandingPage.Utils.ListenBrainzClient]
    $lbNow = '{"payload":{"count":1,"playing_now":true,"listens":[{"playing_now":true,"track_metadata":{"artist_name":"Lordi","track_name":"Devil Is a Loser","release_name":"Get Heavy","additional_info":{"media_player":"foobar2000","duration_ms":208000,"release_mbid":"11111111-2222-3333-4444-555555555555"}}}]}}'
    $p = $LB::Parse($lbNow,$true)
    if (!$p.IsPlaying -or $p.IsRecent -or $p.Title -ne 'Devil Is a Loser' -or $p.Artist -ne 'Lordi' -or $p.Album -ne 'Get Heavy' -or $p.Duration.TotalSeconds -ne 208 -or $p.SourceName -ne ('ListenBrainz ' + [char]0x00B7 + ' foobar2000') -or $p.ArtPath -ne 'https://coverartarchive.org/release/11111111-2222-3333-4444-555555555555/front-250' -or $p.CanNext -or $p.CanTogglePlay) { throw "ListenBrainz playing now was not read: $($p.Title) / $($p.SourceName) / $($p.ArtPath)" }
    if ($LB::Parse('{"payload":{"count":0,"listens":[]}}',$true).HasSong) { throw 'An empty ListenBrainz answer showed a song' }
    [LandingPage.Utils.MusicHttp]::Send = [FakeWeb]::Delegate()
    $lbMusic = [LandingPage.Settings.MusicSettings]::new()
    if ($LB::ReadAsync($lbMusic).Result.Status -notmatch 'user name') { throw 'A missing ListenBrainz user was not reported' }
    $lbMusic.ListenBrainzUser = 'some user'
    [FakeWeb]::LbNow = $lbNow
    $r = $LB::ReadAsync($lbMusic).Result
    if ($r.Title -ne 'Devil Is a Loser' -or ([FakeWeb]::Requests | Select-Object -Last 1) -notmatch '^GET https://api\.listenbrainz\.org/1/user/some( |%20)user/playing-now$' -or [FakeWeb]::Auth[-1]) { throw "ListenBrainz was not asked for the user's playing now: $([FakeWeb]::Requests | Select-Object -Last 1)" }
    [FakeWeb]::LbNow = '{"payload":{"count":0,"listens":[]}}'
    [FakeWeb]::LbListens = '{"payload":{"count":1,"listens":[{"listened_at":1,"track_metadata":{"artist_name":"Old","track_name":"Older","mbid_mapping":{"release_mbid":"abc"}}}]}}'
    $lbMusic.ListenBrainzToken = 'lb-secret-token'; $lbMusic.ListenBrainzShowRecent = $true
    $r =$LB::ReadAsync($lbMusic).Result
    if ($r.Title -ne 'Older' -or !$r.IsRecent -or $r.IsPlaying -or [FakeWeb]::Auth[-1] -ne 'Token lb-secret-token' -or ([FakeWeb]::Requests | Select-Object -Last 1) -notmatch '/listens\?count=1$') { throw "The last listen (with the token) was not read: $($r.Title) $([FakeWeb]::Auth[-1])" }
    $lbMusic.ListenBrainzShowRecent = $false
    if ($LB::ReadAsync($lbMusic).Result.HasSong) { throw 'The last listen showed with Show recent off' }
    [FakeWeb]::LbNow = '<html>Please verify you are human</html>'
    if ($LB::ReadAsync($lbMusic).Result.Status -notmatch 'browser check') { throw 'A browser check page was not explained' }
    [FakeWeb]::LbStatus = [Net.HttpStatusCode]::NotFound
    if ($LB::ReadAsync($lbMusic).Result.Status -notmatch 'no user') { throw 'An unknown ListenBrainz user was not reported' }
    [FakeWeb]::LbStatus = [Net.HttpStatusCode]::OK
    $saved = [Newtonsoft.Json.JsonConvert]::SerializeObject($lbMusic)
    if ($saved -match 'lb-secret-token' -or !$lbMusic.ListenBrainzTokenProtected) { throw 'The ListenBrainz token was saved in clear text' }
    $back = [Newtonsoft.Json.JsonConvert]::DeserializeObject($saved,[LandingPage.Settings.MusicSettings])
    if ($back.ListenBrainzToken -ne 'lb-secret-token' -or $back.ListenBrainzUser -ne 'some user' -or $back.ListenBrainzShowRecent) { throw 'ListenBrainz settings did not round-trip' }
    $lbMusic.ListenBrainzToken = ''; if ($lbMusic.ListenBrainzTokenProtected) { throw 'Forgetting the token kept it' }
    'PASS: ListenBrainz playing now (player, length, cover art), the last listen with the token, show recent off, browser check, unknown user, token kept encrypted.'

    # ---------------------------------------------------------------- Spotify
    if ($S::Challenge('dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk') -ne 'E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM') { throw 'PKCE challenge does not match RFC 7636' }
    $v = $S::NewVerifier(); if ($v.Length -lt 43 -or $v -match '[+/=]') { throw "Verifier is not base64url of 32+ bytes: $v" }
    $q = $S::ParseQuery('?code=abc%20d&state=xyz&empty'); if ($q['code'] -ne 'abc d' -or $q['state'] -ne 'xyz' -or $q['empty'] -ne '') { throw 'Query parsing failed' }
    $music = [LandingPage.Settings.MusicSettings]::new(); $music.SpotifyClientId = 'client123'; $music.SpotifyPort = 0
    if ($music.SpotifyPort -ne 1024) { throw 'Port is not clamped' }
    $port = Get-Random -Minimum 20000 -Maximum 40000; $music.SpotifyPort = $port
    $auth = $S::AuthorizeUrl($music,'CH','ST')
    if ($auth -notmatch '^https://accounts\.spotify\.com/authorize\?' -or $auth -notmatch 'client_id=client123' -or $auth -notmatch [regex]::Escape('redirect_uri=http%3A%2F%2F127.0.0.1%3A' + $port + '%2Fcallback') -or $auth -notmatch 'code_challenge_method=S256' -or $auth -notmatch 'user-modify-playback-state') { throw "Authorize URL is wrong: $auth" }

    [LandingPage.Utils.MusicHttp]::Send = [FakeWeb]::Delegate()
    $tokenFile = Join-Path $root 'spotify.token'; [FakeWeb]::TokenPath = $tokenFile; $S::TokenFile = [FakeWeb]::TokenFunc(); $S::ResetForTests()
    # The "browser": follows the authorize URL by calling the loopback callback with the same state.
    $script:opened = $null; $S::OpenBrowser = [Action[string]]{ param($url) $script:opened = $url }
    $signIn = $S::SignInAsync($music,[Threading.CancellationToken]::None)
    $until = [datetime]::UtcNow.AddSeconds(5); while (!$script:opened -and [datetime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 20 }
    if (!$script:opened) { throw 'Sign-in did not open the browser' }
    $state = $S::ParseQuery(([Uri]$script:opened).Query)['state']
    $page = (Invoke-WebRequest -UseBasicParsing -Uri ("http://127.0.0.1:$port/callback?code=CODE123&state=" + $state)).Content
    if (!$signIn.Wait(10000)) { throw 'Sign-in did not finish' }
    if ($signIn.Result) { throw "Sign-in failed: $($signIn.Result)" }
    if ($page -notmatch 'Spotify is connected') { throw 'The browser did not get the connected page' }
    $body = [FakeWeb]::Bodies[0]
    if ($body -notmatch 'grant_type=authorization_code' -or $body -notmatch 'code=CODE123' -or $body -notmatch 'code_verifier=' -or $body -notmatch 'client_id=client123') { throw "Token request is wrong: $body" }
    if (!$S::IsSignedIn -or ([IO.File]::ReadAllText($tokenFile) -match 'RT-secret')) { throw 'The refresh token was not stored encrypted' }
    'PASS: Spotify PKCE (RFC 7636 vector), authorize URL, loopback sign-in, token request and encrypted sign-in file.'

    [FakeWeb]::PlayerJson = '{"is_playing":true,"progress_ms":61000,"device":{"name":"Phone"},"item":{"name":"Hard Rock Hallelujah","duration_ms":245000,"artists":[{"name":"Lordi"},{"name":"Guest"}],"album":{"name":"The Arockalypse","images":[{"url":"https://i/s.jpg","width":64},{"url":"https://i/l.jpg","width":640}]}}}'
    $sp = $S::ReadAsync($music).Result
    if ($sp.Title -ne 'Hard Rock Hallelujah' -or $sp.Artist -ne 'Lordi, Guest' -or $sp.Album -ne 'The Arockalypse' -or $sp.ArtPath -ne 'https://i/l.jpg' -or !$sp.IsPlaying -or $sp.Position.TotalSeconds -ne 61 -or $sp.Duration.TotalSeconds -ne 245 -or $sp.SourceName -notmatch 'Phone') { throw "Spotify playback was not read: $($sp.Title) $($sp.Artist) $($sp.SourceName)" }
    if (![FakeWeb]::Requests[-1].Contains('Bearer') -and ![FakeWeb]::Requests[-1].StartsWith('GET https://api.spotify.com/v1/me/player')) { throw 'The player was not asked' }
    if ($S::CommandAsync($music,'next').Result) { throw 'Next failed' }
    if (([FakeWeb]::Requests | Select-Object -Last 1) -ne 'POST https://api.spotify.com/v1/me/player/next') { throw "Next used the wrong request: $([FakeWeb]::Requests | Select-Object -Last 1)" }
    [FakeWeb]::CommandStatus = [Net.HttpStatusCode]::Forbidden
    if ($S::CommandAsync($music,'pause').Result -notmatch 'Premium') { throw 'A Free account should be told Premium is needed' }
    $ep = $S::Parse('{"is_playing":false,"item":{"name":"Episode 1","duration_ms":1000,"show":{"name":"A Podcast","images":[{"url":"https://p/1.jpg","width":300}]}}}')
    if ($ep.Artist -ne 'A Podcast' -or $ep.ArtPath -ne 'https://p/1.jpg' -or !$ep.IsPaused) { throw 'A podcast episode was not read' }
    $S::SignOut(); if ($S::IsSignedIn -or (Test-Path $tokenFile)) { throw 'Sign out did not forget the sign-in' }
    'PASS: Spotify playback (track and episode), next, Premium message and sign out.'

    # ---------------------------------------------------------------- MusicHub
    $script:ups = [LandingPage.Utils.NowPlayingState]::new(); $script:ups.Available = $true; $script:ups.SourceName = 'UniPlaySong'; $script:ups.Kind = 'UniPlaySong'
    $win = [LandingPage.Utils.NowPlayingState]::new(); $win.Available = $true; $win.Kind = 'WindowsMedia'; $win.SourceName = 'foobar2000'; $win.Status = 'foobar2000.exe'; $win.Title = 'Glow'; $win.Artist = 'Eric Prydz'; $win.IsPlaying = $true
    $own = [LandingPage.Utils.NowPlayingState]::new(); $own.Available = $true; $own.Kind = 'WindowsMedia'; $own.SourceName = 'Playnite'; $own.Status = 'Playnite.DesktopApp.exe'; $own.Title = 'Self'; $own.IsPlaying = $true
    $chrome = [LandingPage.Utils.NowPlayingState]::new(); $chrome.Available = $true; $chrome.Kind = 'WindowsMedia'; $chrome.SourceName = 'Chrome'; $chrome.Status = 'Chrome'; $chrome.Title = 'A video'; $chrome.IsPaused = $true
    $script:sessions = [Collections.Generic.List[LandingPage.Utils.NowPlayingState]]::new(); $script:sessions.Add($own); $script:sessions.Add($chrome); $script:sessions.Add($win)
    $Hub::Reset()
    function Const($type,$value) { [FakeWeb].GetMethod('Const').MakeGenericMethod($type).Invoke($null,@(,$value)) }
    $Hub::UniPlaySongRead = Const ([LandingPage.Utils.NowPlayingState]) $script:ups
    $Hub::WinampRead = Const ([LandingPage.Utils.NowPlayingState]) ([LandingPage.Utils.NowPlayingState]::new())
    $Hub::WindowsRead = Const ([Collections.Generic.List[LandingPage.Utils.NowPlayingState]]) $script:sessions
    $hubMusic = [LandingPage.Settings.MusicSettings]::new(); $Hub::Options = [Func[LandingPage.Settings.MusicSettings]]{ $hubMusic }
    $Hub::SpotifySignedIn = [Func[bool]]{ $false }
    function Current($source,$prefer,$app) { $c = $Hub::Current($source,$prefer,$app); $until = [datetime]::UtcNow.AddSeconds(3); while (($c.Kind -eq 'Automatic' -or !$c.HasSong) -and [datetime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 50; $c = $Hub::Current($source,$prefer,$app) }; $c }
    $auto = Current 'Automatic' 'UniPlaySong' ''
    if ($auto.Title -ne 'Glow' -or $auto.SourceName -ne 'foobar2000') { throw "Automatic should show the playing foobar2000 (UniPlaySong is silent): $($auto.SourceName) $($auto.Title)" }
    $script:ups.SongPath = 'C:\m\01 - Theme.mp3'; $script:ups.IsPlaying = $true
    if ((Current 'Automatic' 'UniPlaySong' '').SourceName -ne 'UniPlaySong') { throw 'The preferred UniPlaySong should win when both play' }
    if ((Current 'Automatic' 'WindowsMedia' '').SourceName -ne 'foobar2000') { throw 'Prefer Windows media should show foobar2000' }
    $script:ups.IsPaused = $true; $script:ups.IsPlaying = $true
    if ((Current 'Automatic' 'UniPlaySong' '').SourceName -ne 'foobar2000') { throw 'A playing app should win over a paused preferred one' }
    if ((Current 'WindowsMedia' 'UniPlaySong' 'chrome').Title -ne 'A video') { throw 'The app filter did not pick Chrome' }
    if ((Current 'WindowsMedia' 'UniPlaySong' 'Playnite').HasSong) { throw "Playnite's own session must not be shown" }
    $hubMusic.UseWindowsMedia = $false
    if ((Current 'Automatic' 'WindowsMedia' '').SourceName -ne 'UniPlaySong') { throw 'Windows media off should leave Automatic to the others' }
    # ListenBrainz through the hub: only with a user name.
    $lbState = [LandingPage.Utils.NowPlayingState]::new(); $lbState.Available = $true; $lbState.Kind = 'ListenBrainz'; $lbState.SourceName = 'ListenBrainz'; $lbState.Title = 'Scrobbled'; $lbState.IsPlaying = $true
    $Hub::ListenBrainzRead = [FakeWeb].GetMethod('Const1').MakeGenericMethod([LandingPage.Settings.MusicSettings],[Threading.Tasks.Task[LandingPage.Utils.NowPlayingState]]).Invoke($null,@(,[Threading.Tasks.Task]::FromResult($lbState)))
    if ($Hub::Current('ListenBrainz','UniPlaySong','').Status -notmatch 'user name') { throw 'ListenBrainz without a user name should say so' }
    $hubMusic.ListenBrainzUser = 'me'
    if ((Current 'ListenBrainz' 'UniPlaySong' '').Title -ne 'Scrobbled') { throw 'The ListenBrainz source did not show the listen' }
    'PASS: MusicHub Automatic (preferred first, playing before paused), single sources, app filter, Playnite excluded, sources turned off, ListenBrainz.'

    # ---------------------------------------------------------------- foobar2000 song time (owner report: no progress bar)
    $T = [LandingPage.Utils.PlaybackTimeline]; $T::Reset(); $T::Now = [FakeWeb]::ClockFunc(); $T::Get = [FakeWeb]::BeefwebDelegate()
    function Foobar($title,$playing) { $st = [LandingPage.Utils.NowPlayingState]::new(); $st.Available = $true; $st.Kind = 'WindowsMedia'; $st.SourceName = 'foobar2000'; $st.Status = 'foobar2000.exe'; $st.Title = $title; $st.Artist = 'Lordi'; $st.IsPlaying = $playing; $st }
    $fbMusic = [LandingPage.Settings.MusicSettings]::new()
    if (!$fbMusic.UseBeefweb -or $fbMusic.BeefwebPort -ne 8880 -or !$fbMusic.CountUnknownTime) { throw 'foobar2000 time defaults are wrong' }
    # beefweb answers: exact time and length, moving on while it plays.
    [FakeWeb]::Beefweb = '{"player":{"playbackState":"playing","activeItem":{"position":61.5,"duration":245.0,"columns":["Swamp Song"]}}}'
    $s1 = Foobar 'Swamp Song' $true; $T::Fill($s1,$fbMusic); $until = [datetime]::UtcNow.AddSeconds(3); while ([FakeWeb]::BeefwebAsked.Count -eq 0 -and [datetime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 20 }; Start-Sleep -Milliseconds 150
    if ([FakeWeb]::BeefwebAsked[0] -ne 'http://127.0.0.1:8880/api/player?columns=%25title%25') { throw "beefweb was asked wrongly: $([FakeWeb]::BeefwebAsked[0])" }
    [FakeWeb]::Clock = [FakeWeb]::Clock.AddSeconds(2)
    $s2 = Foobar 'Swamp Song' $true; $T::Fill($s2,$fbMusic)
    if ($s2.TimeFrom -ne 'beefweb' -or $s2.Duration.TotalSeconds -ne 245 -or [math]::Round($s2.Position.TotalSeconds,1) -ne 63.5) { throw "beefweb time was not used: $($s2.TimeFrom) $($s2.Position) / $($s2.Duration)" }
    $other = Foobar 'Another Song' $true; $T::Fill($other,$fbMusic); if ($other.TimeFrom -eq 'beefweb') { throw "beefweb's time was used for another song" }
    # Without beefweb: counted since the song began, stopping while paused, new song from zero.
    $T::Reset(); $T::Now = [FakeWeb]::ClockFunc(); [FakeWeb]::Beefweb = $null; $fbMusic.UseBeefweb = $false
    $c1 = Foobar 'Counted' $true; $T::Fill($c1,$fbMusic); if ($c1.TimeFrom -ne 'counted' -or $c1.Position.TotalSeconds -ne 0 -or $c1.Duration) { throw 'Counting did not start at zero without a length' }
    [FakeWeb]::Clock = [FakeWeb]::Clock.AddSeconds(30); $c2 = Foobar 'Counted' $true; $T::Fill($c2,$fbMusic); if ($c2.Position.TotalSeconds -ne 30) { throw "Counted time: $($c2.Position)" }
    $p = Foobar 'Counted' $true; $p.IsPaused = $true; $T::Fill($p,$fbMusic)
    [FakeWeb]::Clock = [FakeWeb]::Clock.AddSeconds(100); $p2 = Foobar 'Counted' $true; $p2.IsPaused = $true; $T::Fill($p2,$fbMusic); if ($p2.Position.TotalSeconds -ne 30) { throw "Paused time moved: $($p2.Position)" }
    $c3 = Foobar 'Counted' $true; $T::Fill($c3,$fbMusic); [FakeWeb]::Clock = [FakeWeb]::Clock.AddSeconds(5); $c4 = Foobar 'Counted' $true; $T::Fill($c4,$fbMusic); if ($c4.Position.TotalSeconds -ne 35) { throw "Resumed time: $($c4.Position)" }
    $n = Foobar 'Next one' $true; $T::Fill($n,$fbMusic); if ($n.Position.TotalSeconds -ne 0) { throw 'A new song did not count from zero' }
    $own = Foobar 'Own time' $true; $own.Duration = [timespan]::FromMinutes(3); $own.Position = [timespan]::FromSeconds(10); $T::Fill($own,$fbMusic); if ($own.TimeFrom -or $own.Position.TotalSeconds -ne 10) { throw "A player's own time was replaced" }
    $fbMusic.CountUnknownTime = $false; $q = Foobar 'Quiet' $true; $T::Fill($q,$fbMusic); if ($q.Position -ne $null) { throw 'Counting off still counted' }
    $V = [LandingPage.Views.NowPlayingWidgetView]
    if ($V::TimeLine([timespan]::FromSeconds(83),[timespan]::FromSeconds(245),$true,'CurrentAndTotal') -ne '1:23 / 4:05' -or $V::TimeLine([timespan]::FromSeconds(83),[timespan]::FromSeconds(245),$true,'Remaining') -ne ([string][char]0x2212 + '2:42') -or $V::TimeLine([timespan]::FromSeconds(83),[timespan]::Zero,$true,'CurrentAndTotal') -ne '1:23' -or $V::TimeLine([timespan]::Zero,[timespan]::Zero,$false,'Current') -ne '') { throw 'Time formats are wrong' }
    # The owner's Remote Mirror component (foo_remote_mirror 1.1.0) publishes foobar2000's state in shared memory: the
    # same block (name, magic, layout, write counter, JSON) is written here and read through the real reader.
    $T::Reset(); $T::Now = [Func[datetime]]{ [datetime]::UtcNow }; $fbMusic.CountUnknownTime = $true; $fbMusic.UseBeefweb = $false
    if (!$fbMusic.UseRemoteMirror) { throw 'Remote Mirror should be read by default' }
    $updated = [long]([datetime]::UtcNow - [datetime]::new(1970,1,1,0,0,0,[DateTimeKind]::Utc)).TotalMilliseconds - 2000
    if ($T::RemoteMirrorDefaultMapping -ne 'Local\foo_remote_mirror_nowplaying') { throw 'The Remote Mirror block name changed' }
    $T::RemoteMirrorMapping = 'Local\startpage_test_' + [guid]::NewGuid().ToString('N')
    $block = [IO.MemoryMappedFiles.MemoryMappedFile]::CreateNew($T::RemoteMirrorMapping,65536)
    try {
        $view = $block.CreateViewAccessor()
        function Publish($text) { $bytes = [Text.Encoding]::UTF8.GetBytes($text); $view.Write(0,[uint32]0x504E4D52); $view.Write(4,[uint32]1); $view.Write(8,[int]1); $view.WriteArray(64,$bytes,0,$bytes.Length); $view.Write(12,[uint32]$bytes.Length); $view.Write(8,[int]2) }
        Publish ('{"state":"playing","position":61.5,"length":276.0,"title":"Go To Hell","artist":"Megadeth","album":"Hidden Treasures","path":"C:\\m\\go.flac","updated":' + $updated + ',"version":"1.1.0"}')
        $rm = Foobar 'Go To Hell' $true; $T::Fill($rm,$fbMusic)
        if ($rm.Album -ne 'Hidden Treasures') { throw "foobar2000's album (not sent to Windows) was not taken from Remote Mirror: $($rm.Album)" }
        if ($rm.TimeFrom -ne 'remote-mirror' -or $rm.Duration.TotalSeconds -ne 276 -or $rm.Position.TotalSeconds -lt 63 -or $rm.Position.TotalSeconds -gt 64.5) { throw "Remote Mirror's time was not read: $($rm.TimeFrom) $($rm.Position) / $($rm.Duration)" }
        Publish ('{"state":"paused","position":61.5,"length":276.0,"title":"Go To Hell","updated":' + $updated + '}')
        $rp = Foobar 'Go To Hell' $true; $rp.IsPaused = $true; $T::Fill($rp,$fbMusic); if ($rp.Position.TotalSeconds -ne 61.5) { throw 'A paused Remote Mirror time moved on' }
        $ro = Foobar 'Another Song' $true; $T::Fill($ro,$fbMusic); if ($ro.TimeFrom -eq 'remote-mirror') { throw "Remote Mirror's time was used for another song" }
        $view.Write(8,[int]3); $rw = Foobar 'Go To Hell' $true; $T::Fill($rw,$fbMusic); if ($rw.TimeFrom -eq 'remote-mirror') { throw 'A block being written was read' }
        $view.Write(8,[int]4); $fbMusic.UseRemoteMirror = $false; $rf = Foobar 'Go To Hell' $true; $T::Fill($rf,$fbMusic); if ($rf.TimeFrom -eq 'remote-mirror') { throw 'Remote Mirror off was still read' }
        $view.Dispose()
    } finally { $block.Dispose() }
    $fbMusic.UseRemoteMirror = $true
    $fbMusic.UseRemoteMirror = $true; $rn = Foobar 'Go To Hell' $true; $T::Fill($rn,$fbMusic); if ($rn.TimeFrom -ne 'counted') { throw 'Without the component the time should be counted' }
    $T::Reset(); $T::Now = [Func[datetime]]{ [datetime]::UtcNow }
    'PASS: foobar2000 song time from Remote Mirror''s shared memory (playing, paused, other song, mid-write, off, missing), beefweb (exact, moving on, only for its song), counted without it (pause, resume, new song), a player''s own time kept, time formats.'

    # Settings: defaults and older configs.
    $settingsType = [LandingPage.LandingPageSettings]; $json = [Newtonsoft.Json.JsonConvert]
    $oldMusic = $settingsType.GetProperty('Music').GetValue($json::DeserializeObject('{}',$settingsType))
    if (!$oldMusic -or !$oldMusic.UseWindowsMedia -or !$oldMusic.UseWinamp -or $oldMusic.HasLastFm -or $oldMusic.HasSpotifyApp -or $oldMusic.SpotifyRedirectUri -ne 'http://127.0.0.1:8890/callback') { throw 'Music defaults are wrong' }
    # Only the encrypted ListenBrainz token may be saved (empty here).
    $savedMusic = $json::SerializeObject($oldMusic) -replace '"ListenBrainzTokenProtected":(null|"")',''
    if ($savedMusic -match 'SpotifyRedirectUri|HasLastFm|HasListenBrainz|token') { throw "Runtime values or tokens were saved in the settings: $savedMusic" }
    $now = [LandingPage.Settings.NowPlayingWidgetSettings]::new()
    if ($now.Source -ne 'Automatic' -or $now.Prefer -ne 'UniPlaySong' -or !$now.UseTrackArt -or !$now.ShowPrevious) { throw 'Now playing defaults are wrong' }
    $now.Prefer = 'Automatic'; if ($now.Prefer -ne 'UniPlaySong') { throw 'Prefer cannot be Automatic' }
    'PASS: music settings defaults, older configs, nothing secret saved, now playing defaults.'
} finally {
    $Hub::Reset()
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
