# Review framework — task 004

**Date:** 2026-11-06
**Host task:** kanban/in-progress/004-add-operation-pre-and-postconditions-to-the-ramani-class-model-dsl/
**Diff scope:** branch `task/004-add-operation-pre-and-postconditions-to-the-ramani` vs merge-base `66435b5` (`master...HEAD`). Product change is the operation feature (`57eb327`) plus kanban docs. About 2806 insertions across the class-model builder, validators, generator, Pele writer, glossary, and tests. The branch is 2 commits behind `master`; those commits only rewrite this task file.
**Plan / brief:** UML 2.5.1 operations with named C# preconditions and postconditions, validator rules, a generated opt-in contract guard, a Pele operations compartment, and `JournalEntry.Post()` exercised on the task 003 object-model fixtures.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** grok `01a1b123-b601-7d33-ac78-b1ed39605f8b` (review round 1). Round 2: grok `01a1b131-9b17-7d41-ae7f-07fa1dc6144f` (2026-11-06), roster general, effort 2. Implementer session is on `task.md`.
**Round 2 diff scope:** `3ea69dc..5d1ad9f` (M1 and M2 fix). Prior rounds stay closed.

## Budget (by-diff)

- Lines changed: 224
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
