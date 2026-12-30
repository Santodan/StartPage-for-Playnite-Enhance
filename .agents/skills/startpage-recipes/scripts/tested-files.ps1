# Remembers which tests passed for which content of every changed file (%TEMP%\StartPageTests\tested.json). Owner request
# (2026-12-30): nothing of a version is committed while it is made, so comparing with the last commit selected nearly every
# test after each small fix. Used by run-tests.ps1 (writes) and select-tests.ps1 (reads).
$testMemoryFile = Join-Path $env:TEMP 'StartPageTests\tested.json'

# The files that differ from the last commit, with a hash of their content.
function Get-ChangedState([string]$repo) {
    $state = [ordered]@{}
    Push-Location $repo
    try {
        # core.safecrlf=false: git's LF/CRLF warnings on stderr stop Windows PowerShell 5.1 when errors are terminating.
        $files = @(git -c core.safecrlf=false diff --name-only HEAD 2>$null) + @(git ls-files --others --exclude-standard 2>$null)
        foreach ($file in @($files | Where-Object { $_ } | Sort-Object -Unique)) {
            if (!(Test-Path -LiteralPath $file -PathType Leaf)) { $state[$file] = 'deleted'; continue }
            $state[$file] = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
            if ($file -eq 'tests/Test-DashboardPages.ps1') {
                # Other tests run its first part as their fixture: its own entry, so other edits do not select all of them.
                $text = [IO.File]::ReadAllText((Join-Path $repo $file)); $end = $text.IndexOf('    $window.Show()')
                $sha = [Security.Cryptography.SHA256]::Create()
                $state["$file#fixture"] = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($text.Substring(0,[Math]::Max(0,$end)))))
            }
        }
    } finally { Pop-Location }
    $state
}

# False when a changed source file is newer than the Release build: the tests then run older code.
function Test-BuildCurrent([string]$repo,$state) {
    $dll = Get-Item (Join-Path $repo 'source\StartPage\bin\Release\StartPagePlugin.dll') -ErrorAction SilentlyContinue
    if (!$dll) { return $false }
    foreach ($file in $state.Keys) { if ($file -match '^source/.*\.(cs|xaml|csproj)$' -and $state[$file] -ne 'deleted' -and (Get-Item -LiteralPath (Join-Path $repo $file)).LastWriteTimeUtc -gt $dll.LastWriteTimeUtc) { return $false } }
    $true
}

function Read-TestMemory {
    $memory = @{}
    try { if (Test-Path $testMemoryFile) { (Get-Content $testMemoryFile -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $memory[$_.Name] = @{ Hash = $_.Value.Hash; Tests = @($_.Value.Tests) } } } } catch { $memory = @{} }
    $memory
}

# Saved after every test, so a stopped run keeps what it finished. A failed test counts as not run for every file.
function Save-TestResult([string]$repo,$state,[string]$test,[bool]$ok) {
    $memory = Read-TestMemory; $now = Get-ChangedState $repo; $next = [ordered]@{}
    foreach ($file in $now.Keys) {
        $old = $memory[$file]; $tests = @(); if ($old -and $old.Hash -eq $now[$file]) { $tests = @($old.Tests | Where-Object { $_ -and $_ -ne $test }) }
        # Not when the file was edited while the test ran.
        if ($ok -and $state[$file] -eq $now[$file]) { $tests += $test }
        $next[$file] = @{ Hash = $now[$file]; Tests = @($tests | Sort-Object -Unique) }
    }
    New-Item -ItemType Directory -Force (Split-Path $testMemoryFile) | Out-Null
    $next | ConvertTo-Json -Depth 4 | Set-Content $testMemoryFile -Encoding UTF8
}
