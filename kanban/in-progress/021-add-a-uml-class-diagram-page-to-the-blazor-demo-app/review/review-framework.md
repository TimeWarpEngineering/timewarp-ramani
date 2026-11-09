# Review framework

## Budget (by-diff)

- Lines changed: 656
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-09
**Host task:** kanban/in-progress/021-add-a-uml-class-diagram-page-to-the-blazor-demo-app/
**Diff scope:** branch `task/021-add-a-uml-class-diagram-page-to-the-blazor-demo-ap` vs merge-base with `master` (product commit 519f353; kanban commits excluded)
**Plan / brief:** task.md `## Goal (implementer restatement)`: `ClassDiagram` component, `/classes` demo page with three models, `DemoShell` chrome, Pele bump deferred with reason under Notes
**Effort:** 2 (by-diff budget), roster axis general only
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle under ganda task work (headless print mode)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2 scope

**Date:** 2026-11-09
**Diff scope:** fix delta since round-1 base `464df33`: commit `b0ff790` (refactor: share the demo diagram stage)
**Brief:** round-1 `merged.md` (M1–M3) and the updated `## Goal (implementer restatement)`
**Effort:** 2, roster axis general only
**Reviewer roster:** general (review oracle, Claude Opus 5.5, model claude-opus-5-5)
