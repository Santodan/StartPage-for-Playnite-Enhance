# Step 26.2: one library shared by every widget, copied once per change, with filter results that are searched once.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw -Encoding UTF8
$prefix = $fixture.Substring(0,$fixture.IndexOf('    $window.Show()')).Replace('$PSScriptRoot',"'" + $PSScriptRoot + "'")
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    # ---- A library of 20,000 games.
    $all = [DashboardTestProxy]::FeaturedFixtureGames; $all.Clear()
    foreach ($i in 1..20000) { $g = [Playnite.SDK.Models.Game]::new("Game $i"); $g.Playtime = $i; $g.IsInstalled = ($i % 4 -eq 0); $all.Add($g) }
    $library = $plugin.SharedLibrary; $library.Invalidate()
    if (![object]::ReferenceEquals($library,$plugin.SharedLibrary) -or ![object]::ReferenceEquals($library,[LandingPage.Models.SharedLibrary]::Current)) { throw 'There is more than one shared library' }
    $copies = $library.Copies; $first = $library.Games
    if ($first.Count -ne 20000 -or ![object]::ReferenceEquals($first,$library.Games) -or $library.Copies -ne $copies + 1) { throw 'The library was not copied exactly once' }
    'PASS: 20,000 games are copied once and handed to everyone.'

    # ---- Identical shelves, in one widget and across widgets.
    Set-Setting $settingsModel.Settings 'ShelveInstanceSettings' ([Collections.Generic.Dictionary[guid,LandingPage.Settings.ShelvesSettings]]::new())
    Set-Setting $settingsModel.Settings 'ShelveProperties' ([Collections.ObjectModel.ObservableCollection[LandingPage.Models.ShelveProperties]]::new())
    $widgets = @(foreach ($w in 1..2) {
        $shelves = [LandingPage.ViewModels.ShelvesViewModel].GetConstructors()[0].Invoke([object[]]@($api,$plugin,$settingsModel,[guid]::NewGuid()))
        $shelves.Shelves = [LandingPage.Settings.ShelvesSettings]::new()
        foreach ($s in 1..3) { $shelves.ShelveViewModels.Add([LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@([LandingPage.Models.ShelveProperties]::new(),$shelves.Shelves,$api,$shelves.ShelveViewModels,$null))) }
        $shelves
    })
    $copies = $library.Copies; $queries = $library.Queries; $reads = [DashboardTestProxy]::LibraryEnumerations
    foreach ($shelves in $widgets) { Wait-Task ($shelves.OnViewShownAsync()) }
    if ($library.Copies -ne $copies -or [DashboardTestProxy]::LibraryEnumerations -ne $reads) { throw 'Shelves read the library themselves' }
    $searched = $library.Queries - $queries
    if ($searched -ne 1) { throw "Six identical shelves were searched $searched times" }
    $expected = @($widgets[0].ShelveViewModels[0].Games | ForEach-Object { $_.Game.Id }) -join ','
    if (!$expected) { throw 'The shelves are empty' }
    foreach ($shelves in $widgets) { foreach ($shelf in $shelves.ShelveViewModels) { if ((@($shelf.Games | ForEach-Object { $_.Game.Id }) -join ',') -ne $expected) { throw 'Shared shelves show different games' } } }
    $different = $widgets[1].ShelveViewModels[2].ShelveProperties; $queries = $library.Queries
    $different.NumberOfGames = $different.NumberOfGames + 3
    Wait-Task ($widgets[1].UpdateShelvesAsync())
    if ($library.Queries -ne $queries + 1) { throw "A shelf with other settings gave $($library.Queries - $queries) searches instead of 1" }
    if (@($widgets[1].ShelveViewModels[2].Games).Count -ne @($widgets[1].ShelveViewModels[1].Games).Count + 3) { throw 'A shelf with other settings got the shared result' }
    'PASS: identical shelves are searched once across widgets; other settings are searched separately.'

    # ---- Only the changed fields make results old.
    $script:runs = 0; $nameOnly = [Playnite.SDK.Models.GameField[]]@([Playnite.SDK.Models.GameField]::Name)
    $byName = [Func[Collections.Generic.IReadOnlyList[Playnite.SDK.Models.Game],Collections.Generic.List[Playnite.SDK.Models.Game]]]{ param($games) $script:runs++; $r = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $r.Add($games[0]); ,$r }
    $update = { param($change)
        $old = $all[0].GetCopy(); & $change $all[0]
        $eventArgs = [Playnite.SDK.ItemUpdatedEventArgs[Playnite.SDK.Models.Game]]::new($old,$all[0])
        [void][LandingPage.Models.SharedLibrary].GetMethod('Updated',$flags).Invoke($library,@($null,$eventArgs)) }
    $ask = { [void]$library.Query('Test','a',$nameOnly,$byName) }
    & $ask; & $ask; if ($runs -ne 1) { throw 'The same question was searched twice' }
    $held = $library.Games
    & $update { param($g) $g.IsRunning = $true }
    if (![object]::ReferenceEquals($held,$library.Games)) { throw 'Starting a game copied the library again' }
    & $update { param($g) $g.Favorite = $true }; & $ask
    if ($runs -ne 1) { throw 'A favorite change searched names again' }
    & $update { param($g) $g.Name = 'Renamed' }; & $ask
    if ($runs -ne 2 -or [object]::ReferenceEquals($held,$library.Games)) { throw 'A renamed game did not make the result old' }
    $added = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $newGame = [Playnite.SDK.Models.Game]::new('Added'); $added.Add($newGame); $all.Add($newGame)
    $collectionArgs = [Playnite.SDK.ItemCollectionChangedEventArgs[Playnite.SDK.Models.Game]]::new($added,[Collections.Generic.List[Playnite.SDK.Models.Game]]::new())
    [void][LandingPage.Models.SharedLibrary].GetMethod('CollectionChanged',$flags).Invoke($library,@($null,$collectionArgs))
    & $ask; if ($runs -ne 3 -or $library.Games.Count -ne 20001) { throw 'An added game was not noticed' }
    'PASS: results are searched again only when a field they use changes, or games are added.'

    # ---- A failed search is not remembered, and memory stays limited.
    $script:fail = $true
    $failing = [Func[Collections.Generic.IReadOnlyList[Playnite.SDK.Models.Game],Collections.Generic.List[Playnite.SDK.Models.Game]]]{ param($games) if ($script:fail) { throw 'no' }; ,[Collections.Generic.List[Playnite.SDK.Models.Game]]::new() }
    $threw = $false; try { [void]$library.Query('Fails','a',$null,$failing) } catch { $threw = $true }
    $script:fail = $false; if (!$threw -or $library.Query('Fails','a',$null,$failing).Count -ne 0) { throw 'A failed search was remembered' }
    $everything = [Func[Collections.Generic.IReadOnlyList[Playnite.SDK.Models.Game],Collections.Generic.List[Playnite.SDK.Models.Game]]]{ param($games) ,[Collections.Generic.List[Playnite.SDK.Models.Game]]::new($games) }
    foreach ($i in 1..30) { [void]$library.Query('Big',$i,$null,$everything) }
    if ($library.ResultCount -gt 25) { throw "Large results are not limited: $($library.ResultCount)" }
    foreach ($i in 1..100) { [void]$library.Query('Small',$i,$null,$failing) }
    if ($library.ResultCount -gt 64) { throw "Results are not limited: $($library.ResultCount)" }
    'PASS: a failed search is tried again and remembered results stay limited.'

    # ---- The library list: filled by a worker, only the visible rows built, nothing to do when its page is shown again.
    $list = [LandingPage.Views.GameLibraryListView]::new(); $list.Settings = [LandingPage.Settings.GameLibraryListSettings]::new(); $list.IconPath = [Func[Playnite.SDK.Models.Game,string]]{ param($g) $null }
    $listWindow = [Windows.Window]::new(); $listWindow.Width = 400; $listWindow.Height = 600; $listWindow.ShowActivated = $false; $listWindow.ShowInTaskbar = $false; $listWindow.Content = $list; $listWindow.Show()
    $pump = { param($done) $end = [datetime]::UtcNow.AddSeconds(20); while (!(& $done) -and [datetime]::UtcNow -lt $end) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle); Start-Sleep -Milliseconds 10 } }
    & $pump { $list.List.Items.Count -ge 20000 }; $listWindow.UpdateLayout(); $box = $list.List
    if ($box.Items.Count -lt 20000) { throw "The list shows $($box.Items.Count) rows" }
    $built = 0; foreach ($i in 0..($box.Items.Count - 1)) { if ($box.ItemContainerGenerator.ContainerFromIndex($i)) { $built++ } }
    if ($built -lt 1 -or $built -gt 200) { throw "The list built $built rows for 20,000 games" }
    $rowsBefore = $box.ItemsSource; $listWindow.Content = $null; & $pump { !$list.IsLoaded }; $listWindow.Content = $list; & $pump { $list.IsLoaded }
    $until = [datetime]::UtcNow.AddMilliseconds(600); & $pump { [datetime]::UtcNow -gt $until }
    if (![object]::ReferenceEquals($rowsBefore,$box.ItemsSource)) { throw 'Returning to an unchanged list filled it again' }
    $listWindow.Close()
    'PASS: the library list builds only visible rows of 20,000 games and is not filled again on returning.'
    foreach ($shelves in $widgets) { $shelves.OnViewClosed() }
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
