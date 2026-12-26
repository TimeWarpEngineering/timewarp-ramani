# Boundary review: uml-dsls

- Reviewer: claude-opus-5-6 / 97aa7900-3c2b-4e9c-81dc-3bef6f2deffa (2026-12-23)
- Snapshot: b4d8a17c8. The source checkout was at 2679c5b, which differs from it only by this review's own `task.md`.
- Scope: `source/timewarp-ramani-interactions/`, `source/timewarp-ramani-usecases/` and `source/timewarp-ramani-packages/`, as listed in `scope.md`.
- Method: the files were read, then their tests, then the org code that uses them. No build or test was run, and no finding was reproduced by running code. Each trigger below is a trace through the code.

Path prefixes used below:

- `I/` = `source/timewarp-ramani-interactions/`
- `U/` = `source/timewarp-ramani-usecases/`
- `P/` = `source/timewarp-ramani-packages/`
- `IPELE/` = `source/timewarp-ramani-interactions-pele/`
- `ARCH/`, `MUUNDO/` = the `master` checkouts of timewarp-architecture and timewarp-muundo

## Who uses these packages

Found by searching the `.cs` and `.razor` files of the org's 33 `master` checkouts:

| Package | Users outside this repository |
|---------|-------------------------------|
| Packages | `MUUNDO/source/timewarp-muundo-conformance/solution-conformance.cs`; the model and tests in `ARCH/tests/architecture/architecture-conformance-tests/`; a demo in timewarp-jenzi |
| UseCases | the model and tests in `ARCH/tests/tools/architecture-start-tests/` |
| Interactions | none |

The models in use avoid every Violation below, so all seven are marked constructed.

## Summary

| ID | Kind | Title |
|----|------|-------|
| RR-uml-dsls-01 | Violation, constructed | UC002 follows an extend in the opposite direction to a run, so it misses a real cycle |
| RR-uml-dsls-02 | Violation, constructed | PK005 misses a cycle that goes through an inherited allowance |
| RR-uml-dsls-03 | Violation, constructed | A trace includes `neg` messages and every `critical` option |
| RR-uml-dsls-04 | Violation, constructed | The interaction rules treat only `alt` as exclusive, and forget `break` and replies |
| RR-uml-dsls-05 | Violation, constructed | `Fragment` accepts shapes that the trace then drops |
| RR-uml-dsls-06 | Violation, constructed | Names that match nothing, and repeated relationships, are accepted |
| RR-uml-dsls-07 | Violation, constructed | The public `Validate` reports a false IN008 for an interaction with collaborators |
| RR-uml-dsls-08 | Opportunity | The Mermaid sequence writer has no user, and repeats the Pele writer |
| RR-uml-dsls-09 | Opportunity | An interaction is a tree, but it is stored as flat lists |
| RR-uml-dsls-10 | Opportunity | Some rules, properties and guards can never have an effect |
| RR-uml-dsls-11 | Opportunity | A package violation does not say which observed edge caused it |
| RR-uml-dsls-12 | Opportunity | The one real package model has to work around the DSL |
| RR-uml-dsls-13 | Opportunity | `Build()` finds every error and reports only the first |
| RR-uml-dsls-14 | Opportunity | Small types and helpers are copied into each package |
| RR-uml-dsls-15 | Opportunity | Evidence gap: no org repository uses the interaction DSL |
| RR-uml-dsls-16 | Opportunity | Documentation drift: three Design regions do not match the code |

RR-uml-dsls-15 affects the order of work: findings 03 to 05, 08 and 09 are about a DSL that nobody uses yet.

## Findings

### RR-uml-dsls-01

**Violation, constructed.** UC002 follows an extend in the opposite direction to a run, so it misses a real cycle.

- **Location:** `U/definition-validator.graphs.cs:45-48`; `U/use-case-trace.cs:81-116`, and its Design at `:13-14`.
- **Cause:**
  - The rule adds an edge from the extension to the extended case.
  - A run goes the other way: the extended case runs its extension.
  - Includes have the same direction in both, so only a mix of include and extend is affected.
