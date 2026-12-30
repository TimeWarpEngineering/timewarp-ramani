## Goal (implementer restatement)

Add TimeWarp.Ramani.Model runtime for unified models and views
Add the runtime package `TimeWarp.Ramani.Model` (`source/timewarp-ramani-model`). `Model.Named` owns packages, classes, enumerations, state machines, use cases, and interactions once. `Compose` pulls in a slice contribution. Named views project subsets. Structural references use `PackageConformance.AllowsReference` from 091-001. Lifelines and `RealizedBy` are navigation links, not `Depends` edges. Model-level enumerations (`Currency`, `Side`) have no owning package.

`Build()` throws on errors and returns warnings on `ModelDefinition.Diagnostics`. `Build()` does not require the machine chain. `CheckLinkedMachines` does.

The contract is `documentation/unified-model.md`. Implement the sections "Package layout" through "Typed links", including the worked example and the `UM` diagnostics. This task is runtime only.
- New project references the five DSL packages. Those projects do not reference it. `TimeWarp.Ramani.Packages` does not gain a reference to Classes
- Register the package in `timewarp-ramani.slnx`, the readme package table, `documentation/developer/guides/releasing.md`, `third-party-notices.md`, and `NuGetOrgPackageIds`
- `Compose` is the composition method. Use-case `Include`, `Associate`, `Extend`, and `Generalize` keep their names and signatures
- Package-owned classes, state machines, interactions, and use cases. Model-level enumerations are not a dependency edge
- A navigable cross-package association without an allow edge throws. A lifeline that names another package does not. `RealizedBy` does not
- The package does not reference Pele. A view exposes its filtered definition. A class view omits an association whose other class is hidden, and that filter does not re-run CM005
- Unqualified `ChartOfAccounts` is an ambiguity error because the example declares that package and a class of the same name. `.AsPackage()` and `.AsClass()` pin it. Unqualified `Ledger` matches the package only and resolves with no pin
- `CheckLinkedMachines` throws when a registered machine is absent and when a set enumeration's literals differ from the machine's state ids. `Build()` does not throw for absence
- `Records(On)` throws. Omitted `Records` means `Off`
- Tests cover the worked example's rules: shared `Currency`, `Depends` only for the navigable end, `Associate`, a warning for an unresolved lifeline, the unique `Ledger` match, the `ChartOfAccounts` collision, and both pins (`.AsPackage()` and `.AsClass()`)

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Done
## Notes

- Out of scope: the Roslyn follower (091-003), the DevTools reader (091-004), the class generator reading `Model` chains, object-model views, a box-count diagnostic, and Blazor.
- Contribution files in a consumer repo must not use the `*-model.cs` suffix. This task does not edit `timewarp-financial`.
- Leave `Lands-with: 091` in place. The `Depends on` list is the edge. Do not run `ganda kanban depend` before 091 merges.

## Session

Implement the runtime against the unified model contract in the 091-002 claim.

The runtime uses the TimeWarp.Ramani.Models namespace so Model.Named is unambiguous in sibling namespaces. Each underlying DSL keeps its own validator. Class, package and use-case definitions project their validated elements directly. Interaction pins travel on lifelines, including inside Also. Compose checks static signatures, repeat calls and builder identity. Source syntax such as a delegate variable versus a method group belongs to the 091-003 reader.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T10:43:24Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 017a1004-99b3-4d1e-83db-6228ef0cc0cd, max-turns 200, artifacts verdict.json — 2026-12-30T10:46:47Z

Round 1 fixes addressed M1–M6. The existing interaction reader now replays all three lifeline pins. Use cases publish their realization links on Done(), and Build() identifies unfinished use cases. ApplyProfile forwards profile metadata to the class builder. Model publishes after Interactions. The contract and Design regions explain the namespace, projections, pins and collaborator binding.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T10:50:26Z

## Results

Added TimeWarp.Ramani.Model so slices can contribute to one model and expose named diagrams without duplicating declarations. Structural links use the existing package allow-set. Navigation links resolve separately, and machine chains can be checked after the model builds. Registered the package for release and added the financial example and runtime regression tests. The model supports class profiles and rejects unfinished use cases. The Roslyn interaction reader preserves lifeline pins.

### How to validate

- Smoke with `./bin/dev build` after `dotnet run --file tools/dev-cli/dev.cs -- self-install`. Passed with 27 warnings and zero errors.
- Expect all six affected test projects to pass in sequence. The CLI has no test files parameter. Neither named test file has a `#if !JARIBU_MULTI` guard, so each ran in its project executable. CI runs the full suite.
- `tests/timewarp-ramani-model-tests/bin/Release/net11.0/timewarp-ramani-model-tests` passed 10/10. `unified-model.cs` covers the financial example, filtered views, machine checks, missing Done() and a profiled class.
- `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests` passed 26/26. `reader/replay-coverage.cs` checks all three pin methods in PublicBuilderMethods_Should_HaveReplayCases.
- `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests` passed 234/234.
- `tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests` passed 34/34.
- `tests/timewarp-ramani-packages-tests/bin/Release/net11.0/timewarp-ramani-packages-tests` passed 53/53.
- `tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests` passed 48/48.
- `ganda repo audit --fix` passed 50 checks with zero failures and three warnings for build-code-style, build-settings and gitignore-scope.

### Review disposition

- Two rounds, one `general` reviewer. Round 1 ran at effort 3, round 2 at effort 2 on the fix delta (`fe14cf5..eb51eef`).
- Final counts: 0 open. 6 fixed (2 bugs, 2 suggestions, 2 nits: M1 to M6). 1 wontfix (nit M7).
- Disposition: accepted-exceptions. M7: `documentation/unified-model.md` does not mention `ApplyProfile` or the error for a use case without `Done()`. The runtime is correct, so the reviewer did not hold the walk for it. Task 091-003 reads that contract and needs both facts.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.
