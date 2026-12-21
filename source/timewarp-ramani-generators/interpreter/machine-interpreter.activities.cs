#region Purpose
// Reads doActivities: Do, Do<TResult>, the OnFault rows, and the end-of-chain fault
// checks.
#endregion
#region Design
// Phase 4: `.Do(activity)` and `.Do<TResult>(activity, result)` (a second one in a state is
// SM023). The activity is read like a behavior, except that a lambda may be async (the only async
// behavior, StateBuilder Design); an async entry, exit, effect, guard or invariant stays an error.
// TResult comes from the bound method's type argument. `.OnFault<TException>()` and `.OnFault()` are
// transitions on DoActivityFaulted with the exception type (System.Exception for `.OnFault()`) and its
// inheritance depth; `.Else()` on one is SM023 (Build throws), and so is `.On<DoActivityFaulted>()` or
// `.On<DoActivityCompleted>()`, which would take the pump's own records as ordinary signals. SM024 (a
// fault row on a state where neither it nor a state inside it has a doActivity) is reported at the
// end of the chain, when every state is known.
//
// DispatchOnFault:
// `.OnFault<TException>()` / `.OnFault()` is a transition on DoActivityFaulted, raised by the
// pump, with the exception type as a filter in front of the guard.
//
// DispatchDo:
// `.Do(activity)` or `.Do<TResult>(activity, result)`. A second one in a state is SM023.
//
// ReportUnraisedFaults:
// SM024: a fault row on a state where no doActivity can fault: neither the state nor any
// state inside it has `.Do(...)`.
//
// FaultDepthOf:
// Inheritance distance from System.Exception: the deeper of two matching fault types is more specific.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void DispatchOnFault(IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    ReportOpenTransition();
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    ITypeSymbol signalTypeSymbol = ((INamedTypeSymbol)methodSymbol.ReturnType).TypeArguments[2];
    ITypeSymbol? faultTypeSymbol = methodSymbol.TypeArguments.Length == 1
      ? methodSymbol.TypeArguments[0]
      : SemanticModel.Compilation.GetTypeByMetadataName("System.Exception");
    if (faultTypeSymbol is null or ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(locationInfo, $"the exception type of OnFault<TException>() must be a concrete type");
      CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, -1, locationInfo) { IsReadable = false };
      return;
    }

    int triggerId = TriggerTypes.FindIndex(existingTypeSymbol => SymbolEqualityComparer.Default.Equals(existingTypeSymbol, signalTypeSymbol));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalTypeSymbol);
    }

    CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, triggerId, locationInfo)
    {
      IsReadable = pendingState.Name is not null,
      FaultTypeSymbol = faultTypeSymbol,
    };
  }

  private void DispatchDo(InvocationExpressionSyntax callInvocationExpressionSyntax, IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    bool hasResult = methodSymbol.TypeArguments.Length == 1;
    if (argumentsSeparatedSyntaxList.Count != (hasResult ? 2 : 1))
    {
      Unreadable(locationInfo, hasResult ? "'Do<TResult>' needs an activity and a result behavior" : "'Do' needs exactly one argument");
      return;
    }

    ActivityModel? activityModel = ReadActivity(argumentsSeparatedSyntaxList[0].Expression, ActivityRole.DoActivity);
    ActivityModel? resultActivityModel = hasResult ? ReadActivity(argumentsSeparatedSyntaxList[1].Expression, ActivityRole.Behavior) : null;
    string? resultType = null;
    if (hasResult)
    {
      ITypeSymbol typeSymbol = methodSymbol.TypeArguments[0];
      if (typeSymbol is ITypeParameterSymbol or IErrorTypeSymbol)
      {
        Unreadable(locationInfo, $"the result type '{typeSymbol.ToDisplayString()}' of Do<TResult>() must be a concrete type");
        return;
      }

      resultType = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes));
    }

    if (pendingState.HasDoActivity && pendingState.Name is not null)
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already has a doActivity (UML 2.5.1 Figure 14.1 doActivity 0..1)");
      return;
    }

    pendingState.HasDoActivity = true;
    if (activityModel is not null && (!hasResult || resultActivityModel is not null))
    {
      pendingState.DoActivityModel = new DoActivityModel(activityModel, resultType, resultActivityModel, locationInfo);
    }
  }

  private void ReportUnraisedFaults(Dictionary<string, StateModel> byName, List<TransitionModel> transitions)
  {
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (TransitionModel transitionModel in transitions.Where(static transitionModel => transitionModel.IsFault))
    {
      bool canFault = byName.Values.Any
      (
        stateModel => stateModel.DoActivityModel is not null && (stateModel.Name == transitionModel.Source || IsInside(byName, stateModel.Name, transitionModel.Source))
      );
      if (!canFault && reported.Add(transitionModel.Source))
      {
        Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.FaultNeverRaisedDiagnosticDescriptor, transitionModel.LocationInfo, MachineName, transitionModel.Source));
      }
    }
  }

  private static int FaultDepthOf(ITypeSymbol typeSymbol)
  {
    int depth = 0;
    for (INamedTypeSymbol? currentNamedTypeSymbol = typeSymbol.BaseType; currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      depth++;
    }

    return depth;
  }
}
