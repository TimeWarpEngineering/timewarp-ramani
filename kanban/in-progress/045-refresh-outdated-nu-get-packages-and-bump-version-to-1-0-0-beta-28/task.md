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

## Goal (implementer restatement)

Bring the three outdated prerelease packages (TimeWarp.Builder 2.1.0-beta.2, TimeWarp.Pele
1.0.0-beta.6, TimeWarp.Taratibu 1.0.0-beta.20) up to date in `Directory.Packages.props`, and move
the package version to `1.0.0-beta.28` because shipped libraries pass these dependencies to
consumers and beta.27 is already released. Done when the build and covering tests pass,
`ganda nuget outdated` is clean (or each leftover is explained), and the audit passes. No release.

## Checklist

- [x] TimeWarp.Builder, TimeWarp.Pele and TimeWarp.Taratibu bumped in `Directory.Packages.props`
- [x] `<Version>` is `1.0.0-beta.28`
- [x] `./bin/dev build` and the tests pass
- [x] `ganda nuget outdated` reports nothing outdated, or each remaining package is explained in `## Results`
- [ ] `ganda repo audit` passes (host audit step)

## Session

- Created: 377453f4-3c61-4feb-990d-156f507795bc (2026-12-09), filed from the groom session for Steven
- Implement: 2026-12-09, ganda task work implement oracle (Claude Opus 5.5)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fe596bdb-ebec-44f2-89c5-d2d5d9bdcd9a, max-turns 500, Done — 2026-12-09T11:13:54Z

## Results

TimeWarp.Builder moves from 2.1.0-beta.1 to 2.1.0-beta.2, TimeWarp.Pele from 1.0.0-beta.5 to
1.0.0-beta.6, and TimeWarp.Taratibu from 1.0.0-beta.19 to 1.0.0-beta.20 in
`Directory.Packages.props`. The package version in `source/Directory.Build.props` moves from
1.0.0-beta.27 to 1.0.0-beta.28. `ganda nuget outdated` before the edit showed only these three,
with no newer versions than the task table. No code change was needed: the build is clean and
the snapshot tests for Pele, Taratibu and the class model pass unchanged. The stale comment above
the Taratibu pin ("1.0.0-beta.18 is the newest published") now states only that beta.18 is the
first version with the journal surface. No release is cut.

### How to validate

Gates run:

- `./bin/dev build` — Build completed successfully.
- No test file was added or edited. The covering suites are MTP test projects (`JARIBU_MULTI` set in
  the csproj, not standalone runfiles), and `./bin/dev test` takes no file argument, so CI runs the full
  suite. The built executables that cover the bumped packages were run one after another:
  - `tests/timewarp-ramani-pele-tests` (TimeWarp.Pele) — 36 passed, 0 failed.
  - `tests/timewarp-ramani-taratibu-tests` (TimeWarp.Taratibu) — 32 passed, 0 failed.
  - `tests/timewarp-ramani-classes-tests` (TimeWarp.Builder) — 204 passed, 0 failed.
- `./bin/dev deps check` — not available in this repo's dev CLI.
- `ganda nuget outdated` after the edit — "All packages are up to date!"

Smoke: run `ganda nuget outdated` and `./bin/dev build` in the worktree.
Expect: no outdated packages; the build succeeds; `grep Version source/Directory.Build.props` shows
`1.0.0-beta.28`; CI's `./bin/dev test` passes with no snapshot changes.
