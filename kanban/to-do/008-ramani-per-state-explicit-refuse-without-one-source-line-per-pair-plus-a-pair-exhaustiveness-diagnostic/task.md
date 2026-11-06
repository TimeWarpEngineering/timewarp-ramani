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

## Checklist

- [ ] Step outcome distinguishes Ignored and Refused(reason); observable events for both
- [ ] Composite bubble-up completes before Ignored is reported; tests for both directions
- [ ] `.Refuse<T>()` and `.RefuseOthers()` builder rows and emitted dispatch
- [ ] `.Exhaustive()` diagnostic (error) and non-exhaustive warning
- [ ] Signal universe: inferred rule documented; explicit declaration supported
- [ ] Mermaid and `SignalsHandledIn` include refusals distinct from absent pairs
- [ ] `RefuseOthers` weakening documented
- [ ] Tests and sample host
- [ ] Release on the TimeWarp feed; note the version on ganda 551-003

## Follow-up (not in this task)

- ganda 551-003: drop the throwing `OnUnhandled`, use `RefuseOthers` per state,
  and have the CLI print the refusal reason from the step outcome. Replace the
  reflection-based interim test with `.Exhaustive()` and keep the test as the
  trace.

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), re-homed from timewarp-taratibu 068
- Rewritten: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), design review with Steve
