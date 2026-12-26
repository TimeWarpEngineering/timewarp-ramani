# Test that the static readers keep up with the builders and the other writers

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 064

## Checklist

- [ ] **RR-static-readers-07:** Three writers hold the same state diagram mapping, and no test compares the static one.
- [ ] **RR-static-readers-08:** Nothing checks that the replay tables cover every builder method.

## What to do

- **First test:** compare the state diagram statements of the three writers, with behavior text left out.
- **Second test:** use reflection to check that every public builder method has a case in the replay tables, except `Build`.

## Findings

### RR-static-readers-07

- **Where:** `R/machines/machine-pele-writer.cs` (378 lines); `source/timewarp-ramani-pele/statement-writer*.cs`; `GEN/emitters/mermaid-emitter*.cs`.
- **Fix:** a test that draws the example machines from source and from the built definition, and compares the statements. Behavior text differs by design, so pass the same text through `DescribeBehavior` or leave labels out.

### RR-static-readers-08

- **Where:** `R/replay/interaction-replay.cs:36-108`; `R/replay/use-case-replay.cs:30-53`; `R/replay/package-replay.cs:31-55`.
- **Fix:** a test that lists the public methods of the seven builder types and checks that each name has a case. Reflection is fine in a test.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T7 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
