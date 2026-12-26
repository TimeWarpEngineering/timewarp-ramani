# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: aec4820e9bc17bd62061fafe179ef1828c869c21..5f2269e4d10fdbda56fc73c9c411ab84d8c22dd6
- Round: 2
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

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block now always clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. HasEnteredState is deleted. Tests in failed-step.cs cover a failed Start and a retry for flat, composite, orthogonal and do-activity machines.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. FailedCompletion_Should_NotRelaunchFinishedActivity asserts one activity start and a faulted Completion.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure. ProcessPumpItem faults every kept waiter when nobody awaits and the pump stops. WaitedFailure_Should_DrainRetainedWaiters and PostedFailure_Should_FaultRetainedWaiters cover both cases.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415 and kept through merge 0e422ec: each named place now says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. The Data["ReleasedSignal"] key is documented, and the invariant and fault tests assert the new message text.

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

Violation, constructed. A signal posted while Start is failing can be dispatched on an unstarted do-activity machine. Trigger (constructed): the initial state starts a do-activity that calls Send on its own machine from the activity thread, and then a later entry or the observer throws during Start. IsStarted is still true when the signal is posted, so the mailbox accepts it. After the rollback, ProcessPumpItem dispatches it with State = default and a null context. No org machine found has this setup: the Amuru json-rpc-session machine sends from an activity, but its initial state Idle has no do-activity and it sets no observer. Impact: a behavior can run with a null context and stop the pump, so a retried Start has a dead mailbox. Fix: in ProcessPumpItem, refuse a host signal when IsStarted is false, faulting its waiter without failing the pump. Recurrence: a do-activity test that posts from the activity before a throwing observer ends Start. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 reviewed the changes since round 1: fix commit 6ae2415 and merge commit 0e422ec, at head 5f2269e. All six round 1 findings (M1 to M6) are fixed, and no finding is open.

- M1: a failed Start now returns the machine to not started, with an empty configuration. History, region slots, submachines and activities are reset, and Start can be called again.
- M2: a failed activity-end step no longer starts the finished activity a second time.
- M3: an awaited drain runs the kept signals before it reports the first failure. When the pump stops, every kept waiter faults.
- M4: the exception messages, Design regions and documentation page now state the rollback contract. A search found no leftover 'nothing is rolled back' text.
- M5: a new test covers rollback after the submachine was exited, including restore and a signal on both machines.
- M6: the leftover shape-specific abort branch is gone.

I recorded one new nit, M7, as wontfix. If Start fails on a do-activity machine while another thread is posting a signal, that signal can still be dispatched on the unstarted machine. The trigger is constructed: I found no org machine with that setup.

The conflict resolution with origin/master is correct. It keeps the master wording on host storage and the rollback rules from this task. The restatement matches the task, so I recorded no misread.

I ran no build, tests, audit or targeted command. The conclusions come from the source, the emitted snapshots, the new tests and the recorded results. After the final merge, the implementer re-ran the build, the audit and 36 filtered tests, not the full suite, so CI still has to confirm that. The branch was 2 kanban-only commits behind master by the local refs. I added a review disposition section to Results in work.md and left it unstaged for the host.
