# Round 1 — general
**Date:** 2026-11-08
**Scope reviewed:** same as framework (5e11bb2 vs fd2924c)

## Summary

The change adds a second release destination. `dev workflow --mode release` now takes `--nuget-api-key` and pushes only `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` to nuget.org, then pushes the full set to GitHub Packages. `workflow.yml` gains `id-token: write`, a `nuget/login@v1` step (release, confirmed break-glass, probe), a `probe` dispatch mode that skips the pipeline and artifact upload, and keeps the confirm guard ahead of login. `dev pack` now asserts the public nupkg layout. Risk is low. I found no bugs. Two nits about the packed readme and guard test coverage.

### Verified claims

- **Resume after a partial push.** `check-version` in TimeWarp.Nuru.DevCli 4.0.0-beta.11 checks each package across the declared feeds and has a resumable `Partial` state (`check-version-command.cs` `PublishState.Partial`). nuget.org goes first. `PackableProjectService` orders ids ordinally, so the last GitHub push is `TimeWarp.Ramani.Taratibu`, a private id. Any GitHub failure leaves at least one private id unpublished, which gives `Partial` and lets the release resume. A nuget.org failure leaves the private ids unpublished, which also gives `Partial`. The documented guarantee holds. It depends on the last ordinal id being private. If a public id ever sorted last, a GitHub failure on that id would read as `AlreadyReleased`. That is not a defect today.
- **Missing key.** With no `--nuget-api-key`, release aborts before either push (`workflow-command.release.cs:246`).
- **Workflow conditions.** `Validate break-glass confirmation` runs before `NuGet login`. The login `if` needs `confirm == 'release'` for dispatch releases. Probe skips Node, Mermaid, the pipeline, and the upload. The release event now passes `--mode release` explicitly with both keys.
- **Public nupkgs.** I inspected the built `artifacts/packages/*.1.0.0-beta.23.nupkg`. Both carry `readme.md`, `logo.png`, `<license type="expression">Unlicense`, the repository URL, a `releases/tag/v1.0.0-beta.23` release-notes link, and the generator DLL under `analyzers/dotnet/cs/`. Their only dependency is `TimeWarp.Builder` 1.0.0, with no `third-party-notices.md` and no `nuget.pkg.github.com` reference. `IsAotCompatible` is unchanged (`timewarp-ramani.csproj:15`, classes csproj).
- **Guards.** `AssertNuGetOrgPush` refuses any id outside the two public ids and any source other than `https://api.nuget.org/v3/index.json`. The GitHub push still refuses any arg that names nuget.org. The removed `AssertAllowedPublishSource` has no remaining callers.
- **Build.** `dotnet run --file tools/dev-cli/dev.cs -- workflow --help` compiles and lists `--api-key` and `--nuget-api-key`.
- **Goal vs task.** The restatement matches the task. Version `1.0.0-beta.23` satisfies "1.0.0-beta.22 or later", since beta.22 is already on GitHub Packages. No misread.

## Issues

### Issue 1 — Severity: nit
- File: readme.md:4
- Description: The nupkg readme is the repo-root `readme.md`. On nuget.org, the relative link `documentation/refusals-and-exhaustiveness.md` does not resolve, and the target is in a private repo anyway. The `## Demo` section describes the contributor-only `dev run` command. The listing works, but its readme is aimed at contributors rather than package consumers.
- Suggestion: In a later version, pack a package-facing readme (for example `source/readme.nuget.md`) with absolute or no links, or make the root readme's links absolute to public pages.
- Status: open

### Issue 2 — Severity: nit
- File: tools/dev-cli/endpoints/public-package-publish.cs:313
- Description: No automated test exercises the negative path of the nuget.org guard, where a private id is refused. The positive path runs on every CI `dev pack` through `AssertPublicNupkg`. The repo has no dev-cli test project, and the guard it replaces (`AssertAllowedPublishSource`) was also untested.
- Suggestion: Add a test when a dev-cli test project exists.
- Status: open
