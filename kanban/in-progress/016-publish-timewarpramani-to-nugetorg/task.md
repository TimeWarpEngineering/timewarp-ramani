# Publish TimeWarp.Ramani to nuget.org

## Description

TimeWarp.Ramani ships only to the GitHub org feed today. Release mode in `.github/workflows/workflow.yml` pushes every `IsPackable` nupkg to GitHub Packages with `GITHUB_TOKEN`. nuget.org has no `TimeWarp.Ramani` package at all (checked 2026-11-07).

That blocks any public TimeWarp package from depending on Ramani. Amuru task 139 wants `TimeWarp.Ramani` as a package dependency of the public `TimeWarp.Amuru` core package. A public package on nuget.org cannot restore a dependency that lives only on an authenticated feed. The rule across TimeWarp repos is that public packages do not depend on private packages.

Publish the public-safe Ramani packages to nuget.org through the same OIDC trusted-publishing path timewarp-amuru uses (`nuget/login@v1`, user `TimeWarp.Enterprises`, release trigger, `--mode release` with the minted API key). The repo can stay private. The package becomes public.

## Requirements

- Packages that go to nuget.org: `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes`. Their only package dependency is `TimeWarp.Builder`, which is on nuget.org.
- Packages that stay on the GitHub feed: `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.Blazor` (depends on Pele), and `TimeWarp.Ramani.Taratibu`. They depend on `TimeWarp.Pele` or `TimeWarp.Taratibu`, which are private. Do not push them to nuget.org until those dependencies are public. Record that split in the readme.
- Release mode pushes the public set to nuget.org and the full set to GitHub Packages. One release, two destinations. Decide whether the dev-cli `workflow --mode release` takes two keys or two push lists, and keep the GitHub push as it is.
- Trusted publishing policy on nuget.org for this repo and `workflow.yml`. Add the `probe` dispatch mode from amuru so the OIDC exchange can be tested without a release.
- Release guard as in amuru: `mode=release` requires `confirm=release` on manual dispatch.
- Package metadata fit for a public listing: readme in the nupkg, license, repository URL, release notes link. `third-party-notices.md` included if the generator bundles anything.
- Both packages pass `IsAotCompatible` and the generator ships under `analyzers/dotnet/cs` as today. Nothing in the public packages references a private feed.
- Amuru's `nuget.config` lists only nuget.org. After the first publish, confirm `dotnet restore` of a sample project that references `TimeWarp.Ramani` succeeds with that config and no credentials.
- First public version is the current `<Version>` (1.0.0-beta.22 or later). No version scheme change.
- `ganda repo audit` clean.

## Goal (implementer restatement)

Ship `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` to nuget.org on the same release that still pushes every packable package to the org GitHub Packages feed. The repo stays private. Packages that depend on private `TimeWarp.Pele` or `TimeWarp.Taratibu` stay off nuget.org.

Acceptance criteria:

- The readme names the split: nuget.org gets `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes`; GitHub Packages keeps those two plus `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.Blazor`, and `TimeWarp.Ramani.Taratibu`.
- `workflow.yml` exchanges a short-lived nuget.org key with `nuget/login@v1` (`user: TimeWarp.Enterprises`) on release, confirmed break-glass, and `probe`. `mode=release` without `confirm=release` fails before login. `probe` stops after the exchange. The job keeps `packages: write` and gains `id-token: write`.
- `dev workflow --mode release` takes two keys. `--api-key` stays the GitHub token and still pushes the full set to GitHub Packages. `--nuget-api-key` pushes only the two public packages to nuget.org. The nuget.org push runs first so a later GitHub failure stays resumable. A hard guard refuses every other package id on the nuget.org source.
- The two public nupkgs carry the readme, the Unlicense expression, the repository URL, and a release-notes link. Their only package dependency is `TimeWarp.Builder`. Each generator DLL is under `analyzers/dotnet/cs`. `third-party-notices.md` stays out of them because the generators do not bundle third-party code. `IsAotCompatible` stays set.
- `checkVersionConfig.feeds` is `nuget.org,github-packages`. A version on either feed counts as published. `1.0.0-beta.22` is already on GitHub Packages, so the first public version is `1.0.0-beta.23` under the same `1.0.0-beta.N` scheme.
- The nuget.org trusted-publishing policy (owner `TimeWarp.Enterprises`, repo `TimeWarpEngineering/timewarp-ramani`, workflow file `workflow.yml`) is an account setting. Probe, the publish, and a credential-free restore run after that policy exists and this change is on `master`. `ganda repo audit` is clean.

## Checklist

- [x] Public and private package split recorded in readme
- [ ] nuget.org trusted-publishing policy created for this repo
- [x] `workflow.yml`: `nuget/login@v1` step, probe mode, confirm guard
- [x] dev-cli release mode pushes public set to nuget.org and full set to GitHub Packages
- [x] Package metadata reviewed for public listing
- [ ] Probe dispatch succeeds
- [ ] Release published; `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` visible on nuget.org
- [ ] Credential-free restore from a nuget.org-only `nuget.config` verified
- [x] `ganda repo audit` clean

## Session

