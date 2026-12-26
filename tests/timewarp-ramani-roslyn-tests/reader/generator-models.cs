#region Purpose
// State machines and class models are read by the generators' own readers, linked into TimeWarp.Ramani.Roslyn.
#endregion
#region Design
// The machine is inline, so the test owns its states and transitions; it is outside a partial class on purpose
// in the second test, which the generator refuses (SM022) and the static reader still draws. The class model is
// the ledger example, which names generated records (Operation<JournalEntry>) the generator would emit; the
// generator does not run here, and the static reader reads the chain anyway. A CM rule is checked inline.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

[TestTag("Roslyn")]
public class GeneratorModels_Given_
{
  private const string DoorSource = """
    using TimeWarp.Ramani;

    namespace Doors;

    public enum DoorState { Opened, Closed }

    public sealed record CloseDoor : ISignal;

    public sealed record OpenDoor : ISignal;

    public sealed class DoorContext : System.Collections.Generic.List<string> { }

    public sealed partial class DoorMachine
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<DoorState, DoorContext>("door")
          .Initial(DoorState.Opened)
          .State(DoorState.Opened)
            .Entry(static log => log.Add("opened"))
            .On<CloseDoor>().GoTo(DoorState.Closed).Done()
            .Done()
          .State(DoorState.Closed)
            .On<OpenDoor>().GoTo(DoorState.Opened).Done()
            .Done()
          .Build();
    }
    """;

  private const string LedgerModelPath = "tests/timewarp-ramani-classes-tests/examples/ledger-model.cs";

  [ModuleInitializer]
  internal static void Register() => RegisterTests<GeneratorModels_Given_>();

  public static async Task Machine_Should_ReadStatesAndDrawThem()
  {
    StateMachineReading stateMachineReading = SourceCompilation.Read(SourceCompilation.FromSource(DoorSource, "door.cs")).ShouldHaveSingleItem().ShouldBeOfType<StateMachineReading>();

    stateMachineReading.Name.ShouldBe("door");
    stateMachineReading.HasErrors.ShouldBeFalse();
    stateMachineReading.CanRender.ShouldBeTrue();
    stateMachineReading.Elements.Select(static ramaniModelElement => ramaniModelElement.Kind).ShouldBe(["Initial", "State", "GoTo", "State", "GoTo"]);
    stateMachineReading.Elements.Where(static ramaniModelElement => ramaniModelElement.Kind == "State").Select(static ramaniModelElement => ramaniModelElement.Name).ShouldBe(["Opened", "Closed"]);
    stateMachineReading.Elements.First(static ramaniModelElement => ramaniModelElement.Kind == "State").RamaniSourceSpan.StartLine
      .ShouldBe(SourceCompilation.LineOfSource(DoorSource, ".State(DoorState.Opened)"));
    string svg = stateMachineReading.Render().Svg;
    svg.ShouldContain("<svg");
    stateMachineReading.ToMermaid().ShouldContain("stateDiagram-v2");
    svg.ShouldContain("Opened");
    svg.ShouldContain("Closed");
    await Task.CompletedTask;
  }

  public static async Task MachineOutsideAPartialClass_Should_StillDraw()
  {
    string source = DoorSource.Replace("public sealed partial class DoorMachine", "public static class DoorMachine", StringComparison.Ordinal);

    StateMachineReading stateMachineReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<StateMachineReading>().ShouldHaveSingleItem();

    stateMachineReading.CanRender.ShouldBeTrue();
    stateMachineReading.ToStateDb().ShouldNotBeNull();
    await Task.CompletedTask;
  }

  public static async Task MachineWithAnUnreachableState_Should_ReportTheSmRule()
  {
    string source = DoorSource
      .Replace("public enum DoorState { Opened, Closed }", "public enum DoorState { Opened, Closed, Locked }", StringComparison.Ordinal)
      .Replace("          .Build();", "          .State(DoorState.Locked).Done()\n          .Build();", StringComparison.Ordinal);

    StateMachineReading stateMachineReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<StateMachineReading>().ShouldHaveSingleItem();

    stateMachineReading.Diagnostics.ShouldContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id.StartsWith("SM", StringComparison.Ordinal) && ramaniReadDiagnostic.RamaniSourceSpan != null);
    await Task.CompletedTask;
  }

  public static async Task LedgerClassModel_Should_ReadWithoutTheGeneratedRecords()
  {
    ClassModelReading classModelReading = SourceCompilation.Read(SourceCompilation.FromFiles(LedgerModelPath)).OfType<ClassModelReading>().ShouldHaveSingleItem();

    classModelReading.Name.ShouldBe("ledger");
    classModelReading.HasErrors.ShouldBeFalse();
    classModelReading.ClassModelDefinition.ShouldNotBeNull().Classes.Select(static umlModelClass => umlModelClass.Name).ShouldContain("JournalEntry");
    classModelReading.Elements.ShouldContain(static ramaniModelElement => ramaniModelElement.Kind == "Class" && ramaniModelElement.Name == "JournalEntry");
    string[] methods = [.. classModelReading.ToClassDb().ClassesOrderedDictionary["JournalEntry"].Methods.Select(static classMember => classMember.Id)];
    methods.ShouldContain(static line => line.EndsWith("{pre, post, guarded}", StringComparison.Ordinal));
    methods.ShouldContain("pre Post.Balanced");
    methods.ShouldContain("post Post.Immutable");
    string svg = classModelReading.Render().Svg;
    svg.ShouldContain("JournalEntry");
    svg.ShouldContain("ChartOfAccounts");
    await Task.CompletedTask;
  }

  public static async Task ClassModelWithAnError_Should_ReportTheCmRule()
  {
    const string source = """
      using TimeWarp.Ramani.Classes;

      public static class Broken
      {
        public static ClassModelDefinition Definition() =>
          ClassModel.Named("broken")
            .Class("A").Done()
            .Class("A").Done()
            .Build();
      }
      """;

    ClassModelReading classModelReading = SourceCompilation.Read(SourceCompilation.FromSource(source)).OfType<ClassModelReading>().ShouldHaveSingleItem();

    classModelReading.HasErrors.ShouldBeTrue();
    classModelReading.CanRender.ShouldBeFalse();
    classModelReading.Diagnostics.ShouldContain(static ramaniReadDiagnostic => ramaniReadDiagnostic.Id.StartsWith("CM", StringComparison.Ordinal));
    await Task.CompletedTask;
  }
}
