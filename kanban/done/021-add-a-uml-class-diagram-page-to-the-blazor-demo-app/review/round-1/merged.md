# Round 1 — merged findings
**Date:** 2026-11-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: samples/ramani-blazor-demo/components/pages/ClassModels.razor:1 (and `ClassModels.razor.css`)
- Description: The class page repeats the Home page's code, markup, and CSS. The CSS differs only in two `::deep` selectors. Task 020 is meant to follow this pattern and would add a third copy.
- Suggestion: Extract a shared picker/stage component with its own `.razor.css` that takes the diagram as a `RenderFragment`. If extraction should wait, record in task 020 that its implementer extracts the pattern instead of copying it.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: kanban/in-progress/021-add-a-uml-class-diagram-page-to-the-blazor-demo-app/task.md:40
- Description: The Pele beta.2 bump and the `RenderClass` switch are deferred, and no follow-up task tracks them. Two checklist items stay unchecked.
- Suggestion: `ganda kanban create` a Ramani follow-up for the Pele ≥ beta.2 bump, `RenderClass`, and the snapshots. Put its id in Notes and mark both checklist items as deferred to it.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: samples/ramani-blazor-demo/components/pages/Home.razor:60
- Description: The body inside `<DemoShell>` is not re-indented. ClassModels.razor indents the same wrapper.
- Suggestion: Re-indent the body, or fold the fix into M1.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. A single reviewer found the three issues independently.
