# Low-output build + test runner for StartPage-for-Playnite-Enhance.
# Usage (from any shell):
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-recipes/scripts/run-tests.ps1 [-Build] [-Only Name1,Name2] [-Parallel 2]
#   -Build        rebuild the solution in Release first (errors/warnings only)
#   -Only         test names without "Test-" / ".ps1", e.g. -Only BackgroundAppearance,DashboardPages
#   -Parallel     how many test scripts run at once (default 2; 1 = one after another). Each test is its own process with
#                 its own temp folder. The longest tests (remembered durations) start first, so DashboardPages (~4-5 min)
#                 runs beside all the others instead of before or after them. A test whose first lines contain
#                 "# Run alone" (window order / active-window checks) runs with no other test beside it.
#   -ShowTail     lines of output to print for each failing script (default 6)
#   -StallMinutes stop a test that prints nothing for this long and report it as STALLED (default 4, 0 = never)
#   -StatusSeconds interval for the one-line progress status (default 30, 0 = off)
#   -VisibleWindows show the test windows and let them take the focus as before (default: they are invisible and never take
#                 the focus; tests/TestWindows.ps1)
#   -NoTaskbar    no taskbar entry (default: one minimized entry with the taskbar progress bar, tests done and time left)
# Prints one line per failure plus a summary; exit code = number of failing scripts.
# While running it shows a progress bar (interactive consoles) and periodic status lines:
#   [12/40 done, running DashboardPages 20/58, Shortcuts 3/9] 3:10 elapsed, ~2:40 left
# Progress counts the tests' PASS lines; durations are remembered in %TEMP%\StartPageTests\timings.json.
# Passed tests are remembered per changed file (tested.json there, see tested-files.ps1), so select-tests.ps1 skips them.
param([switch]$Build, [string[]]$Only, [int]$Parallel = 2, [int]$ShowTail = 6, [double]$StallMinutes = 4, [int]$StatusSeconds = 30, [switch]$VisibleWindows, [switch]$NoTaskbar)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
if ($Build) {
    Push-Location (Join-Path $repo 'source\StartPage')
    try {
        $out = msbuild StartPage.sln /p:Configuration=Release /t:Rebuild /v:minimal /nologo 2>&1
        $bad = $out | Select-String -Pattern ' error | warning CS'
        if ($bad) { $bad | Select-Object -First 20 | ForEach-Object { $_.Line }; if ($out | Select-String ' error ') { 'BUILD FAILED'; exit 100 } }
        else { 'build ok' }
    } finally { Pop-Location }
}
. (Join-Path $PSScriptRoot 'tested-files.ps1')
$testedState = Get-ChangedState $repo
if (!(Test-BuildCurrent $repo $testedState)) { $testedState = $null; 'NOTE: source files are newer than the Release build; passed tests are not remembered (use -Build).' }
$tests = @(Get-ChildItem (Join-Path $repo 'tests\Test-*.ps1'))
if ($Only) {
    # Via -File, "-Only A,B" arrives as one string; accept commas either way.
    $names = @($Only | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() -replace '^Test-','' -replace '\.ps1$','' } | Where-Object { $_ })
    $tests = @($tests | Where-Object { $names -contains ($_.BaseName -replace '^Test-','') })
    if ($tests.Count -ne $names.Count) { "unknown test name in: $($names -join ', ')"; exit 101 }
}
if ($Parallel -lt 1) { $Parallel = 1 }

