# Review framework — task 003

**Date:** 2026-11-06
**Host task:** kanban/in-progress/003-add-instance-specifications-to-the-ramani-class-model-dsl-so-object-models-are-the-conformance-fixtures/
**Diff scope:** Round 2 reviews the fix delta `3f82c9b..ca730f8` (commit `ca730f8`, 436 lines), the product files under `source/timewarp-ramani-classes`, `source/timewarp-ramani-classes-generators`, and `tests/timewarp-ramani-classes-tests`. Round 1 reviewed feature commit `390ae94` on branch `task/003-add-instance-specifications-to-the-ramani-class-mo` against `master`.
**Plan / brief:** UML instance specifications bound to a class model, with conformance checks, materialization to generated records, an SVG object diagram, and a balanced plus unbalanced journal-entry example. Round 2 re-verifies M1 (inherited member names) on the fix that rejects those names with CM007.
**Effort:** 2 for round 2 (round 1 was 3)
**Reviewer roster:** general
**Session IDs:** round 1 review oracle grok session `01a1b0e2-26d1-7170-ab4c-863cf4d2f057` (2026-11-06). Round 2 review oracle grok session `01a1b0f8-06d7-70d3-9551-4d4896ec59d0` (2026-11-06).

## Budget (by-diff)

- Lines changed: 436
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

## Round 2 scope

Re-verify M1 against the post-fix diff and scan that delta for new defects. The emitter change is a comment. The behavior change is `DefinitionValidator.CheckInheritedMembers`, `GeneratorModelValidator.ReportInheritedMembers`, and `ClassHierarchy.FindEnd`.
