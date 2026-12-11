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


## Checklist

- [ ] `ClassBuilder.Operation(name, configure)` with `Parameter(name, typeName, multiplicity)` and
      `Returns(typeName, multiplicity)`, and no `Pre`/`Post`/`Guarded`
- [ ] Untyped operation on a records-on model is a CM diagnostic
- [ ] Source-package reader reads the new calls; `Parameter.TypeName` stored as written
- [ ] Pele class diagram prints the operation (`name : type [multiplicity]`)
- [ ] Tests: records-off model with an operation round-trips through `Definition()`; records-on
      model reports the diagnostic
- [ ] Version bump for the next beta so architecture can pin it
