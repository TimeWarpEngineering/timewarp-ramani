# Review framework — task 019

**Date:** 2026-11-25
**Host task:** kanban/in-progress/019-add-a-uml-use-case-model-dsl-to-ramani/
**Diff scope:** branch `task/019-add-a-uml-use-case-model-dsl-to-ramani` vs `master` (ahead 4: `25a9650`..`58dc5a2`). Product: `source/timewarp-ramani-usecases/`, `tests/timewarp-ramani-usecases-tests/`, `readme.md`, `glossary.md`, `timewarp-ramani.slnx`.
**Plan / brief:** UML 2.5.1 chapter 18 use case DSL (`UseCaseModel.Named` … `Build`), validator UC001–UC008, Pele `usecase-beta` export, ledger example and trace tests. Package `TimeWarp.Ramani.UseCases`.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review grok `01a20ecf-fd9f-75a0-90a4-a28166ccdf30`; implement `f1321a4b-f4d2-44be-9916-3893ec4e4147`

## Budget (by-diff)

- Lines changed: 162
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-11-25
**Diff scope:** fix delta `58dc5a2..b518f98` (`b518f98`), not the whole branch. Product: `use-case-model-builder.cs`, `tests/timewarp-ramani-usecases-tests/builder/names.cs`, `documentation/developer/guides/releasing.md`.
**Effort:** 1 (general only). The Budget block above is this round.
**Reviewer roster:** general
**Session IDs:** review grok `01a20edf-ab5e-7b92-8f1a-842390f83864`
