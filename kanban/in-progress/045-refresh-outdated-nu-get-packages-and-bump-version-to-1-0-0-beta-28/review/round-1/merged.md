# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: kanban/in-progress/045-refresh-outdated-nu-get-packages-and-bump-version-to-1-0-0-beta-28/task.md:67
- Description: `Directory.Packages.props` moves `TimeWarp.Builder` (`2.1.0-beta.1` → `2.1.0-beta.2`), `TimeWarp.Pele` (`1.0.0-beta.5` → `1.0.0-beta.6`), and `TimeWarp.Taratibu` (`1.0.0-beta.19` → `1.0.0-beta.20`). The checklist requires the tests to pass. `### How to validate` records only `tests/timewarp-ramani-pele-tests` (36), `tests/timewarp-ramani-taratibu-tests` (32), and `tests/timewarp-ramani-classes-tests` (204), and says CI will run `./bin/dev test`. `## Results` says the Pele snapshot tests pass unchanged. Use-case SVG snapshots live in `tests/timewarp-ramani-usecases-tests/pele/use-case-diagram-snapshots.cs` (`PeleRenderer.RenderUseCase`). Sequence SVG snapshots live in `tests/timewarp-ramani-interactions-tests/pele/sequence-diagram-snapshots.cs` (`PeleRenderer.RenderSequence`). Neither project was run. `TimeWarp.Builder` is also a direct dependency of `TimeWarp.Ramani`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Interactions`, and `TimeWarp.Ramani.Packages`. `tests/timewarp-ramani-tests`, `tests/timewarp-ramani-usecases-tests`, `tests/timewarp-ramani-interactions-tests`, and `tests/timewarp-ramani-packages-tests` were not run. `classes-tests` covers the class model, not those four. A read of `obj/project.assets.json` for the pele, classes, usecases, and interactions test projects shows the new pins are already restored (`TimeWarp.Builder/2.1.0-beta.2`, `TimeWarp.Pele/1.0.0-beta.6`, `TimeWarp.Taratibu/1.0.0-beta.20`). That read checks restore only. It is not a test run, and it does not supply the missing counts.
- Suggestion: Run the four omitted suites and record pass/fail counts under `## Results`. Correct the sentence that says the Pele snapshot tests already passed, so it names only the suites that were executed.
- Source: general
- Disposition notes: fixed in implement-fix-2 (2026-12-09). Ran timewarp-ramani-tests (575), usecases-tests (45), interactions-tests (35), packages-tests (39), all passed, no snapshot changes; counts recorded under `## Results` and the summary sentence corrected.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed in the review prompt. None were viewed.
