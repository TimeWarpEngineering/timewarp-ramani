# Let a machine report the transitions it fired, and delete the search for them

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- No product will use the journal adapter. It is deleted.
- A machine reports which transitions it fired, but only while an observer is attached.

## Checklist

- [ ] **RR-machine-dsl-01:** Trace coverage never matches an internal transition on a composite state, and can credit the wrong row.
- [ ] **RR-machine-dsl-02:** Trace coverage uses old history when a step leaves a composite and returns to it.
- [ ] **RR-machine-dsl-03:** Trace coverage puts invariant violations at the wrong point in the step.
- [ ] **RR-machine-dsl-04:** Trace coverage ignores how the machine orders rows by type, and can credit a fault row that did not run.
- [ ] **RR-machine-dsl-05:** Trace coverage reports gaps that no trace can close.
- [ ] **RR-machine-dsl-06:** Report the fired transitions from the machine, and delete the search that guesses them.
- [ ] **RR-machine-dsl-10:** Documentation drift: Design regions describe earlier versions of the code.

## What to do

- **If yes:** add the fired rows to `MachineStep`, only while an observer is attached. Then delete the search. Entry point transitions still need a counting rule.
- **If no:** fix the five defects one by one.
- **Why question 1 matters:** if the journal adapter stays, it must store the fired rows too.

## Findings

### RR-machine-dsl-01

- **Where:** `R/trace-coverage.walk.cs:28-31`; `R/trace-coverage.explain.cs:60-61`.
- **Fix:** accept an internal transition when an active innermost state at or below its source is an end state of the step.

### RR-machine-dsl-02

- **Where:** `R/trace-coverage.explain.cs:58` (history is read once, before the step); `R/trace-coverage.walk.cs:159-175` (`RememberedBy`); `R/trace-coverage.walk.cs:177-209` (`Advance` does not update it).
- **Fix:** keep the history slots as part of the search state, and update them in `Advance` when a composite with history is left.

### RR-machine-dsl-03

- **Where:** `R/trace-coverage.explain.cs:62-75` (the Started step); `:79-98` (the order of firings).
- **Fix:** for a state active before the step, try the violation both before and after the signal. For a Started step, treat the initial transition as the first firing and the violations as later ones.

### RR-machine-dsl-04

- **Where:** `R/trace-coverage.explain.cs:274-284` (`MostSpecificFaults`); `:250-265` (signal rows).
- **Fix:** order the rows of a state by type, most specific first, and apply the existing `ConsumesSignal` rule between the types as it is applied between states.

### RR-machine-dsl-05

- **Fix:** leave entry point transitions out of the count, or count them from the containing machine's steps. Accept a doActivity end that changes nothing. Do not credit a refusal while a submachine state is active, unless the reason identifies it.

### RR-machine-dsl-06

- **Where:** `R/trace-coverage.explain.cs`, `R/trace-coverage.walk.cs`, `R/trace-coverage.submachines.cs`, `R/trace-coverage.credit.cs` (833 lines); `R/machine-step.cs:33`.
- **Fix:** add the fired rows to `MachineStep`, for example as indexes into the definition's transitions, filled only when an observer is attached. The unproven and ambiguous lists then go away, along with most of the search. A journal would have to store the indexes to keep `Record` working.

### RR-machine-dsl-10

- **Fix:** correct the five places. Describe what the type does now, without the task number that added each part.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T33 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
