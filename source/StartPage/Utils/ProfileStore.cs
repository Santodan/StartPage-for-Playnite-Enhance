using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using LandingPage.Models;
using Newtonsoft.Json;

namespace LandingPage.Utils
{
    // Step 25.10 (owner report: leaving the settings took a very long time): saved dashboard profiles, mostly automatic
    // "Before ..." backups, were stored inside config.json (34 profiles, 43 of its 75 MB). Every open, change check and
    // save of the settings copied, compared and wrote them again. They now live in profiles.json next to the settings,
    // written only when the profile list changes.
    // - Once open, every LandingPageSettings object (also clones and rollbacks) shows this one list, so copying the
    //   settings can neither lose nor duplicate profiles.
    // - config.json stops carrying profiles only after profiles.json was written (Active); if the file cannot be written
    //   or read, profiles stay in config.json as before.
    // - Older configs move their profiles over on the first start; profiles found in config.json that profiles.json does
    //   not have (an older StartPage wrote them) are added.
    // Startup speed (owner report): reading a large profiles.json took over a second of Playnite's start. When there is
    // nothing to move over, Open reads it on a worker thread; whoever needs the profiles first waits for what is left.
    public static class ProfileStore
    {
        public const string FileName = "profiles.json";
        private static bool active;
        private static ObservableCollection<DashboardProfile> profiles;
        private static System.Threading.Tasks.Task<ObservableCollection<DashboardProfile>> loading;
        private static readonly object loadLock = new object();
        public static bool Active { get { FinishLoading(); return active; } private set => active = value; }
        public static ObservableCollection<DashboardProfile> Profiles { get { FinishLoading(); return profiles; } private set => profiles = value; }

        private static void FinishLoading()
        {
            if (System.Threading.Volatile.Read(ref loading) == null) return;
            lock (loadLock)
            {
                if (loading == null) return;
                try { Use(loading.GetAwaiter().GetResult()); LandingPageExtension.logger?.Info($"Dashboard profiles stored in {FilePath}: {profiles.Count}."); }
                catch (Exception ex)
                {
                    LandingPageExtension.logger?.Error(ex,"Dashboard profiles could not be stored separately; they stay in the settings.");
                    active = false; profiles = null; FilePath = null;
                }
                System.Threading.Volatile.Write(ref loading,null);
            }
        }

        private static void Use(ObservableCollection<DashboardProfile> list)
        {
            profiles = list;
            list.CollectionChanged += (s,e) => ScheduleSave();
            active = true;
        }
        public static string FilePath { get; private set; }
        private static bool savePending;

        public static void Open(string folder,ObservableCollection<DashboardProfile> fromConfig)
        {
            Close();
            try
            {
                Directory.CreateDirectory(folder);
                FilePath = Path.Combine(folder,FileName);
                ObservableCollection<DashboardProfile> list;
                var migrate = !File.Exists(FilePath);
                if (migrate) list = new ObservableCollection<DashboardProfile>(fromConfig ?? Enumerable.Empty<DashboardProfile>());
                else if (fromConfig == null || fromConfig.Count == 0)
                {
                    var path = FilePath;
                    loading = System.Threading.Tasks.Task.Run(() => Read(path));
                    return;
                }
                else list = Read(FilePath);
                var added = 0;
                if (!migrate && fromConfig != null)
                    foreach (var profile in fromConfig.Where(item => item != null && list.All(existing => existing.Id != item.Id))) { list.Add(profile); added++; }
                if ((migrate || added > 0) && !Write(list)) { FilePath = null; return; }
                Use(list);
                LandingPageExtension.logger?.Info($"Dashboard profiles stored in {FilePath}: {list.Count} (moved from the settings: {(migrate ? list.Count : added)}).");
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex,"Dashboard profiles could not be stored separately; they stay in the settings.");
                Close();
            }
        }

        public static void Close() { lock (loadLock) loading = null; Active = false; Profiles = null; FilePath = null; savePending = false; changed = false; }

        // Saves after the current change finished (several changes in a row write once).
        private static void ScheduleSave()
        {
            changed = true;
            if (savePending) return; savePending = true;
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher == null) { savePending = false; SaveNow(); return; }
            dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(() => { savePending = false; SaveNow(); }));
        }

        private static bool changed;
        public static bool SaveNow()
        {
            if (!Active || Profiles == null) return false;
            changed = !Write(Profiles); return !changed;
        }
        // Playnite closes: only a save that is still waiting.
        public static void Flush() { if (changed) SaveNow(); }

        // Step 25.18: a damaged or empty file is kept aside and the profiles from before the last save are used.
        private static ObservableCollection<DashboardProfile> Read(string path)
        {
            foreach (var file in new[] { path, path + ".bak" }.Where(File.Exists))
            {
                try
                {
                    var list = JsonConvert.DeserializeObject<ObservableCollection<DashboardProfile>>(File.ReadAllText(file),DashboardProfiles.JsonSettings());
                    if (list != null)
                    {
                        if (file != path) { File.Copy(path,path + ".unreadable",true); LandingPageExtension.logger?.Warn("The dashboard profiles could not be read; restored " + file); }
                        return list;
                    }
                }
                catch (JsonException ex) { LandingPageExtension.logger?.Error(ex,"Dashboard profiles could not be read: " + file); }
            }
            throw new InvalidDataException("The dashboard profile file could not be read.");
        }

        private static bool Write(ObservableCollection<DashboardProfile> list)
        {
            if (string.IsNullOrEmpty(FilePath)) return false;
            try
            {
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp,JsonConvert.SerializeObject(list,DashboardProfiles.JsonSettings()));
                if (File.Exists(FilePath)) File.Replace(temp,FilePath,FilePath + ".bak",true); else File.Move(temp,FilePath);
                return true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex,"Saving the dashboard profiles failed."); return false; }
        }
    }
}
