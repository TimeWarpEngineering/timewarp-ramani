## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
- Filter: (all)
- Outdated:
- Microsoft.CodeAnalysis.Analyzers 5.12.0 -> 5.13.0 (dev-only: PrivateAssets=all on source/timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj)
- TimeWarp.Amuru 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tests/Directory.Build.props)
- TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Jaribu 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/Directory.Build.props)
- TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj)
- TimeWarp.Taratibu 1.0.0-beta.28 -> 1.0.0-beta.29 (library: source/timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Nuru 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Nuru.DevCli 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.DevTools.Diagrams 1.0.0-beta.8 -> 1.0.0-beta.9 (library: source/timewarp-ramani-devtools/timewarp-ramani-devtools.csproj has no PrivateAssets=all)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Microsoft.CodeAnalysis.CSharp ceiling Microsoft.CodeAnalysis.CSharp=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0
- Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.35 to 1.0.0-beta.36 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- 2026-12-23 Implementer, task 056, release wave 1.0.0-beta.36.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T04:05:23Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 5bec3f04-a341-49c7-9b52-aa1cfc82e7b5, max-turns 80, artifacts verdict.json — 2026-12-23T04:06:47Z

## Results

Refreshed nine central NuGet pins for Ramani 1.0.0-beta.36, including Taratibu beta.29 and DevTools.Diagrams beta.9. Kept Microsoft.CodeAnalysis.CSharp at the SDK ceiling of 5.12.0. The warning IDs and counts match task 054, so no new diagnostic required a code fix.

### How to validate

Smoke the updated CLI and both library integrations using the Release outputs. Expect the CLI to print its capabilities and all 49 tests to pass. No test files or production types changed. These suites use project runners without standalone JARIBU_MULTI guards. The initial default Debug invocation found no binaries, so the runs below use Release.

- `./bin/dev build` passed with 0 errors and 294 existing warnings.
- `dotnet run --file tools/dev-cli/dev.cs -- --capabilities` passed with the updated CLI dependencies.
- `dotnet run --project tests/timewarp-ramani-taratibu-tests -c Release --no-build` passed 32 of 32.
- `dotnet run --project tests/timewarp-ramani-devtools-tests -c Release --no-build` passed 17 of 17.
- `ganda repo audit --fix` passed all 45 checks with no warnings or failures.

### Review disposition

- Round 1, effort 1, roster `general`. The diff, the restored package graph, and the recorded gates were read; no build, test, or audit was rerun.
- Final counts: 0 bugs, 0 suggestions, 0 nits; 0 open, 0 fixed, 0 wontfix.
- Disposition: `clean`. The goal restatement matches the task.
- Note: DevTools.Diagrams beta.9 depends on CSharp.Workspaces 5.13.0 (beta.8 used 5.12.0), so `TimeWarp.Ramani.DevTools` now resolves Roslyn 5.13.0. It is a library, not a compiler-loaded generator, so the SDK ceiling does not apply to it. `TimeWarp.Ramani.Roslyn` still resolves 5.12.0.
- Note: the recorded test runs cover the Taratibu and DevTools suites. The other seven test projects also take the Jaribu and Amuru pins; they were built here, and CI runs them.
- Files: `review/review-framework.md`; the host writes `review/round-1/`.

## Review

- Round 1: Done
