# Round 2 — general
**Date:** 2026-11-06
**Scope reviewed:** fix delta `3ea69dc..5d1ad9f` (M1 NameCore clashes, M2 multiplicity `1..1`). Prior round stayed closed.

## Summary

Round 1 M1 is fixed. `OperationRules.CheckName` walks `ClassHierarchy.Ancestry` and rejects an operation whose `{Name}Core` is an attribute, role, invariant, or operation of that class or a general. `GeneratorOperationValidator.CheckInheritedName` reports the same clash for any feature in that lineage, an operation included. A sibling `Spin` / `SpinCore` and a general's `SpinCore` under a specific `Spin` both fail CM008. The generated record still emits `private partial … NameCore` only beside the public method, so the rejected pair never reaches the compiler.

Round 1 M2 is fixed. The guard's post-state is `ramaniResult` when `ClassModelEmitter.TypeOf` returns the declaring class, which is a required single value (`1`, `1..1`, and a digits-only spelling such as `01`). `0..1` stays `this`, because the emitted type is nullable. `GeneratorOperationValidator.IsSingle` treats a well-formed multiplicity whose upper bound is 1 as single, matching `Multiplicity`, so CM012 walks a `1..1` role. Errors still suppress emission, so an ill-formed multiplicity never ships a guard.

The Pele test change asserts `Descriptions` is non-null before skipping the header. It does not silence a diagnostic. The implementer restatement's CM012 placement was already recorded as a misread under `## Learnings`. No new mismatch.

`dotnet test tests/timewarp-ramani-classes-tests/timewarp-ramani-classes-tests.csproj -c Release --no-build` passed 123 tests and failed 0. Full `./bin/dev test` and `ganda repo audit` were not re-run this round. The product delta is confined to the classes library, the class-model generator, and that suite.

## Issues

None.
