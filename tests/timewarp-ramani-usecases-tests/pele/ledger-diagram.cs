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
    RenderResult renderResult = RamaniUseCaseDiagram.Render(LedgerUseCases.Definition());

    renderResult.Svg.ShouldContain("<svg");
    renderResult.Svg.ShouldContain("Bookkeeper");
    renderResult.Svg.ShouldContain("Read-only user");
    renderResult.Svg.ShouldContain("Auditor");
    renderResult.Svg.ShouldContain("Post Journal Entry");
    renderResult.Svg.ShouldContain("Reverse Entry");
    renderResult.Svg.ShouldContain("Close Period");
    renderResult.Svg.ShouldContain("View Ledger");
    renderResult.Svg.ShouldContain("pele-node pele-actor");
    renderResult.Svg.ShouldContain("data-id=\"Bookkeeper\"");
    renderResult.Svg.ShouldContain("pele-node pele-usecase");
    renderResult.Svg.ShouldContain("data-id=\"PostJournalEntry\"");
    renderResult.Svg.ShouldContain("pele-cluster pele-boundary");
    renderResult.Svg.ShouldContain("data-id=\"Ledger\"");
    renderResult.Svg.ShouldContain("pele-edge pele-association");
    renderResult.Svg.ShouldContain("data-id=\"edge-0\"");
    renderResult.Svg.ShouldContain("pele-edge pele-include");
    renderResult.Svg.ShouldContain("pele-edge pele-extend");
    renderResult.Svg.ShouldContain("pele-edge pele-generalization");
    renderResult.Svg.ShouldContain("«include»");
    renderResult.Svg.ShouldContain("«extend»");
    renderResult.Svg.ShouldContain("extension points: period");
    renderResult.Svg.ShouldContain("period closed");
    renderResult.Svg.ShouldContain("condition: {period end");
    renderResult.Svg.ShouldContain(RamaniUseCaseDiagram.FontFamily);
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task RenderOptions_Should_KeepTheFontPinWhenAnotherOptionIsSet()
  {
    RenderOptions pinnedRenderOptions = RamaniUseCaseDiagram.PinFont(new RenderOptions { Monospace = ["members"], FontSize = 20 });
    pinnedRenderOptions.FontFamily.ShouldBe(RamaniUseCaseDiagram.FontFamily);
    pinnedRenderOptions.Monospace.ShouldBe(["members"]);
    pinnedRenderOptions.FontSize.ShouldBe(20);

    RenderResult plainRenderResult = RamaniUseCaseDiagram.Render(LedgerUseCases.Definition());
    RenderResult sizedRenderResult = RamaniUseCaseDiagram.Render
    (
      LedgerUseCases.Definition(),
      renderOptions: new RenderOptions { FontSize = 20 }
    );

    sizedRenderResult.Svg.ShouldContain(RamaniUseCaseDiagram.FontFamily);
    sizedRenderResult.Svg.ShouldNotBe(plainRenderResult.Svg);
    await Task.CompletedTask;
  }
}
