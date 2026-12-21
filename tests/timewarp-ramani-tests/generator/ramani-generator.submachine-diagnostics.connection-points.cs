#region Purpose
// Submachine connection point and Build-rule diagnostics: SM017 unknown entry point, unknown
// exit point and unknown machine type; SM018 unbound exit point; SM021 direct and indirect recursion;
// SM023 for the Build rules; SM003 overlapping exit point bindings; SM001 reachability through an
// entry point. Fixtures and helpers live in ramani-generator.submachine-diagnostics.cs.
#endregion

#region Design
// UnknownEntryPoint_Should_ReportSM017:
// SM017: a ViaEntry naming an entry point the submachine does not declare.
//
// UnknownExitPoint_Should_ReportSM017:
// SM017: a ViaExit naming an exit point the submachine does not declare.
//
// SubmachineTypeWithoutAChain_Should_ReportSM017:
// SM017: the submachine type has no machine chain in the compilation, so it declares no point.
//
// UnboundExitPoint_Should_ReportSM018AndStillCompile:
// SM018 (Warning): an exit point of the submachine with no ViaExit binding. Both machines still generate and compile.
//
// DirectRecursion_Should_ReportSM021:
// SM021: a machine that is its own submachine.
//
// IndirectRecursion_Should_ReportSM021OnEachMachine:
// SM021: A holds B, B holds A. Each machine on the cycle reports it.
//
// SubmachineOverAnotherContext_Should_ReportSM023:
// SM023: the submachine runs over another context type (Build throws: it shares the context object).
//
// RegionOnASubmachineState_Should_ReportSM023:
// SM023 (14.5.9.8 submachine_or_regions): a submachine state cannot declare a region.
//
// ViaEntryOnAPlainState_Should_ReportSM023:
// SM023 (14.5.9.8 submachine_states): a connection point reference on a state that is not a submachine state.
//
// ExitViaAnUndeclaredExitPoint_Should_ReportSM023:
// SM023 (14.5.11.8 transition_vertices): ExitVia to an exit point the machine does not declare.
//
// ConnectionPointDeclaredTwice_Should_ReportSM023:
// SM023 (7.8.10): a connection point declared twice.
//
// TwoUnguardedBindingsOfOneExitPoint_Should_ReportSM003:
// SM003: two unguarded bindings of one exit point overlap.
//
// StateReachedOnlyThroughAnEntryPoint_Should_NotReportSM001:
// SM001: a state reached only through an entry point is reachable.
#endregion

namespace RamaniGeneratorTests;

