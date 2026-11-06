# Disposition — task 008

**Date:** 2026-11-07
**Outcome:** clean
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1, M2, and M3 (orthogonal `WouldDefer` call shape, hierarchical `WouldDefer` skipping an explicit refusal, and a submachine refusal reported as not handled). The fix commit `aff2492` addresses all three. Round 2 reviewed that delta only, re-ran the five `RefusalComposition` tests and `RefusalsInAndAroundASubmachine`, and found no new issue. Every raised finding is fixed.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|

## Escalations

- None.
