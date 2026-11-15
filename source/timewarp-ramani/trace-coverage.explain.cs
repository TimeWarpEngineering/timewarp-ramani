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
//   overrides its container's). DoActivityCompleted fires the completion transitions of its state;
//   DoActivityFaulted the fault rows of its state or a container, most specific exception type first.
// - After a firing, the run continues through automatic edges: a pseudostate's outgoing transitions,
//   a history pseudostate's remembered states (from the configuration's history slots; virtual edges,
//   never credited) or else its default transition, a composite's initial transitions, a simple state's
//   completion transitions (not while a doActivity or submachine runs), and the container's completion
//   transitions from a final state. The last firing must end in a state active after the step (or, in
//   a submachine, on the exit point the host left by); an earlier firing may stop at any state.
// - A Started step is the initial transition followed the same way; a Refused step credits the
//   refusal that decides it (explicit refusals over the whole chain first, then the innermost
//   RefuseOthers, then the machine-wide one).
// Each explanation is a set of transitions. The step credits the transitions every explanation shares;
// a transition only some explanations use is "possibly exercised", so a guard the search cannot
// evaluate never credits a branch that may not have run. When explanations disagree on a triggered
// transition the step is ambiguous; when there is none, unmatched.
// A signal a submachine state takes is the submachine's (trace-coverage.submachines.cs). End states are
// the leaves of the configuration after the step, so entering a composite does not stop the run early.
// Orthogonal regions are searched one firing at a time, so a signal two regions take at once is
// reported as ambiguous. The search keeps simple paths and stops at MaxExplanations.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private const int MaxExplanations = 512;

  // The history slots of the configuration the current step started in (set by Explain under Gate).
  private IReadOnlyList<MachineHistorySlot> StepHistory = [];

  private void Explain(MachineConfiguration before, MachineStep step)
  {
    StepHistory = before.History;
    HashSet<string> after = new(step.Configuration.ActiveStates, StringComparer.Ordinal);
    HashSet<string> afterLeaves = LeafNames(after);
    Func<Vertex, bool> isAfter = vertex => vertex is State state && afterLeaves.Contains(state.Name!);
    if (step.Outcome == MachineStepOutcome.Started)
    {
      List<Explanation> started = [];
      foreach (Region region in Definition.Regions)
      {
        foreach ((List<Transition> path, Vertex _) in Follow(region.Initial, isAfter))
        {
          started.Add(new Explanation([], path));
        }
      }

      Credit(before, step, started, "start: no declared initial path reaches the configuration");
      return;
    }

    HashSet<string> active = new(before.ActiveStates, StringComparer.Ordinal);
    bool fires = step.Outcome == MachineStepOutcome.Taken && step.Signal is not null;
    List<Firing> firings = [];
    foreach (InvariantViolated violation in step.Violations)
    {
      if (active.Contains(violation.State))
      {
        firings.Add(new Firing(violation.State, Signal: null));
      }
    }

    if (fires)
    {
      firings.Add(new Firing(ViolationState: null, step.Signal));
    }

    foreach (InvariantViolated violation in step.Violations)
    {
      if (!active.Contains(violation.State))
      {
        firings.Add(new Firing(violation.State, Signal: null));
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

    if (explanations.Count == 0 && fires && step.Violations.Count == 0)
    {
      explanations = SubmachineExplanations(before, step, active, after, isAfter);
    }

    Credit(before, step, explanations, $"{OutcomeName(step.Outcome)}, but no declared transition reaches {Leaves(after)}");
    if (step.Outcome == MachineStepOutcome.Refused)
    {
      CreditRefusal(before, step, after);
    }
    else if (step.Outcome == MachineStepOutcome.Ignored)
    {
      AddStep(Unmatched, before, step, "ignored");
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
      foreach (Transition candidate in level)
      {
        foreach ((List<Transition> path, Vertex end) in Follow(candidate, isLast ? isEnd : null))
        {
          List<Transition> nextTriggered = [.. triggered, candidate];
          List<Transition> nextAll = [.. all, candidate, .. path];
          if (isLast)
          {
            explanations.Add(new Explanation(nextTriggered, nextAll));
          }
          else
          {
            Search(Advance(active, candidate, end), firings, index + 1, isEnd, nextTriggered, nextAll, explanations);
          }
        }
      }

      if (explanations.Count > found)
      {
        return;
      }
    }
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
      case DoActivityCompleted completed:
        List<Transition> completions = [];
        if (StateNamed(completed.State) is State done)
        {
          completions.AddRange(Completions(done));
        }

        yield return completions;
        yield break;
      case DoActivityFaulted faulted:
        for (State? state = StateNamed(faulted.State); state is not null; state = Parent(state))
        {
          yield return MostSpecificFaults(Outgoing(state), faulted.Exception.GetType());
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

    foreach (IGrouping<int, State> depth in states.GroupBy(Depth).OrderByDescending(static group => group.Key))
    {
      List<Transition> level = [];
      foreach (State state in depth)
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
    List<Transition> matching = [.. outgoing.Where(transition => transition.FaultType is Type fault && fault.IsAssignableFrom(exceptionType))];
    return
    [
      .. matching.Where
      (
        transition => !matching.Any(other => other.FaultType != transition.FaultType && transition.FaultType!.IsAssignableFrom(other.FaultType))
      ),
    ];
  }

  // One firing of a step: an invariant violation of a state, or the step's signal.
  private sealed record Firing(string? ViolationState, ISignal? Signal);

  private sealed record Explanation(List<Transition> Triggered, List<Transition> All);
}