# Remembered durations (seconds) per test, for the estimate and to start the longest tests first.
$timingDir = Join-Path $env:TEMP 'StartPageTests'; $timingFile = Join-Path $timingDir 'timings.json'
$timings = @{}
try { if (Test-Path $timingFile) { (Get-Content $timingFile -Raw | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $timings[$_.Name] = [double]$_.Value } } } catch { }
function Format-Span([double]$seconds) { if ($seconds -lt 0) { $seconds = 0 }; $s = [TimeSpan]::FromSeconds([Math]::Round($seconds)); if ($s.TotalHours -ge 1) { $s.ToString('h\:mm\:ss') } else { $s.ToString('m\:ss') } }
function Known([string]$baseName) { if ($timings.ContainsKey($baseName)) { $timings[$baseName] } else { 30.0 } }
if ($Parallel -gt 1) { $tests = @($tests | Sort-Object @{ Expression = { Known $_.BaseName }; Descending = $true }, Name) }

function Test-Alone($test) { @(Get-Content $test.FullName -TotalCount 5 | Where-Object { $_ -match '^#\s*Run alone' }).Count -gt 0 }
$alone = @{}; foreach ($test in $tests) { $alone[$test.FullName] = Test-Alone $test }
# Parallel runs: the tests that must run alone go last, one at a time, after the others.
if ($Parallel -gt 1) { $tests = @($tests | Where-Object { !$alone[$_.FullName] }) + @($tests | Where-Object { $alone[$_.FullName] }) }

