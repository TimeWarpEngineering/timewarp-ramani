# Round 2 — merged findings
**Date:** 2026-11-07
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal-pump.cs:359
- Description: Orthogonal `Plan` takes `out string? refusal` when any state has an explicit `.Refuse<T>()`. Round 1: `WouldDefer` called `Plan` without that argument, so an orthogonal machine that both defers and refuses did not compile.
- Suggestion: Pass `out _` from `WouldDefer` when `HasExplicitRefusals` is true, and test that machine with a full deferred queue.
- Source: general
- Disposition notes: Re-verified on the fix delta. `WouldDefer` uses the same `HasExplicitRefusals` condition as `Plan` (`machine-emitter.orthogonal-dispatch.cs:59` and `:142`). A holder still means deferral: an explicit refusal sets `refusal` and does not set `holder`, and `Dispatch` defers only when `holder` is set. `RefusalOrthoDeferMachine` compiles; `Orthogonal_refusal_beside_a_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull` passed.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-generators/emitters/machine-emitter.deferral.cs:218
- Description: Round 1: hierarchical `WouldDefer` tried transitions, then `Defers`, and never `ExplicitRefusalOf`, so a full deferred queue threw for a signal `Dispatch` would refuse.
- Suggestion: If `ExplicitRefusalOf(source, signal)` is non-null, return false before `Defers`. Test the inner/outer pair and the derived/base pair at `MachineLimits.DeferredQueueCapacity`.
- Source: general
- Disposition notes: Re-verified. The check sits inside the level walk, after signal rows and before `Defers`, matching `Dispatch` (`machine-emitter.dispatch.cs:117-141`). `RefuseOthers` stays after the chain in both walks. `Substate_refusal_under_a_container_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull` and `Refused_subtype_of_a_deferred_type_Should_BeRefusedWhenTheDeferredQueueIsFull` passed.

### M3 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:137
- Description: Round 1: `DispatchAsSubmachine` treated only `Taken` as handled, so a refusal became `NotHandled`, the reason was dropped, and the containing state's rows ran.
- Suggestion: Carry the refusal and its reason out of `DispatchAsSubmachine`. The containing machine reports `Refused` and does not fire its own transition. Raise `SignalRefused` once.
- Source: general
- Disposition notes: Re-verified. `HasRefuseStep` (`HasRefusals` or a submachine state) implies `Dispatch` returns `MachineStepOutcome`, because a submachine state counts as a completion and therefore the run-to-completion pump. `DispatchAsSubmachine` returns `SubmachineResult.Refused` and stores `StepRefusal` in `SubmachineRefusal`. `Take*Submachine` reads that reason (`?? string.Empty`, so a null reason cannot fall through to `Taken`). Containing `Dispatch` returns `Refuse(signal, reason)` (`machine-emitter.dispatch.cs:75`). The submachine raises the event only when `!IsSubmachine` (`machine-emitter.refusals.cs:128-130`). `Submachine_refusal_Should_ShadowTheSubmachineStatesTransitionAndBeReportedOnce`, `Submachine_refusal_Should_BeRefusedNotIgnoredWhenTheContainingStateHasNoRow`, and `RefusalsInAndAroundASubmachine_Should_GenerateAndCompile` passed. A machine that both defers and hosts a submachine is SM025 and is not emitted, so `WouldDefer` does not have to see the submachine for this fix.

## Duplicates / conflicts

- No new findings. M1, M2, and M3 are the round-1 ids, re-checked against the post-fix diff. No overlap left open.
