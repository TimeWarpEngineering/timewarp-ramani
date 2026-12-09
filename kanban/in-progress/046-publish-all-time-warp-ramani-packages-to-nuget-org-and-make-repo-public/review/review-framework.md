# Review framework — task 046

**Date:** 2026-12-09
**Host task:** kanban/in-progress/046-publish-all-time-warp-ramani-packages-to-nuget-org-and-make-repo-public/
**Diff scope:** branch `task/046-publish-all-time-warp-ramani-packages-to-nuget-org` vs merge-base `3412aff` (master). Product paths: `.github/workflows/workflow.yml`, `.timewarp/dev.jsonc`, `Directory.Packages.props`, `documentation/developer/guides/releasing.md`, `nuget.config`, `readme.md`, `source/Directory.Build.props`, the five Pele/Blazor csproj readme packs, `source/timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj` (comment only), and `tools/dev-cli/` (`dev.cs`, `Directory.Build.props`, `endpoints/pack-command.cs`, `endpoints/public-package-publish.cs`, `endpoints/run-command.cs`, `endpoints/workflow-command.cs`, `endpoints/workflow-command.release.cs`, `endpoints/workflow-command.release-publish.cs`, deleted `github-packages-restore.cs`). Kitchen `task.md` move is out of the product review. Existing `artifacts/packages/*.1.0.0-beta.29.nupkg` were read; build, test, and audit were not re-run.
**Plan / brief:** task.md requirements and `## Goal (implementer restatement)` — publish all 12 packable TimeWarp.Ramani packages to nuget.org only, restore from nuget.org only, version `1.0.0-beta.29`.
**Effort:** 2 (general only; no specialist axes)
**Reviewer roster:** general
**Session IDs:** grok `01a25afb-e769-7300-adb6-88fa1f123863`

## Budget (by-diff)

- Lines changed: 716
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
