## Goal (implementer restatement)

Clean up the machine DSL and the code it generates
- [x] **RR-machine-emit-08:** Waiter code is emitted for machines that can never have a waiter.
- [x] **RR-machine-emit-09:** `MachineMailbox` has public members that only tests use.
- [x] **RR-machine-dsl-07:** A transition's target is seven loose fields, repeated across three builders.
- [x] **RR-machine-dsl-09:** A few public members have no reader.
- [x] **RR-machine-dsl-10:** Documentation drift: Design regions describe earlier versions of the code.
- **Generated code:** emit the waiter only for machines with a do-activity.
- **Mailbox:** delete `MaxConcurrentStepCount`, and make `QueuedCount` internal. The test project then needs `InternalsVisibleTo`.
- **Builders:** use one internal closed type for a transition's target.
- **Smaller changes:** delete `ElseName` and `IsRefuseOthers`, and correct the comments. Leave the `trace-coverage.explain.cs` comment for task 085.
- **Where:** the only place that passes a waiter is `E/machine-emitter.activity.cs:93`, which is emitted only for doActivity machines. Waiter code is emitted for all: `E/machine-emitter.pump.cs:225-285`, `:348-354`, `:379`; `E/machine-emitter.lifecycle.cs:340-357`; `E/machine-emitter.orthogonal.cs:68`; `E/machine-emitter.orthogonal-pump.cs:120-177`.
- **Fix:** emit the waiter only when `HasDoActivities`, and delete it from the orthogonal emitter. The run-time cost was not measured. The gain claimed here is less generated code to read.
- **Where:** `R/machine-mailbox.cs:159` (`MaxConcurrentStepCount`), with an interlocked count on every step (`:354-368`); `R/machine-mailbox.cs:148` (`QueuedCount`).
- **Fix:** delete `MaxConcurrentStepCount` and its counter, and let the tests detect overlap in their own behaviors. Make `QueuedCount` internal, or delete it.
- **Where:** `R/transition-builder.cs:111-117`; `R/completion-transition-builder.cs:59-62`; `R/exit-transition-builder.cs:38-39`; `R/transition-declaration.cs:32-51`; `R/state-machine-builder.build.cs:223-231`.
- **Fix:** one internal closed type for the target (state, local, history, internal, choice, junction, exit point) and one small internal class that holds the target, guard and effect. The three public builders keep their own methods, because they allow different targets, and hand their values to it.
- **Fix:** delete `ElseName` and `IsRefuseOthers`. Leave the rest unless the owner wants a smaller surface.
- **Fix:** correct the five places. Describe what the type does now, without the task number that added each part.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Session

Task 076 implementation in the claimed worktree, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:52:20Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a10ba0ea-5141-46af-9734-76f386c8a1d0, max-turns 200, artifacts verdict.json — 2026-12-26T18:54:10Z

## Review

- Round 1: Done

## Notes

The review identified five stale Design regions. Task 085 owns the trace coverage comment, so this change updates the other four. The Oracle stress test already counts overlapping behaviors in RunCtx. Its assertion remains in place after removing the mailbox counter.

## Results

Machines without do-activities now omit async waiters and clear aborted signals after recovering any deferred work. The signal, completion and exit builders share a closed transition target and common validation while retaining their distinct fluent methods. The mailbox no longer counts running steps, queue depth is internal to the runtime and its tests, and the unused ElseName and IsRefuseOthers members are gone.

### How to validate

- Smoke by running `./bin/dev build` and the filters below with `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests`.
- Expect only the Oracle do-activity snapshot to contain a waiter. Synchronous Send still returns its own step, deferrals survive aborts, and the concurrent Oracle trace reports zero overlapping behaviors.
- `./bin/dev build` passed with 101 warnings and zero errors after correcting the new identifier warnings.
- `examples/oracle-run-machine.cs` is a shared fixture with no standalone guard. The Oracle traces and generated-source tests compiled it.
- `machine/oracle-run.traces.cs` has no standalone guard. `--filter-class OracleRunTrace_Given_` passed 13 tests.
- `generator/ramani-generator.emit.cs` has no standalone guard. After reviewing and updating eight source snapshots, `--filter-class RamaniGeneratorTests.Emit_Given_` passed 23 tests.
- `--filter-class RamaniBuilderTests` passed 42 tests.
- `--filter-class RamaniUmlConformance` passed 227 tests, including do-activities and orthogonal regions.
- `ganda repo audit --fix` passed 47 checks with zero failures and three advisories about build code style, OIDC scope and the unmatched _Imports.cs pattern.

### Review disposition

- Round 1, effort 3, roster `general`, reviewed at 43c5d16700801a1f8a4bee47d384737698d3fd1b.
- Findings: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`.
- The review read the diff, the eight snapshots and the recorded results. It ran no build, test or audit.
- The goal restatement matches the task; no misread.
- Files: `review/review-framework.md` and `review/round-1/` (written by the host).
