# The ready-made intros and transition clips are not in the package: they are downloaded once when first chosen. Covers the
# download (from a local folder here), the check of the file, settings that point into the package of 1.0.0, and the package.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$build = Join-Path $repo 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$E = [LandingPage.Settings.ExampleMedia]; $static = [Reflection.BindingFlags]'Static,NonPublic,Public'
function Set-Override($name,$value) { $E.GetProperty($name,$static).SetValue($null,$value) }
function Wait-For([scriptblock]$condition,$what) { $until = [datetime]::UtcNow.AddSeconds(15); while (!(& $condition)) { if ([datetime]::UtcNow -gt $until) { throw "Timed out: $what" }; Start-Sleep -Milliseconds 30 } }
$root = Join-Path ([IO.Path]::GetTempPath()) ('sp-examples-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($root)
$media = [Uri]::new((Join-Path $repo 'examples/media') + '\').AbsoluteUri
try {
    Set-Override 'FolderOverride' $root; Set-Override 'SourceOverride' $media
    $items = @($E::Intros()) + @($E::Transitions())
    if ($items.Count -ne 15 -or (Test-Path (Join-Path $build 'Resources/Examples')) -or @(Get-ChildItem $build -Filter *.pdb).Count) { throw 'All 15 examples must be offered without being in the package, and the package has no debug files' }
    foreach ($item in $items) {
        if (!$E::NeedsDownload($item.Path)) { throw "$($item.Name) should not be there yet" }
        if (!$E::DownloadAsync($item.Path).Result -or !(Test-Path $item.Path) -or $E::NeedsDownload($item.Path)) { throw "$($item.Name) was not downloaded (or its checksum is out of date)" }
    }
    if (@(Get-ChildItem $root -Recurse -Filter *.part).Count) { throw 'Partial files were left behind' }
    'PASS: every example clip downloads once, passes its checksum and is kept in the data folder.'

    # Settings saved by 1.0.0 point into the extension folder, which an update replaces.
    $old = 'C:\Gone\Extensions\santodan_StartPage_Enhanced_Plugin\Resources\Examples\Transitions\diamonds.gif'; $new = Join-Path $root 'Examples\Transitions\diamonds.gif'
    $clip = [LandingPage.Settings.TransitionMediaSettings]::new(); $clip.MediaPath = $old
    if ($clip.ResolveMedia() -ne $new) { throw "An old example path was not found again: $($clip.ResolveMedia())" }
    $intro = [LandingPage.Settings.StartupIntroSettings]::new(); $intro.MediaFiles.Add($old); $intro.Source = 'Sequence'
    if (@($intro.SequenceFiles())[0] -ne $new) { throw 'A sequence lost its example clip' }
    $intro.Source = 'RandomFromList'; if ($intro.ResolveMedia() -ne $new) { throw 'A file list lost its example clip' }
    # Not there: nothing plays now, and it is fetched for the next time.
    [IO.File]::Delete($new); if ($clip.ResolveMedia()) { throw 'A clip that is not there cannot play' }
    Wait-For { Test-Path $new } 'the background download'; if ($clip.ResolveMedia() -ne $new) { throw 'The fetched clip is not used' }
    # Other files are left alone.
    foreach ($path in 'C:\Gone\diamonds.gif','C:\Gone\Examples\Transitions\mine.gif','') { if ($E::NeedsDownload($path) -or $E::Resolve($path) -ne $path) { throw "$path is not an example" } }
    'PASS: settings from 1.0.0 use the downloaded clip, a missing one is fetched for the next time, and own files are left alone.'

    # A wrong or missing file is refused and leaves nothing behind.
    [IO.File]::Delete($new); $bad = Join-Path $root 'bad'; [void][IO.Directory]::CreateDirectory((Join-Path $bad 'transitions')); Set-Content (Join-Path $bad 'transitions/diamonds.gif') 'an error page'
    foreach ($source in $bad,(Join-Path $root 'nothing')) {
        Set-Override 'SourceOverride' ([Uri]::new($source + '\').AbsoluteUri)
        if ($E::DownloadAsync($new).Result -or (Test-Path $new) -or (Test-Path "$new.part")) { throw 'A wrong or missing file was accepted' }
    }
    # Playing does not retry at once after a failure, choosing it does.
    Set-Override 'SourceOverride' $media; [void]$E::Resolve($new); Start-Sleep -Milliseconds 300; if (Test-Path $new) { throw 'A failed clip must not be tried again at every page change' }
    if (!$E::DownloadAsync($new).Result) { throw 'Choosing the clip again must download it' }
    'PASS: wrong or missing downloads are refused, not retried at every use, and can be chosen again.'
} finally { Set-Override 'FolderOverride' $null; Set-Override 'SourceOverride' $null; Remove-Item $root -Recurse -Force -ErrorAction SilentlyContinue }
