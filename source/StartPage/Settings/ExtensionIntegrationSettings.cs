using System;

namespace LandingPage.Settings
{
    // Step 25.10: options for working together with other extensions (extension settings > Extensions). Splash Plus
    // has its own class (GameLaunchSettings).
    public sealed class ExtensionIntegrationSettings : ObservableObjectExt
    {
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));

        // UniPlaySong: pause its music while a StartPage video with sound plays (it cannot see StartPage's players).
        private bool pauseUniPlaySongForVideos = true;
        public bool PauseUniPlaySongForVideos { get => pauseUniPlaySongForVideos; set => SetValue(ref pauseUniPlaySongForVideos,value); }
        // Waits this long after the last StartPage sound stops before the music comes back (no stutter between a page
        // transition and the next page's video).
        private int uniPlaySongResumeDelayMs = 600;
        public int UniPlaySongResumeDelayMs { get => uniPlaySongResumeDelayMs; set => SetValue(ref uniPlaySongResumeDelayMs,Limit(value,0,10000)); }
        // Only videos at least this loud count as sound (0 to 1).
        private double uniPlaySongMinimumVolume = .02;
        public double UniPlaySongMinimumVolume { get => uniPlaySongMinimumVolume; set => SetValue(ref uniPlaySongMinimumVolume,double.IsNaN(value) ? .02 : Math.Max(0,Math.Min(1,value))); }

        public void ResetUniPlaySong() { PauseUniPlaySongForVideos = true; UniPlaySongResumeDelayMs = 600; UniPlaySongMinimumVolume = .02; }
    }
}
