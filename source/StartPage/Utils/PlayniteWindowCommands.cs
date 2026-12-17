using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace LandingPage.Utils
{
    // Step 25.11 (owner request): the Toolbar widget's window buttons, to replace the caption strip's (see PlayniteChrome).
    // Minimize, maximize/restore and close act on Playnite's window like its own buttons do (close follows Playnite's
    // "close to the tray" setting); Exit shuts Playnite down through its own Exit command (the tray menu's).
    public static class PlayniteWindowCommands
    {
        public static void Run(string id,Window window)
        {
            window = window ?? PlayniteWindowArea.MainWindow();
            try
            {
                switch (id)
                {
                    case "window.minimize": if (window != null) SystemCommands.MinimizeWindow(window); break;
                    case "window.maximize":
                        if (window == null) break;
                        if (window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(window); else SystemCommands.MaximizeWindow(window);
                        break;
                    case "window.close": if (window != null) SystemCommands.CloseWindow(window); break;
                    case "app.exit": Exit(window); break;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,$"Toolbar window button '{id}' failed."); }
        }

        // Playnite's own Exit (DesktopAppViewModel.ShutdownCommand), so it saves and closes as from the tray menu. Without it
        // (an unknown Playnite version), PlayniteApplication.Current.Quit(), else the window is closed.
        public static void Exit(Window window)
        {
            var main = PlayniteWindowArea.MainWindow() ?? window;
            if (Controls.NativeToolbarCatalog.ReadMember(main?.DataContext,"ShutdownCommand") is ICommand shutdown && shutdown.CanExecute(null)) { shutdown.Execute(null); return; }
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => { try { return assembly.GetType("Playnite.PlayniteApplication",false); } catch (Exception) { return null; } }).FirstOrDefault(found => found != null);
            var application = type?.GetProperty("Current",System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
            var quit = application?.GetType().GetMethod("Quit",Type.EmptyTypes);
            if (quit != null) { quit.Invoke(application,null); return; }
            if (main != null) SystemCommands.CloseWindow(main);
        }
    }
}
