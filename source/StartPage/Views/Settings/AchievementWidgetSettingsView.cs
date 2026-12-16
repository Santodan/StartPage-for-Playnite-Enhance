using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using LandingPage.Settings;
using LandingPage.Controls;
using Playnite.SDK;

namespace LandingPage.Views.Settings
{
    // Step 25.5: tabbed pages in the style of the shelf, Featured game and Library statistics editors. Each widget shows only its tabs:
    // cards (Progress cards, Finish next, Goals): Games, Content, Progress, Goals (Goals only), Look; Game achievements list: Game,
    // Achievements, Content, Progress, Pinned games, Look; Recent achievements: Achievements, Content, Progress, Look. Look holds the
    // Layout, Text and Colors sub-tabs. The editor reopens on the page used last for that kind of widget.
    public sealed class AchievementWidgetSettingsView : UserControl
    {
        public static readonly DependencyProperty WidgetIdProperty = DependencyProperty.Register(nameof(WidgetId),typeof(string),typeof(AchievementWidgetSettingsView),
            new PropertyMetadata(null,(sender,e) => ((AchievementWidgetSettingsView)sender).UpdateSourceVisibility()));
        public string WidgetId { get => (string)GetValue(WidgetIdProperty); set => SetValue(WidgetIdProperty,value); }
        internal static readonly Dictionary<string,string> LastPages = new Dictionary<string,string>(), LastLookPages = new Dictionary<string,string>();
        private static readonly string[] LookPages = { "LayoutPage","TextPage","ColorsPage","LevelsPage" };
        public string CurrentPage { get; private set; }
        private readonly StackPanel body = new StackPanel();
        private readonly WrapPanel tabs = new WrapPanel(), lookTabs = new WrapPanel();
        private readonly Border lookTabsBorder;
        private readonly StackPanel pages = new StackPanel { Name = "Pages" };
        private readonly Dictionary<string,StackPanel> pageByName = new Dictionary<string,StackPanel>();
        private readonly Dictionary<FrameworkElement,string[]> onlyFor = new Dictionary<FrameworkElement,string[]>();
        private readonly Dictionary<AchievementTextRole,TextSettingsEntry> textStyleFields = new Dictionary<AchievementTextRole,TextSettingsEntry>();
        private readonly List<FrameworkElement> recentTypographyChecks = new List<FrameworkElement>();
        private RadioButton gamesTab, goalsTab;
        private ComboBox listSortChoice;
        private ProgressLookEditor cardLook;
        private TextBlock pinnedDescription;
        /// <summary>recent, list, goals (Achievement goals), cards (Progress cards and Finish next) or any (no widget yet).</summary>
        private string Kind => WidgetId == "RecentAchivements" ? "recent" : WidgetId == "GameAchievementList" ? "list" : WidgetId == "AchievementGoals" ? "goals" : string.IsNullOrEmpty(WidgetId) ? "any" : "cards";
        private bool Applies(string[] kinds) { var kind = Kind; return kind == "any" || kinds.Contains(kind) || (kind == "goals" && kinds.Contains("cards")); }
        private string[] KindPages() {
            switch (Kind) {
                case "recent": return new[] { "AchievementsPage","ContentPage","ProgressPage","TextPage","LevelsPage" };
                case "list": return new[] { "GamesPage","AchievementsPage","ContentPage","ProgressPage","GoalsPage","LayoutPage","TextPage","ColorsPage","LevelsPage" };
                case "goals": return new[] { "GamesPage","ContentPage","ProgressPage","GoalsPage","LayoutPage","TextPage","ColorsPage" };
                default: return new[] { "GamesPage","ContentPage","ProgressPage","LayoutPage","TextPage","ColorsPage" };
            }
        }
        private void UpdateSourceVisibility() {
            if (pageByName.Count == 0) return;
            var recent = WidgetId == "RecentAchivements";
            foreach (var field in textStyleFields) {
                var role = field.Key;
                var relevant = string.IsNullOrEmpty(WidgetId) || (recent ? role == AchievementTextRole.Description || role == AchievementTextRole.GameName || role == AchievementTextRole.UnlockDate || role == AchievementTextRole.GroupTitle
                    : WidgetId == "GameAchievementList" ? role == AchievementTextRole.Description || role == AchievementTextRole.GameName || role == AchievementTextRole.UnlockState || role == AchievementTextRole.UnlockDate
                        || role == AchievementTextRole.Rarity || role == AchievementTextRole.GroupTitle || role == AchievementTextRole.Counts || role == AchievementTextRole.Percentage
                    : role == AchievementTextRole.Counts || role == AchievementTextRole.Percentage || role == AchievementTextRole.Remaining || (WidgetId == "AchievementGoals" && role == AchievementTextRole.Goal));
                field.Value.IsAvailable = relevant;
            }
            foreach (var check in recentTypographyChecks) check.Visibility = recent ? Visibility.Visible : Visibility.Collapsed;
            if (listSortChoice != null) listSortChoice.ItemsSource = recent ? new[] { AchievementListOrder.RecentUnlock, AchievementListOrder.Name } : Enum.GetValues(typeof(AchievementListOrder));
            foreach (var pair in onlyFor) pair.Key.Visibility = Applies(pair.Value) ? Visibility.Visible : Visibility.Collapsed;
            var list = Kind == "list";
            // Left/right side bars run along a whole card; the list's game summary keeps the other positions.
            if (cardLook != null) cardLook.AllowSideBars = !list && Kind != "recent";
            gamesTab.Content = list ? "Game" : "Games"; goalsTab.Content = list ? "Pinned games" : "Goals";
            if (pinnedDescription != null) pinnedDescription.Text = list ? "Games used by the Pinned games source." : "Add a game, then set its target percentage. Goals count as complete at their target.";
            ShowPage(LastPages.TryGetValue(Kind,out var last) ? last : null);
        }
        public void ShowPage(string page)
        {
            if (pageByName.Count == 0) return;
            var kind = Kind; var available = KindPages();
            if (page == "LookPage") page = LastLookPages.TryGetValue(kind,out var look) && available.Contains(look) ? look : available.First(LookPages.Contains);
            if (page == null || !available.Contains(page)) page = available[0];
            CurrentPage = page; LastPages[kind] = page;
            var inLook = LookPages.Contains(page);
            if (inLook) LastLookPages[kind] = page;
            foreach (var pair in pageByName) pair.Value.Visibility = pair.Key == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var tab in tabs.Children.OfType<RadioButton>()) {
                var tag = (string)tab.Tag; var isLook = tag == "LookPage";
                tab.Visibility = isLook || available.Contains(tag) ? Visibility.Visible : Visibility.Collapsed;
                if ((isLook ? inLook : tag == page) && tab.IsChecked != true) tab.IsChecked = true;
            }
            lookTabsBorder.Visibility = inLook ? Visibility.Visible : Visibility.Collapsed;
            foreach (var tab in lookTabs.Children.OfType<RadioButton>()) {
                tab.Visibility = available.Contains((string)tab.Tag) ? Visibility.Visible : Visibility.Collapsed;
                if ((string)tab.Tag == page && tab.IsChecked != true) tab.IsChecked = true;
            }
        }
        private static readonly Lazy<Style> tabStyle = new Lazy<Style>(() => TabStyle(false)), subTabStyle = new Lazy<Style>(() => TabStyle(true));
        private static Style TabStyle(bool sub) => (Style)System.Windows.Markup.XamlReader.Parse(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='RadioButton'>" +
            "<Setter Property='Foreground' Value='{DynamicResource TextBrush}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Margin' Value='" + (sub ? "0,0,4,0" : "0,0,2,0") + "'/>" +
            "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'><Grid Background='Transparent'>" +
            (sub ? "<Border x:Name='Fill' CornerRadius='10' Background='{DynamicResource TextBrush}' Opacity='0.06'/><Border x:Name='Outline' CornerRadius='10' BorderThickness='1' BorderBrush='{DynamicResource GlyphBrush}' Visibility='Collapsed'/>" +
                   "<ContentPresenter x:Name='Label' Margin='10,3' HorizontalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/>"
                 : "<Border x:Name='Fill' CornerRadius='6,6,0,0' Background='{DynamicResource TextBrush}' Opacity='0'/><ContentPresenter x:Name='Label' Margin='9,6' HorizontalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/>" +
                   "<Border x:Name='Underline' Height='3' VerticalAlignment='Bottom' CornerRadius='1.5' Background='{DynamicResource GlyphBrush}' Visibility='Collapsed'/>") +
            "</Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='" + (sub ? ".12" : ".07") + "'/></Trigger>" +
            "<Trigger Property='IsChecked' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='" + (sub ? ".16" : ".12") + "'/>" +
            (sub ? "<Setter TargetName='Outline' Property='Visibility' Value='Visible'/>" : "<Setter TargetName='Underline' Property='Visibility' Value='Visible'/>") +
            "<Setter TargetName='Label' Property='TextElement.FontWeight' Value='SemiBold'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        private RadioButton Tab(Panel panel,string name,string title,string page,string tooltip,bool sub = false)
        {
            var tab = new RadioButton { Name = name, Content = title, Tag = page, ToolTip = tooltip, GroupName = sub ? "AchievementLookPages" : "AchievementEditorPages", Style = sub ? subTabStyle.Value : tabStyle.Value };
            tab.Checked += (s,e) => { if (page != CurrentPage && !(page == "LookPage" && LookPages.Contains(CurrentPage))) ShowPage(page); };
            panel.Children.Add(tab); return tab;
        }
        private StackPanel Page(string name) { var page = new StackPanel { Name = name, Tag = name }; pages.Children.Add(page); pageByName[name] = page; return page; }
        private T Only<T>(T element,params string[] kinds) where T : FrameworkElement { onlyFor[element] = kinds; return element; }
        private static TextBlock Heading(Panel panel,string text,bool first = false)
        {
            var heading = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,first ? 0 : 10,0,4), TextWrapping = TextWrapping.Wrap };
            heading.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush"); panel.Children.Add(heading); return heading;
        }
        private StackPanel Group(Panel panel,params string[] kinds) { var group = Only(new StackPanel(),kinds); panel.Children.Add(group); return group; }
        public AchievementWidgetSettingsView()
        {
            Content = body;
            var tabsBorder = new Border { Name = "PageTabs", BorderThickness = new Thickness(0,0,0,1), Margin = new Thickness(0,0,0,8), Child = tabs };
            tabsBorder.SetResourceReference(Border.BorderBrushProperty,"NormalBorderBrush"); body.Children.Add(tabsBorder);
            gamesTab = Tab(tabs,"GamesTab","Games","GamesPage","Which games to show, filters, sorting and how often to refresh");
            Tab(tabs,"AchievementsTab","Achievements","AchievementsPage","Which achievements to show, sorting, groups and rarity");
            Tab(tabs,"ContentTab","Content","ContentPage","What each card or row shows, rarity and points");
            Tab(tabs,"ProgressTab","Progress","ProgressPage","The look of the progress graphic");
            goalsTab = Tab(tabs,"GoalsTab","Goals","GoalsPage","Pinned games, their targets and goal notifications");
            Tab(tabs,"LookTab","Look","LookPage","Layout, text and colors");
            lookTabsBorder = new Border { Name = "LookTabs", Margin = new Thickness(0,0,0,8), Child = lookTabs, Visibility = Visibility.Collapsed }; body.Children.Add(lookTabsBorder);
            Tab(lookTabs,"LayoutTab","Layout","LayoutPage","Rows or cards, sizes, spacing and the card background",true);
            Tab(lookTabs,"TextTab","Text","TextPage","Sizes, styles and colors of every text",true);
            Tab(lookTabs,"ColorsTab","Colors","ColorsPage","Card colors",true);
            Tab(lookTabs,"LevelsTab","Levels","LevelsPage","Rarity tiers and trophy types: names, colors, badges, thresholds and which ones to show",true);
            body.Children.Add(pages);

            // Games: the game source (Goals and the list) and, for cards, which games to show.
            var games = Page("GamesPage");
            var source = Group(games,"goals","list"); Heading(source,"Game source",true);
            var sources = new ComboBox { SelectedValuePath = "Tag", Name = "GoalGameSource" };
            foreach (var option in new[] {
                new { Name = "Dashboard default", Value = AchievementGoalSource.DashboardDefault },
                new { Name = "Selected library game", Value = AchievementGoalSource.SelectedGame },
                new { Name = "Hovered StartPage game", Value = AchievementGoalSource.HoveredGame },
                new { Name = "Hovered game, otherwise selected game", Value = AchievementGoalSource.HoveredOrSelectedGame },
                new { Name = "Pinned games", Value = AchievementGoalSource.PinnedGames } })
                sources.Items.Add(new ComboBoxItem { Content = option.Name, Tag = option.Value });
            sources.SetBinding(ComboBox.SelectedValueProperty,Bind("GameSource")); source.Children.Add(sources);
            Check(source,"Keep last hovered game when leaving the shelf","KeepLastHoveredGame");
            var goalTarget = Group(source,"goals");
            Number(goalTarget,"Default target percentage (selected / hovered game)","TargetPercent");
            Hint(goalTarget,"Saved per-game targets (Goals tab) take priority over the default target.");
            // Step 25.5: the extension this widget reads (Recent achievements has it on the Achievements page).
            Heading(games,"Achievement data"); ChoiceField(games,"Achievement data from",typeof(AchievementDataSource),"DataSource");
            var cardGames = Group(games,"cards"); Heading(cardGames,"Games to show");
            var cardLimits = Columns(cardGames);
            NumberField(cardLimits,"Maximum games (0 = all)","Limit"); ChoiceField(cardLimits,"Sort games",typeof(AchievementGameOrder),"Order");
            NumberField(cardLimits,"Minimum achievement progress (%)","MinimumPercent"); NumberField(cardLimits,"Maximum remaining achievements (0 = any)","MaximumRemaining");
            NumberField(cardLimits,"Minimum achievements in the game (0 = any)","MinimumTotal");
            Heading(games,"Library filters");
            var gameChecks = Columns(games);
            Check(gameChecks,"Include hidden games","IncludeHidden"); Check(gameChecks,"Installed games only","InstalledOnly"); Check(gameChecks,"Favorite games only","FavoritesOnly");
            Only((FrameworkElement)Check(gameChecks,"Include fully unlocked games","IncludeCompleted"),"cards");
            Heading(games,"Refresh"); RefreshField(games);

            // Achievements: the list and Recent achievements.
            var achievements = Page("AchievementsPage"); Heading(achievements,"Achievements",true);
            var listColumns = Columns(achievements);
            Only(ChoiceField(listColumns,"Show achievements",typeof(AchievementListFilter),"ListFilter"),"list");
            listSortChoice = (ComboBox)ChoiceField(listColumns,"Sort achievements",typeof(AchievementListOrder),"ListOrder").Children.OfType<ComboBox>().First();
            NumberField(listColumns,"Maximum achievements (0 = all)","Limit");
            Only(ChoiceField(listColumns,"Group achievements by",typeof(AchievementListGrouping),"ListGrouping"),"list");
            var recentSource = Group(achievements,"recent"); ChoiceField(recentSource,"Achievement data from",typeof(AchievementDataSource),"DataSource");
            var recentOptions = Group(achievements,"recent");
            var recentLimits = Columns(recentOptions);
            NumberField(recentLimits,"Maximum achievements per game (0 = all)","PerGameLimit");
            NumberField(recentLimits,"Unlocked within last N days (0 = any date)","RecentDays");
            ChoiceField(recentLimits,"Group achievements by",typeof(RecentAchievementGrouping),"RecentGrouping");
            ChoiceField(recentLimits,"Group order",typeof(RecentAchievementGroupOrder),"RecentGroupOrder");
            Heading(recentOptions,"Games");
            var recentFilters = Columns(recentOptions);
            TextField(recentFilters,"Game name contains","GameNameFilter"); TextField(recentFilters,"Source name contains","SourceNameFilter"); TextField(recentFilters,"Platform name contains","PlatformNameFilter");
            var recentChecks = Columns(recentOptions);
            Check(recentChecks,"Include hidden games","IncludeHidden"); Check(recentChecks,"Installed games only","InstalledOnly"); Check(recentChecks,"Favorite games only","FavoritesOnly");
            Heading(achievements,"Rarity");
            var rarityFilter = Columns(achievements);
            NumberField(rarityFilter,"Only achievements unlocked by at most this % of players (100 = any)","MaximumRarity");
            Only((FrameworkElement)Check(rarityFilter,"Keep locked hidden achievements secret (no name or description)","HideHiddenLocked"),"list");
            Hint(achievements,"Rarity is the share of players who unlocked an achievement, as reported by the provider. Below 100, achievements without a rarity are left out.");
            var recentRefresh = Group(achievements,"recent"); Heading(recentRefresh,"Refresh"); RefreshField(recentRefresh);

            // Content: what each card or row shows.
            var content = Page("ContentPage"); Heading(content,"Show",true);
            var cardChecks = Only(Columns(content),"cards");
            Check(cardChecks,"Show artwork","ShowArtwork"); Check(cardChecks,"Show game title","ShowTitle");
            Check(cardChecks,"Show earned / total","ShowCounts"); Check(cardChecks,"Show percentage","ShowPercent"); Check(cardChecks,"Show remaining count","ShowRemaining");
            Check(cardChecks,"Show a progress graphic (its look is on the Progress tab)","ShowProgressGraphic");
            var click = Group(content,"cards"); ChoiceField(click,"When a card is clicked",typeof(AchievementClickAction),"ClickAction");
            var listChecks = Only(Columns(content),"list");
            Check(listChecks,"Show achievement icons","ShowArtwork"); Check(listChecks,"Show achievement names","ShowTitle");
            Check(listChecks,"Show descriptions","ShowDescription"); Check(listChecks,"Show game name","ShowCounts");
            Check(listChecks,"Show locked / unlocked state","ShowUnlockState"); Check(listChecks,"Show unlock date","ShowUnlockDate");
            Check(listChecks,"Show a game summary with its progress above the list","ShowListSummary");
            Check(listChecks,"Show progress inside locked achievements (for example 37/100)","ShowAchievementProgress");
            var recentShow = Only(Columns(content),"recent");
            Check(recentShow,"Show game-group progress bar","ShowGroupProgress"); Check(recentShow,"Show achievement icons","ShowArtwork");
            Check(recentShow,"Show achievement names","ShowTitle"); Check(recentShow,"Show descriptions","ShowDescription");
            Check(recentShow,"Show game name inside each achievement row","ShowRecentGameName"); Check(recentShow,"Show unlock date inside each achievement row","ShowRecentExtraDetails");
            var recentIcon = Only(Columns(content),"recent");
            Check(recentIcon,"Customize icon size","CustomizeRecentIconSize"); NumberField(recentIcon,"Icon size","ArtworkSize");
            var rarity = Group(content,"list","recent"); Heading(rarity,"Rarity and points");
            var rarityChecks = Columns(rarity);
            // Each text toggle has its icon toggle beside it (two columns: text on the left, icon on the right).
            Check(rarityChecks,"Show rarity","ShowRarity"); Check(rarityChecks,"Show rarity icon","ShowRarityBadge");
            Check(rarityChecks,"Show trophy type (bronze to platinum)","ShowTrophyType"); Check(rarityChecks,"Show trophy icon","ShowTrophyBadge");
            Check(rarityChecks,"Show points","ShowPoints"); Check(rarityChecks,"Color the rarity line by level","ColorByRarity");
            Only((FrameworkElement)Check(rarityChecks,"Color row borders by level","RarityBorders"),"list");
            var tiers = Columns(rarity);
            ChoiceField(tiers,"Rarity format",typeof(AchievementRarityFormat),"RarityFormat");
            Hint(rarity,"Names, colors, badges and thresholds of every rarity tier and trophy type are on Look > Levels. The rarity line uses the Rarity and points text style.");

            // Progress: the shared progress look (Step 25.4).
            var progress = Page("ProgressPage");
            var cardProgress = Group(progress,"cards","list");
            Only(Hint(cardProgress,"Drawn in the game summary and in the progress inside locked achievements (Content tab)."),"list");
            var cardLook = new ProgressLookEditor { Name = "ProgressLookEditor", Placeholders = ProgressLookEditor.AchievementPlaceholders + " Goals count as complete at their target.",
                Defaults = () => new AchievementWidgetSettings().ProgressLook };
            cardLook.SetBinding(DataContextProperty,new Binding("ProgressLook")); cardProgress.Children.Add(cardLook); this.cardLook = cardLook;
            var recentProgress = Group(progress,"recent");
            var recentLook = new ProgressLookEditor { Name = "RecentProgressLookEditor", Presets = new[] { "80%|{percent}%", "8/10|{value}/{total}" },
                Placeholders = "Use {percent} anywhere in the text (the group progress is a share, so {value} is between 0 and 1).",
                Defaults = () => new AchievementWidgetSettings().RecentProgressLook };
            recentLook.SetBinding(DataContextProperty,new Binding("RecentProgressLook")); recentProgress.Children.Add(recentLook);

            // Goals / Pinned games.
            var goals = Page("GoalsPage");
            pinnedDescription = Hint(goals,"");
            var notify = Group(goals,"goals");
            Check(notify,"Notify me when a goal is reached","NotifyGoalReached");
            Hint(notify,"A Playnite notification appears once when a pinned game goes from below its target to the target. Changing a target notifies again.");
            var add = new Button { Content = "Add pinned game", Margin = new Thickness(0,6,0,6), HorizontalAlignment = HorizontalAlignment.Left }; add.Click += AddGoal; goals.Children.Add(add);
            var items = new ItemsControl(); items.SetBinding(ItemsControl.ItemsSourceProperty,new Binding("Goals"));
            var template = new DataTemplate(typeof(AchievementGoal));
            var row = new FrameworkElementFactory(typeof(DockPanel)); row.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,0,6));
            var remove = new FrameworkElementFactory(typeof(Button)); remove.SetValue(ContentControl.ContentProperty,"Remove"); remove.SetValue(FrameworkElement.MarginProperty,new Thickness(6,0,0,0)); remove.SetValue(DockPanel.DockProperty,Dock.Right);
            remove.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e) => { if (DataContext is AchievementWidgetSettings options && (s as FrameworkElement)?.DataContext is AchievementGoal goal) options.Goals.Remove(goal); })); row.AppendChild(remove);
            var target = new FrameworkElementFactory(typeof(TextBox)); target.SetValue(FrameworkElement.WidthProperty,56.0); target.SetValue(TextBox.TextAlignmentProperty,TextAlignment.Center); target.SetValue(DockPanel.DockProperty,Dock.Right);
            var targetStyle = new Style(typeof(TextBox));
            var listTrigger = new DataTrigger { Binding = new Binding("WidgetId") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(AchievementWidgetSettingsView),1) }, Value = "GameAchievementList" };
            listTrigger.Setters.Add(new Setter(VisibilityProperty,Visibility.Collapsed)); targetStyle.Triggers.Add(listTrigger); target.SetValue(StyleProperty,targetStyle);
            target.SetBinding(TextBox.TextProperty,Bind("TargetPercent")); target.SetValue(FrameworkElement.ToolTipProperty,"Target percentage (1 to 100)"); row.AppendChild(target);
            var title = new FrameworkElementFactory(typeof(TextBlock)); title.SetBinding(TextBlock.TextProperty,new Binding("GameName")); title.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            title.SetValue(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center); title.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis); row.AppendChild(title);
            template.VisualTree = row; items.ItemTemplate = template; goals.Children.Add(items);

            // Look > Layout.
            var layout = Page("LayoutPage");
            var layoutChoices = Columns(layout);
            ChoiceField(layoutChoices,"Layout",typeof(AchievementCardLayout),"Layout"); ChoiceField(layoutChoices,"Text alignment",typeof(TextAlignment),"Alignment");
            NumberField(layoutChoices,"Columns per row (0 = automatic)","ColumnsPerRow");
            Hint(layout,"0: cards wrap by Card width and rows stack. A number puts that many cards or rows side by side; they stretch to fill the width (Card width is then not used).");
            var dimensions = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Name = "AppearanceDimensions" }; layout.Children.Add(dimensions);
            foreach (var pair in new[] { new[] { "Card width","CardWidth" },new[] { "Artwork size","ArtworkSize" }, new[] { "Space between cards","Spacing" },
                new[] { "Card padding","Padding" },new[] { "Corner radius","CornerRadius" },new[] { "Border width","BorderWidth" } }) {
                var field = new StackPanel { Margin = new Thickness(0,0,8,4) }; Number(field,pair[0],pair[1]); dimensions.Children.Add(field);
            }
            var opacityField = new StackPanel { Name = "CardOpacityField", Margin = new Thickness(0,0,8,4) };
            Label(opacityField,"Card background opacity");
            var opacity = new Grid(); opacity.ColumnDefinitions.Add(new ColumnDefinition()); opacity.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            var slider = new Slider { Name = "CardOpacitySlider", Minimum = 0, Maximum = 1, TickFrequency = .01, SmallChange = .01, LargeChange = .1,
                IsSnapToTickEnabled = true, AutoToolTipPlacement = System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft, AutoToolTipPrecision = 2, Margin = new Thickness(0,0,6,0) };
            slider.SetBinding(Slider.ValueProperty,Bind("BackgroundOpacity")); opacity.Children.Add(slider);
            var number = new TextBox { TextAlignment = TextAlignment.Center }; Grid.SetColumn(number,1);
            var binding = Bind("BackgroundOpacity"); binding.StringFormat = "0.00"; number.SetBinding(TextBox.TextProperty,binding); opacity.Children.Add(number); opacityField.Children.Add(opacity);
            layout.Children.Add(opacityField);

            // Look > Text.
            var perText = Page("TextPage");
            var textEditor = new TextSettingsSelector(); perText.Children.Add(textEditor);
            foreach (var entry in new[] { new[] { "Title","TitleSize","Bold","Italic","TitleColor" }, new[] { "Shared detail style","DetailSize","DetailBold","DetailItalic","DetailColor" } }) {
                var field = new StackPanel();
                recentTypographyChecks.Add(Check(field,"Customize text size and style","CustomizeRecentTypography"));
                var font = FontField(field,"Size",entry[1],entry[2],entry[3]);
                font.Children.Add(InlineTextColor(entry[4],"CustomTextColors"));
                textEditor.AddEntry(entry[0],field);
            }
            foreach (AchievementTextRole role in Enum.GetValues(typeof(AchievementTextRole))) {
                var field = new StackPanel { Margin = new Thickness(0,0,8,10) };
                field.SetBinding(DataContextProperty,new Binding("TextStyles["+role+"]"));
                var name = role == AchievementTextRole.GameName ? "Game name" : role == AchievementTextRole.UnlockState ? "Locked / unlocked" : role == AchievementTextRole.UnlockDate ? "Unlock date"
                    : role == AchievementTextRole.GroupTitle ? "Group headers" : role == AchievementTextRole.Rarity ? "Rarity and points" : role.ToString();
                Check(field,"Use shared style","UseDefaults");
                var custom = new StackPanel(); custom.SetBinding(IsEnabledProperty,new Binding("UseDefaults") { Converter = new InverseBoolConverter() });
                var font = FontField(custom,"Size","Size","Bold","Italic"); font.Children.Add(InlineTextColor("Color","UseCustomColor")); field.Children.Add(custom);
                textStyleFields[role] = textEditor.AddEntry(name,field);
            }

            // Look > Colors.
            var colors = Page("ColorsPage");
            var cardColors = Group(colors,"cards","list"); Heading(cardColors,"Cards and rows",true);
            Palette(cardColors,new[] { "Card background","CardColor" },new[] { "Card border","BorderColor" });
            BuildLevelsPage();

            var reset = new Button { Content = "Reset achievement widget settings", Margin = new Thickness(0,12,0,0), HorizontalAlignment = HorizontalAlignment.Left };
            reset.Click += (s,e) => {
                DependencyObject parent = this;
                while (parent != null) {
                    if ((parent as FrameworkElement)?.DataContext is ViewModels.Layout.GridNodeViewModel model) {
                        model.GridNode.ViewProperties.AchievementSettings = AchievementWidgetSettings.Create(model.GridNode.ViewProperties.ViewId); return;
                    }
                    parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
                }
            };
            body.Children.Add(reset); UpdateSourceVisibility();
        }
        // Step 25.5: Look > Levels. Color by (trophy type or rarity), badges, rarity thresholds, and one level at a time: its name,
        // color, badge shape and fill (with a preview) and whether its achievements are shown.
        private void BuildLevelsPage()
        {
            var levels = Page("LevelsPage"); Heading(levels,"Colors and badges",true);
            var general = Columns(levels);
            ChoiceField(general,"Color by",typeof(AchievementColorSource),"ColorSource");
            NumberField(general,"Icon size (px)","BadgeSize");
            Check(levels,"Trophy icon from rarity when there is no trophy type (like Playnite Achievements)","TrophyFromRarity");
            Hint(levels,"Only a few providers have trophy types (PlayStation-style games). Without one, Ultra rare shows platinum, Rare gold, Uncommon silver and the rest bronze.");
            Hint(levels,"Automatic uses the trophy type when an achievement has one (bronze, silver, gold and platinum each get their own color and badge) and its rarity otherwise.");
            Heading(levels,"Rarity thresholds");
            var tiers = Columns(levels);
            NumberField(tiers,"Ultra rare at or below (%)","UltraRareThreshold"); NumberField(tiers,"Rare at or below (%)","RareThreshold"); NumberField(tiers,"Uncommon at or below (%)","UncommonThreshold");
            Heading(levels,"Level");
            var picker = new ComboBox { Name = "LevelPicker", ItemTemplate = Converters.EnumDisplayConverter.Template, ItemsSource = AchievementLevels.All, Margin = new Thickness(0,0,0,6) };
            levels.Children.Add(picker);
            var editors = new Dictionary<AchievementLevel,FrameworkElement>();
            foreach (var level in AchievementLevels.All) {
                var panel = new StackPanel { Name = "Level" + level, Visibility = Visibility.Collapsed };
                panel.SetBinding(DataContextProperty,new Binding("LevelStyles[" + level + "]"));
                var top = new DockPanel { Margin = new Thickness(0,0,0,4) };
                var preview = new Image { Name = "LevelPreview" + level, Width = 32, Height = 32, Margin = new Thickness(0,0,8,0) }; DockPanel.SetDock(preview,Dock.Left); top.Children.Add(preview);
                var caption = new TextBlock { Text = AchievementLevels.DefaultName(level), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold };
                caption.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush"); top.Children.Add(caption); panel.Children.Add(top);
                var fields = Columns(panel);
                TextField(fields,"Name (empty = " + AchievementLevels.DefaultName(level) + ")","Name");
                var color = new PopupColorPicker { Label = "Color", ShowCustomColorOption = false, Margin = new Thickness(0,4,8,4) };
                color.SetBinding(PopupColorPicker.SelectedColorProperty,Bind("Color")); fields.Children.Add(color);
                ChoiceField(fields,"Badge shape",typeof(AchievementBadgeShape),"Badge"); ChoiceField(fields,"Badge fill",typeof(AchievementBadgeFill),"BadgeFill");
                Check(panel,"Show achievements of this level","Show");
                // The preview follows the level's shape, fill and color.
                System.ComponentModel.INotifyPropertyChanged watched = null; var current = level;
                void UpdatePreview() => preview.Source = Controls.AchievementBadges.For(current,panel.DataContext as AchievementLevelStyle);
                System.ComponentModel.PropertyChangedEventHandler changed = (s,e) => UpdatePreview();
                panel.DataContextChanged += (s,e) => { if (watched != null) watched.PropertyChanged -= changed; watched = e.NewValue as System.ComponentModel.INotifyPropertyChanged; if (watched != null) watched.PropertyChanged += changed; UpdatePreview(); };
                levels.Children.Add(panel); editors[level] = panel;
            }
            Hint(levels,"Automatic shape and fill follow Playnite Achievements: Common bronze triangle, Uncommon silver diamond, Rare gold pentagon, Ultra rare platinum hexagon, trophies for Bronze to Platinum. Hidden levels are left out of the list and Recent achievements.");
            picker.SelectionChanged += (s,e) => { foreach (var pair in editors) pair.Value.Visibility = picker.SelectedItem is AchievementLevel chosen && chosen == pair.Key ? Visibility.Visible : Visibility.Collapsed; };
            picker.SelectedIndex = 0;
        }
        private void RefreshField(Panel panel)
        {
            Check(panel,"Check for new achievements when a game closes","RefreshOnGameClosed");
            var columns = Columns(panel);
            Check(columns,"Also check every N seconds","PeriodicRefresh");
            var seconds = NumberField(columns,"Seconds (5 to 3600)","RefreshSeconds"); seconds.SetBinding(IsEnabledProperty,new Binding("PeriodicRefresh"));
            Hint(panel,"The widget checks when it appears, as soon as Playnite Achievements or SuccessStory saves new achievements and (if on) when a game closes. Checking every N seconds is only needed when an extension saves somewhere StartPage cannot watch.");
        }
        private static void Palette(Panel panel,params string[][] pairs)
        {
            var palette = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 }; panel.Children.Add(palette);
            foreach (var pair in pairs) {
                var picker = new PopupColorPicker { Label = pair[0], ShowCustomColorOption = false, Margin = new Thickness(0,4,8,4) };
                picker.SetBinding(PopupColorPicker.SelectedColorProperty,Bind(pair[1])); palette.Children.Add(picker);
            }
        }
        private sealed class InverseBoolConverter : IValueConverter
        {
            public object Convert(object value,Type type,object parameter,System.Globalization.CultureInfo culture) => !(value is bool flag && flag);
            public object ConvertBack(object value,Type type,object parameter,System.Globalization.CultureInfo culture) => !(value is bool flag && flag);
        }
        private static WrapPanel FontField(Panel panel,string title,string size,string bold,string italic)
        {
            Label(panel,title); var row = new WrapPanel(); panel.Children.Add(row);
            var number = new TextBox { Width = 48, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,4,0) };
            number.SetBinding(TextBox.TextProperty,Bind(size)); row.Children.Add(number);
            var b = FormattingToggle("B","Bold"); b.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Bind(bold)); row.Children.Add(b);
            var i = FormattingToggle("I","Italic"); i.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Bind(italic)); row.Children.Add(i);
            return row;
        }
        private static PopupColorPicker InlineTextColor(string property,string flag)
        {
            var picker = new PopupColorPicker { Margin = new Thickness(8,0,0,0), VerticalAlignment = VerticalAlignment.Center };
            picker.SetBinding(PopupColorPicker.SelectedColorProperty,Bind(property)); picker.SetBinding(PopupColorPicker.UseCustomColorProperty,Bind(flag)); return picker;
        }
        private static System.Windows.Controls.Primitives.ToggleButton FormattingToggle(string symbol,string name)
        {
            var label = new TextBlock { Text = symbol, FontFamily = new System.Windows.Media.FontFamily("Segoe UI"), FontSize = 16,
                FontWeight = symbol == "B" ? FontWeights.Bold : FontWeights.Normal, FontStyle = symbol == "I" ? FontStyles.Italic : FontStyles.Normal,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            label.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            var button = new System.Windows.Controls.Primitives.ToggleButton { Content = label, Width = 32, Height = 28,
                Margin = new Thickness(0,4,5,4), ToolTip = name };
            System.Windows.Automation.AutomationProperties.SetName(button,name); return button;
        }
        private static Binding Bind(string path) => new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, ValidatesOnExceptions = true };
        private static void Label(Panel panel,string text) { var label = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,6,0,2) }; label.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush"); panel.Children.Add(label); }
        private static void Number(Panel panel,string title,string property) { Label(panel,title); var box = new TextBox(); box.SetBinding(TextBox.TextProperty,Bind(property)); panel.Children.Add(box); }
        private static CheckBox Check(Panel panel,string title,string property) { var box = new CheckBox { Content = new TextBlock { Text = title, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0,4,0,0) }; box.SetResourceReference(Control.ForegroundProperty,"TextBrush"); box.SetBinding(CheckBox.IsCheckedProperty,Bind(property)); panel.Children.Add(box); return box; }
        // Shared layout kit (Controls/SettingsLayout.cs): related fields in responsive columns, labeled fields and hints.
        private static SettingsColumns Columns(Panel panel) { var columns = new SettingsColumns(); panel.Children.Add(columns); return columns; }
        private static SettingsField NumberField(Panel panel,string title,string property) { var field = new SettingsField { Label = title }; var box = new TextBox(); box.SetBinding(TextBox.TextProperty,Bind(property)); field.Children.Add(box); panel.Children.Add(field); return field; }
        private static void TextField(Panel panel,string title,string property) => NumberField(panel,title,property);
        private static SettingsField ChoiceField(Panel panel,string title,Type type,string property) { var field = new SettingsField { Label = title }; var box = new ComboBox { ItemsSource = Enum.GetValues(type), ItemTemplate = Converters.EnumDisplayConverter.Template }; box.SetBinding(ComboBox.SelectedItemProperty,Bind(property)); field.Children.Add(box); panel.Children.Add(field); return field; }
        private static SettingsHint Hint(Panel panel,string text) { var hint = new SettingsHint { Text = text, Margin = new Thickness(0,3,0,4) }; panel.Children.Add(hint); return hint; }
        private sealed class GameChoice : GenericItemOption { public Guid GameId { get; set; } }
        private void AddGoal(object sender,RoutedEventArgs e) {
            if (!(DataContext is AchievementWidgetSettings options)) return;
            var api = LandingPageExtension.Instance.PlayniteApi;
            Func<string,List<GenericItemOption>> search = text => api.Database.Games.Where(game => !options.Goals.Any(goal => goal.GameId == game.Id)
                && (string.IsNullOrWhiteSpace(text) || (game.Name ?? "").IndexOf(text,StringComparison.CurrentCultureIgnoreCase) >= 0))
                .OrderBy(game => game.Name).Take(100).Select(game => (GenericItemOption)new GameChoice { GameId = game.Id, Name = game.Name }).ToList();
            var choice = api.Dialogs.ChooseItemWithSearch(search(""),search,"Add pinned game","Search your library") as GameChoice;
            if (choice != null) options.Goals.Add(new AchievementGoal { GameId = choice.GameId, GameName = choice.Name });
        }
    }
}
