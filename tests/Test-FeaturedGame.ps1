# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$a = [Playnite.SDK.Models.Game]::new(); $a.Name = 'Alpha'; $a.Added = [datetime]::Now.AddDays(-10); $a.LastActivity = [datetime]::Now.AddDays(-1); $a.IsInstalled = $true
$b = [Playnite.SDK.Models.Game]::new(); $b.Name = 'Beta'; $b.Added = [datetime]::Now; $b.LastActivity = [datetime]::Now; $b.Hidden = $true; $b.Favorite = $true
$c = [Playnite.SDK.Models.Game]::new(); $c.Name = 'Gamma'; $c.Added = [datetime]::Now.AddDays(-2); $c.Favorite = $true
$library = [Playnite.SDK.Models.Game[]]@($a,$b,$c)
$settings = [LandingPage.Settings.FeaturedGameSettings]::new()
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings).Id -ne $a.Id) { throw 'Last played must exclude hidden games' }
$settings.Source = [LandingPage.Settings.FeaturedGameSource]::LastAdded
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings).Id -ne $c.Id) { throw 'Recently added selection failed' }
$settings.InstalledOnly = $true
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings).Id -ne $a.Id) { throw 'Installed filter failed' }
$settings.Source = [LandingPage.Settings.FeaturedGameSource]::Pinned; $settings.PinnedGameId = $b.Id
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings).Id -ne $b.Id) { throw 'Explicit pin should override automatic filters' }
$settings.PinnedGameId = [guid]::NewGuid()
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings)) { throw 'Missing pinned game must not silently select another game' }
$settings.InstalledOnly = $false; $settings.Source = [LandingPage.Settings.FeaturedGameSource]::RandomFavorite
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings).Id -ne $c.Id) { throw 'Random favorites filter failed' }
$settings.Source = [LandingPage.Settings.FeaturedGameSource]::Random
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$a.Id,$false).Id -ne $a.Id) { throw 'Random game changed on revisit' }
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$a.Id,$true).Id -eq $a.Id) { throw 'Another game repeated the current selection despite alternatives' }
$settings.Source = [LandingPage.Settings.FeaturedGameSource]::SelectedGame
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$c.Id).Id -ne $c.Id) { throw 'Library selection mode failed' }
if ([LandingPage.Models.FeaturedGameSelection]::Description('<p>Fish &amp; chips</p><br>Ready',100) -ne 'Fish & chips Ready') { throw 'Plain description conversion failed' }
if ([LandingPage.Models.FeaturedGameSelection]::Description('Long description',4) -ne ('Long' + [char]0x2026)) { throw 'Description truncation failed' }
if (!$settings.ShowTitle -or $settings.ShowGameDetails -or $settings.ShowLibraryDetails -or $settings.ShowScores -or $settings.ShowLinks) { throw 'New sections changed existing widget defaults' }
$settings.ShowTitle = $false; $settings.ShowGameDetails = $true; $settings.ShowLibraryDetails = $true
$settings.ShowScores = $true; $settings.ShowUserScore = $false; $settings.ShowLinks = $true
$settings.ArtworkStretch = [Windows.Media.Stretch]::Uniform
$settings.UseCustomSectionLayout = $true; $settings.EditSectionLayout = $true
$sectionLayout = $settings.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Scores)
$sectionLayout.X = 321; $sectionLayout.Y = 123; $sectionLayout.Width = 432; $sectionLayout.Height = 234
$properties = [LandingPage.Models.Layout.ViewProperties]::new(); $properties.ViewId = 'FeaturedGame'; $properties.FeaturedGameSettings = $settings
$copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Models.Layout.ViewProperties]).Invoke($null,@($properties))
if ($copy.FeaturedGameSettings.Source -ne $settings.Source -or [object]::ReferenceEquals($copy.FeaturedGameSettings,$settings)) { throw 'Featured game settings do not persist independently with the widget' }
if ($copy.FeaturedGameSettings.ShowTitle -or !$copy.FeaturedGameSettings.ShowGameDetails -or !$copy.FeaturedGameSettings.ShowLibraryDetails -or !$copy.FeaturedGameSettings.ShowScores -or $copy.FeaturedGameSettings.ShowUserScore -or !$copy.FeaturedGameSettings.ShowLinks) { throw 'Featured section/field settings were lost on profile round-trip' }
if ($copy.FeaturedGameSettings.ArtworkStretch -ne [Windows.Media.Stretch]::Uniform) { throw 'Artwork fit mode was lost on profile round-trip' }
$sectionCopy = $copy.FeaturedGameSettings.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Scores)
if (!$copy.FeaturedGameSettings.UseCustomSectionLayout -or $copy.FeaturedGameSettings.EditSectionLayout -or $sectionCopy.X -ne 321 -or $sectionCopy.Y -ne 123 -or $sectionCopy.Width -ne 432 -or $sectionCopy.Height -ne 234 -or [object]::ReferenceEquals($sectionCopy,$sectionLayout)) { throw 'Section geometry or temporary edit state did not round-trip correctly' }
$sectionCopy.X = -999; $sectionCopy.Width = 99999
if ($sectionCopy.X -ne 0 -or $sectionCopy.Width -ne 1400 -or $sectionLayout.X -ne 321) { throw 'Section layout bounds or independent profile copies failed' }
if ($copy.FeaturedGameSettings.SectionLayouts.Count -ne 9) { throw 'Default section layouts were duplicated during serialization' }
'Success: featured selection modes, hidden/installed filters, explicit/missing pins, random stability/shuffle, descriptions and independent settings serialization.'

foreach ($mode in [Enum]::GetValues([LandingPage.Settings.FeaturedArtworkSizing])) {
    $settings.ArtworkSizing = $mode
    $sizingCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($settings))
    if ($sizingCopy.ArtworkSizing -ne $mode) { throw ('Artwork sizing mode did not survive profile round-trip: ' + $mode) }
}
$legacyFit = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ArtworkStretch":2}',[LandingPage.Settings.FeaturedGameSettings])
if ($legacyFit.ArtworkSizing -ne [LandingPage.Settings.FeaturedArtworkSizing]::Fit) { throw 'Legacy Fit setting was not preserved' }
'PASS: all five artwork sizing modes persist, including existing Fit profiles.'

