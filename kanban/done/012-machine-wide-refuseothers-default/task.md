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

## Goal (implementer restatement)

Give the machine builder one `.RefuseOthers(reasonFactory)` that acts as the refusal of the implicit
top state: after the whole active chain (every transition, explicit refusal, deferral and state-level
`RefuseOthers`) has not decided a signal, the machine refuses it with the factory's reason instead of
ignoring it. ganda's task machine can then declare one rule instead of one per top-level state.

Acceptance criteria:

- `Machine.Named<…>(…).RefuseOthers(reasonFactory)` exists; the factory receives the context, the
  active state and the signal (`Func<TContext, TState, ISignal, string>`), and a second call throws at
  Build time and is SM023 in the generator.
- Generated dispatch consults it last (after state-level `RefuseOthers`, which still wins), reports
  `Refused` with the reason, raises `SignalRefused`, writes the journal row like any refusal, and never
  runs `OnUnhandled`. Signals outside the universe are refused too.
- The generator treats it as deciding every pair, so SM027/SM028 do not fire; SM029 (Info) reports it
  once in an exhaustive machine and says the proof comes from the machine-wide fallback, not per-state
  decisions.
- A new warning names both when a machine declares machine-wide `RefuseOthers` and implements
  `OnUnhandled` (the hook can never run).
- The definition hash writes it only when present, so other machines keep their hash.
- `SignalsHandledIn`/`RefusesOthers(state)` stay per state; a machine-level `MachineRefusesOthers` query
  sits beside them, and Mermaid/Pele draw it once as a machine-level note, never as per-state rows.
- Docs (`documentation/refusals-and-exhaustiveness.md`) gain a section; the suppression paragraph
  still says suppression is only for hosts that accept discards.
- Tests: precedence, outside-universe signal, hash stable when absent, SM028/SM027 satisfied, SM029
  text, dead-OnUnhandled warning, duplicate call, Mermaid/query surface.

## Checklist

- [x] Machine builder API and duplicate-call guard
- [x] Generated dispatch fallback
- [x] Generator `IsDecided` and diagnostics
- [x] Definition hash
- [x] Docs
- [x] Tests
- [x] Factory signature carries the active state; documented
- [x] SM029 text and docs state Exhaustive is satisfied by the fallback
- [x] Warning for machine-wide RefuseOthers plus OnUnhandled
- [x] Machine-level refusal in SignalsHandledIn and Mermaid, once
- [ ] Release so ganda task 566 can use it (version bumped to 1.0.0-beta.21 here; `dev release` after merge, tw-release)

## Results

### What changed

- **API.** `StateMachineBuilder.RefuseOthers(Func<TContext, TState, ISignal, string> reason)`
  (`source/timewarp-ramani/state-machine-builder.refusals.cs`, Design holds the decisions). A second
  call throws `InvalidOperationException`; Build lowers it into the new
  `StateMachineDefinition.RefuseOthers` (Delegate?).
- **Factory signature.** `(context, state, signal)`. `state` is the innermost active state; in an
  orthogonal machine it is the first active leaf in configuration order. Rejected: passing
  `MachineConfiguration` (string state names a host would parse back to `TState`).
- **Dispatch.** Flat/hierarchical and orthogonal Dispatch call `MachineRefusalReason(...)` after
  `DefaultRefusalOf` (state-level RefuseOthers still wins), via the existing `Refuse` helper, so the
  outcome is `Refused`, `SignalRefused` fires, the step reason and journal row are a refusal. With it
  the Ignored path (OnUnhandled, SignalIgnored) is not emitted at all. `HasRefusals` includes it, so
  Dispatch returns the outcome.
- **Generator.** `(StateMachineBuilder, "RefuseOthers")` is read like the state-level one; a second one
  is SM023. `IsDecided` returns true for every pair when present (SM027/SM028 satisfied). SM029's message
  is now `RefuseOthers on {1} ... so {2}`; state-level text is unchanged, machine-wide text says the
  proof is "satisfied for every state by this machine-wide fallback, not by per-state decisions". New
  **SM031** (Warning, AnalyzerReleases.Unshipped.md): machine-wide RefuseOthers beside an implemented
  `OnUnhandled`, reported at the hook by the locator (it has the type symbol).
- **Hash.** Machine-level `"refuseOthers"` member only when present. All 8 example snapshot
  `DefinitionHash` constants are unchanged (only the new `MachineRefusesOthers => false;` line moved
  in the snapshots).
