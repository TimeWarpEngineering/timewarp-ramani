#region Purpose
// Submachine scope and containment diagnostics: SM025 out-of-scope features (deferral in a
// submachine, a doActivity beside a submachine state, deep history over a submachine state), shallow
// history that generates, and SM022 on every machine that contains a submachine with an error.
// Fixtures and helpers live in ramani-generator.submachine-diagnostics.cs.
#endregion

#region Design
// DeferralInASubmachine_Should_ReportSM025:
// SM025: deferral inside a machine used as a submachine is outside 060-009's scope.
//
// DoActivityBesideASubmachine_Should_ReportSM025:
// SM025: a doActivity in a machine with a submachine state.
//
// SubmachineWithAnError_Should_NotGenerateTheContainingMachine:
// Review round 1, M1: a submachine with an error is not generated, so its containing machine is not
// emitted either. The containing machine gets SM022 naming the submachine, and the compilation has no
// follow-on CS0426/CS1061 from generated code that calls the missing submachine protocol.
//
// SubmachineWithAnErrorTwoLevelsDown_Should_NotGenerateEitherContainingMachine:
// Review round 1, M1: the failure climbs every level. Top holds Mid, Mid holds the failing C.
//
// RefusalsInAndAroundASubmachine_Should_GenerateAndCompile:
// Refusals in a machine used as a submachine, and on a submachine state's container, generate
// and compile. As a submachine a refusal raises no event and answers Refused with its reason; the
// containing machine reports it (review M3, state-builder.refusals.cs).
//
// DeepHistoryOverASubmachineState_Should_ReportSM025:
// Review round 1, M2 (UML 2.5.1 14.2.3.4.5 deep history, 14.2.3.4.7): deep history that can remember a
// submachine state would enter the submachine again instead of restoring its configuration. SM025.
//
// ShallowHistoryOverASubmachineState_Should_GenerateAndCompile:
// Shallow history over a submachine state matches the spec (the remembered substate gets default
// entry, which enters the submachine), so it generates and compiles.
#endregion

namespace RamaniGeneratorTests;

