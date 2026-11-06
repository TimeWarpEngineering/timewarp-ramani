# Round 1 — merged findings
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
- File: source/timewarp-ramani-generators/emitters/machine-emitter.orthogonal-pump.cs:357
- Description: Orthogonal `Plan` gains a required `out string? refusal` when any state has an explicit `.Refuse<T>()` (`machine-emitter.orthogonal-dispatch.cs:59` and `:142`). `Dispatch` passes it (`:76-78`). `WouldDefer` still calls `Plan` with only `out State? holder`. An orthogonal machine that both defers and uses `.Refuse<T>()` fails in the user's compilation (CS7036). `.RefuseOthers()` alone does not add the parameter. `RefusalOrthoMachine` refuses and does not defer, so the suite never generates this pair.
- Suggestion: Pass `out string? _` from `WouldDefer` when `HasExplicitRefusals` is true. Add a generator test that compiles an orthogonal machine with both `.Defer<T>()` and `.Refuse<T>()`.
- Source: general
- Disposition notes: Fixed. Orthogonal `WouldDefer` passes `out _` when the machine has explicit refusals. `RefusalOrthoDeferMachine` (defer + refuse, orthogonal) compiles and is run with a full deferred queue in `uml-conformance/refusal-composition.cs`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-generators/emitters/machine-emitter.deferral.cs:218
- Description: `WouldDefer` is the full-queue pre-check and is documented as the same walk as `Dispatch`. `Dispatch` tries transitions, then `ExplicitRefusalOf`, then `Defers`, and returns `Refused` (`machine-emitter.dispatch.cs:115-141`). `WouldDefer` tries transitions, then `Defers`, and never calls `ExplicitRefusalOf`. A signal `Dispatch` would refuse is treated as deferred, and `Step` throws `DeferredQueueFull` instead of returning `Refused`. Triggers: an inner `.Refuse<T>()` with an outer `.Defer<T>()` of the same type (SM023 is per state), or `.Refuse<Derived>()` beside `.Defer<Base>()` (SM023 compares exact types; `Defers` matches a subtype). `.RefuseOthers()` runs only after every deferral, so it is not this case. The nest fixture never defers a type an active descendant explicitly refuses.
- Suggestion: If `ExplicitRefusalOf(source, signal)` is non-null, set `deferring = default` and return false before `Defers`. Test the inner/outer pair and the derived/base pair with the deferred queue at `MachineLimits.DeferredQueueCapacity`.
- Source: general
- Disposition notes: Fixed. `WouldDefer` asks `ExplicitRefusalOf` before `Defers` at each level. Tests cover the inner/outer pair and the derived/base pair at `MachineLimits.DeferredQueueCapacity` (`refusal-composition.cs`).

### M3 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:128
- Description: `DispatchAsSubmachine` treats only `Taken` as handled (`:128`, `:215`). `Refused` becomes `NotHandled`. The refusal event is suppressed while `IsSubmachine` (`machine-emitter.refusals.cs:123-131`), and the submachine step is not reported. The parent then runs its own rows (`machine-emitter.submachine-states.cs:212-214`). A parent with no row reports `Ignored` with a null reason and raises `SignalIgnored`. A parent transition fires (`Taken`). The inner refusal does not shadow the container. `state-builder.refusals.cs:37-39` records this mapping, and the generator test only checks that the `!IsSubmachine` guard is present. The host that `Send`s to the containing machine never sees `Refused` or the reason. A same-machine substate refusal does shadow its container.
- Suggestion: Carry the refusal and its reason out of `DispatchAsSubmachine`. Consume the signal so the parent transition does not fire. Report `Refused` and the reason on the parent's step and raise `SignalRefused` once. Add a runtime test for a parent transition and for a parent with no row.
- Source: general
- Disposition notes: Fixed. `SubmachineResult.Refused` plus `SubmachineRefusal`; the containing machine's Dispatch returns `Refuse(signal, reason)`, so the parent transition does not fire, the step is Refused with the reason, and `SignalRefused` is raised once. Runtime tests for a parent transition and a parent with no row (`refusal-composition.cs`).

## Duplicates / conflicts

- No overlapping findings. M1 and M2 both involve `WouldDefer`; M1 is the orthogonal call signature, M2 is the hierarchical walk skipping `ExplicitRefusalOf`.
