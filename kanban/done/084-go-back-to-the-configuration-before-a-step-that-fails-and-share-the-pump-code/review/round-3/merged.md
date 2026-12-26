# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e670a849fb50a45aad4e507eca375011f80d3df2..7561785b269408d9affe5d4689b1061244b692f5
- Round: 3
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

Violation. A failed Start was not rolled back, so a composite or orthogonal machine could report a configuration its own Restore refuses. Fixed in 6ae2415: the shared `catch when (starting)` block clears IsStarted, the context, State or ActiveIn, history, submachine slots and activities. Still in place after merge 929b00c, which adds BeginTransitions and the initial row inside the same try block.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:98

Violation. A do-activity that had already ended was launched again when the step handling its end failed. Fixed in 6ae2415: rollback of an activity-end step only aborts activations the failed step created and never starts one. Unchanged by merge 929b00c.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.rollback.cs:131

Violation. Signals kept after a failed step on a do-activity machine could be stranded and their SendAsync tasks could hang. Fixed in 6ae2415: DrainSignals keeps draining for an awaited caller and then rethrows the first failure, and ProcessPumpItem faults every kept waiter when the pump stops. Unchanged by merge 929b00c.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani/machine-invariant-violated-exception.cs:48

Violation. Public exception messages, Design regions and the documentation page stated the old failure contract. Fixed in 6ae2415: each named place says configuration and history are restored, context and external effects remain, and only the failed step's sends are dropped. Merge 929b00c does not revert any of these texts.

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

Round 3 reviewed the changes since round 2: merge commit 929b00c, which brings in origin/master at e670a84, at head 7561785. I found no new problems. M1 to M6 stay fixed and M7 stays wontfix, so no finding is open.

Master had added tracing of fired transitions to the same pump code this task had consolidated. The conflicts were in three emitter files and the eight generated snapshots, and they are resolved correctly:
- The shared dispatch method now starts a fresh transition list for every signal, inside the rollback block.
- Startup and activity-end steps each start their own list.
- The old duplicate pump copies that master had edited are gone.
- A failed step reports nothing to the observer, and its partial list is replaced when the next step begins.

The task's restatement matches the original card, so I recorded no misread.

I ran no build, tests, audit or targeted command. The implementer's record after the merge shows a passing build with zero errors, 23 emitter tests, 387 Machine and Uml tests, 25 trace-coverage tests on a second run, 9 example coverage tests and a passing audit.

Two things to know:
- **Timing-dependent test:** the first trace-coverage run missed two ignored signals in the OracleRun example. From reading the code, that report needs signals still queued when the machine finishes, which depends on thread timing in the ManyProducers stress trace. This branch does not change that trace or the coverage tests. It could fail CI now and then and deserves its own follow-up task.
- **CI:** the check on PR 66 was still running when I looked, so it is not confirmed green.

I updated the review disposition in work.md and left it unstaged for the host.
