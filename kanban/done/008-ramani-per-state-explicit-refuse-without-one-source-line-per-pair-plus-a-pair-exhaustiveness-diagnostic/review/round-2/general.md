# Round 2 — general
**Date:** 2026-11-07
**Scope reviewed:** Fix delta `1f38e047` (round-1 `base.sha`) .. `aff2492`. Product files only: emitters for deferral, orthogonal `WouldDefer`, dispatch, submachine protocol and submachine states; `HasRefuseStep`; refusal and submachine docs; `refusal-composition` tests and the two generator snapshots those emitters changed. Not the whole task diff.

## Summary

The fix commit does the three round-1 repairs. Orthogonal `WouldDefer` passes `Plan`'s refusal `out` when a state has an explicit `.Refuse<T>()`. Hierarchical `WouldDefer` asks `ExplicitRefusalOf` before `Defers`, in the same order as `Dispatch`. A submachine refusal returns `SubmachineResult.Refused` with the reason, and the containing machine reports `Refused` without running the submachine state's own rows. `RefusalComposition` (5) and `RefusalsInAndAroundASubmachine` passed. No new defect on this delta.

## Issues

<!-- Prior M1–M3 re-verified fixed. No new issues. -->
