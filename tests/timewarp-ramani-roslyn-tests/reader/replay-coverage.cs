#region Purpose
// Catch public builder method names added without a corresponding static replay case.
#endregion
#region Design
// Check each receiver's own name switch. InteractionBuilder has a separate dispatch method, while the
// other switches sit inside receiver arms or a shared use-case helper. Build and Compose run outside
// these tables. OpenOperation buffers typed calls until the class can accept the signature.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class ReplayCoverage_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReplayCoverage_Given_>();

  public static async Task PublicBuilderMethods_Should_HaveReplayCases()
  {
    CheckCases("interaction-replay.cs", typeof(InteractionBuilder), typeof(FragmentBuilder), typeof(OperandBuilder));
    CheckCases("use-case-replay.cs", typeof(UseCaseModelBuilder), typeof(UseCaseBuilder));
    CheckCases("package-replay.cs", typeof(PackageModelBuilder), typeof(PackageBuilder));
    CheckCases("unified-replay.dispatch.cs",
      typeof(Models.ModelBuilder), typeof(Models.ModelPackageBuilder), typeof(Models.ModelUseCaseBuilder<>), typeof(Models.ViewBuilder),
      typeof(Classes.ClassBuilder), typeof(Classes.EnumerationBuilder), typeof(Classes.AttributeBuilder), typeof(Classes.AssociationEndBuilder),
      typeof(Classes.StereotypeBuilder), typeof(Classes.OperationSignatureBuilder), typeof(Classes.OperationBuilder<>));
    await Task.CompletedTask;
  }

  private static void CheckCases(string file, params Type[] builders)
  {
    string path = SourceCompilation.PathOf("source/timewarp-ramani-roslyn/replay/" + file);
    SyntaxNode rootSyntaxNode = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
    foreach (Type builderType in builders)
    {
      SwitchExpressionSyntax switchExpressionSyntax = rootSyntaxNode.DescendantNodes().OfType<SwitchExpressionSyntax>()
        .Single(candidateSwitchExpressionSyntax => Receiver(candidateSwitchExpressionSyntax) == (builderType == typeof(Classes.OperationBuilder<>) ? "OpenOperation" : builderType.Name.Split('`')[0]));
      IEnumerable<string> cases = switchExpressionSyntax.Arms.SelectMany(static switchExpressionArmSyntax => switchExpressionArmSyntax.Pattern.DescendantNodesAndSelf())
        .OfType<ConstantPatternSyntax>()
        .Select(static constantPatternSyntax => constantPatternSyntax.Expression)
        .OfType<LiteralExpressionSyntax>()
        .Select(static literalExpressionSyntax => literalExpressionSyntax.Token.ValueText);

      builderType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(static methodInfo => !methodInfo.IsSpecialName && methodInfo.Name != "Build")
        .Where(methodInfo => builderType != typeof(Models.ModelBuilder) || methodInfo.Name != "Compose")
        .Select(static methodInfo => methodInfo.Name)
        .Except(cases, StringComparer.Ordinal)
        .ShouldBeEmpty($"Missing replay cases for {builderType.Name} in {file}");
    }
  }

  private static string? Receiver(SwitchExpressionSyntax switchExpressionSyntax) => switchExpressionSyntax.Parent switch
  {
    SwitchExpressionArmSyntax { Pattern: DeclarationPatternSyntax declarationPatternSyntax } => declarationPatternSyntax.Type.ToString(),
    SwitchExpressionArmSyntax { Pattern: ConstantPatternSyntax constantPatternSyntax } => constantPatternSyntax.Expression.ToString(),
    SwitchExpressionArmSyntax { Pattern: TypePatternSyntax typePatternSyntax } => typePatternSyntax.Type.ToString(),
    ArrowExpressionClauseSyntax { Parent: LocalFunctionStatementSyntax { Identifier.ValueText: "UseCase" } } => "ModelUseCaseBuilder",
    ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax methodDeclarationSyntax } =>
      methodDeclarationSyntax.ParameterList.Parameters
        .Select(static parameterSyntax => parameterSyntax.Type?.ToString())
        .SingleOrDefault(static name => name == nameof(InteractionBuilder)),
    _ => null,
  };
}
