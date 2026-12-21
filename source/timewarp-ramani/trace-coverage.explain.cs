#region Purpose
// TraceCoverage: explaining one observed step by the declared transitions and refusals behind it.
#endregion
#region Design
// A step is explained by a search over the definition (trace-coverage.cs Design says why it is inferred):
// - Firings, in the order the machine runs them: an invariant violation of a state active before the
//   step (checked at the start of the step), then the signal's transition when the outcome is Taken,
//   then a violation of a state the step entered (checked on entry).
// - Candidates for a firing are matched by trigger from the active states, innermost level first, and
//   the first level that yields an explanation wins (UML 2.5.1 14.2.3.9.4: a substate's transition
//   overrides its container's) when that level must have consumed the signal: one of its candidates is
//   unguarded or an Else, or its source refuses or defers the signal. A level whose candidates are all
//   `.When` guards may have failed every guard and handed the signal to its container (the dispatch
//   loop's level walk), so the search keeps its explanations and also tries the outer levels; the
//   contested rows are then unproven, never credited. DoActivityCompleted fires the completion transitions of its state;
//   DoActivityFaulted the fault rows of its state or a container, most specific exception type first.
// - After a firing, the run continues through automatic edges: a pseudostate's outgoing transitions,
//   a history pseudostate's remembered states (from the configuration's history slots; virtual edges,
//   never credited) or else its default transition, a composite's initial transitions, a simple state's
//   completion transitions (not while a doActivity or submachine runs), and the container's completion
//   transitions from a final state. The last firing must end in a state active after the step (or, in
//   a submachine, on the exit point the host left by); an earlier firing may stop at any state.
// - A Started step is the initial transition followed the same way; a Refused step credits the
//   refusal that decides it, in the runtime's order: the first explicit refusal on the active leaves'
//   chains in configuration order, then the innermost RefuseOthers of each leaf in that order, then the
//   machine-wide one (trace-coverage.credit.cs).
// Each explanation is a set of transitions. The step credits the transitions every explanation shares;
// a transition only some explanations use is "possibly exercised", so a guard the search cannot
// evaluate never credits a branch that may not have run. When explanations disagree on a triggered
// transition the step is ambiguous; when there is none, unmatched.
// A signal a submachine state takes is the submachine's (trace-coverage.submachines.cs). End states are
// the leaves of the configuration after the step, so entering a composite does not stop the run early.
// Orthogonal regions are searched one firing at a time, so a signal two regions take at once is
// reported as ambiguous. The search keeps simple paths and stops at MaxExplanations.
//
// StepHistory:
// The history slots of the configuration the current step started in (set by Explain under Gate).
//
// ConsumesSignal:
// True when a level that matched the firing cannot have passed it to its container: a candidate is
// unguarded or an Else (the group always fires), or a candidate's source refuses or defers the signal
// (the walk stops there when every guard fails).
//
// Firing:
// One firing of a step: an invariant violation of a state, or the step's signal.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private const int MaxExplanations = 512;

  private IReadOnlyList<MachineHistorySlot> StepHistory = [];

  private void Explain(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep)
  {
    StepHistory = beforeMachineConfiguration.History;
    HashSet<string> after = new(machineStep.MachineConfiguration.ActiveStates, StringComparer.Ordinal);
    HashSet<string> afterLeaves = LeafNames(after);
    Func<Vertex, bool> isAfter = vertex => vertex is State state && afterLeaves.Contains(state.Name!);
    if (machineStep.MachineStepOutcome == MachineStepOutcome.Started)
    {
      List<Explanation> started = [];
      foreach (Region region in StateMachineDefinition.Regions)
      {
        foreach ((List<Transition> path, Vertex _) in Follow(region.InitialPseudostate, isAfter))
        {
          started.Add(new Explanation([], path));
        }
      }

      Credit(beforeMachineConfiguration, machineStep, started, "start: no declared initial path reaches the configuration");
      return;
    }

    HashSet<string> active = new(beforeMachineConfiguration.ActiveStates, StringComparer.Ordinal);
    bool fires = machineStep.MachineStepOutcome == MachineStepOutcome.Taken && machineStep.Signal is not null;
    List<Firing> firings = [];
    foreach (InvariantViolated violationInvariantViolated in machineStep.Violations)
    {
      if (active.Contains(violationInvariantViolated.State))
      {
        firings.Add(new Firing(violationInvariantViolated.State, Signal: null));
      }
    }

    if (fires)
    {
      firings.Add(new Firing(ViolationState: null, machineStep.Signal));
    }

    foreach (InvariantViolated violationInvariantViolated in machineStep.Violations)
    {
      if (!active.Contains(violationInvariantViolated.State))
      {
        firings.Add(new Firing(violationInvariantViolated.State, Signal: null));
      }
    }

    List<Explanation> explanations = [];
    if (firings.Count == 0)
    {
      explanations.Add(new Explanation([], []));
    }
    else
    {
      Search(active, firings, 0, isAfter, [], [], explanations);
    }

    if (explanations.Count == 0 && fires && machineStep.Violations.Count == 0)
    {
      explanations = SubmachineExplanations(beforeMachineConfiguration, machineStep, active, after, isAfter);
    }

    Credit(beforeMachineConfiguration, machineStep, explanations, $"{OutcomeName(machineStep.MachineStepOutcome)}, but no declared transition reaches {Leaves(after)}");
    if (machineStep.MachineStepOutcome == MachineStepOutcome.Refused)
    {
      CreditRefusal(beforeMachineConfiguration, machineStep, after);
    }
    else if (machineStep.MachineStepOutcome == MachineStepOutcome.Ignored)
    {
      AddStep(Unmatched, beforeMachineConfiguration, machineStep, "ignored");
    }
  }

  private void Search
  (
    HashSet<string> active,
    List<Firing> firings,
    int index,
    Func<Vertex, bool> isEnd,
    List<Transition> triggered,
    List<Transition> all,
    List<Explanation> explanations
  )
  {
    if (explanations.Count >= MaxExplanations)
    {
      return;
    }

    Firing firing = firings[index];
    bool isLast = index == firings.Count - 1;
    IEnumerable<List<Transition>> levels = firing.ViolationState is string violated
      ? ViolationLevels(violated, active)
      : SignalLevels(firing.Signal!, active);
    foreach (List<Transition> level in levels)
    {
      int found = explanations.Count;
      foreach (Transition candidateTransition in level)
      {
        foreach ((List<Transition> path, Vertex endVertex) in Follow(candidateTransition, isLast ? isEnd : null))
        {
          List<Transition> nextTriggered = [.. triggered, candidateTransition];
          List<Transition> nextAll = [.. all, candidateTransition, .. path];
          if (isLast)
          {
            explanations.Add(new Explanation(nextTriggered, nextAll));
          }
          else
          {
            Search(Advance(active, candidateTransition, endVertex), firings, index + 1, isEnd, nextTriggered, nextAll, explanations);
          }
        }
      }

      if (explanations.Count > found && ConsumesSignal(level, firing.Signal))
      {
        return;
      }
    }
  }

  private static bool ConsumesSignal(List<Transition> level, ISignal? signal)
  {
    Type? signalType = signal?.GetType();
    foreach (Transition candidateTransition in level)
    {
      if (candidateTransition.GuardConstraint is null || candidateTransition.GuardConstraint.IsElse)
      {
        return true;
      }

      if (signalType is not null && candidateTransition.SourceVertex is State sourceState
        && (sourceState.Refusals.Any(stateRefusal => stateRefusal.Trigger.SignalType.IsAssignableFrom(signalType))
          || sourceState.DeferrableTriggers.Any(trigger => trigger.SignalType.IsAssignableFrom(signalType))))
      {
        return true;
      }
    }

    return false;
  }

  private IEnumerable<List<Transition>> ViolationLevels(string stateName, HashSet<string> active)
  {
    if (!active.Contains(stateName))
    {
      yield break;
    }

    for (State? state = StateNamed(stateName); state is not null; state = Parent(state))
    {
      List<Transition> level = [];
      foreach (Transition transition in Outgoing(state))
      {
        if (transition.Triggers.Any(static trigger => trigger.SignalType == typeof(InvariantViolated)))
        {
          level.Add(transition);
        }
      }

      yield return level;
    }
  }

  private IEnumerable<List<Transition>> SignalLevels(ISignal signal, HashSet<string> active)
  {
    switch (signal)
    {
      case DoActivityCompleted doActivityCompleted:
        List<Transition> completions = [];
        if (StateNamed(doActivityCompleted.State) is State doneState)
        {
          completions.AddRange(Completions(doneState));
        }

        yield return completions;
        yield break;
      case DoActivityFaulted doActivityFaulted:
        for (State? state = StateNamed(doActivityFaulted.State); state is not null; state = Parent(state))
        {
          yield return MostSpecificFaults(Outgoing(state), doActivityFaulted.Exception.GetType());
        }

        yield break;
    }

    Type signalType = signal.GetType();
    List<State> states = [];
    foreach (string name in active)
    {
      if (StateNamed(name) is State state)
      {
        states.Add(state);
      }
    }

    foreach (IGrouping<int, State> depthGrouping in states.GroupBy(Depth).OrderByDescending(static grouping => grouping.Key))
    {
      List<Transition> level = [];
      foreach (State state in depthGrouping)
      {
        foreach (Transition transition in Outgoing(state))
        {
          if (transition.FaultType is null && transition.Triggers.Any(trigger => IsTriggeredBy(trigger, signalType)))
          {
            level.Add(transition);
          }
        }
      }

      yield return level;
    }
  }

  private static bool IsTriggeredBy(Trigger trigger, Type signalType) =>
    trigger.SignalType != typeof(InvariantViolated)
    && trigger.SignalType != typeof(DoActivityCompleted)
    && trigger.SignalType != typeof(DoActivityFaulted)
    && trigger.SignalType.IsAssignableFrom(signalType);

  private static List<Transition> MostSpecificFaults(IEnumerable<Transition> outgoing, Type exceptionType)
  {
    List<Transition> matching = [.. outgoing.Where(transition => transition.FaultType is Type faultType && faultType.IsAssignableFrom(exceptionType))];
    return
    [
      .. matching.Where
      (
        transition => !matching.Any(otherTransition => otherTransition.FaultType != transition.FaultType && transition.FaultType!.IsAssignableFrom(otherTransition.FaultType))
      ),
    ];
  }

  private sealed record Firing(string? ViolationState, ISignal? Signal);

  private sealed record Explanation(List<Transition> Triggered, List<Transition> All);
}
