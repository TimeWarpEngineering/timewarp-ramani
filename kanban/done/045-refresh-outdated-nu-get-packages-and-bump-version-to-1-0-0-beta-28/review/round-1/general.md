# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/045-refresh-outdated-nu-get-packages-and-bump-version` vs merge-base `7069c22` (`master`), plus `## Goal (implementer restatement)`, `## Results`, and `### How to validate`.

## Summary

The product diff pins `TimeWarp.Builder` at `2.1.0-beta.2`, `TimeWarp.Pele` at `1.0.0-beta.6`, and `TimeWarp.Taratibu` at `1.0.0-beta.20` in `Directory.Packages.props`, and sets `<Version>` to `1.0.0-beta.28` in `source/Directory.Build.props`. The prerelease suffix is `-beta.28`. The shipped libraries reference those three packages with no `PrivateAssets=all`, so the version bump belongs with the pins. The Taratibu props comment no longer calls beta.18 the newest published version. No release is cut. No test or assertion was edited.

`## Results` records a successful `./bin/dev build`, a clean `ganda nuget outdated`, and three executed suites (pele 36, taratibu 32, classes 204). That record does not cover the other suites that consume the bumped packages. The restatement's "covering tests" line is narrower than the original checklist. That misread is under `## Learnings`. Gates were not re-run.

## Issues

### Issue 1 — Severity: bug
- File: kanban/in-progress/045-refresh-outdated-nu-get-packages-and-bump-version-to-1-0-0-beta-28/task.md:67
- Description: `Directory.Packages.props` moves `TimeWarp.Builder` (`2.1.0-beta.1` → `2.1.0-beta.2`), `TimeWarp.Pele` (`1.0.0-beta.5` → `1.0.0-beta.6`), and `TimeWarp.Taratibu` (`1.0.0-beta.19` → `1.0.0-beta.20`). The checklist requires the tests to pass. `### How to validate` records only `tests/timewarp-ramani-pele-tests` (36), `tests/timewarp-ramani-taratibu-tests` (32), and `tests/timewarp-ramani-classes-tests` (204), and says CI will run `./bin/dev test`. `## Results` says the Pele snapshot tests pass unchanged. Use-case SVG snapshots live in `tests/timewarp-ramani-usecases-tests/pele/use-case-diagram-snapshots.cs` (`PeleRenderer.RenderUseCase`). Sequence SVG snapshots live in `tests/timewarp-ramani-interactions-tests/pele/sequence-diagram-snapshots.cs` (`PeleRenderer.RenderSequence`). Neither project was run. `TimeWarp.Builder` is also a direct dependency of `TimeWarp.Ramani`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Interactions`, and `TimeWarp.Ramani.Packages`. `tests/timewarp-ramani-tests`, `tests/timewarp-ramani-usecases-tests`, `tests/timewarp-ramani-interactions-tests`, and `tests/timewarp-ramani-packages-tests` were not run. `classes-tests` covers the class model, not those four. A read of `obj/project.assets.json` for the pele, classes, usecases, and interactions test projects shows the new pins are already restored (`TimeWarp.Builder/2.1.0-beta.2`, `TimeWarp.Pele/1.0.0-beta.6`, `TimeWarp.Taratibu/1.0.0-beta.20`). That read checks restore only. It is not a test run, and it does not supply the missing counts.
- Suggestion: Run the four omitted suites and record pass/fail counts under `## Results`. Correct the sentence that says the Pele snapshot tests already passed, so it names only the suites that were executed.
- Status: open
