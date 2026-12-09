#region Purpose
// Failing input for a relationship that names its own package (PK004).
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class SelfDependency_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SelfDependency_Given_>();

  public static async Task DependencyOnItself_Should_FailPk004()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "A", allowCycle: true).Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK004");
    invalidOperationException.Message.ShouldContain("names its own package");
    await Task.CompletedTask;
  }

  public static async Task ImportOfItself_Should_FailPk004()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("A", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK004");
    invalidOperationException.Message.ShouldContain("Package import 'A' of 'A'");
    await Task.CompletedTask;
  }

  public static async Task MergeOfItself_Should_FailPk004()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Merge("B", "B").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK004");
    invalidOperationException.Message.ShouldContain("Package merge of 'B' into 'B'");
    await Task.CompletedTask;
  }
}
