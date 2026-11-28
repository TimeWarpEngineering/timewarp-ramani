# Add a UML sequence diagram page to the Blazor demo app

## Description

Task 018 added `timewarp-ramani-interactions`: the interaction model, the `Interaction.Named(...)` builder DSL, and `SequenceDiagram.Emit` for mermaid text. Nothing draws it yet. The Blazor demo (`samples/ramani-blazor-demo`, Blazor Server, `InteractiveServer` render mode) only shows state machines through `StateMachineDiagram`, which renders SVG in C# with TimeWarp.Pele and no JS interop.

Add a sequence-diagram page to the demo, drawn the same way: C# SVG from Pele, prerender-safe, no mermaid.js.

## Depends on

- **timewarp-pele task 008** (backlog): port Pele's sequence diagram so `PeleRenderer` gains a `RenderSequence` entry. Pele 1.0.0-beta.1, the version Ramani restores, has only state diagrams. This task cannot start until 008 ships in a Pele release and `Directory.Packages.props` here moves to it.

## Status 2026-11-28

- Pele task 008 merged (Pele PR #15) and shipped in TimeWarp.Pele 1.0.0-beta.3. `Directory.Packages.props` here is already on beta.3 (task 036). The dependency is satisfied; no pin change needed.
- The demo is standalone Blazor WebAssembly now (task 022), not Blazor Server. Follow the pattern of the use case page from task 035: bridge project `source/timewarp-ramani-usecases-pele` (`RamaniUseCaseDiagram` fills a Pele model and calls the renderer), Blazor component in `source/timewarp-ramani-blazor`, page `samples/ramani-blazor-demo/components/pages/UseCases.razor`, nav in `DemoShell.razor`. Do the same for interactions: `timewarp-ramani-interactions-pele` calling `PeleRenderer.RenderSequence`, `SequenceDiagram.razor` component, `Sequences.razor` page, themed by the `--pele-*` tokens.
- No version bump; beta.26 is unreleased and this ships in it.

## Steps

1. New project `source/timewarp-ramani-interactions-pele`, mirroring `timewarp-ramani-pele` and `timewarp-ramani-classes-pele`: map an `InteractionDefinition` (lifelines, messages, activations, fragments, notes, found and lost ends) to Pele's sequence model and call `RenderSequence`. Pin the font the way `RamaniStateDiagram` does.
2. A `SequenceDiagram` Blazor component in `timewarp-ramani-blazor` beside `StateMachineDiagram`: same parameter shape (`Definition`, options, `RenderOptions`, captured attributes), same `--pele-font` pin, same `MarkupString` and `PeleException` handling, redraw only on reference change.
3. A demo page with a picker over a few interactions. Include the ledger posting flow from `tests/timewarp-ramani-interactions-tests/examples/posting-flow.cs` and the operator coverage example from `tests/.../mermaid/sequence-diagram.cs`. Move or copy the definitions into the demo's `demo-machines.cs` pattern.
4. Theme through the `--pele-*` variables already mapped in `wwwroot/css/tokens.css` (task 017) so dark mode works without new CSS.
5. Snapshot tests for the Pele mapping, like `tests/timewarp-ramani-pele-tests/snapshots/`.
6. Pack and publish notes: decide whether `timewarp-ramani-interactions-pele` is a public package and update the release guide's package list if so.

Keep CSS isolation per component and no `<style>` elements (tw-blazor-css-strategy). Follow `tw-csharp` and `tw-blazor`.

## Checklist

- [x] Pele release with `RenderSequence` referenced in `Directory.Packages.props`
- [x] `timewarp-ramani-interactions-pele` project with mapping and snapshot tests
- [x] `SequenceDiagram` component in `timewarp-ramani-blazor`
- [x] Demo page with a picker, posting flow and operator coverage examples
- [x] Legible in light and dark mode
- [x] Release guide package list updated if the new project is packable
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Goal (implementer restatement)

The interaction model already builds, and the demo has to draw it. A new package maps an `InteractionDefinition` onto Pele's sequence model and calls `RenderSequence`. The Blazor demo shows that SVG on its own page, themed by the `--pele-*` tokens that are already on the page.

Acceptance:

- `TimeWarp.Pele` stays at `1.0.0-beta.3` and `<Version>` stays `1.0.0-beta.26`. `RenderSequence` is already in that Pele release.
- `TimeWarp.Ramani.Interactions.Pele` maps lifelines, messages, activations, fragments, notes, and found and lost ends onto a Pele `SequenceDb` and calls `RenderSequence`. The Arial font pin matches the state diagram. The mapping does not go through mermaid text.
- `SequenceDiagram` draws that SVG in C#. The demo nav has a Sequences page with a picker. The posting flow and the operator-coverage interaction are on it, link-compiled from the interaction tests. Light and dark follow the existing `--pele-*` tokens.
- The new package is packable and stays on GitHub Packages, because it depends on private `TimeWarp.Pele`. The releasing guide lists it there. It is not a nuget.org package.
- Snapshot tests cover the posting and coverage drawings. Build, the affected test suites, and audit pass.

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)
- Implementer (2026-11-28): mapped interactions onto Pele `RenderSequence`, added the Sequences page, and kept the new package on GitHub Packages.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T12:59:08Z
- Evidence (2026-11-28): captured the stage, shell, imports, token, and sequence-diagram screenshots the evidence gate named. No product file changed.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T13:05:08Z
- Review oracle (2026-11-28): Claude Code (claude-opus-5-5), session id not exposed, effort 3, roster general, turn cap 200. Round 1, disposition clean.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d1d804a2-d6e8-42d4-8b8d-3884dfa3db21, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-28T13:09:56Z

