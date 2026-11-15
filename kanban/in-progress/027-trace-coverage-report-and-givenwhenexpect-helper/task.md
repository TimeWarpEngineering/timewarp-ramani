# Trace coverage report and given/when/expect helper

## Description

Add a trace coverage (conformance) report to Ramani, inspired by Specter's given/when/expect scenarios (https://github.com/devagrawal09/specter). Report declared transitions and refusals that no trace exercises, and trace steps that match no declared transition. Complements `.Exhaustive()`. Source: Akili eval evaluations/2026-11-12-specter.md, https://github.com/TimeWarpEngineering/timewarp-intel/pull/125; Busara verdict D GREEN with B (REWORK) and M (GREEN) folded in.

## Requirements

- Coverage report: unexercised declared transitions/refusals; trace steps matching no declaration.
- Run it over the existing example machines (TaskPhase, HumanMerge, ReviewLoop and the rest) and record findings.
- Failure assumption to test: example machines have transitions no trace exercises. If the report finds no gaps, keep only the helper decision and skip further work.
- Thin given/when/expect helper over existing trace files ONLY where it measurably shortens them.
- Add one sentence to test docs: checks cover declared traces, not every possible history.

## Goal (implementer restatement)

Give Ramani a way to say which parts of a machine's declaration the trace tests actually exercise.
A `TraceCoverage` collector watches the steps of machines run by traces, explains each step against
the built `StateMachineDefinition` (which declared transition or refusal produced it), and reports:

- declared transitions no observed step took;
- declared refusals (`.Refuse<T>`, state `RefuseOthers`, machine-wide `RefuseOthers`) no observed step used;
- observed steps that no declaration explains (ignored signals, or a taken/refused step the model cannot account for).

Acceptance:

1. The report exists in `TimeWarp.Ramani` with tests of its own.
2. It runs over the example machines' trace files (TaskPhase, HumanMerge, ReviewLoop, Claim, OracleRun,
   StackedTaskSet, TaskStores, TaskTransition, WorktreeGc); each machine's gaps are pinned in a test and
   recorded under Results. If no example has a gap, the failure assumption is false: keep only the helper decision.
3. A given/when/expect helper is added only where it measurably shortens trace files; otherwise the
   decision and the measurement are written down.
4. The test docs say, in one sentence, that the checks cover the declared traces, not every possible history.

## Checklist

- [x] Coverage report implemented
- [x] Run over example machines, findings noted
- [x] Helper added only where it removes boilerplate (or noted as not needed)
- [x] Verification-limits sentence in test docs

## Session

- Created: 3731983 (2026-11-12)
- 2026-11-16 implementer (claude, ganda task work): implemented `TraceCoverage` in `TimeWarp.Ramani`, ran it over all nine example trace files, pinned each report, wrote `documentation/trace-coverage.md`.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T20:28:53Z
- Reviewer: grok, session `01a1e0e6-2621-7ce1-b7dd-3cf0fd62f473` (2026-11-16), effort 3, roster general, round 1
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e0e6-2621-7ce1-b7dd-3cf0fd62f473, max-turns 200, artifacts general.md, merged.md — 2026-11-15T20:46:07Z
- Reviewer: grok, session `01a1e0f9-aa30-7511-aba8-79b009315c9e` (2026-11-16), effort 2, roster general, round 2
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a1e0f9-aa30-7511-aba8-79b009315c9e, max-turns 120, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-11-16

## Review

- Round 1: Blocked — open M1, M2
- Round 1 fixes (implement-fix-2, claude, 2026-11-16): M1 and M2 fixed, see Results › Review round 1 fixes.
- Round 2: Done
## Notes

- Do not adopt Specter itself (runtime, editor, JSON export, persistence all KILLed).

## Results

### What changed

