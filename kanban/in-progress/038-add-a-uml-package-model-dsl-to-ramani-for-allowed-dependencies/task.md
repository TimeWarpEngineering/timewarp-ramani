# Add a UML package model DSL to Ramani for allowed dependencies

## Goal (implementer restatement)

Add `TimeWarp.Ramani.Packages` so a repo can state which dependencies are allowed.
`PackageModel.Named(...).Build()` produces an immutable `PackageModelDefinition` in the
same shape as `UseCaseModel`: the builder copies its lists, `Build` runs `DefinitionValidator`,
and the first error throws. The model is the allow-list. It does not read a solution, and it
does not fail a build. `PackageConformance.Check` takes observed `(from, to)` bound names and
reports each edge the declaration refuses, plus bound names no package claims.

Acceptance:

1. `uml/` holds `Package`, `PackageImport`, `PackageMerge`, and `Dependency`, one file each.
   A package has a name, an optional parent, and an optional bound name (a C# namespace or an
   assembly name).
2. `IsolateChildren` states one rule for the children of a package: those children, and packages
   nested under different children, do not depend on each other.
3. A dependency is not transitive. A child with no `Depends` of its own inherits the packages
   its parent is allowed to depend on. A child that declares a dependency uses that set instead.
4. Validator rules PK001–PK005 each have a failing-input test: names resolve, nesting is acyclic,
   a declared bound name is unique, a dependency does not name its own package, and a dependency
   cycle is an error unless every edge on it is marked allowed.
5. A package merge lets the receiver depend on the merged package, and the merged package's bound
   names also count as the receiver's. An observed `SourcePackage` edge conforms only where a
   merge joins the two names. The model does not compute merged contents.
6. An observed edge whose two bound names belong to one package is allowed.
7. The layered example (Domain, Application, Infrastructure, and three Features slices) passes
   one conforming observed set and fails one violating set.
8. The project is `source/timewarp-ramani-packages`, tests are
   `tests/timewarp-ramani-packages-tests`, and the solution, readme, glossary, and releasing
   guide list it. It depends only on `TimeWarp.Builder`.

## Description

Ramani holds TimeWarp's UML modeling DSLs: state machines (`TimeWarp.Ramani`), class models
(`TimeWarp.Ramani.Classes`), interactions (`TimeWarp.Ramani.Interactions`), and use cases
(`TimeWarp.Ramani.UseCases`, task 019). This task adds **UML 2.5.1 Packages** (clause 12, with
Dependency from clause 7): packages, nesting, package import, and dependency, authored as
fluent C# like `UseCaseModel.Named(...)`.

What the model is the source of truth for: which dependencies are **allowed**. It is not the
source of which references exist. `.slnx` and `.csproj` files already state the project
references, and a csproj cannot state a namespace rule at all. Nothing in a repo today
declares "domain may not depend on infrastructure" or "slices may not reference each other"
in one place. The package model is that place.

So the model does two things:

1. Declares packages and the dependency edges permitted between them.
2. Judges an observed set of dependencies against the declaration and reports each edge
   that is not allowed.

Reading the observed dependencies from a solution, and failing a build on a violation, are
follow-up tasks. This task takes observed edges as plain input.

## Requirements

- Fluent builder `PackageModel.Named("...")` producing an immutable `PackageModelDefinition`,
  mirroring `UseCaseModel.Named(...).Build()` in style, naming, immutability after `Build`,
  and conformance-test layout.
