# Machine-wide RefuseOthers default

## Description

Add a machine-level `.RefuseOthers(reasonFactory)` on the machine builder. It is the default refusal for any (state, signal) pair that no transition, deferral or refusal on the active state chain decides. A state-level `.RefuseOthers` still takes precedence (innermost declarer answers).

## Why

A machine whose host wants "anything not handled here is refused, never silently ignored" has to repeat `.RefuseOthers` on every top-level state today, or wrap all states in an artificial root composite. Both are noise:

- Repeating it on each top-level state means one copy per top-level state, and a new top-level state that forgets it is silently a discard site again (SM028 catches it, but the fix is boilerplate).
- An artificial root composite adds a nesting level to every state path and changes the definition hash, only to host one refusal.

ganda's task machine (`timewarp-ganda` `services/task-machine/task-machine-definition.cs`) is the driving case. Bumping to 1.0.0-beta.20 surfaced SM028 on 28 states. ganda handled those pairs at runtime by throwing from `OnUnhandled`, which SM028 rightly ignores. The right fix is declared refusals plus `.Exhaustive()`, and the natural expression of ganda's rule is one machine-wide refusal, not one per top-level state.

This is not about signals no state uses. Those are outside the signal universe and SM028 never reports them. It is about signals that some states handle and others do not (for example `PrMerged` while a task is in `Backlog`).

Machine-wide refusal is UML-consistent: it is the same as `RefuseOthers` on the implicit top state, whose region contains every state.

## Requirements

- `Machine.Named<…>(…).RefuseOthers(reasonFactory)` (or equivalent on the machine builder). A second call throws, as the state-level one does (SM023-style generator diagnostic).
- Dispatch: consulted last, after the full active chain, including state-level `RefuseOthers`. Result is `Outcome = Refused` with the reason, `SignalRefused` event and journal row, exactly like state-level refusal. `OnUnhandled` does not run.
- Generator: `IsDecided` treats a machine-wide `RefuseOthers` as deciding every pair, so SM028 and SM027 (under `.Exhaustive()`) are satisfied. SM029 (Info) reports it once, as for state-level.
- Signals outside the universe are refused by it too, matching state-level behavior.
- Definition hash: written only when present (as `refuseOthers` is today), so machines without it keep their hash.
- Docs: `documentation/refusals-and-exhaustiveness.md` gets a section, and the pragma / `.editorconfig` paragraph keeps saying suppression is only for hosts that accept discards.
- Tests: precedence (state-level over machine-level), outside-universe signal, hash stable when absent, SM028/SM027 satisfied.

### Added 2026-11-07 after review (Steve, session d4c18e2e)

- **Reason factory sees the state.** The state-level signature is
  `Func<TContext, ISignal, string>` because the state is implied there. The
  machine-wide factory needs the active state (or configuration) as a parameter
  so hosts can produce per-state messages, which is ganda's whole purpose.
  Define the signature (for example `Func<TContext, TState, ISignal, string>`,
  or pass the active configuration) and document it.
- **Exhaustive becomes vacuous and the diagnostics say so.** With a machine-wide
  default arm, `.Exhaustive()` proves nothing per state. SM027/SM028 are
  satisfied, but the SM029 Info text and `refusals-and-exhaustiveness.md` must
  state plainly that the proof is supplied by the machine-wide fallback, not by
  per-state decisions, so a reader does not mistake it for per-pair coverage.
- **Dead `OnUnhandled` is a warning.** A machine that declares machine-wide
  `RefuseOthers` and also an `OnUnhandled` hook has a hook that can never run.
  Emit a generator warning naming both. This is ganda's current state and the
  thing it should delete.
- **`SignalsHandledIn` and Mermaid.** Task 008 made refusals visible and
  distinct from absent pairs. Say how a machine-wide refusal appears: once, as a
  machine-level note in Mermaid and a machine-level entry alongside
  `SignalsHandledIn`, not as one synthesized row per state. Tests cover it.

## Checklist

- [ ] Machine builder API and duplicate-call guard
- [ ] Generated dispatch fallback
- [ ] Generator `IsDecided` and diagnostics
- [ ] Definition hash
- [ ] Docs
- [ ] Tests
- [ ] Factory signature carries the active state; documented
- [ ] SM029 text and docs state Exhaustive is satisfied by the fallback
- [ ] Warning for machine-wide RefuseOthers plus OnUnhandled
- [ ] Machine-level refusal in SignalsHandledIn and Mermaid, once
- [ ] Release so ganda task 566 can use it

## Session

- Created: ce78d74c-d916-4e0c-8c43-5fcc55be4ed1 (2026-11-07)

## Session

- Amended: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), review with Steve

## Notes

- Filed from ganda task 566 (Ramani 1.0.0-beta.20 bump). Steve, 2026-11-07: "we control ramani. If you want the machine-wide refuse others, then file the task on ramani."
