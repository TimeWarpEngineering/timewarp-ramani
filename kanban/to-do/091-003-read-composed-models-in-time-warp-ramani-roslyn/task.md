# Read composed models in TimeWarp.Ramani.Roslyn

Lands-with: 091

## Description

Teach `TimeWarp.Ramani.Roslyn` to read a `Model.Named` chain, including `Compose` method groups in other trees of the same `Compilation`. Publish one `UnifiedModelReading` per model from a new entry point. Each view is a `ModelViewReading` with its own `CanRender` and `Render()`. Do not name the new type `ModelReading`, and do not hang every view off one `RamaniModelReading.Render()`.

`RamaniModelReader.Read(Compilation)` and `Read(SemanticModel)` keep returning `IReadOnlyList<RamaniModelReading>` and keep returning only the six fragment kinds. `UnifiedModelReading` is not a `RamaniModelReading`, so it is not an element of that list. DevTools fragment readers call `Read(SemanticModel)` and stay on that list. Do not add `MachineLinkResolution` to either `Read` overload.

Add `RamaniModelReader.ReadUnified(Compilation, CancellationToken = default)` and `ReadUnified(Compilation, MachineLinkResolution, CancellationToken = default)`. Both return `UnifiedCompilationReading`. `Fragments` is the list `Read(compilation)` returns, in that order. `Models` is one `UnifiedModelReading` per composed model. The overload without `MachineLinkResolution` is the partial read. `ReadUnified(compilation, MachineLinkResolution.Required)` is the complete read. A `ModelViewReading` is reached only from `UnifiedModelReading`. It is not inserted into `Read` or into `Fragments`.

A missing `Compose` target is an error and no view draws. A missing `Machine.Named` chain is a warning on the default partial read and an error when the caller passes `MachineLinkResolution.Required` to `ReadUnified`. A chain that is present and whose state ids differ is an error in both modes.

The contract is `documentation/unified-model.md`, section "Readers", plus the reader rows of "Diagnostics the implementer allocates".

## Depends on

- 091-002

## Checklist

- [ ] Add `RamaniModelKind.Model`
- [ ] `Read(Compilation)` and `Read(SemanticModel)` stay `IReadOnlyList<RamaniModelReading>` and return no `UnifiedModelReading`
- [ ] `ReadUnified` returns `UnifiedCompilationReading`: `Fragments` matches `Read`, and `Models` has one `UnifiedModelReading` per composed model
- [ ] Follow a `Compose` method group into another tree. A method group in any other argument stays RMR002
- [ ] Reject a contribution body that is not one fluent chain, a repeated `Compose` of the same method, and a cycle on the compose stack
- [ ] A `Build()` nested inside a contribution is not a second top-level model
- [ ] Element spans carry the contribution file on `RamaniSourceSpan.FilePath`
- [ ] Partial read: absent machine is a warning, that state view has `CanRender` false, and class views still draw
- [ ] `MachineLinkResolution.Required`: absent machine is an error
- [ ] Unresolved `Compose`: every view has `CanRender` false and the host is not given a partial SVG
- [ ] Fragment readers and their one-file behavior stay as they are
- [ ] Multi-file reader tests cover a resolved `Compose`, an unresolved `Compose`, a partial missing machine, and a `Required` missing machine
- [ ] A mixed-fragment and unified-model test: one compilation holds a standalone fragment chain and a `Model.Named` chain. `Read` returns the fragment only. `ReadUnified.Fragments` is that same list. `ReadUnified.Models` contains the unified reading

## Notes

- The chain replayer holds one `SemanticModel` today (`chain-replayer.cs`). Following `Compose` is new work.
- Out of scope: registering the DevTools reader (091-004) and changing Model Explorer.
- Leave `Lands-with: 091` in place.
