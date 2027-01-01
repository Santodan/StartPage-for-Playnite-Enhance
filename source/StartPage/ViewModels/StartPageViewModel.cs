using PlayniteCommon.Extensions;
using LandingPage.Models;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;
using Playnite.SDK;
using Playnite.SDK.Models;
using StartPage.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using StartPage.SDK.Async;
using System.Runtime.CompilerServices;
using LandingPage.Models.Objects;
using System.Windows.Controls;

namespace LandingPage.ViewModels
{
    public partial class StartPageViewModel : ObservableObject
    {
        private static readonly Random rng = new Random();

        internal IPlayniteAPI playniteAPI;
        internal LandingPageExtension plugin;
        internal DispatcherTimer clock;

        private DateTime time = DateTime.Now;
        public DateTime Time { get => time; private set => SetValue(ref time, value); }

        private GridNodeViewModel rootNodeViewModel;
        public GridNodeViewModel RootNodeViewModel { get => rootNodeViewModel; set => SetValue(ref rootNodeViewModel, value); }

        private BackgroundViewModel backgroundViewModel;
        public BackgroundViewModel BackgroundViewModel { get => backgroundViewModel; set => SetValue(ref backgroundViewModel, value); }

        internal LandingPageSettingsViewModel settings;
        public LandingPageSettingsViewModel Settings => settings;

        public ObservableCollection<NotificationMessage> Notifications { get; private set; }
        private bool notificationsOpen;
        private bool notificationsMinimized;
        public bool NotificationsOpen { get => notificationsOpen; set { SetValue(ref notificationsOpen, value); if (!value) notificationsMinimized = true; } }
        public int NotificationCount => Notifications?.Count ?? 0;
        public ICommand ToggleNotificationsCommand { get; private set; }


        public ICommand OpenSettingsCommand => new RelayCommand(() => plugin.OpenSettingsView());
        public ICommand NextRandomBackgroundCommand { get; set; }
        public ICommand DeleteNotificationCommand { get; set; }
        public ICommand ClearNotificationsCommand { get; set; }
        public ICommand EnterEditModeCommand { get; set; }
        public ICommand ExitEditModeCommand { get; set; }


        private bool isLoading = false;
        public bool IsLoading
        {
            get => isLoading;
            set => SetValue(ref isLoading, value);
        }

        public LoadingStatus Status { get; } = new LoadingStatus();

        private bool isInitializing = false;
        public bool IsInitializing
        {
            get => isInitializing;
            set => SetValue(ref isInitializing, value);
        }

        public StartPageViewModel(
            IPlayniteAPI playniteAPI, 
            LandingPageExtension landingPage,
            LandingPageSettingsViewModel settings,
            GridNodeViewModel root,
            BackgroundViewModel backgroundViewModel)
        {
            this.playniteAPI = playniteAPI;
            this.plugin = landingPage;
            this.settings = settings;
            this.rootNodeViewModel = root;
            this.backgroundViewModel = backgroundViewModel;
            InitializePages();
            InitializeLooks();
            InitializeEditing();
            InitializeLayouts();

            clock = new DispatcherTimer(
                TimeSpan.FromSeconds(60 - (DateTime.Now.TimeOfDay.TotalSeconds % 60) + 0.01),
                DispatcherPriority.Normal,
                (sender, args) =>
                {
                    clock.Interval = TimeSpan.FromSeconds(60 - (DateTime.Now.TimeOfDay.TotalSeconds % 60));
                    var currentTime = DateTime.Now.RoundToClosestMinute();
                    if (currentTime != Time)
                    {
                        if (currentTime.DayOfYear != Time.DayOfYear)
                        {
                            DayChanged(Time);
                        }
                        Time = currentTime;
                    }
                },
                Application.Current.Dispatcher
            );

            Notifications = playniteAPI.Notifications.Messages;
            notificationsOpen = Settings.Settings.EnableNotifications && !Settings.Settings.MinimizeNotificationsOnLaunch && Notifications.Count > 0;
            Notifications.CollectionChanged += (sender, args) =>
            {
                OnPropertyChanged(nameof(NotificationCount));
                // Dismissing the last notification (or "Dismiss all") closes the flyout.
                if (Notifications.Count == 0 && NotificationsOpen && (args.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Remove || args.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset))
                    NotificationsOpen = false;
                if (args.NewItems?.Count > 0 && !notificationsMinimized && Settings.Settings.EnableNotifications
                    && !Settings.Settings.MinimizeNotificationsOnLaunch) NotificationsOpen = true;
            };
            ToggleNotificationsCommand = new RelayCommand(() => NotificationsOpen = !NotificationsOpen);
            DeleteNotificationCommand = new RelayCommand<NotificationMessage>(sender => playniteAPI.Notifications.Remove(sender.Id));
            ClearNotificationsCommand = new RelayCommand(() => { playniteAPI.Notifications.RemoveAll(); NotificationsOpen = false; });
            NextRandomBackgroundCommand = new RelayCommand(async () =>
            {
                await BackgroundViewModel.UpdateBackgroundImagePathAsync(true);
            }, () => (Settings.Settings.BackgroundImageSource == BackgroundImageSource.Random && !System.IO.File.Exists(Settings.Settings.BackgroundImagePath))
            || System.IO.Directory.Exists(Settings.Settings.BackgroundImagePath));

            EnterEditModeCommand = new RelayCommand(() => 
                RootNodeViewModel.EditModeEnabled = true
            );
            ExitEditModeCommand = new RelayCommand(() =>
            {
                RootNodeViewModel.EditModeEnabled = false;
                GridNode.Minimize(RootNodeViewModel.GridNode, null);
                CaptureCurrentPage();
                landingPage.SavePluginSettings(settings.Settings);
                RefreshEmptyPage();
            });

            
        }

