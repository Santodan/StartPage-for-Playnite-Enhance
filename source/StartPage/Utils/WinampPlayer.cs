using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Step 25.10: classic Winamp 5.x (and WACUP, which keeps its window) does not publish to Windows' media controls. It
    // is read through its documented window messages: the playing state and position (WM_USER IPC_ISPLAYING,
    // IPC_GETOUTPUTTIME), the title from its window caption ("12. Artist - Title - Winamp") and the buttons as WM_COMMAND.
    public static class WinampPlayer
    {
        private const uint WM_USER = 0x0400, WM_COMMAND = 0x0111, SMTO_ABORTIFHUNG = 0x0002;
        private const int IPC_ISPLAYING = 104, IPC_GETOUTPUTTIME = 105;
        private const int ButtonPrevious = 40044, ButtonPlay = 40045, ButtonPause = 40046, ButtonNext = 40048;

        // Test hooks.
        public static Func<IntPtr> FindWindowHook = () => FindWindow("Winamp v1.x",null);
        public static Func<IntPtr,int,int,int> Query = (window,wParam,message) => Send(window,WM_USER,wParam,message);

        public static NowPlayingState Read()
        {
            try
            {
                var window = FindWindowHook?.Invoke() ?? IntPtr.Zero; if (window == IntPtr.Zero) return new NowPlayingState { Kind = MusicSourceKind.Winamp, SourceName = "Winamp" };
                var playing = Query(window,0,IPC_ISPLAYING);
                var parsed = ParseCaption(Caption(window));
                var state = new NowPlayingState
                {
                    Available = true, Kind = MusicSourceKind.Winamp, SourceName = "Winamp",
                    Title = parsed.Item2, Artist = parsed.Item1, IsPlaying = playing == 1, IsPaused = playing == 3, CanPrevious = true, CanNext = true,
                };
                if (playing != 0)
                {
                    var position = Query(window,0,IPC_GETOUTPUTTIME); var length = Query(window,1,IPC_GETOUTPUTTIME);
                    if (length > 0) { state.Duration = TimeSpan.FromSeconds(length); state.Position = TimeSpan.FromMilliseconds(Math.Max(0,position)); }
                }
                else state.Title = parsed.Item2; // stopped: keep the title, nothing playing
                return state;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Reading Winamp failed."); return new NowPlayingState { Kind = MusicSourceKind.Winamp, SourceName = "Winamp" }; }
        }

        public static bool TogglePlay()
        {
            var window = FindWindowHook?.Invoke() ?? IntPtr.Zero; if (window == IntPtr.Zero) return false;
            var playing = Query(window,0,IPC_ISPLAYING);
            Command(window,playing == 1 || playing == 3 ? ButtonPause : ButtonPlay); // Pause toggles pause and resume
            return true;
        }
        public static bool Next() { var window = FindWindowHook?.Invoke() ?? IntPtr.Zero; if (window == IntPtr.Zero) return false; Command(window,ButtonNext); return true; }
        public static bool Previous() { var window = FindWindowHook?.Invoke() ?? IntPtr.Zero; if (window == IntPtr.Zero) return false; Command(window,ButtonPrevious); return true; }

        private static readonly Regex number = new Regex(@"^\s*\d+\.\s*",RegexOptions.Compiled);
        private static readonly Regex suffix = new Regex(@"\s*-\s*Winamp(\s*\[[^\]]*\])?\s*$|\s*\[(Paused|Stopped)\]\s*$",RegexOptions.Compiled | RegexOptions.IgnoreCase);
        // (artist, title) from Winamp's caption; artist is null when the caption has no " - ".
        public static Tuple<string,string> ParseCaption(string caption)
        {
            var text = (caption ?? string.Empty).Trim();
            for (var i = 0; i < 3; i++) text = suffix.Replace(text,string.Empty).Trim();
            text = number.Replace(text,string.Empty).Trim();
            if (string.IsNullOrEmpty(text) || text.Equals("Winamp",StringComparison.OrdinalIgnoreCase)) return Tuple.Create<string,string>(null,null);
            var split = text.IndexOf(" - ",StringComparison.Ordinal);
            return split > 0 ? Tuple.Create(text.Substring(0,split).Trim(),text.Substring(split + 3).Trim()) : Tuple.Create<string,string>(null,text);
        }

        private static string Caption(IntPtr window) { var text = new StringBuilder(512); GetWindowText(window,text,text.Capacity); return text.ToString(); }
        private static void Command(IntPtr window,int id) { PostMessage(window,WM_COMMAND,(IntPtr)id,IntPtr.Zero); }
        private static int Send(IntPtr window,uint message,int wParam,int lParam)
        {
            return SendMessageTimeout(window,message,(IntPtr)wParam,(IntPtr)lParam,SMTO_ABORTIFHUNG,300,out var result) == IntPtr.Zero ? 0 : (int)result.ToInt64();
        }

        [DllImport("user32.dll",CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string className,string windowName);
        [DllImport("user32.dll",CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window,StringBuilder text,int max);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window,uint message,IntPtr wParam,IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr window,uint message,IntPtr wParam,IntPtr lParam,uint flags,uint timeout,out IntPtr result);
    }
}
