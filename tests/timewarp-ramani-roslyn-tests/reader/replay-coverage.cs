#region Purpose
// Catch public builder method names added without a corresponding static replay case.
#endregion
#region Design
// Check each receiver's own name switch. InteractionBuilder has a separate dispatch method, while the
// other six switches sit inside receiver arms. Build is invoked by ChainReplayer outside these tables.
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
    await Task.CompletedTask;
  }

  private static void CheckCases(string file, params Type[] builders)
  {
    string path = SourceCompilation.PathOf("source/timewarp-ramani-roslyn/replay/" + file);
    SyntaxNode rootSyntaxNode = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
    foreach (Type builderType in builders)
    {
      SwitchExpressionSyntax switchExpressionSyntax = rootSyntaxNode.DescendantNodes().OfType<SwitchExpressionSyntax>()
        .Single(candidateSwitchExpressionSyntax => Receiver(candidateSwitchExpressionSyntax) == builderType.Name);
      IEnumerable<string> cases = switchExpressionSyntax.Arms.Select(static switchExpressionArmSyntax => switchExpressionArmSyntax.Pattern)
        .OfType<ConstantPatternSyntax>()
        .Select(static constantPatternSyntax => constantPatternSyntax.Expression)
        .OfType<LiteralExpressionSyntax>()
        .Select(static literalExpressionSyntax => literalExpressionSyntax.Token.ValueText);

      builderType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(static methodInfo => !methodInfo.IsSpecialName && methodInfo.Name != "Build")
        .Select(static methodInfo => methodInfo.Name)
        .Except(cases, StringComparer.Ordinal)
        .ShouldBeEmpty($"Missing replay cases for {builderType.Name} in {file}");
    }
  }

  private static string? Receiver(SwitchExpressionSyntax switchExpressionSyntax) => switchExpressionSyntax.Parent switch
  {
    SwitchExpressionArmSyntax { Pattern: DeclarationPatternSyntax declarationPatternSyntax } => declarationPatternSyntax.Type.ToString(),
    ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax methodDeclarationSyntax } =>
      methodDeclarationSyntax.ParameterList.Parameters
        .Select(static parameterSyntax => parameterSyntax.Type?.ToString())
        .SingleOrDefault(static name => name == nameof(InteractionBuilder)),
    _ => null,
  };
}
