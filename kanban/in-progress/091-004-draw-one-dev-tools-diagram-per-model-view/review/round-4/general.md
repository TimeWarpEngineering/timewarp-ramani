# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8f32fa2c0515d75016b1e7cc6e41fb0bc33f0cc1..f3cf475714966c1cd8b8699810c06d94313d363d
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:56

Violation, fixed in f65d84d. A Model.Named(...)...Build() chain whose root does not bind vanished from the sidebar. WithUnreadChains now lists it with the compiler errors. Fix pass 4 did not touch this path.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:28

Violation, fixed in f65d84d and simplified in 882823f. A syntax error after the View call, or in the root when the view is in a contribution, was not reported and the view was drawn. Every view shares the syntax errors from the root chain and the composed contributions, and fix pass 4 keeps that set for every view.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:33

Opportunity, fixed in f65d84d. A model whose only view was skipped with a warning gave no entry. The root entry is published whenever there are no views and there is any diagnostic or syntax error. A clean model with no views still publishes nothing.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-devtools/readme.md:32

Opportunity (documentation drift), fixed in f65d84d. The readme limits lifeline clicks to the Interactions fragment reader and says that clicking a lifeline in an interaction model view does nothing.

### M5 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:28

Violation, fixed in 882823f. A syntax error in a composed contribution was not reported when the view was declared elsewhere. UnifiedModelReading exposes ContributionSpans, and the reader gives the combined errors to every view and to the no-views root entry. A contribution the model does not compose does not block it.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:57

Opportunity (duplicated fact), fixed in 882823f. The DevTools copy of UnifiedReplay.IsContribution is deleted. The reader asks RamaniModelReader.IsModelRoot whether a root binds to Model.Named, so the rule has one owner.

### M7 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:47

Violation, fixed in f4bba09. A state-machine view drew as clean when the Machine.Named chain it links to, in the same file, had a syntax error such as a guard left at `c.`. ModelViewReading now exposes LinkedMachineRamaniSourceSpan, and the reader adds the syntax errors of that chain to the one view that uses it, when the chain is in this file. The shared error set is not changed, so other views of the model still draw. The Design region states the rule. BrokenMachine_Should_OnlyBlockItsStateMachineView expects Core drawn with no diagnostics, and Lifecycle with one CS1001 and a null SVG.

### M8 — Severity: nit — Status: fixed

- Location: kanban/in-progress/091-004-draw-one-dev-tools-diagram-per-model-view/work.md:74

Opportunity (recorded results did not cover the whole change), fixed in f4bba09. Fix pass 4 records UnifiedModels_Given_ 15/15, DiagramReaders_Given_ 17/17 and ModelViews_Given_ 9/9 after the last product edit. The counts match the number of test methods in the three files.

## Reviewer notes

Reviewed fix commit f4bba09: the change to the model view reader, the new LinkedMachineRamaniSourceSpan on ModelViewReading, the added test, and the fix pass 4 record in work.md. The later commit f3cf475 changes only work.md.

M7 is fixed. The span comes from the same machine reading the view renders from, so the chain checked is the chain drawn. The replay passes a machine only when it was found, has a model and matches any linked enumeration. A machine that did not read has no span here, but its own reader diagnostics already reach the view and the view cannot draw. A machine in another file is skipped by the path check. The added errors go into a per-view variable, so they do not leak into sibling views. The error test in ToModelReading then stops the drawing, as it does for the State Machines fragment reader.

M8 is fixed. All three affected test classes were rerun and recorded, and the counts match the files.

The root, the composed contributions and the linked machine are the source chains that feed a view, and all three are now checked for syntax errors. The six fragment readers are not touched by this delta and still call Read. The new property is additive and does not contradict the Readers section of documentation/unified-model.md. I found no weakened or silenced checks. The implementer restatement matches the task.
