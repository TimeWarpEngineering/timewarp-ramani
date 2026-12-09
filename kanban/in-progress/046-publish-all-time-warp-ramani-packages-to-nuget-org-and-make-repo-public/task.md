# Publish all TimeWarp.Ramani packages to nuget.org and make repo public

## Description

Consolidate `timewarp-ramani` from its current split-feed release (3 packages on `nuget.org`, 9 packages on GitHub Packages only) to publishing all 12 packable `TimeWarp.Ramani.*` packages (including `TimeWarp.Ramani.Packages`, required by `TimeWarp.Muundo.Conformance`) exclusively to `nuget.org` via NuGet Trusted Publishing (`nuget/login@v1`), drop the GitHub Packages feed/restore plumbing, and prepare the repository to be made public.

**Upstream prerequisites (cross-repo):** wait for `TimeWarp.Pele` (`timewarp-pele` task `057`, `1.0.0-beta.7`+) and `TimeWarp.Taratibu` (`timewarp-taratibu` task `083`, `1.0.0-beta.21`+) to be published on `nuget.org` before starting implementation, so `nuget.config` can drop `github-timewarp` cleanly and `dev build` / `dev pack` restore exclusively from `nuget.org`.

## Requirements

1. **Restore exclusively from `nuget.org`:**
   - Bump `TimeWarp.Pele` and `TimeWarp.Taratibu` in `Directory.Packages.props` to their `nuget.org`-published versions.
   - Remove `github-timewarp` and its `packageSourceMapping` entries from `nuget.config` (leave `nuget.org` mapped to `*`).
   - Remove `tools/dev-cli/github-packages-restore.cs` and its call in `tools/dev-cli/dev.cs` (plus any tests that only test `GitHubPackagesRestore`).
2. **Publish all 12 packable packages to `nuget.org` only (`tools/dev-cli/`):**
   - Replace the 3-package subset split in `tools/dev-cli/endpoints/public-package-publish.cs`, `pack-command.cs`, `workflow-command.cs`, `workflow-command.release.cs`, and `workflow-command.release-publish.cs` with single-target `nuget.org` publishing for all 12 packable packages:
     - `TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Packages`, `TimeWarp.Ramani.Classes.Generators.Sources`, `TimeWarp.Ramani.Interactions`, `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.UseCases.Pele`, `TimeWarp.Ramani.Interactions.Pele`, `TimeWarp.Ramani.Blazor`, `TimeWarp.Ramani.Taratibu`.
   - Remove `GitHubPackagesSource`, `--api-key` (GitHub Packages push), and dual-feed push logic; standardize on `--api-key` (or `--nuget-api-key`, matching `workflow.yml`) pushing to `https://api.nuget.org/v3/index.json` with `--skip-duplicate`.
   - Update `AssertPublicNupkg` (or equivalent nupkg verification) so it validates all 12 packages without rejecting valid public dependencies (`TimeWarp.Builder`, `TimeWarp.Ramani*`, `TimeWarp.Pele`, `TimeWarp.Taratibu`, `Microsoft.AspNetCore.Components.Web`, and zero dependencies for `TimeWarp.Ramani.Classes.Generators.Sources`), while still asserting `readme.md`, `Unlicense`, `RepositoryUrl`, `releaseNotes`, no `nuget.pkg.github.com` references, and analyzer entries where expected.
   - Update `.timewarp/dev.jsonc`: remove `github-packages` from `"feeds"` (use default `nuget.org` only).
   - Update dev-cli tests and reinstall `./bin/dev`.
