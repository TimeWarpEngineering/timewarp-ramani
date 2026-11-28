# Round 1 — merged findings
**Date:** 2026-11-28
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None. See `general.md` for what was checked.

## Duplicates / conflicts

- None.

## Evidence

Each screenshot was opened and judged as a product page (title against content, placement, copy):

- `evidence/sequences.png` — `/sequences` in light mode. The Sequences nav link is selected, the tagline reads "State, class, use case, and sequence diagrams", the list shows PostJournalEntry (selected) and Coverage. The heading `PostJournalEntry` matches the drawing title. The story copy (resolve accounts, record and reply Posted, or reject and note it stays draft) matches the drawn messages, the alt guards, and the "entry stays draft" note. The heading carries the focus outline the other demo pages show after navigation; not new here.
- `evidence/diagram-stage.png` — the stage crop: list, heading, story, and canvas. Layout matches the other `DiagramStage` pages; the output-limit button sits top right.
- `evidence/demo-shell.png` — the Ramani bar with State, Class, Use cases, Sequences, Sequences selected. Byte-identical to `sequences.png`.
- `evidence/imports.png` — the posting page the component renders through the Blazor imports. Byte-identical to `sequences.png`.
- `evidence/tokens.png` — the same page in dark mode. Paper, ink, lifeline boxes, activation bars, alt frame, guard text, and note stay readable on the dark tokens.
- `evidence/sequence-diagram.png` — the SVG alone: actor figure for `client`, typed lifelines labeled `ChartOfAccounts` and `JournalEntry`, the ledger bar ending at Posted and reopening on the else operand for Rejected, and the note.

Also viewed, not on the required list: `evidence/sequences-coverage.png` — Coverage draws create (`child` head on `birth`), the nested callbacks, opt/loop/par/alt/break/critical frames, the neg and ref rectangles, the lost `vanish` to the `outside` gate, the found `appear`, and the destroy cross on `drop`. No story is shown for Coverage, which matches how `DiagramStage` shows a story only for `StoryName`.
