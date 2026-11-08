# Review framework

## Budget (by-diff)

- Lines changed: 582
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-11-08
**Host task:** kanban/in-progress/016-publish-timewarpramani-to-nugetorg/
**Diff scope:** branch `task/016-publish-timewarpramani-to-nugetorg` (HEAD 5e11bb2) vs merge-base with `master` (fd2924c). Product files: `.github/workflows/workflow.yml`, `.timewarp/dev.jsonc`, `documentation/developer/guides/releasing.md`, `readme.md`, `source/Directory.Build.props`, `source/timewarp-ramani-classes/timewarp-ramani-classes.csproj`, `tools/dev-cli/**` (pack, workflow, release, new `public-package-publish.cs`, global usings).
**Plan / brief:** task.md `## Goal (implementer restatement)`: push `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` to nuget.org via OIDC trusted publishing (`nuget/login@v1`), full set still to GitHub Packages; probe mode; confirm guard; public package metadata; version 1.0.0-beta.23.
**Effort:** 2 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle (claude-opus-5-5, ganda task work review node, 2026-11-08)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims against the repo
- Prior rounds are immutable; new work goes in `round-(N+1)/`
