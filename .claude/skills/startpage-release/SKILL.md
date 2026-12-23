---
name: startpage-release
description: Release checklist for StartPage-for-Playnite-Enhance - which files carry the version, the InstallerManifest changelog format, README badge/install path, and where the .pext is produced. Use only when the owner explicitly asks to prepare a release or bump the version.
---

# Release (only when asked)

## Version number rule (owner's instruction, until v1.0.0)

- The version is the **roadmap step being worked on** in `CUSTOMIZATION-ROADMAP.md`, and it is set **when work on
  that step starts**, not at release time (owner's instruction, repeated 2026-12-06 after step 25.3 was built under
  0.25.2). Starting step 25.4: set `extension.yaml` and `AssemblyInfo.cs` to `0.25.4` with the first change of the step.
  Whole steps before 25 were `0.<step>.0` (23 -> `0.23.0`); step 25's substeps use the substep as the patch
  (25.2 -> `0.25.2`, 25.3 -> `0.25.3`).
- At release, the version is normally already right: add the installer manifest entry and README path, and check
  that `extension.yaml`/`AssemblyInfo.cs` match the step.
- Fixes released after a step's release and before the next step starts: ask the owner (the next patch number
  belongs to the next substep).
- Release: tick the released step (`[x]`) and move the `➡️` arrow in `CUSTOMIZATION-ROADMAP.md` to the step
  worked on next (rule in `startpage-context`).
- Never reuse or skip back: if a version already exists as a tag/release, bump the patch.
- `1.0.0` is the first stable release and the next version after 0.25.18 (owner, 2026-12-23): step 25.19 is released as
  `1.0.0`, not `0.25.19`; after it, use normal semantic versioning.
- Tags are `vX.Y.Z`; the package is `santodan_StartPage_Enhanced_Plugin_X_Y_Z.pext`.

Experimental `0.x.y` releases are published as GitHub **prereleases** (the update checker offers them until 1.0.0).
Reference commit: `git show 5fdb7a1` ("Prepare experimental 0.21.0 release") plus the version lines of
`e8a6f45`.

## Files to update together

| File | Change |
| --- | --- |
| `source/StartPage/extension.yaml` | `Version: X.Y.Z` |
| `source/StartPage/Properties/AssemblyInfo.cs` | `AssemblyVersion` and `AssemblyFileVersion` `"X.Y.Z.0"` |
| `InstallerManifest/santodan_StartPage_Enhanced_Plugin.yaml` | New entry at the **top** of `Packages:` (below) |
| `README.md` | Install step path `santodan_StartPage_Enhanced_Plugin_X_Y_Z.pext`. The "Latest release downloads" badge uses `github/downloads-pre/.../latest/total` and follows the newest release automatically - do not put a version in it (a tag badge pushed before its release exists gets cached by GitHub as "Repo or release not found"). |
| `CUSTOMIZATION-ROADMAP.md` | Move finished items if the owner tracks them there |

```yaml
  - Version: X.Y.Z
    RequiredApiVersion: 6.15.0   # the PlayniteSDK version in StartPage.csproj
    ReleaseDate: YYYY-MM-DD
    PackageUrl: https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases/download/vX.Y.Z/santodan_StartPage_Enhanced_Plugin_X_Y_Z.pext
    Changelog:
      - Added <feature, user-facing wording>.
      - Fixed <bug, user-facing wording>.
```

Changelog bullets: one line each, past tense, start with Added/Improved/Fixed, no internal class names.
Draft them from `git log --format=%s <previous-release-commit>..HEAD`.

## Build the package

Release build runs `Toolbox.exe pack` (post-build event in `StartPage.csproj`, looks in
`%LocalAppData%\Playnite` then `E:\Programs\Playnite`) and writes
`source/StartPage/bin/santodan_StartPage_Enhanced_Plugin_X_Y_Z.pext`. Build + full tests with
`startpage-recipes` before reporting the release ready. Tagging/publishing on GitHub is the owner's step.