$settings.Source = [LandingPage.Settings.FeaturedGameSource]::HoveredGame
$settings.InstalledOnly = $false; $settings.IncludeHidden = $false
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$a.Id,$c.Id).Id -ne $c.Id) { throw 'Hovered selection failed' }
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$a.Id,$null)) { throw 'Empty hover source picked an unrelated game' }
$settings.Source = [LandingPage.Settings.FeaturedGameSource]::HoveredOrSelectedGame
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$a.Id,$c.Id).Id -ne $c.Id) { throw 'Hover did not take precedence over selection' }
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$a.Id,$null).Id -ne $a.Id) { throw 'Selected fallback failed' }
if ([LandingPage.Models.FeaturedGameSelection]::Select($library,$settings,$null,$false,$a.Id,$b.Id).Id -ne $a.Id) { throw 'Filtered hover did not fall back to selection' }
$settings.KeepLastHoveredGame = $false; $settings.HoverDelayMilliseconds = 75
$hoverCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($settings))
if ($hoverCopy.Source -ne $settings.Source -or $hoverCopy.KeepLastHoveredGame -or $hoverCopy.HoverDelayMilliseconds -ne 75) { throw 'Hover settings did not persist' }
'PASS: hovered selection, selected fallback, filtering, empty source and hover settings persistence.'

$longDescription = 'x' * 200001
if ([LandingPage.Models.FeaturedGameSelection]::Description($longDescription,0).Length -ne 200001) { throw 'Unlimited description was truncated' }
$settings.DescriptionLength = 99999
if ($settings.DescriptionLength -ne 99999) { throw 'Large description limit was rejected' }
$descriptionParts = [LandingPage.Models.FeaturedDescription]::Parse('<p>Before</p><img src="https://example.com/a.png"><p>After</p>',0,$true)
if ($descriptionParts.Count -ne 3 -or $descriptionParts[0].Text -ne 'Before' -or !$descriptionParts[1].ImageUri -or $descriptionParts[2].Text -ne 'After') { throw 'Description text/image ordering failed' }
$withoutImages = [LandingPage.Models.FeaturedDescription]::Parse('<p>Before</p><img src="https://example.com/a.png"><p>After</p>',0,$false)
if (@($withoutImages | Where-Object ImageUri).Count -ne 0 -or !$withoutImages[0].Text.Contains('After')) { throw 'Disabling description images lost the text or retained images' }
$limitedParts = [LandingPage.Models.FeaturedDescription]::Parse('<p>Before</p><img src="https://example.com/a.png"><p>After</p>',3,$true)
if ($limitedParts.Count -ne 1 -or $limitedParts[0].Text -ne ('Bef'+[char]0x2026)) { throw 'Text limit did not stop following description images' }
$blockedParts = [LandingPage.Models.FeaturedDescription]::Parse('<script>bad</script><!--<img src="https://example.com/hidden">--><img src="javascript:bad"><p>Visible</p>',0,$true)
if (@($blockedParts | Where-Object ImageUri).Count -ne 0 -or $blockedParts[0].Text -ne 'Visible') { throw 'Non-content description markup was rendered' }
$settings.DescriptionLength = 0; $settings.ShowDescriptionImages = $true; $settings.AutoScrollContent = $true; $settings.AutoScrollSpeed = 37; $settings.PauseAutoScrollOnHover = $false
$descriptionCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($settings))
if ($descriptionCopy.DescriptionLength -ne 0 -or !$descriptionCopy.ShowDescriptionImages -or !$descriptionCopy.AutoScrollContent -or $descriptionCopy.AutoScrollSpeed -ne 37 -or $descriptionCopy.PauseAutoScrollOnHover) { throw 'Description/scroll settings did not persist' }
'PASS: unlimited/large descriptions, optional ordered images, truncation, plain content filtering and scrolling settings persistence.'

$settings.SectionAppearance.Enabled = $true; $settings.SectionAppearance.Background = '#123456'
$styledSection = $settings.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Description)
$styledSection.OverrideAppearance = $true; $styledSection.Appearance.Enabled = $true; $styledSection.Appearance.Background = '#654321'; $styledSection.Appearance.Padding = 17
$styledCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($settings))
$copiedSection = $styledCopy.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Description)
if (!$styledCopy.SectionAppearance.Enabled -or $styledCopy.SectionAppearance.Background -ne '#123456' -or !$copiedSection.OverrideAppearance -or $copiedSection.Appearance.Background -ne '#654321' -or $copiedSection.Appearance.Padding -ne 17) { throw 'Section appearance did not persist' }
$copiedSection.Appearance.Background = '#ABCDEF'
if ($styledSection.Appearance.Background -ne '#654321' -or $styledCopy.SectionAppearance.Background -ne '#123456') { throw 'Section appearance instances are shared across profiles or global/local scopes' }
$styledCopy.ResetSectionLayout()
if (!$styledCopy.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Description).OverrideAppearance -or $styledCopy.GetSectionLayout([LandingPage.Settings.FeaturedGameSection]::Description).Appearance.Background -ne '#ABCDEF') { throw 'Resetting section positions discarded section appearance' }
'PASS: shared/local appearance persistence, independent profile copies and appearance preservation on layout reset.'

foreach ($imageHtml in @(
    '<img src="" data-src="https://example.com/lazy.png">',
    '<img src="data:image/gif;base64,AAAA" data-original="https://example.com/original.png">',
    '<img data-lazy-src="//example.com/lazy.png">',
    '<img srcset="https://example.com/small.png 1x, https://example.com/large.png 2x">'
)) {
    if (@([LandingPage.Models.FeaturedDescription]::Parse($imageHtml,0,$true) | Where-Object ImageUri).Count -ne 1) { throw ('Description lazy image was not recognized: ' + $imageHtml) }
}
'PASS: lazy-loaded, placeholder, protocol-relative and srcset description images.'

