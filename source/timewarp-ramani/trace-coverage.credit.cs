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
  private void Credit(MachineConfiguration before, MachineStep step, List<Explanation> explanations, string missing)
  {
    if (explanations.Count == 0)
    {
      AddStep(Unmatched, before, step, missing);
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
      if (!distinct.Any(seen => seen.Triggered.SequenceEqual(explanation.Triggered)))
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
      AddStep(Ambiguous, before, step, $"{distinct.Count} explanations: {string.Join(" | ", choices)}");
    }
  }

  private void CreditRefusal(MachineConfiguration before, MachineStep step, HashSet<string> after)
  {
    Type signalType = step.Signal?.GetType() ?? typeof(ISignal);
    IReadOnlyList<string> configuration = step.Configuration.ActiveStates;
    HashSet<string> leafNames = LeafNames(configuration);
    List<State> leaves = [];
    foreach (string name in configuration)
    {
      if (leafNames.Contains(name) && StateNamed(name) is State leaf)
      {
        leaves.Add(leaf);
      }
    }

    foreach (State leaf in leaves)
    {
      for (State? state = leaf; state is not null; state = Parent(state))
      {
        StateRefusal? best = null;
        foreach (StateRefusal refusal in state.Refusals)
        {
          if (refusal.Trigger.SignalType.IsAssignableFrom(signalType)
            && (best is null || best.Trigger.SignalType.IsAssignableFrom(refusal.Trigger.SignalType)))
          {
            best = refusal;
          }
        }

        if (best is not null)
        {
          ExercisedRefusals.Add(new DeclaredRefusal(state, best.Trigger.SignalType));
          return;
        }
      }
    }

    foreach (State leaf in leaves)
    {
      for (State? state = leaf; state is not null; state = Parent(state))
      {
        if (state.RefuseOthers is not null)
        {
          ExercisedRefusals.Add(new DeclaredRefusal(state, SignalType: null));
          return;
        }
      }
    }

    if (Definition.RefuseOthers is not null)
    {
      ExercisedRefusals.Add(new DeclaredRefusal(State: null, SignalType: null));
      return;
    }

    if (!AnySubmachine(after))
    {
      AddStep(Unmatched, before, step, "refused, but no declared refusal covers it");
    }
  }

  private void AddStep(List<TraceCoverageStep> steps, MachineConfiguration before, MachineStep step, string reason)
  {
    string description = $"{Leaves(before.ActiveStates)} + {SignalName(step.Signal)}: {reason}";
    int index = steps.FindIndex(seen => string.Equals(seen.Description, description, StringComparison.Ordinal));
    if (index < 0)
    {
      steps.Add(new TraceCoverageStep(description, before, step, 1));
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
        && active.Any(other => !string.Equals(other, name, StringComparison.Ordinal) && StateNamed(other) is State child && IsWithin(child, state));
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
    DoActivityCompleted completed => $"DoActivityCompleted({completed.State})",
    DoActivityFaulted faulted => $"DoActivityFaulted({faulted.State}, {faulted.Exception.GetType().Name})",
    _ => signal.GetType().Name,
  };

  private static string OutcomeName(MachineStepOutcome outcome) => outcome switch
  {
    MachineStepOutcome.Ignored => "ignored",
    MachineStepOutcome.Deferred => "deferred",
    MachineStepOutcome.Refused => "refused",
    _ => "taken",
  };

  private IReadOnlyList<Transition> Outgoing(Vertex vertex) => OutgoingBy.TryGetValue(vertex, out List<Transition>? outgoing) ? outgoing : [];

  private State? StateNamed(string name) => StatesByName.GetValueOrDefault(name);

  private static State? Parent(State state) => state.Container?.State;

  private static int Depth(State state)
  {
    int depth = 0;
    for (State? parent = Parent(state); parent is not null; parent = Parent(parent))
    {
      depth++;
    }

    return depth;
  }

  private static bool IsWithin(State state, State ancestor)
  {
    for (State? current = state; current is not null; current = Parent(current))
    {
      if (ReferenceEquals(current, ancestor))
      {
        return true;
      }
    }

    return false;
  }
}
