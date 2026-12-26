# Go back to the configuration before a step that fails, and share the pump code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 076

## Decisions

- When a step fails, the machine goes back to the configuration it had before the step.

## Checklist

- [x] **RR-x-01:** After a failed step, a machine can report a configuration that its own `Restore` refuses, and the journal stores it.
- [x] **RR-machine-emit-01:** An orthogonal machine loses a region when a transition effect throws.
- [x] **RR-machine-emit-05:** Evidence gap: a failing released signal takes the caller's own signal with it.
- [x] **RR-machine-emit-07:** The run-to-completion pump is emitted by two parallel copies.

## What to do

- **If yes:** put the starting configuration back when a step fails.
  - Restart a do-activity that the exit stopped.
  - Keep queued signals that did not come from the failed step.
- **If no:**
  - Keep the region slot until entry overwrites it, and change `IsEntryStillPending` and `CollectLeaves` with it.
  - Refuse further signals after a failure that leaves a composite without a substate.
  - Write in the Design what happens to the queue.
- **Last step, either way:** share the pump code that does not depend on the machine's shape.
- **Done when:** for flat, composite and orthogonal machines, a test fails a step, sends an ignored signal, and restores from the reported configuration.

## Findings

### RR-x-01

- **Where:** `E/machine-emitter.enter-exit.cs:155-158` (exit moves `State` to the parent); `E/machine-emitter.pump.cs:294` (`AbortStep` does not touch `State`); `E/machine-emitter.hierarchy.cs:79-82` (Restore refuses a composite without an active substate); `J/machine-journal.cs:199-233` (the row is written unchecked) and `RestoreAsync` in the same file (it reads the last row).
- **Fix:** put the starting configuration back when a step fails. That gives the following:
  - A flat machine already behaves this way, and a test pins it (`tests/timewarp-ramani-tests/machine/step-log-machine.api.cs:73-88`).
  - A failed step has no journal row, so memory and journal then agree.
  - It would also fix RR-machine-emit-01 and the overwritten history in RR-machine-emit-04.
  - Open point: the exit has already stopped the state's do-activity. The decision must say whether it starts again.

### RR-machine-emit-01

- **Where:** `E/machine-emitter.orthogonal-enter-exit.cs:166` (the exit clears the slot); `E/machine-emitter.orthogonal-fire.cs:241-255` (exit, then effect, then entry). Emitted code: `T/generator/snapshots/task-stores-machine.verified.txt:1117-1122`, `1320-1322`.
- **Fix:** keep the exit root's slot until entry overwrites it. Source and target share a region (SM011), so the slot is always the one entry sets. `IsEntryStillPending` (`E/machine-emitter.orthogonal-invariants.cs:72`) and `CollectLeaves` read a null slot and must change with it.

### RR-machine-emit-05

- **Where:** `E/machine-emitter.pump.cs:173-202` (release, then dispatch), `:291-311` (`AbortStep`), `:365-381` (`EmitFaultPooled`); the same in `E/machine-emitter.orthogonal-pump.cs:200-231`.
- **Fix:** decide it in that Design region. The smallest change is to keep undispatched signals that did not come from the failed step, and to raise a failure that names the released signal.

### RR-machine-emit-07

- **Where:** - Deferral helpers: `E/machine-emitter.deferral.cs:88-152` and `E/machine-emitter.orthogonal-pump.cs:325-392`.
  - `Send`, `DispatchEventPool`, `Step`, `AbortStep`, `RunCompletions`: `E/machine-emitter.pump.cs` with `E/machine-emitter.settle.cs`, and `E/machine-emitter.orthogonal-pump.cs:36-309`.
  - `FirstViolatedInvariantOf`: `E/machine-emitter.invariants.cs:75-105` and `E/machine-emitter.orthogonal-invariants.cs:89-118`.
  - `ThrowIfStarted`, in three places: `E/machine-emitter.pump.cs:117-124`, `E/machine-emitter.lifecycle.cs:325-332`, `E/machine-emitter.orthogonal-pump.cs:61-68`.
- **Fix:** move the shape-independent parts into shared emit helpers. Leave configuration, dispatch, entry and exit separate.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-26

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
```
