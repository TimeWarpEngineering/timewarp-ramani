# Proposed architecture

- Session: claude-opus-5-6 / c12438ed-9591-48c1-bb3e-418692557933 (2026-12-26)
- Compare with: the observed diagram in `architecture.md`, snapshot `b4d8a17c8`
- This is a proposal. T numbers refer to `recommendations.md`.

## Result

The structure stays almost the same. The review found no forbidden reference, no cycle and no leak that breaks a consumer. The findings justify one removed project, two new source links and two new test-access entries. Most of the work is inside the projects.

## Proposed diagram

Names and arrows mean the same as in `architecture.md`. The one new shape, `Shared`, is a linked source file and not a project. The diagram assumes the recommended answer to question 1, which removes the `Taratibu` adapter.

```mermaid
flowchart TD
  subgraph Models
    Core
    Classes
    Interactions
    UseCases
    Packages
    Shared([shared identifier check])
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
  end
  subgraph External
    XBuilder[TimeWarp.Builder]
    XPele[TimeWarp.Pele]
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
  Interactions -. "source, new" .-> Shared
  UseCases -. "source, new" .-> Shared
  Packages -. "source, new" .-> Shared
  Gen --> XCodeAnalysis
  Gen -. "source, new" .-> ClassSrc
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
```

## Changes to the edges

| Change | Task | Finding | Waits for |
|--------|------|---------|-----------|
| Remove the `TimeWarp.Ramani.Taratibu` project, with its references to Core and `TimeWarp.Taratibu` | T31 | RR-hosts-06 | question 1 |
| Generators compiles three model files of Classes.Generators.Sources instead of its own copies | T17 | RR-machine-read-07 | - |
| Interactions, UseCases and Packages compile one shared file with the identifier check | T13 | RR-uml-dsls-14 | - |
| Core gives its test project access to internals | T18 | RR-machine-emit-09 | - |
| Classes gives its test project access to internals | T11 | RR-class-dsl-11 | - |

- **The Generators link adds no loop.** The three files do not use the Classes project.
- **Roslyn already compiles both model folders.** It must include the three shared files only once.

## Rules that move to their owner

| Rule | Today | Proposed | Tasks |
|------|-------|----------|-------|
| font default, text escaping, safe ids | copies in the adapters and in Roslyn | TimeWarp.Pele; the machine generator keeps its own text and id rules | T22, T23 |
| shared release steps | copies in several repositories | `TimeWarp.Nuru.DevCli` | T26, T27 |
| the compilation of a model's project | one file with empty stand-ins, built in DevTools | supplied by `TimeWarp.DevTools.Diagrams` | T4, T5 |
| which transitions fired | worked out again by `TraceCoverage` | reported by the machine, if question 6 is answered yes | T33 |
| how a sequence is drawn | a Mermaid writer and a Pele writer | the Pele writer only | T20 |

Where two copies must stay, a test compares them: the class model rules (T9), the machine rules (T17), and the state diagram writers and replay tables (T7).

## Proposed checks

Rules C1 to C4 in `architecture.md` hold today, but nothing enforces them. They are listed here and are not a task, because no finding breaks them.

- **C1 to C4:** one test can pass this repository's project and package references to `PackageConformance.Check`.
- **C1, if T31 is done:** no package needs `TimeWarp.Taratibu` any more. Removing it from the allowed list in `public-package-publish.cs` makes `dev pack` enforce C1.
- **UseCases and Packages stay independent of Classes:** this also holds today. If it is intended, write it in a Design region and add it to the same test.

## If the answers differ

- **Question 1, the adapter stays:** keep its node and its two edges from the observed diagram.
- **Questions 2, 3 and 4:** the recommended answers keep all the packages. If one is deleted instead, its node, its Pele adapter and the edges to them go too.
- **Questions 5 and 6:** they change behavior inside Core and Generators, and no edge.

Status: complete
