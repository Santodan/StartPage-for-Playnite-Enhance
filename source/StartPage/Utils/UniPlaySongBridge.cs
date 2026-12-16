using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Threading;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Step 25.10: UniPlaySong pauses its music for trailers it can find in Playnite (MediaElements). StartPage plays its
    // GIFs and videos with MediaPlayer, which UniPlaySong cannot see, so its music and a StartPage video's sound played
    // together. While any StartPage video is audible, StartPage sets UniPlaySong's public ThemeOverlayActive setting
    // (the flag themes use for their own video overlays) and clears it again afterwards. Only a flag StartPage set itself
    // is cleared. Nothing happens when UniPlaySong is not installed.
    public static class UniPlaySongBridge
    {
        private static readonly HashSet<object> audible = new HashSet<object>();
        private static bool owned;
        private static DispatcherTimer release;

        public static Func<ExtensionIntegrationSettings> OptionsSource = () => LandingPageExtension.Instance?.Settings?.Extensions;
        // Test hook: reads and writes UniPlaySong's ThemeOverlayActive (null when it is not installed).
        public static Func<bool?> ReadFlag = () => FlagProperty(out var target)?.GetValue(target) as bool?;
        public static Action<bool> WriteFlag = value => { var property = FlagProperty(out var target); if (property != null && property.CanWrite) property.SetValue(target,value); };

        public static bool HoldsMusic => owned;
        public static int AudibleCount => audible.Count;

        // Called by every StartPage media player when it starts or stops being audible.
        public static void SetAudible(object player,bool isAudible)
        {
            if (player == null) return;
            var changed = isAudible ? audible.Add(player) : audible.Remove(player);
            if (changed) Update();
        }

        public static void Update()
        {
            try
            {
                var options = OptionsSource?.Invoke();
                var want = audible.Count > 0 && options?.PauseUniPlaySongForVideos != false;
                if (want)
                {
                    release?.Stop();
                    if (owned) return;
                    var current = ReadFlag?.Invoke();
                    if (current == null || current == true) return; // not installed, or a theme already paused it
                    WriteFlag?.Invoke(true); owned = true;
                    LandingPageExtension.logger?.Debug("UniPlaySong music paused for a StartPage video with sound.");
                    return;
                }
                if (!owned) return;
                var delay = options?.UniPlaySongResumeDelayMs ?? 0;
                if (delay <= 0) { Release(); return; }
                if (release == null)
                {
                    release = new DispatcherTimer(DispatcherPriority.Background,System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher);
                    release.Tick += (sender,args) => { release.Stop(); if (audible.Count == 0 || OptionsSource?.Invoke()?.PauseUniPlaySongForVideos == false) Release(); };
                }
                release.Interval = TimeSpan.FromMilliseconds(delay); release.Stop(); release.Start();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Pausing UniPlaySong failed."); }
        }

        // Gives the music back (also when StartPage closes).
        public static void Release()
        {
            release?.Stop();
            if (!owned) return;
            owned = false;
            try { WriteFlag?.Invoke(false); LandingPageExtension.logger?.Debug("UniPlaySong music resumed."); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Resuming UniPlaySong failed."); }
        }

        public static void Reset() { release?.Stop(); audible.Clear(); owned = false; }

        // Whether this volume counts as sound.
        public static bool IsAudible(bool muted,double volume) => !muted && volume > (OptionsSource?.Invoke()?.UniPlaySongMinimumVolume ?? .02);

        private static PropertyInfo FlagProperty(out object target)
        {
            target = null;
            var plugin = ExtensionCatalog.Plugin(ExtensionCatalog.UniPlaySongId); if (plugin == null) return null;
            target = plugin.GetType().GetProperty("Settings",BindingFlags.Public | BindingFlags.Instance)?.GetValue(plugin);
            return target?.GetType().GetProperty("ThemeOverlayActive",BindingFlags.Public | BindingFlags.Instance);
        }
    }
}
