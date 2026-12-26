# Record who the generated class records are for

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 069

## Decisions

- The generated class records and object models stay, and their intended use is written down. Until there is a user, only the small fixes are made.

## Checklist

- [ ] **RR-class-generator-08:** Evidence gap: no org product uses the generated records yet.
- [ ] **RR-class-generator-10:** Constructed: pasted conditions and unqualified type names can fail to compile in the generated file.
- [ ] **RR-class-dsl-03:** Constructed: an invariant that reads a back-reference is checked against incomplete data.
- [ ] **RR-class-dsl-04:** Constructed: object models compare types by simple name.

## What to do

- **Either way:** write the intended use in the Design of `class-model-generator.cs`.
- **Only with a user:**
  - Report CM010 for a name that the generated file cannot see.
  - Refuse an invariant that reads a back-reference.
  - Let a record name its model.

## Findings

### RR-class-generator-08

- **Where:** `G/emitters/` (605 lines), and in the `class-dsl` boundary the object models, typed operations and contract guard that need a generated record.
- **Fix:** the owner answers, and the answer goes in the Design region of `class-model-generator.cs`. This review does not propose deleting the emitters.

### RR-class-generator-10

- **Fix:** write fully qualified names for the types and static members a condition uses, or report CM010 for a name the generated file cannot see. Add `global::` to the three names.

### RR-class-dsl-03

- **Where:** `C/object-model-validator.cs:436-447`; `C/object-materializer.cs:59-65`; `C/instance-reader.cs:77-80`.
- **Fix:** report it at the model. The generator already checks which members a condition reads (CM012), and it can refuse an invariant that goes through a back-reference to a collection. As a first step, state the limit in the validator's Design and in the glossary entry for Shell.

### RR-class-dsl-04

- **Where:** `C/object-model-validator.cs:231-245`; `C/object-model-builder.cs:77-86`; `C/class-builder.cs:184`.

| Trigger (constructed) | What happens |
|---------|--------------|
| An attribute of type `global::System.DateOnly`, an interface, or a nested type written `Outer.Inner` | A correct value fails OM004. Only the short name and the full runtime name of the type and its base types are compared |
| A value whose type has the right short name but another namespace | OM004 passes. Building the record then throws `InvalidCastException` |
| `Instance<T>` with a record from another model that has a class of the same name | OM001 passes. Attributes the two classes do not share read as null, even when they are required |
- **Fix:** let `IModelRecord` also name its model, and compare it in `Instance<T>` and `Operation<T>`. For attribute values, the generated record knows the real type. A typed check emitted there would replace the name table. As a smaller step, use `ModelTypes.Bare` for the `global::System.` prefix, as CM009 does.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.
- Do only the part under "Either way".

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T34 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
