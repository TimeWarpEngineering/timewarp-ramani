# Convert the Blazor demo app to standalone WebAssembly

## Goal (implementer restatement)

Turn `samples/ramani-blazor-demo` into a standalone Blazor WebAssembly app that is a static site. The diagrams stay the ones already in the demo: the state-machine page and the class-diagram page. Task 020 has not landed, so there is no sequence page to keep. Nothing in the sample should still register a server circuit or a render mode.

Done means:

- The project uses `Microsoft.NET.Sdk.BlazorWebAssembly` and `WebAssemblyHostBuilder`. `App.razor`, `Routes.razor`, the layout, and the pages stay. The host document is `wwwroot/index.html` and it links `app.css` and `css/tokens.css`.
- Both pages draw in the browser. For one machine, the SVG from this WebAssembly build matches the SVG from the Server build that was here at the start of the task.
- `./bin/dev run` still starts the demo and the listening URL is visible.
- `dotnet publish -c Release` reports no trim warnings from `timewarp-ramani-blazor`, `timewarp-ramani-pele`, or `timewarp-ramani-classes-pele`. The published `wwwroot` size is written down. Compression is on. Ahead-of-time compilation is only turned on if the first diagram is slow to appear.
- The GitHub Pages choice is written down: either a master-push job that does not run on release and does not touch package promotion, or a note of what that job would take.
- The readme section that tells a person how to run the sample matches the WebAssembly host.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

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

