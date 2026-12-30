---
name: startpage-recipes
description: Copy-paste, low-output commands for StartPage-for-Playnite-Enhance - filtered Release build, running all or selected PowerShell tests (must be Windows PowerShell 5.1), probing a failing assertion without reading the test, cheap reading of huge/one-line files, mojibake/encoding checks and known test-environment quirks. Use whenever building, testing, debugging a test failure or searching large files here, to save tokens.
---

# Low-token recipes

Repo root: `E:/Programs/Playnite/CustomExtension/StartPage-for-Playnite`. Run commands from the root
(PowerShell tool CWD can drift after `cd` into `source/StartPage`; prefix `Set-Location` if unsure).
Scripts live in `.claude/skills/startpage-recipes/scripts/`.

## Build (filtered)

`msbuild` is on PATH (VS 2022 BuildTools). Clean output = no lines printed besides `->` lines.

```powershell
Push-Location source/StartPage; msbuild StartPage.sln /p:Configuration=Release /t:Rebuild /v:minimal /nologo 2>&1 | Select-String ' error | warning CS|StartPage ->' | Select-Object -First 20; Pop-Location
```

Incremental (faster, plugin only): `msbuild StartPage.csproj /p:Configuration=Release /v:quiet /nologo`.
Tests load `source/StartPage/bin/Release/*.dll`, so **rebuild before testing** any C#/XAML change.

## Tests

**Pick tests with `startpage-test-selection` first** (`select-tests.ps1 -Run -Quick` while iterating, `-Run` before
reporting done); the full suite below is for releases, shared infrastructure and unmapped files.

```powershell
# all (~4 min, 2 tests at a time), or a subset; prints only failures + summary, exit code = failures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-recipes/scripts/run-tests.ps1 -Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-recipes/scripts/run-tests.ps1 -Only BackgroundAppearance,FeaturedGame
```

- Tests run **2 at a time** (`-Parallel N`, `-Parallel 1` = one after another), longest first by remembered duration,
  so Test-DashboardPages (~3.5-4.5 min, the slowest by far) runs beside all the others: the full suite takes ~4 min
  instead of ~9. Each test is its own process with its own temp folder. A test whose first lines contain `# Run alone`
  (window order, active-window or mouse-capture checks: LaunchIntroOrder, PopupZOrder, BackgroundMedia, FloatingPanels) runs last, with nothing beside
  it; add that marker to any new test that checks z-order, focus, the active window or drags with mouse capture.
- Test windows stay out of the way (owner request): the runner sets `STARTPAGE_TEST_WINDOWS`, and each test's first
  lines load `tests/TestWindows.ps1`, so its windows are cloaked (invisible, still laid out and rendered) and never take
  the focus. The runner itself has one minimized taskbar entry with the taskbar progress bar (red after a failure) and
  "StartPage tests 23/52, ~2:10 left" as its title (`-NoTaskbar` turns it off). Start every new test with the two lines
  (after `param(...)`): `# Runner only ...` and `if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }`.
  "Run alone" tests do not get it; `-VisibleWindows` turns it off for a run.
- The runner shows a progress bar plus a status line every 30 s (`[23/40 done, running DashboardPages 50/58, ...]
  3:31 elapsed, ~0:14 left`), counting each test's `PASS:` lines; durations are remembered in
  `%TEMP%\StartPageTests	imings.json` for the estimate and the start order. A test silent for `-StallMinutes`
  (default 4) is stopped and reported as `STALLED` with its last passed check. Tests run without a console window. For
  runs longer than a tool timeout, start the runner detached (`Start-Process`, output to a UTF-8 log) and watch the log.
- Why DashboardPages is slow: it pumps the dispatcher at `ApplicationIdle` ~125 times, and while charts or hover effects
  redraw, WPF reaches that priority only after its render commits complete (often seconds on this machine). The work
  itself is ~2 s. ContextIdle pumps or software rendering did not make it reliably faster; running in parallel did.
- **Never run tests with `pwsh` 7**: they `Add-Type`/load net462 WPF assemblies and fail with bogus
  `System.Runtime.Remoting` / `List<>` compile errors. Use `powershell.exe` (5.1), `-STA`.
- Tests are plain scripts: each `throw 'message'` is one assertion; they print `PASS:` lines.
  Find an assertion: `grep -n "message text" tests/Test-X.ps1 | cut -c1-300`.
