using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LandingPage.Settings;

namespace LandingPage.Views.Settings
{
    // Step 25.7: the shared tabbed background editor (Source, Look, Framing, Motion, Playback, Playnite window). The
    // extension settings edit the settings directly; the page manager sets SetPath so a new file or folder also refreshes
    // and saves the page (StartPageViewModel.SetPageImage).
    public partial class BackgroundEditorView : UserControl
    {
        public BackgroundEditorView() { InitializeComponent(); }

        // Chooses the background file or folder (null = clear). Default: write the settings like the old settings commands.
        public Action<string> SetPath { get; set; }
        // Tests replace the dialogs.
        public Func<string> PickFile = () => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.SelectFile(Utils.BackgroundMediaFiles.Filter);
        public Func<string> PickFolder = () => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.SelectFolder();

        private LandingPageSettings Settings => DataContext as LandingPageSettings;
        private BackgroundAppearanceSettings Appearance => Settings?.BackgroundAppearance;

        public void ApplyPath(string path)
        {
            path = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
            if (SetPath != null) { SetPath(path); return; }
            var settings = Settings; if (settings == null) return;
            Uri uri = null;
            try { if (path != null && System.IO.File.Exists(path)) uri = new Uri(System.IO.Path.GetFullPath(path)); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is UriFormatException) { }
            settings.BackgroundImageUri = uri;
            settings.BackgroundImagePath = path;
        }

        private void BrowseFile_Click(object sender, RoutedEventArgs e) { var path = PickFile?.Invoke(); if (!string.IsNullOrEmpty(path)) ApplyPath(path); }
        private void BrowseFolder_Click(object sender, RoutedEventArgs e) { var path = PickFolder?.Invoke(); if (!string.IsNullOrEmpty(path)) ApplyPath(path); }
        private void Clear_Click(object sender, RoutedEventArgs e) => ApplyPath(null);
        private void PathBox_LostFocus(object sender, RoutedEventArgs e) => CommitPathBox();
        private void PathBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { CommitPathBox(); e.Handled = true; } }
        private void CommitPathBox()
        {
            var settings = Settings; if (settings == null) return;
            if (string.Equals((PathBox.Text ?? string.Empty).Trim(), settings.BackgroundImagePath ?? string.Empty, StringComparison.Ordinal)) return;
            ApplyPath(PathBox.Text);
        }

        private void AddRule_Click(object sender, RoutedEventArgs e) => Appearance?.Schedule.Add(new BackgroundScheduleRule());
        private void RemoveRule_Click(object sender, RoutedEventArgs e) { if ((sender as FrameworkElement)?.DataContext is BackgroundScheduleRule rule) Appearance?.Schedule.Remove(rule); }
        private void RuleFile_Click(object sender, RoutedEventArgs e) { if ((sender as FrameworkElement)?.DataContext is BackgroundScheduleRule rule) { var path = PickFile?.Invoke(); if (!string.IsNullOrEmpty(path)) rule.Path = path; } }
        private void RuleFolder_Click(object sender, RoutedEventArgs e) { if ((sender as FrameworkElement)?.DataContext is BackgroundScheduleRule rule) { var path = PickFolder?.Invoke(); if (!string.IsNullOrEmpty(path)) rule.Path = path; } }

        private void RestartMedia_Click(object sender, RoutedEventArgs e) => Appearance?.RestartMedia();

        // Look, framing, motion and playback back to their defaults; the source (file, folder, playlist, schedule) and the
        // blur/overlay sliders stay.
        private void Reset_Click(object sender, RoutedEventArgs e) => ResetAppearance(Appearance);

        internal static void ResetAppearance(BackgroundAppearanceSettings options)
        {
            if (options == null) return;
            var defaults = new BackgroundAppearanceSettings();
            foreach (var property in typeof(BackgroundAppearanceSettings).GetProperties())
                if (property.CanRead && property.CanWrite && property.GetSetMethod() != null && !BackgroundAppearanceSettings.SourceProperties.Contains(property.Name))
                    property.SetValue(options, property.GetValue(defaults));
        }
    }
}
