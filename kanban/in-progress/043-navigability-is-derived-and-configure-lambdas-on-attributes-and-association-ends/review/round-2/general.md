# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** fix delta since round 1: commit 167c332 (`object-materializer.cs`,
`tests/timewarp-ramani-classes-tests/examples/grants-model.cs`,
`tests/timewarp-ramani-classes-tests/objects/grants-objects.cs`) and the updated `## Results`.

## Summary

The fix pass addresses M1. `ObjectMaterializer` now records a navigation only for a navigable end and
adds End2's role to `BackNavigations` only when End1 is navigable too, so a one-way association navigable
only from End2 materializes full records. When both ends are navigable, behavior is the same as before.
The only consumers of `Navigations` and `BackNavigations` are `InstanceReader.Targets` and
`InstanceReader.Shelled` (`instance-reader.cs:57,82,109`). They are reached only through generated
`Materialize` reads of existing properties, and a non-navigable end has no property, so skipping `Add`
for it removes nothing a caller reads. Cycles through the new full direction are still guarded by
`Building` and `BuildingShells`. The Design region describes the new rule. The new
`Reviewer`/`Role.Reviewers` association in `GrantsModel` and
`NonNavigableEnd1_Should_GiveTheEnd2NavigationFullRecords` cover the case. Results records that the test
fails with the fix reverted and passes with it (192 passed classes, 36 passed Pele).

## Issues

None.

## Prior findings

- M1 (bug): fixed. Verified by reading the diff and `instance-reader.cs`.
