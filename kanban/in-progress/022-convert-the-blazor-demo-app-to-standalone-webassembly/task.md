# Convert the Blazor demo app to standalone WebAssembly

## Description

`samples/ramani-blazor-demo` (task 015) is a Blazor Server app: `Microsoft.NET.Sdk.Web`, `AddInteractiveServerComponents`, `@rendermode InteractiveServer` on the pages. Nothing in it needs a server. There is no API, the demo machines are static C# definitions compiled into the app, and `StateMachineDiagram` was designed for WebAssembly: SVG is drawn in C# during render, text is measured with Pele's Arial advance table instead of a JS canvas, no JS interop, and the library marks `browser` as a supported platform with AOT and trim analyzers on.

Convert the demo to a standalone Blazor WebAssembly app so it is a static site. That makes it publishable to GitHub Pages or any static host, removes the SignalR circuit, and proves the component works in the browser runtime.

## Steps

1. Change the project to `Microsoft.NET.Sdk.BlazorWebAssembly` with `WebAssemblyHostBuilder` in `program.cs`. Drop the server render-mode registrations and the `@rendermode` directives. Keep `App.razor`, `Routes.razor`, layout and pages; move static assets into `wwwroot` with an `index.html` host page that links `app.css` and `css/tokens.css`.
2. Keep every page that exists at the time of the work: the state machine page, the class diagram page from task 021, and the sequence page if task 020 has landed. Confirm each draws identically to the Server build; the component's own Design note says the markup must be equal across hosting models, so compare the SVG from both builds for one machine and record the result under Results.
3. `./bin/dev run` must still start the demo. Update `tools/dev-cli/endpoints/run-command.cs` if `dotnet run` on a WebAssembly project needs different handling (it serves through the dev server; confirm the URL print).
4. Publish check: `dotnet publish -c Release` and confirm the trimmed, AOT-analyzed output has no trim warnings from `timewarp-ramani-blazor`, `timewarp-ramani-pele`, or `timewarp-ramani-classes-pele`. Fix or suppress with a reason any warning that is ours. Record the published `wwwroot` size under Results; use `BlazorEnableCompression` and consider `RunAOTCompilation` only if first-draw latency is poor.
5. Optional, decide and record: a GitHub Pages deploy job in `.github/workflows/workflow.yml` on master push, publishing the demo to `gh-pages` with the correct `<base href>`. If added, it must not run on the release event and must not affect the package promotion path. If not added now, note what it would take.
6. Update the demo readme or the readme section that describes running the sample.

Follow `tw-blazor`, `tw-blazor-css-strategy` (CSS isolation, no `<style>` elements), `tw-blazor-layout` if chrome is added, and `tw-csharp`.

## Checklist

- [ ] Project is standalone WebAssembly; no server registrations remain
- [ ] All existing demo pages draw in the browser and match the Server-build SVG
- [ ] `./bin/dev run` starts the demo and prints the URL
- [ ] Release publish has no trim warnings from Ramani projects; size recorded
- [ ] Pages deploy decision recorded (added, or what it would take)
- [ ] Readme updated
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)

## Notes

Filed 2026-11-09. Do this after task 021 (class diagram page) merges so the conversion covers both pages at once. Task 020 (sequence page) is blocked on Pele task 008 and may land before or after; either order is fine.

Trade-off accepted: a larger first download and a load delay before the first diagram, with no prerender. If that proves bad, the fallback is a thin host that prerenders and then hydrates WebAssembly, which the component already supports.
