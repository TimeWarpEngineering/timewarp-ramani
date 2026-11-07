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

## Checklist

- [ ] Public and private package split recorded in readme
- [ ] nuget.org trusted-publishing policy created for this repo
- [ ] `workflow.yml`: `nuget/login@v1` step, probe mode, confirm guard
- [ ] dev-cli release mode pushes public set to nuget.org and full set to GitHub Packages
- [ ] Package metadata reviewed for public listing
- [ ] Probe dispatch succeeds
- [ ] Release published; `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` visible on nuget.org
- [ ] Credential-free restore from a nuget.org-only `nuget.config` verified
- [ ] `ganda repo audit` clean

## Session

- Created: a875b3a1-947b-46fa-a5cb-29aeb3cc8391 (2026-11-07)

## Notes

Filed from the Amuru task 139 review on 2026-11-07. Amuru 139 is blocked on this task.

Reference: timewarp-amuru `.github/workflows/workflow.yml` (NuGet login, probe, confirm guard, release run) and the `tw-release` skill for the release convention.

Decompilation is not a reason to hold the package back. IL and the bundled generator are readable with ILSpy regardless of repo visibility. The license governs reuse, not the repo setting.
