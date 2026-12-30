# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d73ab8df2fbd9bbf374acd32060466a83e06da57..8ba63201c63306ffb3c6d332e0e2d8e4a27abc2d
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 5 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:147

Violation. ReadUnified throws when the Compose target is declared in a referenced project's compilation. Follow accepts any symbol that has DeclaringSyntaxReferences, then calls semanticModel.Compilation.GetSemanticModel(syntaxNode.SyntaxTree). For a CompilationReference, that tree belongs to the other compilation. Trigger: a host reading a project compilation with project references (the RamaniModelReader Design region names DevTools over MSBuildWorkspace) whose root composes a public contribution from a referenced project. Checked with one targeted command, a scratch console program calling ReadUnified on a root compilation that references a library compilation through ToMetadataReference(). Result: System.ArgumentException 'SyntaxTree is not part of the compilation' from UnifiedReplay.Follow line 147. Impact: one such model aborts the whole read, fragments included. The contract row says a Compose target not in the compilation is an error reading with no view drawn, and the package readme says the reader never throws. Fix: treat a target whose tree fails Compilation.ContainsSyntaxTree as missing and report RMR010. Recurrence: a reader test with a contribution in a referenced compilation that expects RMR010 and disabled views.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:56

Violation. A composed model that uses a UML profile cannot be read. ModelBuilder.ApplyProfile<TProfile>() is public API, and Apply(new X(...)) exists on ClassBuilder, EnumerationBuilder, AttributeBuilder, AssociationEndBuilder and StereotypeBuilder. Dispatch has no case for either, so it returns null and Step aborts with RMR004 as an error. The generic ClassBuilder.Operation<T> overloads are also excluded. Trigger: any Model.Named chain with .ApplyProfile<DomainProfile>() or a class lambda with .Apply(new AggregateRoot(...)). The org's class models use these calls widely, for example timewarp-architecture source/container-apps/web/features/admin/roles/roles-model.cs. Impact: Model.Build() succeeds, but the reading has no ModelDefinition and every view has CanRender false. The fragment ClassModel reader handles the same calls. The gap is not recorded in Results, Notes or the readme Limits. Fix: read the stereotypes as the fragment reader does, or at minimum skip ApplyProfile and Apply with an RMR001 warning so the model still draws, and list the limit in the readme. Recurrence: a test that reads a profiled composed model, plus a test that every public fluent method on the model builders has a Dispatch case.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:45

Violation. A view that selects more than one interaction, or more than one machine, has CanRender false with no diagnostic. Draw matches only Interactions: [one] and Machines.Count: 1. Trigger: .View("Flows", ViewKind.Interaction, v => v.ShowPackage("Ledger")) where Ledger owns two interactions, or Show with two machine names. Impact: documentation/unified-model.md says ShowPackage adds every element of that kind, and that CanRender is false only for a model-wide error or when the view has nothing to draw. This view has content, the author gets no reason, and Render throws 'has no model to draw' without a cause. The limit appears only in work.md Notes. Fix: draw the selected definitions. If one SVG per definition is the intended limit, add a view diagnostic that names the view and the selected elements, and state the rule in unified-model.md and the readme. Recurrence: tests for a two-interaction view and a two-machine view.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:38

Violation. A machine chain that is present but whose state enum does not resolve is reported as absent. When TState is not a concrete enum, MachineChainLocator.Extract returns a null MachineModel, and ReadMachine then names the reading with NameArgument, which is the argument's source text including the quotes ("Door" with quote characters). The comparison with machineLink.Name fails, so the branch at 'stateMachineReading.MachineModel is null', which should forward the machine's own diagnostics, is never reached for this case. If Named itself does not bind, there is no fragment at all and the result is the same. Trigger: Machine.Named<EntryState, object>("JournalEntryMachine") when EntryState is in a file the partial compilation lacks, or is generated code. Impact: the reading says 'Machine is absent from the compilation' (RMR012 warning, or RMR013 when Required) although the chain is there, and the real SM012 error is not attached to the model or its view. Fix: match on the constant value of the Named argument, and forward the chain's diagnostics when it is present but unreadable. Recurrence: a test with the machine source present and its enum missing.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:47

