# Round 2 — general
**Date:** 2026-11-17
**Scope reviewed:** delta since round-1 base `3a23f8b2d69e397b4f29e59ac2c15819422b71bf` (`review/round-1/base.sha`) through `b0cf1e3`. Product file: `.timewarp/dev.jsonc`.

## Summary

The fix pass adds `third-party-notices.md` to `pullRequestBuild.buildPaths`. In TimeWarp.Nuru.DevCli 4.0.0-beta.15, a `buildPaths` entry is an exact repo-relative path unless it ends in `/**`, and `BuildPaths` are applied before the default rule that treats root markdown as non-build. A pull request that changes only that file now builds. The fix-pass `## Results` record covers the edit: `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` after the change, plus a notices-only smoke that printed `Build path changed: third-party-notices.md. Full build.` This review did not re-run those gates. The goal restatement now names the packed file requirement 5 asked for. The earlier misread stays in `## Learnings`. No new issues.

## Prior findings

### M1 — Severity: bug — Status: fixed
- File: .timewarp/dev.jsonc:12
- Description: Round 1 found `buildPaths` listed only `readme.md` and `assets/**`, so a pull request that changed only `third-party-notices.md` skipped the pack. That file is `Pack="true"` in `source/timewarp-ramani-pele/timewarp-ramani-pele.csproj` and `source/timewarp-ramani-blazor/timewarp-ramani-blazor.csproj`. The fix lists `third-party-notices.md`. `EntryRoot` keeps that string as an exact path, `IsUnder` matches it with equality, and `IsNonBuildPath` returns false before the `.md` skip (`pull-request-build-classifier.cs` in the 4.0.0-beta.15 package). A grep of `$(RepositoryRoot)` items in `*.csproj`, `*.props`, and `*.targets` still shows only `readme.md`, `assets/logo.png`, and `third-party-notices.md` outside the protected roots. The classifier message in `### How to validate` matches `Build path changed: {path}. Full build.`
- Status: fixed

## Issues

None.
