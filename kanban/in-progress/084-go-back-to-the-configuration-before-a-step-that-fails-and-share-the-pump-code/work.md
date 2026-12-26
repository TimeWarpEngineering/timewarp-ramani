## Session

- Implementation: 3101775 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:18:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 77632e26-c140-43f4-a589-1ef6f1270060, max-turns 200, artifacts verdict.json — 2026-12-26T20:22:01Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:28:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:32:28Z
- Conflict: verify found origin/master (d21798ade) conflicting in source/timewarp-ramani/i-machine-step-observer.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-26T20:28:57Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:22:25Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T21:34:18Z

## Goal (implementer restatement)

- Fix pass 4 addresses CI run 52010898526, where Clean_Should_GenerateBothMachinesAndCompile expected a readonly child field.

- Go back to the configuration before a step that fails, and share the pump code
- When a step fails, the machine goes back to the configuration it had before the step.
- **RR-x-01:** After a failed step, a machine can report a configuration that its own `Restore` refuses, and the journal stores it.
- **RR-machine-emit-01:** An orthogonal machine loses a region when a transition effect throws.
- **RR-machine-emit-05:** Evidence gap: a failing released signal takes the caller's own signal with it.
- **RR-machine-emit-07:** The run-to-completion pump is emitted by two parallel copies.
- **If yes:** put the starting configuration back when a step fails.
  - Restart a do-activity that the exit stopped.
  - Keep queued signals that did not come from the failed step.
- **Last step, either way:** share the pump code that does not depend on the machine's shape.
- **Done when:** for flat, composite and orthogonal machines, a test fails a step, sends an ignored signal, and restores from the reported configuration.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Done
- Round 3: Done
- Round 4: Done
## Notes

The current emitters still moved State to the parent, cleared orthogonal slots before effects and cleared the pool on failure. Restore checks the full path and the journal writes the reported configuration. Fixing the emitter keeps those checks intact. The decision selects the rollback branch of the spec.

Rollback covers machine configuration and history. Effects on the context and external systems remain visible. A released signal that already began its effect stays consumed. The original exception carries the released signal in Data["ReleasedSignal"]. Earlier sends run on the next synchronous drain. An awaited mailbox drain settles retained waiters before reporting its first error. A stopped mailbox faults them.

### Fix pass 2

- M1 resets failed startup, including partial regions, history, child slots and activities. Dispatch after a successful Started notification retains its own checkpoint.
- M2 aborts newly created activations on activity-end failure without restarting finished work.
- M3 passes waiter presence through a MachineMailbox constructor overload. Existing two-argument callbacks remain supported.
- M4 updates the public exceptions, design notes and failure documentation, including `Data["ReleasedSignal"]`.
- M5 exercises host exit, observer failure, ignored signal, restore and child dispatch on both instances.
- M6 uses AbortStep for every submachine catch.

## Results

Generated machines now restore the configuration from the start of a failed step, including history and all active regions. A failed Start can be retried. Machines restart activities cancelled by a failed signal exit without replaying entry behaviors or relaunching finished work. Earlier queued sends survive, and their waiters fault if the mailbox stops. Flat, composite and orthogonal machines share the same pump and failure handling.

### How to validate

- Smoke — fail an effect in each shape, send an ignored signal, then restore a new machine from that step. Fail a released signal in front of a caller and fail an exit after activity cancellation.
- Expect — the restored configuration equals the one before failure, the waiting caller runs once on the next drain and the cancelled activity gets a fresh token.
### Initial implementation gates

- `./bin/dev build` passed with 91 warnings and zero errors.
- The changed C# test files lack the `#if !JARIBU_MULTI` guard. CI runs them together. Local filtered runs used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` from the build.
- `--filter-tag Machine Uml` passed 372 tests, with 219 excluded by tag. Covered files under tests/timewarp-ramani-tests follow.
  - `machine/failed-step.cs` passed all three restore cases and activity restart.
  - `uml-conformance/deferral.cs` passed release failure and caller retention checks.
  - `uml-conformance/nest-log-machine.cs` compiled and exercised the history exit.
  - `uml-conformance/orthogonal-log-machines.cs` compiled and exercised second-region failure.
  - `uml-conformance/do-activity-log-machines.cs` compiled and exercised cancellation before an effect.
- `--filter-class Emit_Given_` passed all 23 generator tests including the eight updated snapshots.
- `ganda repo audit --fix` passed 47 checks with zero failures and three advisory warnings (build-code-style, pull-request-id-token, written-paths for _Imports.cs).

### Fix pass 2 validation

