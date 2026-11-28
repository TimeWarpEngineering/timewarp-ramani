# Use case diagrams in the Blazor demo and TimeWarp.Ramani.UseCases on nuget.org

## Description

Task 019 added `TimeWarp.Ramani.UseCases` (`UseCaseModel.Named(...)` builder, UC001 to UC008, `UseCaseDiagram.Emit` to Pele `usecase-beta` text, ledger example). Nothing draws it in the demo, and the package ships only to GitHub Packages because it is not in the public package list.

Follow Steve's request (2026-11-26): the Blazor demo shows use case models, and the release ships `TimeWarp.Ramani.UseCases` to nuget.org.

## Depends on

- **timewarp-pele task 047**: release TimeWarp.Pele 1.0.0-beta.3, the first package with `PeleRenderer.RenderUseCase`. Pele beta.2 (the pin today) has no use case renderer. Step 1 cannot start until beta.3 is on the GitHub Packages feed.

## Steps

1. Move `TimeWarp.Pele` in `Directory.Packages.props` to 1.0.0-beta.3.
2. New project `source/timewarp-ramani-usecases-pele` (package `TimeWarp.Ramani.UseCases.Pele`), mirroring `timewarp-ramani-classes-pele`: `RamaniUseCaseDiagram.Render(UseCaseModelDefinition, options)` fills a Pele `UseCaseModel` and calls `RenderUseCase`. Keep the Arial font pin pattern. Do not go through the mermaid text; map the definition directly, as `RamaniClassDiagram` does.
3. Blazor component `UseCaseDiagram.razor` in `source/timewarp-ramani-blazor`, alongside `StateMachineDiagram` and `ClassDiagram`. SVG in C#, no JS interop, themed by the existing `--pele-*` tokens.
4. Demo page `samples/ramani-blazor-demo/components/pages/UseCases.razor` showing the ledger example from `tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs` (move or share the example so the demo does not reference a test project). Add it to the nav in `DemoShell.razor`. Check light and dark mode.
5. Add `TimeWarp.Ramani.UseCases` to the public list in `tools/dev-cli/endpoints/public-package-publish.cs` (it depends only on `TimeWarp.Builder`, which the check allows). Update the workflow comment at the top of `.github/workflows/workflow.yml` and the readme package table (`GitHub Packages only` → nuget.org). The new `.UseCases.Pele` package stays on GitHub Packages like the other Pele-dependent packages.
6. Tests: substring checks for the use case SVG under `tests/timewarp-ramani-usecases-tests/pele/`, and a snapshot in the style of `tests/timewarp-ramani-pele-tests/snapshots/`.
7. Bump `<Version>` in `source/Directory.Build.props` to 1.0.0-beta.26 so a release can follow.

## Checklist

- [x] Pele pin 1.0.0-beta.3
- [x] `TimeWarp.Ramani.UseCases.Pele` renders the ledger model via `RenderUseCase`
- [x] `UseCaseDiagram` Blazor component; demo page in nav; readable in light and dark
- [x] UseCases in the public package list; workflow comment and readme table updated
- [x] Tests and snapshot added; build, test, audit green
- [x] Version 1.0.0-beta.26

## Goal (implementer restatement)

The use case model already builds and can emit `usecase-beta` text, and the Blazor demo has to draw it. `TimeWarp.Ramani.UseCases` belongs on nuget.org because it depends only on `TimeWarp.Builder`. The drawing goes through Pele's `RenderUseCase`, the ledger example appears on a demo page, and that package is on the public list.

Acceptance:

