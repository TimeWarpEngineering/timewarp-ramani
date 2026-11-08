# Round 3 — merged findings
**Date:** 2026-11-09
**Sources:** general

## Counts

The counts cover every finding on this task (rounds 1 to 3).

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 3 | 0 |

## Resolved prior (re-verified on `7633911`)

| ID | Severity | Status | Verification |
|----|----------|--------|--------------|
| M1 | bug | fixed | Fixed in round 2. The posting alt else still writes `activate ledger`. Mermaid parses `posting.mmd`. |
| M2 | bug | fixed | Fixed in round 2. Unchanged by this delta. |
| M3 | bug | fixed | Fixed in round 2. Unchanged by this delta. |
| M4 | suggestion | fixed | Fixed in round 2. Unchanged by this delta. |
| M5 | nit | fixed | Fixed in round 2. Unchanged by this delta. |
| M6 | nit | fixed | Fixed in round 2. Unchanged by this delta. |
| M7 | nit | fixed | Fixed in round 2. Unchanged by this delta. |
| M8 | bug | fixed | `Callback_Should_StackASecondActivation` and the `coverage.mmd` callback each write two `activate b` and two `deactivate b`. The `self` and `altstack` probes stack too. Mermaid 11 parses them. |
| M9 | suggestion | fixed | `SequentialOperands_Should_KeepABarAcrossTheBoundary` covers seq, strict, and par. `AlternativeOperands_Should_RestoreTheEntryCounts` covers alt and critical. The Design region records the rule. |

## Issues

None new. See `general.md` for one observation that is not a finding: the `altleak` model, a reply after an alt to
a call made in only one operand.

## Duplicates / conflicts

- None.
