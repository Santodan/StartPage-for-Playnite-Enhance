using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10 (owner request: the news should look like Steam's, with its pictures): the game's Steam news in StartPage's
    // look, from the same Steam feed Steam News and Players Viewer reads: each item's cover picture with its title, date and
    // summary (or the whole article with its pictures), previous/next, and a click opens the article.
    public sealed class SteamNewsWidgetView : ExtensionGameWidgetView<SteamNewsWidgetSettings>
    {
        // Test hooks.
        public Func<Game,bool,string> SteamIdSource { get; set; } = (game,nonSteam) => game == null ? null : !nonSteam && game.PluginId != ExtensionData.SteamLibraryId ? null : ExtensionData.SteamId(game);
        public Func<string,string,Task<List<SteamNewsItem>>> NewsSource { get; set; } = SteamNews.GetAsync;
        // Owner report (no header pictures in Playnite while they showed in tests): WPF's own download of a web picture
        // failed inside Playnite, so pictures come through StartPage's HTTP client (TLS 1.2, a browser User-Agent, decoded
        // and cached in HtmlImageLoader), the same way the article's pictures already worked. ImageLoader (synchronous)
        // is a test hook and wins when set.
        public Func<string,ImageSource> ImageLoader { get; set; }
        public Func<string,Task<BitmapSource>> ImageDownloader { get; set; } = address => HtmlImageLoader.LoadAsync(address,null);
        public Action<string,SteamNewsOpen> OpenLink { get; set; } = Open;

        public List<SteamNewsItem> Items { get; private set; } = new List<SteamNewsItem>();
        public int Index { get; private set; }
        public SteamNewsItem Current => Index >= 0 && Index < Items.Count ? Items[Index] : null;
        public TextBlock TitleText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        public TextBlock DateText { get; } = new TextBlock { Opacity = .7, Margin = new Thickness(0,4,0,6) };
        public TextBlock SummaryText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .9 };
        public Image Cover { get; } = new Image { Stretch = Stretch.UniformToFill };
        public TextBlock CounterText { get; } = new TextBlock { Opacity = .7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6,0,6,0) };
        public Button PreviousButton { get; } = new Button { Content = "◀", Padding = new Thickness(8,2,8,2), ToolTip = "Previous news" };
        public Button NextButton { get; } = new Button { Content = "▶", Padding = new Thickness(8,2,8,2), ToolTip = "Next news" };
        public FrameworkElement Article { get; private set; }
        private readonly DispatcherTimer rotate = new DispatcherTimer();
        private int request;

        public SteamNewsWidgetView() : base(nameof(Models.Layout.ViewProperties.SteamNewsSettings))
        {
            foreach (var text in new[] { TitleText, DateText, SummaryText, CounterText }) text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            PreviousButton.Click += (s,e) => Move(-1); NextButton.Click += (s,e) => Move(1);
            rotate.Tick += (s,e) => { if (!IsMouseOver) Move(1); };
        }

        protected override void Render(Game game)
        {
            var options = Settings; if (options == null) return;
            rotate.Stop();
            if (game == null) { Items = new List<SteamNewsItem>(); ShowMessage(NoGameMessage); return; }
            var steamId = SteamIdSource?.Invoke(game,options.NonSteamGames);
            if (string.IsNullOrEmpty(steamId)) { Items = new List<SteamNewsItem>(); ShowMessage("Steam news needs a Steam game (or one with a Steam store link)."); return; }
            var ticket = ++request;
            if (Items.Count == 0) ShowMessage("Loading Steam news…");
            Task<List<SteamNewsItem>> load;
            try { load = NewsSource?.Invoke(steamId,options.Language) ?? Task.FromResult(new List<SteamNewsItem>()); }
            catch (Exception) { load = Task.FromResult(new List<SteamNewsItem>()); }
            load.ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (ticket != request) return; // another game was asked for meanwhile
                Items = (task.Status == TaskStatus.RanToCompletion ? task.Result : null)?.Take(Settings.MaxItems).ToList() ?? new List<SteamNewsItem>();
                Index = 0; Show();
            })));
        }

        private void Move(int step)
        {
            if (Items.Count < 2) return;
            Index = (Index + step + Items.Count) % Items.Count; Show();
        }

        // Draws the current item (or the list) with the current options.
        public void Show()
        {
            var options = Settings; if (options == null) return;
            Body.Children.Clear(); rotate.Stop();
            if (Items.Count == 0) { ShowMessage(options.EmptyText); return; }
            HideMessage();
            TitleText.FontSize = options.TitleSize; DateText.FontSize = SummaryText.FontSize = options.TextSize; CounterText.FontSize = options.TextSize;
            if (options.Layout == SteamNewsLayout.List) { Body.Children.Add(List(options)); return; }
            var item = Current;
            TitleText.Text = item.Title;
            DateText.Text = item.Date?.ToString("ddd, d MMMM yyyy  HH:mm",Utils.DisplayCulture.Current) ?? string.Empty;
            DateText.Visibility = options.ShowDate && item.Date.HasValue ? Visibility.Visible : Visibility.Collapsed;
            SummaryText.Text = item.Summary(options.SummaryLength);
            SummaryText.Visibility = options.ShowSummary && !options.ShowFullArticle && !string.IsNullOrEmpty(SummaryText.Text) ? Visibility.Visible : Visibility.Collapsed;
            var address = options.ShowCover ? item.Cover : null;
            Cover.Source = null;
            if (Cover.Parent is Border previous) previous.Child = null; // the picture is reused: take it out of the last frame
            var cover = new Border { Child = Cover, CornerRadius = new CornerRadius(options.CornerRadius), ClipToBounds = true, Cursor = Cursors.Hand, Visibility = address == null ? Visibility.Collapsed : Visibility.Visible };
            if (address != null) LoadPicture(address,source => Cover.Source = source,() => cover.Visibility = Visibility.Collapsed,() => Current?.Cover == address);
            cover.SizeChanged += (s,e) => cover.Clip = new RectangleGeometry(new Rect(e.NewSize),options.CornerRadius,options.CornerRadius);
            cover.MouseLeftButtonUp += (s,e) => OpenCurrent();
            DetachTexts();
            var text = new StackPanel(); text.Children.Add(TitleText); text.Children.Add(DateText); text.Children.Add(SummaryText);
            TitleText.Cursor = Cursors.Hand; TitleText.MouseLeftButtonUp -= TitleClicked; TitleText.MouseLeftButtonUp += TitleClicked;
            Article = null;
            if (options.ShowFullArticle)
            {
                Article = Controls.LibraryDescriptionRenderer.Create(item.ArticleHtml,options.TextSize,null,null);
                if (Article != null) { HtmlImageLoader.Attach(Article); text.Children.Add(Article); }
                else { SummaryText.Text = item.Summary(0); SummaryText.Visibility = Visibility.Visible; }
            }
            var scroll = new ScrollViewer { Content = text, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            var grid = new Grid();
            if (options.Layout == SteamNewsLayout.Hub && cover.Visibility == Visibility.Visible)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(options.CoverWidth,GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - options.CoverWidth,GridUnitType.Star) });
                cover.VerticalAlignment = VerticalAlignment.Top; cover.Margin = new Thickness(0,0,12,0);
                Cover.Stretch = options.CoverFill ? Stretch.UniformToFill : Stretch.Uniform;
                grid.Children.Add(cover); Grid.SetColumn(scroll,1); grid.Children.Add(scroll);
            }
            else
            {
                // Owner request: the Card picture's height is a share of the panel (it took most of it), the text gets the rest.
                var share = cover.Visibility == Visibility.Visible ? options.CardCoverHeight : 0;
                grid.RowDefinitions.Add(new RowDefinition { Height = share > 0 ? new GridLength(share,GridUnitType.Star) : GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(share > 0 ? 1 - share : 1,GridUnitType.Star) });
                Cover.Stretch = options.CoverFill ? Stretch.UniformToFill : Stretch.Uniform; cover.Margin = new Thickness(0,0,0,8);
                cover.HorizontalAlignment = options.CoverFill ? HorizontalAlignment.Stretch : HorizontalAlignment.Center; cover.VerticalAlignment = options.CoverFill ? VerticalAlignment.Stretch : VerticalAlignment.Center;
                grid.Children.Add(cover); Grid.SetRow(scroll,1); grid.Children.Add(scroll);
            }
            var root = new DockPanel { LastChildFill = true };
            if (options.ShowArrows && Items.Count > 1)
            {
                var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,6,0,0) };
                CounterText.Text = (Index + 1) + " / " + Items.Count;
                Detach(PreviousButton); Detach(NextButton); Detach(CounterText);
                bar.Children.Add(PreviousButton); bar.Children.Add(CounterText); bar.Children.Add(NextButton);
                DockPanel.SetDock(bar,Dock.Bottom); root.Children.Add(bar);
            }
            root.Children.Add(grid);
            Body.Children.Add(root);
            if (options.RotateSeconds > 0 && Items.Count > 1) { rotate.Interval = TimeSpan.FromSeconds(options.RotateSeconds); rotate.Start(); }
        }

        private FrameworkElement List(SteamNewsWidgetSettings options)
        {
            var panel = new StackPanel();
            for (var i = 0; i < Items.Count; i++)
            {
                var item = Items[i]; var at = i;
                var row = new Grid { Margin = new Thickness(0,0,0,10), Cursor = Cursors.Hand, Background = Brushes.Transparent };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1,GridUnitType.Star) });
                if (options.ShowCover && item.Cover != null)
                {
                    var picture = new Image { Stretch = Stretch.UniformToFill };
                    var frame = new Border { Child = picture, Width = 120, Height = 56, CornerRadius = new CornerRadius(options.CornerRadius), ClipToBounds = true, Margin = new Thickness(0,0,10,0) };
                    frame.SizeChanged += (s,e) => frame.Clip = new RectangleGeometry(new Rect(e.NewSize),options.CornerRadius,options.CornerRadius);
                    row.Children.Add(frame);
                    LoadPicture(item.Cover,source => picture.Source = source,() => frame.Visibility = Visibility.Collapsed,() => true);
                }
                var texts = new StackPanel();
                var title = new TextBlock { Text = item.Title, FontWeight = FontWeights.SemiBold, FontSize = options.TextSize + 1, TextWrapping = TextWrapping.Wrap }; title.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
                texts.Children.Add(title);
                if (options.ShowDate && item.Date.HasValue) { var date = new TextBlock { Text = item.Date.Value.ToString("d MMM yyyy",Utils.DisplayCulture.Current), Opacity = .7, FontSize = options.TextSize - 1 }; date.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush"); texts.Children.Add(date); }
                Grid.SetColumn(texts,1); row.Children.Add(texts);
                row.MouseLeftButtonUp += (s,e) => { if (InEditMode()) return; Index = at; OpenCurrent(); };
                panel.Children.Add(row);
            }
            return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        }

        private void TitleClicked(object sender,MouseButtonEventArgs e) => OpenCurrent();
        private void OpenCurrent() { if (InEditMode() || Current == null || string.IsNullOrEmpty(Current.Link)) return; OpenLink?.Invoke(Current.Link,Settings?.OpenWith ?? SteamNewsOpen.PlayniteWindow); }
        private void DetachTexts() { foreach (var element in new FrameworkElement[] { TitleText,DateText,SummaryText }) Detach(element); }
        private static void Detach(FrameworkElement element) { if (element.Parent is Panel panel) panel.Children.Remove(element); }

        protected override void Closed() { rotate.Stop(); }

        private static void Open(string link,SteamNewsOpen how)
        {
            try
            {
                switch (how)
                {
                    case SteamNewsOpen.Nothing: return;
                    case SteamNewsOpen.Browser: Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); return;
                    case SteamNewsOpen.Steam: Process.Start(new ProcessStartInfo("steam://openurl/" + link) { UseShellExecute = true }); return;
                    default:
                        var api = LandingPageExtension.Instance?.PlayniteApi;
                        if (api == null) { Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); return; }
                        using (var view = api.WebViews.CreateView(1024,700)) { view.Navigate(link); view.OpenDialog(); }
                        return;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Opening Steam news failed."); }
        }

        // Shows a news picture: at once from the test hook, else downloaded in the background; a picture that cannot be
        // loaded hides its frame. "stillWanted" drops an answer that comes after the item was left.
        private void LoadPicture(string address,Action<ImageSource> show,Action hide,Func<bool> stillWanted)
        {
            if (ImageLoader != null) { var image = ImageLoader(address); if (image != null) show(image); else hide(); return; }
            Task<BitmapSource> load;
            try { load = ImageDownloader?.Invoke(address) ?? Task.FromResult<BitmapSource>(null); }
            catch (Exception) { hide(); return; }
            if (load.IsCompleted) { Apply(load,address,show,hide); return; }
            load.ContinueWith(task => Dispatcher.BeginInvoke(new Action(() => { if (stillWanted()) Apply(task,address,show,hide); })));
        }

        private static void Apply(Task<BitmapSource> task,string address,Action<ImageSource> show,Action hide)
        {
            var image = task.Status == TaskStatus.RanToCompletion ? task.Result : null;
            if (image != null) { show(image); return; }
            LandingPageExtension.logger?.Debug("Steam news picture could not be loaded: " + address);
            hide();
        }
    }
}
