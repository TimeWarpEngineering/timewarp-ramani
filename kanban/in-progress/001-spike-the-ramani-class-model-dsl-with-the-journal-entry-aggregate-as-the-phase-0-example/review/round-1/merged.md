# Round 1 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 3 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-ramani-classes/class-model-builder.cs:191 (also class-builder.cs:106, enumeration-builder.cs:75)
- Description: `ClassModelDefinition` is not immutable. It shares the builder's live lists, and `ModelClass` and `ModelEnumeration` share the nested builders' lists. `Attribute`, `Invariant` and `Literal` still work after `Done`. Mutating after `Build` changes the returned definition and skips validation (probe: an ill-formed `2..1` attribute and a `nonsense` attribute both reached a built definition).
- Suggestion: Snapshot every list when the model is built. Make the nested builders throw once they are completed. Add a test that mutates after `Build`.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/timewarp-ramani-classes/definition-validator.cs:171; source/timewarp-ramani-classes-generators/validators/generator-model-validator.cs:89
- Description: CM002 does not check the multiplicity of the composite end (UML Property::multiplicity_of_composite, upper ≤ 1). A composition whose part has `*` owners builds clean. The type-level count also rejects legal UML, such as a `0..1` part of two different composites.
- Suggestion: Check that the part-to-whole role (`End2.Multiplicity`) has upper ≤ 1 in both validators, and add a failing-input test. Either record the type-level rule as an intentional Ramani rule that is stricter than UML, or relax it.
- Source: general
- Disposition notes:

### M3 — Severity: bug — Status: open
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:121
- Description: When a subclass and an ancestor both have invariants, the subclass emits `new Violations()`. That hides the ancestor's invariants, so the inherited constraints are never checked on the subclass (probe P5).
- Suggestion: Use `virtual`/`override` and include `base.Violations()`. Add a generator test.
- Source: general
- Disposition notes:

### M4 — Severity: bug — Status: open
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:468
- Description: The hint name comes from the model name alone. Two chains named `Named("ledger")` in different types crash the generator with CS8785 (`hintName ... must be unique`), and nothing is emitted (probe P6).
- Suggestion: Derive the hint from the containing type key. Add a driver test.
- Source: general
- Disposition notes:

### M5 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:143
- Description: A `configure` argument that is not an inline lambda (a method group or a delegate) makes the generator emit a class with no members while the runtime model has them. Nothing is reported (probe P7). Unrecognized calls and statements inside a lambda are dropped silently.
- Suggestion: Report CM010 in each of these cases.
- Source: general
- Disposition notes:

### M6 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-classes-generators/validators/generator-model-validator.cs:13
- Description: The generator validator has no C# identifier or keyword check. The runtime has one (`CSharpNames`). A name the runtime rejects becomes generated code that does not compile, not a CM diagnostic.
- Suggestion: Port the check and suppress emission when it fails.
- Source: general
- Disposition notes:

### M7 — Severity: suggestion — Status: open
- File: tests/timewarp-ramani-classes-tests/.editorconfig:7
- Description: The conformance fixtures turn off CM005, CM007, CM010 and CM011 as well as the CM001 to CM003 the fixtures need. No driver test covers the generator's CM002, CM003 or CM004 paths.
- Suggestion: Narrow the overrides to CM001 to CM003. Add driver tests for CM002, CM003 and CM004.
- Source: general
- Disposition notes:

### M8 — Severity: suggestion — Status: open
- File: tests/timewarp-ramani-classes-tests/traces/ledger.traces.cs:83; task.md Notes
- Description: Open design questions are not recorded. Required back-navigation on immutable records makes a consistent aggregate impossible: the trace's lines point at a stale, empty entry. Record equality compares `IReadOnlyList` members by reference.
- Suggestion: Record these questions and the candidate answers in Notes, and reference that note from the trace Design region.
- Source: general
- Disposition notes:

### M9 — Severity: nit — Status: open
- File: source/timewarp-ramani-classes/definition-validator.cs:238
- Description: A cycle is reported once for each member (`A↔B` gives two CM003 findings). CM003 is also reused for multiple generals.
- Suggestion: Report each cycle once. Consider a separate id for multiple generals.
- Source: general
- Disposition notes:

### M10 — Severity: nit — Status: open
- File: source/timewarp-ramani-classes-pele/class-diagram-writer.cs:123
- Description: The `Assign` fallback keeps an unsafe name unchanged, because its first candidate is the name itself. The `IsSafe` guard has no effect.
- Suggestion: Start the fallback at a suffixed candidate, or remove the guard.
- Source: general
- Disposition notes:

### M11 — Severity: nit — Status: open
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:41
- Description: The generated header has no `using System;`. `DateOnly` attributes depend on the consumer's implicit usings.
- Suggestion: Emit `using System;`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- Single reviewer. The CM002 gap in the runtime validator and in the generator validator is merged into M2.
