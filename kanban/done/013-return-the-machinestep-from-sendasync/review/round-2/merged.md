# Round 2 — merged findings
**Date:** 2026-11-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: documentation/refusals-and-exhaustiveness.md:63
- Description: (round 1) The `Send` method-group source break (CS0407 on `Action<ISignal>`) was undocumented.
- Source: general (round 1)
- Disposition notes: Fixed in `7225553`. The refusal page names the break, the lambda workaround, and the do-activity `void Send` exception. The task's acceptance criteria and Results match. Verified in round 2.

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-ramani-tests/machine/send-step.cs:247
- Description: (round 1) The `EmitFaultPooled` path, which faults queued `SendAsync` waiters when the queuing step throws, had no test.
- Source: general (round 1)
- Disposition notes: Fixed in `7225553` by `SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning`. The test covers the outer fault, the inner fault with the exact dropped message under `WaitAsync`, a later `Taken` step, and a live `Completion`. It passes in 720/720. Verified in round 2.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani/machine-mailbox.cs:81
- Description: (round 1) The `process` doc said null only for a dropped activity end.
- Source: general (round 1)
- Disposition notes: Fixed in `7225553`. The XML doc, the Design comment, the `ProcessPumpItem` emitter comment, and the oracle-run snapshot all say the activity-end return is unused and may be null. Verified in round 2.

## New findings

None on the fix delta.

## Duplicates / conflicts

- None (single reviewer).
