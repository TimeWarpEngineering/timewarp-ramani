# Clean up the class DSL's public surface

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 068

## Checklist

- [ ] **RR-class-dsl-03:** Constructed: an invariant that reads a back-reference is checked against incomplete data.
- [ ] **RR-class-dsl-04:** Constructed: object models compare types by simple name.
- [ ] **RR-class-dsl-06:** A broken invariant is an `Error` that does not reject the model.
- [ ] **RR-class-dsl-08:** Six association overloads exist only for older callers.
- [ ] **RR-class-dsl-10:** Six builders repeat the same `Apply` method.
- [ ] **RR-class-dsl-11:** Some public members and one check have no use.
- [ ] **RR-class-dsl-12:** Documentation drift: three Design regions do not match the code.
- [ ] **RR-class-generator-09:** Constructed: some arguments are read by position when the compiler binds them by name or type.

## What to do

- **Overloads:** delete the six old association overloads and the seven-argument rule. After that, look up arguments by name first, then by position.
- **OM009:** make it a `Warning`, and delete its special case.
- **Unused members:** delete `InstanceName` and `IsConstrained`, and make the validators internal. The test project then needs `InternalsVisibleTo`. Keep the three `Multiplicity` members and `Metaclass.Operation`.
- **Smaller changes:**
  - Use one internal helper for the repeated `Apply` code.
  - Use `ModelTypes.Bare` for the `global::System.` prefix.
  - State the back-reference limit in the validator Design and the glossary.
  - Correct the Design texts.

## Findings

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

### RR-class-dsl-06

- **Where:** `C/object-model-builder.cs:57-63`; `C/object-model-validator.cs:32` and `:444`; `C/conformance-severity.cs`.
- **Fix:** make OM009 a `Warning`. Delete `InvariantId` and the id comparison. Update the assertion in `T/objects/ledger-objects.cs:38`.

### RR-class-dsl-08

- **Where:** `C/class-model-builder.cs:125-186`, beside the three full overloads at `:188-225`.
- **Fix:** delete the six overloads and the generator's seven-argument rule. Write `configure:` in the three places above. Calls with six strings need no change.

### RR-class-dsl-10

- **Where:** `C/class-builder.cs:115-121`, `C/enumeration-builder.cs:53-63`, `C/attribute-builder.cs:31-37`, `C/association-builder.cs:27-37`, `C/association-end-builder.cs:32-38`, `C/generalization-builder.cs:26-36`.
- **Fix:** replace `AssociationBuilder` and `GeneralizationBuilder` with one `StereotypeBuilder`. Move the list and the completed check into a small internal class that the other four use.

### RR-class-dsl-11

- **Fix:** delete the unused members, make the two validators internal, and replace the unreachable exception with a comment in the Design region. Keep the three `Multiplicity` members if RR-class-generator-05 is accepted, because it needs them. For `Metaclass.Operation`, either add `Apply` to the operation builders or remove the value until someone needs it.

### RR-class-dsl-12

- **Fix:** correct the first two. The third is fixed by RR-class-dsl-06.

### RR-class-generator-09

- **Fix:** find each argument by its name first and then by position, in one helper that every read uses. For the seventh argument, treat a lambda that calls `NonNavigable` as `end1`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in task 057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
