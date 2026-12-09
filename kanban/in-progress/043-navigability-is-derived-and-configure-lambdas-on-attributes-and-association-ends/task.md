# Navigability, isDerived, and configure lambdas on attributes and association ends

## Description

Add three UML features Ramani lacks that the Role pilot needs (architecture task 580, gaps G1 to
G3).

Source: timewarp-architecture task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

- **G1 navigability.** A non-navigable association end (owned by the association, UML 2.5.1
  §11.5.3.1). A composition part such as `PermissionGrant` must not get a back-reference to
  `Role`. This answers Ramani task 001's open question about required back-reference "shells".
- **G2 `isDerived`.** A derived property, drawn `/Name` (Role's `IsProductRole`).
- **G3 configure lambdas.** `Attribute(..., configure)` and a configure lambda on association
  ends, so `.Apply(...)` (profiles task) can reach Property.

## Goal (implementer restatement)

Close Ramani gaps G1 to G3 from architecture task 580, so the Role pilot can be modeled faithfully.

- **G1, navigability.** An association end can be non-navigable (UML 2.5.1 §11.5.3.1: the end is
  owned by the association, not by the class). In the DSL an end gets a configure lambda with
  `NonNavigable()`. A non-navigable end's role is not a property of the owning class: the generator
  emits no property and no `Materialize` read for it, the class diagram leaves it out of the
  attribute compartment and draws an open arrowhead toward the navigable end when exactly one end is
  navigable, and the generator's member-path check (CM012) does not let a condition walk it. Links in
  object models still name either end (a UML link is an association instance either way). This
  answers task 001's question about required back-reference shells: a composition part such as
  `PermissionGrant` no longer has to point back at `Role`.
- **G2, `isDerived`.** An attribute can be derived (`Derived()` in its configure lambda). The
  generator emits it as a `partial` get-only property that hand-written code implements, and
  `Materialize` does not set it. Pele draws it `/Name`. An object model does not give it a slot
  (OM005 skips it; a slot on it is an error).
- **G3, configure lambdas.** `Attribute(name, type[, multiplicity], configure)` and a configure
  lambda per association end (`end1`/`end2` on `Association`, `wholeEnd`/`partEnd` on `Aggregation`
  and `Composition`). Both take `.Apply(new X(...))`, so a `Property` stereotype reaches attributes
  and association ends. The profile rules (CM013, CM014, CM016, CM017) and the generator's copies
  list association ends as `Property` elements. Pele draws an end's stereotypes on the end label.

Acceptance:

- Runtime model: `ModelAttribute.IsDerived` and `.Stereotypes`; `AssociationEnd.IsNavigable`,
  `.Stereotypes`, `IStereotypedElement` with `Metaclass.Property`.
- Generator: reads the new lambdas and calls (named or positional), reports CM010 for unknown calls
  inside them, carries the flags and stereotypes in the equatable model, and emits as above.
- Pele: `/` prefix, end stereotypes on end labels, no attribute line for a non-navigable role, an
  arrowhead for one-way navigability.
- Tests for runtime, generator, object model and diagram; `documentation/class-model-profiles.md`
  and the class-model docs describe the new DSL.

## Checklist

- [x] Non-navigable association end in the DSL, interpreter, emitter and Pele
- [x] `isDerived` on Property in the DSL, emitter and Pele (`/` prefix)
- [x] Configure lambdas on attributes and association ends; `.Apply` on Property
- [x] Tests and docs

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), filed from a timewarp-architecture session (task 580 fold-in)
- Implemented: ganda task work walk (implement oracle, implementer-claude, claude-opus-5-5), 2026-12-09
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7cf6b6c2-c00e-493d-a070-3219766398aa, max-turns 500, Done — 2026-12-09T03:07:13Z
- Review round 1: review oracle (claude, claude-opus-5-5), effort 3, roster general, 2026-12-09 — 1 open bug (M1), fix pass requested
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 96c92d3f-003a-4d5b-b26f-82715a3b8109, max-turns 200, artifacts general.md, merged.md — 2026-12-09T03:09:41Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c676693c-fd3f-4c37-b432-3e4b363f8d9e, max-turns 500, Done — 2026-12-09T03:12:40Z
- Review round 2: review oracle (claude, claude-opus-5-5), effort 2, roster general, 2026-12-09 — 0 open, disposition clean

## Depends on

- 042

## Results