- Created: a875b3a1-947b-46fa-a5cb-29aeb3cc8391 (2026-11-07)
- Implementation: 01a1b960-e29c-79b0-9c8b-a85313db8b04 (2026-11-08)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b960-e29c-79b0-9c8b-a85313db8b04, max-turns 500, Done — 2026-11-08T04:40:38Z
- Review oracle: claude-opus-5-5 (ganda task work review node), effort 2, roster general, turn cap 120, 1 round. Disposition accepted-exceptions — 2026-11-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2687c8c4-4c2f-4b47-9f47-d725328dd207, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-11-08T04:44:04Z

## Results

Release mode takes two keys. `--api-key` stays the GitHub token and still pushes every packable package to GitHub Packages. `--nuget-api-key` is the short-lived `nuget/login` key and pushes only `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` to nuget.org. That push runs first. A version on either declared feed counts as published, so a GitHub-first push that then failed would look fully published and would not resume.

`1.0.0-beta.22` is already on GitHub Packages (and tagged) and is absent from nuget.org, so the first public version is `1.0.0-beta.23`. The scheme stays `1.0.0-beta.N`.

`dev pack` checks the two public nupkgs: readme, Unlicense, repository URL, release-notes link, generator DLL under `analyzers/dotnet/cs`, and a dependency set of only `TimeWarp.Builder`. `third-party-notices.md` stays out of those packages. The generators do not bundle third-party code. The Pele notice remains in the Pele packages, which are not pushed to nuget.org.

The trusted-publishing policy is an account setting on nuget.org for `TimeWarp.Enterprises` (repository owner `TimeWarpEngineering`, repository `timewarp-ramani`, workflow file `workflow.yml`, environment empty). There is no API for it. Probe, the publish, and the credential-free restore run after that policy exists and this change is on `master`. `workflow_dispatch` only offers `probe` once `workflow.yml` is on the default branch.

`ganda repo audit --fix` wrote the ignored `.vscode/settings.json` window title so `vscode-window-icon` passes. The file stays untracked (task 010). Audit then passed 39, failed 0, skipped 1. `dev check-version` reported source `1.0.0-beta.23`, latest `1.0.0-beta.22`, safe to release. `dev pack` verified the six `1.0.0-beta.23` nupkgs. `dev test` passed 720, failed 0. Audit's build verification rebuilt `./bin/dev`.

### Review disposition

- One round ran, effort 2 (by-diff budget, 582 lines), with a `general` reviewer on 5e11bb2 against fd2924c.
- Final counts: bug 0, suggestion 0, nit 2 (both wontfix), 0 open.
- Disposition is **accepted-exceptions**.
  - M1 (nit): the packed root readme has a relative docs link and a contributor demo section. It meets the "readme in the nupkg" requirement and can be improved later.
  - M2 (nit): no test covers the refusal of a private id on nuget.org. There is no dev-cli test project, the replaced guard was also untested, and CI `dev pack` exercises the positive path.
- Verified:
  - nuget.org-first push order: DevCli check-version is per-package with a resumable `Partial` state. The last ordinal id is the private `TimeWarp.Ramani.Taratibu`, so a GitHub failure always leaves the set `Partial`.
  - Missing-key abort before any push.
  - Workflow confirm guard before login, and probe skips the build.
  - Built beta.23 public nupkgs: readme, Unlicense, repository URL, release-notes link, analyzer DLL, `TimeWarp.Builder` as the only dependency, and no private feed.
  - The dev-cli runfile compiles.
- No misread of the goal.
- Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- The checklist items after merge (nuget.org policy, probe, publish, credential-free restore) remain operator steps.

### How to validate

Smoke:

```bash
dotnet run --file tools/dev-cli/dev.cs -- check-version
dotnet run --file tools/dev-cli/dev.cs -- pack
dotnet run --file tools/dev-cli/dev.cs -- workflow --help
# after the policy exists and this workflow is on master:
gh workflow run workflow.yml --repo TimeWarpEngineering/timewarp-ramani -f mode=probe
# after merge, from a clean master: dev release --dry-run && dev release
# then, with a nuget.org-only nuget.config:
dotnet new console -n ramani-restore -o /tmp/ramani-restore
dotnet add /tmp/ramani-restore package TimeWarp.Ramani --version 1.0.0-beta.23
```

Expect:

- `check-version` prints source `1.0.0-beta.23`, latest `1.0.0-beta.22`, and "safe to release".
- `pack` ends with "Packed set verified" and lists six `*.1.0.0-beta.23.nupkg` files. The public nupkgs contain `readme.md` and `analyzers/dotnet/cs/*.Generators.dll`, and their only dependency id is `TimeWarp.Builder`.
- `workflow --help` lists `--api-key` and `--nuget-api-key`.
- The probe run's "Trusted publishing probe result" step succeeds and the pipeline step is skipped.
- After `dev release`, nuget.org lists `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` at `1.0.0-beta.23`, and the credential-free `dotnet add` restores.

## Review

- Round 1: Done

## Notes

Filed from the Amuru task 139 review on 2026-11-07. Amuru 139 is blocked on this task.

Reference: timewarp-amuru `.github/workflows/workflow.yml` (NuGet login, probe, confirm guard, release run) and the `tw-release` skill for the release convention.

Decompilation is not a reason to hold the package back. IL and the bundled generator are readable with ILSpy regardless of repo visibility. The license governs reuse, not the repo setting.
