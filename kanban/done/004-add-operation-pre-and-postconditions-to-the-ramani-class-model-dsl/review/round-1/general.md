# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** branch `task/004-add-operation-pre-and-postconditions-to-the-ramani` vs merge-base `66435b5`. Builder, definition rules, generator interpreter/validator/emitter, contract guard, Pele compartment, ledger `Post()` example, and the new tests.

## Summary

The change adds UML operations with named C# preconditions and postconditions. The builder, CM008/CM009/CM001, the generated `Name`/`NameCore` pair, the opt-in guard, the Pele compartment, and the ledger `Post()` example match the task. The guard decision (generated wrapper plus `ContractGuard`) is recorded in Notes. Two holes remain in rules the change itself states: `NameCore` is not unique against another operation, and a multiplicity that means exactly one is recognized only when the literal is `1`. The implementer's 656-pass claim was not re-run in this review.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-classes/operation-rules.cs:62
- Description: CM008 is documented to reject an operation whose `NameCore` method reuses a member name. `OperationRules.Members` collects attributes, invariants, and roles only, so the `Name + "Core"` check never sees an operation. `GeneratorOperationValidator.CheckInheritedName` (generator-operation-validator.cs:92) has the same hole: it ignores a `NameCore` hit when `Feature.IsOperation` is true. A class, or a general, that declares both `Spin` and `SpinCore` passes CM008. The emitter then writes `private partial … SpinCore(…)` for `Spin` and `public … SpinCore(…)` for the other operation. Matching parameter lists fail to compile and the generator reports no CM008. Differing parameter lists compile as overloads of the implementation method. `CoreClash` only covers an attribute named `SpinCore`.
- Suggestion: In both validators, treat an operation named `{Name}Core` on the same class or a general as CM008, including a sibling operation. Add a failing-input test on the definition path and the generator path.
- Status: open

### Issue 2 — Severity: bug
- File: source/timewarp-ramani-classes-generators/emitters/operation-emitter.cs:83
- Description: A multiplicity that means exactly one is special-cased as the literal `1`. `ClassModelEmitter.Classify` treats `1..1` (and a digits-only spelling such as `01`) as a single required value, so `TypeOf` emits the record type itself. The guard still uses `this` as the post-state unless `ReturnMultiplicity.Trim() == "1"`. A guarded operation that returns its own class with multiplicity `1..1` therefore evaluates postconditions on the receiver. A postcondition about the returned record then fails, or passes, on the wrong object. The same spelling list is `IsSingle` in generator-operation-validator.cs:253 (`"1"` or `"0..1"` only). CM012 stops at a `1..1` navigation, so a later member is not checked against the model. `0..1` stays a receiver post-state, because the emitted type is nullable, and it is already single for the walk.
- Suggestion: Treat the returned value as the post-state when `TypeOf(returnType, multiplicity)` is the declaring class. Treat a navigation as single for CM012 when the parsed upper bound is 1 (`1`, `1..1`, and `0..1`), using the same bounds as `Multiplicity`. Add a guard test that `Returns(class, "1..1")` shows the returned record to the postcondition, and a CM012 test that a bad member past a `1..1` role is reported.
- Status: open