$htmlSource = '<h2>Heading</h2><p><b>Bold</b> and <i>italic</i><br>Next line</p><ul><li>First</li><li>Second</li></ul>'
if ([LandingPage.Models.FeaturedDescription]::Html($htmlSource,0,$true) -ne $htmlSource) { throw 'Unlimited formatted description changed its markup' }
$limitedHtml = [LandingPage.Models.FeaturedDescription]::Html('<p><b>Long description</b></p>',4,$true)
if ($limitedHtml -ne ('<p><b>Long'+[char]0x2026+'</b></p>')) { throw 'Formatted truncation did not preserve/close tags' }
if ([LandingPage.Models.FeaturedDescription]::Html('<p>A<img src="https://example.com/a.png">B</p>',0,$false).Contains('<img')) { throw 'HTML image toggle retained an image' }
if (![LandingPage.Models.FeaturedDescription]::Html('<img src="" data-src="https://example.com/lazy.png">',0,$true).Contains('src="https://example.com/lazy.png"')) { throw 'HTML renderer did not receive a usable lazy image source' }
if (![LandingPage.Settings.FeaturedGameSettings]::new().PreserveDescriptionFormatting) { throw 'HTML formatting should be enabled by default' }
'PASS: HTML structure, unlimited markup, balanced truncation, image filtering and lazy image normalization.'

# Step 25.3: new sources, first-N candidates, rotation order, favorites filter and empty behavior.
$g1 = [Playnite.SDK.Models.Game]::new(); $g1.Name = 'One'; $g1.Playtime = 500; $g1.UserScore = 70; $g1.CriticScore = 95; $g1.Modified = [datetime]::Now.AddDays(-3); $g1.Favorite = $true
$g2 = [Playnite.SDK.Models.Game]::new(); $g2.Name = 'Two'; $g2.Playtime = 900; $g2.UserScore = 90; $g2.CriticScore = 60; $g2.Modified = [datetime]::Now
$g3 = [Playnite.SDK.Models.Game]::new(); $g3.Name = 'Three'; $g3.Playtime = 0; $g3.UserScore = 80
$pool = [Playnite.SDK.Models.Game[]]@($g1,$g2,$g3)
$options = [LandingPage.Settings.FeaturedGameSettings]::new()
if ($options.CandidateCount -ne 1 -or $options.RotateMinutes -ne 0 -or $options.FavoritesOnly -or $options.EmptyBehavior -ne [LandingPage.Settings.FeaturedEmptyBehavior]::Fallback) { throw 'New source options changed the defaults' }
$options.Source = [LandingPage.Settings.FeaturedGameSource]::MostPlayed
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g2.Id) { throw 'Most played picked the wrong game' }
$options.Source = [LandingPage.Settings.FeaturedGameSource]::TopRated
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g2.Id) { throw 'Top rated (user score) picked the wrong game' }
$options.TopRatedScore = [LandingPage.Models.ShelfScoreField]::Critic
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g1.Id) { throw 'Top rated (critic score) picked the wrong game' }
$options.Source = [LandingPage.Settings.FeaturedGameSource]::RecentlyUpdated
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g2.Id) { throw 'Recently updated picked the wrong game' }
$options.Source = [LandingPage.Settings.FeaturedGameSource]::RandomUnplayed
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g3.Id) { throw 'Random never played picked a played game' }
$options.Source = [LandingPage.Settings.FeaturedGameSource]::MostPlayed; $options.CandidateCount = 2
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options,$g1.Id,$false).Id -ne $g1.Id) { throw 'First-N selection did not keep the current game' }
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options,$g2.Id,$true).Id -ne $g1.Id -or [LandingPage.Models.FeaturedGameSelection]::Select($pool,$options,$g1.Id,$true).Id -ne $g2.Id) { throw 'Another game / rotation did not cycle through the first N games' }
$options.CandidateCount = 1; $options.FavoritesOnly = $true
if ([LandingPage.Models.FeaturedGameSelection]::Select($pool,$options).Id -ne $g1.Id) { throw 'Favorites only was ignored' }
if (!$options.IsSortedSource -or $options.IsRandomSource) { throw 'Source kind helpers are wrong' }
$options.CandidateCount = 999; $options.RotateMinutes = -5
if ($options.CandidateCount -ne 50 -or $options.RotateMinutes -ne 0) { throw 'Source option bounds failed' }
'PASS: most played, top rated, recently updated, never played, first-N cycling, favorites only and bounds.'

