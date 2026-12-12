using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LandingPage.Controls;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Shows an IntroPresenter as an adorner over a target element: the Playnite window root (whole window,
    // sidebar and top bar included) or the StartPage view (StartPage area only). One intro plays at a time.
    public static class IntroHost
    {
        public static IntroPresenter Current { get; private set; }
        // Number of intros that started covering the screen this session (diagnostics and tests: a short intro can
        // start and end within a slow page switch, so checking Current afterwards would miss it).
        public static int StartedCount { get; private set; }
        // True while an intro covers the screen; false once it starts its exit so a dashboard reveal can run beneath.
        public static bool IsPlaying => (Current != null && Current.IsPlaying && !Current.IsExiting) || LaunchIntro.IsCovering;
        // Session bookkeeping for "once per session" intros.
        public static bool GlobalPlayed { get; set; }
        public static readonly HashSet<Guid> PagesPlayed = new HashSet<Guid>();
        public static void ResetSession() { GlobalPlayed = false; PagesPlayed.Clear(); }

        public static Window MainWindow()
        {
            var app = Application.Current; if (app == null) return null;
            foreach (Window window in app.Windows) if (window.Name == "WindowMain") return window;
            return app.MainWindow;
        }

        // Step 25.8: whether the window can be seen (shown and not minimized).
        public static bool IsShown(Window window) => window != null && window.IsVisible && window.WindowState != WindowState.Minimized;

        // Completes once the window is shown and not minimized (at once when it already is).
        public static Task WaitUntilShownAsync(Window window)
        {
            var shown = new TaskCompletionSource<bool>();
            if (window == null || IsShown(window)) { shown.TrySetResult(true); return shown.Task; }
            DependencyPropertyChangedEventHandler visible = null; EventHandler state = null;
            Action check = () =>
            {
                if (!IsShown(window)) return;
                window.IsVisibleChanged -= visible; window.StateChanged -= state;
                // Let the window lay itself out before covering it.
                window.Dispatcher.BeginInvoke(new Action(() => shown.TrySetResult(true)),System.Windows.Threading.DispatcherPriority.Loaded);
            };
            visible = (sender,args) => check(); state = (sender,args) => check();
            window.IsVisibleChanged += visible; window.StateChanged += state;
            return shown.Task;
        }

        // The element an intro covers for the chosen coverage. StartPage area needs the StartPage view.
        public static FrameworkElement Target(IntroCoverage coverage,FrameworkElement startPage)
        {
            if (coverage == IntroCoverage.StartPageArea) return startPage != null && startPage.IsLoaded ? startPage : null;
            var window = startPage != null ? Window.GetWindow(startPage) ?? MainWindow() : MainWindow();
            return window?.Content as FrameworkElement;
        }

        // `holdUntil` (optional) keeps the intro up after its length until it returns true (bounded by the maximum).
        public static async Task<bool> PlayAsync(FrameworkElement target,StartupIntroSettings options,Func<bool> dashboardReady,Func<bool> holdUntil = null)
        {
            if (Current != null || target == null || options == null || !options.Enabled) return false;
            var presenter = new IntroPresenter();
            var window = Window.GetWindow(target);
            // Step 25.6: the whole window is covered from Playnite's root grid (where the shared background lives), so the
            // sidebar and top bar are covered too; themes keep their own adorner layer inside the content area only.
            Grid windowHost = null; AdornerLayer layer = null; IntroAdorner adorner = null;
            // Only when the caller asked for the whole window (Target(PlayniteWindow) returns the window's content).
            if (options.Coverage == IntroCoverage.PlayniteWindow && window != null && ReferenceEquals(target,window.Content))
            {
                var root = PlayniteWindowArea.RootGrid(window);
                if (root != null)
                {
                    windowHost = new Grid { Margin = PlayniteWindowArea.Exclusions(root,!options.CoverSidebar,!options.CoverTopBar) };
                    windowHost.Children.Add(presenter);
                    if (!PlayniteWindowArea.Mount(window,windowHost)) windowHost = null;
                }
            }
            if (windowHost == null)
            {
                layer = AdornerLayer.GetAdornerLayer(target);
                if (layer == null) return false;
                adorner = new IntroAdorner(target,presenter);
            }
            LastHost = (FrameworkElement)windowHost ?? target;
            KeyEventHandler keys = (sender,args) => { if (options.SkipOnInput && presenter.IsPlaying) { presenter.Skip(); args.Handled = true; } };
            Current = presenter; ++StartedCount;
            if (adorner != null) layer.Add(adorner);
            if (window != null) window.PreviewKeyDown += keys;
            try
            {
                var played = await presenter.PlayAsync(options,dashboardReady,holdUntil);
                ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                    $"Startup intro: played={played}; media={presenter.PlayedMedia ?? "(none)"}; coverage={options.Coverage}; length={options.Length}; elapsed={presenter.Elapsed.TotalMilliseconds:0} ms; skipped={presenter.WasSkipped}.");
                return played;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Startup intro failed; continuing without it."); return false; }
            finally
            {
                if (window != null) window.PreviewKeyDown -= keys;
                if (adorner != null) layer.Remove(adorner);
                if (windowHost != null) { windowHost.Children.Clear(); (windowHost.Parent as Panel)?.Children.Remove(windowHost); }
                if (ReferenceEquals(Current,presenter)) Current = null;
            }
        }

        public static void SkipCurrent() => Current?.Skip();
        // The element the last intro was drawn in (tests: the window host or the adorned target).
        public static FrameworkElement LastHost { get; private set; }

        private sealed class IntroAdorner : Adorner
        {
            private readonly VisualCollection children;
            private readonly IntroPresenter presenter;
            public IntroAdorner(UIElement adorned,IntroPresenter presenter) : base(adorned)
            {
                this.presenter = presenter; children = new VisualCollection(this) { presenter };
                IsHitTestVisible = true;
            }
            protected override int VisualChildrenCount => children.Count;
            protected override Visual GetVisualChild(int index) => children[index];
            protected override Size MeasureOverride(Size constraint) { presenter.Measure(AdornedElement.RenderSize); return AdornedElement.RenderSize; }
            protected override Size ArrangeOverride(Size finalSize) { presenter.Arrange(new Rect(finalSize)); return finalSize; }
        }
    }
}
