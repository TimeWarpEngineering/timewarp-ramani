# Round 1 — merged findings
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
- File: .timewarp/dev.jsonc:11
- Description: `pullRequestBuild.buildPaths` is `["readme.md", "assets/**"]`. The shared classifier treats a root `*.md` outside `source`, `tests`, `tools`, and `msbuild` as non-build unless `buildPaths` lists it. `third-party-notices.md` is packed into TimeWarp.Ramani.Pele and TimeWarp.Ramani.Blazor (`source/timewarp-ramani-pele/timewarp-ramani-pele.csproj:32`, `source/timewarp-ramani-blazor/timewarp-ramani-blazor.csproj:35`). A pull request that changes only that file skips build and test. Upload then ignores missing nupkgs on every `pull_request`, so CI stays green without a package that contains the new notices. `## Results` says no other build input lives outside the protected roots.
- Suggestion: Add `third-party-notices.md` to `pullRequestBuild.buildPaths` beside `readme.md`, and correct the Results inventory. The push filter omission is the same pre-existing follow-up already noted for `readme.md` and `assets/**`.
- Source: general
- Disposition notes: Fixed in the round 1 fix pass (implementer-claude, 2026-11-17). `.timewarp/dev.jsonc` `pullRequestBuild.buildPaths` now lists `third-party-notices.md`; the Results inventory now names it and records a grep of every `$(RepositoryRoot)` item. Smoke: a synthetic pull request that changes only `third-party-notices.md` prints `Build path changed: third-party-notices.md. Full build.`

## Duplicates / conflicts

- One reviewer. Nothing to collapse.
