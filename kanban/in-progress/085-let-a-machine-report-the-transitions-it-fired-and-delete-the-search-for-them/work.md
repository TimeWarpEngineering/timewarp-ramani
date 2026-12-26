## Goal (implementer restatement)

Let a machine report the transitions it fired, and delete the search for them
- No product will use the journal adapter. It is deleted.
- A machine reports which transitions it fired, but only while an observer is attached.
- **RR-machine-dsl-01:** Trace coverage never matches an internal transition on a composite state, and can credit the wrong row.
- **RR-machine-dsl-02:** Trace coverage uses old history when a step leaves a composite and returns to it.
- **RR-machine-dsl-03:** Trace coverage puts invariant violations at the wrong point in the step.
- **RR-machine-dsl-04:** Trace coverage ignores how the machine orders rows by type, and can credit a fault row that did not run.
- **RR-machine-dsl-05:** Trace coverage reports gaps that no trace can close.
- **RR-machine-dsl-06:** Report the fired transitions from the machine, and delete the search that guesses them.
- **RR-machine-dsl-10:** Documentation drift: Design regions describe earlier versions of the code.
- **If yes:** add the fired rows to `MachineStep`, only while an observer is attached. Then delete the search. Entry point transitions still need a counting rule.
- **If no:** fix the five defects one by one.
- **Why question 1 matters:** if the journal adapter stays, it must store the fired rows too.
- **Where:** `R/trace-coverage.walk.cs:28-31`; `R/trace-coverage.explain.cs:60-61`.
- **Fix:** accept an internal transition when an active innermost state at or below its source is an end state of the step.
- **Where:** `R/trace-coverage.explain.cs:58` (history is read once, before the step); `R/trace-coverage.walk.cs:159-175` (`RememberedBy`); `R/trace-coverage.walk.cs:177-209` (`Advance` does not update it).
- **Fix:** keep the history slots as part of the search state, and update them in `Advance` when a composite with history is left.
- **Where:** `R/trace-coverage.explain.cs:62-75` (the Started step); `:79-98` (the order of firings).
- **Fix:** for a state active before the step, try the violation both before and after the signal. For a Started step, treat the initial transition as the first firing and the violations as later ones.
- **Where:** `R/trace-coverage.explain.cs:274-284` (`MostSpecificFaults`); `:250-265` (signal rows).
- **Fix:** order the rows of a state by type, most specific first, and apply the existing `ConsumesSignal` rule between the types as it is applied between states.
- **Fix:** leave entry point transitions out of the count, or count them from the containing machine's steps. Accept a doActivity end that changes nothing. Do not credit a refusal while a submachine state is active, unless the reason identifies it.
- **Where:** `R/trace-coverage.explain.cs`, `R/trace-coverage.walk.cs`, `R/trace-coverage.submachines.cs`, `R/trace-coverage.credit.cs` (833 lines); `R/machine-step.cs:33`.
- **Fix:** add the fired rows to `MachineStep`, for example as indexes into the definition's transitions, filled only when an observer is attached. The unproven and ambiguous lists then go away, along with most of the search. A journal would have to store the indexes to keep `Record` working.
- **Fix:** correct the five places. Describe what the type does now, without the task number that added each part.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Session

Fix pass 2 covers M1 through M4 from round 1.

Implementing task 085 in its claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:24:23Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 11eb7613-9dba-43d1-8112-825ad959ea0e, max-turns 200, artifacts verdict.json — 2026-12-26T20:27:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:32:32Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

The claim still contained the configuration search and journal-style Record entry point. There was no separate journal adapter project left. The generated machine now supplies row identities, so the alternative search fixes in findings 01 through 04 are unnecessary. Initial rows are reported but excluded from coverage. Rows from entry points or to exit points are excluded because they only run under a host. Refusals with an active child receive no host credit.

Checked the five Design regions from review 057. PseudostateKind, State, Vertex and StateDeclaration were already corrected by task 076. The fifth was in the deleted explanation search.

## Results

Generated machines report each fired transition in order while an observer is attached. Trace coverage uses the source and declaration ordinal to credit exact rows, including guarded branches, completions, faults, history defaults and submachine exit bindings. This removes the configuration search, journal replay API and ambiguous and unproven lists. Standalone coverage excludes rows from entry points or to exit points while preserving declaration ordinals. The example reports now identify the untested fallback for Walking.failed.

### How to validate

- Smoke by observing a machine before Start, sending a signal with multiple enabled regions and then detaching the observer.
- Expect the observed step to list the rows fired in both regions and a subsequent unobserved Send to return an empty FiredTransitions list.
- `./bin/dev build` passed with 107 warnings and zero errors.
- The changed test files lack a standalone `#if !JARIBU_MULTI` guard. CI runs them as a project. Local checks used `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` with these filters.
- `coverage/trace-coverage.cs` passed with `--filter-class TraceCoverage` (22 tests across the coverage classes).
- `coverage/example-trace-coverage.cs` passed in the same TraceCoverage run.
- `coverage/trace-coverage-scope.cs` is a helper exercised by the same example traces.
- `generator/ramani-generator.branching-diagnostics.cs` passed with `--filter-class BranchingDiagnostics_Given_` (13 tests).
- `generator/ramani-generator.emit.cs` passed with `--filter-class Emit_Given_` (23 tests including the updated snapshots).
- `ganda repo audit --fix` passed with 46 checks, zero failures and four warnings.

#### Fix pass 2

- Smoke by running the two standalone InnerLogMachine traces. Expect all four standalone rows covered, including SubFinish and SubPing after exit rows.
- `./bin/dev build` passed with 45 warnings and zero errors after correcting two test identifier warnings.
- `coverage/trace-coverage.cs` has no standalone guard. `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests --filter-class TraceCoverage` passed all 25 tests, including the history default, early activity completion and child refusal regressions. CI runs the project.
- `examples/stacked-task-set-machine.cs` defines fixtures without a standalone guard. The filtered example coverage run exercises the stacked machine.
- `ganda repo audit --fix` passed with 46 checks, zero failures and four warnings.

### Review disposition

- Round 1, effort 3, roster `general`, reviewed at 0ad00600da1875ab8a3a23b550dae484c860256e.
- Counts: 4 open (M1 bug, M2 suggestion, M3 nit, M4 nit), 0 fixed, 1 wontfix (M5 nit, constructed trigger).
- Round 1 outcome: M1 to M4 needed a fix pass. M1 was the blocker: rows that leave through an exit point still counted, and no trace could close them.
- The restatement matches the task. No misread.

Fix pass 2 addressed M1 through M4 with the standalone counting rule, regression tests, updated guide and Design text, and a single AddUnmatched destination. M5 remains as recorded by round 1.

- Round 2, effort 2, roster `general`, reviewed the fix delta at d0f90c447bc1fc4183a0c82159a0b4f8d610cac1. No new findings.
- Final counts: 0 open, 4 fixed (M1 bug, M2 suggestion, M3 nit, M4 nit), 1 wontfix (M5 nit).
- Disposition: accepted-exceptions. M5 is a constructed trigger: a refusal declared on a submachine state gets no credit, and no machine found in this repository declares one.
- Files: `review/review-framework.md`, `review/round-1/` and `review/round-2/`, written by the host.
