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
    RenderResult result = RamaniClassDiagram.Render(LedgerModel.Definition());

    result.Svg.ShouldContain("<svg");
    result.Svg.ShouldContain("JournalEntry");
    result.Svg.ShouldContain("JournalLine");
    result.Svg.ShouldContain("<g class=\"pele-node pele-class\" data-id=\"JournalEntry\"");
    result.Svg.ShouldContain("«abstract»");
    result.Svg.ShouldContain("«enumeration»");
    result.Svg.ShouldContain("Lines : JournalLine [1..*]");
    result.Svg.ShouldContain("inv DebitsEqualCredits");
    result.Svg.ShouldContain("data-id=\"id_JournalEntry_JournalLine_3\"");
    result.Svg.ShouldContain(">Lines 1..*</text>");
    result.Svg.ShouldContain(">Entry 1</text>");
    result.Svg.ShouldContain("class=\"pele-marker\"");
    result.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    result.Width.ShouldBeGreaterThan(0);
    result.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task RenderOptions_Should_KeepMonospaceWhenTheFontIsPinned()
  {
    RenderResult plain = RamaniClassDiagram.Render(LedgerModel.Definition());
    RenderResult mono = RamaniClassDiagram.Render(LedgerModel.Definition(), renderOptions: new RenderOptions { Monospace = ["members"] });

    mono.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    mono.Svg.ShouldNotBe(plain.Svg);
    await Task.CompletedTask;
  }
}
