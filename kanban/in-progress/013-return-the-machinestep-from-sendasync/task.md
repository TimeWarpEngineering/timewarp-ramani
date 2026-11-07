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

## Goal (implementer restatement)

Hand the caller the run-to-completion step the pump already builds for their signal, the same instance the step observer sees, so a host can read accepted, ignored, deferred, or refused (with the reason) without a `TaskCompletionSource` on the signal.

Acceptance criteria:

- `SendAsync` on a machine with a do-activity returns `Task<MachineStep>` for the signal that was passed. `PostAndWaitAsync` completes with that step. A throw from the step faults the task, and the machine keeps running.
- `Send` on a machine with no do-activity returns the `MachineStep` when this call ran the step. `MachineStep` itself is unchanged, and `Reason` still carries a refusal.
- A send from inside a behavior is queued until the current step finishes. `SendAsync` from the consumer thread returns a task that completes with that later step (not `Task.CompletedTask`). Synchronous `Send` from a behavior returns null, because the step does not exist until this call has returned; the observer still receives it before the outer `Send` returns. Awaiting the behavior-thread task from the behavior that is running the step deadlocks, and the docs say so.
- `.Refuse<T>` and `.RefuseOthers` show up on the returned step as `Refused` with the reason. The observer and `SignalRefused` keep working. Submachine and orthogonal sends use the same return. The containing machine's step carries a submachine refusal.
- Callers that ignore the return still compile, including samples. The docs in `documentation/refusals-and-exhaustiveness.md` tell the caller to read the refusal from the returned step.
- No second step object and no reflection. `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

## Checklist

- [x] `SendAsync` emitter returns `Task<MachineStep>`
- [x] `Send` emitter on no-activity machines returns `MachineStep`
- [x] Behavior-thread send decided and documented
- [x] Mailbox `PostAndWaitAsync` returns the step
- [x] Tests: accepted, refused with reason, ignored, deferred, send-from-behavior, step that throws
- [x] Docs updated
- [x] Samples that call `Send`/`SendAsync` still compile
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Results

`Send` on a machine with no do-activity returns the `MachineStep` for the signal that call ran. It is the same instance the step observer receives. A send from a behavior returns null, and the observer receives the queued step before the outer `Send` returns. There is no `Queued` outcome. `Deferred` still means the signal was deferred.

`SendAsync` on a machine with a do-activity returns `Task<MachineStep>`. From the pump's consumer thread the signal is queued and the task completes with that later step. Awaiting the task from the behavior that is still running the step deadlocks. The generated remarks and `documentation/refusals-and-exhaustiveness.md` say so. By the time the outer call returns, the queued task is already complete.

A step that throws faults the `SendAsync` task and throws out of synchronous `Send`. The machine keeps running. A signal queued in that same drain is dropped and its task faults too. When a host is awaiting that drain, the host task faults as well.

`IRestorableMachine.Send` stays `void`, so a journal still calls it. The pool entry is a struct. A `TaskCompletionSource` is allocated only for a `SendAsync` made from a behavior. `MachineStep` is unchanged.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test`. The new cases live in `tests/timewarp-ramani-tests/machine/send-step.cs`. The AOT sample is `samples/ramani-aot-host`.

Expect: both commands exit 0. `Send` of a refused signal returns `Outcome = Refused` with `Reason` set, and `SignalRefused` still fires. `Send` from an entry behavior returns null, and the observer holds the queued step when the outer call returns. `SendAsync` of a throwing effect faults that task, and a later `SendAsync` still returns a step. `ganda repo audit` exits 0.

## Session

- Created: a875b3a1-947b-46fa-a5cb-29aeb3cc8391 (2026-11-07)
- Send from a behavior returns null (synchronous) or a task that completes after the current step (`SendAsync`). Awaiting that task inside the behavior deadlocks. Documented in the refusal page.
- `ganda repo audit --fix` wrote the local ignored `.vscode/settings.json` window title. Nothing tracked changed.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b6c4-d8de-7fb0-8bb7-5914c4aea48c, max-turns 500, Done — 2026-11-07T16:49:41Z

## Notes

Filed from the Amuru task 139 review on 2026-11-07. Run-to-completion is not in question: entry, exit and effects stay synchronous. This task only exposes a result the pump already has.

Reference points: `source/timewarp-ramani-generators/emitters/machine-emitter.lifecycle.cs` (`EmitSend`), `source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs` (`SendAsync`, `PostAndWaitAsync`), `source/timewarp-ramani/machine-mailbox.cs`, `source/timewarp-ramani/machine-step.cs`.

Related, not in scope: a documented outbox pattern for async I/O triggered from an effect, and whether a state may have more than one do-activity.
