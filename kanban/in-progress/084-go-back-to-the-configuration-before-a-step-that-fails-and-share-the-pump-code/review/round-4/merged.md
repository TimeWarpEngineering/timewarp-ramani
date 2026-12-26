# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: e670a849fb50a45aad4e507eca375011f80d3df2..9e1efa6cc0b949ee589c3ef9b5ce99c74d14cdbe
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:85

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. No emitter changed since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. No emitter changed since round 3.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure, and ProcessPumpItem faults every kept waiter when the pump stops. No emitter changed since round 3.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415: each named place says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. None of these texts changed since round 3.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-tests/machine/failed-step.cs:125

Opportunity. The submachine rollback had no test. Fixed in 6ae2415: Submachine_Should_RestoreAfterHostExit fails the step after the host left the submachine, sends an ignored signal, restores a new machine from the reported configuration, and checks that the submachine takes a signal on both machines.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:308

Opportunity. A shape-specific abort branch was obsolete. Fixed in 6ae2415: EmitSubmachineCatchFinally always emits AbortStep() and its isPump parameter is deleted.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs:163

Violation, constructed. A signal posted while Start is failing can be dispatched on an unstarted do-activity machine. Trigger (constructed): the initial state starts a do-activity that calls Send on its own machine from the activity thread, and then a later entry or the observer throws during Start. No org machine was found with this setup. Impact: a behavior can run with a null context and stop the pump, so a retried Start has a dead mailbox. Fix: in ProcessPumpItem, refuse a host signal when IsStarted is false, faulting its waiter without failing the pump. Recurrence: a do-activity test that posts from the activity before a throwing observer ends Start. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 4 reviewed the changes since round 3, at head 9e1efa6. The only code change is one line in a test (commit 57ef521). I found no new problems: M1 to M6 stay fixed, M7 stays wontfix, and no finding is open.

CI run 52010898526 failed on a single test out of 1032, Clean_Should_GenerateBothMachinesAndCompile. That test expected the generated HoldSubmachine field to be readonly. This task made the field replaceable on purpose, because going back after a failed step or a failed Start puts a new submachine in it. The test now expects the field without readonly, which is what the generator emits. The commit and work.md say why, so this is a stated contract change and not a weakened check. A search found no other place that still expects the readonly field.

The restatement still matches the task, so I recorded no misread.

I ran no build, tests, audit or targeted command. The implementer's record for this fix shows a build with zero errors, all 26 SubmachineDiagnostics tests passing and a passing audit.

Before merging:
- **CI is not confirmed:** no CI run exists yet for the fix. The last run is the failed one on 5b8a1ef.
- **PR 66 shows a merge conflict:** GitHub still has the PR at 57ef521, which conflicts with master only in this task's work.md. The local head 9e1efa6 merges cleanly with master a8ed36d, so pushing the current branch should clear it, as long as the kitchen on master stays in step with the branch.
- **Possible flaky test:** the OracleRun trace-coverage test noted in round 3 depends on thread timing and could still fail CI now and then. It did not fail in the last run.

I updated the review disposition in work.md to cover round 4 and left it unstaged for the host.
