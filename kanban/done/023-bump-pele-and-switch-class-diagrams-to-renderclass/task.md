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

## Goal (implementer restatement)

Move Ramani to the published `TimeWarp.Pele` `1.0.0-beta.2` (already on the TimeWarp GitHub feed, so no Pele release from this session), then make `RamaniClassDiagram` build Pele's class-diagram model and call `PeleRenderer.RenderClass` instead of faking classes as state statements via `RenderState`. Remove the state-statement mapping in `ClassDiagramWriter` once unused, keep the Arial font pin, and leave `RamaniObjectDiagram` on `RenderState`.

Acceptance:
- `Directory.Packages.props` pins `TimeWarp.Pele` `1.0.0-beta.2`, and that package exposes `RenderClass`.
- `RamaniClassDiagram.Render` returns the class renderer's SVG; no class→state mapping remains.
- Class-diagram substring tests under `tests/timewarp-ramani-classes-tests/pele/` match the new SVG, and SVG snapshots exist for it in the style of `tests/timewarp-ramani-pele-tests/snapshots/`.
- `RamaniObjectDiagram` still calls `RenderState`.
- `./bin/dev build`, `./bin/dev test`, `ganda repo audit` all pass.

## Checklist

- [x] `TimeWarp.Pele` `1.0.0-beta.2` or later, with `RenderClass`, referenced in `Directory.Packages.props`
- [x] `RamaniClassDiagram` uses `RenderClass` and no longer maps classes onto state statements
- [x] Class-diagram substring tests updated, and SVG snapshots added for the class renderer
- [x] `RamaniObjectDiagram` still uses `RenderState`
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Session

- Created: 3588658 (2026-11-09)
- Specified from task 021's review fix pass (2026-11-09)
- Implemented 2026-11-16 (implement oracle, ganda task work). `TimeWarp.Pele` `1.0.0-beta.2` was already on the TimeWarp GitHub feed with `RenderClass`, so no Pele release was needed from this session.
- Boy-scout audit fix: `ganda repo audit` failed `package-pin-currency`. `ganda repo audit --fix` bumped the TimeWarp pins (Amuru 3.0.0-beta.5, Build.Tasks 2.0.1-beta.1, Jaribu 1.0.0-beta.16, Nuru 4.0.0-beta.14, Taratibu 1.0.0-beta.19, Terminal 2.0.0-beta.2) and refreshed the memsearch `.githooks`. Two of its bumps broke the build. TimeWarp.Builder 2.1.0-beta.1 targets only net11.0 (NU1202). TimeWarp.SourceGenerators 1.0.0-beta.16 needs Roslyn 5.12 against the 4.14 pin (NU1605). Those two stay at 1.0.0 and 1.0.0-beta.11 with `package-pin-currency.hold` entries under `[ganda.audit]` in `.editorconfig`. Follow-up task 028 (published to to-do) adopts both and removes the holds.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5), session not reported, max-turns 500, Done — 2026-11-15T18:18:42Z
- Review oracle: grok session `01a1e06e-f839-7691-88ac-c99ad93d117d` (2026-11-16), effort 2, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1e06e-f839-7691-88ac-c99ad93d117d, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-11-15T18:28:31Z

## Review

- Round 1: Done

## Notes

Deferred from task 021. That task's class page is already in the demo and uses the state-renderer mapping. This task is the package bump, the `RenderClass` switch, and the snapshot refresh. Publishing the Pele package happens in the Pele repo, not from a Ramani worktree.

## Results

Pele `1.0.0-beta.2` is pinned, and `RamaniClassDiagram.Render` now fills a Pele `ClassDb` and calls `PeleRenderer.RenderClass`.

