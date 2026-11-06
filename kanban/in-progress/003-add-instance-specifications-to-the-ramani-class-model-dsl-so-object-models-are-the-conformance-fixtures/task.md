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

## Checklist

- [ ] Read the 001 builder, validator, generator, and renderer as landed
- [ ] `ObjectModel` builder and `ObjectModelDefinition`
- [ ] Conformance validator with failing-input tests
- [ ] Materialize object model to generated records
- [ ] Pele object diagram renderer
- [ ] Balanced and unbalanced journal entry examples as tests
- [ ] PR open, CI green

## Depends on

- 001

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)

## Notes

- Origin: Steve asked 2026-11-06 what else from UML 2.5 the agent wants after class diagrams.
  Answer: instance specifications first, operation pre/postconditions second (see 004).
  Activity, sequence, package, component, deployment, use case, and profile diagrams are
  deliberately not planned; see the 001 Notes.
