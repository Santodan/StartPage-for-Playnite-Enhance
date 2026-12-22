using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    // Step 25.10: follows the hovered, selected or last played game for a widget that is not one of the extension game
    // widgets (the Image widget's game artwork). Dashboard default resolves through GameFollowDefaults, like the others.
    public sealed class GameFollower
    {
        private readonly FrameworkElement owner;
        private readonly Func<ExtensionGameSource> source;
        private readonly Action<Game> changed;
        private readonly DispatcherTimer hoverTimer = new DispatcherTimer();
        private bool on;

        // Test hooks.
        public Func<Game> SelectedGame { get; set; } = () => { var context = LandingPageExtension.Instance; return context?.FeaturedSelectedGame ?? context?.PlayniteApi?.MainView?.SelectedGames?.FirstOrDefault(); };
        public Func<bool,Game> HoveredGame { get; set; } = keepLast => keepLast ? LandingPageExtension.Instance?.FeaturedHoveredGame ?? LandingPageExtension.Instance?.LastFeaturedHoveredGame : LandingPageExtension.Instance?.FeaturedHoveredGame;
        public Func<Game> LastPlayedGame { get; set; } = () => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Where(game => DashboardGameFilter.Matches(game) && game.LastActivity.HasValue).OrderByDescending(game => game.LastActivity).FirstOrDefault();

        public Game Game { get; private set; }

        public GameFollower(FrameworkElement owner,Func<ExtensionGameSource> source,Action<Game> changed)
        {
            DashboardGameFilter.Watch(owner, () => Update(false));
            this.owner = owner; this.source = source; this.changed = changed;
            hoverTimer.Tick += (s,e) => { hoverTimer.Stop(); Update(false); };
        }

        public ExtensionGameSource Effective
        {
            get { var value = source?.Invoke() ?? ExtensionGameSource.DashboardDefault; return value == ExtensionGameSource.DashboardDefault ? GameFollowDefaults.ToExtension(GameFollowDefaults.Current.Mode) : value; }
        }
        private bool IsDefault => (source?.Invoke() ?? ExtensionGameSource.DashboardDefault) == ExtensionGameSource.DashboardDefault;
        private bool KeepLast => IsDefault ? GameFollowDefaults.Current.KeepLastHovered : true;
        private int Delay => IsDefault ? GameFollowDefaults.Current.HoverDelayMs : 150;

        public void Start()
        {
            if (on) return; on = true;
            GameFollowDefaults.Changed += DefaultChanged;
            var context = LandingPageExtension.Instance;
            if (context != null) { context.FeaturedSelectionChanged += SelectionChanged; context.FeaturedHoverChanged += HoverChanged; }
        }

        public void Stop()
        {
            hoverTimer.Stop();
            if (!on) return; on = false;
            GameFollowDefaults.Changed -= DefaultChanged;
            var context = LandingPageExtension.Instance;
            if (context != null) { context.FeaturedSelectionChanged -= SelectionChanged; context.FeaturedHoverChanged -= HoverChanged; }
        }

        private void DefaultChanged(object sender,EventArgs e) => Defer(() => { if (IsDefault) Update(false); });
        private void SelectionChanged(object sender,EventArgs e) => Defer(() => { var value = Effective; if (value == ExtensionGameSource.Selected || value == ExtensionGameSource.HoveredOrSelected) Update(false); });
        private void HoverChanged(object sender,EventArgs e) => Defer(() =>
        {
            var value = Effective; if (!(value == ExtensionGameSource.Hovered || value == ExtensionGameSource.HoveredOrSelected)) return;
            hoverTimer.Stop();
            if (Delay <= 0) Update(false); else { hoverTimer.Interval = TimeSpan.FromMilliseconds(Delay); hoverTimer.Start(); }
        });
        private void Defer(Action action) { if (owner.Dispatcher.CheckAccess()) action(); else owner.Dispatcher.BeginInvoke(action); }

        // Reads the game again; tells the owner when it changed (always when forced).
        public Game Update(bool force)
        {
            Game next;
            try
            {
                switch (Effective)
                {
                    case ExtensionGameSource.Selected: next = SelectedGame?.Invoke(); break;
                    case ExtensionGameSource.Hovered: next = HoveredGame?.Invoke(KeepLast); break;
                    case ExtensionGameSource.LastPlayed: next = LastPlayedGame?.Invoke(); break;
                    default: next = HoveredGame?.Invoke(KeepLast) ?? SelectedGame?.Invoke(); break;
                }
            }
            catch (Exception) { next = null; }
            if (!DashboardGameFilter.Matches(next)) next = null;
            if (!force && ReferenceEquals(next,Game)) return Game;
            Game = next;
            changed?.Invoke(next);
            return next;
        }
    }
}
