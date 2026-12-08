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
that observer. Attach it before `Start` or after `Restore`, because `Restore` reports no step. A host
that already has the configurations, such as a journal reader, calls `Record(before, step)` for each row.

One collector can watch many machines of the same definition, one per trace. The report covers all of
them.

## The report

| List | Line | Meaning |
|------|------|---------|
| `UnexercisedTransitions` | `transition not exercised: Claimed --Archive--> Archived` | No observed step can have taken it. |
| `UnprovenTransitions` | `transition not proven: Releasing --completion [guard]--> Removing` | A step may have taken it, but another branch reaches the same configuration, so no step proves it. |
| `UnexercisedRefusals` | `refusal not exercised: Locked: CloseDoor / refuse` | No step was refused by this `.Refuse<T>()` or `RefuseOthers`. |
| `UnmatchedSteps` | `step matches no declaration: Backlog + MoveInProgress: ignored` | An ignored signal, or a step no declared transition explains. |
| `AmbiguousSteps` | `step is ambiguous: Claimed + Claim: 3 explanations: ...` | Several declared transitions explain the step equally well, so none is credited. |

Every transition counts except a region's initial transition. `.Initial(...)` is structure. A trace
does not choose it. Deferrals are not counted. A step that is ignored on purpose (a discard trace) still
shows as an unmatched step, so the pinned report records that the trace meant it.

## How a step is explained

A generated machine reports each step as the signal, the outcome and the configuration after the step.
It does not report which transition fired. The collector infers the transition. It searches the
definition for declared transitions that lead from the configuration before the step to the one after
it. The search follows completion transitions, choices and junctions, history, composite entry,
invariant-violation handlers and doActivity completions and faults.

That inference has limits, and the report names them rather than guessing:

- **Guards are not evaluated.** Two guarded rows that end in the same configuration cannot be told
  apart. Internal rows on one signal are the common case (the claim machine's `Claim` rows). These show
  as ambiguous steps and unproven transitions. The same holds across levels: when a substate's rows on a
  signal are all `.When` guards (no unguarded row, no `Else`), a failed guard hands the signal to the
  container, so a substate row and a container row that reach the same configuration are both unproven.
- **Submachines.** A signal a submachine state takes belongs to the submachine. Pass the submachine's
  definition so the host can tell which exit point it left by:
  `new TraceCoverage(definition, new Dictionary<Type, StateMachineDefinition> { [typeof(TaskWorkMachine)] = TaskWorkMachine.Definition() })`.
  Without it, every exit that fits counts as a possible explanation. The report covers the host's
  declarations only, not the submachine's.
- **Orthogonal regions.** A signal that two regions take in one step is reported as ambiguous.

## The example machines

`tests/timewarp-ramani-tests/coverage/example-trace-coverage.cs` runs every example machine's trace file
under a collector and pins its report. A trace that closes a gap, or a new transition no trace runs,
changes the pinned lines.
