using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LandingPage.Utils
{
    // Playnite only checks the add-ons of its official list for updates. Extensions from elsewhere can offer their own check with a
    // public method CheckForUpdatesNow() on their plugin class; they show what they find as a notification themselves.
    internal static class ExtensionUpdateChecks
    {
        internal const string MethodName = "CheckForUpdatesNow";

        // Returns how many extensions finished their check.
        internal static async Task<int> RunAsync(IEnumerable<object> plugins)
        {
            var checks = (plugins ?? Enumerable.Empty<object>()).Where(plugin => plugin != null).ToList().Select(plugin => Task.Run(() => CheckAsync(plugin)));
            return (await Task.WhenAll(checks).ConfigureAwait(false)).Count(done => done);
        }

        private static async Task<bool> CheckAsync(object plugin)
        {
            var name = plugin.GetType().Assembly.GetName().Name;
            try
            {
                var method = plugin.GetType().GetMethod(MethodName, Type.EmptyTypes);
                if (method == null) return false;
                if (method.Invoke(plugin, null) is Task task) await task.ConfigureAwait(false);
                LandingPageExtension.logger?.Info("Update check of " + name + " finished.");
                return true;
            }
            catch (Exception error)
            {
                LandingPageExtension.logger?.Warn(error, "Update check of " + name + " failed.");
                return false;
            }
        }
    }
}
