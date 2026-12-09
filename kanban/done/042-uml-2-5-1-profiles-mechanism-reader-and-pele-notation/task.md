# UML 2.5.1 profiles: mechanism, reader and Pele notation

## Description

Implement UML 2.5.1 profiles (clause 12.3) in Ramani, per Decision 1 of architecture task 580 as
resolved by Steven on 2026-12-09 (1A, first-cut table confirmed, Q4).

Source: timewarp-architecture task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

Stereotypes are C# records whose tagged values are primary-constructor parameters, so defaults are
in metadata. A profile is a class marked `[Profile]`. Applied with `ApplyProfile<T>()` on the
model and `.Apply(new X(...))` on an element. Constraints are static C# predicates marked
`[StereotypeConstraint]`, run by `Build()`. No XMI, now or later. No OCL.

## Requirements

- `Profile`, stereotype records, `[Extends(Metaclass.…)]`, `[StereotypeConstraint("Name")]`,
  `ApplyProfile<T>()`, `.Apply(...)` on class, enumeration, association and generalization
  (property and association end come with the configure lambdas in task 043).
- First cut **in**: Extension `isRequired`, abstract stereotypes and stereotype generalization,
  several stereotypes per element, required tags (parameter with no default), tag values are
  compile-time constants. **Out**: ProfileApplication `isStrict`, metaclass/metamodel references,
  stereotypes on stereotype properties, profile nesting or import.
- Reader: walk `ObjectCreationExpressionSyntax` in `.Apply(new X(...))`; resolve named and
  omitted arguments through the semantic model; omitted-argument defaults from
  `IParameterSymbol.ExplicitDefaultValue`; map enum tags (underlying integer) back to the member.
  Applied stereotypes are equatable (`(TypeName, EquatableArray<(Name, Constant)>)`) so
  incrementality holds.
- Diagnostics (ids proposed; Ramani assigns): stereotype on a metaclass it does not extend; missing
  application for an `isRequired` extension; tag argument missing, non-constant or mistyped;
  stereotype applied without its ProfileApplication; failed profile constraint (run time
  `Build()` only, recorded like CM004 warnings).
- Pele: bump `TimeWarp.Pele` to 1.0.0-beta.5, which adds `ClassNode.TaggedValues` and
  `ClassMember.Stereotypes` (timewarp-pele task 053). `«Stereotype»` on a class through the
  existing `ClassNode.Annotations`; non-default tags as `{name = value}` lines in
  `ClassNode.TaggedValues`; a property's stereotypes in `ClassMember.Stereotypes`.

- Packages: in the same change, update every other outdated NuGet package in
  `Directory.Packages.props` to its latest version (TimeWarp packages come from the org GitHub
  Packages feed). List each bump in `## Results`. Fix what a bump breaks. A bump that cannot be
  fixed here stays at its old version, with the reason in `## Results`.

## Goal (implementer restatement)

Give Ramani class models UML 2.5.1 profiles (clause 12.3) in the 1A shape that task 580 settled. A
profile is a `[Profile]` class deriving `Profile`. A stereotype is a C# record marked
`[Extends(Metaclass.X)]`; its primary-constructor parameters are its tags, so their defaults are in
metadata. `ApplyProfile<T>()` on the model builder records the ProfileApplication, and
`.Apply(new X(...))` applies a stereotype to a class, an enumeration, the last association and the
last generalization. Constraints are static C# predicates marked `[StereotypeConstraint("Name")]`
and only `Build()` runs them.

Acceptance:

