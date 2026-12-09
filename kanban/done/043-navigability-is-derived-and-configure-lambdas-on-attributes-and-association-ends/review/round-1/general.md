# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch vs master: generator interpreter, model, emitter and validators; runtime builders,
`AssociationEnd`, `ModelAttribute`, profile rules, object-model validator, object materializer; Pele class
diagram writer; the five new test files; `documentation/class-model-properties.md`,
`documentation/class-model-profiles.md`, readme.

## Summary

The change adds attribute configure lambdas (`Apply`, `Derived`), per-end association lambdas (`Apply`,
`NonNavigable`), carries the flags through the runtime model and the generator's equatable model, and
updates the emitter, CM012, the profile rules (association ends are now Properties), OM003/OM005 and the
Pele diagram. The goal restatement matches the task (no misread). Overload resolution keeps the older
six- and seven-argument calls bound as before, and the interpreter reads arguments through the bound
method, so named and positional forms read the same. The recorded gates (build, the classes and Pele test
runners) cover the change. One correctness gap: the object materializer still treats every End2
navigation as a back-reference, which is wrong once End1 can be non-navigable.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-classes/object-materializer.cs:51
- Description: The constructor adds `(End2Instance, End2Role)` to `BackNavigations` for every link,
  whatever the ends' navigability. `InstanceReader.Shelled` (instance-reader.cs:109) then resolves that
  navigation as a shell. Before this task every association was two-way, so End2 was always the
  back-reference of a navigable End1. Now an author can make End1 non-navigable (`end1:` or `wholeEnd:`
  with `NonNavigable()`), and the End2 role becomes the only navigation of the association, yet it still
  gets shells. A shell has empty collection navigations and shells for single-valued ones, so data the
  object model declares is silently dropped, and the result depends on materialization order (a full
  record is used only when it already exists in `Full`).
  Concrete case: `.Association("Role", "Auditors", "0..*", "Auditor", "Watches", "0..*", end1: static end => end.NonNavigable())`
  plus the `GrantsModel` composition. `Materialize<Auditor>("a")` gives `a.Watches[0]` as a shell of the
  Role, so `a.Watches[0].Permissions` is empty even though the object model links grants to that role.
  The same holds for a composition with `wholeEnd: NonNavigable()` (part points at whole, whole does not
  list parts): the part's whole reference is a shell. The existing tests only make End2 non-navigable
  (`grants-objects.cs`, `grants-model.cs`), so this path is untested. The materializer's Design region
  ("The End2 navigation ... is the back-reference") also no longer holds for one-way associations.
  Verified by reading `ObjectMaterializer`'s constructor, `InstanceReader.Shelled`, and the generated
  `Materialize` path; no command was run.
- Suggestion: Record a back navigation only when both ends are navigable (when End1 is non-navigable,
  End2's navigation is the forward direction; cycles through other associations are still cut by the
  `Building` set). Optionally skip `Add` for a non-navigable role, since no generated record reads it.
  Update the Design region, and add an object-model test with End1 non-navigable whose navigable End2
  target has its own collection navigation, asserting the target is the full record (and the same
  instance as `Materialize()`'s graph entry).
- Status: open
