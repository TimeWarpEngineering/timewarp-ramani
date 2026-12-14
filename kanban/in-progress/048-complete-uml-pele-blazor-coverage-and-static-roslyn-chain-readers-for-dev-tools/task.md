# Complete UML Pele Blazor coverage and static Roslyn chain readers for DevTools

## Description

`timewarp-ramani` currently renders State Machines, Class Diagrams, Object Diagrams, Use Cases, and Sequence Diagrams through `TimeWarp.Pele`, and ships Blazor components for four of them (`StateMachineDiagram.razor`, `ClassDiagram.razor`, `UseCaseDiagram.razor`, `SequenceDiagram.razor`). Two gaps remain before `timewarp-dev-tools` (task `014`) can discover and live-reload all 6 UML diagram kinds purely from Roslyn syntax/semantic models without compiling or executing target code:

1. **Missing Pele/Blazor adapters:** `ObjectDiagram.razor` is missing from `TimeWarp.Ramani.Blazor` (even though `RamaniObjectDiagram` already exists in `TimeWarp.Ramani.Classes.Pele`), and `TimeWarp.Ramani.Packages` has neither a `TimeWarp.Ramani.Packages.Pele` adapter nor a `PackageDiagram.razor` component (even though `TimeWarp.Pele` already ships `PeleRenderer.RenderPackage`, as noted in `timewarp-pele` task `048`).
2. **Incomplete static Roslyn reader coverage:** State Machines (`machine-chain-locator.cs` / `machine-interpreter*.cs`) and Class Models (`TimeWarp.Ramani.Classes.Generators.Sources`) already have static Roslyn chain readers, while Use Cases, Interactions, Object Models, and Packages do not, and the State Machine static reader is currently internal to the generator.

## Goal (implementer restatement)

DevTools (task 014 there) needs to find and draw all six Ramani UML kinds from source alone, so
this task closes three gaps:

1. **Package diagrams draw.** A new packable `TimeWarp.Ramani.Packages.Pele` maps a
   `PackageModelDefinition` to Pele's `PackageDiagram` and renders it (`ToPackageDiagram`, `Render`),
   the same shape as the other `*.Pele` adapters. It is in the solution, the public package list and
   the readme/glossary.
2. **Blazor has all six.** `ObjectDiagram.razor` and `PackageDiagram.razor` join the four existing
   components with the same contract: no JS interop, AOT-compatible, a `PeleException` is shown as an alert.
   The demo app gets an Object page and a Package page.
3. **Static readers.** A public library reads the six chain kinds from a Roslyn `Compilation` or
   `SemanticModel` without running the target code. Each discovered model carries its file and line span,
   its key elements with spans, and diagnostics, and converts to a renderable Pele model.
   - State machines and class models reuse the generator readers that already exist.
   - Use cases, interactions and packages are new.
   - An argument that cannot be evaluated statically, such as `.BoundTo(Ledger())`, gives a structured
     warning and never throws.

Acceptance: Packages.Pele builds, packs and renders SVG. Blazor ships six components. The readers
return models with spans, diagnostics and Pele conversions for all six kinds, and a runtime helper
argument gives a diagnostic. Build and the affected Jaribu suites are green. The version moves to the
next beta and no release is cut.

## Requirements

### 1. Package Diagram Pele Adapter (`TimeWarp.Ramani.Packages.Pele`)

- Add packable project `source/timewarp-ramani-packages-pele/` (`TimeWarp.Ramani.Packages.Pele`) to `timewarp-ramani.slnx`, referencing `TimeWarp.Ramani.Packages` and `TimeWarp.Pele`.
- Implement `RamaniPackageDiagram.ToPackageDiagram(PackageModelDefinition, ...)` and `RamaniPackageDiagram.Render(PackageModelDefinition, RenderOptions?)` following the same shape, AOT compatibility, and zero-reflection conventions as `RamaniClassDiagram`, `RamaniUseCaseDiagram`, and `RamaniSequenceDiagram`.
- Ensure the new package is included in pack/release configuration alongside the other `TimeWarp.Ramani.*.Pele` packages.

### 2. Complete `TimeWarp.Ramani.Blazor` Coverage (All 6 UML Kinds)