Ramani class models now cover gaps G1 to G3 from architecture task 580. Attributes take a configure
lambda: `Attribute(name, type, configure)` and `Attribute(name, type, multiplicity, configure)` with an
`AttributeBuilder` that offers `Apply(new X(...))` and `Derived()`. Association ends take one optional
lambda each (`end1`/`end2` on `Association`, `wholeEnd`/`partEnd` on `Aggregation` and `Composition`,
followed by the association's own optional `configure`), with an `AssociationEndBuilder` that offers
`Apply(new X(...))` and `NonNavigable()`. The existing six- and seven-argument overloads are unchanged
and still bind first. `ModelAttribute` gains `IsDerived`. `AssociationEnd` gains `IsNavigable` and
`Stereotypes` and is now an `IStereotypedElement` with `Metaclass.Property`, so the profile rules
(CM013, CM014, CM016, CM017) and the generator's copies cover association ends as Properties, navigable
or not. A non-navigable end (UML 2.5.1 §11.5.3.1) gives its type no property: the generator emits none and
no `Materialize` read, so a composition part such as `PermissionGrant` no longer points back at `Role`
and needs no back-reference shell. That answers task 001's open question. A derived attribute is emitted
as `public partial T Name { get; }` for hand-written code to implement, is not set by `Materialize`, and
takes no slot in an object model (no OM005 when missing, OM003 when given). The generator reads the new
lambdas through the bound overload, so named and positional arguments read the same, and reports CM010
for an unknown call in them. CM012 refuses a condition that walks a non-navigable end and says why. The
class diagram draws `/Name` for a derived attribute, leaves a non-navigable role out of its type's
compartment, prefixes end labels with the end's stereotypes (`«OwnedEnd» Permissions 0..*`), puts a
navigable end's stereotypes on its role line, and draws an open arrowhead toward the navigable side when
exactly one end is navigable (a composition keeps its diamond at the whole).

Design choices worth a reviewer's eye:

- A non-navigable end's role still counts as a member name for CM007 and CM008, and a link in an object
  model may still name it, so object models stay unambiguous. OM007 and OM008 still check its
  multiplicity, because UML multiplicity constrains links whatever the navigability.
- No diagnostic for an association with both ends non-navigable. UML allows it; the diagram then draws
  no arrowheads, the same as two navigable ends.
- The new overloads use optional end parameters. C# prefers the older overloads when they bind with no
  omitted optional parameter, so existing chains keep their meaning. A seventh positional lambda that
  only calls `Apply` still configures the association.
- `class-model-interpreter.cs` would have passed 500 lines, so `ReadAttribute` moved to
  `class-model-interpreter.attributes.cs` (a partial).
- New doc `documentation/class-model-properties.md`; `documentation/class-model-profiles.md` and the
  readme updated.

Gates:

- `./bin/dev build`: passed (Release, whole solution). `./bin/dev build --clean` also passed. The new
  test files raise TW0007 (move a using to global-usings.cs), the same as every existing file in the
  classes test project, which has no global-usings.cs. No other new warning.
- The test files are project-based Jaribu tests (`JARIBU_MULTI` is set by the test csproj), not
  standalone runfiles, and this repo's `dev test` takes no file arguments. Each affected project's built
  runner was run once; CI runs the full `dev test`:
  - `tests/timewarp-ramani-classes-tests` (new `examples/grants-model.cs`, `profiles/property-configure.cs`,
    `objects/grants-objects.cs`, `generator/class-model-generator.navigability.cs`,
    `pele/navigability-notation.cs`): 191 passed, 0 failed.
  - `tests/timewarp-ramani-pele-tests` (covers `ClassDiagramWriter` through `component/class-diagram.cs`):
    36 passed, 0 failed.
- `deps check`: not applicable; no package reference changed (and this dev CLI has no such command).

No UI page changed (no .razor, .css or web project file), so no screenshot evidence.

Review round 1, effort 3, roster general. Counts: bug 1 fixed, suggestion 0, nit 0. M1 (fixed in the
fix pass): `ObjectMaterializer` shelled the End2 navigation even when End1 was non-navigable, so a one-way
association navigable only from End2 materialized shells. It now records a navigation only for a
navigable end, and marks End2's navigation as the back-reference only when End1 is navigable too; the
Design region says so. `GrantsModel` gains `Reviewer` and
`.Association("Role", "Reviewers", "0..*", "Reviewer", "Reviews", "0..*", end1: NonNavigable)`, and
`GrantsObjects_Given_.NonNavigableEnd1_Should_GiveTheEnd2NavigationFullRecords` asserts
`Reviews[0].Permissions` holds both grants. That test failed (1 failed, 191 passed) with the fix reverted
and passes with it. Paths: `review/review-framework.md`, `review/round-1/general.md`,
`review/round-1/merged.md`.

Fix pass gates (round 1, M1):

- `./bin/dev build`: passed. No new warning beyond the TW0007 already noted on the edited test files.
- `./tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests` (covers
  `object-materializer.cs`, edited `examples/grants-model.cs` and `objects/grants-objects.cs`): 192
  passed, 0 failed.
- `./tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests`: 36 passed, 0 failed.

Review disposition: **clean**. 2 rounds, roster general (round 1 effort 3, round 2 effort 2). Final
counts: bug 1 fixed (M1), suggestion 0, nit 0. No open findings, no wontfix, no escalation. Round 2
re-verified M1 by reading the fix delta (167c332) and found nothing new. Paths:
`review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

- `./bin/dev build`
- `./tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests`
- `./tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests`

Expect:

- The build succeeds. The classes test project compiles the records the generator emits from
  `examples/grants-model.cs`: `Role` with a hand-implemented `partial bool IsProductRole`, and
  `PermissionGrant` with no `Role` property.
- The classes runner reports 192 passed, including `PropertyConfigure_Given_`, `GrantsObjects_Given_`
  (with `NonNavigableEnd1_Should_GiveTheEnd2NavigationFullRecords`),
  `ClassModelGeneratorNavigability_Given_` and `NavigabilityNotation_Given_`. The Pele runner reports 36
  passed.

## Review

- Round 1: Blocked — open M1
- Round 1 fix pass: M1 fixed (implement-fix-2, 2026-12-09)
- Round 2: Done
