# timewarp-ramani
Ramani (Swahili: map) - fluent C# UML modeling DSLs: class models, behavioral state machines, interactions, use cases, and packages

- [Refusals and exhaustiveness](documentation/refusals-and-exhaustiveness.md): Ignored vs Refused step outcomes, `.Refuse<T>()`, `.RefuseOthers()` (per state or machine-wide), and the `.Exhaustive()` (state, signal) proof.
- [Trace coverage](documentation/trace-coverage.md): `TraceCoverage` reports which declared transitions and refusals the trace tests ran, and which observed steps no declaration explains.
- [Class model profiles](documentation/class-model-profiles.md): UML 2.5.1 profiles on class models: `[Profile]` classes, stereotype records with constant tags, `ApplyProfile<T>()`, `.Apply(new X(...))`, constraints, the diagram notation, and CM013 to CM017.
- [Class model properties](documentation/class-model-properties.md): attribute and association-end configure lambdas, derived attributes (`Derived()`, drawn `/Name`) and non-navigable ends (`NonNavigable()`), so a composition part has no back-reference to its whole.
- [Class model reader source package](source/timewarp-ramani-classes-generators-sources/readme.md): `TimeWarp.Ramani.Classes.Generators.Sources` for a consumer source generator (the locator, interpreter, equatable model and applied stereotypes Ramani's own generator compiles), and `.Records(RecordEmission.Off)`, which hands a model's code to that generator.

## Packages

| Package | Where it publishes |
| --- | --- |
| `TimeWarp.Ramani` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Classes` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.UseCases` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Packages` | GitHub Packages only |
| `TimeWarp.Ramani.Interactions` | GitHub Packages only |
| `TimeWarp.Ramani.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Classes.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Classes.Generators.Sources` | GitHub Packages only |
| `TimeWarp.Ramani.UseCases.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Interactions.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Blazor` | GitHub Packages only |
| `TimeWarp.Ramani.Taratibu` | GitHub Packages only |

`TimeWarp.Ramani`, `TimeWarp.Ramani.Classes`, and `TimeWarp.Ramani.UseCases` depend only on `TimeWarp.Builder` and publish to nuget.org. `TimeWarp.Ramani.Packages` also depends only on `TimeWarp.Builder`. It stays on the org GitHub Packages feed until it is added to the public package list. `TimeWarp.Ramani.Classes.Generators.Sources` is a source-only package with no dependency. It is on the org GitHub Packages feed for the same reason. `TimeWarp.Ramani.Interactions` depends on `TimeWarp.Ramani.Classes`, so it stays on that feed until the public-package check allows a dependency other than `TimeWarp.Builder`. `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.UseCases.Pele`, `TimeWarp.Ramani.Interactions.Pele`, `TimeWarp.Ramani.Blazor`, and `TimeWarp.Ramani.Taratibu` depend on private `TimeWarp.Pele` or `TimeWarp.Taratibu`, so they stay on that feed until those dependencies are public.

Install the public packages from nuget.org:

```bash
dotnet add package TimeWarp.Ramani
dotnet add package TimeWarp.Ramani.Classes
dotnet add package TimeWarp.Ramani.UseCases
```

## Demo

`dev run` starts the standalone Blazor WebAssembly demo in `samples/ramani-blazor-demo`. It serves HTTPS on every interface with the ASP.NET development certificate and prints `https://localhost:5297` plus `https://<address>:5297` for each non-loopback IPv4 address. Open one of those URLs to list the example machines and draw the one you select. The development certificate is untrusted on other machines, and the browser warning is expected. HTTP on a non-loopback address does not start Blazor WebAssembly: the runtime needs `crypto.subtle`, which browsers expose only for a secure context (HTTPS, or localhost). The Class link lists the class models, including the task, claim, worktree, and pull request behind `TaskPhaseMachine`. The Use cases link draws the ledger use case model. The Sequences link draws the journal-entry posting interaction and an operator-coverage interaction. `dotnet publish samples/ramani-blazor-demo -c Release` writes the static site to `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. There is no SignalR circuit.
