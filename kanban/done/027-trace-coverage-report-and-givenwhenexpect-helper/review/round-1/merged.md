# Round 1 — merged findings
**Date:** 2026-11-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-ramani/trace-coverage.explain.cs:153
- Description: `Search` stops at the first active level that can reach the configuration after the step, without evaluating guards. A `.When` on an inner state with no `Else` can be credited as exercised when the guard was false and the container transition is the one that ran, so the report hides that gap. Same-level guarded rows stay unproven; this is only the cross-level short-circuit. An unguarded match, or an `Else` that reaches the observed configuration, may still suppress outer levels.
- Suggestion: Keep searching outer levels when every match at this level is a `When` guard. Add a hierarchical fixture where the inner guard is false, both rows target the same configuration, and the container transition is the one that must not be reported as simply unexercised while the inner row is proven.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/timewarp-ramani/trace-coverage.credit.cs:47
- Description: Orthogonal refusal credit uses a depth sort over a `HashSet` of active names. The runtime answers with the first explicit refusal in configuration order (then innermost `RefuseOthers` per leaf in that order, then machine-wide). A later, deeper refusal can be marked exercised instead of the one that answered. Single-chain machines are unaffected. Example pins do not declare orthogonal refusals.
- Suggestion: Walk `ActiveStates` in list order, climb each leaf, and credit the first explicit refusal that walk finds; otherwise the first leaf's innermost `RefuseOthers`; otherwise machine-wide. Pin it with two regions that explicitly refuse the same signal.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer (general). No overlaps.
