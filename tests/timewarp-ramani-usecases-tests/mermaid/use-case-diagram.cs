#region Purpose
// usecase-beta text for the ledger model, and the escaping of labels.
#endregion
#region Design
// The ledger text is compared with fixtures/ledger.mmd. The small cases pin one emitter rule each
// with an inline expected string.
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Examples;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Mermaid")]
public class UseCaseDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UseCaseDiagram_Given_>();

  public static async Task Ledger_Should_MatchTheFixture()
  {
    await TextFixture.Match(UseCaseDiagram.Emit(LedgerUseCases.Definition()), "ledger");
  }

  public static async Task LabelWithQuoteHashAndBacktick_Should_UseEntityCodes()
  {
    UseCaseModelDefinition useCaseModelDefinition = UseCaseModel.Named("odd\nname")
      .Actor("clerk", "The \"clerk\"")
      .Subject("desk", "Desk #1")
      .UseCase("file", "`File`\nnow").In("desk").Done()
      .Associate("clerk", "file")
      .Build();

    UseCaseDiagram.Emit(useCaseModelDefinition).ShouldBe
    (
      "usecase-beta\n"
      + "%% odd name\n"
      + "actor clerk(\"The #quot;clerk#quot;\")\n"
      + "systemBoundary desk[\"Desk #35;1\"]\n"
      + "  file(\"#96;File#96; now\")\n"
      + "end\n"
      + "clerk --> file\n"
    );
    await Task.CompletedTask;
  }

  public static async Task UseCaseOutsideEverySubject_Should_FollowTheBoundaries()
  {
    UseCaseModelDefinition useCaseModelDefinition = UseCaseModel.Named("loose")
      .Actor("user")
      .UseCase("free").Done()
      .UseCase("general").Done()
      .Associate("user", "general")
      .Generalize("free", "general")
      .Build();

    UseCaseDiagram.Emit(useCaseModelDefinition).ShouldBe
    (
      "usecase-beta\n"
      + "%% loose\n"
      + "actor user\n"
      + "free(\"free\")\n"
      + "general(\"general\")\n"
      + "user --> general\n"
      + "free --|> general\n"
    );
    await Task.CompletedTask;
  }

  public static async Task UnconditionalExtend_Should_WriteNoConditionNote()
  {
    UseCaseModelDefinition useCaseModelDefinition = SampleModel.Start().Extend("b", "a", "hook").Build();

    string text = UseCaseDiagram.Emit(useCaseModelDefinition);

    text.ShouldContain("b ..> : extend a\n");
    text.ShouldContain("note for a \"extension points: hook\"\n");
    text.ShouldNotContain("note for b");
    await Task.CompletedTask;
  }
}
