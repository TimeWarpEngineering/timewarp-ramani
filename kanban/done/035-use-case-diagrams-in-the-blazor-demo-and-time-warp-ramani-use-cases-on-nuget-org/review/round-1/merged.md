# Round 1 — merged findings
**Date:** 2026-11-28
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-usecases/examples/ledger-use-cases.cs:14
- Description: The ledger example moved into the `TimeWarp.Ramani.UseCases` library, so `TimeWarp.Ramani.UseCases.Examples.LedgerUseCases` ships as public API in the package's first nuget.org release. The repo's existing pattern keeps examples in the test project and link-compiles them into the demo (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj:45`, class examples).
- Suggestion: Move the file back to `tests/timewarp-ramani-usecases-tests/examples/`, link-compile it into the demo with `<Compile Include=… Link=…>` like `ledger-model.cs`, keep the namespace, and update the Results line and the `demo-use-case-models.cs` Design region.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: tools/dev-cli/endpoints/pack-command.cs:8
- Description: Design comment still says "The two public nupkgs"; there are three.
- Suggestion: Drop the count or say three.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: kanban/…/task.md `### How to validate`
- Description: The public nupkg check change (no generator DLL for UseCases) runs only in `dev pack`, and no pack run is recorded.
- Suggestion: Run `./bin/dev pack` once, record that `TimeWarp.Ramani.UseCases` passes the public nupkg check, and add it to How to validate.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Each screenshot was opened and judged as a product page (title against content, placement, copy):

- `evidence/use-cases.png` — `/use-cases`, light. Bar tag "State, class, and use case diagrams" and the selected "Use cases" link match the page. Heading "LedgerUseCases" matches the only list item; the story copy describes exactly what the diagram draws (post, reverse ⟶ include, close ⟶ extend, auditor ⟶ read-only user generalization). The diagram sits in the stage under the story; the output-limit button is top right like the other pages.
- `evidence/use-case-diagram.png` — the SVG alone. Three actors outside the `Ledger` boundary, four use cases inside, «include» and «extend» dashed edges with labels, the hollow-triangle generalization, and the two notes (extension points, extend condition). Labels are readable; the condition note's text sits close to its right edge (capture font, not the pinned Arial).
- `evidence/tokens.png` — `/use-cases`, dark. Ink, paper, boundary fill, note fill, and edge colors all flip through the `--pele-*` tokens; every label stays readable and the «include»/«extend» label backgrounds follow the dark panel.
- `evidence/diagram-stage.png` — the stage crop: model list, heading, story, and drawing line up; nothing clipped.
- `evidence/demo-shell.png` — the shell on `/use-cases` with the third nav link selected; nav order State, Class, Use cases.
- `evidence/imports.png` — the same page rendered through the new `_Imports.razor` usings; byte-identical to `demo-shell.png` (same size, same content), so it adds no separate information but confirms the page builds and renders.

Not named by the prompt and not judged separately: `evidence/use-cases-dark.png` (tokens.png covers dark mode).

## Gates

No build, test, audit, or hook was run by the reviewer. Recorded gates in `## Results`: `./bin/dev build` passed; usecases tests 45/45 and pele tests 33/33 run from the built executables; `ganda repo audit` exit 0 after the Nuru pin bump. M3 covers the one change those gates do not exercise.
