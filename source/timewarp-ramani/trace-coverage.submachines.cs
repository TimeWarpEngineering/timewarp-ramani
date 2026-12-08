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
  private List<Explanation> SubmachineExplanations(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep, HashSet<string> active, HashSet<string> after, Func<Vertex, bool> isAfter)
  {
    List<Explanation> explanations = [];
    foreach (string name in active)
    {
      if (StateNamed(name) is not { IsSubmachineState: true } state)
      {
        continue;
      }

      TraceCoverage? childTraceCoverage = Children.GetValueOrDefault(state.SubmachineType!);
      MachineConfiguration? slotMachineConfiguration = SlotOf(beforeMachineConfiguration, state.Name!);
      MachineConfiguration? afterSlotMachineConfiguration = SlotOf(machineStep.MachineConfiguration, state.Name!);
      foreach (ConnectionPointReference connectionPointReference in state.Connections)
      {
        if (connectionPointReference.PseudostateKind != PseudostateKind.ExitPoint || (childTraceCoverage is not null && slotMachineConfiguration is not null && !childTraceCoverage.ReachesExit(slotMachineConfiguration, machineStep.Signal!, connectionPointReference.Name!)))
        {
          continue;
        }

        foreach (Transition exitTransition in Outgoing(connectionPointReference))
        {
          foreach ((List<Transition> path, Vertex endVertex) in Follow(exitTransition.TargetVertex, isAfter))
          {
            if (ReferenceEquals(endVertex, state) && childTraceCoverage is not null && afterSlotMachineConfiguration is not null && !childTraceCoverage.Enters(afterSlotMachineConfiguration))
            {
              continue;
            }

            explanations.Add(new Explanation([exitTransition], [exitTransition, .. path]));
          }
        }
      }

      if (after.Contains(state.Name!) && (childTraceCoverage is null || slotMachineConfiguration is null || afterSlotMachineConfiguration is null || childTraceCoverage.ReachesConfiguration(slotMachineConfiguration, machineStep.Signal!, afterSlotMachineConfiguration)))
      {
        explanations.Add(new Explanation([], []));
      }
    }

    return explanations;
  }

  private bool AnySubmachine(HashSet<string> active) => active.Any(name => StateNamed(name) is { IsSubmachineState: true });

  private bool ReachesExit(MachineConfiguration fromMachineConfiguration, ISignal signal, string exitPoint) =>
    Reaches(fromMachineConfiguration, signal, vertex => vertex is Pseudostate { PseudostateKind: PseudostateKind.ExitPoint } pointPseudostate && string.Equals(pointPseudostate.Name, exitPoint, StringComparison.Ordinal));

  private bool ReachesConfiguration(MachineConfiguration fromMachineConfiguration, ISignal signal, MachineConfiguration toMachineConfiguration)
  {
    HashSet<string> leaves = LeafNames(toMachineConfiguration.ActiveStates);
    return Reaches(fromMachineConfiguration, signal, vertex => vertex is State state && leaves.Contains(state.Name!));
  }

  private bool Reaches(MachineConfiguration fromMachineConfiguration, ISignal signal, Func<Vertex, bool> isEnd)
  {
    lock (GateLock)
    {
      StepHistory = fromMachineConfiguration.History;
      List<Explanation> explanations = [];
      Search(new HashSet<string>(fromMachineConfiguration.ActiveStates, StringComparer.Ordinal), [new Firing(ViolationState: null, signal)], 0, isEnd, [], [], explanations);
      return explanations.Count > 0;
    }
  }

  private bool Enters(MachineConfiguration toMachineConfiguration)
  {
    HashSet<string> leaves = LeafNames(toMachineConfiguration.ActiveStates);
    Func<Vertex, bool> isEnd = vertex => vertex is State state && leaves.Contains(state.Name!);
    lock (GateLock)
    {
      StepHistory = toMachineConfiguration.History;
      foreach (Region region in StateMachineDefinition.Regions)
      {
        if (Follow(region.InitialPseudostate, isEnd).Count > 0)
        {
          return true;
        }
      }

      foreach (Pseudostate pointPseudostate in StateMachineDefinition.ConnectionPoints)
      {
        if (pointPseudostate.PseudostateKind == PseudostateKind.EntryPoint && Follow(pointPseudostate, isEnd).Count > 0)
        {
          return true;
        }
      }

      return false;
    }
  }

  private static MachineConfiguration? SlotOf(MachineConfiguration machineConfiguration, string state)
  {
    foreach (MachineSubmachineSlot machineSubmachineSlot in machineConfiguration.Submachines ?? [])
    {
      if (string.Equals(machineSubmachineSlot.State, state, StringComparison.Ordinal))
      {
        return machineSubmachineSlot.MachineConfiguration;
      }
    }

    return null;
  }
}
