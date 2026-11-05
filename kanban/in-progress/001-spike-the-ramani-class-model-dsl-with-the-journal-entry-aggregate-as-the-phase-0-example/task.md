# Spike the Ramani class model DSL with the journal entry aggregate as the phase-0 example

## Goal (implementer restatement)

Prove a fluent UML class-model DSL in this repo by modeling the journal entry aggregate, not by finishing the language. `ClassModel.Named("ledger").Build()` must yield an immutable `ClassModelDefinition` in the same style as `Machine.Named(...).Build()`. The spike covers concrete and abstract classes, attributes with type and multiplicity, associations with role names and multiplicities at both ends, composition, aggregation, generalization, enumerations, and a per-class `Invariant(...)` whose body is a C# predicate. Operations, interfaces, templates, and packages stay out. `DefinitionValidator` enforces multiplicity well-formedness, at most one composite owner for a part, and acyclic generalization, and it warns on an abstract class with no subclass. Each of those rules has a test whose input is illegal, and the test passes only when that input is rejected or warned. A source generator, shaped like `TimeWarp.Ramani.Generators`, emits the C# records from the model. `RamaniClassDiagram.Render(LedgerModel.Definition())` draws an SVG through Pele the way `RamaniStateDiagram.Render` does. `LedgerModel` is the journal entry example, and trace tests show a balanced entry satisfying debits-equal-credits and an unbalanced entry reporting that invariant. Notes record the package layout (`TimeWarp.Ramani.Classes`, `TimeWarp.Ramani.Classes.Generators`, `TimeWarp.Ramani.Classes.Pele`) and the open design questions. `ganda repo audit` passes, and the C# follows tw-csharp. Opening the PR and waiting on CI belong to the host, not this walk.

This fix pass makes a generator hint name injective. The raw key is the containing type plus the model name. An underscore in that key is written as two underscores, and every other character outside ASCII letters and digits is written as an underscore plus four hexadecimal digits. Type key `A.B` and type key `A_B` with the same model name therefore get different hints, both chains emit, and `AddSource` is not asked to write two outputs under one hint name. A driver test uses that pair. The earlier pass keeps the definition immutable after `Build` and closes the other open round-1 findings. A nested builder throws once it is complete, and the definition keeps the lists it had at `Build`. CM002 rejects a composition whose part-to-whole multiplicity has an upper bound above 1. A part type still belongs to at most one composition, and that rule is recorded as stricter than UML. A subclass that declares an invariant overrides `Violations()` and includes `base.Violations()`. The generator hint name includes the containing type. A configure argument that is not an inline lambda, or a lambda the interpreter cannot read, is CM010. A name the runtime rejects as a C# identifier is CM007 in the generator, and that model is not emitted. The conformance editorconfig silences only the ids those fixtures raise. Driver tests cover the generator's CM002, CM003 and CM004. Notes record the three aggregate questions (required back-references, list equality, and whether a part points back at the whole), and the ledger trace's Design region points at that note. A generalization cycle is one CM003. Two generals are CM006. An unsafe Pele id starts from a suffixed candidate. Generated files include `using System;`.

This fix pass makes a generator hint name distinct when the compiler compares hint names without regard to letter case. The raw key is still the containing type plus the model name. Lowercase letters and digits stay as written. An underscore is still two underscores. Every other character, including each uppercase letter, is written as an underscore plus four hexadecimal digits. Type keys `A.Foo` and `A.foo` with the same model name therefore get different hints, both chains emit, and `AddSource` is not asked to write two outputs under one hint name. A driver test uses that pair. The dotted key and the underscored key from the previous pass still emit as two records. The Design region states that distinct keys stay distinct under that comparison.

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
- [x] Snapshot built definitions and reject mutation of a completed nested builder (M1)
- [x] CM002 checks the part-to-whole upper bound, and the type-level rule says it is stricter than UML (M2)
- [x] Subclass `Violations()` includes ancestor invariants (M3)
- [x] Generator hint includes the containing type (M4)
- [x] CM010 when a configure lambda cannot be read (M5)
- [x] Generator rejects names that are not C# identifiers (M6)
- [x] Driver tests for CM002, CM003 and CM004, and narrow the conformance editorconfig (M7)
- [x] Notes name the aggregate questions and the trace Design region points at them (M8)
- [x] One CM003 per cycle, and CM006 for two generals (M9)
- [x] Unsafe Pele ids start from a suffixed candidate (M10)
- [x] Generated files import `System` (M11)
- [x] Distinct generator hints when a dotted type key and an underscored type key share a model name (M12)
- [x] Distinct generator hints when two type keys differ only by letter case (M13)
- [ ] PR open, CI green

