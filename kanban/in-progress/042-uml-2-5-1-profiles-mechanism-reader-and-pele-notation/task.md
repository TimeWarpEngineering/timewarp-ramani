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

- [ ] Profile, stereotype, extension and application types with the first-cut rules
- [ ] Generator reads applications into the equatable model
- [ ] Diagnostics with tests
- [ ] `TimeWarp.Pele` 1.0.0-beta.5; Pele notation (annotations, tagged-value compartment, property stereotypes)
- [ ] Every other outdated NuGet package updated, each bump listed in `## Results`
- [ ] Docs

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)
- Groomed: 377453f4-3c61-4feb-990d-156f507795bc (2026-12-09), Pele notation uses the fields timewarp-pele 053 shipped in 1.0.0-beta.5 (Steven); all other outdated NuGet packages roll into this task (Steven 2026-12-09)
