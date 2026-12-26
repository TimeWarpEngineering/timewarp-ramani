# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 16293eacd3003aad3968678af32e94817d602035..d32c326e93f0398c6a406e4945400021755a5819
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-ramani-pele-tests/adapter/generated-diagram.cs:103

Violation, resolved. Round 1: label-escaping assertions were deleted while the escaping code still ships and now feeds generated C# literals. Fix pass 2 added MarkupMachine in mapping-machines.cs, with lambdas holding <b>, &, *, _, $$, fa:fa-car, a backslash and the fl ligature. Lambda_Should_EscapePeleMarkupAndPreserveTheDisplayedSource runs it through the generated Diagram and checks the exact entities in the statements and the original text in the SVG. ShouldNotContain("<b>") can fail again because the input now contains that markup. Both the Pele escaping and the C# literal layer are covered.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:148

Opportunity, resolved. Round 1: every read of Diagram built a new definition, so DiagramBase redrew on each parent render. The generator now emits `Diagram { get; } = new(...)`. DiagramBase.OnParametersSet compares by reference, so an unchanged Definition no longer causes a redraw. Sharing is safe: the record is immutable and its static factory builds new statements for each StateDb. Diagram_Should_ReuseTheDefinition checks the reference identity.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/mermaid-emitter.pele.cs:2

Opportunity, resolved. Round 1: region text and test names described the old structure. The Purpose now names both the Roslyn reader and the generator's Diagram property. The mermaid-emitter.cs Design region lists mermaid-emitter.pele.cs. The test file and class are renamed to generated-diagram.cs and GeneratedDiagram_Given_, and no product or test file still uses the old name.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:7

Opportunity. The "Emitted surface" list in the Design region names the Mermaid const but omits the new Diagram property, which is emitted when the machine's project references the Pele adapter. Trigger (produced): a reader using that list to learn what the generator emits. Impact: the list is incomplete; behavior is unaffected. Fix: add one line for Diagram that states its condition and that the definition is shared. Recurrence: none worth automating. Wontfix rationale: the emitted XML summary and the Purpose of mermaid-emitter.pele.cs already describe the property, so this does not justify another fix pass. Add the line when the file is next edited.

## Evidence

- page.png

## Reviewer summary

Round 2 reviewed the fix pass for task 088 at commit d32c326. All three round 1 findings are fixed, and nothing is open.

- M1 (bug), fixed: a new test draws a machine whose entry and exit lambdas contain `<b>`, `&`, `*`, `_`, `$$`, `fa:`, a backslash and the fl ligature. It checks both the escaped statement text and the original text shown in the SVG.
- M2 (suggestion), fixed: the generated `Diagram` property now holds one shared definition, so the Blazor component can skip redraws when it is used the way the readme shows. A test checks that two reads return the same object.
- M3 (nit), fixed: the region text names both users of the Pele mapping, and the old StatementWriter test file and class are renamed to GeneratedDiagram.
- M4 (nit), new and accepted as wontfix: the "Emitted surface" list at the top of machine-emitter.cs does not mention the `Diagram` property. Behavior is unaffected, so it does not hold the walk. Add the line when that file is next edited.

The goal restatement matches the task, so I recorded no misread. The demo page screenshot reads correctly as a product page.

I ran no build, test or audit. The implementer's record in work.md reports a passing build, 24 passing Adapter tests and a clean audit after the fix. I updated the review section of work.md and wrote review/disposition.md with the outcome accepted-exceptions. Both are unstaged for the host.

One thing to know before merging: the branch was 11 commits behind master when I checked, without fetching.
