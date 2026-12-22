using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LandingPage.ViewModels;

namespace LandingPage.Views
{
    // Step 25.16: hosts the welcome guide over the dashboard. It is created when it is first shown.
    public partial class StartPageView
    {
        private WelcomeGuideView welcomeGuide;
        internal WelcomeGuideView WelcomeGuide => welcomeGuide;
        internal bool IsWelcomeGuideOpen => welcomeGuide?.Visibility == Visibility.Visible;

        private void HookWelcomeGuide()
        {
            Loaded += (sender, args) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!IsLoaded || IsWelcomeGuideOpen || !(DataContext is StartPageViewModel model)) return;
                if (LandingPageExtension.Instance?.PendingGuideRequest is GuideRequest request && request != GuideRequest.None) ShowRequestedGuide();
                else if (model.Settings.Settings.WelcomeGuidePending) ShowWelcomeGuide(false);
            }), DispatcherPriority.Loaded);
        }

        internal void ShowRequestedGuide()
        {
            var plugin = LandingPageExtension.Instance;
            if (!IsLoaded || plugin == null || plugin.PendingGuideRequest == GuideRequest.None) return;
            var reset = plugin.PendingGuideRequest == GuideRequest.Reset;
            plugin.PendingGuideRequest = GuideRequest.None;
            ShowWelcomeGuide(reset);
        }

        public async void ShowWelcomeGuide(bool reset)
        {
            try
            {
                if (!(DataContext is StartPageViewModel model)) return;
                // The guide replaces pages, so open editors finish first.
                await CloseSettingsCenterAsync();
                await ClosePagesAsync(true);
                CloseProfiles(); CloseAppearance(); CloseQuickPageDeletion();
                if (PanelPropertiesOverlay.Visibility == Visibility.Visible) ClosePanelProperties();
                if (model.IsEditMode) model.ExitEditModeCommand.Execute(null);
                if (welcomeGuide == null)
                {
                    welcomeGuide = new WelcomeGuideView { Visibility = Visibility.Collapsed };
                    Panel.SetZIndex(welcomeGuide, 1350);
                    welcomeGuide.CloseRequested += (sender, args) => CloseWelcomeGuide();
                    DashboardSurface.Children.Add(welcomeGuide);
                }
                welcomeGuide.Begin(model, reset);
                welcomeGuide.Visibility = Visibility.Visible;
                welcomeGuide.FocusFirst();
                LandingPageExtension.Instance?.DismissWelcomeNotification();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to open the welcome guide."); }
        }

        private void CloseWelcomeGuide()
        {
            if (!IsWelcomeGuideOpen) return;
            welcomeGuide.Visibility = Visibility.Collapsed;
            welcomeGuide.DataContext = null;
            Focus();
        }

        private void WelcomeGuide_Click(object sender, RoutedEventArgs e) => ShowWelcomeGuide(false);
        private void ResetStartPage_Click(object sender, RoutedEventArgs e) => ShowWelcomeGuide(true);
    }
}
