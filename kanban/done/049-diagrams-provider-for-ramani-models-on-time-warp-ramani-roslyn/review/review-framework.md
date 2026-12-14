# Review framework — task 049

**Date:** 2026-12-14
**Host task:** kanban/in-progress/049-diagrams-provider-for-ramani-models-on-time-warp-ramani-roslyn/
**Diff scope:** branch `task/049-diagrams-provider-for-ramani-models-on-time-warp` vs `master` (merge-base `de89ff7`). Five commits ahead. The two commits on master that this branch does not have only land the same kanban card.
**Plan / brief:** Ship packable `TimeWarp.Ramani.DevTools`, six `IDiagramModelReader`s on `TimeWarp.Ramani.Roslyn`, old Diagrams slugs and titles at orders 10 and up, diagnostics instead of throws, ported reader tests, and a readme that names `devtools.AddDiagrams().AddRamaniDiagrams()`.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review grok `01a27448-7c9f-7272-ac0f-2f3b1071a8a7`

## Budget (by-diff)

- Lines changed: 1411
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