- [x] Project is standalone WebAssembly; no server registrations remain
- [x] All existing demo pages draw in the browser and match the Server-build SVG
- [x] `./bin/dev run` starts the demo and prints the URL
- [x] Release publish has no trim warnings from Ramani projects; size recorded
- [x] Pages deploy decision recorded (added, or what it would take)
- [x] Readme updated
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)
- Implementation: converted the demo on this branch. `ganda repo audit --fix` wrote the ignored `.vscode/settings.json` window title (`window.title` includes `timewarp-ramani`). That file stays untracked, the same as task 010. Audit then passed 40 checks, 0 failed.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1bf38-bb8c-7e01-bb67-c7608d6ac96e, max-turns 500, Done — 2026-11-09T07:52:41Z
- Review round 1 (2026-11-09): review oracle (claude, model claude-opus-5-5), effort 2, roster general. 1 bug open (M1: the readme's `dotnet publish --project` command fails with MSB1001). Fix pass requested. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`. No disposition yet.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3ac6cbcd-a090-44b4-88e6-845e007ef1d9, max-turns 120, artifacts general.md, merged.md — 2026-11-09T07:55:38Z
- Fix pass (2026-11-09): M1 fixed. The readme publish command is positional, and the output path is named. Session 01a1bf4e-4008-79a0-b11d-11ad9ac34c49.
- Review round 2 (2026-11-09): review-2 oracle (claude, model claude-opus-5-5), effort 1, roster general, headless ganda task work. Reviewed the fix delta `eab07f0..6832834`. M1 was confirmed fixed and there are no new findings. Disposition: clean.
- Installed ganda changed during this walk: was 50433520 bytes e7009d6cfb249b59c8f029c913a405aad910dd19db1f09032ba36c9df0eed8b6; now 50441856 bytes c96613f2405eba18846937d6cfa764ae39a6ea9f2a0cfd4154d1b721a58912f6

## Results

`samples/ramani-blazor-demo` is a standalone Blazor WebAssembly app on `net10.0`. Task 020 has not landed, so the pages are the state-machine page and the class-diagram page. `App.razor` hosts `Routes`. The document, `css/tokens.css`, `app.css`, and `ramani-blazor-demo.styles.css` are linked from `wwwroot/index.html`. Server render modes, `appsettings*.json`, and `blazor.web.js` are gone. `tools/dev-cli/endpoints/run-command.cs` is unchanged: `dotnet run` on this SDK still serves the site and prints the listening URL.

SVG comparison, `TaskPhaseMachine` and `TaskPhaseModel`. The Server build was prerendered at `http://127.0.0.1:5295/` and `/classes` before the conversion. The WebAssembly build was read from the browser after the runtime drew the same two diagrams. The browser writes empty elements as `<path></path>` where the Server HTML used `<path/>`. Parsed as XML, both trees match: 0 differences on the state diagram and 0 differences on the class diagram.

The readme tells a person to publish with `dotnet publish samples/ramani-blazor-demo -c Release`. `dotnet publish` takes the project as a positional argument, so `--project` is not used. The static site lands in `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`.

Release publish (`dotnet publish samples/ramani-blazor-demo -c Release`) reported 0 warnings. The linker ran (`Optimizing assemblies for size`). `BlazorEnableCompression` is true and the publish folder has 53 `.gz` files and 53 `.br` files. `wwwroot` is 17.03 MiB altogether: 10.10 MiB uncompressed, 3.89 MiB gzip, 3.04 MiB brotli. Published Ramani assemblies: `TimeWarp.Ramani.Blazor` 10,005 bytes, `TimeWarp.Ramani.Pele` 25,877 bytes, `TimeWarp.Ramani.Classes.Pele` 15,637 bytes. No trim warning from those projects, so nothing was suppressed. `RunAOTCompilation` stays off. A warm reload drew `TaskPhaseMachine` in 940 ms, so the first diagram is not slow enough to pay for a larger ahead-of-time download. The `wasm-tools` workload is not installed. After the linker, the publish log says `Publishing without optimizations`. That line is the optional native-size pass, not a skipped trim.

GitHub Pages is not added. A later job would be a separate step in `.github/workflows/workflow.yml` with `if: github.event_name == 'push' && github.ref == 'refs/heads/master'`, so it does not run on `release` and does not enter the C# promotion path. That job needs `contents: write` for itself only. Publish with `<base href="/timewarp-ramani/" />` for the project Pages URL, and keep `/` for `dev run`. Push the publish `wwwroot` to `gh-pages`, and copy `index.html` to `404.html` so `/classes` survives a host with no SPA fallback.

Browser check on `http://127.0.0.1:5295`: State and Class navigation, `LedgerModel`, the output-limit refusal, `DoorMachine` (`viewBox` `0 0 376 425`), and `/missing` ("That page is not in the demo."). Linked stylesheets are `css/tokens.css`, `app.css`, and `ramani-blazor-demo.styles.css`. The header background is `rgb(36, 49, 38)`. The only console error is the dev server's missing `hot-reload-settings.json`.

`./bin/dev build` succeeded (the pre-existing CM004 on the classes test fixture remains). `./bin/dev test` passed 756 tests, 0 failed. `ganda repo audit` passes all checks.

### How to validate

Smoke:

1. `./bin/dev run`
2. Open `http://127.0.0.1:5295/`. Confirm `TaskPhaseMachine` is drawn.
3. Open Class. Confirm `TaskPhaseModel` is drawn.
4. Click `Show output-limit error`.
5. `dotnet publish samples/ramani-blazor-demo -c Release`

Expect:

- The terminal prints `Now listening on: http://127.0.0.1:5295`.
- Both pages draw an SVG. The output-limit control shows Pele's refusal and the page stays up.
- Publish finishes with 0 warnings. The static site is `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`.

### Review disposition

- Rounds: 2. Round 1 was effort 2 and round 2 was effort 1. Both used one general reviewer.
- Final counts: bug 1 fixed, 0 open, 0 wontfix. No suggestions or nits.
- Disposition: **clean**. M1 (the readme used `dotnet publish --project`, which fails with MSB1001) was fixed in `6832834` and checked in round 2 by running the publish command. No wontfix and no escalations.
- Artifacts: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: M1 fixed in `readme.md`.
- Round 2: Done
## Notes

Filed 2026-11-09. Do this after task 021 (class diagram page) merges so the conversion covers both pages at once. Task 020 (sequence page) is blocked on Pele task 008 and may land before or after; either order is fine.

Trade-off accepted: a larger first download and a load delay before the first diagram, with no prerender. If that proves bad, the fallback is a thin host that prerenders and then hydrates WebAssembly, which the component already supports.