- Runtime: the built definition carries the profile applications and, per element, the applied
  stereotypes with their tag values (given or defaulted). `Build()` reports: a stereotype on a
  metaclass it does not extend (error), an `isRequired` extension missing on an element (error), a
  stereotype whose profile is not applied (error), and a failed constraint (stored on the
  definition as a warning, like CM004). Several stereotypes per element, abstract stereotypes (not
  appliable, the compiler stops `new`) and stereotype generalization (record inheritance; a
  stereotype's extensions and constraints are inherited) work.
- Generator: reads `.Apply(new X(...))` through `ObjectCreationExpressionSyntax` and the semantic
  model: named and positional arguments, omitted arguments from `IParameterSymbol.ExplicitDefaultValue`,
  enum tags mapped back to the member name. The applied stereotypes are equatable
  `(TypeName, EquatableArray<(Name, Constant)>)` on the model. It reports the syntactic rules: wrong
  metaclass, missing `isRequired` application, missing/non-constant/mistyped tag, missing profile
  application.
- Pele: `TimeWarp.Pele` 1.0.0-beta.5. A class shows `«Stereotype»` through `Annotations`, its
  non-default tags as `{name = value}` lines in `TaggedValues`. `ClassMember.Stereotypes` is the slot
  for property stereotypes; properties cannot take `.Apply` until task 043, so this task only wires
  the writer path.
- Every other outdated package in `Directory.Packages.props` moves to its latest version; each bump
  (or why it stays) is listed in `## Results`.
- Tests for each diagnostic, the reader, and the diagram; docs describe the profile DSL.

## Checklist

- [x] Profile, stereotype, extension and application types with the first-cut rules
- [x] Generator reads applications into the equatable model
- [x] Diagnostics with tests
- [x] `TimeWarp.Pele` 1.0.0-beta.5; Pele notation (annotations, tagged-value compartment, property stereotypes)
- [x] Every other outdated NuGet package updated, each bump listed in `## Results`
- [x] Docs

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)
- Groomed: 377453f4-3c61-4feb-990d-156f507795bc (2026-12-09), Pele notation uses the fields timewarp-pele 053 shipped in 1.0.0-beta.5 (Steven); all other outdated NuGet packages roll into this task (Steven 2026-12-09)
- Implemented: ganda task work walk (implement oracle), 2026-12-09
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ea557ad7-2922-418d-b058-c2884650a5ab, max-turns 500, Done — 2026-12-09T02:25:11Z
- Review oracle round 1: general reviewer (claude, model claude-opus-5-5), effort 3, turn cap 200, 2026-12-09.
  1 bug, 1 suggestion, 2 nits open; fix pass requested for M1 to M4.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a0c9dd9d-1be1-497c-bb66-cdbe2df85411, max-turns 200, artifacts general.md, merged.md — 2026-12-09T02:28:38Z
- Fix pass for review round 1 (implement-fix-2 oracle, implementer-claude, claude-opus-5-5), 2026-12-09: M1 to M4 fixed.
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 96a3e859-046e-4b39-819e-64e942064828, max-turns 500, Done — 2026-12-09T02:33:40Z
- Review oracle round 2: general reviewer (claude, model claude-opus-5-5), effort 2, turn cap 120, 2026-12-09.
  Re-verified M1 to M4 as fixed on the fix-pass delta; no new findings. Disposition: clean.

## Results

Ramani class models now support UML 2.5.1 profiles (clause 12.3) in the 1A shape from architecture task
580. A profile is an abstract class that derives `Profile`. It may be named with `[Profile("Name")]`, and it
owns its stereotypes as nested records that derive `Stereotype`. A stereotype's tags are its
primary-constructor parameters, so their defaults are in metadata. `[Extends(Metaclass.X, IsRequired = …)]`
declares the extensions, and `[StereotypeConstraint("Name")]` marks static predicates over the UML model
types. `ApplyProfile<T>()` records the ProfileApplication. `.Apply(new X(...))` works on classes and
enumerations (in the lambda or the nested form), and on associations, aggregations, compositions and
generalizations through a new configure-lambda overload. `Build()` reports CM013 (wrong metaclass), CM014
(missing `isRequired` application, met by a specialization), and CM016 (profile not applied, or the record
is not nested in a profile). It then runs the constraints and records failures as CM017 warnings. The
generator reads every `Apply` through the bound `IObjectCreationOperation`: named and positional
arguments, omitted ones from `IParameterSymbol.ExplicitDefaultValue`, and enum tags mapped back to the
member name. An explicit argument to a nullable value-type tag (`int?`, `Persistence?`) is read from the
operand of its nullable conversion. It stores them as equatable `ClassModelStereotype` / `ClassModelTag` records (a driver test
shows an unrelated edit leaves the extraction cached). It reports CM013, CM014, CM016 and CM015 (a tag that
is missing, not constant, or mistyped, an `Apply` argument that is not `new X(...)`, an object
initializer, an abstract stereotype, or an array tag), and CM010 for a second `ApplyProfile<T>()` of the
same profile. The class diagram draws `«Stereotype»` through
`ClassNode.Annotations`, non-default tags as `{name = value}` lines in Pele 1.0.0-beta.5's
`ClassNode.TaggedValues` (prefixed with `«Name» ` when two stereotypes on one element both have tags),
attribute stereotypes in `ClassMember.Stereotypes`, and association and generalization stereotypes as the
relation label.