- Smoke — throw during initial entry and observation, after host exit, during activity completion and in a queued step before a waiting ping.
- Expect — retry starts from empty, both children handle the ping after restore, the finished activity runs once, and the retained ping completes on an awaited drain or faults on a stopped pump.
- `./bin/dev build` passed with 92 warnings and zero errors.
- The edited test files have no `#if !JARIBU_MULTI` guard. CI runs the combined suite. Local checks used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` with each filter below in sequence.
  - `machine/failed-step.cs` — `--filter-class FailedStep_Given_` passed 9.
  - `uml-conformance/step-log-machine.cs` — flat startup and retry passed in FailedStep.
  - `uml-conformance/nest-log-machine.cs` — composite startup and retry passed in FailedStep.
  - `uml-conformance/orthogonal-log-machines.cs` — second-region startup and retry passed in FailedStep.
  - `uml-conformance/do-activity-log-machines.cs` — completion failure and activation count passed in DoActivity.
  - `uml-conformance/do-activity.cs` — `--filter-class DoActivity_Given_` passed 28.
  - `uml-conformance/state-invariant.cs` — `--filter-class StateInvariant_Given_` passed 11.
  - `uml-conformance/submachine.cs` — `--filter-class Submachine_Given_` passed 29.
  - `machine/send-step.cs` — `--filter-class SendStep_Given_` passed 16.
  - `generator/ramani-generator.emit.cs` — `--filter-class Emit_Given_` passed 23 after updating eight generated snapshots.
- `ganda repo audit --fix` passed with 46 checks passed, zero failures and four advisories (build-code-style, another live task off origin-home, pull-request-id-token and written-paths).

### Verify conflict resolution

Integrated origin/master at d21798ade. Kept the more recent task record and combined the host storage guidance with the rollback and queue rules for a throwing observer.

- Smoke — throw from OnStep during startup or a host transition, then retry startup or restore the reported step.
- Expect — the exception reaches the caller, the machine recovers its prior configuration, and observers see completed steps in order.
- `./bin/dev build` passed with 285 warnings and zero errors.
- These files lack the `#if !JARIBU_MULTI` guard. CI runs the combined suite. Local runs used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` sequentially.
  - `machine/failed-step.cs` — `--filter-class FailedStep_Given_` passed 9.
  - `machine/send-step.cs` — `--filter-class SendStep_Given_` passed 16.
  - `uml-conformance/restore.cs` — `--filter-class Restore_Given_` passed 11.
- `ganda repo audit --fix` passed 46 checks with zero failures and four advisories (build-code-style, kanban-landed for live task 085, pull-request-id-token and written-paths).

### Review disposition

- Outcome: accepted-exceptions after 4 rounds, effort 3, roster `general`. Zero findings are open. Round 3 reviewed the merge with e670a84 and round 4 reviewed the test expectation changed in 57ef521. Neither raised a new finding.
- Fixed: 4 bugs (M1 to M4), 1 suggestion (M5) and 1 nit (M6).
- Wontfix: 1 nit (M7), a constructed trigger. A signal posted from another thread while `Start` is failing can still be dispatched on the unstarted do-activity machine. No org machine has a do-activity in its initial state together with a send from that activity.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/merged.md` and `review/round-4/merged.md`.

### Resume after PR 66 conflicts

Integrated origin/master at e670a84. The shared dispatch path starts transition tracking before settling or dispatching each signal. Startup and activity completion keep their own tracking. The eight snapshots include both fired transitions and rollback.

- Smoke — observe startup, fail a step, then dispatch an ignored signal and restore the resulting configuration.
- Expect — the observer sees only the current step's fired transitions and the configuration from before the failure.
- `./bin/dev build` passed with 135 warnings and zero errors.
- The affected tests have no `#if !JARIBU_MULTI` guard. CI runs the combined suite. Sequential local checks used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests`.
- `generator/ramani-generator.emit.cs` — `--filter-class Emit_Given_` passed 23 after removing an extra BeginTransitions call from the task-work-submachine snapshot.
- `--filter-tag Machine Uml` passed 387, with 219 excluded by tag.
  - `machine/failed-step.cs` passed rollback and retry cases.
  - `uml-conformance/deferral.cs` passed queued caller retention.
  - `uml-conformance/do-activity-log-machines.cs` exercised activity cancellation.
  - `uml-conformance/do-activity.cs` passed restart and completion cases.
  - `uml-conformance/nest-log-machine.cs` exercised composite rollback.
  - `uml-conformance/orthogonal-log-machines.cs` exercised region rollback.
  - `uml-conformance/state-invariant.cs` passed invariant checks.
  - `uml-conformance/step-log-machine.cs` exercised flat rollback.
- `coverage/trace-coverage.cs` — `--filter-class TraceCoverage_Given_` passed 25 on repeat. The first run passed 24 and missed two ignored signals in the concurrent OracleRun example. Arrival order can vary against completion.
- `coverage/example-trace-coverage.cs` — `--filter-class ExampleTraceCoverage_Given_` passed 9 in isolation, including OracleRun.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Fix pass 4 validation

- `./bin/dev build` passed with 45 warnings and zero errors.
- Smoke for `generator/ramani-generator.submachine-diagnostics.cs` (no standalone guard, also run by CI) used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests --filter-class SubmachineDiagnostics_Given_`. All 26 passed. Expect both machines to compile and the parent to allow replacement of HoldSubmachine during rollback.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).
