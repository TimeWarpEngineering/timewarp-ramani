# Draw one DevTools diagram per model view

Lands-with: 091

## Description

Register a seventh Ramani reader in `AddRamaniDiagrams`. That reader calls `RamaniModelReader.ReadUnified` on the file's compilation. It does not look for a unified model in the list `Read` returns. Each `ModelViewReading` becomes one DevTools diagram entry and one SVG, produced by filtering the lowered definition and calling the existing Pele writer. The entry name carries the model name and the view name. Fragment readers keep calling `Read`.

An unresolved `Compose` is an error reading: diagnostics are set and no SVG pretends to be the whole model. A one-file `Model` chain with no `Compose` still reads. Fragment readers keep their one-file behavior.

The contract is `documentation/unified-model.md`, section "Readers". This task stops at `TimeWarp.Ramani.DevTools`. Model Explorer's tree and `Related` panel change in `timewarp-dev-tools-app`, in a task filed there after 091 merges.

## Depends on

- 091-003

## Checklist

- [x] `AddRamaniDiagrams` registers the model reader beside the six fragment readers. The model reader calls `ReadUnified`. Fragment readers keep calling `Read`
- [x] One diagram entry per view, each calling the existing writer for that `ViewKind`
- [x] A state-machine view renders from the linked machine chain when the compilation has it, and does not render when that view's `CanRender` is false
- [x] Unresolved `Compose` produces no SVG
- [x] A model with no `Compose` still produces one SVG per view
- [x] Fragment readings are unchanged, including repositories that have no `Model`
- [x] Update `source/timewarp-ramani-devtools/readme.md` to describe the seventh reader and the per-view entry

## Notes

- The app host in `timewarp-dev-tools-app` does not call `AddRamaniDiagrams` today. Wiring that host, folder grouping, and replacing `Related` with reading links are that repo's follow-up. They are ordered after this task in the design spec.
- One-file DevTools compilations stay partial machine resolution. Passing `MachineLinkResolution.Required` waits on that repo's task 063, which feeds a project compilation.
- Leave `Lands-with: 091` in place.