- Add `ObjectDiagram.razor` to `source/timewarp-ramani-blazor/` wrapping `RamaniObjectDiagram.Render` (same pure-display, no-JS-interop, AOT-compatible contract as `ClassDiagram.razor`).
- Add `PackageDiagram.razor` to `source/timewarp-ramani-blazor/` wrapping `RamaniPackageDiagram.Render` (adding the `TimeWarp.Ramani.Packages.Pele` reference to `TimeWarp.Ramani.Blazor`).
- Add sample pages/entries for Object and Package diagrams in `samples/ramani-blazor-demo/` so all 6 kinds can be verified visually.

### 3. Static Roslyn Chain Readers for All UML Model Kinds

- Expose reusable static Roslyn syntax/semantic chain readers (following the pattern of `TimeWarp.Ramani.Classes.Generators.Sources`) so a Roslyn-only host (`MSBuildWorkspace` / `SyntaxTree` + `SemanticModel`, zero target execution) can discover, validate, and render Ramani models on file save without running `dotnet build`:
  - **State Machines** (`Machine.Named<,>(...)...Build()`): expose/reuse the existing `machine-chain-locator` + `machine-interpreter` reader and conversion to Pele `StateDb` / `StateMachineDefinition`.
  - **Class Models** (`ClassModel.Named(...)...Build()`): keep `TimeWarp.Ramani.Classes.Generators.Sources` intact and provide a clean conversion from the statically read model to Pele `ClassDb` (or `ClassModelDefinition`) so consumers do not have to reimplement it.
  - **Object Models** (`ObjectModel.Of(...)...Build()`): static single-expression chain reader + conversion to Pele `StateDb` via `RamaniObjectDiagram` semantics.
  - **Use Cases** (`UseCaseModel.Named(...)...Build()`): static single-expression chain reader + conversion to `UseCaseModelDefinition` / Pele `UseCaseModel`, running `DefinitionValidator` (`UC001`–`UC008`).
  - **Interactions / Sequences** (`Interaction.Named(...)...Build()`): static single-expression chain reader + conversion to `InteractionDefinition` / Pele `SequenceDb`, running `DefinitionValidator`. When a chain includes an arbitrary runtime helper call (such as `.BoundTo(Ledger())`) that cannot be resolved statically, return a clear diagnostic/warning rather than throwing or crashing discovery.
  - **Packages** (`PackageModel.Named(...)...Build()`): static single-expression chain reader + conversion to `PackageModelDefinition` / Pele `PackageDiagram`, running `PackageConformance` / definition validation (`PK001`–`PK012`).
- Record source spans (file path and line number) on discovered models and key elements so DevTools can display source snippets, diagnostics, and `file:line` references.

### 4. Tests and Versioning

- Add Jaribu tests covering:
  - `RamaniPackageDiagram` (`ToPackageDiagram` and `Render` SVG output, nesting, dependencies, stereotypes).
  - `ObjectDiagram.razor` and `PackageDiagram.razor` rendering and error handling (`PeleException` alert).
  - Static Roslyn reader round-trips for State, Class, Object, Use Case, Interaction, and Package models, including diagnostic reporting for unsupported runtime helper calls and invalid chains.
- Preserve AOT compatibility and zero reflection across all packages.
- Bump to the next beta version in `source/Directory.Build.props` so `timewarp-dev-tools` can pin the updated packages after release; do not cut a release in this task.

## Acceptance criteria

- [x] `TimeWarp.Ramani.Packages.Pele` builds, packs, and renders `PackageModelDefinition` to SVG via `PeleRenderer.RenderPackage`.
- [x] `TimeWarp.Ramani.Blazor` ships all 6 diagram components (`StateMachineDiagram`, `ClassDiagram`, `ObjectDiagram`, `UseCaseDiagram`, `SequenceDiagram`, `PackageDiagram`) with zero JS interop.
- [x] Reusable static Roslyn chain readers extract State, Class, Object, Use Case, Interaction, and Package models (with source file/line spans and diagnostics) from Roslyn `Compilation`/`SyntaxTree` without executing target code, and convert them to renderable Pele models.
- [x] Chains using non-static runtime helpers (e.g., `.BoundTo(Ledger())`) produce a structured diagnostic rather than throwing.
- [x] `./bin/dev build`, affected Jaribu test suites, and `samples/ramani-blazor-demo` are green.

