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
- Do NOT bump the version. Nothing was published, so `1.0.0-beta.20` is still
  the version to ship. The existing `v1.0.0-beta.20` tag and GitHub Release are
  deleted by the human before the recut (see Notes); the recut tags the fixed
  commit under the same version.
- Verify: after merge, a green master run, and the tag deletion,
  `dev release --dry-run` passes, `dev release` tags beta.20 on the fixed commit, and the `release:published` run pushes all
  packages to GitHub Packages. Confirm with
  `gh api orgs/TimeWarpEngineering/packages/nuget/TimeWarp.Ramani/versions`.

## Goal (implementer restatement)

Make Ramani's CI/CD publish only to the org GitHub Packages feed
(`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`), the way
timewarp-taratibu does, and remove the NuGet.org OIDC scaffold.

Acceptance criteria:

- `workflow.yml` grants `packages: write`, has no `id-token`, no `nuget/login`
  step, no `probe` mode, and passes `--api-key "${{ github.token }}"` in both
  release paths. It keeps the self-hosted runner expression, the
  `NuGetPackageSourceCredentials_github-timewarp` restore credential, and the
  push path filter. The header says publishing targets GitHub Packages, never
  NuGet.org.
- `dev pack` packs every IsPackable project under `source/` into
  `artifacts/packages` and verifies the set. Push/PR CI runs it, and the
  `Packages-*` artifact is uploaded.
- `dev workflow` is mode-aware: in release mode it runs tag-gate →
  check-version → locate-run → download-artifact → verify → push. The push
  goes to GitHub Packages with the job token, and a hard guard refuses any
  nuget.org source.
- check-version and `dev release` read the GitHub Packages feed. The shared
  DevCli 4.0.0-beta.11 supports this through `.timewarp/dev.jsonc`
  `checkVersionConfig.feeds = "github-packages"`, so no nuru follow-up is needed.
- `documentation/developer/guides/releasing.md` names the feed, the consumer
  setup (`gh auth refresh -s read:packages`), and says NuGet.org is never a target.
- `<Version>` stays `1.0.0-beta.20`; no bump (Steve, 2026-11-07).
- The dev CLI builds, `dev pack` produces the expected nupkgs locally, and
  `dev check-version` reads GitHub Packages.

## Checklist

- [x] workflow.yml on the taratibu GitHub Packages pattern; no OIDC, no probe
- [x] dev-cli `pack` command and `Packages-*` artifact upload on push
- [x] dev-cli release pipeline pushing to GitHub Packages with the job token
- [x] check-version and local guards read the GitHub Packages feed
- [x] releasing.md updated
- [ ] Release cut from master after merge; packages visible on the org feed (human step, after merge)

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-07), after the beta.20 release run failed
- 2026-11-07 implement (implementer-claude, headless): the prior session left the port uncommitted in the worktree. I reviewed it against
  taratibu, built the dev CLI (`self-install`), and ran `dev check-version`, `dev pack`, `dev build`, `dev test`, and
  `ganda repo audit`. All pass. Committed and pushed.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9668ba13-298c-4c9c-926f-d2f81bf2186e, max-turns 500, Done — 2026-11-06T19:57:54Z
- Review oracle: grok, session 01a1b271-1af5-7b12-b360-6c2bd8b31269 (2026-11-07), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b271-1af5-7b12-b360-6c2bd8b31269, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-06T20:02:00Z

## Results

- `.github/workflows/workflow.yml`: `packages: write` replaces `packages: read`. `id-token: write`, the
  `nuget/login@v1` step, the trusted-publishing probe step, and the `probe` dispatch option are gone. Both release
  paths pass `--api-key "${{ github.token }}"`. The upload step runs only on success, uses `if-no-files-found: error`,
  and is skipped in every release mode. The self-hosted runner expression, the
  `NuGetPackageSourceCredentials_github-timewarp` env credential, and the push path filter are unchanged. The header
  says publishing targets the org GitHub Packages feed (never NuGet.org).
- `tools/dev-cli/endpoints/pack-command.cs` (new, ported from taratibu): packs every IsPackable project into
  `artifacts/packages` and checks the set with `CiRunPromotion`.
- `tools/dev-cli/endpoints/workflow-command.cs`: now mode-aware. PR/merge runs
  self-install -> clean -> build -> test -> pack. Release runs the new partials
  `workflow-command.release.cs`, `workflow-command.release-gate.cs`, and `workflow-command.release-publish.cs`:
  tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push to
  `https://nuget.pkg.github.com/TimeWarpEngineering/index.json` with the job token and `--skip-duplicate`.
  `AssertAllowedPublishSource` refuses any nuget.org source. Version reads use the shared DevCli
  `PropsVersionReader` instead of taratibu's private copy.
- `.timewarp/dev.jsonc` (new): `checkVersionConfig.feeds = "github-packages"`. With DevCli 4.0.0-beta.11, both
  `dev check-version` and the `dev release` "not yet published" guard read only GitHub Packages, so timewarp-nuru
  needs no follow-up.
- `documentation/developer/guides/releasing.md` (new): names the feed, says NuGet.org is never a target, and
  describes the release flow, break-glass/resume, and the one-time consumer setup
  (`gh auth refresh -h github.com -s read:packages`).
- Version stays `1.0.0-beta.20` (no bump).
- Gates: `ganda repo audit` passes every check. `./bin/dev build` passes. `./bin/dev test` passes 691/691.
  `./bin/dev pack` produced the six nupkgs below and printed "Packed set verified", and the generators ship as
  analyzers inside their parents. `./bin/dev check-version` reported latest 1.0.0-beta.18, which is the version on
  GitHub Packages per `gh api`, and "safe to release".
- Not run locally: `dev workflow --mode release`. Release mode needs the Actions event context (tag ref, CI run
  lookup, job token), and a local run could push.
- Remaining human steps after merge, in order: delete the `v1.0.0-beta.20` tag and GitHub Release; wait for a green
  master run; run `dev release --dry-run`, then `dev release`; confirm the `release: published` run pushes to GitHub
  Packages.

### How to validate

Smoke:

```bash
dotnet run --file tools/dev-cli/dev.cs -- self-install
./bin/dev check-version
./bin/dev pack && ls artifacts/packages
grep -nE 'id-token|nuget/login|probe|packages: write|github.token' .github/workflows/workflow.yml
# after merge + tag deletion + release:
gh api orgs/TimeWarpEngineering/packages/nuget/TimeWarp.Ramani/versions --jq '.[].name'
```

Expect:

- `check-version` prints `Latest NuGet version: 1.0.0-beta.18` (the GitHub Packages latest) and "safe to release".
- `artifacts/packages` holds exactly six `*.1.0.0-beta.20.nupkg` files: TimeWarp.Ramani, .Blazor, .Classes,
  .Classes.Pele, .Pele, and .Taratibu. The pack output ends with "Packed set verified".
- The grep shows `packages: write` and two `--api-key "${{ github.token }}"` lines, and no `id-token`,
  `nuget/login`, or `probe`.
- After the recut, the `gh api` list includes `1.0.0-beta.20`.

### Review disposition

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (all statuses 0). Disposition: **clean**. No wontfix and no escalation. The implementer restatement matches the original task; no misread. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

Failed release run: https://github.com/TimeWarpEngineering/timewarp-ramani/actions/runs/42278110527.
Dead tag/release: https://github.com/TimeWarpEngineering/timewarp-ramani/releases/tag/v1.0.0-beta.20.
Steve decided 2026-11-07: delete both, no bump. The release event runs the
workflow file at the tagged commit (the broken OIDC one) and break-glass pins to
the tag's commit, so the tag must go before the recut.
