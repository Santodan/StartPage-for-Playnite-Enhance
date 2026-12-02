using System;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace LandingPage.Utils
{
    // Restarts Playnite through its own application object (PlayniteApplication.Current.Restart(saveSettings)), the same
    // path Playnite uses after changing settings that need a restart, so library and settings are saved first.
    internal static class PlayniteRestart
    {
        internal static MethodInfo FindRestart(out object application)
        {
            application = null;
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly =>
            {
                try { return assembly.GetType("Playnite.PlayniteApplication", false); }
                catch { return null; }
            }).FirstOrDefault(found => found != null);
            if (type == null) return null;
            application = type.GetProperty("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
            return application == null ? null : type.GetMethod("Restart", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(bool) }, null);
        }

        internal static bool IsAvailable => FindRestart(out _) != null;

        // Asks first (when enabled), warns about running games, saves StartPage and restarts Playnite.
        internal static void Request(LandingPageExtension plugin)
        {
            var dialogs = plugin?.PlayniteApi?.Dialogs;
            try
            {
                var restart = FindRestart(out var application);
                if (restart == null)
                {
                    dialogs?.ShowErrorMessage("Playnite could not be restarted from here. Close and start it again instead.", "Restart Playnite");
                    return;
                }
                var running = plugin.PlayniteApi.Database?.Games?.Where(game => game.IsRunning || game.IsLaunching).Select(game => game.Name).ToList();
                if (plugin.Settings?.ConfirmPlayniteRestart != false || running?.Count > 0)
                {
                    var message = "Restart Playnite now?";
                    if (running?.Count > 0) message += "\n\nRunning: " + string.Join(", ", running) + ". Playnite stops tracking their play time until it is back.";
                    if (dialogs != null && dialogs.ShowMessage(message, "Restart Playnite", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                }
                try { plugin.startPageViewModel?.SaveCurrentPage(); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to save the dashboard before restarting Playnite."); }
                LandingPageExtension.logger?.Info("Restarting Playnite from the StartPage toolbar.");
                restart.Invoke(application, new object[] { true });
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex, "Restarting Playnite failed.");
                dialogs?.ShowErrorMessage("Playnite could not be restarted: " + (ex.InnerException ?? ex).Message, "Restart Playnite");
            }
        }
    }
}
