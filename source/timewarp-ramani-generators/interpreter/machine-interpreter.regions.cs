#region Purpose
// Reads the regions of a composite state: named regions and the implicit region, their
// initial and final states, and the region rules checked at the end of the chain.
#endregion
#region Design
// Phase 5: `.Region(name, r => ...)` on a state builder declares a named region, read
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
  private void DispatchNamedRegion(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    if (argumentsSeparatedSyntaxList.Count != 2)
    {
      Unreadable(locationInfo, "'Region' needs a region name and a configure lambda");
      IsStopped = true;
      return;
    }

    string? name = ReadConstantName(argumentsSeparatedSyntaxList[0].Expression, "the region name");
    if (name is not null && pendingState.Regions.Any(regionPendingRegion => regionPendingRegion.Name == name))
    {
      IllFormed
      (
        locationInfo,
        $"state '{pendingState.Name}' declares region '{name}' twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
    }

    PendingRegion pendingRegion = new(name, pendingState.Regions.Count, locationInfo);
    pendingState.Regions.Add(pendingRegion);
    if (ConfigureChain(argumentsSeparatedSyntaxList[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingRegion? savedPendingRegion = CurrentPendingRegion;
    string? savedPrevious = PreviousCall;
    CurrentPendingRegion = pendingRegion;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(invocationExpressionSyntax);
      if (IsStopped)
      {
        return;
      }
    }

    CurrentPendingRegion = savedPendingRegion;
    PreviousCall = savedPrevious;
  }

  private void DispatchNamedRegionInitial(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (CurrentPendingRegion is not PendingRegion pendingRegion || ReadState(callInvocationExpressionSyntax) is not (string name, _))
    {
      return;
    }

    if (pendingRegion.Initial is not null)
    {
      IllFormed
      (
        locationInfo,
        $"region '{pendingRegion.Name}' of state '{CurrentPendingState?.Name}' already has an initial pseudostate targeting '{pendingRegion.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    pendingRegion.Initial = name;
    pendingRegion.InitialLocationInfo = locationInfo;
  }

  private void DispatchNamedRegionFinal(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState parentPendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    PendingRegion pendingRegion = CurrentPendingRegion ?? new PendingRegion(null, 0, locationInfo);
    pendingRegion.SubstateCount++;
    if (ReadState(callInvocationExpressionSyntax) is (string name, string value) && parentPendingState.Name is not null && !parentPendingState.IsUnderUnreadable && pendingRegion.Name is not null)
    {
      AddState(new StateModel(name, value, IsFinal: true, EntryActivityModel: null, ExitActivityModel: null, locationInfo) { Parent = parentPendingState.Name, RegionIndex = pendingRegion.Index }, NextOrder++);
    }
  }

  private void DispatchRegionInitial(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    if (ReadState(callInvocationExpressionSyntax) is not (string name, _))
    {
      return;
    }

    if (pendingState.Initial is not null)
    {
      IllFormed
      (
        locationInfo,
        $"the region of state '{pendingState.Name}' already has an initial pseudostate targeting '{pendingState.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    pendingState.Initial = name;
    pendingState.InitialLocationInfo = locationInfo;
  }

  private void DispatchRegionFinal(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState parentPendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    parentPendingState.SubstateCount++;
    if (ReadState(callInvocationExpressionSyntax) is (string name, string value) && parentPendingState.Name is not null && !parentPendingState.IsUnderUnreadable)
    {
      AddState(new StateModel(name, value, IsFinal: true, EntryActivityModel: null, ExitActivityModel: null, locationInfo) { Parent = parentPendingState.Name }, NextOrder++);
    }
  }

  private void CheckRegions(Dictionary<string, StateModel> byName)
  {
    foreach (StateModel stateModel in byName.Values.Where(static stateModel => stateModel.IsComposite))
    {
      string?[] initials = stateModel.RegionInitials();
      for (int index = 0; index < initials.Length; index++)
      {
        if (initials[index] is not string initial || !RegionInitials.TryGetValue((stateModel.Name, index), out LocationInfo? locationInfo) || locationInfo is not LocationInfo initialLocationInfo)
        {
          continue;
        }

        string owner = stateModel.RegionsEquatableArray.Length > 0 ? $"region '{stateModel.RegionName(index)}' of '{stateModel.Name}'" : $"'{stateModel.Name}'";
        if (!byName.TryGetValue(initial, out StateModel? targetStateModel))
        {
          IllFormed
          (
            initialLocationInfo,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
        else if (targetStateModel.Parent != stateModel.Name || targetStateModel.RegionIndex != index)
        {
          IllFormed
          (
            initialLocationInfo,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a direct substate of it " +
            "(Ramani: the initial transition targets a direct substate of its own region, UML 2.5.1 14.2.3.4.5 default entry)"
          );
        }
      }

      if (stateModel.HistoryModel is { Default: string @default } historyModel && !IsInside(byName, @default, stateModel.Name))
      {
        IllFormed
        (
          historyModel.LocationInfo,
          $"the default history transition of '{stateModel.Name}' targets '{@default}', which is not a state inside it " +
          "(UML 2.5.1 14.2.3.7: the default history transition terminates on a substate of the composite State)"
        );
      }
    }
  }

  private static bool IsInside(Dictionary<string, StateModel> byName, string state, string ancestor)
  {
    string? current = byName.TryGetValue(state, out StateModel? stateModel) ? stateModel.Parent : null;
    while (current is not null)
    {
      if (current == ancestor)
      {
        return true;
      }

      current = byName.TryGetValue(current, out StateModel? parentStateModel) ? parentStateModel.Parent : null;
    }

    return false;
  }
}
