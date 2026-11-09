# Round 1 — general
**Date:** 2026-11-09
**Scope reviewed:** branch vs master merge-base, product commit 519f353 (23 files, +685/−60)

## Summary

The change adds `ClassDiagram` beside `StateMachineDiagram`, a `/classes` demo page with `TaskPhaseModel`, `LedgerModel`, and `RosterModel`, and moves the header into a `DemoShell` component so `MainLayout` renders only `@Body`. `ClassDiagram` matches `StateMachineDiagram` line for line: same parameters, `--pele-font` pin, `MarkupString`, `PeleException` message, and redraw only on reference change. Its three component tests mirror the state ones. `TaskPhaseModel` uses the same nine phase names as `TaskPhase` in `tests/timewarp-ramani-tests/examples/task-phase-machine.cs`, and its builder calls match the `Association` and `Composition` signatures. Ledger and roster are linked from the class-model tests, not copied. I re-ran `./bin/dev build`, which succeeded with only the existing CM004 warning, and `./bin/dev test`, which passed 756 and failed 0.

The Pele 1.0.0-beta.2 bump and the `RenderClass` switch are deferred, and the reason is under Notes. The task allows that ("If the state-renderer workaround must stay for some reason, record why under Notes"). The restatement matches the task, so this is not a misread. I found no correctness bugs. The findings below are about the page pattern task 020 will copy and about tracking the deferred work.

## Issues

### Issue 1 — Severity: suggestion
- File: samples/ramani-blazor-demo/components/pages/ClassModels.razor:1
- Description: `ClassModels.razor` repeats `Home.razor` almost exactly: the same `@code` (selection, output-limit toggle, `ErrorBoundary` recover, definition cache), the same markup, and a `ClassModels.razor.css` that matches `Home.razor.css` except for the two `::deep .ramani-*-diagram` selectors (checked with `diff`). The task says this page sets "the component and page pattern 020 will follow", so task 020 will make a third copy. Any later fix to the picker, focus styles, or the 800px breakpoint will then need the same edit in three places.
- Suggestion: Pull the shared parts into one demo component, for example a `DiagramPicker` / `DiagramStage` with the list, toolbar, notes, and canvas, which takes the diagram as a `RenderFragment`, and put the CSS in that component's `.razor.css`. Then each page keeps only its model list and the diagram component it uses. If extraction should wait for the third page, say that in task 020 (to-do) so its implementer extracts the pattern instead of copying it.
- Status: open

### Issue 2 — Severity: suggestion
- File: kanban/in-progress/021-add-a-uml-class-diagram-page-to-the-blazor-demo-app/task.md:40
- Description: Two checklist items stay unchecked: the Pele 1.0.0-beta.2 bump and the `RamaniClassDiagram` → `RenderClass` switch. Notes explains why, but no follow-up task tracks the work. Grep over `kanban/` finds `RenderClass` only in this task. The task offered "a Pele-side bump task if you prefer". Once 021 moves to done, the only record that the class page still uses the state-renderer workaround is a Notes paragraph in a done task.
- Suggestion: File the follow-up with `ganda kanban create` in Ramani: consume Pele ≥ 1.0.0-beta.2, switch `RamaniClassDiagram` to `RenderClass`, and refresh the snapshots and the class-page legibility check. It can depend on a Pele-side release task. Put its id in Notes, and mark the two checklist items as deferred to that id so the checklist does not read as unfinished.
- Status: open

### Issue 3 — Severity: nit
- File: samples/ramani-blazor-demo/components/pages/Home.razor:60
- Description: Home's markup is wrapped in `<DemoShell>` but not re-indented. `ClassModels.razor` indents the same wrapper, so the two sibling pages are formatted differently.
- Suggestion: Indent the `Home.razor` body one level inside `<DemoShell>`, or fold this into the extraction in Issue 1.
- Status: open
