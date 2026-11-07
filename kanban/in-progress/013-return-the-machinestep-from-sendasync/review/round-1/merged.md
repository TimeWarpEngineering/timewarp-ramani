# Round 1 — merged findings
**Date:** 2026-11-07
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: documentation/refusals-and-exhaustiveness.md:41
- Description: `Send` now returns `MachineStep?` on machines with no do-activity. A `machine.Send` method group no longer converts to `Action<ISignal>` (CS0407), and three tests were rewritten to lambdas for that reason. The docs and Results don't mention this source break, and the Goal says callers that ignore the return still compile.
- Suggestion: Document the break and the lambda workaround in "The caller reads the step" and in task Results.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:357
- Description: The new `EmitFaultPooled` path, which faults the `SendAsync` waiters that a behavior queued in a drain that then threw, is documented but has no test. A regression to a never-completing task would go unnoticed.
- Suggestion: Add a `send-step.cs` test: an effect queues `SendAsync(new DoPing())` and then throws. The inner task faults (with no hang under `WaitAsync`), the outer one faults with the effect's exception, and a later `SendAsync` still returns a step.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: source/timewarp-ramani/machine-mailbox.cs:80
- Description: The `MachineMailbox` ctor `process` XML doc says null only when an activity end was dropped. `StepActivityEnd` also returns null for every activity end when no observer is attached. The generator comment at `machine-emitter.activity.cs:158` has the same wording.
- Suggestion: Say that the value for an activity end is unused and may be null.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).
