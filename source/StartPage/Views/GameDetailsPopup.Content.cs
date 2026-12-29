using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Documents;
using LandingPage.Controls;

namespace LandingPage.Views
{
    // Step 25.12: the details inside the popup, built in code from the parts the settings show, in their order.
    public partial class GameDetailsPopup
    {
        // Test hooks: achievement progress and HowLongToBeat times of a game (the extensions' data by default).
        internal static Func<Game, ShelveProperties, Task<ShelfAchievementProgress>> AchievementSource = (game, shelf) =>
            ShelfAchievements.GetAsync(game.Id, AchievementSources.Resolve(shelf?.AchievementDataSource ?? default(AchievementDataSource)),
                LandingPageExtension.Instance?.PlayniteApi?.Paths?.ExtensionsDataPath);
        internal static Func<Game, HltbTimes> HltbSource = game => ExtensionData.HowLongToBeat(game.Id);
        internal static Func<Game, string> LogoSource = game => ExtensionData.Logo(game.Id);

        // Extension data read once per game for a while (moving back and forth along a shelf reads nothing again).
        private sealed class ExtraData { public ShelfAchievementProgress Progress; public HltbTimes Times; public bool ProgressRead, TimesRead; public DateTime Read; }
        private static readonly Dictionary<Guid, ExtraData> extraCache = new Dictionary<Guid, ExtraData>();
        private static readonly Dictionary<Guid, string> descriptionCache = new Dictionary<Guid, string>();
        private int buildGeneration;

        /// <summary>The text of each shown row, in order (tests).</summary>
        public IReadOnlyList<string> ShownRows => shownRows;
        private readonly List<string> shownRows = new List<string>();

