# Round 1 — merged findings
**Date:** 2026-11-28
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: kanban/in-progress/037-…/task.md (Checklist, Results "Gates")
- Description: The checklist ticks "test clean", but the Results record that `./bin/dev test` was not run locally. The diff touches nothing under `tests/`, and no test project references the demo or the dev CLI.
- Suggestion: Rely on CI's `./bin/dev test` before merge.
- Source: general
- Disposition notes: wontfix (review orchestrator, 2026-11-28). The host merge gate waits for CI, which runs `./bin/dev test` and refuses red. A fix pass only to run the tests locally buys nothing.

## Evidence

The prompt listed no screenshots and there is no `evidence/` folder, so no screenshots were viewed. Runtime behavior (HTTPS on 0.0.0.0, the page title `TaskPhaseMachine`, the `crypto.subtle` failure over HTTP) rests on the implementer's recorded `curl -k` and headless Chromium results in `## Results`.

## Duplicates / conflicts

- None (single reviewer).

## Commands run

- `rg -n --hidden 'DevServer|5295|Components\.Gateway|launchSettings'` outside kanban looked for stale references. It found none beyond the intended lines. No build, test, audit, or hook was run.
