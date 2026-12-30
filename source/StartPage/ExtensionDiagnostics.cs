using System;

namespace LandingPage
{
    internal static class ExtensionDiagnostics
    {
        private static readonly object gate = new object();
        // Step 25.18: lines are written together by one worker. Each used to open, append to and close the file on the
        // thread that reported it, usually the UI thread, thousands of times a session.
        private static readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>> waiting = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>();
        private static System.Threading.Tasks.Task writer = System.Threading.Tasks.Task.CompletedTask;
        private static bool writerQueued;
        internal static string GetPath(LandingPageExtension plugin) => System.IO.Path.Combine(
            plugin.PlayniteApi.Paths.ExtensionsDataPath, plugin.Id.ToString(), "diagnostics", "startpage-debug.log");
        internal static bool Enabled(LandingPageExtension plugin) => plugin?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics == true;
        // Step 26.2: the topic of a line follows from how it starts; everything else (errors, lifecycle) is always written.
        private static readonly string[] menuLines = { "Menu timing", "Mouse timing", "Shelf hover performance" }, memoryLines = { "Memory:" },
            pageLines = { "Startup timing", "Page switch timing", "Switch start", "Switch complete", "Background applied", "Outgoing widgets", "Destination layout", "Page picture", "Transition ",
                "Dashboard widget", "Dashboard rendered", "Dashboard arranged", "DEBUG | Dashboard switch", "Toolbar render" },
            libraryLines = { "Shelf ", "Shelves ", "Library ", "Shared library", "Recent achievements", "Achievement list" };
        internal static bool Wanted(Settings.DebugLogSettings topics, string message)
        {
            if (topics == null || message == null) return true;
            bool Starts(string[] lines) => System.Array.Exists(lines, line => message.StartsWith(line, StringComparison.Ordinal));
            if (Starts(menuLines)) return topics.Menus;
            if (Starts(memoryLines)) return topics.Memory;
            if (Starts(pageLines)) return topics.Pages;
            return topics.Library || !Starts(libraryLines);
        }
        internal static void Record(LandingPageExtension plugin, string message) => RecordAsync(plugin, message);
        // The task ends once the line is in the file.
        internal static System.Threading.Tasks.Task RecordAsync(LandingPageExtension plugin, string message)
        {
            if (!Enabled(plugin) || !Wanted(plugin.SettingsViewModel.Settings.DebugLog, message)) return System.Threading.Tasks.Task.CompletedTask;
            try
            {
                var path = GetPath(plugin);
                var line = DateTimeOffset.Now.ToString("O") + " | " + message + Environment.NewLine;
                lock (waiting)
                {
                    waiting.Add(new System.Collections.Generic.KeyValuePair<string, string>(path, line));
                    if (!writerQueued)
                    {
                        writerQueued = true;
                        writer = writer.ContinueWith(done => WriteWaiting(), System.Threading.Tasks.TaskScheduler.Default);
                    }
                    return writer;
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("StartPage debug log write failed: " + ex.Message); return System.Threading.Tasks.Task.CompletedTask; }
        }
        // Playnite closes: the last lines are written here.
        internal static void Flush() => WriteWaiting();
        private static void WriteWaiting()
        {
            try
            {
                lock (gate)
                {
                    System.Collections.Generic.KeyValuePair<string, string>[] lines;
                    lock (waiting) { lines = waiting.ToArray(); waiting.Clear(); writerQueued = false; }
                    foreach (var group in System.Linq.Enumerable.GroupBy(lines, line => line.Key, line => line.Value))
                    {
                        var path = group.Key;
                        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                        if (System.IO.File.Exists(path) && new System.IO.FileInfo(path).Length > 4 * 1024 * 1024)
                        {
                            var previous = path + ".previous";
                            if (System.IO.File.Exists(previous)) System.IO.File.Delete(previous);
                            System.IO.File.Move(path, previous);
                        }
                        System.IO.File.AppendAllText(path, string.Concat(group));
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("StartPage debug log write failed: " + ex.Message); }
        }
    }

    internal sealed class ExtensionDebugLogger : Playnite.SDK.ILogger
    {
        private readonly Playnite.SDK.ILogger inner;
        internal ExtensionDebugLogger(Playnite.SDK.ILogger inner) { this.inner = inner; }
        private void Write(string level, Exception error, string message)
        {
            ExtensionDiagnostics.Record(LandingPageExtension.Instance, level + " | " + message
                + (error == null ? string.Empty : Environment.NewLine + error));
        }
        public void Info(string message) { inner.Info(message); Write("INFO", null, message); }
        public void Info(Exception error, string message) { inner.Info(error, message); Write("INFO", error, message); }
        public void Debug(string message) { inner.Debug(message); Write("DEBUG", null, message); }
        public void Debug(Exception error, string message) { inner.Debug(error, message); Write("DEBUG", error, message); }
        public void Warn(string message) { inner.Warn(message); Write("WARN", null, message); }
        public void Warn(Exception error, string message) { inner.Warn(error, message); Write("WARN", error, message); }
        public void Error(string message) { inner.Error(message); Write("ERROR", null, message); }
        public void Error(Exception error, string message) { inner.Error(error, message); Write("ERROR", error, message); }
        public void Trace(string message) { inner.Trace(message); Write("TRACE", null, message); }
        public void Trace(Exception error, string message) { inner.Trace(error, message); Write("TRACE", error, message); }
    }
}
