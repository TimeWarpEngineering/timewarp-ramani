# Inventory

Snapshot: `b4d8a17c8` (`scope.md`). The source checkout was clean (`git status --porcelain` empty), and
its `HEAD` differs from the reviewed revision only by this review's own `task.md`. Paths are relative
to the source checkout. Nothing was built or run.

## Projects

17 source projects, 9 test projects, 2 samples (all in `timewarp-ramani.slnx`), and one runfile CLI
(`tools/dev-cli/dev.cs`). Everything targets `net11.0`. 15 source projects are packable. They share one
`<Version>`, `1.0.0-beta.36` (`source/Directory.Build.props`).

| Project (`source/`) | Package | Owns | Code files | Lines |
|---------|---------|------|-----------|-------|
| `timewarp-ramani` | `TimeWarp.Ramani` | state machine DSL, UML state model, run-time types the emitted machine uses, trace coverage; packs the generator DLL | 63 | 6316 |
| `timewarp-ramani-generators` | not packed alone | reads `Machine.Named(...)...Build()` chains, validates (SM rules), emits the machine half and its Mermaid text | 65 | 13622 |
| `timewarp-ramani-classes` | `TimeWarp.Ramani.Classes` | class and object model DSL, profiles, contracts at run time; packs its generator DLL | 64 | 4941 |
| `timewarp-ramani-classes-generators` | not packed alone | pipeline and emitters for records and enumerations | 3 | 679 |
| `timewarp-ramani-classes-generators-sources` | `TimeWarp.Ramani.Classes.Generators.Sources` | the class-model reader and validators (CM rules) as source files | 20 | 3362 |
| `timewarp-ramani-interactions` | `TimeWarp.Ramani.Interactions` | interaction DSL, Mermaid sequence text, traces | 30 | 2945 |
| `timewarp-ramani-usecases` | `TimeWarp.Ramani.UseCases` | use case DSL, Mermaid text, traces | 19 | 1410 |
| `timewarp-ramani-packages` | `TimeWarp.Ramani.Packages` | package DSL, `PackageConformance.Check` (PK010 to PK012) | 18 | 1202 |
| `timewarp-ramani-pele` | `TimeWarp.Ramani.Pele` | state diagrams from a built definition | 6 | 877 |
| `timewarp-ramani-classes-pele` | `TimeWarp.Ramani.Classes.Pele` | class and object diagrams | 10 | 824 |
| `timewarp-ramani-interactions-pele` | `TimeWarp.Ramani.Interactions.Pele` | sequence diagrams | 5 | 614 |
| `timewarp-ramani-usecases-pele` | `TimeWarp.Ramani.UseCases.Pele` | use case diagrams | 4 | 292 |
| `timewarp-ramani-packages-pele` | `TimeWarp.Ramani.Packages.Pele` | package diagrams with observed edges | 4 | 280 |
| `timewarp-ramani-blazor` | `TimeWarp.Ramani.Blazor` | six diagram components | 7 | 555 |
| `timewarp-ramani-roslyn` | `TimeWarp.Ramani.Roslyn` | static readers for all six model kinds over a `Compilation` | 28 | 2852 |
| `timewarp-ramani-devtools` | `TimeWarp.Ramani.DevTools` | provider for the DevTools Diagrams page | 11 | 602 |
| `timewarp-ramani-taratibu` | `TimeWarp.Ramani.Taratibu` | journals machine steps to an `IJournal`, restores from it | 7 | 517 |

`timewarp-ramani-roslyn` compiles more than its own 28 files: it also links the class-model reader and
the state machine reader (`architecture.md`, **Source links**).

## Public API surface

- 224 public type declaration lines in `source/`, partial declarations counted once per file.
- Entry points: `Machine.Named`, `ClassModel.Named`, `ObjectModel.Of`, `Interaction.Named`,
  `UseCaseModel.Named`, `PackageModel.Named`; `Ramani*Diagram.Render` in the Pele projects;
  `RamaniModelReader.Read`; `AddRamaniDiagrams`; `MachineJournal`; six Blazor components.
- Emitted API: the partial half of each machine class (`Start`, `Restore`, `Send` or `SendAsync`, `State`,
  hooks and events), and the records and enumerations of a class model.
