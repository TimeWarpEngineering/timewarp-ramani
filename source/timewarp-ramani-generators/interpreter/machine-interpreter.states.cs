#region Purpose
// Reads the state declarations of the chain: Initial, State (with its configure lambda), Final,
// Entry and Exit, Done, and the completed state's model.
#endregion
#region Design
// Composite states: `.State(id, s =>...)` (on the machine or a state builder) carries a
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
  private void DispatchInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (ReadState(call) is not (string name, _))
    {
      return;
    }

    if (InitialState is not null)
    {
      IllFormed
      (
        location,
        $"the region already has an initial pseudostate targeting '{InitialState}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    InitialState = name;
    InitialLocation = location;
  }

  private void DispatchState(InvocationExpressionSyntax call, LocationInfo location)
  {
    (string Name, string Value)? state = ReadState(call);
    CurrentState = state is (string name, string value) ? new PendingState(name, value, location) : PendingState.Unreadable(location);
    CurrentState.Order = NextOrder++;
  }

  private void DispatchLambdaState
  (
    InvocationExpressionSyntax call,
    LocationInfo location,
    PendingState? parent,
    ITypeSymbol? submachine = null,
    int regionIndex = 0,
    PendingRegion? region = null
  )
  {
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, $"'{MethodName(call)}' needs a state and a configure lambda");
      IsStopped = true;
      return;
    }

    (string Name, string Value)? id = ReadStateExpression(arguments[0].Expression);
    PendingState state = id is (string name, string value) ? new PendingState(name, value, location) : PendingState.Unreadable(location);
    state.Order = NextOrder++;
    state.IsConfiguredByLambda = true;
    state.Parent = parent?.Name;
    state.RegionIndex = regionIndex;
    state.IsUnderUnreadable = parent is { Name: null } || parent is { IsUnderUnreadable: true } || region is { Name: null };
    if (submachine is not null)
    {
      if (submachine is ITypeParameterSymbol or IErrorTypeSymbol || submachine.TypeKind != TypeKind.Class)
      {
        Unreadable(location, $"the submachine type '{submachine.ToDisplayString()}' of Submachine<TMachine>() must be a generated machine class");
        state.IsUnderUnreadable = true;
      }

      state.SubmachineType = submachine.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    if (region is not null)
    {
      region.SubstateCount++;
    }
    else if (parent is not null)
    {
      parent.SubstateCount++;
    }

    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingState? savedState = CurrentState;
    PendingTransition? savedTransition = CurrentTransition;
    PendingPseudostate? savedPseudostate = CurrentPseudostate;
    PendingRegion? savedRegion = CurrentRegion;
    string? savedPrevious = PreviousCall;
    CurrentState = state;
    CurrentTransition = null;
    CurrentPseudostate = null;
    CurrentRegion = null;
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

    ReportOpenTransition();
    CurrentState = savedState;
    CurrentTransition = savedTransition;
    CurrentPseudostate = savedPseudostate;
    CurrentRegion = savedRegion;
    PreviousCall = savedPrevious;
    CompleteState(state);
  }

  private List<InvocationExpressionSyntax>? ConfigureChain(ExpressionSyntax argument)
  {
    string? parameter = argument switch
    {
      SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesized => parenthesized.ParameterList.Parameters[0].Identifier.ValueText,
      _ => null,
    };
    LambdaExpressionSyntax? lambda = argument as LambdaExpressionSyntax;
    List<ExpressionSyntax> chains = [];
    if (lambda?.ExpressionBody is ExpressionSyntax body)
    {
      chains.Add(body);
    }
    else if (lambda?.Block is BlockSyntax block && block.Statements.All(static statement => statement is ExpressionStatementSyntax))
    {
      chains.AddRange(block.Statements.Cast<ExpressionStatementSyntax>().Select(static statement => statement.Expression));
    }

    if (parameter is null || lambda is null || chains.Count == 0 && lambda.Block is not { Statements.Count: 0 })
    {
      Unreadable
      (
        LocationInfo.From(argument),
        "the configure argument must be a lambda with one parameter whose body is a chain of builder calls on that parameter, " +
        "for example s => s.Initial(...).State(...)"
      );
      return null;
    }

    List<InvocationExpressionSyntax> calls = [];
    foreach (ExpressionSyntax chain in chains)
    {
      List<InvocationExpressionSyntax> part = [];
      ExpressionSyntax? receiver = Unwrap(chain);
      while (receiver is InvocationExpressionSyntax invocation)
      {
        part.Add(invocation);
        receiver = MachineChainLocator.ReceiverOf(invocation);
      }

      if (receiver is not IdentifierNameSyntax root || root.Identifier.ValueText != parameter)
      {
        Unreadable
        (
          LocationInfo.From(chain),
          $"'{chain}' is not a chain of builder calls on the lambda parameter '{parameter}'; the generator reads only " +
          $"{parameter}.Initial(...).State(...)... in a configure lambda"
        );
        return null;
      }

      part.Reverse();
      calls.AddRange(part);
    }

    return calls;

    static ExpressionSyntax? Unwrap(ExpressionSyntax? expression)
    {
      while (true)
      {
        switch (expression)
        {
          case ParenthesizedExpressionSyntax parenthesized:
            expression = parenthesized.Expression;
            break;
          case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
            expression = postfix.Operand;
            break;
          default:
            return expression;
        }
      }
    }
  }

  private void DispatchFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (ReadState(call) is (string name, string value))
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location), NextOrder++);
    }
  }

  private void DispatchEntryOrExit(InvocationExpressionSyntax call, LocationInfo location, bool isEntry)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ActivityModel? behavior = ReadBehavior(call);
    string kind = isEntry ? "entry" : "exit";
    if ((isEntry ? state.HasEntry : state.HasExit) && state.Name is not null)
    {
      IllFormed(location, $"state '{state.Name}' already has an {kind} behavior (UML 2.5.1 Figure 14.1 {kind} 0..1)");
    }

    if (isEntry)
    {
      state.HasEntry = true;
      state.Entry = behavior;
    }
    else
    {
      state.HasExit = true;
      state.Exit = behavior;
    }
  }

  private void DispatchStateDone()
  {
    if (CurrentState is not PendingState state)
    {
      return;
    }

    CurrentState = null;
    CompleteState(state);
  }

  private void CompleteState(PendingState state)
  {
    if (state.Name is null || state.Value is null || state.IsUnderUnreadable)
    {
      return;
    }

    bool hasNamedRegions = state.Regions.Count > 0;
    if (hasNamedRegions && (state.SubstateCount > 0 || state.Initial is not null))
    {
      IllFormed
      (
        state.Location,
        $"state '{state.Name}' declares named regions and also substates or an initial pseudostate of its own; declare every " +
        "substate inside a .Region(name, r => ...) (Build throws)"
      );
    }

    if (hasNamedRegions && state.History is HistoryModel regionHistory)
    {
      IllFormed
      (
        regionHistory.Location,
        $"state '{state.Name}' declares named regions and a history pseudostate; a history Pseudostate belongs to one Region " +
        "(UML 2.5.1 14.5.8.6), and a named region has none yet (Build throws)"
      );
    }

    bool isComposite = state.SubstateCount > 0 || hasNamedRegions;
    if (!isComposite && state.History is HistoryModel history)
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create(RamaniDiagnostics.HistoryOutsideComposite, history.Location, MachineName, $"state '{state.Name}', which has no substates")
      );
    }

    if (!isComposite && state.Initial is not null)
    {
      IllFormed
      (
        state.InitialLocation!,
        $"state '{state.Name}' declares an initial pseudostate targeting '{state.Initial}' but has no substates " +
        "(UML 2.5.1 14.2.3.4.5 default entry)"
      );
    }

    StateModel model = new(state.Name, state.Value, IsFinal: false, state.Entry, state.Exit, state.Location)
    {
      Parent = state.Parent,
      IsComposite = isComposite,
      InitialSubstate = hasNamedRegions ? (state.Regions.Count == 1 ? state.Regions[0].Initial : null) : isComposite ? state.Initial : null,
      History = isComposite && !hasNamedRegions ? state.History : null,
      RegionIndex = state.RegionIndex,
      Regions = new EquatableArray<RegionModel>(state.Regions.Select(static region => new RegionModel(region.Name ?? string.Empty, region.Initial, region.Location)).ToImmutableArray()),
      Deferred = new EquatableArray<string>(state.Deferred.Select(static deferred => deferred.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).ToImmutableArray()),
      Invariants = new EquatableArray<InvariantModel>(state.Invariants.ToImmutableArray()),
      Refusals = RefusalModelsOf(state),
      RefuseOthers = state.RefuseOthers,
      DoActivity = state.DoActivity,
      Submachine = state.SubmachineType is string submachineType
        ? new SubmachineModel(submachineType, new EquatableArray<EntryReferenceModel>(state.Entries.ToImmutableArray()), state.Location)
        : null,
    };
    DeferredTypesByState[state.Name] = state.Deferred;
    RefusalsByState[state.Name] = state;
    if (AddState(model, state.Order))
    {
      Transitions.AddRange(state.Transitions);
    }

    if (hasNamedRegions)
    {
      foreach (PendingRegion region in state.Regions)
      {
        RegionInitials[(state.Name, region.Index)] = region.InitialLocation;
      }
    }
    else if (isComposite)
    {
      RegionInitials[(state.Name, 0)] = state.InitialLocation;
    }
  }

  private bool AddState(StateModel state, int order)
  {
    if (StateNamesByValue.TryGetValue(state.Value, out string? existing))
    {
      string alias = existing == state.Name ? string.Empty : $" (same value as '{existing}')";
      IllFormed
      (
        state.Location,
        $"state '{state.Name}'{alias} is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return false;
    }

    StateNamesByValue.Add(state.Value, state.Name);
    States.Add((order, state));
    return true;
  }
}
