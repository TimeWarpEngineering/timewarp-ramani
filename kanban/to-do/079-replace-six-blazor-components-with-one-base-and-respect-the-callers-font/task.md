# Replace six Blazor components with one base, and respect the caller's font

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-diagrams-02:** Constructed: The Blazor components ignore the caller's font.
- [ ] **RR-diagrams-09:** Six Blazor components are the same component.
- [ ] **RR-hosts-10:** The demo writes the same class and page code six times.

## What to do

- **Change:** one generic base component. Then set `--pele-font` in that one place from the caller's font.
- **Demo:** add the object and package diagrams to the stage CSS.
- **Order:** this does not have to wait for question 4, unless you plan to delete the package.

## Findings

### RR-diagrams-02

- **Where:** `B/StateMachineDiagram.razor:20` and `:70-73`, and the same lines in the other five components.
- **Fix:** set `--pele-font` to `RenderOptions.FontFamily` when the caller gives one.

### RR-diagrams-09

- **Where:** `B/ClassDiagram.razor`, `ObjectDiagram.razor`, `PackageDiagram.razor`, `SequenceDiagram.razor`, `StateMachineDiagram.razor`, `UseCaseDiagram.razor` (543 lines).
- **Fix:** one abstract base component with two type parameters. It holds the parameters, the redraw check, the error text and the wrapper. Each component then gives its name and its `Render` call.

### RR-hosts-10

- **Where:** `samples/ramani-blazor-demo/demo-class-models.cs`, `demo-interactions.cs`, `demo-machines.cs`, `demo-object-models.cs`, `demo-package-models.cs`, `demo-use-case-models.cs`; and the six files in `components/pages/`.
- **Fix:** one generic record for the six classes, and move the shared page code into `DiagramStage`. In the CSS, one shared class on all six diagram components would replace the list of names.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T21 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
