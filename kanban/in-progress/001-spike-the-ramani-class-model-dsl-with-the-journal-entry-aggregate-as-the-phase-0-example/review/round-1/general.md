# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** branch vs master, all product paths (`source/timewarp-ramani-classes*`, `tests/timewarp-ramani-classes-tests`, root config, glossary)

## Summary

The spike delivers what the task asks for. There is a fluent builder, a validator with a failing-input test for each of CM001 to CM004, a generator that emits the ledger records with `Violations()`, a Pele SVG, and balanced and unbalanced traces. Tests (12/12) and `ganda repo audit` pass. Four defects show up on inputs the suite does not cover, and each was reproduced in a scratch probe:

- The "immutable" definition shares the builder's lists.
- The composite-owner rule misses the UML well-formedness constraint it stands for.
- A subclass hides its general's invariants.
- Two models with the same name crash the generator.

The remaining findings concern the generator silently diverging from the runtime model, and test and Notes coverage.

The implementer restatement matches the task. No misread.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-classes/class-model-builder.cs:191
- Description: The goal requires an immutable `ClassModelDefinition`. `Build` passes the builder's live `List<T>` fields (`Classes`, `Enumerations`, `Associations`, `Generalizations`) straight into the definition. `ClassBuilder.Complete` (class-builder.cs:106) and `EnumerationBuilder.Complete` do the same with their `Attributes`, `Invariants` and `Literals` lists. `Attribute`, `Invariant` and `Literal` do not check `Completed`. Calling the builder after `Build`, or calling a nested builder after `Done`, therefore mutates a definition that was already returned. That change also skips validation, because `Diagnostics` was computed earlier. Probe: `builder.Build()` returned 1 class, then `builder.Class("B", b => b.Attribute("X","int","2..1"))` raised `def.Classes.Count` to 2 and the ill-formed `2..1` attribute stayed in the model. `open.Done(); parent.Build(); open.Attribute("Late","int","nonsense")` put the attribute `nonsense` into the built class.
- Suggestion: Snapshot every list when the model is built (`[.. Classes]` or `ToArray()`/`AsReadOnly()` copies in `Build`, `ClassBuilder.Complete` and `EnumerationBuilder.Complete`). Make `Attribute`, `Invariant` and `Literal` throw once `Completed` is set. Add a test that mutates after `Build` and asserts the definition is unchanged.
- Status: open

### Issue 2 — Severity: bug
- File: source/timewarp-ramani-classes/definition-validator.cs:171
- Description: CM002 counts how many compositions name a type as the part. It never checks the multiplicity of the composite end. UML 2.5.1 Property::multiplicity_of_composite requires that the composing end has an upper bound of at most 1. That is the constraint that makes "a part has at most one owner" hold for instances. Result: `Composition("W","Parts","*","P","Owners","*")` builds with 0 diagnostics (probe P2), although a part with many owners is the exact illegal input the rule exists for. The type-level rule also rejects legal UML: `Address` as the `0..1` part of both `Person` and `Company` throws CM002 (probe P3). The generator copy has the same gap (validators/generator-model-validator.cs:89).
- Suggestion: In both validators, add the check that the part role (`End2.Multiplicity`, the navigation from part to whole) has upper ≤ 1, and add a failing-input test for a `*` owner end. Decide whether the "part type in at most one composition" check stays as a stricter Ramani rule. If it stays, record that in Design/Notes and say in the message that it is stricter than UML. Otherwise relax it, for example to allow several compositions when every owner end has lower bound 0.
- Status: open

### Issue 3 — Severity: bug
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:121
- Description: When a class and one of its ancestors both declare invariants, the emitter gives the subclass `public new IReadOnlyList<InvariantViolation> Violations()`, which hides the base method. UML invariants are inherited, but the subclass method checks only its own predicates, and a call through a base-typed reference checks only the base predicates. Probe P5 emitted `Base.Violations()` that checks `NonNegative`, and `Child : Base` with `new Violations()` that checks only `UnderLimit`. A `Child` with `Amount = -5` therefore reports no violation from `child.Violations()`. The ledger model does not hit this case, so no test covers it.
- Suggestion: Emit `public virtual` on the root of a hierarchy that has invariants and `public override` on descendants. Start a descendant's list with `base.Violations()`, or inline the ancestor predicates. Add a generator test with an invariant on both the general and the specific.
- Status: open

### Issue 4 — Severity: bug
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:468
- Description: The hint name comes from the model name alone (`ledger.g.cs`). Two chains with the same `Named("ledger")` in different containing types, for example two namespaces, make `AddSource` throw `ArgumentException: The hintName 'ledger.g.cs' ... must be unique`. The generator then fails with CS8785 and emits nothing for either model (probe P6). Chains that differ only by namespace are legal input.
- Suggestion: Build the hint from the containing type key (namespace plus type), optionally with the model name, so it is unique for each chain. CM011 already allows one chain per type. Add a driver test with two same-named models in different namespaces.
- Status: open

