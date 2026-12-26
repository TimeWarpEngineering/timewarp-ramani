# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 16293eacd3003aad3968678af32e94817d602035..d32c326e93f0398c6a406e4945400021755a5819
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-ramani-pele-tests/adapter/generated-diagram.cs:103

Violation, resolved. Round 1: label-escaping assertions were deleted while the escaping code still ships and now feeds generated C# literals. Fix pass 2 added MarkupMachine in mapping-machines.cs, with lambdas holding <b>, &, *, _, $$, fa:fa-car, a backslash and the fl ligature. Lambda_Should_EscapePeleMarkupAndPreserveTheDisplayedSource runs it through the generated Diagram and checks the exact entities in the statements and the original text in the SVG. ShouldNotContain("<b>") can fail again because the input now contains that markup. Both the Pele escaping and the C# literal layer are covered.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:148

Opportunity, resolved. Round 1: every read of Diagram built a new definition, so DiagramBase redrew on each parent render. The generator now emits `Diagram { get; } = new(...)`. DiagramBase.OnParametersSet compares by reference, so an unchanged Definition no longer causes a redraw. Sharing is safe: the record is immutable and its static factory builds new statements for each StateDb. Diagram_Should_ReuseTheDefinition checks the reference identity.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/mermaid-emitter.pele.cs:2

Opportunity, resolved. Round 1: region text and test names described the old structure. The Purpose now names both the Roslyn reader and the generator's Diagram property. The mermaid-emitter.cs Design region lists mermaid-emitter.pele.cs. The test file and class are renamed to generated-diagram.cs and GeneratedDiagram_Given_, and no product or test file still uses the old name.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:7

Opportunity. The "Emitted surface" list in the Design region names the Mermaid const but omits the new Diagram property, which is emitted when the machine's project references the Pele adapter. Trigger (produced): a reader using that list to learn what the generator emits. Impact: the list is incomplete; behavior is unaffected. Fix: add one line for Diagram that states its condition and that the definition is shared. Recurrence: none worth automating. Wontfix rationale: the emitted XML summary and the Purpose of mermaid-emitter.pele.cs already describe the property, so this does not justify another fix pass. Add the line when the file is next edited.

## Reviewer notes

Reviewed the delta since round 1 (16293ea..d32c326): the generated Diagram property, the region text in the two Mermaid emitter files, the renamed and extended Adapter tests, the new MarkupMachine fixture, and the updated work.md record. Also read the code the delta reaches: PeleLabel, StateDiagramDefinition, DiagramBase, and the readme, demo and AOT sample uses of Diagram. M1, M2 and M3 are resolved. The cached definition is safe to share because each rendering builds new statements. The restored escaping test covers every character PeleLabel replaces except control characters, and it goes through the generated code and the SVG. The recorded validation covers the delta: a passing build, 24 Adapter tests including the new ones, and an audit with 0 failures. The goal restatement matches the task, so there is no misread to record. One new nit, M4, is accepted as wontfix. I viewed page.png as a product page: the heading ReviewLoopMachine matches the selected list item, the State tab is active, and guard and behavior labels are readable and sit on their transitions. The output-limit button is clearly labeled and placed beside the heading. The diagram's own title, task-work-review, is the machine's declared name, so it does not conflict with the heading. No gates and no targeted commands were run.