- **Trigger (constructed):** use case `b` includes `a`, and `b` also extends `a` at `hook`, with no condition. UC002 sees `b -> a` twice and no cycle.
- **Impact:**
  - The model says that `b` runs `a`, and `a` runs `b` again, without end.
  - `Play` returns `[b, a]`, because its `visiting` set stops the second `b` without an error.
  - The Design says "Build refuses include and extend cycles (UC002), so the walk ends." That is not true for this model.
- **The rule also refuses a model that ends:** `a` includes `b`, and `b` extends `a`. The run is `a, b, b`. The test `CycleThroughIncludeAndExtend_Should_FailUc002` expects that refusal.
- **Fix:** add the extend edge as extended case to extension. Change that test to the model in the trigger. The `visiting` set can then go.
- **Recurrence:** the changed test.

### RR-uml-dsls-02

**Violation, constructed.** PK005 misses a cycle that goes through an inherited allowance. No org model lets a child inherit an edge that leads back to the child.

- **Location:** `P/definition-validator.cs:160-196`; the inheritance is at `P/package-conformance.cs:297-304`.
- **Cause:** a child without its own `Depends` inherits what its parent may use. PK005 reads only the declared edges, so it never sees the inherited ones.
- **Trigger (constructed):**

  ```csharp
  .Package("Features").Done()
  .Package("Orders").In("Features").BoundTo("Orders").Done()
  .Package("Billing").BoundTo("Billing").Done()
  .Depends("Features", "Billing")
  .Depends("Billing", "Orders")
  ```

  `Build()` succeeds. `Check` then allows `Orders -> Billing` and `Billing -> Orders`.
- **Impact:** a two-way dependency is allowed, and no edge is marked `allowCycle`. Task 038 added imports and merges to PK005 because "each edge is an allowance". Inherited allowances were not discussed there.
- **Fix:** build the PK005 graph from `AllowedTargets` for each package, the method the check already uses. An inherited edge keeps the mark of the edge it comes from.
- **Recurrence:** sharing one method means the rule and the check cannot differ. Add the model above as a failing-input test.

### RR-uml-dsls-03

**Violation, constructed.** A trace includes `neg` messages and every `critical` option. The one model with these operators is never played.

- **Location:** `I/interaction-trace.cs:135-136` and `:221-237`.
- **Cause:** every operator without its own case runs all its operands in order.
- **Trigger (constructed):** play `OperatorCoverage.Definition()` from `tests/timewarp-ramani-interactions-tests/examples/operator-coverage.cs`, with its `stop` operand not taken.
- **Impact:**
  - `neg`: the trace contains `bad` and `worse`. `I/uml/interaction-operator.cs:18-19` says a `neg` operand "describes what must not happen".
  - `critical`: the trace contains both `update` (guard "locked") and `giveUp` (guard "expired"). The diagram writer treats the same operands as alternatives (`I/sequence-diagram.cs:11-12`).
- **Fix:** skip `neg`. Allow one operand in `critical`, as UML does, or play it like `alt`. List every operator in the switch, so that a new one needs a decision.
- **Recurrence:** a trace test for `OperatorCoverage`.

### RR-uml-dsls-04

**Violation, constructed.** The interaction rules treat only `alt` as exclusive, and forget `break` and replies.

- **Location:** `I/definition-validator.messages.cs:205-236` (`ExclusiveAlt`) and `:71-103` (`CheckReplies`); `I/sequence-diagram.cs:317-338`; `IPELE/sequence-diagram-writer.cs:256-279`.
- **Cause:** when a `break` operand runs, the rest of its scope does not. The trace player knows this. The validator and the two diagram writers do not.
- **Triggers (constructed):**

  | Model | Result | Expected |
  |-------|--------|----------|
  | a `break` operand deletes `b`; a later message goes to `b` | IN003 refuses the model | accepted, because both never happen in one run |
  | a call in one `alt` operand, its reply in the other | builds; the trace of the second operand has a reply without a call | IN002 refuses it |
  | a call, then a `break` operand that replies to it, then more messages | the activation bar ends inside the `break` | the bar continues after the `break` |

- **Note:** the test `AlternativeOperands_Should_RestoreTheEntryCounts` builds the second model on purpose, to check the bars. It would need another model.
- **Fix:** one method that says whether two events can happen in the same run. Use it in IN002, IN003 and IN004. In the writers, restore the open bars after a `break` ends.
- **Recurrence:** one test per row above.

