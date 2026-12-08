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
  private void DispatchOnFault(IMethodSymbol method, LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ITypeSymbol signalType = ((INamedTypeSymbol)method.ReturnType).TypeArguments[2];
    ITypeSymbol? faultType = method.TypeArguments.Length == 1
      ? method.TypeArguments[0]
      : SemanticModel.Compilation.GetTypeByMetadataName("System.Exception");
    if (faultType is null or ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(location, $"the exception type of OnFault<TException>() must be a concrete type");
      CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, -1, location) { IsReadable = false };
      return;
    }

    int triggerId = TriggerTypes.FindIndex(existing => SymbolEqualityComparer.Default.Equals(existing, signalType));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalType);
    }

    CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, triggerId, location)
    {
      IsReadable = state.Name is not null,
      FaultType = faultType,
    };
  }

  private void DispatchDo(InvocationExpressionSyntax call, IMethodSymbol method, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    bool hasResult = method.TypeArguments.Length == 1;
    if (arguments.Count != (hasResult ? 2 : 1))
    {
      Unreadable(location, hasResult ? "'Do<TResult>' needs an activity and a result behavior" : "'Do' needs exactly one argument");
      return;
    }

    ActivityModel? activity = ReadActivity(arguments[0].Expression, ActivityRole.DoActivity);
    ActivityModel? result = hasResult ? ReadActivity(arguments[1].Expression, ActivityRole.Behavior) : null;
    string? resultType = null;
    if (hasResult)
    {
      ITypeSymbol type = method.TypeArguments[0];
      if (type is ITypeParameterSymbol or IErrorTypeSymbol)
      {
        Unreadable(location, $"the result type '{type.ToDisplayString()}' of Do<TResult>() must be a concrete type");
        return;
      }

      resultType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes));
    }

    if (state.HasDoActivity && state.Name is not null)
    {
      IllFormed(location, $"state '{state.Name}' already has a doActivity (UML 2.5.1 Figure 14.1 doActivity 0..1)");
      return;
    }

    state.HasDoActivity = true;
    if (activity is not null && (!hasResult || result is not null))
    {
      state.DoActivity = new DoActivityModel(activity, resultType, result, location);
    }
  }

  private void ReportUnraisedFaults(Dictionary<string, StateModel> byName, List<TransitionModel> transitions)
  {
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (TransitionModel transition in transitions.Where(static transition => transition.IsFault))
    {
      bool canFault = byName.Values.Any
      (
        state => state.DoActivity is not null && (state.Name == transition.Source || IsInside(byName, state.Name, transition.Source))
      );
      if (!canFault && reported.Add(transition.Source))
      {
        Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.FaultNeverRaised, transition.Location, MachineName, transition.Source));
      }
    }
  }

  private static int FaultDepthOf(ITypeSymbol type)
  {
    int depth = 0;
    for (INamedTypeSymbol? current = type.BaseType; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
    {
      depth++;
    }

    return depth;
  }
}
