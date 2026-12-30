#region Purpose
// Replay only known builder calls. Use the runtime for ownership, links, validation and projections.
#endregion

#region Design
// Record declarations before entering nested builders so a projection can link back to its contribution.
// Records are off in unified models. Replay typed signatures as untyped operations, buffering the open
// form until Done. Profile types and executable conditions belong to the target assembly. Warn and skip
// those calls without loading that assembly. Interaction lambdas share the fragment dispatcher.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed partial class UnifiedReplay
{
  private sealed record OpenOperation(ClassBuilder ClassBuilder, string Name)
  {
    public List<InvocationExpressionSyntax> Calls { get; } = [];

    public OpenOperation Append(ReplayCall replayCall)
    {
      Calls.Add(replayCall.InvocationExpressionSyntax);
      return this;
    }
  }

  private object? Dispatch(ChainReplayer chainReplayer, object receiver, ReplayCall replayCall)
  {
    string Text(int index) => chainReplayer.String(replayCall, index);
    string? Optional(int index) => chainReplayer.OptionalString(replayCall, index);
    Action<T> Configure<T>(int index) where T : class => chainReplayer.Configure<T>(replayCall, index);
    Action<T>? Option<T>(int index) where T : class =>
      chainReplayer.Argument(replayCall, index) is { StaticArgumentKind: StaticArgumentKind.Value, Value: null } ? null : Configure<T>(index);

    object Skip()
    {
      chainReplayer.Diagnostics.Add(ReaderDiagnostics.Warning(ReaderDiagnostics.SkippedCall,
        $"The unified reader skips {replayCall.Name} because it requires a target profile or record.", replayCall.RamaniSourceSpan));
      return receiver;
    }

    if (receiver is ModelBuilder or ModelPackageBuilder)
    {
      string kind = replayCall.Name == "Abstract" ? "Class" : replayCall.Name;
      if (Enum.TryParse(kind, out ElementKind elementKind))
        Spans[(elementKind, Text(0))] = replayCall.RamaniSourceSpan;
    }

    return receiver switch
    {
      ModelBuilder modelBuilder => replayCall.Name switch
      {
        "ApplyProfile" => Skip(),
        "Records" => modelBuilder.Records((RecordEmission)chainReplayer.Int(replayCall, 0)),
        "Package" => modelBuilder.Package(Text(0), Configure<ModelPackageBuilder>(1)),
        "Enumeration" => modelBuilder.Enumeration(Text(0), Configure<EnumerationBuilder>(1)),
        "View" => modelBuilder.View(Text(0), (ViewKind)chainReplayer.Int(replayCall, 1), Configure<ViewBuilder>(2)),
        "Actor" => modelBuilder.Actor(Text(0), Optional(1)),
        "Subject" => modelBuilder.Subject(Text(0), Optional(1), Optional(2)),
        "Associate" => modelBuilder.Associate(Text(0), Text(1)),
        "Include" => modelBuilder.Include(Text(0), Text(1)),
        "Extend" when chainReplayer.HasParameterOfType(replayCall, 2, SpecialType.System_String) => modelBuilder.Extend(Text(0), Text(1), Text(2), Optional(3)),
        "Extend" => modelBuilder.Extend(Text(0), Text(1), chainReplayer.Strings(replayCall, 2), Optional(3)),
        "Generalize" => modelBuilder.Generalize(Text(0), Text(1)),
        "Depends" => modelBuilder.Depends(Text(0), Text(1), chainReplayer.Bool(replayCall, 2), Optional(3)),
        "Import" => modelBuilder.Import(Text(0), Text(1), (PackageImportVisibility)chainReplayer.Int(replayCall, 2)),
        "Merge" => modelBuilder.Merge(Text(0), Text(1)),
        "IsolateChildren" => modelBuilder.IsolateChildren(Text(0)),
        "Generalization" when replayCall.ParameterCount == 2 => modelBuilder.Generalization(Text(0), Text(1)),
        "Generalization" => modelBuilder.Generalization(Text(0), Text(1), Configure<StereotypeBuilder>(2)),
        "Association" => modelBuilder.Association(Text(0), Text(1), Text(2), Text(3), Text(4), Text(5),
          Option<AssociationEndBuilder>(6), Option<AssociationEndBuilder>(7), Option<StereotypeBuilder>(8)),
        "Aggregation" => modelBuilder.Aggregation(Text(0), Text(1), Text(2), Text(3), Text(4), Text(5),
          Option<AssociationEndBuilder>(6), Option<AssociationEndBuilder>(7), Option<StereotypeBuilder>(8)),
        "Composition" => modelBuilder.Composition(Text(0), Text(1), Text(2), Text(3), Text(4), Text(5),
          Option<AssociationEndBuilder>(6), Option<AssociationEndBuilder>(7), Option<StereotypeBuilder>(8)),
        "Class" => modelBuilder.Class(Text(0), Configure<ClassBuilder>(1)),
        "Abstract" => modelBuilder.Abstract(Text(0), Configure<ClassBuilder>(1)),
        "Interaction" => modelBuilder.Interaction(Text(0), Configure<InteractionBuilder>(1)),
        "StateMachine" => modelBuilder.StateMachine(Text(0), Text(1), Optional(2)),
        "UseCase" => modelBuilder.UseCase(Text(0), Optional(1)),
        _ => null
      },
      ModelPackageBuilder modelPackageBuilder => replayCall.Name switch
      {
        "In" => modelPackageBuilder.In(Text(0)),
        "BoundTo" => modelPackageBuilder.BoundTo(Text(0)),
        "Enumeration" => modelPackageBuilder.Enumeration(Text(0), Configure<EnumerationBuilder>(1)),
        "Class" => modelPackageBuilder.Class(Text(0), Configure<ClassBuilder>(1)),
        "Abstract" => modelPackageBuilder.Abstract(Text(0), Configure<ClassBuilder>(1)),
        "Interaction" => modelPackageBuilder.Interaction(Text(0), Configure<InteractionBuilder>(1)),
        "StateMachine" => modelPackageBuilder.StateMachine(Text(0), Text(1), Optional(2)),
        "UseCase" => modelPackageBuilder.UseCase(Text(0), Optional(1)),
        _ => null
      },
      ModelUseCaseBuilder<ModelPackageBuilder> modelUseCaseBuilder => UseCase(modelUseCaseBuilder),
      ModelUseCaseBuilder<ModelBuilder> modelUseCaseBuilder => UseCase(modelUseCaseBuilder),
      ViewBuilder viewBuilder => replayCall.Name switch
      {
        "Show" => viewBuilder.Show(chainReplayer.Strings(replayCall, 0)),
        "ShowPackage" => viewBuilder.ShowPackage(Text(0)),
        "HideEnumerations" => viewBuilder.HideEnumerations(),
        _ => null
      },
      EnumerationBuilder enumerationBuilder => replayCall.Name switch
      {
        "Literal" => enumerationBuilder.Literal(Text(0)),
        "Apply" => Skip(),
        "Done" => enumerationBuilder.Done(),
        _ => null
      },
      ClassBuilder classBuilder => replayCall.Name switch
      {
        "Attribute" when replayCall.ParameterCount == 4 => classBuilder.Attribute(Text(0), Text(1), Text(2), Configure<AttributeBuilder>(3)),
        "Attribute" when chainReplayer.HasParameterOfType(replayCall, 2, SpecialType.System_String) => classBuilder.Attribute(Text(0), Text(1), Text(2)),
        "Attribute" => classBuilder.Attribute(Text(0), Text(1), Configure<AttributeBuilder>(2)),
        "Apply" => Skip(),
        "Done" => classBuilder.Done(),
        "Invariant" => classBuilder.Invariant(Text(0), Text(1)),
        "Operation" when replayCall.ParameterCount == 1 => new OpenOperation(classBuilder, Text(0)),
        "Operation" => classBuilder.Operation(Text(0), Configure<OperationSignatureBuilder>(1)),
        _ => null
      },
      OpenOperation openOperation => replayCall.Name switch
      {
        "Parameter" => openOperation.Append(replayCall),
        "Returns" => openOperation.Append(replayCall),
        "Pre" or "Post" or "Guarded" => Skip(),
        "Done" => openOperation.ClassBuilder.Operation(openOperation.Name, operationSignatureBuilder => chainReplayer.Run(operationSignatureBuilder, openOperation.Calls)),
        _ => null
      },
      OperationSignatureBuilder operationSignatureBuilder => replayCall.Name switch
      {
        "Parameter" => operationSignatureBuilder.Parameter(Text(0), Text(1), Text(2)),
        "Returns" => operationSignatureBuilder.Returns(Text(0), Text(1)),
        "Pre" or "Post" or "Guarded" => Skip(),
        _ => null
      },
      AttributeBuilder attributeBuilder => replayCall.Name switch
      {
        "Derived" => attributeBuilder.Derived(),
        "Apply" => Skip(),
        _ => null
      },
      AssociationEndBuilder associationEndBuilder => replayCall.Name switch
      {
        "NonNavigable" => associationEndBuilder.NonNavigable(),
        "Apply" => Skip(),
        _ => null
      },
      StereotypeBuilder => replayCall.Name switch
      {
        "Apply" => Skip(),
        _ => null
      },
      _ => InteractionReplay.Dispatch(chainContext with
      {
        SemanticModel = chainContext.SemanticModel.Compilation.GetSemanticModel(replayCall.InvocationExpressionSyntax.SyntaxTree)
      }, chainReplayer, receiver, replayCall)
    };

    object? UseCase<T>(ModelUseCaseBuilder<T> modelUseCaseBuilder) => replayCall.Name switch
    {
      "In" => modelUseCaseBuilder.In(Text(0)),
      "ExtensionPoint" => modelUseCaseBuilder.ExtensionPoint(Text(0), Optional(1)),
      "RealizedBy" => modelUseCaseBuilder.RealizedBy(Text(0)),
      "RealizedByPackage" => modelUseCaseBuilder.RealizedByPackage(Text(0)),
      "Done" => modelUseCaseBuilder.Done(),
      _ => null
    };
  }
}
