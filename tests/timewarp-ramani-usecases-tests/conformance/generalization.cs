#region Purpose
// Failing input for generalization cycles (UC006) and generalizations across kinds (UC007).
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Uml;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class Generalization_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Generalization_Given_>();

  public static async Task ActorGeneralizationCycle_Should_FailUc006()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start()
        .Actor("admin")
        .Generalize("user", "admin")
        .Generalize("admin", "user")
        .Build()
    );

    exception.Message.ShouldBe("UC006: 'user' generalizes itself: user -> admin -> user.");
    await Task.CompletedTask;
  }

  public static async Task UseCaseSelfGeneralization_Should_FailUc006()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Generalize("a", "a").Build()
    );

    exception.Message.ShouldBe("UC006: 'a' generalizes itself: a -> a.");
    await Task.CompletedTask;
  }

  public static async Task ActorToUseCase_Should_FailUc007()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Generalize("user", "a").Build()
    );

    exception.Message.ShouldBe("UC007: Generalization 'user' to 'a' joins an actor to a use case. It joins two actors or two use cases.");
    await Task.CompletedTask;
  }

  public static async Task UseCaseToActor_Should_FailUc007()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Generalize("b", "user").Build()
    );

    exception.Message.ShouldStartWith("UC007");
    exception.Message.ShouldContain("joins a use case to an actor");
    await Task.CompletedTask;
  }

  public static async Task UseCaseToUseCase_Should_Build()
  {
    UseCaseModelDefinition definition = SampleModel.Start().Generalize("b", "a").Build();

    Generalization generalization = definition.Generalizations.ShouldHaveSingleItem();
    generalization.Specific.ShouldBe("b");
    generalization.General.ShouldBe("a");
    definition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
