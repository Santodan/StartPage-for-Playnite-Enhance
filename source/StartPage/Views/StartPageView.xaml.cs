using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für StartPageView.xaml
    /// </summary>
    public partial class StartPageView : UserControl
    {
        public StartPageView()
        {
            InitializeComponent();
            // Step 25.7: a new background file or folder chosen in the page manager also refreshes and saves the page.
            PageBackgroundEditor.SetPath = path => { if (DataContext is ViewModels.StartPageViewModel model && model.CanChangePages) model.SetPageImage(path); };
            ContextMenu.Opened += DashboardMenu_Opened;
            PreviewMouseDown += (sender, args) => PrepareDropdown(args.OriginalSource as DependencyObject);
            PreviewKeyDown += (sender, args) =>
            {
                if (args.Key == Key.F4 || args.Key == Key.Down) PrepareDropdown(Keyboard.FocusedElement as DependencyObject);
            };
            Unloaded += (sender, args) => { CloseQuickPageDeletion(); CloseAppearance(); ClosePages(); CloseProfiles(); WatchPageModel(false); WatchNotificationClicks(false); };
            CustomizePage.IsVisibleChanged += (sender, args) =>
            {
                if (CustomizePage.IsVisible && DataContext is ViewModels.StartPageViewModel dashboard && dashboard.SelectedTheme == null)
                    dashboard.SelectedTheme = dashboard.Themes.FirstOrDefault(theme => theme.Key == dashboard.SelectedPage?.ThemeKey)
                        ?? dashboard.Themes.FirstOrDefault();
            };
            NotificationGrid.IsVisibleChanged += (sender, args) => WatchNotificationClicks(NotificationGrid.IsVisible);
            Loaded += (sender, args) =>
            {
                Utils.StartupTrace.Step("dashboard view loaded");
                // Step 25.8: when the first frame with the dashboard is drawn (startup timeline only).
                if (!firstFrameTraced)
                {
                    firstFrameTraced = true;
                    EventHandler rendered = null;
                    rendered = (s, a) => { CompositionTarget.Rendering -= rendered; Utils.StartupTrace.Step("dashboard first frame drawn"); };
                    CompositionTarget.Rendering += rendered;
                }
                insetWindow = Window.GetWindow(this);
                insetToolbar = Controls.NativeToolbarCatalog.FindNativeTopPanel(insetWindow);
                if (insetToolbar != null && Window.GetWindow(insetToolbar) != insetWindow) insetToolbar = null;
                UpdateDashboardTopInset();
                WatchPageModel(true);
            };
            LayoutUpdated += (sender, args) => { UpdateDashboardTopInset(); PositionNotifications(); };
            DataContextChanged += (sender, args) => WatchPageModel(true);
            HookStartupIntro();
            HookStartupAnimation();
            HookEditing();
            HookDashboardNavigation();
            HookWelcomeGuide();
            HookResponsive();
        }

        private static bool firstFrameTraced;
        private Window insetWindow;
        private FrameworkElement insetToolbar;
        private void UpdateDashboardTopInset()
        {
            if (!IsLoaded || insetWindow == null || PresentationSource.FromVisual(this) == null) return;
            var top = TranslatePoint(new Point(), insetWindow).Y;
            var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(insetWindow);
            // Hidden-title-bar themes still reveal their caption controls on hover.
            // Step 25.11: with the top bar hidden (Sidebar and top bar) the dashboard starts right under the thin drag strip.
            var protectedBottom = chrome != null ? (Utils.PlayniteChrome.TopBarHidden ? chrome.CaptionHeight : Math.Max(32, chrome.CaptionHeight)) : 0;
            if (insetToolbar != null && insetToolbar.IsVisible && insetToolbar.ActualHeight > 0 && insetToolbar.ActualHeight <= 160)
            {
                var toolbarTop = insetToolbar.TranslatePoint(new Point(), insetWindow).Y;
                protectedBottom = Math.Max(protectedBottom, toolbarTop + insetToolbar.ActualHeight + 4);
            }
            var inset = Math.Max(0, Math.Min(160, protectedBottom - top));
            if (Math.Abs(DashboardSurface.Margin.Top - inset) < 0.5) return;
            DashboardSurface.Margin = new Thickness(0, inset, 0, 0);
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                $"Dashboard top clearance: inset={inset:0.#}; dashboardTop={top:0.#}; protectedBottom={protectedBottom:0.#}.");
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct ScreenPoint { public int X; public int Y; }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetCursorPos(out ScreenPoint point);

        private void Dashboard_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            if (e.Handled || ContextMenu == null) return;
            // Shift opens the dashboard's menu everywhere, also where a game fills the page.
            if (Utils.PlayniteGameMenu.Enabled && (DataContext as ViewModels.StartPageViewModel)?.IsEditMode != true && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
                && Utils.PlayniteGameMenu.GameAt(e.OriginalSource as DependencyObject, this) is Playnite.SDK.Models.Game game
                && Utils.PlayniteGameMenu.Open(game, this, System.Windows.Controls.Primitives.PlacementMode.MousePoint) != null) { e.Handled = true; return; }
            if (e.CursorLeft >= 0 && e.CursorTop >= 0 && GetCursorPos(out var cursor))
                PositionDashboardContextMenuScreen(new Point(cursor.X, cursor.Y));
            else PositionDashboardContextMenu(new Point(24, 24));
        }

        private void PositionDashboardContextMenu(Point point)
            => PositionDashboardContextMenuScreen(PresentationSource.FromVisual(this) == null ? point : PointToScreen(point));

        private void PositionDashboardContextMenuScreen(Point screen)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var point = new Point(screen.X / dpi.DpiScaleX, screen.Y / dpi.DpiScaleY);
            var placement = System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
            ContextMenuService.SetPlacement(this, placement);
            ContextMenuService.SetPlacementTarget(this, this);
            ContextMenuService.SetHorizontalOffset(this, point.X);
            ContextMenuService.SetVerticalOffset(this, point.Y);
            ContextMenu.Placement = placement;
            ContextMenu.PlacementTarget = this;
            ContextMenu.PlacementRectangle = Rect.Empty;
            ContextMenu.HorizontalOffset = point.X;
            ContextMenu.VerticalOffset = point.Y;
            var window = Window.GetWindow(this);
            if (window != null)
            {
                ContextMenu.MaxWidth = Math.Max(160, window.ActualWidth - 16);
                ContextMenu.MaxHeight = Math.Max(100, window.ActualHeight - 16);
            }
        }

        private void DashboardMenu_Opened(object sender, RoutedEventArgs args)
        {
            var window = Window.GetWindow(this);
            if (window == null) return;
            var dpi = VisualTreeHelper.GetDpi(window);
            var origin = window.PointToScreen(new Point());
            var left = origin.X / dpi.DpiScaleX + 8;
            var top = origin.Y / dpi.DpiScaleY + 8;
            ContextMenu.HorizontalOffset = Math.Max(left, Math.Min(ContextMenu.HorizontalOffset, left + window.ActualWidth - 16 - ContextMenu.ActualWidth));
            ContextMenu.VerticalOffset = Math.Max(top, Math.Min(ContextMenu.VerticalOffset, top + window.ActualHeight - 16 - ContextMenu.ActualHeight));
        }

        private void PrepareDropdown(DependencyObject source)
        {
            while (source != null && source != this && !(source is ComboBox))
                source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
            if (!(source is ComboBox box)) return;
            box.ApplyTemplate();
            box.UpdateLayout();
            if (PresentationSource.FromVisual(box) == null) return;
            if (!(box.Template?.FindName("PART_Popup", box) is System.Windows.Controls.Primitives.Popup popup)) return;
            popup.PlacementTarget = box;
            popup.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            popup.HorizontalOffset = 0;
            popup.VerticalOffset = 0;
            popup.PlacementRectangle = Rect.Empty;
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                $"Dashboard dropdown anchored: bounds={box.ActualWidth:0.#}x{box.ActualHeight:0.#}; screen={box.PointToScreen(new Point())}.");
        }

        private ViewModels.StartPageViewModel observedPageModel;

        private void WatchPageModel(bool watch)
        {
            if (observedPageModel != null)
            {
                observedPageModel.PropertyChanged -= PageModelChanged;
                observedPageModel.PageTransitionStarting -= BeginDashboardTransition;
                observedPageModel.PageTransitionFinishing -= CompleteDashboardTransition;
                observedPageModel.PageLayoutReady -= ArrangeDashboardPage;
                observedPageModel.QuickPageDeletionRequested -= ShowQuickPageDeletion;
            }
            Utils.PerformancePolicy.Changed -= KeepPagesChanged;
            if (watch) Utils.PerformancePolicy.Changed += KeepPagesChanged;
            ResetDashboardTransition();
            observedPageModel = watch ? DataContext as ViewModels.StartPageViewModel : null;
            if (observedPageModel != null)
            {
                observedPageModel.PropertyChanged += PageModelChanged;
                observedPageModel.PageTransitionStarting += BeginDashboardTransition;
                observedPageModel.PageTransitionFinishing += CompleteDashboardTransition;
                observedPageModel.PageLayoutReady += ArrangeDashboardPage;
                observedPageModel.QuickPageDeletionRequested += ShowQuickPageDeletion;
            }
            WatchPageTransitions(observedPageModel);
            WatchLayouts(observedPageModel);
            if (observedPageModel != null) ShowCurrentPage();
        }

        private Models.DashboardPage quickDeletePage;
        private void ShowQuickPageDeletion(Models.DashboardPage page)
        {
            quickDeletePage = page;
            QuickDeletePageText.Text = $"Delete dashboard page '{page.Name}' and its widgets?";
            QuickDeletePageOverlay.Visibility = Visibility.Visible;
            QuickDeletePageOverlay.Focus();
        }
        private void CloseQuickPageDeletion()
        {
            quickDeletePage = null;
            QuickDeletePageOverlay.Visibility = Visibility.Collapsed;
        }
        private void CancelQuickPageDeletion_Click(object sender, RoutedEventArgs args) => CloseQuickPageDeletion();
        private async void ConfirmQuickPageDeletion_Click(object sender, RoutedEventArgs args)
        {
            if (!(DataContext is ViewModels.StartPageViewModel model) || quickDeletePage == null) return;
            QuickDeletePageOverlay.IsEnabled = false;
            try { await model.RemovePageQuickAsync(quickDeletePage); CloseQuickPageDeletion(); }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to quick-remove a dashboard page.");
                LandingPageExtension.Instance?.PlayniteApi.Dialogs?.ShowErrorMessage("The page could not be removed. Please check the debug log.", "Dashboard pages");
            }
            finally { QuickDeletePageOverlay.IsEnabled = true; }
        }
        private void QuickDeletePageOverlay_PreviewKeyDown(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.Escape) { CloseQuickPageDeletion(); args.Handled = true; }
        }
        private void QuickDeletePageOverlay_MouseDown(object sender, MouseButtonEventArgs args)
        {
            if (args.OriginalSource == QuickDeletePageOverlay) { CloseQuickPageDeletion(); args.Handled = true; }
        }

        private async Task ArrangeDashboardPage()
        {
            // Not Dispatcher.Yield(Loaded): a page that is still adding games (a whole library) could keep that waiting until the
            // last one was added, with the old page on screen.
            await Utils.DispatcherPause.Breathe();
            if (!IsLoaded) return;
            var root = CurrentPageView;
            root?.RefreshContentLayout();
            StartPageScrollViewer.InvalidateMeasure();
            StartPageScrollViewer.InvalidateArrange();
            StartPageScrollViewer.UpdateLayout();
            var screen = root != null && PresentationSource.FromVisual(root) != null ? root.PointToScreen(new Point()).ToString() : "detached";
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                $"Dashboard arranged: page={observedPageModel?.SelectedPage?.Id}; root={root?.ActualWidth:0.#}x{root?.ActualHeight:0.#}; screen={screen}.");
        }

        internal Func<bool> DashboardAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        private TaskCompletionSource<bool> transitionCompletion;
        private int transitionGeneration;
        // Plays the effects and the GIF/video between the old-page snapshot and the new page (shared with the editor preview).
        private Controls.TransitionPlayer transitionPlayer;
        internal Controls.TransitionPlayer Player => transitionPlayer ?? (transitionPlayer = new Controls.TransitionPlayer(DashboardTransitionImage, DashboardScene, DashboardTransitionMedia));

        private void ResetDashboardTransition()
        {
            ClearDashboardTransition();
            ShowLoadedWidgets(false);
        }

        // Ends the effect (snapshot, media, transforms); the new page's widgets may still be loading behind it.
        private void ClearDashboardTransition()
        {
            ++transitionGeneration;
            Player.Reset();
            DashboardTransitionImage.Source = null;
            DashboardTransitionImage.Visibility = Visibility.Collapsed;
            DashboardScene.IsHitTestVisible = true;
            var completion = transitionCompletion; transitionCompletion = null;
            completion?.TrySetResult(true);
        }

        // Step 25.10 (owner report: a still picture of the old page while the next one loads): the transition plays from
        // the moment the button is pressed. Behind it the new page shows its background only; its widgets appear once
        // they are ready, so the effect never uncovers half-built widgets.
        private Task transitionPlayback;
        public bool WidgetsHiddenWhileLoading { get; private set; }
        private void HideWidgetsWhileLoading()
        {
            WidgetsHiddenWhileLoading = true;
            StartPageScrollViewer.BeginAnimation(OpacityProperty, null); StartPageScrollViewer.Opacity = 0;
        }
        private void ShowLoadedWidgets(bool fade)
        {
            if (!WidgetsHiddenWhileLoading) return;
            WidgetsHiddenWhileLoading = false;
            if (fade) _ = Controls.TransitionPlayer.FadeTo(StartPageScrollViewer, 0, 1, 200);
            else { StartPageScrollViewer.BeginAnimation(OpacityProperty, null); StartPageScrollViewer.Opacity = 1; }
        }

        // Step 25.19 (owner report: slow page changes): the snapshot is drawn without the graphics card, where a strong blur over the
        // whole page takes 200 ms and more. A blurred picture has no detail to lose, so it is drawn small and enlarged.
        internal const double SmallSnapshotBlur = 8, SmallSnapshotWidth = 480;
        private static void DrawBackground(DrawingContext context, BackgroundView background, Rect viewport, Rect bounds, double blur)
        {
            Brush Part(Visual visual) => new VisualBrush(visual) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = viewport, Stretch = Stretch.Fill };
            if (blur < SmallSnapshotBlur) { context.DrawRectangle(Part(background), null, bounds); return; }
            var small = new DrawingVisual();
            using (var picture = small.RenderOpen()) picture.DrawRectangle(Part(background.BackgroundViewport), null, bounds);
            var scale = Math.Min(1, SmallSnapshotWidth / Math.Max(bounds.Width, bounds.Height));
            var bitmap = new RenderTargetBitmap(Math.Max(1, (int)(bounds.Width * scale)), Math.Max(1, (int)(bounds.Height * scale)), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(small); bitmap.Freeze();
            context.PushOpacity(background.Opacity);
            context.DrawImage(bitmap, bounds);
            context.Pop();
            // The separator lines stay sharp.
            if (background.SeparatorCanvas.Children.Count > 0) context.DrawRectangle(Part(background.SeparatorCanvas), null, bounds);
        }

        private void BeginDashboardTransition(object sender, ViewModels.DashboardTransitionEventArgs args)
        {
            CancelStartupAnimation();
            ResetDashboardTransition();
            transitionPlayback = null;
            var settings = observedPageModel?.Settings.Settings;
            if (!IsLoaded || settings == null) return;
            // The destination page's own transition when it has one, else the global transition (previews pass the edited one).
            // Step 26.1: the performance settings can shorten it or leave it out; a preview always shows what was chosen.
            var transition = args.Transition ?? Utils.PerformancePolicy.Limit(Models.DashboardPages.EffectiveTransition(settings, args.Destination));
            if (transition == null) return;
            // A GIF/video can play during the switch even when the transition effect is None.
            var media = transition.Media;
            // The destination page's own intro takes priority over the transition media.
            var pageIntroDue = args.Destination != null && args.Destination.Intro.Enabled && PageIntroDue(args.Destination);
            var mediaFile = media.Enabled && !pageIntroDue ? media.ResolveMedia() : null;
            if ((transition.Transition == DashboardTransition.None && mediaFile == null)
                || (settings.DashboardRespectWindowsAnimations && !DashboardAnimationsEnabled()) || DashboardScene.ActualWidth < 1 || DashboardScene.ActualHeight < 1) return;
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var bounds = new Rect(0, 0, DashboardScene.ActualWidth, DashboardScene.ActualHeight);
                var drawing = new DrawingVisual(); var hiddenBackground = false;
                var backgroundBlur = Utils.PerformancePolicy.EffectsAllowed ? settings.BlurAmount : 0;
                using (var context = drawing.RenderOpen())
                {
                    // Dashboard panels/artwork may be translucent. Flatten them onto
                    // an opaque theme surface so the incoming page cannot bleed through
                    // while its widgets are still preparing beneath the snapshot.
                    context.DrawRectangle(Brushes.Black, null, bounds);
                    var surfaceBrush = TryFindResource("WindowBackgroundBrush") as Brush ?? Window.GetWindow(this)?.Background;
                    if (surfaceBrush != null) context.DrawRectangle(surfaceBrush, null, bounds);
                    // The global background is outside StartPage's visual subtree.
                    // Include its current viewport so artwork and widgets transition together.
                    var global = LandingPageExtension.Instance?.GlobalBackgroundView;
                    if (settings.EnableGlobalBackground && global?.IsVisible == true)
                    {
                        var viewport = DashboardScene.TransformToVisual(global).TransformBounds(bounds);
                        DrawBackground(context, global, viewport, bounds, backgroundBlur);
                    }
                    else if (backgroundBlur >= SmallSnapshotBlur && SceneBackground.IsVisible)
                    {
                        DrawBackground(context, SceneBackground, bounds, bounds, backgroundBlur);
                        hiddenBackground = true;
                    }
                    context.DrawRectangle(new VisualBrush(DashboardScene) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds, Stretch = Stretch.Fill }, null, bounds);
                }
                var scale = Math.Min(1, 2048 / Math.Max(bounds.Width, bounds.Height));
                var bitmap = new RenderTargetBitmap(Math.Max(1, (int)(bounds.Width * scale)), Math.Max(1, (int)(bounds.Height * scale)),
                    96 * scale, 96 * scale, PixelFormats.Pbgra32);
                // It is already in the picture; drawn again, its blur would take most of the time. Nothing is shown in between.
                if (hiddenBackground) SceneBackground.Opacity = 0;
                var plates = Controls.PanelPlateHost.DrawSmall(DashboardScene);
                try { bitmap.Render(drawing); } finally { foreach (var plate in plates) plate.Restore(); if (hiddenBackground) SceneBackground.ClearValue(OpacityProperty); }
                bitmap.Freeze();
                var pictureMilliseconds = watch.ElapsedMilliseconds;
                Player.Configure(transition, args.Forward, mediaFile);
                DashboardTransitionImage.Source = bitmap;
                DashboardTransitionImage.Visibility = Visibility.Visible;
                DashboardScene.IsHitTestVisible = false;
                HideWidgetsWhileLoading();
                transitionPlayback = PlayDashboardTransition();
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Page picture: {pictureMilliseconds} ms ({plates.Count} panels with a shadow), transition prepared: {watch.ElapsedMilliseconds} ms.");
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Debug(ex, "Unable to capture dashboard transition; switching without animation.");
                ResetDashboardTransition();
            }
        }

        private TaskCompletionSource<bool> transitionLoaded; // completes when the new page is ready
        private async Task PlayDashboardTransition()
        {
            var generation = transitionGeneration;
            transitionCompletion = new TaskCompletionSource<bool>();
            var aborted = transitionCompletion.Task;
            transitionLoaded = new TaskCompletionSource<bool>();
            var loaded = transitionLoaded.Task;
            // Let the snapshot take the old page's place on screen before the switch does its work.
            await Dispatcher.Yield(DispatcherPriority.Input);
            if (generation != transitionGeneration) return;
            if (!IsLoaded || DashboardTransitionImage.Source == null) { ResetDashboardTransition(); return; }
            try { await Player.PlayAsync(aborted, () => generation != transitionGeneration, loaded); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Dashboard transition failed; showing the page."); }
            // A newer switch (or leaving StartPage) already reset everything and owns the scene.
            if (generation == transitionGeneration) ClearDashboardTransition();
        }

        // The new page is ready: show its widgets, then let the transition finish.
        private async Task CompleteDashboardTransition()
        {
            var playback = transitionPlayback; transitionPlayback = null;
            ShowLoadedWidgets(playback != null && DashboardTransitionImage.Source == null);
            if (playback == null) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            transitionLoaded?.TrySetResult(true);
            await playback;
            ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Transition finished {watch.ElapsedMilliseconds} ms after the page was ready.");
        }

        private void PageModelChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            DashboardNavigationPageChanged(e.PropertyName);
            if (e.PropertyName == nameof(ViewModels.StartPageViewModel.Pages)) RemoveOldPageViews();
            if (e.PropertyName == nameof(ViewModels.StartPageViewModel.NavigationPages)) RefreshLauncherHints();
            if (e.PropertyName != nameof(ViewModels.StartPageViewModel.RootNodeViewModel)) return;
            if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
            ShowCurrentPage();
            StartPageScrollViewer.ScrollToTop();
        }

        private void ManagePages_Click(object sender, RoutedEventArgs e) => ShowPages();

        public void BeginChartEditing()
        {
            if(DataContext is ViewModels.StartPageViewModel model && !model.RootNodeViewModel.EditModeEnabled) model.EnterEditModeCommand.Execute(null);
            CloseAppearance();
        }
        private bool pagesClosing;
        public void ShowPages()
        {
            if (UseSettingsCenter && !settingsCenterSwitching) { ShowSettingsCenter(SettingsCenterEntry.PagesKind); return; }
            ShowPagesCore();
        }
        private void ShowPagesCore()
        {
            if (pagesClosing || !(DataContext is ViewModels.StartPageViewModel model) || model.IsSwitchingPage) return;
            if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
            model.BeginPageEditing();
            model.RefreshStarterProfiles();
            UpdateTransitionEditor();
            PagesOverlay.Visibility = Visibility.Visible;
            PagesOverlay.Focus();
        }

        private async void ClosePages(bool save = false) => await ClosePagesAsync(save);
        private async Task ClosePagesAsync(bool save)
        {
            if (PagesOverlay.Visibility != Visibility.Visible || pagesClosing) return;
            pagesClosing = true;
            CreatePagePopup.IsOpen = false;
            PagesOverlay.Focus();
            PagesOverlay.IsEnabled = false;
            LandingPageExtension.logger.Info($"Dashboard page window closing: save={save}; loaded={IsLoaded}.");
            try
            {
                if (DataContext is ViewModels.StartPageViewModel model)
                {
                    model.ConfirmPageDeletion = false;
                    while (model.IsSwitchingPage) await Task.Delay(16);
                    await model.EndPageEditingAsync(save);
                }
                PagesOverlay.Visibility = Visibility.Collapsed;
                EditorClosedBySettingsUser();
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex,"Unable to finish dashboard page editing.");
                LandingPageExtension.Instance?.PlayniteApi.Dialogs.ShowErrorMessage("The dashboard pages could not be saved. Your pending changes are still open. Please try Done again and check the debug log.", "Dashboard pages");
            }
            finally { PagesOverlay.IsEnabled = true; pagesClosing = false; }
        }

        private void ClosePages_Click(object sender, RoutedEventArgs e) => ClosePages();
        private void SavePages_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            LandingPageExtension.logger.Info("Dashboard page Done button clicked.");
            ClosePages(true);
        }
        private void PagesOverlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !CreatePagePopup.IsOpen) { ClosePages(); e.Handled = true; }
        }
        private void PagesOverlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == PagesOverlay) { ClosePages(); e.Handled = true; }
        }
        private async void BrowseDashboardLayouts_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (UseSettingsCenter || settingsCenterOpen)
                    await OpenSettingsCenterAsync(new SettingsCenterEntry { Kind = SettingsCenterEntry.PagesKind });
                else
                {
                    CloseProfiles();
                    ShowPagesCore();
                }
                if (PagesOverlay.Visibility != Visibility.Visible) return;
                PageManagerTabs.ShowPage("Theme");
                ThemeTabs.ShowPage("Dashboard layouts");
                PagesContent.ScrollToTop();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to open the dashboard layout gallery."); }
        }

        private void ManageProfiles_Click(object sender, RoutedEventArgs e) => ShowProfiles();
        public void ShowProfiles()
        {
            if (UseSettingsCenter && !settingsCenterSwitching) { ShowSettingsCenter(SettingsCenterEntry.ProfilesKind); return; }
            ShowProfilesCore();
        }
        private void ShowProfilesCore()
        {
            if (!(DataContext is ViewModels.StartPageViewModel model) || model.IsSwitchingPage) return;
            if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
            ClosePages();
            model.RefreshStarterProfiles();
            ProfilesOverlay.Visibility = Visibility.Visible;
            ProfilesOverlay.Focus();
        }
        private void CloseProfiles()
        {
            if (ProfilesOverlay.Visibility != Visibility.Visible) return;
            ProfilesOverlay.Focus();
            ProfilesOverlay.Visibility = Visibility.Collapsed;
            if (DataContext is ViewModels.StartPageViewModel model)
            {
                model.ConfirmDeleteProfile = false;
                model.RequestCleanup(ViewModels.StartPageViewModel.ProfileCleanup.None);
                if (model.CanChangePages) model.SaveCurrentPage();
            }
            EditorClosedBySettingsUser();
        }
        private void PageOrderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ReferenceEquals(e.Source, sender) && DataContext is ViewModels.StartPageViewModel model && sender is ListBox list)
                model.SetPagesSelectedForDeletion(list.SelectedItems.Cast<Models.DashboardPage>().ToArray());
        }

        private void OpenCreatePage_Click(object sender, RoutedEventArgs e) => CreatePagePopup.IsOpen = true;

        private void OpenCreatePageButton_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!(bool)e.NewValue && CreatePagePopup != null) CreatePagePopup.IsOpen = false;
        }

        private void CreatePagePopup_Opened(object sender, EventArgs e)
        {
            CreatePageNameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
            PageStartPicker.GetBindingExpression(ComboBox.SelectedItemProperty)?.UpdateTarget();
            CreatePageNameBox.Focus();
            CreatePageNameBox.SelectAll();
        }

        private void CreatePage_Click(object sender, RoutedEventArgs e)
        {
            CreatePageNameBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            PageStartPicker.GetBindingExpression(ComboBox.SelectedItemProperty)?.UpdateSource();
            CloseCreatePage_Click(sender, e);
        }

        private void CloseCreatePage_Click(object sender, RoutedEventArgs e)
        {
            CreatePagePopup.IsOpen = false;
            OpenCreatePageButton.Focus();
        }

        private void CreatePagePopup_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || PageStartPicker.IsDropDownOpen) return;
            CloseCreatePage_Click(sender, e);
            e.Handled = true;
        }
        private void SavedProfiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is LandingPage.ViewModels.StartPageViewModel model && sender is ListBox list)
                model.SetSelectedProfiles(list.SelectedItems.Cast<LandingPage.Models.DashboardProfile>().ToArray());
        }
        private void CloseProfiles_Click(object sender, RoutedEventArgs e) => CloseProfiles();
        private void ProfilesOverlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { CloseProfiles(); e.Handled = true; }
        }
        private void ProfilesOverlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == ProfilesOverlay) { CloseProfiles(); e.Handled = true; }
        }

        private IInputElement appearancePreviousFocus;

        // Step 25.8 (owner report: slow start): building the Appearance editor took seconds and blocked Playnite every time
        // StartPage opened, although it is hidden until Edit Mode > Appearance. It is now created on first use; the name
        // "AppearanceEditor" is registered so FindName keeps working once it exists.
        private PanelAppearanceView appearanceEditor;
        internal bool HasAppearanceEditor => appearanceEditor != null;
        internal PanelAppearanceView AppearanceEditor
        {
            get
            {
                if (appearanceEditor != null) return appearanceEditor;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                appearanceEditor = new PanelAppearanceView();
                Grid.SetRow(appearanceEditor, 1);
                appearanceEditor.Done += CloseAppearance_Click;
                AppearanceEditorHost.Children.Add(appearanceEditor);
                RegisterName("AppearanceEditor", appearanceEditor);
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Appearance editor created on first use: {watch.ElapsedMilliseconds} ms.");
                return appearanceEditor;
            }
        }

        internal void ShowAppearance(ViewModels.Layout.GridNodeViewModel model)
        {
            if (UseSettingsCenter && !settingsCenterSwitching && model?.GridNode?.ViewProperties != null && DataContext is ViewModels.StartPageViewModel dashboard)
            {
                ShowSettingsCenter(SettingsCenterEntry.Widget(dashboard.SelectedPage, model.GridNode.ViewProperties)); return;
            }
            ShowAppearanceCore(model);
        }
        private void ShowAppearanceCore(ViewModels.Layout.GridNodeViewModel model)
        {
            appearancePreviousFocus = Keyboard.FocusedElement;
            if (PanelPropertiesOverlay.Visibility == Visibility.Visible) ClosePanelProperties();
            BeginEditorSession();
            AppearanceEditor.DataContext = model;
            AppearanceOverlay.Visibility = Visibility.Visible;
            AppearanceOverlay.Focus();
        }

        internal void BeginFeaturedSectionEditing(LandingPage.Settings.FeaturedGameSettings settings)
        {
            if (DataContext is ViewModels.StartPageViewModel model) model.RootNodeViewModel.EditModeEnabled = true;
            settings.EditSectionLayout = true;
            CloseAppearance();
            FindFeaturedSectionEditor(this,settings)?.FocusSectionEditor();
        }
        private static FeaturedGameView FindFeaturedSectionEditor(DependencyObject root, LandingPage.Settings.FeaturedGameSettings settings)
        {
            if (root is FeaturedGameView featured && ReferenceEquals(featured.Settings,settings)) return featured;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
            {
                var found = FindFeaturedSectionEditor(VisualTreeHelper.GetChild(root,i),settings);
                if (found != null) return found;
            }
            return null;
        }
        private void CloseAppearance()
        {
            // Move focus first so the last edited color/text field commits its binding.
            var wasOpen = AppearanceOverlay.Visibility == Visibility.Visible;
            AppearanceOverlay.Focus();
            AppearanceOverlay.Visibility = Visibility.Collapsed;
            if (appearanceEditor != null) appearanceEditor.DataContext = null;
            if (wasOpen) EndEditorSession();
            if (appearancePreviousFocus != null) Keyboard.Focus(appearancePreviousFocus);
            appearancePreviousFocus = null;
            if (wasOpen) EditorClosedBySettingsUser();
        }

        private void CloseAppearance_Click(object sender, RoutedEventArgs e) => CloseAppearance();

        private void AppearanceOverlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                CloseAppearance();
                e.Handled = true;
            }
        }

        private void AppearanceOverlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == AppearanceOverlay)
            {
                CloseAppearance();
                e.Handled = true;
            }
        }

        private readonly List<WeakReference> notificationAnchors = new List<WeakReference>();
        private WeakReference notificationAnchor;

        internal void RegisterNotificationAnchor(FrameworkElement anchor)
        {
            notificationAnchors.RemoveAll(reference => !(reference.Target is FrameworkElement element) || !element.IsLoaded || ReferenceEquals(element, anchor));
            notificationAnchors.Add(new WeakReference(anchor));
            PositionNotifications();
        }

        internal void ToggleNotificationsAt(FrameworkElement anchor)
        {
            notificationAnchor = new WeakReference(anchor);
            PositionNotifications();
            (DataContext as ViewModels.StartPageViewModel)?.ToggleNotificationsCommand.Execute(null);
        }

        private void PositionNotifications()
        {
            if (!IsLoaded || NotificationGrid.Visibility != Visibility.Visible) return;
            var anchor = notificationAnchor?.Target as FrameworkElement;
            if (anchor == null || !anchor.IsLoaded || !anchor.IsVisible)
                anchor = notificationAnchors.Select(reference => reference.Target as FrameworkElement)
                    .FirstOrDefault(element => element?.IsLoaded == true && element.IsVisible);
            if (anchor == null) return;
            try
            {
                var point = anchor.TranslatePoint(new Point(0, anchor.ActualHeight), this);
                const double edgePadding = 8;
                var width = Math.Min(380, Math.Max(0, ActualWidth - 2 * edgePadding));
                var centeredX = point.X + anchor.ActualWidth / 2 - width / 2;
                var x = Math.Max(edgePadding, Math.Min(centeredX, ActualWidth - width - edgePadding));
                var y = Math.Max(0, point.Y + 6);
                var margin = new Thickness(x, y, 0, 0);
                if (NotificationGrid.Margin != margin) NotificationGrid.Margin = margin;
                if (NotificationGrid.Width != width) NotificationGrid.Width = width;
                var height = Math.Max(0, ActualHeight - y - 8);
                if (NotificationGrid.MaxHeight != height) NotificationGrid.MaxHeight = height;
                var listHeight = Math.Min(300, Math.Max(0, height - 130));
                if (NotificationItemsControl.MaxHeight != listHeight) NotificationItemsControl.MaxHeight = listHeight;
            }
            catch (InvalidOperationException) { } // Anchor is detaching during a page change.
        }

        private void ToggleNotifications_Click(object sender, RoutedEventArgs e)
        {
            (DataContext as ViewModels.StartPageViewModel)?.ToggleNotificationsCommand.Execute(null);
        }

        // The notifications flyout behaves like a flyout: a click anywhere outside it (and outside the buttons that
        // toggle it, which toggle it themselves) closes it.
        private Window notificationClickWindow;
        private MouseButtonEventHandler notificationClickHandler;

        private void WatchNotificationClicks(bool watch)
        {
            if (notificationClickWindow != null && notificationClickHandler != null)
                notificationClickWindow.RemoveHandler(PreviewMouseDownEvent, notificationClickHandler);
            notificationClickWindow = null;
            if (!watch) return;
            notificationClickWindow = Window.GetWindow(this);
            if (notificationClickWindow == null) return;
            if (notificationClickHandler == null) notificationClickHandler = NotificationWindowMouseDown;
            notificationClickWindow.AddHandler(PreviewMouseDownEvent, notificationClickHandler, true);
        }

        private void NotificationWindowMouseDown(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            if (IsWithin(source, NotificationGrid)) return;
            if (notificationAnchors.Any(reference => IsWithin(source, reference.Target as DependencyObject))) return;
            if (IsWithin(source, notificationAnchor?.Target as DependencyObject)) return;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (DataContext is ViewModels.StartPageViewModel model && model.NotificationsOpen) model.NotificationsOpen = false;
            }));
        }

        private static bool IsWithin(DependencyObject node, DependencyObject container)
        {
            if (node == null || container == null) return false;
            for (var current = node; current != null; current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
                if (ReferenceEquals(current, container)) return true;
            return false;
        }
    }
}
