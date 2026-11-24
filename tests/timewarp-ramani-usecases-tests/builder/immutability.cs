#region Purpose
// A built definition does not share the builder's lists, and a finished use case rejects later calls.
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Builder")]
public class Immutability_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Immutability_Given_>();

  public static async Task MutationAfterBuild_Should_LeaveTheDefinitionUnchanged()
  {
    UseCaseModelBuilder builder = SampleModel.Start("frozen");
    UseCaseModelDefinition definition = builder.Build();

    builder.Actor("late").UseCase("c").Done().Associate("late", "c").Include("a", "b").Generalize("late", "user");

    definition.Actors.Count.ShouldBe(1);
    definition.UseCases.Count.ShouldBe(2);
    definition.Associations.Count.ShouldBe(2);
    definition.Includes.ShouldBeEmpty();
    definition.Generalizations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CallAfterDone_Should_Throw()
  {
    UseCaseModelBuilder model = UseCaseModel.Named("closed").Actor("user");
    UseCaseBuilder useCase = model.UseCase("a");
    useCase.ExtensionPoint("kept").Done();

    InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => useCase.ExtensionPoint("late"));
    Should.Throw<InvalidOperationException>(() => useCase.In("app"));
    Should.Throw<InvalidOperationException>(() => useCase.Done());

    exception.Message.ShouldContain("already complete");
    UseCaseModelDefinition definition = model.Associate("user", "a").Build();
    definition.UseCases.ShouldHaveSingleItem().ExtensionPoints.ShouldHaveSingleItem().Name.ShouldBe("kept");
    await Task.CompletedTask;
  }
}
