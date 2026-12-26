# Fix four run-time defects in restore, history, cancellation and shutdown

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-machine-emit-02:** Restore into a final state never completes `Completion`.
- [ ] **RR-machine-emit-04:** Deep history can remember the composite itself after a throw, and the snapshot is then refused.
- [ ] **RR-machine-emit-06:** The host-token registration is never released.
- [ ] **RR-x-02:** Evidence gap: nothing stops a running do-activity when the machine's pump fails.

## What to do

- **Restore:** complete the pump when a machine is restored into its final state.
- **Deep history:** always emit the `IsComposite` guard. This is right under either answer to question 5.
- **Host token:** dispose its registration in `Complete` and `Fail`.
- **Failed pump:** cancel the running activities, because nothing else can stop them.

## Findings

### RR-machine-emit-02

- **Where:** `E/machine-emitter.lifecycle.cs:278-286` (`EmitRestoreTail`). Compare `E/machine-emitter.lifecycle.cs:61-64` (Start) and `E/machine-emitter.activity.cs:185-188` (a pumped step), which both call `PumpMailbox.Complete()` when `IsCompleted`. Emitted code: `T/generator/snapshots/oracle-run-machine.verified.txt:140-144`, `184-188`.
- **Fix:** add the same `if (IsCompleted) PumpMailbox.Complete();` to the restore tail.

### RR-machine-emit-04

- **Where:** `E/machine-emitter.enter-exit.cs:134-137` (unguarded write). The guarded write at `:127-133` is emitted only when the machine has invariants. `:155-158` sets `State` to the parent on exit.
- **Fix:** always emit the `IsComposite(leaf)` guard. The shallow form already keeps the old value in this case (`_ => CHistory`, `E/machine-emitter.enter-exit.cs:150`).

### RR-machine-emit-06

- **Where:** `R/machine-mailbox.cs:161-174` (`ObserveHostCancellation` registers); `R/machine-mailbox.cs:233` (`Complete`) and `:441-466` (`Fail`) never dispose the registration.
- **Fix:** dispose the registration in `Complete` and in `Fail`.

### RR-x-02

- **Where:** `R/machine-mailbox.cs:441-466` (`Fail`); `E/machine-emitter.activity.cs:163-183` (`ProcessPumpItem` aborts the step and rethrows).
- **Fix:** cancel the active activities when the pump fails, or state in the Design that the host must do it. The generated machine already links each activity to a token.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
