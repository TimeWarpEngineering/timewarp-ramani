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

## Goal (implementer restatement)

The demo lists state machines and draws the selected one. It should also list class models and draw the selected one, and the two pages should share one chrome so a later sequence page can join them.

The class drawing still goes through `RamaniClassDiagram`, which calls `PeleRenderer.RenderState`. Pele master has `RenderClass`, but the only published package is `TimeWarp.Pele` 1.0.0-beta.1, tagged before that port. Cutting 1.0.0-beta.2 means a version bump, a green master run, and `dev release` in the Pele repo. This walk stays in the Ramani claim worktree and does not publish that package. The state-renderer mapping stays, and the reason is under Notes. There are no class-diagram SVG snapshots to refresh.

Acceptance:

- `ClassDiagram` sits beside `StateMachineDiagram`: `Definition`, `ClassDiagramOptions`, `RenderOptions`, captured attributes, the same `--pele-font` pin, `MarkupString` for the SVG, `PeleException` shown as text, and a redraw only when a parameter reference changes.
- The demo has a class page with a picker of at least two models. One of them is the task, claim, worktree, and pull request behind `TaskPhaseMachine`. Ledger and roster come from the class-model tests.
- State and class are two routes. `MainLayout` renders only the body. One shell component holds the header and the links between those routes.
- Class boxes, member text, and relation lines stay readable in light and dark mode through the `--pele-*` variables already set in `tokens.css`.
- No `<style>` element. Component CSS stays in `*.razor.css`.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass.

## Checklist

- [ ] Pele 1.0.0-beta.2 (or later) with `RenderClass` referenced in `Directory.Packages.props`
- [ ] `RamaniClassDiagram` uses `RenderClass`; snapshots updated
- [x] `ClassDiagram` component in `timewarp-ramani-blazor`
- [x] Demo page with a picker and at least two class models
- [x] Legible in light and dark mode
- [x] `./bin/dev build` and `./bin/dev test` pass
- [x] `ganda repo audit` clean

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-09)
- Implementation: task-work implementer (2026-11-09)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1beb1-be57-7472-aa3f-3fdb95ed6acf, max-turns 500, Done — 2026-11-09T05:24:08Z

## Notes

Filed 2026-11-09. Sibling: task 020 adds a sequence diagram page and is blocked on Pele task 008 (sequence port); this task is not, since the class port is already on Pele master. Do this one first and establish the component and page pattern 020 will follow.

`RamaniClassDiagram` stays on `PeleRenderer.RenderState`. The org GitHub Packages feed has one `TimeWarp.Pele` version, `1.0.0-beta.1`, created 2026-11-04. Tag `v1.0.0-beta.1` is that release. Pele PR #4 (task 009, `RenderClass`) merged to Pele master on 2026-11-05, and `source/Directory.Build.props` there is still `1.0.0-beta.1`, which is already published, so the class port cannot ship under that version. Publishing `1.0.0-beta.2` is a Pele version-bump pull request, a green master CI run, and `dev release` from the Pele master worktree. This walk does not leave the Ramani claim worktree and does not publish another repository. The class page therefore uses the existing mapping. The `--pele-*` tokens from task 017 theme that SVG the same way they theme a state diagram, because both renderers alias those tokens. No class-diagram SVG snapshot exists under `tests/`; the ledger test asserts substrings, and those strings are unchanged.

`ObjectDiagram` is left out. The task marks it optional, and the page pattern 020 needs is the class page.

## Results

`ClassDiagram` in `timewarp-ramani-blazor` draws a `ClassModelDefinition` through `RamaniClassDiagram.Render`. It pins `--pele-font`, renders the SVG as `MarkupString`, shows a `PeleException` as text, and redraws only when `Definition`, `Options`, or `RenderOptions` is a new reference. The component tests cover the SVG, merged attributes, and the output-limit message.

The demo shell (`DemoShell`) holds the header and the State and Class links. `MainLayout` renders only `@Body`. `/` still lists the machines. `/classes` lists `TaskPhaseModel`, `LedgerModel`, and `RosterModel`. `TaskPhaseModel` is the task, claim, worktree, and pull request behind `TaskPhaseMachine`. Ledger and roster are compiled from the class-model tests. Both pages cache the built definition by name and can show Pele's output-limit message without leaving the page.

`RamaniClassDiagram` still calls `PeleRenderer.RenderState`. The reason is under Notes. The class SVG uses the same `--pele-*` tokens as a state diagram. No class-diagram SVG snapshot exists to update.

`./bin/dev build` succeeded. The only warning is the existing CM004 on `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`. `./bin/dev test` passed 756, failed 0. `ganda repo audit` passes 40, failed 0, skipped 1. `--fix` wrote the ignored `.vscode/settings.json` window title so `vscode-window-icon` passes in this worktree. That file stays untracked (task 010).

Browser check on `http://127.0.0.1:5296` (5295 was already taken by the master worktree's demo). Favicon and hot-reload settings 404s are the only console errors.

- State link and Class link switch routes. On `/` the State link is active. On `/classes` the Class link is active. `DoorMachine` still draws. `LedgerModel` and `RosterModel` draw. The output-limit toggle removes the SVG and shows Pele's limit message, and Show diagram brings the SVG back.
- Light `TaskPhaseModel`: member text `rgb(28, 25, 21)` on the class fill at 15.28:1. Relation lines on the panel at 17.23:1. Box border on the fill at 3.35:1. Class names Task, Claim, Worktree, and PullRequest are in the drawing.
- Dark `TaskPhaseModel`: member text `rgb(243, 236, 223)` on the class fill at 11.27:1. Relation lines on the panel at 13.98:1. Box border on the fill at 3.64:1.
- Dark `TaskPhaseMachine`: edge stroke `rgb(243, 236, 223)`, 34 edge paths (line plus marker).
- At 390px the class page stacks the list above the diagram and the SVG is still there.

### How to validate

Smoke:

```bash
./bin/dev build
./bin/dev test
ganda repo audit
./bin/dev run
```

Open the printed URL. Use Class to open the class models. Select `TaskPhaseModel`, `LedgerModel`, and `RosterModel`. Use Show output-limit error, then Show diagram. Use State and select another machine. Repeat the class page with `prefers-color-scheme: dark`.

Expect:

- Build exits 0. The only warning is the existing CM004 on `abstract-leaf.cs`.
- Tests pass (756 at the time of this change).
- `ganda repo audit` reports failed 0.
- `/` draws the selected machine. `/classes` draws the selected class model, including the task-phase story on `TaskPhaseModel`.
- The output-limit control shows Pele's limit message and the page stays up.
- Class boxes, member text, and relation lines stay readable in light and dark mode.