### RR-uml-dsls-05

**Violation, constructed.** `Fragment` accepts shapes that the trace then drops.

- **Location:** `I/interaction-builder.fragments.cs:46`; `I/operand-builder.cs:121`; `I/interaction-trace.cs:185-192`; `I/trace-scenario.cs:44-47`.
- **Cause:** `Fragment` takes any `InteractionOperator` and any number of operands. No rule checks the combination.
- **Triggers (constructed):**
  - `Fragment(InteractionOperator.Opt, …)` with two guarded operands builds. The trace plays the first and never the second. The Mermaid text has `else` inside `opt`.
  - `Opt("x", "else", …)` builds. "else" is a reserved text, so the operand never runs, even with `When("x", true)`.
  - `Fragment(InteractionOperator.Ref, …)` draws a `ref` frame that names no interaction, so IN008 does not check it. The enum says the body of a `ref` is an `InteractionUse`.
- **Fix:**
  - Let `Fragment` accept only the operators that have no method of their own, through a smaller enum. Leave out `Ref`, because `Use` covers it.
  - Make "else" a property of the operand that only `FragmentBuilder.Else` sets. Five places compare the text today: `I/fragment-builder.cs:33`, `I/trace-scenario.cs:44`, `I/interaction-trace.cs:153`, `I/sequence-diagram.cs:323` and `IPELE/sequence-diagram-writer.cs:264`.
- **Recurrence:** the types. These models then cannot be written.

### RR-uml-dsls-06

**Violation, constructed.** Names that match nothing, and repeated relationships, are accepted.

| Input | Where | Result |
|-------|-------|--------|
| `Gate("out", "typo")` | `I/interaction-builder.cs:112-128` | no message has that name; the gate is not drawn, and no rule reports it |
| `Gate("b", "lostMessage")`, with a lifeline `b` | `I/sequence-diagram.cs:223-234`, `IPELE/sequence-diagram-writer.cs:87-98` | the lost message is drawn as if it reached lifeline `b` |
| `Times("typo", 2)` | `I/trace-scenario.cs:57-65` | the loop runs its minimum count |
| `Play(model, "a", ["typo"])` | `U/use-case-trace.cs:75` and `:108` | the condition counts as false |
| `Include("a", "b")` twice | `U/use-case-model-builder.cs:98-104` | `Play` lists `b` twice, and the diagram draws two arrows |

- **Trigger:** constructed. The org callers take these names from the model or spell them correctly.
- **Impact:** a wrong name in a trace test gives a wrong trace instead of an error. Relationship ends have rules for this (IN001, UC001, PK001), and gates and scenarios do not.
- **Fix:** add gates to IN001, and refuse a gate named like a lifeline. In both `Play` methods, throw for a name the model does not have. Refuse a repeated include, extend, association or generalization in the builder.
- **Recurrence:** a failing-input test for each row.

### RR-uml-dsls-07

**Violation, constructed.** The public `Validate` reports a false IN008 for an interaction with collaborators. No caller outside `Build` was found for interactions.

- **Location:** `I/definition-validator.cs:27-40`.
- **Cause:** without a catalog argument, the method makes one that holds only the interaction itself. The collaborators are on the definition, but they are not added. `InteractionTrace.Play` does add them (`I/interaction-trace.cs:40-47`).
- **Trigger (constructed):** `DefinitionValidator.Validate(OperatorCoverage.Definition())` says that `Check` "is not an interaction in this model".
- **Wider point:** in all three packages, only `Build` can make a definition, and `Build` has already run these rules. A second call can only repeat the warnings. The two org callers (`ARCH/…/architecture-conformance-tests.cs:35` and `ARCH/…/architecture-start-use-cases-tests.cs:16`) expect an empty result.
- **Fix:** make the three `Validate` methods internal and remove the default catalog. The test projects already have access to internals. The two org tests drop that line.
- **Recurrence:** none needed when the method is internal.

### RR-uml-dsls-08

**Opportunity.** The Mermaid sequence writer has no user, and repeats the Pele writer.