- **Queries/diagrams.** `MachineRefusesOthers` static property on every generated machine;
  `SignalsHandledIn`, `SignalsRefusedIn`, `RefusesOthers(state)` unchanged (no synthesized per-state
  rows). Mermaid and Pele draw one `note left of <initial state>` with `«machine» others / refuse`.
- **Docs.** New "Machine-wide `.RefuseOthers(reasonFactory)`" section in
  `documentation/refusals-and-exhaustiveness.md` (order, result, factory, outside-universe, SM023,
  SM031, hash, and "Exhaustiveness becomes vacuous"); queries/diagrams, decided-pair list, suppression
  paragraph (suppression is only for hosts that accept discards) and diagnostics table updated.
- **Version.** `source/Directory.Build.props` 1.0.0-beta.20 -> 1.0.0-beta.21 so the post-merge release
  carries the API for ganda task 566.
- **Boy-scout.** The orthogonal emitter wrote an empty `switch (row) {}` (CS1522) for a machine with
  no rows; it now writes an empty body. `ganda repo audit --fix` recreated the gitignored
  `.vscode/settings.json` (vscode-window-icon advisory); nothing tracked changed.

### Tests

- `tests/timewarp-ramani-tests/uml-conformance/machine-refusal.cs` (+ machines file): full miss refused
  with the innermost state, state-level precedence, transitions/deferrals first (released deferred
  signal refused in the new state), outside-universe signal, exhaustive machine decided only by the
  fallback (method-group factory), orthogonal first-leaf state, machine-level query/Mermaid surface,
  builder lowering and duplicate-call throw. OnUnhandled is implemented (SM031 pragma) and asserted
  never to run.
- `generator/ramani-generator.exhaustive-diagnostics.cs`: SM027/SM028 satisfied, SM029 once with the
  fallback wording, SM023 on a second call, SM031 beside OnUnhandled (and absent without it), hash
  covers the factory and its body.
- `timewarp-ramani-pele-tests/adapter/statement-writer.cs`: one machine-level note, state-level line kept.
- `RAMANI_REQUIRE_MERMAID=1 ./bin/dev test`: 704/704 passed (Mermaid parse of every emitted diagram,
  the new machines included). `ganda repo audit`: passes all checks.

### How to validate

Smoke:

```bash
npm ci --prefix tests/mermaid-parse
RAMANI_REQUIRE_MERMAID=1 ./bin/dev test
ganda repo audit
```

Expect:

- Test run summary `failed: 0` (704 tests), including `MachineRefusal_Given_` (8 tests),
  `ExhaustiveDiagnostics_Given_.MachineWideRefuseOthers_*` and `DefinitionHash_Should_CoverTheMachineWideRefuseOthersOnlyWhenPresent`,
  and `MermaidParse_Given_.EveryEmittedDiagram_Should_ParseWithMermaid`.
- No `warning SM0xx` or `warning CS1522` in the build output.
- `git diff master -- tests/timewarp-ramani-tests/generator/snapshots | grep DefinitionHash` prints nothing.
- `ganda repo audit` ends with "Repository passes all audit checks."

### Review

- Round 1. Roster: general. Effort: 3 (by-diff, 1066 lines; turn cap 200).
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. No findings.
- Disposition: clean (`review/disposition.md`). The implementer restatement matches the original task and the 2026-11-07 additions. No misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- Check: `RAMANI_REQUIRE_MERMAID=1 ./bin/dev test -q` completed successfully in the review session. Snapshot `DefinitionHash` lines are unchanged versus the merge-base.

## Session

- Created: ce78d74c-d916-4e0c-8c43-5fcc55be4ed1 (2026-11-07)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6962db3e-fb93-4af5-9044-b16492033bdf, max-turns 500, Done — 2026-11-07T10:57:16Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b5a8-7d6a-7162-801b-900764454390, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-07T11:08:55Z

## Session

- Amended: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), review with Steve
- Implemented: ganda task work implement oracle (2026-11-07); results under ## Results.
- Review oracle: Grok session 01a1b5a8-7d6a-7162-801b-900764454390 (2026-11-07); effort 3, roster general; disposition clean. Artifacts under `review/`.

## Review

- Round 1: Done

## Notes

- Filed from ganda task 566 (Ramani 1.0.0-beta.20 bump). Steve, 2026-11-07: "we control ramani. If you want the machine-wide refuse others, then file the task on ramani."
