# Use those in the diagram adapters, and delete the copies

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-pele#086

This waits for the next release of `TimeWarp.Pele` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-diagrams-01:** Constructed: Guards, notes and titles are drawn as markup, so some text disappears.
- [ ] **RR-diagrams-04:** Constructed: Two signals with the same name and namespace get the same label.
- [ ] **RR-diagrams-06:** The diagrams have no accessible name.
- [ ] **RR-diagrams-07:** The font pin is copied into seven places, and belongs in Pele.
- [ ] **RR-diagrams-08:** Pele's rules for text and ids are copied into each project, and the copies differ.
- [ ] **RR-diagrams-11:** Some guards can never be false, and would hide an error if they were.
- [ ] **RR-diagrams-12:** Documentation drift: comments cite tasks of another repository and a test that does not exist.

## What to do

- **Change:** delete the font, text and id copies here, and set the accessible name to the model name. The machine generator keeps its own copy, because it cannot reference Pele.
- **Fixes:** escape guards, notes and titles. Include the containing type in signal labels.
- **Cleanup:** delete the guards that can never be false, and correct the comments that cite another repository's tasks.

## Findings

### RR-diagrams-01

- **Where:** `IPELE/sequence-diagram-writer.cs:269`, `:329` and `:412`, and its Design at `:20`; `UPELE/use-case-diagram-writer.cs:41`; `PPELE/package-diagram-writer.cs:45`.
- **Fix:** escape guards, notes and titles before they go to Pele. RR-diagrams-08 gives the better place for the escape method.

### RR-diagrams-04

- **Where:** `SPELE/statement-writer.text.cs:180` and `:207`.
- **Fix:** include the containing types in `QualifiedType`.

### RR-diagrams-06

- **Where:** all six `Ramani*Diagram` classes; `B/*.razor`, the wrapper `div`; `PELE/svg/root.cs`.
- **Fix:** set `AccTitle` to the model name in each adapter. Pele writes it with the fixed id `pele-title`, so two diagrams on one page would share an id. Change Pele to write `aria-label`, which needs no id.

### RR-diagrams-07

- **Where:** `PinFont` and `FontFamily` in `SPELE/ramani-state-diagram.cs:64`, `CPELE/ramani-class-diagram.cs:47`, `IPELE/ramani-sequence-diagram.cs:43`, `UPELE/ramani-use-case-diagram.cs:42` and `PPELE/ramani-package-diagram.cs:59`; `source/timewarp-ramani-roslyn/pele-text.cs`; `source/timewarp-muundo-pele/observed-package-diagram.cs` in timewarp-muundo.
- **Fix:** in Pele, use the Arial family as the default when no measurer is given. All seven copies can then be deleted. If Pele must keep its default, make `RenderOptions` a record, so each copy is one `with` expression.

### RR-diagrams-08

- **Where:** `SPELE/statement-writer.text.cs:30`, `CPELE/pele-statements.cs:23` and `source/timewarp-ramani-roslyn/pele-text.cs` for text; `SPELE/statement-writer.cs:71` with `statement-writer.ids.cs:66-99`, and `CPELE/pele-ids.cs`, for ids.
- **Fix:** add two public methods to Pele: one that turns plain text into label text, and one that makes a safe state id. Delete the copies here. The generator keeps its own, because it cannot reference Pele.

### RR-diagrams-11

- **Fix:** delete the guards. A broken model then throws.

### RR-diagrams-12

- **Fix:** correct the texts. Name the source repository with the old task numbers, or state the reason and remove the number.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T23 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
