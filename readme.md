# timewarp-ramani
Ramani (Swahili: map) - fluent C# UML modeling DSLs: class models, behavioral state machines, interactions, and use cases

- [Refusals and exhaustiveness](documentation/refusals-and-exhaustiveness.md): Ignored vs Refused step outcomes, `.Refuse<T>()`, `.RefuseOthers()` (per state or machine-wide), and the `.Exhaustive()` (state, signal) proof.
- [Trace coverage](documentation/trace-coverage.md): `TraceCoverage` reports which declared transitions and refusals the trace tests ran, and which observed steps no declaration explains.

## Packages

| Package | Where it publishes |
| --- | --- |
| `TimeWarp.Ramani` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Classes` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Interactions` | GitHub Packages only |
| `TimeWarp.Ramani.UseCases` | GitHub Packages only |
| `TimeWarp.Ramani.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Classes.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Blazor` | GitHub Packages only |
| `TimeWarp.Ramani.Taratibu` | GitHub Packages only |

`TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` depend only on `TimeWarp.Builder`. `TimeWarp.Ramani.Interactions` depends on `TimeWarp.Ramani.Classes`, so it stays on the org GitHub Packages feed until the public-package check allows a dependency other than `TimeWarp.Builder`. `TimeWarp.Ramani.UseCases` depends only on `TimeWarp.Builder`; it stays on the org feed until it is added to the public package list. `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.Blazor`, and `TimeWarp.Ramani.Taratibu` depend on private `TimeWarp.Pele` or `TimeWarp.Taratibu`, so they stay on that feed until those dependencies are public.

Install the public packages from nuget.org:

```bash
dotnet add package TimeWarp.Ramani
dotnet add package TimeWarp.Ramani.Classes
```

## Demo

`dev run` starts the standalone Blazor WebAssembly demo in `samples/ramani-blazor-demo`. The dev server prints a listening URL; the launch profile uses `http://127.0.0.1:5295`. Open that URL to list the example machines and draw the one you select. The Class link lists the class models, including the task, claim, worktree, and pull request behind `TaskPhaseMachine`. `dotnet publish samples/ramani-blazor-demo -c Release` writes the static site to `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. There is no SignalR circuit.
