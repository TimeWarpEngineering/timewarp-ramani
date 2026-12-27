#region Purpose
// Keep the static reader's state diagram in step with generated Pele statements and Mermaid text.
#endregion
#region Design
// The static and generated Pele writers share the traversal. MermaidEmitter.Diagram writes text independently.
// Compare it before SetRootDoc resolves [*], then compare the two resolved Pele documents. Keep each
// compartment line as a state statement but omit labels and the IDs Pele allocates for region dividers.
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
      List<Stmt> generated = stateDiagramDefinition.CreateStatements(generatedStateDb);
      MermaidStatements(stateMachineReading.ToMermaid()).ShouldBe(Statements(generated).ToArray(), stateDiagramDefinition.Name);

      generatedStateDb.SetRootDoc(generated);
      string[] expected = Statements(generatedStateDb.RootDoc).ToArray();
      Statements(stateMachineReading.ToStateDb().RootDoc).ShouldBe(expected, stateDiagramDefinition.Name);
    }

    await Task.CompletedTask;
  }

  private static IEnumerable<string> MermaidStatements(string mermaid)
  {
    using StringReader stringReader = new(mermaid);
    while (stringReader.ReadLine() is string raw)
    {
      string line = raw.Trim();
      if (line is "" or "---" or "stateDiagram-v2" || line.StartsWith("title:", StringComparison.Ordinal)
        || line.StartsWith("%%", StringComparison.Ordinal))
      {
        continue;
      }

      string[] words = line.Split(' ');
      yield return words switch
      {
        [string source, "-->", string target, ..] => $"edge {source} -> {target}",
        [string id, ":", ..] => $"state {id} default",
        ["state", string id, "<<choice>>"] => $"state {id} choice",
        ["state", .., "as", string id, "{"] => $"state {id} default",
        ["state", .., "as", string id] => $"state {id} default",
        ["note", "left" or "right", "of", _] or ["classDef" or "class", ..] or ["--" or "}"] => line,
        _ => throw new InvalidOperationException(line),
      };

      if (words is ["state", .., "as", _, "{"])
      {
        yield return "{";
      }
      else if (words is ["note", _, "of", _])
      {
        while (stringReader.ReadLine()?.Trim() != "end note")
        {
          if (stringReader.Peek() < 0)
          {
            throw new InvalidOperationException($"Unterminated {line}");
          }
        }
      }
    }
  }

  private static IEnumerable<string> Statements(IEnumerable<Stmt> statements)
  {
    foreach (Stmt stmt in statements)
    {
      yield return stmt switch
      {
        RelationStmt relationStmt => $"edge {relationStmt.State1StateStmt.Id} -> {relationStmt.State2StateStmt.Id}",
        StateStmt { StateNote: { } stateNote } stateStmt => $"note {(stateNote.NotePosition == NotePosition.LeftOf ? "left of" : "right of")} {stateStmt.Id}",
        StateStmt { StateType: StateType.Divider } => "--",
        StateStmt stateStmt => $"state {stateStmt.Id} {stateStmt.StateType.ToString().ToLowerInvariant()}",
        ClassDefStmt classDefStmt => $"classDef {classDefStmt.Id} {classDefStmt.Classes}",
        ApplyClassStmt applyClassStmt => $"class {applyClassStmt.Id} {applyClassStmt.StyleClass}",
        DirectionStmt directionStmt => $"direction {directionStmt.Direction}",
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
