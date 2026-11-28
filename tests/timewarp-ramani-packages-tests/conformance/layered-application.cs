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
    PackageConformanceResult result = PackageConformance.Check(LayeredApplication.Definition(), LayeredApplication.Conforming());

    result.IsConforming.ShouldBeTrue();
    result.Violations.ShouldBeEmpty();
    result.UnclaimedNames.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ViolatingEdges_Should_ReportTheRefusedEdges()
  {
    PackageConformanceResult result = PackageConformance.Check(LayeredApplication.Definition(), LayeredApplication.Violating());

    result.Violations.Count.ShouldBe(3);
    result.Violations[0].RuleId.ShouldBe("PK012");
    result.Violations[0].FromPackage.ShouldBe("Orders");
    result.Violations[0].ToPackage.ShouldBe("Billing");
    result.Violations[1].RuleId.ShouldBe("PK010");
    result.Violations[1].FromPackage.ShouldBe("Domain");
    result.Violations[1].ToPackage.ShouldBe("Infrastructure");
    result.Violations[2].RuleId.ShouldBe("PK010");
    result.Violations[2].FromPackage.ShouldBe("Orders");
    result.Violations[2].ToPackage.ShouldBe("Infrastructure");
    result.UnclaimedNames.ShouldBe(["App.Unknown"]);
    await Task.CompletedTask;
  }
}