public partial class SubmachineDiagnostics_Given_
{
  public static async Task UnknownEntryPoint_Should_ReportSM017()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaEntry(\"in\",", ".ViaEntry(\"inn\",")));

    Message(Single(ramaniGeneratorRun, "SM017")).ShouldContain("enters through 'inn', which is not an entry point of 'c' (its entry points: in)");
    ramaniGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ShouldBe(["Demo.C.Ramani.g.cs"]);
    await Task.CompletedTask;
  }

  public static async Task UnknownExitPoint_Should_ReportSM017()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", ".ViaExit(\"alt\", x => x.GoTo(S.End)).ViaExit(\"gone\", x => x.GoTo(S.End))")));

    Message(Single(ramaniGeneratorRun, "SM017")).ShouldContain("binds 'gone', which is not an exit point of 'c' (its exit points: out, alt)");
    await Task.CompletedTask;
  }

  public static async Task SubmachineTypeWithoutAChain_Should_ReportSM017()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith("Submachine<C>", "Submachine<Plain>"), "public sealed class Plain { }"));

    Message(Single(ramaniGeneratorRun, "SM017")).ShouldContain("refers to 'global::Demo.Plain', which has no Ramani machine chain in this compilation");
    await Task.CompletedTask;
  }

  public static async Task UnboundExitPoint_Should_ReportSM018AndStillCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", string.Empty)));

    Diagnostic diagnostic = Single(ramaniGeneratorRun, "SM018");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("submachine state 'Hold' has no .ViaExit(\"alt\", ...) for exit point 'alt' of 'c'");
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    GeneratedFor(ramaniGeneratorRun, "Demo.P.Ramani.g.cs").ShouldContain("which has no .ViaExit binding, so the transition has nowhere to go (SM018)");
    await Task.CompletedTask;
  }

  public static async Task DirectRecursion_Should_ReportSM021()
  {
    const string Self = """
      public sealed partial class R
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<S, Ctx>("r")
            .ExitPoint("out")
            .Initial(S.Idle)
            .State(S.Idle, i => i.On<Go>().GoTo(S.Hold).Done())
            .Submachine<R>(S.Hold, h => h.ViaExit("out", x => x.GoTo(S.End)))
            .Final(S.End)
            .Build();
      }
      """;
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent, Self));

    Message(Single(ramaniGeneratorRun, "SM021")).ShouldContain("submachine state 'Hold' makes the machine its own submachine (r -> r)");
    ramaniGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ShouldNotContain("Demo.R.Ramani.g.cs");
    await Task.CompletedTask;
  }

  public static async Task IndirectRecursion_Should_ReportSM021OnEachMachine()
  {
    const string Pair = """
      public sealed partial class A
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<S, Ctx>("a")
            .ExitPoint("out")
            .Initial(S.Idle)
            .State(S.Idle, i => i.On<Go>().GoTo(S.Hold).Done())
            .Submachine<B>(S.Hold, h => h.ViaExit("out", x => x.GoTo(S.End)))
            .Final(S.End)
            .Build();
      }

      public sealed partial class B
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<S, Ctx>("b")
            .ExitPoint("out")
            .Initial(S.Idle)
            .State(S.Idle, i => i.On<Go>().GoTo(S.Hold).Done())
            .Submachine<A>(S.Hold, h => h.ViaExit("out", x => x.GoTo(S.End)))
            .Final(S.End)
            .Build();
      }
      """;
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent, Pair));

    Diagnostic[] recursion = ramaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM021").ToArray();
    recursion.Select(Message).ShouldBe
    ([
      "Machine 'a': submachine state 'Hold' makes the machine its own submachine (a -> b -> a); the active configuration would nest without end",
      "Machine 'b': submachine state 'Hold' makes the machine its own submachine (b -> a -> b); the active configuration would nest without end",
    ]);
    await Task.CompletedTask;
  }

  public static async Task SubmachineOverAnotherContext_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith("Machine.Named<CS, Ctx>", "Machine.Named<CS, OtherCtx>"), Parent));

    Message(Single(ramaniGeneratorRun, "SM023")).ShouldContain("runs over context global::Demo.OtherCtx, not global::Demo.Ctx");
    await Task.CompletedTask;
  }

  public static async Task RegionOnASubmachineState_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaEntry(\"in\", static ctx => ctx.Deep)", ".ViaEntry(\"in\", static ctx => ctx.Deep).Initial(S.Idle)")));

    Message(Single(ramaniGeneratorRun, "SM023")).ShouldContain("submachine state 'Hold' cannot declare an initial pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)");
    await Task.CompletedTask;
  }

  public static async Task ViaEntryOnAPlainState_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".State(S.Idle, i => i", ".State(S.Idle, i => i.ViaEntry(\"in\")")));

    Message(Single(ramaniGeneratorRun, "SM023")).ShouldContain("state 'Idle' is not a submachine state; only submachine States can have connection point references");
    await Task.CompletedTask;
  }

  public static async Task ExitViaAnUndeclaredExitPoint_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitVia(\"alt\")", ".ExitVia(\"other\")"), Parent));

    Message(Single(ramaniGeneratorRun, "SM023")).ShouldContain("targets exit point 'other', which is not a declared exit point");
    await Task.CompletedTask;
  }

  public static async Task ConnectionPointDeclaredTwice_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitPoint(\"alt\")", ".ExitPoint(\"alt\").ExitPoint(\"in\")"), Parent));

    Message(Single(ramaniGeneratorRun, "SM023")).ShouldContain("the connection point 'in' is declared twice");
    await Task.CompletedTask;
  }

  public static async Task TwoUnguardedBindingsOfOneExitPoint_Should_ReportSM003()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"out\", x => x.GoTo(S.Idle))", ".ViaExit(\"out\", x => x.GoTo(S.Idle)).ViaExit(\"out\", x => x.When(static ctx => ctx.Deep).GoTo(S.End))")));

    Message(Single(ramaniGeneratorRun, "SM003")).ShouldContain("has an unguarded transition on exit point 'out'");
    await Task.CompletedTask;
  }

  public static async Task StateReachedOnlyThroughAnEntryPoint_Should_NotReportSM001()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(ChildWith(".On<Go>().GoTo(CS.Two).Done()", ".On<Finish>().GoTo(CS.End).Done()"), Parent));

    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
