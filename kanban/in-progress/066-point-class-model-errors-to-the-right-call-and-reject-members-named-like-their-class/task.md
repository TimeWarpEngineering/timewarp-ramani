# Point class model errors to the right call, and reject members named like their class

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-class-generator-01:** A role or attribute named like its own class passes validation, and the generated record does not compile.
- [ ] **RR-class-generator-02:** Diagnostics for a call point to the start of the chain, not to the call.

## What to do

- **Location:** start it at the method name, as `CallLocation` does in the machine reader.
- **CM007:** report it in both validators for a member named like its class, and for the names every record has. Correct a text fixture only when the new rule makes it fail.
- **Done when:** a test checks the reported line, and a test covers each reserved name.

## Findings

### RR-class-generator-01

- **Where:** `S/validators/generator-model-validator.cs:56-95` (the member check never compares a member with the class name); `G/emitters/class-model-emitter.cs:136-153`. The run-time rule has the same gap (`C/definition-validator.cs:119-170`).
- **Fix:** report CM007 for a member with its class's name, and say in the message that a role belongs to the class beside it. Add the duplicate literal check and the reserved names. Make the same change in `DefinitionValidator`. Correct the 14 fixtures.

### RR-class-generator-02

- **Where:** `S/models/location-info.cs:9`, called with the whole invocation in `S/interpreter/class-model-interpreter.cs:116`, `:163`, `:247` and `:453`, `S/interpreter/profile-interpreter.cs:102`, and `S/interpreter/operation-interpreter.cs:281`.
- **Fix:** start the location at the method name. The state machine reader already does this in `CallLocation` (`source/timewarp-ramani-generators/interpreter/machine-interpreter.cs:372-376`). Where one argument is wrong, point to that argument. Locations for the other rules are a second step.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
