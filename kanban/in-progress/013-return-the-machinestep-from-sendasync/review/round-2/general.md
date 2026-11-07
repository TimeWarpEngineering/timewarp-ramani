# Round 2 — general
**Date:** 2026-11-08
**Scope reviewed:** fix delta `8af2f4a..7225553` (commit `7225553`, "document the Send method-group break and fault queued SendAsync waiters"). Product files: `documentation/refusals-and-exhaustiveness.md`, `source/timewarp-ramani/machine-mailbox.cs`, `source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs`, `tests/timewarp-ramani-tests/generator/snapshots/oracle-run-machine.verified.txt`, `tests/timewarp-ramani-tests/machine/send-step.cs`. Kitchen edits to `task.md` were checked against the round-1 findings.

## Summary

The fix pass addresses all three round-1 findings and changes no runtime behavior. M1: the refusal page says that a `machine.Send` method group does not convert to `Action<ISignal>` (CS0407) on a machine with no do-activity, gives the lambda workaround, and notes that the do-activity `void Send` still converts. The restated acceptance criterion and Results say the same. M2: `SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning` drives the `DoRaise` effect so that it queues `SendAsync(new DoPing())` and then throws. It checks that the outer task faults with `boom`, that the inner task faults under `WaitAsync(Timeout)` with the exact `EmitFaultPooled` message (`Machine 'do-log' dropped this signal because the step that queued it failed.`, matching `machine-emitter.pump.cs:371` and the fixture's `Machine.Named(... "do-log")`), and that a later `SendAsync` still returns a `Taken` step while `Completion` stays incomplete. M3: the `MachineMailbox` ctor XML doc, the Design comment, and the generated `ProcessPumpItem` comment now say that the activity-end return is unused and may be null. The oracle-run snapshot was updated to match.

Gates re-run by the reviewer on `7225553`: `./bin/dev build` exit 0, `./bin/dev test` 720/720 passed (exit 0), `ganda repo audit` exit 0.

Observation, not a finding: the new M1 paragraph ends "A machine with a do-activity keeps `void Send`", and the next paragraph opens "A machine with a do-activity keeps `Send` as `void`". The repetition is harmless and the content is correct, so it is not raised.

Goal restatement against the task: the fix pass rewrote the acceptance criteria. They now name the method-group break and the `TaskCompletionSource` / no-observer step allocations instead of narrowing the "no allocation" requirement. Both round-1 misreads are already recorded under `## Learnings`. No new misread.

## Issues

None.
