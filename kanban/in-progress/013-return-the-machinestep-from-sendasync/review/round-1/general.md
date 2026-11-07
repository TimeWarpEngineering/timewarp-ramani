# Round 1 — general
**Date:** 2026-11-07
**Scope reviewed:** branch vs `26cc0ac`. Read: emitters `machine-emitter.cs`, `.lifecycle.cs`, `.pump.cs`, `.activity.cs`, `.orthogonal.cs`, `.orthogonal-pump.cs`, `.deferral.cs`; runtime `machine-mailbox.cs`, `i-restorable-machine.cs`; the generated `oracle-run-machine` snapshot; `tests/timewarp-ramani-tests/machine/send-step.cs` and the touched conformance tests; `documentation/refusals-and-exhaustiveness.md`.

Gates re-run by the reviewer: `./bin/dev build` exit 0 (0 errors, 1 pre-existing CM004 warning in classes tests). `./bin/dev test` exit 0, 719/719 passed. `ganda repo audit` exit 0. `samples/ramani-aot-host` is in the slnx and built.

## Summary

The change threads a `PooledSignal(Signal, Waiter, ReturnsStep)` struct through the event pool. The entry that the outer `Send` or the mailbox enqueued is marked `ReturnsStep`, and `NotifyStep` builds the step when one is needed (an observer, a waiter or a returning entry). The same instance goes to the observer, to the caller and to the `SendAsync` waiter. A send from a behavior returns null (sync) or a `TaskCompletionSource` task that the drain completes. When a step throws, the in-flight waiter faults and `AbortStep` faults every queued waiter. I traced the deferral release path (released entries carry no waiter and do not return a step, so the outer answer stays the outer signal's step), the activity pump (host item: the mailbox gets a non-null step because `required` is true), Start under `RunExclusive`, and the orthogonal pump. I found no correctness defect. The findings are one undocumented source break, one untested new path and one inaccurate XML doc line.

## Issues

### Issue 1 — Severity: suggestion
- File: documentation/refusals-and-exhaustiveness.md:41
- Description: `Send` changed from `void` to `MachineStep?` on machines with no do-activity, so a method-group conversion to `Action<ISignal>` (`context.Raise = machine.Send;`) no longer compiles (CS0407). The implementer hit this in three test files (`uml-conformance/completion.cs`, `deferral.cs`, `submachine.cs`) and rewrote them as `signal => machine.Send(signal)`. The Goal says "Callers that ignore the return still compile", and nothing in the docs or Results tells a consumer about the method-group break. A host that wires `Send` as a callback will fail to build on upgrade and get no hint.
- Suggestion: Add one sentence to "The caller reads the step" (and a line in task Results for the release notes): a `machine.Send` method group no longer converts to `Action<ISignal>`; use a lambda `signal => machine.Send(signal)`. Machines with a do-activity keep `void Send`.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-ramani-generators/emitters/machine-emitter.pump.cs:357
- Description: `EmitFaultPooled` is new behavior. When a step throws, each `SendAsync` that a behavior queued in that drain has its waiter faulted with "dropped this signal because the step that queued it failed". The docs promise it (refusals-and-exhaustiveness.md: "A signal a behavior queued in that same drain is dropped, and its task faults too"). No test covers it. `SendAsync_ThrowingStep_Should_FaultTheCallerAndKeepRunning` only checks the in-flight signal, so a regression that left the queued task pending forever (the original bug class the task fixes) would pass.
- Suggestion: Add a test in `send-step.cs`. A `DoLogMachine` effect calls `SendAsync(new DoPing())` and then throws. Assert that the outer `SendAsync` faults with the effect's exception, that the captured inner task faults with `InvalidOperationException` (and does not hang, under `WaitAsync(Timeout)`), and that a later `SendAsync` still returns a step.
- Status: open

### Issue 3 — Severity: nit
- File: source/timewarp-ramani/machine-mailbox.cs:80
- Description: The public XML doc on the `MachineMailbox` constructor's `process` parameter says it returns "the step for a host signal, or null when an activity end was dropped". The generated `StepActivityEnd` calls `NotifyStep(end, outcome)` without `required`, so it also returns null for every activity end that was not dropped when no `StepObserver` is attached. The generated comment at `machine-emitter.activity.cs:158` ("returns its step, or null when the end was dropped") has the same gap. Behavior is fine (the mailbox ignores the value for an activity end). The contract text is wrong.
- Suggestion: Reword to "Returns the step for a host signal. For an activity end the value is unused and may be null." Fix the generator comment to match (or pass `required: false` explicitly and say so).
- Status: open
