using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Step 25.10: what plays in Windows' media controls (System Media Transport Controls: the panel next to the volume
    // overlay and the media keys). foobar2000 2.x, MusicBee, the Spotify and Apple Music apps, Tidal, Deezer, VLC, Media
    // Player and browsers (YouTube, YouTube Music, SoundCloud, Spotify web) publish there. Read with WinRT through
    // reflection, so StartPage needs no extra references; Windows 10 1809 or later. Calls block, so callers run them off
    // the UI thread.
    public static class WindowsMediaSessions
    {
        private const string ManagerType = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType=WindowsRuntime";
        private static object manager;
        private static MethodInfo asTask;
        private static MethodInfo asStream;
        private static bool unavailable;
        private static readonly Dictionary<string,byte[]> artCache = new Dictionary<string,byte[]>();

        public static bool IsAvailable { get { try { return Manager() != null; } catch (Exception) { return false; } } }

        // The sessions Windows lists, the current one (Windows' choice) first.
        public static List<NowPlayingState> ReadAll(bool withArt = true)
        {
            var result = new List<NowPlayingState>();
            try
            {
                var manager = Manager(); if (manager == null) return result;
                var current = Invoke(manager,"GetCurrentSession");
                var sessions = (Invoke(manager,"GetSessions") as System.Collections.IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                if (current != null) { var id = Prop(current,"SourceAppUserModelId") as string; sessions = sessions.OrderBy(session => (Prop(session,"SourceAppUserModelId") as string) == id ? 0 : 1).ToList(); }
                foreach (var session in sessions)
                {
                    try { var state = Read(session,withArt); if (state != null) result.Add(state); }
                    catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading a Windows media session failed."); }
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading Windows media sessions failed."); }
            return result;
        }

        private static NowPlayingState Read(object session,bool withArt)
        {
            var app = Prop(session,"SourceAppUserModelId") as string ?? string.Empty;
            var properties = CallAsync(session,"TryGetMediaPropertiesAsync");
            var playback = Invoke(session,"GetPlaybackInfo");
            var timeline = Invoke(session,"GetTimelineProperties");
            var controls = playback == null ? null : Prop(playback,"Controls");
            var status = playback == null ? string.Empty : Prop(playback,"PlaybackStatus")?.ToString() ?? string.Empty;
            var state = new NowPlayingState
            {
                Available = true, Kind = MusicSourceKind.WindowsMedia, SourceName = AppName(app), Status = app,
                Title = properties == null ? null : Prop(properties,"Title") as string,
                Artist = properties == null ? null : (Prop(properties,"Artist") as string).NullIfEmpty() ?? (Prop(properties,"AlbumArtist") as string).NullIfEmpty(),
                Album = properties == null ? null : (Prop(properties,"AlbumTitle") as string).NullIfEmpty(),
                IsPlaying = status == "Playing", IsPaused = status == "Paused",
                CanTogglePlay = controls == null || Bool(controls,"IsPlayPauseToggleEnabled") || Bool(controls,"IsPlayEnabled") || Bool(controls,"IsPauseEnabled"),
                CanNext = controls != null && Bool(controls,"IsNextEnabled"), CanPrevious = controls != null && Bool(controls,"IsPreviousEnabled"),
            };
            if (timeline != null)
            {
                var end = Prop(timeline,"EndTime") as TimeSpan? ?? TimeSpan.Zero; var start = Prop(timeline,"StartTime") as TimeSpan? ?? TimeSpan.Zero;
                var position = Prop(timeline,"Position") as TimeSpan? ?? TimeSpan.Zero;
                // The position is reported when it was last updated: add the time since then while playing.
                var updated = Prop(timeline,"LastUpdatedTime") as DateTimeOffset?;
                if (state.IsPlaying && updated.HasValue && updated.Value.Year > 2000) { var since = DateTimeOffset.Now - updated.Value; if (since > TimeSpan.Zero && since < TimeSpan.FromHours(6)) position += since; }
                if (end > start) { state.Duration = end - start; state.Position = position > end - start ? end - start : position; }
            }
            if (withArt && properties != null && !string.IsNullOrEmpty(state.Title))
            {
                var key = app + "|" + state.Artist + "|" + state.Album + "|" + state.Title;
                lock (artCache)
                {
                    if (!artCache.TryGetValue(key,out var bytes)) { bytes = ReadArt(properties); if (artCache.Count > 30) artCache.Clear(); artCache[key] = bytes; }
                    state.ArtBytes = bytes;
                }
            }
            return state;
        }

        // Play/pause, next or previous of the session of `app` (or the current session).
        public static Task<bool> CommandAsync(string app,string command) => Task.Run(() =>
        {
            try
            {
                var manager = Manager(); if (manager == null) return false;
                var sessions = (Invoke(manager,"GetSessions") as System.Collections.IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                var session = sessions.FirstOrDefault(item => string.Equals(Prop(item,"SourceAppUserModelId") as string,app,StringComparison.OrdinalIgnoreCase)) ?? Invoke(manager,"GetCurrentSession");
                if (session == null) return false;
                var method = command == "next" ? "TrySkipNextAsync" : command == "previous" ? "TrySkipPreviousAsync" : "TryTogglePlayPauseAsync";
                return CallAsync(session,method) as bool? ?? false;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Windows media command failed."); return false; }
        });

        // "foobar2000.exe" -> "foobar2000"; "Spotify.exe" -> "Spotify"; "Microsoft.ZuneMusic_8wekyb3d8bbwe!Microsoft.ZuneMusic" ->
        // "Media Player"; "308046B0AF4A39CB" (Firefox) -> "Firefox"; "Chrome" stays.
        public static string AppName(string app)
        {
            if (string.IsNullOrWhiteSpace(app)) return "Windows media";
            var known = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Microsoft.ZuneMusic"] = "Media Player", ["308046B0AF4A39CB"] = "Firefox", ["MSEdge"] = "Edge", ["Chrome"] = "Chrome",
                ["SpotifyAB.SpotifyMusic"] = "Spotify", ["AppleInc.AppleMusicWin"] = "Apple Music", ["MusicBee"] = "MusicBee",
            };
            foreach (var pair in known) if (app.IndexOf(pair.Key,StringComparison.OrdinalIgnoreCase) >= 0) return pair.Value;
            var name = app;
            var bang = name.IndexOf('!'); if (bang > 0) name = name.Substring(bang + 1);
            name = Path.GetFileNameWithoutExtension(name.Replace('\\','/').Split('/').Last());
            var underscore = name.IndexOf('_'); if (underscore > 0) name = name.Substring(0,underscore);
            var dot = name.LastIndexOf('.'); if (dot > 0 && dot < name.Length - 1) name = name.Substring(dot + 1);
            return string.IsNullOrWhiteSpace(name) ? app : name;
        }

        private static string NullIfEmpty(this string value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static object Manager()
        {
            if (manager != null || unavailable) return manager;
            try
            {
                var type = Type.GetType(ManagerType,false); if (type == null) { unavailable = true; return null; }
                var request = type.GetMethod("RequestAsync",BindingFlags.Public | BindingFlags.Static);
                manager = Await(request.Invoke(null,null),request.ReturnType);
                if (manager == null) unavailable = true;
                return manager;
            }
            catch (Exception ex) { unavailable = true; LandingPageExtension.logger?.Debug(ex,"Windows media controls are not available."); return null; }
        }

        // The thumbnail is an interface (IRandomAccessStreamReference): its method comes from the property's declared type.
        private static byte[] ReadArt(object properties)
        {
            try
            {
                var property = properties.GetType().GetProperty("Thumbnail"); var reference = property?.GetValue(properties); if (reference == null) return null;
                var open = property.PropertyType.GetMethod("OpenReadAsync",Type.EmptyTypes); if (open == null) return null;
                var stream = Await(open.Invoke(reference,null),open.ReturnType); if (stream == null) return null;
                if (asStream == null)
                    asStream = WindowsRuntimeAssembly().GetType("System.IO.WindowsRuntimeStreamExtensions").GetMethods()
                        .First(method => method.Name == "AsStreamForRead" && method.GetParameters().Length == 1);
                using (var net = (Stream)asStream.Invoke(null,new[] { stream }))
                using (var copy = new MemoryStream()) { net.CopyTo(copy); return copy.Length > 0 && copy.Length < 20 * 1024 * 1024 ? copy.ToArray() : null; }
            }
            catch (Exception) { return null; }
        }

        private static Assembly WindowsRuntimeAssembly() => Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");

        // Calls an async WinRT method and waits for its result.
        private static object CallAsync(object target,string name)
        {
            var method = target.GetType().GetMethod(name,BindingFlags.Public | BindingFlags.Instance,null,Type.EmptyTypes,null);
            return method == null ? null : Await(method.Invoke(target,null),method.ReturnType);
        }

        // Waits for a WinRT IAsyncOperation<T> (at most 5 s) and returns its result. The operation itself is a bare COM
        // object, so T comes from the declared return type.
        private static object Await(object operation,Type declared)
        {
            if (operation == null || declared == null || !declared.IsGenericType) return null;
            var result = declared.GetGenericArguments()[0];
            if (asTask == null)
                asTask = WindowsRuntimeAssembly().GetType("System.WindowsRuntimeSystemExtensions").GetMethods()
                    .First(method => method.Name == "AsTask" && method.IsGenericMethodDefinition && method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType.Name.StartsWith("IAsyncOperation`1",StringComparison.Ordinal));
            var task = (Task)asTask.MakeGenericMethod(result).Invoke(null,new[] { operation });
            if (!task.Wait(5000)) return null;
            return task.GetType().GetProperty("Result").GetValue(task);
        }

        private static object Invoke(object target,string name) => target.GetType().GetMethod(name,BindingFlags.Public | BindingFlags.Instance,null,Type.EmptyTypes,null)?.Invoke(target,null);
        private static object Prop(object target,string name) => target.GetType().GetProperty(name,BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);
        private static bool Bool(object target,string name) => Prop(target,name) as bool? ?? false;
    }
}
