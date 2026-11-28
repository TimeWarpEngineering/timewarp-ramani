# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-packages/definition-validator.cs:164
- Description: PK005 checks cycles over `Depends` edges only. Conformance treats `Import` and `Merge` as
  allowances too (package-conformance.cs:275–289). So `Import(A,B)` with `Import(B,A)` or `Depends(B,A)`
  builds with no PK005 and allows A↔B. Import and merge edges have no `allowCycle` mark, so that cycle
  cannot be marked either. Notes does not record the "Depends only" reading.
- Suggestion: include import and merge edges in the PK005 graph (with a failing-input test for an import
  cycle), or record in Notes and the validator Design region that PK005 covers `Depends` only, and why.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/timewarp-ramani-packages/package-conformance.cs:244
- Description: a `Depends` on a package does not cover that package's nested packages. The allow set matches exact
  names, so an edge to `App.Application.Commands` (nested under `Application`) is PK010 even when
  `Depends(X, "Application")` exists. Notes records the client-side rule and not this supplier-side rule. No test pins it.
- Suggestion: record the supplier-side rule in Notes and the `PackageConformance` Design region, and add a
  `Check_Given_` test for it. Or, if the intended rule is the opposite, implement and test that.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: source/timewarp-ramani-packages/package-conformance.cs:118
- Description: the `edge` parameter of `Refuse` is unused.
- Suggestion: remove it.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots were listed for this review. The change is a library with no page.

## Plan alignment

- The restated goal matches the original task. No misread was found, so nothing goes under `## Learnings`.
- Acceptance 1–8 are met. The recorded gates (build, 35/35 tests, audit) cover the diff.
- The `Directory.Packages.props` pin bumps come from the attest hook's `package-pin-currency` check. That is audit baseline, not a finding.
