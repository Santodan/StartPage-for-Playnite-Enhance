using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using LandingPage.Settings;
using LandingPage.Utils;
using Playnite.SDK;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace LandingPage.Views
{
    // Step 25.10: hosts another extension's theme element (GetGameViewControl) on the dashboard and gives it a game
    // (PluginUserControl.GameContext): the hovered or selected game, or the last played one. A missing extension or
    // element shows a message instead; nothing the extension throws reaches Playnite.
    public sealed class ExtensionElementView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(ExtensionElementSettings),typeof(ExtensionElementView),
            new PropertyMetadata(null,(s,e) => ((ExtensionElementView)s).SettingsChanged()));
        public ExtensionElementSettings Settings { get => (ExtensionElementSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        // Step 25.10 (owner report: a moved widget lost its extension): while a panel is moved its view is briefly out of the
        // dashboard, and the settings binding falls back to this blank placeholder. Once real settings were shown, that
        // placeholder is ignored, so the view keeps what it shows and picks the real settings up again in its new panel.
        private ExtensionElementSettings placeholder; private bool hadRealSettings;
        private void SettingsChanged()
        {
            if (!ReferenceEquals(Settings,placeholder)) hadRealSettings = true;
            else if (hadRealSettings) return;
            Attach();
        }


        // Test hooks: the games (selected, hovered, last played) and how a plugin is found.
        public Func<Game> SelectedGame { get; set; } = () => { var context = LandingPageExtension.Instance; return context?.FeaturedSelectedGame ?? context?.PlayniteApi?.MainView?.SelectedGames?.FirstOrDefault(); };
        public Func<bool,Game> HoveredGame { get; set; } = keepLast => keepLast ? LandingPageExtension.Instance?.FeaturedHoveredGame ?? LandingPageExtension.Instance?.LastFeaturedHoveredGame : LandingPageExtension.Instance?.FeaturedHoveredGame;
        public Func<Game> LastPlayedGame { get; set; } = () => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Where(game => DashboardGameFilter.Matches(game) && game.LastActivity.HasValue).OrderByDescending(game => game.LastActivity).FirstOrDefault();
        public Func<Guid,Plugin> FindPlugin { get; set; } = ExtensionCatalog.Plugin;

        public Control Element { get; private set; }
        public Game Game { get; private set; }
        public string Message => MessageText.Text;
        internal TextBlock MessageText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12), Opacity = .75 };
        internal TextBlock GameName { get; } = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4,2,4,4) };
        private readonly ContentControl host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Focusable = false };
        private readonly DispatcherTimer hoverTimer = new DispatcherTimer();
        private ExtensionElementSettings observed;
        private string builtFor;
        private bool subscribed;

        public ExtensionElementView()
        {
            DashboardGameFilter.Watch(this, UpdateGame);
            MessageText.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            GameName.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            var root = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(GameName,Dock.Top); root.Children.Add(GameName);
            var layers = new Grid(); layers.Children.Add(host); layers.Children.Add(MessageText); root.Children.Add(layers);
            Content = root;
            hoverTimer.Tick += (s,e) => { hoverTimer.Stop(); UpdateGame(); };
            Settings = placeholder = new ExtensionElementSettings();
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties.ExtensionElementSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = Settings, TargetNullValue = Settings });
            Loaded += (s,e) => { Subscribe(true); Attach(); };
            Unloaded += (s,e) => { Subscribe(false); hoverTimer.Stop(); if (observed != null) observed.PropertyChanged -= Changed; observed = null; };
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
            Rebuild();
        }

        private void Changed(object sender,PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ExtensionElementSettings.ExtensionId) || e.PropertyName == nameof(ExtensionElementSettings.ElementName)) Rebuild();
            else if (e.PropertyName == nameof(ExtensionElementSettings.Source) || e.PropertyName == nameof(ExtensionElementSettings.KeepLastHovered)) UpdateGame();
            else ApplyLook();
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

        // Creates the extension's control again (another extension or element was chosen).
        public void Rebuild()
        {
            var options = Settings; if (options == null) return;
            var key = options.ExtensionId + "/" + options.ElementName;
            if (key == builtFor && Element != null) { UpdateGame(); return; }
            builtFor = key; Element = null; host.Content = null;
            var known = ExtensionCatalog.Find(options.ExtensionId);
            var name = known?.Name ?? "The extension";
            if (!options.HasElement) { ShowMessage("Choose an extension and one of its elements in this widget's settings."); return; }
            Plugin plugin = null;
            try { plugin = FindPlugin?.Invoke(options.ExtensionId); } catch (Exception) { }
            if (plugin == null) { ShowMessage(name + " is not installed (or is turned off)."); return; }
            try
            {
                Element = plugin.GetGameViewControl(new GetGameViewControlArgs { Name = options.ElementName, Mode = ApplicationMode.Desktop });
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,$"Extension element {options.ElementName} of {name} failed to load."); Element = null; }
            if (Element == null) { ShowMessage(name + " has no element called " + options.ElementName + " (or it could not be created)."); return; }
            // Step 25.10: images in HTML the element shows (Steam news) are loaded by StartPage.
            HtmlImageLoader.Attach(host);
            host.Content = Element;
            ApplyLook();
            UpdateGame(true);
        }

        public void UpdateGame() => UpdateGame(false);
        private void UpdateGame(bool force)
        {
            var options = Settings; if (options == null) return;
            Game next = null;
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
            if (!force && next?.Id == Game?.Id && ReferenceEquals(next,Game)) return;
            Game = next;
            GameName.Text = next?.Name ?? string.Empty;
            GameName.Visibility = options.ShowGameName && next != null ? Visibility.Visible : Visibility.Collapsed;
            if (Element == null) return;
            var perGame = ExtensionCatalog.Find(options.ExtensionId)?.Elements.FirstOrDefault(item => item.Name == options.ElementName)?.PerGame ?? true;
            if (Element is PluginUserControl control)
            {
                try { control.GameContext = next; }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"An extension element failed to show a game."); }
            }
            if (next == null && perGame) ShowMessage(EffectiveSource == ExtensionGameSource.LastPlayed ? "No game has been played yet." : "Select or hover a game.");
            else HideMessage();
        }

        private void ApplyLook()
        {
            var options = Settings; if (options == null) return;
            host.LayoutTransform = Math.Abs(options.Zoom - 1) < .001 ? Transform.Identity : new ScaleTransform(options.Zoom,options.Zoom);
            var alignment = options.Stretch ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            host.HorizontalContentAlignment = alignment; host.VerticalContentAlignment = options.Stretch ? VerticalAlignment.Stretch : VerticalAlignment.Center;
            GameName.Visibility = options.ShowGameName && Game != null ? Visibility.Visible : Visibility.Collapsed;
            if (!options.ShowMessages) MessageText.Visibility = Visibility.Collapsed;
        }

        private void ShowMessage(string text)
        {
            MessageText.Text = text;
            MessageText.Visibility = Settings?.ShowMessages == false ? Visibility.Collapsed : Visibility.Visible;
            host.Visibility = Element == null ? Visibility.Collapsed : Visibility.Hidden;
        }

        private void HideMessage() { MessageText.Text = string.Empty; MessageText.Visibility = Visibility.Collapsed; host.Visibility = Visibility.Visible; }
    }
}