### Issue 5 — Severity: suggestion
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:143
- Description: Under "the model is the source of truth", the generator can disagree with the runtime model and say nothing. When the `configure` argument of `Class`, `Abstract` or `Enumeration` is not an inline lambda (a method group or a delegate variable), the interpreter treats the class as open and drops its members. Probe P7: `Class("A", Cfg)` with `Cfg` adding `X` built a runtime class that has `X`, while the generator emitted `public sealed partial record A { }` and reported no diagnostic. Unrecognized calls and non-chain statements inside a lambda are also dropped silently (`default: break;`, and `LambdaCalls` skips any other statement).
- Suggestion: Report CM010 when a configure argument is not a lambda, when a lambda contains a call the interpreter does not read, and when it contains a statement the interpreter does not read.
- Status: open

### Issue 6 — Severity: suggestion
- File: source/timewarp-ramani-classes-generators/validators/generator-model-validator.cs:13
- Description: The runtime rejects names that are not C# identifiers or that are keywords (`CSharpNames.IsIdentifier` for classifiers, attributes, roles, invariants and literals). The generator validator never checks this, so `Class("class")` or a role named `"Line Items"` produces generated C# that does not compile, not a CM diagnostic. The validator's Design region calls it "the generator's copy of DefinitionValidator", but this check is missing from the copy.
- Suggestion: Port the identifier and keyword check into the generator, either as a CM007 detail or a new id, and suppress emission when it fails.
- Status: open

### Issue 7 — Severity: suggestion
- File: tests/timewarp-ramani-classes-tests/.editorconfig:7
- Description: The conformance fixtures turn off CM001, CM002, CM003, CM005, CM007, CM010 and CM011. The header comment justifies only CM001 to CM003, and no fixture is meant to raise CM005, CM007, CM010 or CM011. With those ids off, a fixture that regresses into an unreadable chain (CM010) or a second chain in one type (CM011) would still build without a diagnostic. In-process driver tests cover only CM001 and the happy path. The generator's CM002, CM003 and CM004 paths, which are the ones turned off in these fixtures, have no driver test.
- Suggestion: Narrow the `[conformance/*.cs]` overrides to the ids those fixtures raise (CM001 to CM003). Add driver tests that assert the generator reports CM002, CM003 and CM004 and emits nothing for CM002 and CM003.
- Status: open

### Issue 8 — Severity: suggestion
- File: tests/timewarp-ramani-classes-tests/traces/ledger.traces.cs:83
- Description: The checklist item "Record package layout and open design questions in Notes" is only partly done. The spike produces required back-navigation properties on immutable records (`JournalLine.Entry` is `required`, and `JournalEntry.Lines` is a list). No consistent aggregate can be built from them: the trace has to point each line at an earlier, empty `JournalEntry` and then `with` a new one. This is the main open design question the spike surfaced. Two related questions are also unrecorded: record value equality compares `IReadOnlyList` members by reference, and whether a composite part should carry a back-reference at all. None of the three is in Notes.
- Suggestion: Add these open questions to Notes. Candidate answers: emit the part→whole navigation as optional or omit it, use an id instead of an object reference, or use structural-equality collections. Point the trace's Design region at that note.
- Status: open

### Issue 9 — Severity: nit
- File: source/timewarp-ramani-classes/definition-validator.cs:238
- Description: Cycle detection reports CM003 once for each class on the cycle. `A→B→A` yields two CM003 findings, through 'A' and through 'B' (probe P8 on the generator copy). The `reported` set is keyed by the entry point rather than by the cycle. CM003 is also reused for "specializes two generals", which is a separate rule (single inheritance for records) and not a cycle.
- Suggestion: Mark every node of a detected cycle as reported. Consider a separate id for multiple generals.
- Status: open

### Issue 10 — Severity: nit
- File: source/timewarp-ramani-classes-pele/class-diagram-writer.cs:123
- Description: `Assign` is meant to rename names that are unsafe as Pele ids (keywords, `_start`/`_end` suffixes). The fallback loop's first candidate is the name itself, so an unsafe name that is not yet used is kept as is, and the `IsSafe` guard has no effect. A probe rendered classes named `Note`, `Root`, `State`, `Order_end` and `Order_start` without error, so this is dead logic today rather than a broken drawing.
- Suggestion: Start the fallback at a suffixed candidate, for example `name + "_c"`, or remove the guard if Pele's statement API does not need it.
- Status: open

### Issue 11 — Severity: nit
- File: source/timewarp-ramani-classes-generators/emitters/class-model-emitter.cs:41
- Description: The generated file emits `using System.Collections.Generic; using System.Linq;` but not `using System;`. An attribute typed `DateOnly`, as in the ledger model, compiles only because the consumer has ImplicitUsings or a global using. The in-process driver adds `global using System;` by hand.
- Suggestion: Add `using System;` to the generated header.
- Status: open
