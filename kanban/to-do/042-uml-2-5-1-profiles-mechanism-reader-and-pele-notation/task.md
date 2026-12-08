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
- Pele, with the `TimeWarp.Pele` package this repo already references: `«Stereotype»` through
  the existing `ClassNode.Annotations`; non-default tags as `{name = value}` lines in
  `ClassNode.Members`; a property stereotype as `«Stereotype»` text in that property's member
  line. `ClassNode` and `ClassMember` are Pele types, so a tag compartment and a stereotype field
  on `ClassMember` are timewarp-pele task 053. This task does not wait for it. Switching to those
  fields after the Pele release is a follow-up.

## Checklist

- [ ] Profile, stereotype, extension and application types with the first-cut rules
- [ ] Generator reads applications into the equatable model
- [ ] Diagnostics with tests
- [ ] Pele notation (annotations, tag lines and property stereotype as member text)
- [ ] Docs

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)
- Groomed: 377453f4-3c61-4feb-990d-156f507795bc (2026-12-09), Pele notation scoped to the current package; the rest is timewarp-pele 053 (Steven)
