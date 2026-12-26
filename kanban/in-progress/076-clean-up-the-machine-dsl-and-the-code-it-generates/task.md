# Clean up the machine DSL and the code it generates

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-machine-emit-08:** Waiter code is emitted for machines that can never have a waiter.
- [x] **RR-machine-emit-09:** `MachineMailbox` has public members that only tests use.
- [x] **RR-machine-dsl-07:** A transition's target is seven loose fields, repeated across three builders.
- [x] **RR-machine-dsl-09:** A few public members have no reader.
- [x] **RR-machine-dsl-10:** Documentation drift: Design regions describe earlier versions of the code.

## What to do

- **Generated code:** emit the waiter only for machines with a do-activity.
- **Mailbox:** delete `MaxConcurrentStepCount`, and make `QueuedCount` internal. The test project then needs `InternalsVisibleTo`.
- **Builders:** use one internal closed type for a transition's target.
- **Smaller changes:** delete `ElseName` and `IsRefuseOthers`, and correct the comments. Leave the `trace-coverage.explain.cs` comment for task 085.

## Findings

### RR-machine-emit-08

- **Where:** the only place that passes a waiter is `E/machine-emitter.activity.cs:93`, which is emitted only for doActivity machines. Waiter code is emitted for all: `E/machine-emitter.pump.cs:225-285`, `:348-354`, `:379`; `E/machine-emitter.lifecycle.cs:340-357`; `E/machine-emitter.orthogonal.cs:68`; `E/machine-emitter.orthogonal-pump.cs:120-177`.
- **Fix:** emit the waiter only when `HasDoActivities`, and delete it from the orthogonal emitter. The run-time cost was not measured. The gain claimed here is less generated code to read.

### RR-machine-emit-09

- **Where:** `R/machine-mailbox.cs:159` (`MaxConcurrentStepCount`), with an interlocked count on every step (`:354-368`); `R/machine-mailbox.cs:148` (`QueuedCount`).
- **Fix:** delete `MaxConcurrentStepCount` and its counter, and let the tests detect overlap in their own behaviors. Make `QueuedCount` internal, or delete it.

### RR-machine-dsl-07

- **Where:** `R/transition-builder.cs:111-117`; `R/completion-transition-builder.cs:59-62`; `R/exit-transition-builder.cs:38-39`; `R/transition-declaration.cs:32-51`; `R/state-machine-builder.build.cs:223-231`.
- **Fix:** one internal closed type for the target (state, local, history, internal, choice, junction, exit point) and one small internal class that holds the target, guard and effect. The three public builders keep their own methods, because they allow different targets, and hand their values to it.

### RR-machine-dsl-09

- **Fix:** delete `ElseName` and `IsRefuseOthers`. Leave the rest unless the owner wants a smaller surface.

### RR-machine-dsl-10

- **Fix:** correct the five places. Describe what the type does now, without the task number that added each part.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
