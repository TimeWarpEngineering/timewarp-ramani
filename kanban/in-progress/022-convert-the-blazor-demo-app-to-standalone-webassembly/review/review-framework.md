# Review framework

## Budget (by-diff)

- Lines changed: 94
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope (round 1)

**Date:** 2026-11-09
**Host task:** kanban/in-progress/022-convert-the-blazor-demo-app-to-standalone-webassembly/
**Diff scope:** branch `task/022-convert-the-blazor-demo-app-to-standalone-webassem` vs `master` merge base (commit `e4e41b6`), product paths only
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Steps`
**Effort:** 2 (by-diff budget); roster axes: general
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), headless ganda task work

## Ground rules

- Reviewers are read-only on product code. They write only under `review/round-N/`.
- Severity is bug, suggestion, or nit. Status starts as open.
- Do not invent issues to fill space. Zero issues is a valid outcome.
- Review the diff and the surrounding call sites. Re-check any falsifiable claim against the repo.
- Prior rounds do not change. New work goes in `round-(N+1)/`.

## Scope (round 2)

**Date:** 2026-11-09
**Diff scope:** fix delta `eab07f0..6832834` (round-1 `base.sha` to branch head), product paths only: `readme.md` (one line)
**Plan / brief:** re-check round-1 M1 and scan the fix delta for new defects
**Effort:** 1 (by-diff budget: 94 lines changed); roster axes: general
**Reviewer roster:** general
**Session IDs:** review-2 oracle (claude, claude-opus-5-5), headless ganda task work
