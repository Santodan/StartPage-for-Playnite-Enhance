using System;
using System.Collections.Generic;
using System.Windows;

namespace LandingPage.Utils
{
    // Step 25.10 (owner reports with the Glassnite Desktop theme): StartPage's shared background sits at the back of
    // Playnite's main window. Some themes paint over it:
    // - an opaque whole-window background (Glassnite Desktop: GdWindowBackground, a gradient, dots, the game's picture and a
    //   dim layer; it deliberately does not use Playnite's PART_ background names, so Playnite's settings do not reach it);
    // - a glass pane under every view except the library (Glassnite Desktop: GdViewGlass, window-sized, with a drop shadow
    //   effect and a blurred copy of the background). Under StartPage it is hidden by StartPage's own content anyway, but WPF
    //   runs its effect again whenever something above or below it repaints (animated backgrounds, trailers, scrolling text,
    //   transitions), which cost a lot of performance (owner report), and its tint covered StartPage's shared background.
    // With "Hide the theme's own window background" (on by default): the background layer is hidden while StartPage's shared
    // background shows, the view glass while StartPage is open. Each is given back exactly as it was (a theme's own style
    // triggers keep working), and themes without these layers are not touched.
    public static class ThemeWindowBackground
    {
        // The themes' whole-window background layers StartPage knows (x:Name in the theme's MainWindow).
        public static readonly string[] KnownLayers = { "GdWindowBackground" };
        // The themes' panes under the active view (not the library) that StartPage covers completely.
        public static readonly string[] KnownViewGlass = { "GdViewGlass" };

        // The layer and its own local Visibility (DependencyProperty.UnsetValue when it had none, so style triggers rule).
        private static readonly Dictionary<FrameworkElement,object> hidden = new Dictionary<FrameworkElement,object>();

        public static IReadOnlyList<string> HiddenNames
        {
            get { var names = new List<string>(); foreach (var element in hidden.Keys) names.Add(element.Name); return names; }
        }

        // hide: StartPage's shared background shows and the option is on. hideViewGlass: StartPage's view is open and the
        // option is on.
        public static void Apply(Window window,bool hide,bool hideViewGlass = false)
        {
            Set(window,KnownLayers,hide);
            Set(window,KnownViewGlass,hideViewGlass);
        }

        private static void Set(Window window,string[] names,bool hide)
        {
            foreach (var name in names)
            {
                if (!hide)
                {
                    foreach (var element in new List<FrameworkElement>(hidden.Keys)) if (element.Name == name) Give(element);
                    continue;
                }
                if (window == null) continue;
                FrameworkElement layer;
                try { layer = PlayniteWindowArea.Part(window,name); } catch (Exception) { layer = null; }
                if (layer == null || hidden.ContainsKey(layer)) continue;
                hidden[layer] = layer.ReadLocalValue(UIElement.VisibilityProperty);
                layer.Visibility = Visibility.Hidden;
                LandingPageExtension.logger?.Debug($"Theme layer '{name}' hidden behind StartPage.");
            }
        }

        private static void Give(FrameworkElement element)
        {
            try
            {
                var local = hidden[element];
                if (local == DependencyProperty.UnsetValue) element.ClearValue(UIElement.VisibilityProperty);
                else element.SetValue(UIElement.VisibilityProperty,local);
            }
            catch (Exception) { }
            hidden.Remove(element);
        }

        public static void Restore()
        {
            foreach (var element in new List<FrameworkElement>(hidden.Keys)) Give(element);
        }
    }
}