- **Location:** `I/sequence-diagram.cs` (494 lines); `IPELE/sequence-diagram-writer.cs` and `sequence-diagram-writer.bars.cs`.
- **Evidence:**
  - `SequenceDiagram.Emit` is called only by this repository's tests. The Blazor component, the static readers and DevTools draw with Pele.
  - The two writers hold the same scope walk, activation bars, note span, gate lookup and loop label. The `Restore` method is nearly identical in both.
  - Task 018 asked for Mermaid output, before the Pele writer existed.
- **Impact:** each change to the notation is made twice. The fix in RR-uml-dsls-04 is an example.
- **Fix:** delete `SequenceDiagram`, its fixtures and its tests, and update the glossary entry "Execution specification". The activation tests check useful rules, so move them to the Pele writer first.
- **Not the same for use cases:** `UseCaseDiagram.Emit` has a user. timewarp-architecture commits its output and compares it in a test. Keep it.
- **Recurrence:** none needed after the deletion.

### RR-uml-dsls-09

**Opportunity.** An interaction is a tree, but it is stored as flat lists.

- **Location:** `I/interaction-definition.cs:87-99`; `I/uml/combined-fragment.cs`, `message.cs`, `interaction-use.cs` and `state-invariant.cs`.
- **Evidence:** an operand contains messages, fragments, uses and notes in order. The definition keeps four separate lists, and each item stores the name of its operand and an order number. The tree is then rebuilt in several places:

  | Code | What it rebuilds |
  |------|------------------|
  | `I/interaction-trace.cs:62-90` | the ordered items of one operand |
  | `I/sequence-diagram.cs:153-190` | the same |
  | `IPELE/sequence-diagram-writer.cs:102-139` | the same |
  | `I/definition-validator.messages.cs:188-251` | the parents of an operand |
  | `I/definition-validator.structure.cs:12-70` | the same, for IN005 |
  | `I/interaction-builder.cs:222-239` | the messages of each parent operand |

- **Fix:** give each operand, and the interaction, one ordered list of items. An item is a closed union of message, fragment, use and note. The builder already creates them in this order.
- **What goes away:** the code in the table, both `Order` and `EnclosingOperand` on four types, and the `PieceKind` and `StepKind` enums. A walk that forgets an item kind no longer compiles.
- **When:** only if the interaction DSL gets a user (RR-uml-dsls-15). Do RR-uml-dsls-08 first, because it removes one of the walks.
- **Recurrence:** the type.

### RR-uml-dsls-10

**Opportunity.** Some rules, properties and guards can never have an effect.

| Code | Why it has no effect |
|------|----------------------|
| IN005: `I/definition-validator.structure.cs:12-70`, `OperandBuilder.Cover`, `InteractionBuilder.HasMessage` | A message is declared once, in one operand. Only the internal `Cover` can put it in two, and only the IN005 test calls it |
| `Diagnostics` on `InteractionDefinition` and `PackageModelDefinition`, and `ConformanceSeverity` in both packages | Neither package has a warning rule, and an error makes `Build` throw. The list is always empty. Two readers and several tests still read it |
| step counters at `I/definition-validator.messages.cs:242-243` and `structure.cs:58-59` | The builder creates operands inside their parent, so the parent chain has no cycle |
| `seen` and `visiting` in `P/package-conformance.cs:219` and `:264` | PK002 refuses a cycle of parents |
| the parameter of `Empty` at `I/sequence-diagram.cs:456` | not used |

- **Trigger (produced):** a reader of this code, who has to work out which cases are real. The tests that expect an empty `Diagnostics` for these two packages cannot fail.
- **Fix:** delete them. `UseCases` has a warning rule (UC008), so its severity and `Diagnostics` stay.
- **Recurrence:** none proposed.

### RR-uml-dsls-11

**Opportunity.** A package violation does not say which observed edge caused it.

- **Location:** `P/package-violation.cs:7`; `P/package-conformance.cs:112-113`.
- **Trigger (produced):** `MUUNDO/source/timewarp-muundo-conformance/solution-conformance.cs:74-93`. Muundo must show the file and line of each refused edge. The violation has only the two package names and a text, so Muundo calls `Check` once for every edge. Its Design states this reason (`:6-7`).
- **Impact:**
  - The list parameter of `Check` is not useful to its main caller.
  - Every call builds the lookup tables for all packages again. The timewarp-architecture model has more than 60 packages. Hypothesis: the time is small next to compiling the solution. Timing the loop in Muundo's check of that repository would settle it.
