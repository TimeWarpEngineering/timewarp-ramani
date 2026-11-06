# Add instance specifications to the Ramani class model DSL so object models are the conformance fixtures

## Description

UML 2.5.1 `InstanceSpecification` and `Slot` (clause 9.8), drawn as object diagrams. An
object model is a concrete example that conforms to a class model: one sample journal
entry with its lines, accounts, and FX rate. In Ramani the traces are the tests; for class
models the instances are the tests. They double as documentation and as the fixtures the
class invariants run against.

Builds on the class model DSL from task 001. Reuses its types, validator, and renderer.

## Requirements

- Fluent builder `ObjectModel.Of(LedgerModel.Definition()).Instance<JournalEntry>("je-1", ...)`
  with slots for attributes and links for association ends, producing an immutable
  `ObjectModelDefinition` bound to one `ClassModelDefinition`.
- Conformance validator: every instance names a concrete class in the model, every slot
  names a declared attribute with a value of the right type, every link honors the
  association's multiplicities, composites have exactly one owner, and each class
  `Invariant(...)` evaluates true for the instance. Each rule has a failing-input test.
- Materialize: an object model produces the generated records from task 001, so a fixture
  written as a model is also a usable C# object graph in tests.
- Pele renderer `RamaniObjectDiagram.Render(...)` producing an SVG object diagram.
- Example: the balanced sample journal entry and an unbalanced one; the second is a
  conformance violation naming the invariant.
- Repo audit passes. tw-csharp conventions throughout.

## Goal (implementer restatement)

Let a test author write a concrete object graph (UML instance specifications, slots and links)
against a built 001 class model, have Ramani check that the graph conforms to the model, turn the
graph into the generated C# records, and draw it as an SVG object diagram.

Acceptance criteria, as I read them:

1. `ObjectModel.Of(classModel).Instance<T>("name", i => i.Slot(...).Link(...)) ... .Build()` yields
   an immutable `ObjectModelDefinition` bound to that `ClassModelDefinition`. `T` is a generated
   record; the instance's class is the record's model class.
2. A conformance validator with one rule id per check, each with a failing-input test:
   unknown class, abstract class, unknown slot attribute, wrong slot value type, attribute
   multiplicity (including a missing required slot), bad link (unknown role, unknown or
   non-conforming target, duplicate), link multiplicity, composite owner (exactly one owner when
   the part end requires it, never two), and a false class invariant (named in the message).
3. Materialize: the object model produces the generated records from 001 (AOT-safe, no reflection),
   so a fixture is a usable C# object graph whose `Violations()` runs the real invariant.
4. `RamaniObjectDiagram.Render(...)` in the Pele package draws the instances and links as SVG.
5. Examples: a balanced sample journal entry (conforms) and an unbalanced one whose only finding
   is the `DebitsEqualCredits` violation.
6. `ganda repo audit` passes; tw-csharp conventions throughout.

Design choices made here: the generator now makes every record implement
`IModelRecord<TSelf>` (static abstract `ClassName`, `Materialize(InstanceReader)`, `Violations`),
which is how the runtime library builds records and evaluates string invariants without
reflection. `Build()` throws on structural errors (OM001–OM008) like `ClassModelBuilder.Build`;
invariant violations (OM009) are kept on `Diagnostics`, because a deliberately broken fixture
is a legitimate negative example.

## Checklist

- [x] Read the 001 builder, validator, generator, and renderer as landed
- [x] `ObjectModel` builder and `ObjectModelDefinition`
- [x] Conformance validator with failing-input tests
- [x] Materialize object model to generated records
- [x] Pele object diagram renderer
- [x] Balanced and unbalanced journal entry examples as tests
- [ ] PR open, CI green

## Results

### What landed

- **Runtime (`TimeWarp.Ramani.Classes`)**: `ObjectModel.Of(classModel)` / `ObjectModel.Ref(name)`,
  `ObjectModelBuilder` (`Instance<T>(name)` + `Done()`, or `Instance<T>(name, configure)`), `InstanceBuilder`
  (`Slot(attribute, params values)`, `Link(role, params targets)`), immutable `ObjectModelDefinition`
  (`ClassModel`, `Instances`, `Links`, `Diagnostics`, `Materialize()`, `Materialize<T>(name)`),
  `ObjectGraph`, `ObjectModelValidator`, and the UML types `InstanceSpecification`, `Slot`, `InstanceLink`
  and `InstanceValue`.
