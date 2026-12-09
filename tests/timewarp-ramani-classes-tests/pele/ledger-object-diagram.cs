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
    RenderResult renderResult = RamaniObjectDiagram.Render(LedgerObjects.Balanced());

    renderResult.Svg.ShouldContain("<svg");
    renderResult.Svg.ShouldContain("je-1 : JournalEntry");
    renderResult.Svg.ShouldContain("Open the books");
    renderResult.Svg.ShouldContain("2026-11-06");
    renderResult.Svg.ShouldContain("eur-100");
    renderResult.Svg.ShouldContain("«composition» Lines — Entry");
    renderResult.Svg.ShouldContain("«aggregation» Accounts");
    renderResult.Svg.ShouldContain("ledger objects");
    renderResult.Svg.ShouldContain(RamaniClassDiagram.FontFamily);
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);
    await Task.CompletedTask;
  }

  public static async Task InstanceNames_Should_UseSuffixedIds()
  {
    StateDb stateDb = RamaniObjectDiagram.ToStateDb(LedgerObjects.Balanced(), new ObjectDiagramOptions { ShowTitle = false });

    stateDb.StatesOrderedDictionary.ContainsKey("je-1").ShouldBeFalse();
    stateDb.StatesOrderedDictionary.ContainsKey("je_1_c").ShouldBeTrue();
    stateDb.StatesOrderedDictionary.ContainsKey("cash").ShouldBeTrue();
    await Task.CompletedTask;
  }
}
