# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
Filter: (all)
Outdated:
  TimeWarp.Pele 1.0.0-beta.2 -> 1.0.0-beta.3 (library: source/timewarp-ramani-classes-pele/timewarp-ramani-classes-pele.csproj has no PrivateAssets=all)
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.25 to 1.0.0-beta.26 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Bump TimeWarp.Pele from 1.0.0-beta.2 to 1.0.0-beta.3 in the repo's central `Directory.Packages.props`, and bump the package `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.25 to 1.0.0-beta.26 (a library consumes Pele without PrivateAssets=all, so consumers see the new dependency and a new release is needed).

Acceptance criteria:
- `Directory.Packages.props` pins TimeWarp.Pele 1.0.0-beta.3; no other package changes.
- `source/Directory.Build.props` `<Version>` is `1.0.0-beta.26` (hyphen suffix, not `+`).
- `./bin/dev build` passes; the Pele-consuming test runfiles pass; `ganda repo audit` passes.

## Session

- Minted by ganda task wave run 20261126T021837Z-0cb631
- 2026-11-26 implementer: bumped TimeWarp.Pele 1.0.0-beta.2 → 1.0.0-beta.3 in `Directory.Packages.props` and `<Version>` 1.0.0-beta.25 → 1.0.0-beta.26 in `source/Directory.Build.props`. No code changes needed.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d063caeb-33e5-4977-a9ac-b76f1767be7b, max-turns 500, Done — 2026-11-26T03:03:24Z
- Review oracle: general (grok, vendor xAI, Grok 4.7), session 01a215ce-eddd-77b0-ba95-072053e70246, effort 1, turn cap 80, 2026-11-26
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a215ce-eddd-77b0-ba95-072053e70246, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-26T03:07:41Z

## Results

Changes:
- `Directory.Packages.props`: `TimeWarp.Pele` 1.0.0-beta.2 → 1.0.0-beta.3.
- `source/Directory.Build.props`: `<Version>` 1.0.0-beta.25 → 1.0.0-beta.26.

Gates:
- `./bin/dev build` — passed (0 errors, 3 pre-existing warnings: RS1041 ×2, CM004 test fixture).
- No test file added or edited. The tests covering Pele are project-based Jaribu suites (no `#if !JARIBU_MULTI` standalone runfiles; `./bin/dev test` takes no file args), so CI runs them. As a spot check, the built suite executables were run directly:
  - `tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests` — passed 30/30.
  - `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests` — passed 126/126.
- `ganda repo audit` — passed (exit 0). One advisory warning, `vscode-window-icon` (`.vscode/settings.json` missing); that file is gitignored local state, so there is no repo change to make for it.

### How to validate

Smoke:
```bash
grep -n 'TimeWarp.Pele' Directory.Packages.props
grep -n '<Version>' source/Directory.Build.props
./bin/dev build
```

Expect: `TimeWarp.Pele` pinned at `1.0.0-beta.3`, `<Version>1.0.0-beta.26</Version>`, and the build succeeds with 0 errors.

### Review

- Round 1, effort 1, roster general.
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. Final open count 0.
- Disposition: clean. No wontfix. No escalation. The implementer restatement matches the original task. No misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
