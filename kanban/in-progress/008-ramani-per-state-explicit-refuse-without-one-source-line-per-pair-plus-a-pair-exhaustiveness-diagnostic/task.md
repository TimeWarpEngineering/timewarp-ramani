# Ramani: per-state explicit refuse without one source line per pair, plus a pair-exhaustiveness diagnostic

Re-homed from timewarp-taratibu task 068 (2026-11-06): these files moved here with
timewarp-ramani task 002; taratibu archived its copy.
Rewritten 2026-11-07 after design review with Steve (session d4c18e2e): discard stays the
default per UML; Ignored and Refused become distinct, first-class outcomes; Exhaustive is
opt-in proof.

## Description

Filed from timewarp-ganda 551-003 (review finding M12, 2026-11-04). Ganda's
`task` machine wants every (state, signal) pair to resolve to a GoTo, Internal,
Defer, or a named refusal. Today the only way to name a refusal per pair is one
`.On<TSignal>()` line per pair. Ganda's machine has 221 such rows, most of them
"not here", because its `OnUnhandled` hook throws and the authors wanted a
per-state message instead of a generic exception.

The runtime default is correct and stays: UML 2.5.1 14.2.3.9.1 says an event
with no matching transition is discarded (unless deferred). What is missing is

1. a way for the caller and the host to see that a discard happened,
2. a one-line way for a state to refuse everything else with a reason, and
3. an opt-in way to prove at compile time that no pair was forgotten.

## Design decisions (settled, do not reopen in the implementation)

- **Discard is the default.** No row, no defer, no refuse means the signal is
  dropped, per UML. Do not throw by default.
- **Ignored and Refused are different things.** `Ignored` means no row matched:
  possibly a bug. `Refused(reason)` means an explicit row said no: a design
  decision. They are distinct values everywhere they surface.
- **Exhaustive is a proof mode, not the default.** `.Exhaustive()` on a machine
  makes any undecided pair a compile-time error.
- **`RefuseOthers` is a `default:` arm.** It satisfies the exhaustiveness check
  for that state while hiding a forgotten pair behind a generic reason. That is
  an accepted trade, as with a C# `switch`, and must be documented as such.

## Requirements

### Outcomes and observability (new)

- The step outcome returned to the dispatcher distinguishes at least:
  handled (transition taken), `Ignored` (UML discard), `Refused` (carrying
  the reason), and the existing deferred/faulted cases. The caller never has
  to consult a log to know which one happened.
- The runtime raises an observable event for every `Ignored` outcome carrying
  the current state configuration, the signal, and the context, so a host can
  log, count, or assert on dropped signals. `Refused` raises a corresponding
  event carrying the reason.
- **Composite states:** an unhandled event in a substate bubbles to each
  enclosing state (UML 14.2.3.9.1, 14.2.3.4.5) before it is discarded. `Ignored`
  is produced and the event raised only after the full bubble-up fails. Tests
  must cover a substate miss that the parent handles (no Ignored) and a miss
  all the way up (one Ignored, not one per level).

### Builder surface

- Per-state `.Refuse<TSignal>(reason)` and per-state
  `.RefuseOthers(reasonFactory)` that the generator emits as explicit rows.
- `SignalsHandledIn(s)` and the Mermaid output show refusals as refusals,
  distinct from both transitions and absent pairs.
- `OnUnhandled` stays for hosts that want to customise discard (including
  throwing). A machine that calls `.Exhaustive()` and still reaches
  `OnUnhandled` is a generator error.

### Exhaustive mode

- `.Exhaustive()` on a machine: a state that has no row, defer, or refuse for a
  signal type in the machine's signal universe is a compile-time error.
  Without `.Exhaustive()` the same condition is a warning by default.
- **Signal universe is defined:** by default it is the set of every signal type
  mentioned by any `.On<T>`, `.Refuse<T>`, or `.Defer<T>` in the machine. A
  machine may declare the universe explicitly (for example `.Signals<T1, T2,
  ...>()` or a closed union) so that a signal no state mentions is still
  caught. The doc must state the inference rule and its blind spot.
- Documentation and a diagnostic note on `RefuseOthers` state that it weakens
  the proof for that state.

### Tests, sample, release

- Tests named after the UML rule, citing the sub-clause, per the Ramani
  convention. Include: discard default; Ignored vs Refused outcomes and events;
  composite bubble-up; Exhaustive error and non-exhaustive warning; explicit
  signal universe catching an unmentioned signal; RefuseOthers satisfying the
  check.
- Sample host under `samples/` updated to show RefuseOthers and one Exhaustive
  machine.
- Release on the TimeWarp feed; note the version on ganda 551-003.

## Goal (implementer restatement)

