# Releasing TimeWarp.Ramani

One `<Version>` ships once, to nuget.org. Every packable package goes there and nowhere else. The packages depend only on packages that are on nuget.org (`TimeWarp.Pele`, `Microsoft.AspNetCore.Components.Web`, `Microsoft.CodeAnalysis.CSharp`, `TimeWarp.DevTools.Diagrams`, and each other), so a consumer needs no feed credential.

`1.0.0-beta.22` and earlier are on the org GitHub Packages feed only. `1.0.0-beta.23` to `1.0.0-beta.28` published three packages to nuget.org and the full set to GitHub Packages. `1.0.0-beta.29` is the first version that publishes every package to nuget.org, and nothing goes to GitHub Packages after it. The version scheme stays `1.0.0-beta.N`.

## Packages

The release set is every project under `source/` with `IsPackable=true`. `PublicPackagePublish.NuGetOrgPackageIds` (`tools/dev-cli/endpoints/public-package-publish.cs`) lists the same ids. `dev pack` fails when a packable project is not in that list, so a new package is added there with its nupkg rules first.

- `TimeWarp.Ramani`
- `TimeWarp.Ramani.Classes`
- `TimeWarp.Ramani.Classes.Generators.Sources` (source-only, no dependency)
- `TimeWarp.Ramani.UseCases`
- `TimeWarp.Ramani.Interactions`
- `TimeWarp.Ramani.Packages`
- `TimeWarp.Ramani.Model`
- `TimeWarp.Ramani.Pele`
- `TimeWarp.Ramani.Classes.Pele`
- `TimeWarp.Ramani.UseCases.Pele`
- `TimeWarp.Ramani.Packages.Pele`
- `TimeWarp.Ramani.Interactions.Pele`
- `TimeWarp.Ramani.Blazor`
- `TimeWarp.Ramani.Roslyn`
- `TimeWarp.Ramani.DevTools`

The source generators (`timewarp-ramani-generators`, `timewarp-ramani-classes-generators`) are not packages of their own. They ship as analyzers under `analyzers/dotnet/cs` inside `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes`. `third-party-notices.md` is packed only into `TimeWarp.Ramani.Pele` and `TimeWarp.Ramani.Blazor`: the generators do not bundle third-party code.

## Overview

- **Version SSOT:** `<Version>` in `source/Directory.Build.props`.
- **Feed declaration:** `.tools/timewarp/dev-cli/dev.jsonc` sets `checkVersionConfig.feeds` to `nuget.org`. `dev check-version` and `dev release` read that feed.
- **Restore:** `nuget.config` lists nuget.org only. `./bin/dev` sets no feed credential.
- **CI (push/PR):** `dev workflow` runs `self-install → clean → build → test → pack`. `dev pack` writes the packable set to `artifacts/packages` and checks every nupkg: `readme.md` packed and named as the package readme, the Unlicense expression, the repository URL, the release-notes link, no `nuget.pkg.github.com` in the nuspec, dependencies limited to the public set above (none for the source-only package), the generator DLL in `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes`, and the reader source files in `TimeWarp.Ramani.Classes.Generators.Sources`. The workflow uploads that directory as `Packages-{run_number}`.
- **Release:** promote that artifact; nothing is rebuilt. Every package is checked again and pushed to nuget.org with the short-lived key from `nuget/login@v1` (`--nuget-api-key`) and `--skip-duplicate`, so a partial push can resume. Release mode refuses to start the push when `--nuget-api-key` is missing.

## Trusted publishing

NuGet credentials are not stored as a repository secret. Pull requests and pushes run in the `ci` job with only `contents: read`. In `workflow.yml`, only the `release` job has `id-token: write`. It runs on a `release: published` event, a confirmed break-glass dispatch, or a `probe` dispatch and calls `nuget/login@v1` with `user: TimeWarp.Enterprises`. The OIDC token is exchanged for a short-lived API key (`steps.nuget-login.outputs.NUGET_API_KEY`) passed as `--nuget-api-key`.

The policy that authorizes the exchange lives in the NuGet.org account settings for `TimeWarp.Enterprises`, not in this repo:

- Repository owner: `TimeWarpEngineering`
- Repository: `timewarp-ramani`
- Workflow file: `workflow.yml` (the file name only, not the `.github/workflows/` path)
- Environment: empty

### Probe

```bash
gh workflow run workflow.yml --repo TimeWarpEngineering/timewarp-ramani -f mode=probe
```

The workflow file has to be on the default branch before dispatch can see `probe`. The run exchanges the OIDC token and stops. It does not build or push. Success proves the policy matches this repo and `workflow.yml`. A failure of the NuGet login step means the policy is missing or misconfigured.

## Normal release flow

1. Bump `<Version>` in `source/Directory.Build.props` and merge to `master`. The merge CI run packs and uploads `Packages-*`.
2. From a clean `master` in sync with `origin/master`, run `dev release --dry-run` and then `dev release`. It creates the annotated tag `v{Version}`, pushes it, and creates the GitHub Release. The "not yet published" guard reads nuget.org.
3. The `release: published` event runs `dev workflow --mode release --nuget-api-key <key>`: tag gate → check-version → locate the successful CI run → download `Packages-*` → verify → push every package to nuget.org.
4. Confirm on nuget.org, for example https://www.nuget.org/packages/TimeWarp.Ramani and https://www.nuget.org/packages/TimeWarp.Ramani.Packages (a new version can take a few minutes to index).

## Break-glass / resume

A bare `workflow_dispatch` stays in merge mode and does not publish. `mode=release` without `confirm=release` fails the confirmation step and does not log in or push.

If the GitHub Release and tag already exist but a push did not finish, do not cut a new tag for the same version. Either:

- re-run the failed release workflow run for that tag, or
- run `workflow_dispatch` with `mode=release` and `confirm=release` from the tagged commit (check out `v{Version}` so the tag-pin gate passes).

If the source changed since that tag, bump the version instead.

## Consumer setup

nuget.org only. No credentials. A project whose `nuget.config` lists only `https://api.nuget.org/v3/index.json` restores every TimeWarp.Ramani package and its dependencies.
