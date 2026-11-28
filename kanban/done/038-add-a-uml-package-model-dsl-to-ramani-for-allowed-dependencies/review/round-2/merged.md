# Round 2 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani-packages/definition-validator.cs:166
- Description: PK005 checked only `Depends` edges, so an import or merge cycle got past it.
- Source: general (round 1)
- Disposition notes: fixed in `7f5073e`. PK005 walks `Depends`, `Import`, and `Merge`. Import and
  merge edges cannot be marked. Three new failing-input tests are in `conformance/cycles.cs`.
  Notes and the Design regions are updated.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani-packages/package-conformance.cs:7
- Description: the supplier-side nesting rule (an allowance names an exact package) was not
  recorded or tested.
- Source: general (round 1)
- Disposition notes: fixed in `7f5073e`. The rule is in Notes and in the `PackageConformance` Design
  region. Test: `DependsOnAPackage_Should_NotCoverItsNestedPackages`.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-packages/package-conformance.cs:120
- Description: the `edge` parameter of `Refuse` was unused.
- Source: general (round 1)
- Disposition notes: fixed in `7f5073e`. The parameter is removed.

## New findings

None on the fix delta.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots were listed for this review. The change is a library with no page.

## Plan alignment

- The fix stays inside the task's goal and Requirements. The goal restatement still matches the
  original task, so nothing goes under `## Learnings`.
- The recorded gates (build, 39/39 tests, audit) cover the delta.
