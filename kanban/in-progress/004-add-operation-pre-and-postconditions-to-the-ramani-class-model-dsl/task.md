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

- [ ] Read 001 and 003 as landed
- [ ] `Operation`, `Pre`, `Post` on the builder and definition
- [ ] Validator rules with failing-input tests
- [ ] Generator emits signatures and contract guard
- [ ] Pele operations compartment
- [ ] `JournalEntry.Post()` example tests
- [ ] PR open, CI green

## Depends on

- 001
- 003

## Session

- Created: 4df4e9dc-17e2-4bc6-92fe-aa6f93b85096 (2026-11-06)

## Notes

- Origin: Steve asked 2026-11-06 what else from UML 2.5 the agent wants. Second of two
  additions after the class model; see 003 for the first and the list of diagram kinds
  deliberately not planned.
- Relationship to Ramani state machines: a transition effect that calls an operation gets
  its guard and postcondition from here. Wiring that is a later task, not this one.
