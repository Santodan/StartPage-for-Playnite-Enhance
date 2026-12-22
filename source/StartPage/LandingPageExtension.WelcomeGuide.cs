using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using LandingPage.Views;
using Playnite.SDK;
using Playnite.SDK.Plugins;

namespace LandingPage
{
    // Step 25.16: how the welcome guide is reached from outside the dashboard.
    public enum GuideRequest { None, Guide, Reset }

    public partial class LandingPageExtension
    {
        private const string WelcomeNotificationId = "StartPage-welcome-guide";
        // Shown by StartPage as soon as it is open (StartPageView.WelcomeGuide.cs takes it).
        internal GuideRequest PendingGuideRequest { get; set; }

        // First start after installing: Playnite opens on its library, so say where the guide is.
        private void AnnounceWelcomeGuide()
        {
            if (Settings?.WelcomeGuidePending != true || PlayniteApi.ApplicationInfo.Mode != ApplicationMode.Desktop) return;
            PlayniteApi.Notifications.Add(new NotificationMessage(WelcomeNotificationId, "StartPage is installed. Click here to set up your dashboard.", NotificationType.Info, () => OpenWelcomeGuide(false)));
        }
        internal void DismissWelcomeNotification()
        {
            try { PlayniteApi?.Notifications?.Remove(WelcomeNotificationId); }
            catch (Exception ex) { logger.Debug(ex, "The welcome notification could not be removed."); }
        }

        // Playnite's menu > Extensions > StartPage: reachable from every view.
        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            if (PlayniteApi.ApplicationInfo.Mode != ApplicationMode.Desktop) yield break;
            yield return new MainMenuItem { MenuSection = "@StartPage", Description = "Run the welcome guide...", Action = _ => OpenWelcomeGuide(false) };
        }

        internal void OpenWelcomeGuide(bool reset)
        {
            PendingGuideRequest = reset ? GuideRequest.Reset : GuideRequest.Guide;
            if (!isViewOpen && !OpenStartPageView())
            {
                logger.Info("The welcome guide opens the next time StartPage is opened.");
                return;
            }
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => (startPageView as StartPageView)?.ShowRequestedGuide()), DispatcherPriority.Loaded);
        }

        // Playnite's window follows the default settings again.
        internal void RefreshAfterReset()
        {
            UpdateGlobalBackgroundVisibility();
            ApplyWindowBackdrop();
            ApplyPlayniteChrome();
            Controls.AdaptiveColors.NotifyChanged();
        }
    }
}
