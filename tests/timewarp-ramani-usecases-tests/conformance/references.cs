#region Purpose
// Failing input for relationship ends and subjects that do not resolve (UC001).
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class References_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<References_Given_>();

  public static async Task AssociationToUnknownActor_Should_FailUc001()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Associate("ghost", "a").Build()
    );

    exception.Message.ShouldStartWith("UC001");
    exception.Message.ShouldContain("'ghost', which is not a declared actor");
    await Task.CompletedTask;
  }

  public static async Task AssociationFromUseCaseToUseCase_Should_FailUc001()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Associate("a", "b").Build()
    );

    exception.Message.ShouldStartWith("UC001");
    exception.Message.ShouldContain("'a', which is not a declared actor");
    await Task.CompletedTask;
  }

  public static async Task IncludeOfAnActor_Should_FailUc001()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Include("a", "user").Build()
    );

    exception.Message.ShouldStartWith("UC001");
    exception.Message.ShouldContain("'user', which is not a declared use case");
    await Task.CompletedTask;
  }

  public static async Task UseCaseInUnknownSubject_Should_FailUc001()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().UseCase("c").In("nowhere").Done().Associate("user", "c").Build()
    );

    exception.Message.ShouldStartWith("UC001");
    exception.Message.ShouldContain("subject 'nowhere'");
    await Task.CompletedTask;
  }

  public static async Task GeneralizationToASubject_Should_FailUc001()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Generalize("user", "app").Build()
    );

    exception.Message.ShouldStartWith("UC001");
    exception.Message.ShouldContain("'app', which is not a declared actor or use case");
    await Task.CompletedTask;
  }
}