# Look options: defaults keep the earlier look, values persist, old cover choice maps to the artwork type.
$look = [LandingPage.Settings.FeaturedGameSettings]::new()
if ($look.ArtworkType -ne [LandingPage.Settings.FeaturedArtworkType]::Background -or !$look.TitleBold -or $look.ShowLogo -or $look.ShowSubtitle -or $look.TextShadow -or $look.FieldLayout -ne [LandingPage.Models.ShelfInfoLayout]::Lines -or !$look.NameEachField -or $look.ScoreFormat -ne [LandingPage.Settings.FeaturedScoreFormat]::Number -or $look.LinkStyle -ne [LandingPage.Settings.FeaturedLinkStyle]::Buttons -or $look.ButtonStyle -ne [LandingPage.Settings.FeaturedButtonStyle]::Theme -or $look.OverlayStyle -ne [LandingPage.Settings.FeaturedOverlayStyle]::Solid -or $look.ArtworkMotion -ne [LandingPage.Settings.FeaturedArtworkMotion]::None -or $look.GameTransition -ne [LandingPage.Settings.FeaturedGameTransition]::None -or $look.ShowSimilarGames -or $look.ArtworkClickAction -ne [LandingPage.Models.GameClickAction]::Nothing -or $look.DetailsHeading -ne 'Game details' -or $look.ArtworkHorizontalAlignment -ne [Windows.HorizontalAlignment]::Stretch) { throw 'Step 25.3 options changed the earlier defaults' }
$legacyCover = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"UseCoverArtwork":true}',[LandingPage.Settings.FeaturedGameSettings])
if ($legacyCover.ArtworkType -ne [LandingPage.Settings.FeaturedArtworkType]::Cover) { throw 'Old cover artwork choice was not kept' }
$look.ArtworkType = [LandingPage.Settings.FeaturedArtworkType]::Trailer; $look.TitleMaxLines = 2; $look.ShowLogo = $true; $look.FieldLayout = [LandingPage.Models.ShelfInfoLayout]::Chips
$look.ScoreFormat = [LandingPage.Settings.FeaturedScoreFormat]::Stars; $look.LinkFilter = 'Steam, Wiki'; $look.ButtonStyle = [LandingPage.Settings.FeaturedButtonStyle]::Pill; $look.ButtonColor = 'not a color'
$look.ShowSimilarGames = $true; $look.SimilarCount = 4; $look.ArtworkMotion = [LandingPage.Settings.FeaturedArtworkMotion]::PanAndZoom; $look.HeadingSize = -3; $look.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Ring
$lookCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($look))
if ($lookCopy.ArtworkType -ne [LandingPage.Settings.FeaturedArtworkType]::Trailer -or $lookCopy.UseCoverArtwork -or $lookCopy.TitleMaxLines -ne 2 -or !$lookCopy.ShowLogo -or $lookCopy.FieldLayout -ne [LandingPage.Models.ShelfInfoLayout]::Chips -or $lookCopy.ScoreFormat -ne [LandingPage.Settings.FeaturedScoreFormat]::Stars -or $lookCopy.LinkFilter -ne 'Steam, Wiki' -or $lookCopy.ButtonColor -ne '#3A7BD5' -or !$lookCopy.ShowSimilarGames -or $lookCopy.SimilarCount -ne 4 -or $lookCopy.ArtworkMotion -ne [LandingPage.Settings.FeaturedArtworkMotion]::PanAndZoom -or $lookCopy.HeadingSize -ne 0 -or $lookCopy.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::Ring) { throw 'Step 25.3 options did not round-trip (or invalid values were kept)' }
$look.ArtworkType = [LandingPage.Settings.FeaturedArtworkType]::Cover
if (!$look.UseCoverArtwork) { throw 'Cover artwork type did not keep UseCoverArtwork in sync' }
'PASS: look defaults, legacy cover mapping, invalid color fallback, clamping and profile round-trip of the new options.'

# Copying the source or the text look to other game widgets.
$from = [LandingPage.Settings.FeaturedGameSettings]::new(); $from.Source = [LandingPage.Settings.FeaturedGameSource]::Pinned; $from.PinnedGameId = $g1.Id; $from.HoverDelayMilliseconds = 40; $from.TitleSize = 50; $from.FieldLayout = [LandingPage.Models.ShelfInfoLayout]::Row; $from.ShowDescription = $false
$to = [LandingPage.Models.GameDetailWidgets]::CreateSettings('GameDetailTitle')
$from.CopySourceTo($to)
if ($to.Source -ne $from.Source -or $to.PinnedGameId -ne $g1.Id -or $to.HoverDelayMilliseconds -ne 40 -or $to.TitleSize -eq 50) { throw 'Copy game source copied too little or too much' }
$from.CopyTextLookTo($to)
if ($to.TitleSize -ne 50 -or $to.FieldLayout -ne [LandingPage.Models.ShelfInfoLayout]::Row -or !$to.ShowDescription) { throw 'Copy text look copied too little or too much' }
foreach ($name in [LandingPage.Settings.FeaturedGameSettings]::SourceProperties + [LandingPage.Settings.FeaturedGameSettings]::TextLookProperties) { if (![LandingPage.Settings.FeaturedGameSettings].GetProperty($name)) { throw "Unknown property in copy lists: $name" } }
'PASS: copy game source and copy text look.'

# Similar games: shared series/developers/genres rank first; hidden, the game itself and no match are left out.
$seriesId = [guid]::NewGuid(); $devId = [guid]::NewGuid(); $genreId = [guid]::NewGuid(); $tagId = [guid]::NewGuid()
function New-TestGame($name,$series,$devs,$genres,$tags,[bool]$hidden = $false) {
    $game = [Playnite.SDK.Models.Game]::new(); $game.Name = $name; $game.Hidden = $hidden
    if ($series) { $ids = [Collections.Generic.List[guid]]::new(); $ids.Add([guid]$series); $game.SeriesIds = $ids }
    if ($devs) { $ids = [Collections.Generic.List[guid]]::new(); $ids.Add([guid]$devs); $game.DeveloperIds = $ids }
    if ($genres) { $ids = [Collections.Generic.List[guid]]::new(); $ids.Add([guid]$genres); $game.GenreIds = $ids }
    if ($tags) { $ids = [Collections.Generic.List[guid]]::new(); $ids.Add([guid]$tags); $game.TagIds = $ids }
    $game
}
$base = New-TestGame 'Base' $seriesId $devId $genreId $tagId
$sameSeries = New-TestGame 'Sequel' $seriesId $null $null $null
$sameGenre = New-TestGame 'Genre mate' $null $null $genreId $null
$sameTag = New-TestGame 'Tag mate' $null $null $null $tagId
$hiddenMatch = New-TestGame 'Hidden sequel' $seriesId $devId $genreId $tagId $true
$unrelated = New-TestGame 'Unrelated' $null $null $null $null
$similarOptions = [LandingPage.Settings.FeaturedGameSettings]::new(); $similarOptions.SimilarCount = 10
$found = @([LandingPage.Models.SimilarGames]::Find($base,[Playnite.SDK.Models.Game[]]@($base,$sameTag,$sameGenre,$sameSeries,$hiddenMatch,$unrelated),$similarOptions))
if (($found | ForEach-Object Name) -join ',' -ne 'Sequel,Genre mate,Tag mate') { throw ('Similar games order or filtering is wrong: ' + (($found | ForEach-Object Name) -join ',')) }
$similarOptions.SimilarByTags = $false; $similarOptions.SimilarCount = 1
$found = @([LandingPage.Models.SimilarGames]::Find($base,[Playnite.SDK.Models.Game[]]@($base,$sameTag,$sameGenre,$sameSeries),$similarOptions))
if ($found.Count -ne 1 -or $found[0].Name -ne 'Sequel') { throw 'Similar games count or match options were ignored' }
$similarOptions.IncludeHidden = $true; $similarOptions.SimilarCount = 10
if (@([LandingPage.Models.SimilarGames]::Find($base,[Playnite.SDK.Models.Game[]]@($base,$hiddenMatch),$similarOptions)).Count -ne 1) { throw 'Include hidden games was ignored by similar games' }
'PASS: similar games ranking, match options, count, hidden games and the game itself.'

