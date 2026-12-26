# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9267284c3501ba2ea80f72ff36264c7326695b2b..16293eacd3003aad3968678af32e94817d602035
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-ramani-pele-tests/adapter/statement-writer.cs:82

Violation. Label-escaping assertions were deleted while the escaping code still ships. Trigger (produced): any guard or behavior lambda containing `<`, a backslash (such as "\n"), `*`, `$$`, an `fa:fa-` icon or the fl ligature now reaches MermaidEmitter.PeleLabel and then SymbolDisplay.FormatLiteral in PeleSourceWriter. Master had Text_Should_EscapeWhatPeleReadsAsMarkup, which pinned every escaped character, and Svg_Should_ShowTheOriginalText, which rendered `<b>x</b> & *y*` and `$$z$$ fa:fa-car \n` as behavior labels. The first test was removed and the second lost those inputs, so its `svg.ShouldNotContain("<b>")` can no longer fail. The new Lambda_Should_EscapeMarkupInTheGeneratedLabel checks only `>`. The snapshots happen to cover `&`, `$`, `:`, `_` and `*`, but no test or snapshot covers `<`, backslash or the ligature. The work.md record gives no reason for dropping them. Impact: a regression in the escaping, or in the new C# literal layer on top of it, would inject markup or change label text with all tests green. Fix: add lambdas with those characters to a machine in mapping-machines.cs (for example string literals holding `<b>x</b> & *y*` and `$$z$$ fa:fa-car \n`, plus the ligature), and assert both the generated statement text and the text shown in the SVG. Recurrence: that test, run through the generated Diagram, covers both layers.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:148

Opportunity. The generated property is `Diagram => new(...)`, so every read returns a new StateDiagramDefinition. DiagramBase.OnParametersSet skips a redraw only when ReferenceEquals(Definition, DrawnDefinition) holds. Trigger (produced): the readme tells Blazor authors to pass `TaskPhaseMachine.Diagram` to StateMachineDiagram. Written inline as `Definition="TaskPhaseMachine.Diagram"`, each parent render passes a new reference, so Pele lays out and renders the whole SVG again. The demo hides this because DiagramStage caches definitions by name. Impact: the redraw policy stated in the DiagramBase Design region does not work for the documented usage. This is from reading the code, not from a measurement. Fix: emit `public static ... Diagram { get; } = new(...);`. The record is immutable and its factory builds fresh statements for each StateDb, so one shared instance is safe. Recurrence: a test asserting that two reads of a machine's Diagram return the same reference.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-ramani-generators/emitters/mermaid-emitter.pele.cs:1

Opportunity. Region text and names still describe the old structure. Trigger (produced): a reader opening these files. (1) The Purpose of mermaid-emitter.pele.cs says it maps a model so a machine found in source draws "without its generated code", but the same writer now also produces the generated Diagram property. (2) The "Partial files" note in the mermaid-emitter.cs Design region lists only mermaid-emitter.diagram.cs and omits the new mermaid-emitter.pele.cs. (3) tests/timewarp-ramani-pele-tests/adapter/statement-writer.cs and its class StatementWriter_Given_ are named after the deleted StatementWriter type. Impact: the stated intent is misleading; behavior is unaffected. Fix: update the Purpose to name both users (the Roslyn reader and the generator), add the file to the Partial files note, and rename the test file and class after the generated diagram mapping. The recorded test commands filter by the Adapter tag, so they keep working. Recurrence: none worth automating.

## Reviewer notes

Reviewed the whole diff from master to 16293ea: the generator emitter and its Pele gating, the shared PeleWriter, the Roslyn reader's writer, the Pele and Packages.Pele adapters, the Blazor component, the demo, the AOT sample, the readme, the tests and the statement snapshot changes. I also read the deleted run-time StatementWriter to compare behavior.

Task fit: RR-diagrams-05 is met because labels now come from source. RR-diagrams-10 is met because the intended user is recorded in the Design region of diagram-base.cs and the observed overlay is deleted from the writer, the public API and the Roslyn reading. RR-hosts-10 was already delivered by task 079, and I confirmed that all six pages use DiagramStage and the shared demo-diagram class. The goal restatement matches the task, so there is no misread.

Correctness: the shared writer keeps the previous reader's statement order, ids and escaping. The direction statement is still inserted first. Statements are created fresh for each StateDb, so layout cannot mutate shared state. The Diagram property is emitted only when the compilation can see the Pele adapter type, and that check reduces to a bool, so it does not break incremental caching. The new mermaid-emitter.pele.cs file is picked up by the Roslyn project's existing link pattern.

Consumers: a search of the local TimeWarp checkouts found no code that calls the removed overloads. Muundo references only the Packages conformance package.

Recorded gates: the build, focused tests, AOT sample run and audit in work.md cover the changed areas. I did not rerun any of them.

Page: in page.png the ReviewLoopMachine heading matches the selected list item and the drawing. Guard and behavior labels are readable, notes sit beside their composite states, and the output-limit button is placed sensibly. No page finding.

Conclusion: the approach is right. Escaping test coverage should be restored (M1), the generated property should return one stable instance (M2), and stale region text and test names should be corrected (M3).
