# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 44517f1e68fbc4867d16e949cea35a4f473eb870..8b38603ca3e48ed8383b85d8d1733378bb5e36cc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-ramani-roslyn-tests/reader/machine-statements.cs:46

Violation. The test leaves out the third writer the card names, so the only remaining duplicate mapping is still unchecked. RR-static-readers-07 lists GEN/emitters/mermaid-emitter*.cs as one of the three writers, and the card says to compare the statements of all three. The static reader (MachinePeleWriter) and the generated Diagram (PeleSourceWriter) both inherit MermaidEmitter.PeleWriter<T>.Write, and RamaniStateDiagram.ToStateDb only calls the generated CreateStatements. All three compared paths therefore share one mapping, and the adapter check on line 47 compares the factory with itself. The independent copy is MermaidEmitter.Diagram (source/timewarp-ramani-generators/emitters/mermaid-emitter.diagram.cs), which repeats the ids, statement order, nesting and style classes by hand. Trigger (produced): someone changes the order, an edge or a style class in PeleWriter.Write or in Diagram.Write but not in the other. Impact: this test stays green while the Mermaid text and the Pele drawing disagree. The separate snapshots do not compare the two either. Fix: for each example machine, also reduce the Mermaid text (the generated Mermaid constant or stateMachineReading.ToMermaid()) to the same label-free structure and compare it with the Pele statements taken before SetRootDoc, where [*] is still literal. Pele does not parse Mermaid, but the emitter writes few line forms: `A --> B`, `state ".." as Id` with an optional `{`, `Id : text`, `state Id <<choice>>`, `note left of` / `note right of` to `end note`, `--`, `}`, `classDef` and `class`. Skip the front matter, the header and `%%` comments, and map each `--` to a divider without its id. Then correct the Design region and the work.md Notes, which describe the three public paths as the three writers. Recurrence: the extended test itself.

## Reviewer summary

Round 1 review of task 065 at 8b38603 (tests only: two new Roslyn tests, global usings and csproj references).

The replay coverage test (RR-static-readers-08) is correct and complete. It covers all seven builders, uses each builder's own switch, and leaves out only `Build`.

The state diagram test (RR-static-readers-07) does not do what the card asks. The card names three writers: the static reader, the Pele writer and the generator's Mermaid emitter. After the earlier refactor, the static reader and the generated `Diagram` both run the same `MermaidEmitter.PeleWriter.Write` code, and the runtime adapter only calls the generated factory. So the three paths the test compares share one mapping. The only remaining second copy, `MermaidEmitter.Diagram`, which writes the Mermaid text, is never compared. The two can still drift apart with this test green. This is open as M1 and needs a fix pass.

The goal restatement matches the task, so I recorded no misread. I ran no build, test, audit or hook; I read the diff, the surrounding source and the recorded Results. Those Results show a passing build, both new test classes passing 1/1, and a passing audit. They do not record a run of the whole Roslyn test project, whose references changed, so that rests on the host verify node and CI. No product or kitchen files were edited.

## Reviewer detail

fix pass needed for open findings M1
