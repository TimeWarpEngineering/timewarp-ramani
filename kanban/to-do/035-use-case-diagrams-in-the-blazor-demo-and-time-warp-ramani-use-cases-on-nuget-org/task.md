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

- [ ] Pele pin 1.0.0-beta.3
- [ ] `TimeWarp.Ramani.UseCases.Pele` renders the ledger model via `RenderUseCase`
- [ ] `UseCaseDiagram` Blazor component; demo page in nav; readable in light and dark
- [ ] UseCases in the public package list; workflow comment and readme table updated
- [ ] Tests and snapshot added; build, test, audit green
- [ ] Version 1.0.0-beta.26

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-26)

## Notes

- Task 020 (sequence page) also unblocks on Pele beta.3 (Pele 008 merged 2026-11-26). It can run after this task on the same Pele pin.