Design choices worth a reviewer's eye:

- Stereotypes are nested in their profile class. That is how the profile owns them, so `ApplyProfile` and
  the generator can list the `isRequired` extensions without scanning assemblies.
- Run-time reflection is limited to the `Apply<T>` / `ApplyProfile<T>` type arguments, which carry
  `DynamicallyAccessedMembers`. The trim and AOT analyzers report nothing.
- `ModelAttribute` carries `Stereotypes` (empty) and is a `Metaclass.Property` element now. Applying to
  attributes and association ends waits for their configure lambdas (task 043). The Pele path for
  property stereotypes is wired but has no test input yet. `ModelOperation` is a `Metaclass.Operation`
  element with no stereotypes, so a required `Property` or `Operation` extension reports CM014 on every
  attribute or operation, at run time and in the generator.
- The generator got `InternalsVisibleTo` for the class-model test assembly and a tracking name on the
  extraction step, so the tests read the extracted model.
- `class-model-interpreter.cs` passed the 500-line limit, so the association, generalization and `Apply`
  readers moved to `class-model-interpreter.relationships.cs` (a partial).

Package bumps (`Directory.Packages.props`):

- `TimeWarp.Pele` 1.0.0-beta.4 → 1.0.0-beta.5. beta.5 also carries timewarp-pele task 052's type-stem
  renames (`ClassDb.Classes` → `ClassesOrderedDictionary`, `RenderOptions.Measurer/Icons/Math/Config` →
  `TextMeasurer/IconResolver/MathResolver/PeleConfig`, `StateStmt.Description/Note` →
  `StateDescription/StateNote`, `RelationStmt.State1/2` → `State1StateStmt/State2StateStmt`, the
  `UseCaseModel`/`SequenceDb` dictionaries, `RelationEnd.None` → `NoneRelationEnd`, and others). The
  four Pele adapters and their tests were updated to match. Rendered output is unchanged: the snapshot
  suites pass.
- `Microsoft.AspNetCore.Components.Web` 11.0.0 → 11.0.1.
- `Microsoft.AspNetCore.Components.WebAssembly` 11.0.0 → 11.0.1.
- `Microsoft.AspNetCore.Components.Gateway` 11.0.0 → 11.0.1.
- Already latest, no change: Microsoft.CodeAnalysis.BannedApiAnalyzers 5.6.0,
  Microsoft.CodeAnalysis.Analyzers / CSharp 5.12.0 (also the deliberate floor pin), TimeWarp.Amuru /
  Amuru.Tools 3.0.0-beta.12, TimeWarp.Build.Tasks 2.0.1-beta.2, TimeWarp.Builder 2.1.0-beta.1,
  TimeWarp.Jaribu / Jaribu.TestingPlatform 1.0.0-beta.20, Microsoft.Testing.Extensions.CodeCoverage
  18.12.0, TimeWarp.Taratibu 1.0.0-beta.19 (org feed), TimeWarp.Nuru / Nuru.DevCli 4.0.0-beta.21,
  TimeWarp.SourceGenerators 1.0.0-beta.21, TimeWarp.Terminal 2.0.0-beta.7.
- Stays: `Shouldly` 4.3.0. That is the latest stable release; the only newer builds are
  5.0.0-preview.1/2, a prerelease of the next major, and this repo pins Shouldly to stable.

Gates:

- `./bin/dev build`: passed (Release, whole solution including the Blazor demo and samples).
- The changed test files are project-based Jaribu tests (`JARIBU_MULTI` is defined by the test csproj),
  not standalone runfiles, and this repo's `dev test` takes no file arguments. So each affected test
  project's built runner was run once, and CI runs the full `dev test`:
  - `tests/timewarp-ramani-classes-tests` (new `profiles/profile-application.cs`, `conformance/profiles.cs`,
    `generator/class-model-generator.profiles.cs`, `pele/stereotype-notation.cs`, `examples/domain-profile.cs`,
    `examples/roles-model.cs`; edited `generator/class-model-generator-driver.cs`, `fixture/class-snapshots.cs`,
    `pele/*.cs`): 158 passed, 0 failed.
  - `tests/timewarp-ramani-pele-tests` (edited `adapter/statement-writer.cs`, `fixture/snapshots.cs`): 36 passed.
  - `tests/timewarp-ramani-usecases-tests` (edited `pele/use-case-snapshots.cs`): 45 passed.
  - `tests/timewarp-ramani-interactions-tests` (edited `pele/sequence-snapshots.cs`): 35 passed.
