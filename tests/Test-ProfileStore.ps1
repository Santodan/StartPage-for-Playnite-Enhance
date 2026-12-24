# Step 25.10 (owner report: leaving the settings took a very long time): dashboard profiles (43 MB of automatic "Before ..."
# backups) move from config.json to profiles.json. Covers the move from older configs, one shared list for every settings
# object (copies and rollbacks), saving on changes, reloading, merging profiles an older StartPage left in config.json, and
# staying in config.json when profiles.json cannot be written.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$S = [LandingPage.Utils.ProfileStore]; $json = [Newtonsoft.Json.JsonConvert]; $type = [LandingPage.LandingPageSettings]
$profilesProperty = $type.GetProperty('DashboardProfiles'); $writes = $type.GetMethod('ShouldSerializeDashboardProfiles')
# (The whole settings object needs the running plugin to serialize, so the test checks what decides it: ShouldSerialize.)
function Profile($name) { $p = [LandingPage.Models.DashboardProfile]::new(); $p.Id = [guid]::NewGuid(); $p.Name = $name; $p }
$root = Join-Path ([IO.Path]::GetTempPath()) ('sp-profiles-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($root)
try {
    # An older config with profiles inside.
    $old = [Activator]::CreateInstance($type); $list = $profilesProperty.GetValue($old); $list.Add((Profile 'Before the Glass look')); $list.Add((Profile 'My layout'))
    if (!$writes.Invoke($old,$null)) { throw 'Without the store, profiles must stay in the settings file' }
    $loaded = $old
    $S::Open($root,$profilesProperty.GetValue($loaded))
    $file = Join-Path $root 'profiles.json'
    if (!$S::Active -or !(Test-Path $file) -or (Get-Content $file -Raw) -notmatch 'My layout') { throw 'Profiles were not moved to profiles.json' }
    if ($profilesProperty.GetValue($loaded).Count -ne 2) { throw 'The settings do not show the stored profiles' }
    if ($writes.Invoke($loaded,$null)) { throw 'The settings file still carries the profiles' }
    # Copies (Cancel, page editor rollback) share the one list: nothing lost, nothing duplicated.
    $copy = [Activator]::CreateInstance($type)
    if (![object]::ReferenceEquals($profilesProperty.GetValue($copy),$profilesProperty.GetValue($loaded)) -or $profilesProperty.GetValue($copy).Count -ne 2) { throw 'A settings copy lost the profiles' }
    $profilesProperty.SetValue($copy,[Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardProfile]]::new()); if ($profilesProperty.GetValue($loaded).Count -ne 2) { throw 'Assigning a list replaced the stored profiles' }
    # Changes are saved.
    $profilesProperty.GetValue($loaded).Add((Profile 'Third')); [void]$S::SaveNow()
    if ((Get-Content $file -Raw) -notmatch 'Third') { throw 'A new profile was not saved' }
    # Reopen: loaded from the file; a profile an older StartPage left in config.json is added once.
    $S::Close(); $extra = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardProfile]]::new(); $extra.Add((Profile 'Older version'))
    $first = $profilesProperty.GetValue($loaded)
    $S::Open($root,$extra)
    $names = @($S::Profiles | ForEach-Object Name)
    if ($names.Count -ne 4 -or $names -notcontains 'Third' -or $names -notcontains 'Older version') { throw "Reopening did not load and merge: $($names -join ', ')" }
    $S::Close(); $S::Open($root,$extra); if (@($S::Profiles).Count -ne 4) { throw 'The same config profile was added twice' }
    # Startup: with nothing to move over, the file is read on a worker thread and is there for whoever asks first.
    $S::Close(); $none = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardProfile]]::new()
    $S::Open($root,$none); $field = $S.GetField('loading',[Reflection.BindingFlags]'Static,NonPublic')
    if ($null -eq $field.GetValue($null)) { throw 'The profiles are read before Playnite can go on' }
    if ($profilesProperty.GetValue($loaded).Count -ne 4 -or !$S::Active -or $null -ne $field.GetValue($null)) { throw 'The profiles read in the background are not shown' }
    $S::Profiles.Add((Profile 'After background load')); [void]$S::SaveNow(); if ((Get-Content $file -Raw) -notmatch 'After background load') { throw 'Changes after a background load are not saved' }
    # Closing Playnite before anyone needed them must not touch the file; an unreadable file leaves the settings working.
    $S::Close(); $before = (Get-FileHash $file).Hash; $S::Open($root,$none); $S::Flush(); $S::Close(); if ((Get-FileHash $file).Hash -ne $before) { throw 'An unused store rewrote its file' }
    $broken = Join-Path $root 'broken'; [void][IO.Directory]::CreateDirectory($broken); [IO.File]::WriteAllText((Join-Path $broken 'profiles.json'),'{ broken')
    $S::Open($broken,$none); if ($S::Active -or $null -eq $profilesProperty.GetValue([Activator]::CreateInstance($type))) { throw 'An unreadable profile file breaks the settings' }
    # profiles.json cannot be written: profiles stay in the settings as before.
    $S::Close(); $blocked = Join-Path $root 'blocked'; [IO.File]::WriteAllText($blocked,'a file where a folder should be')
    $S::Open($blocked,$extra)
    if ($S::Active) { throw 'The store opened where it cannot write' }
    $fresh = [Activator]::CreateInstance($type); $profilesProperty.GetValue($fresh).Add((Profile 'Kept in config'))
    if (!$writes.Invoke($fresh,$null) -or $profilesProperty.GetValue($fresh)[0].Name -ne 'Kept in config') { throw 'Without the store the profiles must stay in the settings' }
    'PASS: profiles move from config.json to profiles.json, every settings copy shares them, changes are saved, reopening loads and merges once, and they stay in the settings when the file cannot be written.'
} finally { $S::Close(); Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue }
