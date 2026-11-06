# Publish Ramani packages to the org GitHub Packages feed, never NuGet.org

## Description

The first `dev release` of this repo (v1.0.0-beta.20, 2026-11-07) failed at
"NuGet login (OIDC Trusted Publishing)" with HTTP 401 "No matching trust
policy". That is the wrong target. Ramani is private and publishes to the org
GitHub Packages feed (`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`),
exactly like timewarp-taratibu. `TimeWarp.Ramani` and `TimeWarp.Ramani.Taratibu`
already exist on that feed from taratibu's earlier releases.

Two gaps, both from the repo scaffold:

1. `.github/workflows/workflow.yml` is the NuGet.org template: `nuget/login@v1`
   OIDC step, `id-token: write`, `packages: read`, a `probe` mode, and
   `--api-key` wired to the OIDC output.
2. `tools/dev-cli` has no `pack` command and no release pipeline. Taratibu has
   `endpoints/pack-command.cs` and `endpoints/workflow-command.release.cs`
   (tag-gate, check-version, locate-run, download-artifact, verify, push to
   GitHub Packages).

Reference implementation: `/home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-taratibu/master`
(workflow.yml, tools/dev-cli/endpoints/pack-command.cs,
workflow-command.release.cs, workflow-command.cs).

## Requirements

- Workflow: `packages: write`, drop `id-token: write`, drop the `nuget/login`
  step and the `probe` mode, pass `--api-key "${{ github.token }}"` as taratibu
  does. Keep the private-repo self-hosted runner expression, the
  `NuGetPackageSourceCredentials_github-timewarp` restore credential, and the
  kanban-only path filter. Header comment says "Publishing targets the org
  GitHub Packages feed (never NuGet.org)".
- dev-cli: port `pack` (IsPackable projects into `artifacts/packages`, uploaded
  as the `Packages-*` artifact on push) and the release pipeline from taratibu.
  Step 6 pushes to `https://nuget.pkg.github.com/TimeWarpEngineering/index.json`
  with the job token. Check-version reads the GitHub Packages feed, not
  nuget.org. Adapt project names (TimeWarp.Ramani, .Pele, .Blazor, .Classes,
  .Classes.Pele, generators as analyzers inside their parents as today).
- `dev release` local guards: the "version not yet published" check must query
  the GitHub Packages feed. If the shared DevCli guard only knows nuget.org,
  record that as a follow-up on timewarp-nuru DevCli rather than hacking here.
- `documentation/developer/guides/releasing.md`: state the feed, the one-time
  consumer setup (`gh auth refresh -s read:packages`), and that NuGet.org is
  never a target.
- Bump `<Version>` to `1.0.0-beta.21` in `source/Directory.Build.props` so the
  release flows from a commit that carries the fixed workflow. The dead
  `v1.0.0-beta.20` tag and GitHub Release were never published anywhere; the
  human decides whether to delete them (see Notes).
- Verify: after merge and a green master run, `dev release --dry-run` passes,
  `dev release` tags beta.21, and the `release:published` run pushes all
  packages to GitHub Packages. Confirm with
  `gh api orgs/TimeWarpEngineering/packages/nuget/TimeWarp.Ramani/versions`.

## Checklist

- [ ] workflow.yml on the taratibu GitHub Packages pattern; no OIDC, no probe
- [ ] dev-cli `pack` command and `Packages-*` artifact upload on push
- [ ] dev-cli release pipeline pushing to GitHub Packages with the job token
- [ ] check-version and local guards read the GitHub Packages feed
- [ ] releasing.md updated
- [ ] Version bumped to 1.0.0-beta.21
- [ ] Release cut from master after merge; packages visible on the org feed (human step, after merge)

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), after the beta.20 release run failed

## Notes

Failed release run: https://github.com/TimeWarpEngineering/timewarp-ramani/actions/runs/42278110527.
Dead tag/release: https://github.com/TimeWarpEngineering/timewarp-ramani/releases/tag/v1.0.0-beta.20.
Deleting both is safe (nothing was published) but is the human's call; the
release skill says never cut a second tag for the same version, hence the bump.
