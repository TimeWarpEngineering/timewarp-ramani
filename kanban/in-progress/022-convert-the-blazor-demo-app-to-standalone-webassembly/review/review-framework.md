# Review framework

## Budget (by-diff)

- Lines changed: 310
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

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
