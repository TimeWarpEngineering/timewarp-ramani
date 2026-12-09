#region Purpose
// The layered example against one conforming and one violating set of observed edges.
#endregion

using TimeWarp.Ramani.Packages;
using TimeWarp.Ramani.Packages.Examples;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class LayeredApplication_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LayeredApplication_Given_>();

  public static async Task ConformingEdges_Should_Pass()
  {
    PackageConformanceResult packageConformanceResult = PackageConformance.Check(LayeredApplication.Definition(), LayeredApplication.Conforming());

    packageConformanceResult.IsConforming.ShouldBeTrue();
    packageConformanceResult.Violations.ShouldBeEmpty();
    packageConformanceResult.UnclaimedNames.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ViolatingEdges_Should_ReportTheRefusedEdges()
  {
    PackageConformanceResult packageConformanceResult = PackageConformance.Check(LayeredApplication.Definition(), LayeredApplication.Violating());

    packageConformanceResult.Violations.Count.ShouldBe(3);
    packageConformanceResult.Violations[0].RuleId.ShouldBe("PK012");
    packageConformanceResult.Violations[0].FromPackage.ShouldBe("Orders");
    packageConformanceResult.Violations[0].ToPackage.ShouldBe("Billing");
    packageConformanceResult.Violations[1].RuleId.ShouldBe("PK010");
    packageConformanceResult.Violations[1].FromPackage.ShouldBe("Domain");
    packageConformanceResult.Violations[1].ToPackage.ShouldBe("Infrastructure");
    packageConformanceResult.Violations[2].RuleId.ShouldBe("PK010");
    packageConformanceResult.Violations[2].FromPackage.ShouldBe("Orders");
    packageConformanceResult.Violations[2].ToPackage.ShouldBe("Infrastructure");
    packageConformanceResult.UnclaimedNames.ShouldBe(["App.Unknown"]);
    await Task.CompletedTask;
  }
}
