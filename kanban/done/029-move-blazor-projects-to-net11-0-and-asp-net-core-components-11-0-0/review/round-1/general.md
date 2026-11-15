# Round 1 — general
**Date:** 2026-11-16
**Scope reviewed:** branch `task/029-move-blazor-projects-to-net11-0-and-asp-net-core` vs `master`: workflow Setup .NET, `Directory.Packages.props`, `global.json`, the Blazor library and demo csprojs, and the readme publish path those TFMs feed. Recorded gates in `## Results` and `### How to validate` were read and not re-run.

## Summary

The change drops `timewarp-ramani-blazor` and `samples/ramani-blazor-demo` to `net11.0`, pins Components.Web, WebAssembly, and WebAssembly.DevServer at 11.0.0 with no RC and no net10.0 group, sets `global.json` to SDK `11.0.100` with `rollForward` `latestFeature`, and installs `10.0.x` plus `11.0.x` in Setup .NET. That matches the original steps and the implementer restatement, including the decision to drop the library's net10.0 target. Recorded gates cover the diff (build, test, verify-samples, audit, nuget outdated, local WASM load). The live readme still tells a person the published static site is under `net10.0`.

## Issues

### Issue 1 — Severity: bug
- File: readme.md:29
- Description: The demo now targets `net11.0` (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj:6`) and neither that project nor any `Directory.Build.props` sets `OutputPath`, `PublishDir`, or `AppendTargetFramework`. The SDK publish folder therefore follows the TFM, so `dotnet publish samples/ramani-blazor-demo -c Release` writes `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. The readme still says that command writes `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`. That sentence is the user-facing publish contract from task 022. No publish command was run; the path follows the TFM and the absence of an output override.
- Suggestion: Change the readme path to `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. Leave historical kanban notes that describe the old net10.0 layout as they are.
- Status: open