- The `Sources` package ships its files as internal types of the consumer's generator.
- CLI: `dev` with TimeWarp.Nuru routes. Repo-local endpoints: `build`, `pack`, `run`, `test`,
  `verify-samples`, `workflow`. The rest come from `TimeWarp.Nuru.DevCli`.
- No HTTP endpoints. No project templates.

## Generators, analyzers, emitted code

- `RamaniGenerator` (`source/timewarp-ramani-generators/ramani-generator.cs:39`) and
  `ClassModelGenerator` (`source/timewarp-ramani-classes-generators/class-model-generator.cs:31`).
  Both report diagnostics. There is no separate `DiagnosticAnalyzer`.
- Emitted C# to read, not only the emitters: machines in
  `tests/timewarp-ramani-tests/generator/snapshots/*.verified.txt` (8 files, 8148 lines) and Mermaid in
  the `.mmd` files beside them. No committed snapshot of emitted class-model C# was found; read
  `tests/timewarp-ramani-classes-tests/generator/class-model-generator.emit.cs` for it.
  `ledger-model.classes.verified.txt` and `roster-model.classes.verified.txt` are diagram text.

## Tests

Counted by `public static` test-shaped methods, helpers included, so the numbers are approximate.

| Test project (`tests/`) | Boundary | Methods |
|--------------|----------|---------|
| `timewarp-ramani-tests` | `machine-emit`, `machine-read`, `machine-dsl` | 619 |
| `timewarp-ramani-classes-tests` | `class-generator`, `class-dsl`, `diagrams` | 242 |
| `timewarp-ramani-interactions-tests` | `uml-dsls`, `diagrams` | 36 |
| `timewarp-ramani-usecases-tests` | `uml-dsls`, `diagrams` | 46 |
| `timewarp-ramani-packages-tests` | `uml-dsls`, `diagrams` | 47 |
| `timewarp-ramani-pele-tests` | `diagrams` | 45 |
| `timewarp-ramani-roslyn-tests` | `static-readers` | 20 |
| `timewarp-ramani-devtools-tests` | `static-readers` | 17 |
| `timewarp-ramani-taratibu-tests` | `hosts` | 32 |
| `mermaid-parse` (Node) | Mermaid text of all DSLs | parse check, required in CI by `RAMANI_REQUIRE_MERMAID` |

No test under `tests/` names `PublicPackagePublish` or `DemoReachableUrls`. The pack rules run in CI
through `dev pack`.

## Intent sources available

- Purpose regions: every `.cs` file under `source/` and `tools/`. The Blazor components hold Purpose and
  Design in a Razor comment.
- Design regions: most files; the gaps are mainly global usings and small records.
- Comments in 9 of the 17 source `.csproj` files, some of which state placement decisions
  (`architecture.md`, **Intended constraints**).
- Open tasks that cover known gaps: 050 (`releasing.md` version-bump step is out of date) and 051
  (DevTools cannot draw a class model whose profile is in another file). Do not raise these as new.

## Leads

Seen while listing files. Not findings, and not verified beyond the citation. A boundary reviewer
confirms or drops each one and assigns the ID.

| Lead | Where | Boundary |
|------|-------|----------|
| A tracked CI-fix prompt with a pasted failing log sits at the repository root | `oracle-ci-fix-1-20261207t003000691z.prompt.md`, added by `ab9feda` | `hosts` |
| `verify-samples` is a stub that always prints success | `tools/dev-cli/endpoints/verify-samples-command.cs` | `hosts` |
| `ConformanceDiagnostic` and `ConformanceSeverity` are declared four times | `source/timewarp-ramani-{classes,interactions,packages,usecases}/` | `uml-dsls`, `class-dsl` |
| `DiagnosticInfo`, `EquatableArray`, `LocationInfo` exist in both generators, and `timewarp-ramani-roslyn` compiles both sets | `source/timewarp-ramani-generators/models/`, `source/timewarp-ramani-classes-generators-sources/models/` | `machine-read`, `class-generator` |
| Two writers map a machine to Pele statements: one from the definition, one from the generator model | `source/timewarp-ramani-pele/statement-writer.cs`, `source/timewarp-ramani-roslyn/machines/machine-pele-writer.cs` | `diagrams`, `static-readers` |
| Six Blazor components of 90 to 93 lines with the same shape | `source/timewarp-ramani-blazor/*.razor` | `diagrams` |

Status: complete
