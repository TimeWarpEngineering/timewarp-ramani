#region Purpose
// TraceCoverage: explaining a host step whose signal a submachine state took (060-009 submachines).
#endregion
#region Design
// The host sees the submachine only through its slot in the configuration (MachineSubmachineSlot). When
// no host transition explains a Taken step and a submachine state is active, the step is the
// submachine's, and it can end three ways:
// - the submachine left by exit point X: a host via-exit transition from X explains the step if it
//   reaches the host's configuration after the step; when it re-enters the same submachine state, the
//   submachine's new configuration must be one an entry (its initial or an entry point) can reach;
// - the submachine is still running: the host after the step still holds the state;
// - with the submachine's definition (the constructor's submachines) each case is checked against the
//   submachine: the signal must lead from the slot before the step to exit X, or to the slot after it.
//   Without it every case that fits the host is a possible explanation, so the step is ambiguous.
// Guards are not evaluated, in the host or the submachine.
//
// ReachesExit:
// Whether `signal`, dispatched in `from`, leads to the exit point named `exitPoint`.
//
// ReachesConfiguration:
// Whether `signal`, dispatched in `from`, leads to a leaf of `to`.
//
// Enters:
// Whether entering this machine (its initial transition or an entry point) leads to a leaf of `to`.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private List<Explanation> SubmachineExplanations(MachineConfiguration before, MachineStep step, HashSet<string> active, HashSet<string> after, Func<Vertex, bool> isAfter)
  {
    List<Explanation> explanations = [];
    foreach (string name in active)
    {
      if (StateNamed(name) is not { IsSubmachineState: true } state)
      {
        continue;
      }

      TraceCoverage? child = Children.GetValueOrDefault(state.Submachine!);
      MachineConfiguration? slot = SlotOf(before, state.Name!);
      MachineConfiguration? afterSlot = SlotOf(step.Configuration, state.Name!);
      foreach (ConnectionPointReference reference in state.Connections)
      {
        if (reference.Kind != PseudostateKind.ExitPoint || (child is not null && slot is not null && !child.ReachesExit(slot, step.Signal!, reference.Name!)))
        {
          continue;
        }

        foreach (Transition exit in Outgoing(reference))
        {
          foreach ((List<Transition> path, Vertex end) in Follow(exit.Target, isAfter))
          {
            if (ReferenceEquals(end, state) && child is not null && afterSlot is not null && !child.Enters(afterSlot))
            {
              continue;
            }

            explanations.Add(new Explanation([exit], [exit, .. path]));
          }
        }
      }

      if (after.Contains(state.Name!) && (child is null || slot is null || afterSlot is null || child.ReachesConfiguration(slot, step.Signal!, afterSlot)))
      {
        explanations.Add(new Explanation([], []));
      }
    }

    return explanations;
  }

  private bool AnySubmachine(HashSet<string> active) => active.Any(name => StateNamed(name) is { IsSubmachineState: true });

  private bool ReachesExit(MachineConfiguration from, ISignal signal, string exitPoint) =>
    Reaches(from, signal, vertex => vertex is Pseudostate { Kind: PseudostateKind.ExitPoint } point && string.Equals(point.Name, exitPoint, StringComparison.Ordinal));

  private bool ReachesConfiguration(MachineConfiguration from, ISignal signal, MachineConfiguration to)
  {
    HashSet<string> leaves = LeafNames(to.ActiveStates);
    return Reaches(from, signal, vertex => vertex is State state && leaves.Contains(state.Name!));
  }

  private bool Reaches(MachineConfiguration from, ISignal signal, Func<Vertex, bool> isEnd)
  {
    lock (Gate)
    {
      StepHistory = from.History;
      List<Explanation> explanations = [];
      Search(new HashSet<string>(from.ActiveStates, StringComparer.Ordinal), [new Firing(ViolationState: null, signal)], 0, isEnd, [], [], explanations);
      return explanations.Count > 0;
    }
  }

  private bool Enters(MachineConfiguration to)
  {
    HashSet<string> leaves = LeafNames(to.ActiveStates);
    Func<Vertex, bool> isEnd = vertex => vertex is State state && leaves.Contains(state.Name!);
    lock (Gate)
    {
      StepHistory = to.History;
      foreach (Region region in Definition.Regions)
      {
        if (Follow(region.Initial, isEnd).Count > 0)
        {
          return true;
        }
      }

      foreach (Pseudostate point in Definition.ConnectionPoints)
      {
        if (point.Kind == PseudostateKind.EntryPoint && Follow(point, isEnd).Count > 0)
        {
          return true;
        }
      }

      return false;
    }
  }

  private static MachineConfiguration? SlotOf(MachineConfiguration configuration, string state)
  {
    foreach (MachineSubmachineSlot slot in configuration.Submachines ?? [])
    {
      if (string.Equals(slot.State, state, StringComparison.Ordinal))
      {
        return slot.Configuration;
      }
    }

    return null;
  }
}
