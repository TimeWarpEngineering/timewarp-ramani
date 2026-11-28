# Review framework

## Budget (by-diff)

- Lines changed: 173
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope (round 1)

**Date:** 2026-11-28
**Host task:** kanban/in-progress/035-use-case-diagrams-in-the-blazor-demo-and-time-warp-ramani-use-cases-on-nuget-org/
**Diff scope:** branch `task/035-use-case-diagrams-in-the-blazor-demo-and-time-warp` vs `master` (commits 49b2dbf, d3f5af1, 773517a; merge base before task 036's kanban lands)
**Plan / brief:** task.md Steps 1–7 and `## Goal (implementer restatement)`: `TimeWarp.Ramani.UseCases.Pele` maps a use case model onto Pele's `UseCaseModel` and calls `RenderUseCase`; `UseCaseDiagram` Blazor component; `/use-cases` demo page; `TimeWarp.Ramani.UseCases` on the nuget.org list.
**Effort:** 3 (by-diff budget), roster axes: general
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Evidence viewed:** the six screenshots the prompt named under `evidence/`

## Scope (round 2)

**Date:** 2026-11-28
**Diff scope:** fix delta since round 1: commit 44ae3db (product files) and the `task.md` changes in `773517a..HEAD`
**Plan / brief:** re-verify round-1 M1, M2, M3 and scan the fix delta for new defects
**Effort:** 1 (by-diff budget, 173 lines), roster axes: general
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Evidence viewed:** the six screenshots the prompt named under `evidence/`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
