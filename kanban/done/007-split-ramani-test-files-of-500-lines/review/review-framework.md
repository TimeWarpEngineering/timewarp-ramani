# Review framework — task 007

**Date:** 2026-11-06
**Host task:** kanban/in-progress/007-split-ramani-test-files-of-500-lines/
**Diff scope:** commit de30872 (`test(generator): split submachine diagnostics tests into partial files`) against its parent. Branch `task/007-split-ramani-test-files-of-500-lines` is 3 commits ahead of `master`. The other two commits only move and land the kanban task. Product paths are clean aside from this review.
**Plan / brief:** Split `tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics.cs` (501 lines) into cohesive partial files by test concern, each under 500 lines, with no behaviour change. Remove that file's entry from `.timewarp/line-cap-baseline.json`.
**Effort:** 2 (by-diff budget, 768 lines changed). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** grok 01a1b179-28f5-72e1-9bea-550e415efbe9 (2026-11-06)

## Budget (by-diff)

- Lines changed: 768
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Goal check

The implementer restatement matches the original task: the one named 501-line test file, a partial-class split by test concern, pure moves (no renamed tests, no assertion or fixture text changes), `#region Purpose` on each file, the shared Design kept with the Child/Parent fixtures, every file under 500 lines, the line-cap baseline entry removed, and build, the same test count with 0 failed, and `ganda repo audit`. No misread.
