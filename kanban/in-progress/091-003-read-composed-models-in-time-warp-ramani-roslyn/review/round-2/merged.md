# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8ba63201c63306ffb3c6d332e0e2d8e4a27abc2d..ff91d08d53987f6a4b38840eb453be31adb1d98a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 5 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:147

Violation in round 1: ReadUnified threw when a Compose target was declared in a referenced project's compilation. Fixed: Follow now requires Compilation.ContainsSyntaxTree and otherwise reports RMR010. ReferencedContribution_Should_RequireSourceInThisCompilation covers it, including the fragments that must survive.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:53

Violation in round 1: a composed model that used ApplyProfile, Apply or Operation<T> lost every view to RMR004. Fixed: ApplyProfile and Apply are skipped with an RMR001 warning, typed operations keep their signatures, and the readme Limits section states this. A profiled-model test and the replay coverage test over every public builder method cover it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:80

Violation in round 1: a view selecting several interactions or machines could not draw and gave no reason. Fixed by the alternative round 1 allowed: RMR015 names the view and its selections, only that view is disabled, and unified-model.md and the readme state the rule. MultipleDefinitions_Should_NameSelectionsOnTheirViews covers both kinds.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:204

Violation in round 1: a machine chain that was present but unreadable was reported as absent. Fixed: NameArgument returns the constant value, so the link matches and the machine's own SM012 diagnostics reach the model and its view. MissingStateEnum_Should_ForwardMachineDiagnostics covers both modes. The extra branch added for an unbound Machine.Named call causes a separate regression, recorded as M10.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:52

Violation in round 1: a Model.Named chain whose Named call did not bind vanished. Fixed: Classify returns RamaniModelKind.Model, including from candidate symbols, ReadUnified uses it, and Read skips that kind. UnboundRoot_Should_StayVisibleOnlyInModels covers it.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:171

Opportunity in round 1: a compile error inside a contribution was reported as a shape error. Fixed: unbound calls pass the shape check and ChainReplayer.Bind reports RMR003 at the failing call. UnboundContributionCall_Should_PointToTheCall checks the id, file and start position.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:63

Opportunity in round 1: ModelViewReading.Elements was empty for four of the five view kinds. Fixed: ElementsFor maps each projected definition to its declaring call's span, and the readme describes it. Tests check class, package, use-case and interaction views.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:28

Opportunity in round 1: the Design regions did not cover the new behavior. Fixed: RamaniModelReader has a ReadUnified section, reader-diagnostics.cs lists RMR010 to RMR015, and the three new files have Design regions.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: glossary.md:46

Opportunity in round 1: the Static reader glossary entry was stale. Fixed: it now covers Read, ReadUnified with one drawing per view, and RMR001 to RMR015.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:132

Violation. The M4 fix changes what Read returns for a fragment chain and breaks an existing DevTools test. When MachineChainLocator.Extract returns null and Named has no bound symbol, ReadMachine now returns a StateMachineReading with RMR003, where it used to return null. RamaniDiagramModelReader.Read builds its UnreadChain entry, which carries the compiler's own errors, only for chains that Read did not return. Trigger (produced, a mid-edit file): Machine.Named<S, C>(Missing()).Initial(S.A).State(S.A).Done().Build(). Impact: the DevTools Diagrams page shows only 'RMR003: Named does not bind' and loses CS0103, the real cause. The task says fragment readers and their one-file behavior stay as they are. Checked with one targeted command, because the diff suggested this existing test would fail: tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests --filter-method ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors. Result: 1 run, 1 failed, at diagram-readers.cs:147 (no CS0103 diagnostic). Fix: restore 'return null' in ReadMachine so Read and Fragments keep their old result, and detect an unbound Machine.Named chain inside ReadUnified only, passing its RMR003 reading to UnifiedReplay as a link candidate without adding it to Fragments. Do not change the DevTools test. Recurrence: add a Roslyn test that Read returns nothing for an unbound Machine.Named while ReadUnified reports RMR003 on the linked view, and record a run of the DevTools test project in How to validate, since the recorded smoke runs cover only two Roslyn test classes.

### M11 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:120

Violation, constructed. A typed operation left without Done() disappears from a composed model with no diagnostic. The dispatcher buffers Operation<T>(name) in an OpenOperation and adds it to the class only at Done, so ClassBuilder never knows an operation is open and does not raise CM010, as Build does at run time. Trigger (constructed): a composed model with c => c.Operation<Entry>("Read").Returns("string") and no Done(). Unified models have records off, so T needs a record from elsewhere. A search of the org worktrees found Model.Named only in this repo's own tests, and typed operations in a composed model only in the test this fix added. Impact: the class draws without that operation. Fix if it is ever needed: report CM010 when a class lambda ends with an OpenOperation still open. Recurrence: a reader test for the missing Done(). Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 091-003, covering the fix delta 9b22894..ff91d08 (product commit a401073).

All nine round 1 findings are fixed in the code. The fix for M4 broke an existing test, so a fix pass is needed for M10.

- **M10 (bug, open):** `RamaniModelReader.Read` now returns an RMR003 reading for a `Machine.Named` call that does not bind. It used to return nothing for that chain. DevTools reports compiler errors only for chains `Read` omits, so its Diagrams page loses the real error (CS0103). The DevTools test `ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors` fails. The task requires fragment readers to keep their behavior.
- **M11 (nit, wontfix):** a typed operation left without `Done()` is dropped silently in a composed model. No org repo has a composed model that uses typed operations, so the trigger is constructed. It is recorded once and does not block.

I ran one targeted command to check M10: `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests --filter-method ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors`. It used the already built binary, whose reader DLL was built after the last edit to `ramani-model-reader.cs` and matches the source project's output. Result: 1 run, 1 failed, with the CS0103 diagnostic missing.

I did not run the build, the full tests, the audit or the hooks. The recorded validation covers the build, the audit and two Roslyn test classes (14 tests and 1 test). It has no DevTools test run, so it missed this regression.

The implementer restatement matches the original task, so there is no misread to record. I changed no product or kitchen files. The task has no disposition yet because M10 is open.

## Reviewer detail

fix pass needed for open findings M10
