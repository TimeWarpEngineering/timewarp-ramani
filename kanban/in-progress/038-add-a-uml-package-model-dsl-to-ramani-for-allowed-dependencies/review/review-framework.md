# Review framework

## Budget (by-diff)

- Lines changed: 2370
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope (round 1)

**Date:** 2026-11-29
**Host task:** kanban/in-progress/038-add-a-uml-package-model-dsl-to-ramani-for-allowed-dependencies/
**Diff scope:** branch `task/038-add-a-uml-package-model-dsl-to-ramani-for-allowed` vs `master` (commits 51d8f01, 5fb43a6, plus kanban moves)
**Plan / brief:** `task.md` Goal (implementer restatement), Requirements, Notes
**Effort:** 3, roster axis general only
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Session IDs:** review oracle session id not exposed to the oracle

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
