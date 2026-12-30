# Third-party notices

This repository no longer contains code ported from third-party software.

## Pele

`TimeWarp.Pele` is the C# port of Pele (https://github.com/obsidianmd/pele, MIT, version
1.13.0, commit 3a2f075). It moved to the
[timewarp-pele](https://github.com/TimeWarpEngineering/timewarp-pele) repository (task 067)
and now arrives here as the `TimeWarp.Pele` package. `TimeWarp.Ramani.Pele`,
`TimeWarp.Ramani.Classes.Pele`, `TimeWarp.Ramani.UseCases.Pele`,
`TimeWarp.Ramani.Interactions.Pele`, `TimeWarp.Ramani.Packages.Pele`, and `TimeWarp.Ramani.Roslyn`
reference it directly. `TimeWarp.Ramani.Blazor` uses it through the adapters.
`TimeWarp.Ramani.Model` uses the DSLs alone and has no Pele dependency.
The `TimeWarp.Pele` package carries Pele's MIT notice and the
Mermaid notice for the transcribed specs. The adapters and the Blazor components call Pele's
public API only and contain no Pele-derived code.