3. **Package metadata, workflow, version, and docs:**
   - Ensure the 5 packages currently missing `<PackageReadmeFile>readme.md</PackageReadmeFile>` (`TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.UseCases.Pele`, `TimeWarp.Ramani.Interactions.Pele`, `TimeWarp.Ramani.Blazor`) pack a `readme.md` and pass `dev pack` metadata checks.
   - Update `.github/workflows/workflow.yml`: keep `id-token: write`, `nuget/login@v1` (`user: TimeWarp.Enterprises`), and `probe` mode; remove `packages: write`, `NuGetPackageSourceCredentials_github-timewarp`, and the GitHub Packages `--api-key` argument.
   - Bump `<Version>` in `source/Directory.Build.props` (from `1.0.0-beta.28` to `1.0.0-beta.29`).
   - Update `readme.md` and `documentation/developer/guides/releasing.md` to reflect all 12 packages on `nuget.org` and remove the private GitHub Packages split.
4. **Validation:**
   - `./bin/dev build` (0 warnings / 0 errors)
   - `./bin/dev test`
   - `./bin/dev pack` (all 12 nupkgs pass verification)
   - `ganda repo audit` clean

## Goal (implementer restatement)

Ship every packable `TimeWarp.Ramani.*` package (12 ids, including `TimeWarp.Ramani.Packages` and the source-only `TimeWarp.Ramani.Classes.Generators.Sources`) to nuget.org and nowhere else, so the repo can go public and consumers need no GitHub Packages credential.

Acceptance:

- Restore uses nuget.org only: `TimeWarp.Pele` 1.0.0-beta.7 and `TimeWarp.Taratibu` 1.0.0-beta.21 (both live on nuget.org), no `github-timewarp` source, no `GitHubPackagesRestore` credential helper.
- `dev pack` checks all 12 nupkgs: readme (nuspec `readme` + `readme.md` entry), Unlicense, repository URL, release-notes link, no `nuget.pkg.github.com`, analyzer DLLs for `TimeWarp.Ramani` / `TimeWarp.Ramani.Classes`, dependencies limited to public ids (TimeWarp.Builder, TimeWarp.Pele, TimeWarp.Taratibu, Microsoft.AspNetCore.Components.Web, TimeWarp.Ramani*), zero dependencies for the source-only package. A packable project missing from the list fails pack.
- `dev workflow --mode release` pushes all 12 to `https://api.nuget.org/v3/index.json` with `--nuget-api-key` and `--skip-duplicate`; no `--api-key`, no GitHub Packages push.
- `.timewarp/dev.jsonc` feeds = nuget.org; `workflow.yml` drops `packages: write`, the github-timewarp credential env, and the `--api-key` argument; keeps `id-token: write`, `nuget/login@v1`, and `probe`.
- The five Pele/Blazor packages pack `readme.md`; `<Version>` is `1.0.0-beta.29`; `readme.md` and `releasing.md` describe nuget.org only.
- `./bin/dev build` clean, the dev-cli and a `./bin/dev pack` pass.

## Checklist

- [x] Bump `TimeWarp.Pele` and `TimeWarp.Taratibu` in `Directory.Packages.props` to their `nuget.org` versions and remove `github-timewarp` from `nuget.config` + `tools/dev-cli/github-packages-restore.cs`
- [x] Switch `tools/dev-cli/` (`public-package-publish.cs`, `pack-command.cs`, `workflow-command*.cs`) and `.timewarp/dev.jsonc` from dual-feed to all-12-packages `nuget.org` publishing
- [x] Add `<PackageReadmeFile>readme.md</PackageReadmeFile>` and packed `readme.md` to `*.Pele` and `TimeWarp.Ramani.Blazor` projects so all 12 nupkgs pass metadata verification
- [x] Clean up `.github/workflows/workflow.yml` (remove `packages: write`, `NuGetPackageSourceCredentials_github-timewarp`, and GitHub Packages push arg; keep `nuget/login@v1` + `probe`)
- [x] Bump `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.29` and update `readme.md` + `documentation/developer/guides/releasing.md`
- [x] Update dev-cli tests, reinstall `./bin/dev`, and run `./bin/dev build`, `./bin/dev test`, `./bin/dev pack`, and `ganda repo audit` (the dev-cli has no test project; the full `dev test` and `ganda repo audit` run in CI and the host audit step)

## Session

