# Round 1 — general
**Date:** 2026-11-09
**Scope reviewed:** branch `task/022-convert-the-blazor-demo-app-to-standalone-webassem` vs `master` (merge base), commit `e4e41b6`: `Directory.Packages.props`, `readme.md`, `samples/ramani-blazor-demo/**`. Kanban files excluded.

## Summary

The demo is now a standalone Blazor WebAssembly app: `Microsoft.NET.Sdk.BlazorWebAssembly`, `WebAssemblyHostBuilder` mounting `App` at `#app` and `HeadOutlet` at `head::after`, a .NET 10-style `wwwroot/index.html` (preload link, importmap, fingerprinted `blazor.webassembly` script with `OverrideHtmlAssetPlaceholders`), and compression on. No `@rendermode`, `InteractiveServer`, `blazor.web.js`, `@Assets`, or `AddRazorComponents` remains in the sample. The new `app.css` rules use tokens that exist in `css/tokens.css` for both light and dark schemes. Risk is low. The one defect is the readme's publish command, which does not run.

Checks the reviewer ran:

- `dotnet publish samples/ramani-blazor-demo -c Release -o /tmp/review022-pub`: ILLink ran ("Optimizing assemblies for size"), 0 warnings, 0 errors. `wwwroot` is about 18M on disk with `.br`/`.gz` siblings. Published `index.html` has the placeholders replaced (preload `dotnet.*.js`, importmap with integrity hashes). This matches the Results claims.
- `dotnet publish -c Release --project samples/ramani-blazor-demo` (the readme command as written): fails with `MSB1001: Unknown switch. Switch: --project` on the pinned SDK `11.0.100-rc.3.26522.148`.
- `program.cs` comment on `System.Threading.Tasks.Task`: confirmed. `task-phase-model.cs` is in `namespace RamaniBlazorDemo` and declares `.Class("Task", …)`, so the generated `Task` type shadows the BCL one.
- `run-command.cs` is unchanged and still runs `dotnet run --project samples/ramani-blazor-demo`. `dotnet run` does accept `--project`, so `dev run` is unaffected.

The SVG parity comparison and the browser smoke test were not repeated. Those claims rest on the implementer's Results.

## Issues

### Issue 1 — Severity: bug
- File: readme.md:29
- Description: The readme says `dotnet publish -c Release --project samples/ramani-blazor-demo` writes the static site. `dotnet publish` has no `--project` option (`dotnet publish --help` lists `[<PROJECT | SOLUTION | FILE>...]` as a positional argument only). On the repo's pinned SDK the command fails with `MSBUILD : error MSB1001: Unknown switch. Switch: --project`. The readme section that tells a person how to use the sample is a named deliverable (task step 6, restatement "matches the WebAssembly host"), and this command breaks when copied.
- Suggestion: Use the positional form: `dotnet publish samples/ramani-blazor-demo -c Release`. The reviewer verified that form publishes cleanly. Optionally say where the output lands (`samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`) instead of "the publish `wwwroot`".
- Status: open