        private void DayChanged(DateTime newTime)
        {
            foreach(var properties in RootNodeViewModel.ActiveViews)
            {
                if (properties.view is IStartPageControl control)
                {
                    try
                    {
                        control.OnDayChanged(newTime);
                    }
                    catch (Exception ex)
                    {
                        LandingPageExtension.logger.Warn(ex, $"Error when calling OnDayChanged() on control for instance {properties.InstanceId} of viewId {properties.ViewId}.");
                    }
                }
                if (properties.view is FrameworkElement element && element.DataContext is IStartPageControl context)
                {
                    try
                    {
                        context.OnDayChanged(newTime);
                    }
                    catch (Exception ex)
                    {
                        LandingPageExtension.logger.Warn(ex, $"Error when calling OnDayChanged() on dataContext for instance {properties.InstanceId} of viewId {properties.ViewId}.");
                    }
                }
            }
        }

        public void Subscribe()
        {
            //BackgroundViewModel.Subscribe();
        }

        public void Unsubscribe()
        {
            //BackgroundViewModel.Unsubscribe();
        }

        private static bool IsRelevantUpdate(ItemUpdateEvent<Game> update)
        {
            var old = update.OldData;
            var updated = update.NewData;
            if (old.Name != updated.Name) return true;
            if (old.LastActivity != updated.LastActivity) return true;
            if (old.Added != updated.Added) return true;
            if (old.Playtime != updated.Playtime) return true;
            if (old.Hidden != updated.Hidden) return true;
            if (old.Favorite != updated.Favorite) return true;
            if (old.BackgroundImage != updated.BackgroundImage) return true;
            if (old.CoverImage != updated.CoverImage) return true;
            if (old.Icon != updated.Icon) return true;
            var oldPlatformIds = old.PlatformIds ?? new List<Guid>();
            var updatedPlatformIds = updated.PlatformIds ?? new List<Guid>();
            if (!(oldPlatformIds.All(id => updatedPlatformIds.Contains(id)) && oldPlatformIds.Count == updatedPlatformIds.Count)) return true;
            var oldFeatureIds = old.FeatureIds ?? new List<Guid>();
            var updatedFeatureIds = updated.FeatureIds ?? new List<Guid>();
            if (!(oldFeatureIds.All(id => updatedFeatureIds.Contains(id)) && oldFeatureIds.Count == updatedFeatureIds.Count)) return true;
            return false;
        }

        public async Task Inititalize()
        {
            IsLoading = true;
            IsInitializing = true;
            try
            {
                PrepareLayout(SelectedPage, RootNodeViewModel, false);
                await RootNodeViewModel.InititalizeGrid();
                Utils.StartupTrace.Step("dashboard grid built");
                await Utils.DispatcherPause.Breathe();
                await InitializeAndOpenViews();
                initializedPages.Add(SelectedPage.Id);
            }
            finally
            {
                // Loading failures must not leave navigation permanently disabled.
                IsInitializing = false;
                IsLoading = false;
            }
        }

