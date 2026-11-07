# Return the MachineStep from SendAsync

## Description

The generated `Send` returns `void` and, on a machine with a do-activity, `SendAsync` returns a plain `Task`. The pump already produces a `MachineStep` for every signal (outcome, reason, configuration), but a caller sees it only through `IMachineStepObserver.OnStep` or the `SignalRefused` event. Both are single shared callbacks, so a caller that needs the answer to its own signal must correlate steps itself, usually by putting a `TaskCompletionSource` on the signal and completing it from the effect and from the refusal factory.

Amuru task 139 (the JSON-RPC child session) hit this: `Send` must tell the caller "accepted" or "refused: the child is not ready" per request, under concurrent sends. That is per-signal boilerplate every I/O-driven machine will repeat.

Return the step to the caller. `SendAsync` becomes `Task<MachineStep>`. On a machine without a do-activity, `Send` runs the step synchronously and can return `MachineStep` too.

## Requirements

- `SendAsync(signal)` returns `Task<MachineStep>` for the signal passed. The step is the same object the observer receives.
- On a machine with no do-activity, `Send(signal)` returns `MachineStep` when it ran the step now.
- A signal sent from inside a behavior (consumer thread, or `IsInStep`) is queued and runs after the current step. Decide and document what the caller gets: a step that completes after the queued dispatch, or a documented `Queued`/`Deferred` result. Do not return `CompletedTask` with no step as today's generated `SendAsync` does.
- A step that throws still faults the `SendAsync` task, and the machine keeps running, as today.
- `MachineStep` shape is unchanged. `MachineStep.Reason` carries the refusal reason.
- A `.Refuse<T>(reason)` and a `.RefuseOthers(...)` refusal reach the caller through the returned step with `Outcome = Refused`.
- Observer and `SignalRefused` event keep working. This is additive.
- Generated XML docs updated. Submachine send path handled the same way.
- Document the pattern in `documentation/refusals-and-exhaustiveness.md`: "the caller reads the refusal from the returned step" replaces the TCS-on-signal workaround.
- AOT-clean. No allocation beyond the step that already exists.

## Checklist

- [ ] `SendAsync` emitter returns `Task<MachineStep>`
- [ ] `Send` emitter on no-activity machines returns `MachineStep`
- [ ] Behavior-thread send decided and documented
- [ ] Mailbox `PostAndWaitAsync` returns the step
- [ ] Tests: accepted, refused with reason, ignored, deferred, send-from-behavior, step that throws
- [ ] Docs updated
- [ ] Samples that call `Send`/`SendAsync` still compile
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: a875b3a1-947b-46fa-a5cb-29aeb3cc8391 (2026-11-07)

## Notes

Filed from the Amuru task 139 review on 2026-11-07. Run-to-completion is not in question: entry, exit and effects stay synchronous. This task only exposes a result the pump already has.

Reference points: `source/timewarp-ramani-generators/emitters/machine-emitter.lifecycle.cs` (`EmitSend`), `source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs` (`SendAsync`, `PostAndWaitAsync`), `source/timewarp-ramani/machine-mailbox.cs`, `source/timewarp-ramani/machine-step.cs`.

Related, not in scope: a documented outbox pattern for async I/O triggered from an effect, and whether a state may have more than one do-activity.
