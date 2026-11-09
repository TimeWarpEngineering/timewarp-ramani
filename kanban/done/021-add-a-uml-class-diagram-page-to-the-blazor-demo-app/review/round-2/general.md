# Round 2 — general
**Date:** 2026-11-09
**Scope reviewed:** fix delta `464df33..b0ff790`: `DiagramStage.razor`, `DiagramStage.razor.css` (renamed from `ClassModels.razor.css`), `diagram-stage-context.cs`, `Home.razor`, `ClassModels.razor`, deleted `Home.razor.css`, task 020 Notes, task 021 `task.md`.

## Summary

The fix pass moves the list, selection, output-limit toggle, error boundary, definition cache, `PageTitle`, and stage CSS into a generic `DiagramStage<TDefinition>`. `Home` and `ClassModels` now pass only names, a builder, labels, an optional story, and a `RenderFragment<DiagramStageContext<TDefinition>>` that draws the diagram. The stage CSS is the old class-page CSS plus the state selectors, so it is the only copy. Task 023 exists on master (`kanban/to-do/023-bump-pele-and-switch-class-diagrams-to-renderclass`), and Notes and both checklist items point to it. Task 020's Notes tell the sequence page to use `DiagramStage`. `./bin/dev build` succeeded (the only warning is the existing CM004 test fixture) and `./bin/dev test` passed 756, failed 0.

Behavior checks on the delta:
- The definition cache still hands back the same instance per name, so `StateMachineDiagram` and `ClassDiagram` redraw only on a reference change. The context object is new each render, but the component parameters are the definition and options, not the context.
- `@Diagram(Stage)` is evaluated inside the `ErrorBoundary` `ChildContent`, so an exception from `Build` or the diagram is still caught, as before.
- `::deep .ramani-*-diagram` under `.demo-stage__canvas` still matches. The canvas div carries the `DiagramStage` scope attribute, and `::deep` puts no scope on the descendant, so the fragment's markup, which is scoped to the page, still matches.
- `data-machine` / `data-model` on the list buttons are kept through `ItemAttribute`. No test reads the list buttons. Component tests read the wrapper's `data-*`, which this delta does not touch.
- The story text, initial selection, and `aria-*` attributes are unchanged on both pages.

Restatement check: the updated `## Goal (implementer restatement)` adds the round-1 fixes. It still matches the original task, which allows deferring the Pele bump with a reason under Notes. Not a misread.

Prior findings:
- M1 (duplicated picker): fixed. `DiagramStage` is the only copy of the markup and CSS.
- M2 (no follow-up task for the Pele bump): fixed. Task 023 exists, and its id is in Notes and on both checklist items.
- M3 (Home not indented inside `DemoShell`): fixed. Both pages indent `<DiagramStage>` inside `<DemoShell>` the same way.

## Issues

None new.
