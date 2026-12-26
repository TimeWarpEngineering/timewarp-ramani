# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1811fc55f928683520a8103756a9421f7174b86c..5b2a6e15cfcb3c885bf53ab11028357cebdb8524
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani/machine-mailbox.cs:236

Opportunity. The host-token release (RR-machine-emit-06) is the one behavior fix with no regression check; work.md says it was checked by source inspection only. Trigger (produced): a long-lived host token shared by many machines that complete or fail. If either Dispose call in Complete or Fail is later removed, every finished mailbox and its machine stay reachable from the token source, and no test fails. Impact: the leak this card fixes can return unnoticed. Fix: add tests in tests/timewarp-ramani-tests/uml-conformance/do-activity.cs, one for Complete and one for Fail. For example, keep a CancellationTokenSource alive, create a MachineMailbox in a non-inlined helper that calls ObserveHostCancellation and then completes or fails, return a WeakReference, collect, and assert that the target is gone. An internal test seam like QueuedCount is also fine. Record the run in ## Results. Recurrence: those two tests.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani/machine-mailbox.cs:50

Opportunity, documentation drift. The change makes a failed pump cancel its running activities and makes WhenIdleAsync wait for them, but the text still describes the old behavior. Trigger (produced): a Send that throws while an activity runs. The state stays active after rollback, yet its activity is cancelled and WhenIdleAsync waits for it. machine-mailbox.cs:50-52 says only activities of exited states are waited for and that an activity of an active state may run as long as its state is active. The emitted WhenIdleAsync summary at source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs:140 says the same. documentation/refusals-and-exhaustiveness.md:90 lists what happens when the pump stops and omits the cancellation. Impact: hosts and later maintainers read a wrong shutdown rule. Fix: say in those three places that a failed pump cancels the running activities and that WhenIdleAsync waits for them to unwind, then update the oracle-run snapshot for the changed summary. Recurrence: judgment only; the snapshot already pins the emitted summary.

## Reviewer summary

Round 1 review of task 072 at 5b2a6e1. All four fixes are in place and I found no behavior defect. Two small findings are open, so I am asking for a fix pass.

What I checked by reading the code:
- Restore: the state form and both snapshot forms (flat and hierarchical) share one restore tail. It now completes the pump in a final state and otherwise restarts activities.
- Deep history: the composite guard is always emitted, and its helper exists for every hierarchical machine.
- Host token: the registration is released in both Complete and Fail. The callback only sets the completion task, which runs its continuations asynchronously, so the dispose cannot deadlock.
- Failed pump: the new activity cancellation runs for exactly the failures that stop the mailbox, after rollback and before Completion faults.

Open findings:
- M1 (suggestion): the host-token release has no test. The implementer checked it by source inspection only.
- M2 (nit): the mailbox Design text, the generated WhenIdleAsync summary and one documentation paragraph do not describe the new cancellation on failure.

The implementer's goal restatement matches the task, so there is no misread to record. I ran no build, tests or audit, as instructed. The recorded results cover the build, the three affected test classes and the audit. I added a short review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
