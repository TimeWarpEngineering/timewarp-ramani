# Round 1 — general
**Date:** 2026-11-07
**Scope reviewed:** branch `task/008-ramani-per-state-explicit-refuse-without-one-sourc` vs merge-base `b1e66ff`. Runtime builder, generator dispatch (hierarchical, orthogonal, deferral pre-check, submachine protocol), diagnostics SM027–SM030, journal wire, Mermaid/Pele, sample `samples/ramani-aot-host`, and the task 008 tests.

## Summary

The change adds distinct Ignored and Refused outcomes, `.Refuse<T>` / `.RefuseOthers`, `SignalIgnored` / `SignalRefused`, and an opt-in exhaustiveness proof. Hierarchical bubble-up, the journal wire name `"Discarded"`, Mermaid `T / refuse` lines, and the SM027–SM030 tests match the task. Three defects sit on paths the suite does not generate: an orthogonal machine that both defers and explicitly refuses does not compile, the full-queue deferral pre-check ignores an explicit refusal, and a refusal inside a submachine is reported to the caller as Ignored or Taken.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal-pump.cs:357
- Description: `Plan` takes an extra `out string? refusal` whenever any state has an explicit `.Refuse<T>()` (`machine-emitter.orthogonal-dispatch.cs:59` and `:142`). Orthogonal `Dispatch` passes that argument (`:76-78`). `WouldDefer` still calls `Plan` with only `out State? holder`. An orthogonal machine that both defers and uses `.Refuse<T>()` therefore fails in the user's compilation (CS7036). `.RefuseOthers()` alone does not add the parameter. `RefusalOrthoMachine` refuses and does not defer, so the suite never generates this pair.
- Suggestion: Pass `out string? _` from `WouldDefer` when `HasExplicitRefusals` is true, using the same `refusalOut` suffix as `Dispatch`. Add a generator test that compiles an orthogonal machine with both `.Defer<T>()` and `.Refuse<T>()`.
- Status: open

### Issue 2 — Severity: bug
- File: source/timewarp-ramani-generators/emitters/machine-emitter.deferral.cs:218
- Description: `WouldDefer` is documented as the same walk as `Dispatch`, and `Step` calls it only when the deferred queue is already full (`machine-emitter.pump.cs` full-queue check) so a deferral that cannot be queued fails before any behavior. `Dispatch` tries transitions, then `ExplicitRefusalOf`, then `Defers`, and returns `Refused` immediately (`machine-emitter.dispatch.cs:115-141`). `WouldDefer` tries transitions, then `Defers`, and never calls `ExplicitRefusalOf`. A signal `Dispatch` would refuse is treated as deferred, and `Step` throws `DeferredQueueFull` instead of returning `Refused`. That happens when an explicit refusal matches and a deferral of a compatible type is still visible to `WouldDefer`: an inner `.Refuse<Ping>()` with an outer `.Defer<Ping>()` (SM023 is per state), or the same state `.Refuse<Derived>()` and `.Defer<Base>()` (SM023 compares exact types; `Defers` matches a subtype). `.RefuseOthers()` is not this case: it runs only after every deferral, so a true `WouldDefer` matches `Dispatch`. `RefusalNestMachine` never defers a type an active descendant explicitly refuses.
- Suggestion: In `WouldDefer`, if `ExplicitRefusalOf(source, signal)` is non-null, set `deferring = default` and return false before `Defers`. Cover the inner-refusal/outer-deferral pair and the derived-refusal/base-deferral pair with a queue at `MachineLimits.DeferredQueueCapacity`.
- Status: open

### Issue 3 — Severity: bug
- File: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:128
- Description: `DispatchAsSubmachine` keeps only `Dispatch(signal) == Taken` (`:128` and the pump branch above it). `Refused` is not taken, so `EndSubmachineStep` returns `NotHandled` (`:215`). `Refuse` sets `StepRefusal` and returns `Refused`, but the event is raised only when `!IsSubmachine` (`machine-emitter.refusals.cs:123-131`), and `DispatchAsSubmachine` never calls `NotifyStep`. The parent treats `NotHandled` as "try my rows" (`machine-emitter.submachine-states.cs:212-214`). If the parent has no transition, deferral, or refusal, it runs `OnUnhandled`, raises `SignalIgnored` once, and reports `MachineStepOutcome.Ignored` with `Reason` null. If the parent has a transition, the parent takes it. The inner `.Refuse<T>()` does not shadow that transition. `state-builder.refusals.cs:37-39` documents the `NotHandled` mapping, and `RefusalsInAndAroundASubmachine_Should_GenerateAndCompile` only asserts that the generated guard contains `if (!IsSubmachine && SignalRefused`. The machine the host `Send`s to does not report `Refused` with the reason, and `SignalRefused` is not raised. A substate refusal in the same machine does shadow its container (`Substate_refusal_Should_ShadowTheContainersTransition`); UML 14.2.3.4.7 treats a submachine state as that composite inlined.
- Suggestion: Carry the refusal out of `DispatchAsSubmachine` (result and reason). An inner refusal consumes the signal the way a substate refusal does, so the parent does not take a transition on it. Report `Refused` and the reason on the parent's step and raise `SignalRefused` once. Add a runtime test for both a parent transition that must not fire and a parent with no row that must not become `Ignored`.
- Status: open
