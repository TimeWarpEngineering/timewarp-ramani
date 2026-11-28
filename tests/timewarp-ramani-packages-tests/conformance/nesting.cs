#region Purpose
// Failing input for a parent cycle (PK002).
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class Nesting_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Nesting_Given_>();

  public static async Task ParentCycle_Should_FailPk002()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m")
        .Package("A").In("B").Done()
        .Package("B").In("A").Done()
        .Build()
    );

    exception.Message.ShouldStartWith("PK002");
    exception.Message.ShouldContain("A -> B -> A");
    await Task.CompletedTask;
  }

  public static async Task PackageNestedInItself_Should_FailPk002()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m").Package("A").In("A").Done().Build()
    );

    exception.Message.ShouldStartWith("PK002");
    exception.Message.ShouldContain("A -> A");
    await Task.CompletedTask;
  }
}
