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
- A call that discards the return value still compiles, including samples. Assigning `machine.Send` to `Action<ISignal>` does not, on a machine with no do-activity: `Send` returns `MachineStep?`, so the method group does not convert (CS0407). The refusal page says to write `signal => machine.Send(signal)`. A machine with a do-activity keeps `void Send`, and that method group still converts.
- A `SendAsync` that a behavior queues, when that same step then throws, faults with `InvalidOperationException` because the signal was dropped. The outer task faults with the effect's exception, under `WaitAsync`, and a later `SendAsync` still returns a step.
- `MachineMailbox`'s `process` contract, and the generated `ProcessPumpItem` comment, say that an activity-end return is unused and may be null.
- The returned step is the one the pump builds. A `TaskCompletionSource` is allocated for each `SendAsync` made from a behavior, and a public `Send` builds a step even with no observer, because the caller has to receive it. No reflection. `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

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
- [x] M1: document that `machine.Send` does not convert to `Action<ISignal>` without a do-activity
- [x] M2: test a `SendAsync` queued by an effect that then throws
- [x] M3: activity-end return is unused and may be null

## Results

`Send` on a machine with no do-activity returns the `MachineStep` for the signal that call ran. It is the same instance the step observer receives. A send from a behavior returns null, and the observer receives the queued step before the outer `Send` returns. There is no `Queued` outcome. `Deferred` still means the signal was deferred.

`SendAsync` on a machine with a do-activity returns `Task<MachineStep>`. From the pump's consumer thread the signal is queued and the task completes with that later step. Awaiting the task from the behavior that is still running the step deadlocks. The generated remarks and `documentation/refusals-and-exhaustiveness.md` say so. By the time the outer call returns, the queued task is already complete.

A step that throws faults the `SendAsync` task and throws out of synchronous `Send`. The machine keeps running. A signal queued in that same drain is dropped and its task faults too. When a host is awaiting that drain, the host task faults as well.

`IRestorableMachine.Send` stays `void`, so a journal still calls it. The pool entry is a struct. A `TaskCompletionSource` is allocated only for a `SendAsync` made from a behavior. `MachineStep` is unchanged.

On a machine with no do-activity, `Send` returns `MachineStep?`, so a `machine.Send` method group does not convert to `Action<ISignal>` (CS0407). Callers write `signal => machine.Send(signal)`. A machine with a do-activity keeps `void Send`, and that method group still converts. `documentation/refusals-and-exhaustiveness.md` says so.

A `SendAsync` that an effect queues, when that effect then throws, faults with `InvalidOperationException` (`dropped this signal because the step that queued it failed`). The outer task faults with the effect's exception. A later `SendAsync` still returns a step. `SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning` covers that.

`MachineMailbox`'s `process` parameter, and the generated `ProcessPumpItem` comment, say that an activity-end return is unused and may be null.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test`. The step cases live in `tests/timewarp-ramani-tests/machine/send-step.cs`, including `SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning`. The generated comment is pinned by `tests/timewarp-ramani-tests/generator/snapshots/oracle-run-machine.verified.txt`. The AOT sample is `samples/ramani-aot-host`.

Expect: both commands exit 0. `Send` of a refused signal returns `Outcome = Refused` with `Reason` set, and `SignalRefused` still fires. `Send` from an entry behavior returns null, and the observer holds the queued step when the outer call returns. `SendAsync` of a throwing effect faults that task. When the effect also queued a `SendAsync`, that inner task faults with `InvalidOperationException` and does not hang, and a later `SendAsync` still returns a step. `ganda repo audit` exits 0.

### Review

- Round 1 (effort 3, general reviewer): 0 bug, 2 suggestion, 1 nit. The reviewer re-ran the gates: `./bin/dev build` exit 0, `./bin/dev test` 719/719, `ganda repo audit` exit 0. No correctness defect was found.
- M1 fixed: `documentation/refusals-and-exhaustiveness.md` states that a `machine.Send` method group does not convert to `Action<ISignal>` on a machine with no do-activity, and names the lambda. Results records the same source break.
- M2 fixed: `SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning` in `send-step.cs`.
- M3 fixed: `MachineMailbox` `process` XML doc and the generated `ProcessPumpItem` comment. The oracle-run snapshot matches the comment.
- Round 2 (effort 1, general reviewer, fix delta `8af2f4a..7225553`): M1, M2, and M3 were verified as fixed, and no new findings were raised. The reviewer re-ran the gates: `./bin/dev build` exit 0, `./bin/dev test` 720/720, `ganda repo audit` exit 0.
- Final counts: bug 0, suggestion 2 fixed, nit 1 fixed. Open 0, wontfix 0.
- Disposition: **clean** (2 rounds, every raised finding fixed on this id).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Session

- Created: a875b3a1-947b-46fa-a5cb-29aeb3cc8391 (2026-11-07)
- Send from a behavior returns null (synchronous) or a task that completes after the current step (`SendAsync`). Awaiting that task inside the behavior deadlocks. Documented in the refusal page.
- `ganda repo audit --fix` wrote the local ignored `.vscode/settings.json` window title. Nothing tracked changed.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b6c4-d8de-7fb0-8bb7-5914c4aea48c, max-turns 500, Done — 2026-11-07T16:49:41Z
- Review oracle round 1: claude-opus-5-5 (Claude Code headless), effort 3, roster general, turn cap 200. 3 open findings (M1 to M3), fix pass requested. 2026-11-07
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 15e55297-621c-4077-b72f-f53f61ef32c0, max-turns 200, artifacts general.md, merged.md — 2026-11-07T16:54:39Z
- Fix pass (round 1 findings M1–M3): implement-fix-2, implementer-grok, session 01a1b6ef-072c-79f2-88cc-bfcbd36ada4d, 2026-11-07. `./bin/dev build` exit 0, `./bin/dev test` 720/720, `ganda repo audit` exit 0 (39 passed, 1 skipped).
- Review oracle round 2: claude-opus-5-5 (Claude Code headless), effort 1, roster general, turn cap 80. Fix delta `8af2f4a..7225553`: 0 open, disposition clean. 2026-11-08

## Learnings

- Misread (minor, review round 1): the restatement turned the requirement "No allocation beyond the step that already exists" into "No second step object". The implementation allocates a `TaskCompletionSource` for each `SendAsync` made from a behavior, which the restatement and Results disclose. It also now builds the step (plus the `Deferred`/`Violations` arrays) for every public `Send` even when no observer is attached, because the step has to be returned. Both allocations are needed by other requirements (no `CompletedTask`, return the step), so the review raises no finding. The restatement should have named the tension rather than narrowing the wording.
- Misread (minor, review round 1): the restatement says "Callers that ignore the return still compile". That holds for call statements but not for a `machine.Send` method group assigned to `Action<ISignal>`. The fix pass documents that break (M1) and restates the criterion.

## Review

- Round 1: findings M1, M2, M3 fixed on this id.
- Round 2: Done
## Notes

Filed from the Amuru task 139 review on 2026-11-07. Run-to-completion is not in question: entry, exit and effects stay synchronous. This task only exposes a result the pump already has.

Reference points: `source/timewarp-ramani-generators/emitters/machine-emitter.lifecycle.cs` (`EmitSend`), `source/timewarp-ramani-generators/emitters/machine-emitter.activity.cs` (`SendAsync`, `PostAndWaitAsync`), `source/timewarp-ramani/machine-mailbox.cs`, `source/timewarp-ramani/machine-step.cs`.

Related, not in scope: a documented outbox pattern for async I/O triggered from an effect, and whether a state may have more than one do-activity.
