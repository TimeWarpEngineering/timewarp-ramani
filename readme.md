# timewarp-ramani
Ramani (Swahili: map) - fluent C# UML modeling DSLs: class models, behavioral state machines, interactions, use cases, and packages

- [Refusals and exhaustiveness](documentation/refusals-and-exhaustiveness.md): Ignored vs Refused step outcomes, `.Refuse<T>()`, `.RefuseOthers()` (per state or machine-wide), and the `.Exhaustive()` (state, signal) proof.
- [Trace coverage](documentation/trace-coverage.md): `TraceCoverage` reports which declared transitions and refusals the trace tests ran, and which observed steps no declaration explains.
- [Class model profiles](documentation/class-model-profiles.md): UML 2.5.1 profiles on class models: `[Profile]` classes, stereotype records with constant tags, `ApplyProfile<T>()`, `.Apply(new X(...))`, constraints, the diagram notation, and CM013 to CM017.
- [Class model properties](documentation/class-model-properties.md): attribute and association-end configure lambdas, derived attributes (`Derived()`, drawn `/Name`) and non-navigable ends (`NonNavigable()`), so a composition part has no back-reference to its whole.
- [Class model reader source package](source/timewarp-ramani-classes-generators-sources/readme.md): `TimeWarp.Ramani.Classes.Generators.Sources` for a consumer source generator (the locator, interpreter, equatable model and applied stereotypes Ramani's own generator compiles), `.Records(RecordEmission.Off)`, which hands a model's code to that generator, and untyped operations (`Operation(name, configure)`, CM018) on such a model.
- [Static Roslyn readers](source/timewarp-ramani-roslyn/readme.md): `TimeWarp.Ramani.Roslyn` reads every Ramani model chain in a `Compilation` without running it, with diagnostics (RMR001 to RMR009), source spans and Pele diagrams.
- [DevTools Diagrams provider](source/timewarp-ramani-devtools/readme.md): `TimeWarp.Ramani.DevTools` draws a repository's Ramani models in the TimeWarp DevTools Diagrams page: `devtools.AddDiagrams().AddRamaniDiagrams()`.

## Packages

Every package publishes to nuget.org. Restore needs no credential.

| Package | What it is |
| --- | --- |
| `TimeWarp.Ramani` | State machine DSL, with its source generator |
| `TimeWarp.Ramani.Classes` | Class model DSL, with its source generator |
| `TimeWarp.Ramani.Classes.Generators.Sources` | Source-only package: the class model reader for a consumer source generator |
| `TimeWarp.Ramani.UseCases` | Use case model DSL |
| `TimeWarp.Ramani.Interactions` | Interaction (sequence) model DSL |
| `TimeWarp.Ramani.Packages` | Package model DSL |
| `TimeWarp.Ramani.Pele` | State machine diagrams (SVG) with `TimeWarp.Pele` |
| `TimeWarp.Ramani.Classes.Pele` | Class diagrams (SVG) with `TimeWarp.Pele` |
| `TimeWarp.Ramani.UseCases.Pele` | Use case diagrams (SVG) with `TimeWarp.Pele` |
| `TimeWarp.Ramani.Interactions.Pele` | Sequence diagrams (SVG) with `TimeWarp.Pele` |
| `TimeWarp.Ramani.Packages.Pele` | Package diagrams (SVG) with `TimeWarp.Pele`, with an observed-dependency overlay |
| `TimeWarp.Ramani.Blazor` | Blazor components that draw those diagrams |
| `TimeWarp.Ramani.Taratibu` | Journals state machine steps through a `TimeWarp.Taratibu` `IJournal` |
| `TimeWarp.Ramani.Roslyn` | Static Roslyn readers: every Ramani model chain in a `Compilation`, read without running it, with diagnostics, source spans and Pele diagrams |
| `TimeWarp.Ramani.DevTools` | Diagrams provider for TimeWarp DevTools: draws every Ramani model kind in the DevTools Diagrams page (dev-only) |

```bash
dotnet add package TimeWarp.Ramani
dotnet add package TimeWarp.Ramani.Classes
dotnet add package TimeWarp.Ramani.Blazor
```

## Demo

`dev run` starts the standalone Blazor WebAssembly demo in `samples/ramani-blazor-demo`. It serves HTTPS on every interface with the ASP.NET development certificate and prints `https://localhost:5297` plus `https://<address>:5297` for each non-loopback IPv4 address. Open one of those URLs to list the example machines and draw the one you select. The development certificate is untrusted on other machines, and the browser warning is expected. HTTP on a non-loopback address does not start Blazor WebAssembly: the runtime needs `crypto.subtle`, which browsers expose only for a secure context (HTTPS, or localhost). The Class link lists the class models, including the task, claim, worktree, and pull request behind `TaskPhaseMachine`. The Object link draws the ledger object models, a journal entry with its lines, accounts and FX rates. The Packages link draws the layered application package model and a second model with an import and a merge. The Use cases link draws the ledger use case model. The Sequences link draws the journal-entry posting interaction and an operator-coverage interaction. `dotnet publish samples/ramani-blazor-demo -c Release` writes the static site to `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. There is no SignalR circuit.
