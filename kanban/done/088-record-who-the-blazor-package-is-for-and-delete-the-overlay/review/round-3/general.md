# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 9267284c3501ba2ea80f72ff36264c7326695b2b..61e7f1ee97ecc06166c275507a2f2e0166318275
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-ramani-pele-tests/adapter/generated-diagram.cs:103

Violation, resolved in fix pass 2. Label-escaping assertions had been deleted while the escaping code still ships and feeds generated C# literals. MarkupMachine and Lambda_Should_EscapePeleMarkupAndPreserveTheDisplayedSource now cover both the Pele escaping and the C# literal layer. The round 3 delta does not touch this code.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:148

Opportunity, resolved in fix pass 2. Every read of Diagram built a new definition, so the Blazor component redrew on each parent render. The generator now emits one shared definition, and Diagram_Should_ReuseTheDefinition checks the reference identity. The round 3 delta does not change the emitted code.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-ramani-generators/emitters/mermaid-emitter.pele.cs:2

Opportunity, resolved in fix pass 2. Region text and test names described the old structure. The Purpose now names both users of the mapping, the Partial files note lists the file, and the tests are renamed to GeneratedDiagram. The round 3 delta does not touch these files.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-generators/emitters/machine-emitter.cs:7

Opportunity. The "Emitted surface" list in the Design region omits the conditional Diagram property. Trigger (produced): a reader using that list to learn what the generator emits. Impact: the list is incomplete; behavior is unaffected. Fix: add one line for Diagram with its condition. Recurrence: none worth automating. Wontfix rationale: the emitted XML summary and the Purpose of mermaid-emitter.pele.cs already describe the property, so it does not justify another fix pass. Add the line when the file is next edited.

## Reviewer notes

Reviewed the delta d32c326..61e7f1e. The only product change is source/timewarp-ramani-generators/ramani-generator.cs; the rest is the task kitchen. The log of CI run 52007729918 shows one failed test, EditingOneChain_Should_CacheTheOtherSourceOutput. It selects output steps whose direct input is named MachineResult. The Combine with the Pele check had put an unnamed step between that name and the source output. The fix moves WithTrackingName to the combined value. The combined value is a tuple of an equatable record and a bool, so an unedited machine still compares equal and stays cached. The diagnostics output still depends on the compilation and no longer matches the filter, which is what the test's Design region intends. The test file is unchanged, so the check was not weakened. The updated Design text in ramani-generator.cs matches the code. The work.md record covers the change with a passing build and both MachineRules tests. The goal restatement matches the task, so there is no misread to record. I also compared the branch with origin/master: the only product change there is in interaction.cs, which this branch does not touch, and a read-only merge check of 61e7f1e showed no conflicts. The screenshot reads correctly as a product page. No new findings.
