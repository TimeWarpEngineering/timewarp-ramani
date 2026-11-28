#region Purpose
// Failing input for a dependency cycle that is not marked as allowed (PK005).
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class Cycles_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Cycles_Given_>();

  public static async Task UnmarkedCycle_Should_FailPk005()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "B").Depends("B", "A").Build()
    );

    exception.Message.ShouldStartWith("PK005");
    exception.Message.ShouldContain("A -> B -> A");
    await Task.CompletedTask;
  }

  public static async Task CycleWithOneUnmarkedEdge_Should_FailPk005()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "B", allowCycle: true).Depends("B", "A").Build()
    );

    exception.Message.ShouldStartWith("PK005");
    exception.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task CycleMarkedOnEveryEdge_Should_Build()
  {
    PackageModelDefinition definition = SampleModel.Pair()
      .Depends("A", "B", allowCycle: true)
      .Depends("B", "A", allowCycle: true)
      .Build();

    definition.Dependencies.Count.ShouldBe(2);
    PackageConformanceResult result = PackageConformance.Check
    (
      definition,
      [new ObservedDependency("A", "B"), new ObservedDependency("B", "A")]
    );
    result.IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }
}