# Links: http(s) only, filter by name in the given order, limit.
$links = [Collections.ObjectModel.ObservableCollection[Playnite.SDK.Models.Link]]::new()
foreach ($pair in @(@('Wikipedia','https://en.wikipedia.org/x'),@('Steam store','https://store.steampowered.com/app/1'),@('Local','file:///c:/x'),@('Official','http://example.com'))) { $links.Add([Playnite.SDK.Models.Link]::new($pair[0],$pair[1])) }
$filtered = @([LandingPage.Views.FeaturedGameView]::FilterLinks($links,'steam, wiki',0))
if (($filtered | ForEach-Object Name) -join ',' -ne 'Steam store,Wikipedia') { throw 'Link filter did not keep the given order' }
if (@([LandingPage.Views.FeaturedGameView]::FilterLinks($links,'',2)).Count -ne 2 -or @([LandingPage.Views.FeaturedGameView]::FilterLinks($links,'',0)).Count -ne 3) { throw 'Link limit or web-only filtering failed' }
'PASS: link filtering, order and limit.'

# Store suggestions (offline samples of Steam's "More like this" page and GOG's recommendations API).
$steamHtml = @'
<div id="released"><div class="similar_grid_item"><a role="button" class="similar_grid_capsule"  data-ds-appid="400" data-ds-itemkey="App_400" href="https://store.steampowered.com/app/400/Portal/?snr=1_300"><img src="https://x/apps/400/capsule_616x353.jpg"></a></div>
<div class="similar_grid_item"><a role="button" class="similar_grid_capsule"  data-ds-appid="455660" href="https://store.steampowered.com/app/408650/ChromaGun/?snr=1"><img src="x"></a></div>
<div class="similar_grid_item"><a role="button" class="similar_grid_capsule"  data-ds-appid="620" href="https://store.steampowered.com/app/620/Portal_2/"></a></div>
<div class="similar_grid_item"><a role="button" class="similar_grid_capsule"  data-ds-appid="400" href="https://store.steampowered.com/app/400/Portal/?snr=2"></a></div></div>
<div id="comingsoon"><a role="button" class="similar_grid_capsule"  data-ds-appid="999" href="https://store.steampowered.com/app/999/Upcoming/"></a></div>
'@
$steam = @([LandingPage.Models.StoreSimilarGames]::ParseSteam($steamHtml,'620'))
if ($steam.Count -ne 2 -or $steam[0].Id -ne '400' -or $steam[0].Name -ne 'Portal' -or $steam[1].Id -ne '408650' -or $steam[1].Name -ne 'ChromaGun' -or $steam[0].StoreUrl -ne 'https://store.steampowered.com/app/400/' -or $steam[0].Store -ne 'Steam' -or !$steam[0].ImageUrl.Contains('/400/library_600x900.jpg')) { throw ('Steam similar games parsed wrongly: ' + (($steam | ForEach-Object { $_.Id + '=' + $_.Name }) -join ', ')) }
if (@([LandingPage.Models.StoreSimilarGames]::ParseSteam('<html>no list</html>',$null)).Count -ne 0) { throw 'Steam page without a similar list returned games' }
$gogJson = '{"user":null,"context":"similar_games","products":[{"product_id":1294162796,"details":{"title":"Fates of Ort","image_url":"https://images.gog-statics.com/a.jpg","image_horizontal_url":"https://images.gog-statics.com/b.png","store_url":"https://www.gog.com/en/game/fates_of_ort"}},{"product_id":1207658924,"details":{"title":"Self"}}]}'
$gog = @([LandingPage.Models.StoreSimilarGames]::ParseGog($gogJson,'1207658924'))
if ($gog.Count -ne 1 -or $gog[0].Id -ne '1294162796' -or $gog[0].Name -ne 'Fates of Ort' -or $gog[0].StoreUrl -ne 'https://www.gog.com/en/game/fates_of_ort' -or $gog[0].ImageUrl -ne 'https://images.gog-statics.com/a.jpg') { throw 'GOG similar games parsed wrongly' }
$steamGame = [Playnite.SDK.Models.Game]::new(); $steamGame.Name = 'Portal'; $steamGame.PluginId = [LandingPage.Models.StoreSimilarGames]::SteamPluginId; $steamGame.GameId = '400'
$gogGame = [Playnite.SDK.Models.Game]::new(); $gogGame.PluginId = [LandingPage.Models.StoreSimilarGames]::GogPluginId; $gogGame.GameId = '1207658924'
$otherGame = [Playnite.SDK.Models.Game]::new(); $otherGame.PluginId = [guid]::NewGuid(); $otherGame.GameId = '123'
if ([LandingPage.Models.StoreSimilarGames]::StoreFor($steamGame) -ne 'Steam' -or [LandingPage.Models.StoreSimilarGames]::StoreFor($gogGame) -ne 'GOG' -or [LandingPage.Models.StoreSimilarGames]::StoreFor($otherGame)) { throw 'Store detection from the library plugin failed' }
$ownedIndex = [LandingPage.Models.StoreSimilarGames]::OwnedIndex([Playnite.SDK.Models.Game[]]@($steamGame,$gogGame,$otherGame))
if ($ownedIndex.Count -ne 2 -or $ownedIndex['Steam:400'].Name -ne 'Portal') { throw 'Owned store games were not indexed' }
# Step 26.2: only the store results used last stay in memory.
$storeType = [LandingPage.Models.StoreSimilarGames]; $storeFlags = [Reflection.BindingFlags]'Static,NonPublic'
$realDownload = $storeType.GetField('Download',$storeFlags).GetValue($null)
Add-Type -TypeDefinition 'public static class StoreAsk { public static int Count; public static System.Func<string,System.Threading.Tasks.Task<string>> Get = url => { Count++; return System.Threading.Tasks.Task.FromResult(""); }; }'
$storeType.GetField('Download',$storeFlags).SetValue($null,[StoreAsk]::Get)
try {
    foreach ($id in 1..60) { $steamGame.GameId = "$id"; [void]$storeType::GetAsync($steamGame).Result }
    if ($storeType.GetProperty('ResultCount',$storeFlags).GetValue($null) -ne 50 -or [StoreAsk]::Count -ne 60) { throw 'Similar games results are not limited to 50 games' }
    $steamGame.GameId = '60'; [void]$storeType::GetAsync($steamGame).Result; if ([StoreAsk]::Count -ne 60) { throw 'A recent similar games result is asked again' }
    $steamGame.GameId = '1'; [void]$storeType::GetAsync($steamGame).Result; if ([StoreAsk]::Count -ne 61) { throw 'The oldest similar games result was kept' }
} finally { $storeType.GetField('Download',$storeFlags).SetValue($null,$realDownload); $steamGame.GameId = '400' }
$storeOptions = [LandingPage.Settings.FeaturedGameSettings]::new()
if ($storeOptions.SimilarSource -ne [LandingPage.Settings.SimilarGamesSource]::Library -or $storeOptions.SimilarGroupBy -ne [LandingPage.Settings.SimilarGamesGrouping]::None -or $storeOptions.SimilarHideOwnedStoreGames -or !$storeOptions.SimilarShowSourceNote) { throw 'Store suggestion options changed the defaults' }
$storeOptions.SimilarSource = [LandingPage.Settings.SimilarGamesSource]::LibraryAndStores; $storeOptions.SimilarGroupBy = [LandingPage.Settings.SimilarGamesGrouping]::Source; $storeOptions.SimilarHideOwnedStoreGames = $true; $storeOptions.SimilarShowSourceNote = $false
$storeCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($storeOptions))
if ($storeCopy.SimilarSource -ne [LandingPage.Settings.SimilarGamesSource]::LibraryAndStores -or $storeCopy.SimilarGroupBy -ne [LandingPage.Settings.SimilarGamesGrouping]::Source -or !$storeCopy.SimilarHideOwnedStoreGames -or $storeCopy.SimilarShowSourceNote) { throw 'Store suggestion options did not round-trip' }
'PASS: Steam and GOG similar-game parsing, own game and duplicates left out, store detection, owned index and options.'

