#region Purpose
// The checks Build runs over the flattened machine (regions, history defaults, cross-region
// transitions) and the resolution of each transition target to its vertex, with the UML 2.5.1
// rule each failure names.
#endregion

#region Design
// ThrowIfCrossRegion:
// , SM011: a transition whose source and target lie in two regions of one orthogonal state
// needs a fork (14.2.3.7), which Ramani does not support yet.
//
// ChainOf:
// The state and its ancestors, outermost first.
//
// CheckRegion:
// The region a state declares, checked once every state is known. 060-010: each named
// region too, and a state declares either named regions or its implicit region.
//
// IsInside:
// True when state is a proper descendant of ancestor.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateMachineBuilder<TState, TContext>
  where TState : struct, Enum
{
  private Pseudostate ResolveExitPoint(Dictionary<string, Pseudostate> exitPoints, string name, string from)
  {
    if (exitPoints.TryGetValue(name, out Pseudostate? exitPoint))
    {
      return exitPoint;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets exit point '{name}', which is not a declared exit point. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
  }

  private void ThrowIfCrossRegion(Dictionary<TState, TState?> parents, Dictionary<TState, int> regionIndexes, TState source, TState target, string from)
  {
    if (!parents.ContainsKey(target))
    {
      return;
    }

    List<TState> sourceChain = ChainOf(parents, source);
    List<TState> targetChain = ChainOf(parents, target);
    int depth = 0;
    while (depth < sourceChain.Count && depth < targetChain.Count && EqualityComparer<TState>.Default.Equals(sourceChain[depth], targetChain[depth]))
    {
      depth++;
    }

    if (depth == 0 || depth == sourceChain.Count || depth == targetChain.Count || regionIndexes[sourceChain[depth]] == regionIndexes[targetChain[depth]])
    {
      return;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets '{target}', which is in another region of orthogonal state " +
      $"'{sourceChain[depth - 1]}' than its source. A transition into another orthogonal region needs a fork pseudostate " +
      "(UML 2.5.1 14.2.3.7), which Ramani does not support yet (SM011)."
    );
  }

  private static List<TState> ChainOf(Dictionary<TState, TState?> parents, TState state)
  {
    List<TState> chain = [];
    for (TState? level = state; level is TState current; level = parents[current])
    {
      chain.Add(current);
    }

    chain.Reverse();
    return chain;
  }

  private void CheckRegion(StateDeclaration<TState, TContext> declaration, Dictionary<TState, TState?> parents, Dictionary<TState, int> regionIndexes)
  {
    if (declaration.Regions.Count > 0)
    {
      if (declaration.Substates.Count > 0 || declaration.Initial is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares named regions and also substates or an initial pseudostate of its own. " +
          "Declare every substate inside a .Region(name, r => ...) (060-010)."
        );
      }

      if (declaration.History is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares named regions and a history pseudostate. A history Pseudostate belongs " +
          "to one Region (UML 2.5.1 14.5.8.6); Ramani's .History(...) is for a state's implicit region, and a named region has none yet (060-010)."
        );
      }
    }
    else if (declaration.Substates.Count == 0)
    {
      if (declaration.History is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares a history pseudostate but has no substates. " +
          "A history Pseudostate can only be defined for composite States (UML 2.5.1 14.2.3.7)."
        );
      }

      if (declaration.Initial is TState stray)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares an initial pseudostate targeting '{stray}' but has no substates " +
          "(UML 2.5.1 14.2.3.4.5 default entry)."
        );
      }

      return;
    }

    IReadOnlyList<RegionDeclaration<TState, TContext>> regions = declaration.RegionsOf();
    for (int index = 0; index < regions.Count; index++)
    {
      string region = declaration.Regions.Count > 0 ? $"region '{regions[index].Name}' of '{declaration.Id}'" : $"the region of composite state '{declaration.Id}'";
      if (regions[index].Initial is not TState initial)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': {region} has no initial pseudostate. Call .Initial(state) " +
          "on it. Ramani deems a region without one ill defined (UML 2.5.1 14.2.3.2, 14.2.3.4.5 default entry)."
        );
      }

      if (!parents.TryGetValue(initial, out TState? initialParent)
        || !EqualityComparer<TState?>.Default.Equals(initialParent, declaration.Id)
        || regionIndexes[initial] != index)
      {
        string owner = declaration.Regions.Count > 0 ? $"region '{regions[index].Name}' of '{declaration.Id}'" : $"'{declaration.Id}'";
        throw new InvalidOperationException
        (
          $"Machine '{Name}': the initial pseudostate of {owner} targets '{initial}', which is not a direct substate of it. " +
          "Ramani's initial transition targets a direct substate of its own region (UML 2.5.1 14.2.3.4.5 default entry)."
        );
      }
    }

    if (declaration.HistoryDefault is TState historyDefault && !IsInside(parents, historyDefault, declaration.Id))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the default history transition of '{declaration.Id}' targets '{historyDefault}', which is not a state " +
        "inside it (UML 2.5.1 14.2.3.7: the default history transition terminates on a substate of the composite State)."
      );
    }
  }

  private static bool IsInside(Dictionary<TState, TState?> parents, TState state, TState ancestor)
  {
    TState? current = parents.TryGetValue(state, out TState? parent) ? parent : null;
    while (current is TState level)
    {
      if (EqualityComparer<TState>.Default.Equals(level, ancestor))
      {
        return true;
      }

      current = parents[level];
    }

    return false;
  }

  private Pseudostate ResolveHistory(Dictionary<TState, Pseudostate> histories, TState composite, string from)
  {
    if (histories.TryGetValue(composite, out Pseudostate? history))
    {
      return history;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets the history of '{composite}', which is not a composite state " +
      "with a .History(...) pseudostate (UML 2.5.1 14.5.11.8 transition_vertices, 14.2.3.7)."
    );
  }

  private State ResolveLocal(Dictionary<TState, State> states, Dictionary<TState, TState?> parents, TState source, TState target, string from)
  {
    State resolved = Resolve(states, target, from);
    if (!IsInside(parents, target, source))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the local transition from {from} targets '{target}', which is not a state inside '{source}'. " +
        "A local Transition has a composite source State and does not exit it (UML 2.5.1 14.5.11.8 state_is_local, 14.2.3.8.1)."
      );
    }

    return resolved;
  }

  private Pseudostate ResolvePseudostate(Dictionary<string, Pseudostate> pseudostates, string name, PseudostateKind kind, string from)
  {
    if (pseudostates.TryGetValue(name, out Pseudostate? pseudostate) && pseudostate.Kind == kind)
    {
      return pseudostate;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets {kind} '{name}', which is not a declared {kind}. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
  }

  private State Resolve(Dictionary<TState, State> states, TState target, string from)
  {
    if (states.TryGetValue(target, out State? state))
    {
      return state;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets '{target}', which is not a declared state. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
  }
}
