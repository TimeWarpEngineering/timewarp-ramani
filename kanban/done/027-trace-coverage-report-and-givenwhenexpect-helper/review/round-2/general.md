# Round 2 — general
**Date:** 2026-11-16
**Scope reviewed:** delta `6fd0717..HEAD` (fix `b383ba7`). Product files: `source/timewarp-ramani/trace-coverage.explain.cs`, `source/timewarp-ramani/trace-coverage.credit.cs`, `documentation/trace-coverage.md`, `tests/timewarp-ramani-tests/coverage/trace-coverage.cs`, `tests/timewarp-ramani-tests/coverage/trace-coverage-machines.cs`. Example-machine pin file is not in the delta.

## Summary

Round 1 left M1 (a guarded substate row hides its container) and M2 (orthogonal refusal credit follows depth, not configuration order). The fix stops the transition search at a matching level only when that level must consume the signal, and it credits a refusal by walking active leaves in configuration order. Both match the generated dispatch. The new tests pin the two reported shapes. The recorded gates cover this delta (build 0 warnings, 777 tests, audit). Those gates were not re-run. The goal restatement still matches the original task. No new defect on the fix.

## Prior findings

### M1 — fixed
`Search` returns only when the matching level `ConsumesSignal`: an unguarded row or an `Else`, or a candidate's source refuses or defers the signal. A level of `.When` rows only keeps its explanations and the outer levels are searched, so `Credit` marks the contested rows unproven. That matches single-chain dispatch (`machine-emitter.dispatch.cs`): `Fire` false with no refusal and no deferral tries the container. `GuardedSubstateRow_Should_NotHideItsContainersRow` runs `GuardFallMachine` with the inner guard false, requires the runtime to land in `Away`, and requires both the inner row and the container row to be unproven rather than the container merely unexercised.

### M2 — fixed
`CreditRefusal` walks `step.Configuration.ActiveStates` in list order, keeps the leaves, climbs each leaf to the root, and takes the first explicit refusal; otherwise the first leaf chain's innermost `RefuseOthers`; otherwise machine-wide. That is the one-leaf case of single-chain dispatch and the orthogonal order in `machine-emitter.orthogonal-dispatch.cs` (first explicit refusal while planning, then `DefaultRefusalOf` per leaf, then machine-wide). Active-state names are outermost-first and depth-first, so the leaf filter preserves `ActiveLeaves` order. `OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder` asserts the runtime reason is region a's and that region b's deeper refusal stays unexercised.

## Issues

<!-- none -->