# Similar games filter (include/exclude lists like a shelf's Filters page).
$rpg = [guid]::NewGuid(); $shooter = [guid]::NewGuid(); $steamSource = [guid]::NewGuid()
function New-FilterGame($name,$genre,$source,[bool]$favorite) {
    $game = New-TestGame $name $seriesId $null $null $null
    if ($genre) { $ids = [Collections.Generic.List[guid]]::new(); $ids.Add([guid]$genre); $game.GenreIds = $ids }
    if ($source) { $game.SourceId = [guid]$source }; $game.Favorite = $favorite; $game
}
$fRpg = New-FilterGame 'Rpg steam' $rpg $steamSource $true
$fShooter = New-FilterGame 'Shooter steam' $shooter $steamSource $false
$fNoGenre = New-FilterGame 'No genre' $null $null $false
$filter = [LandingPage.Settings.GameListFilter]::new()
if (!$filter.IsEmpty -or !$filter.Matches($fShooter)) { throw 'Empty filter must match every game' }
$filter.Set('Genres',$false,$rpg,$true)
if (!$filter.Matches($fRpg) -or $filter.Matches($fShooter) -or $filter.Matches($fNoGenre)) { throw 'Include list failed' }
$filter.Set('Genres',$false,[guid]::Empty,$true)
if (!$filter.Matches($fNoGenre)) { throw '(None) did not match games without a genre' }
$filter.Set('Sources',$true,$steamSource,$true)
if ($filter.Matches($fRpg) -or !$filter.Matches($fNoGenre)) { throw 'Exclusion did not win over inclusion' }
$signature = $filter.Signature; $filter.Set('Sources',$true,$steamSource,$false)
if ($filter.Signature -eq $signature) { throw 'Filter signature did not change' }
$filter.Clear(); $filter.FavoritesOnly = $true
if (!$filter.Matches($fRpg) -or $filter.Matches($fShooter)) { throw 'Favorites only failed' }
$filtered = [LandingPage.Settings.FeaturedGameSettings]::new(); $filtered.SimilarFilter.Set('Genres',$false,$shooter,$true)
$changed = $false; $filtered.add_PropertyChanged({ param($s,$e) if ($e.PropertyName -eq 'SimilarFilter') { $script:changed = $true } })
$filtered.SimilarFilter.Set('Tags',$true,[guid]::NewGuid(),$true)
if (!$changed) { throw 'Changing the filter did not notify the widget settings' }
$base2 = New-TestGame 'Base2' $seriesId $null $null $null
$found = @([LandingPage.Models.SimilarGames]::Find($base2,[Playnite.SDK.Models.Game[]]@($base2,$fRpg,$fShooter,$fNoGenre),$filtered))
if ($found.Count -ne 1 -or $found[0].Name -ne 'Shooter steam') { throw 'Similar games ignored the filter' }
$filterCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($filtered))
if (!$filterCopy.SimilarFilter.Get('Genres',$false).Contains($shooter) -or $filterCopy.SimilarFilter.Get('Tags',$true).Count -ne 1 -or [object]::ReferenceEquals($filterCopy.SimilarFilter,$filtered.SimilarFilter)) { throw 'Similar games filter did not round-trip' }
$oldSettings = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowSimilarGames":true}',[LandingPage.Settings.FeaturedGameSettings])
if (!$oldSettings.SimilarFilter.IsEmpty -or !$oldSettings.TrailerFromSteam) { throw 'Older settings did not get an empty filter and the Steam trailer default' }
'PASS: similar games filter include/exclude/(None)/favorites, signature, notification, ranking with filter and round-trip.'

