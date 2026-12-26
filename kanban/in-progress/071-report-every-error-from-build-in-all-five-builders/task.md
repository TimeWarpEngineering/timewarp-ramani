# Report every error from `Build()`, in all five builders

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-class-dsl-07:** `Build()` finds every error and reports only the first.
- [ ] **RR-uml-dsls-14:** Small types and helpers are copied into each package.

## What to do

- **Change:** put every error message in the exception, one per line.
- **Also:** link one internal file with the ASCII identifier check into the interaction, use case and package projects. `csharp-names.cs` is not a replacement, because it rejects C# keywords.
- **Done when:** a model with two errors reports both, in each builder.

## Findings

### RR-class-dsl-07

- **Where:** `C/class-model-builder.cs:254-268`; `C/object-model-builder.cs:56-63`.
- **Fix:** put every error message in the exception, one per line, through one helper that both builders use.

### RR-uml-dsls-14

- **Where:** `I/interaction-builder.cs:371`; `U/use-case-model-builder.cs:200`; `P/package-model-builder.cs:135`.
- **Fix:** link one internal source file with the ASCII check into the three projects. The four public diagnostic records stay where they are.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T13 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
