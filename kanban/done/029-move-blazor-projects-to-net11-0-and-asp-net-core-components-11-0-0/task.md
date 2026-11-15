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

## Goal (implementer restatement)

Retire the .NET 11 RC pin and the net10.0 branch of the Blazor stack now that .NET 11 is GA.

Decision (step 1): `timewarp-ramani-blazor` drops `net10.0` and targets `net11.0` only. The package is
still `1.0.0-beta.x`, the only in-repo consumer is the demo, and keeping net10.0 would leave a
10.0.13 -> 11.0.0 row in `ganda nuget outdated`, which the checklist says must be gone. The other
libraries (runtime, classes, pele, taratibu, interactions) keep `net10.0;net11.0`; this task does not touch them.

Acceptance:
- `timewarp-ramani-blazor` and `samples/ramani-blazor-demo` target `net11.0`.
- `Directory.Packages.props` has one unconditioned group with Components.Web, WebAssembly and
  WebAssembly.DevServer at 11.0.0; the net10.0 group and the RC pin are gone.
- `global.json` pins the GA SDK `11.0.100`; the workflow "Setup .NET" step installs `10.0.x` (runtime for the
  multi-targeted libraries) and `11.0.x`, with a short comment and no RC-band workaround.
- `tools/dev-cli` and `.githooks` checked for net10.0/RC assumptions.
- `./bin/dev build`, `./bin/dev test`, `./bin/dev verify-samples`, `ganda repo audit` green; WASM demo loads once locally.
- `ganda nuget outdated` lists no ASP.NET rows.

## Checklist

- [x] Blazor library and demo target net11.0 (and net10.0 only if deliberately kept)
- [x] ASP.NET Core Components packages on 11.0.0 stable; RC pin gone
- [x] `global.json` on GA SDK; workflow Setup .NET simplified
- [x] Build, tests, samples, audit green
- [x] `ganda nuget outdated` shows no ASP.NET rows

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-16)
- Implement (2026-11-16): merged origin/master (kanban land commit), then made the edits below. The audit
  advisory `vscode-window-icon` (missing local, gitignored `.vscode/settings.json`) was cleared with
  `ganda repo audit --fix`; nothing tracked changed.
- Commit 29e87a7: post-commit `ganda repo attest` failed once with "Text file busy" on `bin/dev` (transient; nothing
  held the file afterwards). This kitchen-note commit re-runs the hook to attest HEAD.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T19:17:50Z
- Review round 1: general (grok, effort 1, turn cap 80), session `01a1e0a5-1a77-76c2-b3db-4fdcc2d5c5ce` (2026-11-16). One open bug, M1. See `review/round-1/merged.md`. Disposition not written.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e0a5-1a77-76c2-b3db-4fdcc2d5c5ce, max-turns 80, artifacts general.md, merged.md — 2026-11-15T19:21:52Z
- Fix pass for review round 2 (2026-11-16): fixed M1. The readme publish path now says `net11.0`.
- Commit dd2e989: post-commit `ganda repo attest` again failed with "Text file busy" on `bin/dev`. This kitchen-note commit re-runs the hook to attest HEAD.
- Review round 2: general (grok, effort 1, turn cap 80), session `01a1e0aa-724e-7b72-a361-ca189c231201` (2026-11-16). M1 verified fixed. No new findings. Disposition clean. See `review/round-2/merged.md` and `review/disposition.md`.

## Results

- `source/timewarp-ramani-blazor` now targets `net11.0` only (was `net10.0;net11.0`). Decided to drop net10.0: the package is
  beta, the demo is its only in-repo consumer, and a kept net10.0 row would stay outdated (10.0.13 -> 11.0.0).
  The other libraries keep `net10.0;net11.0`.
- `samples/ramani-blazor-demo` targets `net11.0`.
- `Directory.Packages.props`: the two `TargetFramework`-conditioned ASP.NET groups are gone. One unconditioned group pins
  Components.Web, WebAssembly and WebAssembly.DevServer at 11.0.0 stable. The RC pin is gone.
