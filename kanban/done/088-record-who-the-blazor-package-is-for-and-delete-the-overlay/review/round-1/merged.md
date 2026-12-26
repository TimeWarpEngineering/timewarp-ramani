# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9267284c3501ba2ea80f72ff36264c7326695b2b..16293eacd3003aad3968678af32e94817d602035
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-ramani-pele-tests/adapter/statement-writer.cs:82

Violation. Label-escaping assertions were deleted while the escaping code still ships. Trigger (produced): any guard or behavior lambda containing `<`, a backslash (such as "\n"), `*`, `$$`, an `fa:fa-` icon or the fl ligature now reaches MermaidEmitter.PeleLabel and then SymbolDisplay.FormatLiteral in PeleSourceWriter. Master had Text_Should_EscapeWhatPeleReadsAsMarkup, which pinned every escaped character, and Svg_Should_ShowTheOriginalText, which rendered `<b>x</b> & *y*` and `$$z$$ fa:fa-car \n` as behavior labels. The first test was removed and the second lost those inputs, so its `svg.ShouldNotContain("<b>")` can no longer fail. The new Lambda_Should_EscapeMarkupInTheGeneratedLabel checks only `>`. The snapshots happen to cover `&`, `$`, `:`, `_` and `*`, but no test or snapshot covers `<`, backslash or the ligature. The work.md record gives no reason for dropping them. Impact: a regression in the escaping, or in the new C# literal layer on top of it, would inject markup or change label text with all tests green. Fix: add lambdas with those characters to a machine in mapping-machines.cs (for example string literals holding `<b>x</b> & *y*` and `$$z$$ fa:fa-car \n`, plus the ligature), and assert both the generated statement text and the text shown in the SVG. Recurrence: that test, run through the generated Diagram, covers both layers.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:148

Opportunity. The generated property is `Diagram => new(...)`, so every read returns a new StateDiagramDefinition. DiagramBase.OnParametersSet skips a redraw only when ReferenceEquals(Definition, DrawnDefinition) holds. Trigger (produced): the readme tells Blazor authors to pass `TaskPhaseMachine.Diagram` to StateMachineDiagram. Written inline as `Definition="TaskPhaseMachine.Diagram"`, each parent render passes a new reference, so Pele lays out and renders the whole SVG again. The demo hides this because DiagramStage caches definitions by name. Impact: the redraw policy stated in the DiagramBase Design region does not work for the documented usage. This is from reading the code, not from a measurement. Fix: emit `public static ... Diagram { get; } = new(...);`. The record is immutable and its factory builds fresh statements for each StateDb, so one shared instance is safe. Recurrence: a test asserting that two reads of a machine's Diagram return the same reference.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/mermaid-emitter.pele.cs:1

Opportunity. Region text and names still describe the old structure. Trigger (produced): a reader opening these files. (1) The Purpose of mermaid-emitter.pele.cs says it maps a model so a machine found in source draws "without its generated code", but the same writer now also produces the generated Diagram property. (2) The "Partial files" note in the mermaid-emitter.cs Design region lists only mermaid-emitter.diagram.cs and omits the new mermaid-emitter.pele.cs. (3) tests/timewarp-ramani-pele-tests/adapter/statement-writer.cs and its class StatementWriter_Given_ are named after the deleted StatementWriter type. Impact: the stated intent is misleading; behavior is unaffected. Fix: update the Purpose to name both users (the Roslyn reader and the generator), add the file to the Partial files note, and rename the test file and class after the generated diagram mapping. The recorded test commands filter by the Adapter tag, so they keep working. Recurrence: none worth automating.

## Evidence

- page.png

## Reviewer summary

Round 1 reviewed commit 16293ea against task 088. The design is sound and all three card items are met, but I left three findings open: one bug, one suggestion and one nit.

- What changed: the generator now emits a `Diagram` property with guard and behavior labels from source. The delegate-based renderer and the observed-edge overlay are gone, and the Blazor package's intended user is recorded in the Design region of `diagram-base.cs`.
- M1 (bug): the change deleted the tests that pin how label text is escaped, while the escaping code still ships and now feeds generated C# literals. The kitchen gives no reason for the deletion.
- M2 (suggestion): `Diagram` builds a new object on every read, so the Blazor component redraws the SVG on every parent render when it is used the way the readme shows.
- M3 (nit): some region text and test names describe the old structure.

I checked for other users of the removed APIs in the local TimeWarp checkouts. Muundo uses only the conformance package. The timewarp-jenzi repo mentions the old API only in video notes pinned to an older commit. I found no broken caller.

I ran no build, test or audit. The recorded results in `work.md` cover the changed areas. I found no misread between the goal restatement and the task. I added a short Review note to `work.md` saying the disposition waits on a fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