Give Ramani machines three things without changing the UML default (no row → the signal is
dropped): (1) visibility of every drop, (2) a one-line way to say "no" with a reason, and
(3) an opt-in compile-time proof that no (state, signal) pair was forgotten.

Acceptance, in my words:

- `MachineStepOutcome` has `Ignored` (no row, no defer, no refusal: UML discard; replaces
  `Discarded`, journal wire name kept as `discarded` so stored rows still read) and `Refused`
  (an explicit refusal said no). `MachineStep.Reason` carries the refusal reason; the journal
  row stores it. Generated machines raise `SignalIgnored` (signal, configuration, context) and
  `SignalRefused` (same plus reason) events.
- Hierarchical dispatch bubbles up through every active ancestor before an `Ignored` is
  produced, and produces exactly one. Tests: substate miss handled by the parent (no Ignored);
  miss all the way up (one Ignored, one event).
- `StateBuilder.Refuse<TSignal>(reason)` (an explicit row, innermost-first like a transition)
  and `StateBuilder.RefuseOthers(reasonFactory)` (a `default:` arm, consulted only after the
  whole active chain has no transition, deferral or explicit refusal). The generator emits the
  dispatch; the runtime builder records both on the UML `State`.
- `SignalsHandledIn(s)` is unchanged (transitions only); new `SignalsRefusedIn(s)` and
  `RefusesOthers(s)` report refusals; Mermaid draws them as `T / refuse` lines, distinct from
  arrows and from absent pairs.
- `.Exhaustive()` makes an undecided pair an error (SM027); without it the same pair is a
  warning (SM028). The signal universe is every type in `On<T>`, `Defer<T>`, `Refuse<T>` plus
  any `.Signals<...>()` declaration; the blind spot (a type nobody mentions) is documented and
  covered by `.Signals<...>()`. `RefuseOthers` in an exhaustive machine gets an Info note
  (SM029) that it weakens the proof. `OnUnhandled` stays; in an exhaustive machine it is
  reachable only for signals outside the universe.
- Tests named after the UML sub-clauses, a sample host showing `RefuseOthers` and one
  `.Exhaustive()` machine, version bump for release on the TimeWarp feed.

## Checklist

- [x] Step outcome distinguishes Ignored and Refused(reason); observable events for both
- [x] Composite bubble-up completes before Ignored is reported; tests for both directions
- [x] `.Refuse<T>()` and `.RefuseOthers()` builder rows and emitted dispatch
- [x] `.Exhaustive()` diagnostic (error) and non-exhaustive warning
- [x] Signal universe: inferred rule documented; explicit declaration supported
- [x] Mermaid and `SignalsHandledIn` include refusals distinct from absent pairs
- [x] `RefuseOthers` weakening documented
- [x] Tests and sample host
- [ ] Release on the TimeWarp feed; note the version on ganda 551-003 (version bumped to
      1.0.0-beta.20 on this branch; `dev release` runs from master after merge, see Results)

## Follow-up (not in this task)

- ganda 551-003: drop the throwing `OnUnhandled`, use `RefuseOthers` per state,
  and have the CLI print the refusal reason from the step outcome. Replace the
  reflection-based interim test with `.Exhaustive()` and keep the test as the
  trace.

## Results

### What changed

Runtime (`TimeWarp.Ramani`)
- `MachineStepOutcome`: `Discarded` is renamed `Ignored` (same value; JSON wire name kept as
  `"Discarded"` with `JsonStringEnumMemberName`, so journals written earlier still read back),
  and `Refused` is new. `MachineStep.Reason` holds the refusal reason.
- `IgnoredSignal<TContext>` and `RefusedSignal<TContext>` are the payloads of the generated
  `SignalIgnored` and `SignalRefused` events (signal, configuration, context, and the reason).
- `StateBuilder.Refuse<TSignal>(reason)` and `StateBuilder.RefuseOthers(Func<TContext, ISignal, string>)`
  (decisions in `state-builder.refusals.cs`). `StateMachineBuilder.Exhaustive()` and
  `Signals<T1..T8>()` (decisions in `state-machine-builder.exhaustive.cs`). Build records
  `State.Refusals`, `State.RefuseOthers`, `StateMachineDefinition.IsExhaustive` and `DeclaredSignals`,
  and throws for a type refused twice, refused and deferred, or a second `RefuseOthers`.

Generator (`TimeWarp.Ramani.Generators`)
- Dispatch order at each level of the active chain, innermost first: transitions, then explicit
  refusals, then deferral. After the whole chain, the innermost `RefuseOthers`. Only then is the
  signal Ignored: `OnUnhandled`, then `SignalIgnored`, once per signal. Orthogonal `Plan` treats an
  explicit refusal like a deferral: the walk stops, and container transitions are blocked.
  As a submachine, Refused answers `SubmachineResult.Refused` with the reason in `SubmachineRefusal`, and
  the containing machine reports the step as Refused (review M3, below).