- **Fix:** add the `ObservedDependency` to `PackageViolation`. Muundo then makes one call and looks up the evidence by edge.
- **Recurrence:** the type.

### RR-uml-dsls-12

**Opportunity.** The one real package model has to work around the DSL.

- **Location:** `P/package-model-builder.cs:54-60`; `P/package-conformance.cs:285-304`; the model is `ARCH/tests/architecture/architecture-conformance-tests/architecture-package-model.cs`.
- **Evidence (produced):**

  | Need | What the model does today |
  |------|---------------------------|
  | a reason for each allowed edge | its own `AllowedEdge` record with a `Basis`, for 120 edges (`:142-269`, `:336`) |
  | an edge that must stay forbidden, with its source | its own `DocumentedRefusal` record, 16 entries, and a test that no allowed edge contradicts one (`:271-289`, `:338`) |
  | one dependency that every package has | a loop that adds it to each package (`:302-307`), because a package with its own `Depends` stops inheriting |

- **Impact:** the model is built from tables in loops. The static reader reads only a chain, so DevTools does not show this model (see RR-static-readers-10).
- **Possible words:**
  - `Depends(client, supplier, because: "…")`
  - `Refuse(client, supplier, because: "…")`, where an allowed edge that contradicts it is a `Build` error
  - `AllChildrenDepend(parent, supplier)`, which stays in force when a child has its own `Depends`
- **What goes away:** two record types, the loop, one test and part of another in timewarp-architecture. The reason can then appear in the PK010 message.
- **Limit:** this is one model. The need is real, but the owner should decide whether one user is enough. `because` on `Depends` is the smallest useful step.
- **Recurrence:** none proposed.

### RR-uml-dsls-13

**Opportunity.** `Build()` finds every error and reports only the first.

- **Location:** `I/interaction-builder.cs:169-182`; `U/use-case-model-builder.cs:152-159`; `P/package-model-builder.cs:103-110`.
- **Trigger (produced):** rename a package that several edges use. Each build of the model shows one PK001. DevTools shows one error too, because the static reader passes on the exception text.
- **Fix:** put all error messages in the exception, one per line.
- **Same root cause:** RR-class-dsl-07 reports this for class and object models. Fix them together.
- **Recurrence:** a test with two errors for each builder.

### RR-uml-dsls-14

**Opportunity.** Small types and helpers are copied into each package.

- **Location:** `conformance-diagnostic.cs` and `conformance-severity.cs` in `I/`, `U/`, `P/` and `source/timewarp-ramani-classes/`; `IsIdentifier` at `I/interaction-builder.cs:371`, `U/use-case-model-builder.cs:200` and `P/package-model-builder.cs:135`, next to the shared one at `source/timewarp-ramani-classes/csharp-names.cs:20`.
- **Evidence:** the four diagnostic records are identical apart from namespace and comment. So are the four enums. The three `IsIdentifier` methods do the same check, and the two messages for a bad name are worded differently.
- **Constraint:** `UseCases` and `Packages` depend only on `TimeWarp.Builder`, by decision (Notes of tasks 019 and 038). A shared Ramani package would break that.
- **Fix:** link one internal source file for the identifier check, as the class generators already do with `csharp-names.cs`. Delete two of the enums (RR-uml-dsls-10). Leave the four public records: they are ten lines each, and sharing them would need a new package.
- **Recurrence:** the linked file.

### RR-uml-dsls-15

**Opportunity.** Evidence gap: no org repository uses the interaction DSL.

- **Location:** `I/` (30 files, 2945 lines), plus `IPELE/`, a Blazor component, a static reader and a DevTools reader.
- **Question:** which product question should an interaction model answer?
- **Checked:** all `master` checkouts, for `Interaction.Named` and `InteractionTrace.Play`. Only this repository has them. Task 018 gives one reason: the Pele sequence drawing needed a model.
- **Fix:** until there is a user, make only deletions here (RR-uml-dsls-08 and -10), and do not extend the DSL. Record the intended use in the Design region of `I/interaction.cs`.
- **Recurrence:** none proposed. RR-hosts-06 and RR-class-generator-08 report the same gap for two other packages.

