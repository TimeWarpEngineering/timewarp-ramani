# Add Ramani Blazor demo app runnable via dev run

## Description

Add a small Blazor demo app so we can see the diagrams `StateMachineDiagram.razor` draws in a browser.
Today nothing shows them: the component tests check the markup with `HtmlRenderer`, and
`samples/ramani-aot-host` only checks that the SVG string starts with `<svg`.

The demo lives in this repo (not timewarp-architecture, which is the `dotnet new` template and would
ship the demo to every generated app). It sits next to `samples/ramani-aot-host`.

Add a `dev run` endpoint to the dev CLI that starts the demo, so `dev run` is the one way to launch it.

## Checklist

- [x] New project `samples/ramani-blazor-demo/ramani-blazor-demo.csproj` (Blazor Web App, `net10.0`, not packable), added to `timewarp-ramani.slnx` under `/samples/`
- [x] References `timewarp-ramani-blazor` and the generator as an analyzer only (same pattern as `ramani-aot-host.csproj`)
- [x] Example machines linked from `tests/timewarp-ramani-tests/examples/*.cs` (Compile Include + Link), not copied, so the demo cannot drift from the conformance tests
- [x] Home page lists the example machines. Selecting one renders it with `StateMachineDiagram`
- [x] Show the `PeleException` message path (the component already handles it), without crashing the page
- [x] Follow tw-blazor / tw-blazor-css-strategy (CSS isolation, no `<style>` in components) and tw-csharp file naming
- [x] `tools/dev-cli/endpoints/run-command.cs`: `[NuruRoute("run", Description = "Run the Ramani Blazor demo app")]`, runs `dotnet run --project samples/ramani-blazor-demo` from the repo root via TimeWarp.Amuru (tw-amuru), streams output, and stops on Ctrl+C
- [x] `dev --help` lists `run`. `dev self-install` rebuilds `./bin/dev` with it
- [x] `dev build` and `dev test` stay green
- [x] Manual check: `dev run`, open the printed URL, and confirm at least `TaskPhaseMachine` and `DoorMachine` draw correctly. Add a screenshot (tw-playwright) to `## Results`
- [x] Readme: short "Demo" section saying `dev run`

## Results

`samples/ramani-blazor-demo` is a Blazor Server app on `net10.0`. It links the conformance machines under `tests/timewarp-ramani-tests/examples/` and links `DoorMachine` from the AOT host. The home page lists them and draws the selected one with `StateMachineDiagram`. "Show output-limit error" passes `OutputLimit = 10`, the component shows Pele's message, and the page stays up. `dev run` starts `dotnet run --project samples/ramani-blazor-demo` from the repo root.

### How to validate

Smoke: from the repo root, run `dev run` and open the printed URL (`http://127.0.0.1:5295`).

Expect: the list includes `TaskPhaseMachine` and `DoorMachine`. `TaskPhaseMachine` draws the task-phase diagram, including Backlog, ToDo, and Claimed. Choosing `DoorMachine` draws Closed, Opened, and Locked. "Show output-limit error" replaces the drawing with "Diagram output is longer than the limit of 10 characters." and the page stays up. "Show diagram" draws it again.

![TaskPhaseMachine](results/task-phase-machine.png)

![DoorMachine](results/door-machine.png)

![Output limit](results/output-limit.png)

`dev build` succeeded. The only warning is the pre-existing CM004 on `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`. `dev test` passed 720, failed 0. `dev self-install` rebuilt `./bin/dev`, and `dev --help` lists `run`. `ganda repo audit` passes. `--fix` wrote the ignored `.vscode/settings.json` window title for `vscode-window-icon`.

### Review

- Rounds: 1. Effort 2, roster: general.
- Final counts: bug 0, suggestion 0, nit 1 (wontfix). Open: 0.
- Disposition: **accepted-exceptions**. M1 (nit): the one-page demo keeps handler state on the page and the chrome in `MainLayout`, instead of using TimeWarp.State and a cascaded shell. The task limited tw-blazor to CSS isolation, no `<style>`, and naming, and all three hold.
- The reviewer checked: the demo builds with 0 warnings, `dev --help` lists `run`, all 10 example machines plus `DoorMachine` are linked, and the output-limit path shows Pele's message. The Goal restatement matches the task, so it is not a misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: ses_e48cc44abffe5bzBCN0qze1aUp (2026-11-07)
- Implementation: 2026-11-08
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b75a-c005-77c1-ac5f-10c604f658a6, max-turns 500, Done — 2026-11-07T19:12:53Z
- Review oracle: claude (claude-opus-5-5), effort 2, roster general, turn cap 120, round 1, disposition accepted-exceptions — 2026-11-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0dc0d603-8856-46b3-83f2-0defa2fc34f4, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-11-07T19:15:16Z

## Review

- Round 1: Done

## Notes

- Component: `source/timewarp-ramani-blazor/StateMachineDiagram.razor` (task 064-009). It draws the SVG in C# during render, so Server rendering is enough. WebAssembly is not needed for the demo.
- `TimeWarp.Pele` restores from the private GitHub packages source. `dev` already fills the credential from `gh auth token` (`GitHubPackagesRestore.PrepareAsync`), so `dev run` gets that for free.
- Out of scope: wiring Ramani into timewarp-architecture. That happens when a real feature needs it.
- Requested by Steven 2026-11-08.

## Goal (implementer restatement)

The diagrams `StateMachineDiagram` draws are only checked as HTML strings today. Nothing in a browser shows them. I will add a small Blazor Server demo in this repo, next to `samples/ramani-aot-host`, so a person can open those diagrams. The demo stays out of the `dotnet new` template.

Acceptance:

- `samples/ramani-blazor-demo` is a Blazor Web App on `net10.0`, not packable, and sits in `timewarp-ramani.slnx` under `/samples/`.
- It references `timewarp-ramani-blazor`, and the Ramani generator is an analyzer only, the same way `ramani-aot-host` references it.
- The conformance machines are compiled from `tests/timewarp-ramani-tests/examples/*.cs` with `Compile` and `Link`, not copied. `DoorMachine` is linked from the AOT host the same way, because the manual check asks for that drawing and that file is not under `examples/`.
- The home page lists the machines. Choosing one draws it with `StateMachineDiagram`.
- A control forces Pele's output limit so the component shows the `PeleException` message and the page stays up.
- Razor keeps one `@code` block at the top. CSS is isolated stylesheets, with no `<style>` element. C# files use kebab-case names.
- `dev run` starts `dotnet run --project samples/ramani-blazor-demo` from the repo root through TimeWarp.Amuru, streams the output, and stops when Ctrl+C cancels it. After `dev self-install`, `dev --help` lists `run`.
- `dev build` and `dev test` stay green.
- I open the printed URL, confirm `TaskPhaseMachine` and `DoorMachine` draw, and put the screenshots in Results.
- The readme has a short Demo section that says `dev run`.
