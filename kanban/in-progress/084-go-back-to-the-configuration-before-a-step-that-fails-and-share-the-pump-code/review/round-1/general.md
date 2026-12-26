# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8c9983bd0012cef39e2912913b4c7554b85e491e..aec4820e9bc17bd62061fafe179ef1828c869c21
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.lifecycle.cs:106

Violation. A failed Start is not rolled back, so RR-x-01 remains for the initial step. Trigger (produced): the entry behavior of a composite initial state, or of a substate or region entered after it, throws during Start; an observer that throws on the Started step does the same. Enter_<Composite> sets State (or its region slot) before the entry behavior runs. The `catch when (starting)` block only calls AbortStep, and it resets IsStarted only for machines with invariants where HasEnteredState is false. Impact: IsStarted stays true and MachineConfiguration reports a composite without a substate, or only some of the regions. The next ignored signal reports that configuration, the journal stores it, and Restore refuses it. Calling Start again throws 'already started'. The configuration before Start is the empty one, so the card's decision requires going back to not started. Orthogonal Start has the same gap at machine-emitter.orthogonal.cs:157. Fix: when a failure happens while starting, always put the machine back to not started: IsStarted = false, clear ActiveIn, history and submachine slots, abort any do-activity that was started, and drop the HasEnteredState condition. Recurrence: add tests to failed-step.cs that fail an entry during Start for flat, composite and orthogonal machines, then assert an empty configuration and a successful second Start.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:97

Violation. A do-activity that has already ended is launched again when the step handling its end fails. Trigger (produced): the activity completes or faults, its completion or fault transition exits the state, and then the effect, the next entry or the observer throws. DispatchActivityEnd sets <X>Activation = 0 and the exit sets <X>Cancellation = null, so the `isActivityEnd` condition is true and Start<X>Activity runs. Impact: an activity end has no waiter, so MachineMailbox.Drain always calls Fail and the pump stops for good. The relaunched activity repeats its external work, its end is dropped, and only HostCancellation can stop it. In the oracle-run snapshot (oracle-run-machine.verified.txt:505-511) this starts the Implementing oracle a second time. It also contradicts this file's Design ('A posted end consumes the activation even without an exit') and the card, which restarts only an activity that the exit stopped. Fix: in StepActivityEnd rollback never start an activity; only abort activations created by the failed step. Recurrence: a do-activity test whose completion effect throws, asserting that Completion faults and the activity ran once.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:387

Violation. On a do-activity machine, signals kept after a failed step can be stranded and their SendAsync tasks can hang. Trigger (produced): one behavior queues Send(B) and then SendAsync(C), and B's step throws. AbortStep(keep) now keeps C, with its waiter, in the machine's EventPool, and the exception leaves ProcessPumpItem. Nothing schedules another drain, because MachineMailbox sees only its own two lanes. Impact: if the outer signal was awaited, C waits until some unrelated item arrives. If it was posted with Send, or was an activity end, the pump stops: MachineMailbox.Fail faults only mailbox items, so C's task never completes. WhenIdleAsync reports idle in both cases. Before this change the AbortStep call in ProcessPumpItem faulted every queued waiter. Fix: when the pump keeps running, drain the retained signals after the failure and still report the first exception to its caller. When the pump stops, fault every retained waiter with the 'stopped after a step failed' exception. Recurrence: two do-activity tests with a behavior that queues a throwing signal followed by a SendAsync signal, one with an awaited outer signal and one with a posted outer signal, each asserting that the SendAsync task finishes within the timeout.

### M4 — Severity: bug — Status: open

- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages and Design regions still state the old failure contract. Trigger (produced): any unhandled invariant violation or do-activity fault. Impact: MachineInvariantViolatedException and MachineDoActivityFaultedException (machine-do-activity-faulted-exception.cs:32) tell the operator 'Nothing is rolled back', although the generated machine now restores its configuration. The same stale statement, or 'the event pool is cleared', is in: the Design of both exception files; do-activity-faulted.cs:13; i-machine-step-observer.cs:8; ignored-signal.cs:11; state-builder.do-activity.cs:49; state-builder.deferral-invariants-completion.cs:60-61, which lists 'throw and roll back' as rejected; machine-emitter.cs:43-45 ('the pool is cleared', 'State is the last state entered'); machine-emitter.fire.cs:24; and the comment emitted from machine-emitter.invariants.cs:35. The test Design in do-activity.cs:70 and state-invariant.cs:36 says it too. documentation/refusals-and-exhaustiveness.md:83-86 says a signal queued in the same drain is dropped and its task faults, which is now true only for signals the failed step queued. Fix: state the new contract in each place: the machine's configuration and history go back, effects on the context and external systems stay, only the failed step's own signals are dropped, and older queued signals run on the next drain. Record in the state-builder Design that this decision replaces the rejected one. Document the Data["ReleasedSignal"] key on the same documentation page. Recurrence: assert the new message text in the existing invariant and fault tests.

### M5 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:86

Opportunity. The submachine rollback has no test. Trigger (produced): a machine with an active submachine, such as stacked-task-set, takes a signal that changes or exits the submachine, and then the containing machine's effect throws. The rollback replaces the submachine instance and calls RestoreAsSubmachine with the saved configuration. The recorded results and failed-step.cs cover flat, composite, orthogonal and do-activity machines only, and the existing submachine failure test (submachine.cs:206) checks only the exception. Impact: a regression in this path would leave the containing machine reporting a submachine configuration that Restore refuses, and no test would fail. Fix: add a case to failed-step.cs that uses HostLogMachine: fail a transition after the submachine was exited, send an ignored signal, restore a new machine from the reported configuration, and check that the submachine still takes a signal. Recurrence: that test.

### M6 — Severity: nit — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.submachine-protocol.cs:312

Opportunity. The branch `isPump ? "AbortStep();" : "EventPool.Clear();"` is obsolete. Trigger: every machine now gets AbortStep from the shared EmitPumpSend, and AbortStep() with keep = 0 clears the pool. Impact: a leftover shape-specific copy of the abort logic that this card set out to share (RR-machine-emit-07). Fix: always emit AbortStep(); and delete the isPump parameter of EmitSubmachineCatchFinally with its two arguments. Recurrence: none needed once there is a single path.

## Reviewer notes

I reviewed the generator diff, the emitted snapshots (oracle-run, task-work, stacked-task-set and task-stores), MachineMailbox, MachineJournal, the test changes, the public exception types and the recorded results.

Plan alignment: the implementer restatement matches the card and follows its 'if yes' branch. For signal steps, the checkpoint and rollback cover the state, region slots, history, the active submachine and the composite do-activity flag. The queue boundary is correct for both the plain and the deferring pool: signals queued by the failed step are dropped, older ones keep their order, and undispatched released signals return to the deferred queue. A failing released signal is named in the exception's Data and no longer takes the caller's signal with it. RR-machine-emit-01 and RR-machine-emit-05 are resolved. RR-machine-emit-07 is resolved except for one leftover branch (M6).

The defects are at the edges of that design. Start has no rollback (M1). The activity-end rollback restarts work that had already ended, just before the pump stops (M2). Keeping older signals was not carried through to the mailbox, so their waiters can hang (M3). The published contract text still describes the old behavior (M4). The submachine rollback is untested (M5).

The edits to deferral.cs do not weaken the tests: they follow the stated decision that the waiting caller's signal is kept, and they add outcome checks. There are no new project or package edges. The added per-step cost is a clone of the region array, or a configuration snapshot while a submachine is active, and rollback needs both. The findings come from reading the code; I ran no gate or targeted command.
