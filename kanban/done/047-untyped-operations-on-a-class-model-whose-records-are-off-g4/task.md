# Untyped operations on a class model whose records are off (G4)

## Description

From timewarp-architecture task 587, which evaluated the follow-ups to the Role pilot. Steven approved this on 2026-12-11. Architecture
wants Role's operation signatures to come from its class model. Ramani task 044 shipped the reader and
the records-off opt-out, and deliberately left G4 (untyped operations) out.




**Depends on:** none. Task 044 shipped the reader and the record-emission opt-out and left G4 out
on purpose.

**Scope:**

- `ClassBuilder.Operation(string name, Action<…> configure)` that does not need `IModelRecord`.
  The configure lambda allows `Parameter(name, typeName, multiplicity)` and `Returns(typeName,
  multiplicity)`. It has no `Pre`, `Post`, or `Guarded`. Those need the generated record.
- Legal only when the chain is `.Records(RecordEmission.Off)`. A records-on model keeps
  `Operation<T>`. An untyped operation on a records-on model is a CM diagnostic, so the record
  emitter never has to guess whether `typeName` or multiplicity wins.
- The source-package reader (task 044) reads the new calls. `Parameter.TypeName` is stored as
  written. Pele already prints `name : type [multiplicity]` from that, so the diagram needs no
  new slot.
- A test: a records-off model declares an operation, `Definition()` returns it, and a `Pre` on
  that builder does not exist.

**Out of scope:** emitting C# for the operation. Architecture owns that. Typed conditions on a
domain entity stay out, as the RFC said, until some aggregate has a condition worth generating.


## Goal (implementer restatement)

A class model whose records are off (`.Records(RecordEmission.Off)`) has no generated record, so
today it cannot declare operations: `Operation<T>` needs `T : IModelRecord<T>`. Architecture wants
Role's operation signatures to live in its class model anyway, and emits the C# itself.

Acceptance:

- `ClassBuilder.Operation(name, configure)` takes a lambda over a new builder that has only
  `Parameter(name, typeName, multiplicity)` and `Returns(typeName, multiplicity)`. No `Pre`, `Post`
  or `Guarded` exist on it, so a condition on it does not compile.
- The run-time `ModelOperation` marks such an operation as untyped. On a records-on model,
  `Build()` fails with a new CM diagnostic (CM018). The generator reports the same id and emits no
  record for that model.
- On a records-off model, `Definition()`/`Build()` returns the operation with its parameters and
  return type as written, and the existing operation rules (CM001, CM008, CM009) still apply.
- The Generators.Sources reader reads `Operation("Name", lambda)` with no type argument into a
  `ClassModelOperation` (marked untyped), with `Parameter.TypeName` stored as written.
- Pele's class diagram prints the operation as `Name(p : T [m]) : R [m]` with no new slot.
- Tests: run-time round-trip, CM018 at run time and in the generator, reader round-trip, diagram line.
- Version bumped to the next beta.

## Checklist

- [x] `ClassBuilder.Operation(name, configure)` with `Parameter(name, typeName, multiplicity)` and
      `Returns(typeName, multiplicity)`, and no `Pre`/`Post`/`Guarded`
- [x] Untyped operation on a records-on model is a CM diagnostic
- [x] Source-package reader reads the new calls; `Parameter.TypeName` stored as written
- [x] Pele class diagram prints the operation (`name : type [multiplicity]`)
- [x] Tests: records-off model with an operation round-trips through `Definition()`; records-on
      model reports the diagnostic
- [x] Version bump for the next beta so architecture can pin it

## Results

