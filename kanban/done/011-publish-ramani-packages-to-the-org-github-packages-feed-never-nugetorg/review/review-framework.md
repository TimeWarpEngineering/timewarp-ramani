# Review framework — task 011

**Date:** 2026-11-07
**Host task:** kanban/in-progress/011-publish-ramani-packages-to-the-org-github-packages-feed-never-nugetorg/
**Diff scope:** branch `task/011-publish-ramani-packages-to-the-org-github-packages` vs merge-base `47c5d6a` (master). Product files only: `.github/workflows/workflow.yml`, `.timewarp/dev.jsonc`, `documentation/developer/guides/releasing.md`, `tools/dev-cli/endpoints/pack-command.cs`, `workflow-command.cs`, `workflow-command.release.cs`, `workflow-command.release-gate.cs`, `workflow-command.release-publish.cs`, `tools/dev-cli/global-usings.cs`.
**Plan / brief:** Publish Ramani packages only to the org GitHub Packages feed; drop the NuGet.org OIDC scaffold. See `task.md` Requirements and `## Goal (implementer restatement)`.
**Effort:** 3 (by-diff, 1146 lines changed). Roster axis is general only; the budget note names no specialist.
**Reviewer roster:** general
**Session IDs:** grok review oracle, session 01a1b271-1af5-7b12-b360-6c2bd8b31269 (2026-11-07). Implementer session 9668ba13-298c-4c9c-926f-d2f81bf2186e.

## Budget (by-diff)

- Lines changed: 1146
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