- `global.json` SDK `11.0.100-rc.3.26522.148` -> `11.0.100` (rollForward `latestFeature` kept).
- `.github/workflows/workflow.yml` "Setup .NET" installs `10.0.x` and `11.0.x` with a two-line comment. The RC-band and
  `dotnet-quality` explanation is removed.
- `tools/dev-cli` and `.githooks`: no net10.0 or RC assumptions found (grep for `net10`, `rc.`, `11.0.100`, `10.0.`).
  `ramani-aot-host` stays `net10.0`; it uses no ASP.NET packages and is out of scope.

### Gates

| Gate | Command | Result |
|------|---------|--------|
| Build | `./bin/dev build` | Pass. 0 errors, 1 warning: the deliberate CM004 conformance fixture `abstract-leaf.cs`, already present. |
| Test | `./bin/dev test` | Pass. 759 passed, 0 failed, 0 skipped. |
| Samples | `./bin/dev verify-samples` | Pass. "Samples verified successfully!" |
| Audit | `ganda repo audit`, then `ganda repo audit --fix` | First run passed with 1 advisory (`vscode-window-icon`). After `--fix`: 45 passed, 0 failed, 1 skipped. |
| Outdated | `ganda nuget outdated` | The 3 ASP.NET packages are up to date at 11.0.0. The remaining 1 row is the deliberate `Microsoft.CodeAnalysis.CSharp` 4.14.0 pin (task 030). |
| WASM load | `dotnet run -c Release --no-build --project samples/ramani-blazor-demo --urls http://127.0.0.1:5291`, then playwright-cli | Pass. Blazor booted and set the page title to `TaskPhaseMachine`. The only console error is a `favicon.ico` 404. |

### Round-2 fix pass (M1)

- `readme.md:29`: `dotnet publish samples/ramani-blazor-demo -c Release` output path changed from
  `bin/Release/net10.0/publish/wwwroot` to `bin/Release/net11.0/publish/wwwroot`. The demo targets `net11.0` and sets
  no output override. `review/round-1/merged.md` M1 is marked fixed.

| Gate | Command | Result |
|------|---------|--------|
| Build | `./bin/dev build` | Pass. 0 errors. |
| Test | `./bin/dev test` | Pass. 759 passed, 0 failed, 0 skipped. |
| Audit | `ganda repo audit` | Pass. 45 passed, 0 failed, 1 skipped. |

### Review disposition

- Rounds: 2. Roster: general only, effort 1 (turn cap 80).
- Counts: bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0.
- Disposition: clean. No wontfix and no escalation. The implementer restatement matches the original steps, including the choice to drop the Blazor library's `net10.0` target. No misread.
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:
```bash
./bin/dev build && ./bin/dev test && ./bin/dev verify-samples
grep -n "TargetFramework" source/timewarp-ramani-blazor/timewarp-ramani-blazor.csproj samples/ramani-blazor-demo/ramani-blazor-demo.csproj
grep -n "AspNetCore\|rc\." Directory.Packages.props global.json .github/workflows/workflow.yml
grep -n "publish/wwwroot" readme.md
ganda nuget outdated
dotnet run --project samples/ramani-blazor-demo   # open the printed URL
```

Expect: build and tests green. Both csproj files show `net11.0` only. The grep shows three ASP.NET `PackageVersion` lines
at `11.0.0` and no `rc.` match. The readme publish path ends in `bin/Release/net11.0/publish/wwwroot`. `ganda nuget outdated` lists no `Microsoft.AspNetCore.*` row. The demo opens and draws
the TaskPhaseMachine diagram.

## Review

- Round 1: one bug, M1 (readme publish path still said `net10.0`).
- Round 2: Done
## Notes

Sibling task 030 covers the remaining non-framework bumps (CodeAnalysis.Analyzers, TimeWarp.SourceGenerators, TimeWarp.Builder) and documents why `Microsoft.CodeAnalysis.CSharp` stays pinned.