A class model whose records are off can now declare operations. `ClassBuilder.Operation(name,
configure)` takes a lambda over the new `OperationSignatureBuilder`, which has only
`Parameter(name, typeName, multiplicity)` and `Returns(typeName, multiplicity)`, so `Pre`, `Post`
and `Guarded` do not compile on it. The operation is a `ModelOperation` with the new `IsUntyped`
flag, and its types are stored as written. An untyped operation on a model whose records are on is
the new CM018, reported by `DefinitionValidator` (so `Build()` throws) and by the generator, which
then emits nothing for that model. The `Generators.Sources` reader reads `Operation("Name",
lambda)` with no type argument into a `ClassModelOperation` with `IsUntyped` true (a `Pre`, `Post`
or `Guarded` inside it is CM010). Pele's class diagram prints the operation with no change, for
example `Rename(name : string [1], reason : string? [0..1])`. The Sources readme documents the
form. Version is `1.0.0-beta.30` so architecture can pin it. Emitting C# for the operation stays
with architecture.

### Gates

- `./bin/dev build`: succeeded, 0 errors (existing TW0007/TWA0053 warnings only).
- The test project is one Jaribu test project, not standalone runfiles (`JARIBU_MULTI` is set in
  the csproj and no file has a `#if !JARIBU_MULTI` guard), and `./bin/dev test` takes no file
  argument. I ran the built test executable once per affected class with `--filter-class`:
  - `tests/timewarp-ramani-classes-tests/builder/untyped-operation.cs` (`UntypedOperation_Given_`): 7/7 passed
  - `tests/timewarp-ramani-classes-tests/conformance/untyped-operations.cs` (`UntypedOperations_Given_`, with the generator class below): 7/7 passed
  - `tests/timewarp-ramani-classes-tests/generator/class-model-generator.untyped-operations.cs` (`ClassModelGeneratorUntypedOperations_Given_`): 5/5 passed
  - `tests/timewarp-ramani-classes-tests/pele/operations-compartment.cs` (`OperationsCompartment_Given_`): 3/3 passed
  - Covering classes for the edited production code: `Operations_Given_` 38/38, `RecordEmission_Given_` 10/10,
    `ClassModelGeneratorRecordEmission_Given_` 6/6, `ClassModelGeneratorOperations` 15/15,
    `ClassModelReaderSources_Given_` 2/2, `ClassModelGeneratorDiagnostics` 17/17: all passed.
- `./bin/dev deps check`: not run, no package reference changed.

- Audit fix pass (analyzer-suppressions): the CM018 suppression in
  `tests/timewarp-ramani-classes-tests/.editorconfig` is removed. The records-on fixture in
  `conformance/untyped-operations.cs` is now split into statements, so it is a run-time definition
  the generator ignores and `Build()`'s throw is the test. The generator's CM018 report stays covered by
  `generator/class-model-generator.untyped-operations.cs`.
  - `./bin/dev build`: succeeded, 0 errors (no CM018 raised on the test project).
  - `tests/timewarp-ramani-classes-tests/conformance/untyped-operations.cs` (`--filter-class UntypedOperations_Given_`): 7/7 passed

### How to validate

Smoke: `./bin/dev build`, then
`tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-class UntypedOperation`
and `--filter-class OperationsCompartment_Given_`.

Expect: all tests pass. `UntypedRolesModel.Definition()` returns `Role` with the untyped `Rename`
and `Grants` operations. `OperationSignatureBuilder` exposes only `Parameter` and `Returns`. A
records-on model with an untyped operation throws `CM018: operation 'Gizmo.Rename' is untyped, ...`
at `Build()`, and the generator reports CM018 and emits no source. The class diagram shows
`Rename(name : string [1], reason : string? [0..1])` and `Grants() : RoleKind [0..*]`.

### Review

Round 1, effort 2, roster general (one reviewer). The restatement matches the original task. No findings. Disposition: clean.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8f03fb51-8574-40a1-9592-96543b32ef54, max-turns 500, Done — 2026-12-11T03:32:12Z
- Review oracle: general (grok), session 01a26328-9bb2-78d1-a5c9-d3c55baab792, effort 2, round 1, disposition clean — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26328-9bb2-78d1-a5c9-d3c55baab792, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T03:38:48Z

## Review

- Round 1: Done
