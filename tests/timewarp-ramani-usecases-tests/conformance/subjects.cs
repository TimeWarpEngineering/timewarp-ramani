#region Purpose
// Failing input for a use case with two subjects (UC004) and an actor that is its own subject (UC005).
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Uml;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Conformance")]
public class Subjects_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Subjects_Given_>();

  public static async Task UseCaseInTwoSubjects_Should_FailUc004()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => SampleModel.Start()
        .Subject("other")
        .UseCase("c").In("app").In("other").Done()
        .Associate("user", "c")
        .Build()
    );

    invalidOperationException.Message.ShouldBe("UC004: Use case 'c' belongs to 2 subjects (app, other). A use case belongs to at most one.");
    await Task.CompletedTask;
  }

  public static async Task ActorIsSubjectOfItsUseCase_Should_FailUc005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => UseCaseModel.Named("self")
        .Actor("clerk")
        .Subject("desk", classifier: "clerk")
        .UseCase("file").In("desk").Done()
        .Associate("clerk", "file")
        .Build()
    );

    invalidOperationException.Message.ShouldBe("UC005: Actor 'clerk' is associated with use case 'file' and is also its subject 'desk'.");
    await Task.CompletedTask;
  }

  public static async Task SubjectNamingAnotherClassifier_Should_Build()
  {
    UseCaseModelDefinition useCaseModelDefinition = UseCaseModel.Named("desk")
      .Actor("clerk")
      .Subject("desk", "Front desk", classifier: "Desk")
      .UseCase("file").In("desk").Done()
      .Associate("clerk", "file")
      .Build();

    Subject subject = useCaseModelDefinition.Subjects.ShouldHaveSingleItem();
    subject.Classifier.ShouldBe("Desk");
    subject.Label.ShouldBe("Front desk");
    useCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
