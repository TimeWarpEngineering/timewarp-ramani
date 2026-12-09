# Refresh outdated NuGet packages and bump version to 1.0.0-beta.28

## Description

`ganda nuget outdated` on 2026-12-09 reports three outdated packages, all prerelease patch bumps:

| Package | Current | Latest | Source |
|---------|---------|--------|--------|
| TimeWarp.Builder | 2.1.0-beta.1 | 2.1.0-beta.2 | nuget.org |
| TimeWarp.Pele | 1.0.0-beta.5 | 1.0.0-beta.6 | github-timewarp |
| TimeWarp.Taratibu | 1.0.0-beta.19 | 1.0.0-beta.20 | github-timewarp |

Each is referenced by a shipped library with no `PrivateAssets=all`, so consumers see the new
dependency versions and the package version must move.

`source/Directory.Build.props` still has `<Version>1.0.0-beta.27</Version>`, and `v1.0.0-beta.27`
is already released. Tasks 041 to 044 merged after that release without a version bump.

## Requirements

- Edit `Directory.Packages.props` in this repo only. Move the three packages to the versions in
  the table. Run `ganda nuget outdated` first; if a newer version of any package has appeared,
  take it and list it in `## Results`.
- Set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.27 to 1.0.0-beta.28. The
  prerelease suffix is `-beta.N`, never `+beta.N`.
- Fix what a bump breaks. A bump that cannot be fixed here stays at its old version, with the
  reason in `## Results`.
- Do not cut the release in this task.

## Checklist

- [ ] TimeWarp.Builder, TimeWarp.Pele and TimeWarp.Taratibu bumped in `Directory.Packages.props`
- [ ] `<Version>` is `1.0.0-beta.28`
- [ ] `./bin/dev build` and the tests pass
- [ ] `ganda nuget outdated` reports nothing outdated, or each remaining package is explained in `## Results`
- [ ] `ganda repo audit` passes

## Session

- Created: 377453f4-3c61-4feb-990d-156f507795bc (2026-12-09), filed from the groom session for Steven
