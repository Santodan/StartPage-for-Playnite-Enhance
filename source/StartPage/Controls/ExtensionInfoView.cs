using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    // Step 25.10: an extension's tab on the Extensions settings page: whether it is installed, who makes it, what
    // StartPage uses from it, notes and its elements for the Extension element widget, then the options placed inside
    // it in XAML (if any).
    public sealed class ExtensionInfoView : StackPanel
    {
        public static readonly DependencyProperty ExtensionIdProperty = DependencyProperty.Register(nameof(ExtensionId),typeof(Guid),typeof(ExtensionInfoView),
            new PropertyMetadata(Guid.Empty,(s,e) => ((ExtensionInfoView)s).Fill()));
        public Guid ExtensionId { get => (Guid)GetValue(ExtensionIdProperty); set => SetValue(ExtensionIdProperty,value); }

        public TextBlock StatusText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        public TextBlock AuthorText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .8, Margin = new Thickness(0,2,0,0) };
        public TextBlock UsesText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,0) };
        public TextBlock NotesText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .8, Margin = new Thickness(0,6,0,0) };
        public TextBlock ElementsText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .85, Margin = new Thickness(0,6,0,10) };

        public ExtensionInfoView()
        {
            Loaded += (s,e) => Fill();
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            var index = 0;
            foreach (var text in new[] { StatusText, AuthorText, UsesText, NotesText, ElementsText }) { text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush"); Children.Insert(index++,text); }
            Fill();
        }

        public void Fill()
        {
            var known = ExtensionCatalog.Find(ExtensionId);
            if (known == null) { StatusText.Text = "Unknown extension."; return; }
            StatusText.Text = ExtensionCatalog.Status(ExtensionId);
            AuthorText.Inlines.Clear();
            AuthorText.Inlines.Add(new Run("By " + known.Author + " · "));
            var link = new Hyperlink(new Run(known.Url)) { NavigateUri = new Uri(known.Url) };
            link.RequestNavigate += (s,e) => { try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch (Exception) { } e.Handled = true; };
            AuthorText.Inlines.Add(link);
            UsesText.Text = known.Uses;
            NotesText.Text = known.Notes; NotesText.Visibility = string.IsNullOrEmpty(known.Notes) ? Visibility.Collapsed : Visibility.Visible;
            ElementsText.Text = known.Elements.Count == 0 ? string.Empty
                : "Elements for the Extension element widget (Edit Mode > Add view > StartPage > Extension element): " + string.Join(", ",known.Elements.Select(item => item.Title)) + ".";
            ElementsText.Visibility = known.Elements.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
