# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$settings = [LandingPage.Models.ShelveProperties]::new()
$settings.HoverEffect = [LandingPage.Models.ShelfHoverEffect]::Dock
$settings.HoverScale = 1.4; $settings.HoverRadius = 2
$center = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$true,0,0)
$neighbor = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$false,1,0)
$far = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$false,3,0)
if ([Math]::Abs($center.Scale-1.4) -gt 0.001 -or $neighbor.Scale -le 1 -or $neighbor.Scale -ge $center.Scale -or $far.Scale -ne 1) { throw 'Dock magnification falloff is invalid' }
foreach ($mode in @('Dock','Lift','Bounce')) {
    $settings.HoverEffect = [Enum]::Parse([LandingPage.Models.ShelfHoverEffect],$mode)
    $settings.HoverDirection = [LandingPage.Models.ShelfHoverDirection]::Down
    $down = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$true,0,0)
    $settings.HoverDirection = [LandingPage.Models.ShelfHoverDirection]::Up
    $up = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$true,0,0)
    if ($down.Lift -ne $settings.HoverLift -or $up.Lift -ne -$settings.HoverLift -or $up.Scale -ne $down.Scale) { throw ('Direction did not reverse movement: ' + $mode) }
}
$settings.HoverEffect = [LandingPage.Models.ShelfHoverEffect]::Tilt
$tilt = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$true,0,-1)
if ($tilt.Angle -ne -$settings.HoverTilt) { throw 'Tilt does not follow pointer direction' }
$settings.HoverDimOthers = $true
$dim = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$false,4,0)
$exit = [LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$false,$false,4,0)
if ($dim.Opacity -ne $settings.HoverOtherOpacity -or $exit.Opacity -ne 1 -or $exit.Scale -ne 1 -or $exit.Angle -ne 0) { throw 'Dimming or leave reset is invalid' }
$settings.HoverEffect = [LandingPage.Models.ShelfHoverEffect]::None
if ([LandingPage.Controls.ShelfHoverMath]::Evaluate($settings,$true,$true,0,1).Scale -ne 1) { throw 'None still magnifies artwork' }
$settings.HoverScale = 99; $settings.HoverDuration = -1
if ($settings.HoverScale -ne 1.5 -or $settings.HoverDuration -ne 50) { throw 'Unsafe hover parameters were not bounded' }
$settings.HoverDirection = [LandingPage.Models.ShelfHoverDirection]::Down
$settings.HoverShowDetails = $false
$copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Models.ShelveProperties]).Invoke($null,@($settings))
if ($copy.HoverDirection -ne [LandingPage.Models.ShelfHoverDirection]::Down -or $copy.HoverShowDetails -or $copy.HoverScale -ne 1.5 -or !$copy.HoverDimOthers) { throw 'Hover settings did not persist' }
$settings.ResetHoverAppearance()
if ($settings.HoverDirection -ne [LandingPage.Models.ShelfHoverDirection]::Up -or $settings.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Classic -or $settings.HoverDimOthers -or $settings.HoverGlow) { throw 'Reset did not restore classic behavior' }
'PASS: dock proximity/falloff, tilt, dimming/leave reset, None, bounds, persistence and reset.'