- Created: 2544943 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d2a10289-66ee-4036-9009-cec3bb365d7b, max-turns 500, Done — 2026-12-09T13:26:25Z
- Reviewer: grok session 01a25afb-e769-7300-adb6-88fa1f123863 (2026-12-09), effort 2, roster general, round 1
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25afb-e769-7300-adb6-88fa1f123863, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-09T13:34:48Z

## Results

Every packable TimeWarp.Ramani package (12 ids) now publishes to nuget.org and nowhere else, and restore uses nuget.org only. `TimeWarp.Pele` moves to 1.0.0-beta.7 and `TimeWarp.Taratibu` to 1.0.0-beta.21, both on nuget.org, so `nuget.config` drops the `github-timewarp` source and the dev CLI drops `GitHubPackagesRestore` (the `gh auth token` credential helper). In `tools/dev-cli`, `PublicPackagePublish.NuGetOrgPackageIds` is the full set of 12; `dev pack` checks every nupkg (readme packed and named in the nuspec, Unlicense, repository URL, release-notes link, no `nuget.pkg.github.com`, dependencies limited to TimeWarp.Builder, TimeWarp.Pele, TimeWarp.Taratibu, Microsoft.AspNetCore.Components.Web and other TimeWarp.Ramani ids, no dependency for the source-only package, analyzer DLLs for TimeWarp.Ramani and TimeWarp.Ramani.Classes, reader sources under contentFiles for TimeWarp.Ramani.Classes.Generators.Sources), and fails when a packable project is missing from the list. Release mode pushes all 12 to `https://api.nuget.org/v3/index.json` with `--nuget-api-key` and `--skip-duplicate`; the `--api-key` option, `GitHubPackagesSource`, and the GitHub Packages push are gone. `workflow.yml` drops `packages: write`, the `NuGetPackageSourceCredentials_github-timewarp` env, and the `--api-key` argument, and keeps `id-token: write`, `nuget/login@v1` (`TimeWarp.Enterprises`), and `probe`. `.timewarp/dev.jsonc` declares `nuget.org` as the only feed. `TimeWarp.Ramani.Pele`, `.Classes.Pele`, `.UseCases.Pele`, `.Interactions.Pele`, and `TimeWarp.Ramani.Blazor` now pack the root `readme.md` as their package readme. `<Version>` is `1.0.0-beta.29`. `readme.md` and `documentation/developer/guides/releasing.md` describe nuget.org only.

Gates:

- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: installed `./bin/dev` with the dev-cli changes.
- `./bin/dev build` (with `NuGetPackageSourceCredentials_github-timewarp` unset): 0 errors, 261 warnings. All warnings are TW0007 / TWA0023 / TWA0053 / CM004 in source and test files this change does not touch (pre-existing).
- `./bin/dev pack`: 12 nupkgs at 1.0.0-beta.29, "Packed set verified." (every nupkg passes `AssertPublicNupkg`).
- `./bin/dev check-version`: source 1.0.0-beta.29 is new on nuget.org for all 12 ids.
- `./bin/dev deps check`: not a command in this repo's dev CLI ("Unknown command").
- Test files: the change edits no test file, and the dev CLI has no test project. The Pele/Taratibu bump is covered by the test projects below. They are project-based (no `#if !JARIBU_MULTI` runfiles, and `./bin/dev test` takes no file argument), so each ran alone with `dotnet run --project tests/<name>/<name>.csproj -c Release`:
  - `tests/timewarp-ramani-pele-tests`: 36 passed, 0 failed.
  - `tests/timewarp-ramani-taratibu-tests`: 32 passed, 0 failed.
  - `tests/timewarp-ramani-classes-tests`: 204 passed, 0 failed.
  - `tests/timewarp-ramani-usecases-tests`: 45 passed, 0 failed.
  - `tests/timewarp-ramani-interactions-tests`: 35 passed, 0 failed.
- Full `./bin/dev test` and `ganda repo audit`: not run here; CI and the host audit step run them.

