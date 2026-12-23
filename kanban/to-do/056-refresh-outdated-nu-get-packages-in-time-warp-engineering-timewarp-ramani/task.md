# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
Filter: (all)
Outdated:
  Microsoft.CodeAnalysis.Analyzers 5.12.0 -> 5.13.0 (dev-only: PrivateAssets=all on source/timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj)
  TimeWarp.Amuru 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tests/Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Jaribu 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/Directory.Build.props)
  TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj)
  TimeWarp.Taratibu 1.0.0-beta.28 -> 1.0.0-beta.29 (library: source/timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Nuru 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.DevTools.Diagrams 1.0.0-beta.8 -> 1.0.0-beta.9 (library: source/timewarp-ramani-devtools/timewarp-ramani-devtools.csproj has no PrivateAssets=all)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.
Microsoft.CodeAnalysis.CSharp ceiling Microsoft.CodeAnalysis.CSharp=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.35 to 1.0.0-beta.36 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261223T000515Z-1aec6b
- Wave plan: release 1.0.0-beta.36
