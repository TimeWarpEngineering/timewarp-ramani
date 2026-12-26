# Architecture: observed and intended

Snapshot: `b4d8a17c8`. Observed edges come only from manifests, cited by file and line. The proposed
diagram is not here; recommendations writes it to `proposed-architecture.md`.

## Observed

Node names drop the `TimeWarp.Ramani` prefix: `Core` is `TimeWarp.Ramani`, `Classes` is
`TimeWarp.Ramani.Classes`. A solid arrow is a project or package reference. A dotted arrow labeled
`build` is a build-order reference whose DLL is packed as an analyzer. A dotted arrow labeled `source`
compiles the other project's files.

```mermaid
flowchart TD
  subgraph Models
    Core
    Classes
    Interactions
    UseCases
    Packages
  end
  subgraph Generators
    Gen[Generators]
    ClassGen[Classes.Generators]
    ClassSrc[Classes.Generators.Sources]
  end
  subgraph Drawing
    CorePele[Pele]
    ClassesPele[Classes.Pele]
    InteractionsPele[Interactions.Pele]
    UseCasesPele[UseCases.Pele]
    PackagesPele[Packages.Pele]
    Blazor
  end
  subgraph Adapters
    Roslyn
    DevTools
    TaratibuAdapter[Taratibu]
  end
  subgraph External
    XBuilder[TimeWarp.Builder]
    XPele[TimeWarp.Pele]
    XTaratibu[TimeWarp.Taratibu]
    XDiagrams[TimeWarp.DevTools.Diagrams]
    XCodeAnalysis[Microsoft.CodeAnalysis.CSharp]
    XComponents[Microsoft.AspNetCore.Components.Web]
  end

  Core --> XBuilder
  Core -. build .-> Gen
  Classes --> XBuilder
  Classes -. build .-> ClassGen
  Interactions --> XBuilder
  Interactions --> Classes
  UseCases --> XBuilder
  Packages --> XBuilder
  Gen --> XCodeAnalysis
  ClassGen --> XCodeAnalysis
  ClassGen -. source .-> ClassSrc
  ClassSrc -. source .-> Classes
  CorePele --> Core
  CorePele --> XPele
  ClassesPele --> Classes
  ClassesPele --> XPele
  InteractionsPele --> Interactions
  InteractionsPele --> XPele
  UseCasesPele --> UseCases
  UseCasesPele --> XPele
  PackagesPele --> Packages
  PackagesPele --> XPele
  Blazor --> CorePele
  Blazor --> ClassesPele
  Blazor --> InteractionsPele
  Blazor --> UseCasesPele
  Blazor --> PackagesPele
  Blazor --> XComponents
  Roslyn --> ClassesPele
  Roslyn --> InteractionsPele
  Roslyn --> UseCasesPele
  Roslyn --> PackagesPele
  Roslyn --> XPele
  Roslyn --> XCodeAnalysis
  Roslyn -. source .-> Gen
  Roslyn -. source .-> ClassSrc
  DevTools --> Core
  DevTools --> Roslyn
  DevTools --> XDiagrams
  TaratibuAdapter --> Core
  TaratibuAdapter --> XTaratibu
```

### References between source projects

Paths are under `source/`.

| From | To | Where |
|------|----|-------|
| Core | Generators (build order, DLL packed) | `timewarp-ramani/timewarp-ramani.csproj:28`, packed at `:35` |
| Classes | Classes.Generators (build order, DLL packed) | `timewarp-ramani-classes/timewarp-ramani-classes.csproj:23`, packed at `:30` |
| Interactions | Classes | `timewarp-ramani-interactions/timewarp-ramani-interactions.csproj:20` |
| Pele | Core | `timewarp-ramani-pele/timewarp-ramani-pele.csproj:24` |
| Classes.Pele | Classes | `timewarp-ramani-classes-pele/timewarp-ramani-classes-pele.csproj:19` |
| Interactions.Pele | Interactions | `timewarp-ramani-interactions-pele/timewarp-ramani-interactions-pele.csproj:19` |
| UseCases.Pele | UseCases | `timewarp-ramani-usecases-pele/timewarp-ramani-usecases-pele.csproj:19` |
| Packages.Pele | Packages | `timewarp-ramani-packages-pele/timewarp-ramani-packages-pele.csproj:19` |
| Blazor | the five Pele projects | `timewarp-ramani-blazor/timewarp-ramani-blazor.csproj:31-35` |
| Roslyn | Classes.Pele, UseCases.Pele, Interactions.Pele, Packages.Pele | `timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj:31-34` |
| DevTools | Core, Roslyn | `timewarp-ramani-devtools/timewarp-ramani-devtools.csproj:30-31` |
| Taratibu | Core | `timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj:26` |