- `TimeWarp.Pele` stays at `1.0.0-beta.3` and `<Version>` stays `1.0.0-beta.26`. Task 036 already landed both, so this walk does not bump them again.
- `TimeWarp.Ramani.UseCases.Pele` maps a `UseCaseModelDefinition` onto a Pele `UseCaseModel` and calls `RenderUseCase`. The Arial font pin matches the class diagram. The mapping does not go through mermaid text.
- `UseCaseDiagram` draws that SVG in C#, themed by the existing `--pele-*` tokens. The demo nav has a Use cases page for the ledger model, readable in light and dark.
- `LedgerUseCases` stays in the use case test project and is link-compiled into the demo, the same way the class examples are. The namespace stays `TimeWarp.Ramani.UseCases.Examples`. The type does not ship in the nuget.org package.
- `TimeWarp.Ramani.UseCases` is on the public package list. The workflow comment, the readme table, and the releasing guide say nuget.org. `TimeWarp.Ramani.UseCases.Pele` stays on GitHub Packages. The public nupkg check skips the generator DLL for UseCases, because that package has no generator; it still requires the `TimeWarp.Builder` dependency. `./bin/dev pack` shows that nupkg passing the check.
- Substring checks and a snapshot cover the ledger SVG. Build, the affected test suites, and audit pass.

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-26)
- 2026-11-28 implementer: drew use case models through `RenderUseCase`, added the demo page, and put `TimeWarp.Ramani.UseCases` on the nuget.org list. The Pele pin and package version were already `1.0.0-beta.3` and `1.0.0-beta.26` from task 036. The public nupkg check skips a generator DLL for UseCases because that package has none. Editing `tools/dev-cli` made the dev-only pins `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` 4.0.0-beta.17 stale against 4.0.0-beta.18; both were bumped so `package-pin-currency` passes.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T08:18:32Z
- 2026-11-28 evidence: captured one screenshot per changed UI file on `/use-cases`. Light mode shows the shell, the stage, and the ledger SVG. Dark mode follows `--pele-*`. The output-limit toggle still replaces the SVG and restores it. `/` still draws `TaskPhaseMachine` and `/classes` still draws `TaskPhaseModel`. Console errors stayed the favicon 404 and the hot-reload settings 404.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T08:23:53Z
- 2026-11-28 review round 1: review oracle (claude, model claude-opus-5-5), effort 3, roster general. 3 open findings (M1 suggestion, M2 nit, M3 nit) in `review/round-1/merged.md`; fix pass requested. No misread of the goal restatement.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 94217df3-beda-4170-9f5a-3a59852201fb, max-turns 200, artifacts general.md, merged.md — 2026-11-28T08:27:09Z
- 2026-11-28 implement-fix: moved `LedgerUseCases` back to the use case tests and link-compiled it into the demo, dropped the public-nupkg count from the pack comment, and recorded `./bin/dev pack`.
- 2026-11-28 review round 2: review oracle (claude, model claude-opus-5-5), effort 1, roster general. M1, M2, M3 verified fixed; no new findings. Disposition `clean` in `review/disposition.md`. The goal restatement edit (link-compile instead of moving into the package) matches task Step 4 ("move or share"); no misread.

## Results

`TimeWarp.Ramani.UseCases.Pele` maps a built use case model onto Pele's `UseCaseModel` and calls `RenderUseCase`. The Blazor demo draws the ledger model at `/use-cases`. `TimeWarp.Ramani.UseCases` is in the public package list. `TimeWarp.Ramani.UseCases.Pele` stays on GitHub Packages.

`LedgerUseCases` stays in `tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs`. The demo link-compiles that file, so the page and the tests share one definition and the type does not ship in `TimeWarp.Ramani.UseCases`.

The public nupkg check still requires a `TimeWarp.Builder` dependency. It no longer requires a generator DLL for `TimeWarp.Ramani.UseCases`, because that package does not ship a generator.

Screenshots:

- [evidence/use-cases.png](evidence/use-cases.png) — `/use-cases` in light mode
- [evidence/use-cases-dark.png](evidence/use-cases-dark.png) — `/use-cases` in dark mode
- [evidence/diagram-stage.png](evidence/diagram-stage.png) — the diagram stage on `/use-cases`: model list, story, and ledger drawing
- [evidence/demo-shell.png](evidence/demo-shell.png) — the demo shell on `/use-cases` with Use cases selected
- [evidence/imports.png](evidence/imports.png) — `/use-cases` rendered through the UseCases imports
- [evidence/tokens.png](evidence/tokens.png) — `/use-cases` in dark mode, using the `--pele-*` tokens
- [evidence/use-case-diagram.png](evidence/use-case-diagram.png) — the `UseCaseDiagram` SVG for the ledger model

`dev run` opened `http://127.0.0.1:5295/use-cases`. The page title became `LedgerUseCases`, the diagram showed the ledger actors and use cases, and the output-limit toggle showed Pele's limit message and then restored the diagram. Console errors were the existing favicon 404 and the dev-server hot-reload settings 404.

Gates:

