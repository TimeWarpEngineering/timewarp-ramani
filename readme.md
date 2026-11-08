# timewarp-ramani
Ramani (Swahili: map) - fluent C# UML modeling DSLs: class models and behavioral state machines

- [Refusals and exhaustiveness](documentation/refusals-and-exhaustiveness.md): Ignored vs Refused step outcomes, `.Refuse<T>()`, `.RefuseOthers()` (per state or machine-wide), and the `.Exhaustive()` (state, signal) proof.

## Packages

| Package | Where it publishes |
| --- | --- |
| `TimeWarp.Ramani` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Classes` | nuget.org and the org GitHub Packages feed |
| `TimeWarp.Ramani.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Classes.Pele` | GitHub Packages only |
| `TimeWarp.Ramani.Blazor` | GitHub Packages only |
| `TimeWarp.Ramani.Taratibu` | GitHub Packages only |

`TimeWarp.Ramani` and `TimeWarp.Ramani.Classes` depend only on `TimeWarp.Builder`. The other four depend on private `TimeWarp.Pele` or `TimeWarp.Taratibu`, so they stay on the org GitHub Packages feed until those dependencies are public.

Install the public packages from nuget.org:

```bash
dotnet add package TimeWarp.Ramani
dotnet add package TimeWarp.Ramani.Classes
```

## Demo

`dev run` starts the Blazor demo in `samples/ramani-blazor-demo` and prints a URL. Open that URL to list the example machines and draw the one you select.