## Checklist

- [x] Add `TimeWarp.Ramani.Packages.Pele` (`RamaniPackageDiagram`) and wire into solution/pack config
- [x] Add `ObjectDiagram.razor` and `PackageDiagram.razor` to `TimeWarp.Ramani.Blazor` and update `samples/ramani-blazor-demo`
- [x] Expose reusable static Roslyn chain readers + source spans + Pele conversion for State, Class, Object, Use Case, Interaction, and Package models
- [x] Add Jaribu tests for `Packages.Pele`, new Blazor components, and static Roslyn readers
- [x] Bump beta version in `source/Directory.Build.props`

## Session

- Created: 3619120 (2026-12-13)
- 2026-12-14 implement oracle (Claude): Packages.Pele (1218e05), Blazor ObjectDiagram/PackageDiagram + demo pages
  (4e7df8a), then TimeWarp.Ramani.Roslyn, its tests, the beta.31 bump and the docs.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9b3afd95-c360-4775-bcb0-b5f2f3a5ab05, max-turns 500, Done — 2026-12-13T23:54:28Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d79643e6-fc83-4801-b485-6ab076cdcd85, max-turns 500, Done — 2026-12-13T23:56:36Z
- Review oracle: general reviewer (Grok, session 01a271d6-4b53-79e2-869d-4cff5b6b02ff), effort 3, round 1, 2026-12-14
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a271d6-4b53-79e2-869d-4cff5b6b02ff, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-14T00:06:54Z

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-14 — companion to `timewarp-dev-tools` task `014` (one-way reactive UML Diagrams viewer plugin in DevTools).
- Fulfills the `TimeWarp.Ramani.Packages.Pele` follow-up noted in `timewarp-pele` task `048`.
- Check `readme.md` and `glossary.md` in this repository and update the package list if new packable packages are added.

## Results

Ramani now covers all six UML kinds in Pele, in Blazor, and in a static reader DevTools can use without building or running target code.
- **`TimeWarp.Ramani.Packages.Pele`** (new, packable, AOT-compatible) maps a `PackageModelDefinition` to Pele's `PackageDiagram`:
  - nesting, the `«isolated»` parent;
  - Dependency, Import (public), Access (private import) and Merge edges, with an optional observed-dependency overlay (Allowed / Observed / Violation from `PackageConformance`).
  - It renders through `PeleRenderer.RenderPackage`.
- **`TimeWarp.Ramani.Blazor`** gains `ObjectDiagram.razor` and `PackageDiagram.razor` (same contract as `ClassDiagram.razor`: no JS interop, a `PeleException` shown as an alert). The demo app adds `/objects` and `/packages`.
- **`TimeWarp.Ramani.Roslyn`** (new, packable) gives `RamaniModelReader.Read(Compilation | SemanticModel)`, which returns one reading per `Machine` / `ClassModel` / `ObjectModel` / `UseCaseModel` / `Interaction` / `PackageModel` chain. Each reading has:
  - its name and `file:line` span, and the key elements with their own spans;
  - diagnostics;
  - a Pele conversion (`ToStateDb` / `ToClassDb` / `ToUseCaseModel` / `ToSequenceDb` / `ToPackageDiagram`) and `Render()`.
- **How each kind is read:**
  - State machines and class models reuse the generators' own reader source, linked in, so their SM / CM diagnostics are the build's.
  - Use case, interaction and package chains are replayed call by call into the real run-time builders, with every argument evaluated at compile time and no reflection. Their UC / IA / PK rules report as diagnostics.
  - Object models are read from syntax (`Instance<T>` names generated records). For that, `TimeWarp.Ramani.Classes.Pele` gains a public parts overload of `RamaniObjectDiagram`.
