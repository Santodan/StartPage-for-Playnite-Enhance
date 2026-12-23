using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.ViewModels;

namespace LandingPage.Views
{
    // Step 25.16: the welcome guide shown on the first start and from the dashboard menu.
    public partial class WelcomeGuideView : UserControl
    {
        private StartPageViewModel dashboard;
        public event EventHandler CloseRequested;
        internal WelcomeGuideViewModel Guide => DataContext as WelcomeGuideViewModel;

        public WelcomeGuideView() => InitializeComponent();

        internal void Begin(StartPageViewModel model, bool reset)
        {
            dashboard = model;
            var guide = new WelcomeGuideViewModel(model);
            guide.PropertyChanged += Guide_PropertyChanged;
            guide.PreviewRequested += question => PlayPreview(guide, question);
            if (reset) guide.ShowReset(); else guide.ShowWelcome();
            DataContext = guide;
            var folder = System.IO.Path.GetDirectoryName(typeof(WelcomeGuideView).Assembly.Location);
            HeaderIcon.Source = Utils.BoundedImage.LoadFile(System.IO.Path.Combine(folder, "icon.png"), 96);
            LogoImage.Source = Utils.BoundedImage.LoadFile(System.IO.Path.Combine(folder, "Resources", "logo.png"), 465);
            if (LogoImage.Source == null) LogoBanner.Visibility = Visibility.Collapsed;
        }

