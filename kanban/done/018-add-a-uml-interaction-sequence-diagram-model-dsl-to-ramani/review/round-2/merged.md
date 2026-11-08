# Round 2 — merged findings
**Date:** 2026-11-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 0 | 3 | 0 |

## Resolved prior (round 1, re-verified on `942fba3`)

| ID | Severity | Status | Verification |
|----|----------|--------|--------------|
| M1 | bug | fixed | `altbars` probe and `ActivationBalance`. Mermaid 11 parses `posting.mmd`. |
| M2 | bug | fixed | `coverage.mmd` writes `Note over user,child` for neg and ref. |
| M3 | bug | fixed | `break.traces.cs` passes (`halted, after`). |
| M4 | suggestion | fixed | `altnest` probe builds. `optdel` and `pardel` still raise IN003. |
| M5 | nit | fixed | `participant [found] as found`. Mermaid parses it. |
| M6 | nit | fixed | The else operand is a bare `else`. |
| M7 | nit | fixed | `Cover` is internal. `InternalsVisibleTo` names the test project. |

## Issues

Full description, probe evidence, and suggestion for each item are in `general.md` (Issue 1 = M8, Issue 2 = M9).

### M8 — Severity: bug — Status: open
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:53
- Description: `Bars` keeps a set, so a second execution on an already active lifeline (a callback or a
  recursion) is dropped. The inner reply then closes the only bar, and the outer reply writes nothing. This is a
  regression from the M1 fix: before it, the emitter wrote stacked activations, and Mermaid 11 parses them.
- Suggestion: Count activations per lifeline. `Open` always activates, and `Close` deactivates only when the count
  is above zero. Compare counts in `Restore`. Add a nested-callback fixture case.
- Source: general
- Disposition notes:

### M9 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-interactions/sequence-diagram.cs:339 (also :316)
- Description: The fragment-entry activations are restored between the operands of every operator, including
  seq and strict, whose operands run in sequence. An execution that spans two seq operands is cut short.
- Suggestion: Restore only for alternative operands (alt, critical/option). Decide par explicitly, and record the
  rule in the Design region.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. One reviewer. M8 and M9 both come from the `Bars` tracker added for M1, but the fixes are independent.