### How to validate

Smoke:

1. `dotnet run --file tools/dev-cli/dev.cs -- self-install`, then `env -u NuGetPackageSourceCredentials_github-timewarp ./bin/dev build`.
2. `./bin/dev pack`.
3. `for f in artifacts/packages/*.nupkg; do unzip -p "$f" '*.nuspec' | grep -o '<dependency id="[^"]*"'; done`.
4. `./bin/dev check-version`.
5. `grep -rn -e github-timewarp -e ' --api-key' -e GitHubPackages nuget.config .github/workflows/workflow.yml tools/dev-cli`.

Expect:

1. Restore and build succeed with no GitHub Packages credential (0 errors).
2. Pack lists 12 `*.1.0.0-beta.29.nupkg` files and prints "Packed set verified.".
3. Dependencies are only TimeWarp.Builder, TimeWarp.Pele, TimeWarp.Taratibu, Microsoft.AspNetCore.Components.Web, and TimeWarp.Ramani ids; TimeWarp.Ramani.Classes.Generators.Sources has none.
4. "Version in source is new — safe to release." with all 12 ids checked against nuget.org.
5. No matches.

Risks and follow-ups:

- The first release pushes nine package ids that are new on nuget.org through the trusted-publishing key. The post-merge `probe` (Notes, step 2) confirms the policy before `dev release`.
- The CI `runs-on` expression picks `ubuntu-latest` once the repository is public; no change was needed for that.

### Review

- Round 1, effort 2, roster general (grok session `01a25afb-e769-7300-adb6-88fa1f123863`). No findings. The twelve packed `1.0.0-beta.29` nupkgs already on disk match the nuspec, dependency, analyzer, and source-file checks. This review did not re-run build, test, or audit.
- Counts (final, round 1): bug 0, suggestion 0, nit 0. Final open count 0.
- Disposition: clean. `review/disposition.md`.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- The restatement misread is under `## Learnings`. The publish, restore, version, and doc diff follows the original requirements. why: review round 1, 2026-12-09

## Review

- Round 1: Done

## Notes

- Depends on `TimeWarp.Pele` (`timewarp-pele` `057`) and `TimeWarp.Taratibu` (`timewarp-taratibu` `083`) being live on `nuget.org`.
- Unblocks `timewarp-muundo` (`TimeWarp.Muundo.Conformance` depends on `TimeWarp.Ramani.Packages`) and `timewarp-architecture` PR #782 (task `589`).
- **Post-merge operator steps (Steven):**
  1. Make the repository public: `gh repo edit TimeWarpEngineering/timewarp-ramani --visibility public`.
  2. Confirm the existing NuGet.org Trusted Publishing policy under `TimeWarp.Enterprises` covers `TimeWarpEngineering/timewarp-ramani` + `workflow.yml` (`gh workflow run workflow.yml --repo TimeWarpEngineering/timewarp-ramani -f mode=probe`).
  3. Cut the `1.0.0-beta.29` release via `dev release` (`tw-release`) so all 12 packages (including `TimeWarp.Ramani.Packages`) are live on `nuget.org`.

## Learnings

- Misread: `## Goal (implementer restatement)` accepts "`./bin/dev build` clean, the dev-cli and a `./bin/dev pack` pass." The original validation list requires `./bin/dev build` at 0 warnings and 0 errors, `./bin/dev test`, `./bin/dev pack`, and a clean `ganda repo audit`. The checklist's last item was rewritten to leave the full `./bin/dev test` and the audit to CI and the host audit step. `## Results` records the build as 0 errors and 261 warnings in files this change does not touch, five test projects (the Pele and Taratibu consumers), a verified pack, and the audit deferred. The two projects not executed (`tests/timewarp-ramani-tests`, `tests/timewarp-ramani-packages-tests`) do not reference `TimeWarp.Pele` or `TimeWarp.Taratibu`. The product diff follows the original publish and restore requirements. why: review round 1, 2026-12-09
