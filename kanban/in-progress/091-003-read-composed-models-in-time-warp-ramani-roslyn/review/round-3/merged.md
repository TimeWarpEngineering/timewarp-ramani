# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: ff91d08d53987f6a4b38840eb453be31adb1d98a..4b72c0f081fdb5b5d947f8dfbce55005f72b22a9
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:147

Violation in round 1: ReadUnified threw when a Compose target was declared in a referenced project's compilation. Fixed: Follow requires Compilation.ContainsSyntaxTree and otherwise reports RMR010. ReferencedContribution_Should_RequireSourceInThisCompilation covers it. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:53

Violation in round 1: a composed model that used ApplyProfile, Apply or Operation<T> lost every view to RMR004. Fixed: ApplyProfile and Apply are skipped with an RMR001 warning, and typed operations keep their signatures. A profiled-model test and the replay coverage test cover it. The round 3 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:80

Violation in round 1: a view selecting several interactions or machines could not draw and gave no reason. Fixed: RMR015 names the view and its selections, only that view is disabled, and unified-model.md and the readme state the rule. MultipleDefinitions_Should_NameSelectionsOnTheirViews covers it.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:216

Violation in round 1: a machine chain that was present but unreadable was reported as absent. Fixed: NameArgument returns the constant value, so the link matches and the machine's own diagnostics reach the model and its view. MissingStateEnum_Should_ForwardMachineDiagnostics covers it. This still holds after the M10 fix: a Named call that binds takes the fragment path, and one that does not bind takes the ReadUnified path.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:193

Violation in round 1: a Model.Named chain whose Named call did not bind vanished. Fixed: Classify returns RamaniModelKind.Model, including from candidate symbols. ReadUnified uses it and Read skips that kind. UnboundRoot_Should_StayVisibleOnlyInModels covers it.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:171

Opportunity in round 1: a compile error inside a contribution was reported as a shape error. Fixed: unbound calls pass the shape check and RMR003 is reported at the failing call. UnboundContributionCall_Should_PointToTheCall covers it.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:63

Opportunity in round 1: ModelViewReading.Elements was empty for four of the five view kinds. Fixed: ElementsFor maps each projected definition to its declaring call's span, with tests for class, package, use-case and interaction views.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:28

Opportunity in round 1: the Design regions did not cover the new behavior. Fixed: RamaniModelReader has a ReadUnified section, reader-diagnostics.cs lists the new rules, and the new files have Design regions. The round 3 delta also records why unbound machines stay out of Read and why roots are collected before replay.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: glossary.md:46

Opportunity in round 1: the Static reader glossary entry was stale. Fixed: it covers Read, ReadUnified with one drawing per view, and RMR001 to RMR015.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:150

Violation in round 2: Read returned an RMR003 reading for an unbound Machine.Named call, so DevTools lost the compiler's CS0103 error and an existing DevTools test failed. Fixed: ReadMachine returns null again when Extract returns null. ReadUnified adds an RMR003 link candidate only when the Named call has no bound symbol. Extract requires a bound Named symbol, so one chain cannot be added both ways. Fragments come first in the candidate list, so a readable machine of the same name wins. All trees are scanned before replay, so tree order does not matter. The new test UnboundMachine_Should_OnlyReportTheLinkedErrorInUnifiedModels checks both Read overloads, Fragments and both link modes. The DevTools test is unchanged, and work.md records all 19 DevTools tests passing, including ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors.

### M11 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:120

Violation, constructed. A typed operation left without Done() disappears from a composed model with no diagnostic, because the dispatcher adds Operation<T>(name) to the class only at Done. Trigger (constructed): a composed model with c => c.Operation<Entry>("Read").Returns("string") and no Done(). The round 2 search of the org worktrees found no composed model written that way. Impact: the class draws without that operation. Fix if it is ever needed: report CM010 when a class lambda ends with an OpenOperation still open. Recurrence: a reader test for the missing Done(). Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 3 review of task 091-003, covering the fix delta ff91d08..4b72c0f (product commit 164af56). M10 is fixed, I found no new defects, and no finding is open.

- **M10 (bug, fixed):** `RamaniModelReader.Read` again returns nothing for a `Machine.Named` call that does not bind, so DevTools shows the compiler's own error. `ReadUnified` now detects that chain itself and reports RMR003 on the linked state view, without adding it to `Fragments`.
- **M11 (nit, wontfix):** still an accepted exception, because its trigger is constructed. M1 to M9 stay fixed.

I ran no build, tests, audit or hooks, and no targeted command. I relied on the implementer's record: the build passed with zero errors, 15 unified-model tests and 1 replay coverage test passed, and all 19 DevTools tests passed. Those 19 include `ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors`, the test M10 had broken. The recorded audit had zero failures.

The implementer restatement matches the original task, so there is no misread to record. I added a `### Review disposition` section to `work.md` (accepted-exceptions) and left it unstaged for the host. The branch was 4 commits behind master according to local refs, with no fetch.
