# Round 1 — general
**Date:** 2026-11-08
**Scope reviewed:** branch vs master (e35745e product commit): `samples/ramani-blazor-demo/**`, `tools/dev-cli/endpoints/run-command.cs`, `timewarp-ramani.slnx`, `readme.md`; call sites in `source/timewarp-ramani-blazor/StateMachineDiagram.razor`, `msbuild/repository.props`, `samples/ramani-aot-host/ramani-aot-host.csproj`, `tools/dev-cli/endpoints/build-command.cs`.

## Summary

The change adds a Blazor Server demo (`samples/ramani-blazor-demo`, `net10.0`, not packable, in the slnx under `/samples/`). It links every machine in `tests/timewarp-ramani-tests/examples/*.cs` plus the AOT host's `door-machine.cs` by `Compile Include` + `Link`. It also adds `dev run`, which streams `dotnet run --project samples/ramani-blazor-demo` from the repo root through Amuru. Risk is low: it is a sample and a dev-only command, and no library code changed.

Verified against the repo:
- `dotnet build samples/ramani-blazor-demo -c Release`: 0 warnings, 0 errors.
- `./bin/dev --help` lists `run  Run the Ramani Blazor demo app`.
- `DemoMachines.All` lists all 10 `Definition()` machines found in `examples/*.cs`, plus `DoorMachine` (11 total). None are missing.
- The project references match the `ramani-aot-host` pattern: the generator is `OutputItemType="Analyzer"` with `ReferenceOutputAssembly="false"`. `$(TestsDirectory)` and `$(SamplesDirectory)` come from `msbuild/repository.props`.
- The output-limit path works. `StateMachineDiagram.OnParametersSet` catches `PeleException` and shows the message. The page also caches each definition by name, so the component's reference-equality guard redraws only when the selection or the `RenderOptions` instance changes. The `ErrorBoundary` is a second safety net, and `Recover()` runs on every selection or toggle.
- CSS uses isolated `.razor.css` files plus global tokens in `wwwroot`, and no component has a `<style>` element. Each Razor file has one `@code` block at the top. C# file names are kebab-case.
- `run-command.cs` treats exit 0, 130 and 143 (SIGINT and SIGTERM) and `OperationCanceledException` as a stop, and sets `Environment.ExitCode` for any other exit code. This matches the other endpoints.
- The Goal restatement matches the task. Linking `DoorMachine` from the AOT host is a scoped addition the manual check needs, and the restatement states it openly. This is not a misread.

## Issues

### Issue 1 — Severity: nit
- File: samples/ramani-blazor-demo/components/pages/Home.razor:44
- Description: tw-blazor says component event handlers only dispatch TimeWarp.State actions, and tw-blazor-layout prefers an empty `LayoutComponentBase` with a cascaded page-component shell. `Home.razor` mutates page-local fields in `Select` / `ToggleOutputLimit`, and `MainLayout.razor` holds the chrome. The task checklist scopes the tw-blazor requirement to CSS isolation, no `<style>`, and naming, and the deviation is documented in the components' Purpose/Design comments.
- Suggestion: Accept for this single-page sample. Pulling TimeWarp.State and a shell component into a library demo would add a dependency and indirection for no benefit. Revisit only if the demo grows more pages or shared state.
- Status: open
