# Ancestor-aware signal introspection and dynamic Refuse<T> reason factory

## Description

Add two small ergonomic features to `TimeWarp.Ramani` and its source generator so hierarchical state machines can hoist shared transitions onto composite states and declare context-aware refusals without boilerplate:

1. **Ancestor-aware signal introspection (`SignalsEffectiveIn(TState state)`)** beside `SignalsHandledIn(TState state)`.
2. **Dynamic refusal reason factory (`.Refuse<TSignal>(Func<TContext, string> reason)`)** beside `.Refuse<TSignal>(string reason)`.

## Why

Driven by `timewarp-ganda` task 713 (review of `services/task-machine/task-machine-definition.cs`):

- **`SignalsHandledIn(state)` only lists direct transitions on `state`.** In `machine-emitter.dispatch.cs`, `EmitSignalsHandledIn` emits only transitions whose `Source == state`. When a host builds refusal/help text from `SignalsHandledIn(leaf)`, hoisting a shared transition (e.g., `ReconcileTask` or `EditKitchen`) onto a composite state drops it from every child leaf's list. That pushed ganda to copy-paste `ReconcileTask` 28 times — including onto both composite parents and every child inside them.
- **`.Refuse<TSignal>(string reason)` only accepts a compile-time constant string (`SM012`).** Hosts whose refusal message formats context data (such as a task id or legal next command) cannot use `.Refuse<T>` and have to fake 35 refusals as `.On<T>().Internal().Effect(Refuse...)` rows, hiding them from `MachineStepOutcome.Refused`, `SignalsRefusedIn`, and Mermaid `T / refuse` annotations.

## Requirements

### 1. Ancestor-aware signal query: `SignalsEffectiveIn(TState state)`

- Keep `SignalsHandledIn(TState state)` unchanged (direct transitions on `state` only, preserving existing behavior and tests).
- Emit `public static IReadOnlyList<Type> SignalsEffectiveIn(TState state)` on every generated machine (flat, hierarchical, and orthogonal):
  - Returns every signal type that has a transition on `state` or on any composite state containing `state` (walking `ParentOf` innermost-first, preserving declaration order within each level, deduplicated by signal type).
  - For flat machines (no composites), delegates directly to `SignalsHandledIn(state)` with no extra arrays.
  - For hierarchical and orthogonal machines, precomputes or builds the deduplicated list along the state's enclosing chain.
  - Does not change `DefinitionHash`.

### 2. Dynamic `.Refuse<TSignal>(Func<TContext, string> reason)`

- Add `.Refuse<TSignal>(Func<TContext, string> reason)` on `StateBuilder<TState, TContext>` (`source/timewarp-ramani/state-builder.refusals.cs`) alongside `.Refuse<TSignal>(string reason)`.
  - Optionally also support `.Refuse<TSignal>(Func<TContext, TSignal, string> reason)` if it shares the exact same interpreter/emitter path cleanly.
- Validation and diagnostics match constant `.Refuse<T>` and `.RefuseOthers`:
  - Duplicate refused type on the same state throws in `Build` and reports `SM023`.
  - Refusing and deferring the same type on the same state throws in `Build` and reports `SM023`.
  - Refusal behind an unguarded transition or `.Else()` on `TSignal` or a supertype reports `SM030`.
  - Factory must be a static method or non-capturing lambda (same readability rule as `.RefuseOthers`).
- Runtime dispatch semantics match constant `.Refuse<T>` (`state-builder.refusals.cs` / `machine-emitter.refusals.cs`):
  - At each active level, innermost first: enabled transitions → explicit refusals (most specific signal type first) → deferrals.
  - A dynamic refusal on a substate shadows a container's transition on that signal and falls back behind guarded transitions on the same state when every guard is false.
  - Returns `MachineStepOutcome.Refused` with `MachineStep.Reason` set to the factory result, raises `SignalRefused`, writes the `"Refused"` journal row, runs no transition/behavior, and does not run `OnUnhandled`.
  - Works in orthogonal machines (`Plan` / `ExplicitRefusalOf`) and when running as a submachine (`SubmachineResult.Refused` + `SubmachineRefusal`).
- Introspection, exhaustiveness, and diagrams:
  - `SignalsRefusedIn(state)` includes dynamic `.Refuse<T>` types in declaration order.
  - `.Exhaustive()` (`IsDecided`) treats dynamic `.Refuse<T>` as deciding `(state, T)` (and subtypes), with no `SM029` warning (unlike `RefuseOthers`, it is an explicit per-signal decision).
  - Mermaid and Pele render `SignalName / refuse` identically to constant `.Refuse<T>`.
- Definition hash:
  - Existing machines that do not declare a dynamic `.Refuse<T>` keep the exact same `DefinitionHash`.
  - Machines that declare a dynamic `.Refuse<T>` include it in `DefinitionHash` (consistent with how `RefuseOthers` is hashed).

### 3. Documentation and Tests

- Update `documentation/refusals-and-exhaustiveness.md` to document `SignalsEffectiveIn(state)` and dynamic `.Refuse<TSignal>(Func<TContext, string>)`.
- Add unit and generator tests covering:
  - `SignalsEffectiveIn` on flat, nested composite (including shadowing/deduplication across levels), and orthogonal machines.
  - Dynamic `.Refuse<T>` runtime dispatch, context-formatted reason, precedence (guarded transition fallback, shadowing container transition, ahead of deferral), signal subtype specificity, submachine refusal propagation, `SignalsRefusedIn`, `.Exhaustive()` (`SM027`/`SM028` satisfied, no `SM029`), `SM023`/`SM030` diagnostics, Mermaid output, and `DefinitionHash` stability for existing machines.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

## Checklist

- [ ] Emit `SignalsEffectiveIn(TState state)` for flat, hierarchical, and orthogonal machines
- [ ] Add `StateBuilder.Refuse<TSignal>(Func<TContext, string> reason)` (runtime builder, UML model, interpreter, validator, emitter, hash)
- [ ] Support dynamic `.Refuse<T>` in hierarchical, orthogonal, and submachine dispatch paths
- [ ] Update `documentation/refusals-and-exhaustiveness.md`
- [ ] Add tests for `SignalsEffectiveIn` and dynamic `.Refuse<T>` (runtime, generator diagnostics, Mermaid, hash stability)
- [ ] Run `./bin/dev build`, `./bin/dev test`, and `ganda repo audit`

## Session

- Created: 4070075 (2026-11-23)
