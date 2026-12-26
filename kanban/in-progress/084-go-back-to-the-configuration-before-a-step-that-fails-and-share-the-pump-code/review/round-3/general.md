# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e670a849fb50a45aad4e507eca375011f80d3df2..7561785b269408d9affe5d4689b1061244b692f5
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:85

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. Still in place after merge 929b00c, which adds BeginTransitions and the initial row inside the same try block.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. Unchanged by merge 929b00c.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure, and ProcessPumpItem faults every kept waiter when the pump stops. Unchanged by merge 929b00c.

### M4 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415: each named place says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. Merge 929b00c does not revert any of these texts.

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

Reviewed the delta since round 2, which is merge 929b00c plus kanban commits, by comparing the committed merge with a fresh automatic merge of its two parents. Outside the kitchen, the hand resolution touches only the lifecycle, orthogonal-pump and pump emitters and the eight snapshots.

Transition tracing: every NotifyStep call follows a BeginTransitions call in the same step, for Start (flat and orthogonal), dispatched signals and activity ends. Master's two extra call sites were in the flat and orthogonal pump copies this task deleted, and the shared DispatchPooled now covers both. BeginTransitions creates a new list, so rows from a failed step cannot reach a later step. Rollback itself records no rows.

Trace coverage: the coverage observer calls the next observer before it records, and it is only called when a step reaches NotifyStep. A step whose behavior throws, or whose next observer throws, is therefore not credited.

Snapshots: each has one BeginTransitions call for Start and one for dispatch, plus one for the activity end in oracle-run. No conflict markers remain.

Timing-dependent coverage test: the first-run failure in the record depends on thread timing in the ManyProducers trace. The branch does not change that trace or the coverage tests, so I raised no finding.

The restatement matches the task, and the recorded gates cover the merge. No new finding.
