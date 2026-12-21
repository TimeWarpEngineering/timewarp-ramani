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
  private void DispatchHistory(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    bool? isDeep = argumentsSeparatedSyntaxList.Count is 1 or 2 ? ReadHistoryKind(argumentsSeparatedSyntaxList[0].Expression) : null;
    if (argumentsSeparatedSyntaxList.Count is not (1 or 2))
    {
      Unreadable(locationInfo, "'History' needs a HistoryKind and an optional default state");
    }

    string? @default = null;
    bool readable = isDeep is not null;
    if (argumentsSeparatedSyntaxList.Count == 2 && !IsNullLiteral(argumentsSeparatedSyntaxList[1].Expression))
    {
      @default = ReadStateExpression(argumentsSeparatedSyntaxList[1].Expression)?.Name;
      readable &= @default is not null;
    }

    if (pendingState.HistoryModel is not null || pendingState.HasUnreadableHistory)
    {
      IllFormed
      (
        locationInfo,
        $"the region of state '{pendingState.Name}' already has a history pseudostate (Ramani allows one per Region; " +
        "UML 2.5.1 14.5.8.6 allows at most one of each kind)"
      );
      return;
    }

    if (!readable)
    {
      pendingState.HasUnreadableHistory = true;
      return;
    }

    pendingState.HistoryModel = new HistoryModel(isDeep!.Value, @default, locationInfo);
  }

  private bool? ReadHistoryKind(ExpressionSyntax argumentExpressionSyntax)
  {
    if (SemanticModel.GetSymbolInfo(argumentExpressionSyntax, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true, ContainingType: { Name: "HistoryKind" } typeNamedTypeSymbol } fieldSymbol
      && typeNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == RamaniNamespace)
    {
      return fieldSymbol.Name == "Deep";
    }

    Unreadable(LocationInfo.From(argumentExpressionSyntax), $"the history kind '{argumentExpressionSyntax}' must be HistoryKind.Shallow or HistoryKind.Deep");
    return null;
  }

  private static bool IsNullLiteral(ExpressionSyntax expressionSyntax) =>
    expressionSyntax is LiteralExpressionSyntax literalExpressionSyntax && literalExpressionSyntax.IsKind(SyntaxKind.NullLiteralExpression)
    || expressionSyntax is DefaultExpressionSyntax
    || expressionSyntax is LiteralExpressionSyntax defaultLiteralExpressionSyntax && defaultLiteralExpressionSyntax.IsKind(SyntaxKind.DefaultLiteralExpression);

  private void DispatchPseudostate(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo, bool isChoice)
  {
    string? name = ReadName(callInvocationExpressionSyntax);
    string? identifier = name is null ? null : IdentifierOf(name);
    if (name is not null && identifier is null)
    {
      Unreadable(locationInfo, $"the pseudostate name \"{name}\" has no letter or digit to build a C# identifier from");
    }

    CurrentPendingPseudostate = new PendingPseudostate(identifier is null ? null : name, identifier ?? string.Empty, isChoice, locationInfo);
  }

  private void DispatchBranch(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo, bool isElse)
  {
    PendingPseudostate pendingPseudostate = CurrentPendingPseudostate ?? new PendingPseudostate(null, string.Empty, isChoice: true, locationInfo);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    int expected = isElse ? 1 : 2;
    if (argumentsSeparatedSyntaxList.Count != expected)
    {
      Unreadable(locationInfo, $"'{MethodName(callInvocationExpressionSyntax)}' on a {(pendingPseudostate.IsChoice ? "choice" : "junction")} needs {expected} argument(s)");
      pendingPseudostate.IsReadable = false;
      return;
    }

    ActivityModel? guardActivityModel = isElse ? null : ReadActivity(argumentsSeparatedSyntaxList[0].Expression, ActivityRole.Guard);
    (string Name, string Value)? target = ReadStateExpression(argumentsSeparatedSyntaxList[expected - 1].Expression);
    if (isElse && pendingPseudostate.Branches.Any(static branchModel => branchModel.IsElse))
    {
      IllFormed
      (
        locationInfo,
        $"{pendingPseudostate.KindName} '{pendingPseudostate.Name}' already has an else transition (UML 2.5.1 14.2.3.7: the else guard " +
        "may be defined for at most one outgoing Transition)"
      );
      return;
    }

    if (target is null || (!isElse && guardActivityModel is null))
    {
      pendingPseudostate.IsReadable = false;
      return;
    }

    pendingPseudostate.Branches.Add(new BranchModel(guardActivityModel, isElse, target.Value.Name, locationInfo));
  }

  private void DispatchPseudostateDone()
  {
    if (CurrentPendingPseudostate is not PendingPseudostate pendingPseudostate)
    {
      return;
    }

    CurrentPendingPseudostate = null;
    if (pendingPseudostate.Name is null)
    {
      return;
    }

    if (!pendingPseudostate.IsReadable)
    {
      UnreadablePseudostates.Add(pendingPseudostate.Name);
      return;
    }

    if (Pseudostates.Any(existingPseudostateModel => existingPseudostateModel.Name == pendingPseudostate.Name))
    {
      IllFormed
      (
        pendingPseudostate.LocationInfo,
        $"the vertex name '{pendingPseudostate.Name}' is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return;
    }

    if (Pseudostates.FirstOrDefault(existingPseudostateModel => existingPseudostateModel.Identifier == pendingPseudostate.Identifier) is PseudostateModel clashPseudostateModel)
    {
      Unreadable
      (
        pendingPseudostate.LocationInfo,
        $"the pseudostate names \"{clashPseudostateModel.Name}\" and \"{pendingPseudostate.Name}\" both become the C# identifier " +
        $"'{pendingPseudostate.Identifier}' in generated code; rename one"
      );
      return;
    }

    Pseudostates.Add
    (
      new PseudostateModel
      (
        pendingPseudostate.Name,
        pendingPseudostate.Identifier,
        pendingPseudostate.IsChoice,
        new EquatableArray<BranchModel>(pendingPseudostate.Branches.ToImmutableArray()),
        pendingPseudostate.LocationInfo
      )
    );
  }

  private void CheckPseudostates(HashSet<string> declaredStates, HashSet<string> entered)
  {
    foreach (PseudostateModel pseudostateModel in Pseudostates)
    {
      if (declaredStates.Contains(pseudostateModel.Name))
      {
        IllFormed
        (
          pseudostateModel.LocationInfo,
          $"the vertex name '{pseudostateModel.Name}' is declared twice " +
          "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
        );
      }

      if (pseudostateModel.BranchesEquatableArray.Length == 0 || !entered.Contains(pseudostateModel.Name))
      {
        string rule = pseudostateModel.IsChoice ? "choice_vertex" : "junction_vertex";
        IllFormed
        (
          pseudostateModel.LocationInfo,
          $"{pseudostateModel.KindName} '{pseudostateModel.Name}' needs at least one incoming and one outgoing transition " +
          $"(UML 2.5.1 14.5.6.7 {rule})"
        );
      }

      foreach (BranchModel branchModel in pseudostateModel.BranchesEquatableArray)
      {
        if (!declaredStates.Contains(branchModel.Target))
        {
          IllFormed
          (
            branchModel.LocationInfo,
            $"{pseudostateModel.KindName} '{pseudostateModel.Name}' targets '{branchModel.Target}', which is not a declared state " +
            "(UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
      }
    }
  }
}
