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

## Checklist

- [ ] Bump `TimeWarp.Pele` and `TimeWarp.Taratibu` in `Directory.Packages.props` to their `nuget.org` versions and remove `github-timewarp` from `nuget.config` + `tools/dev-cli/github-packages-restore.cs`
- [ ] Switch `tools/dev-cli/` (`public-package-publish.cs`, `pack-command.cs`, `workflow-command*.cs`) and `.timewarp/dev.jsonc` from dual-feed to all-12-packages `nuget.org` publishing
- [ ] Add `<PackageReadmeFile>readme.md</PackageReadmeFile>` and packed `readme.md` to `*.Pele` and `TimeWarp.Ramani.Blazor` projects so all 12 nupkgs pass metadata verification
- [ ] Clean up `.github/workflows/workflow.yml` (remove `packages: write`, `NuGetPackageSourceCredentials_github-timewarp`, and GitHub Packages push arg; keep `nuget/login@v1` + `probe`)
- [ ] Bump `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.29` and update `readme.md` + `documentation/developer/guides/releasing.md`
- [ ] Update dev-cli tests, reinstall `./bin/dev`, and run `./bin/dev build`, `./bin/dev test`, `./bin/dev pack`, and `ganda repo audit`

## Session

- Created: 2544943 (2026-12-09)

## Notes

- Depends on `TimeWarp.Pele` (`timewarp-pele` `057`) and `TimeWarp.Taratibu` (`timewarp-taratibu` `083`) being live on `nuget.org`.
- Unblocks `timewarp-muundo` (`TimeWarp.Muundo.Conformance` depends on `TimeWarp.Ramani.Packages`) and `timewarp-architecture` PR #782 (task `589`).
- **Post-merge operator steps (Steven):**
  1. Make the repository public: `gh repo edit TimeWarpEngineering/timewarp-ramani --visibility public`.
  2. Confirm the existing NuGet.org Trusted Publishing policy under `TimeWarp.Enterprises` covers `TimeWarpEngineering/timewarp-ramani` + `workflow.yml` (`gh workflow run workflow.yml --repo TimeWarpEngineering/timewarp-ramani -f mode=probe`).
  3. Cut the `1.0.0-beta.29` release via `dev release` (`tw-release`) so all 12 packages (including `TimeWarp.Ramani.Packages`) are live on `nuget.org`.
