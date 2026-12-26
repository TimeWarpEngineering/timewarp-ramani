#region Purpose
// Failing input for names that do not resolve (PK001).
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class References_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<References_Given_>();

  public static async Task TwoUnknownSuppliers_Should_ReportBothErrorsOnSeparateLines()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "Missing").Depends("B", "Absent").Build()
    );

    string[] lines = invalidOperationException.Message.Split(Environment.NewLine);
    lines.Length.ShouldBe(2);
    lines[0].ShouldContain("'Missing'");
    lines[1].ShouldContain("'Absent'");
    await Task.CompletedTask;
  }

  public static async Task UnknownParent_Should_FailPk001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m").Package("Orders").In("Features").BoundTo("Orders").Done().Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK001");
    invalidOperationException.Message.ShouldContain("parent 'Features'");
    await Task.CompletedTask;
  }

  public static async Task UnknownDependencyEnd_Should_FailPk001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Depends("A", "Missing").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK001");
    invalidOperationException.Message.ShouldContain("'Missing', which is not a declared package");
    await Task.CompletedTask;
  }

  public static async Task UnknownImport_Should_FailPk001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Import("Ghost", "A").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK001");
    invalidOperationException.Message.ShouldContain("'Ghost', which is not a declared package");
    await Task.CompletedTask;
  }

  public static async Task UnknownMerge_Should_FailPk001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().Merge("A", "DevCli").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK001");
    invalidOperationException.Message.ShouldContain("'DevCli', which is not a declared package");
    await Task.CompletedTask;
  }

  public static async Task UnknownIsolatedParent_Should_FailPk001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Pair().IsolateChildren("Features").Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK001");
    invalidOperationException.Message.ShouldContain("IsolateChildren names 'Features'");
    await Task.CompletedTask;
  }
}
