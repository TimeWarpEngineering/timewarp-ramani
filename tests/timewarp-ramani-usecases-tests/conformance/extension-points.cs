#region Purpose
// Failing input for an extend that names a missing extension point, or none (UC003).
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Uml;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class ExtensionPoints_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExtensionPoints_Given_>();

  public static async Task ExtendAtUndeclaredPoint_Should_FailUc003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Extend("b", "a", "missing").Build()
    );

    invalidOperationException.Message.ShouldBe("UC003: Extend 'b' of 'a' names extension point 'missing', which 'a' does not declare.");
    await Task.CompletedTask;
  }

  public static async Task ExtendOfUseCaseWithoutPoints_Should_FailUc003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Extend("a", "b", "hook").Build()
    );

    invalidOperationException.Message.ShouldStartWith("UC003");
    invalidOperationException.Message.ShouldContain("'b' does not declare");
    await Task.CompletedTask;
  }

  public static async Task ExtendWithNoPoints_Should_FailUc003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start().Extend("b", "a", Array.Empty<string>()).Build()
    );

    invalidOperationException.Message.ShouldBe("UC003: Extend 'b' of 'a' names no extension point.");
    await Task.CompletedTask;
  }

  public static async Task ExtendAtDeclaredPoint_Should_Build()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start().Extend("b", "a", "hook", "ready").Build();

    Extend extend = useCaseModelDefinition.Extends.ShouldHaveSingleItem();
    extend.ExtensionPoints.ShouldBe(["hook"]);
    extend.Condition.ShouldBe("ready");
    useCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
