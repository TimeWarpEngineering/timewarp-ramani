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

- [x] Emit `SignalsEffectiveIn(TState state)` for flat, hierarchical, and orthogonal machines
- [x] Add `StateBuilder.Refuse<TSignal>(Func<TContext, string> reason)` (runtime builder, UML model, interpreter, validator, emitter, hash)
- [x] Support dynamic `.Refuse<T>` in hierarchical, orthogonal, and submachine dispatch paths
- [x] Update `documentation/refusals-and-exhaustiveness.md`
- [x] Add tests for `SignalsEffectiveIn` and dynamic `.Refuse<T>` (runtime, generator diagnostics, Mermaid, hash stability)
- [x] Run `./bin/dev build`, the new and affected test classes, and `ganda repo audit` (full `./bin/dev test` is CI's gate)

## Goal (implementer restatement)

A host that hoists a shared transition onto a composite state must still see that signal when it asks what a leaf can do, and a refusal whose text depends on context must be a real refusal, not a fake internal transition.

Done when:

- `SignalsHandledIn(state)` still lists only direct transitions on that state.
- Every generated machine has `SignalsEffectiveIn(state)`: the signal types with a transition on that state or on a composite that contains it, innermost first, declaration order within each level, duplicates dropped. A flat machine returns `SignalsHandledIn(state)` and emits no extra arrays. The query does not change `DefinitionHash`.
- `.Refuse<TSignal>(Func<TContext, string> reason)` sits beside the constant overload. The factory is a static method or a non-capturing lambda, same readability rule as `.RefuseOthers`. The signal-taking overload is not added: its call needs a typed signal argument, so it is not the same emitter path.
- A dynamic refusal is an explicit refusal everywhere a constant one is: dispatch order, `MachineStepOutcome.Refused` with the factory text, `SignalRefused`, the `"Refused"` journal row (the journal copies `MachineStep.Reason`), no transition, no `OnUnhandled`. It works in a hierarchy, an orthogonal `Plan`, and a submachine.
- Duplicate refuse, refuse-plus-defer, and a dead refusal behind an always-enabled row still throw at `Build` and report `SM023` or `SM030`. `.Exhaustive()` treats the dynamic row as deciding that signal and its subtypes, with no `SM029`.
- `SignalsRefusedIn`, Mermaid, and Pele list it like a constant `.Refuse<T>`. A machine with no dynamic refusal keeps its `DefinitionHash`. A machine that declares one includes the factory in the hash, the same way `RefuseOthers` is hashed.
- `documentation/refusals-and-exhaustiveness.md` describes both features, and the new tests cover the cases above.

## Session

- Created: 4070075 (2026-11-23)
- Implementation: opencode ses_df7295ebaffe2EV4JFGkY64cjk (2026-11-23)
- Finish pass: claude implementer (2026-11-23). Fixed the emitted XML doc of `SignalsEffectiveIn` (it was attached to the first array field), added tests, refreshed generated-code snapshots.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 74fb2f8e-1b1a-482d-ac58-5164f95ce3bd, max-turns 500, Done — 2026-11-23T15:04:44Z
- Review: grok session 01a208f0-244b-76c3-b06a-3adcb272167e (2026-11-23), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a208f0-244b-76c3-b06a-3adcb272167e, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-23T15:11:49Z

## Results

What changed:

- `SignalsEffectiveIn(TState)` is emitted on every generated machine (`machine-emitter.dispatch.cs`, called from the flat/hierarchical and orthogonal emit paths). Flat: `=> SignalsHandledIn(state)`. Hierarchical/orthogonal: one `{State}EffectiveSignals` array per state with any signal, innermost first, deduplicated. Not hashed.
- `.Refuse<TSignal>(Func<TContext, string>)` on `StateBuilder` (`state-builder.refusals.cs`); `StateRefusal.Reason` is nullable and `StateRefusal.ReasonFactory` holds the delegate. The interpreter reads the factory with the behavior rule (SM012 on capture), keeps SM023 for duplicate/defer conflicts (now checked before the reason is read, for both overloads), and SM030 / exhaustiveness read the same refusal list. The emitter turns `ExplicitRefusalOf` into an instance method only when a dynamic row exists and calls `{State}ExplicitRefusal{index}(MachineContext)` (or the method group). The hash writes `reasonFactory` instead of `reason` only on a dynamic row.
- The `Func<TContext, TSignal, string>` overload was not added (see Goal restatement).
- Generated-code snapshots (8 files under `tests/timewarp-ramani-tests/generator/snapshots/`) changed only by the new `SignalsEffectiveIn` members; every `DefinitionHash` constant is unchanged.
- Note: `WouldDefer` (only run when the deferred queue is full) asks `ExplicitRefusalOf(...) is not null`, so a dynamic factory runs there too. Factories are expected to be pure text builders, so this is harmless.

Gates:

- `./bin/dev build` — pass (0 errors; existing RS1041 / CM004 warnings only).
- The test files are not standalone runfiles (project `timewarp-ramani-tests.csproj` defines `JARIBU_MULTI`; no `#if !JARIBU_MULTI` guard), so each was run as its class through the built test host `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests --filter-class <Class>`; CI runs the full suite:
  - `uml-conformance/dynamic-refusal.cs` (`DynamicRefusal_Given_`, new) — 13/13 pass.
  - `generator/ramani-generator.dynamic-refusal-diagnostics.cs` (`DynamicRefusalDiagnostics_Given_`, new) — 6/6 pass.
  - `generator/ramani-generator.emit.cs` (`Emit_Given_`, snapshots refreshed) — 23/23 pass.
  - Covering suites for the edited production code: `Refusal_Given_` 35/35, `RefusalComposition_Given_` 5/5, `ExhaustiveDiagnostics_Given_` 13/13, `MachineRefusal*` 8/8, `DefinitionHash*` 7/7, `Mermaid*` 17/17, `Submachine*` 53/53, `OrthogonalState*` 19/19 — all pass.
- `ganda repo audit` — first run failed 3 checks; fixed, then pass (exit 0; one advisory `vscode-window-icon` warning, non-blocking):
  - `analyzer-suppressions`: the new orthogonal test machine had `#pragma warning disable SM010`; removed it and gave A2 and B1 a `DyoReset` row instead (`DynamicRefusal_Given_` rerun: 13/13 pass).
  - `dev-cli-telemetry` (pre-existing): `tools/dev-cli/dev.cs` now calls `.UseTelemetry(options => options.ServiceName = "timewarp-ramani-dev")`; reinstalled with `self-install`, `./bin/dev build` rerun: pass.
  - `region-annotations` (pre-existing): `tests/mermaid-parse/parse-mermaid.mjs` header wrapped in `// #region Purpose` / `// #region Design`.
- Commit-hook attest then failed `package-pin-currency`: editing `tools/dev-cli` made the dev-only pins `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` 4.0.0-beta.16 stale (beta.17 is published). Bumped both to 4.0.0-beta.17 in `Directory.Packages.props`; `self-install` and `./bin/dev build`: pass; `ganda repo audit` rerun: pass (exit 0, same advisory warning).

### How to validate

Smoke:

```bash
./bin/dev build
T=tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests
$T --filter-class DynamicRefusal_Given_
$T --filter-class DynamicRefusalDiagnostics_Given_
$T --filter-class Emit_Given_
```

Expect: build succeeds; each run reports `failed: 0` (13, 6 and 23 tests). `DynNestMachine.SignalsEffectiveIn(DynNest.InnerA)` is `[DnNext, DnShared, DnGo]` while `SignalsHandledIn(InnerA)` is `[DnNext]`; a `DgStop` sent to `DynGateMachine` in `Idle` is `Refused` with reason `task 034 is not running`, and changes to `task 713 ...` after the context's `TaskId` changes.

### Review disposition

Round 1, effort 3, roster general (grok session 01a208f0-244b-76c3-b06a-3adcb272167e). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. No wontfix and no escalation. The restatement matches the task, including leaving off the optional signal-taking factory because that call is a different emitter path. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
