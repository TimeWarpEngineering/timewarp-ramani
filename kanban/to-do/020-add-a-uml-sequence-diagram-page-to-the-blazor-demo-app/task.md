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

- [ ] Pele release with `RenderSequence` referenced in `Directory.Packages.props`
- [ ] `timewarp-ramani-interactions-pele` project with mapping and snapshot tests
- [ ] `SequenceDiagram` component in `timewarp-ramani-blazor`
- [ ] Demo page with a picker, posting flow and operator coverage examples
- [ ] Legible in light and dark mode
- [ ] Release guide package list updated if the new project is packable
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)

## Notes

Filed 2026-11-09 after task 018 merged. The reviewer on 018 noted a limitation: a reply after an `alt` whose call is sent in only one branch closes the outer activation at the wrong reply, because the tracker counts bars. If that shows up in the drawn SVG, fix it in `timewarp-ramani-interactions` as part of this task or file a child.

Sibling: task 021 adds a class diagram page. The demo picker and stage are `DiagramStage` (`samples/ramani-blazor-demo/components/DiagramStage.razor`). The sequence page passes its diagram as that component's `Diagram` fragment. Do not copy `Home.razor`. Add the sequence wrapper class to `DiagramStage.razor.css` beside the state and class selectors.
