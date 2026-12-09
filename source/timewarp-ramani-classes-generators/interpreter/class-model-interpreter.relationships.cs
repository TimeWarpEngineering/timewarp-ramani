#region Purpose
// The ClassModelInterpreter calls that read associations, generalizations and stereotype applications.
#endregion
#region Design
// Split from class-model-interpreter.cs to keep each file under the line limit. An association or a
// generalization may end with a configure lambda, the argument after its strings. Only Apply is read there.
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
    string kind,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelAssociation> associations,
    CancellationToken cancellationToken
  )
  {
    string? type1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    string? role1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
    string? multiplicity1 = RequiredString(semanticModel, callInvocationExpressionSyntax, 2, locationInfo, diagnostics, cancellationToken);
    string? type2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 3, locationInfo, diagnostics, cancellationToken);
    string? role2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 4, locationInfo, diagnostics, cancellationToken);
    string? multiplicity2 = RequiredString(semanticModel, callInvocationExpressionSyntax, 5, locationInfo, diagnostics, cancellationToken);
    if (type1 is null || role1 is null || multiplicity1 is null || type2 is null || role2 is null || multiplicity2 is null)
    {
      return;
    }

    associations.Add
    (
      new ClassModelAssociation
      (
        kind,
        type1,
        role1,
        multiplicity1,
        type2,
        role2,
        multiplicity2,
        ReadConfiguredStereotypes(semanticModel, callInvocationExpressionSyntax, 6, kind == "None" ? "Association" : kind == "Shared" ? "Aggregation" : "Composition", diagnostics, cancellationToken)
      )
    );
  }

  private static void ReadGeneralization
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelGeneralization> generalizations,
    CancellationToken cancellationToken
  )
  {
    string? specific = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    string? general = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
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
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count <= index
      || !ClassModelSyntax.TryReadConfigure(callInvocationExpressionSyntax.ArgumentList.Arguments[index].Expression, diagnostics, kind, out List<InvocationExpressionSyntax> calls))
    {
      return new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray());
    }

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
    {
      if (ClassModelSyntax.MethodName(invocationExpressionSyntax) == "Apply")
      {
        ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, stereotypes, cancellationToken);
        continue;
      }

      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
          LocationInfo.From(invocationExpressionSyntax),
          "unrecognized call '" + (ClassModelSyntax.MethodName(invocationExpressionSyntax) ?? "?") + "' in a configure lambda"
        )
      );
    }

    return new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray());
  }
}
