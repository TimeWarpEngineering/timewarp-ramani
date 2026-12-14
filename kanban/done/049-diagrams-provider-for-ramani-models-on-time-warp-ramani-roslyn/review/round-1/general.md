# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/049-diagrams-provider-for-ramani-models-on-time-warp` vs `master` (merge-base `de89ff7`): `TimeWarp.Ramani.DevTools`, its tests, `StateMachineReading.ToMermaid`, package version 1.0.0-beta.32, publish allow-list, readme, and glossary.

## Summary

`TimeWarp.Ramani.DevTools` is a packable provider. `AddRamaniDiagrams` registers six `IDiagramModelReader`s. The slugs, titles, and orders match the Diagrams kinds from before timewarp-dev-tools task 017 (`state-machine` "State Machines" at 10 through `declared-package` "Declared Packages" at 60). Each reader builds one compilation from the file's syntax tree, with framework and Ramani references, Ramani global usings, and syntax stubs for names a `Machine.Named` chain cannot bind. `TimeWarp.Ramani.Roslyn` reads that compilation. An error diagnostic, including a `...Build()` chain the reader does not return, has no Svg. `PeleException` becomes a diagnostic. Element keys are the drawn names, formatted with `DiagramReferences.Format`. Core `TimeWarp.Ramani` does not reference DevTools. The goal restatement matches the original task. The implementation's references and stubs are the deviation `## Results` already records: the contract stays one file and did not need the solution compilation. The recorded build, the 17 provider tests, the 20 Roslyn reader tests, and the pack cover this change. No screenshots were listed.

## Issues
