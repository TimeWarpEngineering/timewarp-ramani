# Review framework — task 029

**Date:** 2026-11-16
**Host task:** kanban/in-progress/029-move-blazor-projects-to-net11-0-and-asp-net-core-components-11-0-0/
**Diff scope:** branch `task/029-move-blazor-projects-to-net11-0-and-asp-net-core` vs `master` (5 commits ahead). Product files: `.github/workflows/workflow.yml`, `Directory.Packages.props`, `global.json`, `samples/ramani-blazor-demo/ramani-blazor-demo.csproj`, `source/timewarp-ramani-blazor/timewarp-ramani-blazor.csproj`. Kitchen: this task's `task.md`.
**Plan / brief:** task.md Description, Steps, and `## Goal (implementer restatement)` — retire the .NET 11 RC pin and move the Blazor library and demo to net11.0 with ASP.NET Core Components 11.0.0.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review round 1 general grok `01a1e0a5-1a77-76c2-b3db-4fdcc2d5c5ce` (2026-11-16). Review round 2 general grok `01a1e0aa-724e-7b72-a361-ca189c231201` (2026-11-16). Implement oracle session not reported.

## Round 2 scope

Delta since round-1 base `a7163f37`: `readme.md` publish path (`net10.0` to `net11.0`) plus the kitchen fix record. Effort 1, roster general, turn cap 80. Prior rounds stay immutable.

## Budget (by-diff)

- Lines changed: 92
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
