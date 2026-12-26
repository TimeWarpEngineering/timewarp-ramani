#region Purpose
// The ClassModelInterpreter calls that read associations, generalizations and stereotype applications.
#endregion
#region Design
// Split from class-model-interpreter.cs to keep each file under the line limit. An association or a
// generalization may end with a configure lambda, the argument after its strings. Only Apply is read there.
// An association end lambda reads Apply and NonNavigable into an AssociationEndRead. With exactly seven
// arguments and no bound method, the seventh is the association's configure lambda (the older overload);
// otherwise the positional order is end1, end2, configure.
//
// ReadApply:
// Adds one `.Apply(new X(...))` to the open element's stereotypes, or reports CM010 when no class or
// enumeration is open.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static partial class ClassModelInterpreter
{
  private static void ReadAssociation
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    ClassModelAssociationKind classModelAssociationKind,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelAssociation> associations,
    CancellationToken cancellationToken
  )
  {
    string? type1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, diagnostics, cancellationToken);
    string? role1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, diagnostics, cancellationToken);
    string? multiplicity1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 2, diagnostics, cancellationToken);
    string? type2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 3, diagnostics, cancellationToken);
    string? role2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 4, diagnostics, cancellationToken);
    string? multiplicity2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 5, diagnostics, cancellationToken);
    if (type1 is null || role1 is null || multiplicity1 is null || type2 is null || role2 is null || multiplicity2 is null)
    {
      return;
    }

    string label = classModelAssociationKind == ClassModelAssociationKind.None ? "Association" : classModelAssociationKind == ClassModelAssociationKind.Shared ? "Aggregation" : "Composition";
    int count = callInvocationExpressionSyntax.ArgumentList.Arguments.Count;
    List<ClassModelStereotype> stereotypes = [];
    AssociationEndRead end1AssociationEndRead = new();
    AssociationEndRead end2AssociationEndRead = new();
    foreach (KeyValuePair<string, int> parameterKeyValuePair in ClassModelSyntax.Parameters(semanticModel, callInvocationExpressionSyntax, 6, (index, _) => AssociationParameter(count, index), cancellationToken))
    {
      ExpressionSyntax argumentExpressionSyntax = callInvocationExpressionSyntax.ArgumentList.Arguments[parameterKeyValuePair.Value].Expression;
      switch (parameterKeyValuePair.Key)
      {
        case "configure":
          stereotypes.AddRange(ReadStereotypes(semanticModel, argumentExpressionSyntax, label, diagnostics, cancellationToken));
          break;
        case "end1" or "wholeEnd":
          ReadEnd(semanticModel, argumentExpressionSyntax, label, diagnostics, end1AssociationEndRead, cancellationToken);
          break;
        case "end2" or "partEnd":
          ReadEnd(semanticModel, argumentExpressionSyntax, label, diagnostics, end2AssociationEndRead, cancellationToken);
          break;
        default:
          diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(argumentExpressionSyntax), label + " has an argument the interpreter does not read"));
          break;
      }
    }

    associations.Add
    (
      new ClassModelAssociation
      (
        classModelAssociationKind,
        type1,
        role1,
        ClassModelMultiplicity.Parse(multiplicity1),
        type2,
        role2,
        ClassModelMultiplicity.Parse(multiplicity2),
        new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray()),
        end1AssociationEndRead.IsNavigable,
        new EquatableArray<ClassModelStereotype>(end1AssociationEndRead.Stereotypes.ToImmutableArray()),
        end2AssociationEndRead.IsNavigable,
        new EquatableArray<ClassModelStereotype>(end2AssociationEndRead.Stereotypes.ToImmutableArray())
      )
    );
  }

  private static string AssociationParameter(int count, int index) =>
    count == 7 ? "configure" : index switch
    {
      6 => "end1",
      7 => "end2",
      _ => "configure",
    };

  private static void ReadEnd
  (
    SemanticModel semanticModel,
    ExpressionSyntax argumentExpressionSyntax,
    string label,
    List<DiagnosticInfo> diagnostics,
    AssociationEndRead associationEndRead,
    CancellationToken cancellationToken
  ) =>
    ReadConfigure
    (
      argumentExpressionSyntax,
      label + " end",
      diagnostics,
      (method, invocationExpressionSyntax) =>
      {
        switch (method)
        {
          case "Apply":
            ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, associationEndRead.Stereotypes, cancellationToken);
            return true;
          case "NonNavigable":
            associationEndRead.IsNavigable = false;
            return true;
          default:
            return false;
        }
      }
    );

  private static void ReadGeneralization
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelGeneralization> generalizations,
    CancellationToken cancellationToken
  )
  {
    string? specific = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, diagnostics, cancellationToken);
    string? general = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, diagnostics, cancellationToken);
    if (specific is null || general is null)
    {
      return;
    }

    generalizations.Add
    (
      new ClassModelGeneralization
      (
        specific,
        general,
        ReadConfiguredStereotypes(semanticModel, callInvocationExpressionSyntax, 2, "Generalization", diagnostics, cancellationToken)
      )
    );
  }

  private static void ReadApply
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelStereotype>? stereotypes,
    CancellationToken cancellationToken
  )
  {
    if (stereotypes is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(callInvocationExpressionSyntax), "Apply is outside a class or enumeration"));
      return;
    }

    if (ProfileInterpreter.ReadApply(semanticModel, callInvocationExpressionSyntax, diagnostics, cancellationToken) is ClassModelStereotype classModelStereotype)
    {
      stereotypes.Add(classModelStereotype);
    }
  }

  private static EquatableArray<ClassModelStereotype> ReadConfiguredStereotypes
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    int index,
    string kind,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    List<ClassModelStereotype> stereotypes = [];
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count > index)
    {
      stereotypes = ReadStereotypes(semanticModel, callInvocationExpressionSyntax.ArgumentList.Arguments[index].Expression, kind, diagnostics, cancellationToken);
    }

    return new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray());
  }

  private static List<ClassModelStereotype> ReadStereotypes
  (
    SemanticModel semanticModel,
    ExpressionSyntax argumentExpressionSyntax,
    string kind,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    List<ClassModelStereotype> stereotypes = [];
    ReadConfigure
    (
      argumentExpressionSyntax,
      kind,
      diagnostics,
      (method, invocationExpressionSyntax) =>
      {
        if (method != "Apply")
        {
          return false;
        }

        ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, stereotypes, cancellationToken);
        return true;
      }
    );
    return stereotypes;
  }

  private static void ReadConfigure
  (
    ExpressionSyntax argumentExpressionSyntax,
    string kind,
    List<DiagnosticInfo> diagnostics,
    Func<string?, InvocationExpressionSyntax, bool> read
  )
  {
    if (!ClassModelSyntax.TryReadConfigure(argumentExpressionSyntax, diagnostics, kind, out List<InvocationExpressionSyntax> calls))
    {
      return;
    }

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
    {
      string? method = ClassModelSyntax.MethodName(invocationExpressionSyntax);
      if (!read(method, invocationExpressionSyntax))
      {
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
            LocationInfo.From(invocationExpressionSyntax),
            "unrecognized call '" + (method ?? "?") + "' in a configure lambda"
          )
        );
      }
    }
  }

  private sealed class AssociationEndRead
  {
    public bool IsNavigable { get; set; } = true;

    public List<ClassModelStereotype> Stereotypes { get; } = [];
  }
}