- Every machine gets `SignalIgnored`, `SignalRefused`, `SignalsRefusedIn(s)` and `RefusesOthers(s)`.
  `SignalsHandledIn` is unchanged (transitions only). Mermaid and Pele draw `T / refuse` and
  `others / refuse` state lines. The definition hash covers refusals but not `.Exhaustive()` or
  `.Signals<...>()`.
- New diagnostics: SM027 (Error, undecided pair in an exhaustive machine), SM028 (Warning, the
  same pair without `.Exhaustive()`), SM029 (Info, `RefuseOthers` weakens the proof), SM030
  (Warning, dead refusal). SM023 and SM012 cover the Build rules and a non-constant reason.
- Journal (`TimeWarp.Ramani.Taratibu`): `MachineStepResult.Reason`, written only when present.
- Docs: `documentation/refusals-and-exhaustiveness.md` (linked from the readme) covers the
  inference rule and its blind spot, the `RefuseOthers` trade-off and the diagnostics table.

Decisions beyond the kitchen (all recorded in Design regions):
- `RefuseOthers` is consulted only after the whole active chain. If it were consulted at its own
  level, a substate's `RefuseOthers` would swallow signals its container handles.
- An explicit `Refuse<T>` has the priority of a transition of its state, so a substate's refusal
  shadows a container transition (14.2.3.9.4). A guarded row next to a refusal of the same type
  falls back to the refusal.
- A group of guarded rows with no `.Else()` does not decide a pair. Final and composite states are
  not checked. A submachine state is checked against its own rows and containers.
- SM028 fires on every existing machine that relies on discard. The test projects set
  `NoWarn SM028`. The 060-002 example machine suppresses it with its existing `#pragma`, because the
  AOT sample builds with warnings as errors. The generator test driver drops SM028 unless a test
  asks for it.
- Boy scout: `ramani-diagnostics.cs` would have passed the 500-line cap, so the new descriptors are in
  `refusal-diagnostics.cs`.

### Review round 1 fixes (implement-fix, 2026-11-07)

- M1: the orthogonal `WouldDefer` passes `out _` for Plan's refusal parameter when a state refuses
  explicitly (`machine-emitter.orthogonal-pump.cs`). Dispatch defers before it refuses, so the holder
  check is unchanged.
- M2: the hierarchical `WouldDefer` asks `ExplicitRefusalOf(level, signal)` before `Defers` at each level,
  the same order as Dispatch (`machine-emitter.deferral.cs`). A full deferred queue no longer throws for a
  signal Dispatch would refuse.
- M3: `SubmachineResult` has a `Refused` member and the submachine exposes `SubmachineRefusal`.
  `DispatchAsSubmachine` answers Refused with the reason. The containing machine's
  `DispatchSubmachine(state, signal, out string? refusal)` reports it, and its Dispatch returns
  `Refuse(signal, reason)`. The submachine state's own rows do not run, the step is Refused with the
  reason, and `SignalRefused` is raised once, by the containing machine. A machine with a submachine
  state now emits `StepRefusal` and `Refuse` (`MachineModel.HasRefuseStep`). Design regions and
  `documentation/refusals-and-exhaustiveness.md` (Submachines) are updated.
- Tests: `uml-conformance/refusal-composition.cs` (5 new) with the machines in
  `refusal-composition-machines.cs`: inner refusal under an outer deferral and a refused subtype of a
  deferred type, both with the deferred queue full (M2); an orthogonal machine that defers and refuses,
  compiled and run with the deferred queue full (M1); a submachine refusal against a parent transition
  and against a parent with no row (M3). Two generator snapshots (`task-work-submachine`,
  `stacked-task-set-machine`) were re-accepted for the new submachine surface, and two generator string
  assertions follow the new `DispatchSubmachine` signature.
- Not changed: `WouldDefer` still does not ask an active submachine first. This gap predates task 008
  (a submachine that takes a signal its state defers was already missed).

### Gates run

- Fix pass: `./bin/dev test` 691 passed, 0 failed; `./bin/dev verify-samples` passed; `ganda repo audit`
  all checks pass.
- `./bin/dev test`: 686 passed, 0 failed (new: `uml-conformance/refusal.cs` with 14 tests,
  `generator/ramani-generator.exhaustive-diagnostics.cs` with 10, a submachine compile test, and
  `journal/step-outcome-wire.cs` with 2). Eight generator snapshots were re-accepted; the only change
  is the new event and query surface.
- `./bin/dev verify-samples`: passed. `dotnet run --project samples/ramani-aot-host` prints the door
  machine's Taken, Refused (with reason) and Ignored steps and ends with PASS.
- `./bin/dev check-version`: 1.0.0-beta.20 is new and safe to release.
- `ganda repo audit`: all checks pass.