### RR-uml-dsls-16

**Opportunity.** Documentation drift: three Design regions do not match the code.

| Where | What it says | What is true |
|-------|--------------|--------------|
| `I/uml/execution-specification.cs:7` | the Mermaid writer "activates once and deactivates on each reply" | it opens the bar again in each later `alt` operand, since the round-2 fix in task 018 |
| `I/uml/interaction-operator.cs:13` | a `break` replaces "the rest of the enclosing fragment" | it replaces the rest of the enclosing operand; a loop still runs its next iterations (`I/interaction-trace.cs:9-10`) |
| `U/use-case-trace.cs:13-14` | the walk always ends because of UC002, and the guard is for a definition that skipped `Build` | see RR-uml-dsls-01; also, no code can skip `Build`, because the constructor is internal |

- **Trigger (produced):** a reader of these files.
- **Fix:** correct the three texts.
- **Recurrence:** none proposed.

## Considered and dropped

- **A `break` in a loop does not stop the loop.** Recorded as a decision in the Notes of task 018.
- **`par` plays one order only.** Stated in the Design and in the Notes.
- **A merged package may use its receiver.** Both names then belong to one package, which the Design and the Notes of task 038 state.
- **A dependency does not cover packages nested under the supplier.** Decided in task 038, and tested.
- **Allowed edges that no project uses are not reported.** All 120 edges in the timewarp-architecture model have a matching project reference today, so there is no case yet.
- **A package or use case without `Done()` is missing.** Stated in the Design of both builders. RR-class-dsl-01 covers the class DSL, where the generator differs.
- **A lifeline named like a Mermaid keyword may not parse.** Not tested. RR-uml-dsls-08 removes the question, because Pele does not read text.
- **Repeated searches through lists in the validators.** The largest org model has fewer than 200 edges. No measurement suggests a problem.
- **`Play` ignores generalization between use cases.** No Design region says what should happen, and no org model has one.

## Notes for other boundaries

- `diagrams`: RR-uml-dsls-04, -05, -06 and -08 also touch `IPELE/`. The missing bar after a `break` is in both writers.
- `static-readers`: RR-uml-dsls-05 and -12 change builder methods, so the replay tables need the same change (RR-static-readers-08).
- Synthesis: `architecture.md` lists the direction between the model DSLs as an evidence gap. The Notes of task 019 (`UseCases` depends only on `TimeWarp.Builder`, not on `Classes`) and the requirements of task 038 (the same for `Packages`) fill part of it. No Design region or check holds either rule.
- Synthesis: RR-uml-dsls-13 and RR-class-dsl-07 have one root cause.
- Synthesis: RR-uml-dsls-11 needs a change in timewarp-muundo, and RR-uml-dsls-07 and -12 in timewarp-architecture.

## Coverage

- **Examined:** all 67 code files and the three project files.
- **Tests, read in full:**
  - interactions: the conformance, trace, example, mermaid, builder and support files, and `pele/sequence-snapshots.cs`;
  - use cases: `include-extend-cycles.cs`, `reach.cs`, `subjects.cs`, `generalization.cs`, `builder/names.cs`, the mermaid, trace and example files, and `support/sample-model.cs`;
  - packages: `check.cs`, `cycles.cs`, `bound-names.cs`, `nesting.cs`, the example and `support/sample-model.cs`.
- **Tests, not read in full:** `extension-points.cs` was read in part. The other package conformance files, the builder tests for packages, `builder/immutability.cs` for use cases, and the remaining Pele tests were only listed or searched.
- **Neighbours read:** `IPELE/` in full, and parts of the replay code in `source/timewarp-ramani-roslyn/`.
- **Other repositories:** the timewarp-architecture and timewarp-muundo files named above, and searches of the org's `master` checkouts.
- **Task history:** tasks 018, 019 and 038, in part.
- **Not checked:** nothing was run. No Mermaid text was parsed, and no diagram was drawn.

Status: complete