public partial class SubmachineDiagnostics_Given_
{
  public static async Task DeferralInASubmachine_Should_ReportSM025()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".State(CS.Two, t => t", ".State(CS.Two, t => t.Defer<Alt>()"), Parent));

    Message(Single(ramaniGeneratorRun, "SM025")).ShouldContain("the machine is used as a submachine and defers signals");
    await Task.CompletedTask;
  }

  public static async Task DoActivityBesideASubmachine_Should_ReportSM025()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".State(S.Idle, i => i", ".State(S.Idle, i => i.Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask)")));

    Message(Single(ramaniGeneratorRun, "SM025")).ShouldContain("the machine has a submachine state and a doActivity");
    await Task.CompletedTask;
  }

  public static async Task SubmachineWithAnError_Should_NotGenerateTheContainingMachine()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".On<Alt>().ExitVia(\"alt\").Done())", ".On<Alt>().ExitVia(\"alt\").Done()\n          .On<Go>().GoTo(CS.End).Done())"), Parent));

    Single(ramaniGeneratorRun, "SM002");
    Diagnostic notGeneratedDiagnostic = Single(ramaniGeneratorRun, "SM022");
    notGeneratedDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(notGeneratedDiagnostic).ShouldContain("the submachine 'global::Demo.C' of state 'Hold' in machine 'p' has errors and is not generated");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SubmachineWithAnErrorTwoLevelsDown_Should_NotGenerateEitherContainingMachine()
  {
    const string Levels = """
      public sealed partial class Mid
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<S, Ctx>("mid")
            .ExitPoint("up")
            .Initial(S.Hold)
            .Submachine<C>(S.Hold, h => h
              .ViaExit("out", x => x.GoTo(S.Idle))
              .ViaExit("alt", x => x.GoTo(S.End)))
            .State(S.Idle, i => i.On<Go>().ExitVia("up").Done())
            .Final(S.End)
            .Build();
      }

      public sealed partial class Top
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<CS, Ctx>("top")
            .Initial(CS.One)
            .Submachine<Mid>(CS.One, o => o.ViaExit("up", x => x.GoTo(CS.End)))
            .Final(CS.End)
            .Build();
      }
      """;
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitPoint(\"alt\")", ".ExitPoint(\"alt\").ExitPoint(\"in\")"), Parent, Levels));

    Single(ramaniGeneratorRun, "SM023");
    ramaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM022").Select(Message).Order(StringComparer.Ordinal).ShouldBe
    ([
      "No machine code is generated for this chain: the submachine 'global::Demo.C' of state 'Hold' in machine 'mid' has errors and is not generated; fix its diagnostics first",
      "No machine code is generated for this chain: the submachine 'global::Demo.C' of state 'Hold' in machine 'p' has errors and is not generated; fix its diagnostics first",
      "No machine code is generated for this chain: the submachine 'global::Demo.Mid' of state 'One' in machine 'top' has errors and is not generated; fix its diagnostics first",
    ]);
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RefusalsInAndAroundASubmachine_Should_GenerateAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run
    (
      Source
      (
        ChildWith(".State(CS.Two, t => t", ".State(CS.Two, t => t.Refuse<Alt>(\"two\").RefuseOthers(static (_, _) => \"child\")"),
        ParentWith(".State(S.Idle, i => i", ".State(S.Idle, i => i.Refuse<Finish>(\"idle\").RefuseOthers(static (_, _) => \"parent\")")
      )
    );

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    GeneratedFor(ramaniGeneratorRun, "Demo.C.Ramani.g.cs").ShouldContain("if (!IsSubmachine && SignalRefused is");
    GeneratedFor(ramaniGeneratorRun, "Demo.P.Ramani.g.cs").ShouldContain("return Refuse(signal, refusal);");
    GeneratedFor(ramaniGeneratorRun, "Demo.C.Ramani.g.cs").ShouldContain("return SubmachineResult.Refused;");
    GeneratedFor(ramaniGeneratorRun, "Demo.P.Ramani.g.cs").ShouldContain("Refuse(signal, submachineReason)");
    await Task.CompletedTask;
  }

  private const string HistoryHolder = """
    public enum HS { Idle, Box, Hold, Out }

    public sealed partial class H
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<HS, Ctx>("h")
          .Initial(HS.Idle)
          .State(HS.Idle, i => i.On<Go>().GoTo(HS.Box).Done())
          .State(HS.Box, b => b
            .Initial(HS.Hold)
            .History(HistoryKind.Deep, @default: HS.Hold)
            .On<Finish>().GoTo(HS.Out).Done()
            .Submachine<C>(HS.Hold, h => h
              .ViaExit("out", x => x.GoTo(HS.Out))
              .ViaExit("alt", x => x.GoTo(HS.Out))))
          .State(HS.Out, o => o.On<Go>().GoToHistory(HS.Box).Done())
          .Build();
    }
    """;

  public static async Task DeepHistoryOverASubmachineState_Should_ReportSM025()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent, HistoryHolder));

    Diagnostic diagnostic = Single(ramaniGeneratorRun, "SM025");
    Message(diagnostic).ShouldContain("the deep history of 'Box' can remember the submachine state 'Hold'");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
      .ShouldBe("History(HistoryKind.Deep, @default: HS.Hold)");
    ramaniGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ShouldNotContain("Demo.H.Ramani.g.cs");
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ShallowHistoryOverASubmachineState_Should_GenerateAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent, HistoryHolder.Replace("HistoryKind.Deep", "HistoryKind.Shallow", StringComparison.Ordinal)));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    GeneratedFor(ramaniGeneratorRun, "Demo.H.Ramani.g.cs").ShouldContain("private void EnterHistory_Box()");
    await Task.CompletedTask;
  }

  public static async Task StoppedChildRead_Should_ReportSM022WithoutPointOrContextErrors()
  {
    string child = ChildWith(".Initial(CS.One)", ".Initial(CS.One).When(static _ => true)")
      .Replace("CS, Ctx", "CS, OtherCtx", StringComparison.Ordinal);
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(child, Parent));
    Single(ramaniGeneratorRun, "SM005");
    Single(ramaniGeneratorRun, "SM022");
    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM017");
    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM018");
    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM023");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task HistoryInsideASubmachine_Should_ReportSM025()
  {
    foreach (string kind in new[] { "Shallow", "Deep" })
    {
      string child = ChildWith(".State(CS.One, o => o", $".State(CS.One, o => o.Initial(CS.Inner).History(HistoryKind.{kind}, @default: CS.Inner).State(CS.Inner, i => i.On<Go>().GoTo(CS.Two).Done())");
      string source = Source(child, Parent).Replace("One, Two,", "One, Inner, Two,", StringComparison.Ordinal);
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
      Message(Single(ramaniGeneratorRun, "SM025")).ShouldContain("history inside a submachine");
      Single(ramaniGeneratorRun, "SM022");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
      ramaniGeneratorRun.Errors.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }
}
