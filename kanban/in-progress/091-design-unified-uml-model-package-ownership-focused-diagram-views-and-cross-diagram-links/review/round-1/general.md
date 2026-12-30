# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: eed2d5aa666f85fbfa4015dfd5b04f872cad1031..0c5abc3af1bc246c4d1ba0edd53af46c662a8be6
- Round: 1
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: documentation/unified-model.md:155

Violation. The contract requires RamaniModelReader.Read to return UnifiedModelReading alongside fragments while explicitly excluding it from RamaniModelReading. Both existing Read overloads return IReadOnlyList<RamaniModelReading> (ramani-model-reader.cs:33,45), and DevTools consumes that exact type. The proposed result cannot fit the existing signature. Specify an additive typed entry point or result container that exposes unified readings while preserving existing callers. Update 091-003 and require a mixed-fragment and unified-model reader test.

### M2 — Severity: bug — Status: open

- Location: documentation/unified-model.md:265

Violation. The required ModelWorkspace inventory is absent from the RFC evidence matrix. The app’s model-workspace-server.cs:17,85,95–105,140–143 filters current and comparison sources using five fragment markers. Neither the worked Model.Named root nor its contribution passes that filter. The proposed ModelIndex changes therefore cannot discover the example through the current workspace. Document this evidence and require the downstream app task to discover unified roots and supply contribution sources for both current and comparison reads. Include a two-file discovery and comparison test in that handoff.

### M3 — Severity: bug — Status: open

- Location: documentation/unified-model.md:229

Violation. The worked example declares package ChartOfAccounts containing only class Account, yet says Participant("ChartOfAccounts") would be ambiguous. Under the stated resolution rule it has exactly one match. The full financial model contains the namesake class, but this abbreviated example omits it. Add that class to the example or explicitly distinguish the full-model collision from the example’s unique match. Require 091-002 to test both cases and the pinned resolution.

### M4 — Severity: nit — Status: open

- Location: documentation/unified-model.md:3

Opportunity. The ballot reference and work.md smoke instructions point to kanban/to-do/091-…/rfc/rfc.md, which does not exist on the reviewed branch. Use a durable task-ID reference in the spec and a kitchen-relative rfc/rfc.md reference in the validation instructions. Verify the references resolve after the task moves.

## Reviewer notes

Compared the original task and resume resolution with the implementer’s restatement, RFC ballots, tally, folded specification, four ordered child tasks, glossary, and recorded validation. The restatement matches the original goal. Structural dependency checks, shared enumerations, staged machine validation, Compose, and per-view rendering reflect the approved decisions. Source inspection exposed an incompatible reader return contract, missing workspace discovery requirements, and an inconsistent ambiguity example. The implementation remains within the design-only scope. The recorded build passed with zero warnings or errors and the audit passed with three advisories. No production C# changed and no test run was recorded.
