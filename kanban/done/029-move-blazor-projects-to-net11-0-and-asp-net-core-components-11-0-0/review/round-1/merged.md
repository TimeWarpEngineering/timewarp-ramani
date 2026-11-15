# Round 1 — merged findings
**Date:** 2026-11-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: readme.md:29
- Description: The demo now targets `net11.0` (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj:6`) and neither that project nor any `Directory.Build.props` sets `OutputPath`, `PublishDir`, or `AppendTargetFramework`. The SDK publish folder therefore follows the TFM, so `dotnet publish samples/ramani-blazor-demo -c Release` writes `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. The readme still says that command writes `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`. That sentence is the user-facing publish contract from task 022. No publish command was run; the path follows the TFM and the absence of an output override.
- Suggestion: Change the readme path to `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. Leave historical kanban notes that describe the old net10.0 layout as they are.
- Source: general
- Disposition notes: Fixed in the round-2 fix pass. `readme.md:29` now says `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. Kanban history left as is.

## Duplicates / conflicts

- None. One reviewer, one finding.
