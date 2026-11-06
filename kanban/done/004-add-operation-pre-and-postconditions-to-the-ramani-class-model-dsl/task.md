# Add operation pre and postconditions to the Ramani class model DSL

## Description

UML 2.5.1 operations (clause 9.6) with `precondition` and `postcondition` constraints. The
class model from task 001 carries `Invariant(...)` per class. This task adds
`Operation(...)` with `Pre(...)` and `Post(...)` so the behavior a class exposes is part of
the model and checkable, without introducing OCL. It is the useful half of OCL as C#
predicates.

Canonical example: `JournalEntry.Post()`. Precondition: the entry is balanced and the
period is open. Postcondition: each account balance moved by its line amount and the entry
is immutable.

Builds on task 001 and uses the object models from task 003 as the fixtures that exercise
the conditions.

## Requirements

- Builder: `.Operation("Post").Pre(static e => e.IsBalanced && e.Period.IsOpen).Post(static (before, after) => ...)`
  on a class in `ClassModel`. Parameters and return type declared with the same type and
  multiplicity vocabulary as attributes.
- Postconditions receive the pre-state and post-state so `@pre` style assertions are possible.
- Validator rules: operation names unique per class, parameter types resolve in the model,
  pre and post reference only declared members. Each rule has a failing-input test.
- Generator: emit the operation signature on the generated record or a partial, with an
  opt-in contract guard that evaluates pre and post and reports a named violation. Decide
  whether the guard is a generated wrapper or a runtime helper, record in Notes.
- Pele: operations compartment rendered in the class box, with a marker for constrained operations.
- Example tests: `Post()` on a balanced entry in an open period succeeds and the postcondition
  holds; an unbalanced entry fails the precondition by name; a closed period fails by name.
- Repo audit passes. tw-csharp conventions throughout.

## Goal (implementer restatement)

Let a class in a Ramani class model declare UML operations (9.6) whose preconditions and
postconditions are C# predicates, so the behavior a class exposes is part of the model, is checked
by the validators, is emitted by the generator with an optional runtime guard, and is drawn by Pele.

Acceptance criteria, as I read them:

1. Builder: `ClassBuilder.Operation<T>("Post")` (nested form with `Done()`, or a configure lambda) with
   `Parameter(name, type, multiplicity)`, `Returns(type, multiplicity)`, named `Pre(name, static e => ...)`,
   named `Post(name, static (before, after) => ...)` and an opt-in `Guarded()`. `T` is the generated record
   of the declaring class. Types and multiplicities use the attribute vocabulary. The built
   `ModelClass.Operations` is immutable and carries the conditions as evaluable delegates.
2. Validator rules, each with a failing-input test: operation names are unique per class (against other
   operations and the class's and its generals' members); parameter and return types resolve to a model
   classifier or a known C# type; pre and post lambdas read only declared members of the model
   (attributes, roles, operations, walking single-valued navigations). The member rule needs the
   lambda syntax, so the generator owns it.
3. Generator: each operation becomes a public method on the record with the declared signature, backed by a
   `private partial ... NameCore(...)` the author implements. `Guarded()` makes that method evaluate each
   precondition before the call and each postcondition after it, with the pre-state and post-state, and
   throw a `ContractViolationException` that names the condition. The choice of generated wrapper over a
   runtime helper is recorded in Notes.
4. Pele: the class box gets an operations compartment, and an operation with conditions carries a marker.
5. Examples: the ledger model gets an accounting period, account balances and an entry status, and
   `JournalEntry.Post()` with named conditions. On the 003 object-model fixtures, a balanced entry in an
   open period posts and its postconditions hold; an unbalanced entry fails precondition `Balanced`; an
   entry in a closed period fails precondition `PeriodOpen`.
6. `ganda repo audit` passes; tw-csharp conventions throughout.

## Checklist

- [x] Read 001 and 003 as landed
- [x] `Operation`, `Pre`, `Post` on the builder and definition
- [x] Validator rules with failing-input tests
- [x] Generator emits signatures and contract guard
- [x] Pele operations compartment
- [x] `JournalEntry.Post()` example tests
- [ ] PR open, CI green

## Results

### What landed