        // Step 25.18: one widget at a time, with room for input and drawing in between. All of them in one go kept Playnite
        // frozen for several seconds on a full page.
        private async Task InitializeAndOpenViews()
        {
            var root = RootNodeViewModel;
            var tasks = new List<Task>();
            foreach (var node in root.AllNodes.ToList())
            {
                if (node.GridNode?.ViewProperties == null) continue;
                if (tasks.Count > 0) await Utils.DispatcherPause.Breathe();
                if (root != RootNodeViewModel) break;
                tasks.Add(node.InitializeAndOpenViewAsync());
            }
            await Task.WhenAll(tasks);
        }

        private bool isPageVisible = true;

        public async Task Opened()
        {
            isPageVisible = true;
            await OpenPageAsync();
            QueueLayoutCheck();
        }

        private async Task OpenPageAsync()
        {
            var nodes = RootNodeViewModel.AllNodes.Where(n => n.HasView).ToList();
            var tasks = nodes.Select(OpenWidgetAsync).ToList();
            foreach (var node in nodes)
            {
                try { node.OpenView(); }
                catch (Exception ex) { LandingPageExtension.logger.Error(ex, $"Failed to open widget {node.GridNode?.ViewProperties?.ViewId}"); }
            }
            await Task.WhenAll(tasks);

            Subscribe();
        }

        // One failing widget must not keep the others closed.
        private static async Task OpenWidgetAsync(GridNodeViewModel node)
        {
            try { await node.OpenViewAsync(); }
            catch (Exception ex) { LandingPageExtension.logger.Error(ex, $"Failed to open widget {node.GridNode?.ViewProperties?.ViewId}"); }
        }

        public async Task Closed()
        {
            isPageVisible = false;
            await HidePageAsync();
            SaveCurrentPage();
        }

        private async Task HidePageAsync(bool capturePage = true)
        {
            RootNodeViewModel.EditModeEnabled = false;
            if (capturePage) CaptureCurrentPage();
            Unsubscribe();
            foreach (var view in RootNodeViewModel.ActiveViews) await CloseWidgetAsync(view);
        }

        // Tells a widget that it is no longer shown.
        private static async Task CloseWidgetAsync(ViewProperties view)
        {
            if (view.view is IStartPageControl control)
            {
                try
                {
                    control.OnStartPageClosed();
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Warn(ex, "Error when calling OnStartPageClosed()");
                }
            }
            if (view.view is FrameworkElement element && element.DataContext is IStartPageControl context)
            {
                try
                {
                    context.OnStartPageClosed();
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Warn(ex, "Error when calling OnStartPageClosed()");
                }
            }
            if (view.view is IAsyncStartPageControl asyncControl)
            {
                try
                {
                    await asyncControl.OnViewHiddenAsync();
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Warn(ex, "Error when calling OnStartPageOpened()");
                }
            }
            if (view.view is FrameworkElement asyncElement && asyncElement.DataContext is IAsyncStartPageControl asyncContext)
            {
                try
                {
                    await asyncContext.OnViewHiddenAsync();
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Warn(ex, "Error when calling OnStartPageOpened()");
                }
            }
        }

        public class BackgroundQueueItem : ObservableObject
        {
            public BackgroundQueueItem(Uri uri, double opacity)
            {
                Uri = uri;
                Opacity = opacity;
                Position = opacity;
                TTL = LandingPageExtension.Instance.Settings.AnimationDuration;
                var T = LandingPageExtension.Instance.Settings.AnimationDuration;
                var a0 = 0;
                Acceleration = a0;
                if (T > 0)
                {
                    Force = (6 - 3 * a0 * T * T) / (T * T * T);
                }
                else
                {
                    Position = 1;
                }
            }
            public const double MaxTTL = 0;
            internal Uri uri;
            public Uri Uri { get => uri; set => SetValue(ref uri, value); }
            internal double ttl = 0;
            public double TTL { get => ttl; set => SetValue(ref ttl, value); }
            public double Velocity { get; set; } = 0;
            public double Acceleration { get; set; } = 0;
            public double Force { get; set; }
            internal double position = 0;
            public double Position { get => Math.Max(0, Math.Min(1, position)); set => SetValue(ref position, value); }
            internal double opacity = 0;
            public double elapsed = 0;
            public double Opacity { get => Math.Max(0, Math.Min(1, opacity)); set => SetValue(ref opacity, value); }
        }
    }
}
