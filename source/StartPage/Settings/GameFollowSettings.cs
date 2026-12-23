using System;

namespace LandingPage.Settings
{
    // Step 25.10 (owner request): the game that game widgets follow by default (Featured game, game detail, achievement
    // and extension widgets set to "Dashboard default"), so it is changed in one place instead of in every widget.
    public enum GameFollowMode { HoveredOrSelected, Selected, Hovered }

    public sealed class GameFollowSettings : ObservableObjectExt
    {
        private GameFollowMode mode = GameFollowMode.HoveredOrSelected;
        public GameFollowMode Mode { get => mode; set => SetValue(ref mode,Enum.IsDefined(typeof(GameFollowMode),value) ? value : GameFollowMode.HoveredOrSelected); }
        // When the mouse leaves the games, keep showing the last hovered game (else fall back to the selected game).
        // Step 25.18 (owner report): on by default, so the mouse can move from a shelf to a widget. The new name (it was
        // KeepLastHovered) leaves the old default behind that every settings file has saved as "off".
        private bool keepHovered = true;
        public bool KeepHovered { get => keepHovered; set => SetValue(ref keepHovered,value); }
        // 150 ms: what game detail widgets used before the dashboard default existed.
        private int hoverDelayMs = 150;
        public int HoverDelayMs { get => hoverDelayMs; set => SetValue(ref hoverDelayMs,Math.Max(0,Math.Min(3000,value))); }
    }

    // Reads the dashboard default (the live settings) and tells widgets when it changes.
    public static class GameFollowDefaults
    {
        public static Func<GameFollowSettings> Source = () => LandingPageExtension.Instance?.Settings?.GameFollow;
        private static GameFollowSettings observed;
        public static event EventHandler Changed;

        public static GameFollowSettings Current
        {
            get
            {
                GameFollowSettings current = null;
                try { current = Source?.Invoke(); } catch (Exception) { }
                current = current ?? fallback;
                if (!ReferenceEquals(current,observed))
                {
                    if (observed != null) observed.PropertyChanged -= Notify;
                    observed = current; observed.PropertyChanged += Notify;
                }
                return current;
            }
        }
        private static readonly GameFollowSettings fallback = new GameFollowSettings();
        private static void Notify(object sender,System.ComponentModel.PropertyChangedEventArgs e) => Raise();
        public static void Raise() { try { Changed?.Invoke(null,EventArgs.Empty); } catch (Exception) { } }

        public static FeaturedGameSource ToFeatured(GameFollowMode mode) => mode == GameFollowMode.Selected ? FeaturedGameSource.SelectedGame : mode == GameFollowMode.Hovered ? FeaturedGameSource.HoveredGame : FeaturedGameSource.HoveredOrSelectedGame;
        public static AchievementGoalSource ToAchievement(GameFollowMode mode) => mode == GameFollowMode.Selected ? AchievementGoalSource.SelectedGame : mode == GameFollowMode.Hovered ? AchievementGoalSource.HoveredGame : AchievementGoalSource.HoveredOrSelectedGame;
        public static ExtensionGameSource ToExtension(GameFollowMode mode) => mode == GameFollowMode.Selected ? ExtensionGameSource.Selected : mode == GameFollowMode.Hovered ? ExtensionGameSource.Hovered : ExtensionGameSource.HoveredOrSelected;
    }
}