- **Builder (`TimeWarp.Ramani.Classes`)**: `ClassBuilder.Operation<T>(name)` (nested form, `Done()` returns the
  class) and `Operation<T>(name, configure)`. `OperationBuilder<T>` has `Parameter(name, type, multiplicity = "1")`,
  `Returns(type, multiplicity = "1")`, `Pre(name, Func<T, bool>)`, `Post(name, Func<T, T, bool>)` and `Guarded()`.
  `T` is the generated record of the declaring class. It is checked through `IModelRecord<T>.ClassName`, so
  `Operation<Widget>` on class `Gadget` throws. Names must be C# identifiers. A second `Returns`, `Done` inside a lambda,
  and any call after completion all throw.
- **Definition**: `ModelClass.Operations` holds immutable `ModelOperation` values (name, `Parameters`,
  `ReturnTypeName`/`ReturnMultiplicity`, `Preconditions`, `Postconditions`, `IsGuarded`, `IsConstrained`).
  `OperationCondition` (`Name`, `Kind`, `Holds(state)`, `Holds(before, after)`) evaluates the compiled lambda
  against any record, and throws `ArgumentException` for a record of another class. `ConditionKind` is
  Precondition or Postcondition.
- **Validator rules** (`OperationRules`, called from `DefinitionValidator`; `Build()` throws):
  - CM008: an operation name is unique in its class. It may not repeat another operation, an attribute, a role or
    an invariant of the class or a general. A general's operation counts too, because Ramani has no overriding or
    overloading. The `NameCore` method name may not be taken either. Parameter names and condition names are
    unique within the operation.
  - CM009: parameter and return types name a model class or enumeration, or a known C# type (`ModelTypes`: the
    keyword types, `object`, `DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`, `TimeSpan`, `Guid`, `Uri`;
    a trailing `?` and a `System.` prefix are allowed).
  - CM001: parameter and return multiplicities are well-formed.
- **Generator**: it reads `Operation<T>`, `Parameter`, `Returns`, `Pre`, `Post`, `Guarded` and `Done`, in the nested
  form and the lambda form. `GeneratorOperationValidator` mirrors CM001, CM007 (identifiers), CM008 and CM009, and
  adds **CM012**: every `param.A.B` chain a condition lambda reads must name a declared attribute, role or
  operation of the class or a general. The walk follows single-valued model-class members, so
  `journal.Period.IsOpen` checks `IsOpen` on `AccountingPeriod`. A condition lambda must be an inline `static`
  lambda with one parameter (Pre) or two (Post), otherwise CM010. A wrong `Operation<T>` type argument is CM010.
  Each operation is emitted as `public R Name(params)` plus `private partial R NameCore(params);`. When the
  operation is guarded, the method calls `ContractGuard.Require` for each precondition on `this`, then calls
  `NameCore`, then calls `ContractGuard.Ensure` for each postcondition on `(this, post-state)`. The pasted lambda is
  cast to its `Func` type, and the guard throws `ContractViolationException` (`ClassName`, `OperationName`,
  `ConditionName`, `Kind`). Without `Guarded()` the method only forwards.
- **Locator fix**: when a condition lambda names the record its own chain generates, `Class(...)` fails overload
  resolution in the generator's input compilation, so `Build()` binds to nothing. The locator now accepts an
  unbound `Build()` when the chain starts at a bound `ClassModel.Named`. A `Build()` bound to another type is
  still ignored.
- **Pele**: the class box lists the operations after the attributes and roles, written as
  `Name(p : T [m]) : R [m]`. A constrained operation carries a `{pre, post, guarded}` marker. The box then lists the
  condition names as `pre Post.Balanced` and `post Post.Immutable`, after the `inv` lines.
- **Example**: the ledger model gains `EntryStatus`, `AccountingPeriod` (`Name`, `IsOpen`), `Account.Balance`,
  `JournalEntry.Status` and the role `JournalEntry.Period`. It also gains the guarded operation `JournalEntry.Post()`
  with preconditions Balanced, PeriodOpen and Draft, and postconditions BalancesMoved and Immutable.
  `examples/journal-entry.cs` implements `PostCore`. `LedgerObjects` adds the period, balances and status to the
  003 fixtures, plus `ClosedPeriod()`.
- **Glossary**: Operation, Precondition, Postcondition, Contract guard.

### Tests

- New: `operations/journal-entry-post.cs` (the example tests run on the 003 fixtures), `conformance/operations.cs`
  (failing inputs for CM008 ×6, CM009 ×2 and CM001, plus builder-misuse throws), `generator/class-model-generator.operations.cs`
  (signatures, the guard run end to end through the driver, CM012 ×3, CM008 ×2, CM009, CM010 ×3, a declared-member
  pass and a shadowed nested lambda), and `pele/operations-compartment.cs`.
