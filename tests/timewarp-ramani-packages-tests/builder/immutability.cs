#region Purpose
// A built definition does not share the builder's lists, and a finished package rejects later calls.
#endregion

using TimeWarp.Ramani.Packages;

namespace TimeWarp.Ramani.Packages.Tests;

[TestTag("Builder")]
public class Immutability_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Immutability_Given_>();

  public static async Task MutationAfterBuild_Should_LeaveTheDefinitionUnchanged()
  {
    PackageModelBuilder packageModelBuilder = SampleModel.Pair("frozen");
    PackageModelDefinition packageModelDefinition = packageModelBuilder.Build();

    packageModelBuilder.Package("Late").BoundTo("Late").Done().Depends("A", "B").Import("A", "B").Merge("A", "B").IsolateChildren("A");

    packageModelDefinition.Packages.Count.ShouldBe(2);
    packageModelDefinition.Dependencies.ShouldBeEmpty();
    packageModelDefinition.Imports.ShouldBeEmpty();
    packageModelDefinition.Merges.ShouldBeEmpty();
    packageModelDefinition.IsolatedParents.ShouldBeEmpty();
    packageModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CallAfterDone_Should_Throw()
  {
    PackageModelBuilder packageModelBuilder = PackageModel.Named("closed");
    PackageBuilder packageBuilder = packageModelBuilder.Package("A");
    packageBuilder.BoundTo("A").Done();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => packageBuilder.In("Parent"));
    Should.Throw<InvalidOperationException>(() => packageBuilder.BoundTo("Late"));
    Should.Throw<InvalidOperationException>(() => packageBuilder.Done());

    invalidOperationException.Message.ShouldContain("already complete");
    PackageModelDefinition packageModelDefinition = packageModelBuilder.Build();
    packageModelDefinition.Packages.ShouldHaveSingleItem().BoundName.ShouldBe("A");
    await Task.CompletedTask;
  }
}
