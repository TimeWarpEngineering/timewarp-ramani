# Review framework

## Budget (by-diff)

- Lines changed: 645
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

# Review framework — task 015

**Date:** 2026-11-08
**Host task:** kanban/in-progress/015-add-ramani-blazor-demo-app-runnable-via-dev-run/
**Diff scope:** branch `task/015-add-ramani-blazor-demo-app-runnable-via-dev-run` vs `master`, commits 43d15d3..67dae7c (product commit e35745e; 645 lines added)
**Plan / brief:** task.md checklist and `## Goal (implementer restatement)`: Blazor Server demo in `samples/ramani-blazor-demo` that draws the linked example machines with `StateMachineDiagram`, plus `dev run`
**Effort:** 2 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), headless ganda task work

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