- `./bin/dev build` — passed (0 errors). The rebuild after the Nuru pin bump reported the pre-existing RS1041 (×2) and CM004 warnings.
- The new and edited test files are project Jaribu suites with no `#if !JARIBU_MULTI` standalone runfile, and `./bin/dev test` takes no file arguments, so CI runs them. The built suite executables were run directly:
  - `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests` — passed 45/45.
  - `tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests` — passed 33/33.
- `ganda repo audit` — passed (exit 0) after the Nuru pin bump. One advisory warning, `vscode-window-icon` (`.vscode/settings.json` missing); that file is gitignored local state. The commit-hook attest had failed `package-pin-currency` on `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` 4.0.0-beta.17; both are now 4.0.0-beta.18.
- Evidence recapture changed no product or test file, so those gates were not run again.

Fix-pass gates (review round 1):

- `./bin/dev build` — passed (0 errors). Pre-existing RS1041 (×2) and CM004 warnings.
- The tests that name `LedgerUseCases` are project Jaribu files with no `#if !JARIBU_MULTI` guard, so `dotnet run --file` does not apply and CI runs the suite:
  - `tests/timewarp-ramani-usecases-tests/pele/ledger-diagram.cs` — included in the suite run below.
  - `tests/timewarp-ramani-usecases-tests/pele/use-case-diagram-snapshots.cs` — included in the suite run below.
  - `tests/timewarp-ramani-usecases-tests/traces/ledger.traces.cs` — included in the suite run below.
  - `tests/timewarp-ramani-usecases-tests/mermaid/use-case-diagram.cs` — included in the suite run below.
- `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests` — passed 45/45.
- `./bin/dev pack` — passed. Output ended with `Packed set verified` and listed `TimeWarp.Ramani.UseCases.1.0.0-beta.26.nupkg`. That nupkg passed the public check: no `analyzers/` entry, `readme.md` present, and `lib/net11.0/TimeWarp.Ramani.UseCases.dll` does not contain `LedgerUseCases`.
- `ganda repo audit` — passed (exit 0). One advisory warning, `vscode-window-icon`.
- [evidence/use-cases.png](evidence/use-cases.png) — recaptured on `/use-cases` after the `UseCases.razor` comment edit. The file bytes did not change. Heading `LedgerUseCases`, the ledger SVG, and nav State, Class, Use cases. Console errors stayed the favicon 404 and the hot-reload settings 404.

### How to validate

Smoke:
```bash
grep -n 'TimeWarp.Ramani.UseCases' tools/dev-cli/endpoints/public-package-publish.cs
./bin/dev build
./bin/dev pack
./bin/dev run
```

Expect: `TimeWarp.Ramani.UseCases` is in `NuGetOrgPackageIds`. The build succeeds with 0 errors. `./bin/dev pack` prints `Packed set verified`, and `TimeWarp.Ramani.UseCases` passes the public nupkg check: readme, Unlicense, repository URL, release-notes link, a `TimeWarp.Builder` dependency, and no generator DLL. `http://127.0.0.1:5295/use-cases` draws the ledger model with the Use cases link selected. Light and dark follow the page's `--pele-*` tokens. The output-limit button replaces the SVG with Pele's limit message and the page stays up. The ledger example is `tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs`, link-compiled into the demo.

### Review

- Round 1 (effort 3, roster general): 0 bug, 1 suggestion, 2 nit. The fix pass implemented all three.
  - M1 (suggestion): `LedgerUseCases` is back in the use case test project and link-compiled into the demo. It is not in the public nupkg.
  - M2 (nit): `tools/dev-cli/endpoints/pack-command.cs` Design comment says "The public nupkgs" and no longer counts them.
  - M3 (nit): `./bin/dev pack` is recorded above. `TimeWarp.Ramani.UseCases` passed the public nupkg check.
- Round 2 (effort 1, roster general): M1, M2, M3 verified fixed; no new findings.
- Final counts: bug 0; suggestion 1 fixed; nit 2 fixed; 0 open; 0 wontfix.
- Disposition: **clean**, 2 rounds, no escalations.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md` (final ledger), `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 1 fix pass: M1, M2, and M3 are implemented on this branch.
- Round 2: Done
## Notes

- Task 020 (sequence page) also unblocks on Pele beta.3 (Pele 008 merged 2026-11-26). It can run after this task on the same Pele pin.
