#region Purpose
// Keep the static reader's state diagram in step with generated statements and the runtime Pele adapter.
#endregion
#region Design
// The adapter now calls the generated factory. Compare both public paths with the source reading, retaining
// statement order, nesting, endpoints and styles but omitting labels that can contain behavior source.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class MachineStatements_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MachineStatements_Given_>();

  public static async Task ExampleMachines_Should_DrawTheSameStatementsFromSourceAndBuiltDiagrams()
  {
    StateDiagramDefinition[] diagrams =
    [
      TaskPhaseMachine.Diagram, TaskTransitionMachine.Diagram, ReviewLoopMachine.Diagram,
      WorktreeGcMachine.Diagram, HumanMergeMachine.Diagram, OracleRunMachine.Diagram,
      TaskWorkMachine.Diagram, StackedTaskSetMachine.Diagram,
      RamaniExamples.TaskStores.TaskStoresMachine.Diagram, RamaniExamples.Claims.ClaimMachine.Diagram,
    ];

    string[] files = Directory.GetFiles(SourceCompilation.PathOf("tests/timewarp-ramani-tests/examples"), "*.cs");
    CSharpCompilation cSharpCompilation = SourceCompilation.FromFiles(files);
    cSharpCompilation = cSharpCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText
    (
      "global using System.Threading; global using TimeWarp.Ramani; global using TimeWarp.Ramani.Uml;",
      new CSharpParseOptions(LanguageVersion.Preview)
    ));
    Dictionary<string, StateMachineReading> readings = SourceCompilation.Read(cSharpCompilation)
      .OfType<StateMachineReading>().ToDictionary(static stateMachineReading => stateMachineReading.Name, StringComparer.Ordinal);

    readings.Count.ShouldBe(diagrams.Length);
    foreach (StateDiagramDefinition stateDiagramDefinition in diagrams)
    {
      StateMachineReading stateMachineReading = readings[stateDiagramDefinition.Name];
      stateMachineReading.Diagnostics.Where(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error)
        .ShouldBeEmpty(stateDiagramDefinition.Name);
      StateDb generatedStateDb = new();
      generatedStateDb.SetRootDoc(stateDiagramDefinition.CreateStatements(generatedStateDb));
      string[] expected = Statements(generatedStateDb.RootDoc).ToArray();
      Statements(stateMachineReading.ToStateDb().RootDoc).ShouldBe(expected, stateDiagramDefinition.Name);
      Statements(RamaniStateDiagram.ToStateDb(stateDiagramDefinition).RootDoc).ShouldBe(expected, stateDiagramDefinition.Name);
    }

    await Task.CompletedTask;
  }

  private static IEnumerable<string> Statements(IEnumerable<Stmt> statements)
  {
    foreach (Stmt stmt in statements)
    {
      yield return stmt switch
      {
        RelationStmt relationStmt => $"edge {relationStmt.State1StateStmt.Id} -> {relationStmt.State2StateStmt.Id}",
        StateStmt { StateNote: { } stateNote } stateStmt => $"note {stateNote.Position} {stateStmt.Id}",
        StateStmt stateStmt => $"state {stateStmt.Id} {stateStmt.Type}",
        ClassDefStmt classDefStmt => $"classDef {classDefStmt.Id} {classDefStmt.Classes}",
        ApplyClassStmt applyClassStmt => $"class {applyClassStmt.Id} {applyClassStmt.StyleClass}",
        DirectionStmt directionStmt => $"direction {directionStmt.Value}",
        _ => throw new InvalidOperationException(stmt.GetType().Name),
      };

      if (stmt is StateStmt { Doc: { } children })
      {
        yield return "{";
        foreach (string child in Statements(children))
        {
          yield return child;
        }

        yield return "}";
      }
    }
  }
}
