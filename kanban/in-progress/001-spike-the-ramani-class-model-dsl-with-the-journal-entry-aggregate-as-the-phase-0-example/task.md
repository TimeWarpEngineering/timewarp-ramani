# Spike the Ramani class model DSL with the journal entry aggregate as the phase-0 example

## Goal (implementer restatement)

Prove a fluent UML class-model DSL in this repo by modeling the journal entry aggregate, not by finishing the language. `ClassModel.Named("ledger").Build()` must yield an immutable `ClassModelDefinition` in the same style as `Machine.Named(...).Build()`. The spike covers concrete and abstract classes, attributes with type and multiplicity, associations with role names and multiplicities at both ends, composition, aggregation, generalization, enumerations, and a per-class `Invariant(...)` whose body is a C# predicate. Operations, interfaces, templates, and packages stay out. `DefinitionValidator` enforces multiplicity well-formedness, at most one composite owner for a part, and acyclic generalization, and it warns on an abstract class with no subclass. Each of those rules has a test whose input is illegal, and the test passes only when that input is rejected or warned. A source generator, shaped like `TimeWarp.Ramani.Generators`, emits the C# records from the model. `RamaniClassDiagram.Render(LedgerModel.Definition())` draws an SVG through Pele the way `RamaniStateDiagram.Render` does. `LedgerModel` is the journal entry example, and trace tests show a balanced entry satisfying debits-equal-credits and an unbalanced entry reporting that invariant. Notes record the package layout (`TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.Classes.Generators`, `TimeWarp.Ramani.Classes.Pele`) and the open design questions. `ganda repo audit` passes, and the C# follows tw-csharp. Opening the PR and waiting on CI belong to the host, not this walk.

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

- [x] Read `TimeWarp.Ramani` builder, validator, generator, and Pele renderer in timewarp-taratibu to mirror their shape
- [x] Write the `LedgerModel` example first, as the target the DSL must express
- [x] Builder and `ClassModelDefinition`
- [x] `DefinitionValidator` rules with failing-input tests
- [x] Source generator emitting records from the model
- [x] Pele SVG renderer for class diagrams
- [x] Traces-as-tests for the invariant (balanced entry passes, unbalanced entry is a violation)
- [x] Record package layout and open design questions in Notes
- [ ] PR open, CI green

## Depends on

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)
- Implementation: 01a1ad33-0b5b-71d1-9c1e-29c58b417249 (2026-11-06). `ganda repo audit --fix` copied `assets/logo.png` from the template. The interpreter's open class and enumeration types moved to their own files so `class-model-interpreter.cs` is under the 500-line cap.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1ad33-0b5b-71d1-9c1e-29c58b417249, max-turns 500, Done — 2026-11-05T20:07:03Z

## Notes

- Origin of the ask: Steve, 2026-11-06, while planning the timewarp-financial domain model.
  Class model plus behavioral state machine covers the design work that matters; sequence
  and activity diagrams are not planned. Document lifecycles (journal entry draft, posted,
  reversed; VAT return; period close) will be Ramani state machines in timewarp-financial.
- Package layout: `TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.Classes.Generators`, and
  `TimeWarp.Ramani.Classes.Pele` in `source/timewarp-ramani-classes`,
  `source/timewarp-ramani-classes-generators`, and `source/timewarp-ramani-classes-pele`.
  The example and the tests live in `tests/timewarp-ramani-classes-tests` so the generator
  runs as an analyzer on `LedgerModel`.
- State-machine package: when the machines move here, keep the namespace `TimeWarp.Ramani`.
  That is a relocation, not a rename. `TimeWarp.Ramani.Classes` is the class DSL.
  `TimeWarp.Ramani.State` would be a later breaking rename and does not block the spike.
- Fowler posting rules stay a separate table that references `Account`, `EntrySide`, and
  `Money`. They are behavior. Chapters 9 to 11 do not have a slot for them, so the spike
  does not add a posting-rule element.
- An invariant predicate is a C# boolean expression string. The generated record does not
  exist in the compilation that contains the chain, so the generator pastes the expression
  into `Violations()`. `DebitsEqualCredits` compares each line's amount times its FX rate.
- Pele 1.0.0-beta.1 draws state diagrams only, and `RenderResult` is constructed inside Pele.
  `RamaniClassDiagram.Render` calls `PeleRenderer.RenderState`. A class is a compartment and
  a relationship is a labeled edge. The SVG does not draw composition diamonds or
  generalization triangles.
- End 1 of a composition or aggregation is the whole, and end 2 is the part. CM002 counts
  how many compositions list a type as the part. `ChartOfAccounts` aggregates `Account`, so
  the account is not a second owner of `JournalLine`.
- Conformance fixtures contain the illegal chains on purpose. The test project sets those
  CM ids to severity none so the project compiles and the runtime throw is the check. The
  in-process driver does not load that editorconfig and still asserts the diagnostic id.
- `global.json` selects the Microsoft.Testing.Platform runner. SDK 11 rejects `dotnet test`
  of an MTP project without it.
- Consumer: timewarp-financial. Its REA model (resources, events, agents) is the first full
  model after the spike.

## Results

`ClassModel.Named("ledger").Build()` produces the journal entry aggregate, the generator emits the records (including `JournalEntry.Violations()`), and `RamaniClassDiagram.Render` returns an SVG through Pele. `./bin/dev test` passed 12 tests. `ganda repo audit` is green after the template logo copy and the interpreter split. The pull request stays for the host open-pr node.

### How to validate

Smoke: `./bin/dev test`

Expect: 12 tests pass. A balanced 100/100 entry has no violations. A 100/40 entry reports `DebitsEqualCredits`. Multiplicity `*..1`, `2..1`, and `many` throw `CM001`. A line that is the part of two compositions throws `CM002`. A generalization cycle throws `CM003`. An abstract class with no subclass builds and reports warning `CM004`. The generator emits `JournalEntry` for the ledger model and reports `CM001` without emitting a record for an ill-formed chain. The SVG contains `JournalEntry`, `JournalLine`, `composition`, `aggregation`, `generalization`, and `DebitsEqualCredits`. `ganda repo audit` exits 0.
