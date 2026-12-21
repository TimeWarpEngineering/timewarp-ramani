#region Purpose
// TraceCoverage: crediting a step's explanations and refusal, and the text of listed steps.
#endregion

#region Design
// CreditRefusal:
// The runtime's refusal order (machine-emitter.orthogonal-dispatch.cs Design, refusals bullet; the
// single-chain dispatch is the one-leaf case): walk the active leaves in configuration order, climbing
// each to the root, and the first explicit refusal found answers; else the innermost RefuseOthers of
// each leaf, in the same order; else the machine-wide RefuseOthers.
//
// LeafNames:
// The active states with no active substate: the innermost state of each active region.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private void Credit(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep, List<Explanation> explanations, string missing)
  {
    if (explanations.Count == 0)
    {
      AddStep(Unmatched, beforeMachineConfiguration, machineStep, missing);
      return;
    }

    HashSet<Transition> shared = [.. explanations[0].All];
    foreach (Explanation explanation in explanations)
    {
      shared.IntersectWith(explanation.All);
      PossiblyExercised.UnionWith(explanation.All);
    }

    ExercisedTransitions.UnionWith(shared);
    List<Explanation> distinct = [];
    foreach (Explanation explanation in explanations)
    {
      if (!distinct.Any(seenExplanation => seenExplanation.Triggered.SequenceEqual(explanation.Triggered)))
      {
        distinct.Add(explanation);
      }
    }

    if (distinct.Count > 1)
    {
      IEnumerable<string> choices = distinct.Select
      (
        explanation => explanation.Triggered.Count == 0 ? "no host transition" : string.Join(" then ", explanation.Triggered.Select(Describe))
      );
      AddStep(Ambiguous, beforeMachineConfiguration, machineStep, $"{distinct.Count} explanations: {string.Join(" | ", choices)}");
    }
  }

  private void CreditRefusal(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep, HashSet<string> after)
  {
    Type signalType = machineStep.Signal?.GetType() ?? typeof(ISignal);
    IReadOnlyList<string> configuration = machineStep.MachineConfiguration.ActiveStates;
    HashSet<string> leafNames = LeafNames(configuration);
    List<State> leaves = [];
    foreach (string name in configuration)
    {
      if (leafNames.Contains(name) && StateNamed(name) is State leafState)
      {
        leaves.Add(leafState);
      }
    }

    foreach (State leafState in leaves)
    {
      for (State? state = leafState; state is not null; state = Parent(state))
      {
        StateRefusal? bestStateRefusal = null;
        foreach (StateRefusal stateRefusal in state.Refusals)
        {
          if (stateRefusal.Trigger.SignalType.IsAssignableFrom(signalType)
            && (bestStateRefusal is null || bestStateRefusal.Trigger.SignalType.IsAssignableFrom(stateRefusal.Trigger.SignalType)))
          {
            bestStateRefusal = stateRefusal;
          }
        }

        if (bestStateRefusal is not null)
        {
          ExercisedRefusals.Add(new DeclaredRefusal(state, bestStateRefusal.Trigger.SignalType));
          return;
        }
      }
    }

    foreach (State leafState in leaves)
    {
      for (State? state = leafState; state is not null; state = Parent(state))
      {
        if (state.RefuseOthersDelegate is not null)
        {
          ExercisedRefusals.Add(new DeclaredRefusal(state, SignalType: null));
          return;
        }
      }
    }

    if (StateMachineDefinition.RefuseOthersDelegate is not null)
    {
      ExercisedRefusals.Add(new DeclaredRefusal(State: null, SignalType: null));
      return;
    }

    if (!AnySubmachine(after))
    {
      AddStep(Unmatched, beforeMachineConfiguration, machineStep, "refused, but no declared refusal covers it");
    }
  }

  private void AddStep(List<TraceCoverageStep> steps, MachineConfiguration beforeMachineConfiguration, MachineStep machineStep, string reason)
  {
    string description = $"{Leaves(beforeMachineConfiguration.ActiveStates)} + {SignalName(machineStep.Signal)}: {reason}";
    int index = steps.FindIndex(seenTraceCoverageStep => string.Equals(seenTraceCoverageStep.Description, description, StringComparison.Ordinal));
    if (index < 0)
    {
      steps.Add(new TraceCoverageStep(description, beforeMachineConfiguration, machineStep, 1));
    }
    else
    {
      steps[index] = steps[index] with { Count = steps[index].Count + 1 };
    }
  }

  private string Leaves(IEnumerable<string> names)
  {
    List<string> leaves = [.. names.Where(LeafNames(names).Contains)];
    return leaves.Count == 0 ? "(not started)" : string.Join(", ", leaves);
  }

  private HashSet<string> LeafNames(IEnumerable<string> names)
  {
    List<string> active = [.. names];
    HashSet<string> leaves = new(StringComparer.Ordinal);
    foreach (string name in active)
    {
      State? state = StateNamed(name);
      bool hasActiveChild = state is not null
        && active.Any(other => !string.Equals(other, name, StringComparison.Ordinal) && StateNamed(other) is State childState && IsWithin(childState, state));
      if (!hasActiveChild)
      {
        leaves.Add(name);
      }
    }

    return leaves;
  }


  private static string SignalName(ISignal? signal) => signal switch
  {
    null => "start",
    DoActivityCompleted doActivityCompleted => $"DoActivityCompleted({doActivityCompleted.State})",
    DoActivityFaulted doActivityFaulted => $"DoActivityFaulted({doActivityFaulted.State}, {doActivityFaulted.Exception.GetType().Name})",
    _ => signal.GetType().Name,
  };

  private static string OutcomeName(MachineStepOutcome machineStepOutcome) => machineStepOutcome switch
  {
    MachineStepOutcome.Ignored => "ignored",
    MachineStepOutcome.Deferred => "deferred",
    MachineStepOutcome.Refused => "refused",
    _ => "taken",
  };

  private IReadOnlyList<Transition> Outgoing(Vertex vertex) => OutgoingBy.TryGetValue(vertex, out List<Transition>? outgoing) ? outgoing : [];

  private State? StateNamed(string name) => StatesByName.GetValueOrDefault(name);

  private static State? Parent(State state) => state.ContainerRegion?.State;

  private static int Depth(State state)
  {
    int depth = 0;
    for (State? parentState = Parent(state); parentState is not null; parentState = Parent(parentState))
    {
      depth++;
    }

    return depth;
  }

  private static bool IsWithin(State state, State ancestorState)
  {
    for (State? currentState = state; currentState is not null; currentState = Parent(currentState))
    {
      if (ReferenceEquals(currentState, ancestorState))
      {
        return true;
      }
    }

    return false;
  }
}
