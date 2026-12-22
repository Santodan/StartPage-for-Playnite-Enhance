using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10: base of StartPage's widgets built on other extensions' data. Follows the hovered game, the selected game
    // or the last played one (with a hover delay), shows the game's name on top when asked, and a message instead of the
    // content (no game, no data, extension missing). Subclasses build Body and fill it in Render.
    public abstract class ExtensionGameWidgetView<TSettings> : UserControl where TSettings : ExtensionGameWidgetSettings, new()
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(TSettings),typeof(ExtensionGameWidgetView<TSettings>),
            new PropertyMetadata(null,(s,e) => ((ExtensionGameWidgetView<TSettings>)s).SettingsChanged()));
        public TSettings Settings { get => (TSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        // Step 25.10 (owner report: a moved widget lost its extension): while a panel is moved its view is briefly out of the
        // dashboard, and the settings binding falls back to this blank placeholder. Once real settings were shown, that
        // placeholder is ignored, so the view keeps what it shows and picks the real settings up again in its new panel.
        private TSettings placeholder; private bool hadRealSettings;
        private void SettingsChanged()
        {
            if (!ReferenceEquals(Settings,placeholder)) hadRealSettings = true;
            else if (hadRealSettings) return;
            Attach();
        }


        // Test hooks: where the games come from.
        public Func<Game> SelectedGame { get; set; } = () => { var context = LandingPageExtension.Instance; return context?.FeaturedSelectedGame ?? context?.PlayniteApi?.MainView?.SelectedGames?.FirstOrDefault(); };
        public Func<bool,Game> HoveredGame { get; set; } = keepLast => keepLast ? LandingPageExtension.Instance?.FeaturedHoveredGame ?? LandingPageExtension.Instance?.LastFeaturedHoveredGame : LandingPageExtension.Instance?.FeaturedHoveredGame;
        public Func<Game> LastPlayedGame { get; set; } = () => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Where(game => DashboardGameFilter.Matches(game) && game.LastActivity.HasValue).OrderByDescending(game => game.LastActivity).FirstOrDefault();
        public Func<string,string> ResolvePath { get; set; } = path => { try { return string.IsNullOrEmpty(path) ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(path) ?? path; } catch (Exception) { return null; } };

        public Game Game { get; private set; }
        public string Message => MessageText.Visibility == Visibility.Visible ? MessageText.Text : string.Empty;
        public TextBlock MessageText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12), Opacity = .75, Visibility = Visibility.Collapsed };
        public TextBlock GameName { get; } = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4,2,4,6), Visibility = Visibility.Collapsed };
        protected readonly Grid Body = new Grid();
        private readonly DispatcherTimer hoverTimer = new DispatcherTimer();
        private TSettings observed;
        private bool subscribed;

        protected ExtensionGameWidgetView(string settingsPath)
        {
            DashboardGameFilter.Watch(this, UpdateGame);
            // Covers, screenshots, logos, trailers and news pictures keep their colors under the widget color modes.
            Controls.WidgetPalette.SetKeepImageColors(this,true);
            MessageText.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            GameName.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            var root = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(GameName,Dock.Top); root.Children.Add(GameName);
            var layers = new Grid(); layers.Children.Add(Body); layers.Children.Add(MessageText); root.Children.Add(layers);
            Content = root;
            hoverTimer.Tick += (s,e) => { hoverTimer.Stop(); UpdateGame(); };
            Settings = placeholder = new TSettings();
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties." + settingsPath) { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = Settings, TargetNullValue = Settings });
            Loaded += (s,e) => { Subscribe(true); Attach(); };
            Unloaded += (s,e) => { Subscribe(false); hoverTimer.Stop(); if (observed != null) observed.PropertyChanged -= Changed; observed = null; Closed(); };
        }

        private void Subscribe(bool on)
        {
            if (subscribed == on) return;
            subscribed = on;
            GameFollowDefaults.Changed -= DefaultChanged; if (on) GameFollowDefaults.Changed += DefaultChanged;
            var context = LandingPageExtension.Instance; if (context == null) return;
            if (on) { context.FeaturedSelectionChanged += SelectionChanged; context.FeaturedHoverChanged += HoverChanged; }
            else { context.FeaturedSelectionChanged -= SelectionChanged; context.FeaturedHoverChanged -= HoverChanged; }
        }

        private void Attach()
        {
            if (observed != null) observed.PropertyChanged -= Changed;
            observed = IsLoaded ? Settings : null;
            if (observed != null) observed.PropertyChanged += Changed;
            if (observed != null) { ApplyText(); UpdateGame(true); }
        }

        private void Changed(object sender,PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ExtensionGameWidgetSettings.Source) || e.PropertyName == nameof(ExtensionGameWidgetSettings.KeepLastHovered)) { UpdateGame(); return; }
            if (e.PropertyName == nameof(ExtensionGameWidgetSettings.HoverDelayMs)) return;
            ApplyText();
            if (e.PropertyName != nameof(ExtensionGameWidgetSettings.ShowGameName)) Render(Game);
        }

        // Step 25.10: Dashboard default resolves to Extension settings > General > Game widgets.
        public ExtensionGameSource EffectiveSource => Settings?.Source == ExtensionGameSource.DashboardDefault ? GameFollowDefaults.ToExtension(GameFollowDefaults.Current.Mode) : Settings?.Source ?? ExtensionGameSource.HoveredOrSelected;
        private bool EffectiveKeepLast => Settings?.Source == ExtensionGameSource.DashboardDefault ? GameFollowDefaults.Current.KeepLastHovered : Settings?.KeepLastHovered ?? false;
        private int EffectiveDelay => Settings?.Source == ExtensionGameSource.DashboardDefault ? GameFollowDefaults.Current.HoverDelayMs : Settings?.HoverDelayMs ?? 0;
        private void DefaultChanged(object sender,EventArgs e) => Defer(() => { if (Settings?.Source == ExtensionGameSource.DashboardDefault) UpdateGame(); });
        private void SelectionChanged(object sender,EventArgs e) => Defer(() => { var source = EffectiveSource; if (source == ExtensionGameSource.Selected || source == ExtensionGameSource.HoveredOrSelected) UpdateGame(); });
        private void HoverChanged(object sender,EventArgs e) => Defer(() =>
        {
            var options = Settings; var source = EffectiveSource; if (options == null || !(source == ExtensionGameSource.Hovered || source == ExtensionGameSource.HoveredOrSelected)) return;
            hoverTimer.Stop();
            var delay = EffectiveDelay;
            if (delay <= 0) UpdateGame(); else { hoverTimer.Interval = TimeSpan.FromMilliseconds(delay); hoverTimer.Start(); }
        });
        private void Defer(Action action) { if (Dispatcher.CheckAccess()) action(); else Dispatcher.BeginInvoke(action); }

        public void UpdateGame() => UpdateGame(false);
        public void UpdateGame(bool force)
        {
            var options = Settings; if (options == null) return;
            Game next;
            try
            {
                var keepLast = EffectiveKeepLast;
                switch (EffectiveSource)
                {
                    case ExtensionGameSource.Selected: next = SelectedGame?.Invoke(); break;
                    case ExtensionGameSource.Hovered: next = HoveredGame?.Invoke(keepLast); break;
                    case ExtensionGameSource.LastPlayed: next = LastPlayedGame?.Invoke(); break;
                    // Hovered, else selected; keeping the last hovered game makes it stay when the mouse leaves.
                    default: next = HoveredGame?.Invoke(keepLast) ?? SelectedGame?.Invoke(); break;
                }
            }
            catch (Exception) { next = null; }
            if (!DashboardGameFilter.Matches(next)) next = null;
            if (!force && ReferenceEquals(next,Game)) return;
            Game = next;
            ApplyText();
            try { Render(next); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,GetType().Name + " failed to show a game."); ShowMessage("This widget could not show the game."); }
        }

        private void ApplyText()
        {
            var options = Settings; if (options == null) return;
            GameName.Text = Game?.Name ?? string.Empty; GameName.FontSize = options.TextSize + 2;
            GameName.Visibility = options.ShowGameName && Game != null ? Visibility.Visible : Visibility.Collapsed;
            MessageText.FontSize = options.TextSize;
        }

        // Fills Body for the game (null: no game). Call ShowMessage or HideMessage.
        protected abstract void Render(Game game);
        protected virtual void Closed() { }

        protected string NoGameMessage => EffectiveSource == ExtensionGameSource.LastPlayed ? "No game has been played yet." : "Select or hover a game.";

        protected void ShowMessage(string text)
        {
            MessageText.Text = text ?? string.Empty;
            MessageText.Visibility = Settings?.ShowMessages == false || string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
            Body.Visibility = Visibility.Collapsed;
        }

        protected bool InEditMode()
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            return (parent as FrameworkElement)?.DataContext is ViewModels.Layout.GridNodeViewModel model && model.EditModeEnabled;
        }

        protected void HideMessage() { MessageText.Text = string.Empty; MessageText.Visibility = Visibility.Collapsed; Body.Visibility = Visibility.Visible; }
    }
}
