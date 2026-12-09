# Review framework

## Budget (by-diff)

- Lines changed: 1669
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Framework — task 043

**Date:** 2026-12-09
**Host task:** kanban/in-progress/043-navigability-is-derived-and-configure-lambdas-on-attributes-and-association-ends/
**Diff scope:** branch `task/043-navigability-is-derived-and-configure-lambdas-on` vs `master` (commit 7145444 plus kanban commits)
**Plan / brief:** task.md `## Goal (implementer restatement)`: G1 non-navigable association ends, G2 `isDerived` attributes, G3 configure lambdas on attributes and association ends (architecture task 580)
**Effort:** 3 (by-diff budget), roster axis general only
**Reviewer roster:** general
**Session IDs:** review oracle, claude-opus-5-5, ganda task work review node (2026-12-09)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
