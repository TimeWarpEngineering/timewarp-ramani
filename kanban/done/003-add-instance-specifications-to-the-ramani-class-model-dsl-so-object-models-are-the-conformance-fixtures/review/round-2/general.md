# Round 2 — general
**Date:** 2026-11-06
**Scope reviewed:** fix delta `3f82c9b..ca730f8` (inherited member names, CM007). Prior round stayed closed.

## Summary

Round 1 M1 is fixed. A specific class that reuses an attribute or role name a general declares, at any depth and across attribute and role, now fails CM007 in `DefinitionValidator.CheckInheritedMembers` (`definition-validator.cs`) and in `GeneratorModelValidator.ReportInheritedMembers` (`generator-model-validator.cs`). `Build()` throws. The generator treats CM007 as an error, emits no records, and the consumer never sees CS1912. `ClassHierarchy.FindEnd` (`class-hierarchy.cs`) walks `Ancestry`, which is the class then its generals, and matches the end's type exactly, so a draft binds the most specific owner. On a built model the names are unique, so that order has a single match. The ledger model keeps distinct names (`Code` and `Name` stay on `Account`), and the existing inherited-invariant probe still emits one `Amount` assignment.

The `.editorconfig` entry sets CM007 to none only on `conformance/inherited-members.cs`, the same pattern as CM006 on `generalization.cs`. The runtime tests still assert the CM007 text. The generator diagnostics file is unsliced and asserts the id plus empty emission. That suppression lets the deliberate bad models sit in the test project. It does not replace the check.

`dotnet run --project tests/timewarp-ramani-classes-tests -c Release` passed 84 tests and failed 0. Full `./bin/dev test` and `ganda repo audit` were not re-run this round. The implementer restatement still matches the original task. No misread.

## Issues

None.