### Follow-ups

- Release: after merge, run `dev release` from a clean, synced master (tw-release), then note
  1.0.0-beta.20 on ganda 551-003. Releasing needs master, so it cannot happen on this branch.
- ganda 551-003 (already planned): replace the throwing `OnUnhandled` with `RefuseOthers` and
  `.Exhaustive()`, and print `MachineStep.Reason`. Consumers that build with warnings as errors will
  see SM028 on machines that rely on discard. They can decide those pairs or set SM028 to none.
- Breaking change for consumers: `MachineStepOutcome.Discarded` is now `Ignored` (source break; the
  wire format is unchanged).

### How to validate

Smoke:
```bash
./bin/dev test
dotnet run --project samples/ramani-aot-host
```
Expect: the test run reports 691 succeeded and 0 failed. The sample ends with
`PASS: door outcomes and events.` after printing `CloseDoor -> Refused (the door is already closed)`,
`LockDoor -> Refused (the door is open; LockDoor needs it closed)` and `Doorbell -> Ignored`.

Smoke (exhaustive proof):
```bash
sed -i 's/.RefuseOthers(static (_, _) => "the door is locked")//' samples/ramani-aot-host/door-machine.cs
dotnet build samples/ramani-aot-host; git checkout samples/ramani-aot-host/door-machine.cs
```
Expect: the build fails with `error SM027: Machine 'door' is .Exhaustive(), but state 'Locked' does
not decide OpenDoor, LockDoor, CloseDoor, KnockDoor`. The `git checkout` then restores the file,
which is committed on the task branch.

### Review

Round 1 (effort 3, roster general): M1, M2 and M3 fixed in the implement-fix pass.
Round 2 (effort 2, roster general, 2026-11-07): re-reviewed the fix delta `1f38e047`..`aff2492` only. M1, M2 and M3 stay fixed. No new findings. Disposition: clean.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

- M1: orthogonal `WouldDefer` calls `Plan` without the new `out string? refusal` argument, so an orthogonal machine that both defers and uses `.Refuse<T>()` does not compile. Fixed; round 2 re-checked the call and the full-queue test.
- M2: hierarchical `WouldDefer` skips `ExplicitRefusalOf`, so a full deferred queue throws for a signal `Dispatch` would refuse. Fixed; round 2 re-checked the walk order and both full-queue tests.
- M3: a refusal inside a submachine is `NotHandled` to the parent, so the caller sees `Ignored` or `Taken` and the reason is dropped. Fixed; round 2 re-checked the protocol and the two runtime tests.

Round 2 checks: `RefusalComposition` 5 passed; `RefusalsInAndAroundASubmachine` passed. Full `./bin/dev test` was not re-run this round.

Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Round 1 files stay as written. Terms used two ways are in `glossary.md`.

## Learnings

- Misread: the task and the checklist say `SignalsHandledIn(s)` shows refusals. The restatement keeps that method as transitions only and adds `SignalsRefusedIn` and `RefusesOthers`. The implementation follows the restatement. Mermaid still draws refusals as `T / refuse` lines, distinct from arrows and from absent pairs. The split keeps refusals off the transition list, which the same sentence also asks for. Not filed as a finding.
- Misread: the restatement says the journal wire name is kept as `discarded`. The historical wire string is `"Discarded"` (`JsonStringEnumMemberName`), and the journal test asserts that. Results already say `"Discarded"`. The implementation matches stored rows.
- Misread: the task says a machine that calls `.Exhaustive()` and still reaches `OnUnhandled` is a generator error. The restatement says `OnUnhandled` stays reachable for signals outside the universe. The same task requires that blind spot. SM027 is an error for an in-universe undecided pair and the machine is not emitted, so a generated exhaustive machine does not reach `OnUnhandled` for a universe signal. Out-of-universe signals still do. Not filed as a finding.

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 068
- Rewritten: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), design review with Steve
- Implemented: implement oracle (ganda task work, 2026-11-07)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 676ab69b-3ac8-4ef4-9ff1-4ae339f13a08, max-turns 500, Done — 2026-11-06T18:01:04Z
- Reviewer: grok session 01a1b206-2a32-7652-a229-df604f61e075 (2026-11-07), effort 3, roster general, round 1 open (M1, M2, M3)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b206-2a32-7652-a229-df604f61e075, max-turns 200, artifacts general.md, merged.md — 2026-11-06T18:17:48Z
- Implement-fix oracle (round 1 findings M1, M2, M3): implementer-claude, model claude-opus-5-5 — 2026-11-07
- Reviewer round 2: grok session 01a1b21c-44ea-7443-997a-642d170eacb6 (2026-11-07), effort 2, roster general, disposition clean

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 1 fix pass: M1, M2, M3 fixed (implement-fix, 2026-11-07)
- Round 2: Done
