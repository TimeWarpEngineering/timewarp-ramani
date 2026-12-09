#region Purpose
// The ledger model renders to an SVG class diagram through PeleRenderer.RenderClass.
#endregion

using TimeWarp.Pele;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class LedgerDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerDiagram_Given_>();

  public static async Task Render_Should_DrawTheJournalEntryAggregate()
  {
    RenderResult renderResult = RamaniClassDiagram.Render(LedgerModel.Definition());

    renderResult.Svg.ShouldContain("<svg");
    renderResult.Svg.ShouldContain("JournalEntry");
    renderResult.Svg.ShouldContain("JournalLine");
    renderResult.Svg.ShouldContain("<g class=\"pele-node pele-class\" data-id=\"JournalEntry\"");
    renderResult.Svg.ShouldContain("«abstract»");
    renderResult.Svg.ShouldContain("«enumeration»");
    renderResult.Svg.ShouldContain("Lines : JournalLine [1..*]");
    renderResult.Svg.ShouldContain("inv DebitsEqualCredits");
    renderResult.Svg.ShouldContain("data-id=\"id_JournalEntry_JournalLine_3\"");
    renderResult.Svg.ShouldContain(">Lines 1..*</text>");
    renderResult.Svg.ShouldContain(">Entry 1</text>");
    renderResult.Svg.ShouldContain("class=\"pele-marker\"");
    renderResult.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task RenderOptions_Should_KeepMonospaceWhenTheFontIsPinned()
  {
    RenderResult plainRenderResult = RamaniClassDiagram.Render(LedgerModel.Definition());
    RenderResult monoRenderResult = RamaniClassDiagram.Render(LedgerModel.Definition(), renderOptions: new RenderOptions { Monospace = ["members"] });

    monoRenderResult.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    monoRenderResult.Svg.ShouldNotBe(plainRenderResult.Svg);
    await Task.CompletedTask;
  }
}
