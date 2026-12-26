# Replace strings with types in the class generator, and delete its unused sort

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 067

## Checklist

- [ ] **RR-class-generator-05:** A multiplicity stays a string, and five places parse it.
- [ ] **RR-class-generator-06:** The emitter sorts classes and guards against cycles for no effect.
- [ ] **RR-class-generator-07:** Closed sets of values are held as strings.
- [ ] **RR-class-generator-10:** Constructed: pasted conditions and unqualified type names can fail to compile in the generated file.
- [ ] **RR-class-generator-11:** Any change that moves a chain re-emits every model, and the readme says otherwise.

## What to do

- **Multiplicity:** parse it once and keep the bounds, with the original text for messages. Do not make `IsSingle` follow `IsOptional`, because `1` is single but not optional.
- **Types:** keep the descriptor in `DiagnosticInfo`, and use enums for the two kinds.
- **Smaller changes:** delete `Order` and `Visit`, add `global::` to the three run-time names, and correct the caching claim in the readme.

## Findings

### RR-class-generator-05

- **Fix:** parse once in the interpreter and store the bounds in the model, with `IsCollection` and `IsOptional` on that type. Keep the original text for messages. This removes about 110 lines here and the consumer's copy.

### RR-class-generator-06

- **Where:** `G/emitters/class-model-emitter.cs:446-493` (`Order`, `Visit`); the `seen` sets at `:277-354`.
- **Fix:** delete `Order` and `Visit` and emit the classes in model order. Keep one shared walk with one guard.

### RR-class-generator-07

- **Fix:** keep the descriptor in `DiagnosticInfo`, so the switch goes away and `HasError` reads its severity. The state machine generator already reads severity from its descriptors (`RamaniDiagnostics.SeverityOf`). Use enums for the two kinds, as `ClassModelRecordEmission` does.

### RR-class-generator-10

- **Fix:** write fully qualified names for the types and static members a condition uses, or report CM010 for a name the generated file cannot see. Add `global::` to the three names.

### RR-class-generator-11

- **Where:** `S/models/class-model-model.cs` (`LocationInfo` in the model and in each stereotype and member path); `G/class-model-generator.cs:47-60`.
- **Fix:** correct the readme. If the measurement shows a cost, emit from a per-model step that leaves out locations.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T10 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