- Updated: the ledger trace and object tests for the new members (enumerations 3, associations 4, instances 9,
  links 7). The generator driver also compiles the hand-written `PostCore` partial.
- Review fix pass (round 1, M1 and M2): `conformance/operations.cs` has two more CM008 inputs, a sibling `SpinCore`
  and a general's `SpinCore`. `generator/class-model-generator.operations.cs` has a guarded `Step` returning
  `Counter` `1..1`, a CM008 for a sibling `SpinCore`, and a CM012 past the `1..1` role `Maker`.
- `./bin/dev test`: 656 passed, 0 failed (classes suite 119). After the review fix pass: 660 passed, 0 failed
  (classes suite 123). `./bin/dev build`: 0 warnings. `ganda repo audit`:
  "Repository passes all audit checks." It found no failures, so nothing was fixed under the boy-scout rule.

### How to validate

- **Smoke**: `./bin/dev test` from the task worktree. For the class-model suite only:
  `dotnet run --project tests/timewarp-ramani-classes-tests -c Release`.
- **Expect**: every suite passes, 660 in total, with 123 in the classes suite. In particular:
  - `JournalEntryPost_Given_.BalancedEntryInAnOpenPeriod_Should_PostAndMoveTheBalances`: `Post()` on the
    materialized `je-1` returns a Posted entry. Cash ends at 100 and capital at -100, and both postconditions hold.
  - `UnbalancedEntry_Should_FailBalanced`: `je-2` throws `ContractViolationException` with `ConditionName` "Balanced",
    `Kind` Precondition and the message `JournalEntry.Post: precondition 'Balanced' does not hold.`
  - `ClosedPeriod_Should_FailPeriodOpen`: `je-3` throws with `ConditionName` "PeriodOpen".
  - `Operations_Given_.*`: each failing input throws, with a message that starts with CM008, CM009 or CM001 and names
    the operation.
  - `ClassModelGeneratorOperations_Given_.UndeclaredMember_Should_ReportCm012AndEmitNothing`: the generator reports
    `precondition 'Ready' of 'Widget.Spin' reads 'w.IsReady', and 'Widget' declares no attribute, role or operation
    'IsReady'` and emits nothing.
  - `GuardedOperation_Should_NameTheFailingCondition`: the compiled `Grow` returns 3, a failing precondition is
    caught as "BelowLimit", and a failing postcondition as "Grew". `Step` (returns `Counter` `1..1`) returns 2,
    because its postcondition `after.Value == before.Value + 1` is evaluated on the returned record.
  - `Operations_Given_.CoreNameTakenByASiblingOperation_Should_FailCm008`: a class with operations `Spin` and
    `SpinCore` throws `CM008 … operation 'Widget.Spin' is implemented by 'SpinCore', which is a member of 'Widget'`.
  - `ClassModelGeneratorOperations_Given_.UndeclaredMemberThroughAOneToOneRole_Should_ReportCm012`: the generator
    reports `reads 'w.Maker.Label', and 'Gadget' declares no attribute, role or operation 'Label'`.
  - `ganda repo audit` reports "Repository passes all audit checks."

### Follow-ups and risks

- Conditions see only the pre-state and the post-state, not the operation's parameters or a non-self return value.
  Supporting `Pre(name, (self, arg) => ...)` needs one delegate shape per arity. That belongs in a later task.
- A guarded wrapper throws on the first condition that fails, in declaration order. It does not collect every
  failing condition.
- A pasted lambda compiles in the generated file, which imports only `System`, `System.Collections.Generic`,
  `System.Linq` and `TimeWarp.Ramani.Classes` and is in the model's namespace. The same limit already applies to
  invariant strings.
- CM012 checks member chains rooted at the lambda's parameters. A helper method that receives the record is not
  inspected. The C# compiler still checks everything else.
- The wrapper's local `ramaniResult` would clash with a parameter of the same name.
- `class-model-interpreter.cs` (480 lines) and `class-model-emitter.cs` (473 lines) are close to the 500-line cap.
  Task 005 (split the generator files) should include them.

### Review

Round 1 (effort 3, roster general) found two bugs, M1 and M2. Both are fixed, with dispositions in
`review/round-1/merged.md`:
- M1: CM008 now also catches an operation named `{Name}Core` on the class or a general. Both validators do this.
- M2: the guard post-state and the CM012 walk now read `1..1` the same way as `1`.