- UML types under `uml/`, one file each: `Package` (name, optional parent, optional bound
  name: a C# namespace or an assembly name), `PackageImport`, `PackageMerge`, `Dependency`.
- `PackageMerge` declares that one package receives another's contents. The use is a
  source-only NuGet package (Nuru DevCli for one): its files compile into each consumer, so
  the merged package's namespaces are declared inside every receiver. A merge allows the
  receiver to depend on the merged package, and an observed edge that Muundo reports as
  `SourcePackage` conforms only where a merge is declared. This task records and checks
  the relationship. It does not compute merged contents (the match-by-name rules of
  clause 12.2.3.2).
- A way to state a rule for many packages at once, because slice isolation is one rule over
  N siblings: for example "the children of `Features` do not depend on each other". Choose
  the shape and record it in Notes.
- Dependencies are not transitive by default. `A -> B` and `B -> C` does not allow `A -> C`.
  Record the decision in Notes if the implementer finds a reason to differ.
- A child package inherits what its parent is allowed, unless the child declares otherwise.
  Record the exact rule in Notes.
- `DefinitionValidator` rules, one id per rule (`PK001`...), each with a failing-input test:
  names resolve; package nesting is acyclic; a bound name is unique in the model, except that a merged package's
  bound names also count as the receiver's; a
  dependency does not name its own package; a declared dependency cycle between packages is
  an error unless marked as allowed.
- `PackageConformance.Check(definition, observed)`: `observed` is a list of (from, to) bound
  names. The result lists each violation with the two packages and the rule that refuses
  it, and lists observed names no package claims. An observed edge inside one package is
  always allowed.
- Example model with tests: a three-layer app (Domain, Application, Infrastructure, plus a
  `Features` package with three slices that may not reference each other), checked against
  one conforming and one violating set of observed edges.
- Package layout: new project `source/timewarp-ramani-packages`, package and assembly
  `TimeWarp.Ramani.Packages`, depending only on `TimeWarp.Builder`, tests in
  `tests/timewarp-ramani-packages-tests`. Add it to `timewarp-ramani.slnx`, the readme
  package table, the glossary, and `documentation/developer/guides/releasing.md`.
- `./bin/dev build`, `./bin/dev test`, and `ganda repo audit` pass. tw-csharp conventions.
  Files under 500 lines.

## Out of scope

- Generating `.slnx` or `ProjectReference` items from the model. A Roslyn generator runs
  after references resolve, and the csproj already states that fact.
- Reading observed dependencies from `.slnx`, `.csproj`, or Roslyn symbols.
- An analyzer or audit check that fails the build.
- Drawing. Mermaid has no package diagram, so there is no text export here. A Pele renderer
  and a `TimeWarp.Ramani.Packages.Pele` adapter are a later pair of tasks.
- Computing the result of a package merge, and profiles.

## Checklist

- [x] Read the `UseCaseModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [x] Write the three-layer example first, as the target the DSL must express
- [x] `uml/` types
- [x] Builder and `PackageModelDefinition`
- [x] Validator rules with failing-input tests
- [x] `PackageConformance.Check` with conforming and violating tests
- [x] Record the group-rule shape, transitivity, and inheritance decisions in Notes
- [x] Slnx, readme, glossary, releasing guide
- [ ] PR open, CI green

## Session

- Created: 42c7c3e9-51a4-407c-89bb-8addc120b167 (2026-11-28), filed from a timewarp-pele session
- 2026-11-29 implementer: added `TimeWarp.Ramani.Packages` and `tests/timewarp-ramani-packages-tests`. The package stays off nuget.org until it is added to `PublicPackagePublish.NuGetOrgPackageIds`. The first audit warned that the glossary term "Isolate children" was unused; the term is `IsolateChildren`. It also warned that `.vscode/settings.json` was missing. `ganda repo audit --fix --checks vscode-window-icon` wrote that gitignored file. The commit hook then refused to attest because four dev-only pins were behind nuget.org. `Directory.Packages.props` now pins `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` at `3.0.0-beta.11`, `TimeWarp.Build.Tasks` at `2.0.1-beta.2`, and `TimeWarp.Terminal` at `2.0.0-beta.3`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T22:41:40Z
- Review oracle round 1 (2026-11-29): claude-opus-5-5, effort 3, roster general, turn cap 200. Findings in `review/round-1/merged.md`: M1 and M2 (suggestion), M3 (nit), all open. Fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4a950907-761b-4810-bd82-9a1f6d1a6a62, max-turns 200, artifacts general.md, merged.md — 2026-11-28T22:44:44Z
- 2026-11-29 implement-fix (review round 1): PK005 now walks `Depends`, `Import`, and `Merge`. An import or a merge cannot be marked `AllowCycle`, so a cycle that contains one fails. Notes and the `PackageConformance` Design region record that an allowance names one package and does not cover packages nested under that supplier. `Refuse` no longer takes the unused `edge` parameter.
- Review oracle round 2 (2026-11-29): claude-opus-5-5, effort 2, roster general, turn cap 120, session id not exposed to the oracle. Reviewed delta `7f5073e`. M1, M2, M3 fixed, no new findings. Artifacts `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Disposition clean.

## Results

`TimeWarp.Ramani.Packages` (`source/timewarp-ramani-packages`) is the allow-list for dependencies. `PackageModel.Named(...).Build()` returns an immutable `PackageModelDefinition`. `PackageConformance.Check` judges observed bound-name edges. The layered example is `tests/timewarp-ramani-packages-tests/examples/layered-application.cs`: Domain, Application, and Infrastructure, plus Features with Orders, Billing, and Shipping. Those three slices do not reference each other.

`IsolateChildren` is the group rule. Dependencies are not transitive. A child with no `Depends` inherits its parent's allow set; a child that declares a `Depends` does not. A merge lets the receiver claim the merged package's bound names. An observed `SourcePackage` edge conforms only through that claim. The decisions are in Notes.

The test files are not standalone runfiles (no `#if !JARIBU_MULTI` guard; the project defines `JARIBU_MULTI`), and `./bin/dev test` takes no file arguments, so CI runs them. The fix pass ran the built test project binary alone: 39 passed, 0 failed. The first implement recorded 35, before the four tests this pass added.

### Gates

- `./bin/dev build` (fix pass): pass, 0 errors. One existing CM004 warning in `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`.
- `builder/immutability.cs` (not a standalone runfile): pass, included in the 39.
- `builder/names.cs` (not a standalone runfile): pass, included in the 39.
- `conformance/references.cs` (not a standalone runfile): pass, included in the 39.
- `conformance/nesting.cs` (not a standalone runfile): pass, included in the 39.
- `conformance/bound-names.cs` (not a standalone runfile): pass, included in the 39.
- `conformance/self-dependency.cs` (not a standalone runfile): pass, included in the 39.
- `conformance/cycles.cs` (not a standalone runfile): pass, included in the 39. PK005 now fails an import cycle, a merge cycle, and an import closed by a marked `Depends`.
- `conformance/check.cs` (not a standalone runfile): pass, included in the 39. `Depends` on a package does not cover that package's nested packages (PK010).
- `conformance/layered-application.cs` (not a standalone runfile): pass, included in the 39.
- `ganda repo audit` (fix pass, after the last product edit): pass, 45 passed, 0 failed, 0 warnings. The first implement's audit also passed after the pin bump. That run's earlier advisory warnings were `glossary-stale` (the term is `IsolateChildren`) and `vscode-window-icon` (`ganda repo audit --fix --checks vscode-window-icon` wrote the gitignored `.vscode/settings.json`). The attest hook then failed `package-pin-currency`; `Directory.Packages.props` bumps `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` to `3.0.0-beta.11`, `TimeWarp.Build.Tasks` to `2.0.1-beta.2`, and `TimeWarp.Terminal` to `2.0.0-beta.3`.

### Review

- Round 1 (effort 3, general): 0 bug, 2 suggestion, 1 nit. The fix pass implemented all three.
  - M1 (suggestion): PK005 walks `Depends`, `Import`, and `Merge`. Only a `Depends` edge can be marked `AllowCycle`, so a cycle that contains an import or a merge fails. Notes and the validator Design region say so. Tests: `ImportCycle_Should_FailPk005`, `ImportWithAMarkedDependency_Should_FailPk005`, `MergeCycle_Should_FailPk005`.
  - M2 (suggestion): an allowance names one package and does not cover packages nested under that supplier. Notes and the `PackageConformance` Design region record it. Test: `DependsOnAPackage_Should_NotCoverItsNestedPackages`.
  - M3 (nit): `Refuse` no longer takes the unused `edge` parameter.
- Round 2 (effort 2, general, delta `7f5073e`): M1, M2, and M3 checked as fixed. No new findings.
- Final counts: bug 0, suggestion 2 fixed, nit 1 fixed; 0 open, 0 wontfix.
- Disposition: **clean**.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

```bash
./bin/dev build
./tests/timewarp-ramani-packages-tests/bin/Release/net11.0/timewarp-ramani-packages-tests
```

Expect: the build succeeds with 0 errors. The test binary prints `total: 39`, `failed: 0`. `LayeredApplication.Conforming()` produces no violations and no unclaimed names. `LayeredApplication.Violating()` produces PK012 for Orders to Billing, PK010 for Domain to Infrastructure, PK010 for Orders to Infrastructure, and unclaimed name `App.Unknown`. `Import("A", "B").Import("B", "A")`, `Merge("A", "B").Merge("B", "A")`, and `Import("A", "B").Depends("B", "A", allowCycle: true)` each fail PK005. `Depends("Client", "Application")` allows `App.Client` to `App.Application` and PK010-refuses `App.Client` to `App.Application.Commands`. `TimeWarp.Ramani.Packages` is in `timewarp-ramani.slnx`, the readme package table, `glossary.md`, and `documentation/developer/guides/releasing.md`, and it is not in `PublicPackagePublish.NuGetOrgPackageIds`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 1 fix pass: M1, M2, and M3 are implemented on this branch.
- Round 2: Done
## Notes

- Why: Steve 2026-11-28. A package diagram read from slnx and csproj is a derived view, not a
  source of truth. The allowed-dependency rules are the part no file states today.
- Merge added 2026-11-28 (Steve): a source-only package, Nuru DevCli for one, compiles its
  files into the consumer. UML package merge is the nearest relationship: the contents become
  part of the receiver. It is a loose reading where the package ships whole types and an
  exact one where it ships partial types the consumer completes.
- Follow-ups, not filed yet: (1) an observer that reads project references and namespace
  usage and feeds `PackageConformance.Check`, with an analyzer or audit check on top;
  (2) a package diagram renderer in timewarp-pele (Pele's own, since upstream Pele and
  Mermaid have none) and the Ramani adapter, drawing declared edges with observed
  violations marked.
- Related: timewarp-architecture analyzer TWA0009 (slice isolation) enforces one fixed rule
  of this kind. A package model could state that rule as data.
- Related: task 019 (use case DSL) for the package shape to copy.
- Group rule (implementer): `IsolateChildren(parent)`. The children of that package, and packages
  nested under different children, must not depend on each other. An explicit `Depends`, `Import`,
  or `Merge` from the depending package to the other package is an exception. Inheritance does not
  cross that boundary. One call covers the N siblings.
- Transitivity (implementer): dependencies are not transitive. `A -> B` and `B -> C` does not allow
  `A -> C`. A public package import is not a transitive allowance either: a third package that may
  depend on the importer may not depend on the imported package for that reason.
- Inheritance (implementer): a package with no `Depends` of its own may depend on every package its
  parent may depend on, computed the same way up the parent chain. A package that declares one or
  more `Depends` does not inherit; those declarations are its dependency allowances. `Import` and
  `Merge` on a package always allow that package to depend on the imported or merged package. They
  are not copied onto a child as their own relationships. When the child has no `Depends`, the
  parent's allow set (which already includes the parent's imports and merges) is what is inherited.
