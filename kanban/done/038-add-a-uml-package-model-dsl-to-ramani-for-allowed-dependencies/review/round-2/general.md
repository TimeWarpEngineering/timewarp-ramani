# Round 2 — general
**Date:** 2026-11-29
**Scope reviewed:** fix commit `7f5073e` (delta since round 1): `definition-validator.cs`,
`package-conformance.cs`, `uml/dependency.cs`, `uml/package-import.cs`, `uml/package-merge.cs`,
`tests/.../conformance/cycles.cs`, `tests/.../conformance/check.cs`, `task.md`.

## Summary

The fix pass dealt with all three round-1 findings. PK005 now builds its graph from `Depends`,
`Import`, and `Merge` through one `AddAllowanceEdge` helper. Import and merge edges are always
unmarked, which matches conformance: it treats all three as allowances. The supplier-nesting rule
(M2) is in Notes and in the `PackageConformance` Design region, and a `Check_Given_` test pins it.
`Refuse` no longer takes the unused `edge` parameter. I found no new defects in the delta.

## Re-verification of round-1 findings

- **M1 — fixed.** `CheckDependencyCycles` adds import and merge edges with `allowCycle: false`.
  A self-edge or an unresolved end is still skipped, because PK004 and PK001 report those.
  Traced `Import(A,B).Depends(B,A, allowCycle: true)`: the unmarked edge (A,B) has a path B→A,
  so the cycle `A -> B -> A` is reported. That matches `ImportWithAMarkedDependency_Should_FailPk005`.
  The PK005 message changed to "is allowed to depend on itself … An edge on the cycle is not marked
  as allowed". Every existing PK005 test asserts only `StartWith("PK005")`, the path, and "not marked
  as allowed", so none of them broke (checked with rg over tests). Notes, the validator Design region,
  and the `Dependency`, `PackageImport`, and `PackageMerge` Design regions all describe the new rule.
- **M2 — fixed.** Implemented as the documented exact-name rule, which was the first option in
  round 1. `DependsOnAPackage_Should_NotCoverItsNestedPackages` checks that the allowed edge passes
  and that the nested edge gets PK010 with `FromPackage` Client and `ToPackage` Commands.
- **M3 — fixed.** `Refuse(fromPackage, toPackage, ruleId, text)`. All three call sites are updated.

## Recorded gates

`## Results` records the fix-pass build (0 errors, one existing CM004 warning in another project),
39/39 tests (35 plus the 4 new ones), and audit (45 passed, 0 warnings) after the last product edit.
`### How to validate` was updated with the new count and the new behaviour. That covers the delta.
No gate was re-run here.

## Issues

None.
