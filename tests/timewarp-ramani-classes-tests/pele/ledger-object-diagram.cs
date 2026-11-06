#region Purpose
// The balanced ledger object model renders to an SVG object diagram through Pele.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.State;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class LedgerObjectDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerObjectDiagram_Given_>();

  public static async Task Render_Should_DrawTheSampleJournalEntry()
  {
    RenderResult result = RamaniObjectDiagram.Render(LedgerObjects.Balanced());

    result.Svg.ShouldContain("<svg");
    result.Svg.ShouldContain("je-1 : JournalEntry");
    result.Svg.ShouldContain("Open the books");
    result.Svg.ShouldContain("2026-11-06");
    result.Svg.ShouldContain("eur-100");
    result.Svg.ShouldContain("«composition» Lines — Entry");
    result.Svg.ShouldContain("«aggregation» Accounts");
    result.Svg.ShouldContain("ledger objects");
    result.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    result.Width.ShouldBeGreaterThan(0);
    result.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task InstanceNames_Should_UseSuffixedIds()
  {
    StateDb db = RamaniObjectDiagram.ToStateDb(LedgerObjects.Balanced(), new ObjectDiagramOptions { ShowTitle = false });

    db.States.ContainsKey("je-1").ShouldBeFalse();
    db.States.ContainsKey("je_1_c").ShouldBeTrue();
    db.States.ContainsKey("cash").ShouldBeTrue();
    await Task.CompletedTask;
  }
}
