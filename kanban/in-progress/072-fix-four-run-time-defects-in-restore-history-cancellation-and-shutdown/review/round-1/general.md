# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1811fc55f928683520a8103756a9421f7174b86c..5b2a6e15cfcb3c885bf53ab11028357cebdb8524
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani/machine-mailbox.cs:236

Opportunity. The host-token release (RR-machine-emit-06) is the one behavior fix with no regression check; work.md says it was checked by source inspection only. Trigger (produced): a long-lived host token shared by many machines that complete or fail. If either Dispose call in Complete or Fail is later removed, every finished mailbox and its machine stay reachable from the token source, and no test fails. Impact: the leak this card fixes can return unnoticed. Fix: add tests in tests/timewarp-ramani-tests/uml-conformance/do-activity.cs, one for Complete and one for Fail. For example, keep a CancellationTokenSource alive, create a MachineMailbox in a non-inlined helper that calls ObserveHostCancellation and then completes or fails, return a WeakReference, collect, and assert that the target is gone. An internal test seam like QueuedCount is also fine. Record the run in ## Results. Recurrence: those two tests.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-ramani/machine-mailbox.cs:50

Opportunity, documentation drift. The change makes a failed pump cancel its running activities and makes WhenIdleAsync wait for them, but the text still describes the old behavior. Trigger (produced): a Send that throws while an activity runs. The state stays active after rollback, yet its activity is cancelled and WhenIdleAsync waits for it. machine-mailbox.cs:50-52 says only activities of exited states are waited for and that an activity of an active state may run as long as its state is active. The emitted WhenIdleAsync summary at source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs:140 says the same. documentation/refusals-and-exhaustiveness.md:90 lists what happens when the pump stops and omits the cancellation. Impact: hosts and later maintainers read a wrong shutdown rule. Fix: say in those three places that a failed pump cancels the running activities and that WhenIdleAsync waits for them to unwind, then update the oracle-run snapshot for the changed summary. Recurrence: judgment only; the snapshot already pins the emitted summary.

## Reviewer notes

Reviewed the full diff against the task and the goal restatement, plus the code it reaches: the mailbox drain and failure path, step rollback, activity start and abort, the flat and hierarchical restore paths, history emission, the validator and submachine scope rules, the two changed snapshots, the changed tests and the recorded results.

Restore: EmitRestoreTail is the only tail for all restore forms on machines that can have activities. Orthogonal machines and submachines cannot have activities (the generator refuses them), so no restore path is missed. IsCompleted is read after State and IsStarted are set, and a final top state has no activity to resume.

Deep history: IsComposite is emitted for every hierarchy, so the unconditional guard always compiles, and a composite leaf now keeps the previous history as the shallow form does.

Host token: Complete and Fail both dispose the registration before publishing the result. The callback only calls TrySetCanceled on a source with asynchronous continuations, so waiting for it is short and cannot deadlock.

Failed pump: the abort sits in the handler for unwaited failures, which are exactly the failures that make the mailbox call Fail. It runs after rollback, so it also stops an activity that rollback restarted. The token is cancelled before Completion faults, and TrackUnwinding lets WhenIdleAsync observe the unwind. Waited failures leave the activity running, and a test now asserts that.

No test or check was weakened; the snapshot changes match the emitter changes. The restatement matches the task. The recorded results cover the build, the affected test classes and the audit, except that the host-token release has no test (M1). The surrounding text is slightly out of date (M2). No targeted command was run to check a suspected bug.
