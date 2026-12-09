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
    LocationInfo locationInfo,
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

    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    string? typeName = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
    if (name is null || typeName is null)
    {
      return;
    }

    string multiplicity = "1";
    bool isDerived = false;
    List<ClassModelStereotype> stereotypes = [];
    foreach (KeyValuePair<string, int> parameterKeyValuePair in ClassModelSyntax.Parameters(semanticModel, callInvocationExpressionSyntax, 2, static (_, argumentExpressionSyntax) => ClassModelSyntax.AsLambda(argumentExpressionSyntax) is null ? "multiplicity" : "configure", cancellationToken))
    {
      if (parameterKeyValuePair.Key == "configure")
      {
        ReadConfigure
        (
          callInvocationExpressionSyntax.ArgumentList.Arguments[parameterKeyValuePair.Value].Expression,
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
        continue;
      }

      multiplicity = RequiredString(semanticModel, callInvocationExpressionSyntax, parameterKeyValuePair.Value, locationInfo, diagnostics, cancellationToken) ?? "1";
    }

    openClass.Attributes.Add(new ClassModelAttribute(name, typeName, multiplicity, isDerived, new EquatableArray<ClassModelStereotype>(stereotypes.ToImmutableArray())));
  }
}