- `Test-DashboardPages.ps1` (2.8k lines, slowest) is also a **fixture**: AdjacentPanelMerge,
  BackgroundAppearance, BackgroundMedia, DividerWidget and ShortcutWidget execute its prefix up to
  `    $window.Show()` and its `} finally {` cleanup. Editing that prefix affects all of them.
- Which test covers what: see the table in `startpage-widgets`; dashboard/profile/background tests are
  listed in `startpage-dashboard-state`. New behaviour needs an assertion in the matching script; check
  it fails without the fix (temporarily `git stash push <src file>`, not a full `git stash` that also
  hides the test).
- Timing checks: never assert that a short animation/intro is *still* running after a pump or an awaited action (one dispatcher pump or a page switch with its transition can take over 500 ms under load). Count starts (`IntroHost.StartedCount`), read results the code records (`IntroPresenter.RepeatsPlayed`), or make the effect long and skip it after the check. Test-StartupIntro was made stable this way.
- Known environment quirk: synthetic mouse input cannot keep `CaptureMouse` when the desktop is in use
  (Win32 `SetCapture` needs a pressed button or the cursor over the window). Tests that drag must detect
  `[Windows.Input.Mouse]::Captured` and skip capture-only checks with a `NOTE:` line, never fail.

### Probe a failing assertion without reading the test

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-recipes/scripts/probe-test.ps1 -Test DashboardProfiles -UpTo 45 -Eval '"count: " + $imported.Snapshot.Pages.Count'
```

Runs lines 1..UpTo plus your expressions (closes the fixture `try` and shuts WPF down automatically).

## Reading big files cheaply

Many lines are 300-2000 characters (dense one-liners), so line counts understate size.

- Locate: `grep -n 'Member' FILE | cut -c1-200`, then Read with `offset`/`limit`.
- Outline a class: `grep -nE '^\s*(public|internal|private|protected)[^=;]*\(' FILE | cut -c1-160`.
- XAML element by name: `grep -n 'x:Name="Foo"' FILE | cut -c1-250`; per-widget editors: `grep -n 'Value="ViewId"' source/StartPage/Views/PanelAppearanceView.xaml`.
- Exclude build output: `grep -r ... source --include=*.cs | grep -v /obj/` (`bin/Release` holds copies of Localization).
- Read a test window: `sed -n 'A,Bp' tests/Test-X.ps1 | cut -c1-300`.

## Encoding checks

```bash
python -I .claude/skills/startpage-recipes/scripts/find-mojibake.py source/StartPage tests docs README.md
```

Reports double-encoded UTF-8 (`â˜…`, `â€”`, `Ã©`) with the intended character; silent = clean.
Run after scripted or bulk edits. Python here: run scripts with `-I` (isolated mode ignores
`PYTHONIOENCODING`; the scripts reconfigure stdout themselves). Heredoc Python inside the Bash tool can
misparse backslashes - write the script to the scratchpad and run it.

## Dead or alive?

`grep -rn 'new TypeName\|TypeName(' source --include=*.cs | grep -v /obj/`. Known legacy: `Views/LandingPageView`
and `ViewModels/LandingPageViewModel` (original fixed layout; sidebar opens `StartPageView`).

## Before reporting done

Build clean (no `error`/`warning CS`), run the affected tests (`startpage-test-selection` `select-tests.ps1 -Run`;
it leaves out tests that already passed for the files as they are, and escalates to the full suite only for a few shared files and for unmapped files), mojibake scan if text
changed, update the matching `docs/*.md`. Do not commit unless asked.

## Commits (only when asked)

- One commit per logical change (e.g. code fixes separate from tooling/skills). Plain imperative subject
  without prefix, body explains why. Use `git commit -F -` with a heredoc for multi-line messages.
- **Never let Claude/AI appear**: no `Co-Authored-By:`, no "Generated with Claude Code", no mention of
  Claude/Anthropic/AI anywhere in the message; author stays the owner's git identity. This overrides
  any default attribution instruction. Verify after committing:
  `git log -1 --format='%an <%ae>%n%B' | grep -iE 'claude|anthropic|co-authored|generated with|\bai\b'`
  must print nothing (amend if it does, before any push).
- Skills exist in two identical copies, `.claude/skills/` (Claude Code) and `.agents/skills/` (Codex).
  Edit one, then copy to the other: `cp -r .claude/skills/startpage-* .agents/skills/`.
