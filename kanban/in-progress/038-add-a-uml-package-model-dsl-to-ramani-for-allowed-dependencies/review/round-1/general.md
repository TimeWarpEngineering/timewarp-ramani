# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs `master`: `source/timewarp-ramani-packages/**`, `tests/timewarp-ramani-packages-tests/**`, `timewarp-ramani.slnx`, `readme.md`, `glossary.md`, `documentation/developer/guides/releasing.md`, `Directory.Packages.props`, and the `task.md` record.

## Summary

The change adds `TimeWarp.Ramani.Packages`: a fluent package model (`PackageModel.Named(...).Build()`),
`DefinitionValidator` rules PK001–PK005, and `PackageConformance.Check` (PK010–PK012 plus unclaimed
names). It matches the restated goal and all eight acceptance items. The builder copies its lists,
`Build` throws on the first error, every PK rule has a failing-input test, and the layered example
passes one conforming set and fails one violating set. The solution, readme, glossary, and releasing
guide list the package. The csproj references only `TimeWarp.Builder`. The recorded gates (build pass,
35/35 tests, audit 45/0/0) cover the change. Risk is low. The two gaps are rules the code applies but
neither the task nor Notes states: the cycle check covers `Depends` edges only, and a `Depends` on a
package does not cover that package's nested packages.

No targeted command was run. Every finding below comes from reading the code.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-ramani-packages/definition-validator.cs:164
- Description: PK005 builds its graph from `definition.Dependencies` only. But `PackageConformance.AllowedTargets`
  (package-conformance.cs:275–289) treats `Import` and `Merge` as dependency allowances, the same as `Depends`.
  So `Import("A", "B").Import("B", "A")`, or `Import("A", "B").Depends("B", "A")`, builds with no PK005, and
  conformance then allows A↔B both ways. `Import` and `Merge` have no `allowCycle` flag, so a cycle through
  them cannot be marked either. An author can get an unmarked allowed cycle past the rule by using `Import`
  where they would have used `Depends`. The task says "a declared dependency cycle between packages is an
  error unless marked as allowed". The Design region reads "dependency" as the `Dependency` element only.
  That reading is defensible in UML terms (PackageImport is not a Dependency), but Notes does not record it.
- Suggestion: either (a) add import and merge edges to the PK005 graph as unmarked edges (or give `Import`
  an `allowCycle` parameter) and add a failing-input test for an import cycle, or (b) record in Notes and
  in the validator Design region that PK005 covers `Depends` only and that import and merge cycles are
  accepted, with the reason.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-ramani-packages/package-conformance.cs:244
- Description: the allow set holds exact package names. `IsAllowed` checks `targets.Contains(toPackage.Name)`, so a
  `Depends("Infrastructure", "Application")` does not allow an edge to a package nested under `Application`
  (for example `ApplicationCommands.In("Application")` bound to `App.Application.Commands`). That edge is
  PK010. In UML a package's members include its nested packages, so a reader can expect the opposite. Notes
  records the client-side inheritance rule (a child with no `Depends` inherits). It says nothing about the
  supplier side, and no test pins it.
- Suggestion: record the supplier-side rule in Notes and in the `PackageConformance` Design region ("a
  dependency on a package does not cover its nested packages; declare each one"), and add one
  `Check_Given_` test that pins it. If the intended rule is the opposite, implement that instead and test it.
- Status: open

### Issue 3 — Severity: nit
- File: source/timewarp-ramani-packages/package-conformance.cs:118
- Description: `Refuse(Package fromPackage, Package toPackage, ObservedDependency edge, string ruleId, string text)` never
  uses `edge`. Every call site already puts the edge text into `text`.
- Suggestion: drop the `edge` parameter.
- Status: open
