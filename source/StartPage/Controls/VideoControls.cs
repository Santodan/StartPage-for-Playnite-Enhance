using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace LandingPage.Controls
{
    // Step 25.6: video controls over a playing trailer, like the big video sites: they appear when the mouse moves over the
    // video and fade out after a few seconds without movement (they stay while the mouse is on them). Play/pause, restart,
    // a seek bar with the time, mute and volume.
    public sealed class VideoControls : Border
    {
        private static Style buttonStyle;
        private readonly DispatcherTimer hideTimer = new DispatcherTimer();
        private readonly DispatcherTimer tickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private readonly Button playButton, restartButton, muteButton;
        private readonly TextBlock playGlyph, muteGlyph;
        private readonly Slider seekBar, volumeBar;
        private readonly TextBlock timeText;
        private readonly StackPanel volumePanel;
        private BackgroundMediaArtwork target;
        private FrameworkElement host;
        private bool updating, shown;
        public double HideSeconds { get; set; } = 2.5;
        public bool ShowVolume { get => volumePanel.Visibility == Visibility.Visible; set => volumePanel.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        // Off (for example in Edit Mode): the controls stay hidden.
        public bool IsActive { get; set; } = true;
        public bool IsShown => shown;
        internal Slider SeekBar => seekBar;
        internal Button PlayButton => playButton;
        internal Button MuteButton => muteButton;
        internal Slider VolumeBar => volumeBar;
        internal TextBlock TimeText => timeText;

        public VideoControls()
        {
            Opacity = 0; IsHitTestVisible = false; Visibility = Visibility.Collapsed; VerticalAlignment = VerticalAlignment.Bottom; Padding = new Thickness(10,18,10,6);
            Background = new LinearGradientBrush(Color.FromArgb(0,0,0,0),Color.FromArgb(190,0,0,0),90);
            System.Windows.Documents.TextElement.SetForeground(this,Brushes.White);
            playButton = Glyph("","Play / pause",out playGlyph); playButton.Click += (s,e) => TogglePlay();
            restartButton = Glyph("","Restart",out _); restartButton.Click += (s,e) => { target?.SeekVideo(TimeSpan.Zero); if(target?.IsUserPaused == true) target.SetUserPaused(false); Refresh(); };
            muteButton = Glyph("","Mute / unmute",out muteGlyph); muteButton.Click += (s,e) => { if(target == null) return; target.SetUserMuted(!target.EffectiveMuted); Refresh(); };
            seekBar = new Slider { Minimum = 0, Maximum = 1, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true, Focusable = false, Margin = new Thickness(8,0,8,0) };
            seekBar.ValueChanged += (s,e) => { if(!updating && target != null) target.SeekVideo(TimeSpan.FromSeconds(seekBar.Value)); };
            timeText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,8,0), FontSize = 12, Foreground = Brushes.White };
            volumeBar = new Slider { Minimum = 0, Maximum = 1, Width = 70, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true, Focusable = false };
            volumeBar.ValueChanged += (s,e) => { if(!updating && target != null) { target.SetUserVolume(volumeBar.Value); Refresh(); } };
            volumePanel = new StackPanel { Orientation = Orientation.Horizontal }; volumePanel.Children.Add(muteButton); volumePanel.Children.Add(volumeBar);
            var row = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(playButton,Dock.Left); DockPanel.SetDock(restartButton,Dock.Left); DockPanel.SetDock(volumePanel,Dock.Right); DockPanel.SetDock(timeText,Dock.Right);
            row.Children.Add(playButton); row.Children.Add(restartButton); row.Children.Add(volumePanel); row.Children.Add(timeText); row.Children.Add(seekBar);
            Child = row;
            hideTimer.Tick += (s,e) => { hideTimer.Stop(); if(!IsMouseOver || host == null || !host.IsMouseOver) Hide(); else Schedule(); };
            tickTimer.Tick += (s,e) => Refresh();
            MouseEnter += (s,e) => hideTimer.Stop();
            MouseLeave += (s,e) => Schedule();
            Unloaded += (s,e) => { hideTimer.Stop(); tickTimer.Stop(); };
        }

        // The element whose mouse movement shows the controls, and the player they control.
        public void Attach(FrameworkElement hoverHost,BackgroundMediaArtwork player)
        {
            if(host != null) { host.MouseMove -= HostMouseMove; host.MouseLeave -= HostMouseLeave; }
            host = hoverHost; target = player;
            if(host != null) { host.MouseMove += HostMouseMove; host.MouseLeave += HostMouseLeave; }
        }
        public BackgroundMediaArtwork Target => target;

        private void HostMouseMove(object sender,MouseEventArgs e) => Show();
        private void HostMouseLeave(object sender,MouseEventArgs e) { hideTimer.Stop(); hideTimer.Interval = TimeSpan.FromMilliseconds(600); hideTimer.Start(); }
        private void Schedule() { hideTimer.Stop(); hideTimer.Interval = TimeSpan.FromSeconds(Math.Max(.5,HideSeconds)); hideTimer.Start(); }

        // Shows the controls (when a video is open) and restarts the hide countdown.
        public void Show()
        {
            if(!IsActive || target == null || !target.HasVideoPlayer || target.Visibility != Visibility.Visible) { Hide(); return; }
            Refresh(); Schedule(); tickTimer.Start();
            if(shown) return;
            shown = true; Visibility = Visibility.Visible; IsHitTestVisible = true;
            Fade(1);
        }
        public void Hide()
        {
            hideTimer.Stop(); tickTimer.Stop();
            if(!shown) return;
            shown = false; IsHitTestVisible = false;
            Fade(0);
        }
        private void Fade(double to)
        {
            if(!SystemParameters.ClientAreaAnimation) { BeginAnimation(OpacityProperty,null); Opacity = to; if(to == 0) Visibility = Visibility.Collapsed; return; }
            var animation = new DoubleAnimation(to,TimeSpan.FromMilliseconds(to > 0 ? 150 : 300));
            if(to == 0) animation.Completed += (s,e) => { if(!shown) Visibility = Visibility.Collapsed; };
            BeginAnimation(OpacityProperty,animation);
        }

        public void TogglePlay() { if(target == null) return; target.SetUserPaused(!target.IsUserPaused && target.IsVideoPlaying); Refresh(); }

        internal void Refresh()
        {
            if(target == null) return;
            updating = true;
            try
            {
                var duration = target.VideoDuration; var position = target.VideoPosition;
                seekBar.Maximum = Math.Max(1,duration.TotalSeconds); if(!seekBar.IsMouseCaptureWithin) seekBar.Value = Math.Min(seekBar.Maximum,position.TotalSeconds);
                timeText.Text = Format(position) + " / " + Format(duration);
                playGlyph.Text = target.IsVideoPlaying ? "" : "";
                muteGlyph.Text = target.EffectiveMuted || target.EffectiveVolume <= 0 ? "" : "";
                if(!volumeBar.IsMouseCaptureWithin) volumeBar.Value = target.EffectiveMuted ? 0 : target.EffectiveVolume;
            }
            finally { updating = false; }
        }
        internal static string Format(TimeSpan time) => time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");

        private static Button Glyph(string glyph,string tip,out TextBlock text)
        {
            text = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe UI Symbol"), FontSize = 16, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            return new Button { Content = text, ToolTip = tip, Style = ButtonStyle, Width = 32, Height = 28, Focusable = false };
        }
        private static Style ButtonStyle => buttonStyle ?? (buttonStyle = (Style)XamlReader.Parse(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "<Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>" +
            "<Border x:Name='Back' Background='#00FFFFFF' CornerRadius='4'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" +
            "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Back' Property='Background' Value='#33FFFFFF'/></Trigger>" +
            "<Trigger Property='IsPressed' Value='True'><Setter TargetName='Back' Property='Background' Value='#55FFFFFF'/></Trigger></ControlTemplate.Triggers>" +
            "</ControlTemplate></Setter.Value></Setter></Style>"));
    }
}
