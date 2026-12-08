#region Purpose
// Warning input for a use case that no actor, include, or extend reaches (UC008).
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class Reach_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Reach_Given_>();

  public static async Task OrphanUseCase_Should_WarnUc008()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start().UseCase("orphan").In("app").Done().Build();

    ConformanceDiagnostic conformanceDiagnostic = useCaseModelDefinition.Diagnostics.ShouldHaveSingleItem();
    conformanceDiagnostic.Id.ShouldBe("UC008");
    conformanceDiagnostic.ConformanceSeverity.ShouldBe(ConformanceSeverity.Warning);
    conformanceDiagnostic.Message.ShouldBe("UC008: Use case 'orphan' has no associated actor, and no include or extend reaches it.");
    await Task.CompletedTask;
  }

  public static async Task IncludingCaseWithoutActor_Should_WarnUc008()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start()
      .UseCase("caller").Done()
      .Include("caller", "a")
      .Build();

    useCaseModelDefinition.Diagnostics.ShouldHaveSingleItem().Message.ShouldContain("'caller'");
    await Task.CompletedTask;
  }

  public static async Task ReachedUseCases_Should_NotWarn()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start()
      .UseCase("included").Done()
      .UseCase("extension").Done()
      .UseCase("special").Done()
      .Include("a", "included")
      .Extend("extension", "a", "hook")
      .Generalize("special", "a")
      .Build();

    useCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