function Start-Test($test) {
    # Tests load net462 assemblies: they MUST run under Windows PowerShell 5.1, never pwsh 7. No console window.
    $info = [Diagnostics.ProcessStartInfo]::new('powershell.exe',"-NoProfile -ExecutionPolicy Bypass -STA -File `"$($test.FullName)`"")
    $info.UseShellExecute = $false; $info.CreateNoWindow = $true; $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true; $info.WorkingDirectory = $repo
    # Owner request (2026-12-16): test windows are invisible (cloaked) and never take the focus (tests/TestWindows.ps1); the
    # run's own taskbar entry shows the progress. Not for "Run alone" tests: they check focus and window order.
    # -VisibleWindows keeps the old behaviour.
    if (!$VisibleWindows -and !$alone[$test.FullName]) {
        $info.EnvironmentVariables['STARTPAGE_TEST_WINDOWS'] = Join-Path $repo 'tests\TestWindows.ps1'
        $info.EnvironmentVariables['STARTPAGE_TEST_NAME'] = ($test.BaseName -replace '^Test-','')
    } else { [void]$info.EnvironmentVariables.Remove('STARTPAGE_TEST_WINDOWS') }
    $proc = [Diagnostics.Process]::Start($info)
    [pscustomobject]@{
        Test = $test; Name = ($test.BaseName -replace '^Test-',''); Process = $proc
        Expected = [Math]::Max(1,@(Select-String -Path $test.FullName -Pattern "^\s*['""]PASS:" -AllMatches).Count)
        Lines = [Collections.Generic.List[string]]::new(); Passes = 0; LastPass = ''
        Readers = @{ out = $proc.StandardOutput.ReadLineAsync(); err = $proc.StandardError.ReadLineAsync() }
        Started = [DateTime]::UtcNow; LastOutput = [DateTime]::UtcNow; Stalled = $false
    }
}

# Reads whatever output a test has produced; returns $true when its output streams have ended.
function Read-Test($job) {
    foreach ($key in @($job.Readers.Keys)) {
        while ($job.Readers.ContainsKey($key) -and $job.Readers[$key].IsCompleted) {
            $line = $job.Readers[$key].Result
            if ($null -eq $line) { $job.Readers.Remove($key); break }
            $job.Lines.Add($line); $job.LastOutput = [DateTime]::UtcNow
            if ($line -match '^\s*PASS:') { $job.Passes++; $job.LastPass = $line.Trim() }
            $job.Readers[$key] = $(if ($key -eq 'out') { $job.Process.StandardOutput.ReadLineAsync() } else { $job.Process.StandardError.ReadLineAsync() })
        }
    }
    return $job.Readers.Count -eq 0
}

function Finish-Test($job) {
    $job.Process.WaitForExit(10000) | Out-Null
    $seconds = ([DateTime]::UtcNow - $job.Started).TotalSeconds
    $result = @()
    if ($job.Stalled) {
        $script:failed++
        $result += "STALLED $($job.Test.Name) after $($job.Passes)/$($job.Expected) checks: no output for $StallMinutes min, stopped."
        if ($job.LastPass) { $result += "   last passed: $($job.LastPass)" }
    } elseif ($job.Process.ExitCode -ne 0) {
        $script:failed++
        $result += "FAIL $($job.Test.Name) ($(Format-Span $seconds), $($job.Passes)/$($job.Expected) checks)"
        $result += @($job.Lines | Select-String 'FullyQualifiedErrorId|Exception|throw ' | Select-Object -First 2 | ForEach-Object { '   ' + $_.Line.Trim() })
        $result += @($job.Lines | Select-Object -Last $ShowTail | ForEach-Object { '   | ' + "$_".Trim() })
    } else {
        $script:timings[$job.Test.BaseName] = [Math]::Round($seconds,1)
    }
    if ($testedState) { try { Save-TestResult $repo $testedState $job.Name (!$job.Stalled -and $job.Process.ExitCode -eq 0) } catch { $result += "   NOTE: the result was not remembered: $($_.Exception.Message)" } }
    $result += @($job.Lines | Select-String '^NOTE:' | ForEach-Object { "   $($job.Name): $($_.Line)" })
    $result
}

# Owner request (2026-12-16): one minimized taskbar entry for the run, with the taskbar's progress bar (red once a test
# failed) and the tests done and time left in its title, since the test windows themselves are invisible.
$taskbar = $null
if (!$NoTaskbar) {
    try {
        if (-not ('StartPageTestTaskbar' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public sealed class StartPageTestTaskbar : IDisposable
{
    [ComImport, Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList3
    {
        void HrInit(); void AddTab(IntPtr hwnd); void DeleteTab(IntPtr hwnd); void ActivateTab(IntPtr hwnd); void SetActiveAlt(IntPtr hwnd);
        void MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);
        void SetProgressValue(IntPtr hwnd, ulong completed, ulong total); void SetProgressState(IntPtr hwnd, int state);
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateWindowEx(uint exStyle, string cls, string title, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SetWindowText(IntPtr hwnd, string text);
    [DllImport("user32.dll")] private static extern bool PeekMessage(out MSG msg, IntPtr hwnd, uint min, uint max, uint remove);
    [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG msg);
    [DllImport("user32.dll")] private static extern IntPtr DispatchMessage(ref MSG msg);
    [StructLayout(LayoutKind.Sequential)] private struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
    private const int TBPF_NORMAL = 2, TBPF_ERROR = 4, SW_SHOWMINNOACTIVE = 7;
    private readonly IntPtr window; private readonly ITaskbarList3 taskbar; private string title;

    public StartPageTestTaskbar(string text)
    {
        window = CreateWindowEx(0x00040000 /* WS_EX_APPWINDOW */, "STATIC", text, 0x00CF0000 /* WS_OVERLAPPEDWINDOW */, 0, 0, 480, 90, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (window == IntPtr.Zero) throw new InvalidOperationException("No taskbar window.");
        ShowWindow(window, SW_SHOWMINNOACTIVE); title = text;
        taskbar = (ITaskbarList3)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11d0-958A-006097C9A090")));
        taskbar.HrInit(); Pump();
    }

    // Called every loop: the taskbar button appears a moment after the window, so the progress is set again each time.
    public void Update(string text, double fraction, bool failed)
    {
        if (text != title) { SetWindowText(window, text); title = text; }
        try
        {
            taskbar.SetProgressState(window, failed ? TBPF_ERROR : TBPF_NORMAL);
            taskbar.SetProgressValue(window, (ulong)Math.Round(Math.Max(0, Math.Min(1, fraction)) * 1000), 1000);
        }
        catch (COMException) { }
        Pump();
    }

    private void Pump() { MSG msg; while (PeekMessage(out msg, IntPtr.Zero, 0, 0, 1)) { TranslateMessage(ref msg); DispatchMessage(ref msg); } }
    public void Dispose() { DestroyWindow(window); Pump(); }
}
'@
        }
        $taskbar = [StartPageTestTaskbar]::new("StartPage tests 0/$($tests.Count), starting")
    } catch { $taskbar = $null }
}

$failed = 0; $next = 0; $finished = 0; $running = [Collections.Generic.List[object]]::new()
$startedAll = [DateTime]::UtcNow; $lastStatus = $startedAll
while ($next -lt $tests.Count -or $running.Count -gt 0) {
    # Fill free slots in order. "Run alone" tests are queued last and start only when nothing else runs.
    while ($next -lt $tests.Count -and ($running.Count -lt $Parallel) -and !($alone[$tests[$next].FullName] -and $running.Count -gt 0)) {
        $running.Add((Start-Test $tests[$next])); $next++
        if ($alone[$tests[$next - 1].FullName]) { break }
    }
    foreach ($job in @($running)) {
        $ended = Read-Test $job
        if (!$ended -and $StallMinutes -gt 0 -and ([DateTime]::UtcNow - $job.LastOutput).TotalMinutes -ge $StallMinutes) {
            $job.Stalled = $true; & taskkill.exe /PID $job.Process.Id /T /F 2>&1 | Out-Null; $ended = $true
        }
        if ($ended) { Finish-Test $job; [void]$running.Remove($job); $finished++ }
    }
    # Estimate: what is left of the running tests plus the remembered durations of the queued ones, spread over the workers.
    $now = [DateTime]::UtcNow; $elapsed = ($now - $startedAll).TotalSeconds
    $runningLeft = @($running | ForEach-Object { [Math]::Max(0,(Known $_.Test.BaseName) - ($now - $_.Started).TotalSeconds) })
    $queued = 0.0; for ($i = $next; $i -lt $tests.Count; $i++) { $queued += Known $tests[$i].BaseName }
    $longest = ($runningLeft | Measure-Object -Maximum).Maximum; if ($null -eq $longest) { $longest = 0 }
    $left = [Math]::Max($longest,(($runningLeft | Measure-Object -Sum).Sum + $queued) / $Parallel)
    $active = ($running | ForEach-Object { "$($_.Name) $([Math]::Min($_.Passes,$_.Expected))/$($_.Expected)" }) -join ', '
    $status = "[$finished/$($tests.Count) done$(if ($active) { ", running $active" })] $(Format-Span $elapsed) elapsed, ~$(Format-Span $left) left"
    Write-Progress -Activity "StartPage tests ($Parallel at a time)" -Status $status -PercentComplete ([int](100 * $finished / [Math]::Max(1,$tests.Count)))
    if ($taskbar) {
        $fraction = [Math]::Max($finished / [Math]::Max(1,$tests.Count), $elapsed / [Math]::Max(1,$elapsed + $left))
        try { $taskbar.Update("StartPage tests $finished/$($tests.Count), ~$(Format-Span $left) left$(if ($failed) { ", $failed failed" })", $fraction, $failed -gt 0) } catch { }
    }
    if ($StatusSeconds -gt 0 -and ($now - $lastStatus).TotalSeconds -ge $StatusSeconds -and $running.Count) { $status; $lastStatus = $now }
    if ($running.Count) { Start-Sleep -Milliseconds 200 }
}
Write-Progress -Activity 'StartPage tests' -Completed
if ($taskbar) { try { $taskbar.Dispose() } catch { } }
try { New-Item -ItemType Directory -Force $timingDir | Out-Null; $timings | ConvertTo-Json | Set-Content $timingFile -Encoding UTF8 } catch { }
"passed $($tests.Count - $failed) / $($tests.Count) in $(Format-Span ([DateTime]::UtcNow - $startedAll).TotalSeconds)"
exit $failed
