# Record who the Blazor package is for, and delete the overlay

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 079

## Decisions

- The intended user of the Blazor package is written down. The overlay of observed package edges is deleted, unless the search shows that the page of Muundo uses it.

## Checklist

- [ ] **RR-diagrams-05:** A machine drawn at run time hides every guard and behavior.
- [ ] **RR-diagrams-10:** Evidence gap: only the demo uses the Blazor package, and nothing uses the observed overlay.
- [ ] **RR-hosts-10:** The demo writes the same class and page code six times.

## What to do

- **Either way:** write the intended user in a Design region.
- **Overlay:** delete it, unless Muundo's page will use it.
- **Run-time labels:** if a product draws machines at run time, let the generator emit the label table. If not, remove that path.
- **Demo:** if the package stays, move the repeated page code into `DiagramStage`.

## Findings

### RR-diagrams-05

- **Where:** `SPELE/ramani-diagram-options.cs:6-12`; `SPELE/statement-writer.text.cs:168-178`.
- **Fix:** let the generator emit the label table, and make it the default for `DescribeBehavior`. If only the demo needs run-time drawings, the smaller choice is to drop this path (RR-diagrams-10).

### RR-diagrams-10

- **Where:** `B/`; `SPELE/`; `PPELE/ramani-package-diagram.cs:30-40` and `:50-57`; `PPELE/package-diagram-writer.cs:109-144`; `source/timewarp-ramani-roslyn/readings/package-model-reading.cs:42-46`.
- **Fix:** - Record the intended user of `TimeWarp.Ramani.Blazor` in a Design region. Until there is one, limit work on it to deletions and RR-diagrams-09.
  - Use the overlay or delete it. It would suit the Muundo page in DevTools, because it shows the rules and the broken edges in one drawing.

### RR-hosts-10

- **Where:** `samples/ramani-blazor-demo/demo-class-models.cs`, `demo-interactions.cs`, `demo-machines.cs`, `demo-object-models.cs`, `demo-package-models.cs`, `demo-use-case-models.cs`; and the six files in `components/pages/`.
- **Fix:** one generic record for the six classes, and move the shared page code into `DiagramStage`. In the CSS, one shared class on all six diagram components would replace the list of names.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T36 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
