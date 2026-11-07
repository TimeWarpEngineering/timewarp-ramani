#region Purpose
// Finds `Machine.Named<TState, TContext>(...)...Build()` chains, checks where each one sits, and
// hands readable chains to MachineInterpreter. Returns one MachineExtraction per chain.
#endregion
#region Design
// Pattern copied from Nuru's BuildLocator (decision (c), 060-001): a cheap syntax predicate on any
// zero-argument `.Build()` member call, then a semantic transform that confirms the call binds to
// TimeWarp.Ramani.StateMachineBuilder<TState, TContext>.Build. The transform walks the receiver
// chain inward (each `x.M(...)` step) to the `Machine.Named<,>(name)` call. Unrelated `.Build()`
// calls (StringBuilder-like APIs, other builders) fail the symbol check and produce nothing.
// A `.Build()` that does not bind at all, because an earlier call in the chain does not exist (a
// guard on the initial transition, SM005; a misspelled call, SM012), is still read when the walk
// reaches a Ramani `Machine.Named`, so the interpreter can name the root cause (060-004). TState and
// TContext then come from Named's type arguments.
//
// A Build() whose receiver is not a Machine.Named chain in the same expression (for example
// `builder.Build()` on a variable) is a run-time-only definition: tests and dynamic definitions use
// the builders that way. The generator ignores it without a diagnostic. Only a single fluent
// expression from Named to Build defines a generated machine.
//
// Placement (decision (b), 060-001): the chain maps to the type that lexically contains it. Phase 1
// emits instance state (the active configuration, the event pool, the bound context), so the
// machine type must be a non-static partial class (or record class); every containing type must
// be partial. Otherwise SM022 (Warning: Build() still works at run time, only generation is
// skipped). The machine name must be a compile-time constant (SM012), since it becomes the
// emitted MachineName constant.
//
// Grouping syntax does not change the receiver: `(Machine.Named(...)...Done()).Build()` and a
// null-forgiving `!` on a step are the same chain. ReceiverOf unwraps parentheses and `!` before the
// walk tests for Named or a builder call; the interpreter walks the chain the same way, so both see
// the same calls (review 060-002 M2).
//
// The author file's non-global using directives (compilation unit and enclosing namespaces) go into
// the model, so lambda bodies copied by the emitter bind the same way as in the author's file.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class MachineChainLocator
{
  private const string RamaniNamespace = "TimeWarp.Ramani";
  private const string BuildMethodName = "Build";
  private const string NamedMethodName = "Named";

  public static bool IsPotentialMatch(SyntaxNode node, CancellationToken cancellationToken)
  {
    _ = cancellationToken;
    return node is InvocationExpressionSyntax
    {
      Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: BuildMethodName },
      ArgumentList.Arguments.Count: 0
    };
  }

  public static MachineExtraction? Extract(GeneratorSyntaxContext context, CancellationToken cancellationToken)
  {
    InvocationExpressionSyntax build = (InvocationExpressionSyntax)context.Node;
    SemanticModel semanticModel = context.SemanticModel;

    SymbolInfo buildInfo = semanticModel.GetSymbolInfo(build, cancellationToken);
    if (buildInfo.Symbol is IMethodSymbol buildMethod
      && (buildMethod.Name != BuildMethodName || !IsRamaniType(buildMethod.ContainingType, "StateMachineBuilder", arity: 2)))
    {
      return null;
    }

    if (buildInfo.Symbol is null && !buildInfo.CandidateSymbols.IsEmpty)
    {
      return null;
    }

    if (FindNamedCall(build, semanticModel, cancellationToken) is not (InvocationExpressionSyntax named, IMethodSymbol namedMethod))
    {
      return null;
    }

    string filePath = build.SyntaxTree.FilePath;
    int position = build.SpanStart;
    LocationInfo chainLocation = LocationInfo.From(named);

    TypeDeclarationSyntax? machineType = build.FirstAncestorOrSelf<TypeDeclarationSyntax>();
    if (machineType is null || semanticModel.GetDeclaredSymbol(machineType, cancellationToken) is not INamedTypeSymbol machineSymbol)
    {
      return NotGenerated(filePath, position, chainLocation, "the chain is not inside a type; put it in a non-static partial class");
    }

    string typeKey = machineSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (PlacementProblem(machineType) is string problem)
    {
      return NotGenerated(filePath, position, chainLocation, problem, typeKey);
    }

    ImmutableArray<string>.Builder headers = ImmutableArray.CreateBuilder<string>();
    List<string> typeNames = [];
    for (SyntaxNode? node = machineType; node is not null; node = node.Parent)
    {
      if (node is TypeDeclarationSyntax declaration)
      {
        headers.Insert(0, Header(declaration));
        int arity = declaration.TypeParameterList?.Parameters.Count ?? 0;
        typeNames.Insert(0, arity == 0 ? declaration.Identifier.ValueText : $"{declaration.Identifier.ValueText}-{arity}");
      }
    }

    List<DiagnosticInfo> diagnostics = [];
    ExpressionSyntax? nameArgument = named.ArgumentList.Arguments.Count == 1 ? named.ArgumentList.Arguments[0].Expression : null;
    Optional<object?> nameValue = nameArgument is null ? default : semanticModel.GetConstantValue(nameArgument, cancellationToken);
    string machineName = nameValue.HasValue && nameValue.Value is string constant ? constant : string.Empty;
    if (machineName.Length == 0)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.UnreadableChain,
          LocationInfo.From((SyntaxNode?)nameArgument ?? named),
          "the machine name must be a non-empty compile-time constant string"
        )
      );
    }

    // A Build that does not bind sits on a chain broken by an earlier call (SM005 or SM012); the
    // type arguments then come from Named, which still binds.
    ImmutableArray<ITypeSymbol> typeArguments = buildInfo.Symbol is IMethodSymbol bound ? bound.ContainingType.TypeArguments : namedMethod.TypeArguments;
    if (typeArguments[0] is not INamedTypeSymbol { TypeKind: TypeKind.Enum } stateType)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create(RamaniDiagnostics.UnreadableChain, chainLocation, "TState must be a concrete enum type")
      );
      return new MachineExtraction(typeKey, filePath, position, null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    InterpretedMachine interpreted = MachineInterpreter.Interpret
    (
      semanticModel,
      named,
      build,
      machineName.Length == 0 ? "?" : machineName,
      stateType,
      cancellationToken
    );
    diagnostics.AddRange(interpreted.Diagnostics);

    (ImmutableArray<string> compilationUnitUsings, ImmutableArray<string> namespaceUsings) = Usings(build);
    string? ns = machineSymbol.ContainingNamespace.IsGlobalNamespace ? null : machineSymbol.ContainingNamespace.ToDisplayString();
    MachineModel model = new
    (
      ns,
      new EquatableArray<string>(headers.ToImmutable()),
      string.Join(".", typeNames),
      machineName,
      stateType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      typeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      new EquatableArray<string>(compilationUnitUsings),
      new EquatableArray<string>(namespaceUsings),
      interpreted.InitialState,
      interpreted.States,
      interpreted.Transitions,
      interpreted.Pseudostates,
      interpreted.Triggers,
      chainLocation
    )
    {
      ConnectionPoints = interpreted.ConnectionPoints,
      MachineRefuseOthers = interpreted.MachineRefuseOthers,
    };

    // Task 012, SM031: with a machine-wide RefuseOthers no signal is ignored, so an OnUnhandled the author
    // implemented can never run. The generator's own defining declaration is not in this compilation, so
    // every OnUnhandled member found here is the author's.
    if (interpreted.MachineRefuseOthersLocation is not null)
    {
      foreach (IMethodSymbol hook in machineSymbol.GetMembers("OnUnhandled").OfType<IMethodSymbol>())
      {
        Location? hookLocation = hook.Locations.FirstOrDefault(static location => location.IsInSource);
        if (hookLocation is not null)
        {
          diagnostics.Add(DiagnosticInfo.Create(RefusalDiagnostics.DeadOnUnhandled, LocationInfo.From(hookLocation), machineName, machineSymbol.Name));
        }
      }
    }

    return new MachineExtraction(typeKey, filePath, position, model, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
  }

  private static MachineExtraction NotGenerated(string filePath, int position, LocationInfo location, string reason, string? typeKey = null) =>
    new
    (
      typeKey,
      filePath,
      position,
      null,
      new EquatableArray<DiagnosticInfo>(ImmutableArray.Create(DiagnosticInfo.Create(RamaniDiagnostics.NotGenerated, location, reason)))
    );

  private static string? PlacementProblem(TypeDeclarationSyntax machineType)
  {
    string name = machineType.Identifier.ValueText;
    bool isClass = machineType is ClassDeclarationSyntax
      || machineType is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);
    if (!isClass)
    {
      return $"'{name}' is not a class; the generated machine holds its state configuration, so its type must be a class";
    }

    if (machineType.Modifiers.Any(SyntaxKind.StaticKeyword))
    {
      return $"'{name}' is static; the generated machine has instance state, so make the class non-static";
    }

    for (SyntaxNode? node = machineType; node is not null; node = node.Parent)
    {
      if (node is TypeDeclarationSyntax declaration && !declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
      {
        return $"'{declaration.Identifier.ValueText}' is not partial; add the partial modifier";
      }
    }

    return null;
  }

  private static (ImmutableArray<string> CompilationUnit, ImmutableArray<string> Namespace) Usings(SyntaxNode node)
  {
    ImmutableArray<string> compilationUnit = node.SyntaxTree.GetRoot() is CompilationUnitSyntax root
      ? root.Usings.Where(static u => !u.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)).Select(static u => u.ToString()).ToImmutableArray()
      : ImmutableArray<string>.Empty;
    ImmutableArray<string> namespaces = node.Ancestors()
      .OfType<BaseNamespaceDeclarationSyntax>()
      .Reverse()
      .SelectMany(static declaration => declaration.Usings)
      .Select(static u => u.ToString())
      .ToImmutableArray();
    return (compilationUnit, namespaces);
  }

  private static (InvocationExpressionSyntax Call, IMethodSymbol Method)? FindNamedCall
  (
    InvocationExpressionSyntax build,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ExpressionSyntax? receiver = ReceiverOf(build);
    while (receiver is InvocationExpressionSyntax invocation)
    {
      SimpleNameSyntax? methodName = invocation.Expression switch
      {
        MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
        SimpleNameSyntax simpleName => simpleName,
        _ => null
      };

      if (methodName?.Identifier.ValueText == NamedMethodName
        && semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
        && IsRamaniType(method.ContainingType, "Machine", arity: 0))
      {
        return (invocation, method);
      }

      receiver = ReceiverOf(invocation);
    }

    return null;
  }

  /// <summary>
  /// The receiver of a member call (`x` in `x.M(...)`), with parentheses and null-forgiving `!`
  /// removed; null when the call is not a member access.
  /// </summary>
  internal static ExpressionSyntax? ReceiverOf(InvocationExpressionSyntax call)
  {
    ExpressionSyntax? receiver = (call.Expression as MemberAccessExpressionSyntax)?.Expression;
    while (true)
    {
      switch (receiver)
      {
        case ParenthesizedExpressionSyntax parenthesized:
          receiver = parenthesized.Expression;
          break;
        case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
          receiver = postfix.Operand;
          break;
        default:
          return receiver;
      }
    }
  }

  private static bool IsRamaniType(INamedTypeSymbol? type, string name, int arity) =>
    type is not null
    && type.Name == name
    && type.Arity == arity
    && type.ContainingNamespace.ToDisplayString() == RamaniNamespace;

  private static string Header(TypeDeclarationSyntax declaration)
  {
    string keyword = declaration switch
    {
      RecordDeclarationSyntax record when record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "record struct",
      RecordDeclarationSyntax => "record",
      _ => declaration.Keyword.ValueText
    };

    string staticModifier = declaration.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : string.Empty;
    return $"{staticModifier}partial {keyword} {declaration.Identifier.ValueText}{declaration.TypeParameterList}";
  }
}
