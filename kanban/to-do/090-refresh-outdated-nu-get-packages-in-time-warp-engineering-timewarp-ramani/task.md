# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
Filter: TimeWarp.Pele
Outdated:
  TimeWarp.Pele 1.0.0-beta.9 -> 1.0.0-beta.10 (library: source/timewarp-ramani-classes-pele/timewarp-ramani-classes-pele.csproj has no PrivateAssets=all)
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.38 to 1.0.0-beta.39 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261229T104721Z-cc758c
- Wave plan: release 1.0.0-beta.39