Violation. A Model.Named chain whose Named call does not bind is dropped with no reading and no diagnostic. The loop tests only GetSymbolInfo(...).Symbol. The fragment path (Classify) falls back to CandidateSymbols and gives an error reading with RMR003. Trigger: a mid-edit root such as Model.Named().Compose(...).Build(), where overload resolution fails and only a candidate symbol remains. Impact: Models omits the model, against the contract of one UnifiedModelReading per chain, so a host sees it vanish instead of seeing an error. Fix: extend Classify to return RamaniModelKind.Model for TimeWarp.Ramani.Models.Model.Named, use it in ReadUnified, and have Read skip that kind. This also removes the second copy of the root test. Recurrence: a test that an unbound Model.Named call yields one error reading and that Read still returns no model.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:162

Opportunity. A compile error in a contribution call is reported as a shape error. The calls.All check needs every call to bind to a ModelBuilder method, so an unbound call falls through to RMR011 'must return one fluent chain on its parameter', with a span on the whole method. Trigger: a contribution with .Depends("Ledger") missing its second argument. Impact: the body is one fluent chain, so the message is wrong and the failing call is not named. The same mistake in the root chain gives RMR003 at that call. Fix: reject only calls that bind to something other than a model builder method, or to Build, and let ChainReplayer.Bind report the unbound call as RMR003 with its own span. Recurrence: a test that expects RMR003 at the failing call in the contribution file.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:56

Opportunity. ModelViewReading.Elements is empty for class, interaction, use-case and package views. ElementsFor fills it only for a state-machine view. Trigger: any class view. RamaniModelReading documents Elements as what the reader found, the package readme lists Elements for each reading, and RamaniDiagramModelReader maps ramaniModelReading.Elements to the source link of each drawn shape. Impact: the DevTools reader in 091-004 gets no source links for four of the five view kinds unless it rebuilds the mapping from UnifiedModelReading.Elements. Fix: fill Elements from the declaring calls of the elements the view shows, using the spans UnifiedReplay already records, or state on the type and in the readme that hosts must use UnifiedModelReading.Elements. Recurrence: a test that a class view's Elements contains its shown class with the contribution file path.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:5

Opportunity. The Design regions do not cover the new behavior. The RamaniModelReader Design region describes only Read and says a host gets one RamaniModelReading per Build chain, with no entry for ReadUnified, its partial and Required modes, or the skipped Build inside a contribution. reader-diagnostics.cs says RMR001 to RMR014 in Purpose, but its Design list stops at RMR009. The new unified-replay.cs, unified-replay.dispatch.cs and unified-model-reading.cs have no Design region, while the other replay files explain their dispatch and failure rules. Impact: the reasons for expanding Compose before replay, for one Contributions set covering both repeats and cycles, and for stopping replay on any composition error are not recorded where the next editor looks. Fix: add the ReadUnified section, add RMR010 to RMR014 to the Design list, and give the new files short Design regions.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: glossary.md:46

Opportunity. Documentation drift. The 'Static reader' entry still gives the reader's own diagnostics as RMR001 to RMR009 and describes only one reading per fragment chain. This change adds RMR010 to RMR014 and ReadUnified. Fix: update the range to RMR014 and mention that ReadUnified reads composed models, with one drawing per view.

## Reviewer summary

Round 1 review of task 091-003 at 8ba6320 (ReadUnified, UnifiedReplay, UnifiedModelReading, readme and tests). The core shape matches the contract: Read stays fragment-only, Compose is followed across trees, nested Build calls are skipped, elements carry the contribution file path, and partial and Required machine resolution behave as specified on the tested paths. The implementer restatement matches the original task, so there is no misread to record.

Nine findings are open: five bugs, three suggestions and one nit.
- M1: ReadUnified throws when a Compose target comes from a referenced project's compilation. The contract requires an RMR010 error reading.
- M2: a composed model that uses ApplyProfile or Apply loses every view to RMR004.
- M3: a view that selects two or more interactions or machines cannot draw and gives no reason.
- M4: a machine chain that is present but whose state enum does not resolve is reported as absent.
- M5: a Model.Named call that does not bind disappears instead of giving an error reading.
- M6 to M9: a misleading RMR011 for compile errors in a contribution, empty Elements on four of the five view kinds, Design regions that do not cover the new code, and a stale glossary range.

I ran one targeted command. A throwaway console program in /tmp, since removed, called ReadUnified against the already built DLLs to check M1, and it reproduced the exception. M2 to M9 come from reading the code. I did not run the build, tests, audit or hooks. The recorded results cover the change (build with zero errors, eight of eight tests in the new class, audit with zero failures), but no recorded test covers the M1 to M5 cases. I changed no product files and no kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
