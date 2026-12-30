# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d73ab8df2fbd9bbf374acd32060466a83e06da57..8ba63201c63306ffb3c6d332e0e2d8e4a27abc2d
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:147

Violation. ReadUnified throws when the Compose target is declared in a referenced project's compilation. Follow accepts any symbol that has DeclaringSyntaxReferences, then calls semanticModel.Compilation.GetSemanticModel(syntaxNode.SyntaxTree). For a CompilationReference, that tree belongs to the other compilation. Trigger: a host reading a project compilation with project references (the RamaniModelReader Design region names DevTools over MSBuildWorkspace) whose root composes a public contribution from a referenced project. Checked with one targeted command, a scratch console program calling ReadUnified on a root compilation that references a library compilation through ToMetadataReference(). Result: System.ArgumentException 'SyntaxTree is not part of the compilation' from UnifiedReplay.Follow line 147. Impact: one such model aborts the whole read, fragments included. The contract row says a Compose target not in the compilation is an error reading with no view drawn, and the package readme says the reader never throws. Fix: treat a target whose tree fails Compilation.ContainsSyntaxTree as missing and report RMR010. Recurrence: a reader test with a contribution in a referenced compilation that expects RMR010 and disabled views.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.dispatch.cs:56

Violation. A composed model that uses a UML profile cannot be read. ModelBuilder.ApplyProfile<TProfile>() is public API, and Apply(new X(...)) exists on ClassBuilder, EnumerationBuilder, AttributeBuilder, AssociationEndBuilder and StereotypeBuilder. Dispatch has no case for either, so it returns null and Step aborts with RMR004 as an error. The generic ClassBuilder.Operation<T> overloads are also excluded. Trigger: any Model.Named chain with .ApplyProfile<DomainProfile>() or a class lambda with .Apply(new AggregateRoot(...)). The org's class models use these calls widely, for example timewarp-architecture source/container-apps/web/features/admin/roles/roles-model.cs. Impact: Model.Build() succeeds, but the reading has no ModelDefinition and every view has CanRender false. The fragment ClassModel reader handles the same calls. The gap is not recorded in Results, Notes or the readme Limits. Fix: read the stereotypes as the fragment reader does, or at minimum skip ApplyProfile and Apply with an RMR001 warning so the model still draws, and list the limit in the readme. Recurrence: a test that reads a profiled composed model, plus a test that every public fluent method on the model builders has a Dispatch case.

### M3 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:45

Violation. A view that selects more than one interaction, or more than one machine, has CanRender false with no diagnostic. Draw matches only Interactions: [one] and Machines.Count: 1. Trigger: .View("Flows", ViewKind.Interaction, v => v.ShowPackage("Ledger")) where Ledger owns two interactions, or Show with two machine names. Impact: documentation/unified-model.md says ShowPackage adds every element of that kind, and that CanRender is false only for a model-wide error or when the view has nothing to draw. This view has content, the author gets no reason, and Render throws 'has no model to draw' without a cause. The limit appears only in work.md Notes. Fix: draw the selected definitions. If one SVG per definition is the intended limit, add a view diagnostic that names the view and the selected elements, and state the rule in unified-model.md and the readme. Recurrence: tests for a two-interaction view and a two-machine view.

### M4 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:38

Violation. A machine chain that is present but whose state enum does not resolve is reported as absent. When TState is not a concrete enum, MachineChainLocator.Extract returns a null MachineModel, and ReadMachine then names the reading with NameArgument, which is the argument's source text including the quotes ("Door" with quote characters). The comparison with machineLink.Name fails, so the branch at 'stateMachineReading.MachineModel is null', which should forward the machine's own diagnostics, is never reached for this case. If Named itself does not bind, there is no fragment at all and the result is the same. Trigger: Machine.Named<EntryState, object>("JournalEntryMachine") when EntryState is in a file the partial compilation lacks, or is generated code. Impact: the reading says 'Machine is absent from the compilation' (RMR012 warning, or RMR013 when Required) although the chain is there, and the real SM012 error is not attached to the model or its view. Fix: match on the constant value of the Named argument, and forward the chain's diagnostics when it is present but unreadable. Recurrence: a test with the machine source present and its enum missing.

### M5 — Severity: bug — Status: open

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:47

