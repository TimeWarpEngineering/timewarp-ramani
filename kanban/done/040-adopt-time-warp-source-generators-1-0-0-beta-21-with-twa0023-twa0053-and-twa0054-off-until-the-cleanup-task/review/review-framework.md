# Review framework — task 040

**Date:** 2026-12-07
**Host task:** kanban/in-progress/040-adopt-time-warp-source-generators-1-0-0-beta-21-with-twa0023-twa0053-and-twa0054-off-until-the-cleanup-task/
**Diff scope:** branch `task/040-adopt-time-warp-source-generators-1-0-0-beta-21` vs merge-base `2f829a958cab12cc63f0b0ece8fec173f90f54d5` (`master`). Product files: `.editorconfig`, `Directory.Packages.props`. Kitchen: this task's `task.md`.
**Plan / brief:** Pin `TimeWarp.SourceGenerators` at 1.0.0-beta.21 and switch TWA0023, TWA0053, and TWA0054 off in `.editorconfig` until task 041, using the block in the task description. Do not fix those findings here.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `4ccbc9ba-9010-4787-93bf-04b2e5c3cf84` (GANDA_SESSION 1196546). Implementer session `fb3434fe-15b7-4e97-a8eb-af7e2b888ea4`.

## Budget (by-diff)

- Lines changed: 160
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