- `deps check`: this dev CLI has no such command. Restore and build on the bumped versions passed.

Review disposition: **clean**. 2 rounds, roster general (round 1 effort 3, round 2 effort 2). Final counts:
bug 1 fixed, suggestion 1 fixed, nit 2 fixed; 0 open, 0 wontfix. Round 2 re-verified M1 to M4 on the fix-pass
delta (`2a4fbf2`) against the recorded fix-pass gates and raised nothing new. Paths:
`review/review-framework.md`, `review/round-2/merged.md` (last), `review/disposition.md`.

Review (round 1 fixed in the fix pass, round 2 clean):

- Round 1, effort 3, roster: general. 1 bug, 1 suggestion, 2 nits, all fixed in the fix pass:
  - M1: `ProfileInterpreter.Constant` reads the operand of a conversion to `Nullable<T>` and converts it
    to the underlying type (the enum's underlying type for an enum tag), so `int?`, `long?` and `Enum?`
    arguments are read, not CM015. Generator and run-time tests cover `int?`, `Persistence?` and `long?`.
  - M2: `ModelOperation` implements `IStereotypedElement` (`Metaclass.Operation`, no stereotypes), and both
    rule sets list each operation as an element, so a required Operation extension reports CM014.
    Generator and run-time tests added; docs say so.
  - M3: the generator reports CM010 for a repeated `ApplyProfile<T>()` and skips the duplicate.
  - M4: a generator test for a stereotype record outside any profile (CM016) on its own.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

Fix pass gates:

- `./bin/dev build`: passed.
- `tests/timewarp-ramani-classes-tests` runner (edited `generator/class-model-generator.profiles.cs`,
  `profiles/profile-application.cs`; project-based Jaribu, not standalone runfiles): 164 passed, 0 failed.

Audit fix pass (analyzer-suppressions): the failing chains in `conformance/profiles.cs` now start from a
builder variable, the pattern `profiles/profile-application.cs` already uses, so the generator does not
read them and the `[conformance/profiles.cs]` CM013, CM014 and CM016 severity overrides are removed from
`tests/timewarp-ramani-classes-tests/.editorconfig`. The run-time throws stay the test; the generator side
of those ids stays covered by `generator/class-model-generator.profiles.cs`.

- `./bin/dev build`: passed, no CM013, CM014 or CM016 reported.
- `tests/timewarp-ramani-classes-tests` runner (edited `conformance/profiles.cs`; project-based Jaribu,
  not a standalone runfile): 164 passed, 0 failed.

### How to validate

Smoke:

1. `./bin/dev build`
2. `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests`
3. Read `documentation/class-model-profiles.md` and `tests/timewarp-ramani-classes-tests/examples/roles-model.cs`.

Expect:

- The build succeeds with no CM013 to CM016 from `roles-model.cs` or `conformance/profiles.cs`. The
  conformance fixtures build each failing chain from a builder variable, so the generator does not read
  them and no `.editorconfig` override is needed.
- 164 class-model tests pass, including `Profiles_Given_` (CM013, CM014, CM016 throws; a
  specialization meets a required extension), `ProfileApplication_Given_` (tags given and defaulted,
  enum tags, nullable tags, a required Operation extension, `Has<Entity>()` through generalization, CM017
  warning), `ClassModelGeneratorProfiles_Given_` (reader values including nullable tags, CM013 to CM016,
  CM014 on an operation, CM010 on a repeated `ApplyProfile`, cached extraction on an unrelated edit) and `StereotypeNotation_Given_`
  (`«AggregateRoot»`, `{Table = "roles"}`, default tags left out, `«Owned»` on the relation).
- The Pele, use-case and interaction suites pass on TimeWarp.Pele 1.0.0-beta.5 with unchanged snapshots.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Fix pass (implement-fix-2): M1, M2, M3, M4 fixed
- Round 2: Done
