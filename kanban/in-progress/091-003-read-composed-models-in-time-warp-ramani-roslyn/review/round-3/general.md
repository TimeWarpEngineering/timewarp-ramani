# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: ff91d08d53987f6a4b38840eb453be31adb1d98a..4b72c0f081fdb5b5d947f8dfbce55005f72b22a9
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:147

Violation in round 1: ReadUnified threw when a Compose target was declared in a referenced project's compilation. Fixed: Follow requires Compilation.ContainsSyntaxTree and otherwise reports RMR010. ReferencedContribution_Should_RequireSourceInThisCompilation covers it. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:53

Violation in round 1: a composed model that used ApplyProfile, Apply or Operation<T> lost every view to RMR004. Fixed: ApplyProfile and Apply are skipped with an RMR001 warning, and typed operations keep their signatures. A profiled-model test and the replay coverage test cover it. The round 3 delta does not touch this code.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:80

Violation in round 1: a view selecting several interactions or machines could not draw and gave no reason. Fixed: RMR015 names the view and its selections, only that view is disabled, and unified-model.md and the readme state the rule. MultipleDefinitions_Should_NameSelectionsOnTheirViews covers it.

### M4 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:216

Violation in round 1: a machine chain that was present but unreadable was reported as absent. Fixed: NameArgument returns the constant value, so the link matches and the machine's own diagnostics reach the model and its view. MissingStateEnum_Should_ForwardMachineDiagnostics covers it. This still holds after the M10 fix: a Named call that binds takes the fragment path, and one that does not bind takes the ReadUnified path.

### M5 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:193

Violation in round 1: a Model.Named chain whose Named call did not bind vanished. Fixed: Classify returns RamaniModelKind.Model, including from candidate symbols. ReadUnified uses it and Read skips that kind. UnboundRoot_Should_StayVisibleOnlyInModels covers it.

### M6 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:171

Opportunity in round 1: a compile error inside a contribution was reported as a shape error. Fixed: unbound calls pass the shape check and RMR003 is reported at the failing call. UnboundContributionCall_Should_PointToTheCall covers it.

### M7 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:63

Opportunity in round 1: ModelViewReading.Elements was empty for four of the five view kinds. Fixed: ElementsFor maps each projected definition to its declaring call's span, with tests for class, package, use-case and interaction views.

### M8 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:28

Opportunity in round 1: the Design regions did not cover the new behavior. Fixed: RamaniModelReader has a ReadUnified section, reader-diagnostics.cs lists the new rules, and the new files have Design regions. The round 3 delta also records why unbound machines stay out of Read and why roots are collected before replay.

### M9 — Severity: nit — Status: fixed

- Location: glossary.md:46

Opportunity in round 1: the Static reader glossary entry was stale. Fixed: it covers Read, ReadUnified with one drawing per view, and RMR001 to RMR015.

### M10 — Severity: bug — Status: fixed

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:150

Violation in round 2: Read returned an RMR003 reading for an unbound Machine.Named call, so DevTools lost the compiler's CS0103 error and an existing DevTools test failed. Fixed: ReadMachine returns null again when Extract returns null. ReadUnified adds an RMR003 link candidate only when the Named call has no bound symbol. Extract requires a bound Named symbol, so one chain cannot be added both ways. Fragments come first in the candidate list, so a readable machine of the same name wins. All trees are scanned before replay, so tree order does not matter. The new test UnboundMachine_Should_OnlyReportTheLinkedErrorInUnifiedModels checks both Read overloads, Fragments and both link modes. The DevTools test is unchanged, and work.md records all 19 DevTools tests passing, including ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors.

### M11 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:120

Violation, constructed. A typed operation left without Done() disappears from a composed model with no diagnostic, because the dispatcher adds Operation<T>(name) to the class only at Done. Trigger (constructed): a composed model with c => c.Operation<Entry>("Read").Returns("string") and no Done(). The round 2 search of the org worktrees found no composed model written that way. Impact: the class draws without that operation. Fix if it is ever needed: report CM010 when a class lambda ends with an OpenOperation still open. Recurrence: a reader test for the missing Done(). Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta ff91d08..4b72c0f: ramani-model-reader.cs, the new unified-models.cs test and the updated work.md record. Also read the code the delta reaches: UnifiedReplay, MachineChainLocator, and the DevTools RamaniDiagramModelReader with its unbound-chain test.

M10 is fixed. ReadMachine returns null again for a chain the locator cannot extract, so Read and Fragments keep their earlier behavior and DevTools builds its unread-chain entry with the compiler errors. ReadUnified detects an unbound Machine.Named itself and passes an RMR003 reading to the replay as a link candidate only. The locator requires a bound Named symbol and the new branch requires an unbound one, so a chain cannot be counted twice. Readable machines are matched first. Collecting model roots before replay removes any dependence on syntax tree order.

The new test covers both Read overloads, Fragments, and partial and Required modes. The recorded results now include the DevTools test run that round 2 asked for. The Design region matches the code. The implementer restatement matches the original task.

No new findings. M1 to M10 are fixed and M11 stays wontfix as a constructed trigger, so the disposition is accepted-exceptions. No gates or targeted commands were run.