## Depends on

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)
- Implementation: 01a1ad33-0b5b-71d1-9c1e-29c58b417249 (2026-11-06). `ganda repo audit --fix` copied `assets/logo.png` from the template. The interpreter's open class and enumeration types moved to their own files so `class-model-interpreter.cs` is under the 500-line cap.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1ad33-0b5b-71d1-9c1e-29c58b417249, max-turns 500, Done — 2026-11-05T20:07:03Z
- Review oracle round 1: claude-opus-5-5 (Claude Code, general reviewer, effort 3, turn cap 200), 2026-11-06. 11 findings are open (4 bug, 4 suggestion, 3 nit) and a fix pass is needed. See `review/round-1/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7249b285-3750-4149-a7a1-d64c74d321c8, max-turns 200, artifacts general.md, merged.md — 2026-11-05T20:14:05Z
- Fix pass for round 1 (M1–M11): session 01a1ad58-e4e5-7a62-85c5-5590afa7c75d (2026-11-06). `./bin/dev test` passed 29 tests. `ganda repo audit` passed.
- Review oracle round 2: claude-opus-5-5 (Claude Code, general reviewer, effort 3, turn cap 200), 2026-11-06. It reviewed the fix delta `0df3a1f..6979b8d`. M1 to M11 are fixed. One new nit, M12, is open, so a fix pass is needed. See `review/round-2/merged.md`.
- Fix pass for round 2 (M12): session 01a1ad72-79e4-7d60-b46f-8d4daad948c1 (2026-11-06). `./bin/dev test` passed 30 tests. `ganda repo audit` passed.
- Review oracle round 3: claude-opus-5-5 (Claude Code, general reviewer, effort 1, turn cap 80), 2026-11-06. It reviewed the fix delta `6979b8d..4841741`. M12 is fixed. One new nit, M13, is open: hints that differ only in letter case still collide, because Roslyn compares hint names case-insensitively. A fix pass is needed. See `review/round-3/merged.md`.
- Fix pass for round 3 (M13): session 01a1ad7a-9bd1-7201-8d4d-647b98cbce68 (2026-11-06). `./bin/dev test` passed 31 tests. `ganda repo audit` passed (38 checks, 1 skipped).
- Review oracle round 4: claude-opus-5-5 (Claude Code, general reviewer, effort 1, turn cap 80), 2026-11-06. It reviewed the fix delta `4841741..e3a6e23`. M13 is fixed and there are no new findings. Disposition is clean. See `review/round-4/merged.md` and `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9, M10, M11
- Round 2: Blocked — open M12
- Round 3: Blocked — open M13
- Round 4: Done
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
- End 1 of a composition or aggregation is the whole, and end 2 is the part. CM002 rejects
  a part-to-whole multiplicity whose upper bound is above 1 (UML 2.5.1
  Property::multiplicity_of_composite). Ramani also allows a part type in at most one
  composition. That second rule is stricter than UML: an Address that is a 0..1 part of
  both Person and Company is legal UML and is rejected here. `ChartOfAccounts` aggregates
  `Account`, so the account is not a second owner of `JournalLine`.
- A required part-to-whole property on an immutable record cannot name the finished whole.
  The ledger trace points each line at the entry constructed first, then replaces that
  entry with one that holds the lines. Candidates: emit the part-to-whole navigation as
  optional, omit it, or store an id instead of an object reference.
- Record equality compares `IReadOnlyList` members by reference, so two entries whose
  lines compare equal still compare unequal. Candidate: a collection type with structural
  equality.
- A composite part may not need a back-reference. The whole already names its parts.
  Candidate: omit the part-to-whole role on the generated record.
- Conformance fixtures contain the illegal chains on purpose. The test project sets those
  CM ids to severity none so the project compiles and the runtime throw is the check. The
  in-process driver does not load that editorconfig and still asserts the diagnostic id.
- `global.json` selects the Microsoft.Testing.Platform runner. SDK 11 rejects `dotnet test`
  of an MTP project without it.
- Consumer: timewarp-financial. Its REA model (resources, events, agents) is the first full
  model after the spike.

## Results

`ClassModel.Named("ledger").Build()` produces the journal entry aggregate, the generator emits the records (including `JournalEntry.Violations()`), and `RamaniClassDiagram.Render` returns an SVG through Pele. The round-1 findings are implemented on this branch. A built definition keeps copies of the builder lists, and a completed class or enumeration throws on a later member. CM002 rejects a many-owner composition and still rejects a part type used in two compositions, and that message says the type-level rule is stricter than UML. A child invariant overrides `Violations()` and includes `base.Violations()`: a child with `Amount` -5 reports one violation on the child and through a base reference. Two `Named("ledger")` chains in different namespaces both emit. Unreadable configure arguments are CM010. A name that is not a C# identifier is CM007 and suppresses emission. Each generalization cycle is one CM003, and two generals are CM006. Unsafe Pele state ids start at a `_c` suffix (`State` becomes `State_c`, `Order_end` becomes `Order_end_c`). Generated files import `System`. The generator hint writes lowercase letters and digits as themselves, `_` as `__`, and every other character, including an uppercase letter, as `_` plus four hex digits. Type key `A.B` with model `x` emits `_0041_002E_0042_002Ex.g.cs` and type key `A_B` with model `x` emits `_0041___0042_002Ex.g.cs`. Type keys `A.Foo` and `A.foo` with model `x` emit `_0041_002E_0046oo_002Ex.g.cs` and `_0041_002Efoo_002Ex.g.cs`. Both records in each pair are present and the compilation does not report CS8785.