# Steam trailer addresses: streamed over http (WPF cannot open https), 480p first unless high quality, microtrailer beside the playlist.
$movie = [LandingPage.Models.SteamMovie]::new(); $movie.Id = '257202269'; $movie.DashUrl = 'https://video.akamai.steamstatic.com/store_trailers/3159330/945119520/abc/1758297532/dash_h264.mpd?t=1'
$urls = @([LandingPage.Models.SteamTrailers]::FullTrailerUrls($movie,$false))
if ($urls[0] -ne 'https://video.akamai.steamstatic.com/store_trailers/257202269/movie480.mp4' -or $urls[1] -notlike '*/movie_max.mp4' -or $urls[2] -ne 'https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/257202269/movie480.mp4') { throw ('Steam trailer addresses wrong: ' + ($urls -join ', ')) }
if (@([LandingPage.Models.SteamTrailers]::FullTrailerUrls($movie,$true))[0] -notlike '*/movie_max.mp4') { throw 'High quality did not try movie_max first' }
if ([LandingPage.Models.SteamTrailers]::MicrotrailerUrl($movie) -ne 'https://video.akamai.steamstatic.com/store_trailers/3159330/945119520/abc/1758297532/microtrailer.mp4') { throw 'Microtrailer address wrong' }
if ([LandingPage.Models.SteamTrailers]::Playable('https://video.akamai.steamstatic.com/a.mp4').Scheme -ne 'http' -or ![LandingPage.Models.SteamTrailers]::Playable('C:\x\a.mp4').IsFile) { throw 'Playable address conversion wrong' }
$trailerDefaults = [LandingPage.Settings.FeaturedGameSettings]::new()
if (!$trailerDefaults.TrailerFromSteam -or $trailerDefaults.TrailerDownloadFromSteam -or $trailerDefaults.TrailerSteamHighQuality -or $trailerDefaults.TrailerShowArtworkBehind -or $trailerDefaults.TrailerEndShowArtwork) { throw 'Trailer option defaults wrong' }
'PASS: Steam trailer addresses, http playback, microtrailer and trailer option defaults.'

# Steam sends "data": [] for apps without store data (a crash in the first version), and newer trailers only as DASH.
if (@([LandingPage.Models.SteamTrailers]::Movies('{"3220090":{"success":true,"data":[]}}','3220090')).Count) { throw 'Empty Steam data returned trailers' }
$dashMovies = @([LandingPage.Models.SteamTrailers]::Movies('{"1":{"success":true,"data":{"movies":[{"id":5,"dash_h264":"https://v/x/dash_h264.mpd?t=1"},{"id":6,"highlight":true}]}}}','1'))
if ($dashMovies.Count -ne 2 -or $dashMovies[0].Id -ne '6' -or $dashMovies[1].DashUrl -ne 'https://v/x/dash_h264.mpd?t=1') { throw 'Steam movies parsed wrongly' }
$mpd = @'
<?xml version='1.0' encoding='utf-8'?>
<MPD xmlns="urn:mpeg:dash:schema:mpd:2011" type="static" mediaPresentationDuration="PT55.5S">
 <Period id="0" start="PT0.0S">
  <AdaptationSet id="0" contentType="video">
   <Representation id="0" mimeType="video/mp4" width="2538" height="1080"><SegmentTemplate timescale="1000000" duration="3000000" initialization="dash_h264/init-stream$RepresentationID$.m4s" media="dash_h264/chunk-stream$RepresentationID$-$Number%05d$.m4s" startNumber="1"/></Representation>
   <Representation id="1" mimeType="video/mp4" width="1692" height="720"><SegmentTemplate timescale="1000000" duration="3000000" initialization="dash_h264/init-stream$RepresentationID$.m4s" media="dash_h264/chunk-stream$RepresentationID$-$Number%05d$.m4s" startNumber="1"/></Representation>
   <Representation id="2" mimeType="video/mp4" width="1128" height="480"><SegmentTemplate timescale="1000000" duration="3000000" initialization="dash_h264/init-stream$RepresentationID$.m4s" media="dash_h264/chunk-stream$RepresentationID$-$Number%05d$.m4s" startNumber="1"/></Representation>
  </AdaptationSet>
  <AdaptationSet id="1" contentType="audio"><Representation id="5" mimeType="audio/mp4"/></AdaptationSet>
 </Period>
</MPD>
'@
$plan = [LandingPage.Models.SteamTrailers]::ParseDash($mpd,'https://video.example/store_trailers/1/2/dash_h264.mpd?t=9',720)
if ($plan.Height -ne 720 -or $plan.InitUrl -ne 'https://video.example/store_trailers/1/2/dash_h264/init-stream1.m4s' -or $plan.SegmentUrls.Count -ne 19 -or $plan.SegmentUrls[0] -ne 'https://video.example/store_trailers/1/2/dash_h264/chunk-stream1-00001.m4s' -or !$plan.SegmentUrls[18].EndsWith('chunk-stream1-00019.m4s')) { throw ('DASH plan wrong: ' + $plan.InitUrl + ' ' + $plan.SegmentUrls.Count) }
if ([LandingPage.Models.SteamTrailers]::ParseDash($mpd,'https://v/a.mpd',300).Height -ne 480) { throw 'DASH did not fall back to the smallest stream' }
'PASS: Steam empty data, movie order and DASH segment plan (720p, 19 segments).'