## Review

- Round 1: Done

## Notes

Filed 2026-11-09 after task 018 merged. The reviewer on 018 noted a limitation: a reply after an `alt` whose call is sent in only one branch closes the outer activation at the wrong reply, because the tracker counts bars. If that shows up in the drawn SVG, fix it in `timewarp-ramani-interactions` as part of this task or file a child.

Sibling: task 021 adds a class diagram page. The demo picker and stage are `DiagramStage` (`samples/ramani-blazor-demo/components/DiagramStage.razor`). The sequence page passes its diagram as that component's `Diagram` fragment. Do not copy `Home.razor`. Add the sequence wrapper class to `DiagramStage.razor.css` beside the state and class selectors.

## Results

**Review disposition: clean.** One round, effort 3, roster general. Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix). The six required screenshots were viewed and are named in the merged review's `## Evidence`. Files: [review/review-framework.md](review/review-framework.md), [review/round-1/general.md](review/round-1/general.md), [review/round-1/merged.md](review/round-1/merged.md), [review/disposition.md](review/disposition.md).

`TimeWarp.Ramani.Interactions.Pele` maps an `InteractionDefinition` onto a Pele `SequenceDb` and `RamaniSequenceDiagram.Render` calls `PeleRenderer.RenderSequence`. The Arial font pin matches the state and use-case diagrams. The mapping does not go through mermaid text. `TimeWarp.Pele` stays `1.0.0-beta.3` and `<Version>` stays `1.0.0-beta.26`.

`SequenceDiagram` in `timewarp-ramani-blazor` takes `Definition`, `Options`, and `RenderOptions`, pins `--pele-font`, renders the SVG as `MarkupString`, shows a `PeleException` as text, and redraws only when a parameter reference changes. The interaction namespace is not imported, so the Mermaid `SequenceDiagram` emitter does not hide the component.

`/sequences` lists `PostJournalEntry` and `Coverage` through `DiagramStage`. Both definitions are link-compiled from the interaction tests (`posting-flow.cs`, `operator-coverage.cs`). The page passes `SequenceDiagram` as the stage's `Diagram` fragment. The wrapper class is in `DiagramStage.razor.css`. Existing `--pele-*` tokens theme the SVG. No new CSS variables.

The package is packable and stays on GitHub Packages. It depends on private `TimeWarp.Pele`, so it is not a nuget.org package. The releasing guide, readme, third-party notices, and the public-publish refusal name it with the other GitHub-only packages.

The reply-after-alt activation limit from task 018 does not appear in these two drawings. `PostJournalEntry` restores the ledger bar on the else operand, and the SVG shows that bar separately from the first branch. The Mermaid emitter was left as it is.

Screenshots: [sequences.png](evidence/sequences.png), [sequences-dark.png](evidence/sequences-dark.png), [sequences-coverage.png](evidence/sequences-coverage.png), [diagram-stage.png](evidence/diagram-stage.png), [demo-shell.png](evidence/demo-shell.png), [imports.png](evidence/imports.png), [tokens.png](evidence/tokens.png), [sequence-diagram.png](evidence/sequence-diagram.png). See [evidence/readme.md](evidence/readme.md).

This evidence pass changed no product file, so the build, test, and audit lines below stay the record from the earlier pass. In the browser, `PostJournalEntry` and `Coverage` both draw, the output-limit control shows "Diagram output is longer than the limit of 10 characters." and restores the diagram, and `/`, `/classes`, and `/use-cases` still set their page titles to `TaskPhaseMachine`, `TaskPhaseModel`, and `LedgerUseCases`. Console errors stayed the hot-reload settings 404 and, on the first load, the favicon 404.

### How to validate

Smoke:

```bash
./bin/dev build
./tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests
./tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests
ganda repo audit
./bin/dev run
```

Open http://127.0.0.1:5295/sequences. Select `PostJournalEntry` and `Coverage`. Use Show output-limit error, then Show diagram. Repeat `PostJournalEntry` with `prefers-color-scheme: dark`. Open `/`, `/classes`, and `/use-cases` and confirm those diagrams still draw.

Expect:

- `./bin/dev build` exits 0. This walk: succeeded, 0 errors, three pre-existing warnings (RS1041 twice, CM004).
- The interaction and Pele test projects are `JARIBU_MULTI` projects, not standalone runfiles (no `#if !JARIBU_MULTI`). `./bin/dev test` takes no file argument, so CI runs the full suite. This walk ran the built executables after `./bin/dev build`:
  - `./tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests` — 35 passed, 0 failed.
  - `./tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests` — 36 passed, 0 failed.
- `ganda repo audit` — 44 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing).
- `/sequences` draws the selected interaction. `PostJournalEntry` shows the posting story, the alt frame, both guards, the note, and the replies. `Coverage` shows the operator frames, the created child, the lost and found ends, and the destroy mark.
- The output-limit control shows "Diagram output is longer than the limit of 10 characters." and the page stays up.
- Lifelines, message text, and frames stay readable in light and dark mode.
- `/`, `/classes`, and `/use-cases` still draw their selected diagrams.
