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
  private List<(List<Transition> Path, Vertex End)> Follow(Transition firing, Func<Vertex, bool>? isEnd)
  {
    if (firing.Kind == TransitionKind.Internal && firing.Source is State source)
    {
      return isEnd is null || isEnd(source) ? [([], source)] : [];
    }

    return Follow(firing.Target, isEnd);
  }

  private List<(List<Transition> Path, Vertex End)> Follow(Vertex start, Func<Vertex, bool>? isEnd)
  {
    List<(List<Transition> Path, Vertex End)> found = [];
    Walk(start, isEnd, [], [start], found);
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

    foreach ((Transition? edge, Vertex next) in AutomaticEdges(vertex))
    {
      if (!visited.Add(next))
      {
        continue;
      }

      if (edge is not null)
      {
        path.Add(edge);
      }

      Walk(next, isEnd, path, visited, found);
      if (edge is not null)
      {
        path.RemoveAt(path.Count - 1);
      }

      visited.Remove(next);
    }
  }

  private IEnumerable<(Transition? Edge, Vertex Next)> AutomaticEdges(Vertex vertex)
  {
    switch (vertex)
    {
      case Pseudostate { Kind: PseudostateKind.ExitPoint }:
        yield break;
      case Pseudostate { Kind: PseudostateKind.ShallowHistory or PseudostateKind.DeepHistory } history:
        IReadOnlyList<string>? remembered = RememberedBy(history);
        if (remembered is null)
        {
          foreach (Transition transition in Outgoing(history))
          {
            yield return (transition, transition.Target);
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
          yield return (transition, transition.Target);
        }

        yield break;
      case ConnectionPointReference { Kind: PseudostateKind.EntryPoint } entry:
        yield return (null, entry.Owner);
        yield break;
      case ConnectionPointReference exit:
        foreach (Transition transition in Outgoing(exit))
        {
          yield return (transition, transition.Target);
        }

        yield break;
      case FinalState final:
        if (Parent(final) is State container)
        {
          foreach (Transition transition in Completions(container))
          {
            yield return (transition, transition.Target);
          }
        }

        yield break;
      case State { IsComposite: true } composite:
        foreach (Region region in composite.Regions)
        {
          yield return (null, region.Initial);
        }

        yield break;
      case State { DoActivity: null, IsSubmachineState: false } simple:
        foreach (Transition transition in Completions(simple))
        {
          yield return (transition, transition.Target);
        }

        yield break;
    }
  }

  private IEnumerable<Transition> Completions(State state) =>
    Outgoing(state).Where(static transition => transition.Triggers.Count == 0 && transition.FaultType is null);

  private IReadOnlyList<string>? RememberedBy(Pseudostate history)
  {
    if (history.Container?.State is not State composite)
    {
      return null;
    }

    foreach (MachineHistorySlot slot in StepHistory)
    {
      if (string.Equals(slot.State, composite.Name, StringComparison.Ordinal))
      {
        return slot.Configuration;
      }
    }

    return null;
  }

  private HashSet<string> Advance(HashSet<string> active, Transition firing, Vertex end)
  {
    HashSet<string> next = new(active, StringComparer.Ordinal);
    if (firing.Kind == TransitionKind.Internal)
    {
      return next;
    }

    State? source = firing.Source switch
    {
      State state => state,
      ConnectionPointReference reference => reference.Owner,
      _ => null,
    };
    State? entered = end as State;
    if (source is not null)
    {
      State left = source;
      while (Parent(left) is State parent && (entered is null || !IsWithin(entered, parent)))
      {
        left = parent;
      }

      next.RemoveWhere(name => StateNamed(name) is State state && IsWithin(state, left));
    }

    for (State? state = entered; state is not null; state = Parent(state))
    {
      next.Add(state.Name!);
    }

    return next;
  }
}
