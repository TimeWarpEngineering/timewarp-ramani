# Round 1 — general
**Date:** 2026-11-17
**Scope reviewed:** branch `task/031-adopt-the-shared-pull-request-build-classifier-and` vs merge-base `5ec96a16` (`master...HEAD`)

## Summary

The pull-request pipeline calls `PullRequestBuildClassifier.DecideAsync` before self-install, prints the decision, and exits 0 on skip. The DevCli and Nuru pins are 4.0.0-beta.15, `pull_request` has no paths filter, and the push filter keeps its why comment. The recorded build, test, and audit gates cover that wiring, and the kanban-only smoke matches the classifier skip text. The declared `buildPaths` list is one packed file short: `third-party-notices.md` is still a default non-build path, so a pull request that changes only that file skips the pack.

## Issues

### Issue 1 — Severity: bug
- File: .timewarp/dev.jsonc:11
- Description: `pullRequestBuild.buildPaths` is `["readme.md", "assets/**"]`. The shared classifier (TimeWarp.Nuru.DevCli 4.0.0-beta.15) treats a root path ending in `.md` as non-build unless it is listed in `buildPaths` or sits under `source`, `tests`, `tools`, or `msbuild`. `third-party-notices.md` is packed into the nupkg (`source/timewarp-ramani-pele/timewarp-ramani-pele.csproj:32` and `source/timewarp-ramani-blazor/timewarp-ramani-blazor.csproj:35`, both `IsPackable` with `Pack="true"`). A pull request that changes only that file now skips build and test and still reports CI success, because upload uses `if-no-files-found: ignore` on every `pull_request`. Before this change the same pull request ran the full pipeline. `## Results` states that no other build input lives outside the protected roots. That inventory misses this file. The goal restatement lists only `readme.md` and `assets/logo.png`. Requirement 5 asks for every input outside those roots that feeds the build. No command was re-run; the skip follows `IsNonBuildPath` in the pinned package (`content/any/services/pull-request-build-classifier.cs`), which returns true for a root `*.md` that is not in `BuildPaths`.
- Suggestion: Add `third-party-notices.md` to `pullRequestBuild.buildPaths` beside `readme.md`. Correct the Results inventory. The push paths filter also omits this file; that gap matches the follow-up already written for `readme.md` and `assets/**`, and the task said to keep the push filter.
- Status: open
