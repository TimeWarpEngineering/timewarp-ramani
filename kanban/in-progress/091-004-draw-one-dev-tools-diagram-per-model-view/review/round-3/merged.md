# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: c1a999f52fce6d2c4abca00c26cf3986438962cf..8f32fa2c0515d75016b1e7cc6e41fb0bc33f0cc1
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 1 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:49

Violation, fixed in f65d84d. A Model.Named(...)...Build() chain whose root does not bind vanished from the sidebar. WithUnreadChains now lists it with the compiler errors. Fix pass 3 changed how deliberately omitted roots are recognised, and an unbound root is still listed. UnboundRoot_Should_KeepCompilerErrorsAndSkipContributionRoots covers both sides.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:27

Violation, fixed in f65d84d and simplified in 882823f. A syntax error after the View call, or in the root when the view is in a contribution, was not reported and the view was drawn. Every view now shares one set of syntax errors from the root chain and the composed contributions.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:32

Opportunity, fixed in f65d84d. A model whose only view was skipped with a warning gave no entry. The root entry is published whenever there are no views and there is any diagnostic or syntax error. A clean model with no views still publishes nothing.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readme.md:37

Opportunity (documentation drift), fixed in f65d84d. The readme limits lifeline clicks to the Interactions fragment reader and says that clicking a lifeline in an interaction model view does nothing.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:27

Violation, fixed in 882823f. A syntax error in a composed contribution was not reported when the view was declared elsewhere. UnifiedReplay.Follow now records the span of each contribution it follows, UnifiedModelReading exposes them as ContributionSpans, and the reader gives the combined errors to every view and to the no-views root entry. A contribution the model does not compose does not block it. The two requested rows were added to SyntaxError_Should_BlockViewsAcrossTheRootAndContribution, and BrokenContribution_Should_OnlyAffectModelsThatComposeIt covers a nested contribution beside a clean model.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:50

Opportunity (duplicated fact), fixed in 882823f. The DevTools copy of UnifiedReplay.IsContribution is deleted. The reader skips a chain when RamaniModelReader.IsModelRoot says its root binds to Model.Named, using the same Classify that ReadUnified uses, so the rule has one owner.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:27

Violation. A state-machine view draws as clean when the Machine.Named chain it links to, in the same file, has a syntax error. The shared error set covers the root and the contributions, but not the linked machine chain that the view renders from. The base reader's Design region says a broken edit keeps the last good drawing dimmed, and the State Machines fragment reader already refuses to draw the same machine. Trigger (produced, a guard half typed mid-edit, the same case as ChainWithSyntaxErrorInside_Should_ReportTheCompilerError in diagram-readers.cs): a Books model with `.View("Lifecycle", ViewKind.StateMachine, v => v.Show("Door"))`, and in the same file a Door machine containing `.On<Go>().When(static (c, _) => c.).GoTo(Status.Closed)`. Checked with one targeted throwaway probe (`dotnet run` in /tmp against the built test DLLs), to see whether this case escapes the M5 fix: `Books — Lifecycle` was drawn with zero diagnostics, while RamaniStateMachineReader reported CS1001 and drew nothing. `c.Ready &&)` (CS1525) and an effect body missing its semicolon (CS1002) behaved the same. Impact: two entries for one machine disagree, and the model view shows a broken machine as good. This gap predates fix pass 3, and I did not raise it in rounds 1 or 2. Fix: for a state-machine view, also collect the syntax errors of its linked machine chain when that chain is in this file. The reader needs that chain's span, so expose the linked machine's RamaniSourceSpan on ModelViewReading; UnifiedReplay already has the StateMachineReading when it builds the view. Add these errors only to the view that links the machine, because a broken machine must not stop the Core class view from drawing. Update the reader's Design region to match. Recurrence: a model-views.cs test with a class view, a state-machine view and a local machine whose guard is `c.`, expecting Core drawn and Lifecycle with one CS1001 and a null SVG.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/091-004-draw-one-dev-tools-diagram-per-model-view/work.md

Opportunity (recorded results do not cover the whole change). Fix pass 3 changed TimeWarp.Ramani.Roslyn (ramani-model-reader.cs, unified-model-reading.cs, unified-replay.cs) and the base reader all seven DevTools readers share, but its record lists only the ModelViews_Given_ class (8/8). The UnifiedModels_Given_ and DiagramReaders_Given_ runs in Results date from fix pass 2, before those edits. Trigger (produced): this fix pass. Impact: the record does not show that the Roslyn reader and the six fragment readers still pass after the last edit. I found no regression when reading the code. Fix: after the M7 change, which touches the same package, run UnifiedModels_Given_, DiagramReaders_Given_ and ModelViews_Given_, and record all three counts under the new fix pass. Recurrence: CI runs both test projects once the pull request is open.

## Reviewer summary

Round 3 review of task 091-004 at 8f32fa2, covering fix commit 882823f. M5 and M6 are fixed, and M1 to M4 stay fixed. One bug and one nit are new, so another fix pass is needed.

Fixed this round:
- M5: a syntax error in any contribution the model composes in this file now blocks every view of that model. Contributions the model does not compose do not affect it.
- M6: the copied contribution rule is gone. DevTools now asks the Roslyn package whether a root binds to Model.Named.

New:
- M7 (bug): a state-machine view still draws as clean when the machine it links to, in the same file, has a syntax error such as a half-typed guard `c.`. The State Machines reader refuses to draw that same machine. The gap was there in earlier rounds and I missed it then. With the root, the contributions and the linked machine all checked, I know of no other source chain that feeds a view.
- M8 (nit): fix pass 3 changed the Roslyn package and the shared base reader, but its recorded test run covers only the ModelViews class.

How I checked: I read the fix diff, the code it reaches and the updated Results. I ran one throwaway console probe with `dotnet run` in /tmp against the already built test DLLs, to see whether a broken linked machine still draws. It took a few runs to compile and to extend with more cases, and I have deleted it. I did not run the build, test suite, audit or hooks. The product tree is unchanged.

Recorded gates for fix pass 3: a build with zero errors and 27 warnings in unchanged files, ModelViews tests 8/8, and an audit with zero failures and three warnings. No pull request exists yet, so there are no CI results. The implementer restatement matches task.md, so there is no misread to record.

## Reviewer detail

fix pass needed for open findings M7, M8
