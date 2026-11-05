#region Purpose
// The ledger model renders to an SVG class diagram through Pele.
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
    result.Svg.ShouldContain("composition");
    result.Svg.ShouldContain("aggregation");
    result.Svg.ShouldContain("generalization");
    result.Svg.ShouldContain("DebitsEqualCredits");
    result.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    result.Width.ShouldBeGreaterThan(0);
    result.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }
}
