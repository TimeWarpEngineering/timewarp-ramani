# Review framework

## Budget (by-diff)

- Lines changed: 173
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-07
**Host task:** kanban/in-progress/013-return-the-machinestep-from-sendasync/
**Diff scope:** branch `task/013-return-the-machinestep-from-sendasync` vs merge-base `26cc0ac` (master); product commit `891ab4f`
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: `Send` returns `MachineStep?`, `SendAsync` returns `Task<MachineStep>`, `MachineMailbox.PostAndWaitAsync` returns the step, behavior-thread sends documented.
**Effort:** 3, general axis only
**Reviewer roster:** general (review oracle, claude-opus-5-5, ran inline)
**Session IDs:** review oracle under `ganda task work` (Claude Code headless print mode)

## Round 2 scope

**Date:** 2026-11-08
**Diff scope:** fix delta `8af2f4a..7225553` (round-1 findings M1 to M3)
**Effort:** 1, general axis only (budget above: 173 lines changed)
**Reviewer roster:** general (review oracle, claude-opus-5-5, ran inline)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
