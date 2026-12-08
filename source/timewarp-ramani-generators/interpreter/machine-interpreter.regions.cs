#region Purpose
// Reads the regions of a composite state: named regions and the implicit region, their
// initial and final states, and the region rules checked at the end of the chain.
#endregion
#region Design
// Phase 5: `.Region(name, r =>...)` on a state builder declares a named region, read
// through the seventh builder type, RegionBuilder (Initial, State with a configure lambda, Final). The
// region lambda is walked like a state lambda, with a region cursor beside the state cursor; each
// state declared in it records the region's index (StateModel.RegionIndex), and the owning state lists
// its regions (StateModel.Regions). The name must be a non-empty constant, unique among the state's
// regions, else SM012 or SM023. A state with named regions and also an implicit region (Initial, State
// or Final on its own builder), or with named regions and a history pseudostate, is SM023 (Build
// throws). The region rules (an initial per region that targets a direct substate of that region) are
// checked with the rest at the end of the chain; a region with no initial is SM004 (validator). SM011
// and SM026 need the whole model and are the validator's.
//
// DispatchNamedRegion:
// `.Region(name, r =>...)`. Reads the name, adds the region to the state, and walks the
// lambda's chain with the region cursor set; RegionBuilder calls declare the region's vertices.
//
// CheckRegions:
// Region rules that need every state: the composite's initial targets a direct substate,
// the history default is inside the composite.
//
// IsInside:
// True when state is a proper descendant of ancestor.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void DispatchNamedRegion(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, "'Region' needs a region name and a configure lambda");
      IsStopped = true;
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "the region name");
    if (name is not null && state.Regions.Any(region => region.Name == name))
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' declares region '{name}' twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
    }

    PendingRegion pending = new(name, state.Regions.Count, location);
    state.Regions.Add(pending);
    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingRegion? savedRegion = CurrentRegion;
    string? savedPrevious = PreviousCall;
    CurrentRegion = pending;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax inner in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(inner);
      if (IsStopped)
      {
        return;
      }
    }

    CurrentRegion = savedRegion;
    PreviousCall = savedPrevious;
  }

  private void DispatchNamedRegionInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (CurrentRegion is not PendingRegion region || ReadState(call) is not (string name, _))
    {
      return;
    }

    if (region.Initial is not null)
    {
      IllFormed
      (
        location,
        $"region '{region.Name}' of state '{CurrentState?.Name}' already has an initial pseudostate targeting '{region.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    region.Initial = name;
    region.InitialLocation = location;
  }

  private void DispatchNamedRegionFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState parent = CurrentState ?? PendingState.Unreadable(location);
    PendingRegion region = CurrentRegion ?? new PendingRegion(null, 0, location);
    region.SubstateCount++;
    if (ReadState(call) is (string name, string value) && parent.Name is not null && !parent.IsUnderUnreadable && region.Name is not null)
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location) { Parent = parent.Name, RegionIndex = region.Index }, NextOrder++);
    }
  }

  private void DispatchRegionInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    if (ReadState(call) is not (string name, _))
    {
      return;
    }

    if (state.Initial is not null)
    {
      IllFormed
      (
        location,
        $"the region of state '{state.Name}' already has an initial pseudostate targeting '{state.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    state.Initial = name;
    state.InitialLocation = location;
  }

  private void DispatchRegionFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState parent = CurrentState ?? PendingState.Unreadable(location);
    parent.SubstateCount++;
    if (ReadState(call) is (string name, string value) && parent.Name is not null && !parent.IsUnderUnreadable)
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location) { Parent = parent.Name }, NextOrder++);
    }
  }

  private void CheckRegions(Dictionary<string, StateModel> byName)
  {
    foreach (StateModel state in byName.Values.Where(static state => state.IsComposite))
    {
      string?[] initials = state.RegionInitials();
      for (int index = 0; index < initials.Length; index++)
      {
        if (initials[index] is not string initial || !RegionInitials.TryGetValue((state.Name, index), out LocationInfo? found) || found is not LocationInfo initialLocation)
        {
          continue;
        }

        string owner = state.Regions.Length > 0 ? $"region '{state.RegionName(index)}' of '{state.Name}'" : $"'{state.Name}'";
        if (!byName.TryGetValue(initial, out StateModel? target))
        {
          IllFormed
          (
            initialLocation,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
        else if (target.Parent != state.Name || target.RegionIndex != index)
        {
          IllFormed
          (
            initialLocation,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a direct substate of it " +
            "(Ramani: the initial transition targets a direct substate of its own region, UML 2.5.1 14.2.3.4.5 default entry)"
          );
        }
      }

      if (state.History is { Default: string @default } history && !IsInside(byName, @default, state.Name))
      {
        IllFormed
        (
          history.Location,
          $"the default history transition of '{state.Name}' targets '{@default}', which is not a state inside it " +
          "(UML 2.5.1 14.2.3.7: the default history transition terminates on a substate of the composite State)"
        );
      }
    }
  }

  private static bool IsInside(Dictionary<string, StateModel> byName, string state, string ancestor)
  {
    string? current = byName.TryGetValue(state, out StateModel? model) ? model.Parent : null;
    while (current is not null)
    {
      if (current == ancestor)
      {
        return true;
      }

      current = byName.TryGetValue(current, out StateModel? parent) ? parent.Parent : null;
    }

    return false;
  }
}
