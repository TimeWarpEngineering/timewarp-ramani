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
    PackageModelBuilder builder = SampleModel.Pair("frozen");
    PackageModelDefinition definition = builder.Build();

    builder.Package("Late").BoundTo("Late").Done().Depends("A", "B").Import("A", "B").Merge("A", "B").IsolateChildren("A");

    definition.Packages.Count.ShouldBe(2);
    definition.Dependencies.ShouldBeEmpty();
    definition.Imports.ShouldBeEmpty();
    definition.Merges.ShouldBeEmpty();
    definition.IsolatedParents.ShouldBeEmpty();
    definition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CallAfterDone_Should_Throw()
  {
    PackageModelBuilder model = PackageModel.Named("closed");
    PackageBuilder package = model.Package("A");
    package.BoundTo("A").Done();

    InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => package.In("Parent"));
    Should.Throw<InvalidOperationException>(() => package.BoundTo("Late"));
    Should.Throw<InvalidOperationException>(() => package.Done());

    exception.Message.ShouldContain("already complete");
    PackageModelDefinition definition = model.Build();
    definition.Packages.ShouldHaveSingleItem().BoundName.ShouldBe("A");
    await Task.CompletedTask;
  }
}