# Step 25.2: new effects, timing, other-game and glow options.
function Eval($s,$focused,$distance,$pointer) { [LandingPage.Controls.ShelfHoverMath]::Evaluate($s,$true,$focused,$distance,$pointer) }
function New-Hover([string]$effect) { $s = [LandingPage.Models.ShelveProperties]::new(); $s.HoverEffect = [Enum]::Parse([LandingPage.Models.ShelfHoverEffect],$effect); $s.HoverScale = 1.3; $s.HoverRadius = 2; $s }
$legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"HoverEffect":2}', [LandingPage.Models.ShelveProperties])
if ($legacy.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Dock -or $legacy.HoverDelay -ne 0 -or $legacy.HoverExitDuration -ne 0 -or $legacy.HoverRotate -ne 0 -or $legacy.HoverShrinkOthers -or $legacy.HoverBlurOthers -or $legacy.HoverShadowDepth -ne 0 -or $legacy.HoverGlowOpacity -ne 0.8 -or $legacy.HoverFalloff -ne [LandingPage.Models.ShelfHoverFalloff]::Smooth) { throw 'New hover options change saved shelves' }
$wave = New-Hover 'Wave'; $waveFocus = Eval $wave $true 0 0; $waveNear = Eval $wave $false 1 0
if ($waveFocus.Scale -ne 1 -or $waveFocus.Lift -ne -$wave.HoverLift -or $waveNear.Lift -ge 0 -or $waveNear.Lift -le $waveFocus.Lift) { throw 'Wave should lift neighbours by proximity without growing' }
$spread = New-Hover 'Spread'; $spread.HoverSpread = 20
$right = Eval $spread $false -1 0; $left = Eval $spread $false 1 0; $spreadFocus = Eval $spread $true 0 0
if ($right.OffsetX -le 0 -or $left.OffsetX -ge 0 -or $right.Scale -ne 1 -or [Math]::Abs($spreadFocus.Scale - 1.3) -gt 0.001 -or $spreadFocus.OffsetX -ne 0) { throw 'Spread should push neighbours away and grow only the hovered game' }
$spot = New-Hover 'Spotlight'; $spot.HoverOtherScale = 0.8; $spot.HoverOtherOpacity = 0.5
$spotOther = Eval $spot $false 3 0; $spotFocus = Eval $spot $true 0 0
if ([Math]::Abs($spotOther.Scale - 0.8) -gt 0.001 -or $spotOther.Opacity -ne 0.5 -or [Math]::Abs($spotFocus.Scale - 1.3) -gt 0.001 -or $spotFocus.Opacity -ne 1) { throw 'Spotlight should shrink and dim the other games' }
if ((Eval (New-Hover 'Press') $true 0 0).Scale -ge 1) { throw 'Press should shrink the hovered game' }
$lean = New-Hover 'Lean'; $lean.HoverTilt = 7
if ((Eval $lean $true 0 -1).Angle -ne 7) { throw 'Lean should use a fixed angle' }
$persp = New-Hover 'Perspective'; $persp.HoverTilt = 10
if ((Eval $persp $true 0 0.5).Skew -ne 5 -or (Eval $persp $true 0 0.5).Angle -ne 0) { throw 'Perspective should slant with the pointer' }
$float = New-Hover 'Float'; if ((Eval $float $true 0 0).Lift -ge 0) { throw 'Float should rise' }
foreach ($loop in 'Pulse','Float','Wiggle') { if (![LandingPage.Controls.ShelfHoverMath]::IsLooping([Enum]::Parse([LandingPage.Models.ShelfHoverEffect],$loop))) { throw "$loop is not a looping effect" } }
if ([LandingPage.Controls.ShelfHoverMath]::IsLooping([LandingPage.Models.ShelfHoverEffect]::Zoom)) { throw 'Zoom marked as looping' }
$rotate = New-Hover 'Zoom'; $rotate.HoverRotate = -4
if ((Eval $rotate $true 0 0).Angle -ne -4 -or (Eval $rotate $false 2 0).Angle -ne 0) { throw 'Extra rotation should only turn the hovered game' }
$none = New-Hover 'None'; $none.HoverRotate = 5; if ((Eval $none $true 0 0).Angle -ne 0) { throw 'None must not rotate' }
$shrink = New-Hover 'Zoom'; $shrink.HoverShrinkOthers = $true; $shrink.HoverOtherScale = 0.9
if ([Math]::Abs((Eval $shrink $false 3 0).Scale - 0.9) -gt 0.001 -or [Math]::Abs((Eval $shrink $true 0 0).Scale - 1.3) -gt 0.001) { throw 'Shrink other games' }
$falloff = New-Hover 'Dock'
$smooth = (Eval $falloff $false 1 0).Scale; $falloff.HoverFalloff = [LandingPage.Models.ShelfHoverFalloff]::Linear; $linear = (Eval $falloff $false 1 0).Scale
$falloff.HoverFalloff = [LandingPage.Models.ShelfHoverFalloff]::Sharp; $sharp = (Eval $falloff $false 1 0).Scale
if (!($linear -gt $smooth -and $smooth -gt $sharp)) { throw "Falloff order linear $linear smooth $smooth sharp $sharp" }
$origin = [LandingPage.Controls.ShelfHoverMath]::Origin([LandingPage.Models.ShelfHoverDirection]::Center)
if ($origin.Y -ne 0.5 -or [LandingPage.Controls.ShelfHoverMath]::Origin([LandingPage.Models.ShelfHoverDirection]::Down).Y -ne 0) { throw 'Grow-from origins' }
$bounds = New-Hover 'Zoom'; $bounds.HoverDelay = 5000; $bounds.HoverOtherScale = 0.1; $bounds.HoverShadowDirection = 900; $bounds.HoverRotate = 90; $bounds.HoverLoopDuration = 1
if ($bounds.HoverDelay -ne 1000 -or $bounds.HoverOtherScale -ne 0.6 -or $bounds.HoverShadowDirection -ne 360 -or $bounds.HoverRotate -ne 20 -or $bounds.HoverLoopDuration -ne 200) { throw 'New hover options are not bounded' }
$bounds.HoverEasing = [LandingPage.Models.ShelfHoverEasing]::Elastic; $bounds.HoverBlurOthers = $true; $bounds.HoverShadowDepth = 8
$bounds.ResetHoverAppearance()
if ($bounds.HoverDelay -ne 0 -or $bounds.HoverRotate -ne 0 -or $bounds.HoverBlurOthers -or $bounds.HoverShadowDepth -ne 0 -or $bounds.HoverEasing -ne [LandingPage.Models.ShelfHoverEasing]::Smooth -or $bounds.HoverOtherScale -ne 0.92) { throw 'Reset did not restore the new hover options' }
'PASS: Wave, Spread, Spotlight, Press, Lean, Perspective, Float, looping effects, extra rotation, shrink others, falloff, grow-from origin, bounds, legacy defaults and reset.'

