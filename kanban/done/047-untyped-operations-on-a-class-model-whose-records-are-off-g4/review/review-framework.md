# Review framework — task 047

**Date:** 2026-12-11
**Host task:** kanban/in-progress/047-untyped-operations-on-a-class-model-whose-records-are-off-g4/
**Diff scope:** branch `task/047-untyped-operations-on-a-class-model-whose-records` vs merge-base `a7d89cb` (master). Ahead 3 (`41aaffe`, `4cfc6e0`, `4fca5b3`). Behind 1 (`362ee34` land kanban 047, board only). Product diff is `ClassBuilder.Operation(name, configure)`, `OperationSignatureBuilder`, `ModelOperation.IsUntyped`, CM018 in `OperationRules` and the generator, the Sources reader, tests, readmes, and `1.0.0-beta.30`.
**Plan / brief:** Untyped operations on a class model whose records are off. `Operation(name, configure)` takes `Parameter` and `Returns` only. A records-on model reports a CM diagnostic and the emitter does not guess. The Sources reader stores `Parameter.TypeName` as written. Pele already prints the signature. Emitting C# stays out of scope.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a26328-9bb2-78d1-a5c9-d3c55baab792`. Implementer session `8f03fb51-8574-40a1-9592-96543b32ef54` (claude).

## Budget (by-diff)

- Lines changed: 741
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
