# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: aec4820e9bc17bd62061fafe179ef1828c869c21..5f2269e4d10fdbda56fc73c9c411ab84d8c22dd6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:85

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block now always clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. HasEnteredState is deleted. Tests in failed-step.cs cover a failed Start and a retry for flat, composite, orthogonal and do-activity machines.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. FailedCompletion_Should_NotRelaunchFinishedActivity asserts one activity start and a faulted Completion.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure. ProcessPumpItem faults every kept waiter when nobody awaits and the pump stops. WaitedFailure_Should_DrainRetainedWaiters and PostedFailure_Should_FaultRetainedWaiters cover both cases.

### M4 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415 and kept through merge 0e422ec: each named place now says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. The Data["ReleasedSignal"] key is documented, and the invariant and fault tests assert the new message text.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-ramani-tests/machine/failed-step.cs:125

Opportunity. The submachine rollback had no test. Fixed in 6ae2415: Submachine_Should_RestoreAfterHostExit fails the step after the host left the submachine, sends an ignored signal, restores a new machine from the reported configuration, and checks that the submachine takes a signal on both machines.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:308

Opportunity. A shape-specific abort branch was obsolete. Fixed in 6ae2415: EmitSubmachineCatchFinally always emits AbortStep() and its isPump parameter is deleted.

### M7 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs:163

Violation, constructed. A signal posted while Start is failing can be dispatched on an unstarted do-activity machine. Trigger (constructed): the initial state starts a do-activity that calls Send on its own machine from the activity thread, and then a later entry or the observer throws during Start. IsStarted is still true when the signal is posted, so the mailbox accepts it. After the rollback, ProcessPumpItem dispatches it with State = default and a null context. No org machine found has this setup: the Amuru json-rpc-session machine sends from an activity, but its initial state Idle has no do-activity and it sets no observer. Impact: a behavior can run with a null context and stop the pump, so a retried Start has a dead mailbox. Fix: in ProcessPumpItem, refuse a host signal when IsStarted is false, faulting its waiter without failing the pump. Recurrence: a do-activity test that posts from the activity before a throwing observer ends Start. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta since round 1: fix commit 6ae2415, merge 0e422ec, the emitted snapshots, the changed tests and the updated Results. I traced each round 1 finding through the generator and the emitted code of the oracle-run and worktree-gc machines.

Failed Start: the reset covers every slot the emitter creates. AbortStep clears the pools, a late activity end is dropped because its activation is 0, and failures after the Started step stay with the per-signal checkpoint.

Drain loop: it terminates, because each pass consumes at least one kept signal and a re-parked release is not retried until the kept signals have run. The first exception is preserved, and Completion is still set when a kept signal reaches a final state.

Mailbox constructor: only tests call the two-argument overload in this repository, so I checked whether it should be deleted. It has a real caller. TimeWarp.Amuru ships a generated do-activity machine compiled against Ramani beta.36, and ganda references both packages, so removing the overload would break that compiled code at run time. I raised no finding.

Merge: the conflict resolutions in the observer Design and the refusals page keep the intent of both sides, and the merge changed only a comment in the generator.

The restatement matches the task and the card's 'Done when' cases have tests. One constructed nit (M7) is recorded as wontfix. Recorded gates cover the fix; the runs after the merge were filtered, so the full suite rests on CI.
