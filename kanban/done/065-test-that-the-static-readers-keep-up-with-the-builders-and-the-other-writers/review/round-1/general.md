# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 44517f1e68fbc4867d16e949cea35a4f473eb870..8b38603ca3e48ed8383b85d8d1733378bb5e36cc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-ramani-roslyn-tests/reader/machine-statements.cs:46

Violation. The test leaves out the third writer the card names, so the only remaining duplicate mapping is still unchecked. RR-static-readers-07 lists GEN/emitters/mermaid-emitter*.cs as one of the three writers, and the card says to compare the statements of all three. The static reader (MachinePeleWriter) and the generated Diagram (PeleSourceWriter) both inherit MermaidEmitter.PeleWriter<T>.Write, and RamaniStateDiagram.ToStateDb only calls the generated CreateStatements. All three compared paths therefore share one mapping, and the adapter check on line 47 compares the factory with itself. The independent copy is MermaidEmitter.Diagram (source/timewarp-ramani-generators/emitters/mermaid-emitter.diagram.cs), which repeats the ids, statement order, nesting and style classes by hand. Trigger (produced): someone changes the order, an edge or a style class in PeleWriter.Write or in Diagram.Write but not in the other. Impact: this test stays green while the Mermaid text and the Pele drawing disagree. The separate snapshots do not compare the two either. Fix: for each example machine, also reduce the Mermaid text (the generated Mermaid constant or stateMachineReading.ToMermaid()) to the same label-free structure and compare it with the Pele statements taken before SetRootDoc, where [*] is still literal. Pele does not parse Mermaid, but the emitter writes few line forms: `A --> B`, `state ".." as Id` with an optional `{`, `Id : text`, `state Id <<choice>>`, `note left of` / `note right of` to `end note`, `--`, `}`, `classDef` and `class`. Skip the front matter, the header and `%%` comments, and map each `--` to a divider without its id. Then correct the Design region and the work.md Notes, which describe the three public paths as the three writers. Recurrence: the extended test itself.

## Reviewer notes

Reviewed the full diff against the card, the goal restatement, the original RR-static-readers-07 and -08 findings, and the code under test: the PeleWriter base, PeleSourceWriter, MachinePeleWriter, the Mermaid Diagram writer, the runtime adapter, the three replay tables and the seven builders.

Replay coverage: correct. The receiver lookup finds the separate InteractionBuilder method and the six nested switches. `when` arms still count by name. All seven builders are sealed with no base class, so DeclaredOnly misses nothing. Overloads share coverage by name, as the card allows. Build is handled outside the tables.

Diagram statements: the walk covers order, nesting, endpoints, note positions, state types and styles. It throws on an unknown statement type, and the count check catches a new example machine that is not listed. Leaving labels out is allowed by the card. The gap is M1: every compared path runs the same PeleWriter mapping, and the separate Mermaid writer is not compared.

Project changes: the generator is referenced as an analyzer and the example files are linked, which suits the new test. The recorded Results cover the build, both new classes and the audit, but not a run of the whole Roslyn test project. The restatement matches the task, so there is no misread to record.