Violation. A Model.Named chain whose Named call does not bind is dropped with no reading and no diagnostic. The loop tests only GetSymbolInfo(...).Symbol. The fragment path (Classify) falls back to CandidateSymbols and gives an error reading with RMR003. Trigger: a mid-edit root such as Model.Named().Compose(...).Build(), where overload resolution fails and only a candidate symbol remains. Impact: Models omits the model, against the contract of one UnifiedModelReading per chain, so a host sees it vanish instead of seeing an error. Fix: extend Classify to return RamaniModelKind.Model for TimeWarp.Ramani.Models.Model.Named, use it in ReadUnified, and have Read skip that kind. This also removes the second copy of the root test. Recurrence: a test that an unbound Model.Named call yields one error reading and that Read still returns no model.

### M6 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-roslyn/replay/unified-replay.cs:162

Opportunity. A compile error in a contribution call is reported as a shape error. The calls.All check needs every call to bind to a ModelBuilder method, so an unbound call falls through to RMR011 'must return one fluent chain on its parameter', with a span on the whole method. Trigger: a contribution with .Depends("Ledger") missing its second argument. Impact: the body is one fluent chain, so the message is wrong and the failing call is not named. The same mistake in the root chain gives RMR003 at that call. Fix: reject only calls that bind to something other than a model builder method, or to Build, and let ChainReplayer.Bind report the unbound call as RMR003 with its own span. Recurrence: a test that expects RMR003 at the failing call in the contribution file.

### M7 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-roslyn/readings/unified-model-reading.cs:56

Opportunity. ModelViewReading.Elements is empty for class, interaction, use-case and package views. ElementsFor fills it only for a state-machine view. Trigger: any class view. RamaniModelReading documents Elements as what the reader found, the package readme lists Elements for each reading, and RamaniDiagramModelReader maps ramaniModelReading.Elements to the source link of each drawn shape. Impact: the DevTools reader in 091-004 gets no source links for four of the five view kinds unless it rebuilds the mapping from UnifiedModelReading.Elements. Fix: fill Elements from the declaring calls of the elements the view shows, using the spans UnifiedReplay already records, or state on the type and in the readme that hosts must use UnifiedModelReading.Elements. Recurrence: a test that a class view's Elements contains its shown class with the contribution file path.

### M8 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-roslyn/ramani-model-reader.cs:5

Opportunity. The Design regions do not cover the new behavior. The RamaniModelReader Design region describes only Read and says a host gets one RamaniModelReading per Build chain, with no entry for ReadUnified, its partial and Required modes, or the skipped Build inside a contribution. reader-diagnostics.cs says RMR001 to RMR014 in Purpose, but its Design list stops at RMR009. The new unified-replay.cs, unified-replay.dispatch.cs and unified-model-reading.cs have no Design region, while the other replay files explain their dispatch and failure rules. Impact: the reasons for expanding Compose before replay, for one Contributions set covering both repeats and cycles, and for stopping replay on any composition error are not recorded where the next editor looks. Fix: add the ReadUnified section, add RMR010 to RMR014 to the Design list, and give the new files short Design regions.

### M9 — Severity: nit — Status: open

- Location: glossary.md:46

Opportunity. Documentation drift. The 'Static reader' entry still gives the reader's own diagnostics as RMR001 to RMR009 and describes only one reading per fragment chain. This change adds RMR010 to RMR014 and ReadUnified. Fix: update the range to RMR014 and mention that ReadUnified reads composed models, with one drawing per view.

## Reviewer notes

Reviewed the full source and test diff against the original task, the implementer restatement and the Readers, Typed links, Composition and Diagnostics sections of documentation/unified-model.md. Also read the code it reaches: ChainReplayer, StaticArgument, InteractionReplay, MachineChainLocator, the TimeWarp.Ramani.Model builders and validator, and the DevTools reader that 091-004 will build on. The restatement matches the task. Read keeps its fragment-only behavior, both ReadUnified overloads have the specified signatures, the RMR ids follow the contract order, state id comparison covers nested states as the runtime hook does, and model-wide errors disable every view. The defects are in inputs the tests do not cover: a contribution from a referenced compilation throws, profile calls make the whole model unreadable, multi-selection views fail without a reason, a present but unreadable machine is called absent, and an unbound root is dropped. The recorded build, test and audit results cover the change as written, so no gate was re-run. One targeted scratch program confirmed M1. The other findings rest on code reading. Conclusion: a fix pass is needed.
