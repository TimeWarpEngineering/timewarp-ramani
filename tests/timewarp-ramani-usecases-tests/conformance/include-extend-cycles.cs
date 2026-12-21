#region Purpose
// Failing input for include and extend cycles (UC002).
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Uml;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class IncludeExtendCycles_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<IncludeExtendCycles_Given_>();

  public static async Task IncludeCycle_Should_FailUc002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Include("a", "b").Include("b", "a").Build()
    );

    invalidOperationException.Message.ShouldBe("UC002: Use case 'a' reaches itself through include and extend: a -> b -> a.");
    await Task.CompletedTask;
  }

  public static async Task SelfInclude_Should_FailUc002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Include("b", "b").Build()
    );

    invalidOperationException.Message.ShouldBe("UC002: Use case 'b' reaches itself through include and extend: b -> b.");
    await Task.CompletedTask;
  }

  public static async Task CycleThroughIncludeAndExtend_Should_FailUc002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Include("a", "b").Extend("b", "a", "hook").Build()
    );

    invalidOperationException.Message.ShouldBe("UC002: Use case 'a' reaches itself through include and extend: a -> b -> a.");
    await Task.CompletedTask;
  }

  public static async Task CycleReportedOnce_Should_ListOneDiagnostic()
  {
    UseCaseModelDefinition draftUseCaseModelDefinition = new
    (
      "loop",
      [],
      [],
      [new UseCase("a", "a", [], []), new UseCase("b", "b", [], []), new UseCase("c", "c", [], [])],
      [],
      [new Include("a", "b"), new Include("b", "c"), new Include("c", "a")],
      [],
      [],
      []
    );

    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draftUseCaseModelDefinition);

    diagnostics.Where(static conformanceDiagnostic => conformanceDiagnostic.Id == "UC002").ShouldHaveSingleItem()
      .Message.ShouldContain("a -> b -> c -> a");
    await Task.CompletedTask;
  }

  public static async Task DiamondInclude_Should_Build()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start()
      .UseCase("c").In("app").Done()
      .Include("a", "b")
      .Include("a", "c")
      .Include("b", "c")
      .Build();

    useCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
