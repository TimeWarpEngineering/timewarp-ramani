# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8f32fa2c0515d75016b1e7cc6e41fb0bc33f0cc1..f3cf475714966c1cd8b8699810c06d94313d363d
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:56

Violation, fixed in f65d84d. A Model.Named(...)...Build() chain whose root does not bind vanished from the sidebar. WithUnreadChains now lists it with the compiler errors. Fix pass 4 did not touch this path.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:28

Violation, fixed in f65d84d and simplified in 882823f. A syntax error after the View call, or in the root when the view is in a contribution, was not reported and the view was drawn. Every view shares the syntax errors from the root chain and the composed contributions, and fix pass 4 keeps that set for every view.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:33

Opportunity, fixed in f65d84d. A model whose only view was skipped with a warning gave no entry. The root entry is published whenever there are no views and there is any diagnostic or syntax error. A clean model with no views still publishes nothing.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readme.md:32

Opportunity (documentation drift), fixed in f65d84d. The readme limits lifeline clicks to the Interactions fragment reader and says that clicking a lifeline in an interaction model view does nothing.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:28

Violation, fixed in 882823f. A syntax error in a composed contribution was not reported when the view was declared elsewhere. UnifiedModelReading exposes ContributionSpans, and the reader gives the combined errors to every view and to the no-views root entry. A contribution the model does not compose does not block it.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:57

Opportunity (duplicated fact), fixed in 882823f. The DevTools copy of UnifiedReplay.IsContribution is deleted. The reader asks RamaniModelReader.IsModelRoot whether a root binds to Model.Named, so the rule has one owner.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:47

Violation, fixed in f4bba09. A state-machine view drew as clean when the Machine.Named chain it links to, in the same file, had a syntax error such as a guard left at `c.`. ModelViewReading now exposes LinkedMachineRamaniSourceSpan, and the reader adds the syntax errors of that chain to the one view that uses it, when the chain is in this file. The shared error set is not changed, so other views of the model still draw. The Design region states the rule. BrokenMachine_Should_OnlyBlockItsStateMachineView expects Core drawn with no diagnostics, and Lifecycle with one CS1001 and a null SVG.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/091-004-draw-one-dev-tools-diagram-per-model-view/work.md:74

Opportunity (recorded results did not cover the whole change), fixed in f4bba09. Fix pass 4 records UnifiedModels_Given_ 15/15, DiagramReaders_Given_ 17/17 and ModelViews_Given_ 9/9 after the last product edit. The counts match the number of test methods in the three files.

## Reviewer summary

Round 4 review of task 091-004 at f3cf475, covering fix commit f4bba09. M7 and M8 are fixed, M1 to M6 stay fixed, and I found nothing new. No findings are open, so the disposition is clean.

Fixed this round:
- M7: a state-machine view no longer draws as clean when the machine it links to, in the same file, has a syntax error. The error appears only on the view that uses that machine, so the other views of the model still draw. A new test covers a guard left at `c.`: Core draws with no diagnostics, and Lifecycle shows one CS1001 and no SVG.
- M8: fix pass 4 records all three affected test classes after the change: UnifiedModels 15/15, DiagramReaders 17/17 and ModelViews 9/9. Those counts match the number of tests in each file.

How I checked: I read the fix diff, the code it reaches and the updated Results. I did not run the build, tests, audit or hooks, and needed no targeted command this round.

Recorded gates for fix pass 4: a build with zero errors and 27 warnings in unchanged files, the three test runs above, and an audit with zero failures and three warnings. I did not check for a pull request or CI results.

The implementer restatement matches task.md, so there is no misread to record. I added a short review disposition to Results in work.md and left it unstaged. The product tree is unchanged.
