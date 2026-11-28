#region Purpose
// The ledger model renders to an SVG use case diagram through PeleRenderer.RenderUseCase.
#endregion

using TimeWarp.Pele;
using TimeWarp.Ramani.UseCases.Examples;
using TimeWarp.Ramani.UseCases.Pele;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Pele")]
public class LedgerDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerDiagram_Given_>();

  public static async Task Render_Should_DrawTheLedgerUseCases()
  {
    RenderResult result = RamaniUseCaseDiagram.Render(LedgerUseCases.Definition());

    result.Svg.ShouldContain("<svg");
    result.Svg.ShouldContain("Bookkeeper");
    result.Svg.ShouldContain("Read-only user");
    result.Svg.ShouldContain("Auditor");
    result.Svg.ShouldContain("Post Journal Entry");
    result.Svg.ShouldContain("Reverse Entry");
    result.Svg.ShouldContain("Close Period");
    result.Svg.ShouldContain("View Ledger");
    result.Svg.ShouldContain("pele-node pele-actor");
    result.Svg.ShouldContain("data-id=\"Bookkeeper\"");
    result.Svg.ShouldContain("pele-node pele-usecase");
    result.Svg.ShouldContain("data-id=\"PostJournalEntry\"");
    result.Svg.ShouldContain("pele-cluster pele-boundary");
    result.Svg.ShouldContain("data-id=\"Ledger\"");
    result.Svg.ShouldContain("pele-edge pele-association");
    result.Svg.ShouldContain("data-id=\"edge-0\"");
    result.Svg.ShouldContain("pele-edge pele-include");
    result.Svg.ShouldContain("pele-edge pele-extend");
    result.Svg.ShouldContain("pele-edge pele-generalization");
    result.Svg.ShouldContain("«include»");
    result.Svg.ShouldContain("«extend»");
    result.Svg.ShouldContain("extension points: period");
    result.Svg.ShouldContain("period closed");
    result.Svg.ShouldContain("condition: {period end");
    result.Svg.ShouldContain(RamaniUseCaseDiagram.FontFamily);
    result.Width.ShouldBeGreaterThan(0);
    result.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task RenderOptions_Should_KeepTheFontPinWhenAnotherOptionIsSet()
  {
    RenderOptions pinned = RamaniUseCaseDiagram.PinFont(new RenderOptions { Monospace = ["members"], FontSize = 20 });
    pinned.FontFamily.ShouldBe(RamaniUseCaseDiagram.FontFamily);
    pinned.Monospace.ShouldBe(["members"]);
    pinned.FontSize.ShouldBe(20);

    RenderResult plain = RamaniUseCaseDiagram.Render(LedgerUseCases.Definition());
    RenderResult sized = RamaniUseCaseDiagram.Render
    (
      LedgerUseCases.Definition(),
      renderOptions: new RenderOptions { FontSize = 20 }
    );

    sized.Svg.ShouldContain(RamaniUseCaseDiagram.FontFamily);
    sized.Svg.ShouldNotBe(plain.Svg);
    await Task.CompletedTask;
  }
}