- `ClassDiagramWriter.Write` returns a `ClassDb` instead of state statements.
  - Classes and enumerations become `ClassNode`s, with `«abstract»` and `«enumeration»` as annotations.
  - The attributes compartment lists attributes, then the roles the class navigates. The operations compartment lists operation signatures with the `{pre, post, guarded}` marker, then `inv` names, then `pre`/`post` condition names.
  - Each association is one relation with the role and multiplicity at each end, as cardinalities. A composition or aggregation puts the diamond at End1, the whole. A generalization is drawn with the extension triangle at the general class.
  - Compartment lines are `ClassMember`s whose `Id` is the whole line. Pele's method parser would otherwise print `Post() : : T`, and it would read a leading `-` or a trailing `*` as visibility or a classifier.
- Breaking change to a beta package API: `RamaniClassDiagram.ToStateDb` is now `RamaniClassDiagram.ToClassDb` and returns a `ClassDb`. Nothing else in the repo called it. `ClassDiagram` in Blazor only calls `Render`.
- Class-diagram ids are now the model names (C# identifiers). `PeleIds` and the state-statement helpers in `PeleStatements` now serve only the object diagram. The class diagram still uses `PeleStatements.Text` to escape class labels.
- `RamaniObjectDiagram` is unchanged on `RenderState`.
- Pele beta.2 added `RenderOptions.Monospace`. Both `PinFont` copies (state and class) now carry it over. `StatementWriter_Given_.PinFont_Should_CopyEveryRenderOption` caught the gap.
- Tests:
  - New `ClassDiagramSnapshots_Given_` with the `ClassSnapshots` fixture writes snapshots under `tests/timewarp-ramani-classes-tests/snapshots/`: `ledger-model` and `roster-model`, each a `.verified.svg` and a `.classes.verified.txt` `ClassDb` dump, in the Verify convention of `timewarp-ramani-pele-tests/snapshots/`.
  - Substring tests updated: `ledger-diagram.cs` (plus a Monospace-under-font-pin check), `operations-compartment.cs`, `unsafe-id.cs` (class names such as `State` and `Order_end` now keep their id), and the Blazor `class-diagram.cs` component test.
- The glossary `Pele` entry is updated.

### Gates

- `./bin/dev build`: passed, 0 errors. The 4 warnings were already there: NU1902 for Microsoft.Extensions.Validation, and CM004 in a conformance fixture.
- `./bin/dev test`: passed, total 759, failed 0, succeeded 759.
- `ganda repo audit`: passed, "Repository passes all audit checks." The first run failed `package-pin-currency`. It was fixed as described under Session, then build, test, and audit were rerun.

### How to validate

Smoke:

```bash
./bin/dev build && ./bin/dev test
grep -n "RenderClass\|RenderState" source/timewarp-ramani-classes-pele/ramani-class-diagram.cs source/timewarp-ramani-classes-pele/ramani-object-diagram.cs
grep -n "TimeWarp.Pele" Directory.Packages.props
```

Then open `tests/timewarp-ramani-classes-tests/snapshots/ledger-model.verified.svg` in a browser.

Expect:

- Build has 0 errors and tests report `failed: 0`.
- `ramani-class-diagram.cs` calls `PeleRenderer.RenderClass`, and `ramani-object-diagram.cs` still calls `PeleRenderer.RenderState`.
- `Directory.Packages.props` pins `TimeWarp.Pele` at `1.0.0-beta.2`.
- The ledger SVG shows UML class boxes with name, attributes, and operations compartments, `«abstract»` on Account, `«enumeration»` boxes, and a filled diamond at JournalEntry on the JournalEntry–JournalLine composition with `Entry 1` / `Lines 1..*` at the ends. A hollow diamond sits at ChartOfAccounts, and generalization triangles point at Account.

### Review

- Round 1, effort 2, roster general. Reviewer: grok session `01a1e06e-f839-7691-88ac-c99ad93d117d` (2026-11-16).
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 / 0 / 0. Final open count 0.
- Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task. The published `1.0.0-beta.2` package already exposes `RenderClass`, so no Pele release was required from this walk.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
