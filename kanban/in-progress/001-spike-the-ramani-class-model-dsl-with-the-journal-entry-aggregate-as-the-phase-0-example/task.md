# Spike the Ramani class model DSL with the journal entry aggregate as the phase-0 example

## Description

Ramani (Swahili: map) is the home for TimeWarp's UML modeling DSLs. The behavioral
state machine DSL (`TimeWarp.Ramani`, UML 2.5.1 chapter 14) exists today in
timewarp-taratibu and moves here under its own task. This task adds the second
modeling kind: a **UML 2.5.1 class model** (chapters 9 to 11) authored as fluent C#,
the same way `Machine.Named<TState, TContext>(...)` authors a state machine.

The spike exists to prove the shape, not to finish the language. Its phase-0 example
is the **journal entry aggregate** from timewarp-financial: `JournalEntry` composed of
`JournalLine`s, each referencing an `Account` from a `ChartOfAccounts`, carrying a
`Money` value and an FX rate. That aggregate was chosen because it carries the
constraint that matters most in accounting (debits equal credits) and so forces the
design to answer how invariants are expressed.

Why a DSL and not a drawing tool: the model has to be diffable text in git, checkable
by tests, the source for generated code, and renderable on demand. StarUML and EA
files satisfy none of those for an agent. The earlier timewarp-uml-mcp StarUML
experiment is superseded by this approach.

## Requirements

- Fluent builder `ClassModel.Named("ledger")` producing an immutable `ClassModelDefinition`,
  mirroring `Machine.Named(...).Build()` in style, naming, and conformance-test layout.
- Elements covered in the spike: class (concrete and abstract), attribute with type and
  multiplicity, association with role names and multiplicities at both ends, composition,
  aggregation, generalization, enumeration, and an `Invariant(...)` clause holding a C#
  predicate per class. Operations, interfaces, templates, and packages are out of scope.
- A `DefinitionValidator` with UML conformance rules (multiplicity well-formedness, a
  composite part has at most one owner, no generalization cycles, abstract leaf warning),
  each rule covered by a failing-input test. A check is green only when a failing input fails.
- Source generator emitting the C# records for each class in the model so the model is the
  source of truth. Follow the `TimeWarp.Ramani.Generators` pattern.
- Pele renderer `RamaniClassDiagram.Render(LedgerModel.Definition())` producing an SVG
  class diagram, matching `RamaniStateDiagram.Render`.
- Example `LedgerModel` with the journal entry aggregate and the debits-equal-credits
  invariant, plus traces-as-tests the way `worktree-gc.traces.cs` does for machines.
- Package layout decision recorded in Notes: proposed `TimeWarp.Ramani.Classes`,
  `TimeWarp.Ramani.Classes.Generators`, `TimeWarp.Ramani.Classes.Pele`, next to the
  state machine packages once they arrive.
- Repo audit passes. tw-csharp conventions throughout.

## Checklist

- [ ] Read `TimeWarp.Ramani` builder, validator, generator, and Pele renderer in timewarp-taratibu to mirror their shape
- [ ] Write the `LedgerModel` example first, as the target the DSL must express
- [ ] Builder and `ClassModelDefinition`
- [ ] `DefinitionValidator` rules with failing-input tests
- [ ] Source generator emitting records from the model
- [ ] Pele SVG renderer for class diagrams
- [ ] Traces-as-tests for the invariant (balanced entry passes, unbalanced entry is a violation)
- [ ] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Depends on

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)

## Notes

- Origin of the ask: Steve, 2026-11-06, while planning the timewarp-financial domain model.
  Class model plus behavioral state machine covers the design work that matters; sequence
  and activity diagrams are not planned. Document lifecycles (journal entry draft, posted,
  reversed; VAT return; period close) will be Ramani state machines in timewarp-financial.
- Open question: whether Fowler posting rules belong in the class model as a first-class
  element or stay as a separate rules table that references model elements. Decide in the spike.
- Open question: does the state machine package become `TimeWarp.Ramani.State` once the class
  DSL lands, or does `TimeWarp.Ramani` stay the machine package? Not blocking the spike.
- Consumer: timewarp-financial. Its REA model (resources, events, agents) is the first full
  model after the spike.
