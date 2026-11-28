# Releasing TimeWarp.Ramani

One `<Version>` ships once, to two destinations:

- **nuget.org:** `TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, and `TimeWarp.Ramani.UseCases`. Their only package dependency is `TimeWarp.Builder`, which is on nuget.org.
- **GitHub Packages** (`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`): every packable package, including those three.

`TimeWarp.Ramani.Interactions` stays on GitHub Packages. It depends on `TimeWarp.Ramani.Classes`. The public-package check allows only `TimeWarp.Builder`, so this package is not pushed to nuget.org.

`TimeWarp.Ramani.Packages` depends only on `TimeWarp.Builder`. It is not in `PublicPackagePublish.NuGetOrgPackageIds`, so it stays on GitHub Packages until that list includes it.

These six also stay on GitHub Packages. They depend on `TimeWarp.Pele` or `TimeWarp.Taratibu`, which are private, and a public package cannot depend on a private one:

- `TimeWarp.Ramani.Pele`
- `TimeWarp.Ramani.Classes.Pele`
- `TimeWarp.Ramani.UseCases.Pele`
- `TimeWarp.Ramani.Interactions.Pele`
- `TimeWarp.Ramani.Blazor` (depends on Pele)
- `TimeWarp.Ramani.Taratibu`

The repository stays private. The three public packages do not.

`1.0.0-beta.22` and earlier are on GitHub Packages only. A version listed on either declared feed counts as published, so those versions are not pushed again. `1.0.0-beta.23` is the first version that also publishes the public packages to nuget.org. The version scheme stays `1.0.0-beta.N`.

## Packages

The release set is every project under `source/` with `IsPackable=true`:

- `TimeWarp.Ramani` (nuget.org and GitHub Packages)
- `TimeWarp.Ramani.Classes` (nuget.org and GitHub Packages)
- `TimeWarp.Ramani.UseCases` (nuget.org and GitHub Packages)
- `TimeWarp.Ramani.Packages` (GitHub Packages)
- `TimeWarp.Ramani.Interactions` (GitHub Packages)
- `TimeWarp.Ramani.Pele` (GitHub Packages)
- `TimeWarp.Ramani.Blazor` (GitHub Packages)
- `TimeWarp.Ramani.Classes.Pele` (GitHub Packages)
- `TimeWarp.Ramani.UseCases.Pele` (GitHub Packages)
- `TimeWarp.Ramani.Interactions.Pele` (GitHub Packages)
- `TimeWarp.Ramani.Taratibu` (GitHub Packages)

The source generators (`timewarp-ramani-generators`, `timewarp-ramani-classes-generators`) are not packages of their own. They ship as analyzers under `analyzers/dotnet/cs` inside their parent packages. `third-party-notices.md` is not packed into the public packages: the generators do not bundle third-party code. The Pele notice stays with the Pele-dependent packages.

## Overview

- **Version SSOT:** `<Version>` in `source/Directory.Build.props`.
- **Feed declaration:** `.timewarp/dev.jsonc` sets `checkVersionConfig.feeds` to `nuget.org,github-packages`. `dev check-version` and `dev release` read both feeds. A version on either feed is published.
- **CI (push/PR):** `dev workflow` runs `self-install → clean → build → test → pack`. `dev pack` writes the packable set to `artifacts/packages` and checks that each public nupkg carries the readme, the Unlicense expression, the repository URL, and the release-notes link, depends only on `TimeWarp.Builder`, and contains its generator DLL when the package ships one. `TimeWarp.Ramani.UseCases` has no generator. The workflow uploads that directory as `Packages-{run_number}`.
- **Release:** promote that artifact; nothing is rebuilt. The public set is pushed to nuget.org first, with the short-lived key from `nuget/login@v1`. The full set is then pushed to GitHub Packages with the job's `GITHUB_TOKEN` (`permissions: packages: write`) and `--skip-duplicate`. nuget.org is first so a failed GitHub push stays partial and can resume. A GitHub-first failure would mark every id published and the nuget.org push would not be retried. `--api-key` is the GitHub token. `--nuget-api-key` is the nuget.org key. Release mode refuses to start the push when `--nuget-api-key` is missing.

## Trusted publishing

NuGet credentials are not stored as a repository secret. `workflow.yml` grants the job `id-token: write` and, on a `release` event, a confirmed break-glass dispatch, or a `probe` dispatch, runs `nuget/login@v1` with `user: TimeWarp.Enterprises`. The OIDC token is exchanged for a short-lived API key (`steps.nuget-login.outputs.NUGET_API_KEY`) passed as `--nuget-api-key`.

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
2. From a clean `master` in sync with `origin/master`, run `dev release --dry-run` and then `dev release`. It creates the annotated tag `v{Version}`, pushes it, and creates the GitHub Release. The "not yet published" guard reads both feeds, so the `gh` login needs `read:packages`.
3. The `release: published` event runs `dev workflow --mode release` with both keys: tag gate → check-version → locate the successful CI run → download `Packages-*` → verify → push the public set to nuget.org → push the full set to GitHub Packages.
4. Confirm both destinations:
   - https://www.nuget.org/packages/TimeWarp.Ramani
   - `gh api orgs/TimeWarpEngineering/packages/nuget/TimeWarp.Ramani/versions --jq '.[].name'`

## Break-glass / resume

A bare `workflow_dispatch` stays in merge mode and does not publish. `mode=release` without `confirm=release` fails the confirmation step and does not log in or push.

If the GitHub Release and tag already exist but a push did not finish, do not cut a new tag for the same version. Either:

- re-run the failed release workflow run for that tag, or
- run `workflow_dispatch` with `mode=release` and `confirm=release` from the tagged commit (check out `v{Version}` so the tag-pin gate passes).

If the source changed since that tag, bump the version instead.

## Consumer setup

**Public packages.** nuget.org only. No credentials. A project whose `nuget.config` lists only `https://api.nuget.org/v3/index.json` restores `TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, and `TimeWarp.Ramani.UseCases`. `TimeWarp.Ramani.Interactions` is not in that set.

**Private packages.** Give the `gh` login the `read:packages` scope once:

```bash
gh auth refresh -h github.com -s read:packages
```

`./bin/dev` copies `gh auth token` into `NuGetPackageSourceCredentials_github-timewarp` when it is unset. Other consumers add the org feed (for example as `github-timewarp`) and map `TimeWarp.Pele`, `TimeWarp.Taratibu`, `TimeWarp.Ramani.Packages`, `TimeWarp.Ramani.Interactions`, `TimeWarp.Ramani.UseCases.Pele`, and `TimeWarp.Ramani.Interactions.Pele` to that source. `TimeWarp.Ramani.Interactions` depends on `TimeWarp.Ramani.Classes`, which stays on nuget.org. The public package ids stay on nuget.org.

**CI in another org repo** that restores a private package: use `GITHUB_TOKEN` with `permissions: packages: read` and pass it as the source credential. The package owner must grant the consumer repo Actions read access.