### Package references

Sibling packages, plus other packages whose types appear in a public signature.

| From | To | Where |
|------|----|-------|
| Core | TimeWarp.Builder | `timewarp-ramani/timewarp-ramani.csproj:22` |
| Classes, Interactions, UseCases, Packages | TimeWarp.Builder | line 19 of each `.csproj` |
| Classes.Pele, Interactions.Pele, UseCases.Pele, Packages.Pele | TimeWarp.Pele | line 20 of each `.csproj` |
| Pele | TimeWarp.Pele | `timewarp-ramani-pele/timewarp-ramani-pele.csproj:25` |
| Roslyn | TimeWarp.Pele | `timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj:27` |
| Roslyn | Microsoft.CodeAnalysis.CSharp (`Compilation`, `SemanticModel`) | `timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj:26` |
| Generators, Classes.Generators | Microsoft.CodeAnalysis.CSharp, private assets | `timewarp-ramani-generators/timewarp-ramani-generators.csproj:30`, `timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj:44` |
| Blazor | Microsoft.AspNetCore.Components.Web | `timewarp-ramani-blazor/timewarp-ramani-blazor.csproj:27` |
| DevTools | TimeWarp.DevTools.Diagrams | `timewarp-ramani-devtools/timewarp-ramani-devtools.csproj:26` |
| Taratibu | TimeWarp.Taratibu | `timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj:27` |

### Source links

These edges do not show up as references, but one project compiles the other's files.

| From | To | Files | Where |
|------|----|-------|-------|
| Classes.Generators.Sources | Classes | `csharp-names.cs`, `model-types.cs` | `timewarp-ramani-classes-generators-sources/shared-reader.props:12-17` |
| Classes.Generators | Classes.Generators.Sources | the whole reader | `timewarp-ramani-classes-generators/timewarp-ramani-classes-generators.csproj:35-41` |
| Roslyn | Classes.Generators.Sources | the whole reader | `timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj:38-44` |
| Roslyn | Generators | locators, interpreter, models, validation, diagnostics, `mermaid-emitter*.cs` | `timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj:48-52` |

Emitted machine code also names `TimeWarp.Ramani` types as text (`global::TimeWarp.Ramani.IRestorableMachine<...>`).
No manifest records that Generators-to-Core coupling.

### InternalsVisibleTo

Only to test assemblies of this repository:

| Project | Test assembly | Where |
|---------|---------------|-------|
| Classes.Generators | `timewarp-ramani-classes-tests` | `timewarp-ramani-classes-generators.csproj:28` |
| DevTools | `timewarp-ramani-devtools-tests` | `timewarp-ramani-devtools.csproj:22` |
| Interactions | `timewarp-ramani-interactions-tests` | `timewarp-ramani-interactions.csproj:24` |
| Packages | `timewarp-ramani-packages-tests` | `timewarp-ramani-packages.csproj:23` |
| Packages.Pele | `timewarp-ramani-packages-tests` | `timewarp-ramani-packages-pele.csproj:28` |
| Pele | `timewarp-ramani-pele-tests` | `timewarp-ramani-pele.csproj:29` |
| Roslyn | `timewarp-ramani-roslyn-tests` | `timewarp-ramani-roslyn.csproj:22` |
| UseCases | `timewarp-ramani-usecases-tests` | `timewarp-ramani-usecases.csproj:23` |
| UseCases.Pele | `timewarp-ramani-usecases-tests` | `timewarp-ramani-usecases-pele.csproj:28` |

### Tests, samples, tools

- Each test project references the projects it is named for. Classes tests also reference Classes.Pele, and
  the interactions, use case and packages tests reference their Pele project. `timewarp-ramani-pele-tests`
  references every model, Pele and Blazor project (`tests/timewarp-ramani-pele-tests/timewarp-ramani-pele-tests.csproj:16-32`).
- Samples reference source projects (`samples/ramani-aot-host/ramani-aot-host.csproj:25-29`,
  `samples/ramani-blazor-demo/ramani-blazor-demo.csproj:29-39`) and compile example models from `tests/` by
  link (`ramani-aot-host.csproj:37`, `ramani-blazor-demo.csproj:46-70`). No source project references a
  test, sample, or tool.
