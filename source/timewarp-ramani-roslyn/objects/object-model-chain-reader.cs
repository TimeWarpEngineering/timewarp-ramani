#region Purpose
// Reads an ObjectModel.Of(classModel).Instance<T>(...)...Build() chain from syntax into object diagram parts.
#endregion
#region Design
// The run-time builder cannot replay this chain: Instance<T> takes the record the class-model generator emits
// for T, which belongs to the target assembly. So the chain is read from syntax, the way the class-model
// interpreter reads its chain, and drawn through RamaniObjectDiagram's part overloads:
// - Instance<T>(name) or Instance<T>(name, lambda): T's simple name is the class name (from the type argument
//   as written, so it reads even when the generated record is not in the compilation). The nested form runs until
//   Done(); the lambda form reads the lambda's Slot and Link calls on its parameter.
//   Each unsupported lambda statement gets RMR005 and the reader keeps the readable slots and links.
// - Slot(attribute, values...): each value is a constant (formatted by ObjectDiagramSlot.Format, as at run time),
//   an enum member (its name), `E.L` where the followed class model declares enumeration E with literal L (the
//   generated enum is not in a source-only compilation, so it does not bind), ObjectModel.Ref("x") (an
//   InstanceValue), or anything else drawn as written with RMR006. A lone null is an empty slot, as at run time.
// - Link(role, targets...): one link per target.
// An instance name or a link target that is not a constant is used as written (RMR006), so a link to
// `entry + "-debit"` still meets the instance declared with that same expression.
// The class model argument is followed by ClassModelArgument. With a model, each link is matched to the
// association end the source's class (or a general) owns under that role, the run-time ClassHierarchy.FindEnd
// rule, and drawn End1 to End2 with both roles; a role no end has, or a target no instance has, is RMR008 and is
// not drawn. Without a model (RMR007), a link is drawn from source to target labeled with its role.
// If the followed class model has errors, the reader reports its first error at its original location and skips drawing.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed class ObjectModelChainReader
{
  private readonly ChainContext ChainContext;
  private readonly List<RamaniReadDiagnostic> Diagnostics = [];
  private readonly List<OpenInstance> Instances = [];
  private ClassModelModel? FollowedClassModelModel;

  private ObjectModelChainReader(ChainContext chainContext)
  {
    ChainContext = chainContext;
  }

  public static ObjectModelReading Read(ChainContext chainContext, IReadOnlyList<RamaniModelElement> elements) =>
    new ObjectModelChainReader(chainContext).Read(elements);

  private ObjectModelReading Read(IReadOnlyList<RamaniModelElement> elements)
  {
    InvocationExpressionSyntax rootInvocationExpressionSyntax = ChainContext.RootInvocationExpressionSyntax;
    ExpressionSyntax? classModelExpressionSyntax = rootInvocationExpressionSyntax.ArgumentList.Arguments.Count > 0 ? rootInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression : null;
    ClassModelChainResult? classModelChainResult = classModelExpressionSyntax is null
      ? null
      : ClassModelArgument.Follow(classModelExpressionSyntax, ChainContext.SemanticModel, ChainContext.CancellationToken);
    ClassModelModel? classModelModel = classModelChainResult?.ClassModelModel;
    FollowedClassModelModel = classModelModel;
    if (ClassModelArgument.FirstError(classModelChainResult) is RamaniReadDiagnostic firstRamaniReadDiagnostic)
    {
      Diagnostics.Add(firstRamaniReadDiagnostic);
    }
    else if (classModelModel is null)
    {
      Diagnostics.Add
      (
        ReaderDiagnostics.Warning
        (
          ReaderDiagnostics.UnreadableClassModel,
          $"The class model '{classModelExpressionSyntax}' cannot be followed to a ClassModel chain, so links are drawn without their association ends.",
          classModelExpressionSyntax is null ? ChainContext.RamaniSourceSpan : RamaniSourceSpan.From(classModelExpressionSyntax)
        )
      );
    }

    string name = classModelChainResult?.Name ?? classModelExpressionSyntax?.ToString() ?? "?";
    bool isRead = true;
    try
    {
      OpenInstance? currentOpenInstance = null;
      foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in ChainContext.Calls.Skip(1).Take(ChainContext.Calls.Count - 2))
      {
        ChainContext.CancellationToken.ThrowIfCancellationRequested();
        currentOpenInstance = ReadModelCall(callInvocationExpressionSyntax, currentOpenInstance);
      }

      if (currentOpenInstance is not null)
      {
        throw ChainReplayer.Abort
        (
          ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"Instance '{currentOpenInstance.Name}' is not closed with Done() before Build.", ChainSyntax.CallSpan(ChainContext.Calls[^1]))
        );
      }
    }
    catch (ReplayAbortException replayAbortException)
    {
      Diagnostics.Add(replayAbortException.RamaniReadDiagnostic);
      isRead = false;
    }

    List<ObjectDiagramInstance> instances = [.. Instances.Select(static openInstance => new ObjectDiagramInstance(openInstance.Name, openInstance.ClassName, openInstance.Slots))];
    List<ObjectDiagramLink> links = isRead ? Links(classModelModel) : [];
    return new ObjectModelReading(name, ChainContext.RamaniSourceSpan, elements, Diagnostics, classModelModel?.Name, instances, links, isRead && !Diagnostics.Any(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error));
  }

  private OpenInstance? ReadModelCall(InvocationExpressionSyntax callInvocationExpressionSyntax, OpenInstance? currentOpenInstance)
  {
    string methodName = ChainSyntax.MethodName(callInvocationExpressionSyntax);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    switch (methodName)
    {
      case "Instance" when currentOpenInstance is null && argumentsSeparatedSyntaxList.Count is 1 or 2:
      {
        OpenInstance openInstance = new(Text(argumentsSeparatedSyntaxList[0].Expression), ClassName(callInvocationExpressionSyntax));
        Instances.Add(openInstance);
        if (argumentsSeparatedSyntaxList.Count == 1)
        {
          return openInstance;
        }

        ReadLambda(argumentsSeparatedSyntaxList[1].Expression, openInstance);
        return null;
      }
      case "Done" when currentOpenInstance is not null:
        return null;
      case "Slot" or "Link" when currentOpenInstance is not null:
        ReadInstanceCall(callInvocationExpressionSyntax, currentOpenInstance);
        return currentOpenInstance;
      default:
        throw ChainReplayer.Abort
        (
          ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"'{methodName}' here is not an object model call the static reader knows.", ChainSyntax.CallSpan(callInvocationExpressionSyntax))
        );
    }
  }

  private void ReadLambda(ExpressionSyntax expressionSyntax, OpenInstance openInstance)
  {
    if (ChainSyntax.Unwrap(expressionSyntax) is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      throw ChainReplayer.Abort
      (
        ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableArgument, $"Instance '{openInstance.Name}' needs a lambda to be read statically, not '{expressionSyntax}'.", RamaniSourceSpan.From(expressionSyntax))
      );
    }

    string? parameterName = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesizedLambdaExpressionSyntax => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.ValueText,
      _ => null,
    };
    if (parameterName is null)
    {
      throw ChainReplayer.Abort(UnreadableLambda(lambdaExpressionSyntax));
    }

    if (lambdaExpressionSyntax.ExpressionBody is ExpressionSyntax bodyExpressionSyntax)
    {
      ReadStatement(bodyExpressionSyntax, bodyExpressionSyntax);
    }
    else if (lambdaExpressionSyntax.Block is { Statements.Count: > 0 } blockSyntax)
    {
      foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
      {
        ReadStatement(statementSyntax, (statementSyntax as ExpressionStatementSyntax)?.Expression);
      }
    }
    else
    {
      throw ChainReplayer.Abort(UnreadableLambda(lambdaExpressionSyntax));
    }

    void ReadStatement(SyntaxNode ownerSyntaxNode, ExpressionSyntax? statementExpressionSyntax)
    {
      if (statementExpressionSyntax is null || ChainSyntax.Unwrap(statementExpressionSyntax) is not InvocationExpressionSyntax lastInvocationExpressionSyntax)
      {
        Diagnostics.Add(UnreadableLambda(ownerSyntaxNode));
        return;
      }

      List<InvocationExpressionSyntax> calls = ChainSyntax.Calls(lastInvocationExpressionSyntax);
      if (ChainSyntax.ReceiverOf(calls[0]) is not IdentifierNameSyntax { Identifier.ValueText: string receiverName } || receiverName != parameterName)
      {
        Diagnostics.Add(UnreadableLambda(ownerSyntaxNode));
        return;
      }

      foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in calls)
      {
        ReadInstanceCall(callInvocationExpressionSyntax, openInstance);
      }
    }
  }

  private void ReadInstanceCall(InvocationExpressionSyntax callInvocationExpressionSyntax, OpenInstance openInstance)
  {
    string methodName = ChainSyntax.MethodName(callInvocationExpressionSyntax);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    if (methodName == "Slot" && argumentsSeparatedSyntaxList.Count >= 1)
    {
      List<object?> values = [];
      foreach (ExpressionSyntax valueExpressionSyntax in Expand(argumentsSeparatedSyntaxList.Skip(1).Select(static argumentSyntax => argumentSyntax.Expression)))
      {
        values.Add(Value(valueExpressionSyntax));
      }

      openInstance.Slots.Add(new ObjectDiagramSlot(Text(argumentsSeparatedSyntaxList[0].Expression), ObjectDiagramSlot.Format(values.Count == 0 ? [null] : values)));
      return;
    }

    if (methodName == "Link" && argumentsSeparatedSyntaxList.Count >= 1)
    {
      string role = Text(argumentsSeparatedSyntaxList[0].Expression);
      foreach (ExpressionSyntax targetExpressionSyntax in Expand(argumentsSeparatedSyntaxList.Skip(1).Select(static argumentSyntax => argumentSyntax.Expression)))
      {
        openInstance.Links.Add((role, Text(targetExpressionSyntax), RamaniSourceSpan.From(targetExpressionSyntax)));
      }

      return;
    }

    throw ChainReplayer.Abort
    (
      ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"'{methodName}' on instance '{openInstance.Name}' is not a call the static reader knows.", ChainSyntax.CallSpan(callInvocationExpressionSyntax))
    );
  }

  private List<ObjectDiagramLink> Links(ClassModelModel? classModelModel)
  {
    Dictionary<string, OpenInstance> byName = new(StringComparer.Ordinal);
    foreach (OpenInstance openInstance in Instances)
    {
      byName.TryAdd(openInstance.Name, openInstance);
    }

    List<ObjectDiagramLink> links = [];
    foreach (OpenInstance sourceOpenInstance in Instances)
    {
      foreach ((string role, string target, RamaniSourceSpan ramaniSourceSpan) in sourceOpenInstance.Links)
      {
        if (!byName.ContainsKey(target))
        {
          Diagnostics.Add(ReaderDiagnostics.Warning(ReaderDiagnostics.UnresolvedLink, $"Link '{role}' from '{sourceOpenInstance.Name}' names '{target}', which is not an instance of this object model.", ramaniSourceSpan));
          continue;
        }

        if (classModelModel is null)
        {
          links.Add(new ObjectDiagramLink(sourceOpenInstance.Name, target, role));
          continue;
        }

        if (FindEnd(classModelModel, sourceOpenInstance.ClassName, role) is not (ClassModelAssociation classModelAssociation, bool sourceIsEnd1))
        {
          Diagnostics.Add(ReaderDiagnostics.Warning(ReaderDiagnostics.UnresolvedLink, $"Link '{role}' from '{sourceOpenInstance.Name}' names no association end of class '{sourceOpenInstance.ClassName}' in model '{classModelModel.Name}'.", ramaniSourceSpan));
          continue;
        }

        links.Add
        (
          ObjectDiagramLink.For
          (
            sourceIsEnd1 ? sourceOpenInstance.Name : target,
            sourceIsEnd1 ? target : sourceOpenInstance.Name,
            classModelAssociation.Role1,
            classModelAssociation.Role2,
            classModelAssociation.ClassModelAssociationKind switch
            {
              ClassModelAssociationKind.Composite => TimeWarp.Ramani.Classes.Uml.AggregationKind.Composite,
              ClassModelAssociationKind.Shared => TimeWarp.Ramani.Classes.Uml.AggregationKind.Shared,
              _ => TimeWarp.Ramani.Classes.Uml.AggregationKind.None,
            }
          )
        );
      }
    }

    return links;
  }

  private static (ClassModelAssociation Association, bool SourceIsEnd1)? FindEnd(ClassModelModel classModelModel, string className, string role)
  {
    HashSet<string> seen = new(StringComparer.Ordinal);
    for (string? owner = className; owner is not null && seen.Add(owner); owner = classModelModel.GeneralizationsEquatableArray.FirstOrDefault(classModelGeneralization => classModelGeneralization.Specific == owner)?.General)
    {
      foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
      {
        if (classModelAssociation.Role1 == role && classModelAssociation.Type1 == owner)
        {
          return (classModelAssociation, true);
        }

        if (classModelAssociation.Role2 == role && classModelAssociation.Type2 == owner)
        {
          return (classModelAssociation, false);
        }
      }
    }

    return null;
  }

  private object? Value(ExpressionSyntax expressionSyntax)
  {
    ExpressionSyntax unwrappedExpressionSyntax = ChainSyntax.Unwrap(expressionSyntax);
    if (unwrappedExpressionSyntax is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 1 } refInvocationExpressionSyntax
      && ChainSyntax.MethodName(refInvocationExpressionSyntax) == "Ref"
      && ChainContext.SemanticModel.GetSymbolInfo(refInvocationExpressionSyntax, ChainContext.CancellationToken).Symbol is IMethodSymbol { ContainingType.Name: "ObjectModel" })
    {
      return new TimeWarp.Ramani.Classes.Uml.InstanceValue(Text(refInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression));
    }

    StaticArgument staticArgument = StaticArgument.Evaluate(expressionSyntax, ChainContext.SemanticModel, ChainContext.CancellationToken);
    if (staticArgument.StaticArgumentKind == StaticArgumentKind.Value)
    {
      return staticArgument.EnumMemberName is string enumMemberName ? new WrittenValue(enumMemberName) : staticArgument.Value;
    }

    if (ModelLiteral(unwrappedExpressionSyntax) is string literal)
    {
      return new WrittenValue(literal);
    }

    Diagnostics.Add
    (
      ReaderDiagnostics.Warning(ReaderDiagnostics.DrawnAsWritten, $"'{expressionSyntax}' is not a compile-time value, so it is drawn as written.", RamaniSourceSpan.From(expressionSyntax))
    );
    return new WrittenValue(expressionSyntax.ToString());
  }

  private string? ModelLiteral(ExpressionSyntax expressionSyntax)
  {
    if (FollowedClassModelModel is null
      || expressionSyntax is not MemberAccessExpressionSyntax { Expression: SimpleNameSyntax enumSimpleNameSyntax, Name: SimpleNameSyntax literalSimpleNameSyntax })
    {
      return null;
    }

    string enumName = enumSimpleNameSyntax.Identifier.ValueText;
    string literal = literalSimpleNameSyntax.Identifier.ValueText;
    return FollowedClassModelModel.EnumerationsEquatableArray.Any(classModelEnum => classModelEnum.Name == enumName && classModelEnum.LiteralsEquatableArray.Contains(literal))
      ? literal
      : null;
  }

  private string Text(ExpressionSyntax expressionSyntax)
  {
    StaticArgument staticArgument = StaticArgument.Evaluate(expressionSyntax, ChainContext.SemanticModel, ChainContext.CancellationToken);
    if (staticArgument is { StaticArgumentKind: StaticArgumentKind.Value, Value: string text })
    {
      return text;
    }

    Diagnostics.Add
    (
      ReaderDiagnostics.Warning(ReaderDiagnostics.DrawnAsWritten, $"'{expressionSyntax}' is not a constant string, so it is used as written.", RamaniSourceSpan.From(expressionSyntax))
    );
    return expressionSyntax.ToString();
  }

  private static IEnumerable<ExpressionSyntax> Expand(IEnumerable<ExpressionSyntax> expressionSyntaxes)
  {
    foreach (ExpressionSyntax expressionSyntax in expressionSyntaxes)
    {
      switch (ChainSyntax.Unwrap(expressionSyntax))
      {
        case ImplicitArrayCreationExpressionSyntax implicitArrayCreationExpressionSyntax:
          foreach (ExpressionSyntax itemExpressionSyntax in implicitArrayCreationExpressionSyntax.Initializer.Expressions)
          {
            yield return itemExpressionSyntax;
          }

          break;
        case CollectionExpressionSyntax collectionExpressionSyntax when collectionExpressionSyntax.Elements.All(static collectionElementSyntax => collectionElementSyntax is ExpressionElementSyntax):
          foreach (ExpressionElementSyntax expressionElementSyntax in collectionExpressionSyntax.Elements.Cast<ExpressionElementSyntax>())
          {
            yield return expressionElementSyntax.Expression;
          }

          break;
        default:
          yield return expressionSyntax;
          break;
      }
    }
  }

  private static string ClassName(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    SimpleNameSyntax? nameSimpleNameSyntax = (callInvocationExpressionSyntax.Expression as MemberAccessExpressionSyntax)?.Name;
    if (nameSimpleNameSyntax is GenericNameSyntax { TypeArgumentList.Arguments.Count: 1 } genericNameSyntax)
    {
      string written = genericNameSyntax.TypeArgumentList.Arguments[0].ToString();
      int dot = written.LastIndexOf('.');
      return dot < 0 ? written : written[(dot + 1)..];
    }

    return "?";
  }

  private static RamaniReadDiagnostic UnreadableLambda(SyntaxNode syntaxNode) =>
    ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableLambda, "The instance lambda cannot be read statically: it is not a chain of Slot and Link calls on its parameter.", RamaniSourceSpan.From(syntaxNode));

  private sealed class OpenInstance(string name, string className)
  {
    public string Name { get; } = name;

    public string ClassName { get; } = className;

    public List<ObjectDiagramSlot> Slots { get; } = [];

    public List<(string Role, string Target, RamaniSourceSpan RamaniSourceSpan)> Links { get; } = [];
  }

  private sealed class WrittenValue(string text)
  {
    public override string ToString() => text;
  }
}
