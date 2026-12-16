# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll')))
}
$preset = [LandingPage.Models.DashboardTransitionPreset]::new()
$preset.Name = 'Shared motion'; $preset.Easing = [LandingPage.Models.TransitionEasing]::Cubic
$preset.Incoming.StartX = 17; $preset.Outgoing.DelayMs = 50
$json = [LandingPage.Models.TransitionPresets]::Export($preset)
$copy = [LandingPage.Models.TransitionPresets]::Import($json)
if ($copy.Name -ne $preset.Name -or $copy.Easing -ne $preset.Easing -or $copy.Incoming.StartX -ne 17 -or $copy.Outgoing.DelayMs -ne 50) { throw 'Transition JSON round-trip lost data' }
$copy.Incoming.StartX = 42
if ($preset.Incoming.StartX -ne 17) { throw 'Transition presets share mutable motion objects' }
foreach ($invalid in @(
    $json.Replace('"Version": 1','"Version": 99'),
    $json.Replace('StartPage.TransitionPreset','Other.Format'),
    $json.Replace('"DurationMs": 200','"DurationMs": 5000'),
    $json.Replace('"StartX": 17.0','"StartX": 101.0'),
    $json.Replace('"Cubic"','"UnsupportedEase"'),
    $json.Replace('"Name": "Shared motion"','"Name": "Shared motion", "Script": "anything"'),
    ($json + '{}'), '{}', ('x' * 65537)
)) {
    $rejected = $false
    try { [void][LandingPage.Models.TransitionPresets]::Import($invalid) } catch { $rejected = $true }
    if (!$rejected) { throw ('Invalid transition JSON accepted: ' + $invalid.Substring(0,[Math]::Min(100,$invalid.Length))) }
}
$sample = Join-Path (Split-Path $PSScriptRoot -Parent) 'docs/transition-presets/gentle-slide.json'
$example = [LandingPage.Models.TransitionPresets]::Import([IO.File]::ReadAllText($sample))
if ($example.Name -ne 'Gentle slide') { throw 'Documented transition example is invalid' }
'PASS: transition JSON round-trip, independent motion objects, validation/format/version/unknown-field/size rejection, and documented example.'
# Step 25.8: the Random effect picks a built-in effect each switch, never the same one twice in a row, and is saved like the others.
$nonPublicStatic = [Reflection.BindingFlags]'Static,NonPublic'
$pick = [LandingPage.Controls.TransitionPlayer].GetMethod('PickRandomEffect',$nonPublicStatic)
$allowed = @([LandingPage.Controls.TransitionPlayer].GetField('RandomEffects',$nonPublicStatic).GetValue($null) | ForEach-Object { "$_" })
if (($allowed -join ',') -ne 'Fade,Slide,SlideFade,ZoomIn,ZoomOut,Wipe') { throw "Random picks from unexpected effects: $($allowed -join ',')" }
$random = [Random]::new(7); $previous = $null; $seen = @{}
for ($index = 0; $index -lt 200; $index++) {
    $effect = "$($pick.Invoke($null,@($random)))"
    if ($allowed -notcontains $effect) { throw "Random picked $effect" }
    if ($effect -eq $previous) { throw "Random picked $effect twice in a row" }
    $previous = $effect; $seen[$effect] = $true
}
if ($seen.Count -ne $allowed.Count) { throw 'Random never picked some effects' }
$randomTransition = [LandingPage.Settings.PageTransitionSettings]::new(); $randomTransition.Transition = 'Random'
$randomCopy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($randomTransition),[LandingPage.Settings.PageTransitionSettings])
if ($randomCopy.Transition -ne 'Random' -or $randomTransition.Copy().Transition -ne 'Random') { throw 'The Random transition is not saved or copied' }
# Transition media cannot use the intro-only Sequence source (it becomes Random file from a list).
$sequenceMedia = [LandingPage.Settings.TransitionMediaSettings]::new(); $sequenceMedia.Source = 'Sequence'
if ($sequenceMedia.Source -ne 'RandomFromList' -or !$sequenceMedia.FadeOutSound) { throw 'Transition media accepted the Sequence source or lost its sound fade default' }
$sequenceMedia.FadeOutSound = $false; $sequenceMedia.ResetOptions()
if (!$sequenceMedia.FadeOutSound) { throw 'Reset options did not restore the transition sound fade' }
'PASS: Random transition picks every built-in effect, never twice in a row, and is saved and copied; transition media keeps Sequence out and fades its sound by default.'
