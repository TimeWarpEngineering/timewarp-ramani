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

- [ ] `TimeWarp.Ramani.Packages.Pele` builds, packs, and renders `PackageModelDefinition` to SVG via `PeleRenderer.RenderPackage`.
- [ ] `TimeWarp.Ramani.Blazor` ships all 6 diagram components (`StateMachineDiagram`, `ClassDiagram`, `ObjectDiagram`, `UseCaseDiagram`, `SequenceDiagram`, `PackageDiagram`) with zero JS interop.
- [ ] Reusable static Roslyn chain readers extract State, Class, Object, Use Case, Interaction, and Package models (with source file/line spans and diagnostics) from Roslyn `Compilation`/`SyntaxTree` without executing target code, and convert them to renderable Pele models.
- [ ] Chains using non-static runtime helpers (e.g., `.BoundTo(Ledger())`) produce a structured diagnostic rather than throwing.
- [ ] `./bin/dev build`, affected Jaribu test suites, and `samples/ramani-blazor-demo` are green.

## Checklist

- [ ] Add `TimeWarp.Ramani.Packages.Pele` (`RamaniPackageDiagram`) and wire into solution/pack config
- [ ] Add `ObjectDiagram.razor` and `PackageDiagram.razor` to `TimeWarp.Ramani.Blazor` and update `samples/ramani-blazor-demo`
- [ ] Expose reusable static Roslyn chain readers + source spans + Pele conversion for State, Class, Object, Use Case, Interaction, and Package models
- [ ] Add Jaribu tests for `Packages.Pele`, new Blazor components, and static Roslyn readers
- [ ] Bump beta version in `source/Directory.Build.props`

## Session

- Created: 3619120 (2026-12-13)

## Notes

- Origin: Steven 2026-12-14 — companion to `timewarp-dev-tools` task `014` (one-way reactive UML Diagrams viewer plugin in DevTools).
- Fulfills the `TimeWarp.Ramani.Packages.Pele` follow-up noted in `timewarp-pele` task `048`.
- Check `readme.md` and `glossary.md` in this repository and update the package list if new packable packages are added.
