# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9d2765a0e68717aeba3885c324b7a1917aaf40b3..f23d37980fad9e86e8961b4919f05bf80b99fb4a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:18

Violation. A Model.Named(...)...Build() chain whose root does not bind vanishes from the sidebar with no diagnostic. The base Design region (ramani-diagram-model-reader.cs, 'is not dropped: it becomes a reading with no drawing') and the readme Diagnostics section ('A ...Build() chain whose root call does not bind is still listed') both promise an entry. The override of ReadCompilation iterates only ReadUnified(...).Models and never reaches the MarkerChains/UnreadChain fallback. Trigger (produced, a mid-edit or mistyped qualifier or namespace): `Ramani.Modls.Model.Named("Books")...Build()`, a file in `namespace Acme.Model;`, or an ambiguous `Model`. Checked with one targeted throwaway console probe (`dotnet run` in /tmp against the built test DLLs), to see whether the fallback was lost: the model view reader returned no entries for all three, while RamaniClassModelReader on the equivalent `namespace Acme.ClassModel;` file returned an entry with CS0234 and 'this ClassModel.Named chain does not read'. Impact: a broken edit removes the diagrams instead of dimming the last drawing under a reason. Fix: share the base fallback, so each MarkerChains result with no matching UnifiedModelReading (compare RamaniSourceSpan.Start) becomes an UnreadChain reading, then sort by line. Do not report a Model.Named chain that ReadUnified skips on purpose because it sits inside a contribution method. Optional while there: the marker text 'Model.Named' is also a substring of ClassModel.Named, UseCaseModel.Named and PackageModel.Named, so returning early when MarkerChains is empty avoids a needless compile of those files (about 4.6 ms per read in the probe). Recurrence: a model-views.cs test for an unbound root, like ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-ramani-devtools/readers/ramani-diagram-model-reader.cs:100

Violation. A syntax error elsewhere in the model is not reported, and the view is drawn as if the file were clean. ToModelReading collects SourceFile.SyntaxErrors for the node at the reading's span. For a fragment that is the whole chain. For a ModelViewReading it is only the View call, whose invocation node reaches back to the root but not forward to later calls, and not to the root chain when the view is in a contribution. The base Design region and the readme say syntax errors inside the chain are diagnostics and that any error suppresses the SVG. Trigger (produced, a mid-edit missing comma): `Model.Named("Books").View("Core", ViewKind.Class, v => v.Show("Entry")).Package("Ledger", p => p.Class("Entry", c => c.Attribute("State" "string"))).Build()`. Checked with the same targeted probe, to see whether the view span hides the error: the SVG was drawn with zero diagnostics. The same happened with the view in a composed contribution and the missing comma in the root. With the Package before the View, CS1003 was reported and nothing was drawn. Impact: whether a broken model is reported depends on call order. Fix: for view readings, collect syntax errors from the whole model, meaning the UnifiedModelReading root chain span plus the view's own contribution chain, without duplicates, and pass them to ToModelReading. Recurrence: a model-views.cs test with the View before a Package that has a syntax error, expecting a CS error and a null SVG.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-devtools/readers/ramani-model-view-reader.cs:23

Opportunity. The root fallback entry requires HasErrors, so a model whose view was skipped with only a warning gives no entry and no reason. Trigger (produced by an ordinary edit): the model's only View takes a name that is not a compile-time constant, for example `.View(System.Environment.NewLine, ViewKind.Class, ...)`. UnifiedReplay.Expand records no view for it, and ChainReplayer reports a skipped call as an RMR001 warning, which the reader discards. Checked with the same targeted probe: no entries were returned. Impact: the author sees neither a drawing nor an explanation, although the base Design region says a reading never has neither. Fix: when Views is empty, publish the root entry if Diagnostics is not empty, rather than only when HasErrors is true. A clean model that declares no view should still publish nothing. Recurrence: a model-views.cs test for a non-constant view name expecting one entry that carries the warning.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-ramani-devtools/readme.md:32

Opportunity (documentation drift). The readme says clicking a drawn lifeline copies a reference to the call that declares it. That does not hold for the new interaction model views. ModelViewReading.ElementsFor returns only the interaction's own name for ViewKind.Interaction (source/timewarp-ramani-roslyn/readings/unified-model-reading.cs, asserted in tests/timewarp-ramani-roslyn-tests/reader/unified-models.cs:163), so ElementReferences has no lifeline names to map. Trigger (produced): click a lifeline in any interaction view. This is from reading the code; I did not run it. Impact: the readme promises a click that does nothing. Fix: qualify the sentence so lifeline references apply to the Interactions fragment reader and not to interaction model views. Supplying lifeline spans belongs to TimeWarp.Ramani.Roslyn, outside this task. Recurrence: if the Roslyn reading later gains lifeline elements, a DevTools test on Elements for an interaction view would keep the sentence true.

## Reviewer notes

Reviewed the full diff against task.md, the implementer restatement and the Readers section of documentation/unified-model.md, together with the code it reaches: RamaniModelReader.ReadUnified, UnifiedReplay, ModelViewReading, ChainReplayer, ChainSyntax and the existing DevTools reader tests. The restatement matches the task. Registration, the new diagram kind, the added TimeWarp.Ramani.Models reference and global using, per-view naming, partial machine resolution, the unresolved Compose path and the unchanged fragment path all follow the contract. The weak point is the ReadCompilation override: it skips the base reader's handling of unread chains (M1), narrows syntax error collection to the view call (M2), and drops warnings when no view was read (M3). M4 is a readme sentence that does not hold for interaction views. The recorded Results cover the build, the DevTools tests and the audit, but no recorded test exercises the M1, M2 or M3 cases. No check was silenced or weakened: the changed assertions in provider-registration.cs follow from the seventh reader the task asks for. Conclusion: sound design, and a small fix pass is needed before approval.
