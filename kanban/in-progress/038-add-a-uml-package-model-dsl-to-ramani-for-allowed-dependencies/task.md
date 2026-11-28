# Add a UML package model DSL to Ramani for allowed dependencies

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

- [ ] Read the `UseCaseModel` builder, `DefinitionValidator`, and conformance tests to mirror their shape
- [ ] Write the three-layer example first, as the target the DSL must express
- [ ] `uml/` types
- [ ] Builder and `PackageModelDefinition`
- [ ] Validator rules with failing-input tests
- [ ] `PackageConformance.Check` with conforming and violating tests
- [ ] Record the group-rule shape, transitivity, and inheritance decisions in Notes
- [ ] Slnx, readme, glossary, releasing guide
- [ ] PR open, CI green

## Session

- Created: 42c7c3e9-51a4-407c-89bb-8addc120b167 (2026-11-28), filed from a timewarp-pele session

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
