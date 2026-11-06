# Review framework — task 005

**Date:** 2026-11-06
**Host task:** kanban/in-progress/005-split-ramani-generator-files-of-500-lines/
**Diff scope:** commit b8e3012 (`refactor(generators): split Ramani generator files over 500 lines`) against its parent. Branch `task/005-split-ramani-generator-files-of-500-lines` is 3 commits ahead of merge-base 452adfb. The other two commits only move and land the kanban task. Product paths are clean aside from this review.
**Plan / brief:** Split the five Ramani generator files over the 500-line cap into partial-class files grouped by concern, each under 500 lines, with no behaviour change.
**Effort:** 3 (by-diff budget, 16684 lines changed). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** grok 01a1b15e-6d62-7422-a53b-510ea93f46d6 (2026-11-06)

## Budget (by-diff)

- Lines changed: 16684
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

The implementer restatement matches the original task (the five named files, partial-class splits by concern, moves only, byte-identical generator output, Purpose and Design moved, line-cap baseline entries removed, build, same test count with 0 failed, and `ganda repo audit`). No misread.
