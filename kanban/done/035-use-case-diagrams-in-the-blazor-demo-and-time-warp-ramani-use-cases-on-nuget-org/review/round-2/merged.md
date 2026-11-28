# Round 2 — merged findings
**Date:** 2026-11-28
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: samples/ramani-blazor-demo/ramani-blazor-demo.csproj:53
- Description: `LedgerUseCases` shipped as public API in `TimeWarp.Ramani.UseCases`.
- Source: general (round 1)
- Disposition notes: 44ae3db renames the file back to `tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs` and link-compiles it into the demo like the class examples. The pack record shows the type is no longer in the package DLL. Verified in round 2.

### M2 — Severity: nit — Status: fixed
- File: tools/dev-cli/endpoints/pack-command.cs:8
- Description: Design comment counted "two" public nupkgs.
- Source: general (round 1)
- Disposition notes: Now "The public nupkgs are checked…". Verified in round 2.

### M3 — Severity: nit — Status: fixed
- File: kanban/…/task.md `### How to validate`
- Description: No `./bin/dev pack` run recorded for the public nupkg check change.
- Source: general (round 1)
- Disposition notes: Fix-pass gates record `./bin/dev pack` (`Packed set verified`, UseCases nupkg passes the check); How to validate adds `./bin/dev pack`. Verified in round 2.

No new findings on the fix delta.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Each screenshot was opened and judged as a product page (title against content, placement, copy):

- `evidence/use-cases.png` — `/use-cases`, light, 1280 wide. Bar tag "State, class, and use case diagrams" and the selected "Use cases" link match the page. The heading "LedgerUseCases" matches the only (selected) list item; the story text describes what the diagram draws (post, reverse «include», close «extend», auditor generalizes read-only user and inherits View Ledger). Output-limit button top right. The `UseCases.razor` comment edit in this round changes nothing visible, and the recorded recapture says the bytes did not change.
- `evidence/use-case-diagram.png` — SVG alone. Three actors outside the `Ledger` boundary, four use cases inside, labeled «include» and «extend» dashed edges, hollow-triangle generalization, two notes. Readable; the condition note's "point:" runs to its right edge (Pele layout, pre-existing, not in this delta).
- `evidence/tokens.png` — same page, dark. Ink, paper, boundary fill, note fill, edges, and label backgrounds follow the `--pele-*` tokens; all labels readable.
- `evidence/diagram-stage.png` — stage crop: model list, heading, story, drawing aligned; nothing clipped.
- `evidence/demo-shell.png` — shell at 1440 wide with nav State, Class, Use cases and Use cases selected; the stage fills the content column.
- `evidence/imports.png` — the same page through the `_Imports.razor` usings; identical to `demo-shell.png`, confirming the page renders.

## Gates

No build, test, pack, audit, or hook was run by the reviewer. The fix-pass record in `## Results` (build 0 errors, usecases tests 45/45, `./bin/dev pack` verified, audit exit 0) covers the delta.
