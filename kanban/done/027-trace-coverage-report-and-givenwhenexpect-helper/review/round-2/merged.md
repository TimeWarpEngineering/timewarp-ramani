# Round 2 — merged findings
**Date:** 2026-11-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani/trace-coverage.explain.cs:168
- Description: A `.When` on an inner state with no `Else` was credited when the guard was false and the container transition ran.
- Suggestion: Keep searching outer levels when every candidate at the level is a `When` guard.
- Source: general
- Disposition notes: Fixed in `b383ba7`. `ConsumesSignal` stops the search only for an unguarded row, an `Else`, or a source that refuses or defers the signal. Otherwise the outer levels stay in the search and the contested rows are unproven. Pinned by `GuardedSubstateRow_Should_NotHideItsContainersRow`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani/trace-coverage.credit.cs:48
- Description: Orthogonal refusal credit sorted active states by depth, so a later deeper refusal could be marked exercised instead of the configuration-order refusal.
- Suggestion: Walk active leaves in configuration order and credit the first explicit refusal that walk finds.
- Source: general
- Disposition notes: Fixed in `b383ba7`. Credit follows active leaves in configuration order, then innermost `RefuseOthers` on that walk, then machine-wide. Pinned by `OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder`.

## Duplicates / conflicts

- One reviewer (general). Round 1 IDs carried forward. No new findings.