# Games not imported from Steam use the Steam app that Extra Metadata Loader matched (its cached <game id>_SteamAppDetails.json).
$emlFolder = Join-Path ([IO.Path]::GetTempPath()) ('sp-eml-' + [guid]::NewGuid()); [void](New-Item -ItemType Directory $emlFolder)
$manual = [Playnite.SDK.Models.Game]::new(); $manual.Name = 'Manually added'
[IO.File]::WriteAllText((Join-Path $emlFolder ($manual.Id.ToString() + '_SteamAppDetails.json')),'{"3159330":{"success":true,"data":{"name":"x"}}}')
[LandingPage.Models.StoreSimilarGames]::ExtraMetadataFolderOverride = $emlFolder
$storeId = $null
if ([LandingPage.Models.StoreSimilarGames]::StoreId($manual,[ref]$storeId) -ne 'Steam' -or $storeId -ne '3159330') { throw 'Extra Metadata Loader Steam match was not used' }
$unmatched = [Playnite.SDK.Models.Game]::new()
if ([LandingPage.Models.StoreSimilarGames]::StoreFor($unmatched)) { throw 'A game without a Steam match got a store' }
$ownedByEml = [LandingPage.Models.StoreSimilarGames]::OwnedIndex([Playnite.SDK.Models.Game[]]@($manual))
if ($ownedByEml['Steam:3159330'].Name -ne 'Manually added') { throw 'Matched games were not counted as owned' }
[LandingPage.Models.StoreSimilarGames]::ExtraMetadataFolderOverride = $null; Remove-Item $emlFolder -Recurse -Force
'PASS: Extra Metadata Loader Steam match for manually added games.'

# Games per group: only with a grouping; Find can return more than Number of games so each group can fill up.
$perGroup = [LandingPage.Settings.FeaturedGameSettings]::new()
if ($perGroup.SimilarPerGroup -ne 0 -or $perGroup.SimilarLimitPerGroup) { throw 'Games per group changed the default' }
$perGroup.SimilarPerGroup = 5
if ($perGroup.SimilarLimitPerGroup) { throw 'Games per group applied without a grouping' }
$perGroup.SimilarGroupBy = [LandingPage.Settings.SimilarGamesGrouping]::Source
if (!$perGroup.SimilarLimitPerGroup) { throw 'Games per group did not apply with a grouping' }
$perGroup.SimilarPerGroup = 99; if ($perGroup.SimilarPerGroup -ne 30) { throw 'Games per group was not clamped' }
$perGroup.SimilarPerGroup = 5; $perGroup.SimilarCount = 1
$many = @([LandingPage.Models.SimilarGames]::Find($base,[Playnite.SDK.Models.Game[]]@($base,$sameTag,$sameGenre,$sameSeries),$perGroup,10))
if ($many.Count -ne 3) { throw 'Find ignored the larger limit used for groups' }
$perGroupCopy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($perGroup))
if ($perGroupCopy.SimilarPerGroup -ne 5) { throw 'Games per group did not round-trip' }
'PASS: games per group default, grouping requirement, clamping, larger search limit and round-trip.'

# Manually added games (no source, shown in the "Playnite" group) can be excluded through Sources.
$noSourceFilter = [LandingPage.Settings.FeaturedGameSettings]::new()
$noSourceFilter.SimilarFilter.Set('Sources',$true,[guid]::Empty,$true)
$withSource = New-FilterGame 'From Steam' $null $steamSource $false
$manualGame = New-FilterGame 'Added manually' $null $null $false
$found = @([LandingPage.Models.SimilarGames]::Find($base2,[Playnite.SDK.Models.Game[]]@($base2,$withSource,$manualGame),$noSourceFilter))
if ($found.Count -ne 1 -or $found[0].Name -ne 'From Steam') { throw ('Excluding games without a source failed: ' + (($found | ForEach-Object Name) -join ', ')) }
if ([LandingPage.Views.Settings.GameListFilterEditor]::NoSourceName -notlike 'Playnite*') { throw 'The no-source filter entry is not named like the Playnite group' }
'PASS: games without a source (added manually) are excluded through the Sources filter.'

# Owner report: the artwork type went back to the background after every update. Playnite's settings serializer only keeps public
# properties, and ArtworkType was stored through a private one. Every persisted step 25.3 option must be public and writable.
$artworkProperty = [LandingPage.Settings.FeaturedGameSettings].GetProperty('ArtworkType')
if (!$artworkProperty -or !$artworkProperty.GetSetMethod() -or $artworkProperty.GetCustomAttributes([Newtonsoft.Json.JsonIgnoreAttribute],$true).Count) { throw 'ArtworkType is not a public saved property' }
$hidden = @([LandingPage.Settings.FeaturedGameSettings].GetProperties([Reflection.BindingFlags]'Instance,NonPublic') | Where-Object { $_.GetCustomAttributes([Newtonsoft.Json.JsonPropertyAttribute],$true).Count })
if ($hidden.Count) { throw ('Settings saved through non-public properties (Playnite skips them): ' + (($hidden | ForEach-Object Name) -join ', ')) }
$trailerSettings = [LandingPage.Settings.FeaturedGameSettings]::new(); $trailerSettings.ArtworkType = [LandingPage.Settings.FeaturedArtworkType]::Trailer
$savedJson = [Newtonsoft.Json.JsonConvert]::SerializeObject($trailerSettings)
if ($savedJson -notmatch '"ArtworkType":4') { throw 'ArtworkType is not written to the settings' }
if ([Newtonsoft.Json.JsonConvert]::DeserializeObject($savedJson,[LandingPage.Settings.FeaturedGameSettings]).ArtworkType -ne [LandingPage.Settings.FeaturedArtworkType]::Trailer) { throw 'Trailer artwork did not load back' }
if ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"UseCoverArtwork":true}',[LandingPage.Settings.FeaturedGameSettings]).ArtworkType -ne [LandingPage.Settings.FeaturedArtworkType]::Cover) { throw 'Old cover choice lost' }
'PASS: the artwork type is a public saved setting (kept across updates) and old cover/background choices still load.'
