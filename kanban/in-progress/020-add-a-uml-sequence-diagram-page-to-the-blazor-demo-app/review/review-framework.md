# Review framework

## Budget (by-diff)

- Lines changed: 1517
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-28
**Host task:** kanban/in-progress/020-add-a-uml-sequence-diagram-page-to-the-blazor-demo-app/
**Diff scope:** branch `task/020-add-a-uml-sequence-diagram-page-to-the-blazor-demo` vs `master` (merge base; master is ahead only by kanban land commits)
**Plan / brief:** task.md `## Goal (implementer restatement)` and the original Description/Steps
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), session id not exposed to the oracle

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
