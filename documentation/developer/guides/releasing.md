# Releasing TimeWarp.Ramani

This repository is **private**. Its packages must never reach public NuGet.org;
NuGet.org is never a release target. Releases publish only to the org GitHub
Packages feed:

`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`

## Packages

The release set is every project under `source/` with `IsPackable=true`:

- `TimeWarp.Ramani`
- `TimeWarp.Ramani.Pele`
- `TimeWarp.Ramani.Blazor`
- `TimeWarp.Ramani.Classes`
- `TimeWarp.Ramani.Classes.Pele`
- `TimeWarp.Ramani.Taratibu`

The source generators (`timewarp-ramani-generators`,
`timewarp-ramani-classes-generators`) are not packages of their own. They ship
as analyzers inside their parent packages.

## Overview

- **Version SSOT:** `<Version>` in `source/Directory.Build.props`.
- **Feed declaration:** `.timewarp/dev.jsonc` sets
  `checkVersionConfig.feeds` to `github-packages`, so `dev check-version` and
  `dev release` read only the GitHub Packages feed when deciding whether a
  version is already published.
- **CI (push/PR):** `dev workflow` runs `self-install → clean → build → test → pack`.
  `dev pack` writes the packable set to `artifacts/packages`, and the workflow
  uploads it as `Packages-{run_number}` (the tested `.nupkg` bytes).
- **Release:** promote that artifact; nothing is rebuilt. `dotnet nuget push` goes
  to GitHub Packages with the job's `GITHUB_TOKEN` (`permissions: packages: write`)
  and `--skip-duplicate`. A hard guard in `workflow` refuses any `nuget.org` source.

## Normal release flow

1. Bump `<Version>` in `source/Directory.Build.props` and merge to `master`.
   The merge CI run packs and uploads `Packages-*`.
2. From a clean `master` in sync with `origin/master`, run `dev release --dry-run`
   and then `dev release`. It creates the annotated tag `v{Version}`, pushes it,
   and creates the GitHub Release. Its "not yet published" guard reads GitHub
   Packages, so your `gh` login needs `read:packages` (see below).
3. The `release: published` event runs `dev workflow` in release mode:
   tag gate → check-version → locate the successful CI run → download `Packages-*`
   → verify → push to GitHub Packages.
4. Confirm the push:
   `gh api orgs/TimeWarpEngineering/packages/nuget/TimeWarp.Ramani/versions --jq '.[].name'`.

## Break-glass / resume

If the GitHub Release and tag already exist but the packages never landed on
GitHub Packages, do **not** cut a new tag for the same version. Either:

- re-run the failed release workflow run for that tag from the Actions UI, or
- run `workflow_dispatch` with `mode=release` and `confirm=release` from the
  tagged commit (check out `v{Version}` so the tag-pin gate passes).

If the source changed since that tag, bump the version instead.

## Consumer setup (one time)

**Local developers:** give your `gh` login the `read:packages` scope once:

```bash
gh auth refresh -h github.com -s read:packages
```

`./bin/dev` copies `gh auth token` into
`NuGetPackageSourceCredentials_github-timewarp` when it is unset, so restore
and the publish guards work without further setup. Other consumers add the org
feed (for example as `github-timewarp`) with that token as the password, and map
the `TimeWarp.Ramani*` package ids to that source only, never under nuget.org.

**CI in another org repo:** use `GITHUB_TOKEN` with `permissions: packages: read`
and pass it as the source credential (for example the
`NuGetPackageSourceCredentials_github-timewarp` env var). The package owner must
grant the consumer repo **Actions read** access under Package → Manage Actions
access.
