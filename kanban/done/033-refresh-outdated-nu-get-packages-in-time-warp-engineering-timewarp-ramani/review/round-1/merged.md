# Round 1 — merged findings
**Date:** 2026-11-19
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: kanban/in-progress/033-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-ramani/task.md:48
- Description: `Directory.Packages.props` moves `TimeWarp.Jaribu` and `TimeWarp.Jaribu.TestingPlatform` from `1.0.0-beta.16` to `1.0.0-beta.18` (lines 23 and 25). The restatement acceptance says the test runfiles that use the bumped packages still pass. `./bin/dev build` compiles the solution, including the five test projects, and does not execute those suites. `## Results` records the build, the dev-CLI build, self-install, and audit. The test bullet defers the suites to CI and records no pass or fail. `### How to validate` has no test command. The recorded results do not cover this half of the bump.
- Suggestion: Run the existing suites with the repo test command and record the pass/fail counts under `## Results`.
- Source: general
- Disposition notes: fixed in the round-1 fix pass. The five test projects ran one at a time on Jaribu 1.0.0-beta.18, all pass (126, 33, 30, 32, 556). Counts and commands are under `## Results` in task.md.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.
