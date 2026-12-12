using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LandingPage.Utils
{
    // Step 25.6: one random image, GIF or video from a folder, shared by backgrounds' siblings (intros, transitions, the
    // Image widget and the divider). The previous pick from the same folder is skipped when the folder has other files,
    // so each reload shows something different.
    public static class MediaFolder
    {
        private static readonly Dictionary<string,string> lastPicks = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Random shared = new Random();

        public static List<string> Files(string folder,bool subfolders = false)
        {
            try
            {
                folder = Environment.ExpandEnvironmentVariables(folder ?? string.Empty).Trim();
                if (folder.Length == 0 || !Directory.Exists(folder)) return new List<string>();
                return Directory.EnumerateFiles(folder,"*",subfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                    .Where(BackgroundMediaFiles.IsSupportedFile).OrderBy(file => file,StringComparer.OrdinalIgnoreCase).Take(5000).ToList();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException)
            { return new List<string>(); }
        }

        // Step 25.7: a random existing, supported file from a chosen list, never the same as the previous pick from the same
        // list when the list has others. Null when none of the files exists.
        public static string PickRandomFrom(IEnumerable<string> list,Random random = null)
        {
            var files = (list ?? Enumerable.Empty<string>()).Select(file => Environment.ExpandEnvironmentVariables(file ?? string.Empty).Trim())
                .Where(file => { try { return file.Length > 0 && File.Exists(file) && BackgroundMediaFiles.IsSupportedFile(file); } catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException) { return false; } })
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (files.Count == 0) return null;
            var key = "list:" + string.Join("|",files);
            lock (lastPicks)
            {
                lastPicks.TryGetValue(key,out var last);
                var choices = files.Count > 1 && last != null ? files.Where(file => !string.Equals(file,last,StringComparison.OrdinalIgnoreCase)).ToList() : files;
                if (choices.Count == 0) choices = files;
                var pick = choices[(random ?? shared).Next(choices.Count)];
                lastPicks[key] = pick;
                return pick;
            }
        }

        // Null when the folder has no supported files.
        public static string PickRandom(string folder,bool subfolders = false,Random random = null)
        {
            var files = Files(folder,subfolders);
            if (files.Count == 0) return null;
            lock (lastPicks)
            {
                lastPicks.TryGetValue(folder ?? string.Empty,out var last);
                var choices = files.Count > 1 && last != null ? files.Where(file => !string.Equals(file,last,StringComparison.OrdinalIgnoreCase)).ToList() : files;
                if (choices.Count == 0) choices = files;
                var pick = choices[(random ?? shared).Next(choices.Count)];
                lastPicks[folder ?? string.Empty] = pick;
                return pick;
            }
        }
    }
}
