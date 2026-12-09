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
- Review round 1: general (grok, session `01a25a82-9948-7e83-86cc-b8e47dc32156`), effort 1, turn cap 80 — 2026-12-09. M1 open. Disposition not written.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a82-9948-7e83-86cc-b8e47dc32156, max-turns 80, artifacts general.md, merged.md — 2026-12-09T11:18:11Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2a111a7a-749e-4583-a91b-0c15d510cfec, max-turns 500, Done — 2026-12-09T11:19:37Z
- Review round 2: general (grok, session `01a25a87-d219-7020-ac86-c5cabe48807e`), effort 1, turn cap 80 — 2026-12-09. M1 fixed. Disposition clean.

## Results

TimeWarp.Builder moves from 2.1.0-beta.1 to 2.1.0-beta.2, TimeWarp.Pele from 1.0.0-beta.5 to
1.0.0-beta.6, and TimeWarp.Taratibu from 1.0.0-beta.19 to 1.0.0-beta.20 in
`Directory.Packages.props`. The package version in `source/Directory.Build.props` moves from
1.0.0-beta.27 to 1.0.0-beta.28. `ganda nuget outdated` before the edit showed only these three,
with no newer versions than the task table. No code change was needed: the build is clean and all
seven test projects pass with no snapshot changes, including the use-case and sequence SVG
snapshots that `TimeWarp.Pele` renders and the four suites that compile against `TimeWarp.Builder`. The stale comment above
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
  - Fix pass (review round 1 M1), after a fresh `./bin/dev build`, same way, one after another:
    - `tests/timewarp-ramani-tests` (TimeWarp.Builder) — 575 passed, 0 failed.
    - `tests/timewarp-ramani-usecases-tests` (TimeWarp.Builder; Pele use-case SVG snapshots) — 45 passed, 0 failed.
    - `tests/timewarp-ramani-interactions-tests` (TimeWarp.Builder; Pele sequence SVG snapshots) — 35 passed, 0 failed.
    - `tests/timewarp-ramani-packages-tests` (TimeWarp.Builder) — 39 passed, 0 failed.
  - `git status` after the runs shows no new or changed snapshot files.
- `./bin/dev deps check` — not available in this repo's dev CLI.
- `ganda nuget outdated` after the edit — "All packages are up to date!"

Smoke: run `ganda nuget outdated` and `./bin/dev build` in the worktree.
Expect: no outdated packages; the build succeeds; `grep Version source/Directory.Build.props` shows
`1.0.0-beta.28`; CI's `./bin/dev test` passes with no snapshot changes.

### Review

- Round 1, effort 1, roster general (grok session `01a25a82-9948-7e83-86cc-b8e47dc32156`). Raised M1 (bug): the recorded suites were pele, taratibu, and classes. The use-case and interaction Pele snapshot projects, and the Ramani, use-case, interaction, and packages suites that consume `TimeWarp.Builder`, had no pass/fail counts.
- Fix pass for round 1 (implement-fix-2, 2026-12-09): M1 fixed. Ran the four omitted suites (575, 45, 35, 39 passed, 0 failed) and corrected the summary sentence; counts are under `### How to validate`.
- Round 2, effort 1, roster general (grok session `01a25a87-d219-7020-ac86-c5cabe48807e`). Re-checked M1 against that record and the fix delta (`a72961a`..`7b5700b`). Product files are unchanged. M1 stays fixed. No new findings.
- Counts (final, round 2): bug 0 open / 1 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0.
- Disposition: clean. `review/disposition.md`.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- The restatement misread is under `## Learnings`. The pins and `<Version>` follow the original task. This review did not re-run build, test, or audit.

## Learnings

- Misread: `## Goal (implementer restatement)` says done when the build and covering tests pass and the audit passes. The original checklist requires the tests to pass and leaves `ganda repo audit` as a host step, still unchecked. "Covering tests" was taken as the three projects named next to each package. That skips the use-case and interaction Pele snapshot suites and the Ramani, packages, use-case, and interaction suites that compile against `TimeWarp.Builder`. The restatement also omits "if a newer version has appeared, take it." `## Results` still records that `ganda nuget outdated` showed no newer versions, so the pins match the task table. The audit clause did not produce a recorded audit pass. why: review round 1, 2026-12-09

## Review

- Round 1: Blocked — open M1
- Round 2: Done
