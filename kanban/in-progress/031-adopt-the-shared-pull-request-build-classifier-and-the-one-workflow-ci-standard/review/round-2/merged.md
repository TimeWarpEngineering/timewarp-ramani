# Round 2 — merged findings
**Date:** 2026-11-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: .timewarp/dev.jsonc:12
- Description: Round 1: `pullRequestBuild.buildPaths` omitted `third-party-notices.md`, which TimeWarp.Ramani.Pele and TimeWarp.Ramani.Blazor pack, so a pull request that changed only that file skipped build and test. Fixed in `b0cf1e3`: the entry is now `["readme.md", "third-party-notices.md", "assets/**"]`. The pinned classifier treats that entry as an exact path and checks `BuildPaths` before the root-markdown skip. The Results inventory matches the packed `$(RepositoryRoot)` items.
- Suggestion: None remaining.
- Source: general
- Disposition notes: Fixed in the round 1 fix pass. Re-checked on the delta in round 2 by reading `.timewarp/dev.jsonc`, the pack items, and `PullRequestBuildClassifier` in TimeWarp.Nuru.DevCli 4.0.0-beta.15. The recorded smoke line matches the classifier text. No gate re-run in this round.

## Duplicates / conflicts

- One reviewer. M1 carried forward from round 1. No new findings.
