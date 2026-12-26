# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8b38603ca3e48ed8383b85d8d1733378bb5e36cc..36fcb090c2c3f509e1ff618e4d40fd9f0d0e1c2c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-ramani-roslyn-tests/reader/machine-statements.cs:46

Violation, now fixed. In round 1 the test left out the third writer the card names, MermaidEmitter.Diagram, so the only independent copy of the state diagram mapping was unchecked. Commit 9023a80 adds MermaidStatements, which reduces stateMachineReading.ToMermaid() to label-free statements, and compares them with the generated Pele statements before SetRootDoc resolves [*]. The parser handles each line form the emitter writes and throws on an unknown line or an unterminated note. The adapter check that compared the generated factory with itself is gone, and the Design region and work.md Notes now describe the writers correctly. Recurrence: the extended test itself.

## Reviewer notes

Reviewed the delta since round 1: commit 9023a80, which changes machine-statements.cs and work.md. I read the new Mermaid line parser against every line form MermaidEmitter.Diagram writes: front matter, header, region comments, edges, state declarations, composites, compartment lines, choices, notes, dividers, classDef and class. I also read PeleWriter.Write and both of its subclasses to confirm that the two reductions produce the same shape for each construct, including nesting braces, note positions and dividers without IDs. The parser fails loudly on unknown input, so a new line form cannot be skipped silently. M1 is resolved and there are no new findings. The recorded Results cover the changed file with a passing filtered run on the fix pass. The goal restatement matches the task.
