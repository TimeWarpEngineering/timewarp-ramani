# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** branch `task/003-add-instance-specifications-to-the-ramani-class-mo` vs `master` (feature commit `390ae94`)

## Summary

The change adds an object-model DSL on a built class model: `ObjectModel.Of(...).Instance<T>(...)`, structural rules OM001–OM008 that throw from `Build()`, invariant rule OM009 kept on `Diagnostics`, `Materialize()` into the task 001 records through `IModelRecord<T>`, and `RamaniObjectDiagram.Render` for an SVG object diagram. The balanced and unbalanced journal entries match the task, and each stated conformance rule has a failing-input test. The implementer restatement matches the original requirements; optional composite ownership follows the part-end multiplicity (zero allowed only when the lower bound is 0, never two owners), which is the composite rule beside "honor multiplicities," not a misread.

`dotnet run --project tests/timewarp-ramani-classes-tests -c Release` passed 77 tests and failed 0. A separate generator probe shows that a subclass which redeclares an inherited member name emits a record that does not compile.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:204
- Description: `Materialize` walks `Lineage` and emits an object-initializer assignment for every attribute and navigation on the class and each general, with no check that a name is already declared lower in the hierarchy. `ClassModel` and `GeneratorModelValidator` only reject a duplicate member on one class (CM007), so a child may reuse a general's attribute or role name. For `Base.Name` and `Child.Name` both optional `string` (`0..1`), the generator emits no diagnostic and the child initializer contains `Name = reader.Value<string?>("Name")` twice. The consumer compilation then fails with CS1912 (duplicate initialization of member `Name`). The same walk assigns a general's navigation and a more specific member of the same name. `ClassHierarchy.FindEnd` (source/timewarp-ramani-classes/class-hierarchy.cs:84) has the matching runtime hole: it returns the first association in model order whose end type appears anywhere in the ancestry, so a more specific end loses to an earlier general end of the same role. The ledger and roster examples use distinct names, which is why the 77 classes tests pass.
- Suggestion: Treat a lineage as one member namespace, consistent with `ClassHierarchy.Attributes` (most specific wins). When emitting `Materialize`, assign each name once, from the most specific declaration, and still assign inherited members that the specific class does not redeclare (so `AssetAccount` keeps setting `Code`, `Name`, and `NormalBalance`). Make `FindEnd` prefer the most specific end type in the ancestry over an earlier general. Add a generator test where a child redeclares an optional inherited attribute, and one where a child redeclares a role, and assert the compilation has no errors and the object model binds the specific member.
- Status: open