        private void BuildDetails(bool fade)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var generation = ++buildGeneration;
            var s = Effective; var game = Game;
            shownRows.Clear();
            if (game == null) { DetailsHost.Content = null; return; }
            var extra = Extra(game, s, generation);
            var details = new Grid { Margin = new Thickness(s.Padding, s.Padding * .5, s.Padding, s.Padding * .5) };
            details.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            details.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(s.LabelGap) });
            details.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var rows = 0;
            // Step 25.12: a line under the logo or title, and lines between the detail rows (options).
            var detailRows = 0;
            void Line(double top, double bottom)
            {
                var line = new Border { Height = s.DividerWidth, Background = Brush(s.DividerColor, 1), Margin = new Thickness(0, top, 0, bottom), SnapsToDevicePixels = true };
                details.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(line, rows++); Grid.SetColumnSpan(line, 3); details.Children.Add(line);
            }
            void BeforeRow() { if (s.RowDividers && detailRows++ > 0) Line(0, s.RowSpacing); }
            void Add(UIElement element, bool span, string text, bool divide = true)
            {
                if (text != null && divide) BeforeRow();
                details.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(element, rows++);
                if (span) Grid.SetColumnSpan(element, 3);
                details.Children.Add(element);
                if (text != null) shownRows.Add(text);
            }
            void Row(string label, string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                BeforeRow();
                if (s.ShowLabels)
                {
                    var name = Text(label, TextKind.Label); var valueText = Text(value, TextKind.Value);
                    name.Margin = valueText.Margin = new Thickness(0, 0, 0, s.RowSpacing);
                    details.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    Grid.SetRow(name, rows); Grid.SetRow(valueText, rows++); Grid.SetColumn(valueText, 2);
                    details.Children.Add(name); details.Children.Add(valueText);
                    shownRows.Add(label + ": " + value);
                }
                else { var valueText = Text(value, TextKind.Value); valueText.Margin = new Thickness(0, 0, 0, s.RowSpacing); Add(valueText, true, value, false); }
            }
            string Names<T>(IEnumerable<T> list) where T : DatabaseObject
                => ShelveProperties.JoinNames(list?.Where(item => item != null).Select(item => item.Name), s.ListLimit);
            var now = DateTime.Now;
            foreach (var part in s.VisibleParts())
            {
                switch (part)
                {
                    case ShelfPopupPart.Header: AddHeader(game, s, element => { Add(element, true, null); if (s.TitleDivider) Line(0, s.RowSpacing + 2); }); break;
                    case ShelfPopupPart.Description:
                    {
                        var text = Description(game);
                        if (string.IsNullOrWhiteSpace(text)) break;
                        var block = Text(text, TextKind.Description);
                        block.TextWrapping = TextWrapping.Wrap; block.TextTrimming = TextTrimming.WordEllipsis; block.Margin = new Thickness(0, 0, 0, s.RowSpacing + 3);
                        block.MaxHeight = Math.Ceiling(s.DescriptionLines * (block.FontSize > 0 ? block.FontSize : 14) * 1.36);
                        block.ToolTip = null;
                        Add(block, true, "Description: " + text);
                        break;
                    }
                    case ShelfPopupPart.Source: Row(Label("LOCSourceLabel", "Source"), Model?.Source?.Name ?? "Playnite"); break;
                    case ShelfPopupPart.Platforms: Row(Label("LOCPlatformsTitle", "Platforms"), Names(game.Platforms)); break;
                    case ShelfPopupPart.Genres: Row(Label("LOCGenresLabel", "Genres"), Names(game.Genres)); break;
                    case ShelfPopupPart.Tags: Row(Label("LOCTagsLabel", "Tags"), Names(game.Tags)); break;
                    case ShelfPopupPart.Features: Row(Label("LOCFeaturesLabel", "Features"), Names(game.Features)); break;
                    case ShelfPopupPart.Categories: Row(Label("LOCCategoriesLabel", "Categories"), Names(game.Categories)); break;
                    case ShelfPopupPart.Developers: Row(Label("LOCDevelopersLabel", "Developers"), Names(game.Developers)); break;
                    case ShelfPopupPart.Publishers: Row(Label("LOCPublishersLabel", "Publishers"), Names(game.Publishers)); break;
                    case ShelfPopupPart.Series: Row(Label("LOCSeriesLabel", "Series"), Names(game.Series)); break;
                    case ShelfPopupPart.Playtime:
                        Row(Label("LOCTimePlayed", "Time played"), s.PlayniteFormats ? Convert("PlayTimeToStringConverter", game.Playtime) ?? ShelveProperties.FormatPlaytime(game.Playtime, s.PlaytimeFormat)
                            : ShelveProperties.FormatPlaytime(game.Playtime, s.PlaytimeFormat));
                        break;
                    case ShelfPopupPart.LastPlayed:
                        Row(Label("LOCLastPlayed", "Last played"), s.PlayniteFormats ? Convert("DateTimeToLastPlayedConverter", game.LastActivity) ?? (ShelveProperties.FormatDate(game.LastActivity, s.DateFormat, now) ?? "Never")
                            : ShelveProperties.FormatDate(game.LastActivity, s.DateFormat, now) ?? "Never");
                        break;
                    case ShelfPopupPart.PlayCount: Row("Play count", game.PlayCount.ToString(CultureInfo.CurrentCulture)); break;
                    case ShelfPopupPart.ReleaseDate: Row(Label("LOCReleaseDateLabel", "Release date"), ReleaseText(game.ReleaseDate, s, now)); break;
                    case ShelfPopupPart.Added: Row(Label("LOCAddedLabel", "Added"), ShelveProperties.FormatDate(game.Added, s.DateFormat, now)); break;
                    case ShelfPopupPart.CompletionStatus: Row(Label("LOCCompletionStatus", "Completion status"), game.CompletionStatus?.Name); break;
                    case ShelfPopupPart.Scores: Row("Scores", Scores(game)); break;
                    case ShelfPopupPart.Installation: Row("Installed", game.IsInstalled ? "Installed" : "Not installed"); break;
                    case ShelfPopupPart.HowLongToBeat:
                        if (extra.Times != null && !extra.Times.IsEmpty) Row("HowLongToBeat", HltbText(extra.Times, s.HltbFormat));
                        break;
                    case ShelfPopupPart.Achievements:
                        if (extra.Progress != null && extra.Progress.Total > 0) AddAchievements(extra.Progress, s, (element, text) => Add(element, true, text));
                        break;
                }
            }
            if (s.TextShadow) details.Effect = new DropShadowEffect { ShadowDepth = 1, BlurRadius = 4, Opacity = s.TextShadowOpacity, Color = Brush(s.TextShadowColor, 1).Color, RenderingBias = RenderingBias.Performance };
            if (!string.IsNullOrWhiteSpace(s.FontFamily)) { try { details.SetValue(TextElement.FontFamilyProperty, new FontFamily(s.FontFamily)); } catch (Exception) { } }
            UIElement content = details;
            if (s.Overlay && s.OverlayArea == ShelfPopupOverlayArea.Details)
            {
                // The card: the overlay around the details only, with its own padding and corners.
                var margin = details.Margin; details.Margin = new Thickness(0);
                content = new Border { Child = details, Background = OverlayBrush(s), Padding = new Thickness(s.OverlayPadding), CornerRadius = new CornerRadius(s.OverlayCornerRadius), Margin = margin };
            }
            if (s.Cover != ShelfPopupCover.Hidden) content = WithCover(game, s, content);
            // Step 25.12 (owner request): content taller than the popup scrolls (the pointer can move onto the popup), scrolls
            // by itself, or is cut off.
            if (s.Overflow != ShelfPopupOverflow.Cut)
            {
                var scroller = new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, PanningMode = PanningMode.VerticalOnly,
                    VerticalScrollBarVisibility = s.Overflow == ShelfPopupOverflow.AutoScroll ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto };
                if (s.Overflow == ShelfPopupOverflow.AutoScroll) { ContentAutoScroll.SetSpeed(scroller, s.AutoScrollSpeed); ContentAutoScroll.SetEnabled(scroller, true); }
                content = scroller;
            }
            var animate = fade && s.FadeBetweenGames && Utils.PerformancePolicy.ShortAnimationsAllowed && (!s.FollowWindowsAnimations || SystemParameters.ClientAreaAnimation);
            DetailsHost.Content = content;
            DetailsHost.VerticalAlignment = s.HeightMode == ShelfPopupHeight.FitContent ? VerticalAlignment.Top : VerticalAlignment.Stretch;
            if (animate) DetailsHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
            else DetailsHost.BeginAnimation(OpacityProperty, null);
            ContentBuilds++; LastBuildMs = watch.Elapsed.TotalMilliseconds;
            if (LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics == true)
                _ = ExtensionDiagnostics.RecordAsync(LandingPageExtension.Instance, $"Shelf popup details: game={game.Name}, parts={s.VisibleParts().Count()}, buildMs={LastBuildMs:F2}, imageDecodes={PopupImages.Decodes}.");
        }

        private enum TextKind { Title, Label, Value, Description }

        private TextBlock Text(string value, TextKind kind)
        {
            var s = Effective;
            var text = new TextBlock { Text = value, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Top };
            if (kind == TextKind.Value) { text.TextWrapping = TextWrapping.Wrap; text.ToolTip = value; }
            if (kind == TextKind.Title)
            {
                text.TextWrapping = TextWrapping.Wrap; text.TextAlignment = s.TitleAlignment;
                text.HorizontalAlignment = s.TitleAlignment == TextAlignment.Left ? HorizontalAlignment.Left : s.TitleAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            }
            double size; bool bold, italic, useColor; string color;
            switch (kind)
            {
                case TextKind.Title: size = s.TitleSize; bold = s.TitleBold; italic = s.TitleItalic; useColor = s.TitleUseColor; color = s.TitleColor; break;
                case TextKind.Label: size = s.LabelSize; bold = s.LabelBold; italic = s.LabelItalic; useColor = s.LabelUseColor; color = s.LabelColor; break;
                case TextKind.Description: size = s.DescriptionSize; bold = s.DescriptionBold; italic = s.DescriptionItalic; useColor = s.DescriptionUseColor; color = s.DescriptionColor; break;
                default: size = s.TextSize; bold = s.TextBold; italic = s.TextItalic; useColor = s.TextUseColor; color = s.TextColor; break;
            }
            text.FontSize = size;
            if (bold) text.FontWeight = FontWeights.Bold;
            if (italic) text.FontStyle = FontStyles.Italic;
            if (useColor) text.Foreground = Brush(color, 1); else text.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            return text;
        }

        private string Label(string key, string fallback) => TryFindResource(key) as string ?? Application.Current?.TryFindResource(key) as string ?? fallback;

        private string Convert(string converterKey, object value)
        {
            try
            {
                var converter = TryFindResource(converterKey) as IValueConverter ?? Application.Current?.TryFindResource(converterKey) as IValueConverter;
                return converter?.Convert(value, typeof(string), null, CultureInfo.CurrentCulture) as string;
            }
            catch (Exception) { return null; }
        }

        private void AddHeader(Game game, ShelfPopupSettings s, Action<UIElement> add)
        {
            ImageSource logo = null;
            if (s.Header != ShelfPopupHeader.Title)
            {
                try { logo = PopupImages.Load(LogoSource(game), 0, (int)Math.Ceiling(s.LogoHeight * DpiScale())); } catch (Exception) { logo = null; }
            }
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 5), HorizontalAlignment = HorizontalAlignment.Stretch };
            if (logo != null)
                panel.Children.Add(new Image { Source = logo, Stretch = Stretch.Uniform, MaxHeight = s.LogoHeight, Margin = new Thickness(5), HorizontalAlignment = HorizontalAlignment.Center });
            var showTitle = s.Header == ShelfPopupHeader.Title || s.Header == ShelfPopupHeader.LogoAndTitle || (s.Header == ShelfPopupHeader.LogoOrTitle && logo == null);
            if (showTitle) { var title = Text(game.Name, TextKind.Title); title.Margin = new Thickness(0, logo == null ? 8 : 0, 0, 0); panel.Children.Add(title); }
            if (panel.Children.Count == 0) return;
            add(panel);
            shownRows.Add(logo != null && showTitle ? "Logo and title" : logo != null ? "Logo" : "Title: " + game.Name);
        }

        private UIElement WithCover(Game game, ShelfPopupSettings s, UIElement inner)
        {
            string path = null;
            try { path = string.IsNullOrWhiteSpace(game.CoverImage) ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(game.CoverImage); } catch (Exception) { path = null; }
            var source = PopupImages.Load(path, (int)Math.Ceiling(s.CoverWidth * DpiScale()), 0) ?? TryFindResource("DefaultGameCover") as ImageSource;
            if (source == null) return inner;
            var details = inner as FrameworkElement ?? new ContentControl { Content = inner };
            var cover = new Border
            {
                Width = s.CoverWidth, Margin = new Thickness(s.Padding), CornerRadius = new CornerRadius(Math.Min(8, s.CornerRadius)), VerticalAlignment = VerticalAlignment.Top,
                Child = new Image { Source = source, Stretch = Stretch.Uniform }, ClipToBounds = true
            };
            shownRows.Insert(0, "Cover");
            var layout = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(cover, s.Cover == ShelfPopupCover.Left ? Dock.Left : s.Cover == ShelfPopupCover.Right ? Dock.Right : Dock.Top);
            if (s.Cover == ShelfPopupCover.Top) { cover.HorizontalAlignment = HorizontalAlignment.Center; cover.Margin = new Thickness(s.Padding, s.Padding, s.Padding, 0); }
            else if (s.Cover == ShelfPopupCover.Left) details.Margin = new Thickness(0, details.Margin.Top, details.Margin.Right, details.Margin.Bottom);
            else details.Margin = new Thickness(details.Margin.Left, details.Margin.Top, 0, details.Margin.Bottom);
            layout.Children.Add(cover); layout.Children.Add(details);
            return layout;
        }

        // Step 25.12 (owner request): the shared progress graphic, in the hovered shelf's look or the popup's own look.
        private void AddAchievements(ShelfAchievementProgress progress, ShelfPopupSettings s, Action<UIElement, string> add)
        {
            var shelf = Shelf;
            IProgressLook look = s.AchievementShelfLook && shelf != null ? (IProgressLook)shelf : s.AchievementLook;
            var summary = ShelveProperties.FormatAchievementText(ShelveProperties.DefaultAchievementTemplate, progress.Unlocked, progress.Total);
            if (!ProgressGraphic.Shows(look, progress.Unlocked, progress.Total)) return;
            var complete = progress.Total > 0 && progress.Unlocked >= progress.Total;
            var graphic = ProgressGraphic.BuildPanel(new ProgressGraphic.Request
            {
                Look = look, Value = progress.Unlocked, Total = progress.Total, Units = progress.Total, UnitsDone = progress.Unlocked,
                Text = ProgressGraphic.Text(look, complete, ShelveProperties.DefaultAchievementTemplate, template => ShelveProperties.FormatAchievementText(template, progress.Unlocked, progress.Total)),
                Tooltip = summary, MakeLabel = text => Text(text, TextKind.Value), IconSize = s.AchievementShelfLook && shelf != null ? shelf.MetadataIconSize : 16, Resources = this
            });
            graphic.Margin = new Thickness(0, 2, 0, s.RowSpacing);
            add(graphic, summary);
        }

        // Achievements and HowLongToBeat are read in the background; the details are built again when they arrive.
        private ExtraData Extra(Game game, ShelfPopupSettings s, int generation)
        {
            if (!extraCache.TryGetValue(game.Id, out var data) || DateTime.UtcNow - data.Read > TimeSpan.FromSeconds(60))
            {
                data = new ExtraData { Read = DateTime.UtcNow };
                if (extraCache.Count > 300) extraCache.Clear();
                extraCache[game.Id] = data;
            }
            var wantsProgress = s.Shows(ShelfPopupPart.Achievements) && !data.ProgressRead;
            var wantsTimes = s.Shows(ShelfPopupPart.HowLongToBeat) && !data.TimesRead;
            if (wantsProgress || wantsTimes) _ = ReadExtraAsync(game, data, wantsProgress, wantsTimes, generation);
            return data;
        }

        private async Task ReadExtraAsync(Game game, ExtraData data, bool progress, bool times, int generation)
        {
            try
            {
                var shelf = Shelf;
                if (progress) { data.ProgressRead = true; data.Progress = await AchievementSource(game, shelf); }
                if (times) { data.TimesRead = true; data.Times = await Task.Run(() => HltbSource(game)); }
                if (generation == buildGeneration && ReferenceEquals(Game, game) && (data.Progress != null || (data.Times != null && !data.Times.IsEmpty)))
                    BuildDetails(fade: false);
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to read the popup's achievements or HowLongToBeat times."); }
        }

        internal static void ClearCaches() { extraCache.Clear(); descriptionCache.Clear(); PopupImages.Clear(); }

        // ---- Text helpers ----
        private static readonly Regex Tags = new Regex(@"<(br|/p|/div|/li|/h\d)\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex AnyTag = new Regex(@"<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Spaces = new Regex(@"[ \t\r\f\v]+", RegexOptions.Compiled);
        private static readonly Regex Lines = new Regex(@"\n\s*\n+", RegexOptions.Compiled);

        /// <summary>The game's description as plain text (HTML tags removed), cached per game.</summary>
        public static string Description(Game game)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.Description)) return null;
            if (descriptionCache.TryGetValue(game.Id, out var cached)) return cached;
            var text = Tags.Replace(game.Description, "\n");
            text = AnyTag.Replace(text, string.Empty);
            text = System.Net.WebUtility.HtmlDecode(text);
            text = Lines.Replace(Spaces.Replace(text, " "), "\n").Trim();
            if (descriptionCache.Count > 300) descriptionCache.Clear();
            descriptionCache[game.Id] = text;
            return text;
        }

        public static string Scores(Game game)
        {
            var parts = new List<string>();
            if (game.CriticScore.HasValue) parts.Add("Critic " + game.CriticScore.Value.ToString(CultureInfo.CurrentCulture));
            if (game.CommunityScore.HasValue) parts.Add("Community " + game.CommunityScore.Value.ToString(CultureInfo.CurrentCulture));
            if (game.UserScore.HasValue) parts.Add("User " + game.UserScore.Value.ToString(CultureInfo.CurrentCulture));
            return parts.Count == 0 ? null : string.Join("  ·  ", parts);
        }

        public static string HltbText(HltbTimes times, HltbTimeFormat format)
        {
            var parts = new List<string>();
            if (times.MainStory > 0) parts.Add("Main " + HowLongToBeatWidgetView.Format(times.MainStory, format));
            if (times.MainExtra > 0) parts.Add("Main + Extras " + HowLongToBeatWidgetView.Format(times.MainExtra, format));
            if (times.Completionist > 0) parts.Add("Completionist " + HowLongToBeatWidgetView.Format(times.Completionist, format));
            return parts.Count == 0 ? null : string.Join("  ·  ", parts);
        }

        private static string ReleaseText(ReleaseDate? release, ShelfPopupSettings s, DateTime now)
        {
            if (!release.HasValue) return null;
            var date = release.Value;
            if (date.Month.HasValue && date.Day.HasValue) return ShelveProperties.FormatDate(new DateTime(date.Year, date.Month.Value, date.Day.Value), s.DateFormat, now);
            return date.Year.ToString(CultureInfo.CurrentCulture);
        }
    }
}
