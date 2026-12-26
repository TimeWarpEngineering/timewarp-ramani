# Trace coverage

A machine's trace tests send signals and check where the machine ends up. `TraceCoverage` reports which
parts of the machine's declaration those traces ran. It complements `.Exhaustive()`
([Refusals and exhaustiveness](refusals-and-exhaustiveness.md)). `.Exhaustive()` proves at compile time
that every (state, signal) pair has an answer. Trace coverage shows which of those answers a test ever
ran.

These checks cover the declared traces, not every possible history: a complete report means every
declared transition and refusal ran in some trace, not that the machine is correct for every order of
signals.

## Use

```csharp
TraceCoverage coverage = new(TaskPhaseMachine.Definition());

TaskPhaseMachine machine = new();
coverage.Observe(machine);          // before Start, or after Restore
machine.Start(new TaskContext());
machine.Send(new MoveToDo());

TraceCoverageReport report = coverage.Report();
report.Lines;                       // one line per gap
```

`Observe` puts the collector in front of the machine's `MachineStepObserver` and still forwards each step to
that observer. Attach it before `Start` or after `Restore`, because `Restore` reports no step.

One collector can watch many machines of the same definition, one per trace. The report covers all of
them.

## The report

| List | Line | Meaning |
|------|------|---------|
| `UnexercisedTransitions` | `transition not exercised: Claimed --Archive--> Archived` | No observed step took it. |
| `UnexercisedRefusals` | `refusal not exercised: Locked: CloseDoor / refuse` | No step was refused by this `.Refuse<T>()` or `RefuseOthers`. |
| `UnmatchedSteps` | `step matches no declaration: Backlog + MoveInProgress: ignored` | An ignored signal or a refusal with no matching declaration while no child is active. |

## How a step counts

While an observer is attached, `MachineStep.FiredTransitions` lists rows in firing order.
State rows use the state name and zero-based ordinal within that state's declarations, including
exit bindings. Choice and junction branches use the pseudostate name and branch ordinal. History
defaults use the composite name. The collector credits each row directly, even when several
guards lead to the same destination or several regions respond to one signal.

Initial rows identify their target and are excluded from coverage. Rows from entry points or to exit
points run only inside a containing machine and are also excluded. A host counts its own exit bindings. It skips
refusal credit when a submachine is active because the refusal may belong to the child.
Deferrals and activity ends without a transition leave the transition counts unchanged.
Deliberately ignored signals still appear in the report.

## The example machines

`tests/timewarp-ramani-tests/coverage/example-trace-coverage.cs` runs every example machine's trace file
under a collector and pins its report. A trace that closes a gap, or a new transition no trace runs,
changes the pinned lines.
