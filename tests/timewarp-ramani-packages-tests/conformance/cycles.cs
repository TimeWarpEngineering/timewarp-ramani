#region Purpose
// Failing input for an allowance cycle that is not marked as allowed (PK005).
// Depends, Import, and Merge share the graph. Only a Depends edge can be marked.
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

  public static async Task ImportCycle_Should_FailPk005()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("A", "B").Import("B", "A").Build()
    );

    exception.Message.ShouldStartWith("PK005");
    exception.Message.ShouldContain("A -> B -> A");
    exception.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task ImportWithAMarkedDependency_Should_FailPk005()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("A", "B").Depends("B", "A", allowCycle: true).Build()
    );

    exception.Message.ShouldStartWith("PK005");
    exception.Message.ShouldContain("A -> B -> A");
    exception.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task MergeCycle_Should_FailPk005()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Merge("A", "B").Merge("B", "A").Build()
    );

    exception.Message.ShouldStartWith("PK005");
    exception.Message.ShouldContain("A -> B -> A");
    exception.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }
}
