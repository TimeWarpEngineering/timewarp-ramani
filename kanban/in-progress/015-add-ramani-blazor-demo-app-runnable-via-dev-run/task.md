# Add Ramani Blazor demo app runnable via dev run

## Description

Add a small Blazor demo app so we can see the diagrams `StateMachineDiagram.razor` draws in a browser.
Today nothing shows them: the component tests check the markup with `HtmlRenderer`, and
`samples/ramani-aot-host` only checks that the SVG string starts with `<svg`.

The demo lives in this repo (not timewarp-architecture, which is the `dotnet new` template and would
ship the demo to every generated app). It sits next to `samples/ramani-aot-host`.

Add a `dev run` endpoint to the dev CLI that starts the demo, so `dev run` is the one way to launch it.

## Checklist

- [ ] New project `samples/ramani-blazor-demo/ramani-blazor-demo.csproj` (Blazor Web App, `net10.0`, not packable), added to `timewarp-ramani.slnx` under `/samples/`
- [ ] References `timewarp-ramani-blazor` and the generator as an analyzer only (same pattern as `ramani-aot-host.csproj`)
- [ ] Example machines linked from `tests/timewarp-ramani-tests/examples/*.cs` (Compile Include + Link), not copied, so the demo cannot drift from the conformance tests
- [ ] Home page lists the example machines. Selecting one renders it with `StateMachineDiagram`
- [ ] Show the `PeleException` message path (the component already handles it), without crashing the page
- [ ] Follow tw-blazor / tw-blazor-css-strategy (CSS isolation, no `<style>` in components) and tw-csharp file naming
- [ ] `tools/dev-cli/endpoints/run-command.cs`: `[NuruRoute("run", Description = "Run the Ramani Blazor demo app")]`, runs `dotnet run --project samples/ramani-blazor-demo` from the repo root via TimeWarp.Amuru (tw-amuru), streams output, and stops on Ctrl+C
- [ ] `dev --help` lists `run`. `dev self-install` rebuilds `./bin/dev` with it
- [ ] `dev build` and `dev test` stay green
- [ ] Manual check: `dev run`, open the printed URL, and confirm at least `TaskPhaseMachine` and `DoorMachine` draw correctly. Add a screenshot (tw-playwright) to `## Results`
- [ ] Readme: short "Demo" section saying `dev run`

## Session

- Created: ses_e48cc44abffe5bzBCN0qze1aUp (2026-11-07)

## Notes

- Component: `source/timewarp-ramani-blazor/StateMachineDiagram.razor` (task 064-009). It draws the SVG in C# during render, so Server rendering is enough. WebAssembly is not needed for the demo.
- `TimeWarp.Pele` restores from the private GitHub packages source. `dev` already fills the credential from `gh auth token` (`GitHubPackagesRestore.PrepareAsync`), so `dev run` gets that for free.
- Out of scope: wiring Ramani into timewarp-architecture. That happens when a real feature needs it.
- Requested by Steven 2026-11-08.
