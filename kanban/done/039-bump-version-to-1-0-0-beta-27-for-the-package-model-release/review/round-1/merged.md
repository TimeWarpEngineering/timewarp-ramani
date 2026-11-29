# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: kanban/in-progress/039-bump-version-to-1-0-0-beta-27-for-the-package-model-release/task.md (Results → Gates)
- Description: Results says no test reads the Amuru pins, but `tests/Directory.Build.props:20`
  references `TimeWarp.Amuru`, so the `3.0.0-beta.11` → `3.0.0-beta.12` bump reaches the test
  build. The task's `./bin/dev test` requirement is left to CI.
- Suggestion: Correct the sentence and name CI's test run as the gate.
- Source: general
- Disposition notes: wontfix (review orchestrator, 2026-11-29). The plain walk waits for CI
  and `ganda pr merge` refuses a red or pending run, so CI's full test run gates the merge.
  The bump is between two betas of a dev-only dependency, and the build (including
  `tools/dev-cli`) passed on `3.0.0-beta.12`. A fix pass only to reword one Results sentence
  would add a commit after the attested tip and would not make the change safer. This round
  records the correction instead.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots were listed under `evidence/` for this task, so none were viewed.