`./bin/dev test` passed 31 tests. `ganda repo audit` passed (38 checks, 1 skipped). Round 4 confirmed M13 as fixed, and the review disposition is clean (0 open). The pull request stays for the host open-pr node.

### How to validate

Smoke: `./bin/dev test`

Expect: 31 tests pass. A balanced 100/100 entry has no violations. A 100/40 entry reports `DebitsEqualCredits`. Multiplicity `*..1`, `2..1`, and `many` throw `CM001`. A line that is the part of two compositions throws `CM002` and the message says the rule is stricter than UML. A composition whose owner end is `*` throws `CM002`. A generalization cycle throws one `CM003`. Two generals throw `CM006` and the message does not contain `CM003`. An abstract class with no subclass builds and reports warning `CM004`. Mutating a builder after `Build` leaves the definition unchanged, and a late `Attribute` or `Literal` throws. The generator emits `JournalEntry` and `using System;` for the ledger model, reports `CM001` without emitting a record for an ill-formed chain, reports `CM002` and `CM003` without emitting, still emits on warning `CM004`, reports `CM007` for a class named `class` and for a role `Line Items`, reports `CM010` for a method-group configure and for an unreadable lambda, and emits both chains when two types share the model name `ledger`. Type keys `A.B` and `A_B` with model `x` both emit, with hints `_0041_002E_0042_002Ex.g.cs` and `_0041___0042_002Ex.g.cs`, and the compilation does not report CS8785. Type keys `A.Foo` and `A.foo` with model `x` both emit, with hints `_0041_002E_0046oo_002Ex.g.cs` and `_0041_002Efoo_002Ex.g.cs`, and those two hint names do not compare equal without regard to case. A child with `Amount` -5 reports one violation from `child.Violations()` and from a base-typed call. `State` and `Order_end` are stored as `State_c` and `Order_end_c`. The SVG contains `JournalEntry`, `JournalLine`, `composition`, `aggregation`, `generalization`, and `DebitsEqualCredits`. `ganda repo audit` exits 0.

### Review

Round 1 ran with one general reviewer at effort 3. It found 4 bugs, 4 suggestions and 3 nits. The fix pass implemented M1–M11. Statuses in `review/round-1/merged.md` stay as the review node left them.

Round 2 ran with one general reviewer at effort 3 on the fix delta `0df3a1f..6979b8d`. It confirmed M1–M11 as fixed using 29 passing tests, `ganda repo audit`, and scratch generator probes. It raised one new nit, M12. The generator hint sanitizer mapped `.` and `_` the same way, so type `A.B` and type `A_B` with the same model name collided. The fix pass writes `_` as `__` and every other character outside ASCII letters and digits as `_` plus four hex digits, and a driver test covers that pair. Statuses in `review/round-2/merged.md` stay as the review node left them.

Round 3 ran with one general reviewer at effort 1 on the fix delta `6979b8d..4841741`. It confirmed M12 as fixed. It raised one new nit, M13. Roslyn compares hint names without regard to case, so `A.Foo` and `A.foo` with model `x` collided and `AddSource` threw CS8785. This fix pass writes uppercase letters in the same `_` plus four hex digit form as other non-lowercase characters, and a driver test covers that pair. Statuses in `review/round-3/merged.md` stay as the review node left them.

Round 4 ran with one general reviewer at effort 1 on the fix delta `4841741..e3a6e23`. It confirmed M13 as fixed: the only uppercase characters left in a hint are escape hex digits, so distinct keys stay distinct under a case-insensitive comparison. It raised no new findings. `./bin/dev test` passed 31 tests and `ganda repo audit` passed.

**Review disposition: clean.** 4 rounds, general reviewer only (effort 3, 3, 1, 1). Final counts: bug 4 fixed, suggestion 4 fixed, nit 5 fixed. 0 open, 0 wontfix, no escalations.

Artifacts: `review/review-framework.md`, `review/round-1/general.md` through `review/round-4/general.md`, the final ledger `review/round-4/merged.md`, and `review/disposition.md`.
