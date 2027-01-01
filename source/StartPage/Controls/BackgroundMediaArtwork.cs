using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Media.Imaging;
using LandingPage.Settings;
using LandingPage.Utils;
namespace LandingPage.Controls
{
    public sealed class BackgroundMediaArtwork : BackgroundArtwork
    {
        public static readonly DependencyProperty MediaUriProperty = DependencyProperty.Register(nameof(MediaUri),typeof(Uri),typeof(BackgroundMediaArtwork),new PropertyMetadata(null,(s,e) => { var view = (BackgroundMediaArtwork)s; view.ResetUserControls(); view.ResetVolumeScale(); if(view.IsLoaded) view.Reload(); }));
        public Uri MediaUri { get => (Uri)GetValue(MediaUriProperty); set => SetValue(MediaUriProperty,value); }
        public static readonly DependencyProperty PlaybackVisibleProperty = DependencyProperty.Register(nameof(PlaybackVisible),typeof(bool),typeof(BackgroundMediaArtwork),new PropertyMetadata(true,(s,e) => ((BackgroundMediaArtwork)s).VisibilityChanged()));
        public bool PlaybackVisible { get => (bool)GetValue(PlaybackVisibleProperty); set => SetValue(PlaybackVisibleProperty,value); }
        public static readonly DependencyProperty MediaErrorProperty = DependencyProperty.Register(nameof(MediaError),typeof(string),typeof(BackgroundMediaArtwork),new PropertyMetadata(null));
        public string MediaError { get => (string)GetValue(MediaErrorProperty); private set => SetValue(MediaErrorProperty,value); }
        // What non-looping media does after its end (intros and transitions): stop on the last frame (default, also for
        // backgrounds and the image widget), or keep repeating its first/last EndRepeatMs. MediaFinished is still raised
        // once, at the first natural end, so "until the media ends" lengths are unchanged.
        public static readonly DependencyProperty EndBehaviorProperty = DependencyProperty.Register(nameof(EndBehavior),typeof(MediaEndBehavior),typeof(BackgroundMediaArtwork),
            new PropertyMetadata(MediaEndBehavior.HoldLastFrame,(s,e) => ((BackgroundMediaArtwork)s).endBehavior = (int)(MediaEndBehavior)e.NewValue));
        public MediaEndBehavior EndBehavior { get => (MediaEndBehavior)GetValue(EndBehaviorProperty); set => SetValue(EndBehaviorProperty,value); }
        public static readonly DependencyProperty EndRepeatMsProperty = DependencyProperty.Register(nameof(EndRepeatMs),typeof(int),typeof(BackgroundMediaArtwork),
            new PropertyMetadata(1000,(s,e) => ((BackgroundMediaArtwork)s).endRepeatMs = Math.Max(1,(int)e.NewValue)));
        public int EndRepeatMs { get => (int)GetValue(EndRepeatMsProperty); set => SetValue(EndRepeatMsProperty,value); }
        private volatile int endBehavior, endRepeatMs = 1000;
        private bool finishedRaised;
        private System.Windows.Threading.DispatcherTimer segmentTimer;
        private TimeSpan segmentStart, segmentEnd;
        // True once the media is repeating its first/last part after its end (tests read it).
        public bool IsRepeatingPart { get; private set; }
        // Current GIF playback position in ms (written by the playback loop; diagnostics and tests).
        public double GifPositionMs { get; private set; }
        // How many times the repeated part has played to its end since the clip ended (previews wait for a few).
        private int repeatCount;
        public int RepeatCount => Volatile.Read(ref repeatCount);
        // Raised once when non-looping media reaches its end, or when playback fails (MediaError is then set).
        public event EventHandler MediaFinished;
        // Raised when the first frame can be drawn (video opened or GIF decoded).
        public event EventHandler MediaReady;
        private void RaiseFinished() => MediaFinished?.Invoke(this,EventArgs.Empty);
        // Step 25.7: raised (bubbling) every time the clip reaches its end, also when it loops (for a boomerang, after the
        // backward pass). The background playlist uses it to move on after a GIF or video has played.
        public static readonly RoutedEvent ClipEndedEvent = EventManager.RegisterRoutedEvent("ClipEnded",RoutingStrategy.Bubble,typeof(RoutedEventHandler),typeof(BackgroundMediaArtwork));
        public event RoutedEventHandler ClipEnded { add => AddHandler(ClipEndedEvent,value); remove => RemoveHandler(ClipEndedEvent,value); }
        private int clipEnds;
        public int ClipEndCount => Volatile.Read(ref clipEnds);
        private void RaiseClipEnded() { Interlocked.Increment(ref clipEnds); RaiseEvent(new RoutedEventArgs(ClipEndedEvent,this)); }
        // Step 25.7: whether a game is running (set by the plugin). Background GIFs/videos can pause, mute or lower their
        // volume meanwhile (BackgroundAppearanceSettings.WhileGameRuns).
        private static bool gameRunning;
        public static bool GameRunning => gameRunning;
        internal static event EventHandler GameRunningChanged;
        public static void SetGameRunning(bool running)
        {
            if(gameRunning == running) return;
            gameRunning = running;
            RaiseGameStateChanged();
        }
        private static void RaiseGameStateChanged()
        {
            var dispatcher = Application.Current?.Dispatcher;
            if(dispatcher == null || dispatcher.CheckAccess()) GameRunningChanged?.Invoke(null,EventArgs.Empty);
            else dispatcher.BeginInvoke(new Action(() => GameRunningChanged?.Invoke(null,EventArgs.Empty)));
        }
        // Step 25.9: StartPage media while a game launches (a splash screen such as Splash Plus is shown). The progress goes
        // from 0 (no change) to 1 while the sound fades; Pause and Mute take effect at 1, LowerVolume blends to its volume.
        private static LaunchMediaAction launchAction = LaunchMediaAction.KeepPlaying;
        private static double launchVolume = .15, launchProgress;
        public static LaunchMediaAction LaunchAction => launchAction;
        public static double LaunchProgress => launchProgress;
        public static bool LaunchPaused => launchAction == LaunchMediaAction.Pause && launchProgress >= 1;
        public static void SetLaunchMedia(LaunchMediaAction action,double lowerVolume,double progress)
        {
            progress = double.IsNaN(progress) ? 0 : Math.Max(0,Math.Min(1,progress));
            if(progress <= 0) action = LaunchMediaAction.KeepPlaying;
            if(launchAction == action && launchProgress == progress && launchVolume == lowerVolume) return;
            launchAction = action; launchVolume = Math.Max(0,Math.Min(1,lowerVolume)); launchProgress = progress;
            RaiseGameStateChanged();
        }
        // The video volume with the launch change applied.
        public static double LaunchAdjustedVolume(double volume)
        {
            switch(launchAction)
            {
                case LaunchMediaAction.Pause: case LaunchMediaAction.Mute: return volume * (1 - launchProgress);
                case LaunchMediaAction.LowerVolume: return volume + (Math.Min(volume,launchVolume) - volume) * launchProgress;
                default: return volume;
            }
        }
        // The launch intro plays its media on a thread of its own; these events come from Playnite's interface thread (an error here
        // stopped the rest of StartPage's startup).
        private void GameStateChanged(object sender,EventArgs e)
        {
            if(Dispatcher.CheckAccess()) UpdatePlayback();
            else if(!Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(new Action(UpdatePlayback));
        }
        // True while a video boomerang plays backwards (stepped seeking; MediaPlayer cannot play in reverse).
        private bool reversing;
        private System.Windows.Threading.DispatcherTimer reverseTimer;
        private DateTime reverseLast;
        private TimeSpan reversePosition;
        public bool IsPlayingBackwards => reversing;
        private volatile bool bounce;
        private CancellationTokenSource cancellation;
        private readonly SemaphoreSlim resume = new SemaphoreSlim(0,1);
        private MediaPlayer player;
        private WriteableBitmap gifFrame;
        private Size natural;
        private Window window;
        private int generation;
        private int decodeLimit = -1;
        private bool loading,ended;
        private volatile bool playing,loop = true;
        private int frameRate = 24;
        private double speed = 1;
        private Task gifTask;
        public BackgroundMediaArtwork()
        {
            // Step 26.2: moved to another place in the window (transition media), WPF sends Unloaded and Loaded only later, after
            // the media was already opened there. It stays open then, instead of being loaded a second time.
            Loaded += (s,e) => {
                WatchWindow(Window.GetWindow(this));
                GameRunningChanged -= GameStateChanged; GameRunningChanged += GameStateChanged;
                PerformancePolicy.Changed -= GameStateChanged; PerformancePolicy.Changed += GameStateChanged;
                if(cancellation != null && (loading || player != null || gifFrame != null)) UpdatePlayback(); else Reload();
            };
            Unloaded += (s,e) => {
                if(PresentationSource.FromVisual(this) != null) return;
                WatchWindow(null);
                GameRunningChanged -= GameStateChanged; PerformancePolicy.Changed -= GameStateChanged;
                CloseMedia(); gifFrame = null;
            };
            IsVisibleChanged += (s,e) => VisibilityChanged();
        }
        private void WatchWindow(Window next)
        {
            if(window != null) { window.Activated -= WindowChanged; window.Deactivated -= WindowChanged; window.StateChanged -= WindowChanged; }
            window = next;
            if(window != null) { window.Activated += WindowChanged; window.Deactivated += WindowChanged; window.StateChanged += WindowChanged; }
        }
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if(e.Property == OpacityProperty && IsLoaded) VisibilityChanged();
        }
        private void VisibilityChanged()
        {
            // Step 25.16 (owner report, slow while the background changes): a still picture has nothing to start or stop, but it was
            // reloaded on every frame of a fade, and each time the whole dashboard was laid out again.
            if(!IsLoaded || !BackgroundMediaFiles.IsAnimated(MediaUri)) return;
            if(!IsVisible || !PlaybackVisible || Opacity<=0) CloseMedia();
            else if(!loading && player == null && cancellation == null && !ended && MediaError == null) Reload();
            else UpdatePlayback();
        }
        private void WindowChanged(object sender,EventArgs e) => UpdatePlayback();
        // Step 25.6: on-screen video controls (trailers). Videos only; GIFs and still images ignore them. Choices made with the
        // controls last until another file is shown.
        private bool userPaused,userStarted; private bool? userMuted; private double? userVolume;
        public bool HasVideoPlayer => player != null && natural.Width>0;
        public bool IsUserPaused => userPaused;
        public bool IsVideoPlaying => player != null && playing;
        public TimeSpan VideoPosition => player?.Position ?? TimeSpan.Zero;
        public TimeSpan VideoDuration => player != null && player.NaturalDuration.HasTimeSpan ? player.NaturalDuration.TimeSpan : TimeSpan.Zero;
        public bool EffectiveMuted => userMuted ?? Appearance?.VideoMuted ?? true;
        public double EffectiveVolume => userVolume ?? Appearance?.VideoVolume ?? .5;
        public void SetUserPaused(bool paused)
        {
            userPaused = paused; userStarted = !paused;
            if(!paused && ended && player != null) { ended = false; reversing = false; reverseTimer?.Stop(); player.Position = TimeSpan.Zero; }
            UpdatePlayback();
        }
        public void SeekVideo(TimeSpan position)
        {
            if(player == null) return;
            var duration = VideoDuration; if(position < TimeSpan.Zero) position = TimeSpan.Zero; if(duration > TimeSpan.Zero && position > duration) position = duration;
            segmentTimer?.Stop(); reverseTimer?.Stop(); reversing = false; player.ScrubbingEnabled = false; IsRepeatingPart = false; ended = false; player.Position = position; UpdatePlayback();
        }
        public void SetUserMuted(bool muted) { userMuted = muted; UpdatePlayback(); }
        public void SetUserVolume(double volume) { userVolume = double.IsNaN(volume) ? .5 : Math.Max(0,Math.Min(1,volume)); if(userVolume > 0) userMuted = false; UpdatePlayback(); }
        public void ResetUserControls() { userPaused = userStarted = false; userMuted = null; userVolume = null; }
        // Step 25.8: sound fade-out (intro exits, the end of transition media). Lowers the video volume to 0 over
        // `milliseconds`; a new file restores the full volume.
        private double volumeScale = 1; private System.Windows.Threading.DispatcherTimer volumeFade;
        public double VolumeScale => volumeScale;
        public void FadeOutSound(int milliseconds)
        {
            volumeFade?.Stop();
            if(milliseconds <= 0) { volumeScale = 0; UpdatePlayback(); return; }
            var start = volumeScale; var watch = Stopwatch.StartNew();
            volumeFade = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render,Dispatcher) { Interval = TimeSpan.FromMilliseconds(30) };
            volumeFade.Tick += (sender,args) =>
            {
                var progress = Math.Min(1,watch.ElapsedMilliseconds / (double)milliseconds);
                volumeScale = start * (1 - progress); UpdatePlayback();
                if(progress >= 1) ((System.Windows.Threading.DispatcherTimer)sender).Stop();
            };
            volumeFade.Start();
        }
        private void ResetVolumeScale() { volumeFade?.Stop(); volumeFade = null; volumeScale = 1; }
        protected override void AppearanceUpdated(string property)
        {
            if(!IsLoaded) return;
            if(property == "RestartMedia" || property == nameof(BackgroundAppearanceSettings.GifMaxDimension) || (property == null && BackgroundMediaFiles.IsGif(MediaUri) && decodeLimit>=0 && Appearance?.GifMaxDimension != decodeLimit)) Reload();
            else UpdatePlayback();
        }
        // Step 26.1: intros and transition media are waited for, so the performance limits do not hold them back (they have their own).
        internal bool IgnoresPerformance { get; set; }
        internal bool HeldByPerformance => !IgnoresPerformance && !PerformancePolicy.MediaAllowed(BackgroundMediaFiles.IsGif(MediaUri),userStarted);
        private bool WantsPlayback()
        {
            var options = Appearance;
            return IsLoaded && IsVisible && PlaybackVisible && Opacity>0 && options?.ImageOpacity>0 && options.PlayMedia && !ended && !userPaused &&
                (window == null || window.WindowState != WindowState.Minimized) && (!options.PauseMediaWhenInactive || window == null || window.IsActive) &&
                !(gameRunning && options.WhileGameRuns == BackgroundWhileGameRuns.Pause) && !LaunchPaused && !HeldByPerformance;
        }
        private void UpdatePlayback()
        {
            if(!BackgroundMediaFiles.IsAnimated(MediaUri)) return;
            var options = Appearance ?? new BackgroundAppearanceSettings();
            loop = options.LoopMedia; bounce = options.Boomerang; Volatile.Write(ref frameRate,IgnoresPerformance || PerformancePolicy.GifFrameLimit <= 0 ? options.GifFrameRate : Math.Min(options.GifFrameRate,PerformancePolicy.GifFrameLimit)); Volatile.Write(ref speed,options.PlaybackSpeed);
            var next = WantsPlayback(); var changed = playing != next; playing = next;
            if(next && resume.CurrentCount == 0) { try { resume.Release(); } catch(SemaphoreFullException) { } }
            if(player != null) {
                var game = gameRunning ? options.WhileGameRuns : BackgroundWhileGameRuns.KeepPlaying;
                player.IsMuted = (userMuted ?? (options.VideoMuted || game == BackgroundWhileGameRuns.Mute)) || (launchAction == LaunchMediaAction.Mute && launchProgress >= 1);
                var volume = userVolume ?? options.VideoVolume; player.Volume = LaunchAdjustedVolume(game == BackgroundWhileGameRuns.LowerVolume ? Math.Min(volume,options.GameVolume) : volume) * volumeScale;
                player.SpeedRatio = options.PlaybackSpeed;
                if(next && !reversing) { if(player.ScrubbingEnabled) player.ScrubbingEnabled = false; player.Play(); } else player.Pause();
                // Step 25.10: UniPlaySong cannot see MediaPlayer sound; tell it while this video is audible.
                UniPlaySongBridge.SetAudible(this,next && !reversing && natural.Width>0 && UniPlaySongBridge.IsAudible(player.IsMuted,player.Volume));
            }
            if(changed) LandingPageExtension.logger?.Debug("Background media "+(next ? "playing" : "paused")+".");
        }
        private void CloseMedia()
        {
            generation++; playing = false; loading = false; UniPlaySongBridge.SetAudible(this,false);
            segmentTimer?.Stop(); reverseTimer?.Stop(); reversing = false; finishedRaised = false; IsRepeatingPart = false; Volatile.Write(ref repeatCount,0);
            cancellation?.Cancel(); cancellation?.Dispose(); cancellation = null;
            if(player != null) { player.MediaOpened -= VideoOpened; player.MediaEnded -= VideoEnded; player.MediaFailed -= VideoFailed; player.Close(); player = null; }
        }
        private void Reload()
        {
            CloseMedia(); gifFrame = null; natural = new Size(); ended = false; MediaError = null; InvalidateVisual();
            var uri = MediaUri; if(!IsLoaded || !IsVisible || !PlaybackVisible || Opacity<=0 || !BackgroundMediaFiles.IsAnimated(uri)) return;
            cancellation = new CancellationTokenSource(); var token = cancellation.Token; var version = generation;
            if(BackgroundMediaFiles.IsGif(uri)) { loading = true; gifTask = LoadGif(uri,version,token); }
            else {
                player = new MediaPlayer(); player.MediaOpened += VideoOpened; player.MediaEnded += VideoEnded; player.MediaFailed += VideoFailed;
                try { player.IsMuted = true; player.Open(uri); UpdatePlayback(); }
                catch(Exception error) { Fail(error,"The video could not be opened. Check the file and installed Windows video codecs."); }
            }
        }
        private async Task LoadGif(Uri uri,int version,CancellationToken token)
        {
            BackgroundGifDecoder decoder = null;
            try {
                var watch = Stopwatch.StartNew(); var limit = Appearance?.GifMaxDimension ?? 1920; decodeLimit = limit;
                decoder = await BackgroundGifDecoder.OpenAsync(uri,limit,token);
                if(!IsLoaded || token.IsCancellationRequested || version != generation) return;
                loading = false; natural = new Size(decoder.NaturalWidth,decoder.NaturalHeight);
                gifFrame = new WriteableBitmap(decoder.Width,decoder.Height,96,96,PixelFormats.Pbgra32,null);
                gifFrame.WritePixels(new Int32Rect(0,0,decoder.Width,decoder.Height),decoder.Pixels,decoder.Width*4,0);
                LandingPageExtension.logger?.Debug("GIF background ready: "+decoder.Width+"x"+decoder.Height+"; frames="+decoder.FrameCount+"; pixelBufferBytes="+decoder.Pixels.Length+"; loadMs="+watch.ElapsedMilliseconds+".");
                InvalidateVisual(); UpdatePlayback(); MediaReady?.Invoke(this,EventArgs.Empty);
                var loaded = decoder;
                await Task.Run(async () => {
                    var clock = Stopwatch.StartNew(); var last = clock.Elapsed.TotalMilliseconds; double position = 0;
                    var loggedAt = 0.0; var rendered = 0; double decodeTotal = 0,decodeMax = 0;
                    var repeating = false; double partStart = 0,partEnd = 0; long passes = 0;
                    while(!token.IsCancellationRequested && loaded.FrameCount>1) {
                        if(!playing) { await resume.WaitAsync(token).ConfigureAwait(false); last = clock.Elapsed.TotalMilliseconds; continue; }
                        var now = clock.Elapsed.TotalMilliseconds; position += (now-last)*Volatile.Read(ref speed); last = now;
                        var behavior = endBehavior; double length = Math.Max(1,loaded.Duration);
                        if(bounce || behavior == (int)MediaEndBehavior.Boomerang) {
                            // Step 25.7: boomerang. Forwards, then backwards over the same frames (GDI+ gives each composited
                            // frame directly, so no frames are cached). A one-shot background boomerang stops on the first frame.
                            var keepGoing = loop || behavior == (int)MediaEndBehavior.Boomerang;
                            var done = !keepGoing && position >= 2*length;
                            var pass = (long)(Math.Min(position,keepGoing ? position : 2*length-1)/length);
                            if(pass > passes) {
                                var before = passes; passes = pass;
                                if(behavior == (int)MediaEndBehavior.Boomerang && !loop) {
                                    if(before == 0) await Dispatcher.InvokeAsync(() => { if(version == generation) { IsRepeatingPart = true; if(!finishedRaised) { finishedRaised = true; RaiseFinished(); } } });
                                    else Interlocked.Add(ref repeatCount,(int)(pass-before));
                                }
                                if(pass % 2 == 0) await Dispatcher.InvokeAsync(() => { if(version == generation) RaiseClipEnded(); });
                            }
                            var time = done ? 0 : position % (2*length); if(time > length) time = 2*length-time;
                            GifPositionMs = time;
                            if(loaded.Render(loaded.FrameAt(Math.Min(length-1,time),false)))
                                await Dispatcher.InvokeAsync(() => {
                                    if(token.IsCancellationRequested || version != generation || gifFrame == null || !playing) return;
                                    gifFrame.WritePixels(new Int32Rect(0,0,loaded.Width,loaded.Height),loaded.Pixels,loaded.Width*4,0); InvalidateVisual();
                                });
                            if(done) { await Dispatcher.InvokeAsync(() => { if(version == generation) { ended = true; UpdatePlayback(); RaiseFinished(); RaiseClipEnded(); } }); break; }
                            await Task.Delay(Math.Max(16,1000/Volatile.Read(ref frameRate)),token).ConfigureAwait(false);
                            continue;
                        }
                        if(loop && (long)(position/length) > passes) { passes = (long)(position/length); await Dispatcher.InvokeAsync(() => { if(version == generation) RaiseClipEnded(); }); }
                        if(repeating && position>=partEnd) { position = partStart + (position-partEnd)%Math.Max(1,partEnd-partStart); Interlocked.Increment(ref repeatCount); }
                        var finished = !loop && !repeating && position>=loaded.Duration;
                        if(finished && behavior != (int)MediaEndBehavior.HoldLastFrame) {
                            // Keep playing the first or last part instead of stopping on the last frame.
                            var part = Math.Min(loaded.Duration,Math.Max(1,endRepeatMs));
                            partStart = behavior == (int)MediaEndBehavior.RepeatStart ? 0 : loaded.Duration-part; partEnd = partStart+part;
                            position = partStart + (position-loaded.Duration)%part; repeating = true; finished = false;
                            await Dispatcher.InvokeAsync(() => { if(version == generation) { IsRepeatingPart = true; if(!finishedRaised) { finishedRaised = true; RaiseFinished(); } } });
                        }
                        GifPositionMs = position;
                        var decodeStart = Stopwatch.GetTimestamp();
                        if(loaded.Render(loaded.FrameAt(position,loop))) {
                            var decodeMs = (Stopwatch.GetTimestamp()-decodeStart)*1000.0/Stopwatch.Frequency;
                            rendered++; decodeTotal += decodeMs; decodeMax = Math.Max(decodeMax,decodeMs);
                            await Dispatcher.InvokeAsync(() => {
                                if(token.IsCancellationRequested || version != generation || gifFrame == null || !playing) return;
                                gifFrame.WritePixels(new Int32Rect(0,0,loaded.Width,loaded.Height),loaded.Pixels,loaded.Width*4,0); InvalidateVisual();
                            });
                        }
                        if(clock.Elapsed.TotalMilliseconds-loggedAt>=5000 && rendered>0) {
                            LandingPageExtension.logger?.Debug("GIF playback: frames="+rendered+"; avgDecodeMs="+(decodeTotal/rendered).ToString("F2")+"; maxDecodeMs="+decodeMax.ToString("F2")+"; fpsLimit="+Volatile.Read(ref frameRate)+"; resolution="+loaded.Width+"x"+loaded.Height+".");
                            loggedAt = clock.Elapsed.TotalMilliseconds; rendered = 0; decodeTotal = decodeMax = 0;
                        }
                        if(finished) { await Dispatcher.InvokeAsync(() => { if(version == generation) { ended = true; UpdatePlayback(); RaiseFinished(); RaiseClipEnded(); } }); break; }
                        await Task.Delay(Math.Max(16,1000/Volatile.Read(ref frameRate)),token).ConfigureAwait(false);
                    }
                },token);
            }
            catch(OperationCanceledException) { }
            catch(Exception error) { if(!token.IsCancellationRequested && version == generation) Fail(error,"The GIF could not be played. Try a smaller GIF or a video background."); }
            finally { decoder?.Dispose(); if(version == generation) loading = false; }
        }
        private void VideoOpened(object sender,EventArgs e)
        {
            if(sender != player) return;
            if(!player.HasVideo || player.NaturalVideoWidth<=0) { Fail(new InvalidOperationException("No video track"),"This file has no supported video track."); return; }
            natural = new Size(player.NaturalVideoWidth,player.NaturalVideoHeight); InvalidateVisual(); UpdatePlayback();
            // A video that does not play draws nothing by itself: show its first picture.
            if(!playing && HeldByPerformance) { player.ScrubbingEnabled = true; player.Position = TimeSpan.Zero; }
            MediaReady?.Invoke(this,EventArgs.Empty);
            LandingPageExtension.logger?.Debug("Video background ready: "+natural+".");
        }
        private void VideoEnded(object sender,EventArgs e)
        {
            if(sender != player) return;
            if((bounce || endBehavior == (int)MediaEndBehavior.Boomerang) && player.NaturalDuration.HasTimeSpan && player.NaturalDuration.TimeSpan > TimeSpan.Zero) { StartReverse(); return; }
            if(Appearance?.LoopMedia == true) { player.Position = TimeSpan.Zero; UpdatePlayback(); RaiseClipEnded(); }
            else if(endBehavior != (int)MediaEndBehavior.HoldLastFrame && player.NaturalDuration.HasTimeSpan && player.NaturalDuration.TimeSpan > TimeSpan.Zero) {
                // Keep playing the first or last part: jump to its start; the first part also needs a stop point.
                if(IsRepeatingPart) Interlocked.Increment(ref repeatCount); // the last part reached the end again
                var duration = player.NaturalDuration.TimeSpan;
                var part = TimeSpan.FromMilliseconds(Math.Min(duration.TotalMilliseconds,Math.Max(1,endRepeatMs)));
                segmentStart = endBehavior == (int)MediaEndBehavior.RepeatStart ? TimeSpan.Zero : duration-part; segmentEnd = segmentStart+part;
                player.Position = segmentStart; IsRepeatingPart = true; UpdatePlayback();
                if(endBehavior == (int)MediaEndBehavior.RepeatStart && segmentEnd < duration) {
                    if(segmentTimer == null) {
                        segmentTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render,Dispatcher) { Interval = TimeSpan.FromMilliseconds(15) };
                        segmentTimer.Tick += (s,a) => { if(player != null && IsRepeatingPart && player.Position >= segmentEnd) { player.Position = segmentStart; Interlocked.Increment(ref repeatCount); } };
                    }
                    segmentTimer.Start();
                }
                if(!finishedRaised) { finishedRaised = true; RaiseFinished(); }
            }
            else { ended = true; UpdatePlayback(); RaiseFinished(); RaiseClipEnded(); }
        }
        // Step 25.7: video boomerang. MediaPlayer cannot play backwards, so the backward pass pauses and steps the position
        // back about 30 times a second with scrubbing on (smooth enough for short clips, choppier for long-GOP videos).
        private void StartReverse()
        {
            if(endBehavior == (int)MediaEndBehavior.Boomerang && Appearance?.LoopMedia != true) {
                if(IsRepeatingPart) Interlocked.Increment(ref repeatCount);
                IsRepeatingPart = true; if(!finishedRaised) { finishedRaised = true; RaiseFinished(); }
            }
            // MediaPlayer can report 0 right after MediaEnded, so the backward pass keeps its own position from the end.
            reversing = true; player.ScrubbingEnabled = true; player.Pause(); reverseLast = DateTime.UtcNow; reversePosition = player.NaturalDuration.TimeSpan;
            player.Position = reversePosition;
            if(reverseTimer == null) {
                reverseTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render,Dispatcher) { Interval = TimeSpan.FromMilliseconds(33) };
                reverseTimer.Tick += (s,a) => ReverseStep();
            }
            reverseTimer.Start();
        }
        private void ReverseStep()
        {
            var now = DateTime.UtcNow; var elapsed = now-reverseLast; reverseLast = now;
            if(player == null || !reversing) { reverseTimer?.Stop(); return; }
            if(!playing) return;
            reversePosition -= TimeSpan.FromTicks((long)(elapsed.Ticks*Math.Max(.25,Volatile.Read(ref speed))));
            if(reversePosition > TimeSpan.Zero) { player.Position = reversePosition; return; }
            reverseTimer.Stop(); reversing = false; player.ScrubbingEnabled = false; player.Position = TimeSpan.Zero;
            if(endBehavior == (int)MediaEndBehavior.Boomerang && Appearance?.LoopMedia != true) { Interlocked.Increment(ref repeatCount); UpdatePlayback(); }
            else if(Appearance?.LoopMedia == true) { UpdatePlayback(); RaiseClipEnded(); }
            else { ended = true; UpdatePlayback(); RaiseFinished(); RaiseClipEnded(); }
        }
        private void VideoFailed(object sender,ExceptionEventArgs e) { if(sender == player) Fail(e.ErrorException,"The video could not be played. Check the file and installed Windows video codecs."); }
        private void Fail(Exception error,string message) { CloseMedia(); MediaError = message; LandingPageExtension.logger?.Warn(error,"Background media playback failed."); InvalidateVisual(); RaiseFinished(); }
        protected override void OnRender(DrawingContext context)
        {
            if(!BackgroundMediaFiles.IsAnimated(MediaUri)) { base.OnRender(context); return; }
            var options = Appearance ?? new BackgroundAppearanceSettings();
            if(natural.Width>0 && natural.Height>0 && options.ImageOpacity>0 && (gifFrame != null || player != null)) {
                var dpi = VisualTreeHelper.GetDpi(this); var frame = Framing ?? options; var size = frame.Fit == BackgroundFit.OriginalSize ? new Size(natural.Width/dpi.DpiScaleX,natural.Height/dpi.DpiScaleY) : natural;
                var bounds = ImageBounds(RenderSize,size,frame); if(bounds.IsEmpty) return;
                context.PushOpacity(options.ImageOpacity);
                context.PushTransform(new ScaleTransform(options.FlipHorizontal ? -1 : 1,options.FlipVertical ? -1 : 1,bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2));
                if(gifFrame != null) context.DrawImage(gifFrame,bounds); else context.DrawVideo(player,bounds);
                context.Pop(); context.Pop();
            }
            if(!string.IsNullOrEmpty(MediaError) && RenderSize.Width>40 && RenderSize.Height>40) {
                var text = new FormattedText(MediaError,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),12,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxTextWidth = Math.Max(20,RenderSize.Width-32),MaxTextHeight = 60 };
                context.DrawText(text,new Point(16,Math.Max(0,RenderSize.Height-76)));
            }
        }
    }
    // Step 26.2: no effect at all without blur. An effect with radius 0 still copies the whole background in every frame of a video.
    public sealed class BackgroundBlur : IValueConverter
    {
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
        {
            if(!(value is double radius) || !(radius>0) || !PerformancePolicy.EffectsAllowed) return null;
            var blur = new System.Windows.Media.Effects.BlurEffect { Radius = radius,KernelType = System.Windows.Media.Effects.KernelType.Gaussian,RenderingBias = System.Windows.Media.Effects.RenderingBias.Quality };
            blur.Freeze(); return blur;
        }
        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture) => throw new NotSupportedException();
    }

    public sealed class BackgroundPlaybackVisibility : IMultiValueConverter
    {
        public object Convert(object[] values,Type targetType,object parameter,CultureInfo culture) => values.Length>1 && values[0] is bool visible && visible && values[1] is double opacity && opacity>0;
        public object[] ConvertBack(object value,Type[] targetTypes,object parameter,CultureInfo culture) => throw new NotSupportedException();
    }

}
