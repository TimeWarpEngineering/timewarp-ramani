# Add TimeWarp.Ramani.Model runtime for unified models and views

Lands-with: 091

## Description

Add the runtime package `TimeWarp.Ramani.Model` (`source/timewarp-ramani-model`). `Model.Named` owns packages, classes, enumerations, state machines, use cases, and interactions once. `Compose` pulls in a slice contribution. Named views project subsets. Structural references use `PackageConformance.AllowsReference` from 091-001. Lifelines and `RealizedBy` are navigation links, not `Depends` edges. Model-level enumerations (`Currency`, `Side`) have no owning package.

`Build()` throws on errors and returns warnings on `ModelDefinition.Diagnostics`. `Build()` does not require the machine chain. `CheckLinkedMachines` does.

The contract is `documentation/unified-model.md`. Implement the sections "Package layout" through "Typed links", including the worked example and the `UM` diagnostics. This task is runtime only.

## Depends on

- 091-001

## Checklist

- [x] New project references the five DSL packages. Those projects do not reference it. `TimeWarp.Ramani.Packages` does not gain a reference to Classes
- [x] Register the package in `timewarp-ramani.slnx`, the readme package table, `documentation/developer/guides/releasing.md`, `third-party-notices.md`, and `NuGetOrgPackageIds`
- [x] `Compose` is the composition method. Use-case `Include`, `Associate`, `Extend`, and `Generalize` keep their names and signatures
- [x] Package-owned classes, state machines, interactions, and use cases. Model-level enumerations are not a dependency edge
- [x] A navigable cross-package association without an allow edge throws. A lifeline that names another package does not. `RealizedBy` does not
- [x] The package does not reference Pele. A view exposes its filtered definition. A class view omits an association whose other class is hidden, and that filter does not re-run CM005
- [x] Unqualified `ChartOfAccounts` is an ambiguity error because the example declares that package and a class of the same name. `.AsPackage()` and `.AsClass()` pin it. Unqualified `Ledger` matches the package only and resolves with no pin
- [x] `CheckLinkedMachines` throws when a registered machine is absent and when a set enumeration's literals differ from the machine's state ids. `Build()` does not throw for absence
- [x] `Records(On)` throws. Omitted `Records` means `Off`
- [x] Tests cover the worked example's rules: shared `Currency`, `Depends` only for the navigable end, `Associate`, a warning for an unresolved lifeline, the unique `Ledger` match, the `ChartOfAccounts` collision, and both pins (`.AsPackage()` and `.AsClass()`)

## Notes

- Out of scope: the Roslyn follower (091-003), the DevTools reader (091-004), the class generator reading `Model` chains, object-model views, a box-count diagnostic, and Blazor.
- Contribution files in a consumer repo must not use the `*-model.cs` suffix. This task does not edit `timewarp-financial`.
- Leave `Lands-with: 091` in place. The `Depends on` list is the edge. Do not run `ganda kanban depend` before 091 merges.
