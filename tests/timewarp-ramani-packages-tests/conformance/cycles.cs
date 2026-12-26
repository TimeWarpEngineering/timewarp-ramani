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
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "B").Depends("B", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK005");
    invalidOperationException.Message.ShouldContain("A -> B -> A");
    await Task.CompletedTask;
  }

  public static async Task CycleWithOneUnmarkedEdge_Should_FailPk005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "B", allowCycle: true).Depends("B", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK005");
    invalidOperationException.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task CycleMarkedOnEveryEdge_Should_Build()
  {
    PackageModelDefinition packageModelDefinition = SampleModel.Pair()
      .Depends("A", "B", allowCycle: true)
      .Depends("B", "A", allowCycle: true)
      .Build();

    packageModelDefinition.Dependencies.Count.ShouldBe(2);
    PackageConformanceResult packageConformanceResult = PackageConformance.Check
    (
      packageModelDefinition,
      [new ObservedDependency("A", "B"), new ObservedDependency("B", "A")]
    );
    packageConformanceResult.IsConforming.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task ImportCycle_Should_FailPk005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("A", "B").Import("B", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK005");
    invalidOperationException.Message.ShouldContain("A -> B -> A");
    invalidOperationException.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task ImportWithAMarkedDependency_Should_FailPk005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("A", "B").Depends("B", "A", allowCycle: true).Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK005");
    invalidOperationException.Message.ShouldContain("A -> B -> A");
    invalidOperationException.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task MergeCycle_Should_FailPk005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Merge("A", "B").Merge("B", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK005");
    invalidOperationException.Message.ShouldContain("A -> B -> A");
    invalidOperationException.Message.ShouldContain("not marked as allowed");
    await Task.CompletedTask;
  }

  public static async Task InheritedAllowance_Should_KeepItsCycleMark()
  {
    static PackageModelBuilder Start() => SampleModel.Pair()
      .Package("Child").In("A").Done()
      .Depends("B", "Child", allowCycle: true);

    Should.Throw<InvalidOperationException>(static () => Start().Depends("A", "B").Build())
      .Message.ShouldContain("PK005");
    Should.Throw<InvalidOperationException>(static () => Start().Import("A", "B").Depends("A", "B", allowCycle: true).Build())
      .Message.ShouldContain("PK005");
    Should.NotThrow(static () => Start().Depends("A", "B", allowCycle: true).Build());
    await Task.CompletedTask;
  }
}
