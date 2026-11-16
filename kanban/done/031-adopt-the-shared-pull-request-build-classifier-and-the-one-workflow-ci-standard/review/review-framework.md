# Review framework — task 031

**Date:** 2026-11-17
**Host task:** kanban/in-progress/031-adopt-the-shared-pull-request-build-classifier-and-the-one-workflow-ci-standard/
**Diff scope:** branch `task/031-adopt-the-shared-pull-request-build-classifier-and` vs merge-base `5ec96a16` (`master...HEAD`). Product files: `.github/workflows/workflow.yml`, `.timewarp/dev.jsonc`, `Directory.Packages.props`, `tools/dev-cli/endpoints/workflow-command.cs`, plus the kanban move of `task.md`.
**Plan / brief:** Adopt `PullRequestBuildClassifier` from `TimeWarp.Nuru.DevCli` 4.0.0-beta.15 so every pull request reports `CI` and a non-build-only pull request skips build and test. Declare extra build inputs in `.timewarp/dev.jsonc`. No `paths` filter on `pull_request`.
**Effort:** 2 (general only; host budget by diff, 203 lines, turn cap 120)
**Reviewer roster:** general
**Session IDs:** review grok `01a1e55a-d209-7ee3-820f-69574c7b3ea5`; implementer claude `9a3ca8b5-8cc0-4d9a-89e3-47598d327106`

## Budget (by-diff)

- Lines changed: 126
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

**Date:** 2026-11-17
**Diff scope:** delta since round-1 base `3a23f8b2d69e397b4f29e59ac2c15819422b71bf` through `b0cf1e3`. Product file: `.timewarp/dev.jsonc`.
**Effort:** 1 (general), host budget above (126 lines, turn cap 80)
**Reviewer roster:** general
**Session IDs:** review grok `01a1e563-c12f-7873-becd-d1d215b51cb8`
