# Move Blazor projects to net11.0 and ASP.NET Core Components 11.0.0

## Description

`ganda nuget outdated` (2026-11-16) reports the ASP.NET Core Components packages as outdated: Web, WebAssembly, and WebAssembly.DevServer at 10.0.13 with 11.0.0 stable available, and the net11.0 row of `Microsoft.AspNetCore.Components.Web` still on `11.0.0-rc.3.26522.148`. .NET 11 is GA, so the RC pin and the net10.0 branch of the Blazor stack can retire together.

Today `source/timewarp-ramani-blazor` multi-targets `net10.0;net11.0` while `samples/ramani-blazor-demo` is `net10.0` only, and `Directory.Packages.props` carries two conditioned `ItemGroup`s for the ASP.NET packages. `global.json` pins SDK `11.0.100-rc.3.26522.148`, and the workflow's "Setup .NET" step installs the 10.0.x targeting pack plus that RC band with a long comment explaining why.

## Steps

1. Decide whether `timewarp-ramani-blazor` keeps a `net10.0` target for consumers. If it drops to `net11.0` only, delete the net10.0 `ItemGroup` in `Directory.Packages.props`; otherwise bump that group to the latest 10.0.x and keep both groups.
2. Move `samples/ramani-blazor-demo` to `net11.0`. Add `Microsoft.AspNetCore.Components.WebAssembly` and `.DevServer` 11.0.0 to the net11.0 group; move `Components.Web` from the RC to 11.0.0.
3. Move `global.json` to the GA 11.0.1xx SDK. Simplify the workflow "Setup .NET" step and its comment: the RC-band and `dotnet-quality` workaround is no longer needed.
4. Check `tools/dev-cli` and `.githooks` for any net10.0 or RC assumptions.
5. `./bin/dev build`, `./bin/dev test`, `./bin/dev verify-samples` (if present), and `ganda repo audit`. Run the WASM sample locally once to confirm it loads.

## Checklist

- [ ] Blazor library and demo target net11.0 (and net10.0 only if deliberately kept)
- [ ] ASP.NET Core Components packages on 11.0.0 stable; RC pin gone
- [ ] `global.json` on GA SDK; workflow Setup .NET simplified
- [ ] Build, tests, samples, audit green
- [ ] `ganda nuget outdated` shows no ASP.NET rows

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-16)

## Notes

Sibling task 030 covers the remaining non-framework bumps (CodeAnalysis.Analyzers, TimeWarp.SourceGenerators, TimeWarp.Builder) and documents why `Microsoft.CodeAnalysis.CSharp` stays pinned.
