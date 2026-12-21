#region Purpose
// Generator diagnostics added by 060-010 (named regions, orthogonal states): SM011 with failing inputs (a
// plain machine and the example's naive "claim" command), SM026 for each feature not combined with regions
// yet, the per-region SM004 and SM016, the region rules Build() enforces (SM023), and a clean orthogonal
// machine that reports nothing and compiles.
#endregion
#region Design
// Same shape as ramani-generator.hierarchy-diagnostics.cs: each input is the Clean machine with one defect,
// in `public sealed partial class M`. Errors suppress emission; the clean machine must emit code that
// compiles with the author's code.
//
// TransitionIntoASiblingRegion_Should_ReportSM011AndNotEmit:
// SM011, UML 2.5.1 14.2.3.7: a transition from region a into region b of the same orthogonal state.
//
// ExampleClaimCommandAcrossRegions_Should_ReportSM011:
// SM011 on the example's naive sketch (example.md "Where fork and join would be needed"): `ganda kanban
// claim` written as one transition from the claim region into the board region.
// Claimed is no longer reachable either (SM001); SM011 is the error that stops emission.
//
// RegionWithoutInitial_Should_ReportSM004AtTheRegion:
// SM004, UML 2.5.1 14.2.3.2: every region of an orthogonal state needs its initial pseudostate.
//
// CompletionWithARegionThatCannotFinish_Should_ReportSM016:
// SM016, UML 2.5.1 14.2.3.8.3: the orthogonal state completes only when every region is final, so a
// region with no FinalState means its completion transition never fires.
//
// NamedRegionsBesideAnImplicitRegion_Should_ReportSM023:
// SM023: Build throws for named regions beside the state's own implicit region.
//
// RegionNameTwice_Should_ReportSM023:
// SM023, 7.8.10 members_distinguishable: two regions of one state with one name.
//
// HistoryBesideAnOrthogonalState_Should_ReportSM026:
// SM026: history beside an orthogonal state.
//
// ChoiceBesideAnOrthogonalState_Should_ReportSM026:
// SM026: a choice beside an orthogonal state.
//
// DoActivityBesideAnOrthogonalState_Should_ReportSM026:
// SM026: a doActivity beside an orthogonal state.
//
// EntryPointOnAnOrthogonalMachine_Should_ReportSM026:
// SM026: entry or exit points, so the machine could be a submachine.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class RegionDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RegionDiagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using System.Threading.Tasks;
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Top, A1, A2, ADone, B1, B2, BDone, Out, C, C1 }
    public sealed record Go : ISignal;
    public sealed record Back : ISignal;
    public sealed class Ctx { public int Count { get; set; } }

    public sealed partial class M
    {
      public static StateMachineDefinition Definition() =>
        {{chain}}
    }
    """;

  private const string Clean = """
    Machine.Named<S, Ctx>("m")
          .Initial(S.Top)
          .State(S.Top, t => t
            .OnCompletion().GoTo(S.Out).Done()
            .On<Back>().GoToLocal(S.B2).Done()
            .Region("a", a => a
              .Initial(S.A1)
              .State(S.A1, s => s.On<Go>().GoTo(S.A2).Done())
              .State(S.A2, s => s.On<Go>().GoTo(S.ADone).Done())
              .Final(S.ADone))
            .Region("b", b => b
              .Initial(S.B1)
              .State(S.B1, s => s.On<Go>().GoTo(S.B2).Done())
              .State(S.B2, s => s.On<Go>().GoTo(S.BDone).Done())
              .Final(S.BDone)))
          .State(S.Out, o => o.On<Back>().GoTo(S.B2).Done())
          .Build();
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string With(string from, string to)
  {
    Clean.ShouldContain(from);
    return Clean.Replace(from, to, StringComparison.Ordinal);
  }

  public static async Task CleanOrthogonalMachine_Should_ReportNothingAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("// TimeWarp.Ramani.Generators: orthogonal machine dispatch.");
    text.ShouldContain("private static readonly int[] TopRegions = new int[] { 1, 2 };");
    text.ShouldContain("ExitRegion(2);");
    await Task.CompletedTask;
  }

  public static async Task TransitionIntoASiblingRegion_Should_ReportSM011AndNotEmit()
  {
    string chain = With(".State(S.A1, s => s.On<Go>().GoTo(S.A2).Done())", ".State(S.A1, s => s.On<Go>().GoTo(S.A2).Done().On<Back>().GoTo(S.B2).Done())");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM011");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldBe
    (
      "Machine 'm': the transition from 'A1' on Back targets 'B2' in region 'b' of orthogonal state 'Top', but its source is in " +
      "region 'a'; a transition into another orthogonal region needs a fork pseudostate (UML 2.5.1 14.2.3.7), which Ramani does not support yet"
    );
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ExampleClaimCommandAcrossRegions_Should_ReportSM011()
  {
    string path = Path.Combine(RamaniGeneratorDriver.FindRepoRoot(), RamaniGeneratorDriver.TaskStoresExampleRelativePath);
    string source = File.ReadAllText(path);
    const string Claim = ".State(TaskStore.Unclaimed, stateBuilder => stateBuilder.On<ClaimTaken>().GoTo(TaskStore.Claimed).Done())";
    source.ShouldContain(Claim);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run
    (
      source.Replace(Claim, ".State(TaskStore.Unclaimed, stateBuilder => stateBuilder.On<ClaimTaken>().GoTo(TaskStore.InProgress).Done())", StringComparison.Ordinal),
      path,
      "global using System; global using System.Collections.Generic; global using System.Linq; global using TimeWarp.Ramani;"
    );

    Diagnostic crossRegionDiagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "SM011");
    Message(crossRegionDiagnostic).ShouldContain("targets 'InProgress' in region 'board' of orthogonal state 'Task', but its source is in region 'claim'");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RegionWithoutInitial_Should_ReportSM004AtTheRegion()
  {
    string chain = With(".Initial(S.B1)", string.Empty);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM004");
    Message(diagnostic).ShouldContain("region 'b' of state 'Top'");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, 10).ShouldBe("Region(\"b\"");
    await Task.CompletedTask;
  }

  public static async Task CompletionWithARegionThatCannotFinish_Should_ReportSM016()
  {
    string chain = With(".State(S.B2, s => s.On<Go>().GoTo(S.BDone).Done())", ".State(S.B2, s => s.On<Go>().GoTo(S.B1).Done())")
      .Replace(".Final(S.BDone)", string.Empty, StringComparison.Ordinal);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM016");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NamedRegionsBesideAnImplicitRegion_Should_ReportSM023()
  {
    string chain = With(".State(S.Top, t => t", ".State(S.Top, t => t\n            .Initial(S.C).State(S.C, static _ => { })");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM023")).ShouldContain("declares named regions and also substates or an initial pseudostate of its own");
    await Task.CompletedTask;
  }

  public static async Task RegionNameTwice_Should_ReportSM023()
  {
    string chain = With(".Region(\"b\", b => b", ".Region(\"a\", b => b");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM023")).ShouldContain("declares region 'a' twice");
    await Task.CompletedTask;
  }

  public static async Task HistoryBesideAnOrthogonalState_Should_ReportSM026()
  {
    string chain = With
    (
      ".State(S.Out, o => o.On<Back>().GoTo(S.B2).Done())",
      ".State(S.Out, o => o.On<Back>().GoTo(S.B2).Done().On<Go>().GoToHistory(S.C).Done())\n" +
      "          .State(S.C, c => c.Initial(S.C1).History(HistoryKind.Shallow, @default: S.C1).On<Go>().GoTo(S.Out).Done().State(S.C1, static _ => { }))"
    );

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM026")).ShouldBe
    (
      "Machine 'm': the machine has orthogonal state 'Top' and a history pseudostate in 'C'; history is not supported beside orthogonal regions yet (060-010 scope)"
    );
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ChoiceBesideAnOrthogonalState_Should_ReportSM026()
  {
    string chain = With
    (
      ".State(S.Out, o => o.On<Back>().GoTo(S.B2).Done())",
      ".State(S.Out, o => o.On<Back>().GoToChoice(\"pick\").Done())\n" +
      "          .Choice(\"pick\").When(static (ctx, _) => ctx.Count > 0, S.B2).Else(S.Top).Done()"
    );

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM026")).ShouldContain("choice 'pick'; choice and junction are not supported beside orthogonal regions yet");
    await Task.CompletedTask;
  }

  public static async Task DoActivityBesideAnOrthogonalState_Should_ReportSM026()
  {
    string chain = With(".State(S.Out, o => o.On<Back>()", ".State(S.Out, o => o.Do(static (ctx, ct) => Task.CompletedTask).On<Back>()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM026")).ShouldContain("a doActivity in 'Out'");
    await Task.CompletedTask;
  }

  public static async Task EntryPointOnAnOrthogonalMachine_Should_ReportSM026()
  {
    string chain = With(".Initial(S.Top)\n", ".Initial(S.Top)\n          .EntryPoint(\"back\", S.Out)\n");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Message(ramaniGeneratorRun.SingleDiagnostic("SM026")).ShouldContain("a machine with orthogonal regions cannot be a submachine yet");
    await Task.CompletedTask;
  }
}
