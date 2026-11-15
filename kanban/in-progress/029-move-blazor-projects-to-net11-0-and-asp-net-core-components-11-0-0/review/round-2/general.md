# Round 2 — general
**Date:** 2026-11-16
**Scope reviewed:** Delta since round-1 base `a7163f37` (`review/round-1/base.sha`). Product change is `readme.md` (one sentence). Kitchen updates in `task.md` and round-1 status notes were read as the fix record, not as product. Recorded round-2 gates in `## Results` were read and not re-run.

## Summary

The fix pass changes the demo publish sentence in `readme.md` from `bin/Release/net10.0/publish/wwwroot` to `bin/Release/net11.0/publish/wwwroot`. That is the path round 1 asked for. The demo still targets `net11.0` and neither the project nor any `Directory.Build.props` sets `OutputPath`, `PublishDir`, or `AppendTargetFramework`, so the SDK folder still follows the TFM. Historical kanban notes that name the old `net10.0` layout were left alone. The recorded build, test, and audit cover this docs-only delta. No new issues.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: readme.md:29
- Description: Re-checked. The sentence now says `dotnet publish samples/ramani-blazor-demo -c Release` writes `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. The demo csproj `TargetFramework` is `net11.0`. No output-path override was introduced on the delta.
- Status: fixed

## Issues

<!-- None. -->