- `tools/dev-cli` references no source project. It uses `TimeWarp.Nuru`, `TimeWarp.Nuru.DevCli`,
  `TimeWarp.Amuru`, `TimeWarp.Amuru.Tools` and `TimeWarp.Terminal` (`tools/dev-cli/Directory.Build.props`).
  No tracked runfile has a `#:project` or `#:package` line.

## Intended constraints

| # | Rule | Intent source | Observed | Machine check |
|---|------|---------------|----------|---------------|
| C1 | Core must not reference `TimeWarp.Taratibu` | `source/timewarp-ramani-taratibu/machine-journal.cs`, Design, "Placement (decided)"; `source/timewarp-ramani/timewarp-ramani.csproj:26` | holds | proposed. The pack check allows `TimeWarp.Taratibu` for every package, so it would not catch this |
| C2 | Core must not reference DevTools; only the DevTools adapter does | `source/timewarp-ramani-devtools/timewarp-ramani-devtools.csproj:6` | holds | proposed, same reason as C1 |
| C3 | Roslyn does not depend on Core | `source/timewarp-ramani-devtools/timewarp-ramani-devtools.csproj:7` | holds, directly and transitively | proposed |
| C4 | Pele has no Blazor dependency | `source/timewarp-ramani-pele/timewarp-ramani-pele.csproj:4` | holds | proposed |
| C5 | A public package depends only on the listed public packages | `tools/dev-cli/endpoints/public-package-publish.cs`, `AssertPublicNupkg` | holds in the manifests | existing: `dev pack`, run in CI |
| C6 | Classes.Generators.Sources has no package dependency | same file, `isSourceOnly` branch | holds (`SuppressDependenciesWhenPacking`) | existing: `dev pack` |
| C7 | Every packable project is in the release list, and the reverse | same file, `PublicPackages` | holds, 15 of 15 | existing: `dev pack` |
| C8 | One class-model reader: the generator and the `Sources` package compile the same files | `source/timewarp-ramani-classes-generators-sources/shared-reader.props:2-6` | holds | existing by construction: one item list |
| C9 | The machine generator does not share a package with Nuru; copied patterns are accepted | `source/timewarp-ramani-generators/ramani-generator.cs`, Design, "Decision (c)", which says to revisit if a third TimeWarp generator needs the same scaffolding | holds | none needed |

C5 is one allow list for all packages. It does not say which package may use which dependency.

### Evidence gaps

- **Direction between the model DSLs.** `Interactions` references `Classes` for
  `InteractionBuilder.BoundTo(ClassModelDefinition)`. No Design region or check says whether that edge is
  the only one allowed, or whether `UseCases` and `Packages` must stay independent. Checked: the project
  files, and a text search for dependency rules across `source/`, `tests/`, `samples/`, `tools/` and
  `documentation/`. The rule would live in a Design region and a check.
- **The repository does not check its own directions.** The `PackageConformance.Check` callers found in
  `tests/` check sample models, not this repository's project edges. `ganda repo audit --list-checks`
  (2026-12-23) lists no dependency-direction check. C1 to C4 could live in one test that feeds observed
  project edges to `PackageConformance.Check`.
- **Core and generator versions.** No source states what happens when emitted code and `TimeWarp.Ramani`
  come from different versions. They ship in one package, so this matters only for source-linked use.

## Contrast

- **Forbidden edges:** none observed against C1 to C9.
- **Cycles:** none among project and package references. With source links added there is a loop:
  Classes to Classes.Generators (build order) to Classes.Generators.Sources (source) to Classes (two
  source files). It is not a reference cycle, because the last step compiles files and needs no built
  assembly. `shared-reader.props:5-6` states the sharing on purpose.
- **Transitive leaks:** none that breaks a consumer. Blazor exposes the model definitions and Pele's
  `RenderResult` and `RenderOptions` without a direct reference, and Roslyn exposes model definitions the
  same way. Each type arrives through a reference that flows to consumers: no project marks those
  references with `PrivateAssets`. This was read from manifests, not from a packed nuspec.
- **Documentation:** the package tables in `readme.md` and `documentation/developer/guides/releasing.md`
  match the 15 packable projects, and the dependency list in `releasing.md` matches C5. No architecture
  drift found there. The other documents were not compared; `hosts` covers them. The version-bump drift in
  `releasing.md` is already task 050.

Status: complete
