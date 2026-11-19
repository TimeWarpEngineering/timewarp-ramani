# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
Filter: (all)
Outdated:
  TimeWarp.Amuru 3.0.0-beta.5 -> 3.0.0-beta.10 (dev-only: tests/Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.5 -> 3.0.0-beta.10 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Jaribu 1.0.0-beta.16 -> 1.0.0-beta.18 (dev-only: tests/Directory.Build.props)
  TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.16 -> 1.0.0-beta.18 (dev-only: tests/timewarp-ramani-tests/timewarp-ramani-tests.csproj)
  TimeWarp.Nuru 4.0.0-beta.15 -> 4.0.0-beta.16 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.15 -> 4.0.0-beta.16 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.SourceGenerators 1.0.0-beta.16 -> 1.0.0-beta.17 (dev-only: PrivateAssets=all on Directory.Build.props)
Every outdated pin is dev-only. Bump them. Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
Edit Directory.Packages.props in this repo only.

## Goal (implementer restatement)

Bump the seven dev-only TimeWarp package pins in `Directory.Packages.props` to the newest published versions
(Amuru/Amuru.Tools 3.0.0-beta.10, Jaribu/Jaribu.TestingPlatform 1.0.0-beta.18, Nuru/Nuru.DevCli 4.0.0-beta.16,
SourceGenerators 1.0.0-beta.17). Acceptance: only `Directory.Packages.props` changes for product; `<Version>` in
`source/Directory.Build.props` is untouched; `./bin/dev build` passes; the test runfiles that use the bumped
packages still pass; `ganda repo audit` passes.

## Session

- Minted by ganda task wave run 20261119T023451Z-133310
- Implement (2026-11-19): bumped the seven dev-only pins in `Directory.Packages.props`. Amuru.Tools 3.0.0-beta.10 ships
  analyzer AMURU0001, which rejects `Shell.Builder("dotnet"|"gh")`, and that broke the dev CLI build at 9 call sites. Moved them
  to the typed builders (`DotNet.Pack/Test/Run/NuGet().Push`, `Gh.Auth().Token()`, `Gh.Run().List/Download`, `Gh.Api`),
  the same way timewarp-ganda, timewarp-contracts and timewarp-amuru already do. `DotNetNuGetPushBuilder` has no
  `WithWorkingDirectory`. The nupkg path is absolute and NuGet finds `nuget.config` by walking up from the process cwd,
  so the two pushes behave the same without it. `source/Directory.Build.props` `<Version>` is unchanged.
- Audit boy-scout: `ganda repo audit --fix` created the gitignored `.vscode/settings.json` (advisory `vscode-window-icon`); nothing to commit from that.

- Attest (2026-11-19): the post-commit `ganda repo attest` on 23f1439 failed with `Text file busy: bin/dev`. Its dev-CLI
  freshness gate saw the `bin/dev` built at 067615b as stale and tried to replace it in place. After
  `dotnet run --file tools/dev-cli/dev.cs -- self-install` at 23f1439, `ganda repo attest` returned
  `ganda/attestation=success`.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-19T02:42:39Z
- Review round 1: general (grok, session `01a1f1af-6b18-7dc3-a8e5-35981a2a762a`), effort 1, turn cap 80 — 2026-11-19. M1 open. Disposition not written.
- Fix pass (2026-11-19, review round 1 M1): ran the five Jaribu test projects one at a time on 1.0.0-beta.18. All pass. Counts are under `## Results`. No product edit, so the audit was not rerun.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1f1af-6b18-7dc3-a8e5-35981a2a762a, max-turns 80, artifacts general.md, merged.md — 2026-11-19T02:51:32Z
- Review round 2: general (grok, session `01a1f1b9-12db-7ef1-b0f1-278d2e281c69`), effort 1, turn cap 80 — 2026-11-19. Delta since `095b6c7`. M1 verified fixed. No new findings. Disposition clean.

## Results

- `./bin/dev build`: PASS (0 errors; 3 existing warnings: RS1041 x2, CM004 conformance fixture).
- `dotnet build tools/dev-cli/dev.cs`: first FAIL (9x AMURU0001 from the Amuru.Tools bump), PASS after the builder migration.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: PASS; `./bin/dev --capabilities` returns JSON.
- Tests: no test file added or edited, and no test covers the dev CLI types (grep for PackCommand/TestCommand/WorkflowCommand/GitHubPackagesRestore in tests: no hits). No test file in `tests/` is a standalone runfile (no `#if !JARIBU_MULTI` guard), so CI runs the Jaribu.TestingPlatform suites on the bumped packages.
- Fix pass, review round 1 M1 (Jaribu suites on beta.18). `./bin/dev test` takes no file or project argument, so each test
  project ran alone with `dotnet run --project tests/<name>/<name>.csproj`. `obj/project.assets.json` resolves
  TimeWarp.Jaribu and TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.18:
  - `dotnet run --project tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj`: PASS (126 total, 126 succeeded, 0 failed, 0 skipped).
  - `dotnet run --project tests/timewarp-ramani-interactions-tests/timewarp-ramani-interactions-tests.csproj`: PASS (33/33, 0 failed).
  - `dotnet run --project tests/timewarp-ramani-pele-tests/timewarp-ramani-pele-tests.csproj`: PASS (30/30, 0 failed).
  - `dotnet run --project tests/timewarp-ramani-taratibu-tests/timewarp-ramani-taratibu-tests.csproj`: PASS (32/32, 0 failed).
  - `dotnet run --project tests/timewarp-ramani-tests/timewarp-ramani-tests.csproj`: PASS (556/556, 0 failed).
- `ganda repo audit`: PASS with 1 advisory (`vscode-window-icon`); `ganda repo audit --fix` fixed it, and a second audit passes all checks.

### How to validate

Smoke:
```bash
grep -E 'TimeWarp\.(Amuru|Amuru\.Tools|Jaribu|Jaribu\.TestingPlatform|Nuru|Nuru\.DevCli|SourceGenerators)"' Directory.Packages.props
dotnet run --file tools/dev-cli/dev.cs -- self-install && ./bin/dev build
grep -rn 'Shell.Builder("\(dotnet\|gh\)")' tools/dev-cli || echo none
for n in classes interactions pele taratibu; do dotnet run --project tests/timewarp-ramani-$n-tests/timewarp-ramani-$n-tests.csproj; done
dotnet run --project tests/timewarp-ramani-tests/timewarp-ramani-tests.csproj
```
Expect: Amuru/Amuru.Tools 3.0.0-beta.10, Jaribu/Jaribu.TestingPlatform 1.0.0-beta.18, Nuru/Nuru.DevCli 4.0.0-beta.16,
SourceGenerators 1.0.0-beta.17; the self-install and build succeed with no AMURU0001 errors; the last grep prints `none`;
`git diff origin/master -- source/Directory.Build.props` is empty; each test project prints `Passed!` with 0 failed
(126, 33, 30, 32, 556 tests).

### Review

- Round 1, effort 1, roster general (grok session `01a1f1af-6b18-7dc3-a8e5-35981a2a762a`). Raised M1 (bug): the Jaribu pin bump had no recorded suite result.
- Round 2, effort 1, roster general (grok session `01a1f1b9-12db-7ef1-b0f1-278d2e281c69`). Scope was the delta since `095b6c7`. Product files unchanged. M1 is fixed: five `dotnet run --project` suites pass (126, 33, 30, 32, 556) on Jaribu and Jaribu.TestingPlatform `1.0.0-beta.18`. No new findings.
- Counts (round 2): bug 0 open / 1 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0.
- Disposition: clean. No wontfix.
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- The restatement matches the original task (same seven pins, `<Version>` held). No misread under `## Learnings`.
- Gates were not re-run in round 2.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
