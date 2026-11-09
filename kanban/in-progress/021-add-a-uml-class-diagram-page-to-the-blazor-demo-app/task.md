# Add a UML class diagram page to the Blazor demo app

## Description

Ramani already has a class model (`timewarp-ramani-classes`, its generators) and `timewarp-ramani-classes-pele`, which draws a `ClassModelDefinition` as SVG. The Blazor demo (`samples/ramani-blazor-demo`, Blazor Server, `InteractiveServer` render mode) only shows state machines. Add a class-diagram page.

## Prerequisite: a Pele release with RenderClass

`timewarp-ramani-classes-pele` today maps the class model onto Pele's **state** renderer (`PeleRenderer.RenderState`, see the header of `ramani-class-diagram.cs`: "SVG reads as a class diagram"), because Pele 1.0.0-beta.1, the version in `Directory.Packages.props`, has only state diagrams. Pele master has since landed a real class diagram port (`source/timewarp-pele/diagrams/class`, `PeleRenderer.RenderClass`, Pele task 009) but it is unreleased.

First step of this task, or a Pele-side bump task if you prefer: cut Pele 1.0.0-beta.2 from Pele master (tw-release), move `Directory.Packages.props` here to it, and switch `RamaniClassDiagram` to `RenderClass`. Update the classes-pele snapshots. If the state-renderer workaround must stay for some reason, record why under Notes.

## Steps

1. Pele bump and `RenderClass` switch as above.
2. A `ClassDiagram` Blazor component in `timewarp-ramani-blazor` beside `StateMachineDiagram`: same parameter shape (`Definition`, `ClassDiagramOptions`, `RenderOptions`, captured attributes), same `--pele-font` pin, `MarkupString` and `PeleException` handling, redraw only on reference change. Consider an `ObjectDiagram` component too since `RamaniObjectDiagram` exists; optional.
3. A demo page with a picker over a few class models. Reuse models from `tests/timewarp-ramani-classes-tests` or `samples/` where available; add one that pairs with the TaskPhaseMachine already in the demo so the two pages tell one story.
4. Theme through the `--pele-*` variables in `wwwroot/css/tokens.css` (task 017); check that class boxes, member text, and relation lines are legible in dark mode.
5. Shared navigation between the state, class, and (later, task 020) sequence pages. Keep `LayoutComponentBase` empty and put chrome in one shell component if the app grows chrome (tw-blazor-layout).

Keep CSS isolation per component and no `<style>` elements (tw-blazor-css-strategy). Follow `tw-csharp` and `tw-blazor`.

## Checklist

- [ ] Pele 1.0.0-beta.2 (or later) with `RenderClass` referenced in `Directory.Packages.props`
- [ ] `RamaniClassDiagram` uses `RenderClass`; snapshots updated
- [ ] `ClassDiagram` component in `timewarp-ramani-blazor`
- [ ] Demo page with a picker and at least two class models
- [ ] Legible in light and dark mode
- [ ] `./bin/dev build` and `./bin/dev test` pass
- [ ] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)

## Notes

Filed 2026-11-09. Sibling: task 020 adds a sequence diagram page and is blocked on Pele task 008 (sequence port); this task is not, since the class port is already on Pele master. Do this one first and establish the component and page pattern 020 will follow.
