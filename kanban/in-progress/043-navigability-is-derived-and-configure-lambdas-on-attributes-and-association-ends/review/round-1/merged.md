# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes/object-materializer.cs:51
- Description: `ObjectMaterializer` marks every End2 navigation as a back-reference, so it is resolved
  as a shell. With End1 non-navigable (`end1:`/`wholeEnd:` + `NonNavigable()`), End2's role is the
  association's only navigation, yet it still gets shells: collection navigations of the target come back
  empty and single-valued ones as shells, and the outcome depends on materialization order. Example:
  `.Association("Role", "Auditors", "0..*", "Auditor", "Watches", "0..*", end1: NonNavigable)` with the
  grants composition; `Materialize<Auditor>(...)`'s `Watches[0].Permissions` is empty although grants are
  linked. No test covers End1 non-navigable in an object model.
- Suggestion: Add `(End2Instance, End2Role)` to `BackNavigations` only when End1 is navigable too
  (optionally skip `Add` for a non-navigable role); update the Design region; add an object-model test
  with End1 non-navigable asserting the End2 navigation holds the full record.
- Source: general
- Disposition notes: Fixed. `ObjectMaterializer` records a navigation only for a navigable end and adds
  End2's navigation to `BackNavigations` only when End1 is navigable; Design region updated. New
  `Reviewer` class and End1-non-navigable association in `GrantsModel`, and
  `GrantsObjects_Given_.NonNavigableEnd1_Should_GiveTheEnd2NavigationFullRecords` (fails without the fix).

## Duplicates / conflicts

- None; single reviewer.

## Evidence

No screenshots were listed under `evidence/` for this round, and the change touches no UI page (no
.razor, .css or web project file), so no screenshot was viewed.

## Goal restatement check

The `## Goal (implementer restatement)` matches the original task (G1 to G3, Pele notation, tests and
docs). No misread recorded.

## Recorded gates

`## Results` records `./bin/dev build` (and `--clean`) passing and both affected test runners
(classes 191 passed, Pele 36 passed); `### How to validate` names the commands. That record covers the
change. No gate was re-run by the reviewer, and no targeted command was run: M1 was confirmed by reading
`object-materializer.cs` and `instance-reader.cs:109`.
