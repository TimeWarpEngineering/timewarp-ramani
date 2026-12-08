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
    UseCaseModelBuilder useCaseModelBuilder = SampleModel.Start("frozen");
    UseCaseModelDefinition useCaseModelDefinition = useCaseModelBuilder.Build();

    useCaseModelBuilder.Actor("late").UseCase("c").Done().Associate("late", "c").Include("a", "b").Generalize("late", "user");

    useCaseModelDefinition.Actors.Count.ShouldBe(1);
    useCaseModelDefinition.UseCases.Count.ShouldBe(2);
    useCaseModelDefinition.Associations.Count.ShouldBe(2);
    useCaseModelDefinition.Includes.ShouldBeEmpty();
    useCaseModelDefinition.Generalizations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CallAfterDone_Should_Throw()
  {
    UseCaseModelBuilder useCaseModelBuilder = UseCaseModel.Named("closed").Actor("user");
    UseCaseBuilder useCaseBuilder = useCaseModelBuilder.UseCase("a");
    useCaseBuilder.ExtensionPoint("kept").Done();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => useCaseBuilder.ExtensionPoint("late"));
    Should.Throw<InvalidOperationException>(() => useCaseBuilder.In("app"));
    Should.Throw<InvalidOperationException>(() => useCaseBuilder.Done());

    invalidOperationException.Message.ShouldContain("already complete");
    UseCaseModelDefinition useCaseModelDefinition = useCaseModelBuilder.Associate("user", "a").Build();
    useCaseModelDefinition.UseCases.ShouldHaveSingleItem().ExtensionPoints.ShouldHaveSingleItem().Name.ShouldBe("kept");
    await Task.CompletedTask;
  }
}
