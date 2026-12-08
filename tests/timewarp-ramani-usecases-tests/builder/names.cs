#region Purpose
// The builder refuses names Mermaid cannot use as ids, and a name declared twice.
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Builder")]
public class Names_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Names_Given_>();

  public static async Task NameWithSpace_Should_Throw()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").Actor("Book keeper"));

    argumentException.Message.ShouldContain("not an identifier");
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").UseCase("1st"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").Subject("a-b"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").UseCase("a").ExtensionPoint("x y"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named(string.Empty));
    await Task.CompletedTask;
  }

  public static async Task NameThatIsADiagramKeyword_Should_Throw()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").Actor("end"));

    argumentException.Message.ShouldContain("usecase-beta keyword");
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").UseCase("note"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").Subject("class"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").Actor("include"));
    Should.Throw<ArgumentException>(static () => UseCaseModel.Named("m").UseCase("Extend"));
    UseCaseModel.Named("m").Actor("End").UseCase("Note").Done().Associate("End", "Note").Build().Actors.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  public static async Task NameDeclaredTwiceAcrossKinds_Should_Throw()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => UseCaseModel.Named("m").Actor("Ledger").Subject("Ledger")
    );

    invalidOperationException.Message.ShouldContain("'Ledger' is already declared");
    Should.Throw<InvalidOperationException>(static () => UseCaseModel.Named("m").Subject("s").UseCase("s"));
    Should.Throw<InvalidOperationException>(static () => UseCaseModel.Named("m").UseCase("a").ExtensionPoint("p").ExtensionPoint("p"));
    Should.Throw<InvalidOperationException>(static () => UseCaseModel.Named("m").Subject("s").UseCase("a").In("s").In("s"));
    await Task.CompletedTask;
  }

  public static async Task LabelWithSpaces_Should_KeepTheLabel()
  {
    UseCaseModelDefinition useCaseModelDefinition = UseCaseModel.Named("m")
      .Actor("clerk", "Desk clerk")
      .UseCase("file", "File a report").ExtensionPoint("late", "after hours").Done()
      .Associate("clerk", "file")
      .Build();

    useCaseModelDefinition.Actors.ShouldHaveSingleItem().Label.ShouldBe("Desk clerk");
    useCaseModelDefinition.UseCases.ShouldHaveSingleItem().Label.ShouldBe("File a report");
    useCaseModelDefinition.UseCases[0].ExtensionPoints.ShouldHaveSingleItem().Label.ShouldBe("after hours");
    await Task.CompletedTask;
  }
}