# Step 25.2: Custom effect.
$custom = New-Hover 'Custom'; $custom.HoverCustomScale = 1.2; $custom.HoverCustomMoveY = 10; $custom.HoverCustomMoveX = 4; $custom.HoverCustomRotate = 3; $custom.HoverCustomSkew = -2; $custom.HoverCustomOpacity = 0.9
$cf = Eval $custom $true 0 0
if ([Math]::Abs($cf.Scale - 1.2) -gt 0.001 -or $cf.Lift -ne -10 -or $cf.OffsetX -ne 4 -or $cf.Angle -ne 3 -or $cf.Skew -ne -2 -or $cf.Opacity -ne 0.9) { throw 'Custom fields do not shape the hovered game' }
$custom.HoverCustomPointerTilt = 8; $custom.HoverCustomPointerSkew = 6; $custom.HoverCustomPointerShift = 10
$cp = Eval $custom $true 0 0.5
if ($cp.Angle -ne 7 -or $cp.Skew -ne 1 -or $cp.OffsetX -ne 9) { throw ('Custom pointer following: angle ' + $cp.Angle + ' skew ' + $cp.Skew + ' x ' + $cp.OffsetX) }
if ((Eval $custom $false 1 0).Scale -ne 1) { throw 'Nearby games joined in while Nearby games was off' }
$custom.HoverCustomNeighbors = $true; $custom.HoverCustomNeighborStrength = 1; $custom.HoverFalloff = [LandingPage.Models.ShelfHoverFalloff]::Linear
$cn = Eval $custom $false 1 0
if ([Math]::Abs($cn.Scale - 1.1) -gt 0.001 -or $cn.Lift -ne -5 -or $cn.Angle -ne 1.5) { throw 'Nearby games do not follow at half strength one card away' }
$custom.HoverCustomNeighbors = $false; $custom.HoverCustomPush = 20
if ((Eval $custom $false -1 0).OffsetX -le 0 -or (Eval $custom $false 1 0).OffsetX -ge 0) { throw 'Custom push does not move nearby games aside' }
if ([LandingPage.Controls.ShelfHoverMath]::IsLooping($custom)) { throw 'Custom without a repeat is looping' }
$custom.HoverCustomLoop = [LandingPage.Models.ShelfHoverLoop]::Sway
if (![LandingPage.Controls.ShelfHoverMath]::IsLooping($custom) -or [LandingPage.Controls.ShelfHoverMath]::LoopOf($custom) -ne [LandingPage.Models.ShelfHoverLoop]::Sway) { throw 'Custom repeat is not looping' }
$custom.HoverCustomScale = 9; if ($custom.HoverCustomScale -ne 2) { throw 'Custom size not bounded' }
foreach ($builtIn in [Enum]::GetValues([LandingPage.Models.ShelfHoverEffect])) {
    if ($builtIn -eq [LandingPage.Models.ShelfHoverEffect]::Custom) { continue }
    $s = New-Hover ([string]$builtIn); $s.HoverLift = 12; $s.HoverTilt = 6
    $before = Eval $s $true 0 0.5; $s.CustomizeHoverEffect()
    if ($s.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Custom) { throw "Customize did not switch $builtIn to Custom" }
    $after = Eval $s $true 0 0.5
    if ([Math]::Abs($before.Scale - $after.Scale) -gt 0.001 -or [Math]::Abs($before.Lift - $after.Lift) -gt 0.001 -or [Math]::Abs($before.Angle - $after.Angle) -gt 0.001 -or [Math]::Abs($before.Skew - $after.Skew) -gt 0.001) { throw "Customize changed how $builtIn looks: scale $($before.Scale)/$($after.Scale) lift $($before.Lift)/$($after.Lift) angle $($before.Angle)/$($after.Angle)" }
    if ([LandingPage.Controls.ShelfHoverMath]::IsLooping($builtIn) -ne [LandingPage.Controls.ShelfHoverMath]::IsLooping($s)) { throw "Customize lost the repeat of $builtIn" }
}
$dockCustom = New-Hover 'Dock'; $dockNear = Eval $dockCustom $false 1 0; $dockCustom.CustomizeHoverEffect()
if ([Math]::Abs((Eval $dockCustom $false 1 0).Scale - $dockNear.Scale) -gt 0.001) { throw 'Customized Dock lost its nearby games' }
$source = New-Hover 'Custom'; $source.HoverCustomRotate = 12; $source.HoverGlow = $true; $source.HoverDelay = 250; $source.Name = 'Source'
$target = [LandingPage.Models.ShelveProperties]::new(); $target.Name = 'Target'; $target.NumberOfGames = 7
[LandingPage.Models.ShelveProperties]::CopyHover($source,$target)
if ($target.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Custom -or $target.HoverCustomRotate -ne 12 -or !$target.HoverGlow -or $target.HoverDelay -ne 250 -or $target.Name -ne 'Target' -or $target.NumberOfGames -ne 7) { throw 'Copying the hover changed the wrong options' }
$roundTrip = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($source), [LandingPage.Models.ShelveProperties])
if ($roundTrip.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Custom -or $roundTrip.HoverCustomRotate -ne 12) { throw 'Custom effect did not round-trip' }
$source.ResetHoverAppearance()
if ($source.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Classic -or $source.HoverCustomRotate -ne 0 -or $source.HoverCustomLoop -ne [LandingPage.Models.ShelfHoverLoop]::None) { throw 'Reset did not restore the Custom fields' }
'PASS: Custom effect fields, pointer following, nearby games, push, repeat, bounds, Customize this effect for every effect, copy to other shelves, round-trip and reset.'
