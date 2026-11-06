# Review framework — task 006

**Date:** 2026-11-06
**Host task:** kanban/in-progress/006-split-ramani-runtime-and-ramanipele-files-of-500-lines/
**Diff scope:** commit 8a6c165 (`refactor(ramani): split builder and Pele statement writer files over 500 lines`) against its parent. Branch `task/006-split-ramani-runtime-and-ramanipele-files-of-500-l` is 3 commits ahead of merge-base 760f8fa. The other two commits only move and land the kanban task. Product paths are clean aside from this review.
**Plan / brief:** Split `state-machine-builder.cs`, `state-builder.cs`, and `statement-writer.cs` into partial-class files grouped by concern, each under 500 lines, with no behaviour change.
**Effort:** 3 (by-diff budget, 2923 lines changed). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** grok 01a1b17a-efd9-79c3-8b6c-aff97d017a58 (2026-11-06)

## Budget (by-diff)

- Lines changed: 2923
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Goal check

The implementer restatement matches the original task: the three named files, partial-class splits by concern, verbatim moves, Purpose on every new file, Design text moved with the members it describes, the three line-cap baseline entries removed, build, the same test count with 0 failed, and `ganda repo audit`. No misread.
