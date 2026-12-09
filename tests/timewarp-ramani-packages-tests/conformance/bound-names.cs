#region Purpose
// Failing input for a bound name declared twice (PK003).
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Conformance")]
public class BoundNames_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BoundNames_Given_>();

  public static async Task BoundNameDeclaredTwice_Should_FailPk003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m")
        .Package("Domain").BoundTo("App.Domain").Done()
        .Package("Application").BoundTo("App.Domain").Done()
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK003");
    invalidOperationException.Message.ShouldContain("'App.Domain' is declared on 'Domain' and 'Application'");
    await Task.CompletedTask;
  }

  public static async Task MergeOfADistinctBoundName_Should_Build()
  {
    PackageModelDefinition packageModelDefinition = PackageModel.Named("m")
      .Package("Host").BoundTo("App.Host").Done()
      .Package("DevCli").BoundTo("App.DevCli").Done()
      .Merge("Host", "DevCli")
      .Build();

    packageModelDefinition.Merges.ShouldHaveSingleItem().MergedPackage.ShouldBe("DevCli");
    await Task.CompletedTask;
  }

  public static async Task SameBoundNameOnAMerge_Should_FailPk003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => PackageModel.Named("m")
        .Package("Host").BoundTo("App.Shared").Done()
        .Package("DevCli").BoundTo("App.Shared").Done()
        .Merge("Host", "DevCli")
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("PK003");
    await Task.CompletedTask;
  }
}
