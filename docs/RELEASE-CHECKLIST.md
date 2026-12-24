# Release checklist

## What makes a version 1.0.0

These were the criteria for the first stable release (step 25.19):

- Steps 25.1 to 25.19 of the [roadmap](../CUSTOMIZATION-ROADMAP.md) are done.
- No known crash, data loss or freeze.
- Updating from 0.25.x and from the original StartPage keeps pages, profiles and settings.
- A new user gets a working dashboard from the welcome guide without reading documentation.
- Missing or disabled extensions leave a message in their widget and nothing else breaks.
- Every feature is described in the README or `docs`.

After 1.0.0: fixes raise the last number, new features the middle one, and changes that break saved dashboards or the public SDK interfaces the first one. The update check then offers stable releases only.

## Before the release

- [ ] Full test suite passes on the Release build.
- [ ] Clean installation: welcome guide, every page opens, restart keeps everything.
- [ ] Update over the previous release with real data; update from the original StartPage.
- [ ] Startup and page changes are not slower than the previous release ([performance](PERFORMANCE.md)).
- [ ] README, screenshots and docs match the version.

## Files with the version

- [ ] `source/StartPage/extension.yaml`
- [ ] `source/StartPage/Properties/AssemblyInfo.cs`
- [ ] `InstallerManifest/santodan_StartPage_Enhanced_Plugin.yaml`: new entry at the top, with the changelog
- [ ] `README.md`: the package name in Quick start
- [ ] `CUSTOMIZATION-ROADMAP.md`: tick the step and move the arrow

## Publish

- [ ] Build Release and install the `.pext` it makes once more.
- [ ] Commit, tag and push.
- [ ] Create the GitHub release with the `.pext`. From 1.0.0 on it is **not** a prerelease.
- [ ] Check that the link in the installer manifest downloads the package.
