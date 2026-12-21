#region Purpose
// Reads the state declarations of the chain: Initial, State (with its configure lambda), Final,
// Entry and Exit, Done, and the completed state's model.
#endregion
#region Design
// Composite states: `.State(id, s => ...)` (on the machine or a state builder) carries a
// configure lambda. The interpreter reads the lambda body as a chain rooted at the lambda's
// parameter (an expression body, or a block of expression statements, each such a chain) and walks
// it with the same Dispatch, after pushing the state cursor; the cursor is popped when the lambda's
// chain ends. So nesting is a stack of cursors, and every call still binds to one of the four
// builder types. A configure argument that is not such a lambda is SM012. Inside the lambda:
// - Initial, State, Final and History on the state builder declare the state's region;
// - `.Done()` on the lambda's state builder is SM023 (the run-time builder throws: the lambda
//   completes the state), and the walk stops, because the chain after it is on the machine builder;
// - a transition still open when the lambda's chain ends, or when a later `.On` starts another, is
//   SM023 (Build throws: it was never added).
// History on the machine builder does not bind (the top region has no history pseudostate). Like
// SM005, the interpreter names the UML rule for it: SM007. History on a state that ends up with no
// substates is SM007 too. The region rules Build enforces (composite initial targets a direct
// substate, history default inside the composite, GoToHistory to a composite with history,
// GoToLocal to a state inside its composite source) are SM023; a composite with no initial is SM004,
// reported by the validator.
// States are listed in declaration order (a composite before its substates), not completion order.
//
// DispatchLambdaState:
// `.State(id, s =>...)`. Reads the id, pushes the state cursor, walks the lambda's chain,
// pops the cursor and completes the state, as the run-time builder does when the lambda returns.
// `.Submachine<TMachine>(id,...)`. The machine type must be a concrete class.
//
// ConfigureChain:
// The calls of a configure lambda: an expression body, or a block of expression statements, each
// a chain of member calls rooted at the lambda's single parameter. Otherwise SM012 and null.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void DispatchInitial(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (ReadState(callInvocationExpressionSyntax) is not (string name, _))
    {
      return;
    }

    if (InitialState is not null)
    {
      IllFormed
      (
        locationInfo,
        $"the region already has an initial pseudostate targeting '{InitialState}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    InitialState = name;
    InitialLocationInfo = locationInfo;
  }

  private void DispatchState(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    (string Name, string Value)? state = ReadState(callInvocationExpressionSyntax);
    CurrentPendingState = state is (string name, string value) ? new PendingState(name, value, locationInfo) : PendingState.Unreadable(locationInfo);
    CurrentPendingState.Order = NextOrder++;
  }

  private void DispatchLambdaState
  (
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    PendingState? parentPendingState,
    ITypeSymbol? submachineTypeSymbol = null,
    int regionIndex = 0,
    PendingRegion? pendingRegion = null
  )
  {
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    if (argumentsSeparatedSyntaxList.Count != 2)
    {
      Unreadable(locationInfo, $"'{MethodName(callInvocationExpressionSyntax)}' needs a state and a configure lambda");
      IsStopped = true;
      return;
    }

    (string Name, string Value)? id = ReadStateExpression(argumentsSeparatedSyntaxList[0].Expression);
    PendingState pendingState = id is (string name, string value) ? new PendingState(name, value, locationInfo) : PendingState.Unreadable(locationInfo);
    pendingState.Order = NextOrder++;
    pendingState.IsConfiguredByLambda = true;
    pendingState.Parent = parentPendingState?.Name;
    pendingState.RegionIndex = regionIndex;
    pendingState.IsUnderUnreadable = parentPendingState is { Name: null } || parentPendingState is { IsUnderUnreadable: true } || pendingRegion is { Name: null };
    if (submachineTypeSymbol is not null)
    {
      if (submachineTypeSymbol is ITypeParameterSymbol or IErrorTypeSymbol || submachineTypeSymbol.TypeKind != TypeKind.Class)
      {
        Unreadable(locationInfo, $"the submachine type '{submachineTypeSymbol.ToDisplayString()}' of Submachine<TMachine>() must be a generated machine class");
        pendingState.IsUnderUnreadable = true;
      }

      pendingState.SubmachineType = submachineTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    if (pendingRegion is not null)
    {
      pendingRegion.SubstateCount++;
    }
    else if (parentPendingState is not null)
    {
      parentPendingState.SubstateCount++;
    }

    if (ConfigureChain(argumentsSeparatedSyntaxList[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingState? savedPendingState = CurrentPendingState;
    PendingTransition? savedPendingTransition = CurrentPendingTransition;
    PendingPseudostate? savedPendingPseudostate = CurrentPendingPseudostate;
    PendingRegion? savedPendingRegion = CurrentPendingRegion;
    string? savedPrevious = PreviousCall;
    CurrentPendingState = pendingState;
    CurrentPendingTransition = null;
    CurrentPendingPseudostate = null;
    CurrentPendingRegion = null;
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

    ReportOpenTransition();
    CurrentPendingState = savedPendingState;
    CurrentPendingTransition = savedPendingTransition;
    CurrentPendingPseudostate = savedPendingPseudostate;
    CurrentPendingRegion = savedPendingRegion;
    PreviousCall = savedPrevious;
    CompleteState(pendingState);
  }

  private List<InvocationExpressionSyntax>? ConfigureChain(ExpressionSyntax argumentExpressionSyntax)
  {
    string? parameter = argumentExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesizedLambdaExpressionSyntax => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.ValueText,
      _ => null,
    };
    LambdaExpressionSyntax? lambdaExpressionSyntax = argumentExpressionSyntax as LambdaExpressionSyntax;
    List<ExpressionSyntax> chains = [];
    if (lambdaExpressionSyntax?.ExpressionBody is ExpressionSyntax bodyExpressionSyntax)
    {
      chains.Add(bodyExpressionSyntax);
    }
    else if (lambdaExpressionSyntax?.Block is BlockSyntax blockSyntax && blockSyntax.Statements.All(static statementSyntax => statementSyntax is ExpressionStatementSyntax))
    {
      chains.AddRange(blockSyntax.Statements.Cast<ExpressionStatementSyntax>().Select(static expressionStatementSyntax => expressionStatementSyntax.Expression));
    }

    if (parameter is null || lambdaExpressionSyntax is null || chains.Count == 0 && lambdaExpressionSyntax.Block is not { Statements.Count: 0 })
    {
      Unreadable
      (
        LocationInfo.From(argumentExpressionSyntax),
        "the configure argument must be a lambda with one parameter whose body is a chain of builder calls on that parameter, " +
        "for example s => s.Initial(...).State(...)"
      );
      return null;
    }

    List<InvocationExpressionSyntax> calls = [];
    foreach (ExpressionSyntax chainExpressionSyntax in chains)
    {
      List<InvocationExpressionSyntax> part = [];
      ExpressionSyntax? receiverExpressionSyntax = Unwrap(chainExpressionSyntax);
      while (receiverExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax)
      {
        part.Add(invocationExpressionSyntax);
        receiverExpressionSyntax = MachineChainLocator.ReceiverOf(invocationExpressionSyntax);
      }

      if (receiverExpressionSyntax is not IdentifierNameSyntax rootIdentifierNameSyntax || rootIdentifierNameSyntax.Identifier.ValueText != parameter)
      {
        Unreadable
        (
          LocationInfo.From(chainExpressionSyntax),
          $"'{chainExpressionSyntax}' is not a chain of builder calls on the lambda parameter '{parameter}'; the generator reads only " +
          $"{parameter}.Initial(...).State(...)... in a configure lambda"
        );
        return null;
      }

      part.Reverse();
      calls.AddRange(part);
    }

    return calls;

    static ExpressionSyntax? Unwrap(ExpressionSyntax? expressionSyntax)
    {
      while (true)
      {
        switch (expressionSyntax)
        {
          case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
            expressionSyntax = parenthesizedExpressionSyntax.Expression;
            break;
          case PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression):
            expressionSyntax = postfixUnaryExpressionSyntax.Operand;
            break;
          default:
            return expressionSyntax;
        }
      }
    }
  }

  private void DispatchFinal(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (ReadState(callInvocationExpressionSyntax) is (string name, string value))
    {
      AddState(new StateModel(name, value, IsFinal: true, EntryActivityModel: null, ExitActivityModel: null, locationInfo), NextOrder++);
    }
  }

  private void DispatchEntryOrExit(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo, bool isEntry)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    ActivityModel? behaviorActivityModel = ReadBehavior(callInvocationExpressionSyntax);
    string kind = isEntry ? "entry" : "exit";
    if ((isEntry ? pendingState.HasEntry : pendingState.HasExit) && pendingState.Name is not null)
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already has an {kind} behavior (UML 2.5.1 Figure 14.1 {kind} 0..1)");
    }

    if (isEntry)
    {
      pendingState.HasEntry = true;
      pendingState.EntryActivityModel = behaviorActivityModel;
    }
    else
    {
      pendingState.HasExit = true;
      pendingState.ExitActivityModel = behaviorActivityModel;
    }
  }

  private void DispatchStateDone()
  {
    if (CurrentPendingState is not PendingState pendingState)
    {
      return;
    }

    CurrentPendingState = null;
    CompleteState(pendingState);
  }

  private void CompleteState(PendingState pendingState)
  {
    if (pendingState.Name is null || pendingState.Value is null || pendingState.IsUnderUnreadable)
    {
      return;
    }

    bool hasNamedRegions = pendingState.Regions.Count > 0;
    if (hasNamedRegions && (pendingState.SubstateCount > 0 || pendingState.Initial is not null))
    {
      IllFormed
      (
        pendingState.LocationInfo,
        $"state '{pendingState.Name}' declares named regions and also substates or an initial pseudostate of its own; declare every " +
        "substate inside a .Region(name, r => ...) (Build throws)"
      );
    }

    if (hasNamedRegions && pendingState.HistoryModel is HistoryModel regionHistoryModel)
    {
      IllFormed
      (
        regionHistoryModel.LocationInfo,
        $"state '{pendingState.Name}' declares named regions and a history pseudostate; a history Pseudostate belongs to one Region " +
        "(UML 2.5.1 14.5.8.6), and a named region has none yet (Build throws)"
      );
    }

    bool isComposite = pendingState.SubstateCount > 0 || hasNamedRegions;
    if (!isComposite && pendingState.HistoryModel is HistoryModel historyModel)
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create(RamaniDiagnostics.HistoryOutsideCompositeDiagnosticDescriptor, historyModel.LocationInfo, MachineName, $"state '{pendingState.Name}', which has no substates")
      );
    }

    if (!isComposite && pendingState.Initial is not null)
    {
      IllFormed
      (
        pendingState.InitialLocationInfo!,
        $"state '{pendingState.Name}' declares an initial pseudostate targeting '{pendingState.Initial}' but has no substates " +
        "(UML 2.5.1 14.2.3.4.5 default entry)"
      );
    }

    StateModel stateModel = new(pendingState.Name, pendingState.Value, IsFinal: false, pendingState.EntryActivityModel, pendingState.ExitActivityModel, pendingState.LocationInfo)
    {
      Parent = pendingState.Parent,
      IsComposite = isComposite,
      InitialSubstate = hasNamedRegions ? (pendingState.Regions.Count == 1 ? pendingState.Regions[0].Initial : null) : isComposite ? pendingState.Initial : null,
      HistoryModel = isComposite && !hasNamedRegions ? pendingState.HistoryModel : null,
      RegionIndex = pendingState.RegionIndex,
      RegionsEquatableArray = new EquatableArray<RegionModel>(pendingState.Regions.Select(static pendingRegion => new RegionModel(pendingRegion.Name ?? string.Empty, pendingRegion.Initial, pendingRegion.LocationInfo)).ToImmutableArray()),
      DeferredEquatableArray = new EquatableArray<string>(pendingState.Deferred.Select(static deferred => deferred.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).ToImmutableArray()),
      InvariantsEquatableArray = new EquatableArray<InvariantModel>(pendingState.Invariants.ToImmutableArray()),
      RefusalsEquatableArray = RefusalModelsOf(pendingState),
      RefuseOthersActivityModel = pendingState.RefuseOthersActivityModel,
      DoActivityModel = pendingState.DoActivityModel,
      SubmachineModel = pendingState.SubmachineType is string submachineType
        ? new SubmachineModel(submachineType, new EquatableArray<EntryReferenceModel>(pendingState.Entries.ToImmutableArray()), pendingState.LocationInfo)
        : null,
    };
    DeferredTypesByState[pendingState.Name] = pendingState.Deferred;
    RefusalsByState[pendingState.Name] = pendingState;
    if (AddState(stateModel, pendingState.Order))
    {
      Transitions.AddRange(pendingState.Transitions);
    }

    if (hasNamedRegions)
    {
      foreach (PendingRegion pendingRegion in pendingState.Regions)
      {
        RegionInitials[(pendingState.Name, pendingRegion.Index)] = pendingRegion.InitialLocationInfo;
      }
    }
    else if (isComposite)
    {
      RegionInitials[(pendingState.Name, 0)] = pendingState.InitialLocationInfo;
    }
  }

  private bool AddState(StateModel stateModel, int order)
  {
    if (StateNamesByValue.TryGetValue(stateModel.Value, out string? existing))
    {
      string alias = existing == stateModel.Name ? string.Empty : $" (same value as '{existing}')";
      IllFormed
      (
        stateModel.LocationInfo,
        $"state '{stateModel.Name}'{alias} is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return false;
    }

    StateNamesByValue.Add(stateModel.Value, stateModel.Name);
    States.Add((order, stateModel));
    return true;
  }
}
