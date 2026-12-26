#region Purpose
// Finds `Machine.Named<TState, TContext>(...)...Build()` chains, checks where each one sits, and
// hands readable chains to MachineInterpreter. Returns one MachineExtraction per chain.
#endregion
#region Design
// Pattern copied from Nuru's BuildLocator (decision (c)): a cheap syntax predicate on any
// zero-argument `.Build()` member call, then a semantic transform that confirms the call binds to
// TimeWarp.Ramani.StateMachineBuilder<TState, TContext>.Build. The transform walks the receiver
// chain inward (each `x.M(...)` step) to the `Machine.Named<,>(name)` call. Unrelated `.Build()`
// calls (StringBuilder-like APIs, other builders) fail the symbol check and produce nothing.
// A `.Build()` that does not bind at all, because an earlier call in the chain does not exist (a
// guard on the initial transition, SM005; a misspelled call, SM012), is still read when the walk
// reaches a Ramani `Machine.Named`, so the interpreter can name the root cause. TState and
// TContext then come from Named's type arguments.
//
// A Build() whose receiver is not a Machine.Named chain in the same expression (for example
// `builder.Build()` on a variable) is a run-time-only definition: tests and dynamic definitions use
// the builders that way. The generator ignores it without a diagnostic. Only a single fluent
// expression from Named to Build defines a generated machine.
//
// Placement (decision (b)): the chain maps to the type that lexically contains it. Phase 1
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
//
// Extract:
// A Build that does not bind sits on a chain broken by an earlier call (SM005 or SM012); the
// type arguments then come from Named, which still binds.
// SM031: with a machine-wide RefuseOthers no signal is ignored, so an OnUnhandled the author
// implemented can never run. The generator's own defining declaration is not in this compilation, so
// every OnUnhandled member found here is the author's.
//
// requirePlacement:
// The generator passes true: a chain that cannot generate (no containing type, or a type that is not a non-static
// partial class) is SM022 and has no model. TimeWarp.Ramani.Roslyn passes false, because a chain it only draws
// needs no generated partial: the model is read from whatever type holds the chain, or from none.
//
// ReceiverOf:
// The receiver of a member call (`x` in `x.M(...)`), with parentheses and null-forgiving `!`
// removed; null when the call is not a member access.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class MachineChainLocator
{
  private const string RamaniNamespace = "TimeWarp.Ramani";
  private const string BuildMethodName = "Build";
  private const string NamedMethodName = "Named";

  public static bool IsPotentialMatch(SyntaxNode syntaxNode, CancellationToken cancellationToken)
  {
    _ = cancellationToken;
    return syntaxNode is InvocationExpressionSyntax
    {
      Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: BuildMethodName },
      ArgumentList.Arguments.Count: 0
    };
  }

  public static MachineExtraction? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken) =>
    Extract((InvocationExpressionSyntax)generatorSyntaxContext.Node, generatorSyntaxContext.SemanticModel, requirePlacement: true, cancellationToken);

  public static MachineExtraction? Extract
  (
    InvocationExpressionSyntax buildInvocationExpressionSyntax,
    SemanticModel semanticModel,
    bool requirePlacement,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo buildSymbolInfo = semanticModel.GetSymbolInfo(buildInvocationExpressionSyntax, cancellationToken);
    if (buildSymbolInfo.Symbol is IMethodSymbol buildMethodSymbol
      && (buildMethodSymbol.Name != BuildMethodName || !IsRamaniType(buildMethodSymbol.ContainingType, "StateMachineBuilder", arity: 2)))
    {
      return null;
    }

    if (buildSymbolInfo.Symbol is null && !buildSymbolInfo.CandidateSymbols.IsEmpty)
    {
      return null;
    }

    if (FindNamedCall(buildInvocationExpressionSyntax, semanticModel, cancellationToken) is not (InvocationExpressionSyntax namedInvocationExpressionSyntax, IMethodSymbol namedMethodSymbol))
    {
      return null;
    }

    string filePath = buildInvocationExpressionSyntax.SyntaxTree.FilePath;
    int position = buildInvocationExpressionSyntax.SpanStart;
    LocationInfo chainLocationInfo = LocationInfo.From(namedInvocationExpressionSyntax);

    TypeDeclarationSyntax? machineTypeDeclarationSyntax = buildInvocationExpressionSyntax.FirstAncestorOrSelf<TypeDeclarationSyntax>();
    INamedTypeSymbol? machineNamedTypeSymbol = machineTypeDeclarationSyntax is null
      ? null
      : semanticModel.GetDeclaredSymbol(machineTypeDeclarationSyntax, cancellationToken) as INamedTypeSymbol;
    if (requirePlacement && (machineTypeDeclarationSyntax is null || machineNamedTypeSymbol is null))
    {
      return NotGenerated(filePath, position, chainLocationInfo, "the chain is not inside a type; put it in a non-static partial class");
    }

    string? typeKey = machineNamedTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (requirePlacement && PlacementProblem(machineTypeDeclarationSyntax!) is string problem)
    {
      return NotGenerated(filePath, position, chainLocationInfo, problem, typeKey);
    }

    ImmutableArray<string>.Builder headersBuilder = ImmutableArray.CreateBuilder<string>();
    List<string> typeNames = [];
    for (SyntaxNode? syntaxNode = machineTypeDeclarationSyntax; syntaxNode is not null; syntaxNode = syntaxNode.Parent)
    {
      if (syntaxNode is TypeDeclarationSyntax declarationTypeDeclarationSyntax)
      {
        headersBuilder.Insert(0, Header(declarationTypeDeclarationSyntax));
        int arity = declarationTypeDeclarationSyntax.TypeParameterList?.Parameters.Count ?? 0;
        typeNames.Insert(0, arity == 0 ? declarationTypeDeclarationSyntax.Identifier.ValueText : $"{declarationTypeDeclarationSyntax.Identifier.ValueText}-{arity}");
      }
    }

    List<DiagnosticInfo> diagnostics = [];
    ExpressionSyntax? nameArgumentExpressionSyntax = namedInvocationExpressionSyntax.ArgumentList.Arguments.Count == 1 ? namedInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression : null;
    Optional<object?> nameValueOptional = nameArgumentExpressionSyntax is null ? default : semanticModel.GetConstantValue(nameArgumentExpressionSyntax, cancellationToken);
    string machineName = nameValueOptional.HasValue && nameValueOptional.Value is string constant ? constant : string.Empty;
    if (machineName.Length == 0)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.UnreadableChainDiagnosticDescriptor,
          LocationInfo.From((SyntaxNode?)nameArgumentExpressionSyntax ?? namedInvocationExpressionSyntax),
          "the machine name must be a non-empty compile-time constant string"
        )
      );
    }

    ImmutableArray<ITypeSymbol> typeArguments = buildSymbolInfo.Symbol is IMethodSymbol boundMethodSymbol ? boundMethodSymbol.ContainingType.TypeArguments : namedMethodSymbol.TypeArguments;
    if (typeArguments[0] is not INamedTypeSymbol { TypeKind: TypeKind.Enum } stateTypeNamedTypeSymbol)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create(RamaniDiagnostics.UnreadableChainDiagnosticDescriptor, chainLocationInfo, "TState must be a concrete enum type")
      );
      return new MachineExtraction(typeKey, filePath, position, null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    InterpretedMachine interpretedMachine = MachineInterpreter.Interpret
    (
      semanticModel,
      namedInvocationExpressionSyntax,
      buildInvocationExpressionSyntax,
      machineName.Length == 0 ? "?" : machineName,
      stateTypeNamedTypeSymbol,
      cancellationToken
    );
    diagnostics.AddRange(interpretedMachine.Diagnostics);

    (ImmutableArray<string> compilationUnitUsings, ImmutableArray<string> namespaceUsings) = Usings(buildInvocationExpressionSyntax);
    string? ns = machineNamedTypeSymbol is null || machineNamedTypeSymbol.ContainingNamespace.IsGlobalNamespace ? null : machineNamedTypeSymbol.ContainingNamespace.ToDisplayString();
    MachineModel machineModel = new
    (
      ns,
      new EquatableArray<string>(headersBuilder.ToImmutable()),
      string.Join(".", typeNames),
      machineName,
      stateTypeNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      typeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      new EquatableArray<string>(compilationUnitUsings),
      new EquatableArray<string>(namespaceUsings),
      interpretedMachine.InitialState,
      interpretedMachine.StatesEquatableArray,
      interpretedMachine.TransitionsEquatableArray,
      interpretedMachine.PseudostatesEquatableArray,
      interpretedMachine.TriggersEquatableArray,
      chainLocationInfo
    )
    {
      ConnectionPointsEquatableArray = interpretedMachine.ConnectionPointsEquatableArray,
      MachineRefuseOthersActivityModel = interpretedMachine.MachineRefuseOthersActivityModel,
    };

    if (interpretedMachine.MachineRefuseOthersLocationInfo is not null && machineNamedTypeSymbol is not null)
    {
      foreach (IMethodSymbol hookMethodSymbol in machineNamedTypeSymbol.GetMembers("OnUnhandled").OfType<IMethodSymbol>())
      {
        Location? hookLocation = hookMethodSymbol.Locations.FirstOrDefault(static location => location.IsInSource);
        if (hookLocation is not null)
        {
          diagnostics.Add(DiagnosticInfo.Create(RefusalDiagnostics.DeadOnUnhandledDiagnosticDescriptor, LocationInfo.From(hookLocation), machineName, machineNamedTypeSymbol.Name));
        }
      }
    }

    return new MachineExtraction(typeKey, filePath, position, machineModel, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
  }

  private static MachineExtraction NotGenerated(string filePath, int position, LocationInfo locationInfo, string reason, string? typeKey = null) =>
    new
    (
      typeKey,
      filePath,
      position,
      null,
      new EquatableArray<DiagnosticInfo>(ImmutableArray.Create(DiagnosticInfo.Create(RamaniDiagnostics.NotGeneratedDiagnosticDescriptor, locationInfo, reason)))
    );

  private static string? PlacementProblem(TypeDeclarationSyntax machineTypeDeclarationSyntax)
  {
    string name = machineTypeDeclarationSyntax.Identifier.ValueText;
    bool isClass = machineTypeDeclarationSyntax is ClassDeclarationSyntax
      || machineTypeDeclarationSyntax is RecordDeclarationSyntax recordDeclarationSyntax && !recordDeclarationSyntax.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);
    if (!isClass)
    {
      return $"'{name}' is not a class; the generated machine holds its state configuration, so its type must be a class";
    }

    if (machineTypeDeclarationSyntax.Modifiers.Any(SyntaxKind.StaticKeyword))
    {
      return $"'{name}' is static; the generated machine has instance state, so make the class non-static";
    }

    for (SyntaxNode? syntaxNode = machineTypeDeclarationSyntax; syntaxNode is not null; syntaxNode = syntaxNode.Parent)
    {
      if (syntaxNode is TypeDeclarationSyntax declarationTypeDeclarationSyntax && !declarationTypeDeclarationSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
      {
        return $"'{declarationTypeDeclarationSyntax.Identifier.ValueText}' is not partial; add the partial modifier";
      }
    }

    return null;
  }

  private static (ImmutableArray<string> CompilationUnit, ImmutableArray<string> Namespace) Usings(SyntaxNode syntaxNode)
  {
    ImmutableArray<string> compilationUnit = syntaxNode.SyntaxTree.GetRoot() is CompilationUnitSyntax rootCompilationUnitSyntax
      ? rootCompilationUnitSyntax.Usings.Where(static usingDirectiveSyntax => !usingDirectiveSyntax.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)).Select(static usingDirectiveSyntax => usingDirectiveSyntax.ToString()).ToImmutableArray()
      : ImmutableArray<string>.Empty;
    ImmutableArray<string> namespaces = syntaxNode.Ancestors()
      .OfType<BaseNamespaceDeclarationSyntax>()
      .Reverse()
      .SelectMany(static baseNamespaceDeclarationSyntax => baseNamespaceDeclarationSyntax.Usings)
      .Select(static usingDirectiveSyntax => usingDirectiveSyntax.ToString())
      .ToImmutableArray();
    return (compilationUnit, namespaces);
  }

  private static (InvocationExpressionSyntax Call, IMethodSymbol Method)? FindNamedCall
  (
    InvocationExpressionSyntax buildInvocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken
  )
  {
    ExpressionSyntax? receiverExpressionSyntax = ReceiverOf(buildInvocationExpressionSyntax);
    while (receiverExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax)
    {
      SimpleNameSyntax? methodNameSimpleNameSyntax = invocationExpressionSyntax.Expression switch
      {
        MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name,
        SimpleNameSyntax simpleNameSyntax => simpleNameSyntax,
        _ => null
      };

      if (methodNameSimpleNameSyntax?.Identifier.ValueText == NamedMethodName
        && semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken).Symbol is IMethodSymbol methodSymbol
        && IsRamaniType(methodSymbol.ContainingType, "Machine", arity: 0))
      {
        return (invocationExpressionSyntax, methodSymbol);
      }

      receiverExpressionSyntax = ReceiverOf(invocationExpressionSyntax);
    }

    return null;
  }

  internal static ExpressionSyntax? ReceiverOf(InvocationExpressionSyntax callInvocationExpressionSyntax) =>
    Unwrap((callInvocationExpressionSyntax.Expression as MemberAccessExpressionSyntax)?.Expression);

  internal static ExpressionSyntax? Unwrap(ExpressionSyntax? receiverExpressionSyntax)
  {
    while (true)
    {
      switch (receiverExpressionSyntax)
      {
        case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
          receiverExpressionSyntax = parenthesizedExpressionSyntax.Expression;
          break;
        case PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression):
          receiverExpressionSyntax = postfixUnaryExpressionSyntax.Operand;
          break;
        default:
          return receiverExpressionSyntax;
      }
    }
  }

  private static bool IsRamaniType(INamedTypeSymbol? typeNamedTypeSymbol, string name, int arity) =>
    typeNamedTypeSymbol is not null
    && typeNamedTypeSymbol.Name == name
    && typeNamedTypeSymbol.Arity == arity
    && typeNamedTypeSymbol.ContainingNamespace.ToDisplayString() == RamaniNamespace;

  private static string Header(TypeDeclarationSyntax declarationTypeDeclarationSyntax)
  {
    string keyword = declarationTypeDeclarationSyntax switch
    {
      RecordDeclarationSyntax recordDeclarationSyntax when recordDeclarationSyntax.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "record struct",
      RecordDeclarationSyntax => "record",
      _ => declarationTypeDeclarationSyntax.Keyword.ValueText
    };

    string staticModifier = declarationTypeDeclarationSyntax.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : string.Empty;
    return $"{staticModifier}partial {keyword} {declarationTypeDeclarationSyntax.Identifier.ValueText}{declarationTypeDeclarationSyntax.TypeParameterList}";
  }
}
