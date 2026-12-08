#region Purpose
// TraceCoverage: following a firing through the automatic edges of the definition, and the active
// configuration a firing leaves behind.
#endregion
#region Design
// The edge rules are listed in trace-coverage.explain.cs Design. Walk keeps simple paths (a vertex
// once per path), so completion cycles end, and stops at MaxExplanations runs.
//
// Follow:
// The runs from a firing: (the automatic transitions taken, the vertex the run stops in). With no end
// predicate a run may stop in any state it reaches (a firing that another firing follows).
//
// RememberedBy:
// The states a history pseudostate re-enters: its composite's history slot, or null when the slot is
// empty and the default transition runs (UML 2.5.1 14.2.3.4.5).
//
// Advance:
// The active configuration after a firing that ran from its source to `end`: the source's branch below
// the lowest state containing both is left, and `end` and its containers are entered.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private List<(List<Transition> Path, Vertex End)> Follow(Transition firingTransition, Func<Vertex, bool>? isEnd)
  {
    if (firingTransition.TransitionKind == TransitionKind.Internal && firingTransition.SourceVertex is State sourceState)
    {
      return isEnd is null || isEnd(sourceState) ? [([], sourceState)] : [];
    }

    return Follow(firingTransition.TargetVertex, isEnd);
  }

  private List<(List<Transition> Path, Vertex End)> Follow(Vertex startVertex, Func<Vertex, bool>? isEnd)
  {
    List<(List<Transition> Path, Vertex End)> found = [];
    Walk(startVertex, isEnd, [], [startVertex], found);
    return found;
  }

  private void Walk(Vertex vertex, Func<Vertex, bool>? isEnd, List<Transition> path, HashSet<Vertex> visited, List<(List<Transition> Path, Vertex End)> found)
  {
    if (found.Count >= MaxExplanations)
    {
      return;
    }

    if (isEnd is null)
    {
      if (vertex is State)
      {
        found.Add(([.. path], vertex));
      }
    }
    else if (isEnd(vertex))
    {
      found.Add(([.. path], vertex));
      return;
    }

    foreach ((Transition? edgeTransition, Vertex nextVertex) in AutomaticEdges(vertex))
    {
      if (!visited.Add(nextVertex))
      {
        continue;
      }

      if (edgeTransition is not null)
      {
        path.Add(edgeTransition);
      }

      Walk(nextVertex, isEnd, path, visited, found);
      if (edgeTransition is not null)
      {
        path.RemoveAt(path.Count - 1);
      }

      visited.Remove(nextVertex);
    }
  }

  private IEnumerable<(Transition? Edge, Vertex Next)> AutomaticEdges(Vertex vertex)
  {
    switch (vertex)
    {
      case Pseudostate { PseudostateKind: PseudostateKind.ExitPoint }:
        yield break;
      case Pseudostate { PseudostateKind: PseudostateKind.ShallowHistory or PseudostateKind.DeepHistory } historyPseudostate:
        IReadOnlyList<string>? remembered = RememberedBy(historyPseudostate);
        if (remembered is null)
        {
          foreach (Transition transition in Outgoing(historyPseudostate))
          {
            yield return (transition, transition.TargetVertex);
          }

          yield break;
        }

        foreach (string name in remembered)
        {
          if (StateNamed(name) is State state)
          {
            yield return (null, state);
          }
        }

        yield break;
      case Pseudostate pseudostate:
        foreach (Transition transition in Outgoing(pseudostate))
        {
          yield return (transition, transition.TargetVertex);
        }

        yield break;
      case ConnectionPointReference { PseudostateKind: PseudostateKind.EntryPoint } connectionPointReference:
        yield return (null, connectionPointReference.OwnerState);
        yield break;
      case ConnectionPointReference exitConnectionPointReference:
        foreach (Transition transition in Outgoing(exitConnectionPointReference))
        {
          yield return (transition, transition.TargetVertex);
        }

        yield break;
      case FinalState finalState:
        if (Parent(finalState) is State containerState)
        {
          foreach (Transition transition in Completions(containerState))
          {
            yield return (transition, transition.TargetVertex);
          }
        }

        yield break;
      case State { IsComposite: true } compositeState:
        foreach (Region region in compositeState.Regions)
        {
          yield return (null, region.InitialPseudostate);
        }

        yield break;
      case State { DoActivityDelegate: null, IsSubmachineState: false } simpleState:
        foreach (Transition transition in Completions(simpleState))
        {
          yield return (transition, transition.TargetVertex);
        }

        yield break;
    }
  }

  private IEnumerable<Transition> Completions(State state) =>
    Outgoing(state).Where(static transition => transition.Triggers.Count == 0 && transition.FaultType is null);

  private IReadOnlyList<string>? RememberedBy(Pseudostate historyPseudostate)
  {
    if (historyPseudostate.ContainerRegion?.State is not State compositeState)
    {
      return null;
    }

    foreach (MachineHistorySlot machineHistorySlot in StepHistory)
    {
      if (string.Equals(machineHistorySlot.State, compositeState.Name, StringComparison.Ordinal))
      {
        return machineHistorySlot.Configuration;
      }
    }

    return null;
  }

  private HashSet<string> Advance(HashSet<string> active, Transition firingTransition, Vertex endVertex)
  {
    HashSet<string> next = new(active, StringComparer.Ordinal);
    if (firingTransition.TransitionKind == TransitionKind.Internal)
    {
      return next;
    }

    State? sourceState = firingTransition.SourceVertex switch
    {
      State state => state,
      ConnectionPointReference connectionPointReference => connectionPointReference.OwnerState,
      _ => null,
    };
    State? enteredState = endVertex as State;
    if (sourceState is not null)
    {
      State leftState = sourceState;
      while (Parent(leftState) is State parentState && (enteredState is null || !IsWithin(enteredState, parentState)))
      {
        leftState = parentState;
      }

      next.RemoveWhere(name => StateNamed(name) is State state && IsWithin(state, leftState));
    }

    for (State? state = enteredState; state is not null; state = Parent(state))
    {
      next.Add(state.Name!);
    }

    return next;
  }
}