- **Conformance rules**: OM001 the instance names a class in the model (not an enumeration); OM002 that class is concrete;
  OM003 the slot names a declared or inherited attribute (with a "write it as a Link" hint);
  OM004 the value type fits (C# aliases, model enumerations by literal, model classes by `Ref` or record, base types walked);
  OM005 the attribute multiplicity holds, including a missing required slot; OM006 the link resolves
  (role, target, target class) and is declared once; OM007 the end multiplicity holds; OM008 a composite part has exactly
  one owner (none is allowed when the part end is 0..1) and ownership has no cycle; OM009 a class invariant holds.
  `Build()` throws on OM001 to OM008, the way `ClassModelBuilder.Build` throws. OM009 is kept on `Diagnostics`.
- **Generator**: every emitted record now implements `IModelRecord<TSelf>` explicitly (static `ClassName`,
  `Materialize(InstanceReader)` and `Violations`). That is how the runtime builds records and runs the string
  invariants without reflection, so it stays AOT and trim safe. Abstract records throw from `Materialize`.
- **Materialize**: one direction of each link holds the full record: End1 to End2, the declared direction
  (whole to part, and the side written first). The back-reference holds a *shell*: the same attributes,
  empty collections, and shells for single navigations. That is the 001 hand-written trace pattern, done
  automatically. Full records are memoized, so two lines that post to one account share its record.
  On a required one-to-one loop, the innermost shell's back pointer is null.
- **Pele**: `RamaniObjectDiagram.Render/ToStateDb` with `ObjectDiagramOptions`. Each instance is drawn as
  `name : Class` with `Attribute = value` lines. Links are edges labeled with both roles and
  «composition» or «aggregation». The id allocation and statement helpers moved out of
  `ClassDiagramWriter` into the shared `PeleIds` and `PeleStatements` classes.
- **Examples**: `LedgerObjects.Balanced()` debits 100 EUR at rate 1 and credits 50 USD at rate 2, and it
  conforms. `LedgerObjects.Unbalanced()` credits 40 USD, and its only finding is
  `OM009 … violates invariant 'DebitsEqualCredits'`. `RosterModel` is a second small model that covers
  multi-valued and optional slots, a required composite owner, a one-to-one pair, and a self-composition.
- **Glossary**: added the terms Object model, Instance specification, Slot, Link, Materialize and Shell.

### Tests

- New: `objects/ledger-objects.cs`, `objects/classifier-conformance.cs`, `objects/slot-conformance.cs`,
  `objects/link-conformance.cs`, `objects/roster-materialize.cs`, `objects/object-builder.cs`,
  `pele/ledger-object-diagram.cs`. The generator emit test also asserts the `IModelRecord`
  members and that the generated code compiles without errors.
- `./bin/dev test`: 584 passed, 0 failed.

### Review fix (round 1, M1)

- CM007 now covers the lineage. A specific class may not reuse an attribute or role name that a general
  declares, at any depth. That covers attribute over attribute, role over role, and attribute over role.
  `DefinitionValidator` makes `Build()` throw. `GeneratorModelValidator` reports the same CM007 and emits nothing,
  so a redeclared inherited `Name` is a generator diagnostic, not a CS1912 in the consumer. Why reject instead of
  "most specific wins": UML 2.5.1 7.8.10 counts inherited members as members that must stay distinguishable, and
  Ramani has no `{redefines}`. A hiding C# property would also break when the hidden member is `required`.
- `ClassHierarchy.FindEnd` walks the ancestry most specific first, so a general's end can never shadow a specific
  one, even on a draft.
- Tests: `conformance/inherited-members.cs` (4 failing inputs, CM007 silenced on that file only in the test
  `.editorconfig`). The generator diagnostics suite gained a redeclared-attribute CM007 test, a redeclared-role
  CM007 test, and a distinct-names subclass that compiles with each lineage member assigned once.

### How to validate

- **Smoke**: `./bin/dev test` from the task worktree. To look at only the new suites, run
  `dotnet run --project tests/timewarp-ramani-classes-tests -c Release`.
- **Expect**: every suite passes. The classes suite reports 84 succeeded and 0 failed (591 across `./bin/dev test`). In particular
  `LedgerObjects_Given_.Unbalanced_Should_ViolateDebitsEqualCredits` sees exactly one OM009 finding that names
  `DebitsEqualCredits` and `je-2`, and `Materialize_Should_BuildTheGeneratedRecords` gets a `JournalEntry`
  with two lines whose `Violations()` is empty. `InheritedMembers_Given_.RedeclaredAttribute_Should_FailCm007`
  sees `'Child' redeclares 'Name', which it inherits from 'Base'`. `ganda repo audit` reports
  "Repository passes all audit checks."

### Follow-ups and risks

- `class-model-emitter.cs` and `object-model-validator.cs` are both 474 lines, close to the 500-line cap.
  Task 005, which splits the generator files, should include the emitter.
- Generated records now carry the `IModelRecord<TSelf>` base. A consumer's hand-written partial of a
  generated record must not declare its own explicit `IModelRecord` members.
- Shells are an inherent limit of immutable records with cycles. A test that walks a back-reference
  (`line.Entry.Lines`) sees an empty collection, not the full entry.

### Review

- Rounds: 2. Roster: general. Round 1 effort 3, session `01a1b0e2-26d1-7170-ab4c-863cf4d2f057`. Round 2 effort 2, turn cap 120, session `01a1b0f8-06d7-70d3-9551-4d4896ec59d0` (2026-11-06).
- Final counts: bug 0 open, 1 fixed, 0 wontfix. Suggestions 0. Nits 0.
- Disposition: **clean**. M1 is fixed. Round 2 found no new issues. No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- The implementer restatement matches the original task. No misread recorded.
- Round 2 re-check: `dotnet run --project tests/timewarp-ramani-classes-tests -c Release` — 84 passed, 0 failed. Full `./bin/dev test` and `ganda repo audit` were not re-run this round. The fix pass recorded `./bin/dev test` 591/591 and a clean audit.

## Depends on

- 001

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)
- Implemented: ganda task work implement oracle, Claude Opus 5.5 (2026-11-06). Gates: `./bin/dev test`
  584/584 green, `./bin/dev build` with no new warnings, `ganda repo audit` clean (38 pass, 0 fail).
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3588ed54-1feb-446a-8edd-0a366ec51a6d, max-turns 500, Done — 2026-11-06T12:42:04Z
- Review oracle: round 1 general reviewer (grok, vendor xai, model grok-4.7), session 01a1b0e2-26d1-7170-ab4c-863cf4d2f057, effort 3, turn cap 200, open finding M1 — 2026-11-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b0e2-26d1-7170-ab4c-863cf4d2f057, max-turns 200, artifacts general.md, merged.md — 2026-11-06T12:59:53Z

- Fix pass round 1 (implement-fix-2 oracle), Claude Opus 5.5 (2026-11-06): M1 fixed (CM007 across the lineage,
  `FindEnd` most specific first). Gates: `./bin/dev test` 591/591, `./bin/dev build` succeeded, `ganda repo audit` clean.
- Review oracle round 2: general reviewer (grok, vendor xai, model grok-4.7), session `01a1b0f8-06d7-70d3-9551-4d4896ec59d0`, effort 2, turn cap 120, disposition clean — 2026-11-06

## Review

- Round 1: Blocked — open M1
- Round 1 fix pass: M1 fixed. See the disposition notes in `review/round-1/merged.md`.
- Round 2: Done
## Notes

- Origin: Steve asked 2026-11-06 what else from UML 2.5 the agent wants after class diagrams.
  Answer: instance specifications first, operation pre/postconditions second (see 004).
  Activity, sequence, package, component, deployment, use case, and profile diagrams are
  deliberately not planned; see the 001 Notes.
