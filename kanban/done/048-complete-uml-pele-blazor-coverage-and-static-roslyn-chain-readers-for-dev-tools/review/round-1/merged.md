# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

None. One reviewer.

## Evidence

Each file was opened and judged as a product page (nav title against the drawing, placement in the demo shell, and the story copy). `imports.png` and `object-diagram.png` are the same bytes. `objects.png` is a separate capture of that same Object page. `packages.png` and `package-diagram.png` are separate captures of the same Packages page.

- `evidence/imports.png` — `/objects`. Nav **Object** is selected. The heading **Balanced** matches the selected list item. The story (a journal entry that debits 100 EUR and credits 50 USD at rate 2, with instances and links) matches the drawing: `je-1` debit amount `eur-100` and rate 1, credit amount `usd-credit` and rate 2, money instances 100 EUR and 50 USD, and the composition, account, period, and aggregation links. Placement is the same shell as the State page: list, title, story, diagram, and the output-limit control. The capture is the rendered page, so it does not show `_Imports.razor`; the page itself is coherent.
- `evidence/demo-shell.png` — `/`. Nav **State** is selected. The tagline names state, class, object, package, use case, and sequence diagrams, and the nav lists State, Class, Object, Packages, Use cases, and Sequences in that order. The drawing is the task-phase machine (Backlog, ToDo, Claimed, InProgress, and the later columns). The story about moving a task through its columns matches that machine. Placement is the demo shell.
- `evidence/objects.png` — `/objects`, same page as `imports.png`. **Object** / **Balanced**, the journal-entry story, and the ledger object diagram agree. Placement matches the shell.
- `evidence/packages.png` — `/packages`. Nav **Packages** is selected. The heading **layered-application** matches the selected item; **plugin-host** is the other list item. The story matches the model and the drawing: Domain has no outgoing dependency, Application depends on Domain, Infrastructure and the Features group depend on Application and Domain, Features is marked «isolated», and Orders, Billing, and Shipping have no edge between them. Placement matches the shell.
- `evidence/object-diagram.png` — same file as `imports.png`. Same Object page judgment: the `ObjectDiagram` drawing of the Balanced ledger is what the page shows, and the title, story, and diagram agree.
- `evidence/package-diagram.png` — `/packages`, same page as `packages.png`. **Packages** / **layered-application**, the dependency story, the «isolated» Features group, and the dashed dependency arrows agree. The canvas has more empty space on the right than `packages.png`; the diagram and copy are the same.

A suspected miss of the Infrastructure→Domain and Features→Domain arrows (the image read named only three curves) was checked with one command, not a repo build or test run: `dotnet run --project /tmp/edge-check/edge-check.csproj`, which called `RamaniPackageDiagram.ToPackageDiagram` and `Render` on the layered-application model. The model has all five dependency edges, and the SVG contains `pele-edge` marks. The page copy is accurate. No finding.
