#region Purpose
// Snapshots of the class diagram PeleRenderer.RenderClass draws for the example models, with the ClassDb dump.
#endregion
#region Design
// The ledger covers enumerations, an abstract class, generalizations, a composition, an aggregation, plain
// associations and constrained operations. The roster adds multi-valued and optional attributes, a
// self-composition and a one-to-one pair. Both are drawn with the default options (title, LR, Arial).
#endregion

using TimeWarp.Pele.Diagrams.Class;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Examples.Roster;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class ClassDiagramSnapshots_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassDiagramSnapshots_Given_>();

  public static async Task Ledger_Should_MatchTheSnapshots() =>
    await MatchBoth(LedgerModel.Definition(), "ledger-model");

  public static async Task Roster_Should_MatchTheSnapshots() =>
    await MatchBoth(RosterModel.Definition(), "roster-model");

  private static async Task MatchBoth(ClassModelDefinition classModelDefinition, string name)
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(classModelDefinition);
    await ClassSnapshots.Match(ClassSnapshots.Dump(classDb), name + ".classes", "txt");
    await ClassSnapshots.Match(RamaniClassDiagram.Render(classModelDefinition).Svg + "\n", name, "svg");
  }
}
