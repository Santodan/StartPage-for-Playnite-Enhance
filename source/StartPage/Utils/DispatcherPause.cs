using System;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace LandingPage.Utils
{
    // Step 25.18: lets Playnite draw and respond between two pieces of work on the interface thread.
    // Dispatcher.Yield(Background) alone waits until nothing more urgent is left, which running animations can put off
    // for seconds on a busy computer, so the pause also ends after a set time.
    public static class DispatcherPause
    {
        public const int LongestMs = 50;

        public static Task Breathe(int longestMs = LongestMs)
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var done = new TaskCompletionSource<bool>();
            Action end = () => done.TrySetResult(true);
            dispatcher.BeginInvoke(DispatcherPriority.Background, end);
            Task.Delay(longestMs).ContinueWith(_ => { if (!done.Task.IsCompleted) dispatcher.BeginInvoke(DispatcherPriority.Normal, end); }, TaskScheduler.Default);
            return done.Task;
        }
    }
}
