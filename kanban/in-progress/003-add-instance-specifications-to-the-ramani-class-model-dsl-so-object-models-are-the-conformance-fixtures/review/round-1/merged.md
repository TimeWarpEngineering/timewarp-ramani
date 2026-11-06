# Round 1 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:204
- Description: `Materialize` assigns every attribute and navigation in `Lineage`, and CM007 does not reject the same member name on a class and a general. A child that redeclares an optional inherited `Name` emits no generator diagnostic and fails the consumer compilation with CS1912 because `Name` is initialized twice. `ClassHierarchy.FindEnd` (source/timewarp-ramani-classes/class-hierarchy.cs:84) likewise binds a role to the first matching association in model order, so a more specific end loses to an earlier general end. Ledger and roster names are unique, so the existing classes tests do not catch it.
- Suggestion: Assign each lineage member name once, from the most specific declaration, and still assign inherited members the specific class does not redeclare. Prefer the most specific end in `FindEnd`. Cover both with generator tests that expect a clean compilation and a binding to the specific member.
- Source: general
- Disposition notes: Fixed by closing the lineage namespace at the model rule, not in the emitter. CM007 now also rejects a specific class that reuses an attribute or role name a general declares (any depth, attribute over role and role over attribute). `DefinitionValidator.CheckInheritedMembers` makes `Build()` throw, and `GeneratorModelValidator.ReportInheritedMembers` reports the same CM007 and emits nothing, so a consumer gets a generator diagnostic in place of CS1912. This follows UML 2.5.1 7.8.10 (members distinguishable, inherited members included). Ramani has no `{redefines}`, so "most specific wins" would emit a C# property that hides an inherited one. That breaks when the hidden member is required (CS9035, nothing can set it) and mixes navigations keyed by role. With names unique, `Materialize` sets each name once. `ClassHierarchy.FindEnd` now walks the ancestry most specific first anyway, as a guard for drafts. Tests: `conformance/inherited-members.cs` has 4 runtime failing inputs. The generator diagnostics suite has a CM007 test for a redeclared attribute and one for a redeclared role, plus a subclass with distinct inherited names that compiles with every lineage member assigned once.

## Duplicates / conflicts

- One finding. The emitter's duplicate initializer and `FindEnd`'s first-match lookup are the same missing lineage uniqueness rule.
