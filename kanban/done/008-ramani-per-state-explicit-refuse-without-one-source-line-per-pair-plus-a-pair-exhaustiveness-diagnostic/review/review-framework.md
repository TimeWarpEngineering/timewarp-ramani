# Review framework — task 008

**Date:** 2026-11-07
**Host task:** kanban/in-progress/008-ramani-per-state-explicit-refuse-without-one-source-line-per-pair-plus-a-pair-exhaustiveness-diagnostic/
**Diff scope:** branch `task/008-ramani-per-state-explicit-refuse-without-one-sourc` vs merge-base `b1e66ff` (master). Product diff is 69 files, +2626/−55, excluding kanban. Host budget counted 2960 lines changed.
**Plan / brief:** Per-state `.Refuse<T>(reason)` and `.RefuseOthers(reason)`, distinct `Ignored` and `Refused` step outcomes with events, and opt-in `.Exhaustive()` pair proof (SM027–SM030). Task body plus `## Goal (implementer restatement)`.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** grok `01a1b206-2a32-7652-a229-df604f61e075` (2026-11-07)

## Budget (by-diff)

- Lines changed: 625
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-11-07
**Diff scope:** `1f38e047` (round-1 base) .. `aff2492`. Product delta 17 files, +428/−33. The fix for M1, M2, and M3. Not the whole task diff.
**Effort:** 2 (general only), as in the budget block above
**Reviewer roster:** general
**Session IDs:** grok `01a1b21c-44ea-7443-997a-642d170eacb6` (2026-11-07)