        private void Guide_PropertyChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName != nameof(WelcomeGuideViewModel.Step) || !ReferenceEquals(sender, Guide)) return;
            GuideScroll.ScrollToTop();
            MotionPreview.Clear();
            FocusFirst();
        }

        // Keyboard and controller users start on the first choice of every step.
        internal void FocusFirst() => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!IsVisible) return;
            Focus();
            GuideContent.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }), DispatcherPriority.Loaded);

        private void Preview_Click(object sender, RoutedEventArgs e) => PlayPreview(Guide, (sender as FrameworkElement)?.DataContext as GuideQuestion);
        private async void PlayPreview(WelcomeGuideViewModel guide, GuideQuestion question)
        {
            if (guide == null || question == null || !ReferenceEquals(guide, Guide) || !guide.IsMotion) return;
            try { await MotionPreview.PlayAsync(guide.PreviewOf(question)); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "The welcome guide could not play a preview."); MotionPreview.Clear(); guide.Status = "The preview could not be played: " + ex.Message; }
        }

        private void Start_Click(object sender, RoutedEventArgs e) => Guide?.Start();
        private void AllDashboards_Click(object sender, RoutedEventArgs e) => Guide?.ShowAllDashboards();
        private void PreviousPage_Click(object sender, RoutedEventArgs e) => TurnPreview(sender, -1);
        private void NextPage_Click(object sender, RoutedEventArgs e) => TurnPreview(sender, 1);
        private static void TurnPreview(object sender, int step)
        {
            if ((sender as FrameworkElement)?.DataContext is DashboardStarterTemplate template) template.PreviewIndex += step;
        }
        private void ShowReset_Click(object sender, RoutedEventArgs e) => Guide?.ShowReset();
        private async void Next_Click(object sender, RoutedEventArgs e)
        {
            if (Guide?.IsChoosing != true) { Guide?.Next(); return; }
            await ApplyAsync(Guide.ChosenLayout(), Guide.Appends);
        }
        private void Back_Click(object sender, RoutedEventArgs e) => Guide?.Back();
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
        private async void Use_Click(object sender, RoutedEventArgs e) => await PickAsync((sender as FrameworkElement)?.DataContext as DashboardStarterTemplate, false);
        private async void Add_Click(object sender, RoutedEventArgs e) => await PickAsync((sender as FrameworkElement)?.DataContext as DashboardStarterTemplate, true);
        // A dashboard with several pages asks first which of them to use.
        internal async Task PickAsync(DashboardStarterTemplate template, bool append)
        {
            if (Guide == null || Guide.IsBusy || template == null) return;
            if (template.HasPageChoices) Guide.ChoosePages(template, append); else await ApplyAsync(template, append);
        }
        private async void Reset_Click(object sender, RoutedEventArgs e) => await ResetAsync();

        private void Close()
        {
            if (Guide?.IsBusy == true) return;
            // After a reset the settings page was only visited, so closing it there does not count as finishing the guide.
            if (Guide?.IsReset != true) dashboard?.FinishWelcomeGuide();
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        // On the first start the guide can be faster than the dashboard behind it.
        private async Task<bool> DashboardReadyAsync()
        {
            for (var wait = 0; wait < 200 && !dashboard.CanChangePages; ++wait) await Task.Delay(50);
            return dashboard.CanChangePages;
        }

        internal async Task ApplyAsync(DashboardStarterTemplate template, bool append)
        {
            var guide = Guide;
            if (guide == null || guide.IsBusy || template == null) return;
            guide.IsBusy = true; guide.Status = append ? "Adding the pages..." : "Setting up your dashboard...";
            string finished = null;
            try
            {
                var replaced = guide.HasDashboard;
                if (!await DashboardReadyAsync()) guide.Status = "The dashboard is still loading. Please try again in a moment.";
                else if (!await dashboard.ApplyGuideTemplateAsync(template, append, guide.GivenAnswers)) guide.Status = "This layout could not be used. " + dashboard.ProfileStatus;
                else
                {
                    finished = append ? "The new pages were added to your dashboard."
                        : replaced ? "Your new dashboard is ready. The previous one is saved in Dashboard profiles." : "Your dashboard is ready.";
                    if (guide.ApplySettings(false)) finished += " " + SettingsChanged;
                }
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex, "The welcome guide could not apply a layout.");
                guide.Status = "This layout could not be used: " + ex.Message;
            }
            finally { guide.IsBusy = false; }
            if (finished != null) guide.ShowFinished(finished);
        }

        private const string SettingsChanged = "The extension settings follow your answers. You can change each of them there.";
        private void Settings_Click(object sender, RoutedEventArgs e) => ApplySettingsOnly();
        private void UndoSettings_Click(object sender, RoutedEventArgs e)
        {
            try { Guide?.UndoSettings(); if (Guide != null) Guide.FinishedText = "Your old settings are back."; FocusFirst(); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "The welcome guide could not put the old settings back."); if (Guide != null) Guide.Status = "The old settings could not be put back: " + ex.Message; }
        }

        // For a dashboard that is already right.
        internal void ApplySettingsOnly()
        {
            var guide = Guide;
            if (guide == null || guide.IsBusy) return;
            try
            {
                if (!dashboard.CanChangePages) { guide.Status = "The dashboard is still loading. Please try again in a moment."; return; }
                if (!guide.ApplySettings(true)) return;
                dashboard.FinishWelcomeGuide();
                guide.ShowFinished(SettingsChanged);
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex, "The welcome guide could not change the settings.");
                guide.Status = "The settings could not be changed: " + ex.Message;
            }
        }

        internal async Task ResetAsync()
        {
            var guide = Guide;
            if (guide == null || guide.IsBusy) return;
            guide.IsBusy = true; guide.Status = "Resetting StartPage...";
            var done = false;
            try
            {
                if (!await DashboardReadyAsync()) guide.Status = "The dashboard is still loading. Please try again in a moment.";
                else { await dashboard.ResetEverythingAsync(guide.DeleteSaved); done = true; }
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex, "Resetting StartPage failed.");
                guide.Status = "StartPage could not be reset: " + ex.Message;
            }
            finally { guide.IsBusy = false; }
            // A fresh guide: no answers from before the reset.
            if (done) { Begin(dashboard, false); FocusFirst(); }
        }

        private void GoBackOrClose()
        {
            if (Guide?.IsBusy == true) return;
            if (Guide?.CanGoBack == true) Guide.Back(); else Close();
        }

        private void Guide_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            GoBackOrClose(); e.Handled = true;
        }

        // Controller buttons arrive as the dashboard keys they are mapped to.
        internal void NavigateWithController(Key key)
        {
            if (Guide?.IsBusy == true) return;
            var focused = Keyboard.FocusedElement as FrameworkElement;
            if (focused == null || !IsAncestorOf(focused)) { FocusFirst(); return; }
            switch (key)
            {
                case Key.Escape: GoBackOrClose(); break;
                case Key.Enter: Press(focused); break;
                case Key.Left: focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Left)); break;
                case Key.Right: focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Right)); break;
                case Key.Up: focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Up)); break;
                case Key.Down: focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Down)); break;
            }
        }
        private static void Press(FrameworkElement element)
        {
            if (!(element is ButtonBase button) || !button.IsEnabled) return;
            var peer = UIElementAutomationPeer.CreatePeerForElement(button);
            if (peer?.GetPattern(PatternInterface.Toggle) is IToggleProvider toggle) toggle.Toggle();
            else (peer?.GetPattern(PatternInterface.Invoke) as IInvokeProvider)?.Invoke();
        }
    }
}
