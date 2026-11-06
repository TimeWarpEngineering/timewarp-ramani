# Round 1 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes/operation-rules.cs:62
- Description: CM008 is documented to reject an operation whose `NameCore` method reuses a member name. `OperationRules.Members` collects attributes, invariants, and roles only, so the `Name + "Core"` check never sees an operation. `GeneratorOperationValidator.CheckInheritedName` (source/timewarp-ramani-classes-generators/validators/generator-operation-validator.cs:92) ignores a `NameCore` hit when `Feature.IsOperation` is true. A class, or a general, that declares both `Spin` and `SpinCore` passes CM008. The emitter then writes `private partial … SpinCore(…)` for `Spin` and `public … SpinCore(…)` for the other operation. Matching parameter lists fail to compile and the generator reports no CM008. Differing parameter lists compile as overloads of the implementation method. `CoreClash` only covers an attribute named `SpinCore`.
- Suggestion: In both validators, treat an operation named `{Name}Core` on the same class or a general as CM008, including a sibling operation. Add a failing-input test on the definition path and the generator path.
- Source: general
- Disposition notes: fixed. `OperationRules.CheckName` also matches `{Name}Core` against the operations of the class and each general. `GeneratorOperationValidator.CheckInheritedName` reports any `{Name}Core` member, an operation included. New tests: `Operations_Given_.CoreNameTakenByASiblingOperation_Should_FailCm008`, `CoreNameTakenByAGeneralOperation_Should_FailCm008`, and `ClassModelGeneratorOperations_Given_.OperationNamedLikeACoreMethod_Should_ReportCm008`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators/emitters/operation-emitter.cs:83
- Description: A multiplicity that means exactly one is special-cased as the literal `1`. `ClassModelEmitter.Classify` treats `1..1` (and a digits-only spelling such as `01`) as a single required value, so `TypeOf` emits the record type itself. The guard still uses `this` as the post-state unless `ReturnMultiplicity.Trim() == "1"`. A guarded operation that returns its own class with multiplicity `1..1` therefore evaluates postconditions on the receiver. A postcondition about the returned record then fails, or passes, on the wrong object. The same spelling list is `IsSingle` in source/timewarp-ramani-classes-generators/validators/generator-operation-validator.cs:253 (`"1"` or `"0..1"` only). CM012 stops at a `1..1` navigation, so a later member is not checked against the model. `0..1` stays a receiver post-state, because the emitted type is nullable, and it is already single for the walk.
- Suggestion: Treat the returned value as the post-state when `TypeOf(returnType, multiplicity)` is the declaring class. Treat a navigation as single for CM012 when the parsed upper bound is 1 (`1`, `1..1`, and `0..1`), using the same bounds as `Multiplicity`. Add a guard test that `Returns(class, "1..1")` shows the returned record to the postcondition, and a CM012 test that a bad member past a `1..1` role is reported.
- Source: general
- Disposition notes: fixed. `OperationEmitter` uses the returned record as the post-state when the emitted return type (`ClassModelEmitter.TypeOf`) is the declaring class, so `1`, `1..1` and `01` all count. `0..1` stays on `this`. In `GeneratorOperationValidator.IsSingle`, a well-formed multiplicity with upper bound 1 is single. New tests: the counter model's `Step` returns `Counter` with `1..1`, and its postcondition holds only on the returned record (`GuardedOperation_Should_NameTheFailingCondition` checks `Step` returns 2). `UndeclaredMemberThroughAOneToOneRole_Should_ReportCm012` reports `w.Maker.Label` past a `1..1` role.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.
