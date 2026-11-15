# Bump Pele and switch class diagrams to RenderClass

## Description

`RamaniClassDiagram` draws a class model by mapping it onto Pele state statements and calling `PeleRenderer.RenderState`. Pele 1.0.0-beta.1, the version in `Directory.Packages.props`, has no class-diagram API. Pele master has `PeleRenderer.RenderClass` (Pele task 009, merged 2026-11-05) but that code is not in a published package. `source/Directory.Build.props` in Pele is still `1.0.0-beta.1`, which is already published, so the class port cannot ship under that version.

Task 021 shipped the Blazor class page on the state-renderer mapping and deferred this bump.

## Steps

1. Cut `TimeWarp.Pele` `1.0.0-beta.2` or later from Pele master with `tw-release` (version-bump pull request, green master CI, `dev release` from the Pele master worktree). The package must include `RenderClass`.
2. Move `Directory.Packages.props` in this repo to that version.
3. Map `ClassModelDefinition` onto Pele's class-diagram API and call `RenderClass` from `RamaniClassDiagram`. Drop the state-statement workaround in `ClassDiagramWriter` when the class API replaces it. Keep the Arial font pin.
4. Refresh the class-diagram checks. Substring assertions live under `tests/timewarp-ramani-classes-tests/pele/`. There is no class-diagram SVG snapshot today. Add snapshots in the same style as `tests/timewarp-ramani-pele-tests/snapshots/` once the SVG is the class renderer's output.
5. `RamaniObjectDiagram` stays on `RenderState`. Do not switch it in this task.

`ClassDiagram` in `timewarp-ramani-blazor` calls `RamaniClassDiagram.Render` and does not choose the Pele entry point. It should keep working once `Render` returns the class SVG.

## Checklist

- [ ] `TimeWarp.Pele` `1.0.0-beta.2` or later, with `RenderClass`, referenced in `Directory.Packages.props`
- [ ] `RamaniClassDiagram` uses `RenderClass` and no longer maps classes onto state statements
- [ ] Class-diagram substring tests updated, and SVG snapshots added for the class renderer
- [ ] `RamaniObjectDiagram` still uses `RenderState`
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: 3588658 (2026-11-09)
- Specified from task 021's review fix pass (2026-11-09)

## Notes

Deferred from task 021. That task's class page is already in the demo and uses the state-renderer mapping. This task is the package bump, the `RenderClass` switch, and the snapshot refresh. Publishing the Pele package happens in the Pele repo, not from a Ramani worktree.
