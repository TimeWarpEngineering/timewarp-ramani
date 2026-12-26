# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: e670a849fb50a45aad4e507eca375011f80d3df2..9e1efa6cc0b949ee589c3ef9b5ce99c74d14cdbe
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:85

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. No emitter changed since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. No emitter changed since round 3.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure, and ProcessPumpItem faults every kept waiter when the pump stops. No emitter changed since round 3.

### M4 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415: each named place says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. None of these texts changed since round 3.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/machine/failed-step.cs:125

Opportunity. The submachine rollback had no test. Fixed in 6ae2415: Submachine_Should_RestoreAfterHostExit fails the step after the host left the submachine, sends an ignored signal, restores a new machine from the reported configuration, and checks that the submachine takes a signal on both machines.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:308

Opportunity. A shape-specific abort branch was obsolete. Fixed in 6ae2415: EmitSubmachineCatchFinally always emits AbortStep() and its isPump parameter is deleted.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs:163

Violation, constructed. A signal posted while Start is failing can be dispatched on an unstarted do-activity machine. Trigger (constructed): the initial state starts a do-activity that calls Send on its own machine from the activity thread, and then a later entry or the observer throws during Start. No org machine was found with this setup. Impact: a behavior can run with a null context and stop the pump, so a retried Start has a dead mailbox. Fix: in ProcessPumpItem, refuse a host signal when IsStarted is false, faulting its waiter without failing the pump. Recurrence: a do-activity test that posts from the activity before a throwing observer ends Start. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta since round 3 (7561785 to 9e1efa6): the test commit 57ef521 plus kanban commits. The only product-tree change is the expected field declaration at ramani-generator.submachine-diagnostics.cs:141.

Anti-weakening check: the new expectation is as strict as the old one, an exact declaration string without `readonly`. It matches EmitSubmachineFields (machine-emitter.submachine-states.cs:49) and the stacked-task-set snapshot. The field has to be assignable because the failed-Start reset (machine-emitter.pump.cs:102) and the step rollback (machine-emitter.rollback.cs:83) both assign a new submachine. The commit subject and work.md state the reason, so the exception for a deliberate contract change applies.

CI evidence: the failed log of run 52010898526 shows one failing test of 1032, the one this commit corrects. The recorded gates cover the fix with a build, the 26 tests of the affected class and an audit. No CI run exists yet for 57ef521 or 9e1efa6.

Mergeability: a read-only merge-tree of 9e1efa6 with origin/master a8ed36d is clean. The pushed head 57ef521 conflicts only in this task's work.md, which explains the conflict GitHub reports.

The restatement matches the task; its added line only describes this fix pass. No new finding.