- Bound names (implementer): each package declares at most one bound name, and that declaration is
  unique (PK003). A merge does not redeclare the name. For conformance, a receiver also claims the
  merged package's bound names, transitively along merge edges. That shared claim is the uniqueness
  exception. Two packages that both declare the same bound name still fail PK003, merge or not.
- SourcePackage (implementer): `ObservedDependency.Kind` defaults to `Reference`. `SourcePackage`
  is the edge a source-only package produces. It conforms only when a merge makes one package claim
  both bound names. A `Depends` or `Import` does not allow it. The model does not compute merged
  contents.
- Publishing (implementer): the package depends only on `TimeWarp.Builder` and is not in
  `PublicPackagePublish.NuGetOrgPackageIds`, so it ships on GitHub Packages until a later task adds
  it to the public list.
- Cycle graph (implementer, review M1): PK005 walks `Depends`, `Import`, and `Merge`, because each
  edge is an allowance. Only a `Depends` edge can be marked `AllowCycle`. An import or a merge is
  always unmarked, so a cycle that contains one is an error and cannot be kept. A cycle made only
  of `Depends` edges is kept when every edge is marked.
- Supplier nesting (implementer, review M2): an allowance names one package. It does not cover
  packages nested under that supplier. `Depends(Client, Application)` allows an edge to
  `Application` and refuses an edge to `Application.Commands` (PK010). The client names the nested
  package when that edge is allowed. This is the supplier-side counterpart of the client-side
  inheritance rule.