- `source/timewarp-ramani/trace-coverage*.cs`, `trace-coverage-report.cs`, `trace-coverage-step.cs`,
  `declared-refusal.cs`: new public `TraceCoverage` collector and `TraceCoverageReport`.
  `new TraceCoverage(definition[, submachines])`, `Observe(machine)` (chains the existing
  `StepObserver`; attach before `Start` or after `Restore`), `Record(before, step)` for journal readers,
  `Report()`, `Describe(transition)`.
- A generated machine reports (signal, outcome, configuration after), not the fired transition, so the
  collector **infers** the transition by searching the definition from the before-configuration to the
  after-configuration (completions, choice/junction, history slots, composite entry, invariant-violation
  handlers before or after the signal, doActivity completion/fault, submachine exit points). No generator
  change. Guards are not evaluated, so the report separates *not exercised* from *not proven* and lists
  *ambiguous* steps instead of guessing.
- Report lists: unexercised transitions, unproven transitions, unexercised refusals
  (`.Refuse<T>`, state `RefuseOthers`, machine-wide `RefuseOthers`), unmatched steps (ignored signals, or
  steps no declaration explains), ambiguous steps.
- Tests: `tests/timewarp-ramani-tests/coverage/trace-coverage.cs` (9 unit tests),
  `coverage/example-trace-coverage.cs` (9 pinned per-machine reports), `coverage/trace-coverage-scope.cs`
  (runs a trace class's tests under an ambient collector). The nine `machine/*.traces.cs` files gained one
  `TraceCoverageScope.Track(machine)` line at each machine creation/restore (no-op outside a coverage run).
- Docs: `documentation/trace-coverage.md` (usage, report, inference limits) linked from `readme.md`. It
  carries the verification-limits sentence: "These checks cover the declared traces, not every possible
  history" (also in the example coverage test's Purpose).

### Findings over the example machines (failure assumption confirmed: every machine has gaps)

| Machine | Not exercised | Not proven | Unmatched (ignored) | Ambiguous |
|---------|---------------|------------|---------------------|-----------|
| TaskPhase | 6 (Backlog/ToDo/Claimed/Done `--Archive-->`, `Claimed --MoveBacklog-->`, `Done --MoveInProgress-->`) | 0 | 5 (deliberate discard traces) | 0 |
| HumanMerge | 1 (`Refused --WalkReachedGate [guard]--> AwaitingHumanMerge`: no trace re-reaches the gate after a refusal) | 0 | 3 (deliberate) | 0 |
| ReviewLoop | 1 (`Reviewing.H* --> Classify`: every Resume has a remembered history, the default never runs) | 0 | 0 | 0 |
| Claim | 2 (`Free --Claim-->`, `Reserved --Steal-->`) | 7 (guarded internal rows on Claim/Steal/UpdateLocation) | 0 | 3 |
| OracleRun | 1 (`ParkedBlocked --StopRequested--> Stopped`) | 0 | 2 (Heartbeat/LivenessReport after Done) | 0 |
| StackedTaskSet | 2 (`via exit parked [guard]--> Walking`, `via exit blocked [else]--> Summarizing`) | 2 (`via exit failed` FailFast vs else, both end in Stopped) | 1 (deliberate) | 1 |
| TaskStores | 21 (most guarded `KanbanPathAdded`/`KanbanMoved`/`KanbanPathRemoved` targets, most `WorktreeRemoved`/`PrOpened` rows of the worktree region) | 0 | 1 (`KanbanPathAdded` of a folder already held) | 0 |
| TaskTransition | 16 (traces restore mid-machine; the Backlog/ToDo/Claimed moves and most Done rows never run here) | 0 | 5 (deliberate refusals by discard) | 0 |
| WorktreeGc | 0 | 3 (`Releasing` path-present vs else completions: both reach Collected) | 2 (deliberate) | 0 |

Gaps were spot-checked against the trace files (e.g. no Claim trace sends `Claim` from Free; ReviewLoop's
T2 resumes into the remembered `Classify`). Not covered: `TaskWorkMachine` on its own (it only runs as
StackedTaskSet's submachine; its definition is used to disambiguate the host's exits) and the Taratibu
journal traces. Closing the gaps (new traces) is follow-up work, not part of this task.

### Helper decision: not needed

Measured over the nine trace files (2,290 lines, 100 tests): six already define a 4–7 line local
`Step(machine, signal, expected…)` that does when+expect in one call (115 one-line call sites); the other
three (HumanMerge, OracleRun, WorktreeGc) assert journals, logs, deferred queues, observers or async pump
steps between sends, which a given/when/expect wrapper would not remove. A shared helper would replace at
most ~30 lines of local helpers (~1.3%) and leave every call site the same length, so none was added.

### Review round 1 fixes

- M1 (`trace-coverage.explain.cs`, `Search`): a level that matched the step now ends the search only when
  it must have consumed the signal (`ConsumesSignal`): a candidate is unguarded or an `Else`, or a
  candidate's source refuses or defers the signal. A level of `.When` rows only keeps its explanations and
  the search also tries the outer levels, so an inner guarded row and a container row that reach the same
  configuration are both unproven and the step is ambiguous. Test: `GuardedSubstateRow_Should_NotHideItsContainersRow`
  on the new `GuardFallMachine` (guard false, container fires).
- M2 (`trace-coverage.credit.cs`, `CreditRefusal`): refusal credit follows the runtime order: active leaves
  in configuration order, each climbed to the root, first explicit refusal; else the first leaf chain's
  innermost `RefuseOthers`; else machine-wide. Test: `OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder`
  on the new `SplitRefusalMachine` (region a's shallow refusal answers, region b's deeper one stays unexercised).
- Both new tests failed against the round-1 code and pass now. The nine example pins did not change.
- Fixture machines: `tests/timewarp-ramani-tests/coverage/trace-coverage-machines.cs` (no suppression; the
  `SrTurn` rows keep A1 and B1 from being SM010 dead ends). Docs: `documentation/trace-coverage.md`
  guard limit now names the cross-level case.

### How to validate

- Smoke: `./bin/dev build && ./tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests --filter-class TraceCoverage_Given_`
- Expect: 18 tests pass (9 `TraceCoverage_Given_` unit tests, including `GuardedSubstateRow_Should_NotHideItsContainersRow` and `OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder`, and 9 `ExampleTraceCoverage_Given_` pinned reports); e.g. `ReviewLoop_Should_ReportItsGaps` pins exactly `transition not exercised: Reviewing.H* --> Classify`.

### Gates (round 1 fix pass, 2026-11-16)

- `./bin/dev build`: passed, 0 warnings, 0 errors.
- `./bin/dev test`: passed, 777 tests, 0 failed.
- `ganda repo audit`: passed all checks (one run, after the last product edit).

### Review disposition

- Rounds: 2. Roster: general. Round 1 effort 3 (1878 lines, whole branch). Round 2 effort 2 (334-line fix delta since `6fd0717`).
- Final counts: bug 0 open / 2 fixed / 0 wontfix; suggestion 0; nit 0.
- Disposition: clean. M1 and M2 are fixed. Round 2 raised nothing new.
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### Gates (implement pass)

- `./bin/dev build`: passed, 0 warnings, 0 errors.
- `./bin/dev test`: passed, 775 tests (interactions 33, taratibu 32, pele 30, classes 126, ramani 554), 0 failed.
- `ganda repo audit`: passed after one fix. The first run passed with one advisory warning
  (`vscode-window-icon`: `.vscode/settings.json` missing). `ganda repo audit --fix` wrote that git-ignored
  local file (nothing to commit), and the rerun passed all checks.

## Learnings

- Goal restatement checked against the original task: same deliverables (coverage report, example-machine run and recorded gaps, helper only where it measurably shortens traces, one sentence that checks cover declared traces rather than every history). No misread. The report's unproven and ambiguous lists are an inference limit on top of those three categories, stated in `documentation/trace-coverage.md`.
- Round 2 rechecked that restatement against the original requirements and against the fix delta. Still no misread. The fix stays inside the inference limit the restatement already named.
