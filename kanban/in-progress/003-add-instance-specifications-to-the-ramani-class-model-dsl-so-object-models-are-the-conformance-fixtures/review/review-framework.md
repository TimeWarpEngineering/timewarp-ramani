# Review framework — task 003

**Date:** 2026-11-06
**Host task:** kanban/in-progress/003-add-instance-specifications-to-the-ramani-class-model-dsl-so-object-models-are-the-conformance-fixtures/
**Diff scope:** branch `task/003-add-instance-specifications-to-the-ramani-class-mo` vs `master` (ahead 3). Feature commit `390ae94`. About 2800 insertions across the classes runtime, the class-model emitter, the Pele object diagram, classes tests, and `glossary.md`.
**Plan / brief:** UML instance specifications bound to a class model, with conformance checks, materialization to generated records, an SVG object diagram, and a balanced plus unbalanced journal-entry example.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a1b0e2-26d1-7170-ab4c-863cf4d2f057` (2026-11-06)

## Budget (by-diff)

- Lines changed: 2976
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
