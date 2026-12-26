#region Purpose
// The ClassModelInterpreter call that reads an attribute and its configure lambda.
#endregion
#region Design
// Split from class-model-interpreter.cs to keep each file under the line limit. The arguments after the name
// and type are matched to the bound overload: a string is the multiplicity and a lambda is the configure
// lambda, which reads Apply and Derived. Any other call in it is CM010.
// When the call does not bind, a lambda argument is configure and anything else the multiplicity.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static partial class ClassModelInterpreter
{
  private static void ReadAttribute
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    if (openClass is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(callInvocationExpressionSyntax), "Attribute is outside a class"));
      return;
    }

    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, "name", 0, diagnostics, cancellationToken);
    string? typeName = RequiredString(semanticModel, callInvocationExpressionSyntax, "typeName", 1, diagnostics, cancellationToken);
    if (name is null || typeName is null)
    {
      return;
    }

    ArgumentSyntax? thirdArgumentSyntax = ClassModelSyntax.Argument(callInvocationExpressionSyntax, "multiplicity", 2);
    bool thirdIsConfigure = thirdArgumentSyntax is { NameColon: null }
      && (ClassModelSyntax.AsLambda(thirdArgumentSyntax.Expression) is not null
        || semanticModel.GetSymbolInfo(callInvocationExpressionSyntax, cancellationToken).Symbol is IMethodSymbol { Parameters: [_, _, { Name: "configure" }] });
    string multiplicity = thirdArgumentSyntax is null || thirdIsConfigure
      ? "1"
      : RequiredString(semanticModel, callInvocationExpressionSyntax, "multiplicity", 2, diagnostics, cancellationToken) ?? "1";
    bool isDerived = false;
    List<ClassModelStereotype> stereotypes = [];
    if (ClassModelSyntax.Argument(callInvocationExpressionSyntax, "configure", thirdIsConfigure ? 2 : 3) is ArgumentSyntax configureArgumentSyntax)
    {
      ReadConfigure
      (
        configureArgumentSyntax.Expression,
        "Attribute",
        diagnostics,
        (method, invocationExpressionSyntax) =>
        {
          switch (method)
          {
            case "Apply":
              ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, stereotypes, cancellationToken);
              return true;
            case "Derived":
              isDerived = true;
              return true;
            default:
              return false;
          }
        }
      );
    }

    openClass.Attributes.Add(new ClassModelAttribute(name, typeName, ClassModelMultiplicity.Parse(multiplicity), isDerived, new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray())));
  }
}
