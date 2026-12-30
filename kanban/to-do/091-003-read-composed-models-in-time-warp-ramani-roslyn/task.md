# Read composed models in TimeWarp.Ramani.Roslyn

Lands-with: 091

## Description

Teach `TimeWarp.Ramani.Roslyn` to read a `Model.Named` chain, including `Compose` method groups in other trees of the same `Compilation`. Publish one `UnifiedModelReading` per model. Each view is a `ModelViewReading` with its own `CanRender` and `Render()`. Do not name the new type `ModelReading`, and do not hang every view off one `RamaniModelReading.Render()`.

A missing `Compose` target is an error and no view draws. A missing `Machine.Named` chain is a warning on the default partial read and an error when the caller passes `MachineLinkResolution.Required`. A chain that is present and whose state ids differ is an error in both modes.

The contract is `documentation/unified-model.md`, section "Readers", plus the reader rows of "Diagnostics the implementer allocates".

## Depends on

- 091-002

## Checklist

- [ ] Add `RamaniModelKind.Model`
- [ ] Follow a `Compose` method group into another tree. A method group in any other argument stays RMR002
- [ ] Reject a contribution body that is not one fluent chain, a repeated `Compose` of the same method, and a cycle on the compose stack
- [ ] A `Build()` nested inside a contribution is not a second top-level model
- [ ] Element spans carry the contribution file on `RamaniSourceSpan.FilePath`
- [ ] Partial read: absent machine is a warning, that state view has `CanRender` false, and class views still draw
- [ ] `MachineLinkResolution.Required`: absent machine is an error
- [ ] Unresolved `Compose`: every view has `CanRender` false and the host is not given a partial SVG
- [ ] Fragment readers and their one-file behavior stay as they are
- [ ] Multi-file reader tests cover a resolved `Compose`, an unresolved `Compose`, a partial missing machine, and a `Required` missing machine

## Notes

- The chain replayer holds one `SemanticModel` today (`chain-replayer.cs`). Following `Compose` is new work.
- Out of scope: registering the DevTools reader (091-004) and changing Model Explorer.
- Leave `Lands-with: 091` in place.
