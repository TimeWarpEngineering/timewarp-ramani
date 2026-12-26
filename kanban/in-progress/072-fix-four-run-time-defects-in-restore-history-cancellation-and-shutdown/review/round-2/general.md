# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5b2a6e15cfcb3c885bf53ab11028357cebdb8524..33e9dfb03e71ee8ceac99f26b76831159945d81a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani/machine-mailbox.cs:235

Opportunity. The host-token release (RR-machine-emit-06) had no regression check, so the leak could return unnoticed if either Dispose call were removed. Fixed in c5503a9: tests/timewarp-ramani-tests/uml-conformance/machine-mailbox.cs has one test for Complete and one for a failed pump. Each captures the original registration while the host token stays alive, and asserts that Unregister returns false after shutdown, which holds only if the mailbox already removed it. The registration is exposed as an internal property with a private setter. work.md records the run as 2/2 passed.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani/machine-mailbox.cs:50

Opportunity, documentation drift. The idle and failure text did not say that a failed pump cancels its running activities and that WhenIdleAsync waits for them. Fixed in c5503a9: the mailbox Design region, the emitted WhenIdleAsync summary in machine-emitter.activity.cs, and documentation/refusals-and-exhaustiveness.md now state it, and the oracle-run snapshot matches the emitted summary.

## Reviewer notes

Reviewed the delta 5b2a6e1..33e9dfb against M1, M2, the task and the goal restatement, and read the whole mailbox again around the change.

M1: both new tests discriminate. The registration is a struct copy taken before shutdown, and the test first asserts that it belongs to the host token. With the token source still alive and not cancelled, Unregister returns false only when the callback was already removed. The failure test waits for Completion to fault, and Fail disposes the registration before it faults Completion, so there is no race. The test project already has InternalsVisibleTo, and the new file is compiled by default and registers its tests like its siblings.

M2: the three texts agree with the code. The generated pump aborts every activity on an unwaited failure, and tracked activities are awaited by WhenIdleAsync. The snapshot change matches the emitter change line for line.

The only product code change is the field that became an internal property with a private setter. Dispose on the returned struct copy still removes the same registration, so behavior is unchanged and the public API is not widened.

No test or check was weakened. The recorded results cover the fix: build, mailbox, do-activity and emit tests, and the audit. The history tests were run on the first implementation only, and the fix delta does not touch history code. The commits on master that this branch lacks change only kanban files. No new findings. No targeted command was run to check a suspected bug.