Round 2 (effort 2, roster general) reviewed the fix delta `3ea69dc..5d1ad9f`. M1 and M2 stay fixed.
No new findings. Counts: bug 0 open / 2 fixed / 0 wontfix. Disposition: **clean** (`review/disposition.md`).
Classes suite re-run: 123 passed, 0 failed. Full `./bin/dev test` and `ganda repo audit` were not re-run this round.
Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
`review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Depends on

- 001
- 003

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)
- Implemented: ganda task work implement oracle, Claude Opus 5.5 (2026-11-06). Gates: `./bin/dev test` 656/656,
  `./bin/dev build` 0 warnings, `ganda repo audit` clean.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2b1981da-2ba5-4c40-a9c2-454c45089d2d, max-turns 500, Done — 2026-11-06T13:53:44Z
- Review round 1: grok session 01a1b123-b601-7d33-ac78-b1ed39605f8b (2026-11-06). Roster general, effort 3, turn cap 200. Open findings M1, M2. No disposition.
- Review fix pass (implement-fix-2), Claude Opus 5.5 (2026-11-06): fixed M1 and M2. Also fixed a CS8604 warning in
  `pele/operations-compartment.cs`. Gates: `./bin/dev test` 660/660, `./bin/dev build` 0 errors (the only warning
  is CM004 from the deliberate abstract-leaf fixture), and `ganda repo audit` clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b123-b601-7d33-ac78-b1ed39605f8b, max-turns 200, artifacts general.md, merged.md — 2026-11-06T14:05:35Z
- Review round 2: grok session 01a1b131-9b17-7d41-ae7f-07fa1dc6144f (2026-11-06). Roster general, effort 2, turn cap 120. Re-reviewed `3ea69dc..5d1ad9f`. M1 and M2 stay fixed. No new findings. Disposition clean. Classes suite 123 passed, 0 failed.
- Installed ganda changed during this walk: was 50015920 bytes 0d995e20b8aa8c64aea28984907c8d872ebf1217162335ee5c353232f130d18c; now 50015920 bytes 41c825a54e209608244892d50a017b84dfe0fdf452f7b38b65df962185e124cb

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Origin: Steve asked 2026-11-06 what else from UML 2.5 the agent wants. Second of two
  additions after the class model; see 003 for the first and the list of diagram kinds
  deliberately not planned.
- Relationship to Ramani state machines: a transition effect that calls an operation gets
  its guard and postcondition from here. Wiring that is a later task, not this one.
- Guard decision (task 004): **generated wrapper**, with a small runtime throw helper. The generated `Name()`
  evaluates the pasted lambdas inline and calls `ContractGuard.Require` and `Ensure`, which throw
  `ContractViolationException`. Reasons: the guard is plain compiled code with no lookup by name and no reflection,
  so it stays AOT and trim safe. It needs no handle to the `ClassModelDefinition`, which the record cannot reach,
  because the chain lives in an arbitrary method. And the conditions run the same way the invariants already do,
  as pasted source. The definition still keeps the compiled delegates, so a test can evaluate any condition through
  `OperationCondition.Holds`. The guard is opt-in per operation with `Guarded()`. The author always implements
  `NameCore`, so turning the guard on or off does not change hand-written code.
- Conditions are typed lambdas, not strings like invariants. 001 recorded that a lambda cannot name the generated
  record. In fact the final compilation has the record, because the generator adds it. Only the generator's
  input compilation lacks it, and the locator now tolerates that (see Results). Lambdas give real type checking,
  and they make "reads only declared members" checkable from syntax (CM012).
- CM012 is generator only. A compiled delegate does not keep its syntax, so `DefinitionValidator` cannot inspect
  the members a lambda reads.
- Post-state: records are immutable, so an operation that changes state returns the new record. The post-state is
  that result when the return type is the declaring class with multiplicity 1, and `this` otherwise.

## Learnings

- Misread: the task lists "pre and post reference only declared members" with the other validator rules, each with a failing-input test. The restatement gives that rule to the generator only (CM012), because a compiled delegate does not keep the lambda syntax. The check and its failing-input tests exist on the generator, so the requirement is not dropped. The rest of the restatement matches the task. Condition names, `Operation<T>`, `Guarded()`, and `NameCore` fill in the sketch. "Fails by name" and the opt-in guard require the names and `Guarded()`.

