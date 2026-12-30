using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Views
{
    // Step 25.10: what plays now: UniPlaySong, a player in Windows' media controls (foobar2000, MusicBee, Spotify app,
    // browsers...), Winamp, Spotify online or Last.fm, with artist, album, cover art, progress and previous/play/next, in
    // StartPage's look. Reads twice a second while on screen (online sources at their own pace, see MusicHub).
    public sealed class NowPlayingWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(NowPlayingWidgetSettings),typeof(NowPlayingWidgetView),
            new PropertyMetadata(null,(s,e) => ((NowPlayingWidgetView)s).SettingsChanged()));
        public NowPlayingWidgetSettings Settings { get => (NowPlayingWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        // Step 25.10 (owner report: a moved widget lost its extension): while a panel is moved its view is briefly out of the
        // dashboard, and the settings binding falls back to this blank placeholder. Once real settings were shown, that
        // placeholder is ignored, so the view keeps what it shows and picks the real settings up again in its new panel.
        private NowPlayingWidgetSettings placeholder; private bool hadRealSettings;
        private void SettingsChanged()
        {
            if (!ReferenceEquals(Settings,placeholder)) hadRealSettings = true;
            else if (hadRealSettings) return;
            Attach();
        }


        // Test hooks (MusicHub by default).
        public Func<NowPlayingState> StateSource { get; set; }
        public Func<string,bool> Command { get; set; }
        public Func<string,string> ResolvePath { get; set; } = path => { try { return string.IsNullOrEmpty(path) ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(path) ?? path; } catch (Exception) { return null; } };
        public NowPlayingState State { get; private set; } = new NowPlayingState();
        public string LastCommandError { get; private set; }

        public TextBlock TitleText { get; } = new TextBlock { FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        public TextBlock ArtistText { get; } = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
        public TextBlock AlbumText { get; } = new TextBlock { Opacity = .85, TextTrimming = TextTrimming.CharacterEllipsis };
        public TextBlock GameText { get; } = new TextBlock { Opacity = .75, TextTrimming = TextTrimming.CharacterEllipsis };
        public TextBlock SourceText { get; } = new TextBlock { Opacity = .6, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
        public TextBlock TimeText { get; } = new TextBlock { Opacity = .7, FontSize = 11 };
        public TextBlock SilentText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .75, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center };
        // Owner report (blurry buttons): drawn icons instead of font symbols, sharp at any size (Button size).
        public Button PreviousButton { get; } = new Button { Padding = new Thickness(10,4,10,4), Margin = new Thickness(0,0,6,0), ToolTip = "Previous" };
        public Button PlayButton { get; } = new Button { Padding = new Thickness(10,4,10,4), Margin = new Thickness(0,0,6,0) };
        public Button NextButton { get; } = new Button { Padding = new Thickness(10,4,10,4), ToolTip = "Next" };
        private static readonly Geometry PreviousIcon = Geometry.Parse("M0,0 L2,0 2,10 0,10Z M10,0 L10,10 2.5,5Z");
        private static readonly Geometry PlayIcon = Geometry.Parse("M1,0 L10,5 1,10Z");
        private static readonly Geometry PauseIcon = Geometry.Parse("M1,0 L4,0 4,10 1,10Z M6,0 L9,0 9,10 6,10Z");
        private static readonly Geometry NextIcon = Geometry.Parse("M0,0 L7.5,5 0,10Z M8,0 L10,0 10,10 8,10Z");
        // Owner request: the progress has the shared progress look (bar, ring, gauge, segments... with their colors and effects).
        public ContentControl Progress { get; } = new ContentControl { IsTabStop = false, Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        private string progressSong;
        // Owner request: long text cut, wrapped or scrolling (each line sits in a MarqueeHost).
        private readonly Controls.MarqueeHost titleHost = new Controls.MarqueeHost(), artistHost = new Controls.MarqueeHost(), albumHost = new Controls.MarqueeHost(), gameHost = new Controls.MarqueeHost(), sourceHost = new Controls.MarqueeHost();
        public Image Cover { get; } = new Image { Stretch = Stretch.UniformToFill };
        public string CoverFor { get; private set; }
        private readonly Border coverFrame = new Border { CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0,0,10,0) };
        private readonly StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,6,0,0) };
        // The bar and the times: the times under the bar, or on its line.
        private readonly DockPanel barRow = new DockPanel { LastChildFill = true };
        private readonly StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        private readonly DockPanel content = new DockPanel { LastChildFill = true };
        private readonly DispatcherTimer poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        private NowPlayingWidgetSettings observed;
        private bool hubSubscribed;

        public NowPlayingWidgetView()
        {
            Controls.WidgetPalette.SetKeepImageColors(this,true); // the track's cover is a picture, not an icon
            foreach (var text in new[] { TitleText, ArtistText, AlbumText, GameText, SourceText, TimeText, SilentText }) text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            coverFrame.Child = Cover;
            PreviousButton.Content = Icon(PreviousIcon); PlayButton.Content = Icon(PlayIcon); NextButton.Content = Icon(NextIcon);
            buttons.Children.Add(PreviousButton); buttons.Children.Add(PlayButton); buttons.Children.Add(NextButton);
            barRow.Children.Add(Progress);
            titleHost.Child = TitleText; artistHost.Child = ArtistText; albumHost.Child = AlbumText; gameHost.Child = GameText; sourceHost.Child = SourceText;
            foreach (var element in new FrameworkElement[] { titleHost, artistHost, albumHost, gameHost, sourceHost, barRow, TimeText, buttons }) info.Children.Add(element);
            content.Children.Add(coverFrame); content.Children.Add(info);
            var root = new Grid { Margin = new Thickness(6), UseLayoutRounding = true, SnapsToDevicePixels = true }; root.Children.Add(content); root.Children.Add(SilentText);
            Content = root;
            PreviousButton.Click += (s,e) => Run("previous");
            PlayButton.Click += (s,e) => Run("toggle");
            NextButton.Click += (s,e) => Run("next");
            var gate = new RefreshGate(); poll.Tick += (s,e) => { if (Window.GetWindow(this)?.WindowState != WindowState.Minimized && gate.Due()) Refresh(true); };
            Settings = placeholder = new NowPlayingWidgetSettings();
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties.NowPlayingSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = Settings, TargetNullValue = Settings });
            Utils.PageLife.Watch(this, () => { Attach(); Hub(true); poll.Start(); },
                () => { poll.Stop(); Hub(false); if (observed != null) observed.PropertyChanged -= Changed; observed = null; });
            IsVisibleChanged += (s,e) => { if (IsVisible && IsLoaded) poll.Start(); else poll.Stop(); };
        }

        private void Hub(bool on)
        {
            if (on == hubSubscribed) return; hubSubscribed = on;
            if (on) MusicHub.Updated += HubUpdated; else MusicHub.Updated -= HubUpdated;
        }
        private void HubUpdated(object sender,EventArgs e) => Dispatcher.BeginInvoke(new Action(() => { if (IsLoaded) Refresh(); }));

        private void Attach()
        {
            if (observed != null) observed.PropertyChanged -= Changed;
            observed = IsLoaded ? Settings : null;
            if (observed != null) observed.PropertyChanged += Changed;
            CoverFor = null; Refresh();
        }

        private void Changed(object sender,PropertyChangedEventArgs e) { CoverFor = null; Refresh(); }

        // The command runs in the background; the widget reads the player again on the UI thread shortly after.
        private void Run(string command)
        {
            try
            {
                if (Command != null) { Command(command); Refresh(); return; }
                MusicHub.CommandAsync(State,command).ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
                {
                    LastCommandError = task.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? task.Result : task.Exception?.GetBaseException().Message;
                    if (!string.IsNullOrEmpty(LastCommandError)) SourceText.Text = LastCommandError;
                    GameLaunchCoordinator.AfterDelay(250,() => { if (IsLoaded) Refresh(); });
                })));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Music button failed."); }
        }

        private string drawn;
        // Everything the widget shows of the player. The poll (twice a second) draws only when it changed.
        private static string Signature(NowPlayingState state) => string.Join("|",state.HasSong,state.Title,state.Artist,state.Album,state.Game?.Id,state.SourceName,state.Kind,state.Available,state.Status,state.IsActive,state.IsPaused,state.IsRecent,
            (int?)state.Position?.TotalSeconds,state.Duration,state.TimeFrom,state.CanTogglePlay,state.CanNext,state.CanPrevious,state.ArtPath,state.ArtBytes?.Length);

        public void Refresh() => Refresh(false);
        private void Refresh(bool onlyChanges)
        {
            var options = Settings; if (options == null) return;
            try { State = (StateSource != null ? StateSource() : MusicHub.Current(options.Source,options.Prefer,options.WindowsApp)) ?? new NowPlayingState(); }
            catch (Exception) { State = new NowPlayingState(); }
            var state = State;
            var signature = Signature(state); if (onlyChanges && signature == drawn) return; drawn = signature;
            var silent = !state.HasSong;
            SilentText.Text = silent ? SilentMessage(state,options) : string.Empty;
            SilentText.FontSize = options.TextSize;
            SilentText.Visibility = silent && !options.HideWhenSilent && !string.IsNullOrEmpty(SilentText.Text) ? Visibility.Visible : Visibility.Collapsed;
            content.Visibility = silent ? Visibility.Collapsed : Visibility.Visible;
            if (silent) return;
            TitleText.Text = state.Title;
            // Owner request (order of the lines): artist and album are separate lines now, so each can be moved.
            var artist = options.ShowArtist ? state.Artist : null;
            ArtistText.Text = artist ?? string.Empty; ArtistText.Visibility = string.IsNullOrWhiteSpace(artist) ? Visibility.Collapsed : Visibility.Visible;
            var album = options.ShowAlbum ? state.Album : null;
            AlbumText.Text = album ?? string.Empty; AlbumText.Visibility = string.IsNullOrWhiteSpace(album) ? Visibility.Collapsed : Visibility.Visible;
            GameText.Text = state.Game?.Name ?? string.Empty;
            GameText.Visibility = options.ShowGame && state.Game != null ? Visibility.Visible : Visibility.Collapsed;
            SourceText.Text = (state.SourceName ?? string.Empty) + (state.IsRecent ? " · last played" : state.IsPaused ? " · paused" : string.Empty);
            SourceText.Visibility = options.ShowSourceName && !string.IsNullOrEmpty(state.SourceName) ? Visibility.Visible : Visibility.Collapsed;
            var duration = state.Duration ?? TimeSpan.Zero; var position = state.Position ?? TimeSpan.Zero;
            TimeText.Text = TimeLine(position,duration,state.Position.HasValue,options.TimeFormat);
            Progress.Margin = options.TimesBesideBar ? new Thickness(0,6,0,6) : new Thickness(0,6,0,2);
            Progress.Visibility = options.ShowProgress && duration > TimeSpan.Zero ? Visibility.Visible : Visibility.Collapsed;
            var look = options.ProgressLook;
            // A look that shows its own text shows the times; the separate time line then stays hidden.
            var lookHasText = look.AchievementStyle != Models.ShelfAchievementStyle.BarOnly && !look.AchievementHideText;
            if (Progress.Visibility == Visibility.Visible) DrawProgress(state,look,position,duration,TimeText.Text,options);
            else { Progress.Content = null; progressSong = null; }
            TimeText.Visibility = options.ShowTimes && !string.IsNullOrEmpty(TimeText.Text) && !(lookHasText && Progress.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
            TimeText.ToolTip = state.TimeFrom == "counted" ? "Counted since the song began (the player does not report its time)" : state.TimeFrom == "beefweb" ? "From foobar2000 (beefweb)" : state.TimeFrom == "remote-mirror" ? "From foobar2000 (Remote Mirror)" : null;
            ApplyText(options); ApplyOverflow(options);
            PlaceTimes(options.TimesBesideBar && Progress.Visibility == Visibility.Visible);
            ApplyOrder(options);
            ((System.Windows.Shapes.Path)PlayButton.Content).Data = state.IsActive ? PauseIcon : PlayIcon; PlayButton.ToolTip = state.IsActive ? "Pause" : "Play";
            foreach (var button in new[] { PreviousButton, PlayButton, NextButton }) { var icon = (System.Windows.Shapes.Path)button.Content; icon.Width = icon.Height = options.ButtonSize; }
            PlayButton.Visibility = state.CanTogglePlay ? Visibility.Visible : Visibility.Collapsed;
            NextButton.Visibility = state.CanNext ? Visibility.Visible : Visibility.Collapsed;
            PreviousButton.Visibility = options.ShowPrevious && state.CanPrevious ? Visibility.Visible : Visibility.Collapsed;
            buttons.Visibility = options.ShowButtons && (state.CanTogglePlay || state.CanNext || state.CanPrevious) ? Visibility.Visible : Visibility.Collapsed;
            var card = options.Layout == NowPlayingLayout.Card;
            DockPanel.SetDock(coverFrame,card ? Dock.Top : Dock.Left);
            coverFrame.Width = coverFrame.Height = options.CoverSize; coverFrame.Margin = card ? new Thickness(0,0,0,8) : new Thickness(0,0,10,0);
            coverFrame.HorizontalAlignment = card ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            var center = card && options.CenterCardText;
            foreach (var text in new[] { TitleText, ArtistText, AlbumText, GameText, SourceText, TimeText }) { text.TextAlignment = center ? TextAlignment.Center : TextAlignment.Left; }
            foreach (var host in new[] { titleHost, artistHost, albumHost, gameHost, sourceHost }) host.HorizontalAlignment = center && options.TextOverflow == WidgetTextOverflow.Scroll ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            TextOptions.SetTextFormattingMode(this,options.TextFormatting); TextOptions.SetTextRenderingMode(this,options.TextRendering);
            buttons.HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            UpdateCover(state,options);
            coverFrame.Visibility = options.ShowCover && Cover.Source != null ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string SilentMessage(NowPlayingState state,NowPlayingWidgetSettings options)
        {
            if (!string.IsNullOrEmpty(state.Status) && state.Kind != MusicSourceKind.WindowsMedia) return state.Status;
            if (!state.Available && options.Source == MusicSourceKind.UniPlaySong) return "UniPlaySong is not installed (or is turned off).";
            if (!state.Available && options.Source == MusicSourceKind.Winamp) return "Winamp is not running.";
            return options.SilentText;
        }

        // Track art (bytes or a file/web address) first; the game's cover for UniPlaySong songs, or when asked.
        private void UpdateCover(NowPlayingState state,NowPlayingWidgetSettings options)
        {
            string key; Func<ImageSource> load;
            if (options.UseTrackArt && state.ArtBytes != null && state.ArtBytes.Length > 0) { key = "bytes:" + state.Title + "|" + state.Artist + "|" + state.ArtBytes.Length; var bytes = state.ArtBytes; load = () => FromBytes(bytes); }
            else if (options.UseTrackArt && !string.IsNullOrEmpty(state.ArtPath)) { key = "path:" + state.ArtPath; var path = state.ArtPath; load = () => FromPath(path); }
            else { var path = options.ShowCover ? ResolvePath?.Invoke(state.Game?.CoverImage) : null; key = "game:" + path; load = () => TrailerWidgetView.Load(path,600); }
            if (key == CoverFor) return;
            CoverFor = key;
            try { Cover.Source = load(); } catch (Exception) { Cover.Source = null; }
        }

        internal static ImageSource FromBytes(byte[] bytes)
        {
            try { var image = new BitmapImage(); image.BeginInit(); image.StreamSource = new MemoryStream(bytes); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 600; image.EndInit(); image.Freeze(); return image; }
            catch (Exception) { return null; }
        }

        internal static ImageSource FromPath(string path)
        {
            try
            {
                if (!Uri.TryCreate(path,UriKind.Absolute,out var uri)) return null;
                if (uri.IsFile && !File.Exists(uri.LocalPath)) return null;
                var image = new BitmapImage(); image.BeginInit(); image.UriSource = uri; image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 600; image.EndInit();
                if (image.CanFreeze) image.Freeze();
                return image;
            }
            catch (Exception) { return null; }
        }

        private static string Clock(TimeSpan time) => time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");

        // Owner request: current/total and other formats. Without a length (a counted time) only the current time shows.
        public static string TimeLine(TimeSpan position,TimeSpan duration,bool hasPosition,NowPlayingTimeFormat format)
        {
            if (duration <= TimeSpan.Zero) return hasPosition ? Clock(position) : string.Empty;
            if (position > duration) position = duration;
            var left = "\u2212" + Clock(duration - position);
            switch (format)
            {
                case NowPlayingTimeFormat.Current: return Clock(position);
                case NowPlayingTimeFormat.Remaining: return left;
                case NowPlayingTimeFormat.CurrentTotalAndRemaining: return Clock(position) + " / " + Clock(duration) + "  (" + left + ")";
                default: return Clock(position) + " / " + Clock(duration);
            }
        }

        // Each line's style (sizes follow Text size unless a line has its own).
        private void ApplyText(NowPlayingWidgetSettings options)
        {
            options.TitleStyle.ApplyTo(TitleText,options.TextSize + 2,FontWeights.SemiBold);
            options.ArtistStyle.ApplyTo(ArtistText,options.TextSize,FontWeights.Normal);
            options.ArtistStyle.ApplyTo(AlbumText,options.TextSize,FontWeights.Normal);
            options.GameStyle.ApplyTo(GameText,options.TextSize,FontWeights.Normal);
            options.SourceStyle.ApplyTo(SourceText,Math.Max(8,options.TextSize - 3),FontWeights.Normal);
            options.TimeStyle.ApplyTo(TimeText,Math.Max(8,options.TextSize - 3),FontWeights.Normal);
        }

        // The times sit on the progress line (beside) or are a line of their own (placed by the line order).
        private void PlaceTimes(bool beside)
        {
            if (beside == (TimeText.Parent == barRow)) return;
            ((Panel)TimeText.Parent)?.Children.Remove(TimeText);
            barRow.Children.Remove(Progress);
            if (beside) { DockPanel.SetDock(TimeText,Dock.Right); TimeText.Margin = new Thickness(8,0,0,0); TimeText.VerticalAlignment = VerticalAlignment.Center; barRow.Children.Add(TimeText); barRow.Children.Add(Progress); }
            else { TimeText.Margin = new Thickness(0); barRow.Children.Add(Progress); }
            placedOrder = null;
        }

        // Owner request: the lines in the chosen order.
        private string placedOrder;
        public System.Collections.Generic.List<string> ShownOrder { get; private set; } = new System.Collections.Generic.List<string>();
        private void ApplyOrder(NowPlayingWidgetSettings options)
        {
            var beside = TimeText.Parent == barRow;
            var signature = options.LineOrder + "|" + beside;
            if (signature == placedOrder) return;
            placedOrder = signature;
            var parts = new System.Collections.Generic.Dictionary<string,FrameworkElement>
            {
                ["Title"] = titleHost, ["Artist"] = artistHost, ["Album"] = albumHost, ["Game"] = gameHost, ["Player"] = sourceHost,
                ["Progress"] = barRow, ["Times"] = TimeText, ["Buttons"] = buttons,
            };
            foreach (var part in parts.Values) if (part.Parent == info) info.Children.Remove(part);
            ShownOrder = new System.Collections.Generic.List<string>();
            foreach (var key in NowPlayingWidgetSettings.NormalizeOrder(options.LineOrder))
            {
                if (key == "Times" && beside) continue;
                var part = parts[key]; if (part.Parent != null) continue;
                info.Children.Add(part); ShownOrder.Add(key);
            }
        }

        // The shared progress graphic for the song. Its animation plays when a song starts, not on every tick.
        private void DrawProgress(NowPlayingState state,Models.ProgressLook look,TimeSpan position,TimeSpan duration,string time,NowPlayingWidgetSettings options)
        {
            var song = state.SourceName + "|" + state.Title + "|" + state.Artist;
            var drawn = look;
            if (song == progressSong && look.AchievementAnimation != Models.ShelfAchievementAnimation.None) { drawn = look.Clone(); drawn.AchievementAnimation = Models.ShelfAchievementAnimation.None; drawn.AchievementRingAnimation = Models.ShelfAchievementAnimation.None; }
            progressSong = song;
            Progress.Content = Controls.ProgressGraphic.BuildPanel(new Controls.ProgressGraphic.Request
            {
                Look = drawn, Value = Math.Min(position.TotalSeconds,duration.TotalSeconds), Total = duration.TotalSeconds, Text = time, Tooltip = time, Resources = this, IconSize = 14,
                MakeLabel = text => { var block = new TextBlock { Text = text, TextWrapping = TextWrapping.NoWrap }; options.TimeStyle.ApplyTo(block,Math.Max(8,options.TextSize - 3),FontWeights.Normal); return block; },
            });
        }

        private static System.Windows.Shapes.Path Icon(Geometry data)
        {
            var path = new System.Windows.Shapes.Path { Data = data, Stretch = Stretch.Uniform, Width = 14, Height = 14, SnapsToDevicePixels = true };
            path.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"TextBrush");
            return path;
        }

        // Owner request: long lines cut with "...", wrapped, or scrolling sideways.
        private void ApplyOverflow(NowPlayingWidgetSettings options)
        {
            var mode = options.TextOverflow;
            foreach (var pair in new[] { Tuple.Create(titleHost,TitleText), Tuple.Create(artistHost,ArtistText), Tuple.Create(albumHost,AlbumText), Tuple.Create(gameHost,GameText), Tuple.Create(sourceHost,SourceText) })
            {
                pair.Item1.Scroll = mode == WidgetTextOverflow.Scroll; pair.Item1.Speed = options.ScrollSpeed;
                pair.Item2.TextWrapping = mode == WidgetTextOverflow.Wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
                pair.Item2.TextTrimming = mode == WidgetTextOverflow.Trim ? TextTrimming.CharacterEllipsis : TextTrimming.None;
            }
        }
    }

    internal static class NowPlayingText
    {
        public static System.Collections.Generic.IEnumerable<string> Where2(this string[] values) { foreach (var value in values) if (!string.IsNullOrWhiteSpace(value)) yield return value; }
    }
}
