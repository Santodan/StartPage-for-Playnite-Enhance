using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Playnite.SDK.Data;

namespace LandingPage.Utils
{
    // Step 25.18: writes config.json. Playnite's own SavePluginSettings writes straight over the file (an interrupted write
    // leaves half a file), always indented, also when nothing changed, and throws into the caller. Here the text goes to a
    // temporary file that then takes the place of the old one, which stays as config.json.bak and is used when the settings
    // cannot be read (Recover).
    public static class SettingsStore
    {
        public const string FileName = "config.json", BackupExtension = ".bak";
        public static int Writes { get; private set; }
        private static string savedPath, savedHash;
        private static DateTime savedAt;

        public static string PathFor(LandingPageExtension plugin) => Path.Combine(plugin.PlayniteApi.Paths.ExtensionsDataPath, plugin.Id.ToString(), FileName);

        // False when the settings could not be written; the reason is in the log.
        public static bool Save(string path, LandingPageSettings settings)
        {
            if (settings == null) return false;
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(Serialization.ToJson(settings, false));
                if (bytes.Length == 0) return false;
                string hash; using (var sha = SHA256.Create()) hash = Convert.ToBase64String(sha.ComputeHash(bytes));
                if (hash == savedHash && path == savedPath && File.Exists(path) && File.GetLastWriteTimeUtc(path) == savedAt) return true;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temp = path + ".tmp";
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (!File.Exists(path)) File.Move(temp, path);
                else
                {
                    try { File.Replace(temp, path, path + BackupExtension, true); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException)
                    {
                        // Some drives and sync tools refuse the swap; the finished text is still in the temporary file.
                        if (File.Exists(path)) File.Copy(path, path + BackupExtension, true);
                        File.Copy(temp, path, true); File.Delete(temp);
                    }
                }
                savedPath = path; savedHash = hash; savedAt = File.GetLastWriteTimeUtc(path); Writes++;
                return true;
            }
            catch (Exception ex) { savedHash = null; LandingPageExtension.logger?.Error(ex, "Saving the StartPage settings failed."); return false; }
        }

        // Unreadable or empty settings: keeps the file aside and loads the settings from before the last save.
        // Null when there is no usable backup. asideTo = where the unreadable file went.
        public static LandingPageSettings Recover(string path, out string asideTo)
        {
            asideTo = null;
            try
            {
                var target = Path.Combine(Path.GetDirectoryName(path), $"config_{DateTime.Now:yyyy_MM_dd-HH_mm_ss}.json");
                File.Move(path, target); asideTo = target;
                LandingPageExtension.logger?.Info($"Moved unreadable settings from '{path}' to '{target}'");
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "The unreadable settings file could not be moved."); }
            var backup = path + BackupExtension;
            if (!File.Exists(backup)) return null;
            try
            {
                var settings = Serialization.FromJsonFile<LandingPageSettings>(backup);
                if (settings != null) LandingPageExtension.logger?.Info("StartPage settings restored from " + backup);
                return settings;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "The settings backup could not be read either."); return null; }
        }
    }
}
