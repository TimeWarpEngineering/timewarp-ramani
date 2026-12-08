#region Purpose
// Reads history, choice and junction pseudostates and their branches, and checks them at the end
// of the chain.
#endregion

#region Design
// DispatchPseudostateDone:
// Already reported (SM012/SM013); transitions into it are not reported again.
//
// CheckPseudostates:
// 14.5.6.7 choice_vertex / junction_vertex: at least one incoming and one outgoing Transition.
// 7.8.10: a pseudostate name is distinct from every state name. 14.5.11.8: branch targets exist.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void DispatchHistory(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    bool? isDeep = arguments.Count is 1 or 2 ? ReadHistoryKind(arguments[0].Expression) : null;
    if (arguments.Count is not (1 or 2))
    {
      Unreadable(location, "'History' needs a HistoryKind and an optional default state");
    }

    string? @default = null;
    bool readable = isDeep is not null;
    if (arguments.Count == 2 && !IsNullLiteral(arguments[1].Expression))
    {
      @default = ReadStateExpression(arguments[1].Expression)?.Name;
      readable &= @default is not null;
    }

    if (state.History is not null || state.HasUnreadableHistory)
    {
      IllFormed
      (
        location,
        $"the region of state '{state.Name}' already has a history pseudostate (Ramani allows one per Region; " +
        "UML 2.5.1 14.5.8.6 allows at most one of each kind)"
      );
      return;
    }

    if (!readable)
    {
      state.HasUnreadableHistory = true;
      return;
    }

    state.History = new HistoryModel(isDeep!.Value, @default, location);
  }

  private bool? ReadHistoryKind(ExpressionSyntax argument)
  {
    if (SemanticModel.GetSymbolInfo(argument, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true, ContainingType: { Name: "HistoryKind" } type } field
      && type.ContainingNamespace?.ToDisplayString() == RamaniNamespace)
    {
      return field.Name == "Deep";
    }

    Unreadable(LocationInfo.From(argument), $"the history kind '{argument}' must be HistoryKind.Shallow or HistoryKind.Deep");
    return null;
  }

  private static bool IsNullLiteral(ExpressionSyntax expression) =>
    expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression)
    || expression is DefaultExpressionSyntax
    || expression is LiteralExpressionSyntax defaultLiteral && defaultLiteral.IsKind(SyntaxKind.DefaultLiteralExpression);

  private void DispatchPseudostate(InvocationExpressionSyntax call, LocationInfo location, bool isChoice)
  {
    string? name = ReadName(call);
    string? identifier = name is null ? null : IdentifierOf(name);
    if (name is not null && identifier is null)
    {
      Unreadable(location, $"the pseudostate name \"{name}\" has no letter or digit to build a C# identifier from");
    }

    CurrentPseudostate = new PendingPseudostate(identifier is null ? null : name, identifier ?? string.Empty, isChoice, location);
  }

  private void DispatchBranch(InvocationExpressionSyntax call, LocationInfo location, bool isElse)
  {
    PendingPseudostate pseudostate = CurrentPseudostate ?? new PendingPseudostate(null, string.Empty, isChoice: true, location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    int expected = isElse ? 1 : 2;
    if (arguments.Count != expected)
    {
      Unreadable(location, $"'{MethodName(call)}' on a {(pseudostate.IsChoice ? "choice" : "junction")} needs {expected} argument(s)");
      pseudostate.IsReadable = false;
      return;
    }

    ActivityModel? guard = isElse ? null : ReadActivity(arguments[0].Expression, ActivityRole.Guard);
    (string Name, string Value)? target = ReadStateExpression(arguments[expected - 1].Expression);
    if (isElse && pseudostate.Branches.Any(static branch => branch.IsElse))
    {
      IllFormed
      (
        location,
        $"{pseudostate.KindName} '{pseudostate.Name}' already has an else transition (UML 2.5.1 14.2.3.7: the else guard " +
        "may be defined for at most one outgoing Transition)"
      );
      return;
    }

    if (target is null || (!isElse && guard is null))
    {
      pseudostate.IsReadable = false;
      return;
    }

    pseudostate.Branches.Add(new BranchModel(guard, isElse, target.Value.Name, location));
  }

  private void DispatchPseudostateDone()
  {
    if (CurrentPseudostate is not PendingPseudostate pseudostate)
    {
      return;
    }

    CurrentPseudostate = null;
    if (pseudostate.Name is null)
    {
      return;
    }

    if (!pseudostate.IsReadable)
    {
      UnreadablePseudostates.Add(pseudostate.Name);
      return;
    }

    if (Pseudostates.Any(existing => existing.Name == pseudostate.Name))
    {
      IllFormed
      (
        pseudostate.Location,
        $"the vertex name '{pseudostate.Name}' is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return;
    }

    if (Pseudostates.FirstOrDefault(existing => existing.Identifier == pseudostate.Identifier) is PseudostateModel clash)
    {
      Unreadable
      (
        pseudostate.Location,
        $"the pseudostate names \"{clash.Name}\" and \"{pseudostate.Name}\" both become the C# identifier " +
        $"'{pseudostate.Identifier}' in generated code; rename one"
      );
      return;
    }

    Pseudostates.Add
    (
      new PseudostateModel
      (
        pseudostate.Name,
        pseudostate.Identifier,
        pseudostate.IsChoice,
        new EquatableArray<BranchModel>(pseudostate.Branches.ToImmutableArray()),
        pseudostate.Location
      )
    );
  }

  private void CheckPseudostates(HashSet<string> declaredStates, HashSet<string> entered)
  {
    foreach (PseudostateModel pseudostate in Pseudostates)
    {
      if (declaredStates.Contains(pseudostate.Name))
      {
        IllFormed
        (
          pseudostate.Location,
          $"the vertex name '{pseudostate.Name}' is declared twice " +
          "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
        );
      }

      if (pseudostate.Branches.Length == 0 || !entered.Contains(pseudostate.Name))
      {
        string rule = pseudostate.IsChoice ? "choice_vertex" : "junction_vertex";
        IllFormed
        (
          pseudostate.Location,
          $"{pseudostate.KindName} '{pseudostate.Name}' needs at least one incoming and one outgoing transition " +
          $"(UML 2.5.1 14.5.6.7 {rule})"
        );
      }

      foreach (BranchModel branch in pseudostate.Branches)
      {
        if (!declaredStates.Contains(branch.Target))
        {
          IllFormed
          (
            branch.Location,
            $"{pseudostate.KindName} '{pseudostate.Name}' targets '{branch.Target}', which is not a declared state " +
            "(UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
      }
    }
  }
}
