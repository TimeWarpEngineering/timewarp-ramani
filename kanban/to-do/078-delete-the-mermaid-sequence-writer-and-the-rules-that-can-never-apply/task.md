# Delete the Mermaid sequence writer and the rules that can never apply

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-uml-dsls-07:** Constructed: The public `Validate` reports a false IN008 for an interaction with collaborators.
- [ ] **RR-uml-dsls-08:** The Mermaid sequence writer has no user, and repeats the Pele writer.
- [ ] **RR-uml-dsls-10:** Some rules, properties and guards can never have an effect.
- [ ] **RR-uml-dsls-16:** Documentation drift: three Design regions do not match the code.

## What to do

- **First step:** move the activation tests to the Pele writer. Then delete `SequenceDiagram`.
- **Also delete:** IN005, and the unused severities in Interactions and Packages. Use cases keep theirs.
- **Smaller changes:** add collaborators to the default catalog of `Validate`, and correct the `break` comment.

## Findings

### RR-uml-dsls-07

- **Where:** `I/definition-validator.cs:27-40`.
- **Fix:** make the three `Validate` methods internal and remove the default catalog. The test projects already have access to internals. The two org tests drop that line.

### RR-uml-dsls-08

- **Where:** `I/sequence-diagram.cs` (494 lines); `IPELE/sequence-diagram-writer.cs` and `sequence-diagram-writer.bars.cs`.
- **Fix:** delete `SequenceDiagram`, its fixtures and its tests, and update the glossary entry "Execution specification". The activation tests check useful rules, so move them to the Pele writer first.

### RR-uml-dsls-10

- **Fix:** delete them. `UseCases` has a warning rule (UC008), so its severity and `Diagnostics` stay.

### RR-uml-dsls-16

- **Fix:** correct the first two. The third is corrected together with RR-uml-dsls-01.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T20 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