- **What source alone cannot say** becomes RMR001–RMR009 with a span. `.BoundTo(Ledger())` with a block-bodied helper is RMR001 (call skipped, warning), and the reader never throws.
- `MachineChainLocator.Extract` gains a `requirePlacement` overload: the generator passes `true` (unchanged behaviour), and the reader passes `false`.
- The version moves to `1.0.0-beta.31`; no release is cut.
- Both new packages are in `PublicPackagePublish.NuGetOrgPackageIds`, with `Microsoft.CodeAnalysis.CSharp` added as an allowed external dependency. The packages list is updated in the readme, the glossary and the releasing guide.

Evidence (UI), captured from `./bin/dev run` with playwright-cli:
- [evidence/objects.png](evidence/objects.png) (`/objects`), [evidence/packages.png](evidence/packages.png) (`/packages`);
- [evidence/demo-shell.png](evidence/demo-shell.png) (`/`, `DemoShell.razor` nav with all six kinds);
- [evidence/imports.png](evidence/imports.png) (`/objects`, `_Imports.razor`);
- [evidence/object-diagram.png](evidence/object-diagram.png) (`/objects`, `ObjectDiagram.razor`);
- [evidence/package-diagram.png](evidence/package-diagram.png) (`/packages`, `PackageDiagram.razor`);
- see [evidence/readme.md](evidence/readme.md).

Known warnings: `TimeWarp.Ramani.Roslyn` reports 17 RS2000 warnings ("rule CMxxx is not part of any analyzer release"). The linked SM descriptors are release-tracked through the generator's `AnalyzerReleases.*.md`, which turns tracking on for the whole project. The linked CM descriptors have no release file; their generator carries an in-source `#pragma warning disable RS2008` instead. Silencing RS2000 would mean adding a suppression or a duplicate CM release file, so the warnings are left visible. The linked generator files also bring their existing TW0007 / TWA0053 warnings.

Gates (final tree):
- `./bin/dev build`: exit 0, 0 errors.
- `./bin/dev pack`: exit 0. `TimeWarp.Ramani.Packages.Pele.1.0.0-beta.31.nupkg` and `TimeWarp.Ramani.Roslyn.1.0.0-beta.31.nupkg` pass the nupkg checks.
- The test files are not standalone runfiles (JARIBU_MULTI projects, no `#if !JARIBU_MULTI` guard), and `./bin/dev test` has no `files` parameter. Each affected project's built test executable was run instead, and CI runs the full suite:
  - `tests/timewarp-ramani-roslyn-tests` (`reader/replayed-models.cs`, `reader/generator-models.cs`, `reader/object-models.cs`, `reader/unreadable-arguments.cs`): 20 total, 0 failed.
  - `tests/timewarp-ramani-packages-tests` (`pele/package-diagram.cs`): 47 total, 0 failed.
  - `tests/timewarp-ramani-pele-tests` (`component/object-diagram.cs`, `component/package-diagram.cs`, `component/class-diagram.cs`): 42 total, 0 failed.
  - `tests/timewarp-ramani-classes-tests` (covers the `RamaniObjectDiagram` / `ObjectDiagramWriter` refactor: `pele/ledger-object-diagram.cs`): 219 total, 0 failed.
  - `tests/timewarp-ramani-tests` (covers the `MachineChainLocator` change: `generator/*`): 575 total, 0 failed.
- `./bin/dev deps check`: not run. The dev CLI has no `deps` command.

### How to validate

Smoke:
1. `./bin/dev build`, then `./bin/dev pack`. Check that `artifacts/packages` has `TimeWarp.Ramani.Packages.Pele.1.0.0-beta.31.nupkg` and `TimeWarp.Ramani.Roslyn.1.0.0-beta.31.nupkg`.
2. Run `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests`.
3. Run the demo (`samples/ramani-blazor-demo`) and open `/objects` and `/packages`.

Expect:
- Build and pack exit 0.
- The Roslyn tests report 20/20. Among them:
  - the use case, interaction and package examples read from source render the same SVG as the run-time definitions;
  - `.BoundTo(Ledger())` with a block-bodied `Ledger()` gives one RMR001 warning on that line and still renders;
  - a broken use case / package / class chain reports UC001 / PK001 / CM and does not render.
- `/objects` draws the ledger object diagrams and `/packages` draws the layered application and plugin host package diagrams (as in the evidence screenshots).

### Review

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (all open 0). Disposition: clean. No misread between the implementer restatement and the original task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

