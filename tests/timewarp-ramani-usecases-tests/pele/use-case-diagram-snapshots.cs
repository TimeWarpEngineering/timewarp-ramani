#region Purpose
// A snapshot of the use case diagram PeleRenderer.RenderUseCase draws for the ledger model, with the model dump.
#endregion
#region Design
// The ledger covers actors, one system boundary, associations, an include, a conditional extend and an
// actor generalization. It is drawn with the default options (title, LR, Arial).
#endregion

using TimeWarp.Pele.Diagrams.UseCase;
using TimeWarp.Ramani.UseCases.Examples;
using TimeWarp.Ramani.UseCases.Pele;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Pele")]
public class UseCaseDiagramSnapshots_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UseCaseDiagramSnapshots_Given_>();

  public static async Task Ledger_Should_MatchTheSnapshots()
  {
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel = RamaniUseCaseDiagram.ToUseCaseModel(LedgerUseCases.Definition());
    await UseCaseSnapshots.Match(UseCaseSnapshots.Dump(useCaseModel), "ledger-use-cases.model", "txt");
    await UseCaseSnapshots.Match(RamaniUseCaseDiagram.Render(LedgerUseCases.Definition()).Svg + "\n", "ledger-use-cases", "svg");
  }
}
