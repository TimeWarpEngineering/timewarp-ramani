# Review framework — task 030

**Date:** 2026-11-16
**Host task:** kanban/in-progress/030-bump-code-analysis-analyzers-time-warp-source-generators-and-time-warp-builder/
**Diff scope:** branch `task/030-bump-code-analysis-analyzers-time-warp-source` vs merge-base with `master` (commits `8972682`, `63c0884`, `9613e18`). Product paths: `.editorconfig`, `Directory.Packages.props`, seven `global-usings.cs` files, two test `.csproj` files. The branch is one commit behind `master` (`e951dd3`, empty kanban land, 0 lines).
**Plan / brief:** Bump `Microsoft.CodeAnalysis.Analyzers` to 5.12.0, `TimeWarp.SourceGenerators` to 1.0.0-beta.16, and `TimeWarp.Builder` to 1.1.0. Leave the central `Microsoft.CodeAnalysis.CSharp` pin at 4.14.0 and name that pin in the props comment. Fix new analyzer diagnostics. Check Pele's SourceGenerators bump and Builder 1.1.0 for follow-up work.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** Reviewer Grok session `01a1e08e-e894-7a93-856d-3d09536b199c` (2026-11-16). Implementer session not reported (claude-opus-5-5, 2026-11-15T18:53:36Z).

## Budget (by-diff)

- Lines changed: 190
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
